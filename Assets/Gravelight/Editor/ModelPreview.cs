using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Renders a model's legacy animation at evenly spaced times into PNGs, so an imported clip can
    /// be inspected without opening the editor (e.g. to find which seconds of a long clip are the
    /// run). Writes to production/qa/evidence/model-preview/.
    /// </summary>
    internal static class ModelPreview
    {
        /// <summary>For -batchmode -executeMethod: preview the grey wolf, then exit.</summary>
        public static void GreyWolfFromCommandLine()
        {
            Preview("Assets/Gravelight/Models/GreyWolf/GreyWolf.gltf", "greywolf", 12);
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// For -executeMethod: renders every model under Assets/Gravelight/Models from +X, +Z and above
        /// into the folder given by -previewDir, and logs each one's size and parts.
        /// </summary>
        public static void AllFromCommandLine()
        {
            string dir = "production/qa/evidence/model-preview";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-previewDir") dir = args[i + 1];
            Directory.CreateDirectory(dir);
            var report = new System.Text.StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/Gravelight/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                string name = Path.GetFileName(Path.GetDirectoryName(path));
                GameObject model = Object.Instantiate(prefab);
                Bounds b = Bounds(model);
                report.AppendLine($"{name}: size {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} (x,y,z), centre {b.center}, min y {b.min.y:0.00}");
                var anim = model.GetComponentInChildren<Animation>();
                if (anim != null) foreach (AnimationState s in anim) report.AppendLine($"   clip '{s.name}' {s.length:0.00}s");
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                    report.AppendLine($"   part {r.name}: size {r.bounds.size.x:0.00} x {r.bounds.size.y:0.00} x {r.bounds.size.z:0.00}, centre {r.bounds.center}");
                Shoot(model, b, dir, name);
                Object.DestroyImmediate(model);
            }
            File.WriteAllText(Path.Combine(dir, "report.txt"), report.ToString());
            Debug.Log("[Gravelight] Model previews:\n" + report);
            EditorApplication.Exit(0);
        }

        private static void Shoot(GameObject model, Bounds b, string dir, string name)
        {
            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.38f, 0.42f);
            cam.nearClipPlane = 0.001f;
            var lightGo = new GameObject("PreviewLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 3f;
            var rt = new RenderTexture(384, 384, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(384, 384, TextureFormat.RGB24, false);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.001f);
            cam.farClipPlane = size * 20f;
            var views = new (string label, Vector3 dir)[] { ("fromX", Vector3.right), ("fromZ", Vector3.forward), ("fromTop", Vector3.up) };
            foreach (var v in views)
            {
                camGo.transform.position = b.center + v.dir * size * 1.6f;
                camGo.transform.rotation = Quaternion.LookRotation(-v.dir, v.dir == Vector3.up ? Vector3.forward : Vector3.up);
                lightGo.transform.rotation = Quaternion.LookRotation(-v.dir + new Vector3(0.3f, -0.4f, 0.2f));
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 384, 384), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"{name}-{v.label}.png"), tex.EncodeToPNG());
            }
            RenderTexture.active = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(lightGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        private static void Preview(string path, string name, int frames)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError("[Gravelight] No model at " + path);
                return;
            }
            string dir = Path.Combine("production", "qa", "evidence", "model-preview");
            Directory.CreateDirectory(dir);

            GameObject model = Object.Instantiate(prefab);
            var anim = model.GetComponentInChildren<Animation>();
            AnimationState state = null;
            if (anim != null) foreach (AnimationState s in anim) { state = s; break; }

            Bounds b = Bounds(model);
            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.25f, 0.27f, 0.3f);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            camGo.transform.position = b.center + new Vector3(size * 1.4f, size * 0.5f, size * 0.2f);
            camGo.transform.LookAt(b.center);
            var lightGo = new GameObject("PreviewLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 3f;
            lightGo.transform.rotation = Quaternion.Euler(40f, -60f, 0f);

            var rt = new RenderTexture(512, 384, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(512, 384, TextureFormat.RGB24, false);
            float length = state != null ? state.length : 0f;
            for (int i = 0; i < frames; i++)
            {
                float t = frames > 1 ? length * i / (frames - 1) : 0f;
                if (state != null)
                {
                    state.enabled = true;
                    state.weight = 1f;
                    state.time = t;
                    anim.Sample();
                }
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 512, 384), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"{name}-{i:00}-{t:0.0}s.png"), tex.EncodeToPNG());
            }
            RenderTexture.active = null;
            Debug.Log($"[Gravelight] Previewed {name}: clip '{state?.name}' {length:0.00}s, bounds {b.size}.");
            Object.DestroyImmediate(model);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(lightGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(go.transform.position, Vector3.one);
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
