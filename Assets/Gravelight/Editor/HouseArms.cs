using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The arms of the house, drawn here: an ash tree standing over a ford, for Ashford; and the sign of its chapel, a candle
    /// with rays about its flame. Each is a list of strokes laid down in metres; <see cref="Ink"/> puts them on a sheet for a painter to read.
    /// <example><code>
    /// StrokeSheet gold = HouseArms.Ink(HouseArms.Tree(new Vector2(0.62f, 1.4f), 0.6f), 2048, 2.5f);   // the sheet covers 2.5 m
    /// </code></example>
    /// </summary>
    internal static class HouseArms
    {
        /// <summary>A straight stroke: from where to where, and half how wide it is at either end, metres.</summary>
        internal readonly struct Stroke
        {
            internal readonly Vector2 From, To, Half;

            internal Stroke(Vector2 from, Vector2 to, float halfFrom, float halfTo)
            {
                From = from;
                To = to;
                Half = new Vector2(halfFrom, halfTo);
            }
        }

        /// <summary>The tree and the ford, about <paramref name="middle"/>: some 1.3 times <paramref name="size"/> wide and 1.9 times as high.</summary>
        internal static List<Stroke> Tree(Vector2 middle, float size)
        {
            var strokes = new List<Stroke>();
            Vector2 P(float x, float y) => middle + new Vector2(x, y) * size;
            // The trunk and its roots.
            Curve(strokes, P(0f, -0.36f), P(0.025f, -0.15f), P(0f, 0.12f), 0.04f * size, 0.024f * size);
            Curve(strokes, P(0f, 0.12f), P(-0.01f, 0.4f), P(0f, 0.7f), 0.024f * size, 0.007f * size);
            foreach (Vector2 root in new[] { new Vector2(-0.3f, -0.45f), new Vector2(-0.15f, -0.5f), new Vector2(0.16f, -0.5f), new Vector2(0.31f, -0.44f) })
                Curve(strokes, P(0f, -0.33f), P(root.x * 0.55f, -0.36f), P(root.x, root.y), 0.03f * size, 0.004f * size);
            // Four boughs a side, with leaves in pairs and one at the end, as an ash has them.
            var boughs = new[]
            {
                (new Vector2(0f, -0.06f), new Vector2(0.24f, -0.04f), new Vector2(0.44f, 0.1f)), (new Vector2(0f, 0.05f), new Vector2(0.3f, 0.12f), new Vector2(0.53f, 0.36f)),
                (new Vector2(0f, 0.17f), new Vector2(0.2f, 0.28f), new Vector2(0.4f, 0.62f)), (new Vector2(0f, 0.3f), new Vector2(0.1f, 0.45f), new Vector2(0.2f, 0.8f)),
            };
            foreach ((Vector2 a, Vector2 b, Vector2 c) in boughs)
                foreach (float side in new[] { 1f, -1f })
                {
                    Vector2 from = P(a.x * side, a.y), bend = P(b.x * side, b.y), to = P(c.x * side, c.y);
                    Curve(strokes, from, bend, to, 0.017f * size, 0.0045f * size);
                    for (int i = 0; i < 4; i++)
                    {
                        float t = 0.42f + 0.157f * i, heading = Heading(On(from, bend, to, t + 0.05f) - On(from, bend, to, t));
                        foreach (float turn in new[] { 52f, -52f }) Leaf(strokes, On(from, bend, to, t), heading + turn, (0.15f - 0.012f * i) * size, 0.026f * size);
                    }
                    Leaf(strokes, On(from, bend, to, 0.97f), Heading(to - On(from, bend, to, 0.97f)), 0.17f * size, 0.028f * size);
                }
            foreach (float y in new[] { 0.45f, 0.57f, 0.69f })
                foreach (float turn in new[] { 50f, -50f }) Leaf(strokes, P(0f, y), 90f + turn, 0.13f * size, 0.024f * size);
            Leaf(strokes, P(0f, 0.7f), 90f, 0.18f * size, 0.028f * size);
            // The ford: three waves, each shorter than the one above it.
            for (int k = 0; k < 3; k++)
            {
                const int steps = 48;
                float y = -0.62f - 0.12f * k, half = 0.62f - 0.11f * k;
                Vector2 At(int i)
                {
                    float x = Mathf.Lerp(-half, half, (float)i / steps);
                    return P(x, y + 0.028f * Mathf.Sin(x * 2f * Mathf.PI / 0.31f + k * 1.3f));
                }
                float Thick(int i) => 0.021f * size * Mathf.Min(1f, 0.15f + 6f * Mathf.Min(i, steps - i) / steps);
                for (int i = 0; i < steps; i++) strokes.Add(new Stroke(At(i), At(i + 1), Thick(i), Thick(i + 1)));
            }
            return strokes;
        }

        /// <summary>
        /// The chapel's candle, burning in its dish, with rays round the flame, straight ones and waved ones by turns. It reaches
        /// 0.95 times <paramref name="size"/> to either side of <paramref name="middle"/>, and 1.15 times above and 1.05 times below it.
        /// </summary>
        internal static List<Stroke> Light(Vector2 middle, float size)
        {
            var strokes = new List<Stroke>();
            Vector2 P(float x, float y) => middle + new Vector2(x, y) * size;
            void Bar(float x0, float y0, float x1, float y1, float half, float to = -1f) => strokes.Add(new Stroke(P(x0, y0), P(x1, y1), half * size, (to < 0f ? half : to) * size));
            // The candle, what has run down it, and its dish.
            Bar(0f, -0.24f, 0f, -0.84f, 0.09f);
            Bar(-0.085f, -0.2f, -0.087f, -0.46f, 0.022f, 0.032f);
            Bar(0.082f, -0.22f, 0.086f, -0.36f, 0.02f, 0.03f);
            Bar(-0.3f, -0.88f, 0.3f, -0.88f, 0.036f);
            Bar(-0.13f, -0.98f, 0.13f, -0.98f, 0.034f);
            Bar(0f, -0.2f, 0.004f, -0.03f, 0.014f, 0.01f);
            // The flame: a tongue whose tip leans, and a lick beside it.
            Tongue(strokes, P(0f, -0.06f), P(-0.045f, 0.26f), P(0.055f, 0.62f), 0.165f * size, 0.3f);
            Tongue(strokes, P(0.05f, -0.02f), P(0.17f, 0.1f), P(0.155f, 0.34f), 0.066f * size, 0.36f);
            // The rays, all but those that would cross the candle.
            const int rays = 11, bends = 14;
            Vector2 heart = P(0f, 0.22f);
            for (int i = 0; i < rays; i++)
            {
                Vector2 out_ = Way(90f + (i - rays / 2) * 22.5f), across = new Vector2(-out_.y, out_.x);
                if (i % 2 == 1)
                {
                    strokes.Add(new Stroke(heart + out_ * (0.47f * size), heart + out_ * (0.92f * size), 0.042f * size, 0.002f * size));
                    continue;
                }
                Vector2 At(int k)
                {
                    float share = (float)k / bends;
                    return heart + (out_ * (0.47f + 0.36f * share) + across * (0.05f * Mathf.Sin(share * Mathf.PI * 2f) * Mathf.Sqrt(share))) * size;
                }
                float Thick(int k) => (0.03f * (1f - (float)k / bends) + 0.002f) * size;
                for (int k = 0; k < bends; k++) strokes.Add(new Stroke(At(k), At(k + 1), Thick(k), Thick(k + 1)));
            }
            return strokes;
        }

        // A tongue of flame along a bend: widest a share of the way up, and running out to a point.
        private static void Tongue(List<Stroke> strokes, Vector2 foot, Vector2 bend, Vector2 tip, float half, float widest)
        {
            const int slices = 28;
            float Wide(float share) => Mathf.Max(0.0006f, half * (share < widest ? Mathf.Sin(share / widest * Mathf.PI * 0.5f) : Mathf.Pow(1f - (share - widest) / (1f - widest), 1.15f)));
            for (int k = 0; k < slices; k++)
            {
                float from = (float)k / slices, to = (k + 1f) / slices;
                strokes.Add(new Stroke(On(foot, bend, tip, from), On(foot, bend, tip, to), Wide(from), Wide(to)));
            }
        }

        /// <summary>
        /// The strokes on a sheet of <paramref name="size"/> dots a side that covers <paramref name="metres"/>, its lower left
        /// corner at 0, 0; each <paramref name="more"/> metres wider on both sides, for the dark line round them.
        /// </summary>
        internal static StrokeSheet Ink(IReadOnlyList<Stroke> strokes, int size, float metres, float more = 0f)
        {
            var sheet = new StrokeSheet(size, false);
            float dots = size / metres;
            foreach (Stroke s in strokes) sheet.Line(s.From / metres, s.To / metres, (s.Half + Vector2.one * more) * dots, Vector2.one);
            return sheet;
        }

        private static Vector2 Way(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
        private static float Heading(Vector2 way) => Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
        private static Vector2 On(Vector2 a, Vector2 b, Vector2 c, float t) => (1f - t) * (1f - t) * a + 2f * t * (1f - t) * b + t * t * c;

        private static void Curve(List<Stroke> strokes, Vector2 a, Vector2 b, Vector2 c, float from, float to)
        {
            const int steps = 10;
            for (int i = 0; i < steps; i++)
                strokes.Add(new Stroke(On(a, b, c, (float)i / steps), On(a, b, c, (i + 1f) / steps), Mathf.Lerp(from, to, (float)i / steps), Mathf.Lerp(from, to, (i + 1f) / steps)));
        }

        private static void Leaf(List<Stroke> strokes, Vector2 at, float heading, float length, float wide)
        {
            Vector2 way = Way(heading), belly = at + way * (length * 0.45f);
            strokes.Add(new Stroke(at, belly, 0.002f, wide));
            strokes.Add(new Stroke(belly, at + way * length, wide, 0.0008f));
        }
    }
}
