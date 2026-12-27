namespace SimsBabi.Core.Online
{
    /// <summary>
    /// La maison d'un joueur vue de la rue. Le serveur n'y met que le dehors : la forme, les murs extérieurs, leurs ouvertures, leur peinture et le toit.
    /// Pièces, sols, meubles et sous-sol restent chez lui.
    /// </summary>
    public sealed class Facade
    {
        /// <summary>Rang dans Plots.Of(rue).</summary>
        public int Plot;
        public string Id = "", Name = "";

        /// <summary>Avancement du chantier ; Finished pour une maison habitée.</summary>
        public BuildStage Stage = BuildStage.Finished;

        /// <summary>L'Id d'un propriétaire que l'on ne doit pas voir : l'adresse est prise, sans dire par qui.</summary>
        public const string Someone = "voisin";
        public HouseGrid House;

        public static HouseGrid Of(HouseGrid home)
        {
            var house = new HouseGrid(home.Width, home.Height) { Roof = home.Roof, HighestLevel = home.HighestLevel };
            foreach (Cell cell in home.Floors)
                if (cell.Level >= 0) house.SetFloor(cell, 0);
            foreach (WallEdge edge in home.Walls)
            {
                bool isIndoorA = home.IsIndoor(edge.SideA), isIndoorB = home.IsIndoor(edge.SideB);
                if (edge.Level < 0 || (isIndoorA && isIndoorB)) continue;
                WallLook look = home.LookOf(edge);
                house.SetWall(edge, new WallLook(look.Kind, look.Style, isIndoorA ? (byte)0 : look.PaintA, isIndoorB ? (byte)0 : look.PaintB));
            }
            return house;
        }
    }
}
