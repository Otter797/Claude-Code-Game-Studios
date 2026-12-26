using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// The shafts of the four pillars that stand free in each of the undercity's rooms. The kit's own are square, with the stone laid
    /// on them from the front and from the side, and along two edges of a room's nearest pillar both begin with the same bit of it:
    /// one saw a pattern and its mirror image, like a blot on folded paper, right in the way in (2026-12-26). These close round the
    /// kit's, a little wider: the courses run on round the corner, and the edges are cut off, as masons do where people brush past.
    /// </summary>
    public static class PillarShafts
    {
        /// <summary>What the object with a room's shafts is called.</summary>
        public const string Name = "PillarShafts";
        /// <summary>The kit's pillars: how far they stand from a room's middle both ways, how wide they are, and from what height up to what their shafts reach, metres.</summary>
        public const float Off = 2f, KitWide = 0.8f, KitFoot = 0.6f, KitHead = 3.4f;
        /// <summary>How far these stand out from the kit's all round, and how much of the edges is cut off, along either side, metres.</summary>
        public const float Proud = 0.03f, Cut = 0.055f;
        // How far they reach into the sloping foot and head, how much of the edge is left whole beside those, and over what height the cut runs out, metres.
        private const float Hidden = 0.045f, Whole = 0.08f, RunsOut = 0.12f;

        /// <summary>The four shafts of a room, round its middle: one mesh, its picture laid on in metres.</summary>
        public static Mesh Make()
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var picture = new List<Vector2>();
            var corners = new List<int>();
            float half = KitWide * 0.5f + Proud, wide = half * 2f, slant = Cut * Mathf.Sqrt(2f), side = wide - Cut * 2f + slant;
            float foot = KitFoot - Hidden, head = KitHead + Hidden;
            // How high the bands of a side begin, and how much is off its edges there.
            (float y, float cut)[] bands =
            {
                (foot, 0f), (KitFoot + Whole, 0f), (KitFoot + Whole + RunsOut, Cut), (KitHead - Whole - RunsOut, Cut), (KitHead - Whole, 0f), (head, 0f),
            };

            // Flat, with its corners in turn as it is seen from outside.
            void Face(params (Vector3 at, float round)[] ring)
            {
                int first = points.Count;
                Vector3 normal = Vector3.Cross(ring[1].at - ring[0].at, ring[2].at - ring[0].at).normalized;
                foreach ((Vector3 at, float round) in ring)
                {
                    points.Add(at);
                    normals.Add(normal);
                    picture.Add(new Vector2(round, at.y));
                }
                for (int i = 2; i < ring.Length; i++) corners.AddRange(new[] { first, first + i - 1, first + i });
            }

            for (int pillar = 0; pillar < 4; pillar++)
            {
                // Each is the last one turned on about the room's middle: so the edge where the picture begins and ends, and does not
                // run on, looks into the corner of the room at every one of them.
                Quaternion about = Quaternion.Euler(0f, -90f * pillar, 0f);
                Vector3 middle = about * new Vector3(-Off, 0f, -Off);
                // Each begins at another place of the picture, or all four would be alike.
                float begin = pillar * side;
                for (int s = 0; s < 4; s++)
                {
                    Quaternion turn = about * Quaternion.Euler(0f, -90f * s, 0f);
                    float round = begin + s * side;
                    // A side, looked at from outside: "along" it from its left edge to its right. The picture is measured along the cut outline.
                    (Vector3 at, float round) On(float along, float y) => (middle + turn * new Vector3(along - half, y, -half), round + along - Cut);
                    // The same of the next side, as it is seen coming round the edge.
                    (Vector3 at, float round) Next(float along, float y) => (middle + turn * Quaternion.Euler(0f, -90f, 0f) * new Vector3(along - half, y, -half), round + side + along - Cut);
                    for (int b = 0; b + 1 < bands.Length; b++)
                    {
                        (float y, float cut) low = bands[b], high = bands[b + 1];
                        Face(On(low.cut, low.y), On(high.cut, high.y), On(wide - high.cut, high.y), On(wide - low.cut, low.y));
                        if (low.cut > 0f && high.cut > 0f) Face(On(wide - low.cut, low.y), On(wide - high.cut, high.y), Next(high.cut, high.y), Next(low.cut, low.y));
                        else if (high.cut > 0f) Face(On(wide, low.y), On(wide - high.cut, high.y), Next(high.cut, high.y));
                        else if (low.cut > 0f) Face(On(wide - low.cut, low.y), On(wide, high.y), Next(low.cut, low.y));
                    }
                }
            }

            var mesh = new Mesh { name = Name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, picture);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Puts a room's shafts round the pillars of the kit piece that <paramref name="holder"/> carries.</summary>
        public static MeshRenderer Put(Transform holder, Mesh shafts, Material stone)
        {
            var go = new GameObject(Name) { isStatic = true };
            go.transform.SetParent(holder, false);
            go.AddComponent<MeshFilter>().sharedMesh = shafts;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = stone;
            return renderer;
        }
    }
}
