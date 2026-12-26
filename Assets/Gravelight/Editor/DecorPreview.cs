using System.IO;
using Gravelight.Config;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Renders every decor catalogue entry as the game stands it (size, turn and tilt applied, yaw 0)
    /// from the front (+Z, the side a piece shows the room) and from above-front, so a piece that
    /// faces the wrong way or lies on its side shows up without walking the manor.
    /// Run with -executeMethod Gravelight.EditorTools.DecorPreview.FromCommandLine -previewDir &lt;dir&gt;.
    /// </summary>
    internal static class DecorPreview
    {
        public static void FromCommandLine()
        {
            string dir = "Temp/decor-preview";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-previewDir") dir = args[i + 1];
            string only = null;
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-only") only = "," + args[i + 1] + ",";
            Directory.CreateDirectory(dir);
            var report = new System.Text.StringBuilder();
            PropModels props = Step1GreyboxMenu.LoadOrCreate<PropModels>("PropModels");
            DecorAssets.FillCatalog(props);
            if (props.KitOpenFloor != null)
            {
                GameObject f = Object.Instantiate(props.KitOpenFloor);
                Bounds fb = ModelFit.LocalBounds(f.transform, f);
                report.AppendLine($"KitOpenFloor bounds min {fb.min} max {fb.max}");
                Object.DestroyImmediate(f);
            }
            foreach (DecorEntry e in props.Decor.Entries)
            {
                if (only != null && !only.Contains("," + e.Id + ",")) continue;
                var holder = new GameObject(e.Id).transform;
                GameObject model = ModelFit.Place(e.Model, holder, e.Measure, e.Size, e.Yaw, string.IsNullOrEmpty(e.Part) ? null : e.Part, tilt: e.Tilt);
                Bounds b = ModelFit.LocalBounds(holder, model);
                report.AppendLine($"{e.Id}: size {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} min y {b.min.y:0.00} centre {b.center.x:0.00},{b.center.z:0.00}");
                Shoot(b, dir, e.Id, only != null);
                Object.DestroyImmediate(holder.gameObject);
            }
            File.WriteAllText(Path.Combine(dir, "report.txt"), report.ToString());
            EditorApplication.Exit(0);
        }

        private static void Shoot(Bounds b, string dir, string name, bool allSides)
        {
            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.38f, 0.42f);
            cam.nearClipPlane = 0.001f;
            var lightGo = new GameObject("PreviewLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.4f;
            var rt = new RenderTexture(256, 256, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(256, 256, TextureFormat.RGB24, false);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.001f);
            cam.farClipPlane = size * 20f;
            var views = new (string label, Vector3 dir)[] { ("front", Vector3.forward), ("high", new Vector3(0.5f, 0.8f, 1f).normalized) };
            if (allSides) views = new (string label, Vector3 dir)[] { ("front", Vector3.forward), ("high", Vector3.right), ("left", Vector3.left), ("back", Vector3.back) };
            foreach (var v in views)
            {
                camGo.transform.position = b.center + v.dir * size * 1.7f;
                camGo.transform.rotation = Quaternion.LookRotation(-v.dir, Vector3.up);
                lightGo.transform.rotation = Quaternion.LookRotation(-v.dir + new Vector3(0.3f, -0.4f, 0.2f));
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"{name}-{v.label}.png"), tex.EncodeToPNG());
            }
            RenderTexture.active = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(lightGo);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
