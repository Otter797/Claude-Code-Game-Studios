using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.ModelImport
{
    /// <summary>
    /// Lets a surface's shading run on over its edges. Some downloads came with every triangle shaded for itself, or with a cut through
    /// the shading where their picture is cut: a hard line down the back of a skull.
    /// </summary>
    public static class Smoothing
    {
        /// <summary>
        /// Joins what is cut in the shading of <paramref name="mesh"/>: where the looks of two corners at one place are less than <paramref name="upTo"/>
        /// degrees apart, both get what lies between them. All others stay as their maker had them. Corners that nothing tells apart any more
        /// become one, so it is lighter too. A mesh that moves with bones, or that has no shading of its own, is left as it is.
        /// </summary>
        public static void Apply(Mesh mesh, float upTo)
        {
            Vector3[] places = mesh.vertices, looks = mesh.normals;
            if (mesh.blendShapeCount > 0 || mesh.bindposes.Length > 0 || looks.Length != places.Length) return;
            var pictures = new List<Vector2>[4];
            for (int c = 0; c < pictures.Length; c++) mesh.GetUVs(c, pictures[c] = new List<Vector2>());
            Color[] colours = mesh.colors;
            bool leaning = mesh.HasVertexAttribute(VertexAttribute.Tangent);
            int[][] parts = Enumerable.Range(0, mesh.subMeshCount).Select(mesh.GetTriangles).ToArray();
            int[] corners = parts.SelectMany(p => p).ToArray();

            // Which corners of triangles meet at one place.
            var meeting = new Dictionary<Vector3, List<int>>();
            for (int i = 0; i < corners.Length; i++)
            {
                if (!meeting.TryGetValue(places[corners[i]], out List<int> there)) meeting.Add(places[corners[i]], there = new List<int>());
                there.Add(i);
            }

            // Each counts for as much as its triangle is wide there: so it does not matter into how many triangles a side is cut.
            float least = Mathf.Cos(upTo * Mathf.Deg2Rad);
            var ways = new Vector3[corners.Length];
            foreach (List<int> there in meeting.Values)
                foreach (int corner in there)
                {
                    Vector3 own = looks[corners[corner]], sum = Vector3.zero;
                    foreach (int other in there)
                        if (Vector3.Dot(looks[corners[other]], own) >= least) sum += looks[corners[other]] * Width(places, corners, other);
                    float length = sum.magnitude;
                    ways[corner] = length > 1e-6f ? sum / length : own;
                }

            // Those that nothing tells apart any more are one.
            var known = new Dictionary<(Vector3 at, Vector3Int way, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour), int>();
            var from = new List<int>();
            var way = new List<Vector3>();
            var now = new int[corners.Length];
            Vector2 Of(int c, int v) => pictures[c].Count > 0 ? pictures[c][v] : Vector2.zero;
            for (int i = 0; i < corners.Length; i++)
            {
                int v = corners[i];
                var key = (places[v], Vector3Int.RoundToInt(ways[i] * 500f), Of(0, v), Of(1, v), Of(2, v), Of(3, v), colours.Length > 0 ? colours[v] : Color.white);
                if (!known.TryGetValue(key, out now[i]))
                {
                    known.Add(key, now[i] = from.Count);
                    from.Add(v);
                    way.Add(ways[i]);
                }
            }

            mesh.Clear();
            mesh.indexFormat = from.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(from.Select(v => places[v]).ToArray());
            mesh.SetNormals(way);
            for (int c = 0; c < pictures.Length; c++)
                if (pictures[c].Count > 0) mesh.SetUVs(c, from.Select(v => pictures[c][v]).ToArray());
            if (colours.Length > 0) mesh.SetColors(from.Select(v => colours[v]).ToArray());
            mesh.subMeshCount = parts.Length;
            int done = 0;
            for (int p = 0; p < parts.Length; p++)
            {
                mesh.SetTriangles(now.Skip(done).Take(parts[p].Length).ToArray(), p);
                done += parts[p].Length;
            }
            if (leaning) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }

        // How wide a triangle is at one of its corners, radians.
        private static float Width(Vector3[] places, int[] corners, int corner)
        {
            int first = corner / 3 * 3, k = corner - first;
            Vector3 at = places[corners[corner]], a = places[corners[first + (k + 1) % 3]] - at, b = places[corners[first + (k + 2) % 3]] - at;
            float long2 = a.sqrMagnitude * b.sqrMagnitude;
            return long2 > 0f ? Mathf.Acos(Mathf.Clamp(Vector3.Dot(a, b) / Mathf.Sqrt(long2), -1f, 1f)) : 0f;
        }
    }
}
