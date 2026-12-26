using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>Tuning values of the perks (copied from the PerkConfig asset).</summary>
    public struct PerkTuningValues
    {
        // Fighter
        /// <summary>Heavy Hitter: melee and skill damage multiplier.</summary>
        public float HeavyHitterDamage;
        /// <summary>Thick Hide: damage taken multiplier.</summary>
        public float ThickHideDamageTaken;
        /// <summary>Relentless: weapon swing recovery time multiplier (below 1 = attacks recover faster).</summary>
        public float RelentlessRecovery;
        /// <summary>Bulwark: block chip damage multiplier (below 1 = less gets through the guard).</summary>
        public float BulwarkBlockChip;
        /// <summary>Second Wind: health fraction at or below which it triggers (once per raid).</summary>
        public float SecondWindThreshold;
        /// <summary>Second Wind: fraction of max health restored.</summary>
        public float SecondWindHeal;
        // Rogue
        /// <summary>Backstab: damage multiplier when striking from behind.</summary>
        public float BackstabDamage;
        /// <summary>Backstab: the attacker must be at least this many degrees off the target's facing.</summary>
        public float BackstabMinAngle;
        /// <summary>Ambusher: damage multiplier of the first hit out of Vanish.</summary>
        public float AmbusherDamage;
        /// <summary>Light Fingers: lockpick durability multiplier.</summary>
        public float LightFingersPickDurability;
        /// <summary>Fleet Foot: movement speed multiplier.</summary>
        public float FleetFootSpeed;
        /// <summary>Escape Artist: move speed multiplier while blocking or swinging (footwork).</summary>
        public float EscapeArtistFootwork;
        // Wizard
        /// <summary>Mana Font: max mana and mana regeneration multiplier.</summary>
        public float ManaFontMana;
        /// <summary>Elemental Attunement: spell damage multiplier.</summary>
        public float ElementalAttunementDamage;
        /// <summary>Spell Echo: chance (0-1) a damage spell casts again for free.</summary>
        public float SpellEchoChance;
        /// <summary>Arcane Sight: metres within which enemies show through walls.</summary>
        public float ArcaneSightRange;
        // Ranger
        /// <summary>Eagle Eye: arrow speed multiplier (flatter, further shots).</summary>
        public float EagleEyeArrowSpeed;
        /// <summary>Steady Aim: draw time multiplier.</summary>
        public float SteadyAimDrawTime;
        /// <summary>Light Step: enemy detection radius multiplier against you.</summary>
        public float LightStepDetection;
        /// <summary>Tracker: metres within which enemies show through walls.</summary>
        public float TrackerRange;
        /// <summary>Scavenger: arrows found in each chest.</summary>
        public int ScavengerArrows;
        /// <summary>Scavenger: chest gold multiplier.</summary>
        public float ScavengerGold;

        /// <summary>The values the brief's first build starts from.</summary>
        public static PerkTuningValues Defaults => new PerkTuningValues
        {
            HeavyHitterDamage = 1.2f,
            ThickHideDamageTaken = 0.85f,
            RelentlessRecovery = 0.85f,
            BulwarkBlockChip = 0.5f,
            SecondWindThreshold = 0.25f,
            SecondWindHeal = 0.35f,
            BackstabDamage = 1.6f,
            BackstabMinAngle = 110f,
            AmbusherDamage = 2f,
            LightFingersPickDurability = 1.6f,
            FleetFootSpeed = 1.12f,
            EscapeArtistFootwork = 1.2f,
            ManaFontMana = 1.3f,
            ElementalAttunementDamage = 1.25f,
            SpellEchoChance = 0.25f,
            ArcaneSightRange = 18f,
            EagleEyeArrowSpeed = 1.3f,
            SteadyAimDrawTime = 0.7f,
            LightStepDetection = 0.65f,
            TrackerRange = 25f,
            ScavengerArrows = 6,
            ScavengerGold = 1.15f,
        };
    }

    /// <summary>
    /// What the two equipped perks change, as multipliers (1 = unchanged) and switches.
    /// Pure data so EditMode tests check every perk.
    /// <example><code>
    /// PerkModifiers mods = PerkModifiers.From(new[] { PerkId.ThickHide, PerkId.Relentless }, PerkTuningValues.Defaults);
    /// float taken = damage * mods.DamageTaken;
    /// </code></example>
    /// </summary>
    public struct PerkModifiers
    {
        public float DamageDealt;
        public float DamageTaken;
        /// <summary>Weapon swing recovery time multiplier (Relentless; below 1 = faster).</summary>
        public float SwingRecovery;
        /// <summary>Block chip damage multiplier (Bulwark; below 1 = less through the guard).</summary>
        public float BlockChip;
        public float MoveSpeed;
        /// <summary>Extra move speed multiplier while blocking or swinging (Escape Artist).</summary>
        public float CombatMoveSpeed;
        public float ManaMax;
        public float ManaRegen;
        public float PickDurability;
        /// <summary>Backstab multiplier (1 = no Backstab perk).</summary>
        public float BackstabDamage;
        public float BackstabMinAngle;
        /// <summary>First-hit-out-of-Vanish multiplier (1 = no Ambusher perk).</summary>
        public float AmbushDamage;
        public bool SecondWind;
        public float SecondWindThreshold;
        public float SecondWindHeal;
        /// <summary>Blood Magic: spells short of mana take the rest from health.</summary>
        public bool BloodMagic;
        /// <summary>Spell damage multiplier (Elemental Attunement).</summary>
        public float SpellDamage;
        /// <summary>Chance a damage spell casts again for free (Spell Echo).</summary>
        public float SpellEchoChance;
        /// <summary>Enemies within this range show through walls (Arcane Sight, Tracker); 0 = off.</summary>
        public float ArcaneSightRange;
        /// <summary>Arrow speed multiplier (Eagle Eye).</summary>
        public float ArrowSpeed;
        /// <summary>Bow draw time multiplier (Steady Aim).</summary>
        public float DrawTime;
        /// <summary>Enemy detection radius multiplier against the player (Light Step).</summary>
        public float DetectionRadius;
        /// <summary>Extra arrows from each chest (Scavenger).</summary>
        public int ChestArrows;
        /// <summary>Chest gold multiplier (Scavenger).</summary>
        public float ChestGold;

        /// <summary>No perks.</summary>
        public static PerkModifiers Identity => new PerkModifiers
        {
            DamageDealt = 1f, DamageTaken = 1f, SwingRecovery = 1f, BlockChip = 1f, MoveSpeed = 1f,
            CombatMoveSpeed = 1f, ManaMax = 1f, ManaRegen = 1f, PickDurability = 1f,
            BackstabDamage = 1f, BackstabMinAngle = 180f, AmbushDamage = 1f, SpellDamage = 1f,
            ArrowSpeed = 1f, DrawTime = 1f, DetectionRadius = 1f, ChestGold = 1f,
        };

        /// <summary>Combines the effects of <paramref name="perks"/>.</summary>
        public static PerkModifiers From(IEnumerable<PerkId> perks, PerkTuningValues t)
        {
            PerkModifiers m = Identity;
            if (perks == null) return m;
            foreach (PerkId perk in perks)
            {
                switch (perk)
                {
                    case PerkId.HeavyHitter: m.DamageDealt *= t.HeavyHitterDamage; break;
                    case PerkId.ThickHide: m.DamageTaken *= t.ThickHideDamageTaken; break;
                    case PerkId.Relentless: m.SwingRecovery *= t.RelentlessRecovery; break;
                    case PerkId.Bulwark: m.BlockChip *= t.BulwarkBlockChip; break;
                    case PerkId.SecondWind:
                        m.SecondWind = true;
                        m.SecondWindThreshold = t.SecondWindThreshold;
                        m.SecondWindHeal = t.SecondWindHeal;
                        break;
                    case PerkId.Backstab:
                        m.BackstabDamage = t.BackstabDamage;
                        m.BackstabMinAngle = t.BackstabMinAngle;
                        break;
                    case PerkId.Ambusher: m.AmbushDamage = t.AmbusherDamage; break;
                    case PerkId.LightFingers: m.PickDurability *= t.LightFingersPickDurability; break;
                    case PerkId.FleetFoot: m.MoveSpeed *= t.FleetFootSpeed; break;
                    case PerkId.EscapeArtist: m.CombatMoveSpeed *= t.EscapeArtistFootwork; break;
                    case PerkId.ManaFont:
                        m.ManaMax *= t.ManaFontMana;
                        m.ManaRegen *= t.ManaFontMana;
                        break;
                    case PerkId.BloodMagic: m.BloodMagic = true; break;
                    case PerkId.ElementalAttunement: m.SpellDamage *= t.ElementalAttunementDamage; break;
                    case PerkId.SpellEcho: m.SpellEchoChance = t.SpellEchoChance; break;
                    case PerkId.ArcaneSight: m.ArcaneSightRange = Math.Max(m.ArcaneSightRange, t.ArcaneSightRange); break;
                    case PerkId.EagleEye: m.ArrowSpeed *= t.EagleEyeArrowSpeed; break;
                    case PerkId.SteadyAim: m.DrawTime *= t.SteadyAimDrawTime; break;
                    case PerkId.LightStep: m.DetectionRadius *= t.LightStepDetection; break;
                    case PerkId.Tracker: m.ArcaneSightRange = Math.Max(m.ArcaneSightRange, t.TrackerRange); break;
                    case PerkId.Scavenger:
                        m.ChestArrows += t.ScavengerArrows;
                        m.ChestGold *= t.ScavengerGold;
                        break;
                }
            }
            return m;
        }

        /// <summary>
        /// Backstab multiplier for a strike whose attacker sits <paramref name="angleFromFacing"/> degrees
        /// off the target's forward (180 = directly behind).
        /// </summary>
        public float BackstabFor(float angleFromFacing) =>
            BackstabDamage > 1f && angleFromFacing >= BackstabMinAngle ? BackstabDamage : 1f;
    }

    /// <summary>Second Wind: heals once per raid when health first drops to the threshold.</summary>
    public sealed class SecondWindModel
    {
        /// <summary>True once it has fired this raid.</summary>
        public bool Used { get; private set; }

        /// <summary>The health to restore now (0 when it does not fire).</summary>
        public float Check(PerkModifiers mods, float health, float maxHealth)
        {
            if (Used || !mods.SecondWind || health <= 0f || maxHealth <= 0f) return 0f;
            if (health / maxHealth > mods.SecondWindThreshold) return 0f;
            Used = true;
            return maxHealth * mods.SecondWindHeal;
        }
    }

    /// <summary>
    /// Choosing up to <see cref="Max"/> items (skills or perks) on the stash screen. Picking one more
    /// than the limit drops the oldest; picking a chosen one removes it.
    /// </summary>
    public sealed class LoadoutPicker<T>
    {
        private readonly List<T> _chosen = new List<T>();

        /// <summary>Creates an empty picker.</summary>
        public LoadoutPicker(int max) => Max = Math.Max(1, max);

        /// <summary>Most items that can be chosen.</summary>
        public int Max { get; }
        /// <summary>Chosen items, oldest first (slot order).</summary>
        public IReadOnlyList<T> Chosen => _chosen;

        /// <summary>Chooses or un-chooses <paramref name="item"/>.</summary>
        /// <returns>False, with no change, when <paramref name="isAvailable"/> rejects an unchosen item.</returns>
        public bool Toggle(T item, Func<T, bool> isAvailable = null)
        {
            if (_chosen.Remove(item)) return true;
            if (isAvailable != null && !isAvailable(item)) return false;
            if (_chosen.Count >= Max) _chosen.RemoveAt(0);
            _chosen.Add(item);
            return true;
        }

        /// <summary>Replaces the choice with up to <see cref="Max"/> available, distinct items.</summary>
        public void Set(IEnumerable<T> items, Func<T, bool> isAvailable = null)
        {
            _chosen.Clear();
            if (items == null) return;
            foreach (T item in items)
            {
                if (_chosen.Count >= Max) break;
                if (_chosen.Contains(item) || (isAvailable != null && !isAvailable(item))) continue;
                _chosen.Add(item);
            }
        }
    }
}
