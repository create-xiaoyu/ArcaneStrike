using System;

namespace ArcaneStrike.API.Audio
{
    internal sealed class DecodedAudio
    {
        public DecodedAudio(float[] samples)
        {
            Samples = samples ?? throw new ArgumentNullException(nameof(samples));
        }

        public float[] Samples { get; private set; }

        public TimeSpan Duration
        {
            get { return TimeSpan.FromSeconds((double)Samples.Length / AudioManager.SampleRate); }
        }
    }
}
