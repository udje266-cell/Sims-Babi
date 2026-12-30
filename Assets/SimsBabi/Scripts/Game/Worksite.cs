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

        public static void Build(MeshBuilder builder, HouseGrid grid, BuildStage stage, Shapes shapes)
        {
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
            if (stage == BuildStage.Land)
            {
                AddStakes(builder, wood, shapes.GetMaterial(Cord), minX - 0.5f, minY - 0.5f, maxX + 0.5f, maxY + 0.5f);
                return;
            }

            for (int x = minX; x <= maxX; x++)
                for (int y = minY; y <= maxY; y++)
                    if (grid.IsIndoor(new Cell(x, y))) builder.Floor(cement, x - 0.5f, y - 0.5f, x + 0.5f, y + 0.5f, 0.012f, 1f);
            if (stage == BuildStage.Foundations)
            {
                // Le premier rang de parpaings dessine déjà les pièces.
                foreach (WallEdge wall in grid.Walls)
                {
                    if (grid.IsDoor(wall)) continue;
                    builder.Box(shapes.GetMaterial(Block, "crepi"), new Vector3(wall.X + (wall.Vertical ? 0.5f : 0f), CurbHeight / 2f, wall.Y + (wall.Vertical ? 0f : 0.5f)),
                        wall.Vertical ? new Vector3(0.16f, CurbHeight, 1.16f) : new Vector3(1.16f, CurbHeight, 0.16f));
                }
            }
            if (stage == BuildStage.Roof) AddFrame(builder, grid, wood, shapes.GetMaterial(Sheet), minX, minY, maxX, maxY);
        }

        /// <summary>Hauteur des tôles autour du chantier d'un immeuble.</summary>
        public const float FenceHeight = 1.9f;

        /// <summary>
        /// Le chantier d'un immeuble, centré sur sa parcelle, façade vers -Z : des tôles autour, puis la dalle, l'ossature qui monte et ses murs de parpaings.
        /// Tout tient dans cinq matières, donc cinq appels de dessin au plus.
        /// </summary>
        public static void BuildBlock(MeshBuilder builder, Shapes shapes, BuildStage stage, float plotWidth, float plotDepth, float width, float depth, float height)
        {
            const float gate = 4f, storey = 3.1f, column = 0.35f, slab = 0.22f, sill = 1.1f;
            Material sheet = shapes.GetMaterial(Sheet), cement = shapes.GetMaterial(Cement, "crepi"), block = shapes.GetMaterial(Block, "crepi");
            float x = plotWidth / 2f, z = plotDepth / 2f, side = (plotWidth - gate) / 2f;
            builder.Floor(shapes.GetMaterial(Earth, "laterite"), -x, -z, x, z, 0.02f);
            void Fence(float atX, float atZ, float sizeX, float sizeZ) => builder.Box(sheet, new Vector3(atX, FenceHeight / 2f, atZ), new Vector3(sizeX, FenceHeight, sizeZ));
            Fence(0f, z, plotWidth, 0.06f);
            Fence(-x, 0f, 0.06f, plotDepth);
            Fence(x, 0f, 0.06f, plotDepth);
            // Le portail reste ouvert : on voit le chantier depuis la rue.
            foreach (float end in new[] { -1f, 1f }) Fence(end * (gate + side) / 2f, -z, side, 0.06f);
            if (stage == BuildStage.Land)
            {
                AddSupplies(builder, shapes, new Vector3(0f, 0f, 0f));
                return;
            }

            // Un pas en retrait, pour laisser les tôles devant.
            width = Mathf.Min(width, plotWidth - 1.2f);
            depth = Mathf.Min(depth, plotDepth - 1.6f);
            int across = Mathf.Max(2, Mathf.RoundToInt(width / 4f)), deep = Mathf.Max(1, Mathf.RoundToInt(depth / 5f)), all = Mathf.Clamp(Mathf.RoundToInt(height / storey), 2, 7);
            int levels = stage == BuildStage.Foundations ? 0 : stage == BuildStage.Walls ? Mathf.Max(1, all * 2 / 3) : all;
            // Les murs suivent l'ossature, un étage plus bas tant que le toit n'est pas fait.
            int walled = stage == BuildStage.Walls ? Mathf.Max(1, levels - 1) : levels;
            float tall = height / all;
            builder.Box(cement, new Vector3(0f, 0.15f, 0f), new Vector3(width, 0.3f, depth));
            for (int level = 0; level <= levels; level++)
            {
                float floor = 0.3f + level * tall;
                if (level > 0)
                {
                    builder.Box(cement, new Vector3(0f, floor - slab / 2f, 0f), new Vector3(width, slab, depth));
                    // Le dessous se voit depuis la rue, et Box ne le dessine pas.
                    builder.Quad(cement, new Vector3(0f, floor - slab, 0f), Vector3.right * width / 2f, Vector3.back * depth / 2f);
                }
                // En haut, des bouts de poteaux qui attendent la suite.
                bool isTop = level == levels;
                if (isTop && stage == BuildStage.Roof) break;
                float post = isTop ? 0.9f : tall;
                for (int i = 0; i <= across; i++)
                    for (int j = 0; j <= deep; j++)
                    {
                        if (i > 0 && i < across && j > 0 && j < deep) continue;
                        builder.Box(cement, new Vector3((i / (float)across - 0.5f) * (width - column), floor + post / 2f, (j / (float)deep - 0.5f) * (depth - column)), new Vector3(column, post, column));
                    }
                if (level >= walled) continue;
                foreach (float end in new[] { -1f, 1f })
                {
                    // Des allèges basses : les fenêtres sont encore des trous. Devant, le rez-de-chaussée reste ouvert.
                    if (level > 0 || end > 0f) builder.Box(block, new Vector3(0f, floor + sill / 2f, end * (depth / 2f - 0.12f)), new Vector3(width - 0.1f, sill, 0.18f));
                    builder.Box(block, new Vector3(end * (width / 2f - 0.12f), floor + tall / 2f, 0f), new Vector3(0.18f, tall, depth - 0.1f));
                }
            }
            if (stage != BuildStage.Roof) return;
            // L'acrotère et l'échafaudage de la façade, avant l'enduit.
            float top = 0.3f + levels * tall, front = -depth / 2f - 0.55f;
            foreach (float end in new[] { -1f, 1f })
            {
                builder.Box(cement, new Vector3(0f, top + 0.4f, end * (depth / 2f - 0.1f)), new Vector3(width, 0.8f, 0.2f));
                builder.Box(cement, new Vector3(end * (width / 2f - 0.1f), top + 0.4f, 0f), new Vector3(0.2f, 0.8f, depth));
            }
            Material wood = shapes.GetMaterial(Wood);
            for (int i = 0; i <= across; i++) builder.Box(wood, new Vector3((i / (float)across - 0.5f) * width, top / 2f, front), new Vector3(0.09f, top, 0.09f));
            for (int level = 1; level <= levels; level++) builder.Box(wood, new Vector3(0f, 0.3f + level * tall - 0.9f, front + 0.2f), new Vector3(width, 0.06f, 0.5f));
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
