using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Ce que les maisons de luxe ont en plus : escalier, garde-corps, ascenseur, dalles et piscine.</summary>
    public static class MansionParts
    {
        const int Steps = 12;
        const float RailHeight = 1f, DoorHeight = 2.1f;
        static readonly Color Metal = new Color(0.3f, 0.32f, 0.36f), Pale = new Color(0.97f, 0.97f, 0.95f), Wood = new Color(0.66f, 0.46f, 0.3f),
            Pane = new Color(0.62f, 0.83f, 0.92f), Water = new Color(0.55f, 0.95f, 1f);

        /// <summary>Marches en bois, sans contremarche, d'une case à l'autre et d'un niveau à l'autre.</summary>
        public static void AddStairs(MeshBuilder builder, Shapes shapes, Cell foot, Cell head)
        {
            Material wood = shapes.GetMaterial(Wood), metal = shapes.GetMaterial(Metal);
            float way = head.Y > foot.Y ? 1f : -1f, start = foot.Y + way * 0.5f, length = Mathf.Abs(head.Y - foot.Y) - 1f;
            float depth = length / Steps, rise = Shapes.StoreyHeight / Steps;
            for (int i = 0; i < Steps; i++)
            {
                var step = new Vector3(foot.X, (i + 1) * rise - 0.04f, start + way * (i + 0.5f) * depth);
                builder.Box(wood, step, new Vector3(0.86f, 0.08f, depth + 0.05f));
                // Le limon, sous les marches.
                builder.Box(metal, step + Vector3.down * 0.12f, new Vector3(0.12f, 0.2f, depth));
            }
        }

        /// <summary>Garde-corps vitré, long d'une case.</summary>
        /// <param name="foot">Milieu du bord, au sol.</param>
        public static void AddRail(MeshBuilder builder, Shapes shapes, Vector3 foot, bool isVertical)
        {
            Vector3 Size(float length, float tall, float depth) => isVertical ? new Vector3(depth, tall, length) : new Vector3(length, tall, depth);
            Vector3 along = isVertical ? Vector3.forward : Vector3.right;
            Material metal = shapes.GetMaterial(Metal);
            builder.Box(shapes.GetMaterial(Pane), foot + Vector3.up * 0.47f, Size(0.92f, 0.76f, 0.02f));
            builder.Box(metal, foot + Vector3.up * RailHeight, Size(1.04f, 0.06f, 0.06f));
            builder.Box(metal, foot + along * 0.5f + Vector3.up * RailHeight / 2f, Size(0.05f, RailHeight, 0.05f));
        }

        /// <summary>Vrai si un escalier arrive d'en dessous : le sol est ouvert au-dessus de ses marches.</summary>
        public static bool HasOpening(HouseGrid grid, int level)
        {
            foreach (KeyValuePair<Cell, Cell> link in grid.Links)
                if (link.Key.Level == level && link.Value.Level < level) return true;
            return false;
        }

        /// <summary>Tout ce qui relie ce niveau aux autres : les marches qui montent, la trémie et l'ascenseur.</summary>
        public static void AddPassages(MeshBuilder builder, Shapes shapes, HouseGrid grid, int level)
        {
            foreach (KeyValuePair<Cell, Cell> link in grid.Links)
                if (link.Key.Level == level && link.Value.Level > level) AddStairs(builder, shapes, link.Key, link.Value);
            foreach (Cell stop in grid.Lift)
                if (stop.Level == level) AddLift(builder, shapes, stop);
            if (!HasOpening(grid, level)) return;

            // Garde-corps autour de la trémie, sauf du côté des marches.
            foreach (Cell cell in grid.Floors)
            {
                if (cell.Level != level || !grid.IsWell(cell)) continue;
                foreach (Cell direction in HouseGrid.Directions)
                {
                    Cell next = cell + direction;
                    if (grid.IsWell(next) || grid.IsPassage(next) || grid.HasWallBetween(cell, next)) continue;
                    AddRail(builder, shapes, new Vector3(cell.X + direction.X * 0.5f, 0f, cell.Y + direction.Y * 0.5f), direction.X != 0);
                }
            }
        }

        /// <summary>Le nez de la dalle, au-dessus d'un mur de façade.</summary>
        public static void AddSlab(MeshBuilder builder, Shapes shapes, WallEdge edge)
        {
            const float height = 0.24f, depth = 0.22f;
            var center = new Vector3(edge.X + (edge.Vertical ? 0.5f : 0f), Shapes.StoreyHeight - height / 2f, edge.Y + (edge.Vertical ? 0f : 0.5f));
            builder.Box(shapes.GetMaterial(Metal), center, edge.Vertical ? new Vector3(depth, height, 1.16f) : new Vector3(1.16f, height, depth));
        }

        /// <summary>La cabine et ses portes ouvertes, face à -Y.</summary>
        public static void AddLift(MeshBuilder builder, Shapes shapes, Cell stop)
        {
            Material metal = shapes.GetMaterial(new Color(0.74f, 0.77f, 0.8f)), dark = shapes.GetMaterial(Metal);
            var foot = new Vector3(stop.X, 0f, stop.Y);
            builder.Box(dark, foot + Vector3.up * 0.02f, new Vector3(0.86f, 0.03f, 0.86f));
            builder.Box(metal, foot + new Vector3(0f, DoorHeight / 2f, 0.4f), new Vector3(0.86f, DoorHeight, 0.04f));
            foreach (float side in new[] { -1f, 1f })
            {
                builder.Box(dark, foot + new Vector3(side * 0.46f, DoorHeight / 2f, -0.5f), new Vector3(0.08f, DoorHeight, 0.16f));
                builder.Box(metal, foot + new Vector3(side * 0.34f, DoorHeight / 2f, -0.5f), new Vector3(0.16f, DoorHeight, 0.05f));
            }
            builder.Box(dark, foot + new Vector3(0f, DoorHeight + 0.09f, -0.5f), new Vector3(1f, 0.18f, 0.16f));
            builder.Box(shapes.GetMaterial(new Color(1f, 0.72f, 0.25f)), foot + new Vector3(0f, DoorHeight + 0.09f, -0.59f), new Vector3(0.22f, 0.08f, 0.02f));
        }

        /// <summary>Le bassin, sa plage, une échelle, des chaises longues et de l'ombre.</summary>
        public static GameObject CreatePool(Transform parent, Shapes shapes, int width, int depth)
        {
            var root = new GameObject("Piscine");
            root.transform.SetParent(parent, false);
            float halfX = width / 2f, halfZ = depth / 2f;
            var builder = new MeshBuilder();
            builder.Floor(shapes.GetMaterial(Color.white, "carrelage"), -halfX - 1.4f, -halfZ - 1.2f, halfX + 2f, halfZ + 1.2f, 0.015f);
            builder.Floor(shapes.GetMaterial(Water, "eau"), -halfX, -halfZ, halfX, halfZ, 0.06f, 0.35f);
            Material pale = shapes.GetMaterial(Pale), metal = shapes.GetMaterial(new Color(0.8f, 0.82f, 0.85f));
            foreach (float side in new[] { -1f, 1f })
            {
                builder.Box(pale, new Vector3(0f, 0.06f, side * (halfZ - 0.1f)), new Vector3(width, 0.12f, 0.2f));
                builder.Box(pale, new Vector3(side * (halfX - 0.1f), 0.06f, 0f), new Vector3(0.2f, 0.12f, depth));
                builder.Box(metal, new Vector3(-halfX + 0.25f, 0.45f, side * 0.22f), new Vector3(0.05f, 0.8f, 0.05f));
                builder.Box(metal, new Vector3(-halfX + 0.05f, 0.85f, side * 0.22f), new Vector3(0.45f, 0.05f, 0.05f));
                AddSunbed(builder, shapes, new Vector3(halfX + 1.05f, 0f, side * (halfZ - 1f)));
            }
            builder.Build(root.transform);
            shapes.AddModel(root.transform, "parasol", new Vector3(halfX + 1.05f, 0f, 0f));
            shapes.AddModel(root.transform, "palmier_a", new Vector3(halfX + 1.1f, 0f, halfZ + 0.7f), 60f);
            return root;
        }

        static void AddSunbed(MeshBuilder builder, Shapes shapes, Vector3 foot)
        {
            Material cloth = shapes.GetMaterial(new Color(1f, 0.99f, 0.96f)), wood = shapes.GetMaterial(Wood);
            builder.Box(wood, foot + new Vector3(0f, 0.2f, 0f), new Vector3(1.5f, 0.08f, 0.62f));
            builder.Box(cloth, foot + new Vector3(-0.2f, 0.28f, 0f), new Vector3(1.05f, 0.08f, 0.56f));
            builder.Box(cloth, foot + new Vector3(0.52f, 0.42f, 0f), new Vector3(0.42f, 0.36f, 0.56f));
            foreach (float x in new[] { -0.65f, 0.65f }) builder.Box(wood, foot + new Vector3(x, 0.09f, 0f), new Vector3(0.08f, 0.18f, 0.58f));
        }
    }
}
