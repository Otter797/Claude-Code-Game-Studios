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
            // Knights carry the shield (playtest 2026-12-04); an older asset made before that gets it here.
            // Looks only: BlockChance stays 0, its armour already halves damage.
            if (!knight.Shield)
            {
                knight.Shield = true;
                EditorUtility.SetDirty(knight);
            }

            EnemyRoster roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>($"{Dir}/EnemyRoster.asset");
            if (roster == null)
            {
                roster = ScriptableObject.CreateInstance<EnemyRoster>();
                AssetDatabase.CreateAsset(roster, $"{Dir}/EnemyRoster.asset");
            }
            roster.Configs = new[] { bandit, cultist, skeleton, ghoul, hound, knight };
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();
            configs.Enemies = roster;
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
