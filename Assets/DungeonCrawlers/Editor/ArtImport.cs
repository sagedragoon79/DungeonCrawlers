using UnityEditor;
using UnityEngine;

namespace DungeonCrawlers.Editor
{
    /// <summary>Imports the sprite sheet without the blur and compression that would spoil pixel art.</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        private const string Folder = "Assets/DungeonCrawlers/Resources/Art/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            // A .meta file with only a GUID is read as one from an old Unity version, which makes the sheet a cubemap.
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
        }
    }
}
