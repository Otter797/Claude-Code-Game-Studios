using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the perks (two are taken into each raid). See <see cref="PerkModifiers"/>.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Perk Config", fileName = "PerkConfig")]
    public sealed class PerkConfig : ScriptableObject
    {
        [Header("Fighter")]
        [Tooltip("Heavy Hitter: weapon and skill damage multiplier.")]
        [Min(1f)] public float HeavyHitterDamage = 1.2f;
        [Tooltip("Thick Hide: damage taken multiplier.")]
        [Range(0.1f, 1f)] public float ThickHideDamageTaken = 0.85f;
        [Tooltip("Relentless: stamina regeneration multiplier.")]
        [Min(1f)] public float RelentlessStaminaRegen = 1.3f;
        [Tooltip("Bulwark: block stamina cost multiplier.")]
        [Range(0.1f, 1f)] public float BulwarkBlockCost = 0.7f;
        [Tooltip("Second Wind: health fraction that triggers it (once per raid).")]
        [Range(0.05f, 0.9f)] public float SecondWindThreshold = 0.25f;
        [Tooltip("Second Wind: fraction of max health restored.")]
        [Range(0.05f, 1f)] public float SecondWindHeal = 0.35f;

        [Header("Rogue")]
        [Tooltip("Backstab: damage multiplier from behind.")]
        [Min(1f)] public float BackstabDamage = 1.6f;
        [Tooltip("Backstab: degrees off the target's facing that count as behind (180 = dead behind).")]
        [Range(90f, 180f)] public float BackstabMinAngle = 110f;
        [Tooltip("Ambusher: damage multiplier of the first hit out of Vanish.")]
        [Min(1f)] public float AmbusherDamage = 2f;
        [Tooltip("Light Fingers: lockpick durability multiplier (pickpocketing comes with step 4).")]
        [Min(1f)] public float LightFingersPickDurability = 1.6f;
        [Tooltip("Fleet Foot: movement speed multiplier.")]
        [Min(1f)] public float FleetFootSpeed = 1.12f;
        [Tooltip("Escape Artist: dodge stamina cost multiplier.")]
        [Range(0.1f, 1f)] public float EscapeArtistDodgeCost = 0.7f;
        [Tooltip("Escape Artist: dodge distance multiplier.")]
        [Min(1f)] public float EscapeArtistDodgeDistance = 1.2f;

        [Header("Wizard")]
        [Tooltip("Mana Font: max mana and mana regeneration multiplier.")]
        [Min(1f)] public float ManaFontMana = 1.3f;
        [Tooltip("Elemental Attunement: spell damage multiplier.")]
        [Min(1f)] public float ElementalAttunementDamage = 1.25f;
        [Tooltip("Spell Echo: chance a damage spell casts again for free.")]
        [Range(0f, 1f)] public float SpellEchoChance = 0.25f;
        [Tooltip("Arcane Sight: enemies within this many metres show through walls.")]
        [Min(1f)] public float ArcaneSightRange = 18f;

        [Header("Ranger")]
        [Tooltip("Eagle Eye: arrow speed multiplier (flatter, further shots).")]
        [Min(1f)] public float EagleEyeArrowSpeed = 1.3f;
        [Tooltip("Steady Aim: bow draw time multiplier.")]
        [Range(0.1f, 1f)] public float SteadyAimDrawTime = 0.7f;
        [Tooltip("Light Step: enemies notice you from this fraction of their usual distance.")]
        [Range(0.1f, 1f)] public float LightStepDetection = 0.65f;
        [Tooltip("Tracker: enemies within this many metres show through walls.")]
        [Min(1f)] public float TrackerRange = 25f;
        [Tooltip("Scavenger: arrows found in each chest.")]
        [Min(0)] public int ScavengerArrows = 6;
        [Tooltip("Scavenger: chest gold multiplier.")]
        [Min(1f)] public float ScavengerGold = 1.15f;

        /// <summary>Copies the values the pure perk rules need.</summary>
        public PerkTuningValues ToValues() => new PerkTuningValues
        {
            HeavyHitterDamage = HeavyHitterDamage,
            ThickHideDamageTaken = ThickHideDamageTaken,
            RelentlessStaminaRegen = RelentlessStaminaRegen,
            BulwarkBlockCost = BulwarkBlockCost,
            SecondWindThreshold = SecondWindThreshold,
            SecondWindHeal = SecondWindHeal,
            BackstabDamage = BackstabDamage,
            BackstabMinAngle = BackstabMinAngle,
            AmbusherDamage = AmbusherDamage,
            LightFingersPickDurability = LightFingersPickDurability,
            FleetFootSpeed = FleetFootSpeed,
            EscapeArtistDodgeCost = EscapeArtistDodgeCost,
            EscapeArtistDodgeDistance = EscapeArtistDodgeDistance,
            ManaFontMana = ManaFontMana,
            ElementalAttunementDamage = ElementalAttunementDamage,
            SpellEchoChance = SpellEchoChance,
            ArcaneSightRange = ArcaneSightRange,
            EagleEyeArrowSpeed = EagleEyeArrowSpeed,
            SteadyAimDrawTime = SteadyAimDrawTime,
            LightStepDetection = LightStepDetection,
            TrackerRange = TrackerRange,
            ScavengerArrows = ScavengerArrows,
            ScavengerGold = ScavengerGold,
        };
    }
}
