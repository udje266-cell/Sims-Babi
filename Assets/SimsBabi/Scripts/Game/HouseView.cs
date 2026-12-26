using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Affiche le terrain, les murs et les meubles du monde.</summary>
    public sealed class HouseView : MonoBehaviour
    {
        const float WallHeight = 1.1f;
        const float WallThickness = 0.1f;

        static readonly Color Grass = new Color(0.42f, 0.62f, 0.3f);
        static readonly Color FloorLight = new Color(0.86f, 0.75f, 0.6f);
        static readonly Color FloorDark = new Color(0.8f, 0.68f, 0.53f);
        static readonly Color WallColor = new Color(0.95f, 0.9f, 0.8f);

        readonly Dictionary<Furniture, GameObject> items = new Dictionary<Furniture, GameObject>();
        World world;
        Shapes shapes;
        Transform wallRoot;

        public void Initialize(World newWorld, Shapes newShapes)
        {
            world = newWorld;
            shapes = newShapes;
            BuildGround();
            RebuildWalls();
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

        void BuildGround()
        {
            int width = world.Grid.Width, height = world.Grid.Height;
            shapes.Add(transform, PrimitiveType.Cube,
                new Vector3((width - 1) * 0.5f, -0.1f, (height - 1) * 0.5f),
                new Vector3(width, 0.18f, height), Grass);

            for (int x = StarterHouse.MinX; x <= StarterHouse.MaxX; x++)
                for (int y = StarterHouse.MinY; y <= StarterHouse.MaxY; y++)
                    shapes.Add(transform, PrimitiveType.Cube, new Vector3(x, -0.05f, y),
                        new Vector3(1f, 0.1f, 1f), (x + y) % 2 == 0 ? FloorLight : FloorDark);
        }

        void RebuildWalls()
        {
            if (wallRoot != null) Destroy(wallRoot.gameObject);
            wallRoot = new GameObject("Murs").transform;
            wallRoot.SetParent(transform, false);
            foreach (WallEdge edge in world.Grid.Walls)
                AddWall(wallRoot, shapes, edge, WallColor);
        }

        public static void AddWall(Transform parent, Shapes shapes, WallEdge edge, Color color)
        {
            Vector3 position = edge.Vertical
                ? new Vector3(edge.X + 0.5f, WallHeight * 0.5f, edge.Y)
                : new Vector3(edge.X, WallHeight * 0.5f, edge.Y + 0.5f);
            float length = 1f + WallThickness;
            Vector3 size = edge.Vertical
                ? new Vector3(WallThickness, WallHeight, length)
                : new Vector3(length, WallHeight, WallThickness);
            shapes.Add(parent, PrimitiveType.Cube, position, size, color);
        }

        void AddFurniture(Furniture item)
        {
            var root = new GameObject(item.Definition.Name);
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(Shapes.CenterOf(item), Shapes.ToRotation(item.Rotation));
            root.AddComponent<FurnitureView>().Item = item;
            shapes.BuildFurniture(root.transform, item.Definition, true);
            items.Add(item, root);
        }

        void RemoveFurniture(Furniture item)
        {
            if (items.Remove(item, out GameObject root)) Destroy(root);
        }
    }
}
