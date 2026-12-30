using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>One attack of a melee weapon's combo.</summary>
    [Serializable]
    public struct SwingStep
    {
        [Tooltip("Name shown in tuning and tests, such as \"Overhead\".")]
        public string Name;
        [Tooltip("The path the blade takes: slash, diagonal, overhead, thrust or low sweep.")]
        public SwingPath Path;
        [Min(0f)] public float Damage;
        [Tooltip("Seconds from input to the blade becoming dangerous.")]
        [Min(0f)] public float Windup;
        [Tooltip("Seconds the blade travels its path and can hit.")]
        [Min(0.01f)] public float Active;
        [Tooltip("Seconds after the active window before the next action (combo can cancel after RecoveryCancelPoint).")]
        [Min(0f)] public float Recovery;
        [Tooltip("Unused for the player since the drawn weapon is the hitbox (its model sets the reach); kept so old assets load.")]
        [Min(0.5f)] public float Reach;
        [Tooltip("Unused since attacks trace their blade; kept so old assets load.")]
        [Range(10f, 360f)] public float ArcDegrees;
        [Tooltip("Unused since attacks trace their blade (+1 right-to-left, -1 left-to-right, 0 overhead).")]
        [Range(-1, 1)] public int Direction;
        [Tooltip("Times this attack can hit the same target (a double thrust is 2; the second lands in the second half). 0 counts as 1.")]
        [Min(0)] public int Hits;
    }

    /// <summary>
    /// A melee weapon (every class's, despite the name): its combo of attacks, how long its blade
    /// is, and what it does beyond plain damage. See design/combat-movesets.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Melee Weapon Config", fileName = "LongswordConfig")]
    public sealed class LongswordConfig : ScriptableObject
    {
        [Tooltip("Shown in the stash and shop.")]
        public string DisplayName = "Longsword";

        public SwingStep[] Steps =
        {
            new SwingStep { Name = "Diagonal", Path = SwingPath.DiagonalRightToLeft, Damage = 22f, Windup = 0.35f, Active = 0.18f, Recovery = 0.35f, Reach = 2.4f },
            new SwingStep { Name = "Diagonal back", Path = SwingPath.DiagonalLeftToRight, Damage = 24f, Windup = 0.3f, Active = 0.18f, Recovery = 0.35f, Reach = 2.4f },
            new SwingStep { Name = "Overhead", Path = SwingPath.Overhead, Damage = 36f, Windup = 0.55f, Active = 0.2f, Recovery = 0.5f, Reach = 2.5f },
        };

        [Header("Blade")]
        [Tooltip("Unused since the drawn weapon is the hitbox; kept so old assets load.")]
        [Min(0f)] public float Grip = 0.5f;
        [Tooltip("Half the blade's thickness for hits, metres.")]
        [Min(0.005f)] public float BladeRadius = 0.05f;
        [Tooltip("How many bodies one attack can cut through (a greatsword's wide slash: 2).")]
        [Min(1)] public int Cleave = 1;
        [Tooltip("Share of a target's armour that counts against this weapon (a mace: 0.5).")]
        [Range(0f, 1f)] public float ArmorCounts = 1f;
        [Tooltip("Mana given back for each hit (the ritual dagger).")]
        [Min(0f)] public float ManaPerHit;
        [Tooltip("Extra stagger power on top of the damage (blunt weapons).")]
        [Min(0f)] public float StaggerBonus;

        [Header("Weight of a blow")]
        [Tooltip("Seconds that a blade hangs in what it hits before it runs on. The blow as a whole takes no longer for it: it recovers sooner by as much.")]
        [Min(0f)] public float HitPause = 0.05f;

        [Header("Sweet spot (see SweetSpot.Multiplier)")]
        [Tooltip("Share of the blade, from the hilt, before hits do full damage (a spear: most of it is shaft; a dagger: 0).")]
        [Range(0f, 1f)] public float SweetSpotStart;
        [Tooltip("Damage of a hit right at the hilt, as a share of full; it rises to full at SweetSpotStart.")]
        [Range(0f, 1f)] public float HiltDamage = 1f;

        [Header("Weight")]
        [Tooltip("Move speed while this weapon is out (1 = normal; a greatsword is slower).")]
        [Range(0.3f, 1.2f)] public float HeldMoveSpeed = 1f;
        [Tooltip("Move speed while swinging, on top of the fighter's own swing slowdown (heavy weapons lower).")]
        [Range(0.1f, 1.2f)] public float SwingMoveSpeed = 1f;
        [HideInInspector] public bool FeelSet;   // the editor fill wrote the sweet spot and weight once

        [Header("Second action (RMB)")]
        [Tooltip("RMB raises a shield: blocks everything in front with little chip damage.")]
        public bool Shield;
        [Tooltip("Multiplies block chip damage (a greatsword blocks worse: 1.6).")]
        [Min(0f)] public float BlockChip = 1f;
        [Tooltip("The attack LMB makes while the shield is up.")]
        public SwingStep ShieldBash = new SwingStep { Name = "Shield bash", Path = SwingPath.Thrust, Damage = 8f, Windup = 0.25f, Active = 0.12f, Recovery = 0.4f, Reach = 1.6f };
        [Tooltip("Seconds a shield bash staggers what it hits.")]
        [Min(0f)] public float BashStagger = 0.8f;
        [Tooltip("Move speed while blocking or holding the shield up (1 = normal).")]
        [Range(0.1f, 1f)] public float BlockMoveSpeed = 1f;

        [Tooltip("Seconds after a swing ends during which LMB continues the combo.")]
        [Min(0f)] public float ComboWindow = 0.5f;
        [Tooltip("Seconds an early LMB press is remembered.")]
        [Min(0f)] public float InputBufferTime = 0.3f;
        [Tooltip("Fraction of Recovery after which a buffered LMB chains into the next swing.")]
        [Range(0f, 1f)] public float RecoveryCancelPoint = 0.4f;
    }
}
