using System;
using System.IO;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using SimsBabi.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.EditorTools
{
    /// <summary>
    /// Photographie chaque maison de luxe depuis la rue, pour UrImmobilier : menu BabiSims > Photographier les maisons de luxe, ou, sans ouvrir l'éditeur,
    /// Unity -batchmode -projectPath . -executeMethod SimsBabi.EditorTools.MansionPhotos.RunAndQuit [-photos dossier -largeur 1600]
    /// À refaire après un changement de façade.
    /// </summary>
    public static class MansionPhotos
    {
        const string Folder = "Assets/SimsBabi/Resources/Objets";
        const float Ratio = 0.625f;

        public static void RunAndQuit()
        {
            // Le moteur de rendu n'est prêt qu'après quelques tours de l'éditeur.
            int turns = 0;
            void Wait()
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if (++turns < 12) return;
                EditorApplication.update -= Wait;
                int code = 0;
                try
                {
                    Run();
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    code = 1;
                }
                EditorApplication.Exit(code);
            }
            EditorApplication.update += Wait;
        }

        [MenuItem("BabiSims/Photographier les maisons de luxe")]
        public static void Run()
        {
            string folder = Argument("-photos") ?? Folder;
            int width = int.Parse(Argument("-largeur") ?? "512");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var shapes = new Shapes(AssetDatabase.LoadAssetAtPath<Material>("Assets/SimsBabi/Materials/Base.mat"));
            AddLight();
            Camera camera = AddCamera();
            string only = Argument("-seulement");
            foreach (Mansion mansion in Mansions.All)
            {
                if (only == "plans" && Mansions.Describe(mansion.Type) == null) continue;
                GameObject place = AddPlace(shapes, mansion);
                Aim(camera, mansion);
                File.WriteAllBytes(Path.Combine(folder, Mansions.PhotoOf(mansion) + ".png"), Shoot(camera, width, Mathf.RoundToInt(width * Ratio)));
                UnityEngine.Object.DestroyImmediate(place);
            }
            AssetDatabase.Refresh();
        }

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        static GameObject AddPlace(Shapes shapes, Mansion mansion)
        {
            var place = new GameObject("Lieu");
            World plan = World.Plan(mansion.Type, Fitting.Empty, Abidjan.City.Find(mansion.CommuneId));
            var facade = new Facade
            {
                Id = "photo", Name = "", House = Facade.Of(plan.Grid), Stage = BuildStage.Finished,
                Look = Mansions.LookOf(plan), Pool = plan.Parts & (HomeParts.Pool | HomeParts.SmallPool)
            };
            StreetHouses.Draw(place.transform, shapes, facade, Plots.SampleEstate(), HouseShell.OriginalPaint(mansion.CommuneId));

            // Le trottoir et la rue devant, de la verdure derrière.
            var ground = new MeshBuilder();
            const float front = -Plots.EstateDepth / 2f;
            ground.Floor(shapes.GetMaterial(Color.white, "herbe"), -80f, front - 1.4f, 80f, 90f, 0f, 0.25f);
            ground.Floor(shapes.GetMaterial(Color.white, "trottoir"), -80f, front - 3.6f, 80f, front - 0.2f, 0.02f, 0.5f);
            ground.Floor(shapes.GetMaterial(Color.white, "bitume"), -80f, front - 40f, 80f, front - 3.6f, 0.01f, 0.25f);
            ground.Build(place.transform);
            for (int i = 0; i < 9; i++) shapes.AddModel(place.transform, i % 3 == 0 ? "palmier_b" : "arbre_" + i % 2, new Vector3(-24f + i * 6f, 0f, Plots.EstateDepth / 2f + 5f + i * 7 % 4), i * 53f);
            return place;
        }

        static void AddLight()
        {
            var sun = new GameObject("Soleil").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.35f;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, 35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.78f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.6f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.36f, 0.3f);
            RenderSettings.fog = false;
        }

        static Camera AddCamera()
        {
            var camera = new GameObject("Appareil").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.8f, 0.94f);
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 200f;
            return camera;
        }

        /// <summary>De trois quarts, un peu au-dessus du mur, pour voir la maison, le portail et la piscine. D'un côté ou de l'autre selon la commune.</summary>
        static void Aim(Camera camera, Mansion mansion)
        {
            bool isHigh = Mansions.Has(mansion.Parts, HomeParts.SecondStorey), isFromLeft = mansion.CommuneId == "marcory" || mansion.CommuneId == "bingerville";
            var target = new Vector3(0f, isHigh ? 2.7f : 1.6f, -1f);
            var from = new Vector3(isFromLeft ? -11f : 13f, isHigh ? 11f : 10.5f, isHigh ? -33f : -31f);
            camera.transform.position = from;
            camera.transform.rotation = Quaternion.LookRotation(target - from);
        }

        static byte[] Shoot(Camera camera, int width, int height)
        {
            var target = new RenderTexture(width, height, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            byte[] png = picture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(picture);
            UnityEngine.Object.DestroyImmediate(target);
            return png;
        }
    }
}
