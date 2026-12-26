using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// Tuning for the Overwhelmed rule: when Threshold enemies are engaged at once, blocked hits let
    /// ChipMultiplierWhenOverwhelmed times the usual chip through and stagger the player for BlockStaggerDuration.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Overwhelmed Config", fileName = "OverwhelmedConfig")]
    public sealed class OverwhelmedConfig : ScriptableObject
    {
        [Tooltip("Engaged enemies at which the player is Overwhelmed. The brief: 1-3 is fair, the 4th overwhelms.")]
        [Min(1)] public int Threshold = 4;
        [Tooltip("Block chip damage multiplier while Overwhelmed. 3 = three times as much gets through the guard.")]
        [Min(0f)] public float ChipMultiplierWhenOverwhelmed = 3f;
        [Tooltip("While Overwhelmed, every blocked hit staggers the player for this many seconds (0 = no stagger).")]
        [Min(0f)] public float BlockStaggerDuration = 0.4f;

        /// <summary>Builds the pure rule object from these values.</summary>
        public Core.OverwhelmedRule CreateRule() =>
            new Core.OverwhelmedRule(Threshold, ChipMultiplierWhenOverwhelmed, BlockStaggerDuration > 0f);
    }
}
