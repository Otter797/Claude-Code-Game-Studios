using System.IO;
using System.Linq;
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
    /// Editor entry points for build step 1:
    /// - Gravelight > Build Step 1 Greybox: creates the six config assets (if missing),
    ///   greybox materials and Assets/Gravelight/Scenes/Step1Greybox.unity, and puts the
    ///   scene first in Build Settings. Re-running rebuilds the scene but keeps tuned configs.
    /// - Gravelight > Play Demo Fight (Capture Evidence): plays a scripted fight and saves
    ///   screenshots to production/qa/evidence/.
    /// Command line (no -batchmode, so the Game view renders):
    ///   Unity.exe -projectPath . -executeMethod Gravelight.EditorTools.Step1GreyboxMenu.RunDemoFightFromCommandLine
    /// </summary>
    public static class Step1GreyboxMenu
    {
        private const string Root = "Assets/Gravelight";
        private const string ConfigDir = Root + "/Config";
        private const string MaterialDir = Root + "/Materials";
        private const string SceneDir = Root + "/Scenes";
        /// <summary>Path of the step-1 scene.</summary>
        public const string ScenePath = SceneDir + "/Step1Greybox.unity";

        /// <summary>Creates configs, materials and the greybox scene.</summary>
        [MenuItem("Gravelight/Build Step 1 Greybox")]
        public static void BuildStep1Greybox()
        {
            EnsureFolder(ConfigDir);
            EnsureFolder(MaterialDir);
            EnsureFolder(SceneDir);

            // Open the empty scene first: replacing the open scene unloads assets nothing references,
            // which turned configs the old scene did not use (new ones) into nulls.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var configs = new ArenaConfigs
            {
                Fighter = LoadOrCreate<FighterConfig>("FighterConfig"),
                Longsword = LoadOrCreate<LongswordConfig>("LongswordConfig"),
                Bandit = LoadOrCreate<BanditConfig>("BanditConfig"),
                Overwhelmed = LoadOrCreate<OverwhelmedConfig>("OverwhelmedConfig"),
                Arena = LoadOrCreate<ArenaConfig>("ArenaConfig"),
                Hud = LoadOrCreate<HudConfig>("HudConfig"),
                Raid = LoadOrCreate<RaidConfig>("RaidConfig"),
                Lockpick = LoadOrCreate<LockpickConfig>("LockpickConfig"),
            };
            AssetDatabase.SaveAssets();
            ClassAssets.Fill(ref configs);
            configs.Audio = ManorArt.AudioAsset();
            ModelAssets.FillProps(ref configs);

            ArenaConfig a = configs.Arena;
            var materials = new ArenaMaterials
            {
                Floor = MaterialAsset("Greybox_Floor", a.FloorColor),
                Wall = MaterialAsset("Greybox_Wall", a.WallColor),
                Pillar = MaterialAsset("Greybox_Pillar", a.PillarColor),
                Bandit = MaterialAsset("Greybox_Bandit", a.BanditColor),
                Sword = MaterialAsset("Greybox_Steel", a.SwordColor, a.SwordMetallic, a.SwordSmoothness),
                Chest = MaterialAsset("Greybox_ChestWood", configs.Raid.ChestColor),
                Gold = MaterialAsset("Greybox_Gold", configs.Raid.GoldColor, 1f, 0.6f),
                Exit = MaterialAsset("Greybox_Exit", configs.Raid.ExitColor),
                ClosedExit = MaterialAsset("Greybox_Steel", a.SwordColor, a.SwordMetallic, a.SwordSmoothness),
            };

            ArenaBuilder.Build(configs, materials);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Gravelight] Built {ScenePath}. Press Play: WASD, mouse, Shift, Ctrl, Space, LMB, RMB. B spawns a bandit, R restarts, F12 screenshots.");
        }

        /// <summary>Opens the scene (building it if missing) and plays the scripted demo fight.</summary>
        [MenuItem("Gravelight/Play Demo Fight (Capture Evidence)")]
        public static void PlayDemoFight() => StartDemo(false);

        /// <summary>For -executeMethod: build if needed, play the demo, quit the editor when done.</summary>
        public static void RunDemoFightFromCommandLine() => StartDemo(true);

        /// <summary>Opens the scene (building it if missing) and plays the scripted step-2 raid demo.</summary>
        [MenuItem("Gravelight/Play Raid Demo (Capture Evidence)")]
        public static void PlayRaidDemo() => StartRaidDemo(false);

        /// <summary>For -executeMethod: build if needed, play the raid demo, quit the editor when done.</summary>
        public static void RunRaidDemoFromCommandLine() => StartRaidDemo(true);

        /// <summary>Opens the step-1 scene and plays the scripted class skills demo (Vanish, Blink).</summary>
        [MenuItem("Gravelight/Play Class Skills Demo (Capture Evidence)")]
        public static void PlaySkillDemo() => StartSkillDemo(false);

        /// <summary>For -executeMethod: build if needed, play the skills demo, quit the editor when done.</summary>
        public static void RunSkillDemoFromCommandLine() => StartSkillDemo(true);

        private static void StartSkillDemo(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildStep1Greybox();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(SkillDemoDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(SkillDemoDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        private static void StartRaidDemo(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildStep1Greybox();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(RaidDemoDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(RaidDemoDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        /// <summary>For -batchmode -executeMethod: (re)build the scene and assets, then exit.</summary>
        public static void BuildFromCommandLine()
        {
            BuildStep1Greybox();
            EditorApplication.Exit(0);
        }

        private static void StartDemo(bool exitWhenDone)
        {
            if (!File.Exists(ScenePath)) BuildStep1Greybox();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetString(DemoFightDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetBool(DemoFightDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        internal static T LoadOrCreate<T>(string name) where T : ScriptableObject
        {
            string path = $"{ConfigDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        internal static Material MaterialAsset(string name, Color color, float metallic = 0f, float smoothness = 0.25f)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(PipelineDefaultMaterial());
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : color);   // to the last digit as HDRP copies it
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // The render pipeline's default lit material (HDRP/Lit in an HDRP project), taken
        // from a temporary primitive so no pipeline-specific API is needed.
        private static Material PipelineDefaultMaterial()
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Material source = temp.GetComponent<Renderer>().sharedMaterial;
            Object.DestroyImmediate(temp);
            return source;
        }

        /// <summary>Adds a scene to Build Settings: at <paramref name="index"/> when given, else kept where it is or appended.</summary>
        internal static void AddSceneToBuildSettings(string path, int index = -1)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            int existing = scenes.FindIndex(s => s.path == path);
            if (existing >= 0 && index < 0) return;
            if (existing >= 0) scenes.RemoveAt(existing);
            var entry = new EditorBuildSettingsScene(path, true);
            if (index < 0 || index > scenes.Count) scenes.Add(entry);
            else scenes.Insert(index, entry);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
