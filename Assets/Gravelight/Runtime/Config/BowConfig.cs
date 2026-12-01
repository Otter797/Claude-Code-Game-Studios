using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for a bow (the ranger's longbow): hold to draw, release to loose.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Bow Config", fileName = "BowConfig")]
    public sealed class BowConfig : ScriptableObject
    {
        [Header("Draw")]
        [Tooltip("Seconds from starting the draw to a full draw.")]
        [Min(0.05f)] public float DrawTime = 0.85f;
        [Tooltip("Draw fraction below which releasing does not shoot.")]
        [Range(0f, 1f)] public float MinDraw = 0.25f;
        [Tooltip("Stamina per second while holding a full draw.")]
        [Min(0f)] public float HoldStaminaPerSecond = 8f;
        [Tooltip("Seconds after loosing before the next draw can start.")]
        [Min(0f)] public float Recovery = 0.25f;

        [Header("Arrow")]
        [Min(1f)] public float MinSpeed = 22f;
        [Min(1f)] public float MaxSpeed = 55f;
        [Min(0f)] public float MinDamage = 12f;
        [Min(0f)] public float MaxDamage = 40f;
        [Tooltip("Downward pull on arrows, metres per second squared.")]
        [Min(0f)] public float Gravity = 6f;
        [Tooltip("An arrow that hits nothing is gone after this many seconds.")]
        [Min(0.5f)] public float Lifetime = 4f;
        [Tooltip("Seconds an arrow stays stuck in a wall.")]
        [Min(0f)] public float StuckLifetime = 8f;
        public Color ArrowColor = new Color(0.45f, 0.35f, 0.22f);

        [Header("Aim (RMB)")]
        [Tooltip("Camera field of view while aiming.")]
        [Range(20f, 90f)] public float AimFieldOfView = 52f;
        [Tooltip("Movement speed multiplier while drawing.")]
        [Range(0.1f, 1f)] public float DrawMoveMultiplier = 0.6f;

        [Header("Ammunition")]
        [Tooltip("Stash item each shot uses up.")]
        public string ArrowItemId = "arrows";

        /// <summary>Copies the values the pure draw rules need.</summary>
        public BowSettings ToSettings() => new BowSettings
        {
            DrawTime = DrawTime,
            MinDraw = MinDraw,
            MinSpeed = MinSpeed,
            MaxSpeed = MaxSpeed,
            MinDamage = MinDamage,
            MaxDamage = MaxDamage,
        };
    }
}
