using System;
using System.Collections.Generic;
using static SimsBabi.Core.Online.Ground;
using static SimsBabi.Core.Online.StreetPlans;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// L'intérieur des hôtels des joueurs. Demandé par le créateur : deux hôtels ne se ressemblent pas.
    /// Deux plans, puis pour chaque hôtel ses murs, ses lits, ses canapés, ses sols et son sens, tirés de l'identifiant de l'entreprise.
    /// Le serveur et le téléphone font le même calcul.
    /// </summary>
    public static class HotelPlans
    {
        static readonly string[] Walls = { "mur_interieur", "mur_tribunal", "mur_magasin", "mur_universite", "mur_hopital", "mur_mairie" };
        static readonly string[] SmallBeds = { "metal_bed", "bigbed", "platform_bed", "tufted_bed" }, GreatBeds = { "bigbed", "king_bed", "canopy_bed", "carved_bed" };
        static readonly string[] Sofas = { "sofa_three", "sofa", "scandi_sofa", "palette_sofa" }, Chairs = { "wing_chair", "fauteuil_luxe", "egg_chair", "rattan_chair" };

        /// <summary>Combien d'intérieurs différents par plan.</summary>
        public const int Looks = 6 * 4 * 4 * 4 * 2 * 2;

        static readonly Dictionary<string, StreetMap> Maps = new Dictionary<string, StreetMap>();

        /// <param name="place">Workplace.Hotel ou Workplace.Palace.</param>
        /// <param name="companyId">L'hôtel ; vide pour le plan d'origine.</param>
        public static StreetMap Of(string place, string companyId)
        {
            int look = companyId.Length == 0 ? 0 : LookOf(companyId);
            string id = place + "~" + look;
            lock (Maps)
            {
                if (Maps.TryGetValue(id, out StreetMap map)) return map;
                StreetPlans.Plan plan = place == Workplace.Palace ? Palace(id) : SmallHotel(id);
                plan.Swap(Choices(place == Workplace.Palace, look, out bool hasOtherFloor, out bool isMirrored));
                if (hasOtherFloor) plan.SwapFloors(Wood, Tiles);
                if (isMirrored) plan.Mirror();
                Maps.Add(id, map = plan.Build());
                return map;
            }
        }

        public static int LookOf(string companyId) => (int)(Premises.SeedOf(companyId + "chambres") % Looks);

        static Dictionary<string, string> Choices(bool isPalace, int look, out bool hasOtherFloor, out bool isMirrored)
        {
            int Next(int sides)
            {
                int side = look % sides;
                look /= sides;
                return side;
            }
            // Le rang 0 de chaque liste est celui du plan d'origine.
            int wall = Next(Walls.Length), bed = Next(4), sofa = Next(4), chair = Next(4);
            hasOtherFloor = Next(2) == 1;
            isMirrored = Next(2) == 1;
            string first = isPalace ? "mur_tribunal" : "mur_interieur";
            return new Dictionary<string, string>
            {
                [first] = Walls[isPalace && wall < 2 ? 1 - wall : wall], [isPalace ? "bigbed" : "metal_bed"] = (isPalace ? GreatBeds : SmallBeds)[bed], ["sofa_three"] = Sofas[sofa],
                [isPalace ? "fauteuil_luxe" : "wing_chair"] = Chairs[isPalace ? (chair + 1) % Chairs.Length : chair]
            };
        }

        /// <summary>
        /// Un petit hôtel : l'accueil et le salon devant, l'ascenseur à l'angle du couloir, quatre chambres et leurs salles d'eau au fond.
        /// D'après l'étage courant du George Mason Hotel, W. L. Stoddart, 1926, domaine public (Docs/BUSINESS.md) : un couloir, des chambres en rang, l'ascenseur au coin.
        /// </summary>
        static StreetPlans.Plan SmallHotel(string id) => Room(id, 34, 24, Wood, "interieur").Zone(Tiles, 3, 3, 31, 11)
            .Put("mur_interieur", 10, 19, 90).Put("mur_interieur", 10, 15, 90).Put("mur_interieur", 17, 19, 90).Put("mur_interieur", 17, 15, 90).Put("mur_interieur", 24, 19, 90).Put("mur_interieur", 24, 15, 90)
            .Put("mur_interieur", 5, 13, 0).Put("mur_interieur", 12, 13, 0).Put("mur_interieur", 19, 13, 0).Put("mur_interieur", 26, 13, 0)
            .Put("metal_bed", 5, 19.4f, 0).Put("metal_bed", 12, 19.4f, 0).Put("metal_bed", 19, 19.4f, 0).Put("metal_bed", 26, 19.4f, 0)
            .Put("basin_unit", 8.9f, 20.1f, 0).Put("shower", 8.9f, 18.6f, 90).Put("basin_unit", 15.9f, 20.1f, 0).Put("shower", 15.9f, 18.6f, 90).Put("basin_unit", 22.9f, 20.1f, 0).Put("shower", 22.9f, 18.6f, 90).Put("basin_unit", 29.9f, 20.1f, 0).Put("shower", 29.9f, 18.6f, 90)
            .Put("sideboard", 4.4f, 14.1f, 180).Put("sideboard", 11.4f, 14.1f, 180).Put("sideboard", 18.4f, 14.1f, 180).Put("sideboard", 25.4f, 14.1f, 180).Put("assise", 12.9f, 16.6f, 180)
            .Put("guichet", 10.4f, 8.4f, 0).Put("vendeuse", 10.4f, 9.6f, 180).Put("ascenseur", 29, 9, 90)
            .Put("sofa_three", 23, 9, 0).Put("coffee_table", 23, 7.2f, 0).Put("wing_chair", 20.6f, 7.2f, -90).Put("tv_40", 26, 9.3f, 0).Put("tablee", 6.2f, 5.6f, 0).Put("bac_plante", 4.4f, 9.8f, 0).Put("bac_plante", 13.6f, 4.4f, 0).Put("bac_plante", 20.4f, 4.4f, 0).Put("passant", 15.4f, 7.4f, 20);

        /// <summary>
        /// Un palace : la fontaine et l'accueil au milieu, la piscine couverte à gauche, le restaurant à droite, quatre suites au fond.
        /// Le couloir en L et l'ascenseur à l'angle suivent le même plan du domaine public que le petit hôtel.
        /// </summary>
        static StreetPlans.Plan Palace(string id) => Room(id, 46, 32, Tiles, "tribunal").Zone(Wood, 3, 20, 43, 29).Zone(Wood, 33, 3, 43, 17).Zone(Pool, 5, 6, 10, 15)
            .Put("mur_tribunal", 13, 27, 90).Put("mur_tribunal", 13, 23, 90).Put("mur_tribunal", 23, 27, 90).Put("mur_tribunal", 23, 23, 90).Put("mur_tribunal", 33, 27, 90).Put("mur_tribunal", 33, 23, 90)
            .Put("mur_tribunal", 5, 20, 0).Put("mur_tribunal", 9, 20, 0).Put("mur_tribunal", 18, 20, 0).Put("mur_tribunal", 28, 20, 0).Put("mur_tribunal", 37, 20, 0).Put("mur_tribunal", 41, 20, 0)
            .Put("bigbed", 6, 27, 0).Put("bigbed", 16, 27, 0).Put("bigbed", 26, 27, 0).Put("bigbed", 36, 27, 0).Put("sofa_three", 8.2f, 22, 180).Put("sofa_three", 18.2f, 22, 180).Put("sofa_three", 28.2f, 22, 180).Put("sofa_three", 38.2f, 22, 180)
            .Put("basin_unit", 11.8f, 27.9f, 0).Put("shower", 11.8f, 26.3f, 90).Put("basin_unit", 21.8f, 27.9f, 0).Put("shower", 21.8f, 26.3f, 90).Put("basin_unit", 31.8f, 27.9f, 0).Put("shower", 31.8f, 26.3f, 90).Put("basin_unit", 41.8f, 27.9f, 0).Put("shower", 41.8f, 26.3f, 90)
            .Put("fauteuil_luxe", 9, 25.4f, 0).Put("fauteuil_luxe", 19, 25.4f, 0).Put("fauteuil_luxe", 29, 25.4f, 0).Put("fauteuil_luxe", 39, 25.4f, 0)
            .Put("fontaine_galerie", 23, 9.6f, 0).Put("accueil_hopital", 20, 15.4f, 0).Put("accueil_hopital", 26, 15.4f, 0).Put("vendeuse", 20, 16.6f, 180).Put("vendeur", 26, 16.6f, 180).Put("ascenseur", 15, 16, 0).Put("ascenseur", 31.4f, 16, 0)
            .Put("sofa_three", 16.6f, 5, 180).Put("fauteuil_luxe", 14.2f, 6.6f, -90).Put("coffee_table", 16.6f, 7, 0).Put("sofa_three", 29.4f, 5, 180).Put("coffee_table", 29.4f, 7, 0)
            .Put("garden_bench", 11.4f, 8, 90).Put("garden_bench", 11.4f, 12, 90).Put("palmier_galerie", 5, 17, 0).Put("palmier_galerie", 10.6f, 4.8f, 0)
            .Put("tablee", 36.4f, 6.4f, 0).Put("tablee", 40.4f, 6.4f, 0).Put("tablee", 36.4f, 10.4f, 0).Put("tablee", 40.4f, 10.4f, 0).Put("comptoir", 38.6f, 15, 0).Put("bac_plante", 34, 13.6f, 0).Put("bac_plante", 18.6f, 11.4f, 0).Put("bac_plante", 27.4f, 11.4f, 0)
            .Seated(36.4f, 10.4f).Seated(40.4f, 6.4f).Put("passante", 24.6f, 13.2f, 20);
    }
}
