using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Ce qu'une entreprise doit montrer avant de grandir. Clients : servis à la main. Sales : recette, tout compris. Team : joueurs et PNJ. Ces trois-là se comptent depuis le début du niveau, sauf l'équipe.</summary>
    public enum GoalKind : byte { Clients, Sales, Team, Wages }

    /// <summary>Un objectif : en face du patron, jamais une « mission ».</summary>
    public readonly struct CompanyGoal
    {
        public readonly GoalKind Kind;

        /// <summary>Wages n'a pas de chiffre : aucun salaire en retard.</summary>
        public readonly int Target;
        public CompanyGoal(GoalKind kind, int target) { Kind = kind; Target = target; }
    }

    /// <summary>Un niveau d'une entreprise : son bâtiment, ce qu'elle peut gagner, et ce qu'il faut pour passer au suivant.</summary>
    public sealed class CompanyStage
    {
        public string Name = "";

        /// <summary>Étages du bâtiment, et sa taille au sol en mètres (voir Premises).</summary>
        public int Floors;
        public float Width, Depth;

        /// <summary>Travaux pour arriver à ce niveau, payés par la caisse. Zéro au premier : c'est la mise de départ.</summary>
        public int Works;

        /// <summary>Recette au plus par journée de jeu avec les clients du jeu, personnes dans l'équipe, en service en même temps, puis PNJ.</summary>
        public int DayLimit, MaxTeam, MaxOnShift, MaxHelpers;

        /// <summary>
        /// Les places de l'équipe, patron compris. Demandé par le créateur le 2 janvier 2027 : aucun quota, on les remplit de joueurs, de PNJ ou des deux.
        /// MaxTeam et MaxHelpers ne servent plus qu'à les compter, et à régler ce que vend un PNJ.
        /// </summary>
        public int Seats => MaxTeam + MaxHelpers;

        /// <summary>Le prix de la carte à ce niveau, en pour cent de celui du départ : la clientèle monte en gamme.</summary>
        public int PricePercent = 100;

        /// <summary>À remplir pour passer au niveau suivant ; vide au dernier.</summary>
        public CompanyGoal[] Goals = Array.Empty<CompanyGoal>();
    }

    /// <summary>
    /// Les niveaux de chaque genre d'entreprise. Demandé par le créateur : rien ne commence au sommet, on remplit des objectifs puis on paie des travaux.
    /// Tous les chiffres d'ici sont proposés, à sa validation.
    /// </summary>
    public static class CompanyStages
    {
        /// <summary>Croissance de la recette, du premier au cinquième niveau.</summary>
        static readonly float[] Growth = { 1f, 1.5f, 2.2f, 3.2f, 4.5f };
        static readonly int[] Clients = { 20, 40, 60, 80 }, SalesDays = { 4, 6, 8, 10 };

        /// <summary>Un hôtel : étages, recette du jour, travaux.</summary>
        static readonly (string Name, int Floors, int DayLimit, int Works)[] Hotels =
        {
            ("Auberge", 1, 160000, 0), ("Petit hôtel", 2, 260000, 6000000), ("Hôtel de quartier", 3, 420000, 10000000), ("Hôtel de ville", 5, 700000, 17000000),
            ("Hôtel d'affaires", 8, 1100000, 25000000), ("Grand hôtel", 12, 1700000, 37000000), ("Hôtel de luxe", 18, 2600000, 55000000), ("Palace", 25, 3900000, 80000000),
            ("Grand palace", 36, 5800000, 115000000), ("Tour palace", 50, 8500000, 165000000)
        };

        /// <summary>Hauteur du rez-de-chaussée, puis d'un étage.</summary>
        public const float GroundHeight = 4f, FloorHeight = 3.1f;

        /// <summary>Largeur, profondeur et étages par niveau : tout tient sur une parcelle ordinaire (12,6 x 11 m).</summary>
        static readonly (float Width, float Depth, int Floors)[] Shops = { (4.4f, 3.6f, 1), (6.4f, 5.4f, 1), (9f, 7.2f, 1), (11f, 8.4f, 2), (12f, 9.6f, 3) };
        static readonly (float Width, float Depth)[] HotelSizes = { (8f, 6.4f), (9f, 7.2f), (10f, 8f), (11f, 8.6f), (11.6f, 9.2f), (12f, 9.6f), (12f, 10f), (12.2f, 10.4f), (12.4f, 10.6f), (12.4f, 10.8f) };

        public static CompanyStage[] Of(CompanyKind kind, string[] names, int helpers) => kind.Id == CompanyKind.HotelId ? Hotel(kind, helpers) : Shop(kind, names, helpers);

        static CompanyStage[] Shop(CompanyKind kind, string[] names, int helpers)
        {
            var stages = new CompanyStage[Growth.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                (float width, float depth, int floors) = Shops[i];
                stages[i] = new CompanyStage
                {
                    Name = names[i], Floors = floors, Width = width, Depth = depth,
                    Works = i == 0 ? 0 : Round(kind.Stake * (Growth[i] - Growth[i - 1]) * 1.1f, 25000), DayLimit = Round(kind.DayLimit * Growth[i], 1000),
                    MaxTeam = kind.MaxTeam + i, MaxOnShift = kind.MaxOnShift + i, MaxHelpers = helpers + i, PricePercent = PriceAt(Growth[i])
                };
                if (i < Clients.Length) stages[i].Goals = GoalsOf(Clients[i], stages[i].DayLimit * SalesDays[i], 2 + i);
            }
            return stages;
        }

        static CompanyStage[] Hotel(CompanyKind kind, int helpers)
        {
            var stages = new CompanyStage[Hotels.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                (string name, int floors, int dayLimit, int works) = Hotels[i];
                stages[i] = new CompanyStage
                {
                    Name = name, Floors = floors, Width = HotelSizes[i].Width, Depth = HotelSizes[i].Depth, Works = works, DayLimit = dayLimit,
                    MaxTeam = kind.MaxTeam + i, MaxOnShift = kind.MaxOnShift + i / 2, MaxHelpers = helpers + 2 * i, PricePercent = PriceAt(dayLimit / (float)Hotels[0].DayLimit)
                };
                if (i < Hotels.Length - 1) stages[i].Goals = GoalsOf(15 + 5 * i, dayLimit * (3 + i), 2 + i);
            }
            return stages;
        }

        static CompanyGoal[] GoalsOf(int clients, int sales, int team) =>
            new[] { new CompanyGoal(GoalKind.Clients, clients), new CompanyGoal(GoalKind.Sales, sales), new CompanyGoal(GoalKind.Team, team), new CompanyGoal(GoalKind.Wages, 0) };

        /// <summary>Les prix montent moins vite que la recette : le reste vient de clients plus nombreux.</summary>
        static int PriceAt(float growth) => (int)Math.Round(100f * (1f + (growth - 1f) * 0.6f));
        static int Round(float amount, int step) => (int)Math.Round(amount / step) * step;
    }

    /// <summary>
    /// Les PNJ d'une entreprise : des employés du jeu, pour les heures où aucun joueur ne sert. Ils vendent chaque jour de jeu, sur les marchandises de la réserve, et leur paie part aussitôt avec leurs ventes.
    /// Un vrai joueur rapporte bien plus : lui seul sert les clients du jour.
    /// </summary>
    public static class Helpers
    {
        /// <summary>Leur paie, en pour cent de leurs ventes : deux cinquièmes de ce qui reste une fois les marchandises payées (proposé).</summary>
        public const int PayPercent = 24;

        /// <summary>Embauche : sa formation, en jours de ses ventes (proposé).</summary>
        public const int TrainingDays = 3;

        /// <summary>Après un arrêt du serveur, ils n'ont travaillé qu'un jour réel au plus.</summary>
        public const int MostDays = GameClock.DaysPerRealDay;

        static readonly string[] Names =
        {
            "Awa", "Koffi", "Mariam", "Yao", "Adjoua", "Ibrahim", "Affoué", "Seydou", "Aya", "Konan", "Fatou", "Kouadio", "Aminata", "Brou", "Rokia", "Serge", "Akissi", "Moussa", "Nadège", "Drissa", "Clarisse", "Éric", "Salimata", "Hervé"
        };

        /// <summary>Le prénom du PNJ de ce rang, toujours le même dans cette entreprise.</summary>
        public static string NameOf(string companyId, int rank)
        {
            int start = 0;
            foreach (char letter in companyId) start = (start * 31 + letter) % Names.Length;
            return Names[(start + rank * 5) % Names.Length];
        }

        /// <summary>Ce que vend un seul PNJ par jour de jeu.</summary>
        public static int SalesOfOne(CompanyKind kind, CompanyStage stage) => stage.DayLimit / 100 * kind.HelperPercent / stage.MaxHelpers / 50 * 50;
        public static int PayOf(int sales) => (int)((long)sales * PayPercent / 100);
        public static int HireCost(CompanyKind kind, CompanyStage stage) => SalesOfOne(kind, stage) * TrainingDays;
    }
}
