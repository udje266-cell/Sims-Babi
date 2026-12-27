using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Cut : seuls les murs qui cachent une pièce sont coupés bas. Low : tous. Full : aucun, avec le toit posé.</summary>
    public enum WallView { Cut, Low, Full }

    /// <summary>
    /// Affiche un niveau de la maison : sols, murs et meubles. Les murs qui cachent une pièce
    /// à la caméra sont coupés bas, les autres gardent leur vraie hauteur.
    /// </summary>
    public sealed class HouseView : MonoBehaviour
    {
        readonly Dictionary<Furniture, GameObject> items = new Dictionary<Furniture, GameObject>();
        readonly Dictionary<Furniture, string> looks = new Dictionary<Furniture, string>();
        World world;
        Shapes shapes;
        GameObject shell;
        int viewQuadrant = -1;
        WallView wallView;

        /// <summary>Le niveau montré : on n'en voit qu'un à la fois.</summary>
        public int Level { get; private set; }

        public void Initialize(World newWorld, Shapes newShapes)
        {
            world = newWorld;
            shapes = newShapes;
            if (world.Stage != BuildStage.Finished)
            {
                var site = new MeshBuilder();
                Worksite.Build(site, world.Grid, world.Stage, shapes);
                site.Build(transform);
            }
            foreach (Furniture item in world.Furniture) AddFurniture(item);
            world.WallsChanged += Rebuild;
            world.FurnitureAdded += AddFurniture;
            world.FurnitureRemoved += RemoveFurniture;
            world.LooksChanged += RefreshLooks;
        }

        void OnDestroy()
        {
            if (world == null) return;
            world.WallsChanged -= Rebuild;
            world.FurnitureAdded -= AddFurniture;
            world.FurnitureRemoved -= RemoveFurniture;
            world.LooksChanged -= RefreshLooks;
        }

        /// <summary>À appeler quand la caméra tourne : ne reconstruit que si les murs à couper changent.</summary>
        public void SetViewDirection(Vector3 forward)
        {
            int quadrant = (forward.x > 0f ? 1 : 0) + (forward.z > 0f ? 2 : 0);
            if (quadrant == viewQuadrant) return;
            viewQuadrant = quadrant;
            Rebuild();
        }

        public void Show(int level, WallView walls)
        {
            if (level == Level && walls == wallView) return;
            Level = level;
            wallView = walls;
            foreach (KeyValuePair<Furniture, GameObject> item in items) item.Value.SetActive(item.Key.Origin.Level == level);
            Rebuild();
        }

        void Rebuild()
        {
            MeshBuilder.Clear(shell);
            shell = new GameObject("Murs et sols");
            shell.transform.SetParent(transform, false);
            var builder = new MeshBuilder();
            bool isBare = world.Stage != BuildStage.Finished;
            var house = new HouseShell(builder, shapes, world.Grid, HouseShell.OriginalPaint(world.Commune.Id)) { IsBare = isBare, IsClosed = wallView == WallView.Full };
            if (!isBare)
            {
                house.AddFloors(Level);
                if (Level == 0)
                {
                    // Petite terrasse devant la porte.
                    Cell door = HomeTemplate.Entrance;
                    builder.Floor(shapes.GetMaterial(Color.white, "trottoir"), door.X - 1.5f, -0.5f, door.X + 1.5f, door.Y + 0.5f, 0.006f);
                }
                if (wallView == WallView.Full) house.AddRoof(Level);
            }
            // Sur un chantier, les murs montent après les fondations.
            if (world.Stage >= BuildStage.Walls)
                foreach (WallEdge edge in world.Grid.Walls)
                    if (edge.Level == Level) house.AddWall(edge, IsLow(edge));
            builder.Build(shell.transform);
        }

        /// <summary>Coupé bas s'il cache une pièce à la caméra.</summary>
        bool IsLow(WallEdge edge)
        {
            if (wallView != WallView.Cut) return wallView == WallView.Low;
            bool isLookingPositive = edge.Vertical ? (viewQuadrant & 1) != 0 : (viewQuadrant & 2) != 0;
            return world.Grid.IsIndoor(isLookingPositive ? edge.SideB : edge.SideA);
        }

        void AddFurniture(Furniture item)
        {
            string look = LookOf(item);
            GameObject model = shapes.AddModel(transform, look, Shapes.CenterOf(item), item.Rotation * 90f);
            if (item.IsBroken) shapes.AddModel(model.transform, "panne", Vector3.up * SignHeight);
            model.SetActive(item.Origin.Level == Level);
            items.Add(item, model);
            looks.Add(item, look + item.IsBroken);
        }

        const float SignHeight = 1.75f;

        /// <summary>Le potager change de modèle en poussant ; la terre nue est celui du catalogue.</summary>
        string LookOf(Furniture item)
        {
            Garden garden = world.Garden;
            if (item.Definition.Id != Garden.FurnitureId || garden.Crop == null) return item.Definition.Id;
            return garden.IsRipe ? $"{Garden.FurnitureId}_{garden.Stage}_{garden.Crop.Id}" : $"{Garden.FurnitureId}_{garden.Stage}";
        }

        /// <summary>Remplace les meubles qui viennent de tomber en panne, d'être réparés ou de pousser.</summary>
        void RefreshLooks()
        {
            foreach (Furniture item in new List<Furniture>(items.Keys))
            {
                if (looks[item] == LookOf(item) + item.IsBroken) continue;
                RemoveFurniture(item);
                AddFurniture(item);
            }
        }

        void RemoveFurniture(Furniture item)
        {
            looks.Remove(item);
            if (items.Remove(item, out GameObject root)) Destroy(root);
        }

        /// <summary>Meuble touché par un rayon, le plus proche d'abord.</summary>
        public Furniture Pick(Ray ray, out float distance)
        {
            Furniture best = null;
            distance = float.MaxValue;
            foreach (Furniture item in world.Furniture)
            {
                if (item.Origin.Level != Level) continue;
                var bounds = new Bounds(Shapes.CenterOf(item) + Vector3.up * 0.5f, new Vector3(item.SizeX * 0.9f, 1f, item.SizeY * 0.9f));
                if (!bounds.IntersectRay(ray, out float d) || d >= distance) continue;
                distance = d;
                best = item;
            }
            return best;
        }

        /// <summary>Mur touché par un rayon, le plus proche d'abord.</summary>
        public WallEdge? PickWall(Ray ray, out float distance)
        {
            WallEdge? best = null;
            distance = float.MaxValue;
            foreach (WallEdge edge in world.Grid.Walls)
            {
                if (edge.Level != Level) continue;
                float height = IsLow(edge) ? HouseShell.LowHeight : HouseShell.FullHeight;
                var center = new Vector3(edge.X + (edge.Vertical ? 0.5f : 0f), height / 2f, edge.Y + (edge.Vertical ? 0f : 0.5f));
                var bounds = new Bounds(center, edge.Vertical ? new Vector3(0.24f, height, 1f) : new Vector3(1f, height, 0.24f));
                if (!bounds.IntersectRay(ray, out float d) || d >= distance) continue;
                distance = d;
                best = edge;
            }
            return best;
        }
    }
}
