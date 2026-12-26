using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Plans des logements : pièces, portes et équipement fourni par le propriétaire.</summary>
    public static partial class HomeTemplate
    {
        public const int LotWidth = 16;
        public const int LotHeight = 13;

        /// <summary>Case où l'on arrive, devant la porte d'entrée.</summary>
        public static readonly Cell Entrance = new Cell(5, 2);

        internal static void Build(World world, HousingType type, Fitting fitting)
        {
            if (Mansions.IsMansion(type))
            {
                BuildMansion(world, fitting);
                return;
            }
            // Le lit et le réchaud ne sont fournis qu'avec un bail ou un logement meublé.
            void Base(string id, int x, int y)
            {
                if (fitting != Fitting.Empty) Put(world, id, x, y, 0, fitting != Fitting.Furnished);
            }
            switch (type)
            {
                case HousingType.Studio:
                    Room(world, 3, 3, 7, 7);
                    Room(world, 8, 5, 9, 7);
                    Door(world, 7, 5, 8, 5);
                    Bathroom(world, 9, 7, 8, 7);
                    Base("bed", 3, 6);
                    Base("stove", 7, 7);
                    break;

                case HousingType.TwoRooms:
                    Room(world, 3, 3, 7, 7);
                    Room(world, 8, 3, 11, 6);
                    Room(world, 8, 7, 9, 8);
                    Door(world, 7, 4, 8, 4);
                    Door(world, 7, 7, 8, 7);
                    Bathroom(world, 9, 8, 8, 8);
                    Base("bed", 11, 5);
                    Base("stove", 3, 7);
                    break;

                case HousingType.ThreeRooms:
                    Room(world, 2, 3, 7, 8);
                    Room(world, 2, 9, 5, 10);
                    Room(world, 6, 9, 7, 10);
                    Room(world, 8, 3, 11, 5);
                    Room(world, 8, 6, 11, 8);
                    Door(world, 4, 8, 4, 9);
                    Door(world, 6, 8, 6, 9);
                    Door(world, 7, 4, 8, 4);
                    Door(world, 7, 7, 8, 7);
                    Bathroom(world, 7, 10, 6, 10);
                    Base("bed", 11, 4);
                    Base("bed", 11, 7);
                    Base("stove", 2, 10);
                    break;

                case HousingType.Villa:
                    Room(world, 2, 3, 8, 8);
                    Room(world, 2, 9, 5, 11);
                    Room(world, 6, 9, 7, 11);
                    Room(world, 8, 9, 8, 11);
                    Room(world, 9, 3, 13, 5);
                    Room(world, 9, 6, 13, 8);
                    Room(world, 9, 9, 13, 11);
                    Door(world, 4, 8, 4, 9);
                    Door(world, 7, 8, 7, 9);
                    Door(world, 8, 8, 8, 9);
                    Door(world, 8, 10, 9, 10);
                    Door(world, 8, 4, 9, 4);
                    Door(world, 8, 7, 9, 7);
                    Bathroom(world, 7, 11, 6, 11);
                    Base("bigbed", 12, 10);
                    Base("bed", 13, 4);
                    Base("bed", 13, 7);
                    Base("stove", 2, 11);
                    break;

                default: throw new ArgumentOutOfRangeException(nameof(type));
            }
            Door(world, Entrance.X, Entrance.Y, Entrance.X, Entrance.Y + 1, 0, 1);
            AddWindows(world.Grid);
            if (fitting == Fitting.Furnished || fitting == Fitting.Residence) Furnish(world, type, fitting == Fitting.Residence);
        }

        /// <summary>Le reste des meubles d'un logement vendu meublé ou d'une résidence.</summary>
        static void Furnish(World world, HousingType type, bool isIncluded)
        {
            void Add(string id, int x, int y, int rotation = 0) => Put(world, id, x, y, rotation, isIncluded);
            switch (type)
            {
                case HousingType.Studio:
                    Add("fridge", 6, 7);
                    Add("tv", 4, 7);
                    Add("sofa", 4, 5, 2);
                    Add("table", 3, 3, 2);
                    Add("plant", 7, 3, 2);
                    break;

                case HousingType.TwoRooms:
                    Add("fridge", 4, 7);
                    Add("tv", 5, 7);
                    Add("sofa", 5, 5, 2);
                    Add("table", 3, 3, 2);
                    Add("fan", 3, 5);
                    Add("desk", 8, 6);
                    Add("lamp", 10, 3, 2);
                    Add("plant", 7, 3, 2);
                    break;

                case HousingType.ThreeRooms:
                    Add("fridge", 3, 10);
                    Add("table", 4, 10);
                    Add("tv", 2, 8);
                    Add("sofa", 2, 5, 2);
                    Add("fan", 5, 6);
                    Add("plant", 7, 8);
                    Add("lamp", 7, 3, 2);
                    Add("desk", 9, 5);
                    Add("lamp", 8, 8);
                    break;

                case HousingType.Villa:
                    Add("fridge", 3, 11);
                    Add("table", 4, 11);
                    Add("tv", 2, 8);
                    Add("sofa", 2, 5, 2);
                    Add("table", 6, 5);
                    Add("fan", 5, 8);
                    Add("plant", 8, 3, 2);
                    Add("lamp", 2, 3, 2);
                    Add("desk", 10, 11);
                    Add("lamp", 9, 8);
                    Add("plant", 9, 3, 2);
                    break;
            }
        }

        static void Room(World world, int minX, int minY, int maxX, int maxY, int level = 0)
        {
            for (int x = minX; x <= maxX; x++)
                for (int y = minY; y <= maxY; y++) world.Grid.SetFloor(new Cell(x, y, level), 0);
            for (int x = minX; x <= maxX; x++)
            {
                world.Grid.SetWall(new WallEdge(x, minY - 1, false, level), true);
                world.Grid.SetWall(new WallEdge(x, maxY, false, level), true);
            }
            for (int y = minY; y <= maxY; y++)
            {
                world.Grid.SetWall(new WallEdge(minX - 1, y, true, level), true);
                world.Grid.SetWall(new WallEdge(maxX, y, true, level), true);
            }
        }

        static void Door(World world, int x1, int y1, int x2, int y2, int level = 0, byte style = 0) =>
            world.Grid.SetWall(WallEdge.Between(new Cell(x1, y1, level), new Cell(x2, y2, level)), new WallLook(WallKind.Door, style, 0, 0));

        /// <summary>Une fenêtre tous les trois mètres sur les murs du dehors.</summary>
        static void AddWindows(HouseGrid grid)
        {
            foreach (WallEdge edge in new List<WallEdge>(grid.Walls))
                if (!grid.IsDoor(edge) && grid.IsIndoor(edge.SideA) != grid.IsIndoor(edge.SideB) && (edge.Vertical ? edge.Y : edge.X) % 3 == 1)
                    grid.SetWall(edge, new WallLook(WallKind.Window, 0, 0, 0));
        }

        static void Bathroom(World world, int toiletX, int toiletY, int showerX, int showerY, int level = 0)
        {
            Put(world, "toilet", toiletX, toiletY, 0, true, level);
            Put(world, "shower", showerX, showerY, 0, true, level);
        }

        static void Put(World world, string id, int x, int y, int rotation = 0, bool isIncluded = true, int level = 0) =>
            Put(world, FurnitureCatalog.Get(id), x, y, rotation, isIncluded, level, ShadeOf(world, id));

        static void Put(World world, FurnitureDefinition definition, int x, int y, int rotation, bool isIncluded, int level, int shade) =>
            world.Place(definition, new Cell(x, y, level), rotation, isIncluded, shade);

        /// <summary>D'une commune à l'autre, les canapés, les lits et les tables n'ont pas la même couleur.</summary>
        static int ShadeOf(World world, string id)
        {
            if (world.Commune == null || Mansions.IsMansion(world.Housing)) return 0;
            int count = FurnitureCatalog.Get(id).Shades.Count;
            for (int i = 0; count > 0 && i < Abidjan.City.Communes.Count; i++)
                if (Abidjan.City.Communes[i] == world.Commune) return (i + (int)world.Housing) % count;
            return 0;
        }
    }
}
