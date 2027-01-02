using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the rogue's Vanish.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Vanish Config", fileName = "VanishConfig")]
    public sealed class VanishConfig : ScriptableObject
    {
        [Tooltip("Seconds after being revealed before Vanish can be cast again.")]
        [Min(0f)] public float Cooldown = 20f;
        [Tooltip("Colour of the screen-edge tint while invisible.")]
        public Color ScreenTint = new Color(0.085f, 0.13f, 0.235f, 0.45f);
        [Tooltip("How much of the screen, from the centre out, stays clear of the tint (0 = tint fades from the centre, 1 = no tint).")]
        [Range(0f, 0.95f)] public float ScreenTintClear = 0.62f;
    }
}
