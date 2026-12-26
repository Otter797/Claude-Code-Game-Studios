using System;

namespace Gravelight.Core
{
    /// <summary>
    /// The Overwhelmed rule from the game brief: 1-3 engaged enemies is a fair fight;
    /// when the Threshold-th enemy (default 4) engages, blocking stops being safe:
    /// blocked hits let through ChipMultiplierWhenOverwhelmed (default 3) times the usual chip,
    /// and every blocked hit staggers the player.
    /// </summary>
    public sealed class OverwhelmedRule
    {
        /// <summary>Creates the rule from OverwhelmedConfig values.</summary>
        /// <param name="threshold">Engaged enemies at which the player is Overwhelmed. Values below 1 disable the rule.</param>
        /// <param name="chipMultiplier">Block chip multiplier while Overwhelmed (above 1 = more damage through the guard).</param>
        /// <param name="blockStaggers">True when blocked hits stagger the player while Overwhelmed.</param>
        public OverwhelmedRule(int threshold, float chipMultiplier, bool blockStaggers = true)
        {
            Threshold = threshold;
            ChipMultiplierWhenOverwhelmed = Math.Max(0f, chipMultiplier);
            BlockStaggersWhenOverwhelmed = blockStaggers;
        }

        /// <summary>Engaged enemies at which the player becomes Overwhelmed.</summary>
        public int Threshold { get; }
        /// <summary>Chip multiplier applied to blocked hits while Overwhelmed.</summary>
        public float ChipMultiplierWhenOverwhelmed { get; }
        /// <summary>True when blocked hits stagger while Overwhelmed.</summary>
        public bool BlockStaggersWhenOverwhelmed { get; }

        /// <summary>True when <paramref name="engagedCount"/> reaches the threshold.</summary>
        public bool IsOverwhelmed(int engagedCount) => Threshold > 0 && engagedCount >= Threshold;

        /// <summary>Block chip multiplier for this engaged count (1 when not Overwhelmed).</summary>
        public float ChipMultiplier(int engagedCount) =>
            IsOverwhelmed(engagedCount) ? ChipMultiplierWhenOverwhelmed : 1f;

        /// <summary>True when a blocked hit staggers at this engaged count.</summary>
        public bool BlockStaggers(int engagedCount) => IsOverwhelmed(engagedCount) && BlockStaggersWhenOverwhelmed;
    }
}
