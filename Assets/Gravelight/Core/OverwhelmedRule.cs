using System;

namespace Gravelight.Core
{
    /// <summary>
    /// The Overwhelmed rule from the game brief: 1-3 engaged enemies is a fair fight;
    /// when the Threshold-th enemy (default 4) engages, stamina regeneration stops
    /// (RegenMultiplier, default 0) and guard breaks faster (GuardCostMultiplier, default 2).
    /// </summary>
    public sealed class OverwhelmedRule
    {
        /// <summary>Creates the rule from OverwhelmedConfig values.</summary>
        /// <param name="threshold">Engaged enemies at which the player is Overwhelmed. Values below 1 disable the rule.</param>
        /// <param name="regenMultiplier">Stamina regen multiplier while Overwhelmed (0 = stops).</param>
        /// <param name="guardCostMultiplier">Block stamina cost multiplier while Overwhelmed (above 1 = guard breaks faster).</param>
        public OverwhelmedRule(int threshold, float regenMultiplier, float guardCostMultiplier)
        {
            Threshold = threshold;
            RegenMultiplierWhenOverwhelmed = Math.Max(0f, regenMultiplier);
            GuardCostMultiplierWhenOverwhelmed = Math.Max(0f, guardCostMultiplier);
        }

        /// <summary>Engaged enemies at which the player becomes Overwhelmed.</summary>
        public int Threshold { get; }
        /// <summary>Regen multiplier applied while Overwhelmed.</summary>
        public float RegenMultiplierWhenOverwhelmed { get; }
        /// <summary>Guard cost multiplier applied while Overwhelmed.</summary>
        public float GuardCostMultiplierWhenOverwhelmed { get; }

        /// <summary>True when <paramref name="engagedCount"/> reaches the threshold.</summary>
        public bool IsOverwhelmed(int engagedCount) => Threshold > 0 && engagedCount >= Threshold;

        /// <summary>Stamina regen multiplier for this engaged count (1 when not Overwhelmed).</summary>
        public float RegenMultiplier(int engagedCount) =>
            IsOverwhelmed(engagedCount) ? RegenMultiplierWhenOverwhelmed : 1f;

        /// <summary>Block stamina cost multiplier for this engaged count (1 when not Overwhelmed).</summary>
        public float GuardCostMultiplier(int engagedCount) =>
            IsOverwhelmed(engagedCount) ? GuardCostMultiplierWhenOverwhelmed : 1f;
    }
}
