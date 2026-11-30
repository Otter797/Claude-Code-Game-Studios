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
        public static void BuildManor()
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
                Manor = Step1GreyboxMenu.LoadOrCreate<ManorConfig>("ManorConfig"),
            };
            AssetDatabase.SaveAssets();
            ClassAssets.Fill(ref configs);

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
            };

            ManorBuilder.Build(configs, materials);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Step1GreyboxMenu.AddSceneToBuildSettings(ScenePath, 0);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Gravelight] Built {ScenePath} (first in Build Settings).");
        }

        /// <summary>Opens the manor (building it if missing) and plays the scripted tour.</summary>
        [MenuItem("Gravelight/Play Manor Tour (Capture Evidence)")]
        public static void PlayManorTour() => StartTour(false);

        /// <summary>For -executeMethod: build if needed, play the tour, quit the editor when done.</summary>
        public static void RunManorTourFromCommandLine() => StartTour(true);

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
