using Gravelight.Core;

namespace Gravelight.UI
{
    /// <summary>
    /// One-line descriptions of skills and perks for the stash screen.
    /// English only for now: these move into the localization tables when localization is set up.
    /// </summary>
    public static class KitText
    {
        /// <summary>Short description of a skill.</summary>
        public static string Describe(SkillId skill)
        {
            switch (skill)
            {
                case SkillId.ShieldBash: return "Shove what is in front; it reels for longer.";
                case SkillId.WhirlwindCleave: return "Spin and hit everything around you.";
                case SkillId.Charge: return "Rush forward; knock down the first enemy hit.";
                case SkillId.IronStance: return "3 s: block every hit, reflect some damage.";
                case SkillId.BattleCry: return "Badly hurt enemies nearby flee.";
                case SkillId.Volley: return "Arrow rain on an area.";
                case SkillId.HuntersMark: return "Marked enemy takes more damage, seen through walls.";
                case SkillId.SnareTrap: return "A trap that roots an enemy.";
                case SkillId.WolfCompanion: return "A wolf fights beside you.";
                case SkillId.Disengage: return "Leap back and fire.";
                case SkillId.Vanish: return "Unseen with no time limit until you strike or loot.";
                case SkillId.Shadowstep: return "Teleport behind a target.";
                case SkillId.SmokeBomb: return "Blind everything in an area.";
                case SkillId.PoisonedBlades: return "Hits poison over time.";
                case SkillId.Caltrops: return "Slow anyone who follows you.";
                case SkillId.Blink: return "Teleport up to 8 m where you look.";
                case SkillId.Fireball: return "A fireball that bursts on impact.";
                case SkillId.FrostNova: return "Freeze everything next to you.";
                case SkillId.ChainLightning: return "Lightning jumps between up to 3 enemies.";
                case SkillId.ArcaneWard: return "A shield that absorbs damage.";
                default: return "";
            }
        }

        /// <summary>Short description of a perk.</summary>
        public static string Describe(PerkId perk)
        {
            switch (perk)
            {
                case PerkId.SecondWind: return "Once a raid, heal when badly hurt.";
                case PerkId.HeavyHitter: return "Weapon and skills hit harder.";
                case PerkId.ThickHide: return "Take less damage.";
                case PerkId.Relentless: return "Recover from your swings faster.";
                case PerkId.Bulwark: return "Blocked hits let half as much through.";
                case PerkId.EagleEye: return "Longer bow range.";
                case PerkId.Scavenger: return "Find more ammunition and supplies.";
                case PerkId.Tracker: return "See footprints of nearby enemies.";
                case PerkId.LightStep: return "Quieter footsteps.";
                case PerkId.SteadyAim: return "Steadier aim when drawn.";
                case PerkId.Backstab: return "Hits from behind deal much more.";
                case PerkId.Ambusher: return "The strike out of Vanish deals double.";
                case PerkId.LightFingers: return "Lockpicks last longer (pickpocketing later).";
                case PerkId.FleetFoot: return "Move faster.";
                case PerkId.EscapeArtist: return "Move faster while blocking or swinging.";
                case PerkId.ManaFont: return "More mana, faster regeneration.";
                case PerkId.ElementalAttunement: return "Stronger fire, frost and lightning.";
                case PerkId.ArcaneSight: return "See magical traps and hidden things.";
                case PerkId.SpellEcho: return "Spells sometimes cast twice.";
                case PerkId.BloodMagic: return "Short of mana, pay the rest in health.";
                default: return "";
            }
        }
    }
}
