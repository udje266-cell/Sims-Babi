namespace SimsBabi.Core
{
    /// <summary>L'adresse du joueur, quand son logement est dans une cité ou sur un terrain d'un quartier.</summary>
    public sealed partial class World
    {
        /// <summary>L'adresse de son vrai logement ; null s'il est quelque part dans la commune, ou s'il n'en a pas.</summary>
        public Lot HomeLot { get; private set; }

        /// <summary>L'adresse du logement où il dort en ce moment : pendant un séjour, une résidence n'en a pas.</summary>
        public Lot StreetLot => IsStaying ? null : HomeLot;

        /// <summary>La rue devant ce logement : un quartier, une cité, ou la commune ; vide sans logement.</summary>
        public string StreetId => StreetLot != null ? StreetLot.Area.Id : Commune?.Id ?? "";
        public int StreetBlock => StreetLot?.Block ?? 1;

        /// <summary>Son vrai logement vu du dehors, même pendant un séjour.</summary>
        public HouseGrid MainGrid
        {
            get
            {
                if (!IsStaying) return Grid;
                var grid = new HouseGrid(HomeTemplate.LotWidth, HomeTemplate.LotHeight) { Roof = (byte)main.roof, LowestLevel = main.lowestLevel, HighestLevel = main.highestLevel };
                foreach (SaveData.Floor floor in main.floors) grid.SetFloor(new Cell(floor.x, floor.y, floor.level), (byte)floor.style);
                foreach (SaveData.Wall wall in main.walls)
                    grid.SetWall(new WallEdge(wall.x, wall.y, wall.vertical, wall.level), new WallLook((WallKind)wall.kind, (byte)wall.style, (byte)wall.paintA, (byte)wall.paintB));
                return grid;
            }
        }
    }
}
