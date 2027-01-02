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
        public const int WorkDaysPerWeek = 5;
        public const int MaxLevel = 5;

        public string Id;
        public string Name;
        public string CommuneId;
        public int MonthlyPay;
        public int StartHour;
        public int EndHour;
        public Education Required;

        /// <summary>Filière du diplôme demandé ; null si le bac suffit, ou si toutes les filières conviennent.</summary>
        public StudyField Field;

        /// <summary>Compétence demandée et son niveau ; null si aucune. Chaque journée de travail l'améliore.</summary>
        public Skill? Craft;
        public int CraftLevel;

        /// <summary>Mise de départ pour se lancer à son compte.</summary>
        public int Investment;

        /// <summary>Payé chaque soir (informel) plutôt qu'en fin de mois.</summary>
        public bool PaidDaily;

        /// <summary>Métier illégal : payé en liquide, et chaque journée laisse ce nombre d'indices (voir Law).</summary>
        public int Clues;
        public bool IsIllegal => Clues > 0;

        /// <summary>Fermé à ceux qui ont un casier.</summary>
        public bool NeedsCleanRecord;

        /// <summary>Demande le permis de conduire.</summary>
        public bool NeedsLicence;

        /// <summary>Prix du concours d'entrée ; 0 s'il n'y en a pas.</summary>
        public int ExamFee;

        /// <summary>Les grades d'un corps en uniforme ; les titres des autres métiers sont dans Promotion.</summary>
        public string[] Grades;

        public const string PoliceId = "police", FireId = "pompier";
        public bool IsPolice => Id == PoliceId;

        public int PayAtLevel(int level) => MonthlyPay / 100 * Promotion.PercentAt(level);

        public static readonly IReadOnlyList<Job> All = new[]
        {
            new Job { Id = "gardien", Name = "Agent de sécurité", CommuneId = "plateau", MonthlyPay = 75000, StartHour = 7, EndHour = 17 },
            new Job { Id = "apprenti", Name = "Apprenti gbaka", CommuneId = "adjame", MonthlyPay = 100000, StartHour = 6, EndHour = 16, PaidDaily = true },
            new Job { Id = "livreur", Name = "Livreur à moto", CommuneId = "marcory", MonthlyPay = 140000, StartHour = 9, EndHour = 19, PaidDaily = true },
            new Job { Id = "coiffure", Name = "Coiffure et tresses", CommuneId = "treichville", MonthlyPay = 150000, StartHour = 9, EndHour = 18, PaidDaily = true },
            new Job { Id = "garba", Name = "Mon point de garba", CommuneId = "yopougon", MonthlyPay = 300000, StartHour = 8, EndHour = 19, PaidDaily = true, Investment = 250000 },
            new Job { Id = "caisse", Name = "Caisse en supermarché", CommuneId = "cocody", MonthlyPay = 110000, StartHour = 8, EndHour = 17, Required = Education.Bac },
            new Job { Id = PoliceId, Name = "Police municipale", CommuneId = "plateau", MonthlyPay = 180000, StartHour = 8, EndHour = 18, ExamFee = 10000, NeedsCleanRecord = true,
                Grades = new[] { "Gardien de la paix", "Brigadier", "Sergent", "Adjudant", "Commissaire" } },

            new Job { Id = "ambulancier", Name = "Ambulancier", CommuneId = "treichville", MonthlyPay = 150000, StartHour = 7, EndHour = 17, Required = Education.Bac, NeedsLicence = true },
            new Job { Id = "etat_civil", Name = "État civil", CommuneId = "cocody", MonthlyPay = 130000, StartHour = 8, EndHour = 16, Required = Education.Bac, NeedsCleanRecord = true },
            new Job { Id = "comptable", Name = "Comptable", CommuneId = "plateau", MonthlyPay = 220000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Finance },
            new Job { Id = "controleur", Name = "Contrôle de gestion", CommuneId = "plateau", MonthlyPay = 300000, StartHour = 8, EndHour = 17, Required = Education.Licence, Field = StudyField.Finance },
            new Job { Id = "banque", NeedsCleanRecord = true, Name = "Banque d'affaires", CommuneId = "plateau", MonthlyPay = 450000, StartHour = 8, EndHour = 18, Required = Education.Master, Field = StudyField.Finance },
            new Job { Id = "directeur", Name = "Direction financière", CommuneId = "plateau", MonthlyPay = 700000, StartHour = 9, EndHour = 18, Required = Education.Doctorat, Field = StudyField.Finance },

            new Job { Id = "soignant", Name = "Aide aux soins", CommuneId = "treichville", MonthlyPay = 180000, StartHour = 7, EndHour = 16, Required = Education.Bts, Field = StudyField.Health },
            new Job { Id = "infirmier", Name = "Soins infirmiers", CommuneId = "treichville", MonthlyPay = 260000, StartHour = 7, EndHour = 17, Required = Education.Licence, Field = StudyField.Health },
            new Job { Id = "pharmacien", Name = "Pharmacie", CommuneId = "cocody", MonthlyPay = 450000, StartHour = 8, EndHour = 18, Required = Education.Master, Field = StudyField.Health },
            new Job { Id = "medecin", Name = "Médecine", CommuneId = "cocody", MonthlyPay = 750000, StartHour = 8, EndHour = 18, Required = Education.Doctorat, Field = StudyField.Health },

            new Job { Id = "technicien", Name = "Dépannage informatique", CommuneId = "adjame", MonthlyPay = 200000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Computing },
            new Job { Id = "developpeur", Name = "Développement", CommuneId = "cocody", MonthlyPay = 300000, StartHour = 9, EndHour = 18, Required = Education.Licence, Field = StudyField.Computing },
            new Job { Id = "ingenieur", Name = "Ingénierie logicielle", CommuneId = "cocody", MonthlyPay = 480000, StartHour = 9, EndHour = 18, Required = Education.Master, Field = StudyField.Computing },
            new Job { Id = "chercheur", Name = "Recherche en IA", CommuneId = "cocody", MonthlyPay = 700000, StartHour = 9, EndHour = 17, Required = Education.Doctorat, Field = StudyField.Computing },

            // Informatique, filières ajoutées le 31 décembre 2026 : salaires proposés.
            new Job { Id = "cybercafe", Name = "Gérant de cybercafé", CommuneId = "yopougon", MonthlyPay = 110000, StartHour = 9, EndHour = 19, PaidDaily = true },
            new Job { Id = "saisie", Name = "Opérateur de saisie", CommuneId = "plateau", MonthlyPay = 105000, StartHour = 8, EndHour = 16, Required = Education.Bac },
            new Job { Id = "telephones", Name = "Réparateur de téléphones", CommuneId = "adjame", MonthlyPay = 165000, StartHour = 9, EndHour = 18, PaidDaily = true, Craft = Skill.Repair, CraftLevel = 2 },
            new Job { Id = "donnees", Name = "Analyste de données", CommuneId = "plateau", MonthlyPay = 310000, StartHour = 8, EndHour = 17, Required = Education.Licence, Field = StudyField.Computing },
            new Job { Id = "chef_projet", Name = "Chef de projet informatique", CommuneId = "plateau", MonthlyPay = 490000, StartHour = 8, EndHour = 18, Required = Education.Master, Field = StudyField.Computing },
            new Job { Id = "reseau", Name = "Technicien réseau", CommuneId = "marcory", MonthlyPay = 210000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Networks },
            new Job { Id = "systeme", Name = "Administrateur système", CommuneId = "plateau", MonthlyPay = 310000, StartHour = 8, EndHour = 17, Required = Education.Licence, Field = StudyField.Networks },
            new Job { Id = "cybersecurite", NeedsCleanRecord = true, Name = "Expert en cybersécurité", CommuneId = "plateau", MonthlyPay = 500000, StartHour = 9, EndHour = 18, Required = Education.Master, Field = StudyField.Networks },
            new Job { Id = "securite_info", NeedsCleanRecord = true, Name = "Direction de la cybersécurité", CommuneId = "plateau", MonthlyPay = 720000, StartHour = 9, EndHour = 18, Required = Education.Doctorat, Field = StudyField.Networks },
            new Job { Id = "webdesign", Name = "Graphiste web", CommuneId = "marcory", MonthlyPay = 200000, StartHour = 9, EndHour = 17, Required = Education.Bts, Field = StudyField.Digital },
            new Job { Id = "mobile", Name = "Développement d'applications", CommuneId = "cocody", MonthlyPay = 310000, StartHour = 9, EndHour = 18, Required = Education.Licence, Field = StudyField.Digital },
            new Job { Id = "jeux_video", Name = "Création de jeux vidéo", CommuneId = "cocody", MonthlyPay = 480000, StartHour = 10, EndHour = 19, Required = Education.Master, Field = StudyField.Digital },
            new Job { Id = "studio", Name = "Direction de studio", CommuneId = "cocody", MonthlyPay = 700000, StartHour = 10, EndHour = 19, Required = Education.Doctorat, Field = StudyField.Digital },

            new Job { Id = "juriste", Name = "Assistance juridique", CommuneId = "plateau", MonthlyPay = 200000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Law },
            new Job { Id = "clerc", Name = "Étude de notaire", CommuneId = "plateau", MonthlyPay = 290000, StartHour = 8, EndHour = 17, Required = Education.Licence, Field = StudyField.Law },
            new Job { Id = "avocat", Name = "Avocat au barreau", CommuneId = "plateau", MonthlyPay = 480000, StartHour = 9, EndHour = 18, Required = Education.Master, Field = StudyField.Law },
            new Job { Id = "magistrat", NeedsCleanRecord = true, Name = "Magistrature", CommuneId = "plateau", MonthlyPay = 700000, StartHour = 8, EndHour = 16, Required = Education.Doctorat, Field = StudyField.Law },

            new Job { Id = "animateur", Name = "Animation scolaire", CommuneId = "abobo", MonthlyPay = 160000, StartHour = 8, EndHour = 15, Required = Education.Bts, Field = StudyField.Teaching },
            new Job { Id = "enseignant", Name = "Enseignement", CommuneId = "yopougon", MonthlyPay = 240000, StartHour = 7, EndHour = 15, Required = Education.Licence, Field = StudyField.Teaching },
            new Job { Id = "proviseur", Name = "Direction de lycée", CommuneId = "yopougon", MonthlyPay = 400000, StartHour = 7, EndHour = 16, Required = Education.Master, Field = StudyField.Teaching },
            new Job { Id = "professeur", Name = "Professorat d'université", CommuneId = "cocody", MonthlyPay = 650000, StartHour = 9, EndHour = 16, Required = Education.Doctorat, Field = StudyField.Teaching },

            // Sans diplôme, mais il faut savoir faire : le deuxième de chaque compétence se fait à son compte ou dans un grand établissement.
            new Job { Id = "cuisinier", Name = "Cuisine en maquis", CommuneId = "marcory", MonthlyPay = 170000, StartHour = 11, EndHour = 21, PaidDaily = true, Craft = Skill.Cooking, CraftLevel = 3 },
            new Job { Id = "chef", Name = "Cuisine d'hôtel", CommuneId = "plateau", MonthlyPay = 340000, StartHour = 10, EndHour = 20, Craft = Skill.Cooking, CraftLevel = 7 },
            new Job { Id = "pecheur", Name = "Pêche en pirogue", CommuneId = "port-bouet", MonthlyPay = 160000, StartHour = 5, EndHour = 13, PaidDaily = true, Craft = Skill.Fishing, CraftLevel = 3 },
            new Job { Id = "mareyeur", Name = "Vente de poisson en gros", CommuneId = "treichville", MonthlyPay = 330000, StartHour = 5, EndHour = 14, PaidDaily = true, Investment = 300000, Craft = Skill.Fishing, CraftLevel = 6 },
            new Job { Id = "mecanicien", Name = "Mécanicien auto", CommuneId = "adjame", MonthlyPay = 170000, StartHour = 8, EndHour = 17, PaidDaily = true, Craft = Skill.Repair, CraftLevel = 2 },
            new Job { Id = "frigoriste", Name = "Dépannage de frigos", CommuneId = "adjame", MonthlyPay = 180000, StartHour = 8, EndHour = 17, PaidDaily = true, Craft = Skill.Repair, CraftLevel = 3 },
            new Job { Id = "atelier", Name = "Mon atelier de réparation", CommuneId = "koumassi", MonthlyPay = 340000, StartHour = 8, EndHour = 18, PaidDaily = true, Investment = 350000, Craft = Skill.Repair, CraftLevel = 6 },
            new Job { Id = "jardinier", Name = "Jardins de villas", CommuneId = "cocody", MonthlyPay = 145000, StartHour = 7, EndHour = 15, Craft = Skill.Gardening, CraftLevel = 2 },
            new Job { Id = "maraicher", Name = "Mes planches de légumes", CommuneId = "bingerville", MonthlyPay = 310000, StartHour = 6, EndHour = 15, PaidDaily = true, Investment = 250000, Craft = Skill.Gardening, CraftLevel = 6 },

            // Vague 5 : salaires proposés. Un diplôme sans filière accepte toutes les filières.
            new Job { Id = "pompier", Name = "Sapeur-pompier", CommuneId = "adjame", MonthlyPay = 190000, StartHour = 7, EndHour = 18, ExamFee = 10000, NeedsCleanRecord = true,
                Grades = new[] { "Sapeur", "Caporal", "Sergent", "Adjudant", "Lieutenant" } },
            new Job { Id = "sage_femme", Name = "Sage-femme", CommuneId = "treichville", MonthlyPay = 270000, StartHour = 7, EndHour = 17, Required = Education.Licence, Field = StudyField.Health },
            new Job { Id = "urgentiste", Name = "Médecin urgentiste", CommuneId = "treichville", MonthlyPay = 760000, StartHour = 8, EndHour = 19, Required = Education.Doctorat, Field = StudyField.Health },
            new Job { Id = "chirurgien", Name = "Chirurgie", CommuneId = "cocody", MonthlyPay = 850000, StartHour = 8, EndHour = 19, Required = Education.Doctorat, Field = StudyField.Health },

            new Job { Id = "agent_immo", Name = "Agent immobilier", CommuneId = "cocody", MonthlyPay = 115000, StartHour = 9, EndHour = 18 },
            new Job { Id = "notaire", Name = "Notaire", CommuneId = "plateau", MonthlyPay = 520000, StartHour = 9, EndHour = 17, Required = Education.Master, Field = StudyField.Law, NeedsCleanRecord = true },
            new Job { Id = "architecte", Name = "Architecte", CommuneId = "cocody", MonthlyPay = 460000, StartHour = 8, EndHour = 18, Required = Education.Master },
            new Job { Id = "chantier", Name = "Chef de chantier", CommuneId = "bingerville", MonthlyPay = 290000, StartHour = 7, EndHour = 17, Craft = Skill.Repair, CraftLevel = 5 },

            new Job { Id = "electricien", Name = "Électricien", CommuneId = "koumassi", MonthlyPay = 190000, StartHour = 8, EndHour = 17, PaidDaily = true, Craft = Skill.Repair, CraftLevel = 3 },
            new Job { Id = "telecom", Name = "Technicien télécom", CommuneId = "marcory", MonthlyPay = 220000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Computing },
            new Job { Id = "plombier", Name = "Plombier", CommuneId = "yopougon", MonthlyPay = 165000, StartHour = 8, EndHour = 17, PaidDaily = true, Craft = Skill.Repair, CraftLevel = 2 },
            new Job { Id = "eboueur", Name = "Éboueur", CommuneId = "abobo", MonthlyPay = 95000, StartHour = 5, EndHour = 13 },

            new Job { Id = "chef_gare", Name = "Chef de gare", CommuneId = "adjame", MonthlyPay = 120000, StartHour = 5, EndHour = 15 },
            new Job { Id = "docker", Name = "Docker", CommuneId = "treichville", MonthlyPay = 115000, StartHour = 6, EndHour = 15, PaidDaily = true },
            new Job { Id = "cariste", Name = "Cariste", CommuneId = "port-bouet", MonthlyPay = 140000, StartHour = 7, EndHour = 16, NeedsLicence = true },
            new Job { Id = "transitaire", Name = "Transitaire", CommuneId = "port-bouet", MonthlyPay = 230000, StartHour = 8, EndHour = 17, Required = Education.Bts, Field = StudyField.Finance },

            new Job { Id = "journaliste", Name = "Journaliste", CommuneId = "plateau", MonthlyPay = 240000, StartHour = 8, EndHour = 18, Required = Education.Licence },
            new Job { Id = "radio", Name = "Animateur radio", CommuneId = "cocody", MonthlyPay = 190000, StartHour = 6, EndHour = 14, Required = Education.Bts },
            new Job { Id = "photographe", Name = "Photographe", CommuneId = "treichville", MonthlyPay = 190000, StartHour = 10, EndHour = 19, PaidDaily = true, Investment = 150000 },
            new Job { Id = "dj", Name = "DJ", CommuneId = "marcory", MonthlyPay = 210000, StartHour = 14, EndHour = 22, PaidDaily = true, Investment = 200000 },

            new Job { Id = "vulcanisateur", Name = "Vulcanisateur", CommuneId = "abobo", MonthlyPay = 115000, StartHour = 7, EndHour = 18, PaidDaily = true, Craft = Skill.Repair, CraftLevel = 1 },
            new Job { Id = "couturier", Name = "Couturier", CommuneId = "treichville", MonthlyPay = 180000, StartHour = 8, EndHour = 18, PaidDaily = true, Investment = 120000 },
            new Job { Id = "cireur", Name = "Cireur de chaussures", CommuneId = "plateau", MonthlyPay = 75000, StartHour = 7, EndHour = 16, PaidDaily = true },
            new Job { Id = "menuisier", Name = "Menuisier", CommuneId = "attecoube", MonthlyPay = 200000, StartHour = 8, EndHour = 17, PaidDaily = true, Craft = Skill.Repair, CraftLevel = 4 },
            new Job { Id = "soudeur", Name = "Soudeur", CommuneId = "koumassi", MonthlyPay = 210000, StartHour = 8, EndHour = 17, PaidDaily = true, Craft = Skill.Repair, CraftLevel = 4 },
            new Job { Id = "vendeur_marche", Name = "Vente au marché", CommuneId = "adjame", MonthlyPay = 140000, StartHour = 6, EndHour = 17, PaidDaily = true, Investment = 60000 },

            new Job { Id = "instituteur", Name = "Instituteur", CommuneId = "abobo", MonthlyPay = 175000, StartHour = 7, EndHour = 15, Required = Education.Bts, Field = StudyField.Teaching },
            new Job { Id = "college", Name = "Professeur de collège", CommuneId = "koumassi", MonthlyPay = 250000, StartHour = 7, EndHour = 16, Required = Education.Licence, Field = StudyField.Teaching },
            new Job { Id = "moniteur", Name = "Moniteur d'auto-école", CommuneId = "marcory", MonthlyPay = 150000, StartHour = 8, EndHour = 17, NeedsLicence = true },
            new Job { Id = "huissier", Name = "Huissier de justice", CommuneId = "plateau", MonthlyPay = 300000, StartHour = 8, EndHour = 17, Required = Education.Licence, Field = StudyField.Law, NeedsCleanRecord = true },

            // Illégaux : environ deux fois mieux payés qu'un métier sans diplôme, jusqu'au jour où l'on se fait prendre.
            new Job { Id = "billets", Name = "Faux billets de concert", CommuneId = "treichville", MonthlyPay = 260000, StartHour = 15, EndHour = 22, PaidDaily = true, Clues = 16 },
            new Job { Id = "contrefacon", Name = "Contrefaçon", CommuneId = "adjame", MonthlyPay = 300000, StartHour = 9, EndHour = 18, PaidDaily = true, Clues = 18 },
            new Job { Id = "arnaque", Name = "Arnaque en ligne", CommuneId = "yopougon", MonthlyPay = 360000, StartHour = 13, EndHour = 22, PaidDaily = true, Clues = 22 },
            new Job { Id = "essence", Name = "Trafic d'essence", CommuneId = "port-bouet", MonthlyPay = 420000, StartHour = 10, EndHour = 20, PaidDaily = true, Clues = 26 },
        };

        /// <summary>Métier qu'un diplôme ouvre dans une filière.</summary>
        public static Job For(StudyField field, Education level)
        {
            foreach (Job job in All)
                if (job.Field == field && job.Required == level) return job;
            return null;
        }

        /// <summary>Combien de métiers ce diplôme ouvre, dans cette filière.</summary>
        public static int CountFor(StudyField field, Education level)
        {
            int count = 0;
            foreach (Job job in All)
                if (job.Field == field && job.Required == level) count++;
            return count;
        }

        /// <summary>Combien de métiers cette filière ouvre en tout.</summary>
        public static int CountFor(StudyField field)
        {
            int count = 0;
            foreach (Job job in All)
                if (job.Field == field) count++;
            return count;
        }

        public static Job Find(string id)
        {
            foreach (Job job in All)
                if (job.Id == id) return job;
            return null;
        }
    }
}
