using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Ce qu'un forfait permet, et ce qu'une action consomme.</summary>
    public enum Usage { Message, Call, Data }

    /// <summary>Opérateur fictif. Rien ne vient d'une vraie marque : ni nom, ni couleur, ni slogan.</summary>
    public sealed class Operator
    {
        public string Id, Name, Slogan;

        /// <summary>Première lettre de ses numéros : aucun vrai numéro ne commence par une lettre.</summary>
        public string Prefix;
        public int SimPrice;

        /// <summary>Hors forfait : prix d'un message, d'une minute d'appel et d'un mégaoctet.</summary>
        public int MessagePrice, CallPrice, DataPrice;

        /// <summary>Prix de ses forfaits, 100 = le tarif de base, et ce qu'ils contiennent.</summary>
        public int PlanPrice, PlanVolume;

        /// <summary>Réseau saturé tous les soirs.</summary>
        public bool IsBusyAtNight;

        /// <summary>Communes où il capte mal.</summary>
        public string[] WeakIn = Array.Empty<string>();

        const float EveningStart = 18f, EveningEnd = 22f;

        public static readonly IReadOnlyList<Operator> All = new[]
        {
            new Operator { Id = "mandarine", Name = "Mandarine", Slogan = "Pressé jusqu'à la dernière unité", Prefix = "M", SimPrice = 1000,
                MessagePrice = 15, CallPrice = 40, DataPrice = 15, PlanPrice = 130, PlanVolume = 100 },
            new Operator { Id = "atn", Name = "ATN", Slogan = "Restez en ligne. Longtemps.", Prefix = "A", SimPrice = 500,
                MessagePrice = 10, CallPrice = 30, DataPrice = 10, PlanPrice = 100, PlanVolume = 160, IsBusyAtNight = true },
            new Operator { Id = "bouj", Name = "Bouj", Slogan = "On bouge. Le réseau aussi.", Prefix = "B", SimPrice = 200,
                MessagePrice = 5, CallPrice = 20, DataPrice = 5, PlanPrice = 70, PlanVolume = 100, WeakIn = new[] { "attecoube", "bingerville", "port-bouet", "koumassi" } },
        };

        /// <summary>De 1 (ça coupe) à 3 barres.</summary>
        public int Signal(string communeId, float hour) =>
            IsBusyAtNight && hour >= EveningStart && hour < EveningEnd || Array.IndexOf(WeakIn, communeId) >= 0 ? 1 : 3;

        public int PriceOf(Usage usage) => usage == Usage.Message ? MessagePrice : usage == Usage.Call ? CallPrice : DataPrice;

        public static Operator Find(string id)
        {
            foreach (Operator candidate in All)
                if (candidate.Id == id) return candidate;
            return null;
        }
    }

    /// <summary>Appareil vendu en agence. Personne n'en a au début du jeu.</summary>
    public sealed class Handset
    {
        public string Id, Name, Description;
        public int Price;

        /// <summary>Faux pour un téléphone à touches : appels et messages, ni La Vague ni applications.</summary>
        public bool IsSmart;

        /// <summary>Barres gagnées quand le réseau est faible.</summary>
        public int ExtraSignal;

        public static readonly IReadOnlyList<Handset> All = new[]
        {
            new Handset { Id = "brique", Name = "La Brique", Description = "Appels et messages", Price = 10000 },
            new Handset { Id = "occasion", Name = "Presque Neuf", Description = "Smartphone d'occasion", Price = 45000, IsSmart = true },
            new Handset { Id = "neuf", Name = "Galère Zéro", Description = "Smartphone neuf, capte mieux", Price = 150000, IsSmart = true, ExtraSignal = 1 },
        };

        public static Handset Find(string id)
        {
            foreach (Handset handset in All)
                if (handset.Id == id) return handset;
            return null;
        }
    }

    /// <summary>Forfait vendu par un opérateur. Un mois de jeu dure quatre jours réels.</summary>
    public sealed class Plan
    {
        public string Id, Name;
        public Operator Operator;
        public int Days, Price;
        public int Messages, Minutes, Megabytes;

        public string Length => Days == 1 ? "1 jour" : Days == GameClock.DaysPerMonth ? "1 mois" : $"{Days} jours";

        // Pour chaque durée : jours, prix de base et volume par rapport à une journée.
        // Les forfaits du mois gardent leur ancien nom, pour ceux qui en ont déjà un.
        const int OldMonth = 7;
        static readonly int[][] Lengths = { new[] { 1, 200, 1 }, new[] { 3, 500, 3 }, new[] { GameClock.DaysPerMonth, 1000, 8 } };

        public static readonly IReadOnlyList<Plan> All = Build();

        static List<Plan> Build()
        {
            var plans = new List<Plan>();
            foreach (Operator seller in Operator.All)
                foreach (int[] length in Lengths)
                {
                    plans.Add(Make(seller, length, "messages", "Messages", 60, 50, 0, 0));
                    plans.Add(Make(seller, length, "appels", "Appels", 100, 0, 20, 0));
                    plans.Add(Make(seller, length, "internet", "Internet", 100, 0, 0, 100));
                    plans.Add(Make(seller, length, "mixte", "Mixte", 200, 40, 15, 80));
                }
            return plans;
        }

        static Plan Make(Operator seller, int[] length, string id, string name, int price, int messages, int minutes, int megabytes)
        {
            int volume = length[2] * seller.PlanVolume;
            return new Plan
            {
                Id = $"{seller.Id}-{id}-{(length[0] == GameClock.DaysPerMonth ? OldMonth : length[0])}", Name = name, Operator = seller, Days = length[0],
                Price = Round(length[1] * price / 100 * seller.PlanPrice / 100),
                Messages = messages * volume / 100, Minutes = minutes * volume / 100, Megabytes = megabytes * volume / 100
            };
        }

        /// <summary>Un prix que l'on peut payer en pièces.</summary>
        static int Round(int price) => (price + 24) / 25 * 25;

        public static Plan Find(string id)
        {
            foreach (Plan plan in All)
                if (plan.Id == id) return plan;
            return null;
        }
    }
}
