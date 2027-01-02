using System;
using System.Linq;
using Gravelight.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What armour is made of: riveted mail, plate steel, brass and leather, each painted in code and laid on edge to edge, in metres;
    /// and the leather of the cultist's gloves and clothes, dyed afresh, with a grain that shows close up.
    /// ("Cultist Tpose" by bumstrum is CC-BY: the change is noted in CREDITS.md.)
    /// </summary>
    internal static class ArmourCloth
    {
        private const string Pictures = "Assets/Gravelight/Textures/Armour/", Materials = "Assets/Gravelight/Materials/Armour/";
        // Raised whenever a picture below is painted in another way, so that it is painted again.
        private const string MailStamp = "armour-mail-v1", SteelStamp = "armour-steel-v2", BrassStamp = "armour-brass-v1", LeatherStamp = "armour-leather-v2", DyeStamp = "armour-dyed-v2", GrainStamp = "armour-grain-v1";

        // ---------- mail ----------

        // So many rings lie side by side in a row, and so many rows over each other, before the picture begins again: an even number of rows,
        // for every other one leans the other way. How far apart rings and rows are, how wide a ring is from the middle of its wire, and half that wire's thickness, metres.
        private const int RingsAcross = 12, RingRows = 30;
        private const float RingApart = 0.0076f, RowApart = 0.003f, RingRadius = 0.00335f, Wire = 0.00066f, Lean = 40f * Mathf.Deg2Rad;
        private static readonly Vector2 MailMetres = new Vector2(RingsAcross * RingApart, RingRows * RowApart);

        /// <summary>Riveted mail, each ring through four others.</summary>
        internal static Material Mail()
        {
            Material mail = Laid(Build(Materials + "Armour_Mail.mat", Pictures + "Armour_Mail", MailStamp, MailAt, 1024, 1024, MailMetres, TextureWrapMode.Repeat, twoSided: true, squeezed: true), MailMetres);
            return mail;
        }

        private static (Color32, Color32, float) MailAt(float u, float v)
        {
            float x = u * MailMetres.x, y = v * MailMetres.y, high = float.MinValue, rubbed = 0f;
            int row = Mathf.FloorToInt(v * RingRows), which = 0;
            for (int r = row - 2; r <= row + 2; r++)
            {
                bool other = (r & 1) != 0;
                float shift = other ? 1f : 0.5f;
                int near = Mathf.RoundToInt(u * RingsAcross - shift);
                for (int k = near - 1; k <= near + 1; k++)
                {
                    float dx = x - (k + shift) * RingApart, dy = (y - (r + 0.5f) * RowApart) / Mathf.Cos(Lean);
                    float off = (Mathf.Sqrt(dx * dx + dy * dy) - RingRadius) / Wire;
                    if (Mathf.Abs(off) >= 1f) continue;
                    int ring = Wrap(r, RingRows) * RingsAcross + Wrap(k, RingsAcross);
                    // The wire is hammered flat. Where its ends lie over each other a rivet goes through them.
                    float at = dy * Mathf.Sin(Lean) * (other ? -1f : 1f) + Wire * 0.85f * Mathf.Sqrt(1f - off * off * off * off);
                    float turn = (0.25f + 0.5f * Smithy.Chance(ring, 3)) * Mathf.PI * (other ? 1f : -1f);
                    float rivet = new Vector2(dx - RingRadius * Mathf.Cos(turn), dy - RingRadius * Mathf.Sin(turn)).magnitude / (Wire * 1.15f);
                    if (rivet < 1f) at += Wire * 0.45f * Mathf.Sqrt(1f - rivet * rivet);
                    if (at <= high) continue;
                    (high, which) = (at, ring);
                    rubbed = 1f - off * off;
                }
            }
            if (high == float.MinValue) return (new Color32(20, 17, 15, 255), new Color32(0, 40, 0, 26), -0.0034f);     // what is worn under it
            float lit = Ramp(-0.0026f, 0.0016f, high), grain = RingNoise.At(7.3f, u * 400f, v * 400f, 400, 400), own = Smithy.Chance(which, 4);
            float rust = Ramp(0.72f, 1f, own) * 0.5f + 0.35f * (1f - lit);
            Vector3 colour = Vector3.Lerp(new Vector3(0.72f, 0.71f, 0.69f), new Vector3(0.43f, 0.33f, 0.25f), rust) * (0.84f + 0.16f * own) * (0.8f + 0.2f * lit) * (0.95f + 0.1f * grain);
            float smooth = Mathf.Lerp(0.3f, 0.62f, lit) * (1f - 0.45f * rust) + 0.05f * (rubbed - 0.5f) + 0.06f * (grain - 0.5f);
            return (Stored(colour), new Color32(Byte(1f - 0.35f * rust), Byte(Mathf.Lerp(0.3f, 1f, lit)), 0, Byte(smooth)), high);
        }

        // ---------- plates ----------

        private static readonly Vector2 SteelMetres = new Vector2(0.24f, 0.24f);

        /// <summary>Plate steel, hammered out and polished, with the scratches and the stains of its years.</summary>
        internal static Material Steel() =>
            Laid(Build(Materials + "Armour_Steel.mat", Pictures + "Armour_Steel", SteelStamp, SteelAt, 1024, 1024, SteelMetres, TextureWrapMode.Repeat, squeezed: true), SteelMetres);

        private static (Color32, Color32, float) SteelAt(float u, float v)
        {
            float dents = RingNoise.Layered(2.7f, u * 10f, v * 10f, 10, 10), clouds = RingNoise.Layered(5.1f, u * 5f, v * 5f, 5, 5), blots = RingNoise.Layered(8.8f, u * 24f, v * 24f, 24, 24), grain = RingNoise.At(9.3f, u * 340f, v * 340f, 340, 340);
            // Each lot of scratches runs its own way; whole numbers, so that they run on over the edge.
            float Scratches(int across, int up, int fine, int length, float from) => Ramp(from, 1f, RingNoise.At(fine * 0.37f, (u * across + v * up) * fine, (v * across - u * up) * length, fine, length));
            float scratch = Mathf.Max(Scratches(1, 2, 170, 5, 0.83f), Mathf.Max(Scratches(3, -1, 110, 4, 0.85f), Scratches(1, -3, 90, 6, 0.87f)));
            // Rust has eaten small pits into it here and there, close together.
            float pits = Ramp(0.66f, 0.8f, RingNoise.Layered(12.6f, u * 90f, v * 90f, 90, 90)) * Ramp(0.52f, 0.72f, blots) * Ramp(0.4f, 0.62f, clouds);
            float stain = Ramp(0.42f, 0.78f, 0.6f * clouds + 0.4f * blots);
            Vector3 colour = Vector3.Lerp(new Vector3(0.78f, 0.78f, 0.77f), new Vector3(0.58f, 0.555f, 0.53f), stain) * (0.96f + 0.08f * grain);
            colour = Vector3.Lerp(colour, new Vector3(0.3f, 0.24f, 0.2f), 0.55f * pits) * (1f + 0.05f * scratch);
            float smooth = Mathf.Lerp(0.72f, 0.52f, stain) - 0.12f * scratch - 0.25f * pits + 0.05f * (grain - 0.5f);
            float height = 0.00016f * dents - 0.000014f * scratch - 0.00005f * pits + 0.000002f * grain;
            return (Stored(colour), new Color32(Byte(1f - 0.5f * pits), Byte(1f - 0.3f * pits), 0, Byte(smooth)), height);
        }

        private static readonly Vector2 BrassMetres = new Vector2(0.2f, 0.2f);

        /// <summary>Old brass, for edges, rivets and buckles.</summary>
        internal static Material Brass() =>
            Laid(Build(Materials + "Armour_Brass.mat", Pictures + "Armour_Brass", BrassStamp, (u, v) => Smithy.Brass(u, v, 0.01f, 0f, 0f, 0.12f), 512, 512, BrassMetres, TextureWrapMode.Repeat, squeezed: true), BrassMetres);

        // ---------- leather ----------

        private static readonly Vector2 LeatherMetres = new Vector2(0.06f, 0.06f);
        private const int GrainAcross = 44;

        /// <summary>Brown leather, for straps.</summary>
        internal static Material Leather() =>
            Laid(Build(Materials + "Armour_Leather.mat", Pictures + "Armour_Leather", LeatherStamp, LeatherAt, 512, 512, LeatherMetres, TextureWrapMode.Repeat, squeezed: true), LeatherMetres);

        private static (Color32, Color32, float) LeatherAt(float u, float v)
        {
            float grain = Grain(u, v), clouds = RingNoise.Layered(3.9f, u * 4f, v * 4f, 4, 4);
            Vector3 colour = Vector3.Lerp(new Vector3(0.11f, 0.07f, 0.047f), new Vector3(0.26f, 0.168f, 0.108f), 0.25f + 0.45f * grain + 0.3f * (clouds - 0.5f));
            return (Stored(colour), new Color32(0, Byte(0.7f + 0.3f * grain), 0, Byte(0.3f + 0.16f * grain + 0.1f * (clouds - 0.5f))), 0.00016f * grain);
        }

        // The grain of leather: small cushions of all shapes with creases between them. How high it is there, 0..1; it repeats both ways.
        private static float Grain(float u, float v)
        {
            float x = u * GrainAcross, y = v * GrainAcross;
            x += 1.1f * (RingNoise.At(1.4f, u * 9f, v * 9f, 9, 9) - 0.5f);
            y += 1.1f * (RingNoise.At(6.4f, u * 9f, v * 9f, 9, 9) - 0.5f);
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float first = float.MaxValue, second = float.MaxValue;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cell = Wrap(iy + dy, GrainAcross) * GrainAcross + Wrap(ix + dx, GrainAcross);
                    float off = new Vector2(ix + dx + 0.15f + 0.7f * Smithy.Chance(cell, 1) - x, iy + dy + 0.15f + 0.7f * Smithy.Chance(cell, 2) - y).magnitude;
                    if (off < first) (second, first) = (first, off);
                    else if (off < second) second = off;
                }
            return Mathf.Clamp01(Ramp(0f, 0.42f, second - first) * (1f - 0.35f * first));
        }

        /// <summary>
        /// The leather of the cultist's gloves and clothes, dyed: what is brown on them in <paramref name="dye"/>, and what is black in
        /// <paramref name="other"/>. Null without the model.
        /// </summary>
        /// <param name="name">What the material is called; each has one of its own, and all show the same pictures.</param>
        internal static Material Dyed(string name, Color dye, Color other)
        {
            Material worn = AssetDatabase.LoadAllAssetsAtPath("Assets/Gravelight/Models/Enemies/Cultist/Cultist.glb").OfType<Material>().FirstOrDefault(m => m.name.StartsWith("cultistbody", StringComparison.Ordinal));
            Shader lit = Shader.Find("HDRP/Lit");
            if (worn == null || lit == null) return null;
            string colours = $"{Pictures}{name}_colour.jpg", mask = Pictures + "Armour_Hide_mask.png", bumps = Pictures + "Armour_Hide_normal.png", grain = Pictures + "Armour_Hide_grain.png";
            string stamp = $"{DyeStamp}-{ColorUtility.ToHtmlStringRGB(dye)}-{ColorUtility.ToHtmlStringRGB(other)}";
            if (!ModelMaterials.IsMade(colours, stamp))
            {
                var from = (Texture2D)worn.GetTexture("baseColorTexture");
                ModelMaterials.SavePicture(colours, Dye(ModelMaterials.Texels(from), from.width, from.height, dye, other), from.width, from.height, true, false, TextureWrapMode.Clamp, stamp);
            }
            if (!ModelMaterials.IsMade(mask, DyeStamp))
            {
                // Shaded parts in red, rough ones in green. It is less smooth than it was, which looked wet. Only leather takes the grain: the rest is cloth.
                Texture2D from = (Texture2D)worn.GetTexture("metallicRoughnessTexture"), painted = (Texture2D)worn.GetTexture("baseColorTexture");
                Color32[] shine = ModelMaterials.Texels(from);
                float[] brown = Brown(ModelMaterials.Texels(painted), painted.width, painted.height);
                var made_ = new Color32[shine.Length];
                for (int i = 0; i < made_.Length; i++)
                {
                    float hide = brown[(i / from.width * painted.height / from.height) * painted.width + i % from.width * painted.width / from.width];
                    made_[i] = new Color32(0, (byte)(105 + shine[i].r * 150 / 255), Byte(hide), Byte((0.12f + 0.5f * (1f - shine[i].g / 255f)) * Mathf.Lerp(0.5f, 1f, hide)));
                }
                SavePlain(mask, DyeStamp, made_, from.width, from.height, TextureWrapMode.Clamp, i => i.alphaSource = TextureImporterAlphaSource.FromInput);
            }
            if (!ModelMaterials.IsMade(bumps, DyeStamp))
            {
                var from = (Texture2D)worn.GetTexture("normalTexture");
                SavePlain(bumps, DyeStamp, ModelMaterials.Texels(from), from.width, from.height, TextureWrapMode.Clamp, i => i.textureType = TextureImporterType.NormalMap);
            }
            if (!ModelMaterials.IsMade(grain, GrainStamp)) PaintGrain(grain);

            string path = $"{Materials}{name}.mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (made == null)
            {
                ModelMaterials.Folder(Materials.TrimEnd('/'));
                AssetDatabase.CreateAsset(made = new Material(lit), path);
            }
            made.shader = lit;
            made.SetColor("_BaseColor", Color.white);
            made.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(colours));
            made.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(mask));
            made.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(bumps));
            made.SetFloat("_NormalScale", 1f);
            made.SetTexture("_DetailMap", AssetDatabase.LoadAssetAtPath<Texture2D>(grain));
            made.SetTextureScale("_DetailMap", Vector2.one * (AtlasMetres / LeatherMetres.x));
            made.SetFloat("_LinkDetailsWithBase", 0f);
            made.SetFloat("_DetailAlbedoScale", 0.55f);
            made.SetFloat("_DetailNormalScale", 0.75f);
            made.SetFloat("_DetailSmoothnessScale", 0.5f);
            made.SetFloat("_DoubleSidedEnable", 1f);
            HDMaterial.ValidateMaterial(made);
            EditorUtility.SetDirty(made);
            return made;
        }

        // How much of the cultist his picture covers from side to side, metres, at the size that the arms are made in.
        private const float AtlasMetres = 0.85f;

        /// <summary>How often the mail's picture goes into the cultist's, across and up: for clothes of his that are of mail.</summary>
        internal static Vector2 OnTheAtlas => new Vector2(AtlasMetres / MailMetres.x, AtlasMetres / MailMetres.y);

        // The colours evened out (the gloves are light on the back and nearly black in the palm), and laid on again in another dye.
        private static Color32[] Dye(Color32[] painted, int width, int height, Color dye, Color other)
        {
            const int wide = 36;
            float[] light = Array.ConvertAll(painted, c => (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f), around = Blurred(light, width, height, wide);
            float[] brown = Brown(painted, width, height);
            var made = new Color32[painted.Length];
            for (int i = 0; i < made.Length; i++)
            {
                float here = light[i] / Mathf.Max(0.02f, around[i]), worn = Mathf.Clamp(0.5f + 0.62f * (here - 0.28f), 0.3f, 1.75f) * (0.82f + 0.9f * Mathf.Min(0.35f, around[i]));
                Color with = Color.Lerp(other, dye, brown[i]) * worn;
                // Worn places are paler, creases darker and redder.
                with = Color.Lerp(with, new Color(with.r * 1.05f, with.g * 0.9f, with.b * 0.8f), Mathf.Clamp01(1f - here) * 0.8f);
                made[i] = new Color32(Byte(with.r), Byte(with.g), Byte(with.b), 255);
            }
            return made;
        }

        // How much of a place is leather, which is painted brown: the clothes are black.
        private static float[] Brown(Color32[] painted, int width, int height) =>
            Array.ConvertAll(Blurred(Array.ConvertAll(painted, c => Mathf.Clamp01(((c.r - c.b) / Mathf.Max(8f, c.r) - 0.14f) / 0.14f)), width, height, 5), b => Ramp(0.3f, 0.7f, b));

        private static float[] Blurred(float[] from, int width, int height, int reach)
        {
            float[] Along(float[] a, int count, int lines, int step, int line)
            {
                var b = new float[a.Length];
                for (int l = 0; l < lines; l++)
                {
                    float sum = 0f;
                    int n = 0;
                    for (int i = -reach; i < count; i++)
                    {
                        if (i + reach < count) (sum, n) = (sum + a[l * line + (i + reach) * step], n + 1);
                        if (i - reach - 1 >= 0) (sum, n) = (sum - a[l * line + (i - reach - 1) * step], n - 1);
                        if (i >= 0) b[l * line + i * step] = sum / n;
                    }
                }
                return b;
            }
            for (int pass = 0; pass < 2; pass++) from = Along(Along(from, width, height, 1, width), height, width, width, 1);
            return from;
        }

        // Its light and dark in red, which way it faces in green and alpha, its shine in blue: that is how the lit shader wants what is seen close up.
        private static void PaintGrain(string path)
        {
            const int size = 512;
            var high = new float[size * size];
            for (int i = 0; i < high.Length; i++) high[i] = Grain((i % size + 0.5f) / size, (i / size + 0.5f) / size);
            float middle = high.Average();
            Color32[] facing = Tilt(high.Select(h => h * 0.00016f).ToArray(), size, size, LeatherMetres.x, LeatherMetres.y);
            var texels = new Color32[high.Length];
            for (int i = 0; i < texels.Length; i++) texels[i] = new Color32(Byte(0.5f + 0.3f * (high[i] - middle)), facing[i].g, Byte(0.5f + 0.3f * (high[i] - middle)), facing[i].r);
            SavePlain(path, GrainStamp, texels, size, size, TextureWrapMode.Repeat, i => i.alphaSource = TextureImporterAlphaSource.FromInput);
        }

        // ---------- common to them ----------

        // Its pictures are laid on in metres.
        private static Material Laid(Material material, Vector2 metres)
        {
            if (material == null) return null;
            material.SetTextureScale("_BaseColorMap", new Vector2(1f / metres.x, 1f / metres.y));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static int Wrap(int i, int ring) => (i % ring + ring) % ring;
    }
}
