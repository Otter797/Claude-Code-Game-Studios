using System;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Dressed stones laid end to end: which way they face, where their joints are, how their ends are closed, and the lines they follow.</summary>
    public sealed class MasonryTests
    {
        private const float Tolerance = 0.0025f;   // a stone may stand 2 mm out of line
        private const float Wide = 0.2f, High = 0.1f;

        // A bar seen on three sides (not on the one it lies with): its right side, its top, its left side.
        private static readonly List<Masonry.Point> Bar = Masonry.Outline(Masonry.Flat(new Vector2(Wide, 0f), new Vector2(Wide, High)),
            Masonry.Flat(new Vector2(Wide, High), new Vector2(0f, High)), Masonry.Flat(new Vector2(0f, High), new Vector2(0f, 0f)));

        // A step: an outline with a corner that goes in.
        private static readonly List<Masonry.Point> Stair = Masonry.Outline(Masonry.Flat(new Vector2(0.4f, 0f), new Vector2(0.4f, 0.1f)), Masonry.Flat(new Vector2(0.4f, 0.1f), new Vector2(0.1f, 0.1f)),
            Masonry.Flat(new Vector2(0.1f, 0.1f), new Vector2(0.1f, 0.5f)), Masonry.Flat(new Vector2(0.1f, 0.5f), new Vector2(0f, 0.5f)), Masonry.Flat(new Vector2(0f, 0.5f), new Vector2(0f, 0f)));

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
                if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private Mesh Laid(Action<Masonry> lay)
        {
            var stones = new Masonry();
            lay(stones);
            Mesh mesh = stones.ToMesh("Laid");
            _made.Add(mesh);
            return mesh;
        }

        private static Func<float, Masonry.Place> AlongZ => Masonry.Straight(new Vector3(1f, 2f, 3f), Vector3.forward, Vector3.right, Vector3.up);

        // Every triangle: its middle, the way it is seen from (its length: its area), and the mean of what its corners say.
        private static IEnumerable<(Vector3 middle, Vector3 seen, Vector3 said)> Faces(Mesh mesh)
        {
            Vector3[] p = mesh.vertices, n = mesh.normals;
            int[] t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
                yield return ((p[t[i]] + p[t[i + 1]] + p[t[i + 2]]) / 3f, Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]) * 0.5f, (n[t[i]] + n[t[i + 1]] + n[t[i + 2]]) / 3f);
        }

        [Test]
        public void ARunOfStones_ReachesFromEndToEnd_AndIsAsBigAsItsOutline()
        {
            Mesh mesh = Laid(s => s.Run(AlongZ, 3f, 0.6f, Bar, 1, ends: true));
            Bounds b = mesh.bounds;
            Assert.AreEqual(3f, b.min.z, 1e-4f, "from the start of the line");
            Assert.AreEqual(6f, b.max.z, 1e-4f, "to its end");
            Assert.AreEqual(1f, b.min.x, Tolerance);
            Assert.AreEqual(1f + Wide, b.max.x, Tolerance);
            Assert.AreEqual(2f + High, b.max.y, Tolerance);
        }

        [Test]
        public void EveryFace_IsSeenFromOutside()
        {
            var middle = new Vector3(1f + Wide * 0.5f, 2f + High * 0.5f, 4.5f);
            int count = 0;
            foreach ((Vector3 at, Vector3 seen, Vector3 said) in Faces(Laid(s => s.Run(AlongZ, 3f, 0.6f, Bar, 1, ends: true))))
            {
                Vector3 way = seen.normalized;
                Assert.Greater(Vector3.Dot(way, said), 0.3f, $"at {at}: lit from the side it is seen from");
                // Whatever does not face along the line faces away from the line through the bar's middle.
                if (Mathf.Abs(way.z) < 0.9f) Assert.Greater(Vector3.Dot(way, Vector3.ProjectOnPlane(at - middle, Vector3.forward)), 0f, $"at {at}: it faces outward");
                count++;
            }
            Assert.Greater(count, 60, "there are stones to look at");
        }

        [Test]
        public void StonesOfOneRun_AreParted_ByWornJoints()
        {
            Mesh mesh = Laid(s => s.Run(AlongZ, 3f, 0.6f, Bar, 1, ends: true));
            // Along its top: the places where it is as deep as a joint.
            Vector3[] points = mesh.vertices, facing = mesh.normals;
            List<float> deep = Enumerable.Range(0, points.Length).Where(i => facing[i].y > 0.5f && Mathf.Abs(points[i].y - (2f + High - Masonry.JointDeep)) < Tolerance).Select(i => points[i].z).ToList();
            deep.Sort();
            var joints = new List<float>();
            foreach (float z in deep)
                if (joints.Count == 0 || z - joints[joints.Count - 1] > 0.05f) joints.Add(z);
            Assert.AreEqual(6, joints.Count, "five stones: four joints between them and a worn end on either side, at " + string.Join(", ", joints));
            for (int i = 0; i + 1 < joints.Count; i++) Assert.That(joints[i + 1] - joints[i], Is.InRange(0.35f, 0.85f), "no stone is very much longer or shorter than asked for");
        }

        [Test]
        public void NoTwoStones_ShowTheSamePatchOfThePicture()
        {
            Mesh mesh = Laid(s => s.Run(AlongZ, 3f, 0.6f, Bar, 1));
            int each = mesh.vertexCount / 5;
            List<Vector2> starts = Enumerable.Range(0, 5).Select(i => mesh.uv[i * each]).ToList();
            for (int i = 0; i < starts.Count; i++)
                for (int k = i + 1; k < starts.Count; k++) Assert.Greater((starts[i] - starts[k]).magnitude, 0.02f, $"stones {i} and {k}");
        }

        [Test]
        public void ThePicture_IsLaidOnInMetres()
        {
            Mesh mesh = Laid(s => s.Run(AlongZ, 3f, 0.6f, Bar, 1, curved: true));
            Vector3[] p = mesh.vertices;
            Vector2[] uv = mesh.uv;
            int[] t = mesh.triangles;
            float world = 0f, picture = 0f;
            for (int i = 0; i < t.Length; i += 3)
            {
                world += Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]).magnitude * 0.5f;
                Vector2 a = uv[t[i + 1]] - uv[t[i]], b = uv[t[i + 2]] - uv[t[i]];
                picture += Mathf.Abs(a.x * b.y - a.y * b.x) * 0.5f;
            }
            Assert.AreEqual(1f, picture / world, 0.03f, "a metre of stone shows a metre of the picture");
        }

        [Test]
        public void AClosedEnd_CoversTheWholeOutline_EvenWithACornerThatGoesIn()
        {
            // Without joints nothing is worn off, so the ends are as big as the outline: 0.4 x 0.1 and 0.1 x 0.4 on top of it.
            foreach (float way in new[] { -1f, 1f })
            {
                float area = Faces(Laid(s => s.Run(AlongZ, 1f, 1f, Stair, 1, ends: true, joints: false))).Where(f => f.seen.normalized.z * way > 0.99f).Sum(f => f.seen.magnitude);
                Assert.AreEqual(0.08f, area, 1e-4f, way < 0f ? "the near end" : "the far end");
            }
            Assert.IsFalse(Faces(Laid(s => s.Run(AlongZ, 1f, 1f, Stair, 1, joints: false))).Any(f => Mathf.Abs(f.seen.normalized.z) > 0.99f), "not asked for, the ends stay open");
        }

        [Test]
        public void AnArc_KeepsItsRadius_AndEndsWhereItShould()
        {
            var middle = new Vector3(5f, 1f, -2f);
            Func<float, Masonry.Place> line = Masonry.Arc(middle, Vector3.left, Vector3.up, 2f, Vector3.back);
            for (float s = 0f; s <= Mathf.PI * 2f; s += 0.3f)
            {
                Masonry.Place p = line(s);
                Assert.AreEqual(2f, (p.At - middle).magnitude, 1e-4f);
                Assert.AreEqual(0f, Vector3.Dot(p.Along, p.Right), 1e-4f, "it runs square to the radius");
                Assert.AreEqual(1f, Vector3.Dot(p.Right, (p.At - middle).normalized), 1e-4f, "its right is outward");
                Assert.AreEqual(Vector3.back, p.Up);
            }
            Assert.Less((line(0f).At - (middle + Vector3.left * 2f)).magnitude, 1e-4f, "from the left");
            Assert.Less((line(Mathf.PI).At - (middle + Vector3.up * 2f)).magnitude, 1e-4f, "a quarter round to the top");
        }

        [Test]
        public void ACurve_IsAsLongAsItsPoints_AndItsUpIsAwayFromBelow()
        {
            // Half a circle of radius 4 over the floor, as under a barrel vault.
            List<Vector3> through = Enumerable.Range(0, 33).Select(i => new Vector3(-4f * Mathf.Cos(Mathf.PI * i / 32f), 4.5f + 4f * Mathf.Sin(Mathf.PI * i / 32f), 7f)).ToList();
            Func<float, Masonry.Place> line = Masonry.Curve(through, new Vector3(0f, -10f, 7f), out float length);
            Assert.AreEqual(Mathf.PI * 4f, length, 0.02f);
            Assert.Less((line(0f).At - through[0]).magnitude, 1e-4f);
            Assert.Less((line(length).At - through[32]).magnitude, 1e-4f);
            for (float s = 0f; s <= length; s += 0.5f)
            {
                Masonry.Place p = line(s);
                Assert.AreEqual(1f, Mathf.Abs(p.Right.z), 1e-3f, "its right is level, across the vault");
                Assert.Greater(Vector3.Dot(p.Up, (p.At - new Vector3(0f, 4.5f, 7f)).normalized), 0.98f, "its up is out of the vault");
            }
        }

        [Test]
        public void ACircle_MeetsItself()
        {
            Mesh mesh = Laid(s => s.Run(Masonry.Arc(Vector3.zero, Vector3.right, Vector3.forward, 1f, Vector3.up), Mathf.PI * 2f, 1f, Bar, 1, curved: true, joints: false));
            // Every edge of it that belongs to one triangle only is on the open side below.
            Vector3[] p = mesh.vertices;
            int[] t = mesh.triangles;
            string Key(Vector3 v) => $"{Mathf.RoundToInt(v.x * 2000f)},{Mathf.RoundToInt(v.y * 2000f)},{Mathf.RoundToInt(v.z * 2000f)}";
            var edges = new Dictionary<string, (int count, Vector3 middle)>();
            for (int i = 0; i < t.Length; i++)
            {
                Vector3 a = p[t[i]], b = p[t[i % 3 == 2 ? i - 2 : i + 1]];
                string ka = Key(a), kb = Key(b), key = string.CompareOrdinal(ka, kb) < 0 ? ka + "|" + kb : kb + "|" + ka;
                edges.TryGetValue(key, out (int count, Vector3 middle) known);
                edges[key] = (known.count + 1, (a + b) * 0.5f);
            }
            foreach ((int count, Vector3 middle) in edges.Values)
                if (count == 1) Assert.AreEqual(0f, middle.y, 0.001f, $"an open edge at {middle}");
        }

        [Test]
        public void WhatIsPutUp_IsLookedAt_AndNotBumpedInto()
        {
            var parent = new GameObject("Parent");
            _made.Add(parent);
            var stones = new Masonry();
            Assert.IsNull(stones.Put(parent.transform, "None", null), "nothing laid, nothing put up");
            stones.Run(AlongZ, 3f, 0.6f, Bar, 1);
            MeshRenderer put = stones.Put(parent.transform, "Some", null);
            _made.Add(put.GetComponent<MeshFilter>().sharedMesh);
            Assert.AreEqual(parent.transform, put.transform.parent);
            Assert.IsNull(put.GetComponent<Collider>());
            Assert.IsTrue(put.gameObject.isStatic);
        }
    }
}
