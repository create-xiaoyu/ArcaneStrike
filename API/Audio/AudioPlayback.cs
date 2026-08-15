using System;
using System.Collections.Generic;
using Exiled.API.Features;
using Exiled.API.Features.Toys;
using MEC;
using UnityEngine;
using VoiceChat.Codec;
using VoiceChat.Codec.Enums;

namespace ArcaneStrike.API.Audio
{
    /// <summary>
    /// Represents one active audio stream and its speaker toy. Control methods must be called on the server's Unity main thread.
    /// </summary>
    public sealed class AudioPlayback : IDisposable
    {
        private const double FrameDuration = (double)AudioManager.FrameSamples / AudioManager.SampleRate;
        private const int MaxPacketsPerUpdate = 25;
        private const int EncodedBufferSize = 512;
        private const float NaturalEndDrainSeconds = 0.25f;

        private readonly DecodedAudio audio;
        private readonly AudioPlaybackOptions options;
        private readonly List<Player> targets;
        private readonly OpusEncoder encoder;
        private readonly float[] pcmBuffer = new float[AudioManager.FrameSamples];
        private readonly byte[] encodedBuffer = new byte[EncodedBufferSize];

        private CoroutineHandle coroutine;
        private int samplePosition;
        private double nextPacketTime;
        private bool isStopping;
        private bool isDisposed;

        internal AudioPlayback(
            Guid id,
            string sourcePath,
            byte controllerId,
            DecodedAudio audio,
            AudioPlaybackOptions options,
            Speaker speaker)
        {
            Id = id;
            SourcePath = sourcePath;
            ControllerId = controllerId;
            this.audio = audio ?? throw new ArgumentNullException(nameof(audio));
            this.options = options ?? throw new ArgumentNullException(nameof(options));
            Speaker = speaker ?? throw new ArgumentNullException(nameof(speaker));
            targets = options.Targets == null ? null : new List<Player>(options.Targets);
            encoder = new OpusEncoder(OpusApplicationType.Audio);
        }

        /// <summary>
        /// Gets the unique identifier of this playback.
        /// </summary>
        public Guid Id { get; private set; }

        /// <summary>
        /// Gets the full path of the source file.
        /// </summary>
        public string SourcePath { get; private set; }

        /// <summary>
        /// Gets the controller identifier shared by the audio messages and speaker toy.
        /// </summary>
        public byte ControllerId { get; private set; }

        /// <summary>
        /// Gets the EXILED speaker used by this playback.
        /// </summary>
        public Speaker Speaker { get; private set; }

        /// <summary>
        /// Gets the decoded duration of the source file.
        /// </summary>
        public TimeSpan Duration
        {
            get { return audio.Duration; }
        }

        /// <summary>
        /// Gets the current playback position.
        /// </summary>
        public TimeSpan Position
        {
            get
            {
                int position = Math.Min(samplePosition, audio.Samples.Length);
                return TimeSpan.FromSeconds((double)position / AudioManager.SampleRate);
            }
        }

        /// <summary>
        /// Gets a value indicating whether this instance is still active.
        /// </summary>
        public bool IsPlaying
        {
            get { return !isDisposed && !isStopping; }
        }

        /// <summary>
        /// Gets a value indicating whether this playback is paused.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        /// Pauses playback without destroying the speaker.
        /// </summary>
        public void Pause()
        {
            ThrowIfDisposed();
            IsPaused = true;
        }

        /// <summary>
        /// Resumes a paused playback.
        /// </summary>
        public void Resume()
        {
            ThrowIfDisposed();
            if (!IsPaused)
                return;

            IsPaused = false;
            nextPacketTime = Time.realtimeSinceStartupAsDouble;
        }

        /// <summary>
        /// Stops playback and releases its speaker and native encoder.
        /// </summary>
        public void Stop()
        {
            if (isDisposed || isStopping)
                return;

            isStopping = true;
            if (coroutine.IsValid)
            {
                Timing.KillCoroutines(coroutine);
                coroutine = default(CoroutineHandle);
            }

            DisposeResources();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Stop();
        }

        internal void Start()
        {
            ThrowIfDisposed();
            nextPacketTime = Time.realtimeSinceStartupAsDouble;
            coroutine = Timing.RunCoroutine(StreamAudio(), Segment.RealtimeUpdate);
            if (!coroutine.IsValid)
                throw new InvalidOperationException("MEC failed to start the audio streaming coroutine.");
        }

