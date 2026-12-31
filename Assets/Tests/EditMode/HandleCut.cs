using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>What a fist would close on: a model that is cut across at some place, as far round it as a fist goes.</summary>
    internal sealed class HandleCut
    {
        /// <summary>It is looked at from so many sides.</summary>
        public const int Sectors = 12;
        // What is further from the place than this is not what a hand there holds, metres; and what is told of as the outline.
        private const float InAFist = 0.045f, Outlined = 0.12f;

        /// <summary>From the place to the middle of what is cut there.</summary>
        public Vector3 Middle;
        /// <summary>Half its thickness, the mean of all sides.</summary>
        public float Thick;
        /// <summary>On how many sides of the place there is any of it.</summary>
        public int Sides;
        /// <summary>From where to where it goes in the plane of the cut.</summary>
        public Bounds Outline;

        /// <summary>Cuts what <paramref name="shown"/> draws by a plane through <paramref name="at"/> across <paramref name="along"/>, all in the space of <paramref name="space"/>.</summary>
        public static HandleCut Of(Transform space, IEnumerable<Renderer> shown, Vector3 at, Vector3 along)
        {
            Vector3 right = Vector3.ProjectOnPlane(Mathf.Abs(along.x) < 0.7f ? Vector3.right : Vector3.forward, along).normalized, up = Vector3.Cross(along, right);
            var far = new float[Sectors];
            Vector2 from = Vector2.one * float.MaxValue, to = -from;
            void Seen(Vector3 p)
            {
                Vector2 q = new Vector2(Vector3.Dot(p - at, right), Vector3.Dot(p - at, up));
                if (q.magnitude < Outlined) (from, to) = (Vector2.Min(from, q), Vector2.Max(to, q));
                if (q.magnitude > InAFist) return;
                int sector = Mathf.Min(Sectors - 1, Mathf.FloorToInt((Mathf.Atan2(q.y, q.x) / (2f * Mathf.PI) + 0.5f) * Sectors));
                far[sector] = Mathf.Max(far[sector], q.magnitude);
            }
            foreach (Renderer r in shown)
            {
                Mesh mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                if (mesh == null) continue;
                Matrix4x4 toSpace = space.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Vector3[] points = mesh.vertices.Select(p => toSpace.MultiplyPoint3x4(p)).ToArray();
                int[] corners = mesh.triangles;
                for (int i = 0; i < corners.Length; i += 3)
                {
                    var cut = new List<Vector3>(3);
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 a = points[corners[i + k]], b = points[corners[i + (k + 1) % 3]];
                        float ha = Vector3.Dot(a - at, along), hb = Vector3.Dot(b - at, along);
                        if (ha < 0f != hb < 0f) cut.Add(Vector3.Lerp(a, b, ha / (ha - hb)));
                    }
                    for (int k = 0; cut.Count == 2 && k <= 8; k++) Seen(Vector3.Lerp(cut[0], cut[1], k / 8f));
                }
            }
            var made = new HandleCut { Sides = far.Count(d => d > 0f) };
            made.Outline.SetMinMax(from, to);
            Vector2 sum = Vector2.zero;
            for (int s = 0; s < Sectors; s++)
            {
                float angle = ((s + 0.5f) / Sectors - 0.5f) * 2f * Mathf.PI;
                sum += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far[s];
            }
            // Of a round bar that is off by d, the sides sum up to d times half their number.
            sum *= 2f / Sectors;
            made.Middle = right * sum.x + up * sum.y;
            made.Thick = made.Sides > 0 ? far.Where(d => d > 0f).Average() : 0f;
            return made;
        }
    }
}
