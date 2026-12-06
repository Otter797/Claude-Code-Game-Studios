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

            FillTreasures(configs.Raid);
            FillItemIcons(configs.Raid);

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

        /// <summary>Folder for the loose treasure models: one <c>&lt;item_id&gt;.glb</c> each (e.g. <c>bone_dice.glb</c>).</summary>
        public const string TreasureDir = "Treasures/";

        /// <summary>
        /// Gives each loose treasure in <paramref name="raid"/> its model from
        /// <c>Models/Treasures/&lt;item_id&gt;.glb</c> when that file exists. Empty slots only;
        /// a missing file leaves the gold greybox shape.
        /// </summary>
        public static void FillTreasures(RaidConfig raid)
        {
            if (raid == null || raid.LooseTreasures == null) return;
            bool changed = false;
            // The fit settings arrived after the models: when no item has any yet, give them all theirs once.
            bool noFitsYet = System.Array.TrueForAll(raid.LooseTreasures,
                t => t.ModelTilt == Vector3.zero && !t.FitLongestSide && t.ModelTint.a <= 0f);
            for (int i = 0; i < raid.LooseTreasures.Length; i++)
            {
                TreasureItem t = raid.LooseTreasures[i];
                if (string.IsNullOrEmpty(t.ItemId)) continue;
                if (t.Icon == null)
                {
                    Sprite icon = TreasureIcon(t.ItemId);
                    if (icon != null) { t.Icon = icon; raid.LooseTreasures[i] = t; changed = true; }
                }
                bool fresh = false;
                if (t.Model == null)
                {
                    GameObject model = Model(TreasureDir + t.ItemId + ".glb");
                    if (model == null) continue;
                    t.Model = model;
                    fresh = true;
                }
                if (fresh || noFitsYet) ApplyTreasureFit(ref t);
                // Fix-ups after the first look (2026-12-04), only over the earlier values.
                if (t.ItemId == "illuminated_book" && t.ModelTilt == new Vector3(90f, 0f, 0f)) t.ModelTilt = new Vector3(-90f, 0f, 0f);
                if (t.ItemId == "ruby_brooch" && t.DisplayName == "Ruby brooch") t.DisplayName = "Sapphire brooch";   // the model's stones are blue
                raid.LooseTreasures[i] = t;
                changed = true;
            }
            if (changed) EditorUtility.SetDirty(raid);
        }

        /// <summary>Folder of the inventory pictures: one <c>&lt;item_id&gt;.png</c> each.</summary>
        public const string TreasureIconDir = "Assets/Gravelight/Icons/Treasures/";

        /// <summary>Folder of the gear and relic pictures: one <c>&lt;item_id&gt;.png</c> each, photos of the models in Models/Items.</summary>
        public const string ItemIconDir = "Assets/Gravelight/Icons/Items/";

        /// <summary>
        /// Lists every picture in <see cref="ItemIconDir"/> in <paramref name="raid"/>'s ItemIcons, by file name.
        /// A picture that is already listed is left alone.
        /// </summary>
        public static void FillItemIcons(RaidConfig raid)
        {
            if (raid == null || !AssetDatabase.IsValidFolder(ItemIconDir.TrimEnd('/'))) return;
            var list = new System.Collections.Generic.List<ItemIcon>(raid.ItemIcons ?? new ItemIcon[0]);
            bool changed = false;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ItemIconDir.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string id = System.IO.Path.GetFileNameWithoutExtension(path);
                Sprite icon = IconSprite(path);
                if (icon == null) continue;
                GameObject model = ItemModel(id);
                int at = list.FindIndex(i => i.ItemId == id);
                if (at >= 0 && list[at].Icon == icon && list[at].Model == model) continue;
                var entry = new ItemIcon { ItemId = id, Icon = icon, Model = model };
                if (at >= 0) list[at] = entry; else list.Add(entry);
                changed = true;
            }
            if (!changed) return;
            list.Sort((a, b) => string.CompareOrdinal(a.ItemId, b.ItemId));
            raid.ItemIcons = list.ToArray();
            EditorUtility.SetDirty(raid);
        }

        /// <summary>
        /// Sets RaidConfig's item sizes back to the defaults written in <see cref="RaidConfig"/>
        /// (batch: <c>-executeMethod Gravelight.EditorTools.ModelAssets.ResetItemSizesFromCommandLine</c>).
        /// </summary>
        [MenuItem("Gravelight/Reset Item Sizes To Defaults")]
        public static void ResetItemSizes()
        {
            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>("Assets/Gravelight/Config/RaidConfig.asset");
            if (raid == null) { Debug.LogError("[Gravelight] No RaidConfig.asset."); return; }
            var fresh = ScriptableObject.CreateInstance<RaidConfig>();
            raid.ItemSizes = fresh.ItemSizes;
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(raid);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Gravelight] Item sizes reset: {raid.ItemSizes.Length} entries.");
        }

        /// <summary>Batch-mode entry for <see cref="ResetItemSizes"/>.</summary>
        public static void ResetItemSizesFromCommandLine()
        {
            ResetItemSizes();
            EditorApplication.Exit(0);
        }

        // A gear item's model: Models/Items/<id>.glb, or the longsword's own folder; null when there is none.
        private static GameObject ItemModel(string itemId)
        {
            string path = itemId == "longsword" ? "Assets/Gravelight/Models/Longsword/Longsword.glb" : "Assets/Gravelight/Models/Items/" + itemId + ".glb";
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // The item's inventory picture, imported as a sprite; null when there is no file.
        private static Sprite TreasureIcon(string itemId) => IconSprite(TreasureIconDir + itemId + ".png");

        private static Sprite IconSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // How each downloaded model (design/model-candidates.md, batch 1) is laid down; sizes in metres.
        private static void ApplyTreasureFit(ref TreasureItem t)
        {
            var flat = new Vector3(90f, 0f, 0f);
            switch (t.ItemId)
            {
                case "bone_dice": t.Height = 0.022f; break;                                     // one die, 2 cm
                case "ancient_coin": t.Height = 0.12f; t.FitLongestSide = true; break;          // six coins scattered over 12 cm
                case "silver_chalice": t.ModelTint = new Color(0.78f, 0.8f, 0.84f, 1f); break;  // the gold chalice, silvered
                case "illuminated_book": t.Height = 0.28f; t.FitLongestSide = true; t.ModelTilt = -flat; break;   // cover up
                case "pearl_necklace": t.Height = 0.2f; t.FitLongestSide = true; t.ModelTilt = flat; break;
                case "ruby_brooch": t.Height = 0.06f; t.FitLongestSide = true; t.ModelTilt = flat; break;
            }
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
