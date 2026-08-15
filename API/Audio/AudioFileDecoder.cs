using System;
using System.IO;
using System.Text;
using System.Threading;
using NLayer;
using NVorbis;

namespace ArcaneStrike.API.Audio
{
    internal static class AudioFileDecoder
    {
        private const int DecodeBufferSamples = 8192;
        private const int WaveBufferBytes = 64 * 1024;
        private const int MaximumDecodedDurationSeconds = 10 * 60;
        private const int MaximumIntermediateMonoSamples = AudioManager.SampleRate * 60 * 20;

        public static DecodedAudio Decode(string path)
        {
            return Decode(path, CancellationToken.None);
        }

        public static DecodedAudio Decode(string path, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string extension = Path.GetExtension(path).ToLowerInvariant();

            switch (extension)
            {
                case ".mp3":
                    return DecodeMpeg(path, cancellationToken);
                case ".ogg":
                    return DecodeVorbis(path, cancellationToken);
                case ".wav":
                case ".wave":
                    return DecodeWave(path, cancellationToken);
                default:
                    throw new NotSupportedException(
                        string.Format("Unsupported audio format '{0}'. Supported formats are MP3, Ogg Vorbis, and PCM/IEEE-float WAV.", extension));
            }
        }

        private static DecodedAudio DecodeMpeg(string path, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (MpegFile reader = new MpegFile(path))
            {
                ValidateAudioParameters(reader.SampleRate, reader.Channels, "MP3");

                long expectedFrames = reader.Length > 0
                    ? reader.Length / (sizeof(float) * (long)reader.Channels)
                    : 0L;
                MonoSampleBuffer mono = new MonoSampleBuffer(
                    expectedFrames,
                    GetMaximumSourceFrames(reader.SampleRate));
                float[] interleavedBuffer = CreateInterleavedBuffer(reader.Channels);
                int read;

                while ((read = reader.ReadSamples(interleavedBuffer, 0, interleavedBuffer.Length)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    AppendDownmixed(interleavedBuffer, read, reader.Channels, mono, cancellationToken);
                }

                if (mono.Count == 0)
                    throw new InvalidDataException("The MP3 file contains no decodable samples.");

                return ResampleMono(mono.ToArray(), reader.SampleRate, cancellationToken);
            }
        }

        private static DecodedAudio DecodeVorbis(string path, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (VorbisReader reader = new VorbisReader(path))
            {
                ValidateAudioParameters(reader.SampleRate, reader.Channels, "Ogg Vorbis");

                MonoSampleBuffer mono = new MonoSampleBuffer(
                    reader.TotalSamples,
                    GetMaximumSourceFrames(reader.SampleRate));
                float[] interleavedBuffer = CreateInterleavedBuffer(reader.Channels);
                int read;

                while ((read = reader.ReadSamples(interleavedBuffer, 0, interleavedBuffer.Length)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    AppendDownmixed(interleavedBuffer, read, reader.Channels, mono, cancellationToken);
                }

                if (mono.Count == 0)
                    throw new InvalidDataException("The Ogg Vorbis file contains no decodable samples.");

                return ResampleMono(mono.ToArray(), reader.SampleRate, cancellationToken);
            }
        }

        private static DecodedAudio DecodeWave(string path, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (FileStream stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader reader = new BinaryReader(stream))
            {
                if (ReadFourCc(reader) != "RIFF")
                    throw new InvalidDataException("The WAV file does not contain a RIFF header.");

                uint declaredRiffSize = reader.ReadUInt32();
                if (ReadFourCc(reader) != "WAVE")
                    throw new InvalidDataException("The RIFF file is not a WAVE file.");

                long declaredRiffEnd = 8L + declaredRiffSize;
                if (declaredRiffSize < 4 || declaredRiffEnd != stream.Length)
                    throw new InvalidDataException("The WAV RIFF size does not match the file length.");

                ushort format = 0;
                ushort channels = 0;
                int sampleRate = 0;
                ushort bitsPerSample = 0;
                long dataOffset = -1L;
                int dataLength = 0;

                while (stream.Position + 8 <= stream.Length)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string chunkId = ReadFourCc(reader);
                    uint rawChunkSize = reader.ReadUInt32();
                    long chunkSize = rawChunkSize;
                    long chunkEnd = stream.Position + chunkSize;

                    if (chunkEnd > stream.Length)
                        throw new InvalidDataException("The WAV file contains a truncated chunk.");

                    if (chunkId == "fmt ")
                    {
                        if (chunkSize < 16)
                            throw new InvalidDataException("The WAV format chunk is too short.");

                        format = reader.ReadUInt16();
                        channels = reader.ReadUInt16();
                        sampleRate = reader.ReadInt32();
                        reader.ReadUInt32();
                        reader.ReadUInt16();
                        bitsPerSample = reader.ReadUInt16();

                        if (format == 0xFFFE && chunkSize >= 40)
                        {
                            ushort extensionSize = reader.ReadUInt16();
                            reader.ReadUInt16();
                            reader.ReadUInt32();
                            byte[] subFormat = reader.ReadBytes(16);
                            if (extensionSize < 22 || subFormat.Length != 16 || !IsWaveSubFormatGuid(subFormat))
                                throw new InvalidDataException("The WAV extensible format contains an invalid sub-format GUID.");

                            format = (ushort)(subFormat[0] | (subFormat[1] << 8));
                        }
                    }
                    else if (chunkId == "data")
                    {
                        if (dataOffset >= 0)
                            throw new InvalidDataException("WAV files with multiple data chunks are not supported.");
                        if (chunkSize > int.MaxValue)
                            throw new InvalidDataException("The WAV data chunk is too large.");

                        dataOffset = stream.Position;
                        dataLength = (int)chunkSize;
                    }

                    long paddedChunkEnd = chunkEnd + (chunkSize & 1L);
                    if (paddedChunkEnd > declaredRiffEnd)
                        throw new InvalidDataException("The WAV file is missing a required chunk padding byte.");

                    stream.Position = paddedChunkEnd;
                }

                if (stream.Position != declaredRiffEnd)
                    throw new InvalidDataException("The WAV file contains trailing incomplete chunk data.");
                if (format == 0 || channels == 0 || sampleRate <= 0 || bitsPerSample == 0 || dataOffset < 0)
                    throw new InvalidDataException("The WAV file is missing a valid format or data chunk.");

                ValidateAudioParameters(sampleRate, channels, "WAV");
                float[] mono = DecodeWaveToMono(
                    stream,
                    dataOffset,
                    dataLength,
                    format,
                    bitsPerSample,
                    channels,
                    sampleRate,
                    cancellationToken);
                return ResampleMono(mono, sampleRate, cancellationToken);
            }
        }

        private static float[] DecodeWaveToMono(
            FileStream stream,
            long dataOffset,
            int dataLength,
            ushort format,
            ushort bitsPerSample,
            int channels,
            int sampleRate,
            CancellationToken cancellationToken)
        {
            int bytesPerSample = ValidateWaveEncoding(format, bitsPerSample);
            long frameSizeLong = (long)bytesPerSample * channels;
            if (frameSizeLong > int.MaxValue)
                throw new InvalidDataException("The WAV sample frame is too large.");

            int frameSize = (int)frameSizeLong;
            if (frameSize <= 0 || dataLength % frameSize != 0)
                throw new InvalidDataException("The WAV data is not aligned to complete sample frames.");

            int frameCount = dataLength / frameSize;
            ValidateSourceFrameCount(frameCount, sampleRate);
            if (frameCount == 0)
                throw new InvalidDataException("The WAV file contains no decodable samples.");

            float[] mono = new float[frameCount];
            int framesPerBuffer = Math.Max(1, WaveBufferBytes / frameSize);
            byte[] buffer = new byte[framesPerBuffer * frameSize];
            int decodedFrames = 0;
            stream.Position = dataOffset;

            while (decodedFrames < frameCount)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int framesToRead = Math.Min(framesPerBuffer, frameCount - decodedFrames);
                int bytesToRead = framesToRead * frameSize;
                ReadExactly(stream, buffer, bytesToRead, cancellationToken);

                for (int frame = 0; frame < framesToRead; frame++)
                {
                    if ((frame & 0x3FFF) == 0)
                        cancellationToken.ThrowIfCancellationRequested();

                    int frameOffset = frame * frameSize;
                    double sum = 0d;
                    for (int channel = 0; channel < channels; channel++)
                    {
                        sum += Sanitize(DecodeWaveSample(
                            buffer,
                            frameOffset + (channel * bytesPerSample),
                            format,
                            bitsPerSample));
                    }

                    mono[decodedFrames + frame] = Clamp((float)(sum / channels));
                }

                decodedFrames += framesToRead;
            }

            return mono;
        }

