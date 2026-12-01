using System;

namespace Gravelight.Core
{
    /// <summary>
    /// Decides when a footstep sounds: one per stride of ground covered while grounded, never while
    /// airborne, and the first step comes half a stride after starting to move.
    /// <example><code>
    /// var steps = new FootstepCadence(1.9f);
    /// if (steps.Advance(distanceThisFrame, grounded)) PlayStep();
    /// </code></example>
    /// </summary>
    public sealed class FootstepCadence
    {
        private float _travelled;

        /// <summary>Metres between steps.</summary>
        public float Stride { get; set; }

        /// <summary>Creates a cadence with a stride in metres.</summary>
        public FootstepCadence(float stride)
        {
            if (stride <= 0f) throw new ArgumentOutOfRangeException(nameof(stride));
            Stride = stride;
            _travelled = stride * 0.5f;
        }

        /// <summary>Adds ground covered this frame; true when a step should sound now.</summary>
        public bool Advance(float distance, bool grounded)
        {
            if (!grounded || distance <= 0f)
            {
                if (distance <= 0f) _travelled = Stride * 0.5f;   // standing still: next step comes quickly
                return false;
            }
            _travelled += distance;
            if (_travelled < Stride) return false;
            _travelled -= Stride;
            if (_travelled > Stride) _travelled = 0f;   // a teleport is one step, not many
            return true;
        }
    }
}
