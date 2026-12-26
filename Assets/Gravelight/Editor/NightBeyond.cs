using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The night as it is seen from under the ground, through a hatch, a fallen vault or the end of a drain (see
    /// <see cref="Gravelight.Game.WaysOut"/>): a hazy sky with the moon behind its clouds, and under it the roofs and towers of
    /// the city, black against it. The Undercity hangs in the dark and has no sky of its own to look out at.
    /// </summary>
    internal static class NightBeyond
    {
        private const string MaterialPath = "Assets/Gravelight/Materials/Night_Beyond.mat", PicturePath = "Assets/Gravelight/Textures/Night_Beyond.png";
        // Raised whenever the recipe below changes, so the picture is painted again.
        private const string Stamp = "night-beyond-v3";
        private const int Side = 1024;
        // How bright its brightest place is on the screen, 0..1. It gives no light of its own: that is the lamps' to do.
        private const float Brightest = 0.6f;

        /// <summary>Where on the picture the ground ends, 0..1 from below, and over what height no roof or tower rises.</summary>
        internal const float Horizon = 0.4f, OnlySky = 0.62f;

        // What the sky looks like at the horizon and high up, the edge of a cloud, and what lies in its shadow; shares of the brightest.
        private static readonly Vector3 Haze = new Vector3(0.15f, 0.27f, 0.5f), High = new Vector3(0.03f, 0.065f, 0.18f), Cloud = new Vector3(0.3f, 0.52f, 1f), Dark = new Vector3(0.008f, 0.013f, 0.026f);
        private static readonly Vector3 Lamp = new Vector3(1f, 0.55f, 0.2f);
        private static readonly Vector2 Moon = new Vector2(0.6f, 0.83f);

        /// <summary>What the night is made of. Null outside HDRP.</summary>
        internal static Material Make()
        {
            Shader unlit = Shader.Find("HDRP/Unlit");
            if (unlit == null) return null;
            Texture2D picture = ModelMaterials.IsMade(PicturePath, Stamp) ? AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath) : Paint();
            var night = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (night == null)
            {
                night = new Material(unlit);
                AssetDatabase.CreateAsset(night, MaterialPath);
            }
            night.shader = unlit;
            night.SetTexture("_UnlitColorMap", picture);
            night.SetColor("_UnlitColor", new Color(Brightest, Brightest, Brightest));
            HDMaterial.ValidateMaterial(night);
            EditorUtility.SetDirty(night);
            return night;
        }

        private static Texture2D Paint()
        {
            float[] near = Roofs(0.105f, 0.055f, 1), far = Roofs(0.045f, 0.03f, 2);
            var texels = new Color32[Side * Side];
            for (int y = 0; y < Side; y++)
                for (int x = 0; x < Side; x++)
                {
                    float u = (x + 0.5f) / Side, v = (y + 0.5f) / Side;
                    Vector3 c = v > Horizon + near[x] ? v > Horizon + far[x] ? Sky(u, v) : Vector3.Lerp(Dark, Haze, 0.3f) : Vector3.Lerp(Dark, Haze, 0.05f * Mathf.InverseLerp(Horizon - 0.1f, Horizon + 0.1f, v));
                    if (v < Horizon + near[x] - 0.012f && Window(x, y)) c = Lamp;
                    texels[y * Side + x] = new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(c.x)), Mathf.LinearToGammaSpace(Mathf.Clamp01(c.y)), Mathf.LinearToGammaSpace(Mathf.Clamp01(c.z)), 1f);
                }
            return ModelMaterials.SavePicture(PicturePath, texels, Side, Side, colour: true, cover: false, TextureWrapMode.Clamp, Stamp, fine: true);
        }

        private static Vector3 Sky(float u, float v)
        {
            float up = Mathf.Clamp01((v - Horizon) / (1f - Horizon)), toMoon = Vector2.Distance(new Vector2(u, v), Moon);
            Vector3 sky = Vector3.Lerp(Haze, High, Mathf.Pow(up, 0.55f));
            // Banks of cloud, longer than they are high, with bright rims where the moon stands behind them.
            float bank = RingNoise.Layered(2.6f, u * 4f, v * 9f, 4, 9), fine = RingNoise.Layered(6.4f, u * 11f, v * 23f, 11, 23);
            float thick = bank * 0.72f + fine * 0.28f, cover = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.62f, thick)), rim = cover * (1f - cover) * 4f;
            float glow = Mathf.Exp(-toMoon * toMoon / 0.035f), wide = Mathf.Exp(-toMoon * toMoon / 0.16f);
            sky += Star(u, v) * (1f - cover) * Mathf.InverseLerp(0.05f, 0.4f, up) * Vector3.one;
            sky = Vector3.Lerp(sky, Vector3.Scale(Cloud, new Vector3(0.6f, 0.75f, 1f)) * (0.13f + 0.3f * wide + 0.25f * glow), cover * 0.85f);
            sky += Cloud * (rim * (0.1f + 0.5f * glow + 0.18f * wide) + 0.5f * glow * (1f - 0.5f * cover) + 0.1f * wide);
            return sky / Mathf.Max(1f, sky.z);   // as blue where it is brightest: with only its blue cut off it would be white there, and look yellow beside the rest
        }

        // Few stars, small and of all strengths: in haze and moonlight one sees no more.
        private static float Star(float u, float v)
        {
            const int cells = 46;
            int i = Mathf.FloorToInt(u * cells), k = Mathf.FloorToInt(v * cells);
            if (Chance(i, k, 1) > 0.2f) return 0f;
            var at = new Vector2((i + 0.15f + 0.7f * Chance(i, k, 2)) / cells, (k + 0.15f + 0.7f * Chance(i, k, 3)) / cells);
            float bright = Chance(i, k, 4), far = Vector2.Distance(new Vector2(u, v), at) * Side;
            return Mathf.Clamp01(1.6f - far) * (0.15f + 0.75f * bright * bright);
        }

        // How far over the horizon a row of houses reaches at each place across: gables and long roofs side by side, chimneys, and a tower or two.
        private static float[] Roofs(float most, float least, int row)
        {
            var top = new float[Side];
            float at = -0.05f;
            for (int house = 0; at < 1.05f; house++)
            {
                float wide = Mathf.Lerp(0.045f, 0.12f, Chance(house, row, 11)), eaves = Mathf.Lerp(least * 0.4f, least, Chance(house, row, 12)), ridge = Mathf.Lerp(least * 1.3f, most, Chance(house, row, 13));
                bool gable = Chance(house, row, 14) < 0.6f;
                float middle = at + wide * 0.5f, slope = (ridge - eaves) / (wide * (gable ? 0.5f : 0.16f));
                for (int x = 0; x < Side; x++)
                {
                    float u = (x + 0.5f) / Side, from = Mathf.Abs(u - middle);
                    if (from > wide * 0.53f) continue;
                    top[x] = Mathf.Max(top[x], Mathf.Min(ridge, eaves + (wide * 0.53f - from) * slope));
                }
                if (Chance(house, row, 15) < 0.7f)
                {
                    float stack = middle + (Chance(house, row, 16) - 0.5f) * wide * 0.6f, broad = 0.0045f + 0.003f * Chance(house, row, 17);
                    Raise(top, stack, broad, ridge + 0.012f + 0.014f * Chance(house, row, 18));
                    Raise(top, stack, broad * 1.35f, ridge + 0.006f + 0.01f * Chance(house, row, 18));
                }
                at += wide * Mathf.Lerp(0.86f, 1.06f, Chance(house, row, 19));
            }
            // A church tower with its spire, and a tower of the walls with teeth on it.
            if (row == 2)
            {
                Spire(top, 0.3f, 0.021f, 0.115f, 0.205f);
                Spire(top, 0.345f, 0.03f, 0.07f, 0.085f);
                Raise(top, 0.78f, 0.024f, 0.1f);
                for (int tooth = -2; tooth <= 2; tooth++) Raise(top, 0.78f + tooth * 0.0118f, 0.0036f, 0.113f);
            }
            return top;
        }

        private static void Raise(float[] top, float middle, float half, float to)
        {
            for (int x = Mathf.Max(0, Mathf.CeilToInt((middle - half) * Side - 0.5f)); x < Side && (x + 0.5f) / Side <= middle + half; x++) top[x] = Mathf.Max(top[x], to);
        }

        private static void Spire(float[] top, float middle, float half, float walls, float tip)
        {
            for (int x = 0; x < Side; x++)
            {
                float from = Mathf.Abs((x + 0.5f) / Side - middle) / half;
                if (from <= 1f) top[x] = Mathf.Max(top[x], Mathf.Lerp(tip, walls, Mathf.Clamp01(from * 1.15f)));
            }
        }

        // Here and there somebody is still up.
        private static bool Window(int x, int y)
        {
            const int across = 22, up = 26;
            int i = x / across, k = y / up;
            if (y < (Horizon - 0.12f) * Side || Chance(i, k, 21) > 0.045f) return false;
            int left = (int)(Chance(i, k, 22) * (across - 6)), low = (int)(Chance(i, k, 23) * (up - 8));
            int px = x - i * across - left, py = y - k * up - low;
            return px >= 0 && py >= 0 && px < 4 && py < 6 && px != 2 && py != 3;
        }

        // Always the same number for something, 0..1.
        private static float Chance(int a, int b, int c) => RingNoise.At(a, b, c, 9973, 9973);
    }
}