        private static int ValidateWaveEncoding(ushort format, ushort bitsPerSample)
        {
            if (format == 1)
            {
                switch (bitsPerSample)
                {
                    case 8:
                        return 1;
                    case 16:
                        return 2;
                    case 24:
                        return 3;
                    case 32:
                        return 4;
                    default:
                        throw new NotSupportedException(
                            string.Format("Unsupported PCM WAV bit depth: {0}.", bitsPerSample));
                }
            }

            if (format == 3)
            {
                if (bitsPerSample == 32)
                    return 4;
                if (bitsPerSample == 64)
                    return 8;

                throw new NotSupportedException(
                    string.Format("Unsupported IEEE-float WAV bit depth: {0}.", bitsPerSample));
            }

            throw new NotSupportedException(
                string.Format("Unsupported WAV encoding tag: 0x{0:X4}.", format));
        }

        private static float DecodeWaveSample(byte[] data, int offset, ushort format, ushort bitsPerSample)
        {
            if (format == 1)
            {
                switch (bitsPerSample)
                {
                    case 8:
                        return (data[offset] - 128) / 128f;
                    case 16:
                        return (short)(data[offset] | (data[offset + 1] << 8)) / 32768f;
                    case 24:
                        int value24 = data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16);
                        if ((value24 & 0x800000) != 0)
                            value24 |= unchecked((int)0xFF000000);
                        return value24 / 8388608f;
                    case 32:
                        int value32 = data[offset]
                            | (data[offset + 1] << 8)
                            | (data[offset + 2] << 16)
                            | (data[offset + 3] << 24);
                        return value32 / 2147483648f;
                }
            }

