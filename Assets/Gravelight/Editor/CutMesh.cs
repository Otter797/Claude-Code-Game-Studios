using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// For the makers that cut a downloaded mesh: its separate pieces as loose faces (three corners each), a way in cut through
    /// them, and faces put together again as one mesh. What is painted on a face stays where it is when the face is cut.
    /// </summary>
    internal static class CutMesh
    {
        /// <summary>One corner of a face.</summary>
        internal struct Corner
        {
            internal Vector3 At, Normal;
            internal Vector4 Tangent;
            internal Vector2 Uv;

            /// <summary>What is on the edge from one corner to another, this share of the way along it.</summary>
            internal static Corner Between(in Corner a, in Corner b, float t) => new Corner
            {
                At = Vector3.Lerp(a.At, b.At, t),
                Normal = Vector3.Lerp(a.Normal, b.Normal, t).normalized,
                Tangent = WithHand(Vector3.Lerp(a.Tangent, b.Tangent, t).normalized, a.Tangent.w),
                Uv = Vector2.Lerp(a.Uv, b.Uv, t),
            };
        }

        /// <summary>The faces of each separate piece of <paramref name="mesh"/>, where <paramref name="stand"/> puts them.</summary>
        internal static List<List<Corner>> Pieces(Mesh mesh, Matrix4x4 stand)
        {
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Vector2[] uv = mesh.uv;
            int[] corners = mesh.triangles, piece = MadeModel.Pieces(points, corners);
            Matrix4x4 upright = stand.inverse.transpose;
            var found = new Dictionary<int, List<Corner>>();
            for (int i = 0; i < corners.Length; i++)
            {
                int at = corners[i];
                if (!found.TryGetValue(piece[at], out List<Corner> of)) found[piece[at]] = of = new List<Corner>();
                of.Add(new Corner
                {
                    At = stand.MultiplyPoint3x4(points[at]),
                    Normal = upright.MultiplyVector(normals[at]).normalized,
                    Tangent = tangents.Length == points.Length ? WithHand(stand.MultiplyVector(tangents[at]).normalized, tangents[at].w) : new Vector4(1f, 0f, 0f, 1f),
                    Uv = uv.Length == points.Length ? uv[at] : Vector2.zero,
                });
            }
            List<List<Corner>> pieces = found.Values.ToList();
            if (stand.determinant < 0f) pieces.ForEach(TurnOver);
            return pieces;
        }

        /// <summary>Puts mirrored faces right: they have their corners the wrong way round, and their picture's bumps too.</summary>
        internal static void TurnOver(List<Corner> piece)
        {
            for (int i = 0; i < piece.Count; i++)
            {
                Corner c = piece[i];
                c.Tangent.w = -c.Tangent.w;
                piece[i] = c;
            }
            for (int t = 0; t + 2 < piece.Count; t += 3) (piece[t + 1], piece[t + 2]) = (piece[t + 2], piece[t + 1]);
        }

        /// <summary>
        /// These faces with a way in cut straight down through all of them that lie level: <paramref name="hole"/>, as it is seen
        /// from above (its x along X, its y along Z). Faces that do not lie level are left as they are.
        /// </summary>
        internal static List<Corner> Holed(List<Corner> faces, Rect hole)
        {
            const float Level = 0.99f;
            var kept = new List<Corner>(faces.Count);
            for (int t = 0; t + 2 < faces.Count; t += 3)
            {
                var face = new List<Corner> { faces[t], faces[t + 1], faces[t + 2] };
                if (Mathf.Abs(Vector3.Cross(face[1].At - face[0].At, face[2].At - face[0].At).normalized.y) < Level)
                {
                    kept.AddRange(face);
                    continue;
                }
                // What is left of it on each side of the hole in turn; the last of it is over the hole.
                foreach ((Vector3 off, float edge) in new[] { (Vector3.left, -hole.xMin), (Vector3.right, hole.xMax), (Vector3.back, -hole.yMin), (Vector3.forward, hole.yMax) })
                {
                    Fan(kept, Side(face, off, edge, true));
                    face = Side(face, off, edge, false);
                    if (face.Count < 3) break;
                }
            }
            return kept;
        }

        /// <summary>These faces cut off along a plane: what lies further that way than <paramref name="edge"/> is gone.</summary>
        internal static List<Corner> Until(List<Corner> faces, Vector3 way, float edge)
        {
            var kept = new List<Corner>(faces.Count);
            for (int t = 0; t + 2 < faces.Count; t += 3) Fan(kept, Side(new List<Corner> { faces[t], faces[t + 1], faces[t + 2] }, way, edge, false));
            return kept;
        }

        // What of a face lies further along "off" than "edge", or the rest of it.
        private static List<Corner> Side(List<Corner> face, Vector3 off, float edge, bool beyond)
        {
            var side = new List<Corner>(face.Count + 1);
            for (int i = 0; i < face.Count; i++)
            {
                Corner a = face[i], b = face[(i + 1) % face.Count];
                float da = Vector3.Dot(a.At, off) - edge, db = Vector3.Dot(b.At, off) - edge;
                if (da > 0f == beyond) side.Add(a);
                if (da > 0f != db > 0f) side.Add(Corner.Between(a, b, da / (da - db)));
            }
            return side;
        }

        private static void Fan(List<Corner> to, List<Corner> face)
        {
            const float Sliver = 1e-12f;
            for (int i = 1; i + 1 < face.Count; i++)
                if (Vector3.Cross(face[i].At - face[0].At, face[i + 1].At - face[0].At).sqrMagnitude > Sliver)
                    to.AddRange(new[] { face[0], face[i], face[i + 1] });
        }

        /// <summary>A tangent with the hand its picture has (which way up its bumps are).</summary>
        internal static Vector4 WithHand(Vector3 tangent, float hand) => new Vector4(tangent.x, tangent.y, tangent.z, hand < 0f ? -1f : 1f);

        /// <summary>The box round these faces.</summary>
        internal static Bounds Box(List<Corner> piece)
        {
            var box = new Bounds(piece[0].At, Vector3.zero);
            foreach (Corner c in piece) box.Encapsulate(c.At);
            return box;
        }

        /// <summary>The faces as one mesh; corners that are alike become one.</summary>
        internal static Mesh Joined(string name, List<Corner> faces)
        {
            var index = new Dictionary<(Vector3, Vector3, Vector4, Vector2), int>();
            var kept = new List<Corner>();
            var corners = new int[faces.Count];
            for (int i = 0; i < faces.Count; i++)
            {
                Corner c = faces[i];
                var key = (c.At, c.Normal, c.Tangent, c.Uv);
                if (!index.TryGetValue(key, out int at))
                {
                    index[key] = at = kept.Count;
                    kept.Add(c);
                }
                corners[i] = at;
            }
            var mesh = new Mesh { name = name, indexFormat = kept.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(kept.ConvertAll(c => c.At));
            mesh.SetNormals(kept.ConvertAll(c => c.Normal));
            mesh.SetTangents(kept.ConvertAll(c => c.Tangent));
            mesh.SetUVs(0, kept.ConvertAll(c => c.Uv));
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
