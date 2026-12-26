using System.IO;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Repairs for materials as the glTF importer hands them over. The model audit of 2026-12-25 found four
    /// kinds of fault: a material told to cut out on a shader that cannot (the importer's specular-glossiness
    /// shader has no cut-out, so hair and beard cards drew as solid plates); a material marked see-through though
    /// nothing it shows is clear (it is drawn with the glass, after everything solid, gets none of the shading
    /// solid things get, and shows its far side through its near one); torn cloth marked see-through for the sake
    /// of its edges, with the same faults; and skin whose eyes are stored as reflective as polished metal, which
    /// drew as blank mirrors, and whose lashes are cards on a material that cuts nothing. Each repair writes a
    /// material of its own and leaves the download untouched. (Glass that drew as something else: see
    /// <see cref="Glassware"/>.)
    /// <example><code>
    /// if (ModelMaterials.CutIsLost(hair)) hair = ModelMaterials.Cutting(hair, "Assets/.../Bandit_Hair.mat", 0.9f);
    /// </code></example>
    /// </summary>
    public static class ModelMaterials
    {
        /// <summary>The importer's shader that does cut out.</summary>
        public const string CuttingShader = "Shader Graphs/glTF-pbrMetallicRoughness";
        /// <summary>
        /// The most reflective skin, nails and eyes may be stored in a specular-glossiness picture, of 255: about a
        /// wet eye (a twentieth of the light that falls on it, where polished silver is stored at 250 and gives
        /// back nearly all of it).
        /// </summary>
        public const byte WetEye = 64;
        private const string CutKeyword = "_ALPHATEST_ON";
        private const string GlossSlot = "specularGlossinessTexture", GlowSlot = "emissiveFactor";
        // The pass that draws a thing's depth ahead of its colours.
        private const string DepthPass = "DepthOnly";

        /// <summary>
        /// Decor catalogue pieces with a material their maker marked see-through though nothing it shows is clear,
        /// by piece and by the material's name in the model file: the catalogue gives each a <see cref="Solid"/>
        /// copy. (A broom's bristles, a candle stand, a globe, scales, a tavern's jug, mug, plate and bottle.)
        /// </summary>
        public static readonly (string id, string material)[] DecorDrawnSolid =
        {
            ("broom", "wooden_broom_bristles"), ("broom_lying", "wooden_broom_bristles"),
            ("candlestand", "Candle_Stand"), ("globe", "standardSurface1"), ("scales", "Old_Scale"),
            ("jug", "Small_Props2"), ("tavern_mug", "Small_Props2"), ("tavern_plate", "Small_Props2"), ("tavern_bottle", "SmallProps"),
        };

        /// <summary>
        /// Decor catalogue pieces with a material their maker marked see-through for the sake of its torn or ragged
        /// edges alone, by piece, by the material's name in the model file and by the cover from which it is drawn:
        /// the catalogue gives each a <see cref="CutOut"/> copy. (The war banner's cloth and the patch of dirt it
        /// stands in, the front and the back of the armour's cape.)
        /// </summary>
        public static readonly (string id, string material, float cut)[] DecorCutOut =
        {
            ("war_banner", "Ghost_of_WAR_Pole_Cloth_MAT", 0.5f), ("war_banner", "Ghost_of_WAR_Base_MAT", 0.5f),
            ("armour", "ArmourCapeBack", 0.5f), ("armour", "ArmourCapeFront", 0.5f),
        };

        /// <summary>
        /// Decor catalogue pieces with a flame painted on black and nothing to say that the black is not there, by piece
        /// and by the material's name in the model file: the catalogue gives each an <see cref="OffBlack"/> copy.
        /// (Candlesticks' flames, each of which stood on a black card.)
        /// </summary>
        public static readonly (string id, string material)[] DecorPaintedOnBlack = { ("candleholders", "brass_candleholders_flame") };

        /// <summary>
        /// Decor catalogue pieces with flames, embers or lit wax, by piece, by the material's name in the model file and
        /// by how bright its glow is where it is brightest, in whites (1 = as bright as a white wall that is fully lit).
        /// A model's own glow is meant for a scene where 1 is white; at night's exposure that is a third of it, and the
        /// flames were as dull as paint. (A chandelier's flames and lit wax, a candle stand's lit wax, candlesticks' flames, a
        /// forge's embers.)
        /// </summary>
        public static readonly (string id, string material, float whites)[] DecorAglow =
        {
            ("chandelier", "fire", 1.6f), ("chandelier", "Chandelier_SHD", 0.5f), ("candlestand", "Candle_Stand", 0.5f),
            ("candleholders", "brass_candleholders_flame", 1.6f), ("forge", "Forge", 1.2f),
        };

        /// <summary>Loose treasures with such a material (see <see cref="DecorDrawnSolid"/>): the jewelled ring's band. Its gem is clear.</summary>
        public static readonly (string id, string material)[] TreasureDrawnSolid = { ("jeweled_ring", "lambert1") };

        /// <summary>
        /// True when <paramref name="material"/> is set to cut out by its picture but its shader has no cut-out
        /// to switch on: every card it draws shows whole.
        /// </summary>
        public static bool CutIsLost(Material material)
        {
            if (material == null || material.shader == null) return false;
            bool asked = System.Array.IndexOf(material.shaderKeywords, CutKeyword) >= 0;
            return asked && !material.shader.keywordSpace.FindKeyword(CutKeyword).isValid;
        }

        /// <summary>True when <paramref name="material"/> is drawn with the see-through things.</summary>
        public static bool IsSeeThrough(Material material) => Gravelight.Game.ModelFit.IsSeeThrough(material);

        /// <summary>
        /// The material called <paramref name="named"/> inside the model file <paramref name="model"/> came from, or
        /// (for a prefab made from a model) on one of its parts. Null when there is none.
        /// </summary>
        public static Material Named(GameObject model, string named)
        {
            string path = model != null ? AssetDatabase.GetAssetPath(model) : null;
            if (string.IsNullOrEmpty(path)) return null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Material m && m.name == named) return m;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.name == named) return m;
            return null;
        }

        /// <summary>
        /// A material at <paramref name="path"/> that shows <paramref name="from"/>'s picture and bumps and does cut
        /// out by the picture: for a material whose shader cannot (<see cref="CutIsLost"/>). It is not metal, so
        /// nothing of it is a mirror. Returns <paramref name="from"/> when the cutting shader is not in the project.
        /// </summary>
        /// <param name="roughness">How rough it is all over, 0..1; with <paramref name="roughnessPicture"/>, how much of the picture's roughness it takes.</param>
        /// <param name="roughnessPicture">How rough each texel is (see <see cref="RoughnessPicture"/>), or null.</param>
        /// <param name="cut">A texel is drawn where its cover is at least this; 0 = <paramref name="from"/>'s own cut, or a half when it has none.</param>
        public static Material Cutting(Material from, string path, float roughness, Texture roughnessPicture = null, float cut = 0f)
        {
            Shader shader = Shader.Find(CuttingShader);
            if (from == null || shader == null) return from;
            Material mat = At(path, shader);
            mat.shader = shader;
            mat.SetTexture("baseColorTexture", Picture(from, "diffuseTexture", "baseColorTexture"));
            mat.SetColor("baseColorFactor", from.HasProperty("diffuseFactor") ? from.GetColor("diffuseFactor")
                : from.HasProperty("baseColorFactor") ? from.GetColor("baseColorFactor") : Color.white);
            mat.SetTexture("normalTexture", Picture(from, "normalTexture"));
            Carry(from, mat, "normalTexture_scale", "_DoubleSidedEnable", "_DoubleSidedNormalMode");
            if (from.HasProperty("_DoubleSidedConstants")) mat.SetVector("_DoubleSidedConstants", from.GetVector("_DoubleSidedConstants"));
            mat.SetFloat("metallicFactor", 0f);
            mat.SetFloat("roughnessFactor", Mathf.Clamp01(roughness));
            mat.SetTexture("metallicRoughnessTexture", roughnessPicture);
            mat.SetFloat("_SurfaceType", 0f);
            mat.SetFloat("_AlphaCutoffEnable", 1f);
            mat.SetFloat("alphaCutoff", cut > 0f ? cut : from.HasProperty("alphaCutoff") && from.GetFloat("alphaCutoff") > 0f ? from.GetFloat("alphaCutoff") : 0.5f);
            Validate(mat);
            if (!mat.IsKeywordEnabled(CutKeyword)) throw new System.InvalidOperationException($"material '{mat.name}' was set to cut out by its picture and does not");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Sets up <paramref name="material"/>'s keywords, passes and place in the queue from its properties, as
        /// HDRP wants after a property is changed. Use this in place of <c>HDMaterial.ValidateMaterial</c> for a
        /// model's material: that one knows a shader graph by a tag of whichever part of the shader is in use, and
        /// in a run from the command line no frame has been drawn when the maps are built, so no render pipeline is
        /// named yet and the part in use is not HDRP's. It then changes nothing and says so only in a result that is
        /// easy to drop, which left "solid" copies see-through on disk until some later run happened to load them.
        /// This asks the editor's reset, which reads what the shader's own file says it is.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">The shader is not one HDRP can set up.</exception>
        public static void Validate(Material material)
        {
            bool done;
            try { done = HDShaderUtils.ResetMaterialKeywords(material); }
            catch (System.ArgumentException) { done = false; }   // "Unknown shader": none of HDRP's
            if (!done) throw new System.InvalidOperationException($"material '{material.name}' has a shader HDRP cannot set up ({material.shader.name})");
        }

        /// <summary>
        /// Makes <paramref name="material"/> be drawn solid: for one marked see-through though nothing it shows is clear.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">It is still see-through afterwards, or HDRP cannot set its shader up.</exception>
        public static void MakeSolid(Material material)
        {
            material.SetFloat("_SurfaceType", 0f);
            material.SetFloat("_BlendMode", 0f);
            material.renderQueue = -1;   // the shader's own place in the queue, not the see-through one it came with
            // The importer switches this off for what is see-through and HDRP's reset does not put it back. A cut-out
            // is cut in this pass alone, so without it nothing of the thing shows.
            material.SetShaderPassEnabled(DepthPass, true);
            Validate(material);
            if (IsSeeThrough(material) || material.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent)
                throw new System.InvalidOperationException($"material '{material.name}' was made solid and is still drawn with the see-through things");
        }

        /// <summary>
        /// Makes <paramref name="material"/> be drawn solid where its picture's cover is at least
        /// <paramref name="cutoff"/> and not at all elsewhere: for cloth with torn edges and the like, marked
        /// see-through by its maker. See-through things are drawn without regard to which part is in front, so a
        /// banner's pole shows through its cloth.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">Its shader has no cut-out, or HDRP cannot set the shader up.</exception>
        public static void MakeCutOut(Material material, float cutoff)
        {
            material.SetFloat("_AlphaCutoffEnable", 1f);
            material.SetFloat("alphaCutoff", cutoff);
            MakeSolid(material);
            if (!material.IsKeywordEnabled(CutKeyword)) throw new System.InvalidOperationException($"material '{material.name}' was set to cut out by its picture and does not");
        }

        /// <summary>
        /// A copy of <paramref name="from"/> at <paramref name="path"/> that is drawn solid: for a material marked
        /// see-through though nothing it shows is clear. Null when <paramref name="from"/> is.
        /// </summary>
        public static Material Solid(Material from, string path)
        {
            Material mat = Copy(from, path);
            if (mat != null) MakeSolid(mat);
            return mat;
        }

        /// <summary>
        /// A copy of <paramref name="from"/> at <paramref name="path"/> that is drawn solid where its picture's cover
        /// is at least <paramref name="cut"/> and not at all elsewhere (see <see cref="MakeCutOut"/>). Null when
        /// <paramref name="from"/> is.
        /// </summary>
        public static Material CutOut(Material from, string path, float cut)
        {
            Material mat = Copy(from, path);
            if (mat != null) MakeCutOut(mat, cut);
            return mat;
        }

        /// <summary>
        /// A copy of <paramref name="from"/> at <paramref name="path"/> whose picture is clear where it was black, for a
        /// flame painted on black (see <see cref="DecorPaintedOnBlack"/>). Its picture is written to
        /// <paramref name="picturePath"/>. Null when <paramref name="from"/> is, or has no picture.
        /// </summary>
        public static Material OffBlack(Material from, string path, string picturePath)
        {
            const string stamp = "off-black-v1", slot = "baseColorTexture", glow = "emissiveTexture";
            var picture = from != null && from.HasProperty(slot) ? from.GetTexture(slot) as Texture2D : null;
            if (picture == null) return null;
            Texture2D clear = IsMade(picturePath, stamp) ? AssetDatabase.LoadAssetAtPath<Texture2D>(picturePath)
                : SavePicture(picturePath, OffBlack(Texels(picture)), picture.width, picture.height, true, true, TextureWrapMode.Clamp, stamp);
            Material mat = Copy(from, path);
            mat.SetTexture(slot, clear);
            if (mat.HasProperty(glow) && mat.GetTexture(glow) != null) mat.SetTexture(glow, clear);
            mat.SetShaderPassEnabled("ShadowCaster", false);   // the shadow would be the whole card's
            return mat;
        }

        /// <summary>
        /// Texels of a colour picture painted on black, as they are stored, with how much each hides taken from how bright
        /// it is: over black they look as they did, and over anything else the black is gone. What is all but black, the
        /// specks a squeezed picture has there, is cleared.
        /// </summary>
        public static Color32[] OffBlack(Color32[] painted)
        {
            const float speck = 0.1f;
            var texels = new Color32[painted.Length];
            for (int i = 0; i < painted.Length; i++)
            {
                Color c = painted[i];
                float cover = c.maxColorComponent;
                if (cover < speck) continue;   // clear
                cover = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(speck, 2f * speck, cover)) * cover;
                Color light = c.linear / cover;   // brighter by as much as the cover will dim it
                light.a = 1f;
                Color stored = light.gamma;
                stored.a = cover;
                texels[i] = stored;
            }
            return texels;
        }

        /// <summary>A copy of <paramref name="from"/> at <paramref name="path"/> that glows <paramref name="times"/> as bright (see <see cref="DecorAglow"/>). Null when <paramref name="from"/> is.</summary>
        public static Material Aglow(Material from, string path, float times)
        {
            Material mat = Copy(from, path);
            if (mat != null) Kindle(mat, times);
            return mat;
        }

        /// <summary>Makes <paramref name="material"/> glow <paramref name="times"/> as bright. A material that has no glow stays as it is.</summary>
        public static void Kindle(Material material, float times)
        {
            if (!material.HasProperty(GlowSlot)) return;
            Color glow = material.GetColor(GlowSlot) * times;
            glow.a = 1f;
            material.SetColor(GlowSlot, glow);
            EditorUtility.SetDirty(material);
        }

        /// <summary>A copy of <paramref name="from"/>, all its settings and pictures, at <paramref name="path"/>. Null when <paramref name="from"/> is.</summary>
        internal static Material Copy(Material from, string path)
        {
            if (from == null) return null;
            Material mat = At(path, from.shader);
            mat.shader = from.shader;
            mat.CopyPropertiesFromMaterial(from);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// The roughness picture the cutting shader reads (roughness in green, metal in blue, of which there is
        /// none) for texels of a specular-glossiness picture, which holds how glossy each is in its alpha: rough is
        /// what glossy is not. How reflective the texels were (their colour) is dropped: that is what made mirrors.
        /// </summary>
        public static Color32[] RoughnessOf(Color32[] specularGloss)
        {
            var texels = new Color32[specularGloss.Length];
            for (int i = 0; i < texels.Length; i++) texels[i] = new Color32(255, (byte)(255 - specularGloss[i].a), 0, 255);
            return texels;
        }

        /// <summary>
        /// <see cref="RoughnessOf"/> of <paramref name="from"/>'s specular-glossiness picture, written to
        /// <paramref name="picturePath"/>. Null when <paramref name="from"/> has no such picture.
        /// </summary>
        public static Texture2D RoughnessPicture(Material from, string picturePath)
        {
            var picture = from != null && from.HasProperty(GlossSlot) ? from.GetTexture(GlossSlot) as Texture2D : null;
            if (picture == null) return null;
            var made = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false, true);
            made.SetPixels32(RoughnessOf(Stored(picture, out bool _)));
            byte[] png = made.EncodeToPNG();
            Object.DestroyImmediate(made);
            Folder(Path.GetDirectoryName(picturePath).Replace('\\', '/'));
            File.WriteAllBytes(picturePath, png);
            AssetDatabase.ImportAsset(picturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(picturePath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;   // numbers, not colours
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.wrapMode = picture.wrapMode;
            importer.filterMode = FilterMode.Trilinear;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(picturePath);
        }

        /// <summary>
        /// The most reflective texel of <paramref name="material"/>'s specular-glossiness picture, of 255 as
        /// stored; 0 when it has no such picture. Read through the graphics card.
        /// </summary>
        public static byte MostReflective(Material material)
        {
            var picture = material != null && material.HasProperty(GlossSlot) ? material.GetTexture(GlossSlot) as Texture2D : null;
            if (picture == null) return 0;
            byte most = 0;
            foreach (Color32 t in Stored(picture, out bool _))
            {
                if (t.r > most) most = t.r;
                if (t.g > most) most = t.g;
                if (t.b > most) most = t.b;
            }
            return most;
        }

        /// <summary>
        /// The texels of <paramref name="picture"/> as they are stored (a colour picture's in its stored, not its
        /// linear, values), from its bottom left. Read through the graphics card: a picture inside a model file is
        /// often not kept where a script can read it.
        /// </summary>
        public static Color32[] Texels(Texture2D picture) => Stored(picture, out bool _);

        private static Color32[] Stored(Texture2D picture, out bool colour)
        {
            colour = GraphicsFormatUtility.IsSRGBFormat(picture.graphicsFormat);
            RenderTexture target = RenderTexture.GetTemporary(picture.width, picture.height, 0, RenderTextureFormat.ARGB32,
                colour ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            Graphics.Blit(picture, target);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false, !colour);
            read.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
            read.Apply();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            Color32[] texels = read.GetPixels32();
            Object.DestroyImmediate(read);
            return texels;
        }

        private static Texture Picture(Material from, params string[] slots)
        {
            foreach (string slot in slots)
                if (from.HasProperty(slot) && from.GetTexture(slot) != null) return from.GetTexture(slot);
            return null;
        }

        private static void Carry(Material from, Material to, params string[] numbers)
        {
            foreach (string n in numbers)
                if (from.HasProperty(n) && to.HasProperty(n)) to.SetFloat(n, from.GetFloat(n));
        }

        // The material asset at "path", made on "shader" when there is none yet.
        private static Material At(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Folder(Path.GetDirectoryName(path).Replace('\\', '/'));
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// Writes <paramref name="texels"/> (from the bottom left) as the picture at <paramref name="path"/>, a .png or a
        /// .jpg, and imports it.
        /// </summary>
        /// <param name="colour">True for colours, false for numbers (roughness and the like).</param>
        /// <param name="cover">True when alpha says how much each texel hides.</param>
        /// <param name="stamp">Names the recipe it was made by: <see cref="IsMade"/> asks for it.</param>
        /// <param name="fine">Keep it closer to what was painted, in twice the memory: fine cloth comes out speckled otherwise.</param>
        internal static Texture2D SavePicture(string path, Color32[] texels, int width, int height, bool colour, bool cover, TextureWrapMode wrap, string stamp, bool fine = false)
        {
            var made = new Texture2D(width, height, TextureFormat.RGBA32, false, !colour);
            made.SetPixels32(texels);
            byte[] file = path.EndsWith(".jpg") ? made.EncodeToJPG(93) : made.EncodeToPNG();
            Object.DestroyImmediate(made);
            Folder(Path.GetDirectoryName(path).Replace('\\', '/'));
            File.WriteAllBytes(path, file);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = colour;
            importer.alphaSource = cover ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = cover;
            importer.mipmapEnabled = true;
            importer.wrapMode = wrap;
            importer.textureCompression = fine ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
            importer.userData = stamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>True when there is a picture at <paramref name="path"/> made by the recipe called <paramref name="stamp"/> (see <see cref="SavePicture"/>).</summary>
        internal static bool IsMade(string path, string stamp) =>
            File.Exists(path) && AssetImporter.GetAtPath(path) is AssetImporter importer && importer.userData == stamp;

        /// <summary>Makes the asset folder <paramref name="path"/>, and those it is in, when they are missing.</summary>
        internal static void Folder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
            int cut = path.LastIndexOf('/');
            if (cut <= 0) return;
            Folder(path.Substring(0, cut));
            AssetDatabase.CreateFolder(path.Substring(0, cut), path.Substring(cut + 1));
        }
    }
}
