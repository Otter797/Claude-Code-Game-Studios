using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Imports each picture a model's material reads for what the material reads it as. A glTF model
    /// that keeps its pictures in files beside it takes them as Unity imported them, and Unity imports
    /// every picture as a colour one. A normal map or a roughness map read as colours is read wrong:
    /// the surface is lit as if it leaned over (every plank of a barrel its own way) and shines like
    /// glass. This finds those pictures by the material slot they sit in and sets them right.
    /// <example><code>
    /// int changed = TextureUse.Fix();   // before a map is built
    /// </code></example>
    /// </summary>
    public static class TextureUse
    {
        /// <summary>What a material reads a picture as.</summary>
        public enum Kind
        {
            /// <summary>Colours: the surface's own, or the light it gives off.</summary>
            Colour,
            /// <summary>Which way each point of the surface faces.</summary>
            Normal,
            /// <summary>Plain numbers: roughness, metal, shading, height.</summary>
            Data,
        }

        private const string Root = "Assets/Gravelight";

        // Files whose materials are looked at: materials of their own, and models that carry theirs inside.
        private static readonly string[] MaterialFiles = { "*.mat", "*.gltf", "*.glb", "*.fbx", "*.obj" };

        // Slot names of the glTF importer's materials and of HDRP's Lit.
        private static readonly string[] NormalSlots =
        {
            "normalTexture", "clearcoatNormalTexture", "_NormalMap", "_NormalMapOS", "_BentNormalMap", "_BumpMap", "_DetailNormalMap", "_CoatNormalMap",
        };
        private static readonly string[] DataSlots =
        {
            "metallicRoughnessTexture", "occlusionTexture", "clearcoatTexture", "clearcoatRoughnessTexture", "transmissionTexture",
            "_MaskMap", "_DetailMap", "_HeightMap", "_ThicknessMap", "_CoatMaskMap",
        };
        private static readonly string[] ColourSlots =
        {
            "baseColorTexture", "emissiveTexture", "diffuseTexture", "specularGlossinessTexture",
            "_BaseColorMap", "_EmissiveColorMap", "_UnlitColorMap", "_SpecularColorMap", "_MainTex",
        };

        /// <summary>What a material slot reads its picture as; null for a slot this does not know.</summary>
        public static Kind? KindOf(string slot)
        {
            if (System.Array.IndexOf(NormalSlots, slot) >= 0) return Kind.Normal;
            if (System.Array.IndexOf(DataSlots, slot) >= 0) return Kind.Data;
            if (System.Array.IndexOf(ColourSlots, slot) >= 0) return Kind.Colour;
            return null;
        }

        /// <summary>Whether a picture imported as <paramref name="type"/>, as colours or not, is right for a slot of <paramref name="kind"/>.</summary>
        public static bool Right(Kind kind, TextureImporterType type, bool asColours)
        {
            switch (kind)
            {
                case Kind.Normal: return type == TextureImporterType.NormalMap;
                case Kind.Data: return type != TextureImporterType.NormalMap && !asColours;
                default: return type != TextureImporterType.NormalMap;
            }
        }

        /// <summary>
        /// Every picture file under the game's folder that a material there reads, with what it is read as.
        /// A picture read two ways (colours in one material, numbers in another) is left out and named in
        /// <paramref name="twoWays"/>. Pictures kept inside a model file are not listed: the model's
        /// importer makes those itself, and makes them right.
        /// </summary>
        public static Dictionary<string, Kind> Uses(List<string> twoWays = null)
        {
            var uses = new Dictionary<string, Kind>();
            var clash = new HashSet<string>();
            foreach (string pattern in MaterialFiles)
                foreach (string found in Directory.GetFiles(Root, pattern, SearchOption.AllDirectories))
                {
                    string file = found.Replace('\\', '/');
                    foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(file))
                    {
                        if (!(o is Material m) || m.shader == null) continue;
                        foreach (string slot in m.GetTexturePropertyNames())
                        {
                            Kind? kind = KindOf(slot);
                            if (kind == null) continue;
                            Texture picture = m.GetTexture(slot);
                            if (picture == null) continue;
                            string path = AssetDatabase.GetAssetPath(picture);
                            if (!(AssetImporter.GetAtPath(path) is TextureImporter)) continue;
                            if (uses.TryGetValue(path, out Kind had) && had != kind.Value) clash.Add(path);
                            else uses[path] = kind.Value;
                        }
                    }
                }
            foreach (string path in clash)
            {
                uses.Remove(path);
                twoWays?.Add(path);
            }
            twoWays?.Sort();
            return uses;
        }

        /// <summary>The pictures imported as something other than what their material reads them as, each as "path: read as ..., imported as ...".</summary>
        public static List<string> Wrong()
        {
            var wrong = new List<string>();
            foreach (KeyValuePair<string, Kind> use in Uses())
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(use.Key);
                if (Right(use.Value, importer.textureType, importer.sRGBTexture)) continue;
                string imported = importer.textureType == TextureImporterType.NormalMap ? "a normal map" : importer.sRGBTexture ? "colours" : "plain numbers";
                string read = use.Value == Kind.Normal ? "a normal map" : use.Value == Kind.Data ? "plain numbers" : "colours";
                wrong.Add($"{use.Key}: read as {read}, imported as {imported}");
            }
            wrong.Sort();
            return wrong;
        }

        /// <summary>Re-imports every wrong normal map and map of numbers as what it is read as. Returns how many it changed.</summary>
        public static int Fix()
        {
            var changed = new List<string>();
            foreach (KeyValuePair<string, Kind> use in Uses())
            {
                if (use.Value == Kind.Colour) continue;   // a colour picture imported another way was set so by hand
                var importer = (TextureImporter)AssetImporter.GetAtPath(use.Key);
                if (Right(use.Value, importer.textureType, importer.sRGBTexture)) continue;
                if (use.Value == Kind.Normal) importer.textureType = TextureImporterType.NormalMap;
                else
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = false;
                }
                EditorUtility.SetDirty(importer);
                AssetDatabase.WriteImportSettingsIfDirty(use.Key);
                changed.Add(use.Key);
            }
            if (changed.Count > 0)
            {
                AssetDatabase.Refresh();   // imports them all in one go
                Debug.Log($"[Gravelight] {changed.Count} picture(s) re-imported as the normal maps and maps of numbers their materials read them as.");
            }
            return changed.Count;
        }

        /// <summary>For -executeMethod: lists the wrong pictures and those read two ways in the log, changes nothing.</summary>
        public static void ReportFromCommandLine()
        {
            var twoWays = new List<string>();
            Dictionary<string, Kind> uses = Uses(twoWays);
            List<string> wrong = Wrong();
            Debug.Log($"[Gravelight] Texture use: {uses.Count} picture file(s) read by materials, {wrong.Count} imported wrong, {twoWays.Count} read two ways.\n"
                + string.Join("\n", wrong) + (twoWays.Count > 0 ? "\nread two ways:\n" + string.Join("\n", twoWays) : ""));
            EditorApplication.Exit(0);
        }
    }
}
