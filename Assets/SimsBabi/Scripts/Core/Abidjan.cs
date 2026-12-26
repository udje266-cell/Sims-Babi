namespace SimsBabi.Core
{
    /// <summary>
    /// Données d'Abidjan. Sources et part d'estimation : voir Docs/RECHERCHES.md. Coupures et passants sont des réglages de jeu, pas des mesures.
    /// </summary>
    public static class Abidjan
    {
        public static readonly City City = new City
        {
            Id = "abidjan",
            Name = "Abidjan",
            Country = "Côte d'Ivoire",
            Communes = new[]
            {
                New("abobo", "Abobo", -1.1f, 9.4f, 2, 3, 12, 0.6f, "Populaire et commerçante, tout au nord. Les loyers les plus doux.",
                    35000, 60000, 110000, 210000),
                New("attecoube", "Attécoubé", -2.9f, 1f, 3, 3, 8, 0.4f, "Entre la lagune et la forêt du Banco. Modeste, avec des quartiers en pente.",
                    35000, 65000, 115000, 220000),
                New("yopougon", "Yopougon", -6.6f, 0.4f, 2, 2, 12, 1f, "« Yop », la plus peuplée. Maquis, ambiance et joie de vivre.",
                    40000, 75000, 125000, 275000),
                New("port-bouet", "Port-Bouët", 5.1f, -8.8f, 2, 2, 8, 0.7f, "Côté mer : la plage, l'aéroport et l'air du large.",
                    40000, 65000, 120000, 250000),
                New("adjame", "Adjamé", -1.4f, 3.3f, 2, 2, 14, 0.4f, "Le grand marché et la gare. Ici, tout se vend et tout part.",
                    50000, 90000, 150000, 300000),
                New("treichville", "Treichville", 0.3f, -4.4f, 1, 1, 11, 0.8f, "Cosmopolite et historique, à deux pas du port et du Plateau.",
                    55000, 100000, 170000, 325000),
                New("koumassi", "Koumassi", 7.2f, -4.2f, 2, 2, 10, 0.6f, "Quartier d'artisans et de commerces, au sud de la lagune.",
                    60000, 115000, 200000, 375000),
                New("bingerville", "Bingerville", 13.9f, 2.3f, 1, 2, 6, 0.3f, "L'ancienne capitale, verte et calme, qui se construit vite.",
                    70000, 150000, 250000, 450000),
                New("marcory", "Marcory", 3.0f, -3.6f, 1, 1, 9, 0.9f, "De Marcory populaire aux restaurants chics de la Zone 4.",
                    90000, 160000, 350000, 800000),
                New("cocody", "Cocody", 4.8f, 2.7f, 2, 1, 8, 0.5f, "Résidences, université et villas. On paie l'adresse.",
                    115000, 200000, 375000, 950000),
                New("plateau", "Plateau", -1.1f, -1.3f, 0, 0, 10, 0.15f, "Le quartier des affaires et des tours. Peu de logements, et chers.",
                    150000, 275000, 450000, 0),
            }
        };

        static Commune New(string id, string name, float x, float y, int floodRisk, int powerCuts, int crowd, float nightLife, string description, params int[] rents) =>
            new Commune { Id = id, Name = name, X = x, Y = y, FloodRisk = floodRisk, PowerCuts = powerCuts, Crowd = crowd, NightLife = nightLife, Description = description, Rents = rents };
    }
}
