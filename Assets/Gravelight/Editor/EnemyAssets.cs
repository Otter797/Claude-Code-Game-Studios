using System;
using Gravelight.Config;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Creates (once) the step-5 enemy types and the roster that places them by kind.
    /// Existing assets keep their tuned values.
    /// </summary>
    internal static class EnemyAssets
    {
        private const string Dir = "Assets/Gravelight/Config";

        /// <summary>Loads or creates every enemy type and puts the roster on <paramref name="configs"/>.</summary>
        public static void Fill(ref ArenaConfigs configs)
        {
            BanditConfig bandit = configs.Bandit;

            BanditConfig cultist = LoadOrCreate("CultistConfig", c =>
            {
                c.Kind = EnemyKind.Cultist;
                c.DisplayName = "Gravelight cultist";
                c.BodyColor = new Color(0.36f, 0.22f, 0.45f, 1f);
                c.Staff = true;
                c.MaxHealth = 55f;
                c.Ranged = true;
                c.RangedPreferredDistance = 8f;
                c.EngageRadius = 12f;
                c.BoltSpeed = 13f;
                c.BoltDamage = 14f;
                c.AttackWindup = 0.9f;
                c.AttackRecovery = 0.6f;
                c.AttackCooldown = new Vector2(1.8f, 3.0f);
                c.MaxSimultaneousAttackers = 2;
                c.SenseInvisibleRadius = 6f;
            });
            BanditConfig skeleton = LoadOrCreate("SkeletonConfig", c =>
            {
                c.Kind = EnemyKind.Skeleton;
                c.DisplayName = "Crypt skeleton";
                c.BodyColor = new Color(0.82f, 0.79f, 0.68f, 1f);
                c.Shield = true;
                c.MaxHealth = 80f;
                c.BlockChance = 0.6f;
                c.BlockArcHalfAngle = 70f;
                c.MoveSpeed = 2.8f;
            });
            BanditConfig ghoul = LoadOrCreate("GhoulConfig", c =>
            {
                c.Kind = EnemyKind.Ghoul;
                c.DisplayName = "Ghoul";
                c.BodyColor = new Color(0.42f, 0.5f, 0.36f, 1f);
                c.MaxHealth = 65f;
                c.MoveSpeed = 3.8f;
                c.FireDamageTaken = 2f;
                c.Lunges = true;
                c.LungeRange = 5.5f;
                c.LungeSpeed = 11f;
                c.GrabSeconds = 2.5f;
                c.GrabDamagePerSecond = 12f;
                c.GrabPressesToBreak = 5;
            });
            BanditConfig hound = LoadOrCreate("HoundConfig", c =>
            {
                c.Kind = EnemyKind.Hound;
                c.DisplayName = "Dire hound";
                c.BodyColor = new Color(0.3f, 0.26f, 0.22f, 1f);
                c.Quadruped = true;
                c.BodyHeight = 1.0f;
                c.EyeHeight = 0.8f;
                c.MaxHealth = 45f;
                c.MoveSpeed = 6f;
                c.CircleSpeed = 2.6f;
                c.PreferredDistance = 2.4f;
                c.AttackRange = 1.6f;
                c.AttackDamage = 10f;
                c.AttackWindup = 0.35f;
                c.AttackRecovery = 0.45f;
                c.AttackCooldown = new Vector2(0.6f, 1.4f);
                c.SenseInvisibleRadius = 8f;   // scent: close range only, or Vanish is useless near the gatehouse
            });
            BanditConfig knight = LoadOrCreate("GraveKnightConfig", c =>
            {
                c.Kind = EnemyKind.GraveKnight;
                c.DisplayName = "The Grave Knight";
                c.BodyColor = new Color(0.25f, 0.27f, 0.3f, 1f);
                c.BodyScale = 1.25f;
                c.MaxHealth = 420f;
                c.MoveSpeed = 2.2f;
                c.AttackRange = 2.2f;
                c.AttackDamage = 34f;
                c.AttackWindup = 1.0f;
                c.AttackRecovery = 0.9f;
                c.ArmorDamageTaken = 0.5f;
                c.MinDamageToStagger = 18f;
                c.DetectionRadius = 10f;
                c.LoseInterestTime = 30f;
                c.Shield = true;
            });
            BanditConfig thief = LoadOrCreate("ThiefConfig", c =>
            {
                c.Kind = EnemyKind.Thief;
                c.DisplayName = "Thief";
                c.BodyColor = new Color(0.24f, 0.22f, 0.2f, 1f);
                c.MaxHealth = 50f;
                c.MoveSpeed = 4.2f;
                c.CircleSpeed = 2.4f;
                c.PreferredDistance = 2.2f;   // circles close: its knives only reach about 0.95 m
                c.AttackRange = 1.15f;
                c.AttackDamage = 9f;
                c.AttackWindup = 0.3f;
                c.AttackRecovery = 0.35f;
                c.AttackCooldown = new Vector2(0.5f, 1.2f);
            });

            // Knights carry the shield (playtest 2026-12-04); an older asset made before that gets it here.
            // Looks only: BlockChance stays 0, its armour already halves damage.
            if (!knight.Shield)
            {
                knight.Shield = true;
                EditorUtility.SetDirty(knight);
            }

            // Not everything bleeds red (set once: an asset still on the default red is untouched).
            Bleeds(skeleton, new Color(0.8f, 0.76f, 0.64f, 1f));    // bone dust
            Bleeds(ghoul, new Color(0.16f, 0.2f, 0.07f, 1f));       // black bile
            Bleeds(knight, new Color(0.2f, 0.19f, 0.2f, 1f));       // grave dust
            foreach (BanditConfig dry in new[] { skeleton, knight })
                if (!dry.BleedsDust)
                {
                    dry.BleedsDust = true;
                    EditorUtility.SetDirty(dry);
                }

            // Movesets (design/combat-movesets.md section 4): written once, tuned values kept afterwards.
            GiveMoveset(bandit, Movesets.Bandit(bandit));
            GiveMoveset(skeleton, Movesets.Skeleton());
            GiveMoveset(ghoul, Movesets.Ghoul(ghoul));
            GiveMoveset(hound, Movesets.Hound());
            GiveMoveset(cultist, Movesets.Cultist(cultist));
            GiveMoveset(knight, Movesets.Knight());
            GiveMoveset(thief, Movesets.Thief());

            EnemyRoster roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>($"{Dir}/EnemyRoster.asset");
            if (roster == null)
            {
                roster = ScriptableObject.CreateInstance<EnemyRoster>();
                AssetDatabase.CreateAsset(roster, $"{Dir}/EnemyRoster.asset");
            }
            roster.Configs = new[] { bandit, cultist, skeleton, ghoul, hound, knight, thief };
            foreach (BanditConfig enemy in roster.Configs) BodySkins.Fill(enemy);
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();
            configs.Enemies = roster;
        }

        private static void Bleeds(BanditConfig c, Color color)
        {
            var fresh = ScriptableObject.CreateInstance<BanditConfig>();
            bool untouched = c != null && c.BloodColor == fresh.BloodColor;
            UnityEngine.Object.DestroyImmediate(fresh);
            if (!untouched) return;
            c.BloodColor = color;
            EditorUtility.SetDirty(c);
        }

        private static void GiveMoveset(BanditConfig c, EnemyAttack[] attacks)
        {
            if (c == null || (c.Attacks != null && c.Attacks.Length > 0)) return;
            c.Attacks = attacks;
            EditorUtility.SetDirty(c);
        }

        private static BanditConfig LoadOrCreate(string name, Action<BanditConfig> init)
        {
            string path = $"{Dir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<BanditConfig>(path);
            if (existing != null) return existing;
            var created = ScriptableObject.CreateInstance<BanditConfig>();
            init(created);
            AssetDatabase.CreateAsset(created, path);
            return created;
        }
    }
}
