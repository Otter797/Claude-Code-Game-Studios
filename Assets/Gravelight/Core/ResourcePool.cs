using System;

namespace Gravelight.Core
{
    /// <summary>
    /// A regenerating resource pool (the Wizard's mana). Pure C# (no UnityEngine) so EditMode tests
    /// can drive it directly.
    /// Rules:
    /// - <see cref="TrySpend"/> only succeeds when the pool holds the whole cost (never overdraws).
    /// - Any spend or drain restarts the regeneration delay.
    /// - After the delay, the pool regenerates at RegenPerSecond up to <see cref="Max"/>.
    /// </summary>
    public sealed class ResourcePool
    {
        private readonly float _regenPerSecond;
        private readonly float _regenDelay;
        private float _timeSinceSpend;

        /// <summary>Creates a full pool.</summary>
        /// <param name="max">Maximum amount, must be above zero.</param>
        /// <param name="regenPerSecond">Amount regained per second after the delay.</param>
        /// <param name="regenDelay">Seconds after the last spend before regeneration starts.</param>
        public ResourcePool(float max, float regenPerSecond, float regenDelay)
        {
            if (max <= 0f) throw new ArgumentOutOfRangeException(nameof(max), "Max must be above zero.");
            Max = max;
            Current = max;
            _regenPerSecond = Math.Max(0f, regenPerSecond);
            _regenDelay = Math.Max(0f, regenDelay);
            _timeSinceSpend = _regenDelay;
        }

        /// <summary>Maximum amount.</summary>
        public float Max { get; }

        /// <summary>Current amount, between 0 and <see cref="Max"/>.</summary>
        public float Current { get; private set; }

        /// <summary>Current / Max, for HUD bars.</summary>
        public float Normalized => Current / Max;

        /// <summary>
        /// Spends <paramref name="cost"/> only when the pool holds all of it (mana never overdraws).
        /// </summary>
        /// <returns>False, with no change, when the pool holds less than the cost.</returns>
        public bool TrySpend(float cost)
        {
            if (cost < 0f || Current < cost) return false;
            Drain(cost);
            return true;
        }

        /// <summary>Removes an amount unconditionally, clamping at zero. Restarts the regeneration delay.</summary>
        public void Drain(float amount)
        {
            if (amount <= 0f) return;
            Current = Math.Max(0f, Current - amount);
            _timeSinceSpend = 0f;
        }

        /// <summary>Advances time. Regenerates once the delay since the last spend has passed.</summary>
        /// <param name="deltaTime">Seconds since the last tick.</param>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            _timeSinceSpend += deltaTime;
            if (_timeSinceSpend < _regenDelay) return;
            Current = Math.Min(Max, Current + _regenPerSecond * deltaTime);
        }

        /// <summary>Adds <paramref name="amount"/> back, up to the maximum (does not touch the regen delay).</summary>
        public void Restore(float amount)
        {
            if (amount > 0f) Current = Math.Min(Max, Current + amount);
        }

        /// <summary>Refills the pool and clears the delay.</summary>
        public void Refill()
        {
            Current = Max;
            _timeSinceSpend = _regenDelay;
        }
    }
}
