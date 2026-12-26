using System.Collections.Generic;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The chapel's altar, made entirely here: a block of worn stone with a row of small arches cut along its front and
    /// ends, a thick slab on top, and a strip of old linen over it that hangs down in front. (The downloaded one was a
    /// round floor with benches and a cross, which at a table's size was a toy.)
    /// Its front is +Z and it stands on y = 0; its linen covers the middle of the slab, where candles are set down.
    /// </summary>
    public static class StoneAltar
    {
        /// <summary>The altar's id in the decor catalogue.</summary>
        public const string Id = "chapel_altar";
        /// <summary>How high its slab is and how long, metres.</summary>
        public const float Height = 1f, Length = 1.9f;

        /// <summary>Where the made altar is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/stone_altar.prefab";

        private const string MeshPath = MadeModel.Folder + "/stone_altar_mesh.asset";
        private const string Pictures = MadeModel.Folder + "/stone_altar_";
        private const string Materials = "Assets/Gravelight/Materials/Decor/";
        // Raised whenever the shape, or a picture's recipe, below changes, so that it is made again.
        private const string ShapeStamp = "stone-altar-v2", PictureStamp = "stone-altar-v3";

        // The block: half its length and half its depth, metres. What stands out from it is measured from there.
        private const float HalfLength = 0.81f, HalfDepth = 0.3f;
        // The plinth's top, the foot of the mouldings under the slab, and how far the slab and the plinth stand out.
        private const float PlinthTop = 0.145f, NeckFoot = 0.79f, SlabOut = 0.14f, PlinthOut = 0.08f;
        // How deep the arches are cut, and how high their crowns are.
        private const float Cut = 0.05f, Crown = 0.745f, RailTop = 0.18f;
        // The side of a cell of the mesh: how finely the stone can be uneven.
        private const float Cell = 0.045f;
        // The roundness of the slab's edges and of the block's corners.
        private const float Edge = 0.012f;
        // The linen: half its width, how far it hangs, how far it lies off the stone.
        private const float ClothHalf = 0.31f, ClothHang = 0.4f, ClothLift = 0.004f;

        /// <summary>The altar, made when missing or out of date.</summary>
        public static GameObject Build(bool force = false)
        {
            Material stone = Stone(), linen = Linen();
            if (stone == null || linen == null) return null;
            if (MadeModel.IsMade(PrefabPath, ShapeStamp, out GameObject made) && !force) return made;
            return MadeModel.SavePrefab(PrefabPath, "Altar", MadeModel.Save(Shape(), MeshPath), new[] { stone, linen }, Quaternion.identity, Vector3.one, ShapeStamp);
        }

        // ---- The shape ----

        /// <summary>The altar's mesh: the stone, then the linen.</summary>
        public static Mesh Shape()
        {
            var stone = new Sheets();
            float up = Mathf.PI * 0.5f;

            // The plinth, all round.
            Around(stone, Line(new Vector2(PlinthOut, 0f), new Vector2(PlinthOut, 0.1f - Edge)));
            Around(stone, Round(new Vector2(PlinthOut - Edge, 0.1f - Edge), Edge, 0f, up));
            Around(stone, Line(new Vector2(PlinthOut - Edge, 0.1f), new Vector2(0.045f, 0.1f)));
            Around(stone, Hollow(new Vector2(0.045f, PlinthTop), 0.045f, -up, -2f * up));

            // The block: plain behind, arches along the front and round the ends.
            float height = NeckFoot - PlinthTop;
            stone.Add(Across(HalfLength * 2f), Across(height), (u, v) =>
                (new Vector3((0.5f - u) * 2f * HalfLength, PlinthTop + v * height, -HalfDepth), Vector3.back), new Vector2(HalfLength * 2f, height));
            Arches(stone, Vector3.forward, HalfDepth, HalfLength, 4);
            Arches(stone, Vector3.right, HalfLength, HalfDepth, 2);
            Arches(stone, Vector3.left, HalfLength, HalfDepth, 2);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    Shaft(stone, new Vector3(x * (HalfLength - 0.012f), 0f, z * (HalfDepth - 0.012f)), 0.03f, PlinthTop, NeckFoot, 0f, 2f * Mathf.PI);

            // Under the slab a roll and a hollow, then the slab.
            float roll = 0.013f, slabFoot = 0.87f, hollow = slabFoot - NeckFoot - 2f * roll;
            Around(stone, Round(new Vector2(0f, NeckFoot + roll), roll, -up, up));
            Around(stone, Hollow(new Vector2(hollow, NeckFoot + 2f * roll), hollow, 2f * up, up));
            Around(stone, Line(new Vector2(hollow, slabFoot), new Vector2(SlabOut - Edge, slabFoot)));
            Around(stone, Round(new Vector2(SlabOut - Edge, slabFoot + Edge), Edge, -up, 0f));
            Around(stone, Line(new Vector2(SlabOut, slabFoot + Edge), new Vector2(SlabOut, Height - Edge)));
            Around(stone, Round(new Vector2(SlabOut - Edge, Height - Edge), Edge, 0f, up));
            float hx = HalfLength + SlabOut - Edge, hz = HalfDepth + SlabOut - Edge;
            stone.Add(Across(hx * 2f), Across(hz * 2f), (u, v) => (new Vector3((u * 2f - 1f) * hx, Height, (v * 2f - 1f) * hz), Vector3.up), new Vector2(hx * 2f, hz * 2f));

            var linen = new Sheets { Whole = true };
            Drape(linen);

            var mesh = new Mesh { name = "StoneAltar" };
            var points = new List<Vector3>(stone.Points);
            var normals = new List<Vector3>(stone.Normals);
            var uv = new List<Vector2>(stone.Uv);
            points.AddRange(linen.Points);
            normals.AddRange(linen.Normals);
            uv.AddRange(linen.Uv);
            mesh.indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(stone.Corners, 0);
            mesh.SetTriangles(linen.Corners.ConvertAll(i => i + stone.Points.Count), 1);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static int Across(float length) => Mathf.Max(1, Mathf.CeilToInt(length / Cell));

        // Sheets of cells, each a surface followed across (u) and up (v), 0 to 1.
        private sealed class Sheets
        {
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> Corners = new List<int>();
            // The picture is stretched once over each sheet; otherwise a metre of it covers a metre.
            public bool Whole;

            /// <param name="size">The sheet's size in metres, across and up: how much of the picture it takes.</param>
            public void Add(int across, int up, System.Func<float, float, (Vector3 at, Vector3 normal)> surface, Vector2 size)
            {
                int first = Points.Count;
                // Each sheet starts elsewhere in the picture, so that no two show the same patch side by side.
                var start = Whole ? Vector2.zero : new Vector2(Mathf.Repeat(first * 0.0137f, 1f), Mathf.Repeat(first * 0.0291f, 1f));
                for (int j = 0; j <= up; j++)
                    for (int i = 0; i <= across; i++)
                    {
                        float u = (float)i / across, v = (float)j / up;
                        (Vector3 at, Vector3 normal) = surface(u, v);
                        (at, normal) = Worn(at, normal.normalized);
                        Points.Add(at);
                        Normals.Add(normal);
                        Uv.Add(Whole ? new Vector2(u, v) : start + Vector2.Scale(new Vector2(u, v), size));
                    }
                for (int j = 0; j < up; j++)
                    for (int i = 0; i < across; i++)
                    {
                        int a = first + j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                        Face(a, c, b);
                        Face(b, c, d);
                    }
            }

            // A triangle, turned to face the way its points do.
            private void Face(int a, int b, int c)
            {
                Vector3 n = Vector3.Cross(Points[b] - Points[a], Points[c] - Points[a]);
                if (n.sqrMagnitude < 1e-14f) return;
                bool turned = Vector3.Dot(n, Normals[a] + Normals[b] + Normals[c]) < 0f;
                Corners.Add(a);
                Corners.Add(turned ? c : b);
                Corners.Add(turned ? b : c);
            }
        }

        // Hand-cut and leant on for two hundred years: nothing is quite flat, and the slab's front edge has dips. The same
        // push for every point at one place, whichever sheet it is of, so that no seam opens.
        private static readonly (Vector3 at, float reach, float deep)[] Dips =
        {
            (new Vector3(-0.44f, Height, 0.44f), 0.1f, 0.006f), (new Vector3(0.57f, Height, 0.44f), 0.09f, 0.011f),
            (new Vector3(-0.95f, Height, 0.3f), 0.1f, 0.014f), (new Vector3(0.93f, Height, 0.44f), 0.11f, 0.014f),
            (new Vector3(0.89f, 0.1f, 0.38f), 0.11f, 0.016f), (new Vector3(-0.6f, 0.1f, 0.38f), 0.1f, 0.009f),
        };

        private static Vector3 Push(Vector3 p)
        {
            const float deep = 0.0013f, fine = 11f;
            var push = new Vector3(RingNoise.At(p.x * fine + 40f, p.y * fine + 40f, p.z * fine + 40f, 997, 997),
                RingNoise.At(p.x * fine + 90f, p.y * fine + 40f, p.z * fine + 80f, 997, 997), RingNoise.At(p.x * fine + 140f, p.y * fine + 80f, p.z * fine + 40f, 997, 997));
            push = (push - Vector3.one * 0.5f) * 2f * deep;
            foreach ((Vector3 at, float reach, float d) in Dips)
            {
                float near = 1f - (p - at).sqrMagnitude / (reach * reach);
                if (near <= 0f) continue;
                push += new Vector3(Mathf.Abs(at.x) > 0.8f ? -Mathf.Sign(at.x) : 0f, -1f, at.z > 0.35f ? -1f : 0f).normalized * (d * near * near);
            }
            if (p.y < 0.001f) push.y = 0f;   // it stands on the floor
            return push;
        }

        // Where a point goes when the stone is uneven, and which way the stone then faces there.
        private static (Vector3 at, Vector3 normal) Worn(Vector3 p, Vector3 n)
        {
            const float step = 0.004f;
            Vector3 a = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized, b = Vector3.Cross(n, a);
            Vector3 at = p + Push(p);
            Vector3 da = p + a * step + Push(p + a * step) - at, db = p + b * step + Push(p + b * step) - at;
            Vector3 worn = Vector3.Cross(da, db).normalized;
            return (at, Vector3.Dot(worn, n) < 0f ? -worn : worn);
        }

        // ---- Mouldings: lines followed round the block. A point of one is (how far out from the block, how high). ----

        private readonly struct Moulding
        {
            public readonly System.Func<float, (Vector2 at, Vector2 normal)> Along;
            public readonly float Length;
            public readonly int Cells;
            public Moulding(System.Func<float, (Vector2, Vector2)> along, float length, int cells)
            {
                Along = along;
                Length = length;
                Cells = cells;
            }
        }

        private static Moulding Line(Vector2 from, Vector2 to)
        {
            Vector2 run = (to - from).normalized;
            return new Moulding(t => (Vector2.Lerp(from, to, t), new Vector2(run.y, -run.x)), (to - from).magnitude, Across((to - from).magnitude));
        }

        // A round edge or roll: from one angle to another (radians, 0 = outward, a quarter turn = up), standing out from its middle.
        private static Moulding Round(Vector2 middle, float radius, float from, float to) => new Moulding(t =>
        {
            float a = Mathf.Lerp(from, to, t);
            var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            return (middle + n * radius, n);
        }, radius * Mathf.Abs(to - from), Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) / 0.6f)));

        // The same, hollowed: it faces its middle.
        private static Moulding Hollow(Vector2 middle, float radius, float from, float to) => new Moulding(t =>
        {
            float a = Mathf.Lerp(from, to, t);
            var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            return (middle + n * radius, -n);
        }, radius * Mathf.Abs(to - from), 5);

        // Follows a moulding round the four sides, with slightly rounded corners.
        private static void Around(Sheets sheets, Moulding m)
        {
            // The way round, from the middle of the back: for each stop its side or corner, and how far along.
            var way = new List<(Vector2 middle, Vector2 facing)>();   // middle: the corner's middle for an offset of 0; facing: outward
            const int turn = 3;
            var signs = new[] { new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f) };
            for (int c = 0; c < 4; c++)
            {
                Vector2 s = signs[c];
                var middle = new Vector2(s.x * HalfLength, s.y * HalfDepth);
                float start = c * 90f - 90f;   // the first corner turns from the back (-z) to the right (+x)
                for (int i = 0; i <= turn; i++)
                {
                    float a = (start + 90f * i / turn) * Mathf.Deg2Rad;
                    way.Add((middle, new Vector2(Mathf.Cos(a), Mathf.Sin(a))));
                }
            }
            for (int k = 0; k < way.Count; k++)
            {
                (Vector2 middle, Vector2 facing) a = way[k], b = way[(k + 1) % way.Count];
                bool corner = a.middle == b.middle;
                Vector2 sideA = Corner(a.middle), sideB = Corner(b.middle);
                float length = corner ? Edge * 1.6f : (a.middle - b.middle).magnitude + 2f * SlabOut * 0.5f;
                sheets.Add(corner ? 1 : Across(length), m.Cells, (u, v) =>
                {
                    (Vector2 at, Vector2 normal) = m.Along(v);
                    Vector2 facing = corner ? Vector2.Lerp(a.facing, b.facing, u).normalized : a.facing;
                    // The corner's middle moves out with the moulding, so its roundness is the same all the way up.
                    Vector2 pa = a.middle + sideA * (at.x - Edge) + a.facing * Edge, pb = b.middle + sideB * (at.x - Edge) + b.facing * Edge;
                    Vector2 plan = Vector2.Lerp(pa, pb, u);
                    return (new Vector3(plan.x, at.y, plan.y), new Vector3(facing.x * normal.x, normal.y, facing.y * normal.x));
                }, new Vector2(length, m.Length));
            }
        }

        private static Vector2 Corner(Vector2 middle) => new Vector2(Mathf.Sign(middle.x), Mathf.Sign(middle.y));

        // ---- Arches ----

        // A side of the block with a row of arches cut into it. "out": which way it faces; "off": how far it is from the
        // middle; "half": half its length.
        private static void Arches(Sheets sheets, Vector3 outward, float off, float half, int count)
        {
            Vector3 right = Vector3.Cross(Vector3.up, outward);   // to the right of someone who looks out from the block
            Vector3 At(float x, float y, float deep) => right * x + Vector3.up * y + outward * (off - deep);
            float bay = 2f * half / count, radius = bay * 0.5f - 0.045f, spring = Crown - radius;

            // The rail under them.
            Flat(sheets, At, -half, half, PlinthTop, RailTop, 0f, outward);
            sheets.Add(Across(2f * half), 1, (u, v) => (At(Mathf.Lerp(-half, half, u), RailTop, v * Cut), Vector3.up), new Vector2(2f * half, Cut));
            for (int i = 0; i < count; i++)
            {
                float middle = -half + (i + 0.5f) * bay, left = middle - bay * 0.5f, end = left + bay;
                // The wall behind, and the piers on either side with their inner faces.
                Flat(sheets, At, middle - radius, middle + radius, RailTop, Crown, Cut, outward);
                Flat(sheets, At, left, middle - radius, RailTop, spring, 0f, outward);
                Flat(sheets, At, middle + radius, end, RailTop, spring, 0f, outward);
                foreach (float side in new[] { -1f, 1f })
                    sheets.Add(1, Across(spring - RailTop), (u, v) => (At(middle + side * radius, Mathf.Lerp(RailTop, spring, v), u * Cut), right * -side), new Vector2(Cut, spring - RailTop));

                // From the arch out to the edges of its bay.
                var turns = new List<float>();
                float corner = Mathf.Atan2(NeckFoot - spring, bay * 0.5f);
                foreach (float from in new[] { 0f, corner, Mathf.PI * 0.5f, Mathf.PI - corner })
                {
                    float to = from == 0f ? corner : from == corner ? Mathf.PI * 0.5f : from == Mathf.PI * 0.5f ? Mathf.PI - corner : Mathf.PI;
                    int parts = Mathf.Max(2, Mathf.CeilToInt((to - from) / 0.2f));
                    for (int p = 0; p < parts; p++) turns.Add(Mathf.Lerp(from, to, (float)p / parts));
                }
                turns.Add(Mathf.PI);
                float Turn(float u) => turns[Mathf.RoundToInt(u * (turns.Count - 1))];
                Vector2 Rim(float a) => new Vector2(-Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Vector2 Border(float a)
                {
                    var way = new Vector2(-Mathf.Cos(a), Mathf.Sin(a));
                    float toSide = Mathf.Abs(way.x) > 1e-5f ? bay * 0.5f / Mathf.Abs(way.x) : float.MaxValue, toTop = way.y > 1e-5f ? (NeckFoot - spring) / way.y : float.MaxValue;
                    return way * Mathf.Min(toSide, toTop);
                }
                sheets.Add(turns.Count - 1, 2, (u, v) =>
                {
                    Vector2 p = Vector2.Lerp(Rim(Turn(u)), Border(Turn(u)), v);
                    return (At(middle + p.x, spring + p.y, 0f), outward);
                }, new Vector2(Mathf.PI * radius, 0.08f));
                // Under the arch, and a roll round its edge.
                sheets.Add(turns.Count - 1, 1, (u, v) =>
                {
                    Vector2 p = Rim(Turn(u));
                    return (At(middle + p.x, spring + p.y, v * Cut), -(right * p.x + Vector3.up * p.y));
                }, new Vector2(Mathf.PI * radius, Cut));
                const float roll = 0.011f;
                sheets.Add(turns.Count - 1, 5, (u, v) =>
                {
                    float a = Turn(u), b = v * Mathf.PI;
                    Vector3 away = right * -Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                    Vector3 n = away * Mathf.Cos(b) + outward * Mathf.Sin(b);
                    return (At(middle, spring, 0f) + away * (radius + roll) + n * roll, n);
                }, new Vector2(Mathf.PI * radius, Mathf.PI * roll));
            }
            // A shaft before each pier between two arches.
            for (int i = 1; i < count; i++)
                Shaft(sheets, At(-half + i * bay, 0f, 0f), 0.024f, RailTop, spring + 0.01f, Mathf.Atan2(outward.z, outward.x) - Mathf.PI * 0.5f, Mathf.PI);
        }

        private static void Flat(Sheets sheets, System.Func<float, float, float, Vector3> at, float left, float right, float low, float high, float deep, Vector3 facing) =>
            sheets.Add(Across(right - left), Across(high - low), (u, v) => (at(Mathf.Lerp(left, right, u), Mathf.Lerp(low, high, v), deep), facing), new Vector2(right - left, high - low));

        // A small round shaft with a foot and a head, turned over part of a circle from "from" on.
        private static void Shaft(Sheets sheets, Vector3 at, float radius, float low, float high, float from, float turn)
        {
            float w = radius * 1.75f, m = radius * 1.35f;
            var profile = new[]
            {
                new Vector2(w, low), new Vector2(w, low + 0.02f), new Vector2(m, low + 0.024f), new Vector2(m * 1.08f, low + 0.034f), new Vector2(m, low + 0.044f), new Vector2(radius, low + 0.052f),
                new Vector2(radius, Mathf.Lerp(low, high, 0.35f)), new Vector2(radius, Mathf.Lerp(low, high, 0.6f)), new Vector2(radius, high - 0.075f),
                new Vector2(radius * 1.3f, high - 0.07f), new Vector2(radius * 1.3f, high - 0.062f), new Vector2(radius * 1.05f, high - 0.056f), new Vector2(m, high - 0.03f), new Vector2(w, high - 0.022f), new Vector2(w, high),
            };
            for (int k = 0; k + 1 < profile.Length; k++)
            {
                Vector2 a = profile[k], b = profile[k + 1], run = (b - a).normalized;
                var n = new Vector2(run.y, -run.x);
                sheets.Add(Mathf.Max(6, Mathf.RoundToInt(turn / 0.45f)), Across(b.y - a.y), (u, v) =>
                {
                    float angle = from + u * turn;
                    Vector2 p = Vector2.Lerp(a, b, v);
                    var away = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    return (at + away * p.x + Vector3.up * p.y, away * n.x + Vector3.up * n.y);
                }, new Vector2(turn * radius, (b - a).magnitude));
            }
        }

        // ---- The linen ----

        // From the back of the slab over its front edge and down, in folds that open towards its hem.
        private static void Drape(Sheets sheets)
        {
            float back = -(HalfDepth + SlabOut - 0.03f), front = HalfDepth + SlabOut + ClothLift, bend = Edge + ClothLift;
            float flat = front - bend - back, round = bend * Mathf.PI * 0.5f, length = flat + round + ClothHang;
            Vector3 At(float x, float s)
            {
                if (s <= flat) return new Vector3(x, Height + ClothLift + 0.0012f * Mathf.Sin(x * 23f + s * 9f), back + s);
                if (s <= flat + round)
                {
                    float a = (s - flat) / bend;
                    return new Vector3(x, Height + ClothLift - bend + Mathf.Cos(a) * bend, front - bend + Mathf.Sin(a) * bend);
                }
                float down = s - flat - round, share = down / ClothHang;
                float hem = share * 0.012f * (RingNoise.At(3f, x * 14f + 40f, 0f, 997, 997) - 0.5f);
                float folds = 0.5f + 0.5f * Mathf.Sin(x * 34f + 1.3f * Mathf.Sin(x * 11f + 0.7f));
                return new Vector3(x * (1f - 0.03f * share), Height + ClothLift - bend - down + hem, front + 0.026f * folds * Mathf.Pow(share, 0.8f) + 0.004f * share);
            }
            sheets.Add(44, Mathf.CeilToInt(length / 0.022f), (u, v) =>
            {
                const float step = 0.002f;
                float x = (u * 2f - 1f) * ClothHalf, s = (1f - v) * length;   // the picture's foot is the hem
                Vector3 along = At(x, Mathf.Min(length, s + step)) - At(x, Mathf.Max(0f, s - step)), over = At(x + step, s) - At(x - step, s);
                Vector3 n = Vector3.Cross(along, over).normalized;
                return (At(x, s), s > flat * 0.5f && n.y < -0.5f || s <= flat && n.y < 0f ? -n : n);
            }, Vector2.one);
        }

        // ---- The pictures ----

        private const int StoneSize = 1024, ClothWide = 512, ClothLong = 1024;

        /// <summary>Its stone: pale, dressed with a chisel. A metre of the picture covers a metre. Null outside HDRP.</summary>
        internal static Material Stone() =>
            MadeSurface.Build(Materials + "Altar_Stone.mat", Pictures + "stone", PictureStamp, StoneAt, StoneSize, StoneSize, Vector2.one, TextureWrapMode.Repeat);

        private static Material Linen() =>
            MadeSurface.Build(Materials + "Altar_Linen.mat", Pictures + "linen", PictureStamp, LinenAt, ClothWide, ClothLong,
                new Vector2(ClothHalf * 2f, HalfDepth * 2f + SlabOut * 2f + ClothHang), TextureWrapMode.Clamp, twoSided: true);

        /// <summary>
        /// The stone at a point of its picture, which covers a metre and repeats: its colour, its mask (metal, how much light
        /// reaches it, nothing, smoothness) and how high it stands, metres.
        /// </summary>
        public static (Color32 colour, Color32 mask, float height) StoneAt(float u, float v)
        {
            float clouds = RingNoise.Layered(2.3f, u * 3f, v * 3f, 3, 3), patches = RingNoise.Layered(8.1f, u * 7f, v * 9f, 7, 9);
            float beds = RingNoise.Layered(14.6f, u * 3f, v * 22f, 3, 22), grain = RingNoise.Layered(21.9f, u * 170f, v * 170f, 170, 170), sand = RingNoise.At(33.3f, u * 420f, v * 420f, 420, 420);
            float few = RingNoise.At(51.7f, u * 6f, v * 6f, 6, 6);
            float pit = Mathf.Max(RingNoise.Pocks(u, v, 34, 0.16f, 100), 0.7f * RingNoise.Pocks(u, v, 74, 0.34f, 200)) * Ramp(0.25f, 0.6f, few);
            // The mason's chisel: short marks that slant, each its own, clearer in some places than in others.
            float stroke = (RingNoise.At(61.4f, u * 84f + v * 42f, v * 16f - u * 8f, 42, 8) - 0.5f) * 2f * Ramp(0.4f, 0.7f, RingNoise.At(70.8f, u * 5f, v * 5f, 5, 5));
            float grime = Ramp(0.5f, 0.78f, 0.6f * clouds + 0.4f * patches);

            float bright = 0.86f + 0.3f * (clouds - 0.5f) + 0.22f * (patches - 0.5f) + 0.16f * (beds - 0.5f) + 0.2f * (grain - 0.5f) + 0.1f * (sand - 0.5f) + 0.05f * stroke;
            var colour = Vector3.Lerp(new Vector3(0.53f, 0.485f, 0.415f), new Vector3(0.5f, 0.42f, 0.32f), Ramp(0.45f, 0.75f, beds)) * bright;
            colour = Vector3.Lerp(colour, new Vector3(0.2f, 0.18f, 0.15f), 0.6f * grime);
            colour *= 1f - 0.34f * pit;
            float height = 0.0012f * (patches - 0.5f) + 0.0007f * (grain - 0.5f) + 0.0002f * (sand - 0.5f) + 0.0005f * stroke - 0.0026f * pit;
            float smooth = 0.22f + 0.16f * (1f - grain) * (1f - grime) - 0.1f * pit;
            return (Stored(colour), new Color32(0, Byte(1f - 0.6f * pit - 0.15f * (1f - grain)), 0, Byte(smooth)), height);
        }

        /// <summary>The linen at a point of its picture, which covers it once with its hem at the foot (see <see cref="StoneAt"/>).</summary>
        public static (Color32 colour, Color32 mask, float height) LinenAt(float u, float v)
        {
            float x = (u - 0.5f) * ClothHalf * 2f, up = v * (HalfDepth * 2f + SlabOut * 2f + ClothHang);   // metres from the middle, and from the hem
            float weft = 0.5f + 0.5f * Mathf.Sin(v * ClothLong * Mathf.PI * 0.5f), warp = 0.5f + 0.5f * Mathf.Sin(u * ClothWide * Mathf.PI * 0.5f);
            float slub = RingNoise.At(5.5f, u * 6f, v * 260f, 997, 997) * 0.6f + RingNoise.At(9.1f, u * 170f, v * 8f, 997, 997) * 0.4f;
            float stains = RingNoise.Layered(17.2f, u * 3f, v * 5f, 997, 997), age = RingNoise.Layered(25.8f, u * 9f, v * 15f, 997, 997);
            var colour = new Vector3(0.66f, 0.6f, 0.49f) * (0.84f + 0.2f * (slub - 0.5f) + 0.06f * (weft - warp) + 0.24f * (age - 0.5f));
            // Damp and wax: rings, darker at their rims.
            float ring = Ramp(0.56f, 0.62f, stains) - 0.55f * Ramp(0.63f, 0.72f, stains);
            colour = Vector3.Lerp(colour, new Vector3(0.36f, 0.26f, 0.15f), 0.55f * ring);

            // Two madder-red bands near the hem with a row of lozenges between them, and a narrow band down each side.
            float wander = 0.002f * (RingNoise.At(33f, u * 12f, 0f, 997, 997) - 0.5f);
            float band = Mathf.Max(Stripe(up + wander, 0.07f, 0.011f), Stripe(up + wander, 0.155f, 0.011f));
            const float pitch = 0.058f;   // nine of them, between the bands down the sides
            float lozenge = Mathf.Abs(x) > 4.5f * pitch ? 9f : Mathf.Abs(Mathf.Repeat(x + 0.5f * pitch, pitch) / pitch - 0.5f) * 2f + Mathf.Abs(up - 0.1125f) / 0.027f;
            band = Mathf.Max(band, Ramp(0.98f, 0.86f, lozenge) * (1f - Ramp(0.5f, 0.4f, lozenge)));
            band = Mathf.Max(band, Stripe(Mathf.Abs(x), ClothHalf - 0.03f, 0.0045f));
            float worn = 0.92f - 0.5f * Ramp(0.5f, 0.75f, age);
            colour = Vector3.Lerp(colour, new Vector3(0.36f, 0.07f, 0.055f) * (0.8f + 0.4f * slub), band * worn);
            // Dirt at the hem and the edges, where hands and floors reach.
            float edge = Mathf.Min(up, ClothHalf - Mathf.Abs(x));
            colour *= Mathf.Lerp(0.6f, 1f, Ramp(-0.004f, 0.035f, edge + 0.02f * (stains - 0.5f)));
            float height = 0.00018f * (weft - warp) + 0.00035f * (slub - 0.5f) + 0.0003f * band * worn;
            return (Stored(colour), new Color32(0, Byte(0.86f + 0.14f * slub), 0, Byte(0.12f + 0.06f * ring)), height);
        }

        private static float Stripe(float x, float at, float half) => 1f - Ramp(half * 0.8f, half * 1.2f, Mathf.Abs(x - at));
    }
}
