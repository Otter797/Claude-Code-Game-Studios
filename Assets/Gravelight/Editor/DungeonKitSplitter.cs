using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Splits the "Modular Dungeon" kit (one model holding every piece laid out side by side) into
    /// one prefab per piece under Assets/Gravelight/Prefabs/Undercity, each centred on its own pivot
    /// with mesh colliders on its walls and floor, so the map builder can place pieces on a grid.
    /// Safe to re-run: prefabs are overwritten.
    /// </summary>
    internal static class DungeonKitSplitter
    {
        public const string KitPath = "Assets/Gravelight/Models/ModularDungeon/ModularDungeon.glb";
        public const string OutDir = "Assets/Gravelight/Prefabs/Undercity";

        /// <summary>The prefab for a kit piece ("Room.X", "HallI", ...), or null.</summary>
        public static GameObject Piece(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{OutDir}/{name}.prefab");

        /// <summary>Makes the piece prefabs if the kit is imported. Returns how many were written.</summary>
        [MenuItem("Gravelight/Undercity/Split Dungeon Kit Into Pieces")]
        public static int Split()
        {
            var kit = AssetDatabase.LoadAssetAtPath<GameObject>(KitPath);
            if (kit == null)
            {
                Debug.LogWarning("[Gravelight] Dungeon kit not found at " + KitPath);
                return 0;
            }
            Step1GreyboxMenu.EnsureFolder(OutDir);
            GameObject instance = Object.Instantiate(kit);
            foreach (Animation a in instance.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(a);

            // A piece is the parent node of its mesh parts ("Hall.X" holds "Hall.X_brickwall1_0", ...).
            var pieces = new Dictionary<string, Transform>();
            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>())
            {
                Transform piece = r.transform.parent;
                if (piece == null || piece == instance.transform) continue;
                if (!pieces.ContainsKey(piece.name)) pieces[piece.name] = piece;
            }

            int written = 0;
            foreach (KeyValuePair<string, Transform> pair in pieces)
            {
                var root = new GameObject(pair.Key);
                root.transform.position = pair.Value.position;
                Transform clone = Object.Instantiate(pair.Value.gameObject).transform;
                clone.name = "Mesh";
                clone.SetParent(null, true);
                clone.SetPositionAndRotation(pair.Value.position, pair.Value.rotation);
                clone.localScale = pair.Value.lossyScale;
                clone.SetParent(root.transform, true);
                root.transform.position = Vector3.zero;
                foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    bool hidden = mf.name.ToLowerInvariant().Contains("coll");   // the kit's own collision meshes
                    var collider = mf.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = mf.sharedMesh;
                    if (hidden) mf.GetComponent<Renderer>().enabled = false;
                }
                string safe = pair.Key.Replace('/', '_');
                PrefabUtility.SaveAsPrefabAsset(root, $"{OutDir}/{safe}.prefab");
                Object.DestroyImmediate(root);
                written++;
            }
            Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Gravelight] Split the dungeon kit into {written} pieces: {string.Join(", ", pieces.Keys)}");
            return written;
        }

        /// <summary>
        /// For -executeMethod: split the kit, then render each piece from above (north = +Z = up in
        /// the image, with a red marker on the +X side) into -previewDir, and exit.
        /// </summary>
        public static void SplitAndPreviewFromCommandLine()
        {
            Split();
            string dir = "production/qa/evidence/model-preview";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-previewDir") dir = args[i + 1];
            Directory.CreateDirectory(dir);
            var report = new System.Text.StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { OutDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                GameObject piece = Object.Instantiate(prefab, new Vector3(0f, 500f, 0f), Quaternion.identity);
                var b = new Bounds(piece.transform.position, Vector3.zero);
                foreach (Renderer r in piece.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                report.AppendLine($"{prefab.name}: size {b.size.x:0.0} x {b.size.y:0.0} x {b.size.z:0.0}, centre offset ({b.center.x:0.0}, {b.center.y - 500f:0.0}, {b.center.z:0.0})");

                // An east marker so the image's orientation is unambiguous.
                GameObject east = GameObject.CreatePrimitive(PrimitiveType.Cube);
                east.transform.position = new Vector3(8.5f, 506f, 0f);
                east.transform.localScale = new Vector3(1f, 0.2f, 1f);

                var camGo = new GameObject("TopCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 10f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.1f, 0.1f, 0.4f);
                cam.cullingMask = ~0;
                camGo.transform.position = new Vector3(0f, 560f, 0f);
                camGo.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                cam.nearClipPlane = 1f;
                cam.farClipPlane = 80f;
                var lightGo = new GameObject("TopLight");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 3f;
                lightGo.transform.rotation = Quaternion.Euler(60f, 30f, 0f);
                var rt = new RenderTexture(320, 320, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(320, 320, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 320, 320), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"piece-{prefab.name}.png"), tex.EncodeToPNG());
                RenderTexture.active = null;
                foreach (Object o in new Object[] { piece, east, camGo, lightGo, rt, tex }) Object.DestroyImmediate(o);
            }
            File.WriteAllText(Path.Combine(dir, "pieces.txt"), report.ToString());
            Debug.Log("[Gravelight] Pieces:\n" + report);
            EditorApplication.Exit(0);
        }
    }
}
