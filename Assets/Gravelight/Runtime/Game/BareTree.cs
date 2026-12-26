using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// A tree in winter, grown bough by bough: a trunk that spreads at its foot, boughs that leave it one after another all round,
    /// and on them branches, on those twigs, each crooked in its own way. The same seed grows the same tree.
    /// <example><code>
    /// Mesh oak = BareTree.Grow("Oak", seed: 7, high: 8f, thick: 0.3f);   // stands on (0, 0, 0)
    /// </code></example>
    /// </summary>
    public static class BareTree
    {
        // From one bough to the next it is this much further round, radians: so none grows right over another.
        private const float Golden = 2.39996f;
        // The thinnest twig, metres: any thinner, and from a few steps off it is there in one picture and gone in the next.
        private const float Thinnest = 0.006f;
        // The bark's picture goes once round a log this thick (its radius), and this far along it, metres.
        private const float BarkRound = 0.25f, BarkLong = 0.5f;

        // How each order of bough grows, from the trunk to the twigs: in how many pieces, with how many sides, how crooked, how much it strives upward, from where on it bears others, and how thin it gets.
        private static readonly (int pieces, int sides, float crooked, float up, float bears, float tip)[] Orders =
        {
            (12, 11, 0.10f, 0.03f, 0.30f, 0.34f), (8, 7, 0.24f, 0.05f, 0.22f, 0.26f), (6, 5, 0.30f, 0.07f, 0.25f, 0.28f), (4, 4, 0.30f, 0.09f, 0.2f, 0.4f), (3, 3, 0.26f, 0.08f, 1f, 0.6f),
        };

        private sealed class Wood
        {
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> Picture = new List<Vector2>();
            public readonly List<int> Corners = new List<int>();
            private readonly System.Random _chance;

            public Wood(int seed) => _chance = new System.Random(seed);

            public float Next(float from, float to) => from + (float)_chance.NextDouble() * (to - from);
            public Vector3 Anyway() => new Vector3(Next(-1f, 1f), Next(-1f, 1f), Next(-1f, 1f));
        }

        /// <summary>Grows one: about <paramref name="high"/> metres high, its trunk <paramref name="thick"/> metres from the middle to the bark.</summary>
        public static Mesh Grow(string name, int seed, float high, float thick)
        {
            var wood = new Wood(seed);
            Bough(wood, Vector3.down * 0.15f, (Vector3.up + wood.Anyway() * 0.08f).normalized, thick, high * 0.62f, 0);
            var mesh = new Mesh { name = name };
            if (wood.Points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(wood.Points);
            mesh.SetNormals(wood.Normals);
            mesh.SetUVs(0, wood.Picture);
            mesh.SetTriangles(wood.Corners, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Bough(Wood wood, Vector3 at, Vector3 way, float thick, float length, int order)
        {
            (int pieces, int sides, float crooked, float up, float bears, float tip) = Orders[order];
            float piece = length / pieces, along = 0f, round = wood.Next(0f, 6.28f);
            Vector3 side = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            int last = -1;
            for (int i = 0; i <= pieces; i++)
            {
                float far = (float)i / pieces, r = Mathf.Max(Thinnest, thick * Mathf.Lerp(1f, tip, far));
                // The trunk spreads at its foot, and is not round there.
                float foot = order == 0 ? Mathf.Exp(-far * pieces * 0.9f) : 0f;
                side = (side - way * Vector3.Dot(side, way)).normalized;
                last = Ring(wood, at, way, side, r, sides, along, last, foot);
                along += piece / (BarkLong * Mathf.Max(0.25f, r / BarkRound));
                if (order + 1 < Orders.Length && far >= bears && i < pieces + (order == 0 ? 0 : 1))
                {
                    // The higher on the trunk, the steeper a bough goes up, and the shorter it is.
                    round += Golden + wood.Next(-0.35f, 0.35f);
                    float leans = (order == 0 ? Mathf.Lerp(72f, 34f, far) : 48f) + wood.Next(-11f, 11f), share = Mathf.InverseLerp(bears, 1f, far);
                    Vector3 out_ = Quaternion.AngleAxis(round * Mathf.Rad2Deg, way) * side, grows = (way * Mathf.Cos(leans * Mathf.Deg2Rad) + out_ * Mathf.Sin(leans * Mathf.Deg2Rad)).normalized;
                    float long_ = length * (order == 0 ? Mathf.Lerp(0.86f, 0.42f, share) : Mathf.Lerp(0.6f, 0.36f, share)) * wood.Next(0.75f, 1.15f);
                    Bough(wood, at, grows, r * wood.Next(0.42f, 0.62f), long_, order + 1);
                }
                way = (way + wood.Anyway() * crooked + Vector3.up * up).normalized;
                at += way * piece;
            }
            // Where it ends another grows on, so that no bough is cut off.
            if (order + 1 < Orders.Length) Bough(wood, at - way * piece, way, Mathf.Max(Thinnest, thick * tip * 0.95f), length * 0.5f, order + 1);
        }

        // Adds one ring of the bark, joined to the bough's last one (what grew out of the bough there has come in between), and says where it begins.
        private static int Ring(Wood wood, Vector3 at, Vector3 way, Vector3 side, float r, int sides, float along, int last, float foot)
        {
            Vector3 other = Vector3.Cross(way, side);
            int first = wood.Points.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = Mathf.PI * 2f * i / sides, swell = 1f + foot * (0.55f + 0.3f * Mathf.Cos(a * 4f + 0.7f) + 0.12f * Mathf.Cos(a * 7f));
                Vector3 out_ = side * Mathf.Cos(a) + other * Mathf.Sin(a);
                wood.Points.Add(at + out_ * (r * swell));
                wood.Normals.Add(out_);
                wood.Picture.Add(new Vector2((float)i / sides, along));
            }
            if (last < 0) return first;
            for (int i = 0; i < sides; i++)
            {
                int a = first + i, b = a + 1, c = last + i, d = c + 1;
                Triangle(wood, c, a, d);
                Triangle(wood, a, b, d);
            }
            return first;
        }

        // Turned to be seen from outside.
        private static void Triangle(Wood wood, int a, int b, int c)
        {
            Vector3 normal = Vector3.Cross(wood.Points[b] - wood.Points[a], wood.Points[c] - wood.Points[a]);
            bool turned = Vector3.Dot(normal, wood.Normals[a] + wood.Normals[b] + wood.Normals[c]) < 0f;
            wood.Corners.Add(a);
            wood.Corners.Add(turned ? c : b);
            wood.Corners.Add(turned ? b : c);
        }
    }
}
