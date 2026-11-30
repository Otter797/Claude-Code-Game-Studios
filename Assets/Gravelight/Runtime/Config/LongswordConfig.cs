using System;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>One swing of the longsword combo.</summary>
    [Serializable]
    public struct SwingStep
    {
        [Min(0f)] public float Damage;
        [Min(0f)] public float StaminaCost;
        [Tooltip("Seconds from input to the blade becoming dangerous.")]
        [Min(0f)] public float Windup;
        [Tooltip("Seconds the blade can hit.")]
        [Min(0.01f)] public float Active;
        [Tooltip("Seconds after the active window before the next action (combo can cancel after RecoveryCancelPoint).")]
        [Min(0f)] public float Recovery;
        [Tooltip("Reach from the eye, metres.")]
        [Min(0.5f)] public float Reach;
        [Tooltip("Full horizontal arc the swing covers, degrees.")]
        [Range(10f, 360f)] public float ArcDegrees;
        [Tooltip("+1 swings right-to-left, -1 left-to-right, 0 overhead (visual only).")]
        [Range(-1, 1)] public int Direction;
    }

    /// <summary>Tuning for the fighter's longsword: a 3-hit LMB combo.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Longsword Config", fileName = "LongswordConfig")]
    public sealed class LongswordConfig : ScriptableObject
    {
        public SwingStep[] Steps =
        {
            new SwingStep { Damage = 22f, StaminaCost = 16f, Windup = 0.22f, Active = 0.12f, Recovery = 0.38f, Reach = 2.4f, ArcDegrees = 110f, Direction = 1 },
            new SwingStep { Damage = 24f, StaminaCost = 16f, Windup = 0.20f, Active = 0.12f, Recovery = 0.38f, Reach = 2.4f, ArcDegrees = 110f, Direction = -1 },
            new SwingStep { Damage = 36f, StaminaCost = 26f, Windup = 0.34f, Active = 0.14f, Recovery = 0.60f, Reach = 2.6f, ArcDegrees = 60f, Direction = 0 },
        };

        [Tooltip("Seconds after a swing ends during which LMB continues the combo.")]
        [Min(0f)] public float ComboWindow = 0.5f;
        [Tooltip("Seconds an early LMB press is remembered.")]
        [Min(0f)] public float InputBufferTime = 0.3f;
        [Tooltip("Fraction of Recovery after which a buffered LMB chains into the next swing.")]
        [Range(0f, 1f)] public float RecoveryCancelPoint = 0.4f;
    }
}
