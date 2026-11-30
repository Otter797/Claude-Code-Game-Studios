using System;

namespace Gravelight.Core
{
    /// <summary>Hit points for the player and enemies. Pure C# for EditMode tests.</summary>
    public sealed class HealthModel
    {
        /// <summary>Creates a full health pool.</summary>
        public HealthModel(float max)
        {
            if (max <= 0f) throw new ArgumentOutOfRangeException(nameof(max), "Max health must be above zero.");
            Max = max;
            Current = max;
        }

        /// <summary>Raised once, on the hit that takes health to zero.</summary>
        public event Action OnDied;

        /// <summary>Maximum health.</summary>
        public float Max { get; }

        /// <summary>Current health, between 0 and <see cref="Max"/>.</summary>
        public float Current { get; private set; }

        /// <summary>Current / Max, for HUD bars.</summary>
        public float Normalized => Current / Max;

        /// <summary>True once health has reached zero.</summary>
        public bool IsDead => Current <= 0f;

        /// <summary>
        /// Applies damage. Negative damage is ignored; damage to the dead is ignored.
        /// </summary>
        /// <returns>The health actually removed.</returns>
        public float TakeDamage(float amount)
        {
            if (amount <= 0f || IsDead) return 0f;
            float applied = Math.Min(Current, amount);
            Current -= applied;
            if (IsDead) OnDied?.Invoke();
            return applied;
        }

        /// <summary>Restores health up to Max. Does nothing once dead.</summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || IsDead) return;
            Current = Math.Min(Max, Current + amount);
        }
    }
}
