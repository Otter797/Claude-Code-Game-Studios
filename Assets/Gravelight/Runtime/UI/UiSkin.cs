using System.Collections.Generic;
using Gravelight.Loot;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// The look shared by the HUD and every menu: stone panels and carved buttons from the Flare packs
    /// (<see cref="FlareArt"/>), and IM Fell English type (small capitals for headings); painted at
    /// runtime where that art is missing: brushed steel plates, iron-bound dark panels, recessed bar
    /// troughs, an oak backdrop and a system serif. Button art is pale so a button's own colour tints
    /// it. Each picture is made once and kept. Main thread only.
    /// <example><code>
    /// UiSkin.Apply(panelImage, UiSkin.Panel);      // nine-sliced: any size keeps its border
    /// UiSkin.Rule(panel, new Vector2(0f, 380f), 520f);
    /// </code></example>
    /// </summary>
    public static class UiSkin
    {
        /// <summary>Text colour for titles and labels: warm ivory.</summary>
        public static readonly Color Ivory = new Color(0.93f, 0.89f, 0.77f);
        /// <summary>Brass, for rules, key caps and the lit tab.</summary>
        public static readonly Color Brass = new Color(0.78f, 0.6f, 0.24f);
        /// <summary>Quiet text: key hints and notes.</summary>
        public static readonly Color Dim = new Color(0.66f, 0.62f, 0.54f);

        // Serif faces most Windows PCs have, best first; the built-in font when none is there.
        private static readonly string[] SerifFaces = { "Palatino Linotype", "Book Antiqua", "Constantia", "Georgia", "Times New Roman" };

        /// <summary>Text this size or larger is a heading, set in <see cref="HeadingFont"/>.</summary>
        public const int HeadingSize = 22;

        private static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();
        private static Font _font, _heading, _plain;

        /// <summary>The body font: IM Fell English (Resources/UI/Fonts), else <see cref="PlainFont"/>.</summary>
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<Font>("UI/Fonts/IMFeENrm28P");
                return _font != null ? _font : (_font = PlainFont);
            }
        }

        /// <summary>
        /// A plain serif from the PC (else Unity's built-in font), for small number badges: item counts
        /// and prices, where IM Fell's old-style figures (0 like o) blur.
        /// </summary>
        public static Font PlainFont
        {
            get
            {
                if (_plain != null) return _plain;
                var installed = new HashSet<string>(UnityEngine.Font.GetOSInstalledFontNames());
                foreach (string face in SerifFaces)
                {
                    if (!installed.Contains(face)) continue;
                    _plain = UnityEngine.Font.CreateDynamicFontFromOSFont(face, 24);
                    if (_plain != null) return _plain;
                }
                return _plain = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        /// <summary>The heading font: IM Fell English small capitals, else <see cref="Font"/>.</summary>
        public static Font HeadingFont
        {
            get
            {
                if (_heading != null) return _heading;
                _heading = Resources.Load<Font>("UI/Fonts/IMFeENsc28P");
                return _heading != null ? _heading : Font;
            }
        }

        /// <summary>The font for text of <paramref name="size"/>: headings (see <see cref="HeadingSize"/>) in small capitals.</summary>
        public static Font FontFor(int size) => size >= HeadingSize ? HeadingFont : Font;

        /// <summary>
        /// The button art for a button of <paramref name="size"/>: the carved bar for a wide, low button, the
        /// framed stone card for a tall one, the steel plate for a small one (or when the Flare art is missing).
        /// </summary>
        public static Sprite ButtonFor(Vector2 size)
        {
            if (size.x >= 160f && size.y <= 70f && FlareArt.Bar != null) return FlareArt.Bar;
            if (size.x >= 160f && size.y > 70f && FlareArt.Card != null) return FlareArt.Card;
            return Plate;
        }

        /// <summary>
        /// Shows <paramref name="sprite"/> nine-sliced on <paramref name="image"/>, so its border keeps its width
        /// at any size; the stone <see cref="Panel"/> is tiled instead, so its texture is never stretched.
        /// </summary>
        public static Image Apply(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            if (sprite == null || sprite.border == Vector4.zero) image.type = Image.Type.Simple;
            else image.type = FlareArt.IsTiled(sprite) ? Image.Type.Tiled : Image.Type.Sliced;
            return image;
        }

        /// <summary>A pale brushed-steel plate with a bevel, for buttons. Tint it with the image colour.</summary>
        public static Sprite Plate => Cached("plate", () =>
        {
            const int size = 48;
            const float edge = 1.5f, bevel = 4f;
            return Make(size, size, 10, (x, y) =>
            {
                float d = EdgeDistance(x, y, size, size, 4f);
                if (d <= 0f) return new Color(0f, 0f, 0f, 0f);
                bool lit = size - y <= d + 0.01f || x <= d + 0.01f;   // nearest edge is the top or the left
                float v = 0.62f + (SafeLockArt.Noise(x * 0.06f, y * 0.9f) - 0.5f) * 0.05f + 0.1f * (y / size);
                if (d < edge) v = 0.2f;
                else if (d < edge + bevel) v = Mathf.Lerp(lit ? 0.95f : 0.36f, v, (d - edge) / bevel);
                return new Color(v, v, v, Mathf.Clamp01(d));
            });
        });

        /// <summary>
        /// The panel: dark warm stone in a carved stone frame (<see cref="FlareArt.Panel"/>), or the painted
        /// iron-bound panel when that art is missing.
        /// </summary>
        public static Sprite Panel => FlareArt.Panel != null ? FlareArt.Panel : PaintedPanel;

        /// <summary>A dark panel bound in an iron band with a thin brass line inside it, painted (no art assets).</summary>
        public static Sprite PaintedPanel => Cached("panel", () =>
        {
            const int size = 64;
            const float band = 9f;
            return Make(size, size, 22, (x, y) =>
            {
                float d = EdgeDistance(x, y, size, size, 3f);
                if (d <= 0f) return new Color(0f, 0f, 0f, 0f);
                bool lit = size - y <= d + 0.01f || x <= d + 0.01f;
                Color col;
                if (d < band)
                {
                    float v = 0.19f + (SafeLockArt.Hash((int)x, (int)y) - 0.5f) * 0.03f;
                    if (d < 1.2f) v = 0.04f;
                    else if (d < 3.5f) v += lit ? 0.16f : -0.08f;
                    else if (d > band - 2f) v += lit ? -0.08f : 0.1f;
                    col = new Color(v * 0.96f, v, v * 1.07f, 1f);
                }
                else if (d < band + 1.6f) col = new Color(Brass.r * 0.75f, Brass.g * 0.75f, Brass.b * 0.75f, 1f);
                else
                {
                    // The floor of the panel, shaded where the band stands over it.
                    float shade = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((d - band - 1.6f) / 9f));
                    col = new Color(0.07f * shade, 0.06f * shade, 0.05f * shade, 0.94f);
                }
                // A rivet in each corner of the band.
                float cx = x < size * 0.5f ? band * 0.5f + 0.5f : size - band * 0.5f - 0.5f;
                float cy = y < size * 0.5f ? band * 0.5f + 0.5f : size - band * 0.5f - 0.5f;
                float r = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (r < 2.6f)
                {
                    float glint = Mathf.Clamp01(0.5f + 0.5f * ((cx - x) + (y - cy)) / 2.6f);
                    float v = 0.16f + 0.4f * glint;
                    col = SafeLockArt.Mix(col, new Color(v * 0.96f, v, v * 1.07f, 1f), Mathf.Clamp01(2.6f - r));
                }
                col.a *= Mathf.Clamp01(d);
                return col;
            });
        });

        /// <summary>The recess a bar's fill lies in: dark, shaded under its top lip.</summary>
        public static Sprite Trough => Cached("trough", () =>
        {
            const int size = 24;
            return Make(size, size, 7, (x, y) =>
            {
                float d = EdgeDistance(x, y, size, size, 2f);
                if (d <= 0f) return new Color(0f, 0f, 0f, 0f);
                bool lit = size - y <= d + 0.01f || x <= d + 0.01f;
                float v;
                if (d < 1.5f) v = lit ? 0.02f : 0.3f;                      // the lip: a recess is dark toward the light
                else v = 0.035f * (lit ? Mathf.Lerp(0.3f, 1f, Mathf.Clamp01((d - 1.5f) / 5f)) : 1f);
                return new Color(v * 1.05f, v, v * 0.95f, Mathf.Clamp01(d) * (d < 1.5f ? 1f : 0.88f));
            });
        });

        /// <summary>A bar's fill: white with a soft shine along its upper half. Tint it with the image colour.</summary>
        public static Sprite Fill => Cached("fill", () =>
        {
            const int w = 4, h = 32;
            return Make(w, h, 0, (x, y) =>
            {
                float t = y / h;                                              // 0 at the bottom
                float v = Mathf.Lerp(0.62f, 0.9f, t);
                v += 0.22f * Mathf.Exp(-(t - 0.72f) * (t - 0.72f) / 0.012f);  // the shine
                if (t > 0.94f || t < 0.06f) v *= 0.7f;
                return new Color(v, v, v, 1f);
            });
        });

        /// <summary>The menus' background: dark oak planks under one torch, darker toward the corners.</summary>
        public static Sprite Backdrop => Cached("backdrop", () =>
        {
            const int w = 960, h = 540;
            const float plank = 90f;
            return Make(w, h, 0, (x, y) =>
            {
                int row = Mathf.FloorToInt(y / plank);
                float grain = SafeLockArt.Noise(x * 0.008f + row * 31f, y * 0.3f + row * 17f);
                float fine = SafeLockArt.Noise(x * 0.07f + row * 7f, y * 1.6f);
                float v = 0.5f + 0.5f * grain + (fine - 0.5f) * 0.2f;
                float seam = y - row * plank;
                if (seam < 1.5f) v *= 0.3f;
                else if (seam < 3f) v *= 1.15f;
                float dx = x / w - 0.5f, dy = y / h - 0.55f;
                float fall = Mathf.Clamp01(1.05f - 2.1f * (dx * dx + dy * dy * 1.6f));
                v *= 0.25f + 0.75f * fall;
                return new Color(0.115f * v, 0.076f * v, 0.046f * v, 1f);
            });
        });

        /// <summary>A white line that fades out at both ends, for a rule under a title.</summary>
        public static Sprite RuleSprite => Cached("rule", () =>
        {
            const int w = 256, h = 4;
            return Make(w, h, 0, (x, y) =>
            {
                float t = Mathf.Abs(x / w * 2f - 1f);
                return new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, t) * (y > 1f && y < 3f ? 1f : 0.35f));
            });
        });

        /// <summary>A small white ring with a dot in it, for the crosshair.</summary>
        public static Sprite Reticle => Cached("reticle", () =>
        {
            const int size = 32;
            return Make(size, size, 0, (x, y) =>
            {
                float r = Mathf.Sqrt((x - 16f) * (x - 16f) + (y - 16f) * (y - 16f));
                float ring = Mathf.Clamp01(1.4f - Mathf.Abs(r - 11f));
                float dot = Mathf.Clamp01(2.2f - r);
                return new Color(1f, 1f, 1f, Mathf.Max(ring * 0.75f, dot));
            });
        });

        /// <summary>A brass rule centred at <paramref name="position"/> (from the parent's centre).</summary>
        public static Image Rule(RectTransform parent, Vector2 position, float width)
        {
            Image rule = UiKit.MakeImage(parent, "Rule", Brass);
            rule.sprite = RuleSprite;
            UiKit.Anchor(rule.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(width, 4f), new Vector2(0.5f, 0.5f));
            return rule;
        }

        // How far inside a rounded rectangle a point is (negative outside), pixels.
        private static float EdgeDistance(float x, float y, float width, float height, float radius)
        {
            float qx = Mathf.Abs(x - width * 0.5f) - (width * 0.5f - radius);
            float qy = Mathf.Abs(y - height * 0.5f) - (height * 0.5f - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return radius - outside - Mathf.Min(Mathf.Max(qx, qy), 0f);
        }

        /// <summary>Paints a picture, point by point from its lower left; <paramref name="border"/> is what a nine-sliced one keeps on every side.</summary>
        internal static Sprite Make(int width, int height, int border, SafeLockArt.Painter painter)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = painter(x + 0.5f, y + 0.5f);
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (Made.TryGetValue(key, out Sprite made) && made != null) return made;
            return Made[key] = make();
        }
    }
}
