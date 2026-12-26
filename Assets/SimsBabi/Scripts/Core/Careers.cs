using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Tout le monde commence au même point ; le reste se gagne.</summary>
    public sealed class StartPoint
    {
        public int Money;
        public Education Education;

        public static readonly StartPoint Default = new StartPoint { Money = 300000, Education = Education.Bac };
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

        /// <summary>Filière du diplôme demandé ; null si le bac suffit.</summary>
        public StudyField Field;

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

            new Job { Id = "comptable", Name = "Comptable", CommuneId = "plateau", MonthlyPay = 220000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Finance },
            new Job { Id = "controleur", Name = "Contrôle de gestion", CommuneId = "plateau", MonthlyPay = 300000, StartHour = 8, EndHour = 17, Required = Education.Licence, Field = StudyField.Finance },
            new Job { Id = "banque", Name = "Banque d'affaires", CommuneId = "plateau", MonthlyPay = 450000, StartHour = 8, EndHour = 18, Required = Education.Master, Field = StudyField.Finance },
            new Job { Id = "directeur", Name = "Direction financière", CommuneId = "plateau", MonthlyPay = 700000, StartHour = 9, EndHour = 18, Required = Education.Doctorat, Field = StudyField.Finance },

            new Job { Id = "soignant", Name = "Aide aux soins", CommuneId = "treichville", MonthlyPay = 180000, StartHour = 7, EndHour = 16, Required = Education.Bts, Field = StudyField.Health },
            new Job { Id = "infirmier", Name = "Soins infirmiers", CommuneId = "treichville", MonthlyPay = 260000, StartHour = 7, EndHour = 17, Required = Education.Licence, Field = StudyField.Health },
            new Job { Id = "pharmacien", Name = "Pharmacie", CommuneId = "cocody", MonthlyPay = 450000, StartHour = 8, EndHour = 18, Required = Education.Master, Field = StudyField.Health },
            new Job { Id = "medecin", Name = "Médecine", CommuneId = "cocody", MonthlyPay = 750000, StartHour = 8, EndHour = 18, Required = Education.Doctorat, Field = StudyField.Health },

            new Job { Id = "technicien", Name = "Dépannage informatique", CommuneId = "adjame", MonthlyPay = 200000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Computing },
            new Job { Id = "developpeur", Name = "Développement", CommuneId = "cocody", MonthlyPay = 300000, StartHour = 9, EndHour = 18, Required = Education.Licence, Field = StudyField.Computing },
            new Job { Id = "ingenieur", Name = "Ingénierie logicielle", CommuneId = "cocody", MonthlyPay = 480000, StartHour = 9, EndHour = 18, Required = Education.Master, Field = StudyField.Computing },
            new Job { Id = "chercheur", Name = "Recherche en IA", CommuneId = "cocody", MonthlyPay = 700000, StartHour = 9, EndHour = 17, Required = Education.Doctorat, Field = StudyField.Computing },

            new Job { Id = "juriste", Name = "Assistance juridique", CommuneId = "plateau", MonthlyPay = 200000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Law },
            new Job { Id = "clerc", Name = "Étude de notaire", CommuneId = "plateau", MonthlyPay = 290000, StartHour = 8, EndHour = 17, Required = Education.Licence, Field = StudyField.Law },
            new Job { Id = "avocat", Name = "Avocat au barreau", CommuneId = "plateau", MonthlyPay = 480000, StartHour = 9, EndHour = 18, Required = Education.Master, Field = StudyField.Law },
            new Job { Id = "magistrat", Name = "Magistrature", CommuneId = "plateau", MonthlyPay = 700000, StartHour = 8, EndHour = 16, Required = Education.Doctorat, Field = StudyField.Law },

            new Job { Id = "animateur", Name = "Animation scolaire", CommuneId = "abobo", MonthlyPay = 160000, StartHour = 8, EndHour = 15, Required = Education.Bts, Field = StudyField.Teaching },
            new Job { Id = "enseignant", Name = "Enseignement", CommuneId = "yopougon", MonthlyPay = 240000, StartHour = 7, EndHour = 15, Required = Education.Licence, Field = StudyField.Teaching },
            new Job { Id = "proviseur", Name = "Direction de lycée", CommuneId = "yopougon", MonthlyPay = 400000, StartHour = 7, EndHour = 16, Required = Education.Master, Field = StudyField.Teaching },
            new Job { Id = "professeur", Name = "Professorat d'université", CommuneId = "cocody", MonthlyPay = 650000, StartHour = 9, EndHour = 16, Required = Education.Doctorat, Field = StudyField.Teaching },
        };

        /// <summary>Métier qu'un diplôme ouvre dans une filière.</summary>
        public static Job For(StudyField field, Education level)
        {
            foreach (Job job in All)
                if (job.Field == field && job.Required == level) return job;
            return null;
        }

        public static Job Find(string id)
        {
            foreach (Job job in All)
                if (job.Id == id) return job;
            return null;
        }
    }
}
