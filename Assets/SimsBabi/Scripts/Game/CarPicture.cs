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
        readonly Dictionary<string, RenderTexture> companies = new Dictionary<string, RenderTexture>();
        const int MostCompanies = 40;
        const float TowerHeight = 40f;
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

        /// <summary>Photo d'une entreprise telle qu'elle sera dans la rue. Les essais de couleurs ne s'entassent pas : au-delà de quelques dizaines, on repart de zéro.</summary>
        public Texture Building(CompanyKind kind, int level, byte paint, byte logo, string companyId, string name = "")
        {
            string key = $"{kind.Id}|{level}|{paint}|{logo}|{companyId}|{name}";
            if (companies.TryGetValue(key, out RenderTexture picture) && picture.IsCreated()) return picture;
            if (companies.Count >= MostCompanies) Empty(companies);
            companies[key] = picture = new RenderTexture(420, 320, 16) { name = key, antiAliasing = 4 };
            const float distance = 90f, yaw = 24f, margin = 1.08f;
            var premises = new Premises(kind, level, paint, logo, companyId);
            CompanyStage stage = kind.At(level);
            float wide = (stage.Width * Mathf.Cos(yaw * Mathf.Deg2Rad) + stage.Depth * Mathf.Sin(yaw * Mathf.Deg2Rad)) / 2f, far = Mathf.Max(distance, premises.Top * 1.6f);
            float half = Mathf.Max(premises.Top / 2f + 0.8f, wide * picture.height / picture.width) * margin;
            bool isTower = premises.Top > TowerHeight;
            // Une tour se photographie du trottoir, en levant la tête : de loin, ce n'est qu'un trait.
            Vector3 eye = isTower ? new Vector3(0f, 4f, -premises.Top * 0.42f - 12f) : new Vector3(0f, premises.Top / 2f + far * 0.14f, -far);
            float aim = isTower ? premises.Top * 0.4f : premises.Top / 2f, view = isTower ? 84f : 2f * Mathf.Atan(half / far) * Mathf.Rad2Deg;
            Shoot(parent =>
            {
                var building = new GameObject("Entreprise");
                building.transform.SetParent(parent, false);
                building.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                PremisesView.Build(shapes, building.transform, premises, true);
                if (name.Length > 0) CompanySign.Build(shapes, building.transform, premises, name, logo);
                return building;
            }, picture, eye, aim, view, 2f * far);
            return picture;
        }

        static void Empty(Dictionary<string, RenderTexture> pictures)
        {
            foreach (RenderTexture picture in pictures.Values) Object.Destroy(picture);
            pictures.Clear();
        }

        public void Release()
        {
            Empty(small);
            Empty(companies);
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
            Shoot(parent =>
            {
                GameObject car = shapes.AddModel(parent, model, Vector3.zero, 35f);
                shapes.Paint(car, Fleet.Vehicles[model].Colors[color].Color);
                return car;
            }, picture, new Vector3(0f, 2.1f, -10f), 0.7f, 26f * picture.height / picture.width, 20f);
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
            Shoot(parent => shapes.AddModel(parent, model, Vector3.zero, yaw), picture, new Vector3(0f, size.Height / 2f + 14f, -distance), size.Height / 2f, 2f * Mathf.Atan(half / distance) * Mathf.Rad2Deg, 2f * distance);
        }

        void Shoot(System.Func<Transform, GameObject> place, RenderTexture picture, Vector3 eye, float aim, float fieldOfView, float reach)
        {
            var stage = new GameObject("Photo");
            stage.transform.position = Studio;
            GameObject item = place(stage.transform);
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
            // Les maillages calculés ne se libèrent pas seuls.
            MeshBuilder.Clear(stage);
        }
    }
}
