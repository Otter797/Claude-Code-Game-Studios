using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Sets up the thief model (an FBX from the designer, with 2K diffuse, normal, roughness and
    /// metallic maps beside it) for <see cref="MonsterModel"/>: legacy rig, readable mesh, and one HDRP
    /// Lit material built from the maps. HDRP wants metallic in red and smoothness in alpha of a mask
    /// map, so <c>Thief_mask.png</c> is packed once from the metallic and roughness maps.
    /// </summary>
    internal static class ThiefImport
    {
        /// <summary>Prepares the FBX at <paramref name="modelPath"/> and the material beside it. Safe to run again.</summary>
        public static void Prepare(string modelPath)
        {
            string dir = Path.GetDirectoryName(modelPath).Replace('\\', '/') + "/";
            Material mat = BuildMaterial(dir);

            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter importer)) return;
            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Legacy) { importer.animationType = ModelImporterAnimationType.Legacy; changed = true; }
            if (importer.importAnimation) { importer.importAnimation = false; changed = true; }
            if (!importer.isReadable) { importer.isReadable = true; changed = true; }   // the body is measured from its skinned vertices
            // Blender saves the armature and mesh with a x100 scale and a -90 degree turn. Left in, every
            // bone carries x100 and Unity reads the body's bounds as 190 m tall: bake them into the bones.
            if (!importer.bakeAxisConversion) { importer.bakeAxisConversion = true; changed = true; }
            if (importer.materialImportMode == ModelImporterMaterialImportMode.None) { importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; changed = true; }
            if (changed) importer.SaveAndReimport();

            if (mat == null) return;
            // Every material the file names becomes the HDRP one.
            bool remapped = false;
            foreach (Material m in AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>())
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name);
                if (importer.GetExternalObjectMap().TryGetValue(id, out Object existing) && existing == mat) continue;
                importer.AddRemap(id, mat);
                remapped = true;
            }
            if (remapped) importer.SaveAndReimport();
        }

        private static Material BuildMaterial(string dir)
        {
            Texture2D albedo = Texture(dir + "Thief_diffuse.png", TextureImporterType.Default, true);
            Texture2D normal = Texture(dir + "Thief_normal.png", TextureImporterType.NormalMap, false);
            Texture2D mask = Texture(PackMask(dir), TextureImporterType.Default, false);
            if (albedo == null) return null;

            string path = dir + "Thief.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("HDRP/Lit")) { name = "Thief" };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseColorMap", albedo);
            if (normal != null) { mat.SetTexture("_NormalMap", normal); mat.SetFloat("_NormalScale", 1f); }
            if (mask != null) mat.SetTexture("_MaskMap", mask);
            HDMaterial.ValidateMaterial(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Metallic in red, full ambient occlusion in green, smoothness (1 - roughness) in alpha.
        private static string PackMask(string dir)
        {
            string path = dir + "Thief_mask.png";
            if (File.Exists(path)) return path;
            Texture2D metal = Readable(dir + "Thief_metallic.png"), rough = Readable(dir + "Thief_roughness.png");
            if (metal == null || rough == null) return path;
            var packed = new Texture2D(rough.width, rough.height, TextureFormat.RGBA32, false, true);
            Color[] m = metal.GetPixels(), r = rough.GetPixels();
            var o = new Color[r.Length];
            for (int i = 0; i < o.Length; i++) o[i] = new Color(m[i % m.Length].r, 1f, 0f, 1f - r[i].r);
            packed.SetPixels(o);
            File.WriteAllBytes(path, packed.EncodeToPNG());
            Object.DestroyImmediate(packed);
            AssetDatabase.ImportAsset(path);
            return path;
        }

        private static Texture2D Readable(string path)
        {
            if (!File.Exists(path)) return null;
            var t = new Texture2D(2, 2);
            return t.LoadImage(File.ReadAllBytes(path)) ? t : null;
        }

        private static Texture2D Texture(string path, TextureImporterType type, bool srgb)
        {
            if (!File.Exists(path)) return null;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) { AssetDatabase.ImportAsset(path); importer = AssetImporter.GetAtPath(path) as TextureImporter; }
            if (importer != null && (importer.textureType != type || importer.sRGBTexture != srgb))
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
