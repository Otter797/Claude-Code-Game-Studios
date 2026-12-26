using System.IO;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The wood of the house's beams and posts: solid oak, squared with an adze and cracked along its grain as it dried. There was
    /// no scan of any (the timbers wore an old door's, moulded and studded), so its pictures are put together here from the scan of
    /// sawn boards: the boards' faces without the joints between them, laid over each other's edges until no joint shows; then the
    /// cracks, and the shallow hollows the adze leaves. They are saved beside the scans and named as those are, and laid on like one
    /// (see <see cref="ManorArt"/>). The grain runs up them, and they cover as much as the scan does.
    /// </summary>
    internal static class HewnOak
    {
        /// <summary>What its pictures are called.</summary>
        internal const string Set = "hewn_oak";

        private const string Dir = "Assets/Gravelight/Textures/Ceilings/", Boards = Dir + "dark_wooden_planks", Oak = Dir + Set;
        private const string Colours = "_diff_2k.jpg", Bumps = "_nor_gl_2k.jpg", Shades = "_arm_2k.jpg";
        // Raised whenever the recipe below changes, so that the pictures are made again.
        private const string Stamp = "hewn-oak-v1";

        private const int Size = 2048;
        private const float Metre = Size / 2f;   // texels: the scan covers two

        // The boards of the scan that serve: the middle row of each, from its foot. Every one is clear of its joints for Reach rows either way.
        private static readonly int[] Middles = { 1607, 1379, 1146, 909, 677, 453 };
        private const int Reach = 94;
        // The strips laid side by side, each of one board; no two of one board touch, the last and the first neither.
        private static readonly int[] Strips = { 0, 3, 5, 1, 4, 2, 0, 5, 3, 1, 4, 2, 5, 3, 1 };
        // How far the line between two strips wanders, and how far on either side of it one passes into the other, texels.
        private const float Wander = 11f, Feather = 14f;

        // The colour of the oak, in linear light, how much of a board's own shade it keeps, and how much stronger its marks are than the scan's.
        private static readonly Vector3 Brown = new Vector3(0.165f, 0.118f, 0.077f);
        private const float OwnShade = 0.35f, Contrast = 1.25f;

        // The adze: how many of its hollows there are across and along the picture, and how deep they would be a whole hollow from their middle, metres.
        private const int HollowsAcross = 16, HollowsAlong = 11;
        private const float HollowDeep = 0.006f;

        // The cracks: how many, how long, half as wide as they get (texels) and how deep for their width.
        private const int Cracks = 30;
        private const float ShortCrack = 0.22f, LongCrack = 1.3f, NarrowCrack = 0.5f, WideCrack = 2.3f, CrackDeep = 0.0014f, SteepestCrack = 1.1f;

        /// <summary>Makes the pictures when they are missing or out of date. False when the scan they are made from is not there.</summary>
        internal static bool Make(bool force = false)
        {
            if (!force && ModelMaterials.IsMade(Oak + Colours, Stamp) && ModelMaterials.IsMade(Oak + Bumps, Stamp) && ModelMaterials.IsMade(Oak + Shades, Stamp)) return true;
            Color32[] colours = Read(Boards + Colours), bumps = Read(Boards + Bumps), shades = Read(Boards + Shades);
            if (colours == null || bumps == null || shades == null) return false;
            Paint(colours, bumps, shades, out Color32[] colour, out Color32[] bump, out Color32[] shade);
            ModelMaterials.SavePicture(Oak + Colours, colour, Size, Size, true, false, TextureWrapMode.Repeat, Stamp);
            ModelMaterials.SavePicture(Oak + Bumps, bump, Size, Size, false, false, TextureWrapMode.Repeat, Stamp);
            ModelMaterials.SavePicture(Oak + Shades, shade, Size, Size, false, false, TextureWrapMode.Repeat, Stamp);
            // What was made from the last ones: ManorArt makes it again.
            foreach (string made in new[] { "_mask.png", "_turned_diff.png", "_turned_nor.png", "_turned_mask.png" }) AssetDatabase.DeleteAsset(Oak + made);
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

        private static void Paint(Color32[] colours, Color32[] bumps, Color32[] shades, out Color32[] colour, out Color32[] bump, out Color32[] shade)
        {
            var light = new float[256];
            for (int i = 0; i < light.Length; i++) light[i] = Mathf.GammaToLinearSpace(i / 255f);
            Vector3[] usual = Shade(colours, light);
            (float[] cracked, float[] high) = CracksAndHollows();

            colour = new Color32[Size * Size];
            bump = new Color32[Size * Size];
            shade = new Color32[Size * Size];
            int count = Strips.Length;
            float step = (float)Size / count;
            var line = new float[count + 1];
            for (int y = 0; y < Size; y++)
            {
                for (int k = 0; k <= count; k++)
                    line[k] = k * step + Wander * (1.5f * RingNoise.At(3.7f * (k % count) + 5.5f, y * 7f / Size, 0f, 7, 997) + 0.5f * RingNoise.At(2.9f * (k % count) + 60.5f, y * 31f / Size, 0f, 31, 997) - 1f);
                for (int x = 0; x < Size; x++)
                {
                    int strip = Mathf.Min(count - 1, (int)(x / step)), other = strip;
                    float left = x - line[strip], right = line[strip + 1] - x, share = 0f;
                    if (left < Feather) (other, share) = (strip - 1, 1f - Ramp(-Feather, Feather, left));
                    else if (right < Feather) (other, share) = (strip + 1, 1f - Ramp(-Feather, Feather, right));
                    int a = From(strip, x, y, step, out int boardA, out float wayA), b = From(other, x, y, step, out int boardB, out float wayB);

                    int at = y * Size + x;
                    float crack = cracked[at], streak = 1f + 0.34f * (RingNoise.Layered(7.7f, x * 22f / Size, y * 2f / Size, 22, 2) - 0.5f);
                    var oak = new Vector3();
                    for (int c = 0; c < 3; c++)
                    {
                        float one = light[colours[a][c]] / usual[boardA][c], two = light[colours[b][c]] / usual[boardB][c];
                        oak[c] = Mathf.LinearToGammaSpace(Brown[c] * Mathf.Pow(Mathf.Lerp(one, two, share), Contrast) * streak * (1f - 0.86f * crack));
                    }
                    colour[at] = Stored(oak);

                    // The scan is turned over on its corner here: what leaned up there leans to the right, and what leaned right leans up.
                    Vector2 leanA = Lean(bumps[a]), leanB = Lean(bumps[b]);
                    var lean = Vector2.Lerp(new Vector2(leanA.y, leanA.x * wayA), new Vector2(leanB.y, leanB.x * wayB), share);
                    lean.x -= Rise(high, x - 1, y, x + 1, y);
                    lean.y -= Rise(high, x, y - 1, x, y + 1);
                    Vector3 n = new Vector3(lean.x, lean.y, 1f).normalized;
                    bump[at] = Stored((n + Vector3.one) * 0.5f);

                    float open = Mathf.Lerp(shades[a].r, shades[b].r, share) / 255f, rough = Mathf.Lerp(shades[a].g, shades[b].g, share) / 255f;
                    shade[at] = new Color32(Byte(open * (1f - 0.7f * crack)), Byte(Mathf.Lerp(rough + 0.03f, 0.95f, crack)), 0, 255);
                }
            }
        }

        // The texel of the scan a strip shows at a place, the board it is of, and whether it runs up the picture (1) or down it (-1).
        private static int From(int strip, int x, int y, float step, out int board, out float way)
        {
            int count = Strips.Length, own = (strip + count) % count;
            board = Strips[own];
            way = own % 4 < 2 ? 1f : -1f;
            int across = Mathf.Clamp(Mathf.RoundToInt(x - (strip + 0.5f) * step), -Reach, Reach);
            int along = (int)(Mathf.Repeat(own * 0.381966f + 0.13f, 1f) * Size) + (way > 0f ? y : Size - 1 - y);
            return (Middles[board] + across) * Size + along % Size;
        }

        // The mean colour of each board in linear light, some of the way to that of them all: what a texel is held against.
        private static Vector3[] Shade(Color32[] colours, float[] light)
        {
            var means = new Vector3[Middles.Length];
            Vector3 all = Vector3.zero;
            for (int board = 0; board < means.Length; board++)
            {
                double r = 0, g = 0, b = 0;
                for (int row = Middles[board] - Reach; row <= Middles[board] + Reach; row++)
                    for (int x = 0; x < Size; x++)
                    {
                        Color32 c = colours[row * Size + x];
                        r += light[c.r];
                        g += light[c.g];
                        b += light[c.b];
                    }
                means[board] = new Vector3((float)r, (float)g, (float)b) / ((2 * Reach + 1) * Size);
                all += means[board] / means.Length;
            }
            for (int board = 0; board < means.Length; board++) means[board] = Vector3.Lerp(means[board], all, OwnShade);
            return means;
        }

        // How far a normal leans to the right and up.
        private static Vector2 Lean(Color32 n) => new Vector2(n.r / 127.5f - 1f, n.g / 127.5f - 1f) / Mathf.Max(0.2f, n.b / 127.5f - 1f);

        // How steeply the wood rises from one texel to the next but one.
        private static float Rise(float[] high, int x0, int y0, int x1, int y1)
        {
            float from = high[(y0 + Size) % Size * Size + (x0 + Size) % Size], to = high[y1 % Size * Size + x1 % Size];
            return Mathf.Clamp((to - from) * Metre * 0.5f, -SteepestCrack, SteepestCrack);
        }

        // Where the wood is cracked, 0..1, and how high it stands, metres, with its cracks and the hollows of the adze.
        private static (float[] cracked, float[] high) CracksAndHollows()
        {
            var cracked = new float[Size * Size];
            var high = new float[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    high[y * Size + x] = HollowDeep * Hollow(x * (float)HollowsAcross / Size, y * (float)HollowsAlong / Size);
            for (int i = 0; i < Cracks; i++)
            {
                float Chance(int of) => RingNoise.At(i * 7f + 0.5f, of * 5f + 0.5f, 0.5f, 997, 997);
                // Most are short and thin; a few run far.
                float far = Mathf.InverseLerp(0.2f, 0.8f, Chance(1));
                far *= far;
                int length = Mathf.RoundToInt(Mathf.Lerp(ShortCrack, LongCrack, far) * Metre), start = (int)(Mathf.Repeat(i * 0.7548777f, 1f) * Size);
                float middle = Mathf.Repeat(i * 0.5698403f + 0.31f, 1f) * Size, wide = Mathf.Lerp(NarrowCrack, WideCrack, 0.25f * Mathf.InverseLerp(0.2f, 0.8f, Chance(2)) + 0.75f * far), slant = (Chance(3) - 0.5f) * 0.05f;
                for (int k = 0; k < length; k++)
                {
                    float along = (float)k / length, half = wide * Mathf.Pow(4f * along * (1f - along), 0.6f) * (0.6f + 0.8f * RingNoise.At(i * 3f + 0.5f, k / 23f, 7.5f, 997, 997));
                    float at = middle + slant * k + 13f * (RingNoise.At(i * 3f + 1.5f, k / 170f, 3.5f, 997, 997) - 0.5f) + 3.5f * (RingNoise.At(i * 3f + 2.5f, k / 19f, 5.5f, 997, 997) - 0.5f);
                    int y = (start + k) % Size;
                    for (int x = Mathf.FloorToInt(at - half - 1f); x <= at + half + 1f; x++)
                    {
                        float covers = Mathf.Clamp01(half + 0.5f - Mathf.Abs(x - at)) * Mathf.Clamp01(half * 1.6f);
                        if (covers <= 0f) continue;
                        int to = y * Size + (x % Size + Size) % Size;
                        if (covers <= cracked[to]) continue;
                        high[to] -= (covers - cracked[to]) * CrackDeep * Mathf.Max(0.5f, half);
                        cracked[to] = covers;
                    }
                }
            }
            return (cracked, high);
        }

        // The square of how far a place is from the middle of the nearest hollow, in hollows: it rises to a ridge where two of them meet.
        private static float Hollow(float x, float y)
        {
            int ix = (int)x, iy = (int)y;
            float nearest = float.MaxValue;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = (ix + dx + HollowsAcross) % HollowsAcross, cy = (iy + dy + HollowsAlong) % HollowsAlong;
                    float px = ix + dx + 0.2f + 0.6f * RingNoise.At(cx * 3f, cy * 3f, 11f, 997, 997) - x, py = iy + dy + 0.2f + 0.6f * RingNoise.At(cx * 3f, cy * 3f, 17f, 997, 997) - y;
                    nearest = Mathf.Min(nearest, px * px + py * py);
                }
            return nearest;
        }
    }
}
