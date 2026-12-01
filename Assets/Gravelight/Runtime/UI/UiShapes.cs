using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// Simple UI shapes made at runtime (no art assets): an anti-aliased disc sprite, and images
    /// placed with a pivot and rotation. Main thread only.
    /// <example><code>
    /// Image plate = UiShapes.Disc(parent, "Plate", 470f, brass);
    /// RectTransform pick = UiShapes.Bar(parent, "Pick", new Vector2(10f, 300f), new Vector2(0.5f, 0f), steel).rectTransform;
    /// </code></example>
    /// </summary>
    public static class UiShapes
    {
        private const int DiscSize = 256;
        private static Sprite _disc;

        /// <summary>A white anti-aliased disc, made once.</summary>
        public static Sprite DiscSprite
        {
            get
            {
                if (_disc != null) return _disc;
                var tex = new Texture2D(DiscSize, DiscSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                float r = DiscSize * 0.5f;
                var pixels = new Color32[DiscSize * DiscSize];
                for (int y = 0; y < DiscSize; y++)
                for (int x = 0; x < DiscSize; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * DiscSize + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                _disc = Sprite.Create(tex, new Rect(0, 0, DiscSize, DiscSize), new Vector2(0.5f, 0.5f), 100f);
                return _disc;
            }
        }

        /// <summary>A disc of <paramref name="diameter"/> centred in <paramref name="parent"/>.</summary>
        public static Image Disc(RectTransform parent, string name, float diameter, Color color, Vector2 position = default)
        {
            Image img = UiKit.MakeImage(parent, name, color);
            img.sprite = DiscSprite;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(diameter, diameter);
            rt.anchoredPosition = position;
            return img;
        }

        /// <summary>A rectangle with its pivot at <paramref name="pivot"/>, placed at <paramref name="position"/>.</summary>
        public static Image Bar(RectTransform parent, string name, Vector2 size, Vector2 pivot, Color color,
            Vector2 position = default, float rotation = 0f)
        {
            Image img = UiKit.MakeImage(parent, name, color);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            rt.localRotation = Quaternion.Euler(0f, 0f, rotation);
            return img;
        }
    }
}
