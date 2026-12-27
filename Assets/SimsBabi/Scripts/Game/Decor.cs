using SimsBabi.Core;

namespace SimsBabi.Game
{
    /// <summary>Allure des alentours d'une commune : sol du voisinage, bâtiments et circulation.</summary>
    public sealed class Decor
    {
        static readonly string[] Popular = { "concession", "maison_etage", "concession", "concession", "maison_etage", "concession" };
        static readonly string[] Villas = { "maison_n", "maison_etage", "maison_s", "maison_n" };

        public string Ground = "laterite";
        public string[] Buildings = Popular;
        /// <summary>« voiture_chic » donne une voiture de prestige : réservé à Cocody et au Plateau.</summary>
        public string[] Traffic = { "gbaka", "taxi", "woro", "gbaka" };

        /// <summary>Silhouettes des rangs du fond.</summary>
        public string[] Skyline = { "loin_cour", "loin_immeuble", "loin_cour", "loin_arbre", "loin_cour" };

        public static Decor Of(string communeId)
        {
            switch (Area.ParentId(communeId))
            {
                case "plateau":
                    return new Decor
                    {
                        Ground = "trottoir", Buildings = new[] { "immeuble_a", "immeuble_h", "tour_cuivre", "immeuble_c" },
                        Skyline = new[] { "loin_tour", "loin_immeuble", "loin_tour" }, Traffic = new[] { "taxi", "voiture", "taxi", "voiture_chic" }
                    };
                case "cocody":
                    return new Decor { Ground = "herbe", Buildings = Villas, Skyline = new[] { "loin_villa", "loin_arbre", "loin_villa", "loin_arbre" }, Traffic = new[] { "woro", "voiture_chic", "taxi", "woro" } };
                case "bingerville":
                    return new Decor { Ground = "herbe", Buildings = new[] { "maison_n", "arbre", "concession", "maison_s" }, Skyline = new[] { "loin_arbre", "loin_arbre", "loin_villa" } };
                case "attecoube":
                    return new Decor { Buildings = new[] { "concession", "arbre", "concession", "maison_etage" }, Skyline = new[] { "loin_arbre" } };
                case "treichville":
                    return new Decor
                    {
                        Ground = "trottoir", Buildings = new[] { "maison_etage", "immeuble_balcons", "maison_etage", "concession" },
                        Skyline = new[] { "loin_immeuble" },
                        Traffic = new[] { "taxi", "gbaka", "voiture", "woro" }
                    };
                case "marcory":
                    return new Decor
                    {
                        Ground = "trottoir", Buildings = new[] { "maison_etage", "immeuble_balcons", "immeuble_e", "maison_etage", "maison_n" },
                        Skyline = new[] { "loin_immeuble", "loin_immeuble", "loin_tour", "loin_villa" }, Traffic = new[] { "taxi", "gbaka", "voiture", "woro" }
                    };
                case "port-bouet":
                    return new Decor { Buildings = new[] { "concession", "concession", "palmier_a", "maison_etage" }, Skyline = new[] { "loin_cour", "loin_arbre" } };
                case "yopougon":
                    return new Decor { Traffic = new[] { "gbaka", "taxi", "woro_bleu", "gbaka" } };
                case "koumassi":
                    return new Decor { Traffic = new[] { "gbaka", "taxi", "woro_vert", "gbaka" } };
                default: return new Decor();
            }
        }
    }
}
