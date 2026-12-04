using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Renders one picture of every model that could rebuild Ashford Manor (both dungeon kits and the
    /// props), for a contact sheet. Unity.exe -projectPath . -executeMethod
    /// Gravelight.EditorTools.ManorKitSheet.RenderFromCommandLine [-previewDir dir]
    /// </summary>
    public static class ManorKitSheet
    {
        private const string Models = "Assets/Gravelight/Models/";

        /// <summary>Renders every candidate model to a PNG, then quits the editor.</summary>
        public static void RenderFromCommandLine()
        {
            string dir = "production/qa/evidence/manor-kit";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-previewDir") dir = args[i + 1];
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var volumeGo = new GameObject("SheetVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            // Daylight numbers: the project's default sky still lights the scene, so expose for it.
            Exposure exposure = profile.Add<Exposure>(true);
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.value = 13.2f;
            volume.sharedProfile = profile;

            var lights = new List<GameObject>
            {
                MakeLight(new Vector3(40f, -35f, 0f), 60000f),
                MakeLight(new Vector3(25f, 150f, 0f), 15000f),
                MakeLight(new Vector3(80f, 60f, 0f), 10000f),
            };

            var log = new System.Text.StringBuilder();
            // Kit A: 4 m wall, floor and door modules (the manor's rectangular rooms).
            GameObject kitA = First(Models + "UndergroundDungeonKit");
            if (kitA != null)
                foreach (string part in new[] { "Brick_wall", "Brick_wall_corner", "Brick_wall_doorway", "Tile_floor", "Dirt_ground", "Bars", "Door", "Wall_Torch", "Chest_Body" })
                    ShootPart(kitA, part, dir, "A-" + part, log);
            if (kitA != null) ShootPart(kitA, null, dir, "A-whole_kit_as_shipped", log);

            // Kit B: 12 m vaulted rooms and tunnels (used for the undercity).
            foreach (string piece in new[] { "Room.X", "Room.T", "Room.L", "Room.I", "RoomCap", "Hall.X", "Hall.T", "Hall.L", "HallI", "Doorway", "Stairs", "StairsL" })
            {
                GameObject prefab = DungeonKitSplitter.Piece(piece);
                if (prefab != null) ShootPrefab(prefab, dir, "B-" + piece, log);
            }

            // Props already in the game.
            foreach (string prop in new[] { "WoodenDoor", "CityGate", "WallTorch", "WoodenLantern", "WoodenCandlestick", "TreasureChest", "OldIronSafe", "WoodenBarrels", "WoodenCrate", "AlchemyTable", "HumanSkull" })
            {
                GameObject prefab = First(Models + prop);
                if (prefab != null) ShootPrefab(prefab, dir, "C-" + prop, log);
            }

            File.WriteAllText(Path.Combine(dir, "sizes.txt"), log.ToString());
            EditorApplication.Exit(0);
        }

        private static GameObject MakeLight(Vector3 euler, float lux)
        {
            var go = new GameObject("SheetLight");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.lightUnit = LightUnit.Lux;
            light.intensity = lux;
            light.shadows = LightShadows.None;
            go.transform.rotation = Quaternion.Euler(euler);
            return go;
        }

        private static GameObject First(string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null) return go;
            }
            return null;
        }

        private static void ShootPrefab(GameObject prefab, string dir, string name, System.Text.StringBuilder log)
        {
            GameObject model = Object.Instantiate(prefab);
            Shoot(model, model.GetComponentsInChildren<Renderer>(), dir, name, log);
            Object.DestroyImmediate(model);
        }

        // Shows only the part of that name (null = everything).
        private static void ShootPart(GameObject prefab, string part, string dir, string name, System.Text.StringBuilder log)
        {
            GameObject model = Object.Instantiate(prefab);
            Renderer[] show = model.GetComponentsInChildren<Renderer>();
            if (part != null)
            {
                Transform found = null;
                foreach (Transform t in model.GetComponentsInChildren<Transform>())
                    if (t.name == part) { found = t; break; }
                if (found == null) { Object.DestroyImmediate(model); return; }
                foreach (Renderer r in show) r.enabled = false;
                show = found.GetComponentsInChildren<Renderer>();
                foreach (Renderer r in show) r.enabled = true;
            }
            Shoot(model, show, dir, name, log);
            Object.DestroyImmediate(model);
        }

        private static void Shoot(GameObject model, Renderer[] renderers, string dir, string name, System.Text.StringBuilder log)
        {
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            log.AppendLine($"{name}: {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00}");

            var camGo = new GameObject("SheetCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 30f;
            var hd = camGo.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = new Color(0.05f, 0.055f, 0.065f);
            hd.volumeLayerMask = ~0;
            float radius = Mathf.Max(b.extents.magnitude, 0.01f);
            Vector3 from = new Vector3(0.75f, 0.62f, -1f).normalized;
            float distance = radius / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.05f;
            camGo.transform.position = b.center + from * distance;
            camGo.transform.rotation = Quaternion.LookRotation(-from, Vector3.up);
            cam.nearClipPlane = Mathf.Max(0.01f, distance - radius * 1.5f);
            cam.farClipPlane = distance + radius * 2f;
            var rt = new RenderTexture(640, 480, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(640, 480, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 640, 480), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
