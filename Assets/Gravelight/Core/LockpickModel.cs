using System;

namespace Gravelight.Core
{
    /// <summary>Plain tuning values for one lock (copied from the LockpickConfig asset).</summary>
    public struct LockpickSettings
    {
        /// <summary>The pick sweeps from 0 to this many degrees.</summary>
        public float MaxAngle;
        /// <summary>Within this many degrees of the sweet spot the lock turns fully.</summary>
        public float SweetSpotHalfWidth;
        /// <summary>Degrees past the sweet-spot edge over which the allowed turn falls to zero.</summary>
        public float FalloffRange;
        /// <summary>Largest turn (0..1) allowed just outside the sweet spot.</summary>
        public float MaxPartialTurn;
        /// <summary>Cylinder turn per second while tension is held (1 = full turn).</summary>
        public float TurnSpeed;
        /// <summary>Cylinder spring-back per second when tension is released.</summary>
        public float ReturnSpeed;
        /// <summary>Seconds a pick survives being forced against a stuck cylinder.</summary>
        public float PickDurability;
    }

    /// <summary>What happened during a <see cref="LockpickModel.Tick"/>.</summary>
    public enum LockpickEvent
    {
        None,
        /// <summary>The pick snapped. The caller uses up a lockpick and calls <see cref="LockpickModel.ReplacePick"/>.</summary>
        PickBroke,
        /// <summary>The cylinder turned all the way: the lock is open.</summary>
        Opened,
    }

    /// <summary>
    /// "Find the sweet spot by feel" lockpicking. The player sets the pick angle, then
    /// holds tension to turn the cylinder. The closer the pick is to the hidden sweet
    /// spot, the further the cylinder turns before it sticks; forcing a stuck cylinder
    /// wears the pick until it snaps. Pure C# (no UnityEngine) so EditMode tests drive it.
    /// </summary>
    public sealed class LockpickModel
    {
        private const float PickLockedTurn = 0.01f;
        private readonly LockpickSettings _s;

        /// <summary>Creates a closed lock with a fresh pick at angle 0.</summary>
        /// <param name="settings">Tuning values.</param>
        /// <param name="sweetSpotAngle">Hidden angle that opens the lock (injected so tests are deterministic).</param>
        public LockpickModel(LockpickSettings settings, float sweetSpotAngle)
        {
            if (settings.MaxAngle <= 0f) throw new ArgumentOutOfRangeException(nameof(settings), "MaxAngle must be above zero.");
            if (settings.PickDurability <= 0f) throw new ArgumentOutOfRangeException(nameof(settings), "PickDurability must be above zero.");
            _s = settings;
            SweetSpotAngle = Clamp(sweetSpotAngle, 0f, settings.MaxAngle);
            PickHealth = 1f;
        }

        /// <summary>The hidden angle that opens the lock.</summary>
        public float SweetSpotAngle { get; }
        /// <summary>Current pick angle, 0..MaxAngle.</summary>
        public float PickAngle { get; private set; }
        /// <summary>How far the cylinder has turned, 0..1.</summary>
        public float Turn { get; private set; }
        /// <summary>Remaining pick durability, 1 = new, 0 = snapped.</summary>
        public float PickHealth { get; private set; }
        /// <summary>True while tension is forcing a stuck cylinder (the pick is wearing).</summary>
        public bool IsStraining { get; private set; }
        /// <summary>True once the pick has snapped and not yet been replaced.</summary>
        public bool IsPickBroken { get; private set; }
        /// <summary>True once the lock is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>How far (0..1) the cylinder can turn with the pick at <paramref name="pickAngle"/>.</summary>
        public float AllowedTurn(float pickAngle)
        {
            float distance = Math.Abs(pickAngle - SweetSpotAngle);
            if (distance <= _s.SweetSpotHalfWidth) return 1f;
            if (_s.FalloffRange <= 0f) return 0f;
            float t = 1f - (distance - _s.SweetSpotHalfWidth) / _s.FalloffRange;
            return Clamp(t, 0f, 1f) * Clamp(_s.MaxPartialTurn, 0f, 1f);
        }

        /// <summary>
        /// Moves the pick. Ignored while the cylinder is turned, the pick is broken or the lock is open.
        /// </summary>
        /// <returns>True when the pick moved.</returns>
        public bool SetPickAngle(float angle)
        {
            if (IsOpen || IsPickBroken || Turn > PickLockedTurn) return false;
            PickAngle = Clamp(angle, 0f, _s.MaxAngle);
            return true;
        }

        /// <summary>Advances time with tension held or released.</summary>
        public LockpickEvent Tick(float deltaTime, bool tensionHeld)
        {
            if (deltaTime <= 0f || IsOpen) return LockpickEvent.None;

            if (!tensionHeld || IsPickBroken)
            {
                IsStraining = false;
                Turn = Math.Max(0f, Turn - _s.ReturnSpeed * deltaTime);
                return LockpickEvent.None;
            }

            float allowed = AllowedTurn(PickAngle);
            Turn = Math.Min(allowed, Turn + _s.TurnSpeed * deltaTime);

            if (allowed >= 1f)
            {
                IsStraining = false;
                if (Turn < 1f) return LockpickEvent.None;
                IsOpen = true;
                return LockpickEvent.Opened;
            }

            IsStraining = Turn >= allowed;
            if (!IsStraining) return LockpickEvent.None;

            PickHealth = Math.Max(0f, PickHealth - deltaTime / _s.PickDurability);
            if (PickHealth > 0f) return LockpickEvent.None;

            IsPickBroken = true;
            IsStraining = false;
            Turn = 0f;
            return LockpickEvent.PickBroke;
        }

        /// <summary>Puts a new pick in after one snapped. The pick angle is kept.</summary>
        public void ReplacePick()
        {
            if (IsOpen) return;
            IsPickBroken = false;
            PickHealth = 1f;
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }
}
