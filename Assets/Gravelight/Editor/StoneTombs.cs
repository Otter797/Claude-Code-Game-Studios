using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The crypts' stone tombs, one at a time. "Stone Caskets" (CC-BY, see CREDITS.md) is one mesh of three tombs in a
    /// row, each as long as a man is tall. A map wants one against a wall: fitted to the length of one, the whole row
    /// stood knee-high. This cuts the mesh into its three tombs and saves each as a prefab; the file itself is untouched.
    /// </summary>
    public static class StoneTombs
    {
        /// <summary>The tombs' ids in the decor catalogue: one with its lid whole, one with it cracked, one with it fallen in.</summary>
        public const string Whole = "stone_casket", Cracked = "stone_casket_cracked", Broken = "stone_casket_broken";

        private const string Source = "Assets/Gravelight/Models/Decor/stone_caskets.glb";
        // Raised whenever the recipe below changes, so the prefabs are made again.
        private const string Stamp = "stone-tombs-v1";
        // The three as they stand in the file, along the row.
        private static readonly string[] Row = { Broken, Cracked, Whole };

        /// <summary>The ids of the tombs this makes.</summary>
        public static IEnumerable<string> Ids => Row;

        /// <summary>Where the tomb called <paramref name="id"/> is saved.</summary>
        public static string PathOf(string id) => MadeModel.Folder + "/" + id + ".prefab";

        /// <summary>
        /// The tomb called <paramref name="id"/>, made when missing or out of date. Null for any other id, and when the
        /// row is not in the project or is not three tombs any more.
        /// </summary>
        public static GameObject Build(string id, bool force = false)
        {
            int which = System.Array.IndexOf(Row, id);
            if (which < 0) return null;
            if (MadeModel.IsMade(PathOf(id), Stamp, out GameObject made) && !force) return made;
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            MeshFilter row = file != null ? file.GetComponentInChildren<MeshFilter>(true) : null;
            if (row == null || row.sharedMesh == null) return null;
            List<Mesh> tombs = Apart(row.sharedMesh);
            if (tombs.Count != Row.Length)
            {
                Debug.LogError($"[Gravelight] {Source} is {tombs.Count} separate pieces, not {Row.Length} tombs (has the model changed?).");
                return null;
            }
            for (int i = 0; i < tombs.Count; i++)
                if (i != which) Object.DestroyImmediate(tombs[i]);
            tombs[which].name = id;
            Mesh saved = MadeModel.Save(tombs[which], $"{MadeModel.Folder}/{id}_mesh.asset");
            // The file's own turn and size stand it up.
            return MadeModel.SavePrefab(PathOf(id), "Tomb", saved, row.GetComponent<MeshRenderer>().sharedMaterials, row.transform.rotation, row.transform.lossyScale, Stamp);
        }

        /// <summary>The separate pieces of <paramref name="mesh"/>, each a mesh of its own, in order along its longest side.</summary>
        public static List<Mesh> Apart(Mesh mesh)
        {
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            Vector2[] uv = mesh.uv;
            int[] corners = mesh.triangles;
            int[] piece = MadeModel.Pieces(points, corners);

            var faces = new Dictionary<int, List<int>>();
            for (int t = 0; t + 2 < corners.Length; t += 3)
            {
                if (!faces.TryGetValue(piece[corners[t]], out List<int> of)) faces[piece[corners[t]]] = of = new List<int>();
                of.Add(corners[t]);
                of.Add(corners[t + 1]);
                of.Add(corners[t + 2]);
            }
            var pieces = new List<Mesh>();
            foreach (List<int> of in faces.Values)
            {
                var kept = new Dictionary<int, int>();
                var from = new List<int>();
                var made = new int[of.Count];
                for (int i = 0; i < of.Count; i++)
                {
                    if (!kept.TryGetValue(of[i], out int at))
                    {
                        kept[of[i]] = at = from.Count;
                        from.Add(of[i]);
                    }
                    made[i] = at;
                }
                T[] Kept<T>(T[] all) => all.Length != points.Length ? new T[0] : from.ConvertAll(i => all[i]).ToArray();
                var one = new Mesh { name = mesh.name + "_" + pieces.Count, vertices = Kept(points), normals = Kept(normals), tangents = Kept(tangents), uv = Kept(uv), triangles = made };
                one.RecalculateBounds();
                pieces.Add(one);
            }
            Vector3 size = mesh.bounds.size;
            int along = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            pieces.Sort((a, b) => a.bounds.center[along].CompareTo(b.bounds.center[along]));
            return pieces;
        }
    }
}
