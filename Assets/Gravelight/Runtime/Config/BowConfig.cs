using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>How a ranged weapon shoots.</summary>
    public enum RangedMode
    {
        /// <summary>Hold to draw, release to loose (the longbow).</summary>
        Draw,
        /// <summary>Fires at full power at once, then reloads (crossbows).</summary>
        Instant,
        /// <summary>Throws from a few carried that can be picked back up (throwing knives).</summary>
        Thrown,
        /// <summary>Costs mana instead of ammunition (wand, spell orb).</summary>
        Magic,
    }

    /// <summary>
    /// Tuning for a ranged weapon: a bow (hold to draw, release to loose), a crossbow (fire, then
    /// reload), thrown knives, or a wand or orb that spends mana. See design/combat-movesets.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Ranged Weapon Config", fileName = "BowConfig")]
    public sealed class BowConfig : ScriptableObject
    {
        [Tooltip("How it shoots. Draw uses the draw settings; the others shoot at MaxSpeed and MaxDamage.")]
        public RangedMode Mode = RangedMode.Draw;

        [Header("Instant, thrown and magic")]
        [Tooltip("Seconds of reload after each shot (crossbows); 0 = none.")]
        [Min(0f)] public float ReloadTime;
        [Tooltip("Move speed while reloading (a crossbow: walk only).")]
        [Range(0.1f, 1f)] public float ReloadMoveMultiplier = 1f;
        [Tooltip("Shortest time between shots, seconds.")]
        [Min(0f)] public float FireInterval = 0.25f;
        [Tooltip("Thrown: how many are carried at once.")]
        [Min(1)] public int Carried = 6;
        [Tooltip("Magic: mana per shot.")]
        [Min(0f)] public float ManaCost;
        [Tooltip("Burst radius on impact, metres; 0 = no burst (the spell orb: 1.5).")]
        [Min(0f)] public float BurstRadius;
        [Tooltip("Size of the projectile, metres (an arrow's thickness, an orb's diameter).")]
        [Min(0.01f)] public float ProjectileSize = 0.03f;
        [Tooltip("Projectile length, metres (round projectiles use their size).")]
        [Min(0.01f)] public float ProjectileLength = 0.75f;
        [Tooltip("Round projectiles glow and fly as a ball (magic).")]
        public bool RoundProjectile;
        [Tooltip("What flies: a model on its own Z axis, its point ahead (+Z), drawn at the projectile length. Empty = a plain stick.")]
        public GameObject ProjectileModel;
        [Header("Draw")]
        [Tooltip("Seconds from starting the draw to a full draw.")]
        [Min(0.05f)] public float DrawTime = 0.85f;
        [Tooltip("Draw fraction below which releasing does not shoot.")]
        [Range(0f, 1f)] public float MinDraw = 0.25f;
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
        [Tooltip("Seconds an arrow stays in whoever it struck; it goes when their body does.")]
        [Min(0f)] public float BodyLifetime = 60f;
        public Color ArrowColor = new Color(0.45f, 0.35f, 0.22f);

        [Header("Aim (RMB)")]
        [Tooltip("Camera field of view while aiming.")]
        [Range(20f, 90f)] public float AimFieldOfView = 52f;
        [Tooltip("Movement speed multiplier while drawing.")]
        [Range(0.1f, 1f)] public float DrawMoveMultiplier = 0.6f;

        [Header("Ammunition")]
        [Tooltip("Stash item each shot uses up; empty = none (thrown and magic weapons).")]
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
