using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps the imported fantasy-pack clips in sensible Unity formats:
/// long ambience loops stream as Vorbis, short gameplay one-shots decompress
/// on load as PCM. The menu command reimports the folder after the clips or
/// these rules change.
/// </summary>
public sealed class SoledarAudioImportSettings : AssetPostprocessor
{
    private const string AudioRoot = "Assets/Resources/Audio/";

    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(AudioRoot, StringComparison.Ordinal))
            return;

        AudioImporter importer = assetImporter as AudioImporter;
        if (importer == null)
            return;

        bool ambience = assetPath.IndexOf("/Ambience/", StringComparison.Ordinal) >= 0;

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = ambience
            ? AudioClipLoadType.Streaming
            : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = ambience
            ? AudioCompressionFormat.Vorbis
            : AudioCompressionFormat.PCM;
        settings.quality = ambience ? 0.7f : 1f;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        settings.preloadAudioData = !ambience;
        importer.defaultSampleSettings = settings;

        importer.forceToMono = false;
        importer.loadInBackground = ambience;
    }

    [MenuItem("Tools/Soledar/Reimport Audio Clips")]
    public static void ReimportAll()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        Debug.Log($"[SoledarAudio] Reimported {guids.Length} clip(s) under {AudioRoot}.");
    }
}
