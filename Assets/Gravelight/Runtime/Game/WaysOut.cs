using System;
using System.Collections.Generic;
using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Game
{
    /// <summary>
    /// What lies behind the gates of a map. There was nothing: whoever came to one under the ground looked into the dark that the
    /// whole map hangs in, and through one of them saw the vaults of other rooms stand in it like lanterns; those of the manor
    /// looked out on bare hills (found by playing raids through, 2026-12-26). Now each is what it is called: a cellar with a
    /// ladder to a hatch, a stair with half a vault on it, a drain, steps to a door; and for the manor a lane, a passage, a
    /// churchyard and a terrace (in WaysOutside.cs). Looks only: a raider is away before setting foot in them, and what one
    /// bumps into is still the gate.
    /// </summary>
    public static partial class WaysOut
    {
        /// <summary>The group they stand in, under a map's root.</summary>
        public const string Group = "WaysOut";

        // The hole in the room's wall ends this far behind the gate; half its width, and its height, metres. What is built on there reaches this far past its edges.
        private const float Ends = 1f, HoleHalf = 2f, HoleHigh = 4f, Lap = 0.06f;
        // The stones round the mouth of a passage: how far they stand into it and before the wall, how much of their edge is off, and how far back they go.
        private const float Into = 0.02f, Proud = 0.07f, Cut = 0.045f, Back = 0.32f;
        // How deep an arch's stones are, and how long; how far the long and the short ones beside it reach, and how high they are.
        private const float ArchDeep = 0.34f, ArchStone = 0.3f, LongReach = 0.4f, ShortReach = 0.27f, JambStone = 0.38f;
        private const int Round = 28;   // a half circle has so many faces
        private const float Foot = -0.03f;   // the floor behind, under the edge of the room's
        private static readonly Color Moon = new Color(0.36f, 0.56f, 1f);

        // One of them while it is built. It is measured from the middle of its gate, at the floor: x to the right of whoever stands before it, y up, z on into it.
        private sealed class Site
        {
            public Transform Holder;
            public ArenaMaterials M;
            public PropModels Props;
            // The stone of the walls that run on from the gate, of those across the way, of vaults and floors; and that of arches and steps, which is laid on in metres of its own.
            public Material Along, Across, Vault, Floor, Dressed;
            public CityConfig City;
            // The hole in the wall that all this is seen through: how far behind the gate it ends, half its width, and its height.
            public float Hole = Ends, Half = HoleHalf, High = HoleHigh;
            // Walls and vaults of a passage begin a hair behind the wall's face: any nearer, they stand out before the bevelled edge of the stones round its mouth.
            public float Begin => Hole + 0.02f;
            private int _number;

            // A number for every run of stones, so that no two are alike.
            public int Next() => _number += 7;
        }

        /// <summary>
        /// Builds what lies behind each of a map's gates (<see cref="ManorConfig.WaysOut"/>). Returns the group; null when nothing does.
        /// </summary>
        public static Transform Build(Transform root, ManorConfig layout, ArenaMaterials m, PropModels props, CityConfig city = null)
        {
            if (layout.WaysOut == null || layout.WaysOut.Length == 0) return null;
            var group = new GameObject(Group).transform;
            group.SetParent(root, false);
            for (int i = 0; i < layout.Exits.Length && i < layout.WaysOut.Length; i++)
            {
                if (layout.WaysOut[i] == WayOut.None) continue;
                ManorOpening gate = layout.Exits[i];
                var at = new Vector3(gate.Position.x, 0f, gate.Position.y);
                float inward = ManorBuilder.InwardYaw(layout, gate.Position);
                if (layout.KitTiles != null && layout.KitTiles.Length > 0) Build(group, gate.Name, layout.WaysOut[i], at, inward, m, m.StoneOf(ManorBuilder.StoneAt(layout, at)), props);
                else if (m.StoneWall != null && m.DressedStone != null)
                    Build(group, gate.Name, layout.WaysOut[i], at, inward, m, new KitStone(m.StoneWall, m.StoneFloor, m.DressedStone), props, city,
                        new Vector3(layout.WidthOf(gate) * 0.5f, Mathf.Min(layout.DoorHeight, layout.WallHeight - 0.3f), layout.WallThickness * 0.5f));
            }
            if (Array.Exists(layout.WaysOut, IsOutdoors)) Skyline(group, layout, m);
            return group;
        }

        /// <summary>Builds one behind a gate that stands at <paramref name="at"/> and looks into its room by <paramref name="inward"/> degrees.</summary>
        /// <param name="hole">The hole in the wall there: half its width, its height, and how far behind the gate it ends. None = that of a room under the ground.</param>
        public static Transform Build(Transform parent, string name, WayOut kind, Vector3 at, float inward, ArenaMaterials m, KitStone stone, PropModels props = null, CityConfig city = null, Vector3? hole = null)
        {
            Transform holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, inward + 180f, 0f));
            bool pale = kind == WayOut.Steps || kind == WayOut.Hatch || kind == WayOut.Terrace || kind == WayOut.Churchyard;
            var s = new Site
            {
                Holder = holder, M = m, Props = props, Along = stone.WallThat(holder.right), Across = stone.WallThat(holder.forward), Vault = stone.Wall, Floor = stone.Floor,
                Dressed = pale && m.PaleDressedStone != null ? m.PaleDressedStone : m.DressedStone, City = city,
            };
            if (hole is Vector3 own) (s.Half, s.High, s.Hole) = (own.x, own.y, own.z);
            switch (kind)
            {
                case WayOut.Hatch: Hatch(s); break;
                case WayOut.FallenStair: FallenStair(s); break;
                case WayOut.Drain: Drain(s); break;
                case WayOut.Steps: BroadSteps(s); break;
                case WayOut.Lane: Lane(s); break;
                case WayOut.Tunnel: Tunnel(s); break;
                case WayOut.Churchyard: Churchyard(s); break;
                case WayOut.Terrace: Terrace(s); break;
            }
            return holder;
        }

        // ---------------------------------------------------------------- the four of them

        // A cellar of brick. In its vault is a hatch, and a ladder leans in it; the moon falls through onto the floor before the gate.
        private static void Hatch(Site s)
        {
            const float half = 1.5f, spring = 1.55f, end = 5.4f, side = 0.56f, near = 2.4f, far = 3.5f, lid = 3.5f;
            Mouth(s, half, spring);
            Floor(s, half, Ends - Lap, end);
            float edge = Mathf.Acos(side / half);
            float[] round = Join(Even(0f, edge, 9), Even(edge, Mathf.PI - edge, 10), Even(Mathf.PI - edge, Mathf.PI, 9));
            Passage(s, half, spring, null, new[] { s.Begin, near, far, end }, round, (a, z) => z > near && z < far && a > edge && a < Mathf.PI - edge);
            Closed(s, half, spring, 0f, end);
            Course(s, half, spring, 0f, Ends + Back - 0.02f, end);
            var ribs = new Masonry();
            foreach (float z in new[] { near - 0.34f, far + 0.42f }) Rib(ribs, s, half, spring, z);
            ribs.Put(s.Holder, "Ribs", s.Dressed, ShadowCastingMode.TwoSided);

            // The shaft, from the vault up to the hatch.
            var shaft = new Skin();
            float Over(float x) => spring + Mathf.Sqrt(half * half - x * x);
            foreach (float x in new[] { -side, side }) shaft.Flat(Vector3.left * Mathf.Sign(x), new Vector3(x, Over(x), near), new Vector3(x, lid, near), new Vector3(x, lid, far), new Vector3(x, Over(x), far));
            shaft.Put(s.Holder, "ShaftSides", s.Along);
            shaft = new Skin();
            float[] across = Even(-side, side, 10);
            for (int i = 0; i + 1 < across.Length; i++)
                foreach (float z in new[] { near, far })
                    shaft.Flat(z == near ? Vector3.forward : Vector3.back, new Vector3(across[i], Over(across[i]), z), new Vector3(across[i], lid, z), new Vector3(across[i + 1], lid, z), new Vector3(across[i + 1], Over(across[i + 1]), z));
            shaft.Put(s.Holder, "ShaftEnds", s.Across);

            // Its frame, and the leaf, thrown open to the left.
            const float thick = 0.14f;
            Beam(s, "CurbNear", new Vector3(-side - thick, lid + 0.05f, near - thick * 0.5f + 0.02f), new Vector3(side + thick, lid + 0.05f, near - thick * 0.5f + 0.02f), thick, thick);
            Beam(s, "CurbFar", new Vector3(-side - thick, lid + 0.05f, far + thick * 0.5f - 0.02f), new Vector3(side + thick, lid + 0.05f, far + thick * 0.5f - 0.02f), thick, thick);
            foreach (float x in new[] { -1f, 1f })
                Beam(s, "CurbSide", new Vector3(x * (side + thick * 0.5f - 0.02f), lid + 0.046f, near), new Vector3(x * (side + thick * 0.5f - 0.02f), lid + 0.046f, far), thick, thick);
            Vector3 hinge = new Vector3(-side - 0.03f, lid + 0.14f, 0f), up = new Vector3(-0.2f, 0.98f, 0f).normalized, off = new Vector3(up.y, -up.x, 0f);
            const int planks = 4;
            float plank = (far - near) / planks;
            for (int i = 0; i < planks; i++)
            {
                Vector3 foot = hinge + Vector3.forward * (near + plank * (i + 0.5f));
                Beam(s, "Leaf", foot, foot + up * (1.12f + 0.02f * (i % 2)), plank - 0.012f, 0.035f, Vector3.forward);
            }
            foreach (float high in new[] { 0.22f, 0.86f }) Beam(s, "Ledge", hinge + up * high + off * 0.035f + Vector3.forward * (near + 0.07f), hinge + up * high + off * 0.035f + Vector3.forward * (far - 0.07f), 0.11f, 0.035f, up);

            // The ladder leans against the far side of the frame, and stands out of it.
            Vector3 stands = new Vector3(0.02f, 0f, near - 0.08f), leans = new Vector3(0.02f, lid + 0.12f, far - 0.05f), way = (leans - stands).normalized;
            const float tall = 4.55f, apart = 0.21f, rung = 0.29f;
            foreach (float x in new[] { -apart, apart }) Beam(s, "Stile", stands + Vector3.right * x + Vector3.up * Foot, stands + Vector3.right * x + way * tall, 0.05f, 0.075f);
            for (float at = 0.3f; at < tall - 0.15f; at += rung)
            {
                float worn = 0.006f * Chance((int)(at * 100f), 3);
                Beam(s, "Rung", stands + way * at - Vector3.right * (apart + 0.035f), stands + way * (at + worn) + Vector3.right * (apart + 0.035f), 0.034f, 0.034f);
            }

            Sky(s, new Vector3(-1.5f, lid - 0.1f, near - 0.9f), new Vector3(1.5f, lid + 2.4f, far + 0.9f));
            Night(s, new Vector3(0.12f, lid + 3.1f, far + 0.35f), new Vector3(0f, lid, (near + far) * 0.5f - 0.05f), 5200f, 52f, 18f, 2.5f);
            Glimmer(s, new Vector3(0f, 0.55f, 2.1f), 520f, 4.5f, Moon);
        }

        // A stair that went up to a street. The vault over it came down, and lies on it; one could still squeeze by on the left, where the night comes in.
        private static void FallenStair(Site s)
        {
            const float half = 1.5f, spring = 1.8f, broken = 2.55f, end = 6.6f, first = 1.85f, high = 0.17f, deep = 0.3f;
            Mouth(s, half, spring);
            Floor(s, half, Ends - Lap, first + 0.1f);
            float Edge(float a, float z) => z < broken ? z : broken + 0.42f * (Chance(Mathf.RoundToInt(a * 9f), 11) - 0.5f) + 0.12f * (Chance(Mathf.RoundToInt(a * 40f), 12) - 0.5f);
            Passage(s, half, spring, null, new[] { s.Begin, broken }, Even(0f, Mathf.PI, Round), null, Edge);
            Course(s, half, spring, 0f, Ends + Back - 0.02f, broken - 0.35f);

            // What still stands of the walls beside it, and the torn edge of the vault, stones thick.
            var walls = new Skin();
            Masonry torn = new Masonry(), steps = new Masonry(), fallen = new Masonry();
            const float block = 0.34f, layer = 0.24f;
            foreach (float side in new[] { -1f, 1f })
            {
                float from = Edge(side < 0f ? 0f : Mathf.PI, broken);
                int own = side > 0f ? 21 : 22;
                for (int i = 0; from + i * block < end; i++)
                {
                    // It stands highest where the vault begins and is lower by a stone or two, now and then, on the way up.
                    float z = from + i * block, top = 4.85f - layer * Mathf.Round(i * 0.24f + 1.7f * Chance(i, own));
                    walls.Flat(Vector3.left * side, new Vector3(side * half, Foot, z), new Vector3(side * half, top, z), new Vector3(side * half, top, z + block), new Vector3(side * half, Foot, z + block));
                    // Stones that lie on top of it still, so that it has a thickness against the sky.
                    if (Chance(i, own + 2) < 0.75f)
                        Block(torn, new Vector3(side * (half + 0.11f), top - 0.03f, z + block * 0.5f), Quaternion.Euler(0f, 90f + 14f * (Chance(i, own + 4) - 0.5f), 3f * (Chance(i, own + 6) - 0.5f)), new Vector3(block * 1.04f, layer, 0.3f), s.Next(), 0.3f);
                }
            }
            walls.Put(s.Holder, "Sides", s.Along);
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.PI * (i + 0.5f) / 13f, back = Edge(a, broken);
                Vector3 outward = new Vector3(-Mathf.Cos(a), Mathf.Sin(a), 0f);
                float long_ = 0.2f + 0.24f * Chance(i, 31);
                Block(torn, new Vector3(0f, spring, back - 0.05f + long_ * 0.5f - 0.12f) + outward * (half + 0.13f), Quaternion.LookRotation(Vector3.forward, outward) * Quaternion.Euler(4f * (Chance(i, 32) - 0.5f), 7f * (Chance(i, 33) - 0.5f), 0f),
                    new Vector3(0.34f, 0.25f, long_), s.Next(), 0.5f);
            }
            torn.Put(s.Holder, "TornEdge", s.Dressed, ShadowCastingMode.TwoSided);
            Flight(steps, s, half, 0f, first, 13, high, deep);
            steps.Put(s.Holder, "Stair", s.Dressed);

            // The heap: earth and small stuff, and the vault's stones in it and on it.
            float Heap(float x, float z)
            {
                float over = Mathf.Max(0f, (z - first) / deep) * high, lies = Mathf.SmoothStep(0f, 1f, (z - 2.35f - 0.75f * (0.5f - x / (2f * half))) / 2.3f);
                float uneven = 0.32f * (Hills(x * 1.6f, z * 1.6f, 51) - 0.5f) + 0.1f * (Hills(x * 5f, z * 5f, 52) - 0.5f);
                return over - 0.26f + lies * (1.15f + 0.5f * (x / half) + uneven * 2f);
            }
            Mound(s, half, first + 0.4f, end, Heap);
            // Every fourth is a stone of the vault's face, the others rough ones out of the wall behind it; and small stuff all over.
            var rough = new Masonry();
            for (int i = 0; i < 300; i++)
            {
                bool small = i >= 84;
                float z = Mathf.Lerp(2.35f, end - 0.3f, Mathf.Pow(Chance(i, 41), 0.8f)), x = Mathf.Lerp(-half + 0.1f, half - 0.1f, Mathf.Pow(Chance(i, 42), z < 4.2f ? 0.55f : 0.9f));
                Vector3 size = small ? new Vector3(0.09f + 0.12f * Chance(i, 43), 0.05f + 0.07f * Chance(i, 44), 0.07f + 0.09f * Chance(i, 45)) : new Vector3(0.2f + 0.36f * Chance(i, 43), 0.13f + 0.17f * Chance(i, 44), 0.17f + 0.2f * Chance(i, 45));
                float step = Mathf.Floor((z - first) / deep), tread = (step + 1f) * high, lies = Heap(x, z) + size.y * (small ? 0.25f : 0.05f + 0.32f * Chance(i, 46));
                Quaternion turn = Quaternion.Euler(50f * (Chance(i, 47) - 0.5f) - 14f, 360f * Chance(i, 48), 46f * (Chance(i, 49) - 0.5f));
                if (tread > Heap(x, z) - 0.03f)
                {
                    // On a bare step a stone lies flat, along it and clear of its edge; and on the left there is room to put one's feet, and for a lantern.
                    if (x < -0.72f && z < 3f) continue;
                    size.z = Mathf.Min(size.z, deep * 0.8f);
                    (z, lies) = (first + step * deep + deep * 0.94f - size.z * 0.5f, tread + size.y * 0.44f);
                    turn = Quaternion.Euler(5f * (Chance(i, 47) - 0.5f), 34f * (Chance(i, 48) - 0.5f), 7f * (Chance(i, 49) - 0.5f));
                }
                Block(i % 4 == 0 ? fallen : rough, new Vector3(x, lies, z), turn, size, s.Next(), i % 4 == 0 ? 0.35f : 1f);
            }
            // A few rolled down as far as the gate.
            Block(fallen, new Vector3(0.95f, 0.1f, 1.62f), Quaternion.Euler(3f, 24f, -2f), new Vector3(0.42f, 0.24f, 0.28f), s.Next(), 0.4f);
            Block(rough, new Vector3(1.22f, 0.32f, 1.78f), Quaternion.Euler(18f, -40f, 9f), new Vector3(0.36f, 0.22f, 0.26f), s.Next(), 0.9f);
            Block(rough, new Vector3(0.42f, 0.07f, 1.42f), Quaternion.Euler(-4f, 71f, 5f), new Vector3(0.26f, 0.17f, 0.2f), s.Next(), 1f);
            Block(rough, new Vector3(-0.75f, 0.05f, 1.62f), Quaternion.Euler(2f, 12f, -7f), new Vector3(0.22f, 0.14f, 0.17f), s.Next(), 1f);
            for (int i = 0; i < 26; i++)
                Block(rough, new Vector3(Mathf.Lerp(-1.3f, 1.4f, Mathf.Pow(Chance(i, 61), 0.6f)), 0.01f, Mathf.Lerp(1.1f, 1.8f, Mathf.Pow(Chance(i, 62), 0.7f))), Quaternion.Euler(20f * (Chance(i, 63) - 0.5f), 360f * Chance(i, 64), 20f * (Chance(i, 65) - 0.5f)),
                    new Vector3(0.05f + 0.09f * Chance(i, 66), 0.03f + 0.05f * Chance(i, 67), 0.04f + 0.07f * Chance(i, 68)), s.Next(), 1f);
            fallen.Put(s.Holder, "Fallen", s.Dressed);
            rough.Put(s.Holder, "Rubble", s.Across);

            Sky(s, new Vector3(-half - 0.6f, 2.2f, broken - 0.9f), new Vector3(half + 0.6f, 6.4f, end + 0.5f));
            Night(s, new Vector3(-0.7f, 7.4f, end - 0.2f), new Vector3(-0.25f, 1.3f, 2.9f), 7000f, 46f, 18f, 1.5f);
            Glimmer(s, new Vector3(-0.3f, 1.9f, 2.5f), 520f, 4.5f, Moon);
        }

        // A drain as high as a man. The bars across it have been sawn through in the middle; at its far end the water runs out into the night.
        private static void Drain(Site s)
        {
            const float radius = 1.05f, middle = 0.82f, water = -0.07f, end = 7.4f;
            Pipe(s, radius, middle, end);
            float low = Mathf.Asin((middle - Foot) / radius), sweep = Mathf.PI + 2f * low;
            // A line round the drain, from the floor on the left over the top to the floor on the right.
            Func<float, Masonry.Place> About(float r, float z, Vector3 up) => Masonry.Arc(new Vector3(0f, middle, z), new Vector3(-Mathf.Cos(low), -Mathf.Sin(low), 0f), new Vector3(-Mathf.Sin(low), Mathf.Cos(low), 0f), r, up);
            var ring = new Masonry();
            float inner = radius - Into, length = inner * sweep;
            ring.Run(About(inner, Ends, Vector3.back), length, length / (Mathf.RoundToInt(length / ArchStone) | 1), Around(ArchDeep, -Back), s.Next(), curved: true);
            foreach (float z in new[] { 2.9f, 4.5f, 6.1f }) ring.Run(About(radius, z, Vector3.forward), radius * sweep, 0.4f, Hoop, s.Next(), curved: true);
            ring.Put(s.Holder, "Rings", s.Dressed, ShadowCastingMode.TwoSided);

            var surface = new Skin();
            surface.Flat(Vector3.up, new Vector3(-radius, water, Ends), new Vector3(-radius, water, end), new Vector3(radius, water, end), new Vector3(radius, water, Ends));
            surface.Put(s.Holder, "Water", s.M.StillWater, ShadowCastingMode.Off, 0f);

            // Six bars let into the stone, and a flat one across them. Of the two in the middle there are only stumps.
            const float bars = Ends + 0.17f, thick = 0.042f, level = 1.22f;
            Material iron = s.M.Iron;
            float[] at = { -0.8f, -0.49f, -0.17f, 0.16f, 0.48f, 0.79f };
            for (int i = 0; i < at.Length; i++)
            {
                float reach = Mathf.Sqrt(radius * radius - at[i] * at[i]) + 0.03f, foot = middle - reach, top = middle + reach;
                if (i != 2 && i != 3) { Bar(s, new Vector3(at[i], foot, bars), new Vector3(at[i], top, bars), thick, iron); continue; }
                float stump = i == 2 ? 0.34f : 0.2f, hangs = i == 2 ? 0.17f : 0.41f;
                Bar(s, new Vector3(at[i], foot, bars), new Vector3(at[i] + (i == 2 ? -0.05f : 0.02f), Mathf.Max(water, foot) + stump, bars - (i == 2 ? 0.07f : 0f)), thick, iron);
                Bar(s, new Vector3(at[i], top, bars), new Vector3(at[i] + (i == 2 ? 0.01f : 0.06f), top - hangs, bars + (i == 2 ? 0f : 0.05f)), thick, iron);
            }
            float across = Mathf.Sqrt(radius * radius - (level - middle) * (level - middle)) + 0.03f;
            foreach (float side in new[] { -1f, 1f })
                Slab(s, "Crossbar", new Vector3(side * (across + 0.4f) * 0.5f, level, bars - 0.028f), new Vector3(across - 0.4f, 0.055f, 0.016f), iron);
            Bar(s, new Vector3(1.12f, 0.022f, 0.86f), new Vector3(1.78f, 0.022f, 0.62f), thick, iron);   // one of them lies on the floor

            Beyond(s, new Vector3(0f, 1.2f, end + 0.9f), 3.4f, 3.4f, 0.35f);
            Night(s, new Vector3(0.1f, 1.6f, end + 0.72f), new Vector3(0f, 0.72f, Ends), 800f, 70f, 14f, 0.45f);
        }

        // Broad steps up to a door that was left ajar.
        private static void BroadSteps(Site s)
        {
            const float half = 1.6f, spring = 1.75f, first = 1.7f, high = 0.155f, deep = 0.31f, end = 6.5f, door = 0.56f, tall = 2.05f, through = 0.4f;
            const int count = 12;
            const float landing = count * high, begins = first + 0.35f, levels = first + (count - 1) * deep + 0.15f;
            float Rise(float z) => Mathf.Clamp01((z - begins) / (levels - begins)) * landing;
            Mouth(s, half, spring);
            Floor(s, half, Ends - Lap, first + 0.1f);
            Passage(s, half, spring, Rise, new[] { s.Begin, begins, levels, end }, Even(0f, Mathf.PI, Round), null);
            Course(s, half, spring, 0f, Ends + Back - 0.02f, begins);
            Course(s, half, spring, landing, begins, levels, 0f);
            Course(s, half, spring, landing, levels, end);
            Masonry ribs = new Masonry(), steps = new Masonry();
            Rib(ribs, s, half, spring, begins);
            Rib(ribs, s, half, spring + landing, levels);
            ribs.Put(s.Holder, "Ribs", s.Dressed, ShadowCastingMode.TwoSided);
            Flight(steps, s, half, 0f, first, count, high, deep);
            steps.Put(s.Holder, "Stair", s.Dressed);
            var top = new Skin();
            top.Flat(Vector3.up, new Vector3(-half, landing - 0.004f, first + (count - 1) * deep + 0.28f), new Vector3(-half, landing - 0.004f, end + through), new Vector3(half, landing - 0.004f, end + through), new Vector3(half, landing - 0.004f, first + (count - 1) * deep + 0.28f));
            top.Put(s.Holder, "Landing", s.Floor, ShadowCastingMode.On, 0f);

            // The wall at the top, its doorway, and the leaf, pushed open.
            float crown = landing + spring + half + 0.05f, head = landing + tall;
            var wall = new Skin();
            Vector3 P(float x, float y) => new Vector3(x, y, end);
            wall.Flat(Vector3.back, P(-half - Lap, landing - Lap), P(-half - Lap, crown), P(-door, crown), P(-door, landing - Lap));
            wall.Flat(Vector3.back, P(door, landing - Lap), P(door, crown), P(half + Lap, crown), P(half + Lap, landing - Lap));
            wall.Flat(Vector3.back, P(-door, head), P(-door, crown), P(door, crown), P(door, head));
            wall.Put(s.Holder, "End", s.Across);
            var frame = new Masonry();
            Jambs(frame, s, door, landing, head, end, through);
            float over = door + LongReach - 0.03f;
            frame.Run(Masonry.Straight(new Vector3(-over, head - Into, end), Vector3.right, Vector3.back, Vector3.up), over * 2f, over * 2f, Lintel(0.32f, through), s.Next(), ends: true);
            frame.Put(s.Holder, "Doorway", s.Dressed, ShadowCastingMode.TwoSided);
            if (s.Props != null && s.Props.Door != null)
            {
                Transform hinge = new GameObject("Leaf").transform;
                hinge.SetParent(s.Holder, false);
                hinge.SetLocalPositionAndRotation(new Vector3(-door + 0.02f, landing, end + through * 0.55f), Quaternion.Euler(0f, -52f, 0f));
                Transform leaf = new GameObject("Model").transform;
                leaf.SetParent(hinge, false);
                float wide = door * 2f - 0.05f;
                leaf.localPosition = new Vector3(wide * 0.5f, 0.015f, 0f);
                GameObject model = ModelFit.Place(s.Props.Door, leaf, ModelFit.Measure.Width, wide, s.Props.DoorYaw);
                Bounds b = ModelFit.LocalBounds(leaf, model);
                if (b.size.y > 0.1f) model.transform.localScale = Vector3.Scale(model.transform.localScale, new Vector3(1f, (tall - 0.05f) / b.size.y, 1f));
            }

            Beyond(s, new Vector3(0.2f, landing + 1.35f, end + 2.6f), 6.4f, 5.4f, 0.2f);
            Night(s, new Vector3(1.5f, landing + 3.7f, end + 2.3f), new Vector3(0.05f, landing + 0.7f, end), 6000f, 44f, 16f, 2f);
            Glimmer(s, new Vector3(-0.2f, landing + 0.9f, end - 0.9f), 380f, 4.5f, Moon);
        }

        // ---------------------------------------------------------------- walls and vaults

        // The wall behind the hole in the room's wall, with a round-headed way through it, and the dressed stones about that.
        private static void Mouth(Site s, float half, float spring)
        {
            var wall = new Skin();
            Vector3 P(float x, float y) => new Vector3(x, y, s.Hole);
            float wide = s.Half + Lap, high = s.High + Lap;
            foreach (float side in new[] { -1f, 1f }) wall.Flat(Vector3.back, P(side * wide, -Lap), P(side * wide, high), P(side * half, high), P(side * half, -Lap));
            for (int i = 0; i < Round; i++)
            {
                float a = Mathf.PI * i / Round, b = Mathf.PI * (i + 1) / Round;
                Vector2 from = new Vector2(-half * Mathf.Cos(a), spring + half * Mathf.Sin(a)), to = new Vector2(-half * Mathf.Cos(b), spring + half * Mathf.Sin(b));
                wall.Flat(Vector3.back, P(from.x, from.y), P(from.x, high), P(to.x, high), P(to.x, to.y));
            }
            wall.Put(s.Holder, "Front", s.Across);

            var stones = new Masonry();
            Jambs(stones, s, half, Foot, spring, s.Hole, Back);
            float r = half - Into;
            stones.Run(Masonry.Arc(new Vector3(0f, spring, s.Hole), Vector3.left, Vector3.up, r, Vector3.back), Mathf.PI * r, Mathf.PI * r / (Mathf.RoundToInt(Mathf.PI * r / ArchStone) | 1),
                Around(ArchDeep, -Back), s.Next(), ends: true, curved: true);
            stones.Put(s.Holder, "Arch", s.Dressed, ShadowCastingMode.TwoSided);
        }

        // The stones either side of a way through a wall, long and short in turn.
        private static void Jambs(Masonry stones, Site s, float half, float foot, float head, float z, float through)
        {
            int courses = Mathf.Max(2, Mathf.RoundToInt((head - foot) / JambStone));
            float high = (head - foot) / courses;
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < courses; i++)
                    stones.Run(Masonry.Straight(new Vector3(side * (half - Into), foot + high * i, z), Vector3.up, Vector3.right * side, Vector3.back), high, high,
                        Around((i % 2 == 0) == (side > 0f) ? LongReach : ShortReach, -through), s.Next(), ends: true);
        }

        // Walls and a round vault over them, seen from inside. "along": where its seams are, from the first to the last; "round": the same about the vault, from its left foot (0) to
        // its right one. "rise": how much higher it is there than at its mouth. "open": what is left out. "edge": where a seam really runs, for one that is torn.
        private static void Passage(Site s, float half, float spring, Func<float, float> rise, float[] along, float[] round, Func<float, float, bool> open, Func<float, float, float> edge = null, bool vaultOnly = false)
        {
            float Up(float z) => rise != null ? rise(z) : 0f;
            (Vector3, Vector3) On(float a, float z, float lean)
            {
                float at = edge != null ? edge(a, z) : z;
                return (new Vector3(-half * Mathf.Cos(a), spring + Up(z) + half * Mathf.Sin(a), at), new Vector3(Mathf.Cos(a), -Mathf.Sin(a), lean * Mathf.Sin(a)).normalized);
            }
            Skin vault = new Skin(), walls = new Skin();
            for (int k = 0; k + 1 < along.Length; k++)
            {
                float z0 = along[k], z1 = along[k + 1], lean = (Up(z1) - Up(z0)) / (z1 - z0);
                for (int i = 0; i + 1 < round.Length; i++)
                    if (open == null || !open((round[i] + round[i + 1]) * 0.5f, (z0 + z1) * 0.5f))
                        vault.Bent(On(round[i], z0, lean), On(round[i], z1, lean), On(round[i + 1], z1, lean), On(round[i + 1], z0, lean));
                foreach (float side in vaultOnly ? new float[0] : new[] { -1f, 1f })
                {
                    float a = side < 0f ? 0f : Mathf.PI, end = edge != null ? edge(a, z1) : z1;
                    walls.Flat(Vector3.left * side, new Vector3(side * half, Foot - Lap, z0), new Vector3(side * half, spring + Up(z0), z0), new Vector3(side * half, spring + Up(z1), end), new Vector3(side * half, Foot - Lap, end));
                }
            }
            vault.Put(s.Holder, "Vault", s.Vault);
            if (!vaultOnly) walls.Put(s.Holder, "Walls", s.Along);
        }

        // The wall at the end of such a passage.
        private static void Closed(Site s, float half, float spring, float floor, float z)
        {
            var wall = new Skin();
            Vector3 P(float x, float y) => new Vector3(x, y, z);
            wall.Flat(Vector3.back, P(-half - Lap, floor - Lap), P(-half - Lap, floor + spring + half + Lap), P(half + Lap, floor + spring + half + Lap), P(half + Lap, floor - Lap));
            wall.Put(s.Holder, "End", s.Across);
        }

        private static void Floor(Site s, float half, float from, float to)
        {
            var floor = new Skin();
            float wide = Mathf.Max(half, s.Half) + Lap;
            floor.Flat(Vector3.up, new Vector3(-wide, Foot, from), new Vector3(-wide, Foot, to), new Vector3(wide, Foot, to), new Vector3(wide, Foot, from));
            floor.Put(s.Holder, "Floor", s.Floor, ShadowCastingMode.On, 0f);
        }

        // The drain itself, and the wall it opens in.
        private static void Pipe(Site s, float radius, float middle, float end)
        {
            Skin wall = new Skin(), pipe = new Skin();
            Vector3 P(float x, float y) => new Vector3(x, y, Ends);
            float wide = HoleHalf + Lap, high = HoleHigh + Lap;
            foreach (float side in new[] { -1f, 1f }) wall.Flat(Vector3.back, P(side * wide, -Lap), P(side * wide, high), P(side * radius, high), P(side * radius, -Lap));
            for (int i = 0; i < Round; i++)
            {
                float a = Mathf.PI * i / Round, b = Mathf.PI * (i + 1) / Round, x0 = -radius * Mathf.Cos(a), x1 = -radius * Mathf.Cos(b), y0 = radius * Mathf.Sin(a), y1 = radius * Mathf.Sin(b);
                wall.Flat(Vector3.back, P(x0, middle + y0), P(x0, high), P(x1, high), P(x1, middle + y1));
                if (middle - y0 > -Lap || middle - y1 > -Lap) wall.Flat(Vector3.back, P(x0, -Lap), P(x0, Mathf.Max(-Lap, middle - y0)), P(x1, Mathf.Max(-Lap, middle - y1)), P(x1, -Lap));
            }
            wall.Put(s.Holder, "Front", s.Across);
            (Vector3, Vector3) On(float a, float z) => (new Vector3(-radius * Mathf.Cos(a), middle + radius * Mathf.Sin(a), z), new Vector3(Mathf.Cos(a), -Mathf.Sin(a), 0f));
            for (int i = 0; i < Round * 2; i++)
            {
                float a = Mathf.PI * i / Round, b = Mathf.PI * (i + 1) / Round;
                pipe.Bent(On(a, s.Begin), On(a, end), On(b, end), On(b, s.Begin));
            }
            pipe.Put(s.Holder, "Pipe", s.Vault);
        }

        // ---------------------------------------------------------------- dressed stones

        // What one sees of a stone beside or over an opening, cut across: its side towards the wall, its face, the edge cut off, and its side in the opening.
        private static List<Masonry.Point> Around(float reach, float back) => Masonry.Outline(Masonry.Flat(V(reach, -0.02f), V(reach, Proud)), Masonry.Flat(V(reach, Proud), V(Cut, Proud)),
            Masonry.Flat(V(Cut, Proud), V(0f, Proud - Cut)), Masonry.Flat(V(0f, Proud - Cut), V(0f, back)));

        // The stone over a doorway: its underside, its face and its top.
        private static List<Masonry.Point> Lintel(float high, float through) => Masonry.Outline(Masonry.Flat(V(-through, 0f), V(Proud - Cut, 0f)), Masonry.Flat(V(Proud - Cut, 0f), V(Proud, Cut)),
            Masonry.Flat(V(Proud, Cut), V(Proud, high - 0.02f)), Masonry.Flat(V(Proud, high - 0.02f), V(-0.02f, high)));

        // A rib under a vault and a shaft on a wall: "right" is into the stone behind it, "up" along the passage. A hoop is a flatter one.
        private static readonly List<Masonry.Point> RibOutline = Strip(0.15f, 0.17f, 0.05f), Hoop = Strip(0.14f, 0.06f, 0.025f);

        private static List<Masonry.Point> Strip(float half, float proud, float cut) => Masonry.Outline(Masonry.Flat(V(0.03f, half), V(cut - proud, half)), Masonry.Flat(V(cut - proud, half), V(-proud, half - cut)),
            Masonry.Flat(V(-proud, half - cut), V(-proud, cut - half)), Masonry.Flat(V(-proud, cut - half), V(cut - proud, -half)), Masonry.Flat(V(cut - proud, -half), V(0.03f, -half)));

        // A rib with a shaft under either foot of it.
        private static void Rib(Masonry stones, Site s, float half, float spring, float z)
        {
            stones.Run(Masonry.Arc(new Vector3(0f, spring, z), Vector3.left, Vector3.up, half, Vector3.forward), Mathf.PI * half, 0.42f, RibOutline, s.Next(), curved: true);
            foreach (float side in new[] { -1f, 1f })
                stones.Run(Masonry.Straight(new Vector3(side * half, Foot - 0.02f, z), Vector3.up, Vector3.right * side, Vector3.forward), spring - Foot + 0.02f, 0.46f, RibOutline, s.Next());
        }

        // The moulded course a vault springs from, along both walls: level, or up a slope from "low" to "floor" more than at the mouth.
        private static readonly List<Masonry.Point> CourseOutline = Masonry.Outline(Masonry.Flat(V(-0.02f, -0.13f), V(0.03f, -0.13f)), Masonry.Flat(V(0.03f, -0.13f), V(0.03f, -0.1f)),
            Masonry.Hollow(V(0.09f, -0.1f), 0.06f, 0.06f, 180f, 90f, 5), Masonry.Flat(V(0.09f, -0.04f), V(0.1f, -0.04f)), Masonry.Flat(V(0.1f, -0.04f), V(0.1f, 0.02f)), Masonry.Flat(V(0.1f, 0.02f), V(-0.02f, 0.045f)));

        private static void Course(Site s, float half, float spring, float floor, float from, float to, float? low = null)
        {
            var stones = new Masonry();
            float rise = low.HasValue ? floor - low.Value : 0f;
            var way = new Vector3(0f, rise, to - from);
            Vector3 along = way.normalized, up = Vector3.Cross(along, Vector3.right);
            foreach (float side in new[] { -1f, 1f })
                stones.Run(Masonry.Straight(new Vector3(side * half, spring + (low ?? floor), from), along, Vector3.left * side, up), way.magnitude, 0.8f, CourseOutline, s.Next(), ends: true);
            stones.Put(s.Holder, "Course", s.Dressed);
        }

        // Steps from wall to wall, each of a few stones, the front edge worn off.
        private static void Flight(Masonry stones, Site s, float half, float floor, float from, int count, float high, float deep)
        {
            const float worn = 0.028f;
            List<Masonry.Point> step = Masonry.Outline(Masonry.Flat(V(0f, -high - 0.03f), V(0f, -worn)), Masonry.Flat(V(0f, -worn), V(-worn, 0f)), Masonry.Flat(V(-worn, 0f), V(-deep - 0.02f, 0f)));
            for (int i = 0; i < count; i++)
                stones.Run(Masonry.Straight(new Vector3(-half - 0.02f, floor + (i + 1) * high, from + i * deep), Vector3.right, Vector3.back, Vector3.up), half * 2f + 0.04f, i % 2 == 0 ? 1.05f : 0.78f, step, s.Next());
        }

        // A stone that lies about: "size" along x, y and z of the way it is turned. "broken": 0 = as it was cut, 1 = no corner and no side of it is whole.
        private static void Block(Masonry stones, Vector3 middle, Quaternion turn, Vector3 size, int kind, float broken)
        {
            float a = size.z * 0.5f, b = size.y * 0.5f, least = Mathf.Min(a, b);
            var ring = new List<Vector2>();
            for (int i = 0; i < 4; i++)
            {
                // The corners in turn, against the clock from the lower right. Each has lost a piece of its own, and lies a little off its place.
                float x = i == 0 || i == 1 ? a : -a, y = i == 1 || i == 2 ? b : -b, big = Chance(kind, 71 + i), off = 0.3f * broken * least;
                float across = least * (0.16f + broken * 0.95f * big * big), up = least * (0.16f + broken * 0.8f * Chance(kind, 75 + i) * Chance(kind, 75 + i));
                x -= Mathf.Sign(x) * off * Chance(kind, 79 + i);
                y -= Mathf.Sign(y) * off * Chance(kind, 83 + i);
                Vector2 one = V(x - Mathf.Sign(x) * across, y), two = V(x, y - Mathf.Sign(y) * up);
                bool first = i == 0 || i == 2;
                ring.Add(first ? one : two);
                ring.Add(first ? two : one);
            }
            var outline = new List<Masonry.Point>();
            for (int i = 0; i < ring.Count; i++) outline.AddRange(Masonry.Flat(ring[i], ring[(i + 1) % ring.Count]));
            stones.Run(Masonry.Straight(middle - turn * Vector3.right * (size.x * 0.5f), turn * Vector3.right, turn * Vector3.forward, turn * Vector3.up), size.x, size.x, outline, kind, ends: true);
        }

        // Earth and rubble from wall to wall, as high as "height" says.
        private static void Mound(Site s, float half, float from, float to, Func<float, float, float> height)
        {
            const float step = 0.12f;
            Ground(s, "Heap", s.Floor, Even(-half - 0.02f, half + 0.02f, Mathf.CeilToInt(half * 2f / step)), Even(from, to, Mathf.CeilToInt((to - from) / step)), height);
        }

        // Ground that rises and falls as "height" says, with its seams at these places across and along.
        private static void Ground(Site s, string name, Material stuff, float[] xs, float[] zs, Func<float, float, float> height)
        {
            var ground = new Skin();
            (Vector3, Vector3) At(float x, float z) => (new Vector3(x, height(x, z), z), new Vector3(height(x - 0.05f, z) - height(x + 0.05f, z), 0.1f, height(x, z - 0.05f) - height(x, z + 0.05f)).normalized);
            ground.Sheet(xs.Length - 1, zs.Length - 1, (i, k) => At(xs[i], zs[k]), Vector2.one);
            ground.Put(s.Holder, name, stuff, ShadowCastingMode.On, 0f);
        }

        // ---------------------------------------------------------------- wood and iron

        // A timber from one place to another, "wide" across and "deep" the other way; "across" points along its width.
        private static void Beam(Site s, string name, Vector3 from, Vector3 to, float wide, float deep, Vector3? across = null)
        {
            Timbers.Wood wood = Timbers.Frames(s.M);
            Transform beam = Timbers.Make(name, s.Holder, (from + to) * 0.5f, new Vector3(wide, deep, (to - from).magnitude), wood);
            Vector3 along = (to - from).normalized, side = across ?? (Mathf.Abs(along.x) > 0.9f ? Vector3.forward : Vector3.right);
            beam.localRotation = Quaternion.LookRotation(along, Vector3.Cross(along, side));
            Timbers.Lay(beam, wood);
            beam.gameObject.isStatic = true;
        }

        private static void Bar(Site s, Vector3 from, Vector3 to, float thick, Material iron)
        {
            GameObject bar = ArenaBuilder.Primitive(PrimitiveType.Cylinder, "Bar", s.Holder, (from + to) * 0.5f, new Vector3(thick, (to - from).magnitude * 0.5f, thick), iron);
            bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            bar.isStatic = true;
        }

        private static void Slab(Site s, string name, Vector3 at, Vector3 size, Material stuff) => ArenaBuilder.Primitive(PrimitiveType.Cube, name, s.Holder, at, size, stuff).isStatic = true;

        // ---------------------------------------------------------------- the night

        // How high on the night's picture its ground ends, 0..1: over that is nothing but sky.
        private const float OnlySky = 0.62f;

        // The sky over a hole, as a tent that is seen from inside: its four sides and its top.
        private static void Sky(Site s, Vector3 least, Vector3 most)
        {
            var sky = new Skin();
            Vector3 P(float x, float y, float z) => new Vector3(x > 0f ? most.x : least.x, y > 0f ? most.y : least.y, z > 0f ? most.z : least.z);
            Vector2 low = new Vector2(0f, OnlySky), high = new Vector2(1f, 0.97f);
            sky.Pictured(Vector3.back, low, high, P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1));
            sky.Pictured(Vector3.forward, low, high, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            sky.Pictured(Vector3.right, low, high, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1));
            sky.Pictured(Vector3.left, low, high, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            sky.Pictured(Vector3.down, new Vector2(0f, 0.9f), new Vector2(1f, 0.97f), P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            sky.Put(s.Holder, "Sky", s.M.Night, ShadowCastingMode.Off, 0f);
        }

        // The night as it is seen out of an opening: sky, and the roofs under it, "horizon" of the way up.
        private static void Beyond(Site s, Vector3 middle, float wide, float high, float horizon)
        {
            var night = new Skin();
            Vector3 x = Vector3.right * (wide * 0.5f), y = Vector3.up * (high * 0.5f);
            float from = 0.4f - horizon * 0.62f;
            night.Pictured(Vector3.back, new Vector2(0f, from), new Vector2(1f, from + 0.62f), middle - x - y, middle - x + y, middle + x + y, middle + x - y);
            night.Put(s.Holder, "Night", s.M.Night, ShadowCastingMode.Off, 0f);
        }

        // The moon through an opening: a beam from "at" towards "to". It is seen in the air, too.
        private static void Night(Site s, Vector3 at, Vector3 to, float candela, float angle, float range, float inTheAir)
        {
            var go = new GameObject("NightLight");
            go.transform.SetParent(s.Holder, false);
            go.transform.SetLocalPositionAndRotation(at, Quaternion.LookRotation(to - at, Vector3.right));
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.lightUnit = LightUnit.Candela;
            light.intensity = candela;
            light.color = Moon;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.7f;
            light.shadows = LightShadows.Soft;
            HDAdditionalLightData hd = go.TryGetComponent(out HDAdditionalLightData has) ? has : go.AddComponent<HDAdditionalLightData>();
            hd.lightlayersMask = FireHolder.Everything;
            hd.innerSpotPercent = 70f;
            hd.shapeRadius = 0.04f;
            hd.volumetricDimmer = inTheAir;
            hd.fadeDistance = SeenFrom;
            hd.shadowFadeDistance = SeenFrom;
            hd.SetShadowResolutionOverride(false);
            hd.SetShadowResolutionLevel(1);   // the second least of the quality level's: 1024 pixels on the highest
        }

        // What comes back off the stones that the moon falls on: a faint light all round.
        private static void Glimmer(Site s, Vector3 at, float lumens, float range, Color colour) => FireHolder.Shine("Glimmer", s.Holder, at, lumens, range, colour, FireHolder.Everything, SeenFrom);

        // From how far off its light is drawn, metres: the room before it, and the next.
        private const float SeenFrom = 26f;

        // ---------------------------------------------------------------- small things

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        // From one number to another in equal steps, both ends too.
        private static float[] Even(float from, float to, int count)
        {
            var all = new float[count + 1];
            for (int i = 0; i <= count; i++) all[i] = Mathf.Lerp(from, to, (float)i / count);
            return all;
        }

        // Several of those, each beginning where the last one ends.
        private static float[] Join(params float[][] parts)
        {
            var all = new List<float>();
            foreach (float[] part in parts)
                foreach (float x in part)
                    if (all.Count == 0 || x > all[all.Count - 1] + 1e-5f) all.Add(x);
            return all.ToArray();
        }

        // Always the same number for something, 0..1.
        private static float Chance(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 374761393u + (uint)b * 668265263u + 1274126177u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 16)) * 2246822519u;
                h ^= h >> 13;
                return (h & 0xffffff) / 16777216f;
            }
        }

        // Hills and hollows, 0..1, about as far apart as 1.
        private static float Hills(float x, float z, int own)
        {
            int i = Mathf.FloorToInt(x), k = Mathf.FloorToInt(z);
            float u = Mathf.SmoothStep(0f, 1f, x - i), v = Mathf.SmoothStep(0f, 1f, z - k);
            float At(int a, int b) => Chance(a * 157 + b, own);
            return Mathf.Lerp(Mathf.Lerp(At(i, k), At(i + 1, k), u), Mathf.Lerp(At(i, k + 1), At(i + 1, k + 1), u), v);
        }

        // Faces gathered into one mesh. Their stone is laid on by where they stand in the world, so they need no picture of their own; the night does.
        internal sealed class Skin
        {
            private readonly List<Vector3> _points = new List<Vector3>(), _looks = new List<Vector3>();
            private readonly List<Vector2> _picture = new List<Vector2>();
            private readonly List<int> _corners = new List<int>();

            // A flat one, its corners in turn; it is seen from where "looks" points.
            public void Flat(Vector3 looks, params Vector3[] ring)
            {
                int first = _points.Count;
                foreach (Vector3 p in ring) Add(p, looks, new Vector2(p.x + p.z, p.y));
                for (int i = 2; i < ring.Length; i++) Triangle(first, first + i - 1, first + i);
            }

            // One with four corners, from the bottom left up and round, and a piece of the picture on it.
            public void Pictured(Vector3 looks, Vector2 low, Vector2 high, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int first = _points.Count;
                Add(a, looks, low);
                Add(b, looks, new Vector2(low.x, high.y));
                Add(c, looks, high);
                Add(d, looks, new Vector2(high.x, low.y));
                Triangle(first, first + 1, first + 2);
                Triangle(first, first + 2, first + 3);
            }

            // Four corners of a bent one, each with the way it looks there.
            public void Bent((Vector3 at, Vector3 looks) a, (Vector3 at, Vector3 looks) b, (Vector3 at, Vector3 looks) c, (Vector3 at, Vector3 looks) d)
            {
                int first = _points.Count;
                foreach ((Vector3 at, Vector3 looks) in new[] { a, b, c, d }) Add(at, looks, new Vector2(at.x + at.z, at.y));
                Triangle(first, first + 1, first + 2);
                Triangle(first, first + 2, first + 3);
            }

            // A sheet of so many by so many faces, wherever it goes, with so much of its picture on it.
            public void Sheet(int across, int along, Func<int, int, (Vector3 at, Vector3 looks)> where, Vector2 picture)
            {
                int first = _points.Count;
                for (int k = 0; k <= along; k++)
                    for (int i = 0; i <= across; i++)
                    {
                        (Vector3 at, Vector3 looks) = where(i, k);
                        Add(at, looks, new Vector2(picture.x * i / across, picture.y * k / along));
                    }
                for (int k = 0; k < along; k++)
                    for (int i = 0; i < across; i++)
                    {
                        int a = first + k * (across + 1) + i, b = a + across + 1;
                        Triangle(a, b, b + 1);
                        Triangle(a, b + 1, a + 1);
                    }
            }

            // Something long and round, "thin" metres from its middle to its outside. Its picture goes once round it, and is as long as it is wide.
            public void Tube(List<Vector3> way, float thin, int sides)
            {
                var sideways = new Vector3[way.Count];
                var along = new Vector3[way.Count];
                float length = 0f;
                for (int i = 0; i < way.Count; i++)
                {
                    along[i] = (way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)]).normalized;
                    Vector3 last = i > 0 ? sideways[i - 1] : Vector3.Cross(along[0], Mathf.Abs(along[0].y) < 0.9f ? Vector3.up : Vector3.right);
                    sideways[i] = (last - along[i] * Vector3.Dot(last, along[i])).normalized;
                    if (i > 0) length += (way[i] - way[i - 1]).magnitude;
                }
                Sheet(sides, way.Count - 1, (side, i) =>
                {
                    float a = Mathf.PI * 2f * side / sides;
                    Vector3 looks = sideways[i] * Mathf.Cos(a) + Vector3.Cross(along[i], sideways[i]) * Mathf.Sin(a);
                    return (way[i] + looks * thin, looks);
                }, new Vector2(1f, length / (Mathf.PI * 2f * thin)));
            }

            // Something turned on a lathe: how far out it is and how high, from its foot up, with so many faces round it.
            public void Lathe(Vector3 foot, Vector2[] outline, int sides)
            {
                Vector2 Out(int k) => new Vector2(outline[k + 1].y - outline[k].y, outline[k].x - outline[k + 1].x).normalized;
                // Two pieces of it that meet in a bend look one way there; at an edge each looks its own.
                Vector2 Bend(int k, int other) => other < 0 || other + 1 >= outline.Length || Vector2.Dot(Out(k), Out(other)) < 0.76f ? Out(k) : (Out(k) + Out(other)).normalized;
                for (int k = 0; k + 1 < outline.Length; k++)
                {
                    int piece = k;
                    Sheet(sides, 1, (side, end) =>
                    {
                        float a = Mathf.PI * 2f * side / sides;
                        Vector3 round = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Vector2 p = outline[piece + end], looks = Bend(piece, end == 0 ? piece - 1 : piece + 1);
                        return (foot + round * p.x + Vector3.up * p.y, round * looks.x + Vector3.up * looks.y);
                    }, Vector2.one);
                }
            }

            // A blade of grass, from its foot over its middle to its tip, for a stuff that is seen from both sides; "own" is its strip of the picture, 0..1 across.
            public void Blade(Vector3 foot, Vector3 side, Vector3 middle, Vector3 tip, Vector3 looks, float own)
            {
                int first = _points.Count;
                Add(foot - side, looks, new Vector2(own, 0.02f));
                Add(foot + side, looks, new Vector2(own, 0.02f));
                Add(middle - side * 0.75f, looks, new Vector2(own, 0.6f));
                Add(middle + side * 0.75f, looks, new Vector2(own, 0.6f));
                Add(tip, looks, new Vector2(own, 0.98f));
                foreach ((int a, int b, int c) in new[] { (0, 2, 1), (1, 2, 3), (2, 4, 3) }) _corners.AddRange(new[] { first + a, first + b, first + c });
            }

            // A short one, straight from its foot to its tip.
            public void Blade(Vector3 foot, Vector3 side, Vector3 tip, Vector3 looks, float own)
            {
                int first = _points.Count;
                Add(foot - side, looks, new Vector2(own, 0.02f));
                Add(foot + side, looks, new Vector2(own, 0.02f));
                Add(tip, looks, new Vector2(own, 0.98f));
                _corners.AddRange(new[] { first, first + 2, first + 1 });
            }

            private void Add(Vector3 at, Vector3 looks, Vector2 picture)
            {
                _points.Add(at);
                _looks.Add(looks);
                _picture.Add(picture);
            }

            private void Triangle(int a, int b, int c)
            {
                Vector3 normal = Vector3.Cross(_points[b] - _points[a], _points[c] - _points[a]);
                if (normal.sqrMagnitude < 1e-12f) return;
                bool turned = Vector3.Dot(normal, _looks[a] + _looks[b] + _looks[c]) < 0f;
                _corners.AddRange(new[] { a, turned ? c : b, turned ? b : c });
            }

            // They keep out the light that falls on them from behind, and are "thick" metres thick to it: a sheet without any thickness does not
            // shade its own front, where the joints of its stones then glitter with a moon that stands behind the wall.
            public void Put(Transform parent, string name, Material stuff, ShadowCastingMode shadows = ShadowCastingMode.TwoSided, float thick = 0.12f)
            {
                Show(parent, name, ToMesh(parent.name + "_" + name, 0f), stuff, shadows);
                if (thick > 0f) Show(parent, name + "Back", ToMesh(parent.name + "_" + name + "Back", thick), stuff, ShadowCastingMode.ShadowsOnly);
            }

            // All the faces, or their other side so far behind them.
            private Mesh ToMesh(string name, float behind)
            {
                var mesh = new Mesh { name = name };
                if (_points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                var points = new List<Vector3>(_points);
                var corners = new List<int>(_corners);
                if (behind > 0f)
                {
                    for (int i = 0; i < points.Count; i++) points[i] -= _looks[i] * behind;
                    corners.Reverse();
                }
                mesh.SetVertices(points);
                mesh.SetNormals(_looks);
                mesh.SetUVs(0, _picture);
                mesh.SetTriangles(corners, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }

            private static void Show(Transform parent, string name, Mesh mesh, Material stuff, ShadowCastingMode shadows)
            {
                var go = new GameObject(name) { isStatic = true };
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = stuff;
                renderer.shadowCastingMode = shadows;
            }
        }
    }
}
