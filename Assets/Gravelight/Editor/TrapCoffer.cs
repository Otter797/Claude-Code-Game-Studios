using System.Collections.Generic;
using System.Linq;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using Corner = Gravelight.EditorTools.CutMesh.Corner;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The trapped coffer, with a lid that opens. "Old wooden chest" (CC-BY, see CREDITS.md) is shut for good: a board closes its
    /// body under the lid, and the lid is a block. Once its trap was drawn it stood there as shut as before. This takes the lid
    /// off along its seam, cuts a way in through the board, hollows the lid, and lines lid and body with plain wood out of the
    /// chest's own picture. (The body has no inside of its own: its boards are bare faces, and from within they showed the straps
    /// and bolts painted on their outside.) The downloaded file is untouched.
    /// </summary>
    public static class TrapCoffer
    {
        /// <summary>Where the made coffer is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/trap_coffer.prefab";

        private const string Source = "Assets/Gravelight/Models/Decor/old_chest.glb";
        // Raised whenever the recipe below changes, so the coffer is made again.
        private const string Stamp = "trap-coffer-v2";

        // All in metres as the chest stands in its file, a metre wide: its foot at Y = 0, its front to +Z.
        // Every piece with its foot above the seam is the lid's.
        private const float Seam = 0.55f;
        // The board under the lid: its top. Seen from above: the way in through it, and how far the lid covers it.
        private const float BoardTop = 0.556f;
        private static readonly Rect WayIn = Rect.MinMaxRect(-0.34f, -0.1594f, 0.34f, 0.1586f), Covered = Rect.MinMaxRect(-0.398f, -0.2194f, 0.398f, 0.2186f);
        // The lid: the line it turns about (its back edge), the wood its rim is seen to be from below, and the hollow in it.
        private static readonly Vector3 Hinge = new Vector3(0f, 0.5545f, -0.2344f);
        private const float LidUnder = 0.556f;
        private static readonly Rect LidRim = Rect.MinMaxRect(-0.403f, -0.2235f, 0.403f, 0.2225f), Hollow = Rect.MinMaxRect(-0.362f, -0.183f, 0.362f, 0.183f);
        // The body is a box as wide as the way in, whose floor lies on the chest's own foot. That leaves its sides four centimetres
        // thick. Each side, and the floor, is this many boards wide.
        private const float BoxFloor = 0.214f;
        private const int Boards = 3;
        // The hollow is roofed with this many staves. They follow the lid's shell, two centimetres under it (see Roof).
        private const int Staves = 8;
        // How far the edges that hands find are cut off, and how far the lid's floor stays clear of the hollow it is opened for.
        private const float EdgeCut = 0.004f, Clear = 0.004f;
        // The one plain board in the chest's picture (0..1 from the bottom left), its grain upright, and how much of the picture a metre of the chest takes up.
        private static readonly Rect Plank = new Rect(977f / 1024f, 94f / 1024f, 38f / 1024f, 226f / 1024f);
        private const float PerMetre = 0.264f;

        /// <summary>The coffer, made when missing or out of date. Null when the chest is not in the project or is not the one this was measured on.</summary>
        public static GameObject Build(bool force = false)
        {
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            MeshFilter chest = file != null ? file.GetComponentInChildren<MeshFilter>(true) : null;
            if (chest == null || chest.sharedMesh == null) return null;
            if (!Parted(chest.sharedMesh, chest.transform.localToWorldMatrix, out Mesh body, out Mesh lid))
            {
                Debug.LogError($"[Gravelight] {Source} has no lid and no board under it where they were measured (has the model changed?).");
                return null;
            }
            Material[] paint = chest.GetComponent<MeshRenderer>().sharedMaterials;
            return MadeModel.SavePrefab(PrefabPath, Stamp,
                new MadeModel.Part("Body", MadeModel.Save(body, MadeModel.Folder + "/trap_coffer_body_mesh.asset"), paint, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part(LootInteractable.LidName, MadeModel.Save(lid, MadeModel.Folder + "/trap_coffer_lid_mesh.asset"), paint, Hinge, Quaternion.identity, Vector3.one));
        }

        // The chest's body, open at the top, and its lid, which has its hinge at 0.
        private static bool Parted(Mesh chest, Matrix4x4 stand, out Mesh body, out Mesh lid)
        {
            body = lid = null;
            List<List<Corner>> pieces = CutMesh.Pieces(chest, stand);
            List<List<Corner>> above = pieces.Where(p => CutMesh.Box(p).min.y > Seam).ToList(), below = pieces.Except(above).ToList();
            if (above.Count == 0 || below.Count == 0) return false;
            // The board is the highest of what stays, and the lid's own floor the lowest of what goes.
            List<Corner> board = below.OrderByDescending(p => CutMesh.Box(p).max.y).First(), floor = above.OrderBy(p => CutMesh.Box(p).min.y).First();
            if (Mathf.Abs(CutMesh.Box(board).max.y - BoardTop) > EdgeCut || CutMesh.Box(board).size.x < Covered.width || CutMesh.Box(floor).size.x < LidRim.width) return false;

            var stays = new List<Corner>();
            foreach (List<Corner> piece in below) stays.AddRange(piece == board ? Opened(piece) : piece);
            Frame(stays, Vector3.up, BoardTop, Covered, WayIn, 0);
            Box(stays, WayIn, BoardTop - EdgeCut, BoxFloor, 4);

            var goes = new List<Corner>();
            foreach (List<Corner> piece in above) goes.AddRange(piece == floor ? CutMesh.Holed(piece, Grown(Hollow, Clear)) : piece);
            Frame(goes, Vector3.down, LidUnder, LidRim, Hollow, 8);
            Walls(goes, Hollow, LidUnder + EdgeCut, Roof, 12);
            for (int i = 0; i < Staves; i++)
            {
                float from = Mathf.Lerp(Hollow.yMin, Hollow.yMax, i / (float)Staves), to = Mathf.Lerp(Hollow.yMin, Hollow.yMax, (i + 1f) / Staves);
                var facing = new Vector3(0f, from - to, Roof(to) - Roof(from));   // down into the hollow
                Board(goes, 16 + i, facing.normalized, new Vector3(Hollow.xMin, Roof(from), from), new Vector3(Hollow.xMax, Roof(from), from), new Vector3(Hollow.xMax, Roof(to), to), new Vector3(Hollow.xMin, Roof(to), to));
            }
            for (int i = 0; i < goes.Count; i++)
            {
                Corner c = goes[i];
                c.At -= Hinge;
                goes[i] = c;
            }
            body = CutMesh.Joined("trap_coffer_body", stays);
            lid = CutMesh.Joined("trap_coffer_lid", goes);
            return true;
        }

        // The board with the way in through it. Its top ends where the lid covers it: from there on new wood is laid.
        private static List<Corner> Opened(List<Corner> board)
        {
            var top = new List<Corner>();
            var rest = new List<Corner>();
            for (int t = 0; t + 2 < board.Count; t += 3)
                (Mathf.Min(board[t].At.y, board[t + 1].At.y, board[t + 2].At.y) > BoardTop - EdgeCut ? top : rest).AddRange(new[] { board[t], board[t + 1], board[t + 2] });
            return CutMesh.Holed(top, Covered).Concat(CutMesh.Holed(rest, WayIn)).ToList();
        }

        // How high the hollow of the lid is under its shell, this far to the front of the middle.
        private static float Roof(float z) => 0.745f - 1.51f * z * z;

        // Four boards round a hole, mitred at their corners, with the edge of the hole cut off.
        private static void Frame(List<Corner> to, Vector3 facing, float height, Rect outside, Rect hole, int first)
        {
            Rect edge = Grown(hole, EdgeCut);
            Vector3[] far = Round(outside, height), near = Round(edge, height), lip = Round(hole, height - facing.y * EdgeCut);
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                Board(to, first + i, facing, far[i], far[next], near[next], near[i]);
                Vector3 inward = Vector3.Cross(Vector3.up, far[next] - far[i]).normalized;
                if (Vector3.Dot(inward, new Vector3(hole.center.x, height, hole.center.y) - far[i]) < 0f) inward = -inward;
                Board(to, first + i, (facing + inward).normalized, near[i], near[next], lip[next], lip[i]);
            }
        }

        // The four sides of a hole, seen from inside it, from this height to where "end" says they stop.
        private static void Walls(List<Corner> to, Rect hole, float height, System.Func<float, float> end, int first)
        {
            foreach (bool front in new[] { true, false })
            {
                float z = front ? hole.yMax : hole.yMin;
                Board(to, first++, front ? Vector3.back : Vector3.forward, new Vector3(hole.xMin, height, z), new Vector3(hole.xMax, height, z), new Vector3(hole.xMax, end(z), z), new Vector3(hole.xMin, end(z), z));
            }
            foreach (bool right in new[] { true, false })
            {
                float x = right ? hole.xMax : hole.xMin;
                var outline = new List<Vector3> { new Vector3(x, height, hole.yMin), new Vector3(x, height, hole.yMax) };
                for (int i = Staves; i >= 0; i--)
                {
                    float z = Mathf.Lerp(hole.yMin, hole.yMax, i / (float)Staves);
                    outline.Add(new Vector3(x, end(z), z));
                }
                Board(to, first++, right ? Vector3.left : Vector3.right, outline.ToArray());
            }
        }

        // A box straight down from a hole, seen from inside it: its four sides and its floor, all of boards laid level.
        private static void Box(List<Corner> to, Rect hole, float high, float floor, int first)
        {
            Vector3 deep = Vector3.down * (high - floor + EdgeCut);   // the sides end under the floor
            foreach (bool front in new[] { true, false })
            {
                Planked(to, first, front ? Vector3.back : Vector3.forward, new Vector3(hole.xMin, high, front ? hole.yMax : hole.yMin), Vector3.right * hole.width, deep);
                first += Boards;
            }
            foreach (bool right in new[] { true, false })
            {
                Planked(to, first, right ? Vector3.left : Vector3.right, new Vector3(right ? hole.xMax : hole.xMin, high, hole.yMin), Vector3.forward * hole.height, deep);
                first += Boards;
            }
            Planked(to, first, Vector3.up, new Vector3(hole.xMin, floor, hole.yMin), Vector3.right * hole.width, Vector3.forward * hole.height);
        }

        // Boards side by side: from "corner" each goes the way and the length of "along", and all of them together that of "across".
        // Where two meet their edges are cut off, and that groove runs on behind the next side, so that its end is shut.
        private static void Planked(List<Corner> to, int first, Vector3 facing, Vector3 corner, Vector3 along, Vector3 across)
        {
            Vector3 on = along.normalized * EdgeCut, aside = across.normalized * EdgeCut, one = across / Boards;
            corner -= on;
            along += on * 2f;
            for (int i = 0; i < Boards; i++)
            {
                Vector3 near = corner + one * i, far = near + one;
                if (i > 0)
                {
                    Vector3 deep = near - facing * EdgeCut;
                    near += aside;
                    Board(to, first + i, (facing - across.normalized).normalized, deep, deep + along, near + along, near);
                }
                if (i < Boards - 1)
                {
                    Vector3 deep = far - facing * EdgeCut;
                    far -= aside;
                    Board(to, first + i, (facing + across.normalized).normalized, far, far + along, deep + along, deep);
                }
                Board(to, first + i, facing, near, near + along, far + along, far);
            }
        }

        // A flat board that faces "facing", its grain along the first edge of its outline. "which" picks the part of the plank it is painted with.
        private static void Board(List<Corner> to, int which, Vector3 facing, params Vector3[] outline)
        {
            Vector3 along = (outline[1] - outline[0]).normalized, across = Vector3.Cross(facing, along);
            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
            Vector2 On(Vector3 p) => new Vector2(Vector3.Dot(p - outline[0], across), Vector3.Dot(p - outline[0], along));
            foreach (Vector3 p in outline)
            {
                low = Vector2.Min(low, On(p));
                high = Vector2.Max(high, On(p));
            }
            // Painted as large as the rest of the chest, or as much smaller as makes it fit.
            Vector2 size = high - low, scale = new Vector2(Mathf.Min(PerMetre, Plank.width / size.x), Mathf.Min(PerMetre, Plank.height / size.y));
            Vector2 start = Vector2.Scale(Plank.size - Vector2.Scale(size, scale), new Vector2(Mathf.Repeat(which * 0.618f, 1f), Mathf.Repeat(which * 0.382f, 1f)));
            bool turned = which % 2 == 1;   // every other one end for end
            Corner Painted(Vector3 p)
            {
                Vector2 at = start + Vector2.Scale(On(p) - low, scale);
                return new Corner { At = p, Normal = facing, Tangent = CutMesh.WithHand(turned ? -across : across, -1f), Uv = Plank.position + (turned ? Plank.size - at : at) };
            }
            for (int i = 1; i + 1 < outline.Length; i++)
            {
                bool round = Vector3.Dot(Vector3.Cross(outline[i] - outline[0], outline[i + 1] - outline[0]), facing) > 0f;
                to.Add(Painted(outline[0]));
                to.Add(Painted(outline[round ? i : i + 1]));
                to.Add(Painted(outline[round ? i + 1 : i]));
            }
        }

        private static Vector3[] Round(Rect r, float height) => new[]
        {
            new Vector3(r.xMin, height, r.yMax), new Vector3(r.xMax, height, r.yMax), new Vector3(r.xMax, height, r.yMin), new Vector3(r.xMin, height, r.yMin),
        };

        private static Rect Grown(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);
    }
}
