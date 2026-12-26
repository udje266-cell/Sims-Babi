using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace SimsBabi.EditorTools
{
    /// <summary>
    /// Fabrique le jeu web : menu BabiSims > Fabriquer le jeu web, ou, sans ouvrir l'éditeur,
    /// Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod SimsBabi.EditorTools.WebBuild.Run -page dossier
    /// </summary>
    public static class WebBuild
    {
        [MenuItem("BabiSims/Fabriquer le jeu web")]
        public static void Run()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-page");
            NamedBuildTarget web = NamedBuildTarget.WebGL;
            PlayerSettings.WebGL.template = "PROJECT:BabiSims";
            // Le serveur du jeu annonce la compression : la page n'a pas à la défaire elle-même.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);
            // Les textures des téléphones ; un ordinateur les décompresse.
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;

            // Ce réglage vit dans le module web : l'éditeur qui ne l'a pas doit quand même compiler ce fichier.
            PropertyInfo speed = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions")?.GetProperty("codeOptimization");
            if (speed == null) throw new BuildFailedException("Il manque le module Web Build Support.");
            speed.SetValue(null, Enum.Parse(speed.PropertyType, "RuntimeSpeed"));

            BuildReport report;
            using (new WebModels()) report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = at >= 0 ? args[at + 1] : "Builds/Web", target = BuildTarget.WebGL
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"{report.summary.totalErrors} erreur(s)");
        }
    }
}
