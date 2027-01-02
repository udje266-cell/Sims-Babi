using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SimsBabi.EditorTools
{
    /// <summary>
    /// Fabrique l'APK : menu BabiSims > Fabriquer l'APK, ou, sans ouvrir l'éditeur,
    /// Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod SimsBabi.EditorTools.AndroidBuild.Run -apk fichier.apk -serveur wss://adresse/jeu
    /// Sans signature choisie, Unity signe avec sa clé d'essai : bon pour tester, pas pour une boutique.
    /// </summary>
    public static class AndroidBuild
    {
        const string AddressFile = "Assets/SimsBabi/Resources/serveur.txt";

        [MenuItem("BabiSims/Fabriquer l'APK")]
        public static void Run()
        {
            string path = Argument("-apk") ?? "Builds/BabiSims.apk", address = Argument("-serveur");
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSpeed);
            // Le jeu ne vit qu'en ligne.
            PlayerSettings.Android.forceInternetPermission = true;
            EditorUserBuildSettings.buildAppBundle = false;
            // Sans cela, l'outil d'Android crée sa propre clé d'essai à chaque machine neuve : c'est ce qui avait changé la signature à chaque version.
            string key = Environment.GetEnvironmentVariable("CLE_FICHIER");
            if (!string.IsNullOrEmpty(key))
            {
                if (!File.Exists(key)) throw new BuildFailedException("La clé de signature manque : " + key);
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = key;
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "android";
                PlayerSettings.Android.keyaliasName = "androiddebugkey";
            }
            Dress(android);

            string before = File.ReadAllText(AddressFile);
            try
            {
                if (address != null)
                {
                    File.WriteAllText(AddressFile, address + "\n");
                    AssetDatabase.ImportAsset(AddressFile);
                }
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                    locationPathName = path, target = BuildTarget.Android, options = BuildOptions.CompressWithLz4HC
                });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"{report.summary.totalErrors} erreur(s)");
            }
            finally
            {
                File.WriteAllText(AddressFile, before);
                AssetDatabase.ImportAsset(AddressFile);
            }
        }

        /// <summary>Le logo du créateur : icône de l'application, ronde ou carrée selon le téléphone, et écran d'ouverture.</summary>
        static void Dress(NamedBuildTarget android)
        {
            const string folder = "Assets/SimsBabi/Icone/";
            Texture2D whole = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "icone.png"), back = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "icone_fond.png"), front = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "icone_dessin.png");
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (PlatformIcon icon in icons)
                    if (icon.maxLayerCount > 1) icon.SetTextures(back, front);
                    else icon.SetTexture(whole);
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.07f, 0.42f, 0.86f);
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.show = false;
        }

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }
    }
}
