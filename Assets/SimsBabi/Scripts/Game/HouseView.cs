using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Affiche la maison : sols, murs et meubles. Les murs qui cachent une pièce
    /// à la caméra sont coupés bas, les autres gardent leur vraie hauteur.
    /// </summary>
    public sealed class HouseView : MonoBehaviour
    {
        const float FullHeight = 2.5f;
        const float LowHeight = 0.3f;
        const float Thickness = 0.12f;

        static readonly Color[] Paints =
        {
            new Color(0.98f, 0.84f, 0.62f), new Color(0.72f, 0.86f, 0.84f),
            new Color(0.96f, 0.76f, 0.66f), new Color(0.82f, 0.86f, 0.68f),
        };

        readonly Dictionary<Furniture, GameObject> items = new Dictionary<Furniture, GameObject>();
        World world;
        Shapes shapes;
        GameObject walls;
        int viewQuadrant = -1;
        Color paint;

        public void Initialize(World newWorld, Shapes newShapes)
        {
            world = newWorld;
            shapes = newShapes;
            int index = 0;
            for (int i = 0; i < world.City.Communes.Count; i++)
                if (world.City.Communes[i] == world.Commune) index = i;
            paint = Paints[index % Paints.Length];

            if (world.Stage == BuildStage.Finished) BuildFloor();
            else
            {
                var site = new MeshBuilder();
                Worksite.Build(site, world, shapes);
                site.Build(transform);
            }
            foreach (Furniture item in world.Furniture) AddFurniture(item);
            world.WallsChanged += RebuildWalls;
            world.FurnitureAdded += AddFurniture;
            world.FurnitureRemoved += RemoveFurniture;
        }

        void OnDestroy()
        {
            if (world == null) return;
            world.WallsChanged -= RebuildWalls;
            world.FurnitureAdded -= AddFurniture;
            world.FurnitureRemoved -= RemoveFurniture;
        }

        /// <summary>À appeler quand la caméra tourne : ne reconstruit que si les murs à couper changent.</summary>
        public void SetViewDirection(Vector3 forward)
        {
            int quadrant = (forward.x > 0f ? 1 : 0) + (forward.z > 0f ? 2 : 0);
            if (quadrant == viewQuadrant) return;
            viewQuadrant = quadrant;
            RebuildWalls();
        }

        void BuildFloor()
        {
            var builder = new MeshBuilder();
            Material tiles = shapes.GetMaterial(Color.white, "carrelage");
            for (int x = 0; x < world.Grid.Width; x++)
                for (int y = 0; y < world.Grid.Height; y++)
                    if (world.Grid.IsIndoor(new Cell(x, y)))
                        builder.Floor(tiles, x - 0.5f, y - 0.5f, x + 0.5f, y + 0.5f, 0.01f, 1f);

            // Petite terrasse devant la porte.
            Cell door = HomeTemplate.Entrance;
            builder.Floor(shapes.GetMaterial(Color.white, "trottoir"), door.X - 1.5f, -0.5f, door.X + 1.5f, door.Y + 0.5f, 0.006f);
            builder.Build(transform);
        }

        void RebuildWalls()
        {
            MeshBuilder.Clear(walls);
            walls = new GameObject("Murs");
            walls.transform.SetParent(transform, false);

            // Sur un chantier, les murs montent après les fondations.
            if (world.Stage < BuildStage.Walls) return;
            var builder = new MeshBuilder();
            foreach (WallEdge edge in world.Grid.Walls) AddWall(builder, edge);
            builder.Build(walls.transform);
        }

        void AddWall(MeshBuilder builder, WallEdge edge)
        {
            bool lookingPositive = edge.Vertical ? (viewQuadrant & 1) != 0 : (viewQuadrant & 2) != 0;
            bool indoorA = world.Grid.IsIndoor(edge.SideA), indoorB = world.Grid.IsIndoor(edge.SideB);
            bool low = lookingPositive ? indoorB : indoorA;

            float height = low ? LowHeight : FullHeight;
            Vector3 along = edge.Vertical ? Vector3.forward : Vector3.right;
            Vector3 across = edge.Vertical ? Vector3.right : Vector3.forward;
            Vector3 center = new Vector3(edge.X, height / 2f, edge.Y) + across * 0.5f;
            Vector3 halfLength = along * (0.5f + Thickness / 2f);
            Vector3 halfHeight = Vector3.up * height / 2f;
            Vector3 halfDepth = across * Thickness / 2f;

            bool isBare = world.Stage != BuildStage.Finished;
            Material inside = shapes.GetMaterial(isBare ? Worksite.Block : paint, "crepi");
            Material outside = isBare ? inside : shapes.GetMaterial(new Color(0.95f, 0.9f, 0.82f), "crepi");
            // Le sens de « droite » dépend du côté d'où l'on regarde la face.
            Vector3 right = edge.Vertical ? -halfLength : halfLength;
            builder.Quad(indoorA ? inside : outside, center - halfDepth, right, halfHeight);
            builder.Quad(indoorB ? inside : outside, center + halfDepth, -right, halfHeight);
            Vector3 depthRight = edge.Vertical ? halfDepth : -halfDepth;
            builder.Quad(outside, center - halfLength, depthRight, halfHeight);
            builder.Quad(outside, center + halfLength, -depthRight, halfHeight);
            builder.Quad(isBare ? inside : shapes.GetMaterial(new Color(0.99f, 0.97f, 0.93f)), center + halfHeight,
                Vector3.right * (edge.Vertical ? Thickness / 2f : 0.5f + Thickness / 2f),
                Vector3.forward * (edge.Vertical ? 0.5f + Thickness / 2f : Thickness / 2f));

            if (low || isBare) return;
            Vector3 Size(float length, float tall, float depth) =>
                edge.Vertical ? new Vector3(depth, tall, length) : new Vector3(length, tall, depth);

            // Plinthe côté pièce.
            if (indoorA != indoorB)
            {
                Vector3 inner = across * (indoorA ? -1f : 1f) * (Thickness / 2f + 0.01f);
                builder.Box(shapes.GetMaterial(new Color(0.45f, 0.3f, 0.2f)),
                    new Vector3(center.x, 0.06f, center.z) + inner, Size(1f, 0.12f, 0.03f));
            }

            bool hasWindow = indoorA != indoorB && (edge.Vertical ? edge.Y % 3 == 1 : edge.X % 3 == 1);
            if (!hasWindow) return;
            // Fenêtre avec son antivol, comme partout à Abidjan.
            Vector3 middle = new Vector3(center.x, 1.55f, center.z);
            Material frame = shapes.GetMaterial(new Color(0.98f, 0.98f, 0.96f));
            Material bars = shapes.GetMaterial(new Color(0.22f, 0.24f, 0.28f));
            builder.Box(frame, middle, Size(0.92f, 1.02f, Thickness + 0.04f));
            builder.Box(shapes.GetMaterial(new Color(0.55f, 0.8f, 0.92f)), middle, Size(0.8f, 0.9f, Thickness + 0.06f));
            for (int i = -1; i <= 1; i++)
                builder.Box(bars, middle + along * i * 0.2f, Size(0.025f, 0.9f, Thickness + 0.09f));
            builder.Box(bars, middle, Size(0.8f, 0.025f, Thickness + 0.09f));
        }

        void AddFurniture(Furniture item)
        {
            GameObject model = shapes.AddModel(transform, item.Definition.Id, Shapes.CenterOf(item), item.Rotation * 90f);
            items.Add(item, model);
        }

        void RemoveFurniture(Furniture item)
        {
            if (items.Remove(item, out GameObject root)) Destroy(root);
        }

        /// <summary>Meuble touché par un rayon, le plus proche d'abord.</summary>
        public Furniture Pick(Ray ray, out float distance)
        {
            Furniture best = null;
            distance = float.MaxValue;
            foreach (Furniture item in world.Furniture)
            {
                var bounds = new Bounds(Shapes.CenterOf(item) + Vector3.up * 0.5f, new Vector3(item.SizeX * 0.9f, 1f, item.SizeY * 0.9f));
                if (!bounds.IntersectRay(ray, out float d) || d >= distance) continue;
                distance = d;
                best = item;
            }
            return best;
        }
    }
}
