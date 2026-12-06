using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// Paints the safe lock's pictures at runtime (no art assets): a worn cast-iron door with domed
    /// rivets, a spun-steel bezel, an enamel dial face with engraved marks, a knurled knob, and the
    /// light that lies over them. Each is painted once and kept. Main thread only.
    /// <para>The light comes from the top left. Parts that turn are painted unlit; the highlights and
    /// shadows are separate pictures that stay still, as they do on a real turning dial.</para>
    /// <example><code>
    /// image.sprite = SafeLockArt.Face(40, 5);
    /// lightImage.sprite = SafeLockArt.FaceLight;
    /// </code></example>
    /// </summary>
    public static class SafeLockArt
    {
        /// <summary>Door picture size, pixels (square).</summary>
        public const int DoorSize = 780;
        /// <summary>Dial face radius, pixels.</summary>
        public const int DialRadius = 235;
        /// <summary>Width of the bezel ring round the dial, pixels.</summary>
        public const int BezelWidth = 28;
        /// <summary>Knob radius, pixels.</summary>
        public const int KnobRadius = 130;
        /// <summary>Rivet inset from the door's edge, pixels.</summary>
        public const float RivetInset = 23f;

        private const float RimIn = 106f, RimOut = 128f, ChamferIn = 96f, CapRadius = 36f;
        private static readonly Vector2 Light2 = new Vector2(-0.6f, 0.8f);
        private static readonly Vector3 Light3 = new Vector3(-0.45f, 0.6f, 0.66f).normalized;
        private static readonly Color Ivory = new Color(0.9f, 0.88f, 0.8f);

        internal delegate Color Painter(float x, float y);

        private static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();

        // ---------- the pictures ----------

        /// <summary>The door plate. <paramref name="slots"/> are the centres of the pin sockets drilled in it, in door pixels from the bottom left.</summary>
        public static Sprite Door(Vector2[] slots)
        {
            string key = "door" + slots.Length;
            if (Made.TryGetValue(key, out Sprite made) && made != null) return made;
            Vector2[] rivets = RivetCentres();
            Vector4[] scratches = Scratches();
            return Made[key] = Paint(DoorSize, DoorSize, (x, y) => DoorPixel(x, y, slots, rivets, scratches));
        }

        /// <summary>Where the rivets sit, in door pixels from the bottom left.</summary>
        public static Vector2[] RivetCentres()
        {
            const int perSide = 5;
            var list = new List<Vector2>();
            float lo = RivetInset, hi = DoorSize - RivetInset;
            for (int i = 0; i < perSide; i++)
            {
                float t = Mathf.Lerp(lo, hi, i / (perSide - 1f));
                list.Add(new Vector2(t, hi));
                list.Add(new Vector2(t, lo));
                if (i == 0 || i == perSide - 1) continue;
                list.Add(new Vector2(lo, t));
                list.Add(new Vector2(hi, t));
            }
            return list.ToArray();
        }

        /// <summary>The fixed spun-steel ring the dial sits in.</summary>
        public static Sprite Bezel => Cached("bezel", () =>
        {
            int size = (DialRadius + BezelWidth) * 2;
            float c = size * 0.5f;
            return Paint(size, size, (x, y) =>
            {
                Polar(x - c, y - c, out float r, out Vector2 dir);
                if (r < DialRadius) return new Color(0.02f, 0.02f, 0.025f, 1f);
                float t = (r - DialRadius) / BezelWidth;
                float lit = Vector2.Dot(dir, Light2);
                float wedge = Mathf.Pow(Mathf.Abs(lit), 6f);
                float v;
                if (t < 0.22f) v = 0.3f - 0.36f * lit + 0.15f * wedge;          // inner chamfer, faces the dial
                else if (t > 0.78f) v = 0.3f + 0.36f * lit + 0.15f * wedge;     // outer chamfer, faces away
                else v = 0.26f + 0.5f * wedge + 0.02f * Mathf.Sin(r * 2.2f);     // the flat top, lathe-turned
                v += (Noise(dir.x * 30f + 50f, dir.y * 30f + 50f) - 0.5f) * 0.07f;
                v = Mathf.Max(0.05f, v);
                return new Color(v * 0.96f, v, v * 1.06f, Mathf.Clamp01(c - r));
            });
        });

        /// <summary>The turning dial face: black enamel with engraved marks, one per number.</summary>
        public static Sprite Face(int dialSize, int labelEvery)
        {
            string key = "face" + dialSize + "_" + labelEvery;
            if (Made.TryGetValue(key, out Sprite made) && made != null) return made;
            int size = DialRadius * 2;
            float c = DialRadius;
            float step = Mathf.PI * 2f / dialSize;
            const float markOuter = DialRadius - 8f;
            return Made[key] = Paint(size, size, (x, y) =>
            {
                float dx = x - c, dy = y - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float v = 0.03f + (Hash((int)x, (int)y) - 0.5f) * 0.012f;
                if (r > DialRadius - 5f) v = 0.1f;   // the face's turned edge
                var col = new Color(v, v, v * 1.05f, Mathf.Clamp01(c - r));

                float angle = Mathf.Atan2(-dx, dy);   // counter-clockwise from the top, like the numbers
                int n = Mathf.RoundToInt(angle / step);
                float across = Mathf.Abs(angle - n * step) * r;
                bool major = ((n % dialSize) + dialSize) % dialSize % labelEvery == 0;
                float half = major ? 2.6f : 1.4f, length = major ? 30f : 16f;
                float a = Mathf.Clamp01(half - across + 0.5f) * Mathf.Clamp01(r - (markOuter - length) + 0.5f) * Mathf.Clamp01(markOuter - r + 0.5f);
                if (a > 0f)
                {
                    Color mark = major ? Ivory : new Color(0.72f, 0.71f, 0.66f);
                    col = Mix(col, mark, a);
                }
                return col;
            });
        }

        /// <summary>The light on the dial face: a gloss wedge and the bezel's shadow. Does not turn.</summary>
        public static Sprite FaceLight => Cached("facelight", () =>
        {
            int size = DialRadius * 2;
            float c = DialRadius;
            return Paint(size, size, (x, y) =>
            {
                Polar(x - c, y - c, out float r, out Vector2 dir);
                float lit = Vector2.Dot(dir, Light2);
                float white = 0.1f * Mathf.Pow(Mathf.Abs(lit), 14f) + 0.04f * Mathf.Clamp01(lit) * (r / DialRadius);
                float black = 0.6f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DialRadius - 26f, DialRadius, r)) * Mathf.Clamp01(0.3f + 0.7f * lit);
                return Lighting(white, black, Mathf.Clamp01(c - r));
            });
        });

        /// <summary>The turning knob: a knurled rim, a lathe-turned top with one engraved line, a brass cap.</summary>
        public static Sprite Knob => Cached("knob", () =>
        {
            int size = KnobRadius * 2;
            float c = KnobRadius;
            const int ridges = 64;
            return Paint(size, size, (x, y) =>
            {
                float dx = x - c, dy = y - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(-dx, dy);
                Color col;
                if (r > RimOut) col = Grey(0.04f);
                else if (r > RimIn) col = Grey(0.2f + 0.13f * Mathf.Cos(angle * ridges) - 0.05f * Mathf.InverseLerp(RimIn, RimOut, r));
                else if (r > ChamferIn) col = Grey(0.33f);
                else if (r > CapRadius)
                {
                    col = Grey(0.26f + 0.02f * Mathf.Sin(r * 2.4f));
                    float a = Mathf.Clamp01(2.6f - Mathf.Abs(angle) * r + 0.5f) * Mathf.Clamp01(r - 52f) * Mathf.Clamp01(ChamferIn - 3f - r);
                    if (dy > 0f && a > 0f) col = Mix(col, Ivory, a);
                }
                else if (r > CapRadius - 2.5f) col = new Color(0.12f, 0.09f, 0.05f);
                else
                {
                    float b = 0.82f + 0.08f * Mathf.Sin(r * 1.5f);
                    col = new Color(0.62f * b, 0.47f * b, 0.22f * b);
                }
                col.a = Mathf.Clamp01(c - r);
                return col;
            });
        });

        /// <summary>The light on the knob. Does not turn.</summary>
        public static Sprite KnobLight => Cached("knoblight", () =>
        {
            int size = KnobRadius * 2;
            float c = KnobRadius;
            return Paint(size, size, (x, y) =>
            {
                float dx = x - c, dy = y - c;
                Polar(dx, dy, out float r, out Vector2 dir);
                float lit = Vector2.Dot(dir, Light2);
                float white = 0f, black = 0f;
                if (r > RimOut) { }
                else if (r > RimIn) { white = 0.24f * Mathf.Clamp01(lit) * Mathf.Clamp01(lit); black = 0.5f * Mathf.Clamp01(-lit); }
                else if (r > ChamferIn) { white = 0.5f * Mathf.Clamp01(lit); black = 0.45f * Mathf.Clamp01(-lit); }
                else if (r > CapRadius) white = 0.3f * Mathf.Pow(Mathf.Abs(lit), 10f) + 0.05f * Mathf.Clamp01(lit);
                else
                {
                    // A domed brass cap: one bright spot toward the light, shade on the far side.
                    float sx = dx + 10f, sy = dy - 12f;
                    white = 0.6f * Mathf.Exp(-(sx * sx + sy * sy) / 110f);
                    black = 0.4f * Mathf.Clamp01(-lit) * (r / CapRadius);
                }
                return Lighting(white, black, Mathf.Clamp01(RimOut - r));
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

        /// <summary>The maker's brass plate, with a screw at each end.</summary>
        public static Sprite Plate => Cached("plate", () =>
        {
            const int w = 300, h = 40;
            return Paint(w, h, (x, y) =>
            {
                float v = 0.66f + 0.22f * (y / h) + (Noise(x * 0.9f, y * 0.06f) - 0.5f) * 0.1f;
                if (y > h - 2.5f || x < 2.5f) v += 0.22f;
                if (y < 2.5f || x > w - 2.5f) v -= 0.3f;
                var col = new Color(0.86f * v, 0.66f * v, 0.3f * v, 1f);
                foreach (float sx in new[] { 16f, w - 16f })
                {
                    float dx = x - sx, dy = y - h * 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 7.5f) continue;
                    float s = 0.42f + 0.25f * Vector2.Dot(new Vector2(dx, dy) / 7f, Light2);
                    if (Mathf.Abs(dx - dy) < 1.6f) s = 0.1f;   // the slot
                    col = Mix(col, new Color(0.8f * s, 0.62f * s, 0.3f * s, 1f), Mathf.Clamp01(6.5f - r));
                    if (r > 6.5f) col = Mix(col, new Color(0.1f, 0.07f, 0.03f, 1f), 0.6f);
                }
                return col;
            });
        });

        /// <summary>The brass pointer that marks the number at twelve o'clock (its tip is at the bottom).</summary>
        public static Sprite Pointer => Cached("pointer", () =>
        {
            const int w = 36, h = 46;
            return Paint(w, h, (x, y) =>
            {
                float half = y >= 26f ? 12f : 12f * (y - 1f) / 25f;
                float off = Mathf.Abs(x - w * 0.5f);
                float a = Mathf.Clamp01(half - off + 0.5f) * Mathf.Clamp01(h - 1f - y);
                float v = x < w * 0.5f ? 1.08f : 0.7f;   // two facets, the left one toward the light
                if (half - off < 1.6f) v *= 0.55f;
                v *= 0.85f + 0.2f * (y / h);
                return new Color(0.86f * v, 0.67f * v, 0.3f * v, a);
            });
        });

        /// <summary>Radius of a pin socket in the door, pixels.</summary>
        public const float SocketRadius = 9f;

        /// <summary>The domed brass head of a locking pin, seen end on.</summary>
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

        // ---------- the door ----------

        private static Color DoorPixel(float x, float y, Vector2[] slots, Vector2[] rivets, Vector4[] scratches)
        {
            const float S = DoorSize;
            float blot = Fbm(x * 0.007f, y * 0.007f);
            float v = 0.2f * (0.82f + 0.3f * (y / S));
            v += (Noise(x * 0.015f, y * 0.9f) - 0.5f) * 0.04f;      // brushed along its width
            v += (Hash((int)x, (int)y) - 0.5f) * 0.022f;            // cast grain
            v *= 0.78f + 0.44f * blot;                               // uneven wear

            float d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(S - x, S - y));
            bool towardLight = S - y <= d + 0.01f || x <= d + 0.01f;   // the nearest edge is the top or the left
            if (d < 7f) v += (towardLight ? 0.16f : -0.12f) * (1f - d / 7f);
            if (d >= 44f && d < 52f) v += towardLight ? 0.12f : -0.1f;   // the raised panel's edge
            else if (d >= 52f) v += 0.018f;
            else if (d >= 34f && !towardLight) v -= 0.07f * (d - 34f) / 10f;   // the panel's shadow on the frame

            v *= 1.14f - 0.55f * Vector2.Distance(new Vector2(x, y), new Vector2(0.36f * S, 0.72f * S)) / S;   // a pool of torchlight
            var col = new Color(v * 0.96f, v, v * 1.07f, 1f);

            float rust = Mathf.Clamp01((blot - 0.55f) * 4f) * Mathf.Clamp01(1f - d / 130f);
            if (rust > 0f) col = Mix(col, new Color(0.3f, 0.17f, 0.09f) * (0.55f + v * 1.6f), rust * 0.6f);

            foreach (Vector4 s in scratches)
            {
                if (x < Mathf.Min(s.x, s.z) - 1f || x > Mathf.Max(s.x, s.z) + 1f || y < Mathf.Min(s.y, s.w) - 1f || y > Mathf.Max(s.y, s.w) + 1f) continue;
                float dist = SegmentDistance(new Vector2(x, y), new Vector2(s.x, s.y), new Vector2(s.z, s.w));
                if (dist < 0.9f) col += Grey(0.06f * (1f - dist / 0.9f));
            }

            foreach (Vector2 socket in slots)
            {
                float dx = x - socket.x, dy = y - socket.y;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > SocketRadius + 3f) continue;
                float toLight = r > 0.01f ? Vector2.Dot(new Vector2(dx, dy) / r, Light2) : 0f;
                // A drilled hole: dark inside, shaded under its near lip, with a thin lit rim on the far side.
                Color hole = Grey(0.02f + 0.05f * Mathf.Clamp01(-toLight) * (r / SocketRadius));
                col = Mix(col, hole, Mathf.Clamp01(SocketRadius - r + 0.5f));
                if (r > SocketRadius) col += Grey(0.1f * Mathf.Clamp01(-toLight) * Mathf.Clamp01(SocketRadius + 2.5f - r));
            }

            if (d < 46f)
                foreach (Vector2 rivet in rivets)
                {
                    float dx = x - rivet.x, dy = y - rivet.y;
                    if (Mathf.Abs(dx) > 18f || Mathf.Abs(dy) > 18f) continue;
                    const float R = 11f;
                    float shadow = new Vector2(dx - 2.5f, dy + 3.5f).magnitude;
                    col *= Mathf.Lerp(0.5f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 15f, shadow)));
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= R) continue;
                    var n = new Vector3(dx / R * 0.8f, dy / R * 0.8f, Mathf.Sqrt(1f - r * r / (R * R)) + 0.45f).normalized;
                    float diffuse = Mathf.Max(0f, Vector3.Dot(n, Light3));
                    float spec = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, (Light3 + Vector3.forward).normalized)), 50f);
                    float head = 0.07f + 0.3f * diffuse + 0.5f * spec + (Hash((int)x, (int)y) - 0.5f) * 0.02f;
                    col = Mix(col, new Color(head * 0.96f, head, head * 1.07f, 1f), Mathf.Clamp01(R - r));
                }
            col.a = 1f;
            return col;
        }

        private static Vector4[] Scratches()
        {
            var random = new System.Random(7);   // the same scratches every time
            var list = new Vector4[18];
            for (int i = 0; i < list.Length; i++)
            {
                float x = (float)random.NextDouble() * DoorSize, y = (float)random.NextDouble() * DoorSize;
                float angle = (float)random.NextDouble() * Mathf.PI, length = 20f + (float)random.NextDouble() * 90f;
                list[i] = new Vector4(x, y, x + Mathf.Cos(angle) * length, y + Mathf.Sin(angle) * length);
            }
            return list;
        }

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

        internal static Color Grey(float v) => new Color(v * 0.96f, v, v * 1.06f, 0f);

        internal static Color Mix(Color under, Color over, float amount)
        {
            float a = under.a;
            Color c = Color.Lerp(under, over, amount);
            c.a = a;
            return c;
        }

        // White at strength `white` laid over black at strength `black`, as one see-through colour.
        private static Color Lighting(float white, float black, float mask)
        {
            white = Mathf.Clamp01(white);
            black = Mathf.Clamp01(black);
            float alpha = white + black * (1f - white);
            float shade = alpha > 0.0001f ? white / alpha : 0f;
            return new Color(shade, shade, shade, alpha * mask);
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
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
