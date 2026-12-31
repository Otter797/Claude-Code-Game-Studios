using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// The ward on the doors of a vault, as it is drawn: a double ring with teeth, within it six runes, then a ring, and in the middle the
    /// wheel of six petals that people cut into their doors with a pair of compasses to keep evil out. It is made to fit the doors: the
    /// outer ring goes round their barred windows, each rune is on sound wood, and all of them are within an arm's reach. Told in metres
    /// from its middle, as who stands before it sees it: x to the right, y up.
    /// <example><code>
    /// int part = WardFigure.Nearest(at, out float away);   // away: metres from the edge of its line, less than 0 in the line itself
    /// </code></example>
    /// </summary>
    public static class WardFigure
    {
        /// <summary>How many runes it has. They are counted clockwise from the top.</summary>
        public const int Runes = 6;
        /// <summary>Its parts: the rings and the wheel, in the order in which they go out, and from <see cref="FirstRune"/> on the runes.</summary>
        public const int OuterRing = 0, InnerRing = 1, Wheel = 2, FirstRune = 3, Rings = FirstRune, Parts = FirstRune + Runes;
        /// <summary>So far from its middle it is nowhere, metres.</summary>
        public const float Reach = 0.5f;

        // The rings, the wheel and the circle that the runes stand on: how large, and half the width of their lines, metres.
        private const float OuterFrom = 0.44f, OuterTo = 0.4625f, InnerRadius = 0.216f, WheelRadius = 0.186f, RuneRadius = 0.288f;
        private const float RingHalf = 0.0034f, ToothHalf = 0.002f, WheelHalf = 0.0028f, RuneHalf = 0.0048f;
        private const int Teeth = 36, Petals = 6;
        /// <summary>How wide and how high a rune is, metres.</summary>
        public static readonly Vector2 RuneSize = new Vector2(0.068f, 0.088f);

        // Each rune as the ends of its strokes, two and two, -0.5 to 0.5 across and up: "need", "man", "gift", "Ing", "birch" and "cattle".
        // The first and the fourth stand on the ledge where the two leaves meet, so they have nothing but their middle on its edges.
        private static readonly Vector2[][] Strokes =
        {
            new[] { P(0f, -0.5f), P(0f, 0.5f), P(-0.36f, 0.2f), P(0.36f, -0.1f) },
            new[] { P(-0.42f, -0.5f), P(-0.42f, 0.5f), P(0.42f, -0.5f), P(0.42f, 0.5f), P(-0.42f, 0.5f), P(0.42f, 0.02f), P(0.42f, 0.5f), P(-0.42f, 0.02f) },
            new[] { P(-0.42f, -0.5f), P(0.42f, 0.5f), P(-0.42f, 0.5f), P(0.42f, -0.5f) },
            new[] { P(0f, 0.5f), P(0.46f, 0f), P(0.46f, 0f), P(0f, -0.5f), P(0f, -0.5f), P(-0.46f, 0f), P(-0.46f, 0f), P(0f, 0.5f) },
            new[] { P(-0.3f, -0.5f), P(-0.3f, 0.5f), P(-0.3f, 0.5f), P(0.32f, 0.25f), P(0.32f, 0.25f), P(-0.3f, 0f), P(-0.3f, 0f), P(0.32f, -0.25f), P(0.32f, -0.25f), P(-0.3f, -0.5f) },
            new[] { P(-0.24f, -0.5f), P(-0.24f, 0.5f), P(-0.24f, 0.1f), P(0.4f, 0.5f), P(-0.24f, -0.2f), P(0.4f, 0.2f) },
        };

        private static Vector2 P(float across, float up) => new Vector2(across, up);

        /// <summary>The middle of a rune.</summary>
        public static Vector2 RuneAt(int rune) => Polar(RuneRadius, rune * 360f / Runes);

        /// <summary>Where a rune is touched: at its foot, so that what touches it does not hide it.</summary>
        public static Vector2 FootOf(int rune) => RuneAt(rune) - new Vector2(0f, RuneSize.y * 0.36f);

        /// <summary>A place on one of its rings, so far round it, 0 to 1, clockwise from the top; of the wheel it is the point of the petal there.</summary>
        public static Vector2 RimAt(int ring, float share) => ring == Wheel ? Polar(WheelRadius, Mathf.Floor(share * Petals) * 360f / Petals) : Polar(ring == OuterRing ? OuterTo : InnerRadius, share * 360f);

        /// <summary>Half the width of a part's lines, metres.</summary>
        public static float Half(int part) => part >= FirstRune ? RuneHalf : part == Wheel ? WheelHalf : RingHalf;

        // So many degrees clockwise from the top.
        private static Vector2 Polar(float radius, float degrees) => new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * radius;

        /// <summary>Which of its parts is the nearest there, and how far off that is.</summary>
        public static int Nearest(Vector2 at, out float away)
        {
            int nearest = OuterRing;
            away = Away(at, OuterRing);
            for (int part = 1; part < Parts; part++)
            {
                if (part >= FirstRune && (at - RuneAt(part - FirstRune)).magnitude - RuneSize.magnitude * 0.5f - RuneHalf > away) continue;   // no stroke of it can be nearer
                float own = Away(at, part);
                if (own < away) (nearest, away) = (part, own);
            }
            return nearest;
        }

        /// <summary>How far it is from there to the edge of the nearest line of a part, metres. Less than 0 = in that line.</summary>
        public static float Away(Vector2 at, int part)
        {
            float far = at.magnitude;
            switch (part)
            {
                case OuterRing: return Mathf.Min(Mathf.Min(Mathf.Abs(far - OuterFrom), Mathf.Abs(far - OuterTo)) - RingHalf, FromTeeth(at, far));
                case InnerRing: return Mathf.Abs(far - InnerRadius) - RingHalf;
                case Wheel: return FromPetals(at);
                default: return FromRune(at, part - FirstRune);
            }
        }

        // Between the two lines of the outer ring one runs to and fro.
        private static float FromTeeth(Vector2 at, float far)
        {
            const float Tooth = 360f / Teeth;
            float along = Mathf.PingPong(Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg + 360f, Tooth * 0.5f);   // each half of a tooth is like the first
            return FromLine(Polar(far, along), Polar(OuterFrom, 0f), Polar(OuterTo, Tooth * 0.5f)) - ToothHalf;
        }

        // The compasses are set as wide as the wheel, and stand on its rim: from there each draws a line through the wheel's middle, from rim to rim.
        private static float FromPetals(Vector2 at)
        {
            float away = float.MaxValue;
            for (int i = 0; i < Petals; i++)
            {
                float turn = i * 360f / Petals;
                Vector2 stands = Polar(WheelRadius, turn), from = at - stands;
                float own = Vector2.Angle(from, -stands) <= 60f ? Mathf.Abs(from.magnitude - WheelRadius)
                    : Mathf.Min((at - Polar(WheelRadius, turn - 60f)).magnitude, (at - Polar(WheelRadius, turn + 60f)).magnitude);
                away = Mathf.Min(away, own);
            }
            return away - WheelHalf;
        }

        private static float FromRune(Vector2 at, int rune)
        {
            Vector2[] ends = Strokes[rune];
            Vector2 own = at - RuneAt(rune);
            float away = float.MaxValue;
            for (int i = 0; i + 1 < ends.Length; i += 2) away = Mathf.Min(away, FromLine(own, Vector2.Scale(ends[i], RuneSize), Vector2.Scale(ends[i + 1], RuneSize)));
            return away - RuneHalf;
        }

        private static float FromLine(Vector2 at, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            return (at - (a + way * Mathf.Clamp01(Vector2.Dot(at - a, way) / Mathf.Max(way.sqrMagnitude, 1e-9f)))).magnitude;
        }
    }
}
