using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The floor of the house's timbered rooms: broad oak boards, sawn by hand and nailed to the joists under them, no two as broad
    /// and none quite flat, worn by feet, stained by their nails, with dirt in the gaps. (Until 2026-12-28 it was the scan of a modern
    /// parquet, narrow and varnished.) There was no scan of such a floor, so its pictures are put together here from the scan of the
    /// sawn boards that the ceilings show: each board is a stretch of one of those. They are saved beside the scans and named as
    /// those are, and laid on like one (see <see cref="ManorArt"/>). The boards run across the picture.
    /// </summary>
    internal static class FloorBoards
    {
        /// <summary>What its pictures are called, and how many metres they cover.</summary>
        internal const string Set = "oak_floor";
        internal const float Metres = 4f;

        private const string Floor = "Assets/Gravelight/Textures/Scans/" + Set + "/" + Set;
        private const string Colours = "_diff_2k.jpg", Bumps = "_nor_gl_2k.jpg", Shades = "_arm_2k.jpg";
        // Raised whenever the recipe below changes, so that the pictures are made again.
        private const string Stamp = "oak-floor-v1";

        private const int Size = 2048;
        private const float Metre = Size / Metres;   // texels: half the scan's, so that its marks are shown twice as large

        // The rows of boards from the foot of the picture up: how broad each is, metres, and over which joists its boards meet. Boards
        // side by side never end over the same one.
        private const int Joists = 7;
        private static readonly (float broad, int[] ends)[] Rows =
        {
            (0.30f, new[] { 1, 5 }), (0.25f, new[] { 3 }), (0.33f, new[] { 0, 4 }), (0.27f, new[] { 2, 6 }), (0.31f, new[] { 5 }),
            (0.24f, new[] { 1, 4 }), (0.29f, new[] { 3, 6 }), (0.33f, new[] { 0 }), (0.26f, new[] { 2, 5 }), (0.30f, new[] { 4 }),
            (0.23f, new[] { 1, 6 }), (0.32f, new[] { 0, 3 }), (0.28f, new[] { 2, 5 }), (0.29f, new[] { 4 }),
        };

        // The colour of the oak, in linear light, how much stronger its marks are than the scan's, and the brightest one of them may be.
        private static readonly Vector3 Oak = new Vector3(0.108f, 0.077f, 0.049f);
        private const float Contrast = 1.3f, Brightest = 1.9f;
        // The dirt in the gaps and the iron of the nails, linear light; and what the iron takes from the oak round it, which it turns blue-black.
        private static readonly Vector3 Dirt = new Vector3(0.012f, 0.009f, 0.006f), Iron = new Vector3(0.026f, 0.024f, 0.023f), Stain = new Vector3(0.84f, 0.79f, 0.7f);

        // Half a gap's width, how far in from it a board's edge is worn, metres, and how deep the edge and the gap lie.
        private const float GapHalf = 0.0028f, EdgeWorn = 0.013f, EdgeDeep = 0.003f, GapDeep = 0.01f;
        // How far a nail is from a board's long edge (of its breadth) and from its end, and how wide its head is (its radius), metres.
        private const float NailIn = 0.21f, NailFromEnd = 0.034f, NailHead = 0.0078f;

        private sealed class Board
        {
            public int Number, Scan;                 // which board of the scan it shows
            public int Left, Right, Foot, Top;       // texels: the first it has, and the first it no longer has
            public Vector2 Middle, Half;             // texels
            public int From;                         // where along that one it begins, texels
            public bool Turned, Flipped;             // end for end, side for side
            public float Tone, Warm;
            public float Level, Cup, Slope;          // how high it lies, how much higher its middle, metres; how it leans across
            public float Heart, Deep, Taper, Year;   // where the middle of the trunk was: across from its middle and under it, and how fast that changes; how thick a year's ring is
            public readonly List<Vector3> Knots = new List<Vector3>();   // where, from its middle, and how large, metres
        }

        /// <summary>Makes the pictures when they are missing or out of date. False when the scan they are made from is not there.</summary>
        internal static bool Make(bool force = false)
        {
            if (!force && ModelMaterials.IsMade(Floor + Colours, Stamp) && ModelMaterials.IsMade(Floor + Bumps, Stamp) && ModelMaterials.IsMade(Floor + Shades, Stamp)) return true;
            Color32[] colours = Scan(HewnOak.Boards + Colours, Size), bumps = Scan(HewnOak.Boards + Bumps, Size), shades = Scan(HewnOak.Boards + Shades, Size);
            if (colours == null || bumps == null || shades == null) return false;
            (Color32[] colour, Color32[] bump, Color32[] shade) = Paint(colours, bumps, shades);
            ModelMaterials.SavePicture(Floor + Colours, colour, Size, Size, true, false, TextureWrapMode.Repeat, Stamp);
            ModelMaterials.SavePicture(Floor + Bumps, bump, Size, Size, false, false, TextureWrapMode.Repeat, Stamp);
            ModelMaterials.SavePicture(Floor + Shades, shade, Size, Size, false, false, TextureWrapMode.Repeat, Stamp);
            AssetDatabase.DeleteAsset(Floor + "_mask.png");   // made from the last ones: ManorArt makes it again
            return true;
        }

        // ---- Which board lies where ----

        // A number for something of a board, 0..1.
        private static float Chance(int board, int what) => Mathf.InverseLerp(0.15f, 0.85f, RingNoise.At(board * 3f + 0.5f, what * 5f + 0.5f, 0.5f, 997, 997));

        // Where the middle of a joist is, metres; and where two boards of a row meet over it, which is never quite there.
        private static float Joist(int joist) => (joist + 0.5f) * Metres / Joists;
        private static float Meet(int row, int joist) => Joist(joist) + (Chance(row, 90 + joist) - 0.5f) * 0.024f;

        private static List<Board> Lay()
        {
            var boards = new List<Board>();
            var used = new int[HewnOak.Middles.Length];
            float foot = 0f;
            for (int row = 0; row < Rows.Length; row++)
            {
                (float broad, int[] ends) = Rows[row];
                for (int k = 0; k < ends.Length; k++)
                {
                    float from = Meet(row, ends[k]), to = k + 1 < ends.Length ? Meet(row, ends[k + 1]) : Meet(row, ends[0]) + Metres;
                    int n = boards.Count;
                    var board = new Board
                    {
                        Number = n,
                        Left = Mathf.RoundToInt(from * Metre),
                        Right = Mathf.RoundToInt(to * Metre),
                        Foot = Mathf.RoundToInt(foot * Metre),
                        Top = Mathf.RoundToInt((foot + broad) * Metre),
                        Middle = new Vector2((from + to) * 0.5f, foot + broad * 0.5f) * Metre,
                        Half = new Vector2(to - from, broad) * (0.5f * Metre),
                        From = (int)(Mathf.Repeat(n * 0.618034f + 0.2f, 1f) * Size),
                        Turned = Chance(n, 1) > 0.5f,
                        Flipped = Chance(n, 2) > 0.5f,
                        Tone = Mathf.Lerp(0.8f, 1.22f, Chance(n, 3)),
                        Warm = (Chance(n, 4) - 0.5f) * 0.14f,
                        Level = (Chance(n, 5) - 0.5f) * 0.002f,
                        Cup = Mathf.Lerp(-0.0018f, 0.0024f, Chance(n, 6)),
                        Slope = (Chance(n, 7) - 0.5f) * 0.018f,
                        Heart = (Chance(n, 8) - 0.5f) * 0.16f,
                        Deep = Mathf.Lerp(0.03f, 0.13f, Chance(n, 9)),
                        Taper = Mathf.Lerp(0.014f, 0.04f, Chance(n, 10)) * (Chance(n, 11) > 0.5f ? 1f : -1f),
                        Year = Mathf.Lerp(0.009f, 0.015f, Chance(n, 12)),
                    };
                    // One of the scan's boards that is not shown often yet, and by none of those beside it.
                    float best = float.MaxValue;
                    for (int scan = 0; scan < used.Length; scan++)
                    {
                        float cost = used[scan] + 0.6f * Chance(n, 20 + scan);
                        foreach (Board other in boards)
                            if (other.Scan == scan && Beside(other, board)) cost += 10f;
                        if (cost >= best) continue;
                        best = cost;
                        board.Scan = scan;
                    }
                    used[board.Scan]++;
                    int knots = (to - from > 2.5f ? 1 : 0) + (Chance(n, 13) > 0.7f ? 1 : 0);
                    for (int i = 0; i < knots; i++)
                        board.Knots.Add(new Vector3((Chance(n, 30 + i) - 0.5f) * 0.8f * (to - from), (Chance(n, 40 + i) - 0.5f) * 0.6f * broad, Mathf.Lerp(0.011f, 0.024f, Chance(n, 50 + i))));
                    boards.Add(board);
                }
                foot += broad;
            }
            return boards;
        }

        private static bool Beside(Board a, Board b)
        {
            float dx = Mathf.Abs(a.Middle.x - b.Middle.x), dy = Mathf.Abs(a.Middle.y - b.Middle.y);
            dx = Mathf.Min(dx, Size - dx);
            dy = Mathf.Min(dy, Size - dy);
            return dx < a.Half.x + b.Half.x + 8f && dy < a.Half.y + b.Half.y + 8f;
        }

        // ---- The pictures ----

        private static (Color32[] colour, Color32[] bump, Color32[] shade) Paint(Color32[] colours, Color32[] bumps, Color32[] shades)
        {
            var light = new float[256];
            for (int i = 0; i < light.Length; i++) light[i] = Mathf.GammaToLinearSpace(i / 255f);
            Vector3[] usual = HewnOak.Shade(colours, light);
            List<Board> boards = Lay();
            float[] split = Splits(boards), iron = new float[Size * Size], stain = new float[Size * Size];
            Nail(boards, iron, stain);

            Color32[] colour = new Color32[Size * Size], bump = new Color32[Size * Size], shade = new Color32[Size * Size];
            var high = new float[Size * Size];
            var leans = new Vector2[Size * Size];
            // No two boards share a texel, so that each can be painted by a processor of its own.
            Parallel.ForEach(boards, board =>
            {
                for (int y = board.Foot; y < board.Top; y++)
                    for (int x = board.Left; x < board.Right; x++)
                    {
                        int at = At(x, y);
                        float u = (at % Size + 0.5f) / Size, v = (at / Size + 0.5f) / Size;
                        var from = new Vector2(x + 0.5f, y + 0.5f) - board.Middle;
                        float inside = Inside(board, from, u, v), gap = 1f - Ramp(-1.1f, 1.1f, inside), crack = split[at] * (1f - iron[at]);
                        float ring = Rings(board, from, u, v, out float knot);

                        // The texel of the scan that it shows there.
                        int along = board.From + (board.Turned ? Mathf.FloorToInt(board.Half.x - from.x) : Mathf.FloorToInt(from.x + board.Half.x)), across = Mathf.FloorToInt(board.Flipped ? -from.y : from.y);
                        int seen = (HewnOak.Middles[board.Scan] + Mathf.Clamp(across, -HewnOak.Reach, HewnOak.Reach)) * Size + (along % Size + Size) % Size;

                        float clouds = RingNoise.Layered(4.4f, u * 5f, v * 5f, 5, 5), specks = RingNoise.At(9.7f, u * 230f, v * 230f, 230, 230);
                        float fibre = RingNoise.At(board.Number * 3f + 0.5f, u * 17f, v * 430f, 17, 430);
                        // Feet have worn it, here more and there less, but not along its edges, where the dirt gathers.
                        float worn = Ramp(0.38f, 0.66f, RingNoise.Layered(31.9f, u * 4f, v * 4f, 4, 4)) * Ramp(0f, 0.05f * Metre, inside);
                        float grime = (1f - Ramp(0f, 0.045f * Metre, inside)) * Ramp(0.28f, 0.72f, RingNoise.Layered(23.3f, u * 12f, v * 30f, 12, 30));
                        float shown = board.Tone * (0.84f + 0.32f * clouds) * (0.93f + 0.14f * fibre) * (1f - 0.32f * ring) * (1f + 0.12f * worn) * (1f - 0.45f * grime) * (1f - 0.6f * knot) * (1f - 0.88f * crack);
                        var made = new Vector3();
                        for (int c = 0; c < 3; c++)
                        {
                            float own = Mathf.Min(Brightest, Mathf.Pow(light[colours[seen][c]] / usual[board.Scan][c], Contrast));
                            float oak = Oak[c] * own * shown * (1f + board.Warm * (1 - c)) * (1f - Stain[c] * stain[at]);
                            made[c] = Mathf.LinearToGammaSpace(Mathf.Lerp(Mathf.Lerp(oak, Iron[c] * (0.7f + 0.6f * specks), iron[at]), Dirt[c] * (0.6f + 0.8f * specks), gap));
                        }
                        colour[at] = Stored(made);

                        // How high it stands: warped as it dried, its edges worn off, the years' hard wood left proud; then the gap.
                        float edge = 1f - Mathf.Clamp01(inside / (EdgeWorn * Metre)), over = Mathf.Clamp(from.y / board.Half.y, -1f, 1f);
                        float stands = board.Level + board.Cup * (1f - over * over) + board.Slope * from.y / Metre - EdgeDeep * edge * edge
                            + 0.0004f * ring - 0.0012f * worn - 0.003f * crack - 0.0011f * stain[at] + 0.0014f * iron[at];
                        high[at] = Mathf.Lerp(stands, -GapDeep + 0.002f * (specks - 0.5f), gap);
                        Vector2 lean = HewnOak.Lean(bumps[seen]);
                        leans[at] = new Vector2(board.Turned ? -lean.x : lean.x, board.Flipped ? -lean.y : lean.y) * ((1f - gap) * (1f - iron[at]));

                        Color32 s = shades[seen];
                        float dull = Mathf.Lerp(Mathf.Lerp(s.g / 255f + 0.12f - 0.17f * worn + 0.08f * (specks - 0.5f) - 0.03f * ring, 0.55f, iron[at]), 0.96f, Mathf.Max(gap, Mathf.Max(0.6f * grime, crack)));
                        float lit = s.r / 255f * Mathf.Lerp(1f, 0.8f, edge) * Mathf.Lerp(1f, 0.4f, gap) * (1f - 0.5f * crack);
                        shade[at] = new Color32(Byte(lit), Byte(dull), Byte(0.7f * iron[at] * (1f - gap)), 255);
                    }
            });

            Parallel.For(0, Size, y =>
            {
                for (int x = 0; x < Size; x++)
                {
                    int at = y * Size + x;
                    var lean = leans[at] - new Vector2(Flagstones.Rise(high, x - 1, y, x + 1, y), Flagstones.Rise(high, x, y - 1, x, y + 1));   // their pictures cover as much as these
                    bump[at] = Stored((new Vector3(lean.x, lean.y, 1f).normalized + Vector3.one) * 0.5f);
                }
            });
            return (colour, bump, shade);
        }

        // The texel at a place that may lie past the picture's edge, where it repeats.
        private static int At(int x, int y) => (y % Size + Size) % Size * Size + (x % Size + Size) % Size;

        // How far a place lies inside a board's edge, texels; less than 0 in the gap. No long edge is quite straight, and here and there a sliver has torn off along it.
        private static float Inside(Board board, Vector2 from, float u, float v)
        {
            float wander = 3f * (RingNoise.At(41.2f, u * 9f, v * 50f, 9, 50) - 0.5f) + 1.5f * (RingNoise.At(47.6f, u * 70f, v * 140f, 70, 140) - 0.5f);
            float torn = 3.4f * Ramp(0.62f, 0.86f, RingNoise.At(53.1f, u * 15f, v * 110f, 15, 110)) * (0.3f + 1.4f * RingNoise.At(58.7f, u * 170f, v * 260f, 170, 260));
            return Mathf.Min(board.Half.x - Mathf.Abs(from.x) + 0.4f * wander, board.Half.y - Mathf.Abs(from.y) + wander - torn) - GapHalf * Metre;
        }

        // How dark a year's ring is at a place, 0..1. A board sawn along a trunk shows them as arches within each other along its
        // middle and as lines along its edges; they run round a knot, whose own dark wood is told apart (0..1).
        private static float Rings(Board board, Vector2 from, float u, float v, out float knot)
        {
            float x = from.x / Metre, across = from.y / Metre - board.Heart, deep = board.Deep + board.Taper * x;
            float far = Mathf.Sqrt(across * across + deep * deep) + 0.016f * (RingNoise.At(board.Number * 3f + 0.5f, u * 6f, v * 16f, 6, 16) - 0.5f) + 0.005f * (RingNoise.At(board.Number * 3f + 1.5f, u * 24f, v * 80f, 24, 80) - 0.5f);
            knot = 0f;
            foreach (Vector3 k in board.Knots)
            {
                float dx = (x - k.x) * 0.6f, dy = from.y / Metre - k.y, off = (dx * dx + dy * dy) / (k.z * k.z);
                far += 2.2f * k.z * Mathf.Exp(-0.3f * off);
                knot = Mathf.Max(knot, 1f - Ramp(0.3f, 1.15f, Mathf.Sqrt(off)));
            }
            float year = Mathf.Repeat(far / board.Year, 1f);
            return Ramp(0.15f, 0.8f, year) * (1f - Ramp(0.84f, 1f, year));
        }

        // Where the boards have split as they dried, 0..1: from their ends inwards, along the grain.
        private static float[] Splits(List<Board> boards)
        {
            var split = new float[Size * Size];
            foreach (Board board in boards)
                for (int i = 0; i < 4; i++)
                {
                    float far = Mathf.InverseLerp(0.35f, 1f, Chance(board.Number, 60 + i));
                    int length = Mathf.RoundToInt(Mathf.Lerp(0.04f, 0.6f, far * far) * Metre), way = i % 2 == 0 ? 1 : -1;
                    float middle = board.Middle.y + (Chance(board.Number, 70 + i) - 0.5f) * 1.3f * board.Half.y, slant = (Chance(board.Number, 80 + i) - 0.5f) * 0.04f;
                    for (int k = 0; k < length && far > 0f; k++)
                    {
                        float half = Mathf.Lerp(0.7f, 1.6f, far) * Mathf.Sqrt(1f - (float)k / length) * (0.6f + 0.8f * RingNoise.At(board.Number * 5f + i, k / 21f, 7.5f, 997, 997));
                        float y = middle + slant * k + 7f * (RingNoise.At(board.Number * 5f + i, k / 110f, 3.5f, 997, 997) - 0.5f) + 2.4f * (RingNoise.At(board.Number * 5f + i, k / 17f, 5.5f, 997, 997) - 0.5f);
                        int x = Mathf.RoundToInt(board.Middle.x - way * board.Half.x) + way * k;
                        for (int row = Mathf.FloorToInt(y - half - 1f); row <= y + half + 1f; row++)
                        {
                            int at = At(x, row);
                            split[at] = Mathf.Max(split[at], Mathf.Clamp01(half + 0.5f - Mathf.Abs(row + 0.5f - y)) * Mathf.Clamp01(half * 1.4f));
                        }
                    }
                }
            return split;
        }

        // Two nails through each board into every joist it crosses, and two at each of its ends: their heads, and how the iron has stained the oak round them, 0..1.
        private static void Nail(List<Board> boards, float[] iron, float[] stain)
        {
            foreach (Board board in boards)
            {
                float left = (board.Middle.x - board.Half.x) / Metre, right = (board.Middle.x + board.Half.x) / Metre;
                var lines = new List<float> { left + NailFromEnd, right - NailFromEnd };
                for (int joist = 0; joist < 2 * Joists; joist++)
                    if (Joist(joist) > left + 0.2f && Joist(joist) < right - 0.2f) lines.Add(Joist(joist));
                for (int i = 0; i < 2 * lines.Count; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f, x = (lines[i / 2] + (Chance(board.Number, 100 + i) - 0.5f) * 0.018f) * Metre;
                    float y = board.Middle.y + side * (1f - 2f * NailIn) * board.Half.y + (Chance(board.Number, 130 + i) - 0.5f) * 0.026f * Metre;
                    float head = NailHead * Metre * Mathf.Lerp(0.82f, 1.15f, Chance(board.Number, 160 + i)), strong = Mathf.Lerp(0.35f, 0.95f, Chance(board.Number, 190 + i));
                    bool lost = Chance(board.Number, 220 + i) > 0.93f;   // only its hole is left
                    int reach = Mathf.CeilToInt(0.09f * Metre);
                    for (int dy = -reach; dy <= reach; dy++)
                        for (int dx = -reach; dx <= reach; dx++)
                        {
                            int at = At(Mathf.FloorToInt(x) + dx, Mathf.FloorToInt(y) + dy);
                            var off = new Vector2(Mathf.FloorToInt(x) + dx + 0.5f - x, Mathf.FloorToInt(y) + dy + 0.5f - y);
                            float far = off.magnitude, wide = new Vector2(off.x * 0.36f, off.y).sqrMagnitude / (0.0125f * 0.0125f * Metre * Metre);
                            stain[at] = Mathf.Max(stain[at], Mathf.Max(strong * Mathf.Exp(-wide), Mathf.Clamp01(head * (lost ? 0.6f : 1.35f) + 0.5f - far)));
                            if (!lost) iron[at] = Mathf.Max(iron[at], Mathf.Clamp01(head + 0.5f - far));
                        }
                }
            }
        }
    }
}
