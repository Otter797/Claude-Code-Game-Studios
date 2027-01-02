using System.Collections.Generic;
using System.Text;
using Gravelight.Loot;
using UnityEngine;

namespace Gravelight.UI
{
    /// <summary>
    /// The pictures that the menus are drawn with: thin frames, soft shadows, veils, the cells of a grid and the tiles behind the
    /// things in it. They are painted once, when they are first asked for, and kept. Main thread only.
    /// <example><code>
    /// frame.sprite = MenuArt.Frame;                                   // nine-sliced: tint it with the image's colour
    /// veil.sprite = MenuArt.Veil(true, 0f, 0.95f, 0.4f, 0.1f);        // dark on the left, nearly clear from four tenths on
    /// </code></example>
    /// </summary>
    public static class MenuArt
    {
        /// <summary>How far <see cref="Shadow"/> reaches beyond what throws it.</summary>
        public const float ShadowReach = 40f;
        /// <summary>One cell of a grid is painted this large.</summary>
        public const int CellPixels = 64;

        // What eyes take for half as bright gives off about a fifth of the light, and the screen mixes light.
        private const float Gamma = 2.2f;
        private static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();

        /// <summary>One thin line with a dark one round it, clear inside. Tint = the line.</summary>
        public static Sprite Frame => Cached("frame", () => UiSkin.Make(16, 16, 6, (x, y) =>
        {
            float d = Mathf.Min(Mathf.Min(x, 16f - x), Mathf.Min(y, 16f - y));
            return d < 1f ? new Color(0f, 0f, 0f, 0.8f) : d < 2f ? Color.white : new Color(1f, 1f, 1f, 0f);
        }));

        /// <summary>The soft shadow under a panel. It reaches <see cref="ShadowReach"/> beyond the panel on every side.</summary>
        public static Sprite Shadow => Cached("shadow", () =>
        {
            const int size = 96;
            return UiSkin.Make(size, size, (int)ShadowReach, (x, y) =>
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - size * 0.5f) - (size * 0.5f - ShadowReach)), dy = Mathf.Max(0f, Mathf.Abs(y - size * 0.5f) - (size * 0.5f - ShadowReach));
                float near = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / ShadowReach);
                return new Color(0f, 0f, 0f, 0.88f * near * near);
            });
        });

        /// <summary>What an item lies on: lit a little above its middle, darker to the edges. Tint = the light there.</summary>
        public static Sprite Tile => Cached("tile", () =>
        {
            const int size = 64;
            return UiSkin.Make(size, size, 0, (x, y) =>
            {
                float dx = x / size - 0.5f, dy = y / size - 0.6f;
                float v = Mathf.Lerp(1f, 0.5f, Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(dx * dx + dy * dy) / 0.75f));
                return new Color(v, v, v, 1f);
            });
        });

        /// <summary>One empty cell, to be tiled over a grid.</summary>
        public static Sprite Cell => Cached("cell", () =>
        {
            Sprite cell = UiSkin.Make(CellPixels, CellPixels, 0, (x, y) =>
            {
                if (x > CellPixels - 1f || y < 1f) return new Color(0.115f, 0.105f, 0.09f, 1f);        // its lines: on the right and at the foot
                float shade = Mathf.Clamp01(Mathf.Min(x, CellPixels - y) / 5f);                         // sunk: its upper and left edges lie in shadow
                return new Color(0.043f, 0.039f, 0.034f, 1f) * Mathf.Lerp(0.55f, 1f, shade) + new Color(0f, 0f, 0f, 1f);
            });
            cell.texture.wrapMode = TextureWrapMode.Repeat;
            return cell;
        });

        /// <summary>What fills a bar: lit along its upper edge, darker to its foot. Tint = its colour.</summary>
        public static Sprite Bar => Cached("bar", () =>
        {
            const int high = 16;
            return UiSkin.Make(4, high, 0, (x, y) =>
            {
                float v = y > high - 4f ? 1f : Mathf.Lerp(0.6f, 0.86f, y / high);
                return new Color(v, v, v, 1f);
            });
        });

        /// <summary>The gilt button. Untinted it is as when the pointer is on it.</summary>
        public static Sprite Gilt => Cached("gilt", () =>
        {
            const int size = 64;
            return UiSkin.Make(size, size, 4, (x, y) =>
            {
                float d = Mathf.Min(Mathf.Min(x, size - x), Mathf.Min(y, size - y));
                if (d < 1f) return new Color(0f, 0f, 0f, 0.8f);
                if (d < 2f) return MenuKit.Of(0xB08D4C);
                if (y > size - 3f) return MenuKit.Of(0x7A602C);
                return Color.Lerp(MenuKit.Of(0x2A1F0F), MenuKit.Of(0x503C1A), y / size);
            });
        });

        /// <summary>The dark that a menu stands on where there is no room behind it: warm, and darker towards the corners.</summary>
        public static Sprite Dark => Cached("dark", () =>
        {
            const int w = 480, h = 270;
            return UiSkin.Make(w, h, 0, (x, y) =>
            {
                float dx = x / w - 0.6f, dy = y / h - 0.55f, v = Mathf.Clamp01(1f - 1.9f * (dx * dx + dy * dy * 1.4f));
                float stone = 0.85f + 0.3f * SafeLockArt.Noise(x * 0.03f, y * 0.05f);
                return new Color(0.085f * v * stone, 0.062f * v * stone, 0.042f * v * stone, 1f);
            });
        });

        /// <summary>
        /// A dark veil that thickens and thins from left to right (<paramref name="across"/>) or from top to foot.
        /// </summary>
        /// <param name="stops">
        /// Pairs: how far along (0 to 1), and how dark it looks there (0 clear, 1 black). Over a bright picture keep it below 0.94, and
        /// lay a plain dark under it if that is not enough: beyond that a screen has one step left, and it is seen as an edge.
        /// </param>
        public static Sprite Veil(bool across, params float[] stops)
        {
            var key = new StringBuilder(across ? "across" : "down");
            foreach (float s in stops) key.Append('_').Append(s.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
            return Cached(key.ToString(), () =>
            {
                const int along = 256;
                // Sixteen bits deep: with eight, the last steps before black are edges that are seen on the picture behind.
                var veil = new Texture2D(across ? along : 1, across ? 1 : along, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                Color cloth = new Color(0.02f, 0.016f, 0.012f).linear;
                for (int pixel = 0; pixel < along; pixel++)
                {
                    float at = (pixel + 0.5f) / along, dark = stops[stops.Length - 1];
                    if (!across) at = 1f - at;
                    for (int i = 0; i + 1 < stops.Length; i += 2)
                    {
                        if (at > stops[i]) continue;
                        dark = i == 0 ? stops[1] : Mathf.Lerp(stops[i - 1], stops[i + 1], Mathf.InverseLerp(stops[i - 2], stops[i], at));
                        break;
                    }
                    cloth.a = 1f - Mathf.Pow(1f - dark, Gamma);
                    veil.SetPixel(across ? pixel : 0, across ? 0 : pixel, cloth);
                }
                veil.Apply();
                return Sprite.Create(veil, new Rect(0f, 0f, veil.width, veil.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            });
        }

        private static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (Made.TryGetValue(key, out Sprite made) && made != null) return made;
            return Made[key] = make();
        }
    }
}
