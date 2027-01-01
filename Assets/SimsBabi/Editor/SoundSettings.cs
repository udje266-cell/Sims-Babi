using System;
using UnityEditor;
using UnityEngine;

namespace SimsBabi.Editor
{
    /// <summary>Réglages d'import des sons : la musique se lit au fil de l'eau, l'ambiance reste compressée, les bruits courts sont prêts à partir.</summary>
    public sealed class SoundSettings : AssetPostprocessor
    {
        const string Root = "Assets/SimsBabi/Resources/Sons/";

        // 2 : refait les sons qu'une fabrication sans ffmpeg avait laissés vides.
        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            string name = assetPath.Substring(Root.Length);
            bool isSong = name.StartsWith("Musique/", StringComparison.Ordinal), isAmbience = name.StartsWith("ambiance_", StringComparison.Ordinal);
            if (!isSong && !isAmbience) return;
            var importer = (AudioImporter)assetImporter;
            importer.loadInBackground = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isSong ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = isSong ? 0.4f : 0.3f;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
        }
    }
}
