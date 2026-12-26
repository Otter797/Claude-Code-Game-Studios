using System.Collections.Generic;
using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Game
{
    /// <summary>
    /// The medieval city round the manor (see <see cref="CityConfig"/>). The manor's yard (its room open
    /// to the sky) gets low outer walls and a barred gate in the wall that faces away from the house;
    /// beyond them run a cobbled street lined with jettied, timber-framed houses, lanterns on brackets,
    /// rows of roofs behind, and a church. The manor itself gets roofs. Looks only: the gate's bars and
    /// the walls keep the player in the yard.
    /// </summary>
    public static class CityBuilder
    {
        private const float Proud = 0.09f, Post = 0.2f;
        // Timbers that lie across posts stand this much behind them or before them, and end this far inside the last: in one plane
        // the two would show through each other.
        private const float Apart = 0.012f;
        // The ends of a timber go this deep into what they touch. Right at its face they would lie in one plane with it, and a
        // hair before it they would leave a slit, where light gets in and draws a bright line.
        private const float Into = 0.005f;
        private const float Crack = 0.03f;      // timbers nearer to each other than this are meant to touch
        private const float DoorJamb = 0.65f;   // from the middle of a house's door to the middle of its jambs
        private const float DoorHead = 2.3f;    // the top of the timber over a house's door
        private const float Casing = 0.1f;      // how wide the timbers round a window are
        private const float BraceWide = 0.16f;

        // An opening in a house's front, with the timbers round it: from where to where across the front and up it, metres.
        private readonly struct Opening
        {
            public readonly float Left, Right, Bottom, Top;

            public Opening(float left, float right, float bottom, float top)
            {
                Left = left;
                Right = right;
                Bottom = bottom;
                Top = top;
            }
        }

        private sealed class Kit
        {
            public Transform Parent;
            public ArenaMaterials M;
            public CityConfig C;
            public System.Random Rng;
            public PropModels Props;
            public AtmosphereConfig A;
            public int Lights;
            public float Next(float min, float max) => min + (float)Rng.NextDouble() * (max - min);
            public bool Chance(float p) => Rng.NextDouble() < p;
        }

        /// <summary>Builds the city. Does nothing without a config, a yard, or the townhouse materials.</summary>
        public static void Build(Transform root, Transform structure, ManorConfig layout, ArenaMaterials m, AtmosphereConfig a,
            CityConfig c, PropModels props)
        {
            if (c == null || !c.Build || m.LimePlaster == null || a == null || a.OpenRooms == null) return;
            ManorRoom yard = default;
            bool found = false;
            foreach (ManorRoom r in layout.Rooms)
                if (System.Array.IndexOf(a.OpenRooms, r.Name) >= 0) { yard = r; found = true; break; }
            if (!found) return;

            var parent = new GameObject("City").transform;
            parent.SetParent(root, false);
            var k = new Kit { Parent = parent, M = m, C = c, Rng = new System.Random(c.Seed), Props = props, A = a };

            // The street side: the yard's side with nothing beyond it that points furthest from the house.
            Vector2 middle = Vector2.zero;
            foreach (ManorRoom r in layout.Rooms) middle += r.Center / layout.Rooms.Length;
            Vector3 yardCentre = new Vector3(yard.Center.x, 0f, yard.Center.y);
            Vector3 away = (yardCentre - new Vector3(middle.x, 0f, middle.y)).normalized;
            Vector3 outward = Vector3.back;
            float best = float.MinValue;
            for (int side = 0; side < 4; side++)
            {
                Vector3 o = Quaternion.Euler(0f, side * 90f, 0f) * Vector3.forward;
                float half = side % 2 == 0 ? yard.Size.y * 0.5f : yard.Size.x * 0.5f;
                if (InAnyRoom(layout, yardCentre + o * (half + 1f), null)) continue;
                float score = Vector3.Dot(o, away);
                if (score > best) { best = score; outward = o; }
            }
            Vector3 along = Vector3.Cross(Vector3.up, outward);   // along the street
            float yardHalfAcross = Mathf.Abs(Vector3.Dot(outward, Vector3.right)) > 0.5f ? yard.Size.x * 0.5f : yard.Size.y * 0.5f;
            float yardHalfAlong = Mathf.Abs(Vector3.Dot(along, Vector3.right)) > 0.5f ? yard.Size.x * 0.5f : yard.Size.y * 0.5f;
            float t = layout.WallThickness;
            Vector3 wallLine = yardCentre + outward * yardHalfAcross;   // centre of the yard's street wall
            Vector3 gate = wallLine;

            ShapeYardWalls(structure, layout, a, yard, c, m, gate, along, t);
            BuildGate(parent, k, gate, along, outward, t);
            // The moon is behind the house, so its yard front would be black: a lantern each side of its door.
            var porch = new GameObject("PorchLanterns").transform;
            porch.SetParent(parent, false);
            Vector3 houseWall = yardCentre - outward * yardHalfAcross;
            porch.SetPositionAndRotation(houseWall, Quaternion.LookRotation(-outward, Vector3.up));   // +z into the wall
            foreach (float side in new[] { -1f, 1f })
                Lantern(k, porch, new Vector3(side * 2.4f, 2.4f + LanternTall, -t * 0.5f), LanternLightAhead, 0.5f);   // half: pale plaster close behind

            // Street, and the ground under the whole city.
            float L = c.StreetHalfLength, W = c.StreetWidth;
            Vector3 streetNear = wallLine + outward * (t * 0.5f);
            Vector3 streetMid = streetNear + outward * (W * 0.5f);
            Box("Street", parent, streetMid + Vector3.down * 0.02f, Turn(along), new Vector3(2f * L, 0.04f, W), m.Street ?? m.Floor);
            float back = W + c.HouseDepth * (c.BackRows + 1) + 6f * (c.BackRows + 1);
            Box("CityGround", parent, streetNear + outward * (back * 0.5f) + Vector3.down * 0.05f, Turn(along),
                new Vector3(2f * L + 20f, 0.06f, back + 4f), m.Street ?? m.Floor);

            // The far side of the street faces the gate; the near side flanks the yard, facing out.
            Row(k, streetNear + outward * W, -outward, along, -L, L, layout, lanterns: 1f, front: true);
            Row(k, streetNear, outward, along, -L, -(yardHalfAlong + t), layout, lanterns: 1f, front: true);
            Row(k, streetNear, outward, along, yardHalfAlong + t, L, layout, lanterns: 1f, front: true);
            float rowAt = W + c.HouseDepth + 5f;
            for (int r = 0; r < c.BackRows; r++, rowAt += c.HouseDepth + 6f)
                Row(k, streetNear + outward * rowAt, -outward, along, -L - 6f * r, L + 6f * r, layout, lanterns: 0f, front: false);

            Church(k, new Vector3(c.ChurchPosition.x, 0f, c.ChurchPosition.y), -outward);
            ManorRoofs(k, layout, a);
        }

        /// <summary>
        /// Builds a row of the city's houses somewhere else, under <paramref name="parent"/>: their fronts stand on a line through <paramref name="line"/>
        /// (in the world) and look <paramref name="facing"/>, from one place <paramref name="along"/> it to another. The same seed builds the same houses.
        /// </summary>
        /// <param name="near">Near enough to be seen whole: doors, and timbers and windows on every storey.</param>
        /// <param name="lanterns">How bright the lanterns on them are, 1 = as in the house's own street; 0 = there are none.</param>
        public static Transform Houses(Transform parent, ArenaMaterials m, CityConfig c, PropModels props, int seed, Vector3 line, Vector3 facing, Vector3 along,
            float from, float to, float depth, bool near, float lanterns = 0f)
        {
            if (c == null || !c.Build || m.LimePlaster == null) return null;
            var row = new GameObject("Houses").transform;
            row.SetParent(parent, false);
            row.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var k = new Kit { Parent = row, M = m, C = c, Rng = new System.Random(seed), Props = props, Lights = int.MaxValue / 2 };   // none of their lanterns throws shadows
            Row(k, line, facing, along, from, to, null, lanterns, near, depth);
            foreach (Transform part in row.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = true;
            return row;
        }

        /// <summary>Builds another of the city's churches under <paramref name="parent"/>, its door at <paramref name="at"/> (in the world), turned to where it is <paramref name="facing"/>.</summary>
        public static Transform Church(Transform parent, ArenaMaterials m, CityConfig c, Vector3 at, Vector3 facing)
        {
            var holder = new GameObject("Church").transform;
            holder.SetParent(parent, false);
            Church(new Kit { Parent = holder, M = m, C = c, Rng = new System.Random(c.Seed) }, at, facing);
            return holder;
        }

        private static Quaternion Turn(Vector3 along) => Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up);

        private static bool InAnyRoom(ManorConfig layout, Vector3 p, string except, float pad = 0f)
        {
            foreach (ManorRoom r in layout.Rooms)
            {
                if (r.Name == except) continue;
                if (Mathf.Abs(p.x - r.Center.x) <= r.Size.x * 0.5f + pad && Mathf.Abs(p.z - r.Center.y) <= r.Size.y * 0.5f + pad) return true;
            }
            return false;
        }

        // The yard's outer walls (open yard one side, nothing the other) come down to yard height in old
        // stone; the street wall is split round the gate.
        private static void ShapeYardWalls(Transform structure, ManorConfig layout, AtmosphereConfig a, ManorRoom yard, CityConfig c,
            ArenaMaterials m, Vector3 gate, Vector3 along, float t)
        {
            var walls = new List<Transform>();
            foreach (Transform child in structure)
                if (child.name.StartsWith("Wall")) walls.Add(child);
            float h = c.YardWallHeight;
            foreach (Transform w in walls)
            {
                Vector3 s = w.localScale, p = w.position;
                bool alongZ = s.z > s.x;
                Vector3 across = alongZ ? Vector3.right : Vector3.forward;
                Vector3 one = p + across * t, other = p - across * t;
                bool yardOne = InRoom(yard, one), yardOther = InRoom(yard, other);
                bool outOne = !InAnyRoom(layout, one, null), outOther = !InAnyRoom(layout, other, null);
                if (!((yardOne && outOther) || (yardOther && outOne))) continue;
                w.localScale = new Vector3(s.x, h, s.z);
                w.position = new Vector3(p.x, h * 0.5f, p.z);
                Renderer rend = w.GetComponent<Renderer>();
                if (rend != null && m.OuterStone != null) rend.sharedMaterial = m.OuterStone;

                // The gate goes through the wall that holds the gate point.
                Vector3 d = gate - p;
                float len = alongZ ? s.z : s.x;
                float at = Vector3.Dot(d, alongZ ? Vector3.forward : Vector3.right);
                if (Mathf.Abs(Vector3.Dot(d, across)) > t || Mathf.Abs(at) > len * 0.5f) continue;
                Vector3 axis = alongZ ? Vector3.forward : Vector3.right;
                float from = -len * 0.5f, to = len * 0.5f, g0 = at - c.GateWidth * 0.5f, g1 = at + c.GateWidth * 0.5f;
                Vector3 Size(float l, float hh) => alongZ ? new Vector3(s.x, hh, l) : new Vector3(l, hh, s.z);
                // Reuse this wall as the left part; add the right part and the arch over the gate.
                w.localScale = Size(g0 - from, h);
                w.position = new Vector3(p.x, h * 0.5f, p.z) + axis * ((from + g0) * 0.5f);
                Transform right = ArenaBuilder.Primitive(PrimitiveType.Cube, w.name + "_Right", structure, Vector3.zero, Size(to - g1, h),
                    m.OuterStone ?? m.Wall, true).transform;
                right.position = new Vector3(p.x, h * 0.5f, p.z) + axis * ((g1 + to) * 0.5f);
                Transform head = ArenaBuilder.Primitive(PrimitiveType.Cube, w.name + "_GateHead", structure, Vector3.zero,
                    Size(c.GateWidth, Mathf.Max(0.3f, h - c.GateHeight) + 0.6f), m.OuterStone ?? m.Wall, true).transform;
                head.position = new Vector3(p.x, c.GateHeight + (Mathf.Max(0.3f, h - c.GateHeight) + 0.6f) * 0.5f, p.z) + axis * at;
            }
        }

        private static bool InRoom(ManorRoom r, Vector3 p) =>
            Mathf.Abs(p.x - r.Center.x) <= r.Size.x * 0.5f && Mathf.Abs(p.z - r.Center.y) <= r.Size.y * 0.5f;

        // Iron bars across the gate, an invisible wall behind them, and a timber lintel.
        private static void BuildGate(Transform parent, Kit k, Vector3 gate, Vector3 along, Vector3 outward, float t)
        {
            CityConfig c = k.C;
            var holder = new GameObject("YardGate").transform;
            holder.SetParent(parent, false);
            holder.SetPositionAndRotation(new Vector3(gate.x, 0f, gate.z), Turn(along));
            Material iron = k.M.Iron ?? k.M.Sword;
            ExitIron.Gate(holder, c.GateWidth * 0.5f, iron, c.GateHeight);
            GameObject block = ArenaBuilder.Primitive(PrimitiveType.Cube, "GateBlock", holder, new Vector3(0f, c.GateHeight * 0.5f, 0f),
                new Vector3(c.GateWidth, c.GateHeight, 0.2f), iron, true);
            block.GetComponent<Renderer>().enabled = false;
            block.transform.localPosition = new Vector3(0f, c.GateHeight * 0.5f, 0f);
            block.transform.localRotation = Quaternion.identity;

            // A lantern each side of the gate on the street face of the wall (+z into the wall).
            var face = new GameObject("GateLanterns").transform;
            face.SetParent(parent, false);
            face.SetPositionAndRotation(new Vector3(gate.x, 0f, gate.z), Quaternion.LookRotation(-outward, Vector3.up));
            foreach (float side in new[] { -1f, 1f })
                Lantern(k, face, new Vector3(side * (c.GateWidth * 0.5f + 0.7f), c.GateHeight * 0.8f + LanternTall, -t * 0.5f), LanternLightAhead);
        }

        // A run of terraced houses along a line, fronts on the line, facing <paramref name="facing"/>.
        private static void Row(Kit k, Vector3 line, Vector3 facing, Vector3 along, float from, float to, ManorConfig layout,
            float lanterns, bool front, float? depth = null)
        {
            CityConfig c = k.C;
            float deep = depth ?? c.HouseDepth;
            float x = from, nextLantern = from + c.LanternSpacing * 0.5f;
            while (x < to - 2f)
            {
                float w = Mathf.Min(k.Next(c.HouseWidth.x, c.HouseWidth.y), to - x);
                if (w < 3f) break;
                Vector3 frontCentre = line + along * (x + w * 0.5f);
                Vector3 inward = -facing;
                // Skip a house that would stand in the manor (or its yard).
                bool clash = false;
                for (float u = -0.5f; layout != null && u <= 0.5f && !clash; u += 0.25f)
                    for (float v = 0.1f; v <= 1f && !clash; v += 0.3f)
                        clash = InAnyRoom(layout, frontCentre + along * (u * w) + inward * (v * deep), null, 0.6f);
                if (!clash)
                {
                    bool lantern = lanterns > 0f && x + w * 0.5f >= nextLantern;
                    House(k, frontCentre, inward, w, deep, front, lantern ? lanterns : 0f);
                    if (lantern) nextLantern += c.LanternSpacing;
                }
                x += w;
            }
        }

        // One jettied, timber-framed house. Local frame: x along the street, +z into the house, front at z = 0.
        private static void House(Kit k, Vector3 frontCentre, Vector3 inward, float w, float depth, bool detailed, float lantern)
        {
            CityConfig c = k.C;
            ArenaMaterials m = k.M;
            var h = new GameObject("House").transform;
            h.SetParent(k.Parent, false);
            h.SetPositionAndRotation(frontCentre, Quaternion.LookRotation(inward, Vector3.up));
            int uppers = k.Rng.Next(c.UpperStoreys.x, c.UpperStoreys.y + 1);
            float sh = c.StoreyHeight * k.Next(0.95f, 1.08f);
            bool stoneGround = k.Chance(0.5f);
            Timbers.Wood timber = Timbers.Frames(m);

            // Ground floor.
            Local("Ground", h, new Vector3(0f, sh * 0.5f, depth * 0.5f), new Vector3(w, sh, depth), stoneGround ? m.OuterStone ?? m.LimePlaster : m.LimePlaster);
            if (detailed)
            {
                float door = k.Next(-w * 0.3f, w * 0.3f);
                Local("Door", h, new Vector3(door, 1.05f, -0.04f), new Vector3(1.1f, 2.1f, 0.1f), m.Planks ?? timber.Up);
                Local("DoorHead", h, new Vector3(door, 2.2f, -(Proud + Apart) * 0.5f), new Vector3(1.54f, 0.2f, Proud + Apart), timber);
                Local("DoorJambL", h, new Vector3(door - DoorJamb, 1.1f, -Proud * 0.5f), new Vector3(Post, 2.2f, Proud), timber);
                Local("DoorJambR", h, new Vector3(door + DoorJamb, 1.1f, -Proud * 0.5f), new Vector3(Post, 2.2f, Proud), timber);
                var openings = new List<Opening> { new Opening(door - DoorJamb - 0.15f, door + DoorJamb + 0.15f, 0f, DoorHead) };
                float win = door > 0f ? door - 2.1f : door + 2.1f;
                if (Mathf.Abs(win) < w * 0.5f - 0.7f) openings.Add(Window(k, h, w, win, 0.95f, 0f, true, sh - 0.2f, framed: !stoneGround));
                if (!stoneGround) Frame(k, h, w, 0f, sh, 0f, openings, door);
            }

            // Upper storeys, each jutting out over the one below.
            float top = sh, front = 0f;
            for (int s = 0; s < uppers; s++)
            {
                front -= c.Jetty;
                Local("Storey" + s, h, new Vector3(0f, top + sh * 0.5f, (front + depth) * 0.5f), new Vector3(w, sh, depth - front), m.LimePlaster);
                Local("Bressumer" + s, h, new Vector3(0f, top + 0.12f, front - Proud * 0.5f), new Vector3(w + 0.02f, 0.26f, Proud + 0.06f), timber);
                if (detailed || s == uppers - 1)
                {
                    var openings = new List<Opening>();
                    int windows = Mathf.Max(1, Mathf.FloorToInt(w / 2.4f));
                    for (int i = 0; i < windows; i++)
                        openings.Add(Window(k, h, w, (i + 0.5f) / windows * w - w * 0.5f, top + 1.0f, front, false, top + sh - 0.2f, framed: true));
                    Frame(k, h, w, top, sh, front, openings);
                }
                top += sh;
            }

            // Roof: eaves to the street, or now and then a gable to it.
            Material roof = k.Chance(c.Thatched) ? m.Thatch ?? m.Slate ?? m.Roof : m.Slate ?? m.Roof;
            bool gableFront = k.Chance(0.4f);
            float span = gableFront ? w : depth - front;
            float rise = span * 0.5f * Mathf.Tan(c.RoofPitch * Mathf.Deg2Rad);
            Vector3 centre = new Vector3(0f, top, (front + depth) * 0.5f);
            Roof(k, h, centre, gableFront ? w : depth - front, gableFront ? depth - front : w, rise, gableFront, roof, timber);
            if (k.Chance(0.7f))
            {
                float cx = k.Next(-w * 0.3f, w * 0.3f), cz = (front + depth) * 0.5f + k.Next(0.5f, 1.5f);
                Local("Chimney", h, new Vector3(cx, top + rise * 0.6f, cz), new Vector3(0.7f, rise * 1.2f + 1.2f, 0.7f), m.OuterStone ?? m.LimePlaster);
            }

            // It hangs from the timber that carries the storey above: the plate of its hook is on the middle of that.
            float beam = c.Jetty + Proud + 0.03f;
            if (lantern > 0f) Lantern(k, h, new Vector3(w * 0.5f - 0.3f, sh + 0.12f + (ExitIron.HookDown - ExitIron.HookUp) * 0.5f, -beam), LanternLightAhead - beam, lantern);
        }

        // Posts, rails and corner braces on a storey's front. They leave room for its windows and for a door, whose middle is at doorAt.
        private static void Frame(Kit k, Transform h, float w, float bottom, float height, float front, List<Opening> openings, float? doorAt = null, float railAt = 0.9f)
        {
            Timbers.Wood timber = Timbers.Frames(k.M);
            float z = front - Proud * 0.5f;
            int bays = Mathf.Max(2, Mathf.RoundToInt(w / 1.2f));
            void Stud(float x, float from, float to)
            {
                if (to - from > 0.12f) Local("Post", h, new Vector3(x, (from + to) * 0.5f, z), new Vector3(Post, to - from, Proud), timber);
            }
            for (int i = 0; i <= bays; i++)
            {
                float x = Mathf.Lerp(-w * 0.5f + Post * 0.5f, w * 0.5f - Post * 0.5f, i / (float)bays), from = bottom - Into, to = bottom + height + Into;
                // Where a window or the door is, there is no room for a post: what is left of it stands under the sill and on the lintel.
                foreach (Opening o in openings)
                {
                    if (x + Post * 0.5f <= o.Left + Casing || x - Post * 0.5f >= o.Right - Casing) continue;
                    Stud(x, from, o.Bottom + Casing * 0.5f);
                    from = o.Top - Casing * 0.5f;
                }
                Stud(x, from, to);
            }
            void Level(string name, float y, float high, float from, float to)
            {
                const float Deep = Proud - Apart;
                if (to - from > 0.05f) Local(name, h, new Vector3((from + to) * 0.5f, bottom + y, front - Deep * 0.5f), new Vector3(to - from, high, Deep), timber);
            }
            float left = -w * 0.5f + Apart, right = w * 0.5f - Apart;
            foreach ((string name, float y, float high) in new[] { ("Sill", 0.1f, 0.2f), ("Rail", railAt, 0.16f) })
                if (!doorAt.HasValue) Level(name, y, high, left, right);
                else
                {
                    Level(name, y, high, left, doorAt.Value - DoorJamb);
                    Level(name, y, high, doorAt.Value + DoorJamb, right);
                }
            Level("Plate", height - 0.1f, 0.2f, left, right);
            // A brace in each end bay, from the foot of the corner post up to the head of the next: from the middle of the one to the
            // middle of the other, or its foot would stick out past the corner. Where something is in its way there is a shorter one
            // from the corner post down to the sill, the longest that has room; or none.
            float bay = (w - Post) / bays;
            var braces = new[] { (at: 0.15f, along: 1f, to: height - 0.15f), (height * 0.62f, 1f, 0.15f), (height * 0.5f, 0.88f, 0.15f), (height * 0.4f, 0.75f, 0.15f) };
            for (int end = -1; end <= 1; end += 2)
                foreach ((float at, float along, float to) in braces)
                {
                    float corner = end * (w * 0.5f - Post * 0.5f);
                    Vector2 a = new Vector2(corner, bottom + at), b = new Vector2(corner - end * bay * along, bottom + to);
                    if (end > 0) (a, b) = (b, a);   // from left to right
                    if (InTheWay(openings, a, b)) continue;
                    Vector2 middle = (a + b) * 0.5f, way = b - a;
                    var brace = Local("Brace", h, new Vector3(middle.x, middle.y, z - 0.01f), new Vector3(way.magnitude, BraceWide, Proud), timber);
                    brace.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                    Timbers.Lay(brace, timber);   // now that it slants
                    break;
                }
        }

        // Whether a brace from one place on a front to another would run across an opening. It may touch the timbers round it, which stand out further.
        private static bool InTheWay(List<Opening> openings, Vector2 a, Vector2 b)
        {
            const float play = 0.04f;
            Vector2 aside = Vector2.Perpendicular((b - a).normalized) * (BraceWide * 0.5f);
            for (int i = 0; i <= 40; i++)
                for (int side = -1; side <= 1; side++)
                {
                    Vector2 p = Vector2.Lerp(a, b, i / 40f) + aside * side;
                    foreach (Opening o in openings)
                        if (p.x > o.Left + play && p.x < o.Right - play && p.y > o.Bottom + play && p.y < o.Top - play) return true;
                }
            return false;
        }

        // A small leaded window on a front "w" wide: a frame, a mullion, glass lit warm from inside or dark. The timber above it starts at
        // "under"; "framed" says that there are posts on this front. Returns the room it takes.
        private static Opening Window(Kit k, Transform h, float w, float x, float sill, float front, bool ground, float under, bool framed)
        {
            Timbers.Wood timber = Timbers.Frames(k.M);
            float ww = ground ? 0.9f : k.Next(0.7f, 1.0f), wh = ground ? 0.9f : k.Next(1.0f, 1.3f);
            bool lit = k.Chance(k.C.LitWindows);
            Material glass = lit ? k.M.WindowLit : k.M.WindowDark;
            // Its frame reaches up into that timber rather than leave a crack under it.
            if (Mathf.Abs(under - (sill + wh + Casing)) < Crack) wh = under + Into - Casing - sill;
            // A part of the frame, from the wall out to this many times as far as the posts.
            void Part(string name, float at, float y, float wide, float high, float posts) =>
                Local(name, h, new Vector3(at, y, front - Proud * posts * 0.5f), new Vector3(wide, high, Proud * posts), timber);
            Local("Glass", h, new Vector3(x, sill + wh * 0.5f, front - 0.02f), new Vector3(ww, wh, 0.04f), glass ?? timber.Up);
            Part("WinTop", x, sill + wh + Casing * 0.5f, ww + Casing * 2f, Casing, 1.7f);
            Part("WinSill", x, sill - Casing * 0.5f, ww + Casing * 2f + 0.05f, Casing, 1.8f);
            Part("WinL", x - (ww + Casing) * 0.5f, sill + wh * 0.5f, Casing, wh, 1.7f);
            Part("WinR", x + (ww + Casing) * 0.5f, sill + wh * 0.5f, Casing, wh, 1.7f);
            Part("Mullion", x, sill + wh * 0.5f, 0.05f, wh, 1.4f);
            if (!lit && k.Chance(0.5f) && k.M.Planks != null)
            {
                // Shutters, one each side, hung from the window's frame and swung open: flat against the wall, or before its posts. One that
                // would reach round the house's corner is left out.
                float wide = ww * 0.5f, from = ww * 0.5f + Casing - Into, lies = front - (framed ? Proud + Apart : 0f);
                foreach (float side in new[] { -1f, 1f })
                    if (Mathf.Abs(x + side * (from + wide)) < w * 0.5f)
                        Local("Shutter", h, new Vector3(x + side * (from + wide * 0.5f), sill + wh * 0.5f, lies - 0.0225f), new Vector3(wide, wh, 0.045f), k.M.Planks);
            }
            return new Opening(x - ww * 0.5f - Casing, x + ww * 0.5f + Casing, sill - Casing, sill + wh + Casing);
        }

        /// <summary>
        /// A pitched roof over a <paramref name="span"/> by <paramref name="length"/> box top at
        /// <paramref name="centre"/>: two slabs meeting at a ridge, gable ends filled in.
        /// <paramref name="ridgeAlongZ"/> runs the ridge along the local z axis. <paramref name="over"/> says how far each slope
        /// comes down past the wall, by the way it faces; without it both do as far as the city's eaves.
        /// </summary>
        private static void Roof(Kit k, Transform h, Vector3 centre, float span, float length, float rise, bool ridgeAlongZ,
            Material roof, Timbers.Wood timber, System.Func<Vector3, float> over = null)
        {
            float half = span * 0.5f, slope = Mathf.Sqrt(half * half + rise * rise);
            float pitch = Mathf.Atan2(rise, half) * Mathf.Rad2Deg;
            var holder = new GameObject("Roof").transform;
            holder.SetParent(h, false);
            holder.localPosition = centre;
            holder.localRotation = ridgeAlongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            // In the holder: ridge along x, slopes down to -z and +z.
            for (int sideSign = -1; sideSign <= 1; sideSign += 2)
            {
                float eaves = over != null ? over(holder.localRotation * new Vector3(0f, 0f, sideSign)) : k.C.Eaves;
                Vector3 eave = new Vector3(0f, 0f, sideSign * half), ridge = new Vector3(0f, rise, 0f);
                Vector3 down = (eave - ridge).normalized;
                Vector3 mid = (eave + ridge) * 0.5f + down * (eaves * 0.5f);
                Vector3 normal = Vector3.Cross(down, Vector3.right * sideSign).normalized;
                if (normal.y < 0f) normal = -normal;
                var slab = Local("Slope", holder, mid + normal * 0.08f, new Vector3(length + 0.4f, 0.16f, slope + eaves), roof);
                slab.localRotation = Quaternion.LookRotation(down, normal);
            }
            // Gable ends: plaster triangles under the roof.
            Mesh tri = Triangle(span, rise, 0.2f);
            for (int end = -1; end <= 1; end += 2)
            {
                var g = new GameObject("Gable").transform;
                g.SetParent(holder, false);
                g.localPosition = new Vector3(end * (length * 0.5f - 0.1f), 0f, 0f);
                g.localRotation = Quaternion.Euler(0f, 90f, 0f);
                g.gameObject.AddComponent<MeshFilter>().sharedMesh = tri;
                g.gameObject.AddComponent<MeshRenderer>().sharedMaterial = k.M.LimePlaster;
            }
            Local("Ridge", holder, new Vector3(0f, rise + 0.12f, 0f), new Vector3(length + 0.5f, 0.2f, 0.25f), timber);
        }

        private static readonly Dictionary<(float, float, float), Mesh> Triangles = new Dictionary<(float, float, float), Mesh>();

        // A triangular slab, base <paramref name="width"/> on the ground, apex <paramref name="height"/> up, centred on z.
        private static Mesh Triangle(float width, float height, float thickness)
        {
            var key = (Mathf.Round(width * 10f), Mathf.Round(height * 10f), thickness);
            if (Triangles.TryGetValue(key, out Mesh cached) && cached != null) return cached;
            float x = width * 0.5f, z = thickness * 0.5f;
            Vector3 a = new Vector3(-x, 0f, -z), b = new Vector3(x, 0f, -z), c = new Vector3(0f, height, -z);
            Vector3 a2 = new Vector3(-x, 0f, z), b2 = new Vector3(x, 0f, z), c2 = new Vector3(0f, height, z);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Face(params Vector3[] q)
            {
                int o = verts.Count;
                verts.AddRange(q);
                for (int i = 1; i < q.Length - 1; i++) { tris.Add(o); tris.Add(o + i); tris.Add(o + i + 1); }
            }
            Face(a, c, b);          // front
            Face(a2, b2, c2);       // back
            Face(a, a2, c2, c);     // left slope
            Face(b, c, c2, b2);     // right slope
            Face(a, b, b2, a2);     // bottom
            var mesh = new Mesh { name = $"Gable_{width:0.0}x{height:0.0}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Triangles[key] = mesh;
            return mesh;
        }

        // How tall a lantern is with its handle up, and how far from the wall it hangs, metres.
        private const float LanternTall = 0.45f, LanternReach = 0.24f;
        // How far out from the wall a lantern's light stands over the street, and how wide it is (its radius), metres: right
        // at the lantern and as small as a flame, it burned the wall behind it white.
        private const float LanternLightAhead = 0.95f, LanternLightRadius = 0.5f;

        // An iron hook, a lantern on it and its light. "wall" is the place on the wall (which lies +z of it) as high as the lantern's top.
        private static void Lantern(Kit k, Transform h, Vector3 wall, float ahead, float brightness = 1f)
        {
            var holder = new GameObject("StreetLantern").transform;
            holder.SetParent(h, false);
            holder.localPosition = wall + new Vector3(0f, -LanternTall, -LanternReach);
            if (k.Props != null && k.Props.Lantern != null)
                ManorLighting.PlaceLantern(holder, k.Props, LanternTall, 0f, k.M.Flame);
            else
                Local("Glow", holder, new Vector3(0f, LanternTall * 0.4f, 0f), new Vector3(0.2f, 0.3f, 0.2f), k.M.WindowLit ?? k.M.Flame);
            ExitIron.LanternHook(holder, new Vector3(0f, LanternTall, 0f), LanternReach, k.M.Iron ?? k.M.Sword);
            var lightGo = new GameObject("LanternLight");
            lightGo.transform.SetParent(holder, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.05f, LanternReach - ahead);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = k.C.LanternColor;
            light.range = k.C.LanternRange;
            light.shadows = k.Lights++ < 2 ? LightShadows.Soft : LightShadows.None;
            light.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
            light.intensity = k.C.LanternLumens * brightness;
            var hd = lightGo.TryGetComponent(out HDAdditionalLightData existing) ? existing : lightGo.AddComponent<HDAdditionalLightData>();
            hd.volumetricDimmer = 0.4f;
            hd.lightlayersMask = FireHolder.RoomLight(FireHolder.Kind.SmallFire);
            FireHolder.Widen(hd, LanternLightRadius);
            hd.SetShadowResolutionOverride(false);   // as large as the quality level makes the least of its shadows
        }

        // A stone church: nave with a slate roof, a tower and a spire, its door toward the street.
        private static void Church(Kit k, Vector3 at, Vector3 facing)
        {
            ArenaMaterials m = k.M;
            CityConfig c = k.C;
            var h = new GameObject("Church").transform;
            h.SetParent(k.Parent, false);
            h.SetPositionAndRotation(at, Quaternion.LookRotation(-facing, Vector3.up));
            Material stone = m.OuterStone ?? m.LimePlaster;
            Timbers.Wood timber = Timbers.Frames(m);
            const float NaveW = 11f, NaveL = 26f, NaveH = 11f, Tower = 7f;
            Local("Nave", h, new Vector3(0f, NaveH * 0.5f, Tower + NaveL * 0.5f), new Vector3(NaveW, NaveH, NaveL), stone);
            Roof(k, h, new Vector3(0f, NaveH, Tower + NaveL * 0.5f), NaveW, NaveL, NaveW * 0.5f * Mathf.Tan(55f * Mathf.Deg2Rad), true, m.Slate ?? m.Roof, timber);
            Local("Tower", h, new Vector3(0f, c.TowerHeight * 0.5f, Tower * 0.5f), new Vector3(Tower, c.TowerHeight, Tower), stone);
            for (int side = 0; side < 4; side++)
            {
                Quaternion q = Quaternion.Euler(0f, side * 90f, 0f);
                var belfry = Local("Belfry", h, new Vector3(0f, c.TowerHeight - 3f, Tower * 0.5f) + q * new Vector3(0f, 0f, -Tower * 0.5f - 0.01f),
                    new Vector3(1.4f, 2.6f, 0.05f), m.WindowDark ?? timber.Up);
                belfry.localRotation = q;
            }
            var spire = new GameObject("Spire").transform;
            spire.SetParent(h, false);
            spire.localPosition = new Vector3(0f, c.TowerHeight, Tower * 0.5f);
            spire.gameObject.AddComponent<MeshFilter>().sharedMesh = Pyramid(Tower + 0.6f, c.SpireHeight);
            spire.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m.Slate ?? m.Roof;
            Local("Door", h, new Vector3(0f, 1.8f, -0.03f), new Vector3(2f, 3.6f, 0.1f), m.Planks ?? timber.Up);
        }

        private static Mesh _pyramid;

        private static Mesh Pyramid(float baseSize, float height)
        {
            if (_pyramid != null) return _pyramid;
            float s = baseSize * 0.5f;
            Vector3 top = new Vector3(0f, height, 0f);
            Vector3[] b = { new Vector3(-s, 0f, -s), new Vector3(s, 0f, -s), new Vector3(s, 0f, s), new Vector3(-s, 0f, s) };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                int o = verts.Count;
                verts.Add(b[i]); verts.Add(top); verts.Add(b[(i + 1) % 4]);
                tris.Add(o); tris.Add(o + 1); tris.Add(o + 2);
            }
            _pyramid = new Mesh { name = "Spire" };
            _pyramid.SetVertices(verts);
            _pyramid.SetTriangles(tris, 0);
            _pyramid.RecalculateNormals();
            _pyramid.RecalculateBounds();
            _pyramid.RecalculateTangents();
            return _pyramid;
        }

        // Slate roofs over the manor's roofed rooms, ridge along each room's longer side.
        private static void ManorRoofs(Kit k, ManorConfig layout, AtmosphereConfig a)
        {
            var parent = new GameObject("ManorRoofs").transform;
            parent.SetParent(k.Parent, false);
            float t = layout.WallThickness;
            Timbers.Wood timber = Timbers.Frames(k.M);
            foreach (ManorRoom r in layout.Rooms)
            {
                if (System.Array.IndexOf(a.OpenRooms, r.Name) >= 0) continue;
                var h = new GameObject("Roof_" + r.Name).transform;
                h.SetParent(parent, false);
                h.position = new Vector3(r.Center.x, 0f, r.Center.y);
                bool alongZ = r.Size.y > r.Size.x;
                float span = (alongZ ? r.Size.x : r.Size.y) + t, length = (alongZ ? r.Size.y : r.Size.x) + t;
                float rise = span * 0.5f * Mathf.Tan(k.C.RoofPitch * Mathf.Deg2Rad);
                // Raised clear of the vaults and coffers inside, on a band of wall.
                float eave = layout.WallHeight + 2.2f;
                Band(k, h, new Vector2(r.Size.x + t, r.Size.y + t), t, layout.WallHeight, eave);
                // Where another roofed room adjoins, the slates end over the middle of the wall between the two: further down they
                // came through that room's vault.
                float toMiddle = -t * 0.5f / Mathf.Cos(k.C.RoofPitch * Mathf.Deg2Rad);
                Roof(k, h, new Vector3(0f, eave, 0f), span, length, rise, alongZ, k.M.Slate ?? k.M.Roof, timber,
                    way => ManorBuilder.Beyond(layout, r, new Vector2(Mathf.Round(way.x), Mathf.Round(way.z)), p => ManorBuilder.IsRoofed(layout, a, p)) ? toMiddle : k.C.Eaves);
                YardFront(k, layout, a, r, h);
            }
        }

        // More wall on top of a room's walls, and nothing over the room itself: one block over all of it hid the vaults and the
        // coffers behind its flat underside. Its inner faces lie further in than the old roof's (see ManorCeilings), out of the ceiling's sight.
        private static void Band(Kit k, Transform h, Vector2 outer, float t, float bottom, float top)
        {
            float thick = t - ManorCeilings.RoofInset * 2f, y = (bottom + top) * 0.5f, high = top - bottom;
            for (int end = -1; end <= 1; end += 2)
            {
                Local("Band", h, new Vector3(0f, y, end * (outer.y - thick) * 0.5f), new Vector3(outer.x, high, thick), k.M.LimePlaster);
                Local("Band", h, new Vector3(end * (outer.x - thick) * 0.5f, y, 0f), new Vector3(thick, high, outer.y - thick * 2f), k.M.LimePlaster);
            }
        }

        // The band's faces that look down into the yard read as the house's upper storey: framed, with windows.
        private static void YardFront(Kit k, ManorConfig layout, AtmosphereConfig a, ManorRoom r, Transform h)
        {
            float t = layout.WallThickness, bottom = layout.WallHeight, height = 2.2f;
            var centre = new Vector3(r.Center.x, 0f, r.Center.y);
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                Vector3 outward = turn * Vector3.forward, along = turn * Vector3.right;
                bool northSouth = side % 2 == 0;
                float half = (northSouth ? r.Size.x : r.Size.y) * 0.5f;
                Vector3 edge = centre + outward * ((northSouth ? r.Size.y : r.Size.x) * 0.5f);
                float lo = float.MaxValue, hi = float.MinValue;
                for (float x = -half + 0.125f; x < half; x += 0.25f)
                {
                    Vector3 p = edge + along * x + outward * (t + 0.3f);
                    foreach (ManorRoom o in layout.Rooms)
                        if (System.Array.IndexOf(a.OpenRooms, o.Name) >= 0
                            && Mathf.Abs(p.x - o.Center.x) <= o.Size.x * 0.5f && Mathf.Abs(p.z - o.Center.y) <= o.Size.y * 0.5f)
                        {
                            lo = Mathf.Min(lo, x - 0.125f);
                            hi = Mathf.Max(hi, x + 0.125f);
                        }
                }
                if (hi - lo < 2f) continue;
                // +z into the house, the band's face at z = -t/2.
                var face = new GameObject("YardFront_" + side).transform;
                face.SetParent(h, false);
                face.SetPositionAndRotation(edge + along * ((lo + hi) * 0.5f), Quaternion.LookRotation(-outward, Vector3.up));
                float w = hi - lo, front = -t * 0.5f;
                var openings = new List<Opening>();
                int windows = Mathf.Max(1, Mathf.FloorToInt(w / 3.5f));
                for (int i = 0; i < windows; i++)
                    openings.Add(Window(k, face, w, Mathf.Lerp(-w * 0.5f, w * 0.5f, (i + 0.5f) / windows), bottom + 0.6f, front, false, bottom + height - 0.2f, framed: true));
                Frame(k, face, w, bottom, height, front, openings, railAt: 0.42f);   // right under the windows
            }
        }

        private static Transform Local(string name, Transform parent, Vector3 localPosition, Vector3 size, Timbers.Wood wood) =>
            Timbers.Make(name, parent, localPosition, size, wood);

        private static Transform Local(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject go = ArenaBuilder.Primitive(PrimitiveType.Cube, name, parent, Vector3.zero, size, material, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            return go.transform;
        }

        private static Transform Box(string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 size, Material material)
        {
            GameObject go = ArenaBuilder.Primitive(PrimitiveType.Cube, name, parent, Vector3.zero, size, material, false);
            go.transform.SetPositionAndRotation(position, rotation);
            return go.transform;
        }
    }
}
