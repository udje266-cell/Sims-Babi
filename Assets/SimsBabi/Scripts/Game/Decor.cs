namespace SimsBabi.Game
{
    /// <summary>Allure d'une commune : sol, bâtiments et circulation.</summary>
    public sealed class Decor
    {
        public string Ground = "laterite";
        public string[] Buildings = { "maison_h", "immeuble_c", "maison_k", "immeuble_e", "maison_h", "immeuble_a" };
        public string[] Traffic = { "gbaka", "taxi", "woro", "gbaka" };

        /// <summary>Tours au loin, ou null.</summary>
        public string[] Skyline;

        public static Decor Of(string communeId)
        {
            switch (communeId)
            {
                case "plateau":
                    return new Decor
                    {
                        Ground = "trottoir", Buildings = new[] { "immeuble_a", "immeuble_h", "immeuble_c" },
                        Skyline = new[] { "tour_a", "tour_c" }, Traffic = new[] { "taxi", "voiture", "taxi", "voiture" }
                    };
                case "cocody":
                    return new Decor
                    {
                        Ground = "herbe", Buildings = new[] { "maison_n", "maison_a", "maison_s", "maison_e" },
                        Traffic = new[] { "woro", "voiture", "taxi", "woro" }
                    };
                case "bingerville":
                    return new Decor { Ground = "herbe", Buildings = new[] { "maison_a", "maison_h", "maison_s", "maison_k" } };
                case "marcory":
                case "treichville":
                    return new Decor
                    {
                        Ground = "trottoir", Buildings = new[] { "immeuble_c", "maison_e", "immeuble_a", "immeuble_e" },
                        Traffic = new[] { "taxi", "gbaka", "voiture", "woro" }
                    };
                default: return new Decor();
            }
        }
    }
}
