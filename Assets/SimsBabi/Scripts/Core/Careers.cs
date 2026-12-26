using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum Education { None, Bac, Bac2, Master }

    /// <summary>Point de départ : l'argent en poche et le niveau d'études.</summary>
    public sealed class StartProfile
    {
        public string Id;
        public string Name;
        public string Description;
        public int Money;
        public Education Education;

        public static readonly IReadOnlyList<StartProfile> All = new[]
        {
            new StartProfile { Id = "village", Name = "Fraîchement arrivé du village", Money = 200000, Education = Education.None,
                Description = "Un sac, un contact à Abidjan et beaucoup de courage." },
            new StartProfile { Id = "etudiant", Name = "Étudiant", Money = 350000, Education = Education.Bac,
                Description = "Le bac en poche, la famille a cotisé pour t'aider." },
            new StartProfile { Id = "diplome", Name = "Jeune diplômé", Money = 700000, Education = Education.Master,
                Description = "Master validé. Reste à trouver l'emploi qui va avec." },
            new StartProfile { Id = "binguiste", Name = "Binguiste de retour", Money = 4000000, Education = Education.Bac2,
                Description = "Des années en Europe, des économies et toute la famille qui t'attend." },
        };

        public static string Label(Education level)
        {
            switch (level)
            {
                case Education.Bac: return "Bac";
                case Education.Bac2: return "Bac +2";
                case Education.Master: return "Master";
                default: return "Sans diplôme";
            }
        }
    }

    public sealed class Job
    {
        public const int WorkDaysPerMonth = 5;
        public const int MaxLevel = 5;

        public string Id;
        public string Name;
        public string CommuneId;
        public int MonthlyPay;
        public int StartHour;
        public int EndHour;
        public Education Required;

        /// <summary>Mise de départ pour se lancer à son compte.</summary>
        public int Investment;

        /// <summary>Payé chaque soir (informel) plutôt qu'en fin de mois.</summary>
        public bool PaidDaily;

        /// <summary>+10 % par échelon.</summary>
        public int PayAtLevel(int level) => MonthlyPay * (10 + level - 1) / 10;

        public static readonly IReadOnlyList<Job> All = new[]
        {
            new Job { Id = "gardien", Name = "Agent de sécurité", CommuneId = "plateau", MonthlyPay = 75000, StartHour = 7, EndHour = 17 },
            new Job { Id = "apprenti", Name = "Apprenti gbaka", CommuneId = "adjame", MonthlyPay = 100000, StartHour = 6, EndHour = 16, PaidDaily = true },
            new Job { Id = "livreur", Name = "Livreur à moto", CommuneId = "marcory", MonthlyPay = 140000, StartHour = 9, EndHour = 19, PaidDaily = true },
            new Job { Id = "coiffure", Name = "Coiffure et tresses", CommuneId = "treichville", MonthlyPay = 150000, StartHour = 9, EndHour = 18, PaidDaily = true },
            new Job { Id = "garba", Name = "Mon point de garba", CommuneId = "yopougon", MonthlyPay = 300000, StartHour = 8, EndHour = 19, PaidDaily = true, Investment = 250000 },
            new Job { Id = "caisse", Name = "Caisse en supermarché", CommuneId = "cocody", MonthlyPay = 110000, StartHour = 8, EndHour = 17, Required = Education.Bac },
            new Job { Id = "enseignant", Name = "Enseignant du privé", CommuneId = "yopougon", MonthlyPay = 175000, StartHour = 7, EndHour = 15, Required = Education.Bac2 },
            new Job { Id = "comptable", Name = "Comptable", CommuneId = "plateau", MonthlyPay = 220000, StartHour = 8, EndHour = 17, Required = Education.Bac2 },
            new Job { Id = "developpeur", Name = "Développeur junior", CommuneId = "cocody", MonthlyPay = 300000, StartHour = 9, EndHour = 18, Required = Education.Master },
            new Job { Id = "banque", Name = "Conseiller en banque", CommuneId = "plateau", MonthlyPay = 350000, StartHour = 8, EndHour = 17, Required = Education.Master },
        };

        public static Job Find(string id)
        {
            foreach (Job job in All)
                if (job.Id == id) return job;
            return null;
        }
    }
}
