using System;

namespace Gravelight.Core
{
    /// <summary>
    /// Stamina pool shared by sprint, dodge, block and attacks.
    /// Pure C# (no UnityEngine) so EditMode tests can drive it directly.
    /// Rules:
    /// - An action may start while any stamina is left (souls-style); the pool
    ///   then clamps at zero instead of going negative.
    /// - Any spend or drain restarts the regeneration delay.
    /// - After the delay, stamina regenerates at RegenPerSecond x the multiplier
    ///   passed to <see cref="Tick"/> (0 while Overwhelmed, see <see cref="OverwhelmedRule"/>).
    /// </summary>
    public sealed class StaminaModel
    {
        private readonly float _regenPerSecond;
        private readonly float _regenDelay;
        private float _timeSinceSpend;

        /// <summary>Creates a full pool.</summary>
        /// <param name="max">Maximum stamina, must be above zero.</param>
        /// <param name="regenPerSecond">Stamina regained per second after the delay.</param>
        /// <param name="regenDelay">Seconds after the last spend before regeneration starts.</param>
        public StaminaModel(float max, float regenPerSecond, float regenDelay)
        {
            if (max <= 0f) throw new ArgumentOutOfRangeException(nameof(max), "Max stamina must be above zero.");
            Max = max;
            Current = max;
            _regenPerSecond = Math.Max(0f, regenPerSecond);
            _regenDelay = Math.Max(0f, regenDelay);
            _timeSinceSpend = _regenDelay;
        }

        /// <summary>Maximum stamina.</summary>
        public float Max { get; }

        /// <summary>Current stamina, between 0 and <see cref="Max"/>.</summary>
        public float Current { get; private set; }

        /// <summary>Current / Max, for HUD bars.</summary>
        public float Normalized => Current / Max;

        /// <summary>True when the pool is empty.</summary>
        public bool IsExhausted => Current <= 0f;

        /// <summary>True when an action costing stamina may start (any stamina left).</summary>
        public bool CanStartAction => Current > 0f;

        /// <summary>
        /// Starts a discrete action (attack, dodge). Succeeds while any stamina is left,
        /// then subtracts <paramref name="cost"/>, clamping at zero.
        /// </summary>
        /// <returns>False, with no change, when the pool is already empty.</returns>
        public bool TrySpend(float cost)
        {
            if (!CanStartAction) return false;
            Drain(cost);
            return true;
        }

        /// <summary>
        /// Spends <paramref name="cost"/> only when the pool holds all of it (spells: mana never overdraws).
        /// </summary>
        /// <returns>False, with no change, when the pool holds less than the cost.</returns>
        public bool TrySpendFull(float cost)
        {
            if (cost < 0f || Current < cost) return false;
            Drain(cost);
            return true;
        }

        /// <summary>
        /// Removes stamina unconditionally (sprinting per frame, blocking a hit), clamping at zero.
        /// Restarts the regeneration delay.
        /// </summary>
        public void Drain(float amount)
        {
            if (amount <= 0f) return;
            Current = Math.Max(0f, Current - amount);
            _timeSinceSpend = 0f;
        }

        /// <summary>
        /// Advances time. Regenerates once the delay since the last spend has passed.
        /// </summary>
        /// <param name="deltaTime">Seconds since the last tick.</param>
        /// <param name="regenMultiplier">1 = normal, 0 = no regeneration (Overwhelmed).</param>
        public void Tick(float deltaTime, float regenMultiplier = 1f)
        {
            if (deltaTime <= 0f) return;
            _timeSinceSpend += deltaTime;
            if (_timeSinceSpend < _regenDelay) return;
            float rate = _regenPerSecond * Math.Max(0f, regenMultiplier);
            Current = Math.Min(Max, Current + rate * deltaTime);
        }

        /// <summary>Refills the pool and clears the delay.</summary>
        public void Refill()
        {
            Current = Max;
            _timeSinceSpend = _regenDelay;
        }
    }
}
