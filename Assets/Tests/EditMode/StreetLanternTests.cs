using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The lanterns on the city's houses, beside the yard's gate and beside the manor's door hang free from a hook. Their brackets were
    /// placed as if a lantern were measured from its middle, and it stands on its foot: every bracket ran into the middle of its
    /// lantern, and on the houses the upper half of it was in the beam over it (2026-12-26).
    /// </summary>
    public sealed class StreetLanternTests
    {
        private const string Map = "Assets/Gravelight/Scenes/AshfordManorGreybox.unity";
        // How much of a lantern's outline does not count, and how near to its top the hook has to come, metres.
        private const float Skin = 0.006f, Reach = 0.025f;

        private Scene _scene;

        [TearDown]
        public void Close()
        {
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [Test]
        public void EveryLantern_HangsFromAHook_AndIsInNothing()
        {
            _scene = EditorSceneManager.OpenScene(Map, OpenSceneMode.Additive);
            Transform[] all = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).ToArray();
            Transform[] lanterns = all.Where(t => t.name == "StreetLantern").ToArray();
            MeshRenderer[] blocks = all.Select(t => t.GetComponent<MeshRenderer>()).Where(r => r != null && r.enabled && IsABlock(r)).ToArray();
            Assert.Greater(lanterns.Length, 8, "lanterns looked at");
            Assert.Greater(blocks.Length, 500, "blocks looked at");
            var wrong = new List<string>();
            foreach (Transform lantern in lanterns)
            {
                Renderer[] model = lantern.Find("Model").GetComponentsInChildren<Renderer>();
                Bounds b = model[0].bounds;
                foreach (Renderer r in model) b.Encapsulate(r.bounds);
                var top = new Vector3(b.center.x, b.max.y, b.center.z);
                MeshRenderer through = blocks.FirstOrDefault(r => !r.transform.IsChildOf(lantern) && r.bounds.Intersects(b) && Places(b).Any(p => Holds(r.transform, p)));
                if (through != null) wrong.Add($"the lantern at {top:0.00} is in the {through.name} of {through.transform.parent.name}");
                MeshFilter hook = lantern.Find("Hook") is Transform found && found != null ? found.GetComponent<MeshFilter>() : null;
                if (hook == null) wrong.Add($"the lantern at {top:0.00} has no hook");
                else
                {
                    float off = hook.sharedMesh.vertices.Min(v => (hook.transform.TransformPoint(v) - top).magnitude);
                    if (off > Reach) wrong.Add($"the hook of the lantern at {top:0.00} is {off * 100f:0} cm from it");
                }
            }
            Assert.IsEmpty(wrong, $"{wrong.Count} at {lanterns.Length} lanterns:\n" + string.Join("\n", wrong.Take(24)));
        }

        private static bool IsABlock(MeshRenderer r) =>
            r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null && (f.sharedMesh.bounds.size - Vector3.one).magnitude < 0.01f && f.sharedMesh.bounds.center.magnitude < 0.01f;

        private static bool Holds(Transform block, Vector3 at)
        {
            Vector3 p = block.InverseTransformPoint(at);
            return Mathf.Abs(p.x) < 0.5f && Mathf.Abs(p.y) < 0.5f && Mathf.Abs(p.z) < 0.5f;
        }

        // Places all over a lantern.
        private static IEnumerable<Vector3> Places(Bounds b)
        {
            Vector3 from = b.min + Vector3.one * Skin, to = b.max - Vector3.one * Skin;
            for (int x = 0; x <= 4; x++)
                for (int y = 0; y <= 12; y++)
                    for (int z = 0; z <= 4; z++)
                        yield return new Vector3(Mathf.Lerp(from.x, to.x, x / 4f), Mathf.Lerp(from.y, to.y, y / 12f), Mathf.Lerp(from.z, to.z, z / 4f));
        }
    }
}
