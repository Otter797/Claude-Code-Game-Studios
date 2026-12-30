using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What the makers of models share: telling a mesh's separate pieces apart, and saving a made mesh and its prefab
    /// over the last ones, so that every map keeps pointing at them.
    /// </summary>
    internal static class MadeModel
    {
        /// <summary>Where made furniture is saved.</summary>
        internal const string Folder = "Assets/Gravelight/Models/Decor/Made";

        /// <summary>
        /// For each of a mesh's <paramref name="points"/>, a number that all the points of one piece share. Points are of
        /// one piece when a face joins them, or when they lie on each other (a seam in the picture splits a point in two).
        /// </summary>
        /// <param name="corners">The mesh's triangles, three points each.</param>
        internal static int[] Pieces(Vector3[] points, int[] corners)
        {
            var joined = new int[points.Length];
            for (int i = 0; i < joined.Length; i++) joined[i] = i;
            int Root(int a)
            {
                while (joined[a] != a) a = joined[a] = joined[joined[a]];
                return a;
            }
            if (points.Length == 0) return joined;
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) bounds.Encapsulate(p);
            float cell = Mathf.Max(bounds.size.magnitude * 1e-5f, 1e-7f);
            var at = new Dictionary<Vector3Int, int>(points.Length);
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = (points[i] - bounds.min) / cell;
                var key = new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
                if (at.TryGetValue(key, out int other)) joined[Root(i)] = Root(other);
                else at[key] = i;
            }
            for (int t = 0; t + 2 < corners.Length; t += 3)
            {
                joined[Root(corners[t])] = Root(corners[t + 1]);
                joined[Root(corners[t + 1])] = Root(corners[t + 2]);
            }
            for (int i = 0; i < joined.Length; i++) joined[i] = Root(i);
            return joined;
        }

        /// <summary>Saves <paramref name="made"/> at <paramref name="path"/>. A mesh already there keeps its id and takes the new shape. Returns the saved one: use that, not <paramref name="made"/>.</summary>
        internal static Mesh Save(Mesh made, string path)
        {
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                ModelMaterials.Folder(path.Substring(0, path.LastIndexOf('/')));
                AssetDatabase.CreateAsset(made, path);
                return made;
            }
            saved.Clear();   // or, if it has been drawn already, it is drawn and photographed in its old shape until Unity is started again
            EditorUtility.CopySerialized(made, saved);
            Object.DestroyImmediate(made);
            EditorUtility.SetDirty(saved);
            AssetDatabase.SaveAssetIfDirty(saved);
            return saved;
        }

        /// <summary>A part of a made prefab: a mesh, what it is made of, and where it stands.</summary>
        internal readonly struct Part
        {
            internal readonly string Name;
            internal readonly Mesh Mesh;
            internal readonly Material[] Materials;
            internal readonly Vector3 At, Scale;
            internal readonly Quaternion Turn;
            internal readonly bool Casts;

            /// <param name="casts">False when another part of the prefab throws the shadow for this one too.</param>
            internal Part(string name, Mesh mesh, Material[] materials, Vector3 at, Quaternion turn, Vector3 scale, bool casts = true)
            {
                Name = name;
                Mesh = mesh;
                Materials = materials;
                At = at;
                Turn = turn;
                Scale = scale;
                Casts = casts;
            }
        }

        /// <summary>Saves a prefab of one part, called <paramref name="part"/>, that shows <paramref name="mesh"/>. <paramref name="stamp"/> names the recipe it was made by: <see cref="IsMade"/> asks for it.</summary>
        internal static GameObject SavePrefab(string path, string part, Mesh mesh, Material[] materials, Quaternion turn, Vector3 scale, string stamp) =>
            SavePrefab(path, stamp, new Part(part, mesh, materials, Vector3.zero, turn, scale));

        /// <summary>Saves a prefab of these parts. <paramref name="stamp"/> names the recipe it was made by: <see cref="IsMade"/> asks for it.</summary>
        internal static GameObject SavePrefab(string path, string stamp, params Part[] parts)
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            try
            {
                foreach (Part part in parts)
                {
                    var shown = new GameObject(part.Name);
                    shown.transform.SetParent(root.transform, false);
                    shown.transform.SetLocalPositionAndRotation(part.At, part.Turn);
                    shown.transform.localScale = part.Scale;
                    shown.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                    var renderer = shown.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = part.Materials;
                    if (!part.Casts) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetImporter importer = AssetImporter.GetAtPath(path);
            importer.userData = stamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>How high a prefab is as it was made, metres: placed at that height (see <see cref="Gravelight.Game.ModelFit"/>), it is neither shrunk nor stretched.</summary>
        internal static float Tall(GameObject prefab)
        {
            if (prefab == null) return 0f;
            float low = float.MaxValue, high = float.MinValue;
            Matrix4x4 toPrefab = prefab.transform.worldToLocalMatrix;
            foreach (MeshFilter shown in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (shown.sharedMesh == null) continue;
                Bounds box = shown.sharedMesh.bounds;
                Matrix4x4 at = toPrefab * shown.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var side = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                    float y = at.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, side)).y;
                    (low, high) = (Mathf.Min(low, y), Mathf.Max(high, y));
                }
            }
            return high > low ? high - low : 0f;
        }

        /// <summary>True when the prefab at <paramref name="path"/> was made by the recipe called <paramref name="stamp"/> and all its parts still show a mesh.</summary>
        internal static bool IsMade(string path, string stamp, out GameObject prefab)
        {
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || !(AssetImporter.GetAtPath(path) is AssetImporter importer) || importer.userData != stamp) return false;
            MeshFilter[] shown = prefab.GetComponentsInChildren<MeshFilter>(true);
            return shown.Length > 0 && System.Array.TrueForAll(shown, f => f.sharedMesh != null);
        }
    }
}
