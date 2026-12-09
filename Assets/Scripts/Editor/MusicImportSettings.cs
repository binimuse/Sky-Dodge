using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only: any audio file you put in Assets/Resources/Music/ is imported as a
/// streamed, compressed (Vorbis) clip. Long songs then use very little memory on the phone
/// instead of being fully decompressed into RAM.
/// </summary>
class MusicImportSettings : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Resources/Music/")) return;

        var importer = (AudioImporter)assetImporter;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.Streaming;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.6f;
        importer.defaultSampleSettings = settings;
    }
}
