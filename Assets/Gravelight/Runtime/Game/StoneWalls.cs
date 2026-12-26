using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// The walls of a room under a stone vault, which plaster and oak could never carry: coursed blocks from the floor to the
    /// springing, a plinth along their foot, and round every doorway a frame of dressed stones that go right through the wall: a
    /// lintel with an arch in the wall over it to take the load, or over a wide one an arch. Looks only: what one bumps into is
    /// the house's plain walls behind them.
    /// </summary>
    public static class StoneWalls
    {
        /// <summary>The group they stand in, under a map's "Structure", and what the name of every stretch of wall in it begins with.</summary>
        public const string Group = "StoneWork", Lining = "Lining_";
        /// <summary>How far the blocks stand in front of the plain wall's face, metres.</summary>
        public const float Proud = 0.03f;
        /// <summary>How far the plinth does: as far as the oak in other rooms, so that furniture stands off all walls alike. The door frames stand a little further out, over its ends.</summary>
        public const float PlinthProud = 0.1f, FrameProud = 0.112f;

        // A doorway wider than this has an arch: no stone spans it.
        private const float WidestLintel = 2.5f;
        // How far the frame's stones stand into the doorway, how much of their edge towards it is cut off, and how far behind the wall's far face they end.
        private const float Into = 0.025f, Cut = 0.045f;
        internal const float Short = 0.012f;
        // The stones beside a doorway: how far the long ones and the short ones reach, and about how high they are.
        private const float LongReach = 0.38f, ShortReach = 0.24f, JambStone = 0.4f;
        // How high a lintel is; how deep the stones of an arch are, how long, and how far it rises for its span.
        private const float LintelHigh = 0.34f, ArchDeep = 0.36f, ArchStone = 0.34f, ArchRise = 0.36f;
        // The arch in the wall over a lintel.
        private const float OverDeep = 0.26f, OverStone = 0.23f, OverRise = 0.4f, OverWider = 0.18f, OverProud = 0.048f;
        // The plinth: how long its stones are. On one pair of walls it is this much lower, or in the corners two tops would lie in one plane.
        private const float PlinthStone = 0.95f, Hair = 0.006f;

        /// <summary>A doorway in a side of a room: from where to where along it, and how far its frame goes back into the wall, metres.</summary>
        public readonly struct Doorway
        {
            public readonly float From, To, Through;

            public Doorway(float from, float to, float through) => (From, To, Through) = (from, to, through);
        }

        /// <summary>Builds one side of a room.</summary>
        /// <param name="face">The middle of the plain wall's face, at the floor.</param>
        /// <param name="outward">From the room into the wall.</param>
        /// <param name="along">Along the wall; <paramref name="doors"/> are measured this way from <paramref name="face"/>, in order.</param>
        /// <param name="half">Half the length of that face, metres.</param>
        /// <param name="high">The height of the walls, metres.</param>
        /// <param name="head">The height of a doorway, metres.</param>
        /// <param name="first">This side runs through the corners, and the ones square to it stop against it.</param>
        public static void Build(Transform parent, string name, Vector3 face, Vector3 outward, Vector3 along, float half, float high, float head,
            IReadOnlyList<Doorway> doors, bool first, Material blocks, Material dressed)
        {
            // The blocks: a stretch between one doorway and the next, and one over each.
            float end = first ? half : half - Proud, top = high - 0.04f;
            int number = 0;
            void Stretch(float from, float to, float foot)
            {
                if (to - from < 0.01f) return;
                Vector3 at = face - outward * (Proud * 0.5f) + along * ((from + to) * 0.5f) + Vector3.up * ((foot + top) * 0.5f);
                Vector3 size = new Vector3(Mathf.Abs(along.x), 0f, Mathf.Abs(along.z)) * (to - from) + new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z)) * Proud + Vector3.up * (top - foot);
                GameObject wall = ArenaBuilder.Primitive(PrimitiveType.Cube, $"{Lining}{name}_{number++}", parent, at, size, blocks);
                wall.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;   // the wall behind it throws the shadow
                wall.isStatic = true;
            }
            const float under = -0.02f;
            float cursor = -end;
            foreach (Doorway door in doors)
            {
                Stretch(cursor, door.From - 0.01f, under);
                Stretch(door.From - 0.01f, door.To + 0.01f, head - 0.01f);
                cursor = door.To + 0.01f;
            }
            Stretch(cursor, end, under);

            // The plinth, from one door frame to the next.
            var plinth = new Masonry();
            float low = first ? 0f : -Hair, reach = ShortReach * 0.5f;   // its ends are inside the door frames' stones
            List<Masonry.Point> foot = Masonry.Outline(Masonry.Flat(new Vector2(PlinthProud, under), new Vector2(PlinthProud, 0.2f + low)),
                Masonry.Flat(new Vector2(PlinthProud, 0.2f + low), new Vector2(0.05f, 0.252f + low)), Masonry.Flat(new Vector2(0.05f, 0.252f + low), new Vector2(Proud - 0.005f, 0.262f + low)));
            int run = Kind(name);
            cursor = -half;
            for (int i = 0; i <= doors.Count; i++)
            {
                float to = i < doors.Count ? doors[i].From - reach : half;
                plinth.Run(Masonry.Straight(face + along * cursor, along, -outward, Vector3.up), to - cursor, PlinthStone, foot, run + i);
                if (i < doors.Count) cursor = doors[i].To + reach;
            }
            plinth.Put(parent, "Plinth_" + name, dressed, ShadowCastingMode.Off);

            for (int i = 0; i < doors.Count; i++)
            {
                var frame = new Masonry();
                Frame(frame, face + along * ((doors[i].From + doors[i].To) * 0.5f), outward, along, doors[i].To - doors[i].From, head, doors[i].Through, run + 40 * (i + 1));
                frame.Put(parent, $"Frame_{name}_{i}", dressed);
            }
        }

        // Round a doorway: "face" is the middle of its foot, in the plane of the plain wall's face.
        private static void Frame(Masonry stones, Vector3 face, Vector3 outward, Vector3 along, float wide, float head, float through, int kind)
        {
            Vector3 room = -outward;
            float half = wide * 0.5f, back = Short - through;
            bool arched = wide > WidestLintel;
            float spring = head - 0.02f - (arched ? ArchRise : 0f);

            // The stones on either side, long and short in turn, and not alike on both.
            int courses = Mathf.Max(2, Mathf.RoundToInt(spring / JambStone));
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < courses; i++)
                {
                    float from = spring * i / courses, to = spring * (i + 1) / courses, reach = (i % 2 == 0) == (side > 0f) ? LongReach : ShortReach;
                    stones.Run(Masonry.Straight(face + along * (side * half) + Vector3.up * from, Vector3.up, along * side, room), to - from, to - from,
                        Round(reach, 0f, FrameProud, back, -Into, Cut, Into + 0.03f), kind + i + (side > 0f ? 20 : 0), ends: true);
                }

            if (!arched)
            {
                float over = half + LongReach - 0.03f;
                List<Masonry.Point> lintel = Masonry.Outline(Masonry.Flat(new Vector2(back, 0.05f), new Vector2(back, 0f)), Masonry.Flat(new Vector2(back, 0f), new Vector2(FrameProud - Cut, 0f)), Masonry.Flat(new Vector2(FrameProud - Cut, 0f), new Vector2(FrameProud, Cut)),
                    Masonry.Flat(new Vector2(FrameProud, Cut), new Vector2(FrameProud, LintelHigh - 0.02f)), Masonry.Flat(new Vector2(FrameProud, LintelHigh - 0.02f), new Vector2(Proud - 0.01f, LintelHigh)));
                stones.Run(Masonry.Straight(face - along * over + Vector3.up * spring, along, room, Vector3.up), over * 2f, over * 2f, lintel, kind + 38, ends: true);
                Bow(stones, face + Vector3.up * (spring + LintelHigh), room, along, half + OverWider, OverRise, OverDeep, OverStone, OverProud, 0f, 0.008f, kind + 39);
                return;
            }

            // The stone an arch springs from: behind the arch, a little less proud than it.
            foreach (float side in new[] { -1f, 1f })
                stones.Run(Masonry.Straight(face + along * (side * half) + Vector3.up * spring, Vector3.up, along * side, room), ArchRise + 0.1f, 1f,
                    Round(LongReach, 0f, FrameProud - 0.015f, back + 0.01f, 0f, Cut, 0f), kind + 36 + (side > 0f ? 1 : 0), ends: true);
            Bow(stones, face + Vector3.up * spring, room, along, half - Into, ArchRise, ArchDeep, ArchStone, FrameProud, back, Cut, kind + 38);
            // And a moulding over it that throws the damp off.
            float radius = Radius(half - Into, ArchRise) + ArchDeep, angle = Mathf.Asin((half - Into) / Radius(half - Into, ArchRise));
            List<Masonry.Point> hood = Masonry.Outline(Masonry.Flat(new Vector2(0.075f, 0.02f), new Vector2(0.075f, 0.07f)), Masonry.Flat(new Vector2(0.075f, 0.07f), new Vector2(0.045f, 0.135f)),
                Masonry.Flat(new Vector2(0.045f, 0.135f), new Vector2(0.015f, 0.135f)), Masonry.Hollow(new Vector2(-0.01f, 0.135f), 0.025f, 0.035f, 0f, -90f, 4));
            stones.Run(Bowed(face + Vector3.up * spring, along, half - Into, ArchRise, radius, room), radius * angle * 2f, 0.7f, hood, kind + 39, ends: true, curved: true);
        }

        // What one sees of a stone beside or over a doorway, cut across: its side towards the wall, its face, the edge cut off, its side in the
        // doorway, and as much of its back as shows in the doorway from the room behind.
        private static List<Masonry.Point> Round(float reach, float behind, float proud, float back, float into, float cut, float shows)
        {
            List<Masonry.Point> outline = Masonry.Outline(Masonry.Flat(new Vector2(reach, behind), new Vector2(reach, proud)), Masonry.Flat(new Vector2(reach, proud), new Vector2(into + cut, proud)),
                Masonry.Flat(new Vector2(into + cut, proud), new Vector2(into, proud - cut)), Masonry.Flat(new Vector2(into, proud - cut), new Vector2(into, back)));
            if (shows > 0f) outline.AddRange(Masonry.Flat(new Vector2(into, back), new Vector2(into + shows, back)));
            return outline;
        }

        // An arch over a span: part of a circle, its stones square to it. "foot" is the middle of the line it springs from.
        private static void Bow(Masonry stones, Vector3 foot, Vector3 room, Vector3 along, float half, float rise, float deep, float stone, float proud, float back, float cut, int kind)
        {
            float radius = Radius(half, rise), angle = Mathf.Asin(half / radius);
            int count = Mathf.Max(3, Mathf.RoundToInt(radius * angle * 2f / stone) | 1);   // odd: there is a keystone
            stones.Run(Bowed(foot, along, half, rise, radius, room), radius * angle * 2f, radius * angle * 2f / count, Round(deep, 0f, proud, back, 0f, cut, back < 0f ? deep : 0f), kind, ends: true, curved: true);
        }

        private static float Radius(float half, float rise) => (half * half + rise * rise) / (2f * rise);

        // The line of such an arch, or one round the same middle, from left to right.
        private static System.Func<float, Masonry.Place> Bowed(Vector3 foot, Vector3 along, float half, float rise, float radius, Vector3 room)
        {
            float whole = Radius(half, rise), sin = half / whole, cos = Mathf.Sqrt(1f - sin * sin);
            Vector3 middle = foot + Vector3.up * (rise - whole);
            return Masonry.Arc(middle, Vector3.up * cos - along * sin, along * cos + Vector3.up * sin, radius, room);
        }

        // A number from a name, always the same.
        private static int Kind(string name)
        {
            int kind = 17;
            foreach (char c in name) kind = (kind * 31 + c) % 9973;
            return kind;
        }
    }
}
