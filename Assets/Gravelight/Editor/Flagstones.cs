using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The floor of the house's stone rooms: squared flagstones laid in courses, worn hollow by feet, no two quite level, their
    /// edges and some of their corners broken. There was no scan of any, so its pictures are put together here from the scan of a
    /// monastery's paving, whose slabs have every shape but real faces: each flag shows the face of one of them. They are saved
    /// beside the scans and named as those are, and laid on like one (see <see cref="ManorArt"/>).
    /// </summary>
    internal static class Flagstones
    {
        /// <summary>What its pictures are called, and how many metres they cover.</summary>
        internal const string Set = "flagstones";
        internal const float Metres = 4f;

        private const string Scans = "Assets/Gravelight/Textures/Scans/", Paving = Scans + "monastery_stone_floor/monastery_stone_floor", Flags = Scans + Set + "/" + Set;
        private const string Colours = "_diff_2k.jpg", Bumps = "_nor_gl_2k.jpg", Shades = "_arm_2k.jpg";
        // Raised whenever the recipe below changes, so that the pictures are made again.
        private const string Stamp = "flagstones-v2";

        private const int Size = 2048;
        private const float Metre = Size / Metres;   // texels

        // The faces of the scan's slabs that serve, each clear of its joints: from the left and from the top, how wide and how high, texels.
        // Some run on over the picture's edge, where it repeats.
        private static readonly RectInt[] Faces =
        {
            new RectInt(1050, 1048, 392, 354), new RectInt(1085, 1010, 290, 520), new RectInt(740, 690, 430, 250), new RectInt(385, 10, 440, 265),
            new RectInt(926, 14, 288, 318), new RectInt(1335, 130, 390, 205), new RectInt(1264, 404, 248, 336), new RectInt(470, 375, 250, 165),
            new RectInt(300, 680, 265, 265), new RectInt(376, 1050, 248, 212), new RectInt(700, 1300, 300, 270), new RectInt(875, 1740, 350, 185),
            new RectInt(1850, 770, 350, 210), new RectInt(1814, 1564, 292, 200), new RectInt(22, 362, 180, 268),
        };
        // The most a face is enlarged; past that it is mirrored at its edges, which shows, so it is only done where nothing else fits.
        private const float Largest = 1.6f;

        // The courses from the foot of the picture up: how high each is, and where the joints across it are, metres. No joint runs on into the next course.
        private static readonly (float high, float[] joints)[] Courses =
        {
            (0.62f, new[] { 0.30f, 1.05f, 2.00f, 2.62f, 3.45f }), (0.50f, new[] { 0.62f, 1.50f, 2.28f, 3.05f, 3.85f }),
            (0.58f, new[] { 0.15f, 0.98f, 1.82f, 2.70f, 3.40f }), (0.66f, new[] { 0.55f, 1.30f, 2.22f, 3.02f, 3.72f }),
            (0.48f, new[] { 0.05f, 0.85f, 1.72f, 2.48f, 3.35f }), (0.60f, new[] { 0.42f, 1.28f, 1.98f, 2.92f, 3.62f }),
            (0.56f, new[] { 0.78f, 1.60f, 2.42f, 3.20f, 3.92f }),
        };

        // The colour of the stone, in linear light; how much of its slab's own colour a flag keeps; how much stronger its marks are than the scan's.
        private static readonly Vector3 Stone = new Vector3(0.118f, 0.102f, 0.083f);
        private const float OwnShade = 0.45f, Contrast = 1.2f;
        // The dirt in the joints, linear light.
        private static readonly Vector3 Dirt = new Vector3(0.022f, 0.018f, 0.013f);

        // Half a joint's width, how far in from it a flag's edge is worn, metres, and how deep the edge and the joint lie.
        private const float JointHalf = 0.006f, EdgeWorn = 0.026f, EdgeDeep = 0.0055f, JointDeep = 0.011f;
        // How far a flag leans at most (its slope), how deep it is trodden in its middle, metres, and the steepest anything gets.
        private const float Lean = 0.013f, Trodden = 0.0032f, Steepest = 1.2f;

        private sealed class Flag
        {
            public Vector2 Middle, Half;   // texels
            public int Face;
            public float Scale;            // how much larger its face is shown than in the scan
            public int Turn;               // quarter turns
            public bool Flipped;
            public float Tone, Warm, Round;
            public Vector2 Slope;
            public readonly List<Vector3> Chips = new List<Vector3>();   // where, from its middle, and how large, texels
        }

        /// <summary>Makes the pictures when they are missing or out of date. False when the scan they are made from is not there.</summary>
        internal static bool Make(bool force = false)
        {
            if (!force && ModelMaterials.IsMade(Flags + Colours, Stamp) && ModelMaterials.IsMade(Flags + Bumps, Stamp) && ModelMaterials.IsMade(Flags + Shades, Stamp)) return true;
            Color32[] colours = Read(Paving + Colours), bumps = Read(Paving + Bumps), shades = Read(Paving + Shades);
            if (colours == null || bumps == null || shades == null) return false;
            Paint(colours, bumps, shades, out Color32[] colour, out Color32[] bump, out Color32[] shade);
            ModelMaterials.SavePicture(Flags + Colours, colour, Size, Size, true, false, TextureWrapMode.Repeat, Stamp);
            ModelMaterials.SavePicture(Flags + Bumps, bump, Size, Size, false, false, TextureWrapMode.Repeat, Stamp);
            ModelMaterials.SavePicture(Flags + Shades, shade, Size, Size, false, false, TextureWrapMode.Repeat, Stamp);
            AssetDatabase.DeleteAsset(Flags + "_mask.png");   // made from the last ones: ManorArt makes it again
            return true;
        }

        private static Color32[] Read(string path)
        {
            if (!File.Exists(path)) return null;
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                return picture.LoadImage(File.ReadAllBytes(path)) && picture.width == Size && picture.height == Size ? picture.GetPixels32() : null;
            }
            finally
            {
                Object.DestroyImmediate(picture);
            }
        }

        // ---- Which flag shows what ----

        // A number for something of a flag, 0..1.
        private static float Chance(int flag, int what) => RingNoise.At(flag * 3f + 0.5f, what * 5f + 0.5f, 0.5f, 997, 997);

        private static List<Flag> Lay()
        {
            var flags = new List<Flag>();
            var used = new int[Faces.Length];
            float foot = 0f;
            for (int course = 0; course < Courses.Length; course++)
            {
                (float high, float[] joints) = Courses[course];
                for (int k = 0; k < joints.Length; k++)
                {
                    float from = joints[k], to = k + 1 < joints.Length ? joints[k + 1] : joints[0] + Metres;
                    int number = flags.Count;
                    var flag = new Flag
                    {
                        Middle = new Vector2((from + to) * 0.5f, foot + high * 0.5f) * Metre,
                        Half = new Vector2(to - from, high) * (0.5f * Metre),
                        Tone = Mathf.Lerp(0.74f, 1.26f, Mathf.InverseLerp(0.2f, 0.8f, Chance(number, 1))),
                        Warm = (Chance(number, 2) - 0.5f) * 0.16f,
                        Round = Mathf.Lerp(5f, 16f, Chance(number, 3)),
                        Slope = new Vector2(Chance(number, 4) - 0.5f, Chance(number, 5) - 0.5f) * (2f * Lean),
                        Flipped = Chance(number, 6) > 0.5f,
                    };
                    // The face that fits it best: least enlarged, not shown often yet, and not that of a flag beside it.
                    float best = float.MaxValue;
                    for (int face = 0; face < Faces.Length; face++)
                        foreach (bool upright in new[] { false, true })
                        {
                            float wide = upright ? Faces[face].height : Faces[face].width, tall = upright ? Faces[face].width : Faces[face].height;
                            float scale = Mathf.Max(1f, flag.Half.x * 2f / wide, flag.Half.y * 2f / tall), cost = scale + 4f * Mathf.Max(0f, scale - Largest) + 0.55f * used[face] + 0.2f * Chance(number, 20 + face);
                            foreach (Flag other in flags)
                                if (other.Face == face && Near(other, flag)) cost += 10f;
                            if (cost >= best) continue;
                            best = cost;
                            flag.Face = face;
                            flag.Scale = Mathf.Min(scale, Largest);
                            flag.Turn = (upright ? 1 : 0) + (Chance(number, 7) > 0.5f ? 2 : 0);
                        }
                    used[flag.Face]++;
                    int chips = Mathf.FloorToInt(Mathf.InverseLerp(0.25f, 0.8f, Chance(number, 8)) * 2.6f);
                    for (int i = 0; i < chips; i++)
                    {
                        // Off a corner.
                        var way = new Vector2(Chance(number, 40 + i) > 0.5f ? 1f : -1f, Chance(number, 50 + i) > 0.5f ? 1f : -1f);
                        float size = Mathf.Lerp(10f, 40f, Mathf.Pow(Chance(number, 60 + i), 2f) * 1.6f);
                        flag.Chips.Add(new Vector3(way.x * (flag.Half.x + size * 0.3f), way.y * (flag.Half.y + size * 0.3f), size));
                    }
                    flags.Add(flag);
                }
                foot += high;
            }
            return flags;
        }

        private static bool Near(Flag a, Flag b)
        {
            float dx = Mathf.Abs(a.Middle.x - b.Middle.x), dy = Mathf.Abs(a.Middle.y - b.Middle.y);
            dx = Mathf.Min(dx, Size - dx);
            dy = Mathf.Min(dy, Size - dy);
            return dx < a.Half.x + b.Half.x + 40f && dy < a.Half.y + b.Half.y + 40f;
        }

        // ---- The pictures ----

        private static void Paint(Color32[] colours, Color32[] bumps, Color32[] shades, out Color32[] colour, out Color32[] bump, out Color32[] shade)
        {
            var light = new float[256];
            for (int i = 0; i < light.Length; i++) light[i] = Mathf.GammaToLinearSpace(i / 255f);
            Vector3[] usual = Usual(colours, light);
            List<Flag> flags = Lay();

            colour = new Color32[Size * Size];
            bump = new Color32[Size * Size];
            shade = new Color32[Size * Size];
            var high = new float[Size * Size];
            var leans = new Vector2[Size * Size];
            foreach (Flag flag in flags)
                for (int y = Mathf.RoundToInt(flag.Middle.y - flag.Half.y); y < Mathf.RoundToInt(flag.Middle.y + flag.Half.y); y++)
                    for (int x = Mathf.RoundToInt(flag.Middle.x - flag.Half.x); x < Mathf.RoundToInt(flag.Middle.x + flag.Half.x); x++)
                    {
                        int px = (x % Size + Size) % Size, py = (y % Size + Size) % Size, at = py * Size + px;
                        float u = (float)px / Size, v = (float)py / Size;
                        var from = new Vector2(x + 0.5f, y + 0.5f) - flag.Middle;
                        float inside = Inside(flag, from, u, v);   // texels from the flag's edge

                        // What its slab looks like there.
                        Look(flag, from, colours, bumps, shades, light, out Vector3 seen, out Vector2 lean, out float open, out float rough);
                        float clouds = RingNoise.Layered(4.4f, u * 5f, v * 5f, 5, 5), specks = RingNoise.At(9.7f, u * 210f, v * 210f, 210, 210), sand = RingNoise.At(15.1f, u * 600f, v * 600f, 600, 600);
                        float flagLight = flag.Tone * (0.84f + 0.32f * clouds);
                        // Dirt gathers along the edges, more in one place than in another.
                        float grime = (1f - Ramp(0f, 0.075f * Metre, inside)) * Ramp(0.3f, 0.75f, RingNoise.Layered(23.3f, u * 16f, v * 16f, 16, 16));
                        float joint = 1f - Ramp(-2.5f, 1.5f, inside);
                        var made = new Vector3();
                        for (int c = 0; c < 3; c++)
                        {
                            float own = Mathf.Pow(seen[c] / usual[flag.Face][c], Contrast), tint = 1f + flag.Warm * (1 - c);
                            float stone = Stone[c] * own * flagLight * tint * (1f - 0.5f * grime);
                            made[c] = Mathf.LinearToGammaSpace(Mathf.Lerp(stone, Dirt[c] * (0.6f + 0.8f * specks), joint));
                        }
                        colour[at] = Stored(made);

                        // How high it stands: level, but for its slope and the hollow in it; its edge worn off; then the joint.
                        float edge = 1f - Mathf.Clamp01(inside / (EdgeWorn * Metre));
                        float across = Mathf.Clamp(from.x / flag.Half.x, -1f, 1f), along = Mathf.Clamp(from.y / flag.Half.y, -1f, 1f);
                        float stands = Vector2.Dot(from, flag.Slope) / Metre - Trodden * (1f - across * across) * (1f - along * along) - EdgeDeep * edge * edge;
                        high[at] = Mathf.Lerp(stands, -JointDeep + 0.0022f * (specks - 0.5f) + 0.0012f * (sand - 0.5f), joint);
                        leans[at] = lean * (1f - joint);

                        // Feet have polished it, here more and there less, but not its edges.
                        float worn = Ramp(0.36f, 0.68f, RingNoise.Layered(31.9f, u * 6f, v * 6f, 6, 6)) * Ramp(0f, 0.09f * Metre, inside);
                        float dull = Mathf.Lerp(rough - 0.05f - 0.3f * worn + 0.1f * (specks - 0.5f), 0.96f, Mathf.Max(joint, 0.6f * grime));
                        float lit = open * Mathf.Lerp(1f, 0.82f, edge) * Mathf.Lerp(1f, 0.5f, joint);
                        shade[at] = new Color32(Byte(lit), Byte(dull), 0, 255);
                    }

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int at = y * Size + x;
                    var lean = leans[at] - new Vector2(Rise(high, x - 1, y, x + 1, y), Rise(high, x, y - 1, x, y + 1));
                    bump[at] = Stored((new Vector3(lean.x, lean.y, 1f).normalized + Vector3.one) * 0.5f);
                }
        }

        // How far a place lies inside a flag's edge, texels; less than 0 in the joint.
        private static float Inside(Flag flag, Vector2 from, float u, float v)
        {
            float wander = 5f * (RingNoise.At(41.2f, u * 26f, v * 26f, 26, 26) - 0.5f) + 3.4f * (RingNoise.At(47.6f, u * 90f, v * 90f, 90, 90) - 0.5f) + 1.8f * (RingNoise.At(52.3f, u * 260f, v * 260f, 260, 260) - 0.5f);
            Vector2 half = flag.Half - Vector2.one * (JointHalf * Metre + flag.Round), off = new Vector2(Mathf.Abs(from.x), Mathf.Abs(from.y)) - half;
            float outside = new Vector2(Mathf.Max(off.x, 0f), Mathf.Max(off.y, 0f)).magnitude + Mathf.Min(0f, Mathf.Max(off.x, off.y));
            float inside = flag.Round - outside;
            foreach (Vector3 chip in flag.Chips)
                inside = Mathf.Min(inside, new Vector2(from.x - chip.x, (from.y - chip.y) * 1.25f).magnitude - chip.z * (0.7f + 0.6f * RingNoise.At(58.4f, u * 40f, v * 40f, 40, 40)));
            return inside + wander;
        }

        // The face of a flag's slab at a place on it: its colour in linear light, how its normal leans to the right and up, how open and how rough it is.
        private static void Look(Flag flag, Vector2 from, Color32[] colours, Color32[] bumps, Color32[] shades, float[] light, out Vector3 colour, out Vector2 lean, out float open, out float rough)
        {
            RectInt face = Faces[flag.Face];
            Vector2 p = from / flag.Scale;
            if (flag.Flipped) p.x = -p.x;
            p = flag.Turn switch { 1 => new Vector2(p.y, -p.x), 2 => -p, 3 => new Vector2(-p.y, p.x), _ => p };
            // Past the edge of the slab's face it is mirrored.
            float x = Fold(p.x + face.width * 0.5f, face.width, out float wayX), y = Fold(p.y + face.height * 0.5f, face.height, out float wayY);
            float sx = face.x + x - 0.5f, sy = Size - (face.y + face.height) + y - 0.5f;   // the picture's rows are stored from its foot up
            int ix = Mathf.FloorToInt(sx), iy = Mathf.FloorToInt(sy);
            float fx = sx - ix, fy = sy - iy;
            colour = Vector3.zero;
            lean = Vector2.zero;
            open = rough = 0f;
            for (int k = 0; k < 4; k++)
            {
                int dx = k & 1, dy = k >> 1, at = ((iy + dy) % Size + Size) % Size * Size + ((ix + dx) % Size + Size) % Size;
                float share = (dx == 1 ? fx : 1f - fx) * (dy == 1 ? fy : 1f - fy);
                Color32 c = colours[at], n = bumps[at], s = shades[at];
                colour += new Vector3(light[c.r], light[c.g], light[c.b]) * share;
                lean += new Vector2(n.r / 127.5f - 1f, n.g / 127.5f - 1f) * (share / Mathf.Max(0.2f, n.b / 127.5f - 1f));
                open += s.r / 255f * share;
                rough += s.g / 255f * share;
            }
            lean = new Vector2(lean.x * wayX, lean.y * wayY);
            lean = flag.Turn switch { 1 => new Vector2(-lean.y, lean.x), 2 => -lean, 3 => new Vector2(lean.y, -lean.x), _ => lean };
            if (flag.Flipped) lean.x = -lean.x;
        }

        private static float Fold(float x, float wide, out float way)
        {
            float round = Mathf.Repeat(x, wide * 2f);
            way = round < wide ? 1f : -1f;
            return round < wide ? round : wide * 2f - round;
        }

        // The mean colour of each slab's face in linear light, some of the way to that of them all: what a texel is held against.
        private static Vector3[] Usual(Color32[] colours, float[] light)
        {
            var means = new Vector3[Faces.Length];
            Vector3 all = Vector3.zero;
            for (int i = 0; i < Faces.Length; i++)
            {
                RectInt face = Faces[i];
                double r = 0, g = 0, b = 0;
                for (int y = face.y; y < face.y + face.height; y++)
                    for (int x = face.x; x < face.x + face.width; x++)
                    {
                        Color32 c = colours[(Size - 1 - y) * Size + x % Size];
                        r += light[c.r];
                        g += light[c.g];
                        b += light[c.b];
                    }
                means[i] = new Vector3((float)r, (float)g, (float)b) / (face.width * face.height);
                all += means[i] / Faces.Length;
            }
            for (int i = 0; i < means.Length; i++) means[i] = Vector3.Lerp(means[i], all, OwnShade);
            return means;
        }

        // How steeply it rises from one texel to the next but one.
        private static float Rise(float[] high, int x0, int y0, int x1, int y1)
        {
            float from = high[(y0 + Size) % Size * Size + (x0 + Size) % Size], to = high[y1 % Size * Size + x1 % Size];
            return Mathf.Clamp((to - from) * Metre * 0.5f, -Steepest, Steepest);
        }
    }
}
