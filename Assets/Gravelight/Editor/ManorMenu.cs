using System.IO;
using Gravelight.Config;
using Gravelight.DebugTools;
using Gravelight.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Editor entry points for the greybox Ashford Manor (build step 2):
    /// - Gravelight > Build Greybox Manor: creates ManorConfig (if missing) and
    ///   Assets/Gravelight/Scenes/AshfordManorGreybox.unity, first in Build Settings
    ///   (so Gravelight.exe starts there). Re-running rebuilds the scene and keeps tuned configs.
    /// - Gravelight > Play Manor Tour (Capture Evidence): scripted tour with screenshots.
    /// Command line (no -batchmode for the tour, so the Game view renders):
    ///   Unity.exe -projectPath . -executeMethod Gravelight.EditorTools.ManorMenu.RunManorTourFromCommandLine
    /// </summary>
    public static class ManorMenu
    {
        /// <summary>Path of the manor scene.</summary>
        public const string ScenePath = "Assets/Gravelight/Scenes/AshfordManorGreybox.unity";

        /// <summary>Creates the manor config (if missing) and builds the manor scene.</summary>
        [MenuItem("Gravelight/Build Greybox Manor")]
        public static void BuildManor() => BuildMap(ScenePath, "ManorConfig", "AtmosphereConfig", 0, null);

        /// <summary>
        /// Builds a raid map scene from a layout asset: the manor, or any other map that uses the
        /// same builder (the undercity). <paramref name="prepare"/> may fill the layout before building.
        /// </summary>
        internal static void BuildMap(string scenePath, string layoutAsset, string atmosphereAsset, int buildIndex,
            System.Action<ManorConfig, AtmosphereConfig> prepare)
        {
            Step1GreyboxMenu.EnsureFolder("Assets/Gravelight/Config");
            Step1GreyboxMenu.EnsureFolder("Assets/Gravelight/Materials");
            Step1GreyboxMenu.EnsureFolder("Assets/Gravelight/Scenes");

            // Open the empty scene first, then load configs (see Step1GreyboxMenu.BuildStep1Greybox).
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var configs = new ArenaConfigs
            {
                Fighter = Step1GreyboxMenu.LoadOrCreate<FighterConfig>("FighterConfig"),
                Longsword = Step1GreyboxMenu.LoadOrCreate<LongswordConfig>("LongswordConfig"),
                Bandit = Step1GreyboxMenu.LoadOrCreate<BanditConfig>("BanditConfig"),
                Overwhelmed = Step1GreyboxMenu.LoadOrCreate<OverwhelmedConfig>("OverwhelmedConfig"),
                Arena = Step1GreyboxMenu.LoadOrCreate<ArenaConfig>("ArenaConfig"),
                Hud = Step1GreyboxMenu.LoadOrCreate<HudConfig>("HudConfig"),
                Raid = Step1GreyboxMenu.LoadOrCreate<RaidConfig>("RaidConfig"),
                Lockpick = Step1GreyboxMenu.LoadOrCreate<LockpickConfig>("LockpickConfig"),
                Manor = Step1GreyboxMenu.LoadOrCreate<ManorConfig>(layoutAsset),
                Loot = Step1GreyboxMenu.LoadOrCreate<LootConfig>("LootConfig"),
                Atmosphere = Step1GreyboxMenu.LoadOrCreate<AtmosphereConfig>(atmosphereAsset),
                Audio = ManorArt.AudioAsset(),
                Shop = Step1GreyboxMenu.LoadOrCreate<ShopConfig>("ShopConfig"),
            };
            if (prepare != null)
            {
                prepare(configs.Manor, configs.Atmosphere);
                EditorUtility.SetDirty(configs.Manor);
                EditorUtility.SetDirty(configs.Atmosphere);
            }
            AssetDatabase.SaveAssets();
            ClassAssets.Fill(ref configs);
            EnemyAssets.Fill(ref configs);
            ModelAssets.Fill(configs.Enemies != null ? configs.Enemies.For(EnemyKind.Hound) : null);
            ModelAssets.FillCompanion(configs.RangerSkills);
            ModelAssets.FillProps(ref configs);
            // A map whose walls are clad with the kit gets the kit doorway's one width for every opening.
            bool clad = configs.Props != null && configs.Props.KitWall != null && (configs.Manor.KitTiles == null || configs.Manor.KitTiles.Length == 0);
            configs.Manor.UniformOpeningWidth = clad ? configs.Props.KitDoorwayWidth : 0f;
            EditorUtility.SetDirty(configs.Manor);
            if (configs.Loot.SafeModel == null) configs.Loot.SafeModel = ModelAssets.Safe();
            // The safe model's door faces its +z, so 0 turns it to the room; 180 (the old value) faced the wall.
            if (Mathf.Approximately(configs.Loot.SafeModelYaw, 180f)) configs.Loot.SafeModelYaw = 0f;
            EditorUtility.SetDirty(configs.Loot);

            ArenaConfig a = configs.Arena;
            var materials = new ArenaMaterials
            {
                Floor = Step1GreyboxMenu.MaterialAsset("Greybox_ManorFloor", configs.Manor.FloorColor),
                Wall = Step1GreyboxMenu.MaterialAsset("Greybox_Wall", configs.Manor.WallColor),
                Pillar = Step1GreyboxMenu.MaterialAsset("Greybox_Pillar", a.PillarColor),
                Bandit = Step1GreyboxMenu.MaterialAsset("Greybox_Bandit", a.BanditColor),
                Sword = Step1GreyboxMenu.MaterialAsset("Greybox_Steel", a.SwordColor, a.SwordMetallic, a.SwordSmoothness),
                Chest = Step1GreyboxMenu.MaterialAsset("Greybox_ChestWood", configs.Raid.ChestColor),
                Gold = Step1GreyboxMenu.MaterialAsset("Greybox_Gold", configs.Raid.GoldColor, 1f, 0.6f),
                Exit = Step1GreyboxMenu.MaterialAsset("Greybox_Exit", configs.Raid.ExitColor),
                ClosedExit = Step1GreyboxMenu.MaterialAsset("Greybox_Steel", a.SwordColor, a.SwordMetallic, a.SwordSmoothness),
                Roof = Step1GreyboxMenu.MaterialAsset("Manor_Roof", configs.Atmosphere.RoofColor, 0f, 0.2f),
                Iron = Step1GreyboxMenu.MaterialAsset("Manor_Iron", new Color(0.12f, 0.11f, 0.1f), 0.9f, 0.35f),
                Flame = ManorArt.FlameMaterial(configs.Atmosphere),
            };
            ManorArt.ApplySurfaces(materials);
            if (clad) ManorArt.MatchKit(materials.Pillar, configs.Props.KitWall);

            ManorBuilder.Build(configs, materials);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            Step1GreyboxMenu.AddSceneToBuildSettings(scenePath, buildIndex);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Gravelight] Built {scenePath} (Build Settings index {buildIndex}).");
        }

        /// <summary>Opens the manor (building it if missing) and plays the scripted tour.</summary>
        [MenuItem("Gravelight/Play Manor Tour (Capture Evidence)")]
        public static void PlayManorTour() => StartTour(false);

        /// <summary>For -executeMethod: build if needed, play the tour, quit the editor when done.</summary>
        public static void RunManorTourFromCommandLine() => StartTour(true);

        /// <summary>Opens the manor and plays the scripted loot tour (step 4 interactions).</summary>
        [MenuItem("Gravelight/Play Loot Tour (Capture Evidence)")]
        public static void PlayLootTour() => StartLootTour(false);

        /// <summary>For -executeMethod: build if needed, play the loot tour, quit the editor when done.</summary>
        public static void RunLootTourFromCommandLine() => StartLootTour(true);

        private static void StartLootTour(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildManor();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(LootTourDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(LootTourDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("Gravelight/Play Minigame Shots (Capture Evidence)")]
        public static void PlayMinigameShots() => StartMinigameShots(false);

        /// <summary>For -executeMethod: build if needed, take the lockpick and skulls shots, quit the editor when done.</summary>
        public static void RunMinigameShotsFromCommandLine() => StartMinigameShots(true);

        private static void StartMinigameShots(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildManor();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(MinigameShotsDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(MinigameShotsDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("Gravelight/Play Prop Shots (Capture Evidence)")]
        public static void PlayPropShots() => StartPropShots(false);

        /// <summary>For -executeMethod: build if needed, take the prop model shots, quit the editor when done.</summary>
        public static void RunPropShotsFromCommandLine() => StartPropShots(true);

        private static void StartPropShots(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildManor();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(PropShotsDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(PropShotsDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("Gravelight/Play Shop Tour (Capture Evidence)")]
        public static void PlayShopTour() => StartShopTour(false);

        /// <summary>For -executeMethod: build if needed, play the shop tour, quit the editor when done.</summary>
        public static void RunShopTourFromCommandLine() => StartShopTour(true);

        private static void StartShopTour(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildManor();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(ShopTourDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(ShopTourDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("Gravelight/Play Look Tour (Capture Evidence)")]
        public static void PlayLookTour() => StartLookTour(false);

        /// <summary>For -executeMethod: build if needed, play the look tour, quit the editor when done.</summary>
        public static void RunLookTourFromCommandLine() => StartLookTour(true);

        private static void StartLookTour(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildManor();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(LookTourDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(LookTourDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("Gravelight/Play Enemy Tour (Capture Evidence)")]
        public static void PlayEnemyTour() => StartEnemyTour(false);

        /// <summary>For -executeMethod: build if needed, play the enemy tour, quit the editor when done.</summary>
        public static void RunEnemyTourFromCommandLine() => StartEnemyTour(true);

        private static void StartEnemyTour(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildManor();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(EnemyTourDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(EnemyTourDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        /// <summary>For -batchmode -executeMethod: (re)build the manor scene, then exit.</summary>
        public static void BuildFromCommandLine()
        {
            BuildManor();
            EditorApplication.Exit(0);
        }

        private static void StartTour(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildManor();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(ManorTourDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(ManorTourDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }
    }
}
