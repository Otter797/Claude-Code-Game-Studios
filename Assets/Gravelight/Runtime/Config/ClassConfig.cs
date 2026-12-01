using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Placeholder first-person weapon shape (until the real models arrive).</summary>
    [Serializable]
    public struct WeaponVisual
    {
        [Tooltip("Blade or shaft length, metres.")]
        [Min(0.05f)] public float BladeLength;
        [Min(0.005f)] public float BladeWidth;
        [Min(0.005f)] public float BladeThickness;
        [Min(0.02f)] public float GripLength;
        public bool Crossguard;
        public Color Tint;
    }

    /// <summary>
    /// One playable class: its weapon, its resource and the skills it takes into a raid by default.
    /// The kit itself (which skills and perks belong to it) is fixed in <see cref="ClassKits"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Class Config", fileName = "ClassConfig")]
    public sealed class ClassConfig : ScriptableObject
    {
        public PlayerClass Class = PlayerClass.Fighter;
        public string DisplayName = "Fighter";
        [Tooltip("Shown on the stash screen.")]
        [TextArea] public string Summary = "";
        [Tooltip("Off until the class's weapon is built; the stash shows it as coming.")]
        public bool Playable = true;

        [Header("Weapon")]
        [Tooltip("Melee combo tuning (the longsword config type is used for every melee weapon).")]
        public LongswordConfig Weapon;
        [Tooltip("Stash item taken into the raid as this class's weapon.")]
        public string WeaponItemId = "longsword";
        [Tooltip("How many of this weapon a new stash holds.")]
        [Min(0)] public int StarterWeapons = 3;
        public WeaponVisual Visual = new WeaponVisual
        {
            BladeLength = 1.05f, BladeWidth = 0.055f, BladeThickness = 0.012f, GripLength = 0.2f, Crossguard = true,
            Tint = new Color(0.75f, 0.76f, 0.8f),
        };

        [Tooltip("A bow class shoots instead of swinging: LMB draws, RMB aims (no block). Null = melee.")]
        public BowConfig Bow;
        [Tooltip("Gear this class also takes into a raid (arrows).")]
        public ItemCount[] ExtraLoadout = new ItemCount[0];
        [Tooltip("Extra items a new stash holds for this class (arrows).")]
        public ItemCount[] StarterExtras = new ItemCount[0];

        [Header("Mana (wizard)")]
        public bool UsesMana;
        [Min(1f)] public float MaxMana = 100f;
        [Min(0f)] public float ManaRegenPerSecond = 8f;
        [Min(0f)] public float ManaRegenDelay = 1.2f;

        [Header("Skills")]
        [Tooltip("Skills equipped by default, in slot order (Q, E). Only built skills are equipped.")]
        public SkillId[] DefaultSkills = new SkillId[0];
        [Tooltip("Perks equipped by default. Only built perks are equipped.")]
        public PerkId[] DefaultPerks = new PerkId[0];
    }
}
