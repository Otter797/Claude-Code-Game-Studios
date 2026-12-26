using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// A clean pane for the ornate mirror. The model's maps are 1k JPEGs, and over the glass their
    /// compression leaves faint blocks in the normal and roughness maps; a perfect mirror shows every
    /// one of them as a block in its reflection. This writes a normal map that is flat over the glass
    /// and an HDRP mask map whose glass has one smoothness (an old mirror's, a little hazy), and a
    /// material that uses them. The gilt frame keeps what the model gave it; the downloaded files are
    /// untouched. (Ornate Mirror 01 is Poly Haven CC0: see CREDITS.md.)
    /// </summary>
    public static class MirrorGlass
    {
        private const string Textures = "Assets/Gravelight/Models/DecorPH/ornate_mirror_01/textures/ornate_mirror_01_";
        private const string Folder = "Assets/Gravelight/Models/Decor/Made";
        private const string MaterialFolder = "Assets/Gravelight/Materials/Decor";
        // Raised whenever the recipe below changes, so the maps and the material are made again.
        private const string Stamp = "mirror-glass-v1";

        /// <summary>How smooth the glass is, 0..1: just short of a perfect mirror, as old silvered glass is.</summary>
        public const float Smoothness = 0.9f;

        // In the model's occlusion/roughness/metal map the glass is the only smooth metal: the gilt is
        // rough metal and the mirror's back is not metal at all.
        private const byte SmoothBelow = 48;
        private const byte MetalAbove = 200;

        /// <summary>True for a texel of the glass in the model's map of occlusion (red), roughness (green) and metal (blue).</summary>
        public static bool IsGlass(Color32 arm) => arm.g < SmoothBelow && arm.b > MetalAbove;

        /// <summary>
        /// From the model's occlusion/roughness/metal map and its normal map, makes an HDRP mask map
        /// (metal, occlusion, nothing, smoothness) and a normal map. Both say what the model's maps said,
        /// except over the glass, which gets <paramref name="glassSmoothness"/> everywhere and no tilt.
        /// Returns false, making nothing, when the two maps are not the same size.
        /// </summary>
        public static bool Clean(Color32[] arm, Color32[] normal, float glassSmoothness, out Color32[] mask, out Color32[] flat)
        {
            mask = null;
            flat = null;
            if (arm == null || normal == null || arm.Length == 0 || arm.Length != normal.Length) return false;
            mask = new Color32[arm.Length];
            flat = new Color32[arm.Length];
            byte smooth = (byte)Mathf.RoundToInt(Mathf.Clamp01(glassSmoothness) * 255f);
            for (int i = 0; i < arm.Length; i++)
            {
                Color32 a = arm[i];
                bool glass = IsGlass(a);
                mask[i] = glass ? new Color32(255, 255, 0, smooth) : new Color32(a.b, a.r, 0, (byte)(255 - a.g));
                flat[i] = glass ? new Color32(128, 128, 255, 255) : normal[i];
            }
            return true;
        }

        /// <summary>
        /// The mirror's material with the clean glass. Made from the model's own maps when it is missing
        /// or its recipe has changed (or when <paramref name="force"/> is set); null when the model's maps
        /// are not in the project.
        /// </summary>
        public static Material Build(bool force = false)
        {
            string armPath = Textures + "arm_1k.jpg", normalPath = Textures + "nor_gl_1k.jpg";
            var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "diff_1k.jpg");
            Shader lit = Shader.Find("HDRP/Lit");
            if (baseMap == null || lit == null || !File.Exists(armPath) || !File.Exists(normalPath)) return null;

            string maskPath = Folder + "/ornate_mirror_mask.png", flatPath = Folder + "/ornate_mirror_normal.png";
            string materialPath = MaterialFolder + "/Mirror_Old.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            bool made = material != null && File.Exists(maskPath) && File.Exists(flatPath);
            if (made && !force && AssetImporter.GetAtPath(materialPath) is AssetImporter stamped && stamped.userData == Stamp) return material;

            Texture2D arm = Read(armPath), normal = Read(normalPath);
            try
            {
                if (arm == null || normal == null || arm.width != normal.width || arm.height != normal.height
                    || !Clean(arm.GetPixels32(), normal.GetPixels32(), Smoothness, out Color32[] mask, out Color32[] flat))
                {
                    Debug.LogError("[Gravelight] The mirror's maps could not be read or are not the same size; its glass is left as it was.");
                    return null;
                }
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Gravelight/Models/Decor", "Made");
                Write(maskPath, arm.width, arm.height, mask);
                Write(flatPath, arm.width, arm.height, flat);
            }
            finally
            {
                if (arm != null) Object.DestroyImmediate(arm);
                if (normal != null) Object.DestroyImmediate(normal);
            }
            Import(maskPath, TextureImporterType.Default);
            Import(flatPath, TextureImporterType.NormalMap);

            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Gravelight/Materials", "Decor");
            if (material == null)
            {
                material = new Material(lit);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.shader = lit;
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseColorMap", baseMap);
            material.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
            material.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(flatPath));
            material.SetFloat("_NormalScale", 1f);
            // With a mask map the whole of each range is used: the map itself says how metal and how smooth.
            material.SetFloat("_MetallicRemapMin", 0f);
            material.SetFloat("_MetallicRemapMax", 1f);
            material.SetFloat("_SmoothnessRemapMin", 0f);
            material.SetFloat("_SmoothnessRemapMax", 1f);
            material.SetFloat("_AORemapMin", 0f);
            material.SetFloat("_AORemapMax", 1f);
            material.SetFloat("_DoubleSidedEnable", 1f);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            AssetImporter importer = AssetImporter.GetAtPath(materialPath);
            if (importer != null)
            {
                importer.userData = Stamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        }

        /// <summary>Batch entry: <c>-executeMethod Gravelight.EditorTools.MirrorGlass.RebuildFromCommandLine</c>.</summary>
        public static void RebuildFromCommandLine()
        {
            Material made = Build(true);
            Debug.Log(made != null ? "[Gravelight] Mirror glass made: " + AssetDatabase.GetAssetPath(made) : "[Gravelight] Mirror glass not made.");
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(made != null ? 0 : 1);
        }

        // The picture itself, whatever its import settings say (they may squash it or make it unreadable).
        private static Texture2D Read(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (texture.LoadImage(File.ReadAllBytes(path))) return texture;
            Object.DestroyImmediate(texture);
            return null;
        }

        private static void Write(string path, int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply(false);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        // Both maps hold numbers, not colours: neither is read as sRGB.
        private static void Import(string path, TextureImporterType type)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            importer.textureType = type;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }
    }
}
