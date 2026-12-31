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
            Pane = new Color(0.62f, 0.83f, 0.92f), Water = new Color(0.55f, 0.95f, 1f), Gold = new Color(0.84f, 0.67f, 0.31f), DarkWood = new Color(0.4f, 0.25f, 0.17f);
        static readonly float[] Sides = { -1f, 1f };

        /// <summary>L'escalier choisi (Finish.Stairs), d'une case à l'autre et d'un niveau à l'autre.</summary>
        public static void AddStairs(MeshBuilder builder, Shapes shapes, Cell foot, Cell head, byte style = 0)
        {
            if (style == Finish.Spiral)
            {
                AddSpiral(builder, shapes, foot, head);
                return;
            }
            Material metal = shapes.GetMaterial(Metal), wood = shapes.GetMaterial(Wood), dark = shapes.GetMaterial(DarkWood), pale = shapes.GetMaterial(Pale), pane = shapes.GetMaterial(Pane), gold = shapes.GetMaterial(Gold);
            float way = head.Y > foot.Y ? 1f : -1f, start = foot.Y + way * 0.5f, length = Mathf.Abs(head.Y - foot.Y) - 1f;
            float depth = length / Steps, rise = Shapes.StoreyHeight / Steps;
            for (int i = 0; i < Steps; i++)
            {
                float top = (i + 1) * rise;
                var step = new Vector3(foot.X, top - 0.04f, start + way * (i + 0.5f) * depth);
                switch (style)
                {
                    case 1:
                    case 5:
                        // Maçonné : plein sous les marches, carrelé ou en marbre dessus.
                        float under = Mathf.Max(0f, top - 0.5f);
                        builder.Box(style == 1 ? shapes.GetMaterial(new Color(0.82f, 0.8f, 0.76f), "crepi") : pale, new Vector3(foot.X, (top - 0.03f + under) / 2f, step.z), new Vector3(0.9f, top - 0.03f - under, depth));
                        builder.Box(style == 1 ? shapes.GetMaterial(new Color(0.72f, 0.42f, 0.3f)) : shapes.GetMaterial(Color.white, "marbre"), step + Vector3.up * 0.02f, new Vector3(0.92f, 0.04f, depth + 0.04f));
                        if (style == 5) builder.Box(gold, step + new Vector3(0f, 0.01f, -way * (depth / 2f + 0.025f)), new Vector3(0.92f, 0.025f, 0.012f));
                        break;
                    case 2:
                        builder.Box(metal, step + Vector3.up * 0.02f, new Vector3(0.82f, 0.035f, depth + 0.02f));
                        foreach (float side in Sides) builder.Box(metal, step + new Vector3(side * 0.43f, -0.05f, 0f), new Vector3(0.05f, 0.26f, depth + 0.01f));
                        break;
                    case 3:
                        builder.Box(wood, step, new Vector3(0.86f, 0.06f, depth + 0.04f));
                        builder.Box(shapes.GetMaterial(Pale), step + new Vector3(0f, -rise / 2f, -way * depth / 2f), new Vector3(0.82f, rise, 0.03f));
                        foreach (float side in Sides) builder.Box(dark, step + new Vector3(side * 0.45f, -0.08f, 0f), new Vector3(0.05f, 0.34f, depth + 0.01f));
                        break;
                    case 6:
                        builder.Box(pane, step + Vector3.up * 0.01f, new Vector3(0.84f, 0.05f, depth + 0.03f));
                        foreach (float side in Sides) builder.Box(gold, step + new Vector3(side * 0.43f, 0.01f, 0f), new Vector3(0.03f, 0.06f, depth + 0.03f));
                        break;
                    default:
                        builder.Box(wood, step, new Vector3(0.86f, 0.08f, depth + 0.05f));
                        // Le limon, sous les marches.
                        builder.Box(metal, step + Vector3.down * 0.12f, new Vector3(0.12f, 0.2f, depth));
                        break;
                }
                // La rampe suit les marches.
                if (style == 0) continue;
                Material rail = style == 3 ? dark : style == 2 ? metal : gold;
                foreach (float side in Sides)
                {
                    Vector3 hand = step + new Vector3(side * 0.43f, RailHeight - 0.05f, 0f);
                    Beam(builder, rail, hand - new Vector3(0f, rise / 2f, way * depth / 2f), hand + new Vector3(0f, rise / 2f, way * depth / 2f), 0.045f);
                    if (style == 6) builder.Box(pane, hand + Vector3.down * 0.45f, new Vector3(0.015f, 0.8f, depth));
                    else if (style != 2 || i % 3 == 1) builder.Box(rail, hand + Vector3.down * 0.46f, new Vector3(0.028f, 0.92f, 0.028f));
                }
            }
        }

        // ---------------------------------------------------------------- Colimaçon

        const int SpiralSteps = 18;
        const float SpiralTurns = 1.5f, SpiralRadius = 0.5f, Landing = 0.24f;

        /// <summary>Où l'on se trouve dans le colimaçon, de 0 en bas à 1 en haut : quelques pas à plat, le tour du mât, quelques pas à plat.</summary>
        /// <param name="facing">Vers où l'on monte.</param>
        public static Vector3 OnSpiral(Cell foot, Cell head, float progress, out Vector3 facing)
        {
            float way = head.Y > foot.Y ? 1f : -1f, middle = (foot.Y + head.Y) / 2f, walk = SpiralRadius * 0.62f;
            facing = Vector3.forward * way;
            if (progress < Landing) return new Vector3(foot.X, 0f, Mathf.Lerp(foot.Y + way * 0.5f, middle - way * walk, progress / Landing));
            if (progress > 1f - Landing) return new Vector3(foot.X, Shapes.StoreyHeight, Mathf.Lerp(middle + way * walk, head.Y - way * 0.5f, (progress - 1f + Landing) / Landing));
            float turned = (progress - Landing) / (1f - 2f * Landing), angle = SpiralAngle(way, turned);
            facing = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            return new Vector3(foot.X + walk * Mathf.Cos(angle), turned * Shapes.StoreyHeight, middle + walk * Mathf.Sin(angle));
        }

        static float SpiralAngle(float way, float turned) => -way * Mathf.PI / 2f + turned * SpiralTurns * 2f * Mathf.PI;

        static void AddSpiral(MeshBuilder builder, Shapes shapes, Cell foot, Cell head)
        {
            Material metal = shapes.GetMaterial(Metal), wood = shapes.GetMaterial(Wood);
            float way = head.Y > foot.Y ? 1f : -1f, middle = (foot.Y + head.Y) / 2f, rise = Shapes.StoreyHeight / SpiralSteps;
            var axis = new Vector3(foot.X, 0f, middle);
            Beam(builder, metal, axis, axis + Vector3.up * (Shapes.StoreyHeight + RailHeight), 0.09f);
            for (int i = 0; i < SpiralSteps; i++)
            {
                float from = SpiralAngle(way, i / (float)SpiralSteps), to = SpiralAngle(way, (i + 1.15f) / SpiralSteps), top = (i + 1) * rise;
                Vector3 a = axis + Out(from) * SpiralRadius + Vector3.up * top, b = axis + Out(to) * SpiralRadius + Vector3.up * top, center = axis + Vector3.up * top, down = Vector3.down * 0.05f;
                Wedge(builder, wood, center, a, b, down);
                Vector3 post = axis + Out((from + to) / 2f) * (SpiralRadius - 0.02f) + Vector3.up * top;
                Beam(builder, metal, post, post + Vector3.up * RailHeight * 0.9f, 0.022f);
                float next = SpiralAngle(way, (i + 1) / (float)SpiralSteps);
                Beam(builder, metal, axis + Out(from) * SpiralRadius + Vector3.up * (top - rise / 2f + 0.9f), axis + Out(next) * SpiralRadius + Vector3.up * (top + rise / 2f + 0.9f), 0.04f);
            }
            // Le palier du haut rejoint l'étage.
            float edge = middle + way * SpiralRadius * 0.35f, end = head.Y - way * 0.5f;
            builder.Box(wood, new Vector3(foot.X, Shapes.StoreyHeight - 0.03f, (edge + end) / 2f), new Vector3(0.86f, 0.06f, Mathf.Abs(end - edge)));
        }

        /// <summary>Nombre de marches, et la marche où l'on se trouve : 0 au pied, ce nombre en haut, moins ou plus sur les paliers.</summary>
        public static int StepsOf(bool isSpiral) => isSpiral ? SpiralSteps : Steps;

        public static float StepAt(Cell foot, Cell head, bool isSpiral, float along, float progress)
        {
            if (isSpiral) return (progress - Landing) / (1f - 2f * Landing) * SpiralSteps;
            float way = head.Y > foot.Y ? 1f : -1f, length = Mathf.Abs(head.Y - foot.Y) - 1f;
            return (along - foot.Y - way * 0.5f) * way / length * Steps;
        }

        /// <summary>Le milieu du dessus d'une marche, là où se pose un pied ; au-delà, les paliers.</summary>
        public static Vector3 Tread(Cell foot, Cell head, bool isSpiral, int step)
        {
            float way = head.Y > foot.Y ? 1f : -1f;
            int count = StepsOf(isSpiral);
            float top = Mathf.Clamp(step + 1, 0, count) * Shapes.StoreyHeight / count;
            if (!isSpiral) return new Vector3(foot.X, top, foot.Y + way * (0.5f + (step + 0.5f) * (Mathf.Abs(head.Y - foot.Y) - 1f) / count));
            float angle = SpiralAngle(way, (step + 0.5f) / count), walk = SpiralRadius * 0.62f;
            return new Vector3(foot.X + walk * Mathf.Cos(angle), top, (foot.Y + head.Y) / 2f + walk * Mathf.Sin(angle));
        }

        static Vector3 Out(float angle) => new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        /// <summary>Une marche en part de tarte.</summary>
        static void Wedge(MeshBuilder builder, Material material, Vector3 center, Vector3 a, Vector3 b, Vector3 down)
        {
            builder.Face(material, center, b, b, a, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            builder.Face(material, center + down, a + down, b + down, b + down, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            builder.Face(material, a + down, a, b, b + down, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            builder.Face(material, center + down, center, a, a + down, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            builder.Face(material, b + down, b, center, center + down, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        }

        /// <summary>Une barre droite d'un point à un autre, dans n'importe quel sens.</summary>
        static void Beam(MeshBuilder builder, Material material, Vector3 from, Vector3 to, float thickness)
        {
            Vector3 along = (to - from) / 2f, center = (from + to) / 2f, direction = along.normalized;
            Vector3 right = Vector3.Cross(Mathf.Abs(direction.y) > 0.9f ? Vector3.forward : Vector3.up, direction).normalized * (thickness / 2f);
            Vector3 up = Vector3.Cross(direction, right).normalized * (thickness / 2f);
            builder.Quad(material, center + up, along, right);
            builder.Quad(material, center - up, right, along);
            builder.Quad(material, center + right, up, along);
            builder.Quad(material, center - right, along, up);
            builder.Quad(material, center + along, right, up);
            builder.Quad(material, center - along, up, right);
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
        /// <param name="withLift">Faux au niveau montré : sa cabine bouge, voir HomeLift.</param>
        public static void AddPassages(MeshBuilder builder, Shapes shapes, HouseGrid grid, int level, bool withLift = true)
        {
            foreach (KeyValuePair<Cell, Cell> link in grid.Links)
                if (link.Key.Level == level && link.Value.Level > level) AddStairs(builder, shapes, link.Key, link.Value, grid.StairStyle);
            foreach (Cell stop in grid.Lift)
                if (withLift && stop.Level == level) AddLift(builder, shapes, stop, grid.LiftStyle);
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
        public static void AddSlab(MeshBuilder builder, Shapes shapes, WallEdge edge, Color? color = null)
        {
            const float height = 0.24f, depth = 0.22f;
            var center = new Vector3(edge.X + (edge.Vertical ? 0.5f : 0f), Shapes.StoreyHeight - height / 2f, edge.Y + (edge.Vertical ? 0f : 0.5f));
            builder.Box(shapes.GetMaterial(color ?? Metal), center, edge.Vertical ? new Vector3(depth, height, 1.16f) : new Vector3(1.16f, height, depth));
        }

        /// <summary>L'ascenseur choisi (Finish.Lifts), portes ouvertes, face à -Y : pour un niveau que l'on ne fait qu'apercevoir.</summary>
        public static void AddLift(MeshBuilder builder, Shapes shapes, Cell stop, byte style = 0)
        {
            var foot = new Vector3(stop.X, 0f, stop.Y);
            AddLiftFrame(builder, shapes, foot, style);
            AddLiftCar(builder, shapes, foot, style);
        }

        static Material LiftMetal(Shapes shapes, byte style) => style == 4 ? shapes.GetMaterial(Gold) : style == 2 ? shapes.GetMaterial(Wood) : shapes.GetMaterial(new Color(0.74f, 0.77f, 0.8f));

        /// <summary>Ce qui ne bouge pas : la gaine, son encadrement et son voyant.</summary>
        public static void AddLiftFrame(MeshBuilder builder, Shapes shapes, Vector3 foot, byte style)
        {
            Material dark = shapes.GetMaterial(Metal), pane = shapes.GetMaterial(Pane), metal = LiftMetal(shapes, style), light = shapes.GetMaterial(new Color(1f, 0.72f, 0.25f));
            // Le fond de la gaine, quand la cabine est partie.
            builder.Box(shapes.GetMaterial(new Color(0.1f, 0.1f, 0.12f)), foot + Vector3.up * 0.007f, new Vector3(0.88f, 0.01f, 0.88f));
            if (style == 1)
            {
                foreach (float side in Sides) builder.Box(dark, foot + new Vector3(side * 0.2f, Shapes.StoreyHeight / 2f, 0.46f), new Vector3(0.07f, Shapes.StoreyHeight, 0.07f));
                foreach (float side in Sides) builder.Box(dark, foot + new Vector3(side * 0.47f, 0.5f, -0.5f), new Vector3(0.06f, 1f, 0.06f));
                builder.Box(light, foot + new Vector3(0.47f, 1.04f, -0.5f), new Vector3(0.09f, 0.09f, 0.09f));
                return;
            }
            if (style == 3)
            {
                // Un tube de verre, ouvert devant.
                const int sides = 14;
                for (int i = 0; i < sides; i++)
                {
                    float from = Mathf.PI * (-0.28f + 1.56f * i / sides), to = Mathf.PI * (-0.28f + 1.56f * (i + 1) / sides);
                    Vector3 a = foot + Out(from) * 0.48f, b = foot + Out(to) * 0.48f;
                    foreach (float height in new[] { 0.06f, DoorHeight + 0.14f, Shapes.StoreyHeight - 0.05f })
                        Beam(builder, metal, a + Vector3.up * height, b + Vector3.up * height, 0.06f);
                    if (i % 3 == 0) Beam(builder, metal, a, a + Vector3.up * Shapes.StoreyHeight, 0.03f);
                    if (i % 3 != 1) continue;
                    Beam(builder, pane, (a + b) / 2f, (a + b) / 2f + Vector3.up * Shapes.StoreyHeight, 0.05f);
                }
                return;
            }
            Material post = style == 2 ? shapes.GetMaterial(DarkWood) : dark;
            foreach (float side in Sides) builder.Box(post, foot + new Vector3(side * 0.47f, DoorHeight / 2f, -0.5f), new Vector3(0.1f, DoorHeight, 0.16f));
            builder.Box(post, foot + new Vector3(0f, DoorHeight + 0.09f, -0.5f), new Vector3(1.04f, 0.18f, 0.16f));
            builder.Box(light, foot + new Vector3(0f, DoorHeight + 0.09f, -0.59f), new Vector3(0.22f, 0.08f, 0.02f));
            builder.Box(light, foot + new Vector3(0.47f, 1.1f, -0.59f), new Vector3(0.05f, 0.09f, 0.02f));
        }

        /// <summary>La cabine : son plancher, son fond et ses mains courantes. Sans plafond, pour voir qui la prend.</summary>
        public static void AddLiftCar(MeshBuilder builder, Shapes shapes, Vector3 foot, byte style)
        {
            Material dark = shapes.GetMaterial(Metal), pane = shapes.GetMaterial(Pane), gold = shapes.GetMaterial(Gold), metal = LiftMetal(shapes, style);
            builder.Box(style == 4 ? shapes.GetMaterial(Color.white, "marbre") : dark, foot + Vector3.up * -0.01f, new Vector3(style == 3 ? 0.66f : 0.84f, 0.06f, style == 3 ? 0.66f : 0.84f));
            if (style == 1)
            {
                foreach (float side in Sides)
                {
                    builder.Box(metal, foot + new Vector3(side * 0.4f, 0.95f, 0f), new Vector3(0.05f, 0.05f, 0.8f));
                    builder.Box(pane, foot + new Vector3(side * 0.4f, 0.5f, 0f), new Vector3(0.02f, 0.86f, 0.78f));
                    builder.Box(metal, foot + new Vector3(side * 0.4f, 0.48f, -0.38f), new Vector3(0.05f, 0.92f, 0.05f));
                }
                return;
            }
            if (style == 3)
            {
                Beam(builder, metal, foot + new Vector3(-0.3f, 0.95f, 0.26f), foot + new Vector3(0.3f, 0.95f, 0.26f), 0.04f);
                foreach (float side in Sides) Beam(builder, metal, foot + new Vector3(side * 0.3f, 0f, 0.26f), foot + new Vector3(side * 0.3f, 0.95f, 0.26f), 0.03f);
                return;
            }
            builder.Box(metal, foot + new Vector3(0f, DoorHeight / 2f, 0.4f), new Vector3(0.84f, DoorHeight, 0.04f));
            foreach (float side in Sides) builder.Box(metal, foot + new Vector3(side * 0.4f, 0.5f, 0f), new Vector3(0.03f, 1f, 0.8f));
            if (style != 0) builder.Box(style == 2 ? shapes.GetMaterial(new Color(0.81f, 0.89f, 0.93f)) : pane, foot + new Vector3(0f, 1.35f, 0.375f), new Vector3(0.62f, 1.2f, 0.02f));
            foreach (float side in Sides) builder.Box(style == 0 ? dark : gold, foot + new Vector3(side * 0.37f, 0.95f, 0.02f), new Vector3(0.04f, 0.04f, 0.6f));
        }

        /// <summary>Un battant, large de 1 et posé à gauche de son bord extérieur : on l'étire pour fermer.</summary>
        public static void AddLiftDoor(MeshBuilder builder, Shapes shapes, byte style)
        {
            float height = style == 1 ? 0.95f : DoorHeight;
            Material panel = style == 1 || style == 3 ? shapes.GetMaterial(Pane) : LiftMetal(shapes, style);
            builder.Box(panel, new Vector3(0.5f, height / 2f, 0f), new Vector3(0.98f, height - 0.04f, 0.03f));
            // Le bord qui rejoint l'autre battant.
            builder.Box(shapes.GetMaterial(Metal), new Vector3(0.98f, height / 2f, 0f), new Vector3(0.05f, height - 0.02f, 0.045f));
        }

        /// <summary>Le bassin, sa plage, une échelle, des chaises longues et de l'ombre.</summary>
        /// <param name="isTight">Dans une cour : une margelle, sans plage ni chaises longues.</param>
        public static GameObject CreatePool(Transform parent, Shapes shapes, int width, int depth, bool isTight = false)
        {
            var root = new GameObject("Piscine");
            root.transform.SetParent(parent, false);
            float halfX = width / 2f, halfZ = depth / 2f;
            var builder = new MeshBuilder();
            builder.Floor(shapes.GetMaterial(Color.white, "carrelage"), -halfX - (isTight ? 0.48f : 1.4f), -halfZ - (isTight ? 0.48f : 1.2f), halfX + (isTight ? 0.48f : 2f), halfZ + (isTight ? 0.48f : 1.2f), 0.015f);
            builder.Floor(shapes.GetMaterial(Water, "eau"), -halfX, -halfZ, halfX, halfZ, 0.06f, 0.35f);
            Material pale = shapes.GetMaterial(Pale), metal = shapes.GetMaterial(new Color(0.8f, 0.82f, 0.85f));
            foreach (float side in new[] { -1f, 1f })
            {
                builder.Box(pale, new Vector3(0f, 0.06f, side * (halfZ - 0.1f)), new Vector3(width, 0.12f, 0.2f));
                builder.Box(pale, new Vector3(side * (halfX - 0.1f), 0.06f, 0f), new Vector3(0.2f, 0.12f, depth));
                builder.Box(metal, new Vector3(-halfX + 0.25f, 0.45f, side * 0.22f), new Vector3(0.05f, 0.8f, 0.05f));
                builder.Box(metal, new Vector3(-halfX + 0.05f, 0.85f, side * 0.22f), new Vector3(0.45f, 0.05f, 0.05f));
                if (!isTight) AddSunbed(builder, shapes, new Vector3(halfX + 1.05f, 0f, side * (halfZ - 1f)));
            }
            builder.Build(root.transform);
            if (isTight) return root;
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
