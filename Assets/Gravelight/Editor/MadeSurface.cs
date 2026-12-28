using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// A surface painted in code: its three pictures (colours, mask and bumps), saved side by side, and the lit material that
    /// shows them. They are painted again only when their stamp changes.
    /// </summary>
    internal static class MadeSurface
    {
        /// <summary>What is at a point of a picture, 0..1 across and up: its colour, its mask (metal, how much light reaches it, nothing, smoothness) and how high it stands, metres.</summary>
        internal delegate (Color32 colour, Color32 mask, float height) Painter(float u, float v);

        /// <summary>Which pictures there are beside the colours.</summary>
        [System.Flags]
        internal enum Maps { None = 0, Mask = 1, Bumps = 2, Both = 3 }

        /// <summary>
        /// The lit material at <paramref name="materialPath"/>, showing pictures at <paramref name="pictures"/> plus
        /// "_colour.png", "_mask.png" and "_normal.png". Null outside HDRP.
        /// </summary>
        /// <param name="metres">How much a picture covers, across and up.</param>
        /// <param name="cover">True when the colours' alpha says what is there at all.</param>
        /// <param name="twoSided">True for cloth and the like, seen from behind too.</param>
        /// <param name="maps">A surface that is as smooth all over, or flat, can do without the picture that says so.</param>
        /// <param name="squeezed">True for large pictures: the colours and the bumps are saved as ".jpg", a fifth the size. Not with <paramref name="cover"/>, which needs its alpha; so does the mask, which stays a ".png".</param>
        internal static Material Build(string materialPath, string pictures, string stamp, Painter paint, int width, int height, Vector2 metres,
            TextureWrapMode wrap, bool cover = false, bool twoSided = false, Maps maps = Maps.Both, bool squeezed = false)
        {
            string Colour = MadeSurface.Colour, Bumps = MadeSurface.Bumps;
            if (squeezed) (Colour, Bumps) = (Colour.Replace(".png", ".jpg"), Bumps.Replace(".png", ".jpg"));
            if (!Pictured(pictures, stamp, maps, Colour, Bumps))
            {
                var colour = new Color32[width * height];
                var mask = new Color32[colour.Length];
                var high = new float[colour.Length];
                for (int i = 0; i < colour.Length; i++) (colour[i], mask[i], high[i]) = paint((i % width + 0.5f) / width, (i / width + 0.5f) / height);
                ModelMaterials.SavePicture(pictures + Colour, colour, width, height, true, cover, wrap, stamp);
                if ((maps & Maps.Mask) != 0) SavePlain(pictures + Mask, stamp, mask, width, height, wrap, i => i.alphaSource = TextureImporterAlphaSource.FromInput);   // it keeps its smoothness there
                if ((maps & Maps.Bumps) != 0) SavePlain(pictures + Bumps, stamp, Tilt(high, width, height, metres.x, metres.y), width, height, wrap, i => i.textureType = TextureImporterType.NormalMap);
            }
            return Lit(materialPath, pictures, twoSided, maps, Colour, Bumps);
        }

        private const string Colour = "_colour.png", Mask = "_mask.png", Bumps = "_normal.png";

        /// <summary>The texels of a scan's picture, <paramref name="size"/> wide and high, from its foot up. Null when it is missing or not that large.</summary>
        internal static Color32[] Scan(string path, int size)
        {
            if (!File.Exists(path)) return null;
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                return picture.LoadImage(File.ReadAllBytes(path)) && picture.width == size && picture.height == size ? picture.GetPixels32() : null;
            }
            finally
            {
                Object.DestroyImmediate(picture);
            }
        }

        internal static float Ramp(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
        internal static byte Byte(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp01(x) * 255f);
        internal static Color32 Stored(Vector3 c) => new Color32(Byte(c.x), Byte(c.y), Byte(c.z), 255);

        // Which way a surface of these heights faces, texel by texel, as a normal map (red to the right, green up).
        internal static Color32[] Tilt(float[] high, int width, int height, float metresWide, float metresHigh)
        {
            var normals = new Color32[high.Length];
            float dx = 2f * metresWide / width, dy = 2f * metresHigh / height;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float left = high[y * width + (x + width - 1) % width], right = high[y * width + (x + 1) % width];
                    float down = high[(y + height - 1) % height * width + x], above = high[(y + 1) % height * width + x];
                    Vector3 n = new Vector3(-(right - left) / dx, -(above - down) / dy, 1f).normalized;
                    normals[y * width + x] = new Color32(Byte(n.x * 0.5f + 0.5f), Byte(n.y * 0.5f + 0.5f), Byte(n.z * 0.5f + 0.5f), 255);
                }
            return normals;
        }

        private static bool Pictured(string pictures, string stamp, Maps maps, string Colour, string Bumps) =>
            ModelMaterials.IsMade(pictures + Colour, stamp)
            && ((maps & Maps.Mask) == 0 || ModelMaterials.IsMade(pictures + Mask, stamp))
            && ((maps & Maps.Bumps) == 0 || ModelMaterials.IsMade(pictures + Bumps, stamp));

        /// <summary>Saves a picture of numbers, imported as <paramref name="import"/> says.</summary>
        internal static void SavePlain(string path, string stamp, Color32[] texels, int width, int height, TextureWrapMode wrap, System.Action<TextureImporter> import)
        {
            ModelMaterials.SavePicture(path, texels, width, height, false, false, wrap, stamp);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            import(importer);
            importer.SaveAndReimport();
        }

        private static Material Lit(string path, string pictures, bool twoSided, Maps maps, string Colour, string Bumps)
        {
            Shader lit = Shader.Find("HDRP/Lit");
            if (lit == null) return null;
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                ModelMaterials.Folder(path.Substring(0, path.LastIndexOf('/')));
                material = new Material(lit);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = lit;
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(pictures + Colour));
            material.SetTexture("_MaskMap", (maps & Maps.Mask) != 0 ? AssetDatabase.LoadAssetAtPath<Texture2D>(pictures + Mask) : null);
            material.SetTexture("_NormalMap", (maps & Maps.Bumps) != 0 ? AssetDatabase.LoadAssetAtPath<Texture2D>(pictures + Bumps) : null);
            material.SetFloat("_NormalScale", 1f);
            foreach (string range in new[] { "_MetallicRemap", "_SmoothnessRemap", "_AORemap" })
            {
                material.SetFloat(range + "Min", 0f);
                material.SetFloat(range + "Max", 1f);
            }
            material.SetFloat("_DoubleSidedEnable", twoSided ? 1f : 0f);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
