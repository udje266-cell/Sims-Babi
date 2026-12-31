using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Le plan complet d'une maison de luxe qui ne ressemble à aucune autre : ses pièces, ses portes, son escalier, son bassin et tous ses meubles.
    /// Les programmes viennent de vraies villas et de vrais plans (sources dans Docs/PRIX_MAISONS.md), redessinés pour le terrain du jeu sans en copier aucun.
    /// Chaque niveau se lit comme sur le papier : le fond du terrain en haut, la rue en bas, une lettre par pièce et un point pour le jardin.
    /// </summary>
    sealed class HomePlan
    {
        /// <summary>« Villa Patio »… et ce qui la distingue, en quelques mots.</summary>
        public string Name, Description;
        public HousingType Type;

        /// <summary>Rang dans HomeStyle.All.</summary>
        public int Style;

        /// <summary>Ce qu'elle a en arrivant, et ce que son plan permet d'ajouter.</summary>
        public HomeParts Parts, Options;

        /// <summary>Le pied de l'escalier ; il monte vers le fond et arrive quatre cases plus loin, au même endroit à chaque étage.</summary>
        public Cell Stair, Lift, Pool;

        /// <summary>Une fenêtre toutes les tant de cases, au lieu du rythme des autres maisons.</summary>
        public int Bays = 3;

        /// <summary>Pièces sans mur entre elles : « SH » ouvre le séjour sur l'entrée.</summary>
        public string Open = "";

        /// <summary>Du sous-sol au dernier étage.</summary>
        public HomeFloor Basement, Ground, First, Second;

        public HomeFloor At(int level) => level < 0 ? Basement : level == 0 ? Ground : level == 1 ? First : Second;

        static HomePlan[] all;
        public static IReadOnlyList<HomePlan> All => all ?? (all = Draw());

        /// <summary>null pour les logements ordinaires et les maisons du plan commun.</summary>
        public static HomePlan Of(HousingType type) => type > HousingType.TriplexPool && (int)type < Housing.TotalCount ? All[type - HousingType.TriplexPool - 1] : null;

        /// <summary>Une salle d'eau, un dressing, une buanderie ou un couloir ne comptent pas comme des pièces.</summary>
        const string Extras = "HhBbvqWX~.";
        const string Wet = "BbvqXKZ", Soft = "PCDEFTOWA";

        public int Area(HomeParts parts) => Count(parts, false);
        public int Rooms(HomeParts parts) => Count(parts, true);

        int Count(HomeParts parts, bool isRooms)
        {
            int area = 0, rooms = 0;
            for (int level = HomeTemplate.LowestLevel(parts); level <= HomeTemplate.HighestLevel(parts); level++)
            {
                var seen = new HashSet<char>();
                foreach (string row in At(level).Rows)
                    foreach (char room in row)
                    {
                        if (room == '.' || room == '~') continue;
                        area++;
                        if (seen.Add(room) && Extras.IndexOf(room) < 0) rooms++;
                    }
            }
            return isRooms ? rooms : area;
        }

        public bool AreOpen(char a, char b)
        {
            for (int i = 0; i + 1 < Open.Length; i += 3)
                if (Open[i] == a && Open[i + 1] == b || Open[i] == b && Open[i + 1] == a) return true;
            return false;
        }

        public static byte FloorOf(char room, HomeStyle style) => room == '~' ? Finish.Deck : Wet.IndexOf(room) >= 0 ? style.Wet : Soft.IndexOf(room) >= 0 ? style.Bedroom : style.Main;

        // ---------------------------------------------------------------- Les neuf plans

        static HomePlan[] Draw() => new[]
        {
            // En U autour du bassin, tout de plain-pied : le jour au fond, la nuit à droite.
            new HomePlan
            {
                Name = "Villa Patio", Description = "En U autour de sa piscine", Type = HousingType.VillaPatio, Style = 5, Parts = HomeParts.Pool, Pool = new Cell(9, 1), Bays = 4, Open = "SM MK SH MH",
                Ground = new HomeFloor("2,8> 3,4> 2,9^ 11,8^2 14,8^2 15,9> 16,10> 21,10> 16,8> 16,4> 18,7> 18,6v 7,6>2",
                    "KKKKMMMMSSSSSSSShPPPPPBB",
                    "KKKKMMMMSSSSSSSShPPPPPBB",
                    "KKKKMMMMSSSSSSSShPPPPPBB",
                    "XXXHHHHHSSSSSSSShCCCCCCC",
                    "bbbHHHHH........hvvCCCCC",
                    "bbbHHHHH........hvvCCCCC",
                    "OOOOHHHH........hvvDDDDD",
                    "OOOOHHHH........hDDDDDDD",
                    "OOOOHHHH........hDDDDDDD",
                    "OOOOHHHH........hDDDDDDD")
            },
            // Quatre pavillons séparés : on passe de l'un à l'autre par le jardin.
            new HomePlan
            {
                Name = "Villa des Pavillons", Description = "Quatre pavillons dans un jardin", Type = HousingType.VillaPavilions, Style = 6, Parts = HomeParts.Pool, Pool = new Cell(17, 1), Bays = 2, Open = "SM MK",
                Ground = new HomeFloor("5,2^1 8,7^2 13,6>2 4,11> 3,8^1 12,9> 14,8^1 21,8^1 20,9>",
                    "PPPPPBB...CCCCCC..DDDDDD",
                    "PPPPPBB...CCCCCC..DDDDDD",
                    "PPPPPBB...vvvCCC..qqqDDD",
                    "PPPPPBB...vvvCCC..qqqDDD",
                    "........................",
                    "..SSSSSSMMMMMM..........",
                    "..SSSSSSMMMMMM..........",
                    "..SSSSSSMMMMMM..........",
                    "..SSSSSSKKKKKK..........",
                    "..SSSSSSKKKKKK..........")
            },
            // En L, avec un grand toit-terrasse au-dessus de la salle à manger.
            new HomePlan
            {
                Name = "Duplex L'Équerre", Description = "En L, toit-terrasse à l'étage", Type = HousingType.DuplexCorner, Style = 7, Parts = HomeParts.Storey | HomeParts.Pool, Options = HomeParts.Lift,
                Stair = new Cell(8, 4), Lift = new Cell(6, 12), Pool = new Cell(12, 1), Bays = 3, Open = "SH HM HO",
                Ground = new HomeFloor("5,11> 2,9^ 5,8> 13,11> 16,9> 11,7^2",
                    "KKKKKKHHHMMMMMCCCCCC",
                    "KKKKKKHHHMMMMMCCCCCC",
                    "KKKKKKHHHMMMMMCCCCCC",
                    "XXXbbbHHHMMMMMvvvCCC",
                    "XXXbbbHHHMMMMMvvvCCC",
                    "SSSSSSHHH",
                    "SSSSSSHHH",
                    "SSSSSSHHH",
                    "SSSSSSHHH",
                    "SSSSSSHHH"),
                First = new HomeFloor("5,11> 1,9^ 4,9^ 5,6> 11,8^ 13,8>2 2,4>",
                    "PPPPPPHHHDDDDD~~~~~~",
                    "PPPPPPHHHDDDDD~~~~~~",
                    "PPPPPPHHHDDDDD~~~~~~",
                    "WWWBBBHHHDDDDD~~~~~~",
                    "WWWBBBHHHHHHHH~~~~~~",
                    "CCCCCCHHH",
                    "CCCCCCHHH",
                    "CCCCCCHHH",
                    "qqqOOOHHH",
                    "qqqOOOHHH")
            },
            // L'étage déborde de huit mètres sur des poteaux ; le bassin est à moitié dessous.
            new HomePlan
            {
                Name = "Duplex Pilotis", Description = "L'étage flotte sur la piscine", Type = HousingType.DuplexStilts, Style = 8, Parts = HomeParts.Storey | HomeParts.Pool | HomeParts.Basement, Options = HomeParts.Lift,
                Stair = new Cell(8, 4), Lift = new Cell(7, 12), Pool = new Cell(16, 1), Bays = 5, Open = "SH HM SM",
                Ground = new HomeFloor("6,11> 2,9^ 6,8> 6,6> 13,6>2",
                    "..KKKKKHHMMMMM",
                    "..KKKKKHHMMMMM",
                    "..KKKKKHHMMMMM",
                    "..XXbbbHHMMMMM",
                    "..XXbbbHHSSSSS",
                    "..OOOOOHHSSSSS",
                    "..OOOOOHHSSSSS",
                    "..OOOOOHHSSSSS",
                    "..HHHHHHHSSSSS",
                    "..HHHHHHHSSSSS"),
                First = new HomeFloor("6,11> 4,9^ 6,5> 8,10> 14,8^ 17,8^ 11,7^ 17,7^2",
                    "..PPPPPHHCCCCCvvDDDDDD",
                    "..PPPPPHHCCCCCvvDDDDDD",
                    "..PPPPPHHCCCCCvvDDDDDD",
                    "..BBBBBHHCCCCCvvDDDDDD",
                    "..BBBBBHHHHHHHHHHHHHHH",
                    "..NNNNNHHEEEEE~~~~~~~~",
                    "..NNNNNHHEEEEE~~~~~~~~",
                    "..NNNNNHHEEEEE~~~~~~~~",
                    "..NNNNNHHEEEEE",
                    "..NNNNNHHEEEEE"),
                Basement = new HomeFloor("6,10> 6,4> 8,10> 8,4>",
                    "..YYYYYHHGGGGG",
                    "..YYYYYHHGGGGG",
                    "..YYYYYHHGGGGG",
                    "..YYYYYHHGGGGG",
                    "..YYYYYHHGGGGG",
                    "..TTTTTHHZZZZZ",
                    "..TTTTTHHZZZZZ",
                    "..TTTTTHHZZZZZ",
                    "..TTTTTHHZZZZZ",
                    "..TTTTTHHZZZZZ")
            },
            // Une tour étroite et haute, l'ascenseur au milieu, la terrasse tout en haut.
            new HomePlan
            {
                Name = "Triplex La Vigie", Description = "Une tour et sa terrasse au sommet", Type = HousingType.TriplexTower, Style = 0, Parts = HomeParts.Storey | HomeParts.SecondStorey | HomeParts.Pool | HomeParts.Lift, Options = HomeParts.Basement,
                Stair = new Cell(6, 4), Lift = new Cell(5, 12), Pool = new Cell(15, 3), Bays = 2, Open = "SH HM SM",
                Ground = new HomeFloor("4,11> 3,9^ 4,8> 1,7^ 4,4> 10,5>2",
                    ".KKKKHHMMMM",
                    ".KKKKHHMMMM",
                    ".KKKKHHMMMM",
                    ".bbXXHHMMMM",
                    ".bbXXHHSSSS",
                    ".OOOOHHSSSS",
                    ".OOOOHHSSSS",
                    ".OOOOHHSSSS",
                    ".OOOOHHSSSS",
                    ".OOOOHHSSSS"),
                First = new HomeFloor("4,11> 2,9^ 4,4> 6,11> 6,9> 7,7^",
                    ".PPPPHHCCCC",
                    ".PPPPHHCCCC",
                    ".PPPPHHCCCC",
                    ".BBBBHHvvvv",
                    ".BBBBHHvvvv",
                    ".DDDDHHEEEE",
                    ".DDDDHHEEEE",
                    ".DDDDHHEEEE",
                    ".DDDDHHEEEE",
                    ".DDDDHHEEEE"),
                Second = new HomeFloor("4,9> 6,9>2 5,4^2",
                    ".NNNNHH~~~~",
                    ".NNNNHH~~~~",
                    ".NNNNHH~~~~",
                    ".NNNNHH~~~~",
                    ".NNNNHH~~~~",
                    ".NNNNHH~~~~",
                    ".~~~~HH~~~~",
                    ".~~~~HH~~~~",
                    ".~~~~~~~~~~",
                    ".~~~~~~~~~~"),
                Basement = new HomeFloor("4,10> 4,4> 6,10> 6,4>",
                    ".GGGGHHZZZZ",
                    ".GGGGHHZZZZ",
                    ".GGGGHHZZZZ",
                    ".GGGGHHZZZZ",
                    ".GGGGHHZZZZ",
                    ".TTTTHHYYYY",
                    ".TTTTHHYYYY",
                    ".TTTTHHYYYY",
                    ".TTTTHHYYYY",
                    ".TTTTHHYYYY")
            },
            // Chaque étage recule : une terrasse de plus à chaque niveau, face à la rue.
            new HomePlan
            {
                Name = "Triplex Les Gradins", Description = "Une grande terrasse à chaque étage", Type = HousingType.TriplexSteps, Style = 3, Parts = HomeParts.Storey | HomeParts.SecondStorey | HomeParts.Pool, Options = HomeParts.Lift,
                Stair = new Cell(8, 7), Lift = new Cell(7, 12), Pool = new Cell(18, 2), Bays = 3, Open = "SH HM SM HN",
                Ground = new HomeFloor("6,11> 2,9^ 6,8> 6,6> 15,5>2",
                    "..KKKKKHHMMMMMMM",
                    "..KKKKKHHMMMMMMM",
                    "..KKKKKHHMMMMMMM",
                    "..XXbbbHHMMMMMMM",
                    "..XXbbbHHSSSSSSS",
                    "..CCCCCHHSSSSSSS",
                    "..CCCCCHHSSSSSSS",
                    "..CCCCCHHSSSSSSS",
                    "..HHHHHHHSSSSSSS",
                    "..HHHHHHHSSSSSSS"),
                First = new HomeFloor("6,11> 4,9^ 8,12> 13,9> 14,8^ 8,6> 7,4^2",
                    "..PPPPPHHDDDDDvv",
                    "..PPPPPHHDDDDDvv",
                    "..PPPPPHHDDDDDvv",
                    "..BBBBBHHDDDDDvv",
                    "..BBBBBHHEEEEEEE",
                    "..NNNNNHHEEEEEEE",
                    "..NNNNNHHEEEEEEE",
                    "..NNNNNHHEEEEEEE",
                    "..~~~~~~~~~~~~~~",
                    "..~~~~~~~~~~~~~~"),
                Second = new HomeFloor("6,11> 8,11> 7,7^2",
                    "..TTTTTHHYYYYYYY",
                    "..TTTTTHHYYYYYYY",
                    "..TTTTTHHYYYYYYY",
                    "..TTTTTHHYYYYYYY",
                    "..TTTTTHHYYYYYYY",
                    "..~~~~~~~~~~~~~~",
                    "..~~~~~~~~~~~~~~",
                    "..~~~~~~~~~~~~~~")
            },
            // Un carré autour d'une cour ouverte sur le ciel, que tous les étages regardent.
            new HomePlan
            {
                Name = "Triplex La Cour", Description = "Autour d'une cour à ciel ouvert", Type = HousingType.TriplexCourt, Style = 1, Parts = HomeParts.Storey | HomeParts.SecondStorey | HomeParts.Pool | HomeParts.Lift,
                Stair = new Cell(6, 4), Lift = new Cell(10, 5), Pool = new Cell(18, 3), Bays = 4, Open = "SM MH Hh",
                Ground = new HomeFloor("5,11> 5,9^ 1,9^ 4,9> 4,4> 6,8>2 10,8>2 8,9^2 10,4> 13,6^",
                    ".KKKKKMMMMMSSSSSS",
                    ".KKKKKMMMMMSSSSSS",
                    ".KKKKKMMMMMSSSSSS",
                    ".XXbbHH....SSSSSS",
                    ".XXbbHH....SSSSSS",
                    ".OOOOHH....SSSSSS",
                    ".OOOOHH....CCCCCC",
                    ".OOOOHHHHHHCCCCCC",
                    ".OOOOHHHHHHCCCCCC",
                    ".OOOOHHHHHHCCCCCC"),
                First = new HomeFloor("5,9^ 6,9^ 2,9^ 4,8> 4,4> 11,9^ 11,8> 14,9^ 11,5>",
                    ".PPPPPDDDDDEEEEEE",
                    ".PPPPPDDDDDEEEEEE",
                    ".PPPPPDDDDDEEEEEE",
                    ".BBBBHH....hvvvvv",
                    ".BBBBHH....hvvvvv",
                    ".BBBBHH....hAAAAA",
                    ".FFFFHH....hAAAAA",
                    ".FFFFHHHHHHhAAAAA",
                    ".FFFFHHHHHHhAAAAA",
                    ".FFFFHHHHHHhAAAAA"),
                Second = new HomeFloor("5,9^ 6,9^ 4,8> 4,4>2 10,4>2",
                    ".TTTTTNNNNN~~~~~~",
                    ".TTTTTNNNNN~~~~~~",
                    ".TTTTTNNNNN~~~~~~",
                    ".YYYYHH....~~~~~~",
                    ".YYYYHH....~~~~~~",
                    ".YYYYHH....~~~~~~",
                    ".~~~~HH....~~~~~~",
                    ".~~~~HHHHHH~~~~~~",
                    ".~~~~HHHHHH~~~~~~",
                    ".~~~~HHHHHH~~~~~~")
            },
            // Deux ailes, une passerelle vitrée entre elles et un bassin devant.
            new HomePlan
            {
                Name = "Triplex La Passerelle", Description = "Deux ailes reliées par un salon vitré", Type = HousingType.TriplexBridge, Style = 2, Parts = HomeParts.Storey | HomeParts.SecondStorey | HomeParts.SmallPool, Options = HomeParts.Lift,
                Stair = new Cell(6, 4), Lift = new Cell(4, 12), Pool = new Cell(8, 1), Bays = 1, Open = "SH HM hS hA AH",
                Ground = new HomeFloor("3,11> 1,5^ 3,4> 13,9^ 14,8> 18,9^ 14,6> 17,4^ 9,5^2 9,9^2",
                    "KKKKHHH......CCCCCCC",
                    "KKKKHHH......CCCCCCC",
                    "KKKKHHH......CCCCCCC",
                    "MMMMHHHSSSSSShhvvvWW",
                    "MMMMHHHSSSSSShhvvvWW",
                    "MMMMHHHSSSSSShhDDDDD",
                    "MMMMHHHSSSSSShhDDDDD",
                    "XXbbHHH......hhDDDDD",
                    "XXbbHHH......hhqqqqq",
                    "XXbbHHH......hhqqqqq"),
                First = new HomeFloor("3,11> 1,9^ 1,7^ 3,4> 13,9^ 14,8> 14,6> 17,4^",
                    "PPPPHHH......CCCCCCC",
                    "PPPPHHH......CCCCCCC",
                    "PPPPHHH......CCCCCCC",
                    "WWWWHHHAAAAAAhhvvvvv",
                    "WWWWHHHAAAAAAhhvvvvv",
                    "BBBBHHHAAAAAAhhEEEEE",
                    "BBBBHHHAAAAAAhhEEEEE",
                    "FFFFHHH......hhEEEEE",
                    "FFFFHHH......hhqqqqq",
                    "FFFFHHH......hhqqqqq"),
                Second = new HomeFloor("3,10> 3,5> 6,8>2",
                    "TTTTHHH......~~~~~~~",
                    "TTTTHHH......~~~~~~~",
                    "TTTTHHH......~~~~~~~",
                    "TTTTHHH~~~~~~~~~~~~~",
                    "TTTTHHH~~~~~~~~~~~~~",
                    "YYYYHHH~~~~~~~~~~~~~",
                    "YYYYHHH~~~~~~~~~~~~~",
                    "YYYYHHH......~~~~~~~",
                    "YYYYHHH......~~~~~~~",
                    "YYYYHHH......~~~~~~~")
            },
            // Trois boîtes posées de travers : la première glisse à gauche, la dernière à droite.
            new HomePlan
            {
                Name = "Triplex Les Décalés", Description = "Trois blocs posés de travers", Type = HousingType.TriplexShifted, Style = 4, Parts = HomeParts.Storey | HomeParts.SecondStorey | HomeParts.Pool | HomeParts.Lift,
                Stair = new Cell(8, 4), Lift = new Cell(7, 12), Pool = new Cell(18, 4), Bays = 3, Open = "SH HM SM HN",
                Ground = new HomeFloor("6,11> 6,8> 6,6> 15,5>2",
                    "....KKKHHMMMMMMM",
                    "....KKKHHMMMMMMM",
                    "....KKKHHMMMMMMM",
                    "....bbbHHMMMMMMM",
                    "....bbbHHSSSSSSS",
                    "....XXXHHSSSSSSS",
                    "....XXXHHSSSSSSS",
                    "....HHHHHSSSSSSS",
                    "....HHHHHSSSSSSS",
                    "....HHHHHSSSSSSS"),
                First = new HomeFloor("6,11> 1,9^ 4,9^ 6,6> 2,4^ 8,11> 8,9> 10,7^",
                    "PPPPPPPHHCCCC",
                    "PPPPPPPHHCCCC",
                    "PPPPPPPHHCCCC",
                    "WWWBBBBHHvvvv",
                    "WWWBBBBHHvvvv",
                    "DDDDDDDHHEEEE",
                    "DDDDDDDHHEEEE",
                    "DDDDDDDHHEEEE",
                    "qqqqHHHHHEEEE",
                    "qqqqHHHHHEEEE"),
                Second = new HomeFloor("6,9>2 13,9> 7,3^2 8,5>2",
                    "~~~~~~~HHNNNNNTTTTT",
                    "~~~~~~~HHNNNNNTTTTT",
                    "~~~~~~~HHNNNNNTTTTT",
                    "~~~~~~~HHNNNNNTTTTT",
                    "~~~~~~~HHNNNNNTTTTT",
                    "~~~~~~~HHNNNNNTTTTT",
                    "~~~~~~~HH~~~~~~~~~~",
                    "~~~~~~~HH~~~~~~~~~~",
                    "~~~~~~~HH~~~~~~~~~~",
                    "~~~~~~~~~~~~~~~~~~~")
            }
        };
    }

    /// <summary>Un niveau dessiné. Une porte s'écrit « x,y&gt; » vers la droite ou « x,y^ » vers le fond, puis son modèle s'il change.</summary>
    sealed class HomeFloor
    {
        public readonly string Doors;
        public readonly string[] Rows;
        public HomeFloor(string doors, params string[] rows)
        {
            Doors = doors;
            Rows = rows;
        }

        public char RoomAt(int x, int y)
        {
            int row = HomeTemplate.LotHeight - 1 - y;
            return x < 0 || row < 0 || row >= Rows.Length || x >= Rows[row].Length ? '.' : Rows[row][x];
        }
    }

    public static partial class HomeTemplate
    {
        public static Cell StairFoot(HousingType type, int level) => HomePlan.Of(type) is HomePlan plan ? plan.Stair.At(level) : StairFoot(level);
        public static Cell StairHead(HousingType type, int level) => HomePlan.Of(type) is HomePlan plan ? new Cell(plan.Stair.X, plan.Stair.Y + 4, level) : StairHead(level);
        public static Cell LiftStop(HousingType type, int level) => HomePlan.Of(type) is HomePlan plan ? plan.Lift.At(level) : LiftStop(level);

        public static IEnumerable<Cell> StairWell(HousingType type, int level)
        {
            Cell foot = StairFoot(type, level);
            for (int i = 1; i <= 3; i++) yield return new Cell(foot.X, foot.Y + i, level);
        }

        /// <summary>Le coin du bassin dans le terrain, ou null pour la place habituelle.</summary>
        public static Cell? PoolCorner(HousingType type) => HomePlan.Of(type)?.Pool;

        static void BuildPlan(World world, HomePlan plan, Fitting fitting)
        {
            HouseGrid grid = world.Grid;
            HomeStyle style = HomeStyle.Of(world);
            for (int level = grid.LowestLevel; level <= grid.HighestLevel; level++)
            {
                HomeFloor floor = plan.At(level);
                for (int x = 0; x < grid.Width; x++)
                    for (int y = 0; y < grid.Height; y++)
                    {
                        char room = floor.RoomAt(x, y);
                        if (room != '.') grid.SetFloor(new Cell(x, y, level), HomePlan.FloorOf(room, style));
                    }
                for (int x = -1; x < grid.Width; x++)
                    for (int y = -1; y < grid.Height; y++)
                    {
                        if (y >= 0) Partition(grid, plan, floor.RoomAt(x, y), floor.RoomAt(x + 1, y), new WallEdge(x, y, true, level));
                        if (x >= 0) Partition(grid, plan, floor.RoomAt(x, y), floor.RoomAt(x, y + 1), new WallEdge(x, y, false, level));
                    }
                foreach (string door in floor.Doors.Split(' '))
                {
                    int comma = door.IndexOf(','), end = door.IndexOfAny(new[] { '>', '^', 'v' });
                    int x = int.Parse(door.Substring(0, comma)), y = int.Parse(door.Substring(comma + 1, end - comma - 1));
                    if (door[end] == 'v') y--;
                    grid.SetWall(new WallEdge(x, y, door[end] == '>', level), new WallLook(WallKind.Door, end + 1 < door.Length ? (byte)(door[end + 1] - '0') : (byte)0, 0, 0));
                }
            }
            Door(world, Entrance.X, Entrance.Y, Entrance.X, Entrance.Y + 1, 0, 1);
            AddPassages(grid, world.Parts, plan.Type);
            // La gaine de l'ascenseur s'ouvre seulement devant.
            foreach (Cell stop in grid.Lift)
                foreach (Cell side in new[] { new Cell(-1, 0), new Cell(1, 0), new Cell(0, 1) })
                    if (!grid.HasWallBetween(stop, stop + side)) grid.SetWall(WallEdge.Between(stop, stop + side), true);
            FinishFacade(grid, style.Outside, plan.Bays);
            if (Mansions.Has(world.Parts, HomeParts.Pool | HomeParts.SmallPool))
                Put(world, Mansions.Has(world.Parts, HomeParts.Pool) ? "pool" : "small_pool", plan.Pool.X, plan.Pool.Y);
            for (int level = grid.LowestLevel; level <= grid.HighestLevel; level++) FurnishPlan(world, plan, level, fitting);
        }

        static void Partition(HouseGrid grid, HomePlan plan, char a, char b, WallEdge edge)
        {
            if (a == b || plan.AreOpen(a, b)) return;
            if (a == '~' && b == '.' || a == '.' && b == '~')
            {
                if (edge.Level != 0) grid.SetWall(edge, new WallLook(WallKind.Rail, 0, 0, 0));
                return;
            }
            grid.SetWall(edge, true);
        }

        /// <summary>Scellé dans une salle d'eau : fourni avec la maison, même vide.</summary>
        static readonly HashSet<string> Sealed = new HashSet<string> { "rain_shower", "smart_toilet", "double_basin", "island_bath", "clawfoot_bath", "vessel_basin", "wall_toilet" };

        static void FurnishPlan(World world, HomePlan plan, int level, Fitting fitting)
        {
            HomeStyle style = HomeStyle.Of(world);
            bool isIncluded = fitting == Fitting.Residence, isFurnished = isIncluded || fitting == Fitting.Furnished;
            // Louée par un joueur : un lit et de quoi cuisiner, comme dans toute location.
            var lent = new HashSet<string>();
            if (fitting == Fitting.Rental && level == 0) lent.Add("pro_range");
            if (fitting == Fitting.Rental && level == Math.Min(1, world.Grid.HighestLevel)) lent.Add("king_bed");
            foreach (string item in HomePlanFurniture.Of(plan.Type, level).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] words = item.Split(',');
                bool isSealed = Sealed.Contains(words[0]);
                if (!isFurnished && !isSealed && !lent.Remove(words[0])) continue;
                FurnitureDefinition definition = style.Pick(world, words[0], level, out int shade);
                Put(world, definition, int.Parse(words[1]), int.Parse(words[2]), int.Parse(words[3]), isIncluded || isSealed || fitting == Fitting.Rental, level, shade);
            }
        }
    }
}
