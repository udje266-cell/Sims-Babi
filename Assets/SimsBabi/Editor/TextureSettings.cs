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
        // Où Editor/WebModels.cs range les textures des modèles le temps de fabriquer le jeu web.
        const string WebSkins = "Assets/SimsBabi/AuDemande/Textures_Modeles/";

        // À augmenter après un changement de réglage, pour qu'Unity réimporte les images.
        public override uint GetVersion() => 7;

        void OnPreprocessTexture()
        {
            bool isAside = assetPath.StartsWith(WebSkins, StringComparison.Ordinal);
            if (!isAside && !assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            string path = isAside ? "Textures/Modeles/" + assetPath.Substring(WebSkins.Length) : assetPath.Substring(Root.Length);
            bool isUi = path.StartsWith("Icones/", StringComparison.Ordinal) || path.StartsWith("Objets/", StringComparison.Ordinal);
            // Des carrés de couleur unie côte à côte : la moindre réduction les ferait baver l'un sur l'autre.
            bool isPalette = path == "Textures/palette.png";
            bool isTiled = !isUi && !isPalette && path.LastIndexOf('/') == "Textures".Length || path.StartsWith("Textures/Sols/", StringComparison.Ordinal);

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            // Verre, métal, éclairé, relief : des quantités, pas des couleurs.
            importer.sRGBTexture = !path.StartsWith("Textures/Matieres/", StringComparison.Ordinal) && !path.EndsWith("_relief.png", StringComparison.Ordinal);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.mipmapEnabled = !isPalette;
            // Des feuilles découpées : de loin, l'arbre ne doit pas se vider.
            importer.mipMapsPreserveCoverage = path.StartsWith("Textures/Vegetation/", StringComparison.Ordinal);
            importer.alphaTestReferenceValue = 0.45f;
            importer.wrapMode = isTiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = isPalette ? FilterMode.Point : isTiled ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.anisoLevel = isTiled ? 4 : 1;
            importer.npotScale = isUi ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;
            importer.maxTextureSize = 2048;
            importer.textureCompression = isPalette ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            if (isPalette) return;
            // Le jeu se télécharge : des images plus légères, à la limite de ce qui se voit sur un téléphone.
            bool isSkin = path.StartsWith("Textures/Modeles/", StringComparison.Ordinal) || path.StartsWith("Textures/Matieres/", StringComparison.Ordinal);
            foreach (string platform in new[] { "Android", "WebGL" }) importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = platform, overridden = true, maxTextureSize = isTiled || isSkin ? 1024 : 2048,
                format = isUi || path.StartsWith("Textures/Personnage/", StringComparison.Ordinal) ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8
            });
        }
    }
}
