using DungeonCrawlers.Game;
using UnityEditor;
using UnityEngine;

namespace DungeonCrawlers.Editor
{
    /// <summary>Imports sounds so that they start at once. All of them together take about 6 MB of memory.</summary>
    public sealed class SoundImport : AssetPostprocessor
    {
        private const string Folder = "Assets/DungeonCrawlers/Resources/" + SoundPlayer.Folder + "/";
        private const float Quality = 0.5f;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = false;
            importer.ambisonic = false;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            // Unpacking a song this way would take too much memory, but these last a second.
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = Quality;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
        }
    }
}
