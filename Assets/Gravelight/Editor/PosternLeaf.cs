using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Corner = Gravelight.EditorTools.CutMesh.Corner;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The treasury's postern door, made to fill its doorway. "Medieval Wooden Door" (CC-BY, see CREDITS.md) is a tall
    /// door with a round head, and its hinge pins stand beside it. Fitted pins and all, its leaf left a hand's breadth of
    /// the doorway open, its head stood up inside the wall, and it turned about the edge with the ring on it. This saves a
    /// leaf of the doorway's own shape, with its irons on the edge it turns about; the downloaded file is untouched.
    /// </summary>
    public static class PosternLeaf
    {
        /// <summary>The leaf: as wide as the postern's doorway, and as tall less a little air under the lintel, metres.</summary>
        public const float Wide = 1.6f, Tall = 2.49f;

        /// <summary>Where the made leaf is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/postern_leaf.prefab";

        private const string Source = "Assets/Gravelight/Models/WoodenDoor/WoodenDoor.glb";
        // Raised whenever the recipe below changes, so the leaf is made again.
        private const string Stamp = "postern-leaf-v2";
        // How tall the whole door is, round head and all, for its planks, irons and ring to be their right size, metres.
        private const float WholeDoor = 3.02f;
        // The foot of the leaf is ragged: below this share of its height its edges are taken to run straight down.
        private const float Foot = 0.03f;

        /// <summary>The door as downloaded; null when it is not in the project.</summary>
        public static GameObject AsDownloaded => AssetDatabase.LoadAssetAtPath<GameObject>(Source);

        /// <summary>The leaf, made when missing or out of date. Null when the door is not in the project.</summary>
        public static GameObject Build(bool force = false)
        {
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            GameObject file = AsDownloaded;
            MeshFilter door = file != null ? file.GetComponentInChildren<MeshFilter>(true) : null;
            if (door == null || door.sharedMesh == null) return null;
            Mesh saved = MadeModel.Save(Cut(door.sharedMesh, door.transform.localToWorldMatrix), MadeModel.Folder + "/postern_leaf_mesh.asset");
            return MadeModel.SavePrefab(PrefabPath, "Leaf", saved, door.GetComponent<MeshRenderer>().sharedMaterials, Quaternion.identity, Vector3.one, Stamp);
        }

        /// <summary>
        /// The leaf cut from <paramref name="door"/>: its foot on the ground, the edge with the irons on its left (-X) and
        /// their face to the front (-Z). <paramref name="stand"/> stands the mesh upright, its width along X.
        /// </summary>
        public static Mesh Cut(Mesh door, Matrix4x4 stand)
        {
            List<List<Corner>> pieces = CutMesh.Pieces(door, stand);
            List<Corner> leaf = pieces.OrderByDescending(p => CutMesh.Box(p).size.y).First();
            Bounds whole = CutMesh.Box(leaf);
            // The hinge pins stand beside the leaf. On its right, the door is turned to its mirror image.
            if (pieces.Any(p => CutMesh.Box(p).min.x >= whole.max.x))
            {
                pieces.ForEach(Mirror);
                whole = CutMesh.Box(leaf);
            }
            float size = WholeDoor / whole.size.y, left = whole.min.x;
            var faces = new List<Corner>();
            // Every level of the leaf is drawn out to the doorway's width.
            void Drawn(IEnumerable<Corner> piece)
            {
                foreach (Corner c in piece)
                {
                    (float x, float wider) = Across(c.At.x, c.At.y);
                    faces.Add(Moved(c, Stood(c.At, x), new Vector3(wider, size, size)));
                }
            }
            (float x, float wider) Across(float x, float height)
            {
                (float from, float to) = Edges(leaf, Mathf.Clamp(height, whole.min.y + whole.size.y * Foot, whole.max.y));
                return (Mathf.Max((x - from) * Wide / (to - from), 0f) - Wide * 0.5f, Wide / (to - from));
            }
            Vector3 Stood(Vector3 p, float x) => new Vector3(x, (p.y - whole.min.y) * size, (p.z - whole.center.z) * size);

            Drawn(Beheaded(leaf, new Vector3(0f, whole.min.y + Tall / size, 0f), Vector3.up));   // without its round head
            var rings = new List<List<Corner>>();
            foreach (List<Corner> piece in pieces)
            {
                if (piece == leaf || CutMesh.Box(piece).max.x <= left) continue;   // a hinge pin
                // An iron is drawn out with the planks (its shadow is painted on them), and ends at the edge it hangs by.
                if (CutMesh.Box(piece).min.x < left) Drawn(Beheaded(piece, new Vector3(left, 0f, 0f), Vector3.left));
                else rings.Add(piece);
            }
            // A ring stays round, and hangs where its shadow is painted. There is one on each face.
            foreach (IGrouping<bool, List<Corner>> ring in rings.GroupBy(p => CutMesh.Box(p).center.z < whole.center.z))
            {
                Bounds box = CutMesh.Box(ring.SelectMany(p => p).ToList());
                float at = Across(box.center.x, box.center.y).x;
                foreach (Corner c in ring.SelectMany(p => p)) faces.Add(Moved(c, Stood(c.At, at + (c.At.x - box.center.x) * size), Vector3.one * size));
            }
            return CutMesh.Joined("postern_leaf", faces);
        }

        private static void Mirror(List<Corner> piece)
        {
            for (int i = 0; i < piece.Count; i++)
            {
                Corner c = piece[i];
                c.At.x = -c.At.x;
                c.Normal.x = -c.Normal.x;
                c.Tangent.x = -c.Tangent.x;
                piece[i] = c;
            }
            CutMesh.TurnOver(piece);
        }

        // What of a piece is on the near side of a plane: the faces it crosses end on it, and the cut is closed.
        private static List<Corner> Beheaded(List<Corner> piece, Vector3 at, Vector3 away)
        {
            var kept = new List<Corner>(piece.Count);
            var cut = new List<(Corner from, Corner to)>();
            var near = new List<Corner>(4);
            for (int t = 0; t + 2 < piece.Count; t += 3)
            {
                near.Clear();
                Corner leaves = default, comes = default;
                bool crossed = false;
                for (int i = 0; i < 3; i++)
                {
                    Corner a = piece[t + i], b = piece[t + (i + 1) % 3];
                    float da = Vector3.Dot(a.At - at, away), db = Vector3.Dot(b.At - at, away);
                    if (da <= 0f) near.Add(a);
                    if (da <= 0f == db <= 0f) continue;
                    Corner on = Corner.Between(a, b, da / (da - db));
                    near.Add(on);
                    crossed = true;
                    if (da <= 0f) leaves = on;
                    else comes = on;
                }
                for (int i = 1; i + 1 < near.Count; i++) kept.AddRange(new[] { near[0], near[i], near[i + 1] });
                if (crossed) cut.Add((leaves, comes));
            }
            if (cut.Count == 0) return kept;
            Vector3 middle = Vector3.zero;
            foreach ((Corner from, Corner _) in cut) middle += from.At / cut.Count;
            Vector3 along = Vector3.Cross(away, Mathf.Abs(away.y) > 0.5f ? Vector3.forward : Vector3.up).normalized;
            foreach ((Corner from, Corner to) in cut)
            {
                // All one colour, its own edge's: there is no picture of the inside of a plank.
                Corner Face(Vector3 p) => new Corner { At = p, Normal = away, Tangent = CutMesh.WithHand(along, 1f), Uv = from.Uv };
                kept.AddRange(new[] { Face(to.At), Face(from.At), Face(middle) });
            }
            return kept;
        }

        // Where a piece's outline is at this height: its left and its right edge.
        private static (float from, float to) Edges(List<Corner> piece, float height)
        {
            float from = float.MaxValue, to = float.MinValue;
            for (int t = 0; t + 2 < piece.Count; t += 3)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = piece[t + i].At, b = piece[t + (i + 1) % 3].At;
                    if (Mathf.Min(a.y, b.y) > height || Mathf.Max(a.y, b.y) < height) continue;
                    float x = Mathf.Approximately(a.y, b.y) ? a.x : Mathf.Lerp(a.x, b.x, (height - a.y) / (b.y - a.y));
                    from = Mathf.Min(from, x);
                    to = Mathf.Max(to, x);
                }
            return (from, to);
        }

        private static Corner Moved(Corner c, Vector3 to, Vector3 scale)
        {
            c.At = to;
            c.Normal = new Vector3(c.Normal.x / scale.x, c.Normal.y / scale.y, c.Normal.z / scale.z).normalized;
            c.Tangent = CutMesh.WithHand(Vector3.Scale(c.Tangent, scale).normalized, c.Tangent.w);
            return c;
        }
    }
}
