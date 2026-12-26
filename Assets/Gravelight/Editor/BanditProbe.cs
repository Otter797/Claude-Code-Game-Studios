using System.IO;
using Gravelight.Config;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>Logs how tall the bandit model stands in the game and where its bones lie through the death clip.</summary>
    internal static class BanditProbe
    {
        public static void FromCommandLine()
        {
            var sb = new System.Text.StringBuilder();
            var config = AssetDatabase.LoadAssetAtPath<BanditConfig>("Assets/Gravelight/Config/BanditConfig.asset");
            var root = new GameObject("Probe").transform;
            GameObject model = ModelFit.Place(config.Model, root, ModelFit.Measure.LongestHorizontal, config.ModelLength, config.ModelYaw,
                measurePart: string.IsNullOrEmpty(config.ModelMeasurePart) ? null : config.ModelMeasurePart, keepAnimation: true);
            model.transform.localPosition += Vector3.down * config.ModelSink;
            var fighter = AssetDatabase.LoadAssetAtPath<FighterConfig>("Assets/Gravelight/Config/FighterConfig.asset");
            sb.AppendLine($"sink {config.ModelSink}, stance {config.StanceHeight}, player {fighter.StandingHeight}");
            var anim = model.GetComponentInChildren<Animation>();
            sb.AppendLine($"model length {config.ModelLength}, body height {config.BodyHeight}, wrapper pos {model.transform.localPosition}, scale {model.transform.localScale}");
            foreach (AnimationState s in anim)
            {
                foreach (float k in new[] { 0f, 0.5f, 0.75f, 1f })
                {
                    s.enabled = true; s.weight = 1f; s.time = s.length * k;
                    anim.Sample();
                    float lo = float.MaxValue, hi = float.MinValue; string loName = "", hiName = "";
                    foreach (Transform t in anim.GetComponentsInChildren<Transform>())
                    {
                        if (t.childCount == 0 && t.GetComponent<Renderer>() != null) continue;
                        if (t.position.y < lo) { lo = t.position.y; loName = t.name; }
                        if (t.position.y > hi) { hi = t.position.y; hiName = t.name; }
                    }
                    sb.AppendLine($"{s.name} {s.length:0.00}s @{k:0.00}: bones from {lo:0.00} ({loName}) to {hi:0.00} ({hiName})");
                    s.enabled = false;
                }
            }
            string[] args = System.Environment.GetCommandLineArgs();
            string outFile = "Temp/bandit-probe.txt";
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-probeOut") outFile = args[i + 1];
            File.WriteAllText(outFile, sb.ToString());
            EditorApplication.Exit(0);
        }
    }
}