            if (bitsPerSample == 32)
                return BitConverter.ToSingle(data, offset);
            return (float)BitConverter.ToDouble(data, offset);
        }

        private static void AppendDownmixed(
            float[] interleaved,
            int sampleCount,
            int channels,
            MonoSampleBuffer mono,
            CancellationToken cancellationToken)
        {
            if (sampleCount % channels != 0)
                throw new InvalidDataException("The audio stream returned an incomplete sample frame.");

            int frameCount = sampleCount / channels;
            mono.EnsureAdditionalCapacity(frameCount);
            int destinationOffset = mono.Count;

            for (int frame = 0; frame < frameCount; frame++)
            {
                if ((frame & 0x3FFF) == 0)
                    cancellationToken.ThrowIfCancellationRequested();

                int sourceOffset = frame * channels;
                double sum = 0d;
                for (int channel = 0; channel < channels; channel++)
                    sum += Sanitize(interleaved[sourceOffset + channel]);

                mono.Buffer[destinationOffset + frame] = Clamp((float)(sum / channels));
            }

            mono.Advance(frameCount);
        }

        private static DecodedAudio ResampleMono(
            float[] mono,
            int sourceRate,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (mono == null || mono.Length == 0)
                throw new InvalidDataException("The audio file contains no decodable samples.");

            int outputCount = GetOutputSampleCount(mono.Length, sourceRate);
            if (sourceRate == AudioManager.SampleRate)
                return new DecodedAudio(mono);

            float[] output = new float[outputCount];
            double step = (double)sourceRate / AudioManager.SampleRate;

            for (int i = 0; i < outputCount; i++)
            {
                if ((i & 0x3FFF) == 0)
                    cancellationToken.ThrowIfCancellationRequested();

                double sourcePosition = i * step;
                int left = (int)sourcePosition;
                if (left >= mono.Length - 1)
                {
                    output[i] = mono[mono.Length - 1];
                    continue;
                }

                float fraction = (float)(sourcePosition - left);
                output[i] = mono[left] + ((mono[left + 1] - mono[left]) * fraction);
            }

            return new DecodedAudio(output);
        }

        private static int GetOutputSampleCount(int sourceSamples, int sourceRate)
        {
            double exactOutputCount = (double)sourceSamples * AudioManager.SampleRate / sourceRate;
            int maximumOutputSamples = AudioManager.SampleRate * MaximumDecodedDurationSeconds;
            if (exactOutputCount > maximumOutputSamples)
            {
                throw new InvalidDataException(string.Format(
                    "The decoded audio is longer than the supported maximum of {0} minutes.",
                    MaximumDecodedDurationSeconds / 60));
            }

            if (exactOutputCount > int.MaxValue)
                throw new InvalidDataException("The decoded audio is too long to resample in memory.");

            return Math.Max(1, (int)Math.Round(exactOutputCount, MidpointRounding.AwayFromZero));
        }

        private static int GetMaximumSourceFrames(int sourceRate)
        {
            long durationLimit = (long)sourceRate * MaximumDecodedDurationSeconds;
            return (int)Math.Min(durationLimit, MaximumIntermediateMonoSamples);
        }

