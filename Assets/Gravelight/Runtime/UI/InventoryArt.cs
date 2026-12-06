using System.Collections.Generic;
using Gravelight.Loot;
using UnityEngine;

namespace Gravelight.UI
{
    /// <summary>
    /// Paints the inventory screen's pictures at runtime (no art assets): a dark oak board bound
    /// in iron, and the recessed slot each item sits in. Each is painted once and kept. Main thread only.
    /// <example><code>
    /// boardImage.sprite = InventoryArt.Board(1200, 720);
    /// slotImage.sprite = InventoryArt.Slot;
    /// </code></example>
    /// </summary>
    public static class InventoryArt
    {
        /// <summary>The colour inside a slot: the same dark the item pictures were shot against.</summary>
        public static readonly Color SlotFloor = new Color(0.05f, 0.055f, 0.065f, 1f);

        private const float Band = 16f, Plank = 120f;
        private static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();

        /// <summary>An oak board of that size with an iron band round it and a rivet at each corner.</summary>
        public static Sprite Board(int width, int height)
        {
            string key = "board" + width + "x" + height;
            if (Made.TryGetValue(key, out Sprite made) && made != null) return made;
            return Made[key] = SafeLockArt.Paint(width, height, (x, y) =>
            {
                float d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(width - x, height - y));
                bool towardLight = height - y <= d + 0.01f || x <= d + 0.01f;   // nearest edge is the top or the left
                Color col;
                if (d < Band)
                {
                    // The iron band: brushed, lit along its top and left edges.
                    float v = 0.17f + (SafeLockArt.Noise(x * 0.02f, y * 0.02f) - 0.5f) * 0.06f + (SafeLockArt.Hash((int)x, (int)y) - 0.5f) * 0.025f;
                    if (d < 3f) v += towardLight ? 0.14f : -0.09f;
                    if (d > Band - 3f) v += towardLight ? -0.09f : 0.1f;
                    col = new Color(v * 0.96f, v, v * 1.07f, 1f);
                }
                else
                {
                    int row = Mathf.FloorToInt(y / Plank);
                    float grain = SafeLockArt.Noise(x * 0.006f + row * 31f, y * 0.22f + row * 17f);
                    float fine = SafeLockArt.Noise(x * 0.05f + row * 7f, y * 1.3f);
                    float v = 0.5f + 0.5f * grain + (fine - 0.5f) * 0.22f;
                    v *= 0.82f + 0.3f * SafeLockArt.Fbm(x * 0.004f + row * 3f, y * 0.004f);
                    float seam = y - row * Plank;
                    if (seam < 2.5f) v *= 0.35f;            // the gap between planks
                    else if (seam < 5f) v *= 1.15f;         // and the lit edge above it
                    if (d < Band + 10f) v *= Mathf.Lerp(0.55f, 1f, (d - Band) / 10f);   // the band's shadow
                    col = new Color(0.135f * v, 0.088f * v, 0.052f * v, 1f);
                }
                // The corners fall off a little, as under one torch.
                float fall = 1.1f - 0.4f * Vector2.Distance(new Vector2(x / width, y / height), new Vector2(0.4f, 0.65f));
                col = new Color(col.r * fall, col.g * fall, col.b * fall, 1f);

                foreach (Vector2 rivet in new[] { new Vector2(Band, Band), new Vector2(width - Band, Band), new Vector2(Band, height - Band), new Vector2(width - Band, height - Band) })
                {
                    float dx = x - rivet.x, dy = y - rivet.y;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    const float R = 9f;
                    if (r >= R + 4f) continue;
                    if (r >= R) { col *= 0.7f; col.a = 1f; continue; }
                    float lit = 0.5f + 0.5f * Vector2.Dot(new Vector2(dx, dy) / R, new Vector2(-0.6f, 0.8f));
                    float v = 0.08f + 0.3f * lit * Mathf.Sqrt(1f - r * r / (R * R)) + 0.25f * Mathf.Exp(-((dx + 3f) * (dx + 3f) + (dy - 3f) * (dy - 3f)) / 6f);
                    col = SafeLockArt.Mix(col, new Color(v * 0.96f, v, v * 1.07f, 1f), Mathf.Clamp01(R - r));
                }
                return col;
            });
        }

        /// <summary>A square recess cut in the board: shaded under its top and left lips, lit along the bottom and right.</summary>
        public static Sprite Slot => Cached("slot", () =>
        {
            const int size = 128;
            const float rim = 4f;
            return SafeLockArt.Paint(size, size, (x, y) =>
            {
                float d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - x, size - y));
                bool towardLight = size - y <= d + 0.01f || x <= d + 0.01f;
                if (d < rim)
                {
                    float v = towardLight ? 0.02f : 0.2f;   // a recess: the lip nearest the light is in shade
                    return new Color(v * 1.1f, v * 0.95f, v * 0.8f, 1f);
                }
                // The lip's shadow falls a little way across the floor.
                float shade = towardLight ? Mathf.Lerp(0.35f, 1f, Mathf.Clamp01((d - rim) / 16f)) : 1f;
                return new Color(SlotFloor.r * shade, SlotFloor.g * shade, SlotFloor.b * shade, 1f);
            });
        });

        private static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (Made.TryGetValue(key, out Sprite made) && made != null) return made;
            return Made[key] = make();
        }
    }
}
