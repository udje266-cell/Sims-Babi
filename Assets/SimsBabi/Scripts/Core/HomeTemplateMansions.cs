using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Plans des maisons de luxe. Tous les niveaux gardent l'escalier et l'ascenseur au même endroit :
    /// on peut donc ajouter un étage ou un sous-sol sans toucher à ce qui est déjà construit.
    /// </summary>
    public static partial class HomeTemplate
    {
        const int StairX = 9, StairMinY = 7, StairMaxY = 9;

        /// <summary>Terrain vide de la bonne taille pour ce logement.</summary>
        internal static HouseGrid EmptyLot(HousingType type) => new HouseGrid(LotWidthOf(type), LotHeight);

        /// <summary>Une maison de luxe a un jardin plus large.</summary>
        public static int LotWidthOf(HousingType type) => Mansions.IsMansion(type) ? 24 : LotWidth;

        public static Cell StairFoot(int level) => new Cell(StairX, StairMinY - 1, level);
        public static Cell StairHead(int level) => new Cell(StairX, StairMaxY + 1, level);
        public static Cell LiftStop(int level) => new Cell(8, 11, level);

        public static IEnumerable<Cell> StairWell(int level)
        {
            for (int y = StairMinY; y <= StairMaxY; y++) yield return new Cell(StairX, y, level);
        }

        public static int LowestLevel(HomeParts parts) => Mansions.Has(parts, HomeParts.Basement) ? -1 : 0;
        public static int HighestLevel(HomeParts parts) => Mansions.Has(parts, HomeParts.SecondStorey) ? 2 : Mansions.Has(parts, HomeParts.Storey) ? 1 : 0;

        /// <summary>L'escalier et l'ascenseur, qui ne s'enregistrent pas avec les murs.</summary>
        internal static void AddPassages(HouseGrid grid, HomeParts parts)
        {
            for (int level = LowestLevel(parts); level < HighestLevel(parts); level++)
            {
                grid.Link(StairFoot(level), StairHead(level + 1));
                foreach (Cell step in StairWell(level)) grid.SetWell(step);
                foreach (Cell step in StairWell(level + 1)) grid.SetWell(step);
            }
            if (Mansions.Has(parts, HomeParts.Lift))
                for (int level = LowestLevel(parts); level <= HighestLevel(parts); level++) grid.AddLift(LiftStop(level));
        }

        /// <summary>Le bassin, à droite de la maison.</summary>
        internal static Furniture PoolOf(HomeParts part) => part == HomeParts.Pool
            ? new Furniture(FurnitureCatalog.Get("pool"), new Cell(18, 4), 0, true) : new Furniture(FurnitureCatalog.Get("small_pool"), new Cell(18, 5), 0, true);

        static void BuildMansion(World world, Fitting fitting)
        {
            HouseGrid grid = world.Grid;
            HomeParts parts = world.Parts;
            grid.LowestLevel = LowestLevel(parts);
            grid.HighestLevel = HighestLevel(parts);
            grid.Roof = 3;
            for (int level = grid.LowestLevel; level <= grid.HighestLevel; level++) BuildLevel(world, level);
            Door(world, Entrance.X, Entrance.Y, Entrance.X, Entrance.Y + 1, 0, 1);
            AddPassages(grid, parts);
            // La gaine de l'ascenseur : fermée partout, sauf la porte.
            foreach (Cell stop in grid.Lift) grid.SetWall(WallEdge.Between(stop, stop + new Cell(1, 0)), true);
            FinishFacade(grid);

            bool isFurnished = fitting == Fitting.Furnished || fitting == Fitting.Residence;
            for (int level = grid.LowestLevel; level <= grid.HighestLevel; level++)
            {
                PutBathroom(world, level);
                if (isFurnished) FurnishLevel(world, level, fitting == Fitting.Residence);
            }
            foreach (HomeParts pool in new[] { HomeParts.Pool, HomeParts.SmallPool })
                if (Mansions.Has(parts, pool))
                {
                    Furniture basin = PoolOf(pool);
                    Put(world, basin.Definition.Id, basin.Origin.X, basin.Origin.Y);
                }
        }

        /// <summary>Façade blanche ; de grandes baies sur la rue et le jardin, des fenêtres derrière. Rien au sous-sol.</summary>
        static void FinishFacade(HouseGrid grid)
        {
            const byte white = 1, bay = 2;
            foreach (WallEdge edge in new List<WallEdge>(grid.Walls))
            {
                bool isRoomA = grid.IsRoom(edge.SideA), isRoomB = grid.IsRoom(edge.SideB);
                WallLook look = grid.LookOf(edge);
                if (isRoomA == isRoomB || edge.Level < 0 || look.Kind == WallKind.Rail) continue;
                int rank = edge.Vertical ? edge.Y : edge.X;
                bool isFront = edge.Vertical ? isRoomA : isRoomB;
                if (look.Kind == WallKind.Plain && (isFront ? rank % 3 != 0 : rank % 3 == 1)) look = look.With(WallKind.Window, isFront ? bay : (byte)1);
                grid.SetWall(edge, new WallLook(look.Kind, look.Style, isRoomA ? (byte)0 : white, isRoomB ? (byte)0 : white));
            }
        }

        static void BuildLevel(World world, int level)
        {
            void Room(int minX, int minY, int maxX, int maxY) => HomeTemplate.Room(world, minX, minY, maxX, maxY, level);
            void Door(int x1, int y1, int x2, int y2, byte style = 0) => HomeTemplate.Door(world, x1, y1, x2, y2, level, style);
            void Open(int x1, int y1, int x2, int y2) => world.Grid.SetWall(WallEdge.Between(new Cell(x1, y1, level), new Cell(x2, y2, level)), false);
            switch (level)
            {
                case 0:
                    Room(2, 3, 9, 8);
                    Room(8, 9, 9, 11);
                    Room(2, 9, 5, 11);
                    Room(6, 9, 7, 11);
                    Room(10, 3, 15, 5);
                    Room(10, 6, 15, 8);
                    Room(10, 9, 15, 11);
                    Open(8, 8, 8, 9);
                    Open(9, 8, 9, 9);
                    Door(4, 8, 4, 9);
                    Door(7, 8, 7, 9);
                    Door(9, 4, 10, 4);
                    Door(9, 6, 10, 6);
                    Door(9, 11, 10, 11);
                    break;

                case 1:
                    Room(8, 3, 9, 11);
                    Room(2, 3, 7, 7);
                    Room(2, 8, 4, 11);
                    Room(5, 8, 7, 11);
                    Room(10, 3, 15, 7);
                    Room(10, 8, 15, 11);
                    Door(7, 5, 8, 5);
                    Door(3, 7, 3, 8);
                    Door(7, 10, 8, 10);
                    Door(9, 4, 10, 4);
                    Door(9, 11, 10, 11);
                    break;

                case 2:
                    Room(8, 3, 9, 11);
                    Room(2, 3, 7, 11);
                    Door(7, 5, 8, 5);
                    Door(7, 6, 8, 6);
                    Terrace(world, 10, 3, 15, 11, 2);
                    Door(9, 4, 10, 4, 2);
                    break;

                case -1:
                    Room(2, 3, 9, 11);
                    Room(10, 3, 15, 6);
                    Room(10, 7, 15, 11);
                    Door(9, 5, 10, 5);
                    Door(9, 11, 10, 11);
                    break;
            }
        }

        /// <summary>Sol dehors, entouré d'un garde-corps.</summary>
        static void Terrace(World world, int minX, int minY, int maxX, int maxY, int level)
        {
            var rail = new WallLook(WallKind.Rail, 0, 0, 0);
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++) world.Grid.SetFloor(new Cell(x, y, level), Finish.Deck);
                world.Grid.SetWall(new WallEdge(x, minY - 1, false, level), rail);
                world.Grid.SetWall(new WallEdge(x, maxY, false, level), rail);
            }
            for (int y = minY; y <= maxY; y++) world.Grid.SetWall(new WallEdge(maxX, y, true, level), rail);
        }

        static void PutBathroom(World world, int level)
        {
            if (level == 0) Bathroom(world, 7, 11, 6, 11);
            else if (level == 1) Bathroom(world, 6, 11, 5, 11, 1);
        }

        static void FurnishLevel(World world, int level, bool isIncluded)
        {
            void Add(string id, int x, int y, int rotation = 0) => Put(world, id, x, y, rotation, isIncluded, level);
            switch (level)
            {
                case 0:
                    Add("stove", 2, 11);
                    Add("fridge", 3, 11);
                    Add("table", 4, 11);
                    Add("tv", 2, 8);
                    Add("sofa", 2, 5, 2);
                    Add("table", 5, 5);
                    Add("fan", 6, 8);
                    Add("lamp", 2, 3, 2);
                    Add("plant", 8, 3, 2);
                    Add("bed", 15, 4);
                    Add("lamp", 10, 5);
                    Add("bed", 15, 7);
                    Add("plant", 10, 8);
                    Add("bigbed", 13, 10);
                    Add("lamp", 15, 11);
                    break;

                case 1:
                    Add("bigbed", 5, 6);
                    Add("tv", 5, 3, 2);
                    Add("lamp", 7, 7);
                    Add("plant", 2, 3, 2);
                    Add("desk", 2, 11);
                    Add("bed", 15, 6);
                    Add("desk", 12, 7);
                    Add("bed", 15, 10);
                    Add("lamp", 13, 11);
                    Add("plant", 8, 3, 2);
                    break;

                case 2:
                    Add("tv", 3, 11);
                    Add("sofa", 3, 8, 2);
                    Add("table", 3, 4);
                    Add("radio", 6, 11);
                    Add("lamp", 2, 11);
                    Add("plant", 7, 11);
                    Add("table", 12, 7);
                    Add("sofa", 12, 11);
                    Add("plant", 15, 3, 2);
                    Add("plant", 15, 11);
                    break;

                case -1:
                    Add("tv", 3, 11);
                    Add("sofa", 3, 8, 2);
                    Add("radio", 6, 11);
                    Add("lamp", 2, 11);
                    Add("table", 4, 4);
                    Add("desk", 12, 6);
                    Add("lamp", 14, 6);
                    Add("bed", 15, 10);
                    Add("plant", 11, 11);
                    break;
            }
        }
    }
}
