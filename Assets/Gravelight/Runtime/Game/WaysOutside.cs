using System;
using System.Collections.Generic;
using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    // What lies behind the gates of the manor. They looked out on what the photographed sky has under it: bare hills, and black
    // ground. But the manor is a house in a city (designer, 2026-12-08). The moon that shines here is the map's own, which stands
    // in the north-north-east, a third of the way up; so the lane has it along its length, the churchyard has it in its back,
    // and it comes down the stair at the end of the passage. All is seen from the gate, and only from there.
    public static partial class WaysOut
    {
        /// <summary>Whether what lies behind such a gate is under the open sky, with the city round it.</summary>
        public static bool IsOutdoors(WayOut kind) => kind == WayOut.Lane || kind == WayOut.Churchyard || kind == WayOut.Terrace;

        // ---------------------------------------------------------------- the four of them

        // A back lane, a gutter down its middle, with a row of houses across it. To the right it ends at a gateway, to the left at another house.
        private static void Lane(Site s)
        {
            const float wide = 4.5f, left = -8.6f, right = 10.4f, gutter = 0.075f;
            float near = s.Hole, far = near + wide, middle = near + wide * 0.56f;
            Ground(s, "Lane", s.M.Street, Even(left - 0.1f, right + 0.6f, 60), Even(near - 0.03f, far + 0.1f, 18),
                (x, z) => Foot - gutter * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(z - middle) / (wide * 0.44f))) + 0.035f * (Hills(x * 0.8f + 60f, z * 0.8f, 91) - 0.5f) * Mathf.InverseLerp(near, near + 0.6f, z));

            // The houses stand a little in the ground: it dips towards the gutter, and one saw out under them.
            Vector3 across = s.Holder.right, ahead = s.Holder.forward;
            CityBuilder.Houses(s.Holder, s.M, s.City, s.Props, 41, s.Holder.TransformPoint(0f, -0.06f, far), -ahead, across, left - 2.2f, right + 2.6f, 6f, near: true, lanterns: 0.16f);
            CityBuilder.Houses(s.Holder, s.M, s.City, s.Props, 47, s.Holder.TransformPoint(left, -gutter - 0.095f, near + wide * 0.5f), across, ahead, -wide * 0.5f - 0.2f, wide * 0.5f + 0.7f, 4.4f, near: true);

            Site end = Turned(s, "Gateway", new Vector3(right, 0f, near + wide * 0.5f), 90f, wide * 0.5f + 0.2f, 4.7f, s.M.OuterStone);
            Mouth(end, 1.3f, 1.65f);
            Slab(end, "Leaves", new Vector3(0f, 1.5f, 0.27f), new Vector3(2.7f, 3.1f, 0.07f), s.M.Planks != null ? s.M.Planks : s.M.FrameTimber);
            foreach (float high in new[] { 0.55f, 2.3f }) Slab(end, "Strap", new Vector3(0f, high, 0.225f), new Vector3(2.6f, 0.08f, 0.02f), s.M.Iron);
            var tops = new Masonry();
            tops.Run(Masonry.Straight(new Vector3(-end.Half, end.High - 0.01f, 0.22f), Vector3.right, Vector3.forward, Vector3.up), end.Half * 2f, 0.58f, Saddle(0.3f), end.Next(), ends: true);
            tops.Put(end.Holder, "Coping", end.Dressed);

            // To the left, where one sees the side of it that the moon falls on.
            Washing(s, new Vector3(-1.9f, 3.35f, near), new Vector3(-2.9f, 3.6f, far - 0.44f));
        }

        // A passage out of the crypt, the dead in their shrouds to either side. At its end a stair goes up to the right, and the moon comes down it.
        private static void Tunnel(Site s)
        {
            const float half = 0.92f, spring = 1.28f, turn = 6.1f, end = 7.8f, high = 0.15f, deep = 0.33f, first = -0.5f, top = 3.9f, back = 0.5f;
            const int count = 16;
            Mouth(s, half, spring);
            Floor(s, half, s.Hole - Lap, end);
            Passage(s, half, spring, null, new[] { s.Begin, turn }, Even(0f, Mathf.PI, Round), null, vaultOnly: true);
            var ribs = new Masonry();
            foreach (float z in new[] { 2.12f, 4.12f, turn - 0.15f }) Rib(ribs, s, half, spring, z);
            ribs.Put(s.Holder, "Ribs", s.Dressed, ShadowCastingMode.TwoSided);

            // The walls, with two rows of niches: every second of these stretches along and up is one.
            var walls = new Skin();
            float[] along = { s.Begin, 0.56f, 1.92f, 2.32f, 3.92f, 4.32f, 5.72f, turn }, up = { Foot - Lap, 0.18f, 0.62f, 0.79f, 1.2f, spring };
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i + 1 < along.Length; i++)
                    for (int k = 0; k + 1 < up.Length; k++)
                    {
                        float z0 = along[i], z1 = along[i + 1], y0 = up[k], y1 = up[k + 1];
                        Vector3 P(float x, float y, float z) => new Vector3(side * x, y, z);
                        if (i % 2 == 0 || k % 2 == 0)
                        {
                            walls.Flat(Vector3.left * side, P(half, y0, z0), P(half, y1, z0), P(half, y1, z1), P(half, y0, z1));
                            continue;
                        }
                        const float far = half + back;
                        walls.Flat(Vector3.left * side, P(far, y0, z0), P(far, y1, z0), P(far, y1, z1), P(far, y0, z1));
                        walls.Flat(Vector3.up, P(half, y0, z0), P(far, y0, z0), P(far, y0, z1), P(half, y0, z1));
                        walls.Flat(Vector3.down, P(half, y1, z0), P(far, y1, z0), P(far, y1, z1), P(half, y1, z1));
                        walls.Flat(Vector3.forward, P(half, y0, z0), P(half, y1, z0), P(far, y1, z0), P(far, y0, z0));
                        walls.Flat(Vector3.back, P(half, y0, z1), P(half, y1, z1), P(far, y1, z1), P(far, y0, z1));
                    }
            walls.Put(s.Holder, "Sides", s.Along);

            // Those who lie in them; here and there a niche is empty.
            var linen = new Skin();
            int who = 0;
            foreach (float side in new[] { -1f, 1f })
                foreach (float y in new[] { up[1], up[3] })
                    for (int i = 1; i < along.Length - 1; i += 2)
                    {
                        if (++who % 5 == 3) continue;
                        float room = along[i + 1] - along[i] - 0.1f, tall = Mathf.Min(room, 1.32f + 0.14f * Chance(who, 5));
                        bool feetFirst = Chance(who, 6) < 0.5f;
                        float from = along[i] + 0.05f + (room - tall) * 0.5f;
                        Shroud(linen, new Vector3(side * (half + 0.24f + 0.03f * Chance(who, 7)), y, feetFirst ? from : from + tall), feetFirst ? Vector3.forward : Vector3.back, tall, who);
                    }
            linen.Put(s.Holder, "Shrouds", s.M.Linen != null ? s.M.Linen : s.M.LimePlaster, ShadowCastingMode.On, 0f);

            // Where it turns: the wall on the left, the one across the way, and the stair up along that.
            var room_ = new Skin();
            room_.Flat(Vector3.right, new Vector3(-half, Foot - Lap, turn), new Vector3(-half, top, turn), new Vector3(-half, top, end), new Vector3(-half, Foot - Lap, end));
            room_.Put(s.Holder, "TurnSide", s.Along);
            room_ = new Skin();
            const float reach = first + count * deep + 0.6f;
            room_.Flat(Vector3.back, new Vector3(-half - Lap, Foot - Lap, end), new Vector3(-half - Lap, top, end), new Vector3(reach, top + count * high, end), new Vector3(reach, Foot - Lap, end));
            room_.Put(s.Holder, "TurnEnd", s.Across);
            Site stair = Turned(s, "Stairwell", new Vector3(0f, 0f, (turn + end) * 0.5f), 90f, (end - turn) * 0.5f, top);
            var steps = new Masonry();
            Flight(steps, stair, stair.Half, 0f, first, count, high, deep);
            steps.Put(stair.Holder, "Stair", stair.Dressed);
            // What one sees of the steps from the passage is their ends.
            var ends = new Skin();
            for (int i = 0; i < count; i++)
            {
                float a = first + i * deep, y = (i + 1) * high - 0.012f;
                ends.Flat(Vector3.right, new Vector3(stair.Half + 0.01f, Foot - Lap, a + 0.012f), new Vector3(stair.Half + 0.01f, y, a + 0.012f), new Vector3(stair.Half + 0.01f, y, a + deep + 0.012f), new Vector3(stair.Half + 0.01f, Foot - Lap, a + deep + 0.012f));
            }
            ends.Put(stair.Holder, "StairEnds", stair.Dressed, ShadowCastingMode.On, 0f);
            Glimmer(s, new Vector3(-0.1f, 1.3f, (turn + end) * 0.5f), 260f, 4f, Moon);
        }

        /// <summary>The graves of the churchyard: which stone each has, and where it stands from the gate: to the right of it and how far behind it, metres, and how it is turned (180 = towards the gate).</summary>
        public static readonly (string stone, float x, float z, float yaw)[] Graves =
        {
            ("gravestone_e", -1.85f, 4.9f, 176f), ("gravestone_b", 1.85f, 6.3f, 187f), ("gravestone_d", -3.7f, 6.4f, 183f), ("gravestone_a", 3.8f, 5.0f, 174f), ("gravestone_c", -2.3f, 9.2f, 184f),
            ("gravestone_d", 2.2f, 10.2f, 178f), ("gravestone_a", -5.7f, 8.3f, 189f), ("gravestone_b", -4.5f, 11.1f, 175f), ("gravestone_e", 7.7f, 6.4f, 181f), ("gravestone_c", -7.7f, 5.2f, 178f),
        };

        /// <summary>How high the churchyard's ground is at a place: to the right of the gate and so far behind it, metres.</summary>
        public static float YardGround(float x, float z)
        {
            float off = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1.7f, Mathf.Abs(x))) * Mathf.InverseLerp(0.25f, 1.45f, z);
            float lies = Foot - 0.015f + off * (0.26f * (Hills(x * 0.3f + 60f, z * 0.3f, 95) - 0.42f) + 0.07f * (Hills(x * 1.7f + 60f, z * 1.7f, 96) - 0.5f));
            foreach ((string _, float gx, float gz, float _) in Graves)
            {
                // Over each of them the earth is raised, from the stone at the head towards the church.
                float u = (x - gx) / 0.46f, v = (z - (gz - 1.12f)) / 1.05f;
                if (Mathf.Abs(u) < 1f && Mathf.Abs(v) < 1f) lies += 0.2f * (1f - u * u) * (1f - v * v * v * v) * (0.6f + 0.6f * Hills(gx * 3.1f + 60f, gz * 2.3f, 97));
            }
            return lies;
        }

        // The churchyard: a way of flags to an iron gate, the dead of the parish to both sides under grass, an old oak; and over the wall the city.
        private static void Churchyard(Site s)
        {
            const float deep = 12.4f, side = 10.4f, high = 1.24f, thick = 0.42f, opening = 1.52f, pier = 0.3f;
            float near = s.Hole;
            Func<float, float, float> Lie = YardGround;
            Ground(s, "Yard", s.M.Earth != null ? s.M.Earth : s.M.Street, Even(-side - 0.4f, side + 0.4f, 104), Even(near - 0.03f, deep + 3f, 74), Lie);

            // The way to the gate: flags as they came, two or three side by side.
            var flags = new Masonry();
            int number = 0;
            for (float z = near + 0.32f; z < deep + 0.5f;)
            {
                float row = 0.44f + 0.2f * Chance(number, 21), x = -0.74f + 0.1f * Chance(number, 22);
                while (x < 0.5f)
                {
                    float wide = Mathf.Min(0.42f + 0.44f * Chance(number, 23), 0.8f - x);
                    Vector3 a = Quaternion.Euler(0f, 8f * (Chance(number, 24) - 0.5f), 0f) * Vector3.forward;
                    Quaternion flat = Quaternion.LookRotation(a, Vector3.Cross(a, Vector3.up)) * Quaternion.Euler(1.6f * (Chance(number, 25) - 0.5f), 1.6f * (Chance(number, 26) - 0.5f), 0f);
                    if (Chance(number, 27) > 0.06f)
                        Block(flags, new Vector3(x + wide * 0.5f, Lie(0f, z) - 0.018f + 0.012f * Chance(number, 28), z), flat, new Vector3(0.08f, wide - 0.03f, row - 0.03f), number + 300, 0.42f);
                    x += wide;
                    number++;
                }
                z += row;
            }
            flags.Put(s.Holder, "Flags", s.M.DressedStone);

            // Its wall, and the piers of its gate.
            var tops = new Masonry();
            Fence(s, tops, new Vector2(-side, deep), new Vector2(-opening - pier * 2f, deep), high, thick);
            Fence(s, tops, new Vector2(opening + pier * 2f, deep), new Vector2(side, deep), high, thick);
            foreach (float x in new[] { -side, side }) Fence(s, tops, new Vector2(x, near), new Vector2(x, deep + thick * 0.5f), high, thick);
            foreach (float x in new[] { -1f, 1f }) Pier(tops, s, new Vector3(x * (opening + pier), -0.2f, deep), pier, 3.0f, 0.13f);
            tops.Put(s.Holder, "WallTops", s.M.DressedStone);

            Tufts(s, "Grass", 3600, i =>
            {
                // Short turf everywhere, thickest where one sees every blade of it; long tufts along the walls and round the stones, where no scythe gets; and a little between the flags.
                float z = near + 0.12f + (deep - near - 0.4f) * Mathf.Pow(Chance(i, 62), 1.5f), x = (2f * Chance(i, 61) - 1f) * Mathf.Min(side - 0.3f, 2.4f + z * 1.3f), tall = 0.035f + 0.07f * Chance(i, 67) * Chance(i, 68);
                if (i % 9 == 0) (x, z, tall) = (Mathf.Lerp(-side + 0.3f, side - 0.3f, Chance(i, 61)), deep - 0.24f - 0.35f * Chance(i, 63) * Chance(i, 64), 0.1f + 0.2f * Chance(i, 67));
                else if (i % 9 == 1)
                {
                    (string _, float gx, float gz, float _) = Graves[i / 9 % Graves.Length];
                    (x, z, tall) = (gx + 0.95f * (Chance(i, 65) - 0.5f), gz + 0.36f * (Chance(i, 66) - 0.5f), 0.07f + 0.17f * Chance(i, 67));
                }
                else if (Mathf.Abs(x) < 0.84f && (Chance(i, 69) > 0.25f || Mathf.Abs(x) < 0.05f)) return null;
                return (new Vector3(x, Lie(x, z), z), Mathf.Abs(x) < 0.84f ? 0.03f : tall);
            });

            Material bark = s.M.Bark != null ? s.M.Bark : s.M.FrameTimber;
            Mesh oak = BareTree.Grow("Oak", 11, 9f, 0.36f);
            Tree(s, oak, new Vector3(5.3f, Lie(5.3f, 9.3f), 9.3f), 0f, 1f, bark);
            Tree(s, oak, new Vector3(-7.9f, 0f, 16.5f), 140f, 0.86f, bark);

            // Beyond the wall an open place, and houses on its far side: far enough that their shadows do not reach the yard. Between them a street leads away, in line with the gate.
            const float place = 36f, street = 5.5f;
            Vector3 across = s.Holder.right, ahead = s.Holder.forward;
            Slab(s, "Place", new Vector3(0f, -0.12f, (deep + 60f) * 0.5f), new Vector3(76f, 0.1f, 60f - deep - 3f), s.M.Street);
            CityBuilder.Houses(s.Holder, s.M, s.City, s.Props, 53, s.Holder.TransformPoint(0f, -0.1f, place), -ahead, across, -31f, -street, 8f, near: false, lanterns: 0.6f);
            CityBuilder.Houses(s.Holder, s.M, s.City, s.Props, 59, s.Holder.TransformPoint(0f, -0.1f, place), -ahead, across, street, 32f, 8f, near: false, lanterns: 0.6f);
            // To the left, where the picture of the far city ends, the yard has a neighbour.
            CityBuilder.Houses(s.Holder, s.M, s.City, s.Props, 83, s.Holder.TransformPoint(-side - 0.9f, -0.1f, 0f), across, ahead, -1.7f, 4f, 6f, near: true);
            foreach (float x in new[] { -1f, 1f }) CityBuilder.Houses(s.Holder, s.M, s.City, s.Props, x < 0f ? 71 : 73, s.Holder.TransformPoint(x * street, -0.1f, place + 8f), -across * x, ahead, 0f, 9.5f, 6f, near: false);
        }

        // A terrace with a balustrade, high over the lower town. Somebody has tied a rope to it.
        private static void Terrace(Site s)
        {
            const float deep = 3.6f, side = 6f, rail = 0.8f, half = 0.17f, high = 2.7f, gap = 0.235f, below = -10.8f;
            float near = s.Hole;
            var paving = new Skin();
            paving.Flat(Vector3.up, new Vector3(-side - 0.3f, Foot, near - 0.03f), new Vector3(-side - 0.3f, Foot, deep + 0.2f), new Vector3(side + 0.3f, Foot, deep + 0.2f), new Vector3(side + 0.3f, Foot, near - 0.03f));
            paving.Put(s.Holder, "Paving", s.M.PaleStoneFloor != null ? s.M.PaleStoneFloor : s.Floor, ShadowCastingMode.On, 0f);

            // What the balusters stand on, the rail over them, and piers between.
            var stones = new Masonry();
            Func<float, Masonry.Place> Line(float y) => Masonry.Straight(new Vector3(-side, y, deep), Vector3.right, Vector3.forward, Vector3.up);
            stones.Run(Line(Foot), side * 2f, 0.92f, Masonry.Outline(Masonry.Flat(V(0.16f, -0.5f), V(0.16f, 0.12f)), Masonry.Flat(V(0.16f, 0.12f), V(0.13f, 0.15f)), Masonry.Flat(V(0.13f, 0.15f), V(-0.13f, 0.15f)),
                Masonry.Flat(V(-0.13f, 0.15f), V(-0.16f, 0.12f)), Masonry.Flat(V(-0.16f, 0.12f), V(-0.16f, -0.02f))), s.Next());
            stones.Run(Line(rail), side * 2f, 1.1f, Masonry.Outline(Masonry.Flat(V(-0.1f, 0f), V(0.1f, 0f)), Masonry.Flat(V(0.1f, 0f), V(0.14f, 0.035f)), Masonry.Flat(V(0.14f, 0.035f), V(0.14f, 0.075f)), Masonry.Flat(V(0.14f, 0.075f), V(0.1f, 0.12f)),
                Masonry.Flat(V(0.1f, 0.12f), V(-0.1f, 0.12f)), Masonry.Flat(V(-0.1f, 0.12f), V(-0.14f, 0.075f)), Masonry.Flat(V(-0.14f, 0.075f), V(-0.14f, 0.035f)), Masonry.Flat(V(-0.14f, 0.035f), V(-0.1f, 0f))), s.Next());
            float[] piers = { -side, -4.7f, -1.75f, 1.75f, 4.7f, side };
            for (int i = 1; i + 1 < piers.Length; i++) Pier(stones, s, new Vector3(piers[i], Foot - 0.02f, deep), half, 0.98f, 0.07f);
            stones.Put(s.Holder, "Balustrade", s.Dressed);
            var turned = new Skin();
            for (int i = 0; i + 1 < piers.Length; i++)
            {
                float from = piers[i] + (i == 0 ? 0f : half), to = piers[i + 1] - (i + 2 == piers.Length ? 0f : half);
                int many = Mathf.Max(1, Mathf.RoundToInt((to - from) / gap));
                for (int k = 0; k < many; k++) turned.Lathe(new Vector3(Mathf.Lerp(from, to, (k + 0.5f) / many), Foot + 0.14f, deep), Baluster, 10);
            }
            turned.Put(s.Holder, "Balusters", s.Dressed, ShadowCastingMode.On, 0f);

            var tops = new Masonry();
            foreach (float x in new[] { -1f, 1f }) Fence(s, tops, new Vector2(x * (side + 0.2f), near), new Vector2(x * (side + 0.2f), deep + 0.24f), high, 0.4f);
            tops.Put(s.Holder, "WallTops", s.Dressed);

            // The rope: twice round the rail, then over it and down; what was too much of it lies on the floor.
            var rope = new Skin();
            var way = new List<Vector3>();
            const float at = 0.98f, thin = 0.011f;
            for (int i = 0; i <= 34; i++)
            {
                float a = i / 34f * Mathf.PI * 4.5f + Mathf.PI * 0.5f, x = at + 0.05f * i / 34f;
                // Round the rail's own shape, not through it: flat over the top and under it, straight down its sides.
                Vector2 on = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                on /= Mathf.Max(Mathf.Abs(on.x) / (0.14f + thin), Mathf.Abs(on.y) / (0.06f + thin));
                way.Add(new Vector3(x, rail + 0.06f + on.y, deep + on.x));
            }
            Vector3 last = way[way.Count - 1];
            for (int i = 1; i <= 12; i++) way.Add(new Vector3(last.x + 0.03f * Mathf.Sin(i * 1.3f), last.y - i * 0.55f, Mathf.Max(last.z, deep + 0.17f + thin)));
            rope.Tube(way, thin, 7);
            way.Clear();
            for (int i = 0; i <= 90; i++)
            {
                float a = i / 90f * Mathf.PI * 2f * 4.2f, r = 0.27f - 0.028f * a / 6.283f + 0.02f * Mathf.Sin(a * 1.7f);
                way.Add(new Vector3(0.72f + r * Mathf.Cos(a), Foot + thin + 0.012f * Mathf.Repeat(a / 6.283f, 3f), deep - 0.62f + r * 0.85f * Mathf.Sin(a)));
            }
            way.Add(new Vector3(0.93f, 0.12f, deep - 0.3f));
            way.Add(new Vector3(at - 0.01f, 0.45f, deep - 0.17f));
            way.Add(new Vector3(at, rail + 0.05f, deep - 0.152f));
            rope.Tube(way, thin, 7);
            rope.Put(s.Holder, "Rope", s.M.Rope != null ? s.M.Rope : s.M.FrameTimber, ShadowCastingMode.On, 0f);

            // The lower town: a street that comes from the right and leads away to the left, so that the moon falls on the fronts across it; over the roofs on its near side
            // one looks down into it. More of these people are awake. To the right the wall under the house's own street, which lies as high as the house.
            Vector3 looks = s.Holder.TransformDirection(new Vector3(-1f, 0f, -1f).normalized), runs = s.Holder.TransformDirection(new Vector3(1f, 0f, -1f).normalized);
            CityConfig town = UnityEngine.Object.Instantiate(s.City);
            town.LitWindows = 0.55f;
            town.UpperStoreys = new Vector2Int(1, 2);
            town.LanternSpacing = 13f;
            CityBuilder.Houses(s.Holder, s.M, town, s.Props, 61, s.Holder.TransformPoint(0f, below, 19f), looks, runs, -26f, 11f, 8f, near: true, lanterns: 0.8f);
            CityBuilder.Houses(s.Holder, s.M, town, s.Props, 67, s.Holder.TransformPoint(0f, below + 1f, 36f), looks, runs, -5f, 17f, 7f, near: false);
            CityBuilder.Houses(s.Holder, s.M, town, s.Props, 79, s.Holder.TransformPoint(0f, below - 0.5f, 2f), -looks, runs, -40f, -14f, 8f, near: false);
            UnityEngine.Object.DestroyImmediate(town);
            Slab(s, "Bastion", new Vector3(12.3f, below * 0.5f - 0.5f, 11f), new Vector3(0.5f, -below + 1.05f, 15f), s.M.OuterStone);
            Slab(s, "Town", new Vector3(0f, below - 0.6f, 26.5f), new Vector3(90f, 0.1f, 45f), s.M.Street);
        }

        // ---------------------------------------------------------------- the far side of the city

        /// <summary>
        /// The picture of the city's far side, and how it hangs: on a ring round the house, so far away, from one bearing to another (degrees, 0 = north, 90 = east: all that
        /// one can see of it through the gates), with its lower edge at a height of its own, metres. It is taken from the middle of the house, at the height of the eyes.
        /// </summary>
        public const float SkylineAway = 80f, SkylineFrom = -64f, SkylineTo = 136f, SkylineFoot = -4.5f, SkylineEyes = 1.65f;

        /// <summary>How many times as long as it is high the picture is.</summary>
        public const float SkylineShape = 6144f / 768f;

        /// <summary>How high it is, metres.</summary>
        public static float SkylineHigh => SkylineAway * (SkylineTo - SkylineFrom) * Mathf.Deg2Rad / SkylineShape;

        /// <summary>The middle of the house, on the ground.</summary>
        public static Vector3 SkylineMiddle(ManorConfig layout)
        {
            Vector3 middle = Vector3.zero;
            foreach (ManorRoom r in layout.Rooms) middle += new Vector3(r.Center.x, 0f, r.Center.y) / layout.Rooms.Length;
            return middle;
        }

        private static void Skyline(Transform group, ManorConfig layout, ArenaMaterials m)
        {
            if (m.Skyline == null) return;
            const float step = 5f, lowest = -14f;
            var holder = new GameObject("Skyline").transform;
            holder.SetParent(group, false);
            holder.localPosition = SkylineMiddle(layout);
            var ring = new Skin();
            for (float a = SkylineFrom; a < SkylineTo - 0.01f; a += step)
            {
                Vector3 At(float degrees, float y) => new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad) * SkylineAway, y, Mathf.Cos(degrees * Mathf.Deg2Rad) * SkylineAway);
                float U(float degrees) => (degrees - SkylineFrom) / (SkylineTo - SkylineFrom);
                Vector3 inward = -At(a + step * 0.5f, 0f).normalized;
                float top = SkylineFoot + SkylineHigh;
                ring.Pictured(inward, new Vector2(U(a), 0.002f), new Vector2(U(a + step), 0.998f), At(a, SkylineFoot), At(a, top), At(a + step, top), At(a + step, SkylineFoot));
                // Below it the dark of its lowest edge, for whoever looks down from the terrace.
                ring.Pictured(inward, new Vector2(U(a), 0.001f), new Vector2(U(a + step), 0.002f), At(a, lowest), At(a, SkylineFoot), At(a + step, SkylineFoot), At(a + step, lowest));
            }
            ring.Put(holder, "Ring", m.Skyline, ShadowCastingMode.Off, 0f);
        }

        // ---------------------------------------------------------------- their parts

        // A place within one of them that is seen another way: for what stands across it.
        private static Site Turned(Site s, string name, Vector3 at, float degrees, float half, float high, Material stone = null)
        {
            Transform holder = new GameObject(name).transform;
            holder.SetParent(s.Holder, false);
            holder.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, degrees, 0f));
            return new Site
            {
                Holder = holder, M = s.M, Props = s.Props, City = s.City, Along = stone != null ? stone : s.Along, Across = stone != null ? stone : s.Across,
                Vault = stone != null ? stone : s.Vault, Floor = s.Floor, Dressed = s.Dressed, Hole = 0f, Half = half, High = high,
            };
        }

        // The stones on top of a wall in the open: they shed the rain to both sides, and stand out over it a little.
        private static List<Masonry.Point> Saddle(float half) => Masonry.Outline(Masonry.Flat(V(-half, 0f), V(half, 0f)), Masonry.Flat(V(half, 0f), V(half, 0.05f)), Masonry.Flat(V(half, 0.05f), V(0.05f, 0.05f + half * 0.42f)),
            Masonry.Flat(V(0.05f, 0.05f + half * 0.42f), V(-0.05f, 0.05f + half * 0.42f)), Masonry.Flat(V(-0.05f, 0.05f + half * 0.42f), V(-half, 0.05f)), Masonry.Flat(V(-half, 0.05f), V(-half, 0f)));

        // Such a wall from one place to another, along or across.
        private static void Fence(Site s, Masonry tops, Vector2 from, Vector2 to, float high, float thick)
        {
            const float foot = -0.35f;
            Vector3 a = new Vector3(from.x, 0f, from.y), b = new Vector3(to.x, 0f, to.y), along = (b - a).normalized;
            bool across = Mathf.Abs(along.x) > 0.5f;
            Slab(s, "Wall", (a + b) * 0.5f + Vector3.up * ((high + foot) * 0.5f), new Vector3(across ? (b - a).magnitude : thick, high - foot, across ? thick : (b - a).magnitude), s.M.OuterStone);
            tops.Run(Masonry.Straight(a + Vector3.up * (high - 0.012f), along, across ? Vector3.forward : Vector3.right, Vector3.up), (b - a).magnitude, 0.58f, Saddle(thick * 0.5f + 0.06f), s.Next(), ends: true);
        }

        // A square pier of a few stones with a slab on it.
        private static void Pier(Masonry stones, Site s, Vector3 foot, float half, float high, float cap)
        {
            List<Masonry.Point> Square(float h, float c) => Masonry.Outline(Masonry.Flat(V(h, c - h), V(h, h - c)), Masonry.Flat(V(h, h - c), V(h - c, h)), Masonry.Flat(V(h - c, h), V(c - h, h)), Masonry.Flat(V(c - h, h), V(-h, h - c)),
                Masonry.Flat(V(-h, h - c), V(-h, c - h)), Masonry.Flat(V(-h, c - h), V(c - h, -h)), Masonry.Flat(V(c - h, -h), V(h - c, -h)), Masonry.Flat(V(h - c, -h), V(h, c - h)));
            stones.Run(Masonry.Straight(foot, Vector3.up, Vector3.right, Vector3.forward), high, 0.42f, Square(half, 0.018f), s.Next(), ends: true);
            stones.Run(Masonry.Straight(foot + Vector3.up * high, Vector3.up, Vector3.right, Vector3.forward), cap, cap, Square(half + 0.05f, 0.03f), s.Next(), ends: true);
        }

        // A baluster: how far out it is, and how high, from its foot up.
        private static readonly Vector2[] Baluster =
        {
            V(0.062f, 0f), V(0.062f, 0.05f), V(0.05f, 0.062f), V(0.036f, 0.075f), V(0.034f, 0.095f), V(0.045f, 0.13f), V(0.06f, 0.18f), V(0.064f, 0.225f), V(0.058f, 0.285f), V(0.045f, 0.36f),
            V(0.034f, 0.44f), V(0.03f, 0.52f), V(0.031f, 0.555f), V(0.046f, 0.572f), V(0.046f, 0.592f), V(0.034f, 0.606f), V(0.062f, 0.63f), V(0.062f, 0.7f),
        };

        private static void Tree(Site s, Mesh tree, Vector3 at, float turn, float size, Material bark)
        {
            var go = new GameObject("Oak") { isStatic = true };
            go.transform.SetParent(s.Holder, false);
            go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = tree;
            go.AddComponent<MeshRenderer>().sharedMaterial = bark;
        }

        // Tufts of withered grass, where "where" has a place for one and says how long it grows there. The blades are lit as the ground is that they stand on.
        private static void Tufts(Site s, string name, int many, Func<int, (Vector3 at, float tall)?> where)
        {
            if (s.M.Grass == null) return;
            var grass = new Skin();
            for (int i = 0; i < many; i++)
            {
                if (!(where(i) is (Vector3 at, float tall))) continue;
                int blades = tall < 0.07f ? 9 : 13;
                for (int blade = 0; blade < blades; blade++)
                {
                    int one = i * 13 + blade;
                    float a = Mathf.PI * 2f * Chance(one, 74), leans = 0.15f + 0.75f * Chance(one, 75), high = tall * (0.55f + 0.7f * Chance(one, 76)), wide = 0.0025f + 0.003f * Chance(one, 77);
                    Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), side = Vector3.Cross(Vector3.up, Quaternion.Euler(0f, 60f * (Chance(one, 78) - 0.5f), 0f) * out_) * wide;
                    Vector3 foot = at + out_ * ((0.05f + 0.5f * tall) * Chance(one, 79)) + Vector3.down * 0.02f, tip = foot + (Vector3.up * (1f - 0.3f * leans) + out_ * leans) * (high + 0.02f), looks = (Vector3.up + out_ * 0.35f).normalized;
                    if (high < 0.075f) grass.Blade(foot, side, tip, looks, Chance(one, 80));
                    else grass.Blade(foot, side, foot + (Vector3.up + out_ * leans * 0.35f) * (high * 0.6f), tip, looks, Chance(one, 80));
                }
            }
            grass.Put(s.Holder, name, s.M.Grass, ShadowCastingMode.Off, 0f);
        }

        // A line with linen on it, from one place to another.
        private static void Washing(Site s, Vector3 from, Vector3 to)
        {
            if (s.M.Linen == null) return;
            Vector3 On(float t) => Vector3.Lerp(from, to, t) + Vector3.down * (0.75f * t * (1f - t));
            var line = new Skin();
            var way = new List<Vector3>();
            for (int i = 0; i <= 24; i++) way.Add(On(i / 24f));
            line.Tube(way, 0.006f, 5);
            line.Put(s.Holder, "Line", s.M.Rope != null ? s.M.Rope : s.M.FrameTimber, ShadowCastingMode.On, 0f);

            var linen = new Skin();
            float length = (to - from).magnitude, at = 0.45f;
            Vector3 along = (to - from).normalized, blows = Vector3.Cross(along, Vector3.up).normalized;
            for (int i = 0; at < length - 0.8f; i++)
            {
                float wide = 0.62f + 0.55f * Chance(i, 81), drop = 0.75f + 0.6f * Chance(i, 82), begins = at;
                if (begins + wide > length - 0.4f) break;
                const int cols = 14, rows = 10;
                int piece = i;
                (Vector3 at, Vector3 looks) P(int c, int r)
                {
                    Vector3 Lies(float u, float v)
                    {
                        // It hangs from two or three pegs, falls in folds from them, and the air has got under it a little.
                        float peg = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.03f * (1f - v);
                        float fold = Mathf.Sin(u * 17f + piece * 2.1f) * 0.028f * v + Mathf.Sin(u * 7f + 1.3f + piece) * 0.045f * v + 0.13f * v * v;
                        return On((begins + u * wide) / length) + Vector3.down * (v * drop + peg) + blows * fold;
                    }
                    float x = (float)c / cols, y = (float)r / rows;
                    return (Lies(x, y), Vector3.Cross(Lies(x + 0.02f, y) - Lies(x - 0.02f, y), Lies(x, y + 0.02f) - Lies(x, y - 0.02f)).normalized);
                }
                foreach (float face in new[] { 1f, -1f })
                    linen.Sheet(cols, rows, (c, r) =>
                    {
                        (Vector3 at, Vector3 looks) p = P(c, r);
                        return (p.at + p.looks * (face * 0.0015f), p.looks * face);
                    }, new Vector2(wide, drop));
                at += wide + 0.14f + 0.3f * Chance(i, 83);
            }
            linen.Put(s.Holder, "Linen", s.M.Linen, ShadowCastingMode.On, 0f);
        }

        // Half as wide, and as high, as somebody who lies wrapped in linen: from the feet to the crown of the head.
        private static readonly (float along, float wide, float high)[] Lying =
        {
            (0f, 0.05f, 0.1f), (0.02f, 0.085f, 0.15f), (0.06f, 0.095f, 0.165f), (0.11f, 0.085f, 0.11f), (0.24f, 0.1f, 0.105f), (0.3f, 0.105f, 0.115f), (0.44f, 0.135f, 0.14f), (0.52f, 0.155f, 0.155f), (0.62f, 0.165f, 0.165f),
            (0.73f, 0.195f, 0.17f), (0.79f, 0.17f, 0.15f), (0.835f, 0.085f, 0.115f), (0.87f, 0.082f, 0.135f), (0.925f, 0.09f, 0.175f), (0.975f, 0.07f, 0.145f), (1f, 0.02f, 0.09f),
        };

        // One of the dead in a shroud, bound at the ankles, the knees, the waist and the neck.
        private static void Shroud(Skin linen, Vector3 feet, Vector3 way, float tall, int who)
        {
            const int rings = 44, sides = 16;
            Vector3 right = Vector3.Cross(Vector3.up, way);
            (float wide, float high) Body(float t)
            {
                int i = 0;
                while (i < Lying.Length - 2 && Lying[i + 1].along < t) i++;
                float share = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Lying[i].along, Lying[i + 1].along, t));
                float bound = 0f;
                foreach (float band in new[] { 0.1f, 0.27f, 0.5f, 0.82f }) bound += Mathf.Exp(-(t - band) * (t - band) / 0.00012f);
                return (Mathf.Lerp(Lying[i].wide, Lying[i + 1].wide, share) * (1f - 0.09f * bound), Mathf.Lerp(Lying[i].high, Lying[i + 1].high, share) * (1f - 0.09f * bound));
            }
            Vector3 At(float t, float a)
            {
                (float wide, float high) = Body(t);
                float fold = 1f + 0.035f * Mathf.Sin(a * 9f + t * 23f + who) + 0.03f * (Hills(t * 26f, a * 2.2f, 130 + who) - 0.5f);
                // Flat underneath, where it lies.
                float y = high * 0.5f + high * 0.5f * Mathf.Sin(a) * fold;
                return feet + way * (t * tall) + right * (wide * Mathf.Cos(a) * fold) + Vector3.up * Mathf.Max(0.004f, y);
            }
            (Vector3, Vector3) P(int ring, int side)
            {
                float t = (float)ring / rings, a = Mathf.PI * 2f * side / sides;
                Vector3 looks = Vector3.Cross(At(t, a + 0.05f) - At(t, a - 0.05f), At(Mathf.Min(1f, t + 0.01f), a) - At(Mathf.Max(0f, t - 0.01f), a));
                Vector3 out_ = right * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                if (looks.sqrMagnitude < 1e-12f) looks = out_;
                return (At(t, a), (Vector3.Dot(looks, out_) < 0f ? -looks : looks).normalized);
            }
            linen.Sheet(sides, rings, (side, ring) => P(ring, side), new Vector2(0.9f, tall));
        }
    }
}
