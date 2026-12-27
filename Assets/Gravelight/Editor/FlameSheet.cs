using Gravelight.Game;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Paints the moving pictures of a torch's, a candle's and a hearth's flames (see <see cref="FlamePicture"/>): sheets of
    /// frames that run in a ring, made entirely here. A torch burns ragged, with tongues that tear off as they rise; a
    /// candle burns as a drop with a blue foot and a point that leans a little; the fire in a hearth is broad, and has several tongues
    /// that rise and sink out of one hot foot.
    /// <example><code>
    /// string sheet = FlameSheet.Torch();   // an asset path, painted when missing or out of date
    /// </code></example>
    /// </summary>
    public static class FlameSheet
    {
        /// <summary>Frames across and down a sheet.</summary>
        public const int Columns = 8, Rows = 4;
        private const int FrameSize = 128, HearthFrameSize = 256;
        // A still flame's picture, texels, how much of a frame's width it keeps (a flame fills less than a quarter of it), and when.
        private const int StillWide = 64, StillTall = 128;
        private const float StillShare = 0.45f, StillMoment = 0.3f;
        private const string Dir = "Assets/Gravelight/Textures/Vfx/";
        // Raised whenever a recipe below changes, so the sheets are painted again.
        private const string Stamp = "flame-v3";

        // The colour of fire from its coolest edge to its hottest middle (as light, not as stored in a picture). It is drawn
        // brighter than white, where red has long reached its limit and green has not: the yellow that a fire looks to have
        // came out a pale green against the walls it lit, so its middle is painted orange. Its rim is far darker than its middle:
        // the wall behind a torch is lit nearly as bright as the fire is, and only the rim shows where the one ends.
        private static readonly (float heat, Vector3 colour)[] Fire =
        {
            (0f, new Vector3(0.2f, 0.034f, 0.0012f)), (0.35f, new Vector3(0.48f, 0.1f, 0.004f)),
            (0.7f, new Vector3(0.85f, 0.27f, 0.018f)), (1f, new Vector3(1f, 0.52f, 0.12f)),
        };
        private static readonly Vector3 Foot = new Vector3(0.05f, 0.16f, 0.75f);   // the blue at the foot of a candle's flame

        /// <summary>The sheet of a torch's flame.</summary>
        public static string Torch() => Sheet("flame_torch_8x4.png", TorchAt);

        /// <summary>The sheet of a candle's flame.</summary>
        public static string Candle() => Sheet("flame_candle_8x4.png", CandleAt);

        /// <summary>The sheet of a hearth's fire.</summary>
        public static string Hearth() => Sheet("flame_hearth_8x4.png", HearthAt, HearthFrameSize, "flame-hearth-v3");

        /// <summary>
        /// One moment of a candle's flame, twice as tall as wide and trimmed at its sides: for flames that are cards on a model
        /// (see <see cref="CandleFlames"/>).
        /// </summary>
        public static string Still()
        {
            const string path = Dir + "flame_candle_still.png";
            if (ModelMaterials.IsMade(path, Stamp)) return path;
            var texels = new Color32[StillWide * StillTall];
            for (int i = 0; i < texels.Length; i++)
                texels[i] = CandleAt(((i % StillWide + 0.5f) / StillWide * 2f - 1f) * StillShare, (i / StillWide + 0.5f) / StillTall, StillMoment).gamma;
            ModelMaterials.SavePicture(path, texels, StillWide, StillTall, true, true, TextureWrapMode.Clamp, Stamp);
            return path;
        }

        /// <summary>
        /// A torch's flame at a point of its picture: its colour as light and, in alpha, how much it hides.
        /// </summary>
        /// <param name="u">Across the picture, -1 to 1.</param>
        /// <param name="v">Up the picture, 0 to 1.</param>
        /// <param name="t">When, 0 to 1: 1 is 0 again.</param>
        public static Color TorchAt(float u, float v, float t)
        {
            float y = (v - FlamePicture.Foot) / (FlamePicture.Tip - FlamePicture.Foot);
            if (y <= 0f || y >= 1f) return Clear;
            float c = u - (RingNoise.At(3.7f, y * 1.7f - t * 6f, t * 3f, 6, 3) - 0.5f) * 0.8f * Mathf.Pow(y, 1.3f);   // sways more the higher
            float half = 0.44f * (0.45f + 0.55f * Ramp(0f, 0.24f, y)) * Mathf.Pow(1f - y, 0.62f);
            float ragged = RingNoise.Layered(c * 3.1f + 9f, y * 2.6f - t * 12f, t * 4f, 12, 4) - 0.5f;
            float inside = 1f - Mathf.Abs(c) / Mathf.Max(half, 1e-3f) + ragged * (0.7f + 3.4f * y) - 0.42f * Ramp(0.35f, 1f, y);
            float cover = Ramp(0f, 0.2f, inside) * Ramp(0f, 0.12f, y) * (1f - Ramp(0.88f, 1f, y));   // whole before the rim ends, or the wall shows through it
            Vector3 light = Heat(1.2f * Ramp(0f, 1.05f, inside) - 0.05f - 0.3f * y + ragged * 0.3f);
            return new Color(light.x, light.y, light.z, cover);
        }

        /// <summary>A candle's flame at a point of its picture (see <see cref="TorchAt"/>).</summary>
        public static Color CandleAt(float u, float v, float t)
        {
            float tall = 1f + 0.1f * (RingNoise.At(1.3f, 0.5f, t * 5f, 1, 5) - 0.5f);
            float y = (v - FlamePicture.Foot) / ((FlamePicture.Tip - FlamePicture.Foot) * 0.95f * tall);
            if (y <= 0f || y >= 1f) return Clear;
            float c = u - (RingNoise.At(5.1f, y * 0.8f - t * 2f, t * 4f, 2, 4) - 0.5f) * 0.22f * Mathf.Pow(y, 1.6f);
            float half = 0.58f * Mathf.Pow(y, 0.55f) * Mathf.Pow(1f - y, 0.95f);
            float inside = 1f - Mathf.Abs(c) / Mathf.Max(half, 1e-3f);
            Vector3 light = Heat(1.15f * Ramp(0f, 0.75f, inside) - 0.2f * Ramp(0.55f, 1f, y));
            light = Vector3.Lerp(Foot, light, Ramp(0.04f, 0.26f, y));
            return new Color(light.x, light.y, light.z, Ramp(0f, 0.25f, inside) * (0.35f + 0.65f * Ramp(0.05f, 0.32f, y)));
        }

        // The tongues of a hearth's fire: where each stands across the picture (-1 to 1), how high it reaches (0 to 1), and half its width.
        private static readonly (float at, float high, float half)[] Tongues =
        {
            (-0.66f, 0.4f, 0.17f), (-0.42f, 0.7f, 0.21f), (-0.15f, 0.95f, 0.25f), (0.12f, 0.84f, 0.23f), (0.38f, 0.7f, 0.21f), (0.65f, 0.42f, 0.17f),
        };

        /// <summary>A hearth's fire at a point of its picture (see <see cref="TorchAt"/>).</summary>
        public static Color HearthAt(float u, float v, float t)
        {
            float y = (v - FlamePicture.Foot) / (FlamePicture.Tip - FlamePicture.Foot);
            if (y <= 0f || y >= 1f) return Clear;
            float body = 0f;
            for (int k = 0; k < Tongues.Length; k++)
            {
                (float at, float high, float half) = Tongues[k];
                float own = k * 17.3f, up = y / (high * (0.66f + 0.68f * RingNoise.At(own, 0.5f, t * 5f, 1, 5)));   // each rises and sinks by itself
                if (up >= 1f) continue;
                float sway = (RingNoise.At(own + 3.7f, up * 1.7f - t * 6f, t * 3f, 6, 3) - 0.5f) * 0.55f * Mathf.Pow(up, 1.3f) * high;
                float c = u - at * (1f - 0.35f * up) - sway;   // they draw together as they rise
                body += Mathf.Max(0f, 1f - Mathf.Abs(c) / (half * (0.75f + 0.25f * Ramp(0f, 0.3f, up)) * Mathf.Pow(1f - up, 0.62f)));   // and run into one at the foot
            }
            float ragged = RingNoise.Layered(u * 4.6f + 19f, y * 3.4f - t * 12f, t * 4f, 12, 4) - 0.5f;
            float inside = Mathf.Min(body, 1.15f) + ragged * (0.6f + 2.2f * y) - 0.3f * Ramp(0.35f, 1f, y);
            float heat = 1.12f * Ramp(0f, 1.1f, inside) - 0.1f - 0.35f * y + ragged * 0.45f;
            float cover = Ramp(0f, 0.22f, inside) * Ramp(0f, 0.07f, y) * (1f - Ramp(0.9f, 1f, y)) * (1f - Ramp(0.82f, 0.95f, Mathf.Abs(u)));
            cover *= Ramp(-0.25f, 0.25f, heat);   // what tears off and cools thins out: whole, it was a red smudge on the stone behind
            Vector3 light = Heat(heat);
            return new Color(light.x, light.y, light.z, cover);
        }

        /// <summary>A sheet of <paramref name="flame"/>'s frames, each <paramref name="size"/> texels square, first frame top left, as texels from the bottom left.</summary>
        public static Color32[] Paint(System.Func<float, float, float, Color> flame, int size)
        {
            var texels = new Color32[size * Columns * size * Rows];
            for (int frame = 0; frame < Columns * Rows; frame++)
            {
                int left = frame % Columns * size, bottom = (Rows - 1 - frame / Columns) * size;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        texels[(bottom + y) * size * Columns + left + x] = flame((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size, frame / (float)(Columns * Rows)).gamma;
            }
            return texels;
        }

        private static string Sheet(string file, System.Func<float, float, float, Color> flame, int size = FrameSize, string stamp = Stamp)
        {
            string path = Dir + file;
            if (!ModelMaterials.IsMade(path, stamp))
                ModelMaterials.SavePicture(path, Paint(flame, size), size * Columns, size * Rows, true, true, TextureWrapMode.Clamp, stamp);
            return path;
        }

        // Nothing: the colour of a flame's edge, so that blending at the edge does not darken it.
        private static Color Clear => new Color(Fire[0].colour.x, Fire[0].colour.y, Fire[0].colour.z, 0f);

        private static Vector3 Heat(float heat)
        {
            for (int i = 1; i < Fire.Length; i++)
                if (heat <= Fire[i].heat) return Vector3.Lerp(Fire[i - 1].colour, Fire[i].colour, Mathf.InverseLerp(Fire[i - 1].heat, Fire[i].heat, heat));
            return Fire[Fire.Length - 1].colour;
        }

        private static float Ramp(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
    }
}
