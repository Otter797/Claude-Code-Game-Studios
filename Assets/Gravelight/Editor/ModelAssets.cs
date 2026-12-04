using System.Text;
using Gravelight.Config;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Build step 6 models: hooks the imported glTF models (see CREDITS.md) up to the configs that use
    /// them. The dire wolf becomes the hound's body with its own animations; the old iron safe
    /// replaces the strongbox's greybox body. Missing models leave the greybox shapes in place.
    /// </summary>
    internal static class ModelAssets
    {
        public const string WolfPath = "Assets/Gravelight/Models/DireWolf/DireWolf.gltf";
        public const string SafePath = "Assets/Gravelight/Models/OldIronSafe/OldIronSafe.gltf";

        /// <summary>Puts the wolf model and its clip names on the hound config, if both exist.</summary>
        public static void Fill(BanditConfig hound)
        {
            if (hound == null) return;
            var wolf = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPath);
            if (wolf == null) return;
            hound.Model = wolf;
            hound.ModelLength = 2.1f;
            hound.ModelYaw = 0f;
            hound.IdleClip = "Wolf_Normal_BattleStand";
            hound.WalkClip = "Wolf_Normal_BattleWalk";
            hound.RunClip = "Wolf_Normal_BattleRun";
            hound.AttackClip = "DireWolf_Boss_Battle_Skill02_01";
            hound.HitClip = "DireWolf_Normal_Damage_FrontWeak01";
            hound.DeathClip = "DireWolf_Boss_Damage_Death01";
            EditorUtility.SetDirty(hound);
        }

        /// <summary>The ranger's wolf companion uses the same wolf, tinted and smaller (see RangerSkillsConfig).</summary>
        public static void FillCompanion(RangerSkillsConfig ranger)
        {
            if (ranger == null) return;
            var wolf = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPath);
            if (wolf == null) return;
            ranger.WolfModel = wolf;
            EditorUtility.SetDirty(ranger);
        }

        private const string Models = "Assets/Gravelight/Models/";

        private static GameObject Model(string relativePath) => AssetDatabase.LoadAssetAtPath<GameObject>(Models + relativePath);

        /// <summary>
        /// Loads (or creates) the prop model set and fills every empty slot whose model file exists;
        /// also hands the loot and enemy configs their models. Slots already set are left alone.
        /// </summary>
        public static void FillProps(ref Gravelight.Game.ArenaConfigs configs)
        {
            PropModels p = Step1GreyboxMenu.LoadOrCreate<PropModels>("PropModels");
            p.Longsword = p.Longsword != null ? p.Longsword : Model("Longsword/Longsword.glb");
            p.Chest = p.Chest != null ? p.Chest : Model("TreasureChest/TreasureChest.glb");
            p.WallTorch = p.WallTorch != null ? p.WallTorch : Model("WallTorch/WallTorch.glb");
            p.Candlestick = p.Candlestick != null ? p.Candlestick : Model("WoodenCandlestick/wooden_candlestick_4k.gltf");
            p.Lantern = p.Lantern != null ? p.Lantern : Model("WoodenLantern/wooden_lantern_01_4k.gltf");
            p.Door = p.Door != null ? p.Door : Model("WoodenDoor/WoodenDoor.glb");
            p.Barrels = p.Barrels != null ? p.Barrels : Model("WoodenBarrels/wooden_barrels_01_4k.gltf");
            p.Crate = p.Crate != null ? p.Crate : Model("WoodenCrate/wooden_crate_01_4k.gltf");
            TunnelKit.FillKit(p);
            EditorUtility.SetDirty(p);
            configs.Props = p;

            if (configs.Loot != null)
            {
                LootConfig l = configs.Loot;
                l.AlchemyTableModel = l.AlchemyTableModel != null ? l.AlchemyTableModel : Model("AlchemyTable/AlchemyTable.glb");
                l.SkullModel = l.SkullModel != null ? l.SkullModel : Model("HumanSkull/HumanSkull.glb");
                l.GateModel = l.GateModel != null ? l.GateModel : Model("CityGate/CityGate.glb");
                EditorUtility.SetDirty(l);
            }

            GameObject sword = Model("Longsword/Longsword.glb");
            GameObject shield = Model("KiteShield/KiteShield.glb");
            var armed = new System.Collections.Generic.List<BanditConfig> { configs.Bandit };
            if (configs.Enemies != null)
                foreach (EnemyKind kind in new[] { EnemyKind.Skeleton, EnemyKind.GraveKnight })
                    armed.Add(configs.Enemies.For(kind));
            foreach (BanditConfig b in armed)
            {
                if (b == null) continue;
                if (b.WeaponModel == null) b.WeaponModel = sword;
                if (b.Shield && b.ShieldModel == null) b.ShieldModel = shield;
                EditorUtility.SetDirty(b);
            }
            BanditModel.Fill(configs.Bandit);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The safe model, or null.</summary>
        public static GameObject Safe() => AssetDatabase.LoadAssetAtPath<GameObject>(SafePath);

        /// <summary>Logs every clip the wolf import produced (for picking clip names).</summary>
        [MenuItem("Gravelight/Debug/List Wolf Clips")]
        public static void ListWolfClips()
        {
            var sb = new StringBuilder("[Gravelight] Wolf clips:\n");
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(WolfPath))
                if (o is AnimationClip clip) sb.AppendLine($"{clip.name}  legacy={clip.legacy}  {clip.length:0.00}s");
            Debug.Log(sb.ToString());
        }

        /// <summary>For -batchmode -executeMethod: list the clips, then exit.</summary>
        public static void ListWolfClipsFromCommandLine()
        {
            ListWolfClips();
            EditorApplication.Exit(0);
        }
    }
}
