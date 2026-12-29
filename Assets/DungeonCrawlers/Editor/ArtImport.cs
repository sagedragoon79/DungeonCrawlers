using UnityEditor;
using UnityEngine;

namespace DungeonCrawlers.Editor
{
    /// <summary>Imports the sprite sheets without the blur and compression that would spoil pixel art.</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        private const string Folder = "Assets/DungeonCrawlers/Resources/Art/";

        /// <summary>Raise this after a change below, so that Unity imports the pictures again.</summary>
        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            // A .meta file with only a GUID is read as one from an old Unity version, which makes the sheet a cubemap.
            importer.textureShape = TextureImporterShape.Texture2D;
            // The main menu is a painting and has to look smooth at every size. All else is pixel art.
            bool isPainted = assetPath.Substring(Folder.Length).StartsWith("mainmenu");
            importer.filterMode = isPainted ? FilterMode.Bilinear : FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            // With mipmaps, Unity leaves pictures uncompressed whose sides are no powers of two. The painting is less than
            // twice as high as a screen of 720 pixels, so it looks smooth without them.
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = isPainted ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = isPainted ? 4096 : 2048;
            if (!isPainted) return;
            // ASTC takes pictures of any size, and phones since about 2015 can read it.
            foreach (string platform in new[] { "Android", "iPhone" })
            {
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform, overridden = true, maxTextureSize = 4096, format = TextureImporterFormat.ASTC_5x5, compressionQuality = 100
                });
            }
        }
    }
}
