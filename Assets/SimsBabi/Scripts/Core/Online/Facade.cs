namespace SimsBabi.Core.Online
{
    /// <summary>
    /// La maison d'un joueur vue de la rue. Le serveur n'y met que le dehors : la forme, les murs extérieurs, leurs ouvertures, leur peinture, les terrasses et le toit.
    /// Pièces, sols, meubles et sous-sol restent chez lui.
    /// </summary>
    public sealed class Facade
    {
        /// <summary>Rang dans Plots.Of(rue).</summary>
        public int Plot;
        public string Id = "", Name = "";

        /// <summary>Le commerce de ce joueur (BusinessKind), ou vide pour sa maison. Un commerce n'a pas de plan.</summary>
        public string BusinessId = "";

        /// <summary>L'entreprise jouée (Company.Id), ou vide. BusinessId est alors un CompanyKind, Name le nom de l'entreprise et Look son logo.</summary>
        public string CompanyId = "";
        public bool IsCompany => CompanyId.Length > 0;

        /// <summary>Combien de membres servent en ce moment dans cette entreprise.</summary>
        public byte OnShift;

        /// <summary>Le niveau de cette entreprise (voir CompanyStages), puis combien de PNJ y travaillent.</summary>
        public byte Level = 1, Helpers;

        /// <summary>L'architecture et les murs de cette entreprise (Premises.Encode).</summary>
        public byte Paint;
        public bool IsBusiness => BusinessId.Length > 0;

        /// <summary>L'immeuble ou l'hôtel d'un joueur (BuildingKind), ou vide. Il n'a pas de plan ; Look est alors sa finition.</summary>
        public string BuildingId = "";

        /// <summary>Le bien (Property.Id) ; vide pour qui ne doit pas savoir à qui il est.</summary>
        public string PropertyId = "";
        public bool IsBuilding => BuildingId.Length > 0;

        /// <summary>Avancement du chantier ; Finished pour une maison habitée.</summary>
        public BuildStage Stage = BuildStage.Finished;

        /// <summary>L'Id d'un propriétaire que l'on ne doit pas voir : l'adresse est prise, sans dire par qui.</summary>
        public const string Someone = "voisin";
        public HouseGrid House;

        /// <summary>Style ou plan d'une maison de luxe (Mansions.LookOf), ou 0. Il dessine le mur, le portail et le jardin.</summary>
        public byte Look;

        /// <summary>Piscine au jardin : HomeParts.Pool, SmallPool ou None. Le reste de l'équipement ne se dit pas dehors.</summary>
        public HomeParts Pool;

        public static HouseGrid Of(HouseGrid home)
        {
            var house = new HouseGrid(home.Width, home.Height) { Roof = home.Roof, HighestLevel = home.HighestLevel };
            foreach (Cell cell in home.Floors)
                if (cell.Level >= 0) house.SetFloor(cell, home.IsRoom(cell) ? (byte)0 : Finish.Deck);
            foreach (WallEdge edge in home.Walls)
            {
                bool isIndoorA = home.IsRoom(edge.SideA), isIndoorB = home.IsRoom(edge.SideB);
                if (edge.Level < 0 || (isIndoorA && isIndoorB)) continue;
                WallLook look = home.LookOf(edge);
                house.SetWall(edge, new WallLook(look.Kind, look.Style, isIndoorA ? (byte)0 : look.PaintA, isIndoorB ? (byte)0 : look.PaintB));
            }
            return house;
        }
    }
}
