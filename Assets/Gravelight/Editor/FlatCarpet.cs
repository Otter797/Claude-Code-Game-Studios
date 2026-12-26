using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The carpet of the great rooms, pressed flat. "Old Persian Carpet" (CC-BY, see CREDITS.md) is a scan of one that lay
    /// in folds: at a hall's size it stood 4 cm off the floor and its folds 12 cm, so boots sank into it. This saves a copy
    /// that lies as a thick carpet does, its folds pressed down with it; the downloaded file is untouched.
    /// </summary>
    public static class FlatCarpet
    {
        /// <summary>The carpet's id in the decor catalogue.</summary>
        public const string Id = "carpet";
        /// <summary>How long it is, and how high half of its surface lies, metres.</summary>
        public const float Length = 5.5f, Surface = 0.012f;
        // How far over that its highest fold can come, metres.
        private const float Fold = 0.009f;

        /// <summary>Where the pressed carpet is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/carpet_flat.prefab";

        private const string Source = "Assets/Gravelight/Models/Decor/carpet.glb";
        // Raised whenever the recipe below changes, so the carpet is made again.
        private const string Stamp = "flat-carpet-v2";

        /// <summary>The carpet, made when missing or out of date. Null when the scan is not in the project.</summary>
        public static GameObject Build(bool force = false)
        {
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            MeshFilter scan = file != null ? file.GetComponentInChildren<MeshFilter>(true) : null;
            if (scan == null || scan.sharedMesh == null) return null;
            Mesh saved = MadeModel.Save(Press(scan.sharedMesh, scan.transform.localToWorldMatrix), MadeModel.Folder + "/carpet_flat_mesh.asset");
            return MadeModel.SavePrefab(PrefabPath, "Carpet", saved, scan.GetComponent<MeshRenderer>().sharedMaterials, Quaternion.identity, Vector3.one, Stamp);
        }

        /// <summary>
        /// <paramref name="scan"/> at its full size, lying on y = 0, and so much flatter that half of what faces up lies no
        /// higher than <see cref="Surface"/>; what stands above that is pressed the more, the higher it stands.
        /// <paramref name="lay"/> lays the mesh on its back.
        /// </summary>
        public static Mesh Press(Mesh scan, Matrix4x4 lay)
        {
            Mesh mesh = Object.Instantiate(scan);
            mesh.name = "CarpetFlat";
            Vector3[] points = scan.vertices.Select(p => lay.MultiplyPoint3x4(p)).ToArray(), normals = scan.normals;
            var box = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) box.Encapsulate(p);
            float size = Length / Mathf.Max(box.size.x, box.size.z), pressed = Surface / (HalfWay(points, scan.triangles, box.min.y) * size);
            Matrix4x4 turned = lay.inverse.transpose;
            Vector4[] tangents = scan.tangents;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = Vector3.Scale(points[i] - new Vector3(box.center.x, box.min.y, box.center.z), new Vector3(size, size * pressed, size));
                float over = Mathf.Max(0f, points[i].y - Surface), left = Mathf.Exp(-over / Fold), flatter = pressed * left;
                points[i].y -= over - Fold * (1f - left);
                // What is pressed flat faces up more than it did.
                Vector3 n = turned.MultiplyVector(normals[i]);
                normals[i] = new Vector3(n.x, n.y / flatter, n.z).normalized;
                if (tangents.Length == 0) continue;
                Vector3 t = lay.MultiplyVector(tangents[i]);
                t = Vector3.ProjectOnPlane(new Vector3(t.x, t.y * flatter, t.z), normals[i]).normalized;
                tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
            }
            mesh.vertices = points;
            mesh.normals = normals;
            if (tangents.Length > 0) mesh.tangents = tangents;
            else mesh.RecalculateTangents();
            // Laid down through a mirror, its faces would look at the floor.
            if (lay.determinant < 0f)
                for (int s = 0; s < mesh.subMeshCount; s++) mesh.SetTriangles(mesh.GetTriangles(s).Reverse().ToArray(), s);
            mesh.RecalculateBounds();
            return mesh;
        }

        // The height over "foot" that half of what faces up, by its area, lies below.
        private static float HalfWay(Vector3[] points, int[] corners, float foot)
        {
            var faces = new List<(float high, float area)>();
            for (int i = 0; i + 2 < corners.Length; i += 3)
            {
                Vector3 a = points[corners[i]], b = points[corners[i + 1]], c = points[corners[i + 2]];
                float up = Vector3.Cross(b - a, c - a).y;
                if (up > 0f) faces.Add(((a.y + b.y + c.y) / 3f - foot, up));
            }
            faces.Sort((x, y) => x.high.CompareTo(y.high));
            float left = faces.Sum(f => f.area) * 0.5f;
            foreach ((float high, float area) in faces)
                if ((left -= area) <= 0f) return high;
            throw new System.InvalidOperationException("nothing of the carpet faces up");
        }
    }
}
