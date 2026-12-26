using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// Dressed stone, laid stone by stone and gathered into one mesh: plinths, cornices, door frames, corbels, the ribs of a
    /// vault. Each stone has its edges worn down into the joints beside it, stands a hair out of line, and shows its own patch of
    /// the stone's picture, which is laid on in metres.
    /// <example><code>
    /// var stones = new Masonry();
    /// stones.Run(Masonry.Straight(from, along, outward, Vector3.up), 6f, 0.9f, outline, kind: 1);
    /// Mesh plinth = stones.ToMesh("Plinth");
    /// </code></example>
    /// </summary>
    public sealed class Masonry
    {
        /// <summary>How deep a joint is, and how much of the edge of the stone on either side of it is worn into it, metres.</summary>
        public const float JointDeep = 0.008f, JointWide = 0.012f;
        // How far out of line a stone may stand, metres; and how far apart the rings of a stone on a curved line are at most.
        private const float Uneven = 0.002f, Ring = 0.12f;
        // How far the worn edge leans towards the joint at its foot: 1 would be 45 degrees.
        private const float LeanAtJoint = 0.8f;

        /// <summary>A place on a line that stones are laid along: where it is, which way it runs, and the two ways across it an outline is drawn in.</summary>
        public readonly struct Place
        {
            public readonly Vector3 At, Along, Right, Up;

            public Place(Vector3 at, Vector3 along, Vector3 right, Vector3 up) => (At, Along, Right, Up) = (at, along, right, up);
        }

        /// <summary>A point of an outline: how far to the right and how far up, and the way the stone faces there.</summary>
        public readonly struct Point
        {
            public readonly Vector2 At, Facing;

            public Point(Vector2 at, Vector2 facing) => (At, Facing) = (at, facing);
        }

        private readonly List<Vector3> _points = new List<Vector3>(), _normals = new List<Vector3>();
        private readonly List<Vector2> _picture = new List<Vector2>();
        private readonly List<int> _corners = new List<int>();

        /// <summary>How many triangles there are so far.</summary>
        public int Triangles => _corners.Count / 3;

        // ---- Lines ----

        /// <summary>A straight line from a place.</summary>
        public static Func<float, Place> Straight(Vector3 from, Vector3 along, Vector3 right, Vector3 up) => s => new Place(from + along * s, along, right, up);

        /// <summary>Part of a circle: from <paramref name="start"/> (of length 1, seen from the middle) towards <paramref name="towards"/>. An outline's right is outward there, and its up is <paramref name="up"/>.</summary>
        public static Func<float, Place> Arc(Vector3 middle, Vector3 start, Vector3 towards, float radius, Vector3 up) => s =>
        {
            float a = s / radius;
            Vector3 outward = start * Mathf.Cos(a) + towards * Mathf.Sin(a), along = towards * Mathf.Cos(a) - start * Mathf.Sin(a);
            return new Place(middle + outward * radius, along, outward, up);
        };

        /// <summary>
        /// A curve through these points, close together. An outline's up is away from <paramref name="below"/>, square to the curve,
        /// and its right is level.
        /// </summary>
        public static Func<float, Place> Curve(IReadOnlyList<Vector3> through, Vector3 below, out float length)
        {
            var far = new float[through.Count];
            for (int i = 1; i < far.Length; i++) far[i] = far[i - 1] + (through[i] - through[i - 1]).magnitude;
            length = far[far.Length - 1];
            Vector3 Way(int i) => (through[Mathf.Min(i + 1, through.Count - 1)] - through[Mathf.Max(i - 1, 0)]).normalized;
            return s =>
            {
                int i = 0;
                while (i < far.Length - 2 && far[i + 1] < s) i++;
                float share = Mathf.Clamp01((s - far[i]) / Mathf.Max(1e-6f, far[i + 1] - far[i]));
                Vector3 at = Vector3.Lerp(through[i], through[i + 1], share), along = Vector3.Lerp(Way(i), Way(i + 1), share).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, along);
                right = right.sqrMagnitude < 1e-6f ? Vector3.right : right.normalized;
                Vector3 up = Vector3.Cross(along, right).normalized;
                if (Vector3.Dot(up, at - below) < 0f) up = -up;
                return new Place(at, along, right, up);
            };
        }

        // ---- Outlines ----

        /// <summary>Straight from one point to another. It faces the right hand of one who goes that way: an outline goes round its stone against the clock.</summary>
        public static List<Point> Flat(Vector2 from, Vector2 to)
        {
            Vector2 way = (to - from).normalized, facing = new Vector2(way.y, -way.x);
            return new List<Point> { new Point(from, facing), new Point(to, facing) };
        }

        /// <summary>A roll about a middle, from one angle to another in degrees (0 = right, 90 = up).</summary>
        public static List<Point> Roll(Vector2 middle, float radius, float from, float to, int parts = 6)
        {
            var line = new List<Point>();
            for (int i = 0; i <= parts; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / parts) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                line.Add(new Point(middle + way * radius, way));
            }
            return line;
        }

        /// <summary>The same hollowed out, wider one way than the other: it faces its middle.</summary>
        public static List<Point> Hollow(Vector2 middle, float wide, float high, float from, float to, int parts = 6)
        {
            var line = new List<Point>();
            for (int i = 0; i <= parts; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / parts) * Mathf.Deg2Rad;
                line.Add(new Point(middle + new Vector2(Mathf.Cos(a) * wide, Mathf.Sin(a) * high), -new Vector2(Mathf.Cos(a) / wide, Mathf.Sin(a) / high).normalized));
            }
            return line;
        }

        /// <summary>One outline made of several pieces, each beginning where the last one ends.</summary>
        public static List<Point> Outline(params List<Point>[] pieces)
        {
            var all = new List<Point>();
            foreach (List<Point> piece in pieces) all.AddRange(piece);
            return all;
        }

        // ---- Stones ----

        /// <summary>
        /// Lays stones end to end along a line, about <paramref name="stone"/> metres long each. All of them show the same outline.
        /// </summary>
        /// <param name="outline">What one sees of them cut across, in order; what lies between its last point and its first is not seen.</param>
        /// <param name="kind">A number of its own for every run in one place, so that no two look alike.</param>
        /// <param name="ends">Close the first stone's near end and the last one's far end; otherwise something else hides them.</param>
        /// <param name="curved">The line bends: rings are set along each stone so that it bends too.</param>
        /// <param name="joints">False for one piece without worn ends (a ring that meets itself).</param>
        public void Run(Func<float, Place> line, float length, float stone, IReadOnlyList<Point> outline, int kind, bool ends = false, bool curved = false, bool joints = true)
        {
            if (length < JointWide * 3f || outline == null || outline.Count < 2) return;
            int count = joints ? Mathf.Max(1, Mathf.RoundToInt(length / stone)) : 1;
            float from = 0f;
            for (int i = 0; i < count; i++)
            {
                // The joints are not all as far apart, but no stone is much shorter than the others.
                float to = i == count - 1 ? length : length * (i + 1) / count + (Chance(kind, i, 0) - 0.5f) * 0.36f * length / count;
                Stone(line, from, to, outline, kind * 131 + i, ends && i == 0, ends && i == count - 1, curved, joints);
                from = to;
            }
        }

        private void Stone(Func<float, Place> line, float from, float to, IReadOnlyList<Point> outline, int number, bool closeNear, bool closeFar, bool curved, bool joints)
        {
            var picture = new Vector2(Chance(number, 1, 1), Chance(number, 2, 1));
            float own = joints ? (Chance(number, 3, 1) - 0.5f) * 2f * Uneven : 0f;
            // Its rings: how far along, how deep in the joint, and how far they lean towards it.
            var rings = new List<(float s, float deep, float lean)>();
            if (joints) rings.Add((from, JointDeep, -LeanAtJoint));
            float a = joints ? from + JointWide : from, b = joints ? to - JointWide : to;
            int parts = curved ? Mathf.Max(1, Mathf.CeilToInt((b - a) / Ring)) : 1;
            for (int i = 0; i <= parts; i++) rings.Add((Mathf.Lerp(a, b, (float)i / parts), 0f, 0f));
            if (joints) rings.Add((to, JointDeep, LeanAtJoint));

            int first = _points.Count, across = outline.Count;
            Vector2[] outward = Outward(outline);
            foreach ((float s, float deep, float lean) in rings)
            {
                Place p = line(s);
                float round = 0f;
                for (int k = 0; k < across; k++)
                {
                    if (k > 0) round += (outline[k].At - outline[k - 1].At).magnitude;
                    Vector3 facing = p.Right * outline[k].Facing.x + p.Up * outline[k].Facing.y;
                    // Out of line as it stands, a stone meets the next one at the foot of the joint: else one looks in between them.
                    Vector2 at = outline[k].At + outward[k] * (deep > 0f ? -deep : own);
                    _points.Add(p.At + p.Right * at.x + p.Up * at.y);
                    _normals.Add((facing + p.Along * lean).normalized);
                    _picture.Add(picture + new Vector2(s - from, round));
                }
            }
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int k = 0; k + 1 < across; k++)
                {
                    int at = first + r * across + k;
                    Triangle(at, at + 1, at + across);
                    Triangle(at + 1, at + across + 1, at + across);
                }
            if (closeNear) Close(line(from), outline, joints ? -JointDeep : own, -1f, picture);
            if (closeFar) Close(line(to), outline, joints ? -JointDeep : own, 1f, picture);
        }

        // How far each point of an outline goes when all its faces move out by one: straight out, or at a corner to where the two faces meet again.
        private static Vector2[] Outward(IReadOnlyList<Point> outline)
        {
            var outward = new Vector2[outline.Count];
            for (int k = 0; k < outward.Length; k++) outward[k] = outline[k].Facing;
            for (int k = 0; k + 1 < outward.Length; k++)
            {
                Vector2 a = outline[k].Facing, b = outline[k + 1].Facing;
                if ((outline[k].At - outline[k + 1].At).sqrMagnitude > 1e-9f || Vector2.Dot(a, b) < -0.8f) continue;
                outward[k] = outward[k + 1] = (a + b) / (1f + Vector2.Dot(a, b));
            }
            return outward;
        }

        // The end of a stone: what its outline goes round.
        private void Close(Place p, IReadOnlyList<Point> outline, float out_, float way, Vector2 picture)
        {
            var ring = new List<Vector2>();
            Vector2[] outward = Outward(outline);
            for (int k = 0; k < outline.Count; k++)
            {
                Vector2 at = outline[k].At + outward[k] * out_;
                if (ring.Count == 0 || (ring[ring.Count - 1] - at).sqrMagnitude > 1e-8f) ring.Add(at);
            }
            if (ring.Count > 2 && (ring[0] - ring[ring.Count - 1]).sqrMagnitude < 1e-8f) ring.RemoveAt(ring.Count - 1);
            int first = _points.Count;
            foreach (Vector2 at in ring)
            {
                _points.Add(p.At + p.Right * at.x + p.Up * at.y);
                _normals.Add(p.Along * way);
                _picture.Add(picture + at + new Vector2(0.37f, 0.61f));
            }
            foreach ((int a, int b, int c) in Ears(ring)) Triangle(first + a, first + b, first + c);
        }

        // Cuts a flat shape without holes into triangles.
        private static List<(int, int, int)> Ears(List<Vector2> ring)
        {
            float area = 0f;
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
                area += a.x * b.y - b.x * a.y;
            }
            float turn = Mathf.Sign(area);
            var left = new List<int>();
            for (int i = 0; i < ring.Count; i++) left.Add(i);
            var cut = new List<(int, int, int)>();
            for (int guard = ring.Count * ring.Count; left.Count > 2 && guard > 0; guard--)
            {
                bool found = false;
                for (int i = 0; i < left.Count && !found; i++)
                {
                    int ia = left[(i + left.Count - 1) % left.Count], ib = left[i], ic = left[(i + 1) % left.Count];
                    Vector2 a = ring[ia], b = ring[ib], c = ring[ic];
                    float corner = Cross(b - a, c - b) * turn;
                    if (corner <= 0f) continue;
                    bool empty = true;
                    foreach (int other in left)
                    {
                        if (other == ia || other == ib || other == ic) continue;
                        Vector2 q = ring[other];
                        if (Cross(b - a, q - a) * turn >= -1e-9f && Cross(c - b, q - b) * turn >= -1e-9f && Cross(a - c, q - c) * turn >= -1e-9f) { empty = false; break; }
                    }
                    if (!empty) continue;
                    cut.Add((ia, ib, ic));
                    left.RemoveAt(i);
                    found = true;
                }
                if (!found) left.RemoveAt(0);   // three in a line: that one is not needed
            }
            return cut;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // A triangle, turned to be seen from the way its corners face. One without a surface is left out.
        private void Triangle(int a, int b, int c)
        {
            Vector3 normal = Vector3.Cross(_points[b] - _points[a], _points[c] - _points[a]);
            if (normal.sqrMagnitude < 1e-14f) return;
            bool turned = Vector3.Dot(normal, _normals[a] + _normals[b] + _normals[c]) < 0f;
            _corners.Add(a);
            _corners.Add(turned ? c : b);
            _corners.Add(turned ? b : c);
        }

        // Always the same number for something of a stone, 0..1.
        private static float Chance(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2147483647u + 1274126177u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 16)) * 2246822519u;
                h ^= h >> 13;
                return (h & 0xffffff) / 16777216f;
            }
        }

        /// <summary>All the stones laid so far, as one mesh.</summary>
        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _picture);
            mesh.SetTriangles(_corners, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Puts all the stones laid so far under <paramref name="parent"/>, as something to look at and not to bump into. Null when there are none.</summary>
        public MeshRenderer Put(Transform parent, string name, Material stone, ShadowCastingMode shadows = ShadowCastingMode.On)
        {
            if (_corners.Count == 0) return null;
            var go = new GameObject(name) { isStatic = true };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(parent.name + "_" + name);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = stone;
            renderer.shadowCastingMode = shadows;
            return renderer;
        }
    }
}
