using System.Collections.Generic;
using System.IO;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The timbers of the house are solid oak. They wore a scan of an old door, moulded boards with rows of studs, so every beam
    /// and post looked like a strip of corrugated iron, and their edges were as sharp as a ruler's (model audit, 2026-12-25).
    /// </summary>
    public sealed class OakTests
    {
        private const string Materials = "Assets/Gravelight/Materials/";
        // Lines along the grain looked at across a picture, how many on either side of one it is held against, and how far it may
        // stand out from them, a share of their brightness: a joint, a moulding or a row of studs is a line; a streak in the grain is not.
        private const int Lines = 256, Beside = 6;
        private const float StandsOut = 0.15f;
        // Two sides that meet at more than this make a sharp edge, degrees.
        private const float Sharp = 60f;

        [TestCase("Manor_CeilingTimber", false)]
        [TestCase("Manor_CeilingTimberUp", true)]
        [TestCase("Manor_FrameTimber", true)]
        [TestCase("Manor_FrameTimberLevel", false)]
        [TestCase("Manor_BraceTimber", true)]
        public void TheWoodOfATimber_ShowsNoJointsMouldingsOrStuds(string wood, bool grainUp)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Materials + wood + ".mat");
            string path = AssetDatabase.GetAssetPath(material.GetTexture("_BaseColorMap"));
            Assert.IsNotEmpty(path, "it has a picture");
            var picture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(path)));
                float[] lines = AlongTheGrain(picture, grainUp);
                var wrong = new List<string>();
                for (int i = 0; i < Lines; i++)
                {
                    float around = 0f;
                    for (int k = -Beside; k <= Beside; k++) around += lines[(i + k + Lines) % Lines] / (2 * Beside + 1);
                    float off = lines[i] / around - 1f;
                    if (Mathf.Abs(off) > StandsOut) wrong.Add($"line {i} of {Lines}: {off:+0%;-0%}");
                }
                Assert.IsEmpty(wrong, $"{Path.GetFileName(path)}: {wrong.Count} lines stand out from those beside them:\n" + string.Join("\n", wrong));
            }
            finally
            {
                Object.DestroyImmediate(picture);
            }
        }

        // How bright each line of the picture along the grain is, linear light.
        private static float[] AlongTheGrain(Texture2D picture, bool grainUp)
        {
            Color32[] all = picture.GetPixels32();
            var sum = new float[Lines];
            int wide = picture.width, high = picture.height, across = grainUp ? wide : high;
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                    sum[(grainUp ? x : y) * Lines / across] += Mathf.GammaToLinearSpace(all[y * wide + x].g / 255f);
            return sum;
        }

        [TestCase(3f, 0.2f, 0.1f)]
        [TestCase(0.45f, 0.5f, 24f)]
        [TestCase(0.24f, 4f, 0.1f)]
        public void ATimber_HasItsLongEdgesWorn(float x, float y, float z)
        {
            Transform block = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            var level = new Material(Shader.Find("Hidden/InternalErrorShader"));
            var up = new Material(level);
            try
            {
                block.localScale = new Vector3(x, y, z);
                Timbers.Lay(block, new Timbers.Wood(level, up));
                Vector3 along = x > y && x > z ? Vector3.right : y > z ? Vector3.up : Vector3.forward;
                CollectionAssert.IsEmpty(SharpEdges(block, along));
                Mesh mesh = block.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.bounds.min, Is.EqualTo(Vector3.one * -0.5f), "it still fills its size");
                Assert.That(mesh.bounds.max, Is.EqualTo(Vector3.one * 0.5f));
            }
            finally
            {
                Object.DestroyImmediate(block.gameObject);
                Object.DestroyImmediate(level);
                Object.DestroyImmediate(up);
            }
        }

        // Edges that run along the block, where two of its sides meet at a sharp angle.
        private static List<string> SharpEdges(Transform block, Vector3 along)
        {
            Mesh mesh = block.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = System.Array.ConvertAll(mesh.vertices, block.TransformPoint);
            int[] corners = mesh.triangles;
            var sides = new Dictionary<(Vector3Int, Vector3Int), List<Vector3>>();
            Vector3Int Place(Vector3 p) => Vector3Int.RoundToInt(p * 10000f);
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = points[corners[i]], b = points[corners[i + 1]], c = points[corners[i + 2]], normal = Vector3.Cross(b - a, c - a).normalized;
                foreach ((Vector3 from, Vector3 to) in new[] { (a, b), (b, c), (c, a) })
                {
                    if (Vector3.Cross((to - from).normalized, along).sqrMagnitude > 1e-4f) continue;
                    Vector3Int p = Place(from), q = Place(to);
                    (Vector3Int, Vector3Int) edge = (p.x, p.y, p.z).CompareTo((q.x, q.y, q.z)) < 0 ? (p, q) : (q, p);
                    if (!sides.TryGetValue(edge, out List<Vector3> meet)) sides[edge] = meet = new List<Vector3>();
                    meet.Add(normal);
                }
            }
            Assert.GreaterOrEqual(sides.Count, 4, "edges along it");
            var sharp = new List<string>();
            foreach (KeyValuePair<(Vector3Int, Vector3Int), List<Vector3>> edge in sides)
            {
                Assert.AreEqual(2, edge.Value.Count, "two sides meet at every edge: there is no hole in it");
                float angle = Vector3.Angle(edge.Value[0], edge.Value[1]);
                if (angle > Sharp) sharp.Add($"{angle:0} degrees at {(Vector3)edge.Key.Item1 / 10000f}");
            }
            return sharp;
        }
    }
}
