using System;
using System.IO;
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
            // C'est service.js qui garde les fichiers : sinon ils seraient deux fois sur le téléphone.
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.initialMemorySize = 256;
            // Le navigateur réserve d'avance la place du maximum : à 2 Go, beaucoup de téléphones refusaient, puis manquaient de mémoire en route.
            PlayerSettings.WebGL.maximumMemorySize = 1024;
            // Les effets d'image existent en milliers de variantes : sans limite, leur texte occupait à lui seul 40 Mo.
            PlayerSettings.SetOverrideShaderChunkSettingsForPlatform(BuildTarget.WebGL, true);
            PlayerSettings.SetShaderChunkSizeInMBForPlatform(BuildTarget.WebGL, 1);
            PlayerSettings.SetShaderChunkCountForPlatform(BuildTarget.WebGL, 1);
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);
            // Les textures des téléphones ; un ordinateur les décompresse.
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;

            // Ce réglage vit dans le module web : l'éditeur qui ne l'a pas doit quand même compiler ce fichier.
            PropertyInfo speed = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions")?.GetProperty("codeOptimization");
            if (speed == null) throw new BuildFailedException("Il manque le module Web Build Support.");
            // Un programme plus petit : le téléphone en garde une copie traduite, plusieurs fois plus grosse que le fichier.
            speed.SetValue(null, Enum.Parse(speed.PropertyType, "DiskSize"));

            BuildReport report;
            using (new WebSongs())
            using (new WebModels()) report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = at >= 0 ? args[at + 1] : "Builds/Web", target = BuildTarget.WebGL
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"{report.summary.totalErrors} erreur(s)");
            CopySongs(Path.Combine(at >= 0 ? args[at + 1] : "Builds/Web", "musique"));
        }

        static void CopySongs(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (string song in Directory.GetFiles(WebSongs.Home, "*.mp3")) File.Copy(song, Path.Combine(folder, Path.GetFileName(song)), true);
        }

        /// <summary>Les musiques quittent Resources le temps de la fabrication : la page les télécharge une par une (voir Sounds).</summary>
        sealed class WebSongs : IDisposable
        {
            public const string Home = "Assets/SimsBabi/Resources/Sons/Musique";
            const string Aside = "Assets/SimsBabi/MusiqueWeb";

            public WebSongs()
            {
                if (AssetDatabase.IsValidFolder(Aside)) Dispose();
                Move(Home, Aside);
            }

            public void Dispose() => Move(Aside, Home);

            static void Move(string from, string to)
            {
                string problem = AssetDatabase.MoveAsset(from, to);
                if (problem.Length > 0) throw new BuildFailedException(problem);
            }
        }
    }
}
