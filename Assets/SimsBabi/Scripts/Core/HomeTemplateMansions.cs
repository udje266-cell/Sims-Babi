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
        internal static void AddPassages(HouseGrid grid, HomeParts parts, HousingType type = HousingType.Triplex)
        {
            for (int level = LowestLevel(parts); level < HighestLevel(parts); level++)
            {
                grid.Link(StairFoot(type, level), StairHead(type, level + 1));
                foreach (Cell step in StairWell(type, level)) grid.SetWell(step);
                foreach (Cell step in StairWell(type, level + 1)) grid.SetWell(step);
            }
            if (Mansions.Has(parts, HomeParts.Lift))
                for (int level = LowestLevel(parts); level <= HighestLevel(parts); level++) grid.AddLift(LiftStop(type, level));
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
            HomeStyle style = HomeStyle.Of(world);
            grid.Roof = style.Roof;
            grid.StairStyle = style.Stairs;
            grid.LiftStyle = style.Lift;
            if (HomePlan.Of(world.Housing) is HomePlan plan)
            {
                BuildPlan(world, plan, fitting);
                return;
            }
            for (int level = grid.LowestLevel; level <= grid.HighestLevel; level++) BuildLevel(world, level);
            Door(world, Entrance.X, Entrance.Y, Entrance.X, Entrance.Y + 1, 0, 1);
            AddPassages(grid, parts);
            // La gaine de l'ascenseur : fermée partout, sauf la porte.
            foreach (Cell stop in grid.Lift) grid.SetWall(WallEdge.Between(stop, stop + new Cell(1, 0)), true);
            FinishFacade(grid, style.Outside);

            bool isFurnished = fitting == Fitting.Furnished || fitting == Fitting.Residence;
            for (int level = grid.LowestLevel; level <= grid.HighestLevel; level++)
            {
                PutBathroom(world, level);
                if (isFurnished) FurnishLevel(world, level, fitting == Fitting.Residence);
            }
            // Louée par un joueur : un lit et de quoi cuisiner, comme dans toute location.
            if (fitting == Fitting.Rental)
            {
                Put(world, style.Pick(world, "king_bed", 0, out int shade), 13, 7, 0, true, 0, shade);
                Put(world, style.Pick(world, "pro_range", 0, out shade), 5, 9, 1, true, 0, shade);
            }
            foreach (HomeParts pool in new[] { HomeParts.Pool, HomeParts.SmallPool })
                if (Mansions.Has(parts, pool))
                {
                    Furniture basin = PoolOf(pool);
                    Put(world, basin.Definition.Id, basin.Origin.X, basin.Origin.Y);
                }
        }

        /// <summary>Blanc dedans, la couleur du style dehors ; de grandes baies sur la rue et le jardin, des fenêtres derrière. Rien au sous-sol.</summary>
        static void FinishFacade(HouseGrid grid, byte outside, int bays = 3)
        {
            const byte white = 1, bay = 2;
            foreach (WallEdge edge in new List<WallEdge>(grid.Walls))
                if (grid.LookOf(edge).Kind != WallKind.Rail) grid.SetWall(edge, new WallLook(grid.LookOf(edge).Kind, grid.LookOf(edge).Style, white, white));
            foreach (WallEdge edge in new List<WallEdge>(grid.Walls))
            {
                bool isRoomA = grid.IsRoom(edge.SideA), isRoomB = grid.IsRoom(edge.SideB);
                WallLook look = grid.LookOf(edge);
                if (isRoomA == isRoomB || edge.Level < 0 || look.Kind == WallKind.Rail) continue;
                int rank = edge.Vertical ? edge.Y : edge.X;
                bool isFront = edge.Vertical ? isRoomA : isRoomB;
                if (look.Kind == WallKind.Plain && (isFront ? bays == 1 || rank % bays != 0 : bays == 1 || rank % bays == 1)) look = look.With(WallKind.Window, isFront ? bay : (byte)1);
                grid.SetWall(edge, new WallLook(look.Kind, look.Style, isRoomA ? white : outside, isRoomA ? outside : white));
            }
        }

        static void BuildLevel(World world, int level)
        {
            HomeStyle style = HomeStyle.Of(world);
            void Room(int minX, int minY, int maxX, int maxY, byte floor = Finish.Marble)
            {
                floor = floor == Finish.Marble ? style.Main : floor == Finish.Parquet ? style.Bedroom : style.Wet;
                HomeTemplate.Room(world, minX, minY, maxX, maxY, level);
                for (int x = minX; x <= maxX; x++)
                    for (int y = minY; y <= maxY; y++) world.Grid.SetFloor(new Cell(x, y, level), floor);
            }
            void Door(int x1, int y1, int x2, int y2, byte style = 0) => HomeTemplate.Door(world, x1, y1, x2, y2, level, style);
            void Open(int x1, int y1, int x2, int y2) => world.Grid.SetWall(WallEdge.Between(new Cell(x1, y1, level), new Cell(x2, y2, level)), false);
            switch (level)
            {
                // Séjour ouvert sur la cuisine et la salle à manger, deux suites.
                case 0:
                    Room(2, 3, 9, 8);
                    Room(8, 9, 9, 11);
                    Room(2, 9, 5, 11, Finish.Granito);
                    Room(6, 9, 7, 11, Finish.Granito);
                    Room(10, 3, 15, 5);
                    Room(10, 6, 15, 8, Finish.Parquet);
                    Room(10, 9, 15, 11, Finish.Parquet);
                    Open(8, 8, 8, 9);
                    Open(9, 8, 9, 9);
                    Open(2, 8, 2, 9);
                    Open(3, 8, 3, 9);
                    for (int y = 3; y <= 5; y++) Open(9, y, 10, y);
                    Door(7, 8, 7, 9);
                    Door(9, 6, 10, 6);
                    Door(9, 10, 10, 10);
                    break;

                case 1:
                    Room(8, 3, 9, 11);
                    Room(2, 3, 7, 7, Finish.Parquet);
                    Room(2, 8, 4, 11, Finish.Parquet);
                    Room(5, 8, 7, 11, Finish.Granito);
                    Room(10, 3, 15, 7, Finish.Parquet);
                    Room(10, 8, 15, 11, Finish.Parquet);
                    Door(7, 5, 8, 5);
                    Door(2, 7, 2, 8);
                    Door(7, 10, 8, 10);
                    Door(9, 4, 10, 4);
                    Door(9, 11, 10, 11);
                    break;

                case 2:
                    Room(8, 3, 9, 11);
                    Room(2, 3, 7, 11, Finish.Parquet);
                    Door(7, 5, 8, 5);
                    Door(7, 6, 8, 6);
                    Terrace(world, 10, 3, 15, 11, 2);
                    Door(9, 4, 10, 4, 2);
                    break;

                case -1:
                    Room(2, 3, 9, 11, Finish.Parquet);
                    Room(10, 3, 15, 6, Finish.Granito);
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

        /// <summary>Fournie avec la maison, même vide.</summary>
        static void PutBathroom(World world, int level)
        {
            void Add(string id, int x, int y, int rotation = 0) => Put(world, id, x, y, rotation, true, level);
            if (level == 0)
            {
                Add("rain_shower", 7, 11);
                Add("smart_toilet", 6, 9, 3);
                Add("double_basin", 6, 10, 3);
            }
            else if (level == 1)
            {
                Add("island_bath", 5, 11);
                Add("rain_shower", 7, 11);
                Add("smart_toilet", 5, 8, 3);
                Add("double_basin", 5, 9, 3);
            }
        }

        static void FurnishLevel(World world, int level, bool isIncluded)
        {
            HomeStyle style = HomeStyle.Of(world);
            void Add(string id, int x, int y, int rotation = 0)
            {
                FurnitureDefinition definition = style.Pick(world, id, level, out int shade);
                Put(world, definition, x, y, rotation, isIncluded, level, shade);
            }
            void Art(int minX, int minY, int maxX, int maxY, string[] ids) => Hang(world, level, minX, minY, maxX, maxY, isIncluded, ids);
            switch (level)
            {
                case 0:
                    // Séjour
                    if (style.IsSideways)
                    {
                        // L'écran contre le mur de gauche, le canapé en face.
                        Add("giant_tv", 2, 5, 3);
                        Add("leather_sofa", 6, 5, 1);
                        Add("big_rug", 4, 5, 1);
                        Add("marble_table", 4, 5, 3);
                        Add("lounge_chair", 3, 3, 2);
                        Add("arc_lamp", 8, 3, 2);
                        Add("library", 5, 8);
                        Add("sculpture", 4, 8);
                        Add("big_plant", 2, 3, 2);
                        Add("big_plant", 9, 3, 2);
                    }
                    else
                    {
                        Add("giant_tv", 4, 8);
                        Add("leather_sofa", 4, 4, 2);
                        Add("big_rug", 4, 6);
                        Add("marble_table", 4, 6, 2);
                        Add("lounge_chair", 7, 5, 2);
                        Add("arc_lamp", 7, 4);
                        Add("library", 2, 4, 3);
                        Add("big_plant", 2, 3, 3);
                        Add("sculpture", 9, 3, 2);
                    }
                    // Cuisine
                    Add("fitted_kitchen", 2, 11);
                    Add("smart_fridge", 5, 11);
                    Add("pro_range", 5, 9, 1);
                    // Salle à manger
                    Add("dining_table", 13, 4);
                    Add("aquarium", 10, 5);
                    Add("big_plant", 15, 3, 1);
                    Add("tower_ac", 12, 5);
                    // Suites
                    Add("king_bed", 13, 7);
                    Add("soft_rug", 13, 6);
                    Add("dressing", 10, 8);
                    Add("vanity", 15, 6, 1);
                    Add("king_bed", 13, 10);
                    Add("soft_rug", 13, 9);
                    Add("dressing", 10, 11);
                    Add("vanity", 15, 9, 1);
                    // Jardin
                    Add("garden_lounge", 18, 1);
                    Add("summer_kitchen", 18, 11);
                    // Aux murs et au plafond
                    Add(style.Ceiling, 14, 4);
                    Art(2, 3, 9, 11, style.LivingArt);
                    Art(10, 6, 15, 8, style.BedroomArt);
                    Art(10, 9, 15, 11, style.GuestArt);
                    break;

                case 1:
                    // Suite parentale et son dressing
                    Add("king_bed", 4, 6);
                    Add("soft_rug", 4, 5);
                    Add("vanity", 7, 7);
                    Add("lounge_chair", 3, 3, 2);
                    Add("arc_lamp", 4, 3, 2);
                    Add("lounge_chair", 5, 3, 2);
                    Add("big_plant", 2, 3, 2);
                    Add("tower_ac", 7, 3, 1);
                    Add("dressing", 2, 11);
                    Add("vanity", 4, 9, 1);
                    // Palier
                    Add("sculpture", 8, 3, 2);
                    Add("big_plant", 9, 3, 2);
                    // Chambre bureau
                    Add("king_bed", 13, 6);
                    Add("soft_rug", 13, 5);
                    Add("dressing", 10, 7);
                    Add("pro_desk", 15, 3, 1);
                    Add("tower_ac", 15, 5, 1);
                    // Chambre d'amis
                    Add("king_bed", 13, 10);
                    Add("soft_rug", 13, 9);
                    Add("library", 11, 11);
                    Add("vanity", 15, 8, 1);
                    Add("big_plant", 10, 8, 2);
                    Art(8, 3, 9, 11, style.LandingArt);
                    Art(2, 3, 7, 7, style.BedroomArt);
                    Art(10, 3, 15, 7, style.GuestArt);
                    break;

                case 2:
                    // Grand salon
                    Add("giant_tv", 3, 11);
                    Add("leather_sofa", 3, 7, 2);
                    Add("big_rug", 3, 9);
                    Add("marble_table", 3, 9, 2);
                    Add("hifi", 6, 11);
                    Add("lounge_chair", 7, 9, 1);
                    Add("arc_lamp", 2, 7);
                    Add("tower_ac", 2, 11);
                    Add("grand_piano", 3, 4, 3);
                    Add("soft_rug", 3, 4);
                    Add("big_plant", 7, 3, 2);
                    Add("sculpture", 2, 3, 2);
                    // Toit-terrasse
                    Add("jacuzzi", 14, 10);
                    Add("summer_kitchen", 10, 11);
                    Add("garden_lounge", 11, 7);
                    Add("sun_lounger", 15, 4);
                    Add("sun_lounger", 13, 4);
                    Add("big_plant", 11, 3, 2);
                    Add("big_plant", 15, 8);
                    Add(style.Ceiling, 4, 9);
                    Art(2, 3, 7, 11, style.LivingArt);
                    break;

                case -1:
                    // Cinéma et jeux
                    Add("giant_tv", 3, 11);
                    Add("leather_sofa", 3, 8, 2);
                    Add("big_rug", 3, 10);
                    Add("hifi", 6, 11);
                    Add("lounge_chair", 7, 9, 1);
                    Add("arc_lamp", 2, 8);
                    Add("pool_table", 4, 4);
                    Add("aquarium", 2, 4, 3);
                    Add("tower_ac", 9, 3, 1);
                    // Salle de sport
                    Add("home_gym", 10, 6);
                    Add("treadmill", 13, 5);
                    Add("treadmill", 15, 5);
                    Add("tower_ac", 12, 6);
                    Add("big_plant", 15, 3, 1);
                    // Spa et chambre
                    Add("king_bed", 13, 10);
                    Add("jacuzzi", 14, 7, 1);
                    Add("library", 11, 11);
                    Add("big_plant", 10, 7, 2);
                    Art(2, 3, 9, 11, new[] { "framed_jersey", "neon_sign", "wood_panel" });
                    Art(10, 7, 15, 11, style.BedroomArt);
                    break;
            }
        }
    }
}
