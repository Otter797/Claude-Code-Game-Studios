using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Piles of loose stones, made from the separate rocks of Poly Haven's "Rock Moss Set 01" and
    /// "Rock Moss Set 02" (CC0, see CREDITS.md): a heap, and each set's rocks lying apart on the floor
    /// (as modelled a set is a row of rocks to pick from, which reads as rocks laid out on a counter).
    /// Each rock is sized, turned and let down onto the floor and onto the rocks already there, then
    /// bedded in, so none floats; each pile is saved as a prefab. The models' own files are untouched.
    /// A pile's floor is its y = 0 and its stones reach under it: a builder that stands a model on its
    /// lowest point sinks the pile by <see cref="Buried"/> afterwards.
    /// </summary>
    public static class StoneHeap
    {
        /// <summary>The heap's id in the decor catalogue.</summary>
        public const string Id = "stone_heap";
        /// <summary>The ids of the two rock sets' loose rocks in the decor catalogue.</summary>
        public const string LooseA = "rocks_moss_a", LooseB = "rocks_moss_b";
        /// <summary>
        /// How much of its own height each stone beds into the floor or the stone it comes down on. The
        /// rocks are scanned all round and their undersides are rounded: one resting on its lowest point
        /// shows a gap under it and reads as balancing. (The rock set itself sets its rocks into its ground.)
        /// </summary>
        public const float BedShare = 0.22f;

        /// <summary>Where the made heap is saved.</summary>
        public const string PrefabPath = Folder + "/" + Id + ".prefab";

        private const string Set01 = "Assets/Gravelight/Models/DecorPH/rock_moss_set_01/rock_moss_set_01_1k.gltf";
        private const string Set02 = "Assets/Gravelight/Models/DecorPH/rock_moss_set_02/rock_moss_set_02_1k.gltf";
        private const string Folder = "Assets/Gravelight/Models/Decor/Made";
        // The grid the stones are let down on, metres.
        private const float Cell = 0.025f;

        /// <summary>One stone of a pile, in the order they are let down.</summary>
        public struct Stone
        {
            /// <summary>An object with the stone's mesh.</summary>
            public GameObject Source;
            /// <summary>Its longest side, metres.</summary>
            public float Size;
            /// <summary>How it is turned, degrees.</summary>
            public Vector3 Turn;
            /// <summary>Where its middle comes down (x, z), metres from the pile's middle.</summary>
            public Vector2 At;
        }

        // A pile to make: the rock set its stones come from, a stamp raised whenever the pile changes (so its
        // prefab is made again), and its stones, first down first: which rock, its longest side, its turn,
        // and where it comes down.
        private sealed class Recipe
        {
            public string Source, Stamp;
            public (string rock, float size, Vector3 turn, Vector2 at)[] Stones;
        }

        private static readonly Dictionary<string, Recipe> Recipes = new Dictionary<string, Recipe>
        {
            // The heap. The wall it is heaped against is behind it (-z): the big stones lie at the back, the flat ones in front.
            [Id] = new Recipe
            {
                Source = Set02, Stamp = "stone-heap-v2",
                Stones = new[]
                {
                    ("rock11", 0.46f, new Vector3(0f, 25f, 0f), new Vector2(-0.26f, -0.14f)),
                    ("rock13", 0.44f, new Vector3(0f, 10f, 0f), new Vector2(0.22f, -0.15f)),
                    ("rock10", 0.42f, new Vector3(0f, -35f, 0f), new Vector2(-0.36f, 0.16f)),
                    ("rock12", 0.36f, new Vector3(0f, 60f, 0f), new Vector2(0.02f, 0.2f)),
                    ("rock09", 0.38f, new Vector3(0f, 15f, 0f), new Vector2(0.4f, 0.14f)),
                    ("rock08", 0.24f, new Vector3(0f, 140f, 0f), new Vector2(0.24f, 0.36f)),
                    ("rock08", 0.22f, new Vector3(0f, 70f, 0f), new Vector2(-0.54f, -0.12f)),
                    ("rock07", 0.4f, new Vector3(8f, 50f, -6f), new Vector2(-0.04f, -0.08f)),
                    ("rock12", 0.3f, new Vector3(-10f, 200f, 12f), new Vector2(-0.22f, 0.1f)),
                    ("rock09", 0.3f, new Vector3(5f, 110f, 8f), new Vector2(0.26f, 0.04f)),
                    ("rock08", 0.26f, new Vector3(12f, 30f, -8f), new Vector2(0.02f, -0.04f)),
                },
            },
            // Loose rocks: big and small mixed, turned every way, each on the floor clear of the others (one let
            // down half onto another would hang over the floor). No deeper for their width than the set's own row,
            // so they fit wherever the row was placed.
            [LooseA] = new Recipe
            {
                Source = Set01, Stamp = "loose-rocks-a-v1",
                Stones = new[]
                {
                    ("rock02", 0.5f, new Vector3(0f, 20f, 0f), new Vector2(-0.4f, 0.28f)),
                    ("rock05", 0.44f, new Vector3(0f, -50f, 0f), new Vector2(0.36f, -0.2f)),
                    ("rock04", 0.3f, new Vector3(0f, 75f, 0f), new Vector2(0.12f, 0.4f)),
                    ("rock03", 0.26f, new Vector3(0f, 130f, 0f), new Vector2(0.54f, 0.3f)),
                    ("rock06", 0.34f, new Vector3(4f, 200f, -3f), new Vector2(-0.18f, -0.37f)),
                    ("rock01", 0.24f, new Vector3(0f, 300f, 0f), new Vector2(-0.58f, -0.26f)),
                    ("rock03", 0.15f, new Vector3(0f, 40f, 0f), new Vector2(-0.01f, 0f)),
                },
            },
            [LooseB] = new Recipe
            {
                Source = Set02, Stamp = "loose-rocks-b-v1",
                Stones = new[]
                {
                    ("rock11", 0.42f, new Vector3(0f, 30f, 0f), new Vector2(-0.44f, 0.12f)),
                    ("rock10", 0.4f, new Vector3(0f, -20f, 0f), new Vector2(0.4f, 0.14f)),
                    ("rock13", 0.3f, new Vector3(0f, 80f, 0f), new Vector2(-0.04f, -0.2f)),
                    ("rock09", 0.28f, new Vector3(0f, 150f, 0f), new Vector2(-0.01f, 0.24f)),
                    ("rock08", 0.2f, new Vector3(0f, 60f, 0f), new Vector2(0.34f, -0.25f)),
                    ("rock12", 0.24f, new Vector3(3f, 250f, 4f), new Vector2(-0.4f, -0.31f)),
                    ("rock07", 0.22f, new Vector3(0f, 10f, 0f), new Vector2(0.62f, -0.2f)),
                },
            },
        };

        /// <summary>Remakes every pile whatever is on disk (-executeMethod).</summary>
        public static void RebuildFromCommandLine()
        {
            bool made = true;
            foreach (string id in Recipes.Keys) made &= Build(id, true) != null;
            AssetDatabase.SaveAssets();
            Debug.Log(made ? $"[Gravelight] Stone piles made in {Folder}." : "[Gravelight] Stone piles FAILED.");
            EditorApplication.Exit(made ? 0 : 1);
        }

        /// <summary>Where the pile called <paramref name="id"/> is saved.</summary>
        public static string PathOf(string id) => Folder + "/" + id + ".prefab";

        /// <summary>
        /// The heap, made when missing or out of date. Null when the rock set is not in the project or
        /// lacks one of the heap's rocks.
        /// </summary>
        public static GameObject Build(bool force = false) => Build(Id, force);

        /// <summary>
        /// The pile called <paramref name="id"/> (<see cref="Id"/>, <see cref="LooseA"/> or <see cref="LooseB"/>),
        /// made when missing or out of date. Null for any other id, and when its rock set is not in the
        /// project or lacks one of its rocks.
        /// </summary>
        public static GameObject Build(string id, bool force = false)
        {
            if (id == null || !Recipes.TryGetValue(id, out Recipe recipe)) return null;
            string path = PathOf(id);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!force && prefab != null && AssetImporter.GetAtPath(path) is AssetImporter made && made.userData == recipe.Stamp) return prefab;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(recipe.Source);
            if (model == null) return null;

            GameObject pile = null;
            try
            {
                var stones = new List<Stone>();
                foreach ((string rock, float size, Vector3 turn, Vector2 at) in recipe.Stones)
                {
                    GameObject source = null;
                    foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true))
                        if (f.sharedMesh != null && f.name.EndsWith(rock)) source = f.gameObject;
                    if (source == null)
                    {
                        Debug.LogError($"[Gravelight] Stone pile {id}: {recipe.Source} has no '{rock}' (has the model changed?).");
                        return null;
                    }
                    stones.Add(new Stone { Source = source, Size = size, Turn = turn, At = at });
                }
                pile = Heap(id, stones);
                if (pile == null)
                {
                    Debug.LogError($"[Gravelight] Stone pile {id}: a rock of {recipe.Source} has no mesh that can be read.");
                    return null;
                }
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Gravelight/Models/Decor", "Made");
                PrefabUtility.SaveAsPrefabAsset(pile, path);
                AssetImporter importer = AssetImporter.GetAtPath(path);
                importer.userData = recipe.Stamp;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            finally
            {
                if (pile != null) Object.DestroyImmediate(pile);
            }
        }

        /// <summary>
        /// A new object called <paramref name="name"/> holding copies of <paramref name="stones"/>, each
        /// sized by its longest side, turned, and let straight down over its spot until it meets the
        /// floor (the object's y = 0) or a stone already down, then bedded in by <see cref="BedShare"/> of its height.
        /// Null when a stone has no mesh, no size, or a mesh whose points cannot be read.
        /// </summary>
        public static GameObject Heap(string name, IReadOnlyList<Stone> stones)
        {
            var heap = new GameObject(name);
            // The heap's upper side so far, by grid cell; a cell not in it is bare floor.
            var top = new Dictionary<Vector2Int, float>();
            var lower = new Dictionary<Vector2Int, float>();
            var upper = new Dictionary<Vector2Int, float>();
            for (int i = 0; i < stones.Count; i++)
            {
                Stone s = stones[i];
                Mesh mesh = s.Source != null && s.Source.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                Bounds b = mesh != null ? mesh.bounds : default;
                float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (mesh == null || s.Size <= 0f || longest <= 0f)
                {
                    Object.DestroyImmediate(heap);
                    return null;
                }
                float scale = s.Size / longest;
                Quaternion turn = Quaternion.Euler(s.Turn);

                // The stone over its spot, its middle at the floor's height: where is its underside, where its top?
                Vector3[] points = mesh.vertices;
                for (int p = 0; p < points.Length; p++)
                {
                    Vector3 q = turn * ((points[p] - b.center) * scale);
                    points[p] = new Vector3(q.x + s.At.x, q.y, q.z + s.At.y);
                }
                lower.Clear();
                upper.Clear();
                int[] corners = mesh.triangles;
                for (int t = 0; t + 2 < corners.Length; t += 3)
                    Cover(points[corners[t]], points[corners[t + 1]], points[corners[t + 2]], lower, upper);
                if (lower.Count == 0)
                {
                    Object.DestroyImmediate(heap);
                    return null;
                }

                // Let down until some part of its underside meets what lies under it, then bedded in.
                float lift = float.NegativeInfinity, lowest = float.PositiveInfinity, highest = float.NegativeInfinity;
                foreach (KeyValuePair<Vector2Int, float> c in lower)
                {
                    lift = Mathf.Max(lift, (top.TryGetValue(c.Key, out float under) ? under : 0f) - c.Value);
                    lowest = Mathf.Min(lowest, c.Value);
                }
                foreach (KeyValuePair<Vector2Int, float> c in upper) highest = Mathf.Max(highest, c.Value);
                lift -= (highest - lowest) * BedShare;
                foreach (KeyValuePair<Vector2Int, float> c in upper)
                    top[c.Key] = Mathf.Max(top.TryGetValue(c.Key, out float was) ? was : 0f, c.Value + lift);

                var stone = new GameObject("Stone" + i).transform;
                stone.SetParent(heap.transform, false);
                stone.localPosition = new Vector3(s.At.x, lift, s.At.y);
                stone.localRotation = turn;
                stone.localScale = Vector3.one * scale;
                var part = new GameObject(s.Source.name);
                part.transform.SetParent(stone, false);
                part.transform.localPosition = -b.center;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                if (s.Source.TryGetComponent(out MeshRenderer from)) renderer.sharedMaterials = from.sharedMaterials;
            }
            return heap;
        }

        /// <summary>
        /// How much of a made heap's height lies under its own floor (its y = 0), 0..1: what to sink it by
        /// once a builder has stood it on its lowest point (see Game.ModelFit.Sink). Measured as the fit
        /// measures a model, by its stones' boxes, so the two agree. 0 when nothing reaches under the floor.
        /// </summary>
        public static float Buried(GameObject heap)
        {
            if (heap == null) return 0f;
            bool any = false;
            float lo = 0f, hi = 0f;
            Matrix4x4 toHeap = heap.transform.worldToLocalMatrix;
            foreach (MeshFilter f in heap.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                Bounds b = f.sharedMesh.bounds;
                Matrix4x4 m = toHeap * f.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var p = new Vector3((corner & 1) == 0 ? b.min.x : b.max.x, (corner & 2) == 0 ? b.min.y : b.max.y, (corner & 4) == 0 ? b.min.z : b.max.z);
                    float y = m.MultiplyPoint3x4(p).y;
                    lo = any ? Mathf.Min(lo, y) : y;
                    hi = any ? Mathf.Max(hi, y) : y;
                    any = true;
                }
            }
            return any && lo < 0f && hi > lo ? Mathf.Clamp01(-lo / (hi - lo)) : 0f;
        }

        // Notes, for every grid cell a triangle lies over, the lowest and the highest it reaches there.
        private static void Cover(Vector3 a, Vector3 b, Vector3 c, Dictionary<Vector2Int, float> lower, Dictionary<Vector2Int, float> upper)
        {
            float span = Mathf.Max(Flat(a, b), Mathf.Max(Flat(b, c), Flat(c, a)));
            int steps = Mathf.Max(1, Mathf.CeilToInt(span / (Cell * 0.5f)));
            for (int i = 0; i <= steps; i++)
                for (int j = 0; j <= steps - i; j++)
                {
                    Vector3 p = a + (b - a) * ((float)i / steps) + (c - a) * ((float)j / steps);
                    var cell = new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
                    if (!lower.TryGetValue(cell, out float lo) || p.y < lo) lower[cell] = p.y;
                    if (!upper.TryGetValue(cell, out float hi) || p.y > hi) upper[cell] = p.y;
                }
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
