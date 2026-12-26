using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// The iron of a way out: the gate that bars it, the straps and knees that hold its timbers, and the lanterns on its posts.
    /// It was all of plain blocks, the bars thicker than an arm; and every raid ends in front of one (2026-12-26). Measured
    /// from the middle of the gate, at the floor: x across it, y up, z into the room.
    /// </summary>
    public static class ExitIron
    {
        /// <summary>How thick the gate's bars are, and how far apart at most, from middle to middle, metres.</summary>
        public const float BarThick = 0.028f, BarsApart = 0.145f;
        /// <summary>How far before its post a lantern hangs, metres.</summary>
        public const float LanternOff = 0.18f;

        // The gate's rails: how high the lowest and the middle one lie, how far under the lintel the topmost, how high each is, and how thick.
        private const float Low = 0.14f, Middle = 1.12f, UnderLintel = 0.07f, RailHigh = 0.05f, RailThick = 0.022f;
        // The upright irons at the sides of a leaf, and the slit between two leaves.
        private const float Stile = 0.046f, StileThick = 0.03f, Slit = 0.006f;
        // The widest that a leaf may be: beside a wider way stands a fixed one on either side. And about how large the rings over it are.
        private const float LeafWide = 1.1f, RingWide = 0.22f;
        private const int Sides = 10;

        // ---------------------------------------------------------------- the gate

        /// <summary>The gate that bars a way: two leaves of round bars with a row of rings over them, a lock, and a chain for good measure.</summary>
        /// <param name="inside">From the middle to the posts, metres.</param>
        /// <param name="opening">How high the way is, metres.</param>
        public static void Gate(Transform parent, float inside, Material stuff, float opening = 2.6f)
        {
            var iron = new WaysOut.Skin();
            int leaves = 2 * Mathf.Max(1, Mathf.CeilToInt(inside / LeafWide - 0.001f));
            float wide = inside * 2f / leaves, room = wide - Slit - Stile * 2f;
            int rings = Mathf.Max(1, Mathf.RoundToInt(room / RingWide));
            float ring = room / rings * 0.5f, top = opening - UnderLintel, high = top - RailHigh - ring * 2f, chained = 0f;
            for (int leaf = 0; leaf < leaves; leaf++)
            {
                float from = -inside + wide * leaf + Slit * 0.5f, to = from + wide - Slit;
                foreach (float x in new[] { from + Stile * 0.5f, to - Stile * 0.5f }) Forged(iron, Vector3.right, Stile, StileThick, new Vector3(x, 0.03f, 0f), new Vector3(x, top + RailHigh * 0.5f, 0f));
                foreach (float y in new[] { Low, Middle, high, top }) Forged(iron, Vector3.up, RailHigh, RailThick, new Vector3(from + Stile * 0.5f, y, 0f), new Vector3(to - Stile * 0.5f, y, 0f));

                float first = from + Stile * 0.5f, last = to - Stile * 0.5f;
                int gaps = Mathf.CeilToInt((last - first) / BarsApart - 0.001f);
                for (int i = 1; i < gaps; i++)
                {
                    float x = Mathf.Lerp(first, last, (float)i / gaps);
                    iron.Tube(new List<Vector3> { new Vector3(x, 0.045f, 0f), new Vector3(x, high, 0f) }, BarThick * 0.5f, Sides);
                    foreach (float over in new[] { 1f, -1f }) iron.Lathe(new Vector3(x, Middle + over * RailHigh * 0.5f, 0f), over > 0f ? Collar : CollarBelow, Sides);
                    if (i % 2 == 1) iron.Lathe(new Vector3(x, (Middle + high) * 0.5f, 0f), Knot, Sides);
                    if (leaf == leaves / 2 && i == 1) chained = x;
                }
                for (int i = 0; i < rings; i++) Ring(iron, new Vector3(from + Stile + ring * (2 * i + 1), high + RailHigh * 0.5f + ring, 0f), Vector3.right, Vector3.up, ring - 0.008f, 0.009f, 28, 8);
                // What a leaf hangs by: on its post, or on the fixed one next to it.
                if (leaf == leaves / 2 - 1 || leaf == leaves / 2)
                    foreach (float y in new[] { 0.3f, high - 0.21f }) iron.Lathe(new Vector3(leaf < leaves / 2 ? from : to, y, 0.006f), Hinge, 12);
            }
            Lock(iron);
            if (chained > 0f) Chain(iron, chained);

            // A bolt that goes down into the floor.
            float bolt = Slit * 0.5f + Stile * 0.5f, before = StileThick * 0.5f + 0.009f;
            iron.Tube(new List<Vector3> { new Vector3(bolt, 0f, before), new Vector3(bolt, 0.4f, before), new Vector3(bolt + 0.004f, 0.412f, before + 0.003f), new Vector3(bolt + 0.014f, 0.418f, before + 0.008f), new Vector3(bolt + 0.05f, 0.42f, before + 0.022f) }, 0.0075f, 8);
            foreach (float y in new[] { 0.2f, 0.34f }) Forged(iron, Vector3.up, 0.024f, 0.005f, new Vector3(bolt - 0.02f, y, before + 0.01f), new Vector3(bolt + 0.02f, y, before + 0.01f));
            iron.Put(parent, "Gate", stuff, ShadowCastingMode.On, 0f);
        }

        // The case of the lock, on both sides of which are a plate for the key and a ring to pull at.
        private static void Lock(WaysOut.Skin iron)
        {
            const float deep = 0.074f, face = deep * 0.5f;
            Forged(iron, Vector3.right, 0.155f, deep, new Vector3(0f, Middle - 0.1f, 0f), new Vector3(0f, Middle + 0.1f, 0f), 0.006f);
            foreach (float side in new[] { 1f, -1f })
            {
                Forged(iron, Vector3.right, 0.036f, 0.006f, new Vector3(-0.036f, Middle - 0.045f, side * (face + 0.002f)), new Vector3(-0.036f, Middle + 0.035f, side * (face + 0.002f)));
                foreach (Vector2 corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) })
                    Rivet(iron, new Vector3(corner.x * 0.062f, Middle + corner.y * 0.084f, side * face), Vector3.forward * side, 0.0075f);
                Rivet(iron, new Vector3(0.034f, Middle + 0.03f, side * face), Vector3.forward * side, 0.014f, 0.017f);
                Ring(iron, new Vector3(0.034f, Middle - 0.012f, side * (face + 0.0135f)), Vector3.right, new Vector3(0f, 1f, side * -0.08f).normalized, 0.04f, 0.0055f, 24, 7);
            }
        }

        // A chain round the two bars next to the middle, and what locks it.
        private static void Chain(WaysOut.Skin iron, float bar)
        {
            const float high = 1.55f, sag = 0.085f, round = 0.031f;
            var way = new List<Vector3>();
            // Before the gate from the left to the right, round the bar, and back behind it.
            foreach (float side in new[] { 1f, -1f })
            {
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f, x = Mathf.Lerp(-bar, bar, t) * side, hangs = 4f * t * (1f - t);
                    way.Add(new Vector3(x, high - sag * hangs * (side > 0f ? 1f : 0.6f), side * (round + 0.018f * Mathf.Min(1f, 3f * hangs))));
                }
                for (int i = 1; i < 4; i++)
                {
                    float a = Mathf.PI * i / 4f;
                    way.Add(new Vector3(side * (bar + Mathf.Sin(a) * round), high, side * Mathf.Cos(a) * round));
                }
            }
            way.Add(way[0]);

            const float apart = 0.0335f, longHalf = 0.021f, wideHalf = 0.0125f, wire = 0.0042f;
            float length = 0f;
            for (int i = 1; i < way.Count; i++) length += (way[i] - way[i - 1]).magnitude;
            int links = Mathf.RoundToInt(length / apart / 2f) * 2;
            Vector3 At(float along)
            {
                along = Mathf.Repeat(along, length);
                for (int i = 1; i < way.Count; i++)
                {
                    float piece = (way[i] - way[i - 1]).magnitude;
                    if (along <= piece) return Vector3.Lerp(way[i - 1], way[i], along / piece);
                    along -= piece;
                }
                return way[0];
            }
            for (int i = 0; i < links; i++)
            {
                float middle = (i + 0.5f) * length / links;
                Vector3 along = (At(middle + 0.012f) - At(middle - 0.012f)).normalized, up = Vector3.ProjectOnPlane(Vector3.up, along).normalized;
                // By turns on edge and flat, neither quite.
                Vector3 side = Quaternion.AngleAxis(i % 2 == 0 ? 38f : -52f, along) * up;
                var loop = new List<Vector3>();
                for (int k = 0; k <= 10; k++)
                {
                    float a = k * Mathf.PI / 5f;
                    loop.Add(At(middle) + along * (Mathf.Cos(a) * longHalf) + side * (Mathf.Sin(a) * wideHalf));
                }
                iron.Tube(loop, wire, 5);
            }

            // The padlock hangs in the lowest of it: a shackle, and a heart of iron.
            Vector3 hangsAt = new Vector3(0f, high - sag, round + 0.018f);
            var shackle = new List<Vector3>();
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.PI * i / 12f;
                shackle.Add(hangsAt + new Vector3(Mathf.Cos(a) * 0.017f, 0.004f + Mathf.Sin(a) * 0.017f, 0.004f));
            }
            shackle.Insert(0, shackle[0] + Vector3.down * 0.045f);
            shackle.Add(shackle[shackle.Count - 1] + Vector3.down * 0.045f);
            iron.Tube(shackle, 0.0048f, 7);
            Vector3 body = hangsAt + new Vector3(0f, -0.032f, 0.004f);
            Stack(iron, body, Quaternion.identity, new Vector2(1f, 0.42f), (-0.078f, 0.016f), (-0.066f, 0.028f), (-0.03f, 0.036f), (-0.006f, 0.035f), (0f, 0.03f));
            Rivet(iron, body + new Vector3(0f, -0.034f, 0.0145f), Vector3.forward, 0.009f, 0.004f);
        }

        // ---------------------------------------------------------------- posts and lintel

        /// <summary>Three straps with rivets round each post, and in either corner under the lintel two bent knees.</summary>
        /// <param name="half">From the middle to the middle of a post; <paramref name="post"/> is how thick those are, <paramref name="high"/> how high, metres.</param>
        public static void Fittings(Transform parent, float half, float post, float high, Material stuff)
        {
            var iron = new WaysOut.Skin();
            const float proud = 0.015f, knee = 0.28f;
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float y in new[] { 0.35f, 1.3f, high - 0.17f })
                {
                    Forged(iron, Vector3.right, post + proud * 2f, post + proud * 2f, new Vector3(side * half, y - 0.03f, 0f), new Vector3(side * half, y + 0.03f, 0f), 0.004f);
                    foreach (float across in new[] { -0.08f, 0.08f })
                    {
                        foreach (float face in new[] { -1f, 1f }) Rivet(iron, new Vector3(side * half + across, y, face * (post * 0.5f + proud)), Vector3.forward * face, 0.011f);
                        Rivet(iron, new Vector3(side * (half - post * 0.5f - proud), y, across), Vector3.left * side, 0.011f);
                    }
                }
                float corner = half - post * 0.5f;
                foreach (float z in new[] { -0.088f, 0.088f })
                {
                    Vector3 P(float off, float down) => new Vector3(side * (corner - off), high - down, z);
                    const float thick = 0.008f, wide = 0.036f, on = thick * 0.5f - 0.001f;
                    Forged(iron, Vector3.forward, wide, thick, P(on, knee), P(on, 0f));
                    Forged(iron, Vector3.forward, wide, thick, P(0f, on), P(knee, on));
                    var bend = new Vector3[13];
                    const float round = knee - 0.035f;
                    for (int i = 0; i < bend.Length; i++)
                    {
                        float a = Mathf.PI * 0.5f * i / (bend.Length - 1);
                        bend[i] = P(on + round * (1f - Mathf.Cos(a)), on + round * (1f - Mathf.Sin(a)));
                    }
                    Forged(iron, Vector3.forward, wide * 0.8f, thick, bend);
                    foreach (float at in new[] { knee - 0.014f, 0.07f })
                    {
                        Rivet(iron, P(thick - 0.001f, at), Vector3.left * side, 0.008f);
                        Rivet(iron, P(at, thick - 0.001f), Vector3.down, 0.008f);
                    }
                }
            }
            iron.Put(parent, "Fittings", stuff, ShadowCastingMode.On, 0f);
        }

        // ---------------------------------------------------------------- a lantern

        /// <summary>A lantern's iron, round a pane of 14 by 26 centimetres on each side with its middle at <paramref name="parent"/>, and the hook it hangs on.</summary>
        public static void Lantern(Transform parent, Material stuff)
        {
            var iron = new WaysOut.Skin();
            Quaternion straight = Quaternion.identity;
            Vector2 square = Vector2.one;
            Stack(iron, Vector3.zero, straight, square, (-0.174f, 0.066f), (-0.162f, 0.088f), (-0.142f, 0.088f), (-0.13f, 0.081f));
            Stack(iron, Vector3.zero, straight, square, (0.13f, 0.084f), (0.15f, 0.084f));
            Stack(iron, Vector3.zero, straight, square, (0.146f, 0.106f), (0.152f, 0.11f), (0.19f, 0.066f), (0.234f, 0.036f), (0.24f, 0.036f));
            Stack(iron, Vector3.zero, straight, square, (0.24f, 0.045f), (0.249f, 0.045f), (0.266f, 0.012f));
            foreach (float x in new[] { -0.0755f, 0.0755f })
                foreach (float z in new[] { -0.0755f, 0.0755f })
                    Forged(iron, Vector3.right, 0.015f, 0.015f, new Vector3(x, -0.135f, z), new Vector3(x, 0.135f, z));
            Ring(iron, new Vector3(0f, 0.28f, 0f), Vector3.right, Vector3.up, 0.018f, 0.0036f, 16, 6);
            Hook(iron, new Vector3(0f, 0.2895f, 0f), Vector3.back, LanternOff);
            iron.Put(parent, "Iron", stuff, ShadowCastingMode.On, 0f);
        }

        /// <summary>The iron that a lantern hangs on by its handle, on a wall or a beam.</summary>
        /// <param name="top">The top of the handle; the wall lies +z of it, <paramref name="reach"/> metres off.</param>
        public static void LanternHook(Transform parent, Vector3 top, float reach, Material stuff)
        {
            var iron = new WaysOut.Skin();
            Hook(iron, top + Vector3.down * (HookWire + 0.004f), Vector3.forward, reach);
            iron.Put(parent, "Hook", stuff, ShadowCastingMode.On, 0f);
        }

        /// <summary>How far the plate of a hook goes up and down from the lowest point of its bend, metres.</summary>
        public const float HookUp = 0.0705f, HookDown = 0.1745f;
        private const float HookWire = 0.0066f;

        // A plate on the wall, an arm out of it that ends in a bend with its lowest point at "low", and a brace under that.
        private static void Hook(WaysOut.Skin iron, Vector3 low, Vector3 wall, float reach)
        {
            Vector3 P(float up, float before) => low + Vector3.up * up - wall * before;
            const float bend = 0.019f;
            Forged(iron, Vector3.right, 0.046f, 0.008f, P(-HookDown, 0.0035f - reach), P(HookUp, 0.0035f - reach));
            foreach (float up in new[] { 0.02f - HookDown, HookUp - 0.02f }) Rivet(iron, P(up, 0.0075f - reach), -wall, 0.009f);
            var arm = new List<Vector3> { P(0.0285f, -reach), P(0.0355f, reach * -0.667f), P(0.0385f, reach * -0.333f), P(0.0355f, -0.036f), P(0.0275f, -0.024f) };
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.PI * (1f + i / 8f);
                arm.Add(P(bend + Mathf.Sin(a) * bend, Mathf.Cos(a) * bend));
            }
            arm.Add(P(0.0275f, 0.021f));
            arm.Add(P(0.0335f, 0.027f));
            iron.Tube(arm, HookWire, 8);
            var brace = new List<Vector3>();
            Vector3 a0 = P(-0.1245f, 0.004f - reach), a1 = P(0.0005f, 0.008f - reach), a2 = P(0.0355f, reach * -0.417f);
            for (int i = 0; i <= 10; i++) brace.Add(Vector3.Lerp(Vector3.Lerp(a0, a1, i / 10f), Vector3.Lerp(a1, a2, i / 10f), i / 10f));
            iron.Tube(brace, 0.005f, 7);
        }

        // ---------------------------------------------------------------- how it is forged

        // Turned pieces, from their foot up: how far out, and how high. The collars a bar has over and under a rail, a knot half way up it, and what a leaf hangs by.
        private static readonly Vector2[] Collar = { new Vector2(0.0215f, 0f), new Vector2(0.024f, 0.004f), new Vector2(0.024f, 0.014f), new Vector2(0.019f, 0.02f), new Vector2(0.0135f, 0.022f) };
        private static readonly Vector2[] CollarBelow = { new Vector2(0.0135f, -0.022f), new Vector2(0.019f, -0.02f), new Vector2(0.024f, -0.014f), new Vector2(0.024f, -0.004f), new Vector2(0.0215f, 0f) };
        private static readonly Vector2[] Knot =
        {
            new Vector2(0.0135f, -0.036f), new Vector2(0.018f, -0.03f), new Vector2(0.018f, -0.026f), new Vector2(0.024f, -0.018f), new Vector2(0.028f, 0f), new Vector2(0.024f, 0.018f), new Vector2(0.018f, 0.026f),
            new Vector2(0.018f, 0.03f), new Vector2(0.0135f, 0.036f),
        };
        private static readonly Vector2[] Hinge = { new Vector2(0f, 0f), new Vector2(0.016f, 0.002f), new Vector2(0.019f, 0.006f), new Vector2(0.019f, 0.114f), new Vector2(0.016f, 0.118f), new Vector2(0f, 0.12f) };

        private static void Forged(WaysOut.Skin iron, Vector3 across, float wide, float thick, Vector3 from, Vector3 to, float cut = 0.0025f) => Forged(iron, across, wide, thick, new[] { from, to }, cut);

        // A bar with flat sides along a path, "wide" the way "across" points and "thick" the other way, its long edges taken off by "cut".
        private static void Forged(WaysOut.Skin iron, Vector3 across, float wide, float thick, Vector3[] path, float cut = 0.0025f)
        {
            float a = wide * 0.5f, b = thick * 0.5f;
            cut = Mathf.Min(cut, b * 0.6f);
            Vector2[] outline =
            {
                new Vector2(a - cut, b), new Vector2(a, b - cut), new Vector2(a, cut - b), new Vector2(a - cut, -b),
                new Vector2(cut - a, -b), new Vector2(-a, cut - b), new Vector2(-a, b - cut), new Vector2(cut - a, b),
            };
            int last = path.Length - 1;
            Vector3 Along(int i) => (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized;
            (Vector3 side, Vector3 over) Square(int i)
            {
                Vector3 side = Vector3.ProjectOnPlane(across, Along(i)).normalized;
                return (side, Vector3.Cross(Along(i), side));
            }
            for (int e = 0; e < outline.Length; e++)
            {
                Vector2 p = outline[e], q = outline[(e + 1) % outline.Length], off = new Vector2(q.y - p.y, p.x - q.x).normalized;
                if (Vector2.Dot(off, p + q) < 0f) off = -off;
                iron.Sheet(1, last, (end, i) =>
                {
                    (Vector3 side, Vector3 over) = Square(i);
                    Vector2 at = end == 0 ? p : q;
                    return (path[i] + side * at.x + over * at.y, side * off.x + over * off.y);
                }, Vector2.one);
            }
            foreach (int end in new[] { 0, last })
            {
                (Vector3 side, Vector3 over) = Square(end);
                iron.Flat(end == 0 ? -Along(end) : Along(end), Array.ConvertAll(outline, p => path[end] + side * p.x + over * p.y));
            }
        }

        // The head of a rivet, or a boss: "round" metres from its middle to its rim, and so high.
        private static void Rivet(WaysOut.Skin iron, Vector3 at, Vector3 looks, float round, float high = 0f)
        {
            if (high <= 0f) high = round * 0.6f;
            Vector3 right = Vector3.Cross(looks, Mathf.Abs(looks.y) < 0.9f ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(looks, right);
            iron.Sheet(8, 3, (side, ring) =>
            {
                float a = Mathf.PI * 0.25f * side, b = Mathf.PI * 0.5f * ring / 3f;
                Vector3 way = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                return (at + way * (round * Mathf.Cos(b)) + looks * (high * Mathf.Sin(b)), (way * (Mathf.Cos(b) * high) + looks * (Mathf.Sin(b) * round)).normalized);
            }, Vector2.one);
        }

        // A ring of wire that lies the ways "right" and "up" point.
        private static void Ring(WaysOut.Skin iron, Vector3 middle, Vector3 right, Vector3 up, float round, float wire, int bends, int sides)
        {
            var loop = new List<Vector3>();
            for (int i = 0; i <= bends; i++) loop.Add(middle + right * (Mathf.Cos(Mathf.PI * 2f * i / bends) * round) + up * (Mathf.Sin(Mathf.PI * 2f * i / bends) * round));
            iron.Tube(loop, wire, sides);
        }

        // A thing with four sides, from its foot up: how high, and half as wide as it is there. "Shape" says how wide and how deep it is for that.
        private static void Stack(WaysOut.Skin iron, Vector3 at, Quaternion turn, Vector2 shape, params (float y, float half)[] rows)
        {
            Vector3 P(float x, float z, int row) => at + turn * new Vector3(x * rows[row].half * shape.x, rows[row].y, z * rows[row].half * shape.y);
            for (int row = 0; row + 1 < rows.Length; row++)
                foreach ((float x, float z) in new[] { (1f, 0f), (-1f, 0f), (0f, 1f), (0f, -1f) })
                {
                    Vector3 a = P(x - z, z + x, row), b = P(x - z, z + x, row + 1), c = P(x + z, z - x, row + 1), d = P(x + z, z - x, row);
                    Vector3 looks = Vector3.Cross(b - a, d - a).normalized;
                    iron.Flat(Vector3.Dot(looks, turn * new Vector3(x, 0f, z)) < 0f ? -looks : looks, a, b, c, d);
                }
            foreach (int end in new[] { 0, rows.Length - 1 })
                iron.Flat(turn * (end == 0 ? Vector3.down : Vector3.up), P(-1f, -1f, end), P(-1f, 1f, end), P(1f, 1f, end), P(1f, -1f, end));
        }
    }
}
