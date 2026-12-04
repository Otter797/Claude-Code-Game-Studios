using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Builds the undercity, the map beneath the city: splits the "Modular Dungeon" kit into room
    /// pieces (once), builds the tunnel pieces from the "Underground Dungeon Kit", writes the layout
    /// asset from <see cref="UndercityLayout"/>, and builds the scene with the same builder as the manor.
    /// - Gravelight > Undercity > Build Undercity
    /// - Unity.exe -batchmode -projectPath . -executeMethod Gravelight.EditorTools.UndercityMenu.BuildFromCommandLine
    /// </summary>
    public static class UndercityMenu
    {
        public const string ScenePath = "Assets/Gravelight/Scenes/UndercityGreybox.unity";
        private const string LayoutAsset = "UndercityLayout";
        private const string AtmosphereAsset = "UndercityAtmosphere";

        /// <summary>Generates the layout and builds the undercity scene (second in Build Settings).</summary>
        [MenuItem("Gravelight/Undercity/Build Undercity")]
        public static void BuildUndercity()
        {
            if (DungeonKitSplitter.Piece("Room.X") == null) DungeonKitSplitter.Split();
            bool tunnels = TunnelKit.Build() > 0;
            bool newAtmosphere = AssetDatabase.LoadAssetAtPath<AtmosphereConfig>($"Assets/Gravelight/Config/{AtmosphereAsset}.asset") == null;
            ManorMenu.BuildMap(ScenePath, LayoutAsset, AtmosphereAsset, 1, (layout, atmosphere) =>
            {
                UndercityLayout.Fill(layout, PieceFor);
                if (tunnels)
                {
                    // These tunnels stop at the room's edge and share no surface with it: no squeeze, no lift.
                    layout.KitHallSeamScale = Vector3.one;
                    layout.KitHallLift = 0f;
                }
                if (newAtmosphere) Underground(atmosphere);
            });
        }

        /// <summary>For -batchmode -executeMethod: build the undercity, then exit.</summary>
        public static void BuildFromCommandLine()
        {
            BuildUndercity();
            EditorApplication.Exit(0);
        }

        /// <summary>For -executeMethod (no -batchmode): open the manor and press Play, for a hands-on test in the editor.</summary>
        public static void PlayGameFromCommandLine()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ManorMenu.ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        /// <summary>Opens the undercity (building it if missing) and plays the map tour for screenshots.</summary>
        [MenuItem("Gravelight/Undercity/Play Undercity Tour (Capture Evidence)")]
        public static void PlayTour() => StartTour(false);

        /// <summary>For -executeMethod: play the undercity tour, then quit the editor.</summary>
        public static void RunTourFromCommandLine() => StartTour(true);

        private static void StartTour(bool exitWhenDone)
        {
            if (!System.IO.File.Exists(ScenePath)) BuildUndercity();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            EditorPrefs.SetString(Gravelight.DebugTools.MapTourDirector.EditorRequestKey, Step1Session.EvidenceDirectory);
            EditorPrefs.SetString(Gravelight.DebugTools.MapTourDirector.EditorPrefixKey, "undercity");
            EditorPrefs.SetBool(Gravelight.DebugTools.MapTourDirector.EditorExitKey, exitWhenDone);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        // The prefab for a room or tunnel of a shape. Tunnels come from the Underground Dungeon Kit;
        // without it they fall back to the Modular Dungeon's own (which has no dead-end tunnel).
        private static GameObject PieceFor(bool hall, PieceShape shape)
        {
            if (hall && TunnelKit.Hall(shape) != null) return TunnelKit.Hall(shape);
            string name = hall
                ? shape == PieceShape.Cross ? "Hall.X" : shape == PieceShape.Tee ? "Hall.T" : shape == PieceShape.Corner ? "Hall.L" : "HallI"
                : shape == PieceShape.Cross ? "Room.X" : shape == PieceShape.Tee ? "Room.T" : shape == PieceShape.Corner ? "Room.L"
                : shape == PieceShape.Straight ? "Room.I" : "RoomCap";
            GameObject piece = DungeonKitSplitter.Piece(name);
            if (piece == null) Debug.LogWarning($"[Gravelight] Kit piece {name} is missing: run Gravelight > Undercity > Split Dungeon Kit Into Pieces.");
            return piece;
        }

        // First values for an underground look: no open rooms, damp green-grey air, a little darker.
        private static void Underground(AtmosphereConfig a)
        {
            a.OpenRooms = new string[0];
            a.MoonLux = 0f;
            a.SkyIntensity = 0.4f;
            a.AmbientBoost = 18f;
            a.FogMeanFreePath = 38f;
            a.FogAlbedo = new Color(0.42f, 0.5f, 0.44f);
            a.FogMaximumHeight = 5f;
            a.RoofColor = new Color(0.12f, 0.12f, 0.12f);
            a.TorchLumens = 1100f;
        }
    }
}
