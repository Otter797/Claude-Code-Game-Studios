using System.IO;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The stone between a vault's ribs with its few odd ones made like the rest. The scan has one pale block in it, an orange stone,
    /// a red one and a light slab, and over a whole vault it repeats itself some forty times: one saw them in rows, like lamps.
    /// Only the colours are changed; the scan's bumps and shades are used as they are (see <see cref="ManorArt"/>).
    /// </summary>
    internal static class VaultSlates
    {
        private const string Scan = "Assets/Gravelight/Textures/Ceilings/castle_wall_slates_diff_2k.jpg", Even = "Assets/Gravelight/Textures/Ceilings/castle_wall_slates_even_diff_2k.jpg";
        // Raised whenever the recipe below changes, so that the picture is made again.
        private const string Stamp = "vault-slates-v1";
        private const int Size = 2048;

        // The odd ones: from the left and from the top, how wide and how high, texels; and how light each is to be, beside its neighbours.
        private static readonly (RectInt at, float light)[] Odd =
        {
            (new RectInt(260, 882, 230, 228), 0.92f), (new RectInt(-6, 416, 164, 118), 0.85f), (new RectInt(36, 612, 104, 106), 0.8f), (new RectInt(1762, 422, 276, 154), 1.15f),
        };
        // A stone's usual colour in this wall, in linear light; how round the corners of those are, and over how wide an edge they turn into what is round them, texels.
        private static readonly Vector3 Usual = new Vector3(0.138f, 0.122f, 0.094f);
        private const float Round = 34f, Soft = 9f;

        /// <summary>The picture, made when missing or out of date. Null when the scan is not there.</summary>
        internal static Texture2D Colours(bool force = false)
        {
            if (!force && ModelMaterials.IsMade(Even, Stamp)) return AssetDatabase.LoadAssetAtPath<Texture2D>(Even);
            if (!File.Exists(Scan)) return null;
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!picture.LoadImage(File.ReadAllBytes(Scan)) || picture.width != Size || picture.height != Size) return null;
                return ModelMaterials.SavePicture(Even, Evened(picture.GetPixels32()), Size, Size, true, false, TextureWrapMode.Repeat, Stamp);
            }
            finally
            {
                Object.DestroyImmediate(picture);
            }
        }

        private static Color32[] Evened(Color32[] texels)
        {
            var made = (Color32[])texels.Clone();
            foreach ((RectInt stone, float light) in Odd)
            {
                float mean = 0f;
                for (int y = stone.y; y < stone.yMax; y++)
                    for (int x = stone.x; x < stone.xMax; x++) mean += Light(texels[At(x, y)]) / (stone.width * stone.height);
                Vector2 middle = stone.center, half = new Vector2(stone.width, stone.height) * 0.5f - Vector2.one * Round;
                for (int y = stone.y - 12; y < stone.yMax + 12; y++)
                    for (int x = stone.x - 12; x < stone.xMax + 12; x++)
                    {
                        int at = At(x, y);
                        float u = (at % Size) / (float)Size, v = (at / Size) / (float)Size;
                        var off = new Vector2(Mathf.Abs(x + 0.5f - middle.x) - half.x, Mathf.Abs(y + 0.5f - middle.y) - half.y);
                        float outside = new Vector2(Mathf.Max(off.x, 0f), Mathf.Max(off.y, 0f)).magnitude + Mathf.Min(0f, Mathf.Max(off.x, off.y)) - Round;
                        outside += 14f * (RingNoise.Layered(6.7f, u * 60f, v * 60f, 60, 60) - 0.5f);
                        float share = 1f - Ramp(-Soft, 0f, outside);
                        if (share <= 0f) continue;
                        float own = Mathf.Pow(Light(texels[at]) / mean, 1.5f), clouds = 0.75f + 0.5f * RingNoise.Layered(12.9f, u * 28f, v * 46f, 28, 46);
                        Color32 was = texels[at];
                        var before = new Vector3(Mathf.GammaToLinearSpace(was.r / 255f), Mathf.GammaToLinearSpace(was.g / 255f), Mathf.GammaToLinearSpace(was.b / 255f));
                        Vector3 now = Vector3.Lerp(before, Usual * (light * own * clouds), share);
                        made[at] = Stored(new Vector3(Mathf.LinearToGammaSpace(now.x), Mathf.LinearToGammaSpace(now.y), Mathf.LinearToGammaSpace(now.z)));
                    }
            }
            return made;
        }

        // The texel at a place counted from the left and from the top; the picture repeats, and is stored from its foot up.
        private static int At(int x, int y) => (Size - 1 - (y % Size + Size) % Size) * Size + (x % Size + Size) % Size;

        private static float Light(Color32 c) => 0.21f * Mathf.GammaToLinearSpace(c.r / 255f) + 0.72f * Mathf.GammaToLinearSpace(c.g / 255f) + 0.07f * Mathf.GammaToLinearSpace(c.b / 255f);
    }
}
