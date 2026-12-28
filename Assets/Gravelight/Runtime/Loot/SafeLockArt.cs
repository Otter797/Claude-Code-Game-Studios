using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// Paints at runtime what lies over the photographs of the strongbox's lock (see <see cref="SafeLockView"/>): the light on its
    /// dial and on the hub of its handle, which stays where it is while they turn, and the heads of its pins. The light comes from
    /// the top left, as it does in the photographs. Each picture is painted once and kept. Main thread only.
    /// <example><code>
    /// lightImage.sprite = SafeLockArt.FaceLight;
    /// </code></example>
    /// </summary>
    public static class SafeLockArt
    {
        /// <summary>How wide the head of a pin and the light on the handle's hub are on the screen.</summary>
        public const float PinSize = 21f, HubSize = 92f;

        private const int DialRadius = (int)(SafeLockView.DialSize * 0.5f);
        private static readonly Vector2 Light2 = new Vector2(-0.6f, 0.8f);
        private static readonly Vector3 Light3 = new Vector3(-0.45f, 0.6f, 0.66f).normalized;

        // What the brass and the iron throw back of the lantern's light.
        private static readonly Color OnBrass = new Color(1f, 0.86f, 0.55f), OnIron = new Color(1f, 0.9f, 0.76f);

        internal delegate Color Painter(float x, float y);

        private static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();

        // ---------- the pictures ----------

        /// <summary>
        /// The light on the dial, which was turned on a lathe: its fine rings throw the light back in a wedge toward it and one away from
        /// it. And the shadow of the ring that it lies in. Does not turn.
        /// </summary>
        public static Sprite FaceLight => Cached("facelight", () =>
        {
            const int size = DialRadius * 2;
            const float c = DialRadius;
            return Paint(size, size, (x, y) =>
            {
                Polar(x - c, y - c, out float r, out Vector2 dir);
                float lit = Vector2.Dot(dir, Light2), out01 = r / DialRadius;
                float white = (0.17f * Mathf.Pow(Mathf.Abs(lit), 12f) + 0.06f * Mathf.Pow(Mathf.Abs(lit), 3f)) * Mathf.SmoothStep(0f, 1f, out01 * 2f);
                float ring = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DialRadius - 20f, DialRadius, r)) * Mathf.Clamp01(0.25f + 0.75f * lit);
                float black = Mathf.Max(0.62f * ring, 0.2f * Mathf.Clamp01(1f - Mathf.Abs(lit) * 1.5f) + 0.16f * Mathf.Clamp01(-lit) * out01);
                return Lighting(OnBrass, white, black, Mathf.Clamp01(c - r));
            });
        });

        /// <summary>The light on the hub of the handle, which is a dome: bright toward the light, dark on its far side. Does not turn.</summary>
        public static Sprite HubLight => Cached("hublight", () =>
        {
            const int size = (int)HubSize;
            const float c = size * 0.5f, dome = 38f;
            return Paint(size, size, (x, y) =>
            {
                float dx = x - c, dy = y - c;
                Polar(dx, dy, out float r, out Vector2 dir);
                float lit = Vector2.Dot(dir, Light2), sx = dx + 9f, sy = dy - 12f;
                float white = 0.3f * Mathf.Exp(-(sx * sx + sy * sy) / 90f) + 0.12f * Mathf.Clamp01(lit) * (r / dome);
                float black = 0.5f * Mathf.Clamp01(-lit) * (r / dome);
                return Lighting(OnIron, white, black, Mathf.Clamp01(dome - r));
            });
        });

        /// <summary>A white disc that fades out toward its edge, for soft shadows and glows.</summary>
        public static Sprite SoftDisc => Cached("soft", () =>
        {
            const int size = 128;
            return Paint(size, size, (x, y) =>
            {
                float r = new Vector2(x - size * 0.5f, y - size * 0.5f).magnitude / (size * 0.5f);
                return new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.55f, 1f, r)));
            });
        });

        /// <summary>The domed brass head of a pin that has come out of the lock, seen end on. It covers its socket.</summary>
        public static Sprite Pin => Cached("pin", () =>
        {
            const int size = 32;
            const float R = 14f;
            return Paint(size, size, (x, y) =>
            {
                float dx = x - size * 0.5f, dy = y - size * 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= R) return new Color(0f, 0f, 0f, 0f);
                var n = new Vector3(dx / R * 0.85f, dy / R * 0.85f, Mathf.Sqrt(1f - r * r / (R * R)) + 0.35f).normalized;
                float v = 0.25f + 0.75f * Mathf.Max(0f, Vector3.Dot(n, Light3));
                float spec = 0.7f * Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, (Light3 + Vector3.forward).normalized)), 40f);
                return new Color(0.86f * v + spec, 0.67f * v + spec, 0.3f * v + spec * 0.8f, Mathf.Clamp01(R - r));
            });
        });

        // ---------- helpers ----------

        private static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (Made.TryGetValue(key, out Sprite made) && made != null) return made;
            return Made[key] = make();
        }

        internal static Sprite Paint(int width, int height, Painter painter)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = painter(x + 0.5f, y + 0.5f);
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void Polar(float dx, float dy, out float r, out Vector2 dir)
        {
            r = Mathf.Sqrt(dx * dx + dy * dy);
            dir = r > 0.0001f ? new Vector2(dx / r, dy / r) : Vector2.up;
        }

        internal static Color Mix(Color under, Color over, float amount)
        {
            float a = under.a;
            Color c = Color.Lerp(under, over, amount);
            c.a = a;
            return c;
        }

        // Light at strength `white` laid over black at strength `black`, as one see-through colour.
        private static Color Lighting(Color light, float white, float black, float mask)
        {
            white = Mathf.Clamp01(white);
            black = Mathf.Clamp01(black);
            float alpha = white + black * (1f - white);
            float shade = alpha > 0.0001f ? white / alpha : 0f;
            return new Color(light.r * shade, light.g * shade, light.b * shade, alpha * mask);
        }

        internal static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        internal static float Noise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, yi), Hash(xi + 1, yi), fx), Mathf.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), fx), fy);
        }

        internal static float Fbm(float x, float y) =>
            Noise(x, y) * 0.55f + Noise(x * 2.1f + 13f, y * 2.1f + 7f) * 0.3f + Noise(x * 4.3f + 31f, y * 4.3f + 19f) * 0.15f;
    }
}
