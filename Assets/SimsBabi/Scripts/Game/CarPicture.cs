using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Photo d'une voiture ou d'un immeuble, prise avec son vrai modèle.</summary>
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

        /// <summary>Photo d'un immeuble ou d'un hôtel. Prise une seule fois.</summary>
        public Texture Building(string model)
        {
            if (small.TryGetValue(model, out RenderTexture picture) && picture.IsCreated()) return picture;
            if (picture == null) small[model] = picture = new RenderTexture(480, 300, 16) { name = model, antiAliasing = 4 };
            TakeBuilding(model, picture);
            return picture;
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
            // Une voiture longue doit tenir dans la largeur.
            Shoot(model, 35f, picture, new Vector3(0f, 2.1f, -10f), 0.7f, 26f * picture.height / picture.width, 20f, car => shapes.Paint(car, Fleet.Vehicles[model].Colors[color].Color));
        }

        void TakeBuilding(string model, RenderTexture picture)
        {
            if (!ModelStore.IsReady(model))
            {
                ModelStore.Want(model, () =>
                {
                    if (picture != null) TakeBuilding(model, picture);
                });
                return;
            }
            const float distance = 90f, yaw = 28f, margin = 1.12f;
            PropSize size = StreetHouses.SizeOf(model);
            float wide = (size.X * Mathf.Cos(yaw * Mathf.Deg2Rad) + size.Y * Mathf.Sin(yaw * Mathf.Deg2Rad)) / 2f;
            float half = Mathf.Max(size.Height / 2f + 1.5f, wide * picture.height / picture.width) * margin;
            Shoot(model, yaw, picture, new Vector3(0f, size.Height / 2f + 14f, -distance), size.Height / 2f, 2f * Mathf.Atan(half / distance) * Mathf.Rad2Deg, 2f * distance, null);
        }

        void Shoot(string model, float yaw, RenderTexture picture, Vector3 eye, float aim, float fieldOfView, float reach, System.Action<GameObject> dress)
        {
            var stage = new GameObject("Photo");
            stage.transform.position = Studio;
            GameObject item = shapes.AddModel(stage.transform, model, Vector3.zero, yaw);
            dress?.Invoke(item);
            // Le modèle le plus détaillé, sans attendre le choix de la distance.
            foreach (LODGroup levels in item.GetComponentsInChildren<LODGroup>()) levels.ForceLOD(0);

            var lens = new GameObject("Objectif");
            lens.transform.SetParent(stage.transform, false);
            lens.transform.localPosition = eye;
            lens.transform.LookAt(Studio + Vector3.up * aim);
            var camera = lens.AddComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = reach;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.targetTexture = picture;
            camera.aspect = picture.width / (float)picture.height;
            camera.fieldOfView = fieldOfView;
            StudioLight.Render(camera);
            camera.targetTexture = null;
            stage.SetActive(false);
            Object.Destroy(stage);
        }
    }
}
