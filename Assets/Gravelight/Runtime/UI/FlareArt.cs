using UnityEngine;

namespace Gravelight.UI
{
    /// <summary>
    /// Panels and buttons from Blarumyrran's "Flare windows" and "Flare buttons" (CC0, OpenGameArt).
    /// The panel is the carved dark-stone
    /// frame from <c>Resources/UI/Flare/window.png</c> round a fill of the pack's stone texture
    /// (<c>tekstuur.png</c>), recoloured from blue-grey to a dark warm stone. The centre is one whole
    /// tile of the texture and the frame's sides repeat every <see cref="EdgeRepeat"/> pixels, a
    /// divisor of the tile, so the sprite can be drawn tiled at any size without seams or stretching.
    /// <example><code>
    /// Sprite panel = FlareArt.Panel;   // null when the pack is not in Resources
    /// </code></example>
    /// </summary>
    public static class FlareArt
    {
        /// <summary>Width of the sprite's border: the frame band and its inner shadow, texels.</summary>
        public const int Border = 36;
        /// <summary>Side of the centre: one whole tile of the stone texture, texels.</summary>
        public const int Tile = 192;
        /// <summary>The length of frame side that repeats along each edge, texels (divides <see cref="Tile"/>).</summary>
        public const int EdgeRepeat = 64;
        /// <summary>Texels per canvas unit: 1.25 shows the frame band about 18 px wide on a 1080p canvas.</summary>
        public const float PixelsPerUnit = 125f;

        // The frame sheet: the outer window spans x 0-383, y 0-575 (from the top); its band runs from
        // 3 px in to about 26 px, and an unbroken stretch of each side starts at 40 px.
        private const int SheetRight = 383, SheetBottom = 575, SideStart = 40;
        private const int FrameOuter = 3, Band = 26;

        /// <summary>The button bar's native height, texels: <see cref="UiKit.MakeButton"/> scales it to each button.</summary>
        public const int BarHeight = 59;
        /// <summary>The width of each carved metal end of the bar, texels.</summary>
        public const int BarCap = 58;

        // The buttons sheet (buttons.png): the enabled bar spans x 13-1011, y 3-59 from the top.
        private const int BarLeft = 13, BarRight = 1011, BarTop = 2;

        private static Sprite _panel, _card, _bar;
        private static bool _triedPanel, _triedCard, _triedBar;

        /// <summary>The framed dark stone panel (tile it, see <see cref="UiSkin.Apply"/>), or null without the pack.</summary>
        public static Sprite Panel => Load(ref _panel, ref _triedPanel, false);

        /// <summary>
        /// The same frame round a pale grey stone, for tall buttons: pale so the button's colour tints it,
        /// like <see cref="UiSkin.Plate"/>. Null without the pack.
        /// </summary>
        public static Sprite Card => Load(ref _card, ref _triedCard, true);

        /// <summary>
        /// The Flare button: a grungy bar between two carved metal points, turned grey and lifted so the
        /// button's colour tints it. Nine-sliced, its ends kept whole. Null without the pack.
        /// </summary>
        public static Sprite Bar
        {
            get
            {
                if (_bar != null || _triedBar) return _bar;
                _triedBar = true;
                var sheet = Resources.Load<Texture2D>("UI/Flare/buttons");
                if (sheet == null || !sheet.isReadable) return null;
                return _bar = BuildBar(sheet);
            }
        }

        /// <summary>Whether <paramref name="sprite"/> is one of the stone sprites that are drawn tiled, not stretched.</summary>
        public static bool IsTiled(Sprite sprite) => sprite != null && (sprite == _panel || sprite == _card);

        private static Sprite Load(ref Sprite made, ref bool tried, bool pale)
        {
            if (made != null || tried) return made;
            tried = true;
            var frame = Resources.Load<Texture2D>("UI/Flare/window");
            var stone = Resources.Load<Texture2D>("UI/Flare/tekstuur");
            if (frame == null || stone == null || !frame.isReadable || !stone.isReadable) return null;
            return made = BuildPanel(frame, stone, pale);
        }

