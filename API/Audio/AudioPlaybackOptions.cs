using System.Collections.Generic;
using Exiled.API.Features;
using UnityEngine;

namespace ArcaneStrike.API.Audio
{
    /// <summary>
    /// Controls how an audio file is played through an EXILED speaker toy.
    /// </summary>
    public sealed class AudioPlaybackOptions
    {
        /// <summary>
        /// Gets or sets the speaker's world position.
        /// </summary>
        public Vector3 Position { get; set; } = Vector3.zero;

        /// <summary>
        /// Gets or sets the speaker volume. Values above one amplify the sound.
        /// </summary>
        public float Volume { get; set; } = 1f;

        /// <summary>
        /// Gets or sets a value indicating whether the sound uses three-dimensional attenuation.
        /// </summary>
        public bool IsSpatial { get; set; } = false;

        /// <summary>
        /// Gets or sets the distance within which the sound is played at full volume.
        /// </summary>
        public float MinDistance { get; set; } = 1f;

        /// <summary>
        /// Gets or sets the maximum audible distance. This still applies to non-spatial audio.
        /// </summary>
        public float MaxDistance { get; set; } = 5000f;

        /// <summary>
        /// Gets or sets a value indicating whether playback restarts after reaching the end.
        /// </summary>
        public bool Loop { get; set; } = false;

        /// <summary>
        /// Gets or sets the players that receive the audio. A null value means all current players.
        /// </summary>
        public IEnumerable<Player> Targets { get; set; }

        internal AudioPlaybackOptions Clone()
        {
            return new AudioPlaybackOptions
            {
                Position = Position,
                Volume = Volume,
                IsSpatial = IsSpatial,
                MinDistance = MinDistance,
                MaxDistance = MaxDistance,
                Loop = Loop,
                Targets = Targets == null ? null : new List<Player>(Targets),
            };
        }

        internal void Validate()
        {
            if (!IsFinite(Position.x) || !IsFinite(Position.y) || !IsFinite(Position.z))
            {
                throw new System.ArgumentOutOfRangeException(nameof(Position), "Speaker position must contain finite values.");
            }

            if (!IsFinite(Volume) || Volume < 0f)
            {
                throw new System.ArgumentOutOfRangeException(nameof(Volume), "Volume must be finite and non-negative.");
            }

            if (!IsFinite(MinDistance) || MinDistance < 0f)
            {
                throw new System.ArgumentOutOfRangeException(nameof(MinDistance), "Minimum distance must be finite and non-negative.");
            }

            if (!IsFinite(MaxDistance) || MaxDistance <= 0f || MaxDistance < MinDistance)
            {
                throw new System.ArgumentOutOfRangeException(nameof(MaxDistance), "Maximum distance must be finite, positive, and at least the minimum distance.");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
