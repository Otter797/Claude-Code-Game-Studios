using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Flames for three pieces that came without them. The candelabra's are cards, crossed two and two, but the
    /// picture they show a patch of is not in the file: each drew as a plain white block. The candle stand has wicks,
    /// and wax painted as if lit from above, but no flames. The lantern has a candle in it that nobody lit. This makes a
    /// copy of each with a still picture of a flame (see <see cref="FlameSheet.Still"/>) on every candle; the downloaded
    /// files are untouched. (The first two are CC-BY: see CREDITS.md.)
    /// <example><code>
    /// GameObject lit = CandleFlames.Build(CandleFlames.Candelabra);   // null when the model is not in the project
    /// </code></example>
    /// </summary>
    public static class CandleFlames
    {
        /// <summary>The three pieces, by their ids in the decor catalogue. (The same lantern stands there unlit as well, as "lantern_wood".)</summary>
        public const string Candelabra = "candelabra", CandleStand = "candlestand", Lantern = "lantern_lit";

        private const string Models = "Assets/Gravelight/Models/Decor/", LanternModel = "Assets/Gravelight/Models/DecorPH/wooden_lantern_01/wooden_lantern_01_1k.gltf";
        // Raised whenever the recipe below changes, so what it makes is made again.
        private const string Stamp = "candle-flames-v1";
        // A flame's card: how wide it is for its height, and how tall on the candle stand (the model is in centimetres).
        private const float CardWide = 0.62f, StandFlame = 3.6f;
        // A wick is a thin upright piece: at least this many times as tall as it is thick, and no thicker than this (centimetres).
        private const float WickSlender = 3f, WickThick = 0.25f;
        // In the lantern: how tall the flame is, how far from its middle line the candle may stand and how high its wick may be at the
        // most (its roof is over that), as shares of its height; and how far down the wick the flame begins, as a share of the flame.
        private const float LanternFlame = 0.1f, LanternCandle = 0.05f, LanternRoof = 0.6f, DownTheWick = 0.3f;
        // How far each candle's crossed cards are turned from the last one's, degrees, so that no two look alike.
        private const float Turn = 37f;

        /// <summary>One flame: where its foot is, and how tall and wide its cards are.</summary>
        public readonly struct Flame
        {
            /// <summary>The middle of its cards' lower edge.</summary>
            public readonly Vector3 Foot;
            /// <summary>Its cards' height and width.</summary>
            public readonly float Tall, Wide;

            /// <summary>A flame of this size, standing here.</summary>
            public Flame(Vector3 foot, float tall, float wide)
            {
                Foot = foot;
                Tall = tall;
                Wide = wide;
            }
        }

        /// <summary>Where the copy of the piece called <paramref name="id"/> is saved.</summary>
        public static string PathOf(string id) => $"{MadeModel.Folder}/{id}_lit.prefab";

        /// <summary>
        /// The piece called <paramref name="id"/> with a flame on each of its candles, made when missing or out of date.
        /// Null when its model is not in the project or has no candles this knows (the caller then uses the model as it is).
        /// </summary>
        public static GameObject Build(string id, bool force = false)
        {
            bool stand = id == CandleStand;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(id == Lantern ? LanternModel : Models + (stand ? "study_props.glb" : "candelabra.glb"));
            Material flame = model != null ? DecorAssets.Flame("Assets/Gravelight/Materials/Decor/Candle_Flame.mat", FlameSheet.Still(), DecorAssets.StandGlow) : null;
            if (flame == null) return null;
            if (!force && MadeModel.IsMade(PathOf(id), Stamp, out GameObject made)) return made;
            if (id == Lantern) return LitLantern(model, flame);

            MeshFilter piece = Showing(model, stand ? "Candle_Stand" : "lambert4");   // the piece itself, and what says where its flames are
            MeshFilter mark = stand ? piece : Showing(model, "lambert3");
            List<Flame> flames = piece == null || mark == null ? new List<Flame>() : stand ? OnWicks(Points(mark), mark.sharedMesh.triangles) : OnCards(Points(mark), mark.sharedMesh.triangles);
            if (flames.Count == 0)
            {
                Debug.LogError($"[Gravelight] No candles were found on the {id} (has the model changed?); it is left as it was.");
                return null;
            }
            Mesh cards = MadeModel.Save(Cards(flames), $"{MadeModel.Folder}/{id}_flames.asset");
            Transform at = piece.transform;
            return MadeModel.SavePrefab(PathOf(id), Stamp,
                new MadeModel.Part("Piece", piece.sharedMesh, piece.GetComponent<Renderer>().sharedMaterials, at.position, at.rotation, at.lossyScale),
                new MadeModel.Part("Flames", cards, new[] { flame }, Vector3.zero, Quaternion.identity, Vector3.one));
        }

        // The lantern as it came, all of its parts, with a flame on the wick of the candle inside.
        private static GameObject LitLantern(GameObject model, Material flame)
        {
            var parts = new List<MadeModel.Part>();
            var points = new List<Vector3>();
            foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || !f.TryGetComponent(out MeshRenderer shown)) continue;
                parts.Add(new MadeModel.Part("Lantern" + parts.Count, f.sharedMesh, shown.sharedMaterials, f.transform.position, f.transform.rotation, f.transform.lossyScale));
                points.AddRange(Points(f));
            }
            if (points.Count == 0 || !InLantern(points, out Flame burning))
            {
                Debug.LogError("[Gravelight] No candle was found in the lantern (has the model changed?); there is no lit one.");
                return null;
            }
            Mesh cards = MadeModel.Save(Cards(new[] { burning }), $"{MadeModel.Folder}/{Lantern}_flames.asset");
            parts.Add(new MadeModel.Part("Flames", cards, new[] { flame }, Vector3.zero, Quaternion.identity, Vector3.one));
            return MadeModel.SavePrefab(PathOf(Lantern), Stamp, parts.ToArray());
        }

        /// <summary>The flame for a lantern's candle, which stands on its middle line: what is highest there below the roof is the wick. False when nothing stands there.</summary>
        public static bool InLantern(IReadOnlyList<Vector3> points, out Flame flame)
        {
            var box = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) box.Encapsulate(p);
            float tall = box.size.y * LanternFlame, far = box.size.y * LanternCandle, roof = box.min.y + box.size.y * LanternRoof;
            Vector3 wick = box.min;
            foreach (Vector3 p in points)
                if (p.y > wick.y && p.y < roof && new Vector2(p.x - box.center.x, p.z - box.center.z).magnitude < far) wick = p;
            flame = new Flame(wick - Vector3.up * tall * DownTheWick, tall, tall * CardWide);
            return wick.y > box.min.y + tall;
        }

        /// <summary>
        /// Two crossed upright cards for each flame, each showing the whole of the flame's picture: four corners a card, in the
        /// order lower left, upper left, upper right, lower right.
        /// </summary>
        public static Mesh Cards(IReadOnlyList<Flame> flames)
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var corners = new List<int>();
            for (int i = 0; i < flames.Count; i++)
                for (int card = 0; card < 2; card++)
                {
                    Vector3 side = Quaternion.Euler(0f, i * Turn + card * 90f, 0f) * Vector3.right * (flames[i].Wide * 0.5f), up = Vector3.up * flames[i].Tall;
                    float left = i % 2, right = 1f - left;   // every other candle's flame leans the other way
                    int first = points.Count;
                    points.AddRange(new[] { flames[i].Foot - side, flames[i].Foot - side + up, flames[i].Foot + side + up, flames[i].Foot + side });
                    uv.AddRange(new[] { new Vector2(left, 0f), new Vector2(left, 1f), new Vector2(right, 1f), new Vector2(right, 0f) });
                    corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
            var mesh = new Mesh { name = "candle_flames" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The flames that a model's own flame cards stand for: one for each place where cards cross.</summary>
        public static List<Flame> OnCards(Vector3[] points, int[] corners)
        {
            var flames = new List<Flame>();
            foreach (Bounds card in Pieces(points, corners))
            {
                var foot = new Vector3(card.center.x, card.min.y, card.center.z);
                if (flames.Exists(f => (f.Foot - foot).sqrMagnitude < card.size.y * card.size.y * 0.01f)) continue;   // the other card of the pair
                flames.Add(new Flame(foot, card.size.y, card.size.y * CardWide));
            }
            return flames;
        }

        /// <summary>A flame for each wick among a mesh's pieces, its foot half-way up the wick.</summary>
        public static List<Flame> OnWicks(Vector3[] points, int[] corners)
        {
            var flames = new List<Flame>();
            foreach (Bounds piece in Pieces(points, corners))
            {
                float thick = Mathf.Max(piece.size.x, piece.size.z);
                if (thick > WickThick || piece.size.y < thick * WickSlender) continue;
                flames.Add(new Flame(piece.center, StandFlame, StandFlame * CardWide));
            }
            return flames;
        }

        // The box round each separate piece of a mesh.
        private static IEnumerable<Bounds> Pieces(Vector3[] points, int[] corners)
        {
            int[] piece = MadeModel.Pieces(points, corners);
            var boxes = new Dictionary<int, Bounds>();
            for (int i = 0; i < points.Length; i++)
            {
                Bounds box = boxes.TryGetValue(piece[i], out Bounds b) ? b : new Bounds(points[i], Vector3.zero);
                box.Encapsulate(points[i]);
                boxes[piece[i]] = box;
            }
            return boxes.Values;
        }

        // A part's points where they are in the model, whichever way the file's own parts are turned.
        private static Vector3[] Points(MeshFilter part) => System.Array.ConvertAll(part.sharedMesh.vertices, part.transform.TransformPoint);

        private static MeshFilter Showing(GameObject model, string material)
        {
            foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null && f.TryGetComponent(out MeshRenderer r) && r.sharedMaterial != null && r.sharedMaterial.name == material) return f;
            return null;
        }
    }
}