        private static Sprite BuildBar(Texture2D sheet)
        {
            int w = BarRight - BarLeft + 1, h = BarHeight;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)             // from the top, like the sheet
            for (int x = 0; x < w; x++)
            {
                Color c = sheet.GetPixel(BarLeft + x, sheet.height - 1 - (BarTop + y));
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                float v = Mathf.Clamp01(0.3f + 1.25f * lum);
                pixels[(h - 1 - y) * w + x] = new Color(v, v, v, c.a);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(pixels);
            tex.Apply();
            int edge = h / 2 - 1;                    // nearly all of the height is border: the points never stretch
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(BarCap, edge, BarCap, edge));
        }

        private static Sprite BuildPanel(Texture2D frame, Texture2D stone, bool pale)
        {
            const int n = Tile + 2 * Border;
            var pixels = new Color32[n * n];
            for (int cy = 0; cy < n; cy++)          // from the top, like the sheet
            for (int cx = 0; cx < n; cx++)
            {
                Color under = Fill(stone, cx, cy, n, pale);
                Color over = FramePixel(frame, cx, cy, n);
                Color c = Over(over, under);
                pixels[(n - 1 - cy) * n + cx] = c;  // textures count rows from the bottom
            }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(Border, Border, Border, Border));
        }

        // The frame sheet's pixel for the panel's (cx, cy): corners from the sheet's corners, sides from a
        // repeating stretch of the sheet's sides, nothing in the middle.
        private static Color FramePixel(Texture2D sheet, int cx, int cy, int n)
        {
            int sx = Side(cx, n, SheetRight, out bool xEdge);
            int sy = Side(cy, n, SheetBottom, out bool yEdge);
            if (!xEdge && !yEdge) return Color.clear;
            return sheet.GetPixel(sx, sheet.height - 1 - sy);
        }

        // Where along the sheet one coordinate of the panel samples: the near side, the far side, or the repeat.
        private static int Side(int c, int n, int sheetFar, out bool edge)
        {
            edge = true;
            if (c < Border) return c;
            if (c >= n - Border) return sheetFar - (n - 1 - c);
            edge = false;
            return SideStart + (c - Border) % EdgeRepeat;
        }

        // The stone floor inside the frame's outer edge, darker where the band stands over it.
        private static Color Fill(Texture2D stone, int cx, int cy, int n, bool pale)
        {
            int inside = Mathf.Min(Mathf.Min(cx, cy), Mathf.Min(n - 1 - cx, n - 1 - cy));
            if (inside < FrameOuter + 1) return Color.clear;
            float u = Mod(cx - Border + 0.5f, Tile) / Tile, v = Mod(cy - Border + 0.5f, Tile) / Tile;
            Color s = stone.GetPixelBilinear(u, 1f - v);
            float lum = s.r * 0.3f + s.g * 0.59f + s.b * 0.11f;
            lum = 0.35f + (lum - 0.35f) * 1.6f;                                     // more grain
            // Shaded under the band's lip, back to full light before the tiled centre starts, so tiles meet cleanly.
            float shade = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((inside - Band) / (Border - 1f - Band)));
            if (pale)
            {
                float g = Mathf.Clamp01(0.5f + (lum - 0.35f) * 0.8f) * shade;   // grey, for a button's colour to tint
                return new Color(g, g, g, 1f);
            }
            float k = Mathf.Max(lum, 0f) * shade;
            return new Color(0.3f * k, 0.25f * k, 0.2f * k, 1f);
        }

        private static float Mod(float a, float m) => a - m * Mathf.Floor(a / m);

        private static Color Over(Color top, Color bottom)
        {
            float a = top.a + bottom.a * (1f - top.a);
            if (a <= 0f) return Color.clear;
            Color rgb = (top * top.a + bottom * bottom.a * (1f - top.a)) / a;
            rgb.a = a;
            return rgb;
        }
    }
}
