using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.OldBones;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Bones as they were stacked under the city when its graveyards were full: a wall of them with their ends to the front and
    /// rows of skulls between, as wide as a bay between two of the undercity's piers; and a few that lie about on the floor. They
    /// are laid here one by one (see <see cref="OldBones"/>), on a course of dressed stones. A wall's back is at z = 0, its front
    /// looks along +Z, and it stands on y = 0.
    /// </summary>
    public static class BoneWall
    {
        /// <summary>The pieces' ids in the decor catalogue.</summary>
        public const string Wall = Gravelight.Game.UndercityDecor.Pieces.Bones, Loose = Gravelight.Game.UndercityDecor.Pieces.Loose;
        /// <summary>Both of them.</summary>
        public static readonly string[] Ids = { Wall, Loose };

        /// <summary>How wide and how deep the wall is, metres: a bay is 3.2 m wide between the feet of its piers, which stand 0.4 m into the room.</summary>
        public const float Wide = 3.16f, Deep = 0.42f;
        /// <summary>How high the course of stones is that the wall stands on, metres.</summary>
        public const float Foot = 0.3f;

        // Raised whenever a shape below changes, so that it is made again.
        private const string ShapeStamp = "bone-wall-v6";
        // How far apart the bones of a row lie and the rows themselves, how high a row of skulls is and how far apart those are, metres.
        private const float Pitch = 0.084f, RowHigh = 0.0565f, SkullHigh = 0.158f, SkullPitch = 0.148f;
        // How much of a skull goes down between the bones under it, and how far those over it come down behind its crown.
        private const float Bedded = 0.014f, Crowned = 0.026f;
        // What is drawn with what: long bones, skulls of two shades, and the dark between them.
        private const int Long = 0, PaleSkull = 1, BrownSkull = 2, Dark = 3;

        /// <summary>Where a piece is saved.</summary>
        public static string PathOf(string id) => $"{MadeModel.Folder}/{id}.prefab";

        /// <summary>The piece called <paramref name="id"/>, made when missing or out of date. Null outside HDRP, or when the skulls are not in the project.</summary>
        public static GameObject Build(string id, bool force = false)
        {
            GameObject table = Table();
            if (table == null) return null;
            Material[] looks = { Ends(), Skulls(table, "Bone_Old", Color.white), Skulls(table, "Bone_Brown", new Color(0.66f, 0.56f, 0.45f)), Hollow() };
            Material stone = id == Wall ? WaterWorks.WetStone() : null;
            if (System.Array.Exists(looks, m => m == null) || id == Wall && stone == null) return null;
            if (!force && MadeModel.IsMade(PathOf(id), ShapeStamp, out GameObject made)) return made;
            Heap heap = id == Wall ? Stacked(table) : Strewn(table);
            Mesh bones = heap.ToMesh(id, Long, PaleSkull, BrownSkull), dark = heap.ToMesh(id + "_dark", Dark);
            // Seen from across a room a bone is a few pixels wide: Unity draws a lighter copy of them there.
            MeshLodUtility.GenerateMeshLods(bones, 4);
            // The stack throws its shadow as one: that of each bone would be lost in it.
            var parts = new List<MadeModel.Part>
            {
                new MadeModel.Part("Bones", MadeModel.Save(bones, $"{MadeModel.Folder}/{id}_mesh.asset"), new[] { looks[Long], looks[PaleSkull], looks[BrownSkull] }, Vector3.zero, Quaternion.identity, Vector3.one, casts: id != Wall),
                new MadeModel.Part("Dark", MadeModel.Save(dark, $"{MadeModel.Folder}/{id}_dark.asset"), new[] { looks[Dark] }, Vector3.zero, Quaternion.identity, Vector3.one),
            };
            if (id == Wall)
            {
                var pen = new MeshPen();
                WaterWorks.Course(pen, 200, Foot, Deep + 0.006f, -Wide * 0.5f, -0.79f, 0.06f, 0.77f, Wide * 0.5f);
                parts.Add(new MadeModel.Part("Foot", MadeModel.Save(pen.ToMesh(id + "_foot"), $"{MadeModel.Folder}/{id}_foot.asset"), new[] { stone }, Vector3.zero, Quaternion.identity, Vector3.one));
            }
            return MadeModel.SavePrefab(PathOf(id), ShapeStamp, parts.ToArray());
        }

        // A number for something of a bone, 0..1.
        private static float Chance(int bone, int what) => RingNoise.At(bone * 3f + 0.5f, what * 7f + 0.5f, 24.5f, 997, 997);

        private static Heap Stacked(GameObject table)
        {
            var ends = new Bone[4 * Shapes];
            for (int i = 0; i < ends.Length; i++) ends[i] = End(i % Shapes, i / Shapes % 2 == 0 ? Pale : Brown, i >= 2 * Shapes && i % Shapes <= Plateau);
            // The uppermost row is seen from above, all the way to the wall.
            Bone[] whole = { Whole(Knuckles, Ball, 0.385f), Whole(Plateau, Arm, 0.37f), Whole(Ball, Knuckles, 0.38f), Whole(Arm, Plateau, 0.365f) };
            Bone[] skulls = { Skull(table, "Skull2_low"), Skull(table, "Skull3_low"), Skull(table, "Skull4_low"), Skull(table, "Skull_low") };
            var heap = new Heap(4);
            const float half = Wide * 0.5f;
            float high = Foot;
            int laid = 0, row = 0;

            void Bones(int rows, bool top = false)
            {
                for (int r = 0; r < rows; r++, row++, high += RowHigh)
                {
                    int count = Mathf.FloorToInt((Wide - 0.09f) / Pitch) + (row % 2 == 0 ? 1 : 0);
                    for (int k = 0; k < count; k++, laid++)
                    {
                        // Half of them are thigh bones with their knuckles to the front.
                        float kind = Chance(laid, 1), size = Mathf.Lerp(1.08f, 1.22f, Chance(laid, 2));
                        int shape = kind < 0.42f ? Knuckles : kind < 0.62f ? Plateau : kind < 0.83f ? Ball : Arm;
                        bool last = top && r == rows - 1;
                        Bone bone = last ? whole[shape] : ends[shape + (Chance(laid, 3) < 0.4f ? Shapes : 0) + (Chance(laid, 11) < 0.5f ? 2 * Shapes : 0)];
                        // Either way up. None lies quite straight.
                        float roll = (Chance(laid, 4) < 0.5f ? 0f : 180f) + (shape == Arm ? 120f : 34f) * (Chance(laid, 5) - 0.5f);
                        Quaternion lie = Quaternion.Euler(7f * (Chance(laid, 6) - 0.5f), 9f * (Chance(laid, 7) - 0.5f), 0f) * Quaternion.Euler(0f, 0f, roll);
                        if (last) lie = Quaternion.Euler(0f, 3f * (Chance(laid, 7) - 0.5f), 0f) * Quaternion.Euler(0f, 0f, roll);
                        float edge = bone.Half.x * size + 0.003f, x = (k - (count - 1) * 0.5f) * Pitch + 0.01f * (Chance(laid, 8) - 0.5f);
                        x = Mathf.Clamp(x, edge - half, half - edge);
                        heap.Lay(bone, new Vector3(x, high + RowHigh * 0.5f + 0.006f * (Chance(laid, 9) - 0.5f), Deep - 0.004f - (last ? 0.012f : 0.024f) * Chance(laid, 10)), lie, last ? 1f : size, Long);
                    }
                }
            }
            void Row(bool top = false)
            {
                int count = Mathf.FloorToInt((Wide - 0.02f) / SkullPitch);
                for (int k = 0; k < count; k++, laid++)
                {
                    float x = (k - (count - 1) * 0.5f) * SkullPitch + 0.008f * (Chance(laid, 1) - 0.5f), size = SkullHigh * Mathf.Lerp(0.93f, 1f, Chance(laid, 2));
                    Quaternion look = Quaternion.Euler(8f * (Chance(laid, 3) - 0.6f), 26f * (Chance(laid, 4) - 0.5f), 9f * (Chance(laid, 5) - 0.5f));
                    Bone skull = skulls[(int)(Chance(laid, 6) * 3.999f)];
                    var at = new Vector3(x, high - Bedded, Deep - 0.008f - 0.018f * Chance(laid, 7) - skull.Half.z * size);
                    // Of those within the wall only the face is seen.
                    float seen = top ? 0f : Deep - 0.12f;
                    heap.Lay(skull, at, look, size, Chance(laid, 8) < 0.42f ? BrownSkull : PaleSkull, p => p.z > seen);
                    if (top) heap.Fill(at, look, size);
                }
                // Where two faces narrow to their teeth there is room for the end of a bone between them.
                for (int k = 0; k <= count && !top; k++, laid++)
                {
                    float size = Mathf.Lerp(0.86f, 1f, Chance(laid, 2));
                    Bone bone = ends[(Chance(laid, 1) < 0.6f ? Knuckles : Plateau) + (Chance(laid, 3) < 0.4f ? Shapes : 0) + (Chance(laid, 11) < 0.5f ? 2 * Shapes : 0)];
                    float edge = bone.Half.x * size + 0.003f, x = Mathf.Clamp((k - count * 0.5f) * SkullPitch, edge - half, half - edge);
                    heap.Lay(bone, new Vector3(x, high + bone.Half.y * size - 0.006f, Deep - 0.034f - 0.014f * Chance(laid, 10)), Quaternion.Euler(0f, 0f, (Chance(laid, 4) < 0.5f ? 0f : 180f) + 20f * (Chance(laid, 5) - 0.5f)), size, Long);
                }
                high += SkullHigh - Bedded - Crowned;
            }

            Bones(7);
            Row();
            Bones(5);
            Row();
            Bones(5, true);
            float shelf = high;
            Row(true);

            // The dark that shows between them, and the wall's own top and sides.
            float back = Deep - 0.085f, side = half - 0.004f, roof = shelf - RowHigh * 0.62f, low = Foot - 0.012f;
            heap.Face(Dark, new Vector3(-side, low, back), new Vector3(side, low, back), new Vector3(side, roof, back), new Vector3(-side, roof, back), Vector3.forward);
            heap.Face(Dark, new Vector3(-side, roof, 0.004f), new Vector3(-side, roof, back), new Vector3(side, roof, back), new Vector3(side, roof, 0.004f), Vector3.up);
            foreach (float s in new[] { -1f, 1f })
                heap.Face(Dark, new Vector3(s * side, low, 0.004f), new Vector3(s * side, low, back), new Vector3(s * side, roof, back), new Vector3(s * side, roof, 0.004f), Vector3.right * s);
            return heap;
        }

        private static Heap Strewn(GameObject table)
        {
            var heap = new Heap(4);
            // Each lies on the floor: it is let down until its lowest point touches it.
            Vector3 Down(Bone bone, float x, float z, Quaternion lie, float size, int stuff)
            {
                float low = float.MaxValue;
                foreach (Vector3 p in bone.At) low = Mathf.Min(low, (lie * p).y * size);
                var at = new Vector3(x, -low, z);
                heap.Lay(bone, at, lie, size, stuff);
                return at;
            }
            Quaternion fallen = Quaternion.Euler(-14f, 24f, 38f);
            heap.Fill(Down(Skull(table, "Skull3_low"), -0.16f, 0.1f, fallen, SkullHigh, PaleSkull), fallen, SkullHigh);
            Down(Skull(table, "Jaw_low"), 0.07f, 0.21f, Quaternion.Euler(0f, 118f, 0f), 0.07f, BrownSkull);
            Bone thigh = Whole(Knuckles, Ball, 0.44f), shin = Whole(Plateau, Arm, 0.36f), arm = Whole(Arm, Knuckles, 0.38f);
            Down(thigh, 0.36f, 0.16f, Quaternion.Euler(0f, 62f, 0f), 1f, Long);
            Down(shin, 0.12f, -0.16f, Quaternion.Euler(0f, 101f, 90f), 1f, Long);
            Down(arm, 0.47f, -0.16f, Quaternion.Euler(0f, 24f, 160f), 0.8f, Long);
            Down(shin, -0.38f, 0.06f, Quaternion.Euler(0f, -38f, 20f), 0.62f, Long);
            Down(arm, -0.02f, -0.34f, Quaternion.Euler(0f, 74f, 200f), 0.6f, Long);
            Down(thigh, -0.32f, -0.3f, Quaternion.Euler(0f, 139f, 180f), 0.86f, Long);
            return heap;
        }

        // Bones laid one after another, all in one mesh, each stuff its own part of it.
        private sealed class Heap
        {
            private readonly List<Vector3> _at = new List<Vector3>(), _normals = new List<Vector3>();
            private readonly List<Vector2> _picture = new List<Vector2>();
            private readonly List<int>[] _corners;

            public Heap(int stuffs) => _corners = System.Array.ConvertAll(new int[stuffs], _ => new List<int>());

            // The faces of "bone" where it comes to lie; only those whose middles are "seen", when that is asked.
            public void Lay(Bone bone, Vector3 at, Quaternion turn, float size, int stuff, System.Predicate<Vector3> seen = null)
            {
                var place = new Dictionary<int, int>();
                Vector3 Lies(int i) => at + turn * bone.At[i] * size;
                for (int t = 0; t < bone.Corners.Length; t += 3)
                {
                    if (seen != null && !seen((Lies(bone.Corners[t]) + Lies(bone.Corners[t + 1]) + Lies(bone.Corners[t + 2])) / 3f)) continue;
                    for (int c = 0; c < 3; c++)
                    {
                        int i = bone.Corners[t + c];
                        if (!place.TryGetValue(i, out int p))
                        {
                            place[i] = p = _at.Count;
                            _at.Add(Lies(i));
                            _normals.Add(turn * bone.Normals[i]);
                            _picture.Add(bone.Picture[i]);
                        }
                        _corners[stuff].Add(p);
                    }
                }
            }

            // The dark inside a skull, so that nobody looks out at the back of its head: where its brain was, and behind its face.
            public void Fill(Vector3 at, Quaternion turn, float size)
            {
                Egg(at, turn, size, new Vector3(0f, 0.6f, -0.1f), new Vector3(0.36f, 0.33f, 0.46f));
                Egg(at, turn, size, new Vector3(0f, 0.34f, 0.12f), new Vector3(0.26f, 0.22f, 0.3f));
            }

            private void Egg(Vector3 at, Quaternion turn, float size, Vector3 middle, Vector3 half)
            {
                const int rings = 5, around = 8;
                int first = _at.Count;
                for (int r = 0; r <= rings; r++)
                    for (int i = 0; i <= around; i++)
                    {
                        float up = Mathf.PI * r / rings, a = 2f * Mathf.PI * i / around;
                        var way = new Vector3(Mathf.Sin(up) * Mathf.Cos(a), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(a));
                        _at.Add(at + turn * (middle + Vector3.Scale(way, half)) * size);
                        _normals.Add(turn * way);
                        _picture.Add(new Vector2((float)i / around, (float)r / rings));
                        if (r == 0 || i == 0) continue;
                        int d = _at.Count - 1, c = d - 1, b = d - around - 1, e = b - 1;
                        if (r > 1) _corners[Dark].AddRange(new[] { e, b, c });
                        if (r < rings) _corners[Dark].AddRange(new[] { b, d, c });
                    }
                // Turned the way they look.
                for (int t = _corners[Dark].Count - 3; t >= 0 && _corners[Dark][t] >= first; t -= 3)
                {
                    int a = _corners[Dark][t], b = _corners[Dark][t + 1], c = _corners[Dark][t + 2];
                    if (Vector3.Dot(Vector3.Cross(_at[b] - _at[a], _at[c] - _at[a]), _normals[a] + _normals[b] + _normals[c]) < 0f) (_corners[Dark][t + 1], _corners[Dark][t + 2]) = (c, b);
                }
            }

            public void Face(int stuff, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
            {
                int first = _at.Count;
                foreach (Vector3 p in new[] { a, b, c, d })
                {
                    _at.Add(p);
                    _normals.Add(facing);
                    _picture.Add(new Vector2(p.x + p.z, p.y));
                }
                bool turned = Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f;
                _corners[stuff].AddRange(turned ? new[] { first, first + 2, first + 1, first, first + 3, first + 2 } : new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            // What was laid of these stuffs, one part of the mesh for each.
            public Mesh ToMesh(string name, params int[] stuffs)
            {
                List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
                var picture = new List<Vector2>();
                var place = new Dictionary<int, int>();
                List<int>[] parts = System.Array.ConvertAll(stuffs, stuff => _corners[stuff].ConvertAll(i =>
                {
                    if (place.TryGetValue(i, out int p)) return p;
                    place[i] = at.Count;
                    at.Add(_at[i]);
                    normals.Add(_normals[i]);
                    picture.Add(_picture[i]);
                    return at.Count - 1;
                }));
                var mesh = new Mesh { name = name, indexFormat = at.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, subMeshCount = parts.Length };
                mesh.SetVertices(at);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, picture);
                for (int i = 0; i < parts.Length; i++) mesh.SetTriangles(parts[i], i);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}
