using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Squared timbers whose grain runs along them, whichever way they lie. Their wood is laid on from the world's own axes
    /// (HDRP's triplanar mapping), and no one picture laid on that way serves them all: a beam that runs north and south needs
    /// its grain level on its sides and turned a quarter on its underside. So each wood comes painted both ways; and on a
    /// brace, which slants across those axes, it is laid by the brace's own measure instead. Their long edges are worn round,
    /// so that they catch the light.
    /// </summary>
    public static class Timbers
    {
        // A timber steeper than this counts as upright: the sine of 45 degrees.
        private const float Steep = 0.7071f;
        // One that leans further than this from every axis of the world is a brace: the cosine of 3 degrees.
        private const float Straight = 0.9986f;
        // Where on the wood's picture a brace's broad sides and its narrow ones are cut from, metres.
        private const float BroadFrom = 0.02f, NarrowFrom = 0.22f;
        // How finely the lengths of braces are told apart, as a share of them, and the thicknesses of all timbers, metres: those alike share a mesh.
        private const float LengthStep = 0.04f, ThicknessStep = 0.01f;
        // How much of a long edge is worn away, metres, and the most of the timber's thickness it may be.
        private const float Worn = 0.018f, WornShare = 0.12f;

        /// <summary>One wood, painted with its grain both ways.</summary>
        public readonly struct Wood
        {
            /// <summary>The grain lies level on upright sides, and runs along X on level ones.</summary>
            public readonly Material Level;
            /// <summary>The grain runs up on upright sides, and along Z on level ones.</summary>
            public readonly Material Up;
            /// <summary>Laid on by the mesh's own UVs, in metres, with the grain along V: for braces. Null where there is none.</summary>
            public readonly Material Measured;

            /// <summary>A wood. When it is painted only one way, that one serves for both.</summary>
            public Wood(Material level, Material up, Material measured = null)
            {
                Level = level != null ? level : up;
                Up = up != null ? up : level;
                Measured = measured;
            }
        }

        /// <summary>The wood of ceiling beams, rails and sills.</summary>
        public static Wood Beams(ArenaMaterials m) => m.CeilingTimber != null ? new Wood(m.CeilingTimber, m.CeilingTimberUp) : new Wood(m.Roof, m.Roof);

        /// <summary>The wood of posts and of the city's framed houses; the beams' where there is none.</summary>
        public static Wood Frames(ArenaMaterials m) => m.FrameTimber != null ? new Wood(m.FrameTimberLevel, m.FrameTimber, m.BraceTimber) : Beams(m);

        /// <summary>A timber of this size with its middle at <paramref name="at"/>, turned like its parent.</summary>
        internal static Transform Make(string name, Transform parent, Vector3 at, Vector3 size, Wood wood)
        {
            Transform block = ArenaBuilder.Primitive(PrimitiveType.Cube, name, parent, at, size, null).transform;
            Lay(block, wood);
            return block;
        }

        /// <summary>
        /// Puts a wood on a cube that stands where it will stay, with the grain along its longest side. After it is turned, lay it again.
        /// </summary>
        public static void Lay(Transform block, Wood wood)
        {
            if (wood.Level == null) return;
            Vector3 size = block.lossyScale;
            Vector3 along = size.y >= size.x && size.y >= size.z ? block.up : size.x >= size.z ? block.right : block.forward;
            float x = Mathf.Abs(along.x), y = Mathf.Abs(along.y), z = Mathf.Abs(along.z);
            var dress = Dress.Whole;
            Material[] woods;
            if (wood.Measured != null && Mathf.Max(x, y, z) < Straight)
            {
                dress = Dress.Measured;
                woods = new[] { wood.Measured };
            }
            else if (y > Steep) woods = new[] { wood.Up };
            else if (wood.Level == wood.Up || x >= z) woods = new[] { wood.Level };
            else
            {
                dress = Dress.Parted;
                woods = new[] { wood.Level, wood.Up };
            }
            block.GetComponent<MeshFilter>().sharedMesh = Shape(size, dress);
            block.GetComponent<Renderer>().sharedMaterials = woods;
        }

        // What a timber's shape is made for: one wood on all of it, one for its sides and one for its top and underside, or one laid on by its own measure.
        private enum Dress { Whole, Parted, Measured }

        // Added to a length among the sizes a mesh is found by, so that it is never taken for a thickness.
        private const int Long = 100000;

        private static readonly Dictionary<(Vector3Int size, Dress dress), Mesh> Shapes = new Dictionary<(Vector3Int, Dress), Mesh>();

        /// <summary>
        /// A timber of this size in the unit cube its transform stretches to it, with its four long edges worn round. Timbers as thick
        /// as each other share one. For a brace, UVs in metres: V along its longest side, U across it.
        /// </summary>
        private static Mesh Shape(Vector3 size, Dress dress)
        {
            int length = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2, wide = (length + 1) % 3, deep = (length + 2) % 3;
            var key = new Vector3Int();
            for (int axis = 0; axis < 3; axis++)
            {
                if (axis == length)
                {
                    if (dress != Dress.Measured) continue;   // one mesh serves for any length
                    int steps = Mathf.RoundToInt(Mathf.Log(size[axis], 1f + LengthStep));
                    size[axis] = Mathf.Pow(1f + LengthStep, steps);
                    key[axis] = Long + steps;
                    continue;
                }
                key[axis] = Mathf.Max(1, Mathf.RoundToInt(size[axis] / ThicknessStep));
                size[axis] = key[axis] * ThicknessStep;
            }
            if (Shapes.TryGetValue((key, dress), out Mesh made) && made != null) return made;

            // Round the timber: for each long edge the end of one side, the middle of the worn edge, and the start of the next side.
            var half = new Vector2(size[wide], size[deep]) * 0.5f;
            float worn = Mathf.Min(Worn, WornShare * 2f * Mathf.Min(half.x, half.y));
            var at = new Vector2[12];
            var facing = new Vector2[12];
            for (int i = 0; i < at.Length; i++)
            {
                int edge = i / 3;
                float turn = (edge * 90f + i % 3 * 45f) * Mathf.Deg2Rad;
                var middle = new Vector2((edge == 0 || edge == 3 ? 1f : -1f) * (half.x - worn), (edge < 2 ? 1f : -1f) * (half.y - worn));
                facing[i] = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                at[i] = middle + facing[i] * worn;
            }

            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            List<int> sides = new List<int>(), level = new List<int>();
            void Point(Vector2 p, Vector2 n, float end, Vector2 picture)
            {
                Vector3 place = Vector3.zero, normal = Vector3.zero;
                place[length] = end - 0.5f;
                place[wide] = Snapped(p.x / size[wide]);
                place[deep] = Snapped(p.y / size[deep]);
                // The transform will stretch the shape, and turn its normals with it: they lean the other way beforehand.
                normal[wide] = n.x * size[wide];
                normal[deep] = n.y * size[deep];
                points.Add(place);
                normals.Add(normal.normalized);
                uv.Add(picture);
            }
            for (int side = 0; side < 4; side++)
            {
                // A side with the near half of the worn edge before it and of the one after it.
                bool broad = side % 2 == 0 ? half.y >= half.x : half.x >= half.y;
                float across = broad ? BroadFrom : NarrowFrom;
                for (int k = -2; k <= 0; k++)
                {
                    int a = (side * 3 + k + 12) % 12, b = (a + 1) % 12, first = points.Count;
                    float next = across + (at[b] - at[a]).magnitude;
                    foreach (float end in new[] { 0f, 1f })
                    {
                        Point(at[a], facing[a], end, new Vector2(across, end * size[length]));
                        Point(at[b], facing[b], end, new Vector2(next, end * size[length]));
                    }
                    across = next;
                    Vector3 outward = Vector3.zero;
                    outward[wide] = facing[a].x + facing[b].x;
                    outward[deep] = facing[a].y + facing[b].y;
                    bool up = dress == Dress.Parted && Mathf.Abs(outward.y) > Mathf.Max(Mathf.Abs(outward.x), Mathf.Abs(outward.z));
                    Triangle(points, up ? level : sides, first, first + 1, first + 2, outward);
                    Triangle(points, up ? level : sides, first + 1, first + 3, first + 2, outward);
                }
            }
            foreach (float end in new[] { 0f, 1f })
            {
                int first = points.Count;
                Vector3 outward = Vector3.zero;
                outward[length] = end - 0.5f;
                foreach (Vector2 p in at)
                {
                    Point(p, Vector2.zero, end, p);
                    normals[normals.Count - 1] = outward.normalized;
                }
                for (int i = 1; i + 1 < at.Length; i++) Triangle(points, sides, first, first + i, first + i + 1, outward);
            }

            made = new Mesh { name = "Timber" };
            made.SetVertices(points);
            made.SetNormals(normals);
            made.SetUVs(0, uv);
            made.subMeshCount = dress == Dress.Parted ? 2 : 1;
            made.SetTriangles(sides, 0);
            if (dress == Dress.Parted) made.SetTriangles(level, 1);
            made.RecalculateTangents();
            made.RecalculateBounds();
            Shapes[(key, dress)] = made;
            return made;
        }

        // On the face of the unit cube, not a hair off it.
        private static float Snapped(float x) => Mathf.Abs(Mathf.Abs(x) - 0.5f) < 1e-5f ? 0.5f * Mathf.Sign(x) : x;

        // A triangle, turned to be seen from the way it faces.
        private static void Triangle(List<Vector3> points, List<int> corners, int a, int b, int c, Vector3 outward)
        {
            bool turned = Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), outward) < 0f;
            corners.Add(a);
            corners.Add(turned ? c : b);
            corners.Add(turned ? b : c);
        }
    }
}
