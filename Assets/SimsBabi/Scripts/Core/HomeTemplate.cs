using System;

namespace SimsBabi.Core
{
    /// <summary>Plans des logements : pièces, portes et équipement fourni par le propriétaire.</summary>
    public static class HomeTemplate
    {
        public const int LotWidth = 16;
        public const int LotHeight = 13;

        /// <summary>Case où l'on arrive, devant la porte d'entrée.</summary>
        public static readonly Cell Entrance = new Cell(5, 2);

        internal static void Build(World world, HousingType type)
        {
            switch (type)
            {
                case HousingType.Studio:
                    Room(world, 3, 3, 7, 7);
                    Room(world, 8, 5, 9, 7);
                    Door(world, 7, 5, 8, 5);
                    Bathroom(world, 9, 7, 8, 7);
                    Put(world, "bed", 3, 6);
                    Put(world, "stove", 7, 7);
                    break;

                case HousingType.TwoRooms:
                    Room(world, 3, 3, 7, 7);
                    Room(world, 8, 3, 11, 6);
                    Room(world, 8, 7, 9, 8);
                    Door(world, 7, 4, 8, 4);
                    Door(world, 7, 7, 8, 7);
                    Bathroom(world, 9, 8, 8, 8);
                    Put(world, "bed", 11, 5);
                    Put(world, "stove", 3, 7);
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
                    Put(world, "bed", 11, 4);
                    Put(world, "bed", 11, 7);
                    Put(world, "stove", 2, 10);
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
                    Put(world, "bigbed", 12, 10);
                    Put(world, "bed", 13, 4);
                    Put(world, "bed", 13, 7);
                    Put(world, "stove", 2, 11);
                    break;

                default: throw new ArgumentOutOfRangeException(nameof(type));
            }
            Door(world, Entrance.X, Entrance.Y, Entrance.X, Entrance.Y + 1);
        }

        static void Room(World world, int minX, int minY, int maxX, int maxY)
        {
            for (int x = minX; x <= maxX; x++)
            {
                world.Grid.SetWall(new WallEdge(x, minY - 1, false), true);
                world.Grid.SetWall(new WallEdge(x, maxY, false), true);
                for (int y = minY; y <= maxY; y++) world.Grid.SetIndoor(new Cell(x, y));
            }
            for (int y = minY; y <= maxY; y++)
            {
                world.Grid.SetWall(new WallEdge(minX - 1, y, true), true);
                world.Grid.SetWall(new WallEdge(maxX, y, true), true);
            }
        }

        static void Door(World world, int x1, int y1, int x2, int y2) =>
            world.Grid.SetWall(WallEdge.Between(new Cell(x1, y1), new Cell(x2, y2)), false);

        static void Bathroom(World world, int toiletX, int toiletY, int showerX, int showerY)
        {
            Put(world, "toilet", toiletX, toiletY);
            Put(world, "shower", showerX, showerY);
        }

        static void Put(World world, string id, int x, int y) =>
            world.Place(FurnitureCatalog.Get(id), new Cell(x, y), 0, true);
    }
}
