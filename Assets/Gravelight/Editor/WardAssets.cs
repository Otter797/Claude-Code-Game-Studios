using System.Threading.Tasks;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Draws the ward that is burnt into a vault's doors (original art, made here in code; the figure itself is <see cref="WardFigure"/>):
    /// charred grooves in the wood, scorched beside, and what glows in them. It is laid on the doors as a decal, so that the wood, its
    /// ledges and its nails stay as they are.
    /// </summary>
    public static class WardAssets
    {
        private const string Path = "Assets/Gravelight/Materials/Sigils/Ward_Mark.mat";
        private const string Pictures = "Assets/Gravelight/Materials/Sigils/ward_mark", Colour = Pictures + "_colour.png", Glow = Pictures + "_glow.png", Bumps = Pictures + "_normal.png";
        // Raised whenever the recipe below changes, so that the pictures are drawn again.
        private const string Stamp = "ward-mark-v1";
        // They cover one metre.
        private const int Size = 2048;
        // How deep the grooves are, and how far beside them the wood is scorched, and lit by what glows in them; metres.
        private const float Deep = 0.0014f, Scorched = 0.0032f, LitBeside = 0.005f;
        // How much the hand that burnt them wavered, metres.
        private const float Wavers = 0.0011f;
        // All of it has ended so far from the lines: from here to there it fades, metres.
        private const float FadesFrom = 0.009f, FadesTo = 0.0135f;

        /// <summary>The material of the ward, its pictures drawn when missing or out of date. Null outside HDRP.</summary>
        public static Material Build()
        {
            Shader shader = Shader.Find("HDRP/Decal");
            if (shader == null) return null;
            if (!ModelMaterials.IsMade(Colour, Stamp) || !ModelMaterials.IsMade(Glow, Stamp) || !ModelMaterials.IsMade(Bumps, Stamp))
            {
                var colour = new Color32[Size * Size];
                var glow = new Color32[colour.Length];
                var high = new float[colour.Length];
                Parallel.For(0, Size, y =>
                {
                    for (int x = 0; x < Size; x++)
                    {
                        int i = y * Size + x;
                        (colour[i], glow[i], high[i]) = At(new Vector2((x + 0.5f) / Size - 0.5f, (y + 0.5f) / Size - 0.5f));
                    }
                });
                ModelMaterials.SavePicture(Colour, colour, Size, Size, true, true, TextureWrapMode.Clamp, Stamp);
                MadeSurface.SavePlain(Glow, Stamp, glow, Size, Size, TextureWrapMode.Clamp, _ => { });
                MadeSurface.SavePlain(Bumps, Stamp, MadeSurface.Tilt(high, Size, Size, 1f, 1f), Size, Size, TextureWrapMode.Clamp, i => i.textureType = TextureImporterType.NormalMap);
            }
            var mark = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (mark == null)
            {
                ModelMaterials.Folder(Path.Substring(0, Path.LastIndexOf('/')));
                mark = new Material(shader);
                AssetDatabase.CreateAsset(mark, Path);
            }
            mark.shader = shader;
            mark.SetColor("_BaseColor", Color.white);
            mark.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Colour));
            mark.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Bumps));
            mark.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Glow));
            mark.SetColor("_EmissiveColor", Color.black);   // how brightly each part of it glows is said in the game, see WardRig
            // How much of it there is anywhere is the colours' alpha. Its glow is not dimmed by the camera's exposure.
            foreach ((string what, float value) in new[] { ("_DecalBlend", 1f), ("_NormalBlendSrc", 0f), ("_MaskBlendSrc", 0f), ("_AffectAlbedo", 1f), ("_AffectNormal", 1f),
                         ("_AffectSmoothness", 1f), ("_AffectMetal", 0f), ("_AffectAO", 0f), ("_AffectEmission", 1f), ("_Smoothness", 0.2f), ("_EmissiveExposureWeight", 0f) })
                mark.SetFloat(what, value);
            HDMaterial.ValidateMaterial(mark);
            EditorUtility.SetDirty(mark);
            return mark;
        }

        /// <summary>
        /// A point of the ward's pictures, told as in <see cref="WardFigure"/>: the colour of what is burnt there (alpha: how much of the
        /// wood that hides), how brightly it glows, and how deep it is burnt in, metres.
        /// </summary>
        public static (Color32 colour, Color32 glow, float height) At(Vector2 at)
        {
            int part = WardFigure.Nearest(at, out float away);
            if (away > FadesTo + Wavers) return (new Color32(20, 12, 8, 0), new Color32(0, 0, 0, 255), 0f);
            float u = at.x + 0.5f, v = at.y + 0.5f;
            float slow = RingNoise.Layered(5.3f, u * 90f, v * 90f, 997, 997) - 0.5f, quick = RingNoise.Layered(8.1f, u * 420f, v * 420f, 997, 997);
            away += Wavers * 2f * slow + 0.0006f * (quick - 0.5f);
            // Char breaks into small plates, and it is between them that it glows.
            float plate = RingNoise.Plates(u * 310f, v * 310f, 997, 1f, 61, out float own), crack = Mathf.Exp(-(plate * plate) / 0.018f);
            float into = Mathf.Clamp01(-away / WardFigure.Half(part)), ends = 1f - MadeSurface.Ramp(FadesFrom, FadesTo, away), beside = Mathf.Max(0f, away);
            float burnt = MadeSurface.Ramp(0.0005f, -0.0006f, away), scorch = Mathf.Exp(-beside / Scorched) * (0.45f + 0.55f * quick) * ends;

            Vector3 coal = new Vector3(0.105f, 0.092f, 0.084f) * (0.55f + 0.6f * own), brown = new Vector3(0.115f, 0.07f, 0.045f);
            Color32 colour = MadeSurface.Stored(Vector3.Lerp(brown, coal, burnt));
            colour.a = MadeSurface.Byte(Mathf.Max(0.95f * burnt, 0.72f * scorch));
            float fire = MadeSurface.Ramp(0.02f, 0.55f, into) * (0.4f + 0.18f * own + 0.55f * crack) + 0.11f * Mathf.Exp(-beside / LitBeside) * ends;
            byte light = MadeSurface.Byte(fire);
            return (colour, new Color32(light, light, light, 255), -Deep * MadeSurface.Ramp(0f, 0.5f, into) * (0.8f + 0.2f * Mathf.Clamp01(plate * 3f)));
        }
    }
}
