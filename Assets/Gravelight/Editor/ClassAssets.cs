using System;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Creates (once) the step-3 class assets: the roster, a ClassConfig per class, the dagger and
    /// staff weapon tuning, and the Vanish and Blink configs. Existing assets keep their tuned values.
    /// </summary>
    internal static class ClassAssets
    {
        private const string Dir = "Assets/Gravelight/Config";

        /// <summary>Loads or creates every class asset and puts them on <paramref name="configs"/>.</summary>
        public static void Fill(ref ArenaConfigs configs)
        {
            LongswordConfig longsword = configs.Longsword;
            LongswordConfig daggers = LoadOrCreate<LongswordConfig>("DaggersConfig", d =>
            {
                d.Steps = new[]
                {
                    new SwingStep { Damage = 12f, Windup = 0.12f, Active = 0.10f, Recovery = 0.22f, Reach = 2.0f, ArcDegrees = 80f, Direction = 1 },
                    new SwingStep { Damage = 12f, Windup = 0.11f, Active = 0.10f, Recovery = 0.22f, Reach = 2.0f, ArcDegrees = 80f, Direction = -1 },
                    new SwingStep { Damage = 20f, Windup = 0.20f, Active = 0.12f, Recovery = 0.40f, Reach = 2.15f, ArcDegrees = 50f, Direction = 0 },
                };
                d.ComboWindow = 0.45f;
            });
            LongswordConfig staff = LoadOrCreate<LongswordConfig>("StaffConfig", s =>
            {
                s.Steps = new[]
                {
                    new SwingStep { Damage = 18f, Windup = 0.30f, Active = 0.14f, Recovery = 0.50f, Reach = 2.8f, ArcDegrees = 120f, Direction = 1 },
                    new SwingStep { Damage = 26f, Windup = 0.36f, Active = 0.14f, Recovery = 0.60f, Reach = 2.9f, ArcDegrees = 70f, Direction = 0 },
                };
            });

            ClassConfig fighter = LoadOrCreate<ClassConfig>("FighterClass", c =>
            {
                c.Class = PlayerClass.Fighter;
                c.DisplayName = "Fighter";
                c.Summary = "Longsword and shield work. Shield Bash, Whirlwind Cleave, Charge, Iron Stance, Battle Cry.";
                c.WeaponItemId = "longsword";
                c.DefaultSkills = new[] { SkillId.ShieldBash, SkillId.IronStance };
                c.DefaultPerks = new[] { PerkId.ThickHide, PerkId.Relentless };
            });
            ClassConfig ranger = LoadOrCreate<ClassConfig>("RangerClass", c =>
            {
                c.Class = PlayerClass.Ranger;
                c.DisplayName = "Ranger";
                c.Summary = "Longbow and crossbow (ranged combat not built yet).";
                c.Playable = false;
                c.WeaponItemId = "longbow";
                c.DefaultSkills = new[] { SkillId.Volley, SkillId.Disengage };
            });
            ClassConfig rogue = LoadOrCreate<ClassConfig>("RogueClass", c =>
            {
                c.Class = PlayerClass.Rogue;
                c.DisplayName = "Rogue";
                c.Summary = "Quick daggers. Vanish, Shadowstep, Smoke Bomb, Poisoned Blades, Caltrops.";
                c.WeaponItemId = "daggers";
                c.Visual = new WeaponVisual
                {
                    BladeLength = 0.34f, BladeWidth = 0.04f, BladeThickness = 0.01f, GripLength = 0.12f, Crossguard = true,
                    Tint = new Color(0.55f, 0.57f, 0.62f),
                };
                c.DefaultSkills = new[] { SkillId.Vanish, SkillId.SmokeBomb };
                c.DefaultPerks = new[] { PerkId.Backstab, PerkId.Ambusher };
            });
            ClassConfig wizard = LoadOrCreate<ClassConfig>("WizardClass", c =>
            {
                c.Class = PlayerClass.Wizard;
                c.DisplayName = "Wizard";
                c.Summary = "Staff and mana. Blink, Fireball, Frost Nova, Chain Lightning, Arcane Ward.";
                c.WeaponItemId = "staff";
                c.UsesMana = true;
                c.Visual = new WeaponVisual
                {
                    BladeLength = 1.5f, BladeWidth = 0.045f, BladeThickness = 0.045f, GripLength = 0.35f, Crossguard = false,
                    Tint = new Color(0.36f, 0.26f, 0.17f),
                };
                c.DefaultSkills = new[] { SkillId.Blink, SkillId.Fireball };
                c.DefaultPerks = new[] { PerkId.ManaFont, PerkId.BloodMagic };
            });

            // Weapons are references to other assets: set them every build (keeps working after a rename).
            fighter.Weapon = longsword;
            ranger.Weapon = longsword;
            rogue.Weapon = daggers;
            // The rogue holds the knife from the daggers model (its icon and lobby showcase show the same knife).
            rogue.HeldModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravelight/Models/Items/daggers.glb");
            if (string.IsNullOrEmpty(rogue.HeldParts)) rogue.HeldParts = "_knife";
            // A bigger knife (the old 0.32 m one looked and reached like a penknife).
            if (Mathf.Approximately(rogue.HeldLength, 0.32f)) rogue.HeldLength = 0.46f;
            // Held higher on screen: at the longsword's height only the top of the blade showed.
            if (rogue.Held.Raise <= 0f) rogue.Held.Raise = 0.1f;
            wizard.Weapon = staff;
            // The wizard holds the staff a third of the way up, the ranger the bow at its middle
            // (one-piece models; sizes set once, tuned values are kept afterwards).
            if (wizard.HeldModel == null)
            {
                wizard.HeldLength = 1.5f;
                wizard.HeldGripAt = 0.3f;
            }
            wizard.HeldModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravelight/Models/Items/staff.glb");
            if (ranger.HeldModel == null)
            {
                ranger.HeldLength = 1.4f;
                ranger.HeldGripAt = 0.5f;
            }
            ranger.HeldModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravelight/Models/Items/longbow.glb");
            // The bow was held side-on (string to the left); turned so its belly faces the target
            // and its string is towards you (90 put the belly towards you).
            if (Mathf.Approximately(ranger.HeldYaw, 0f) || Mathf.Approximately(ranger.HeldYaw, 90f)) ranger.HeldYaw = -90f;
            EditorUtility.SetDirty(fighter);
            EditorUtility.SetDirty(ranger);
            EditorUtility.SetDirty(rogue);
            EditorUtility.SetDirty(wizard);

            ClassRoster roster = LoadOrCreate<ClassRoster>("ClassRoster", r => r.DefaultIndex = 0);
            roster.Classes = new[] { fighter, ranger, rogue, wizard };
            EditorUtility.SetDirty(roster);

            configs.Roster = roster;
            configs.Vanish = LoadOrCreate<VanishConfig>("VanishConfig", null);
            configs.Blink = LoadOrCreate<BlinkConfig>("BlinkConfig", null);
            configs.FighterSkills = LoadOrCreate<FighterSkillsConfig>("FighterSkillsConfig", null);
            configs.Perks = LoadOrCreate<PerkConfig>("PerkConfig", null);
            configs.RogueSkills = LoadOrCreate<RogueSkillsConfig>("RogueSkillsConfig", null);
            configs.WizardSpells = LoadOrCreate<WizardSpellsConfig>("WizardSpellsConfig", null);
            configs.RangerSkills = LoadOrCreate<RangerSkillsConfig>("RangerSkillsConfig", null);
            BowConfig longbow = LoadOrCreate<BowConfig>("LongbowConfig", null);
            // The ranger becomes playable with the longbow (once; tuned values are kept afterwards).
            if (ranger.Bow == null)
            {
                ranger.Playable = true;
                ranger.Bow = longbow;
                ranger.Summary = "Longbow: hold LMB to draw, release to loose, RMB to aim. Volley, Hunter's Mark, Snare Trap, Wolf, Disengage.";
                ranger.ExtraLoadout = new[] { new ItemCount("arrows", 20) };
                ranger.StarterExtras = new[] { new ItemCount("arrows", 60) };
                ranger.DefaultPerks = new[] { PerkId.SteadyAim, PerkId.EagleEye };
                ranger.Visual = new WeaponVisual
                {
                    BladeLength = 1.3f, BladeWidth = 0.035f, BladeThickness = 0.035f, GripLength = 0.12f, Crossguard = false,
                    Tint = new Color(0.4f, 0.28f, 0.16f),
                };
                EditorUtility.SetDirty(ranger);
            }
            if (wizard.Summary.StartsWith("Staff and mana. Blink: a short")) wizard.Summary = "Staff and mana. Blink, Fireball, Frost Nova, Chain Lightning, Arcane Ward.";
            if (rogue.Summary.StartsWith("Quick daggers. Vanish: unseen")) rogue.Summary = "Quick daggers. Vanish, Shadowstep, Smoke Bomb, Poisoned Blades, Caltrops.";
            // Assets made before this batch have no default perks: give them the same ones once.
            if (fighter.DefaultPerks == null || fighter.DefaultPerks.Length == 0) fighter.DefaultPerks = new[] { PerkId.ThickHide, PerkId.Relentless };
            if (rogue.DefaultPerks == null || rogue.DefaultPerks.Length == 0) rogue.DefaultPerks = new[] { PerkId.Backstab, PerkId.Ambusher };
            if (wizard.DefaultPerks == null || wizard.DefaultPerks.Length == 0) wizard.DefaultPerks = new[] { PerkId.ManaFont, PerkId.BloodMagic };
            // Older assets described the removed stamina system.
            if (fighter.Summary.StartsWith("Longsword and stamina")) fighter.Summary = "Longsword and shield work. Shield Bash, Whirlwind Cleave, Charge, Iron Stance, Battle Cry.";
            EditorUtility.SetDirty(fighter);
            EditorUtility.SetDirty(rogue);
            EditorUtility.SetDirty(wizard);
            // The 16 weapons of design/combat-movesets.md, four per class.
            if (longsword != null) WeaponAssets.Fill(fighter, ranger, rogue, wizard, longsword, daggers, staff, longbow);
            AssetDatabase.SaveAssets();
        }

        private static T LoadOrCreate<T>(string name, Action<T> init) where T : ScriptableObject
        {
            string path = $"{Dir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var created = ScriptableObject.CreateInstance<T>();
            init?.Invoke(created);
            AssetDatabase.CreateAsset(created, path);
            return created;
        }
    }
}