        private static void ValidateSourceFrameCount(long frameCount, int sourceRate)
        {
            if (frameCount < 0 || frameCount > GetMaximumSourceFrames(sourceRate))
            {
                throw new InvalidDataException(string.Format(
                    "The decoded audio exceeds the {0}-minute duration or in-memory sample limit.",
                    MaximumDecodedDurationSeconds / 60));
            }
        }

        private static void ValidateAudioParameters(int sampleRate, int channels, string formatName)
        {
            if (sampleRate <= 0 || channels <= 0)
                throw new InvalidDataException(string.Format("The {0} stream has invalid audio parameters.", formatName));
            if (channels > DecodeBufferSamples)
                throw new InvalidDataException("The audio stream contains too many channels.");
        }

        private static float[] CreateInterleavedBuffer(int channels)
        {
            int length = DecodeBufferSamples - (DecodeBufferSamples % channels);
            if (length <= 0)
                throw new InvalidDataException("The audio stream contains too many channels.");

            return new float[length];
        }

        private static void ReadExactly(
            FileStream stream,
            byte[] buffer,
            int count,
            CancellationToken cancellationToken)
        {
            int offset = 0;
            while (offset < count)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0)
                    throw new EndOfStreamException("The WAV data chunk ended unexpectedly.");

                offset += read;
            }
        }

        private static string ReadFourCc(BinaryReader reader)
        {
            byte[] value = reader.ReadBytes(4);
            if (value.Length != 4)
                throw new EndOfStreamException("The audio file ended while reading a four-character code.");

            return Encoding.ASCII.GetString(value);
        }

        private static bool IsWaveSubFormatGuid(byte[] value)
        {
            if (value == null || value.Length != 16)
                return false;

            byte[] suffix =
            {
                0x00, 0x00, 0x10, 0x00,
                0x80, 0x00, 0x00, 0xAA,
                0x00, 0x38, 0x9B, 0x71,
            };

            for (int i = 0; i < suffix.Length; i++)
            {
                if (value[i + 4] != suffix[i])
                    return false;
            }

            return value[2] == 0 && value[3] == 0;
        }

        private static float Sanitize(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        private static float Clamp(float value)
        {
            if (value > 1f)
                return 1f;
            if (value < -1f)
                return -1f;
            return value;
        }

        private sealed class MonoSampleBuffer
        {
            private readonly int maximumCount;

            public MonoSampleBuffer(long expectedCount, int maximumCount)
            {
                if (maximumCount <= 0)
                    throw new InvalidDataException("The audio stream has an unsupported sample rate.");

                long normalizedExpectedCount = Math.Max(0L, expectedCount);
                ValidateExpectedCount(normalizedExpectedCount, maximumCount);
                this.maximumCount = maximumCount;
                int initialCapacity = normalizedExpectedCount > 0
                    ? (int)normalizedExpectedCount
                    : Math.Min(DecodeBufferSamples, maximumCount);
                Buffer = new float[initialCapacity];
            }

            public float[] Buffer { get; private set; }

            public int Count { get; private set; }

            public void EnsureAdditionalCapacity(int additionalCount)
            {
                if (additionalCount < 0 || Count > maximumCount - additionalCount)
                {
                    throw new InvalidDataException(string.Format(
                        "The decoded audio exceeds the {0}-minute duration or in-memory sample limit.",
                        MaximumDecodedDurationSeconds / 60));
                }

                int required = Count + additionalCount;
                if (required <= Buffer.Length)
                    return;

                int newCapacity = Math.Max(Buffer.Length, 1);
                while (newCapacity < required)
                {
                    int doubled = newCapacity > maximumCount / 2 ? maximumCount : newCapacity * 2;
                    if (doubled <= newCapacity)
                        break;

                    newCapacity = doubled;
                }

                if (newCapacity < required)
                    throw new InvalidDataException("The decoded audio is too large to buffer in memory.");

                float[] resized = Buffer;
                Array.Resize(ref resized, newCapacity);
                Buffer = resized;
            }

            public void Advance(int count)
            {
                Count += count;
            }

            public float[] ToArray()
            {
                if (Count == Buffer.Length)
                    return Buffer;

                float[] result = Buffer;
                Array.Resize(ref result, Count);
                Buffer = result;
                return result;
            }

            private static void ValidateExpectedCount(long expectedCount, int maximumCount)
            {
                if (expectedCount < 0 || expectedCount > maximumCount || expectedCount > int.MaxValue)
                {
                    throw new InvalidDataException(string.Format(
                        "The decoded audio exceeds the {0}-minute duration or in-memory sample limit.",
                        MaximumDecodedDurationSeconds / 60));
                }
            }
        }
    }
}
