using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The library's book piles. The books model holds single books and "packs": rows made to stand
    /// on a shelf, textured on their spines only, which read as striped blocks standing loose on a
    /// table. This lays single books flat, one on another, and saves each pile as a prefab; the file
    /// itself is untouched. ("Elegan old book pack" by boglarka4 is CC-BY: see CREDITS.md.)
    /// </summary>
    public static class BookPiles
    {
        private const string Source = "Assets/Gravelight/Models/Decor/books.glb";
        private const string Folder = "Assets/Gravelight/Models/Decor/Made";
        // Raised whenever a pile below changes, so the prefabs are made again.
        private const string Stamp = "book-piles-v1";

        /// <summary>One book of a pile, bottom first.</summary>
        public struct Volume
        {
            /// <summary>The book's parts (its cover and its paper), each with a mesh.</summary>
            public GameObject[] Parts;
            /// <summary>Degrees it is turned on the pile.</summary>
            public float Yaw;
            /// <summary>How far its middle sits off the pile's middle, metres.</summary>
            public Vector2 Nudge;
        }

        // Which single books make each pile (bottom first), how far each is turned and nudged (x, z).
        private static readonly (string id, (string book, float yaw, float x, float z)[] books)[] Piles =
        {
            ("book_pile_a", new[] { ("Book_1", 0f, 0f, 0f), ("Book_6", 16f, 0.008f, -0.004f), ("Book_2", -11f, -0.006f, 0.007f) }),
            ("book_pile_b", new[]
            {
                ("Book_12", 0f, 0f, 0f), ("Book_8", -13f, 0.006f, 0.004f), ("Book_3", 9f, -0.005f, -0.006f),
                ("Book_9", 27f, 0.01f, 0.003f), ("Book_4", -6f, -0.004f, 0.008f),
            }),
            ("book_pile_c", new[] { ("Book_11", 0f, 0f, 0f), ("Book_5", 21f, -0.007f, 0.005f), ("Book_13", -17f, 0.009f, -0.003f), ("Book_7", 8f, 0.002f, 0.006f) }),
        };

        /// <summary>The ids of the piles this makes.</summary>
        public static IEnumerable<string> Ids
        {
            get
            {
                foreach ((string id, _) in Piles) yield return id;
            }
        }

        /// <summary>Remakes every pile whatever is on disk (-executeMethod).</summary>
        public static void RebuildFromCommandLine()
        {
            bool all = true;
            foreach (string id in Ids) all &= Build(id, true) != null;
            AssetDatabase.SaveAssets();
            Debug.Log(all ? $"[Gravelight] Book piles made in {Folder}." : "[Gravelight] Book piles FAILED.");
            EditorApplication.Exit(all ? 0 : 1);
        }

        /// <summary>
        /// The pile called <paramref name="id"/>, made when missing or out of date. Null when the books
        /// model is not in the project or lacks one of the pile's books.
        /// </summary>
        public static GameObject Build(string id, bool force = false)
        {
            (string book, float yaw, float x, float z)[] spec = null;
            foreach ((string pileId, (string, float, float, float)[] books) in Piles)
                if (pileId == id) spec = books;
            if (spec == null) return null;

            string path = $"{Folder}/{id}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!force && prefab != null && AssetImporter.GetAtPath(path) is AssetImporter made && made.userData == Stamp) return prefab;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            if (model == null) return null;

            GameObject pile = null;
            try
            {
                var volumes = new List<Volume>();
                foreach ((string book, float yaw, float x, float z) in spec)
                {
                    var parts = new List<GameObject>();
                    foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true))
                        if (f.sharedMesh != null && (f.name == $"{book}_{book}_0" || f.name == $"{book}_{book}_paper_0")) parts.Add(f.gameObject);
                    if (parts.Count == 0)
                    {
                        Debug.LogError($"[Gravelight] Book piles: {Source} has no '{book}' (has the model changed?).");
                        return null;
                    }
                    volumes.Add(new Volume { Parts = parts.ToArray(), Yaw = yaw, Nudge = new Vector2(x, z) });
                }
                pile = Stack(id, volumes);
                if (pile == null) return null;
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Gravelight/Models/Decor", "Made");
                PrefabUtility.SaveAsPrefabAsset(pile, path);
                AssetImporter importer = AssetImporter.GetAtPath(path);
                importer.userData = Stamp;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            finally
            {
                if (pile != null) Object.DestroyImmediate(pile);
            }
        }

        /// <summary>
        /// A new object called <paramref name="name"/> holding copies of <paramref name="books"/> lying
        /// flat, each resting on the one before, the first on the ground at the object's origin. A book
        /// lies on its largest face whichever way its mesh was modelled. Null when a book has no mesh.
        /// </summary>
        public static GameObject Stack(string name, IReadOnlyList<Volume> books)
        {
            var pile = new GameObject(name);
            float top = 0f;
            for (int i = 0; i < books.Count; i++)
            {
                Volume v = books[i];
                var book = new GameObject("Book" + i).transform;
                book.SetParent(pile.transform, false);
                var flat = new GameObject("Flat").transform;
                flat.SetParent(book, false);
                bool any = false;
                Bounds b = default;
                if (v.Parts != null)
                    foreach (GameObject source in v.Parts)
                    {
                        if (source == null || !source.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                        var part = new GameObject(source.name);
                        part.transform.SetParent(flat, false);
                        part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                        var renderer = part.AddComponent<MeshRenderer>();
                        if (source.TryGetComponent(out MeshRenderer from)) renderer.sharedMaterials = from.sharedMaterials;
                        if (!any) b = filter.sharedMesh.bounds;
                        else b.Encapsulate(filter.sharedMesh.bounds);
                        any = true;
                    }
                if (!any)
                {
                    Object.DestroyImmediate(pile);
                    return null;
                }
                // Lay it on its largest face: turn the mesh's thinnest side to point up.
                Vector3 size = b.size;
                Quaternion lay = size.y <= size.x && size.y <= size.z ? Quaternion.identity
                    : size.x <= size.z ? Quaternion.Euler(0f, 0f, 90f)
                    : Quaternion.Euler(90f, 0f, 0f);
                flat.localRotation = lay;
                Vector3 centre = lay * b.center;
                float thick = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
                flat.localPosition = new Vector3(-centre.x, thick * 0.5f - centre.y, -centre.z);
                book.localPosition = new Vector3(v.Nudge.x, top, v.Nudge.y);
                book.localRotation = Quaternion.Euler(0f, v.Yaw, 0f);
                top += thick;
            }
            return pile;
        }

        /// <summary>How tall a made pile stands, from its meshes (0 when it has none).</summary>
        public static float Height(GameObject pile)
        {
            if (pile == null) return 0f;
            bool any = false;
            float lo = 0f, hi = 0f;
            Matrix4x4 toPile = pile.transform.worldToLocalMatrix;
            foreach (MeshFilter f in pile.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                Bounds b = f.sharedMesh.bounds;
                Matrix4x4 m = toPile * f.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var p = new Vector3((corner & 1) == 0 ? b.min.x : b.max.x, (corner & 2) == 0 ? b.min.y : b.max.y, (corner & 4) == 0 ? b.min.z : b.max.z);
                    float y = m.MultiplyPoint3x4(p).y;
                    lo = any ? Mathf.Min(lo, y) : y;
                    hi = any ? Mathf.Max(hi, y) : y;
                    any = true;
                }
            }
            return any ? hi - lo : 0f;
        }
    }
}
