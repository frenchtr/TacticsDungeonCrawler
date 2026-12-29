using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Audio
{
    /// <summary>
    /// Applies audio direction import settings under Runtime/Content/Audio.
    /// Importer normalization stays off because source files are pre-normalized.
    /// </summary>
    public sealed class AudioImportProcessor : AssetPostprocessor
    {
        private const string AudioRoot = "Assets/Runtime/Content/Audio/";

        private void OnPreprocessAudio()
        {
            if (!this.assetPath.StartsWith(AudioRoot))
            {
                return;
            }

            AudioImporter importer = (AudioImporter)this.assetImporter;
            importer.forceToMono = false;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            string fileName = System.IO.Path.GetFileNameWithoutExtension(this.assetPath);
            bool music = fileName.StartsWith("mus_");
            bool ambience = fileName.StartsWith("amb_");
            bool ui = fileName.StartsWith("ui_");

            if (music || ambience)
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                importer.loadInBackground = true;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.preloadAudioData = true;
                importer.loadInBackground = false;
            }

            importer.defaultSampleSettings = settings;
            importer.ambisonic = false;
            SerializedObject serializedImporter = new SerializedObject(importer);
            SerializedProperty normalize = serializedImporter.FindProperty("m_Normalize");
            if (normalize != null)
            {
                normalize.boolValue = false;
                serializedImporter.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private void OnPostprocessAudio(AudioClip clip)
        {
            if (!this.assetPath.StartsWith(AudioRoot) || clip == null)
            {
                return;
            }

            string fileName = System.IO.Path.GetFileNameWithoutExtension(this.assetPath);
            bool music = fileName.StartsWith("mus_");
            bool ambience = fileName.StartsWith("amb_");
            if (music)
            {
                return;
            }

            if ((ambience || fileName.StartsWith("sfx_")) && clip.length > 2f)
            {
                AudioImporter importer = (AudioImporter)this.assetImporter;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = ambience;
            }
        }
    }
}
