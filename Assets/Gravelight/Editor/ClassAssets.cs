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
                    new SwingStep { Damage = 12f, StaminaCost = 9f, Windup = 0.12f, Active = 0.10f, Recovery = 0.22f, Reach = 1.8f, ArcDegrees = 80f, Direction = 1 },
                    new SwingStep { Damage = 12f, StaminaCost = 9f, Windup = 0.11f, Active = 0.10f, Recovery = 0.22f, Reach = 1.8f, ArcDegrees = 80f, Direction = -1 },
                    new SwingStep { Damage = 20f, StaminaCost = 15f, Windup = 0.20f, Active = 0.12f, Recovery = 0.40f, Reach = 1.9f, ArcDegrees = 50f, Direction = 0 },
                };
                d.ComboWindow = 0.45f;
            });
            LongswordConfig staff = LoadOrCreate<LongswordConfig>("StaffConfig", s =>
            {
                s.Steps = new[]
                {
                    new SwingStep { Damage = 18f, StaminaCost = 18f, Windup = 0.30f, Active = 0.14f, Recovery = 0.50f, Reach = 2.8f, ArcDegrees = 120f, Direction = 1 },
                    new SwingStep { Damage = 26f, StaminaCost = 24f, Windup = 0.36f, Active = 0.14f, Recovery = 0.60f, Reach = 2.9f, ArcDegrees = 70f, Direction = 0 },
                };
            });

            ClassConfig fighter = LoadOrCreate<ClassConfig>("FighterClass", c =>
            {
                c.Class = PlayerClass.Fighter;
                c.DisplayName = "Fighter";
                c.Summary = "Longsword and stamina. Skills come in the next batch.";
                c.WeaponItemId = "longsword";
                c.DefaultSkills = new[] { SkillId.ShieldBash, SkillId.IronStance };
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
                c.Summary = "Quick daggers. Vanish: unseen with no time limit until you strike or loot.";
                c.WeaponItemId = "daggers";
                c.Visual = new WeaponVisual
                {
                    BladeLength = 0.34f, BladeWidth = 0.04f, BladeThickness = 0.01f, GripLength = 0.12f, Crossguard = true,
                    Tint = new Color(0.55f, 0.57f, 0.62f),
                };
                c.DefaultSkills = new[] { SkillId.Vanish, SkillId.SmokeBomb };
            });
            ClassConfig wizard = LoadOrCreate<ClassConfig>("WizardClass", c =>
            {
                c.Class = PlayerClass.Wizard;
                c.DisplayName = "Wizard";
                c.Summary = "Staff and mana. Blink: a short teleport where you look.";
                c.WeaponItemId = "staff";
                c.UsesMana = true;
                c.Visual = new WeaponVisual
                {
                    BladeLength = 1.5f, BladeWidth = 0.045f, BladeThickness = 0.045f, GripLength = 0.35f, Crossguard = false,
                    Tint = new Color(0.36f, 0.26f, 0.17f),
                };
                c.DefaultSkills = new[] { SkillId.Blink, SkillId.Fireball };
            });

            // Weapons are references to other assets: set them every build (keeps working after a rename).
            fighter.Weapon = longsword;
            ranger.Weapon = longsword;
            rogue.Weapon = daggers;
            wizard.Weapon = staff;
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
