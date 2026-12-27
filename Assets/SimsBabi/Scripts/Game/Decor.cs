using SimsBabi.Core;

namespace SimsBabi.Game
{
    /// <summary>Allure des alentours d'une commune : sol du voisinage, bâtiments et circulation.</summary>
    public sealed class Decor
    {
        static readonly string[] Popular = { "cour", "immeuble_balcons", "cour", "maison_h", "immeuble_balcons", "cour" };
        static readonly string[] Villas = { "maison_n", "maison_a", "maison_s", "maison_e" };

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
                    return new Decor { Ground = "herbe", Buildings = new[] { "maison_a", "arbre", "cour", "maison_s" }, Skyline = new[] { "loin_arbre", "loin_arbre", "loin_villa" } };
                case "attecoube":
                    return new Decor { Buildings = new[] { "cour", "arbre", "cour", "immeuble_balcons" }, Skyline = new[] { "loin_arbre" } };
                case "treichville":
                    return new Decor
                    {
                        Ground = "trottoir", Buildings = new[] { "immeuble_balcons", "immeuble_balcons", "immeuble_c", "immeuble_balcons" },
                        Skyline = new[] { "loin_immeuble" },
                        Traffic = new[] { "taxi", "gbaka", "voiture", "woro" }
                    };
                case "marcory":
                    return new Decor
                    {
                        Ground = "trottoir", Buildings = new[] { "immeuble_c", "immeuble_balcons", "immeuble_a", "immeuble_e", "maison_e" },
                        Skyline = new[] { "loin_immeuble", "loin_immeuble", "loin_tour", "loin_villa" }, Traffic = new[] { "taxi", "gbaka", "voiture", "woro" }
                    };
                case "port-bouet":
                    return new Decor { Buildings = new[] { "cour", "maison_h", "palmier_a", "immeuble_balcons" }, Skyline = new[] { "loin_cour", "loin_arbre" } };
                case "yopougon":
                    return new Decor { Traffic = new[] { "gbaka", "taxi", "woro_bleu", "gbaka" } };
                case "koumassi":
                    return new Decor { Traffic = new[] { "gbaka", "taxi", "woro_vert", "gbaka" } };
                default: return new Decor();
            }
        }
    }
}
