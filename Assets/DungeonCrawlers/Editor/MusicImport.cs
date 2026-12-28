using UnityEditor;
using UnityEngine;

namespace DungeonCrawlers.Editor
{
    /// <summary>Imports songs so that they play from storage. Unpacked in memory, one song would take 20 MB of a phone's.</summary>
    public sealed class MusicImport : AssetPostprocessor
    {
        private const string Folder = "Assets/DungeonCrawlers/Resources/Music/";

        /// <summary>From 0 to 1. Two minutes of music take about 1.5 MB in the build.</summary>
        private const float Quality = 0.35f;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = true;
            importer.ambisonic = false;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = Quality;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
        }
    }
}
