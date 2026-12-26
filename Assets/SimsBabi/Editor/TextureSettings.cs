using System;
using UnityEditor;
using UnityEngine;

namespace SimsBabi.Editor
{
    /// <summary>
    /// Réglages d'import des images de Resources, selon leur dossier. Sans eux, une fiche .meta réduite à son identifiant
    /// fait importer l'image en cube de ciel, et Resources.Load&lt;Texture2D&gt; ne trouve rien.
    /// </summary>
    public sealed class TextureSettings : AssetPostprocessor
    {
        const string Root = "Assets/SimsBabi/Resources/";

        // À augmenter après un changement de réglage, pour qu'Unity réimporte les images.
        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            string path = assetPath.Substring(Root.Length);
            bool isUi = path.StartsWith("Icones/", StringComparison.Ordinal) || path.StartsWith("Objets/", StringComparison.Ordinal);
            // Des carrés de couleur unie côte à côte : la moindre réduction les ferait baver l'un sur l'autre.
            bool isPalette = path == "Textures/palette.png";
            bool isTiled = !isUi && !isPalette && path.LastIndexOf('/') == "Textures".Length;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.mipmapEnabled = !isPalette;
            importer.wrapMode = isTiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = isPalette ? FilterMode.Point : isTiled ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.anisoLevel = isTiled ? 4 : 1;
            importer.npotScale = isUi ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;
            importer.maxTextureSize = 2048;
            importer.textureCompression = isPalette ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
        }
    }
}
