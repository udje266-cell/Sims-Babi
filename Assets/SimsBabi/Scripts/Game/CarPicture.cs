using System.Collections.Generic;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Photo d'une voiture, prise avec son vrai modèle et sa vraie couleur.</summary>
    public sealed class CarPicture
    {
        /// <summary>Loin sous la ville, à l'écart des portraits et de l'essayage.</summary>
        static readonly Vector3 Studio = new Vector3(-60f, -500f, 0f);

        readonly Shapes shapes;
        readonly Dictionary<string, RenderTexture> small = new Dictionary<string, RenderTexture>();
        RenderTexture large;
        string shown = "";

        public CarPicture(Shapes shapes) => this.shapes = shapes;

        /// <summary>Petite photo pour la liste, dans la première couleur. Prise une seule fois.</summary>
        public Texture Small(string model)
        {
            if (small.TryGetValue(model, out RenderTexture picture) && picture.IsCreated()) return picture;
            if (picture == null) small[model] = picture = new RenderTexture(300, 190, 16) { name = model, antiAliasing = 4 };
            Take(model, 0, picture);
            return picture;
        }

        /// <summary>Grande photo de la fiche. Une seule est gardée.</summary>
        public Texture Large(string model, int color)
        {
            if (large == null) large = new RenderTexture(840, 420, 16) { name = "Fiche", antiAliasing = 4 };
            if (shown == model + color && large.IsCreated()) return large;
            Take(model, color, large);
            shown = model + color;
            return large;
        }

        public void Release()
        {
            foreach (RenderTexture picture in small.Values) Object.Destroy(picture);
            small.Clear();
            if (large != null) Object.Destroy(large);
            large = null;
        }

        void Take(string model, int color, RenderTexture picture)
        {
            if (!ModelStore.IsReady(model))
            {
                ModelStore.Want(model, () =>
                {
                    // Une autre voiture a pu prendre la grande photo pendant le téléchargement.
                    if (picture != null && (picture != large || shown == model + color)) Take(model, color, picture);
                });
                return;
            }
            var stage = new GameObject("Photo");
            stage.transform.position = Studio;
            GameObject car = shapes.AddModel(stage.transform, model, Vector3.zero, 35f);
            shapes.Paint(car, Fleet.Vehicles[model].Colors[color].Color);
            // Le modèle le plus détaillé, sans attendre le choix de la distance.
            foreach (LODGroup levels in car.GetComponentsInChildren<LODGroup>()) levels.ForceLOD(0);

            var lens = new GameObject("Objectif");
            lens.transform.SetParent(stage.transform, false);
            lens.transform.localPosition = new Vector3(0f, 2.1f, -10f);
            lens.transform.LookAt(Studio + Vector3.up * 0.7f);
            var camera = lens.AddComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 20f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.targetTexture = picture;
            // Une voiture longue doit tenir dans la largeur.
            camera.aspect = picture.width / (float)picture.height;
            camera.fieldOfView = 26f / camera.aspect;
            StudioLight.Render(camera);
            camera.targetTexture = null;
            stage.SetActive(false);
            Object.Destroy(stage);
        }
    }
}