        private IEnumerator<float> StreamAudio()
        {
            bool reachedNaturalEnd = false;

            while (!isStopping)
            {
                if (IsPaused)
                {
                    nextPacketTime = Time.realtimeSinceStartupAsDouble;
                    yield return Timing.WaitForOneFrame;
                    continue;
                }

                double now = Time.realtimeSinceStartupAsDouble;
                int packetsSent = 0;

                try
                {
                    while (!isStopping && now + 0.000001d >= nextPacketTime && packetsSent < MaxPacketsPerUpdate)
                    {
                        if (!PrepareNextFrame())
                        {
                            reachedNaturalEnd = true;
                            isStopping = true;
                            break;
                        }

                        int encodedLength = encoder.Encode(pcmBuffer, encodedBuffer, AudioManager.FrameSamples);
                        if (encodedLength <= 0 || encodedLength > encodedBuffer.Length)
                            throw new InvalidOperationException("The Opus encoder returned an invalid packet length.");

                        SendPacket(encodedLength);
                        packetsSent++;
                        nextPacketTime += FrameDuration;
                    }
                }
                catch (Exception exception)
                {
                    try
                    {
                        Log.Error(string.Format(
                            "[ArcaneStrike.Audio] Playback {0} failed: {1}",
                            Id,
                            exception));
                    }
                    catch
                    {
                        // Resource cleanup below must still run if logging is unavailable during shutdown.
                    }

                    isStopping = true;
                }

                if (packetsSent == MaxPacketsPerUpdate && now >= nextPacketTime)
                    nextPacketTime = now + FrameDuration;

                yield return Timing.WaitForOneFrame;
            }

            // Audio messages are buffered and decoded on each client. Keep the speaker alive briefly
            // after the final packet so its queued tail is not cut off by the network destroy message.
            if (reachedNaturalEnd && !isDisposed)
            {
                isStopping = false;
                yield return Timing.WaitForSeconds(NaturalEndDrainSeconds);
                isStopping = true;
            }

            DisposeResources();
        }

        private bool PrepareNextFrame()
        {
            Array.Clear(pcmBuffer, 0, pcmBuffer.Length);
            int written = 0;

            while (written < pcmBuffer.Length)
            {
                if (samplePosition >= audio.Samples.Length)
                {
                    if (!options.Loop)
                        break;

                    samplePosition = 0;
                }

                int available = audio.Samples.Length - samplePosition;
                int count = Math.Min(pcmBuffer.Length - written, available);
                Array.Copy(audio.Samples, samplePosition, pcmBuffer, written, count);
                samplePosition += count;
                written += count;
            }

            return written > 0;
        }

        private void SendPacket(int encodedLength)
        {
            if (targets == null)
            {
                Speaker.Play(encodedBuffer, encodedLength, null);
                return;
            }

            for (int i = targets.Count - 1; i >= 0; i--)
            {
                Player target = targets[i];
                try
                {
                    if (target == null || !target.IsConnected || target.Connection == null || !target.Connection.isReady)
                    {
                        targets.RemoveAt(i);
                        continue;
                    }

                    Speaker.Play(encodedBuffer, encodedLength, new[] { target });
                }
                catch (Exception exception)
                {
                    targets.RemoveAt(i);
                    try
                    {
                        Log.Debug(string.Format(
                            "[ArcaneStrike.Audio] Removed an unavailable target at index {0}: {1}",
                            i,
                            exception.Message));
                    }
                    catch
                    {
                        // A disconnected target must not terminate playback or cleanup.
                    }
                }
            }
        }

        private void DisposeResources()
        {
            if (isDisposed)
                return;

            isDisposed = true;
            isStopping = true;
            IsPaused = false;

            try
            {
                if (Speaker != null && Speaker.AdminToyBase != null)
                    Speaker.Destroy();
            }
            catch (Exception exception)
            {
                TryLogCleanupError("Failed to destroy the speaker", exception);
            }
            finally
            {
                Speaker = null;
                try
                {
                    encoder.Dispose();
                }
                catch (Exception exception)
                {
                    TryLogCleanupError("Failed to dispose the Opus encoder", exception);
                }

                AudioManager.OnPlaybackStopped(this);
            }
        }

        private void ThrowIfDisposed()
        {
            if (isDisposed || isStopping)
                throw new ObjectDisposedException(nameof(AudioPlayback));
        }

        private static void TryLogCleanupError(string message, Exception exception)
        {
            try
            {
                Log.Error(string.Format("[ArcaneStrike.Audio] {0}: {1}", message, exception));
            }
            catch
            {
                // Cleanup paths must never fail only because the logger is already unavailable.
            }
        }
    }
}
