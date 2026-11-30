using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// Tuning for the Overwhelmed rule: when Threshold enemies are engaged at once,
    /// stamina regen is multiplied by RegenMultiplier and block stamina cost by GuardCostMultiplier.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Overwhelmed Config", fileName = "OverwhelmedConfig")]
    public sealed class OverwhelmedConfig : ScriptableObject
    {
        [Tooltip("Engaged enemies at which the player is Overwhelmed. The brief: 1-3 is fair, the 4th overwhelms.")]
        [Min(1)] public int Threshold = 4;
        [Tooltip("Stamina regen multiplier while Overwhelmed. 0 = regen stops.")]
        [Min(0f)] public float RegenMultiplier = 0f;
        [Tooltip("Block stamina cost multiplier while Overwhelmed. 2 = guard breaks twice as fast.")]
        [Min(0f)] public float GuardCostMultiplier = 2f;

        /// <summary>Builds the pure rule object from these values.</summary>
        public Core.OverwhelmedRule CreateRule() => new Core.OverwhelmedRule(Threshold, RegenMultiplier, GuardCostMultiplier);
    }
}
