using UnityEditor;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Imports the "Flare windows" pack (Resources/UI/Flare) so <see cref="Gravelight.UI.FlareArt"/> can read
    /// its pixels at runtime: readable, uncompressed, no mipmaps, kept at its own size.
    /// </summary>
    public sealed class FlareImport : AssetPostprocessor
    {
        /// <summary>The folder the pack lives in.</summary>
        public const string Folder = "Assets/Gravelight/Resources/UI/Flare/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
        }
    }
}
