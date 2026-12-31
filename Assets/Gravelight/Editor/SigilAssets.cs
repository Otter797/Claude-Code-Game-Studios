using System;
using System.Collections.Generic;
using System.IO;
using Gravelight.Config;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Draws the glowing circles that mark warded and sealed loot, and the spark that hints at what a class can open
    /// (original art, made here in code), and builds their materials, plus the flat dark the vault shows behind its open door.
    /// </summary>
    public static class SigilAssets
    {
        private const string Dir = "Assets/Gravelight/Materials/Sigils";
        private const int Size = 512;

        /// <summary>Makes the sigil textures and materials if they are missing and gives them to <paramref name="loot"/>.</summary>
        public static void Fill(LootConfig loot)
        {
            if (loot == null) return;
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Gravelight/Materials", "Sigils");
            loot.WardSigil = Glow("Sigil_Ward", Ward(), new Color(0.3f, 0.55f, 1f), WardGlow);
            loot.SealSigil = Glow("Sigil_Seal", Seal(), new Color(0.35f, 1f, 0.4f), SealGlow, "seal-v2", 2 * Size);
            loot.SealBurnt = Burnt("Seal_Burnt", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Sigil_Seal.png"));
            loot.SealSigns = Shining("Seal_Signs", SignsPicture(), Color.white, 1f);
            loot.VaultDark = Dark("Vault_Dark");
            loot.GlintSpark = Shining("Loot_Spark", SparkPicture(), loot.GlintColor, SparkGlow);
            EditorUtility.SetDirty(loot);
        }

        /// <summary>How brightly the vault's ward and the alchemist's seal glow (emission, not dimmed by the camera's exposure).</summary>
        public const float WardGlow = 1.6f, SealGlow = 1.4f;
        /// <summary>How brightly the middle of a hint's spark shines (see <see cref="WardGlow"/>).</summary>
        public const float SparkGlow = 2.2f;

        // ------------------------------------------------------------------ the drawings

        // A stroke: a circle's rim (b.x = radius, flag) or a straight line from a to b; "half" is half its width.
        private struct Stroke
        {
            public Vector2 A, B;
            public float Half;
            public bool Ring;
        }

        private static Stroke Ring(float radius, float half) => new Stroke { A = Vector2.zero, B = new Vector2(radius, 0f), Half = half, Ring = true };
        private static Stroke Ring(Vector2 at, float radius, float half) => new Stroke { A = at, B = new Vector2(radius, 0f), Half = half, Ring = true };
        private static Stroke Line(Vector2 a, Vector2 b, float half) => new Stroke { A = a, B = b, Half = half };
        private static Vector2 Polar(float radius, float degrees) =>
            new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * radius;

        private static void Polygon(List<Stroke> strokes, int sides, float radius, float turn, float half)
        {
            for (int i = 0; i < sides; i++)
                strokes.Add(Line(Polar(radius, turn + i * 360f / sides), Polar(radius, turn + (i + 1) * 360f / sides), half));
        }

        // The vault's ward: two rings with rune strokes between them round a six-pointed star and an eye.
        private static List<Stroke> Ward()
        {
            var s = new List<Stroke> { Ring(0.94f, 0.018f), Ring(0.76f, 0.012f), Ring(0.3f, 0.012f), Ring(0.1f, 0.03f) };
            Polygon(s, 3, 0.74f, 0f, 0.014f);
            Polygon(s, 3, 0.74f, 180f, 0.014f);
            var random = new System.Random(7);
            for (int i = 0; i < 16; i++)
            {
                // Each rune: an upright stroke and one or two branches, in the band between the rings.
                float at = i * 22.5f + 11.25f;
                s.Add(Line(Polar(0.8f, at), Polar(0.9f, at), 0.008f));
                int branches = 1 + random.Next(2);
                for (int b = 0; b < branches; b++)
                {
                    float from = 0.8f + 0.1f * (float)random.NextDouble(), to = 0.8f + 0.1f * (float)random.NextDouble();
                    float lean = (random.Next(2) == 0 ? -1f : 1f) * (2.5f + 2f * (float)random.NextDouble());
                    s.Add(Line(Polar(from, at), Polar(to, at + lean), 0.008f));
                }
            }
            return s;
        }

        // The alchemist's seal: the signs of the elements and the planets between two rings, and in those a triangle with a circle at each of its
        // corners, in which the sign of what is poured lights up (see SealRig); from there a line runs to the ring round the dish in the middle.
        private static List<Stroke> Seal()
        {
            const float far = SealRig.PlaceFar, wide = SealRig.PlaceWide, inner = 0.3f;
            var s = new List<Stroke> { Ring(0.94f, 0.011f), Ring(0.915f, 0.0035f), Ring(0.8f, 0.0075f), Ring(inner, 0.0085f), Ring(inner - 0.035f, 0.0035f) };
            for (int i = 0; i < 3; i++)
            {
                float at = i * 120f;
                Vector2 corner = Polar(far, at), next = Polar(far, at + 120f), way = (next - corner).normalized * (wide + 0.004f);
                s.Add(Ring(corner, wide, 0.0085f));
                s.Add(Ring(corner, wide - 0.022f, 0.003f));
                s.Add(Line(corner + way, next - way, 0.0075f));
                s.Add(Line(Polar(far - wide, at), Polar(inner, at), 0.0055f));
                s.Add(Line(Polar(0.8f, at + 60f), Polar(far * 0.5f, at + 60f), 0.0035f));
            }
            for (int i = 0; i < 72; i++)
            {
                float at = i * 5f, off = Mathf.Abs(Mathf.DeltaAngle(at, Mathf.Round(at / 120f) * 120f));
                if (off > 12f) s.Add(Line(Polar(i % 3 == 0 ? 0.755f : 0.775f, at), Polar(0.796f, at), 0.003f));
            }
            for (int i = 0; i < 12; i++) Mark(s, i % 6, i * 30f + 15f);
            for (int i = 0; i < 12; i++) s.Add(Ring(Polar(0.857f, i * 30f), 0.006f, 0.004f));
            return s;
        }

        // One of the small signs in the rim of the seal, its head outwards: the sun, fire, Venus, air, water and earth.
        private static void Mark(List<Stroke> s, int which, float at)
        {
            const float large = 0.036f, half = 0.0042f;
            Vector2 middle = Polar(0.857f, at), up = Polar(large, at), right = Polar(large, at + 90f);
            Vector2 At(float x, float y) => middle + right * x + up * y;
            if (which == 0)
            {
                s.Add(Ring(middle, large * 0.85f, half));
                s.Add(Ring(middle, large * 0.1f, half));
                return;
            }
            if (which == 2)
            {
                s.Add(Ring(At(0f, 0.45f), large * 0.5f, half));
                s.Add(Line(At(0f, -0.05f), At(0f, -1f), half));
                s.Add(Line(At(-0.4f, -0.55f), At(0.4f, -0.55f), half));
                return;
            }
            float head = which == 4 || which == 5 ? -1f : 1f;
            s.Add(Line(At(0f, 0.95f * head), At(-0.9f, -0.6f * head), half));
            s.Add(Line(At(0f, 0.95f * head), At(0.9f, -0.6f * head), half));
            s.Add(Line(At(-0.9f, -0.6f * head), At(0.9f, -0.6f * head), half));
            if (which == 3 || which == 5) s.Add(Line(At(-0.55f, 0.1f * head), At(0.55f, 0.1f * head), half));
        }

        // The signs of the five stuffs, each in a field of its own, white with a soft halo on black.
        private static Texture2D SignsPicture()
        {
            const string path = Dir + "/Seal_Signs.png", stamp = "seal-signs-v1";
            const int field = 256, wide = field * SealRig.SignColumns, high = field * SealRig.SignRows;
            if (!ModelMaterials.IsMade(path, stamp))
            {
                var texels = new Color32[wide * high];
                for (int i = 0; i < texels.Length; i++)
                {
                    int x = i % wide, y = i / wide, sign = y / field * SealRig.SignColumns + x / field;
                    if (sign >= SealRig.Jars)
                    {
                        texels[i] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    var p = new Vector2(((x % field) + 0.5f) / field * 2f - 1f, ((y % field) + 0.5f) / field * 2f - 1f);
                    float away = AlchemySigns.Away(sign, p * SealRig.SignField) / SealRig.SignField, rim = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
                    float light = Mathf.Clamp01(Mathf.Clamp01(0.5f - away * field * 0.5f) + 0.3f * Mathf.Exp(-Mathf.Max(away, 0f) / 0.07f)) * (1f - Mathf.Clamp01((rim - 0.9f) / 0.08f));
                    texels[i] = new Color(light, light, light, 1f);
                }
                ModelMaterials.SavePicture(path, texels, wide, high, true, false, TextureWrapMode.Clamp, stamp);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // White strokes with a soft halo on black, for an additive material.
        private static Color32[] Draw(List<Stroke> strokes, int size)
        {
            var pixels = new Color32[size * size];
            float pixel = 2f / size, soft = size > Size ? 0.018f : 0.03f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) * pixel - 1f, (y + 0.5f) * pixel - 1f);
                    float ink = 0f, halo = 0f;
                    foreach (Stroke s in strokes)
                    {
                        float d;
                        if (s.Ring) d = Mathf.Abs((p - s.A).magnitude - s.B.x);
                        else
                        {
                            Vector2 ab = s.B - s.A;
                            float t = Mathf.Clamp01(Vector2.Dot(p - s.A, ab) / Mathf.Max(ab.sqrMagnitude, 1e-8f));
                            d = (p - (s.A + ab * t)).magnitude;
                        }
                        float edge = d - s.Half;
                        ink = Mathf.Max(ink, 1f - Mathf.Clamp01(edge / pixel + 0.5f));
                        halo = Mathf.Max(halo, Mathf.Exp(-Mathf.Max(edge, 0f) / soft));
                    }
                    float fade = 1f - Mathf.Clamp01((p.magnitude - 0.97f) / 0.03f);   // nothing reaches the card's edge
                    float v = Mathf.Clamp01(ink + halo * 0.22f) * fade;
                    pixels[y * size + x] = new Color(v, v, v, v);
                }
            return pixels;
        }

        /// <summary>
        /// A spark's light at a point of its picture, each of <paramref name="x"/> and <paramref name="y"/> from -1 to 1: a small hot
        /// middle in a faint haze, with four thin rays, the upright ones longer, and four short ones between. None of it reaches the
        /// picture's edge.
        /// </summary>
        public static float Spark(float x, float y)
        {
            const float core = 0.055f, haze = 0.11f, slant = 0.70711f;
            float r = Mathf.Sqrt(x * x + y * y);
            float light = Mathf.Exp(-r * r / (core * core)) + 0.16f * Mathf.Exp(-r / haze) + Ray(y, x, 0.95f) + Ray(x, y, 0.62f)
                + 0.35f * (Ray((x + y) * slant, (x - y) * slant, 0.3f) + Ray((x - y) * slant, (x + y) * slant, 0.3f));
            return Mathf.Clamp01(light) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1f, r)));
        }

        private static float Ray(float along, float across, float reach)
        {
            float left = 1f - Mathf.Abs(along) / reach;
            if (left <= 0f) return 0f;
            float half = 0.022f * (0.25f + 0.75f * left);
            return left * left * Mathf.Exp(-(across * across) / (half * half));
        }

        private static Texture2D SparkPicture()
        {
            const string path = Dir + "/Loot_Spark.png", stamp = "spark-v1";
            const int size = 256;
            if (!ModelMaterials.IsMade(path, stamp))
            {
                var texels = new Color32[size * size];
                for (int i = 0; i < texels.Length; i++)
                {
                    float light = Spark((i % size + 0.5f) / size * 2f - 1f, (i / size + 0.5f) / size * 2f - 1f);
                    texels[i] = new Color(light, light, light, 1f).gamma;
                }
                ModelMaterials.SavePicture(path, texels, size, size, true, false, TextureWrapMode.Clamp, stamp);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ the materials

        // A picture without a stamp is drawn once and stays as it is.
        private static Material Glow(string name, List<Stroke> strokes, Color tint, float glow, string stamp = "", int size = Size)
        {
            string texturePath = $"{Dir}/{name}.png";
            if (stamp == "" ? !File.Exists(texturePath) : !ModelMaterials.IsMade(texturePath, stamp))
                ModelMaterials.SavePicture(texturePath, Draw(strokes, size), size, size, true, true, TextureWrapMode.Clamp, stamp);
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer != null && (importer.wrapMode != TextureWrapMode.Clamp || importer.alphaIsTransparency))
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = false;
                importer.SaveAndReimport();
            }
            return Shining(name, AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath), tint, glow);
        }

        // A picture on black that shines, its light added to what is behind it.
        private static Material Shining(string name, Texture2D texture, Color tint, float glow)
        {
            Shader unlit = Shader.Find("HDRP/Unlit");
            if (texture == null || unlit == null) return null;
            Material mat = LoadOrCreate($"{Dir}/{name}.mat", unlit);
            mat.SetTexture("_UnlitColorMap", texture);
            mat.SetColor("_UnlitColor", tint);
            mat.SetFloat("_SurfaceType", 1f);
            mat.SetFloat("_BlendMode", 1f);            // additive: the black of the card adds nothing
            mat.SetFloat("_DoubleSidedEnable", 1f);
            mat.SetTexture("_EmissiveColorMap", texture);
            mat.SetColor("_EmissiveColor", tint * glow);
            mat.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // The lines of a picture as they are left in the wood: burnt black.
        private static Material Burnt(string name, Texture2D texture)
        {
            Shader unlit = Shader.Find("HDRP/Unlit");
            if (texture == null || unlit == null) return null;
            Material mat = LoadOrCreate($"{Dir}/{name}.mat", unlit);
            mat.SetTexture("_UnlitColorMap", texture);
            mat.SetColor("_UnlitColor", new Color(0.05f, 0.032f, 0.02f, 0.88f));
            mat.SetFloat("_SurfaceType", 1f);
            mat.SetFloat("_BlendMode", 0f);
            mat.SetFloat("_TransparentSortPriority", -2f);   // under the glow
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Dark(string name)
        {
            Shader unlit = Shader.Find("HDRP/Unlit");
            if (unlit == null) return null;
            Material mat = LoadOrCreate($"{Dir}/{name}.mat", unlit);
            mat.SetColor("_UnlitColor", new Color(0.004f, 0.004f, 0.005f));
            mat.SetFloat("_DoubleSidedEnable", 1f);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreate(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            return mat;
        }
    }
}
