using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Ce qu'on voit d'une maison en construction, en plus des murs : piquets, dalle, sable, parpaings et charpente.</summary>
    public static class Worksite
    {
        const float StakeHeight = 0.7f, CurbHeight = 0.22f, RoofHeight = 2.56f;
        static readonly Color Cement = new Color(0.66f, 0.65f, 0.62f), Wood = new Color(0.62f, 0.44f, 0.26f), Cord = new Color(0.95f, 0.78f, 0.2f),
            Sand = new Color(0.86f, 0.72f, 0.48f), Sheet = new Color(0.62f, 0.68f, 0.74f), Earth = new Color(0.78f, 0.55f, 0.4f);

        /// <summary>Parpaings nus, avant l'enduit.</summary>
        public static readonly Color Block = new Color(0.6f, 0.59f, 0.57f);

        public static void Build(MeshBuilder builder, World plan, Shapes shapes)
        {
            HouseGrid grid = plan.Grid;
            int minX = grid.Width, minY = grid.Height, maxX = 0, maxY = 0;
            for (int x = 0; x < grid.Width; x++)
                for (int y = 0; y < grid.Height; y++)
                {
                    if (!grid.IsIndoor(new Cell(x, y))) continue;
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
            Material cement = shapes.GetMaterial(Cement, "crepi"), wood = shapes.GetMaterial(Wood);
            builder.Floor(shapes.GetMaterial(Earth, "laterite"), minX - 1.5f, minY - 2.5f, maxX + 2.5f, maxY + 1.5f, 0.005f);
            AddSupplies(builder, shapes, new Vector3(maxX + 1.4f, 0f, minY - 0.6f));
            if (plan.Stage == BuildStage.Land)
            {
                AddStakes(builder, wood, shapes.GetMaterial(Cord), minX - 0.5f, minY - 0.5f, maxX + 0.5f, maxY + 0.5f);
                return;
            }

            for (int x = minX; x <= maxX; x++)
                for (int y = minY; y <= maxY; y++)
                    if (grid.IsIndoor(new Cell(x, y))) builder.Floor(cement, x - 0.5f, y - 0.5f, x + 0.5f, y + 0.5f, 0.012f, 1f);
            if (plan.Stage == BuildStage.Foundations)
            {
                // Le premier rang de parpaings dessine déjà les pièces.
                foreach (WallEdge wall in grid.Walls)
                {
                    if (grid.IsDoor(wall)) continue;
                    builder.Box(shapes.GetMaterial(Block, "crepi"), new Vector3(wall.X + (wall.Vertical ? 0.5f : 0f), CurbHeight / 2f, wall.Y + (wall.Vertical ? 0f : 0.5f)),
                        wall.Vertical ? new Vector3(0.16f, CurbHeight, 1.16f) : new Vector3(1.16f, CurbHeight, 0.16f));
                }
            }
            if (plan.Stage == BuildStage.Roof) AddFrame(builder, grid, wood, shapes.GetMaterial(Sheet), minX, minY, maxX, maxY);
        }

        static void AddStakes(MeshBuilder builder, Material wood, Material cord, float minX, float minY, float maxX, float maxY)
        {
            foreach (float x in new[] { minX, maxX })
                foreach (float y in new[] { minY, maxY }) builder.Box(wood, new Vector3(x, StakeHeight / 2f, y), new Vector3(0.09f, StakeHeight, 0.09f));
            float middleX = (minX + maxX) / 2f, middleY = (minY + maxY) / 2f, height = StakeHeight * 0.75f;
            foreach (float y in new[] { minY, maxY }) builder.Box(cord, new Vector3(middleX, height, y), new Vector3(maxX - minX, 0.035f, 0.035f));
            foreach (float x in new[] { minX, maxX }) builder.Box(cord, new Vector3(x, height, middleY), new Vector3(0.035f, 0.035f, maxY - minY));
        }

        /// <summary>Un tas de sable et une pile de parpaings, à côté de la maison.</summary>
        public static void AddSupplies(MeshBuilder builder, Shapes shapes, Vector3 corner)
        {
            Material sand = shapes.GetMaterial(Sand), block = shapes.GetMaterial(Block, "crepi");
            for (int i = 0; i < 4; i++) builder.Box(sand, corner + new Vector3(0f, 0.09f + i * 0.17f, -0.6f), new Vector3(1.5f - i * 0.36f, 0.18f, 1.3f - i * 0.32f));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3 - row / 2; i++)
                    builder.Box(block, corner + new Vector3(-0.42f + i * 0.44f + row / 2 * 0.2f, 0.1f + row * 0.21f, 1.3f), new Vector3(0.41f, 0.2f, 0.7f));
        }

        /// <summary>La charpente sur toute la maison, et les tôles posées sur la moitié du fond.</summary>
        static void AddFrame(MeshBuilder builder, HouseGrid grid, Material wood, Material sheet, int minX, int minY, int maxX, int maxY)
        {
            for (int y = minY; y <= maxY; y++)
            {
                int first = -1, last = -1;
                for (int x = minX; x <= maxX; x++)
                {
                    if (!grid.IsIndoor(new Cell(x, y))) continue;
                    if (first < 0) first = x;
                    last = x;
                }
                if (first < 0) continue;
                float middle = (first + last) / 2f, length = last - first + 1.3f;
                builder.Box(wood, new Vector3(middle, RoofHeight, y), new Vector3(length, 0.12f, 0.08f));
                if (y > (minY + maxY) / 2) builder.Box(sheet, new Vector3(middle, RoofHeight + 0.09f, y), new Vector3(length, 0.03f, 0.98f));
            }
        }
    }
}
