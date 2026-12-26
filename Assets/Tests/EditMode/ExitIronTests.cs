using System.Collections.Generic;
using System.Linq;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The gates that bar a way out, on the maps as they are built. They were five square bars, each thicker than an arm, with room
    /// for a child to slip through between them (2026-12-26).
    /// </summary>
    public sealed class ExitIronTests
    {
        // How near together the looks through a gate are; how high the lowest and the highest one is, and how far apart they are, metres.
        private const float Fine = 0.004f, Lowest = 0.25f, Highest = 2.45f, Rows = 0.1f;
        // The widest hole that may be in a gate, how thick its bars may be, and how much of the way they may take away.
        private const float Hole = 0.21f, Bar = 0.04f, Hidden = 0.5f;

        private Scene _scene;
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void Close()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [TestCase("UndercityGreybox")]
        [TestCase("AshfordManorGreybox")]
        public void ABarredGate_LetsNobodyThrough_AndHasThinBars(string map)
        {
            _scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            ExitPoint[] gates = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ExitPoint>()).ToArray();
            Assert.AreEqual(4, gates.Length, "gates on the map");
            foreach (Collider c in _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Collider>(true))) c.enabled = false;
            var wrong = new List<string>();
            foreach (ExitPoint gate in gates)
            {
                Transform bars = gate.transform.Find("Bars");
                foreach (MeshFilter part in bars.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!part.GetComponent<Renderer>().enabled) continue;
                    var copy = new GameObject("Bars");
                    _made.Add(copy);
                    copy.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
                    copy.transform.localScale = part.transform.lossyScale;
                    copy.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                }
                Physics.SyncTransforms();
                float half = Mathf.Abs(gate.transform.Find("PostRight").localPosition.x) - gate.transform.Find("PostRight").localScale.x * 0.5f;
                int looks = 0, met = 0;
                float widest = 0f, at = 0f;
                var bar = new List<float>();
                for (float y = Lowest; y < Highest; y += Rows)
                {
                    float open = 0f, shut = 0f;
                    for (float x = -half + Fine * 0.5f; x < half; x += Fine)
                    {
                        looks++;
                        bool blocked = Physics.Raycast(gate.transform.TransformPoint(x, y, 0.4f), -gate.transform.forward, 0.8f);
                        if (blocked)
                        {
                            met++;
                            shut += Fine;
                            open = 0f;
                            continue;
                        }
                        if (shut > 0f) bar.Add(shut);
                        shut = 0f;
                        open += Fine;
                        if (open > widest) (widest, at) = (open, y);
                    }
                }
                bar.Sort();
                float thick = bar.Count > 0 ? bar[bar.Count / 2] : 0f;
                if (widest > Hole) wrong.Add($"{gate.DisplayName}: a hole {widest:0.00} m wide at {at:0.0} m");
                if (thick > Bar) wrong.Add($"{gate.DisplayName}: bars {thick * 100f:0.0} cm thick");
                if (met > looks * Hidden) wrong.Add($"{gate.DisplayName}: hides {100f * met / looks:0} % of what is behind it");
                foreach (GameObject copy in _made) copy.GetComponent<Collider>().enabled = false;
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }
    }
}
