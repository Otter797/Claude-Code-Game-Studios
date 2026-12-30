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
    }
}
