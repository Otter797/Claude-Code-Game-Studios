using UnityEngine;

namespace Gravelight.UI
{
    /// <summary>
    /// Simple shapes for the screen, made at runtime (no art assets). Main thread only.
    /// <example><code>
    /// image.sprite = UiShapes.EdgeGlowSprite(0.35f);
    /// </code></example>
    /// </summary>
    public static class UiShapes
    {
        private const int EdgeSize = 256;
        private static readonly System.Collections.Generic.Dictionary<int, Sprite> Edges = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>
        /// A white frame that is clear in the middle and fades in toward the edges, for a full-screen
        /// image. <paramref name="clear"/> is the part of the centre-to-edge distance left fully clear.
        /// Made once per value of <paramref name="clear"/> (to the nearest hundredth) and kept: the HUD and
        /// the minigames use a few different ones at the same time.
        /// </summary>
        public static Sprite EdgeGlowSprite(float clear)
        {
            clear = Mathf.Clamp(clear, 0f, 0.95f);
            int key = Mathf.RoundToInt(clear * 100f);
            if (Edges.TryGetValue(key, out Sprite made) && made != null) return made;
            clear = key / 100f;
            var tex = new Texture2D(EdgeSize, EdgeSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[EdgeSize * EdgeSize];
            for (int y = 0; y < EdgeSize; y++)
            for (int x = 0; x < EdgeSize; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / EdgeSize * 2f - 1f), v = Mathf.Abs((y + 0.5f) / EdgeSize * 2f - 1f);
                // A rounded square distance, so the glow hugs the screen's edges rather than an oval.
                float d = Mathf.Pow(Mathf.Pow(u, 4f) + Mathf.Pow(v, 4f), 0.25f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(clear, 1f, d));
                pixels[y * EdgeSize + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            Sprite edge = Sprite.Create(tex, new Rect(0, 0, EdgeSize, EdgeSize), new Vector2(0.5f, 0.5f), 100f);
            Edges[key] = edge;
            return edge;
        }

        private static readonly System.Collections.Generic.Dictionary<Vector3, Sprite> Arcs = new System.Collections.Generic.Dictionary<Vector3, Sprite>();

        /// <summary>
        /// A white crescent that lies on a circle of <paramref name="radius"/> round a point under it: <paramref name="size"/>.x along the
        /// circle, <paramref name="size"/>.y thick in its middle and nothing at its ends. Made once per shape and kept.
        /// </summary>
        /// <param name="place">Where it lies, measured from the middle of the circle.</param>
        public static Sprite Arc(float radius, Vector2 size, out Rect place)
        {
            const float sharp = 2f, beyond = 2f;        // painted at twice its size, with a little clear round it
            float half = Mathf.Clamp(size.x / radius * 0.5f, 0.05f, 1.4f), thick = size.y * 0.5f;
            float low = Mathf.Min(radius * Mathf.Cos(half), radius - thick) - beyond, across = radius * Mathf.Sin(half) + beyond;
            int w = Mathf.CeilToInt(2f * across * sharp), h = Mathf.CeilToInt((radius + thick + beyond - low) * sharp);
            place = new Rect(-across, low, w / sharp, h / sharp);
            var key = new Vector3(radius, size.x, size.y);
            if (Arcs.TryGetValue(key, out Sprite made) && made != null) return made;
            return Arcs[key] = UiSkin.Make(w, h, 0, (x, y) =>
            {
                float right = x / sharp - across, up = y / sharp + low;
                float along = Mathf.Atan2(right, up) / half, off = Mathf.Abs(Mathf.Sqrt(right * right + up * up) - radius);
                float wide = thick * Mathf.Max(0f, 1f - along * along);
                return new Color(1f, 1f, 1f, Mathf.Clamp01((wide - off) * sharp + 0.5f) * Mathf.Clamp01(wide * 2f));
            });
        }
    }
}
