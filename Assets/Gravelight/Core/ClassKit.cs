using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>The four playable classes (brief Reference A).</summary>
    public enum PlayerClass
    {
        Fighter,
        Ranger,
        Rogue,
        Wizard,
    }

    /// <summary>Every class skill in the brief. A class may take two of its own into a raid.</summary>
    public enum SkillId
    {
        None,
        // Fighter
        ShieldBash, WhirlwindCleave, Charge, IronStance, BattleCry,
        // Ranger
        Volley, HuntersMark, SnareTrap, WolfCompanion, Disengage,
        // Rogue
        Vanish, Shadowstep, SmokeBomb, PoisonedBlades, Caltrops,
        // Wizard
        Blink, Fireball, FrostNova, ChainLightning, ArcaneWard,
    }

    /// <summary>Every class perk in the brief. A class may take two of its own into a raid.</summary>
    public enum PerkId
    {
        None,
        // Fighter
        SecondWind, HeavyHitter, ThickHide, Relentless, Bulwark,
        // Ranger
        EagleEye, Scavenger, Tracker, LightStep, SteadyAim,
        // Rogue
        Backstab, Ambusher, LightFingers, FleetFoot, EscapeArtist,
        // Wizard
        ManaFont, ElementalAttunement, ArcaneSight, SpellEcho, BloodMagic,
    }

    /// <summary>Which skills and perks belong to which class.</summary>
    public static class ClassKits
    {
        private static readonly SkillId[][] Skills =
        {
            new[] { SkillId.ShieldBash, SkillId.WhirlwindCleave, SkillId.Charge, SkillId.IronStance, SkillId.BattleCry },
            new[] { SkillId.Volley, SkillId.HuntersMark, SkillId.SnareTrap, SkillId.WolfCompanion, SkillId.Disengage },
            new[] { SkillId.Vanish, SkillId.Shadowstep, SkillId.SmokeBomb, SkillId.PoisonedBlades, SkillId.Caltrops },
            new[] { SkillId.Blink, SkillId.Fireball, SkillId.FrostNova, SkillId.ChainLightning, SkillId.ArcaneWard },
        };

        private static readonly PerkId[][] Perks =
        {
            new[] { PerkId.SecondWind, PerkId.HeavyHitter, PerkId.ThickHide, PerkId.Relentless, PerkId.Bulwark },
            new[] { PerkId.EagleEye, PerkId.Scavenger, PerkId.Tracker, PerkId.LightStep, PerkId.SteadyAim },
            new[] { PerkId.Backstab, PerkId.Ambusher, PerkId.LightFingers, PerkId.FleetFoot, PerkId.EscapeArtist },
            new[] { PerkId.ManaFont, PerkId.ElementalAttunement, PerkId.ArcaneSight, PerkId.SpellEcho, PerkId.BloodMagic },
        };

        /// <summary>The five skills of <paramref name="playerClass"/>.</summary>
        public static IReadOnlyList<SkillId> SkillsOf(PlayerClass playerClass) => Skills[(int)playerClass];

        /// <summary>The five perks of <paramref name="playerClass"/>.</summary>
        public static IReadOnlyList<PerkId> PerksOf(PlayerClass playerClass) => Perks[(int)playerClass];

        /// <summary>True when <paramref name="skill"/> belongs to <paramref name="playerClass"/>.</summary>
        public static bool Owns(PlayerClass playerClass, SkillId skill) => Array.IndexOf(Skills[(int)playerClass], skill) >= 0;

        /// <summary>True when <paramref name="perk"/> belongs to <paramref name="playerClass"/>.</summary>
        public static bool Owns(PlayerClass playerClass, PerkId perk) => Array.IndexOf(Perks[(int)playerClass], perk) >= 0;

        /// <summary>Spaced display name, e.g. HuntersMark → "Hunters Mark".</summary>
        public static string DisplayName(SkillId skill) => Spaced(skill.ToString());

        /// <summary>Spaced display name of a perk.</summary>
        public static string DisplayName(PerkId perk) => Spaced(perk.ToString());

        private static string Spaced(string s)
        {
            var chars = new System.Text.StringBuilder(s.Length + 4);
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && char.IsUpper(s[i])) chars.Append(' ');
                chars.Append(s[i]);
            }
            return chars.ToString();
        }
    }

    /// <summary>The brief's loadout rule: two skills (and two perks) per raid, only from your own class.</summary>
    public static class LoadoutRules
    {
        /// <summary>Skills a class takes into a raid.</summary>
        public const int MaxSkills = 2;
        /// <summary>Perks a class takes into a raid.</summary>
        public const int MaxPerks = 2;

        /// <summary>
        /// The skills actually equipped from <paramref name="wanted"/>: in order, without duplicates
        /// or <see cref="SkillId.None"/>, only the class's own, only ones <paramref name="isUsable"/>
        /// allows (built and unlocked), at most <see cref="MaxSkills"/>.
        /// </summary>
        public static List<SkillId> EquipSkills(PlayerClass playerClass, IEnumerable<SkillId> wanted, Func<SkillId, bool> isUsable = null)
        {
            var result = new List<SkillId>(MaxSkills);
            if (wanted == null) return result;
            foreach (SkillId skill in wanted)
            {
                if (result.Count >= MaxSkills) break;
                if (skill == SkillId.None || result.Contains(skill)) continue;
                if (!ClassKits.Owns(playerClass, skill)) continue;
                if (isUsable != null && !isUsable(skill)) continue;
                result.Add(skill);
            }
            return result;
        }
    }
}
