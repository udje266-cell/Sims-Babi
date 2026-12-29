using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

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

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }
    }
}
