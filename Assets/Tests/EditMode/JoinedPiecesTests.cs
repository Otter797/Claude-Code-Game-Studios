using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// When the game is built, the parts of houses and furniture are joined (<see cref="JoinedPieces"/>). Nobody may see that: every face
    /// stays where it was and looks where it looked, and what a script holds or hides is still there.
    /// </summary>
    public sealed class JoinedPiecesTests
    {
        private Scene _scene;

        [TearDown]
        public void Close()
        {
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [TestCase("AshfordManorGreybox", 3500)]
        [TestCase("UndercityGreybox", 900)]
        public void Joined_AMapLooksTheSame_AndIsOfFarFewerParts(string map, int most)
        {
            _scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            Dictionary<string, double[]> before = Faces(out int parts);
            Dictionary<string, int> held = Held(), roofs = Roofs();

            (int joined, int pieces) = JoinedPieces.Join(_scene);

            Dictionary<string, double[]> after = Faces(out int left);
            TestContext.WriteLine($"{map}: {parts} parts, {joined} of them joined into {pieces}, {left} left");
            Assert.Greater(joined, pieces * 3, "parts that were joined, against what came of them");
            Assert.AreEqual(parts - joined + pieces, left, "parts on the map");
            Assert.Less(left, most, $"parts on the map; there were {parts}");
            CollectionAssert.AreEquivalent(before.Keys, after.Keys, "materials, and how they are drawn");
            foreach (string stuff in before.Keys)
                for (int i = 0; i < before[stuff].Length; i++)
                    Assert.AreEqual(before[stuff][i], after[stuff][i], 0.002 * before[stuff][1] + 0.01, $"{stuff}: {What[i]}");
            CollectionAssert.AreEquivalent(held, Held(), "what the scripts hold");
            CollectionAssert.AreEquivalent(roofs, Roofs(), "the faces under each roof, which the map tour lifts off by its name");
            foreach (MeshRenderer r in All<MeshRenderer>().Where(r => r.name == "Joined" && r.transform.root.Find("Decor") is Transform decor && r.transform.IsChildOf(decor)))
                Assert.IsNotNull(r.GetComponentInParent<DistanceCull>(), $"{r.transform.parent.name} is hidden from afar, and all of it at once");
        }

        [Test]
        public void OtherCode_ThanInTheLastBuild_HasTheMapsPackedAgain()
        {
            Assert.IsTrue(File.Exists(JoinedPieces.Code), "the code is where a build looks for it");
            string place = Path.Combine(Path.GetTempPath(), "GravelightTest_" + Path.GetRandomFileName()), packed = Path.Combine(place, "Packed", "Win64");
            string code = Path.Combine(place, "code.cs"), mark = Path.Combine(place, "mark.txt"), list = Path.Combine(packed, "DataBuildDirtyInfo.json"), map = Path.Combine(packed, "level0");
            Directory.CreateDirectory(packed);
            try
            {
                File.WriteAllText(code, "one way of joining");
                File.WriteAllText(map, "a packed map");

                File.WriteAllText(list, "what Unity has packed");
                Assert.IsTrue(JoinedPieces.PackAgainIfChanged(code, mark, place), "nothing is known of an earlier build");
                Assert.IsFalse(File.Exists(list), "the list, after nothing was known");

                File.WriteAllText(list, "what Unity has packed");
                Assert.IsFalse(JoinedPieces.PackAgainIfChanged(code, mark, place), "the same code as before");
                Assert.IsTrue(File.Exists(list), "the list, with the same code");

                File.WriteAllText(code, "another way of joining");
                Assert.IsTrue(JoinedPieces.PackAgainIfChanged(code, mark, place), "other code");
                Assert.IsFalse(File.Exists(list), "the list, with other code");
                Assert.IsTrue(File.Exists(map), "nothing but the list is thrown away");
            }
            finally
            {
                Directory.Delete(place, true);
            }
        }

        // What is counted of all the faces of a material: how many there are, how large they are together, where they are, where they look, which way round
        // their corners go, how their picture lies on them, and where that runs.
        private static readonly string[] What =
        {
            "faces", "their size", "their place, x", "y", "z", "where they look, x", "y", "z", "where their corners look, x", "y", "z", "their picture, u", "v", "where it runs, x", "y", "z",
        };

        private Dictionary<string, double[]> Faces(out int parts)
        {
            var sums = new Dictionary<string, double[]>();
            parts = 0;
            foreach (MeshRenderer r in All<MeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy))
            {
                Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                parts++;
                Matrix4x4 at = r.localToWorldMatrix, turned = at.inverse.transpose;
                Vector3[] points = System.Array.ConvertAll(mesh.vertices, at.MultiplyPoint3x4), looks = System.Array.ConvertAll(mesh.normals, n => turned.MultiplyVector(n).normalized);
                Vector3[] along = System.Array.ConvertAll(mesh.tangents, t => at.MultiplyVector(t).normalized);
                Vector2[] picture = mesh.uv;
                float side = at.determinant < 0f ? -1f : 1f;
                for (int part = 0; part < mesh.subMeshCount; part++)
                {
                    Material stuff = r.sharedMaterials[Mathf.Min(part, r.sharedMaterials.Length - 1)];
                    string name = $"{(stuff != null ? AssetDatabase.GetAssetPath(stuff) + "/" + stuff.name : "none")} {r.shadowCastingMode} {r.renderingLayerMask}";
                    if (!sums.TryGetValue(name, out double[] sum)) sums.Add(name, sum = new double[What.Length]);
                    int[] corners = mesh.GetTriangles(part);
                    for (int i = 0; i < corners.Length; i += 3)
                    {
                        int a = corners[i], b = corners[i + 1], c = corners[i + 2];
                        Vector3 cross = Vector3.Cross(points[b] - points[a], points[c] - points[a]) * (0.5f * side), middle = (points[a] + points[b] + points[c]) / 3f;
                        float size = cross.magnitude;
                        sum[0]++;
                        sum[1] += size;
                        for (int k = 0; k < 3; k++)
                        {
                            sum[2 + k] += middle[k] * size;
                            if (looks.Length > 0) sum[5 + k] += (looks[a] + looks[b] + looks[c])[k] / 3f * Mathf.Abs(middle[(k + 1) % 3]) * size;
                            sum[8 + k] += cross[k] * Mathf.Abs(middle[(k + 1) % 3]);
                            if (along.Length > 0) sum[13 + k] += (along[a] + along[b] + along[c])[k] / 3f * Mathf.Abs(middle[(k + 1) % 3]) * size;
                        }
                        if (picture.Length == 0) continue;
                        Vector2 uv = (picture[a] + picture[b] + picture[c]) / 3f;
                        sum[11] += uv.x * size;
                        sum[12] += uv.y * size;
                    }
                }
            }
            return sums;
        }

        // Of every script: how many things of the map it holds.
        private Dictionary<string, int> Held()
        {
            var held = new Dictionary<string, int>();
            foreach (MonoBehaviour script in All<MonoBehaviour>().Where(s => s != null))
            {
                int number = 0;
                SerializedProperty p = new SerializedObject(script).GetIterator();
                while (p.Next(true))
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null) number++;
                held[$"{script.GetType().Name} {script.GetInstanceID()}"] = number;
            }
            return held;
        }

        // Of every roof and ceiling, by its name: how many faces it has.
        private Dictionary<string, int> Roofs()
        {
            var roofs = new Dictionary<string, int>();
            foreach (Transform roof in All<Transform>().Where(t => t.name.StartsWith("Roof_")))
            {
                string name = $"{roof.parent.name}/{roof.name}";
                roofs.TryGetValue(name, out int faces);
                roofs[name] = faces + roof.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => f.sharedMesh.triangles.Length / 3);
            }
            return roofs;
        }

        private IEnumerable<T> All<T>() where T : Component => _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));
    }
}
