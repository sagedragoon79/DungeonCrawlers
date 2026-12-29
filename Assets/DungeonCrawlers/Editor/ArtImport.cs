using UnityEditor;
using UnityEngine;

namespace DungeonCrawlers.Editor
{
    /// <summary>Imports the sprite sheets without the blur and compression that would spoil pixel art.</summary>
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
            // The main menu is a painting and has to look smooth at every size. All else is pixel art.
            bool isPainted = assetPath.Substring(Folder.Length).StartsWith("mainmenu");
            importer.filterMode = isPainted ? FilterMode.Trilinear : FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = isPainted;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = isPainted ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = isPainted ? 4096 : 2048;
        }
    }
}
