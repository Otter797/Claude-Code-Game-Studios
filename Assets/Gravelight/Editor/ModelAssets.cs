using System.Text;
using Gravelight.Config;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Build step 6 models: hooks the imported glTF models (see CREDITS.md) up to the configs that use
    /// them. The dire wolf becomes the hound's body with its own animations. Missing models leave the
    /// greybox shapes in place.
    /// </summary>
    internal static class ModelAssets
    {
        public const string WolfPath = "Assets/Gravelight/Models/DireWolf/DireWolf.gltf";

        /// <summary>Puts the wolf model and its clip names on the hound config, if both exist.</summary>
        public static void Fill(BanditConfig hound)
        {
            if (hound == null) return;
            var wolf = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPath);
            if (wolf == null) return;
            hound.Model = wolf;
            hound.ModelSwaps = HoundFur.Swaps();   // the fur's cards cut into tufts; the download draws each as a solid plate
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
            ranger.WolfModelSwaps = HoundFur.Swaps();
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
            // The candle that stands by every find is a made one, too: the downloaded one was heavy, and black by its own light.
            GameObject candle = Candles.Build(Candles.Wooden), scanned = Model("WoodenCandlestick/wooden_candlestick_4k.gltf");
            if (p.Candlestick == null || (candle != null && p.Candlestick == scanned)) p.Candlestick = candle != null ? candle : scanned;
            p.Lantern = p.Lantern != null ? p.Lantern : Model("WoodenLantern/wooden_lantern_01_4k.gltf");
            // A lantern's light was so strong (260, the old value) that it burned out the floor and the wall by it.
            if (Mathf.Approximately(p.LanternLumens, 260f)) p.LanternLumens = 100f;
            Material panes = Glassware.LanternPanes();
            p.LanternSwaps = panes != null ? new[] { new MaterialSwap { Named = "_glass", With = panes } } : null;
            // The postern's door is the leaf made to fill its doorway (the downloaded one, hinge pins and all, did not).
            GameObject leaf = PosternLeaf.Build();
            if (p.Door == null || (leaf != null && p.Door == PosternLeaf.AsDownloaded)) p.Door = leaf != null ? leaf : PosternLeaf.AsDownloaded;
            p.Barrels = p.Barrels != null ? p.Barrels : Model("WoodenBarrels/wooden_barrels_01_4k.gltf");
            p.Crate = p.Crate != null ? p.Crate : Model("WoodenCrate/wooden_crate_01_4k.gltf");
            if (p.Pier == null || p.Pier == AssetDatabase.LoadAssetAtPath<GameObject>(HallPier.PrefabPath))
            {
                p.Pier = HallPier.Build();
                p.PierFootHeight = HallPier.FootHeight;
                p.PierShaftWidth = HallPier.ShaftWidth;
            }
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
                DecorAssets.FillLoot(l);
            }
            if (configs.Lockpick != null) ChestLock.Fill(configs.Lockpick);
            DecorAssets.FillCatalog(p);
            DecorAssets.FillFx();

            FillTreasures(configs.Raid);
            FillItemIcons(configs.Raid);
            FillFinds(configs.Raid, configs.Shop);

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
            MonsterModel.Fill(configs.Enemies);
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
            // The glint was three times as bright at first. It laid a pool of white under everything, and drew the die plain white
            // though that went without most of it. Only over that earlier value.
            bool glaring = Mathf.Approximately(raid.TreasureGlintLumens, FirstGlint);
            if (glaring) raid.TreasureGlintLumens = Glint;
            // The wooden tankard, the die and the pearls, which all of it draws too pale, go without most of it: once.
            bool dimPale = glaring || System.Array.TrueForAll(raid.LooseTreasures, t => t.GlintCut <= 0f);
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
                if (t.ItemId == TankardId && t.DisplayName == "Pewter tankard") t.DisplayName = "Iron-bound tankard";   // the model is of wood, with bands of iron
                if (dimPale && (t.ItemId == TankardId || t.ItemId == "bone_dice" || t.ItemId == "pearl_necklace")) t.GlintCut = PaleCut;
                t.Swaps = TreasureSwaps(t);
                raid.LooseTreasures[i] = t;
                changed = true;
            }
            if (changed) EditorUtility.SetDirty(raid);
        }

        private const string TankardId = "pewter_tankard";
        // The glint over a treasure (RaidConfig.TreasureGlintLumens), as it first was and now, and how much of it pale things go without.
        private const float FirstGlint = 30f, Glint = 10f, PaleCut = 0.62f;

        // Solid copies of those of a treasure's materials that its maker marked see-through for nothing, ale for the tankard, and
        // the stuff they are called by for the bell, the goblet, the idol and the die.
        private static MaterialSwap[] TreasureSwaps(TreasureItem item)
        {
            var swaps = new System.Collections.Generic.List<MaterialSwap>();
            foreach ((string id, string named) in ModelMaterials.TreasureDrawnSolid)
            {
                Material solid = id == item.ItemId ? ModelMaterials.Solid(ModelMaterials.Named(item.Model, named), $"Assets/Gravelight/Materials/Treasures/{id}_{named}_Solid.mat") : null;
                if (solid != null) swaps.Add(new MaterialSwap { Named = named, With = solid });
            }
            Material ale = item.ItemId == TankardId ? TankardAle.Ale(item.Model) : null;
            if (ale != null) swaps.Add(new MaterialSwap { Named = TankardAle.MaterialName, With = ale });
            swaps.AddRange(TrueColours.Swaps(item.ItemId, item.Model));
            return swaps.ToArray();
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
        /// What came with the limit of the bag: the sack in which things lie that were put down, a size for every treasure and a price for
        /// the relic. Only what is missing; what has been set stays as it is.
        /// </summary>
        public static void FillFinds(RaidConfig raid, ShopConfig shop)
        {
            if (raid != null)
            {
                raid.SackModel = raid.SackModel != null ? raid.SackModel : Model("Decor/sack.glb");
                var usual = ScriptableObject.CreateInstance<RaidConfig>();
                var sizes = new System.Collections.Generic.List<ItemSize>(raid.ItemSizes ?? new ItemSize[0]);
                foreach (ItemSize size in usual.ItemSizes)
                    if (!sizes.Exists(s => s.ItemId == size.ItemId)) sizes.Add(size);
                raid.ItemSizes = sizes.ToArray();
                Object.DestroyImmediate(usual);
                EditorUtility.SetDirty(raid);
            }
            if (shop == null) return;
            var first = ScriptableObject.CreateInstance<ShopConfig>();
            var prices = new System.Collections.Generic.List<TreasurePrice>(shop.Treasures ?? new TreasurePrice[0]);
            foreach (TreasurePrice price in first.Treasures)
                if (price.ItemId == Gravelight.Loot.LootInteractable.RelicId && !prices.Exists(p => p.ItemId == price.ItemId)) prices.Add(price);
            shop.Treasures = prices.ToArray();
            Object.DestroyImmediate(first);
            EditorUtility.SetDirty(shop);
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
            string path = itemId == "longsword" ? "Assets/Gravelight/Models/Longsword/Longsword.glb"
                : itemId == "daggers" ? WeaponModels.DaggerPath : "Assets/Gravelight/Models/Items/" + itemId + ".glb";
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
