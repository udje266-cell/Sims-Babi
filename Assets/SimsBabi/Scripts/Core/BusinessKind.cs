using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Une façon de tenir le commerce. Chacune plaît à un public : quartier populaire, moyen ou chic, dans cet ordre.</summary>
    public sealed class BusinessOption
    {
        public readonly string Name, Detail;

        public BusinessOption(string name, string detail)
        {
            Name = name;
            Detail = detail;
        }
    }

    /// <summary>Un ennui qui baisse la recette tant qu'il n'est pas réglé.</summary>
    public sealed class BusinessTrouble
    {
        public readonly string Text, Fix;

        /// <summary>Ce que coûte la solution, en jours de bénéfice habituel.</summary>
        public readonly float Days;

        public BusinessTrouble(string text, string fix, float days)
        {
            Text = text;
            Fix = fix;
            Days = days;
        }
    }

    /// <summary>Un des dix commerces à acheter. Prix et bénéfices proposés le 26 décembre 2026 ; tout se règle dans ce tableau.</summary>
    public sealed class BusinessKind
    {
        public string Id, Name, Trade, Icon, StockName;

        /// <summary>Prix d'achat, puis bénéfice d'un mois de jeu ordinaire au niveau 1, impôts payés, sans gérant.</summary>
        public int Price, Monthly;
        public int Staff, DailyWage;

        /// <summary>Part de la recette dépensée en marchandises.</summary>
        public float StockShare;

        /// <summary>Écart au hasard du bénéfice d'un jour à l'autre, en part de ce bénéfice. Au-dessus de 1, certains jours perdent de l'argent.</summary>
        public float Swing = 0.2f;

        /// <summary>Communes où il marche un peu mieux.</summary>
        public string[] BestCommunes = { };
        public BusinessOption[] Options;
        public BusinessTrouble[] Troubles;

        /// <summary>L'atout qui augmente le bénéfice de 10 %, jamais obligatoire.</summary>
        public string AssetName;
        public Func<World, bool> HasAsset;

        const int HandyLevel = 3;
        static bool Is(World world, Skill skill) => world.Skills.Level(skill) >= HandyLevel;
        static bool Knows(World world, StudyField field, Education level) => world.LevelIn(field) >= level;

        public static readonly IReadOnlyList<BusinessKind> All = new[]
        {
            new BusinessKind
            {
                Id = "coiffure", Name = "Tresses Sans Stress", Trade = "Salon de coiffure", Icon = "humeur", StockName = "mèches et produits",
                Price = 3000000, Monthly = 300000, Staff = 2, DailyWage = 9000, StockShare = 0.18f, BestCommunes = new[] { "treichville", "marcory" },
                Options = new[] { new BusinessOption("Nattes rapides", "Petit prix, on enchaîne"), new BusinessOption("Tresses et tissages", "Le grand classique"), new BusinessOption("Coiffure de mariage", "Sur rendez-vous, prix fort") },
                Troubles = new[] { new BusinessTrouble("Une coiffeuse menace de partir avec ses clientes.", "Lui donner une prime", 0.6f), new BusinessTrouble("Le casque a grillé, ça sent le roussi.", "Le remplacer", 0.6f) },
                AssetName = "Réparation niveau 3", HasAsset = w => Is(w, Skill.Repair)
            },
            new BusinessKind
            {
                Id = "lavage", Name = "Brille Quand Même", Trade = "Lavage auto", Icon = "voiture", StockName = "eau et savon",
                Price = 4500000, Monthly = 430000, Staff = 4, DailyWage = 8500, StockShare = 0.15f, BestCommunes = new[] { "yopougon", "cocody" },
                Options = new[] { new BusinessOption("Lavage simple", "Vite fait, bien rincé"), new BusinessOption("Lavage complet", "Dedans et dehors"), new BusinessOption("Lavage et cire", "Pour ceux qui se regardent dedans") },
                Troubles = new[] { new BusinessTrouble("Coupure d'eau : les voitures attendent.", "Faire venir une citerne", 0.5f), new BusinessTrouble("Un client dit que la rayure n'y était pas.", "Le dédommager", 0.6f) },
                AssetName = "Réparation niveau 3", HasAsset = w => Is(w, Skill.Repair)
            },
            new BusinessKind
            {
                Id = "maquis", Name = "Tantie Fait Crédit", Trade = "Maquis-restaurant", Icon = "repas", StockName = "poisson, poulet et attiéké",
                Price = 7000000, Monthly = 650000, Staff = 5, DailyWage = 9000, StockShare = 0.4f, BestCommunes = new[] { "yopougon", "marcory" },
                Options = new[] { new BusinessOption("Garba et alloco", "On mange vite et beaucoup"), new BusinessOption("Braisé du soir", "Poisson, poulet et musique"), new BusinessOption("Table de chef", "Nappes et réservations") },
                Troubles = new[] { new BusinessTrouble("Le congélateur a lâché pendant la nuit.", "Racheter les produits", 0.6f), new BusinessTrouble("L'hygiène passe demain matin.", "Tout nettoyer ce soir", 0.5f) },
                AssetName = "Cuisine niveau 3", HasAsset = w => Is(w, Skill.Cooking)
            },
            new BusinessKind
            {
                Id = "ferme", Name = "Cocorico Cash", Trade = "Élevage de poulets", Icon = "plante", StockName = "aliment et vaccins",
                Price = 10000000, Monthly = 900000, Staff = 4, DailyWage = 9000, StockShare = 0.42f, BestCommunes = new[] { "bingerville", "abobo" },
                Options = new[] { new BusinessOption("Poulets de chair", "Vendus vivants au marché"), new BusinessOption("Œufs", "Des plateaux tous les jours"), new BusinessOption("Poulets bicyclette", "Élevés dehors, recherchés") },
                Troubles = new[] { new BusinessTrouble("Des poulets toussent dans le fond.", "Appeler le vétérinaire", 0.6f), new BusinessTrouble("Un trou dans le grillage : ils visitent le quartier.", "Les rattraper et réparer", 0.4f) },
                AssetName = "Jardinage niveau 3", HasAsset = w => Is(w, Skill.Gardening)
            },
            new BusinessKind
            {
                Id = "mode", Name = "Wax Attitude", Trade = "Mode et couture", Icon = "vetement", StockName = "tissus et fil",
                Price = 15000000, Monthly = 1350000, Staff = 6, DailyWage = 10000, StockShare = 0.35f, BestCommunes = new[] { "treichville", "cocody" },
                Options = new[] { new BusinessOption("Prêt-à-porter", "De tout, à tous les prix"), new BusinessOption("Tenues de cérémonie", "Mariages, baptêmes, funérailles"), new BusinessOption("Pièces uniques", "Le nom du client brodé") },
                Troubles = new[] { new BusinessTrouble("Une commande est partie dans la mauvaise taille.", "La refaire", 0.5f), new BusinessTrouble("La machine à broder s'est arrêtée.", "Payer le réparateur", 0.6f) },
                AssetName = "BTS en finance", HasAsset = w => Knows(w, StudyField.Finance, Education.Bts)
            },
            new BusinessKind
            {
                Id = "boulangerie", Name = "Au Pain Levé Tôt", Trade = "Boulangerie", Icon = "repas", StockName = "farine et beurre",
                Price = 30000000, Monthly = 2700000, Staff = 8, DailyWage = 11000, StockShare = 0.42f, BestCommunes = new[] { "yopougon", "cocody" },
                Options = new[] { new BusinessOption("Baguettes", "Trois fournées par jour"), new BusinessOption("Pains et beignets", "Du matin au goûter"), new BusinessOption("Pâtisserie fine", "Gâteaux sur commande") },
                Troubles = new[] { new BusinessTrouble("Délestage en pleine fournée.", "Louer un groupe électrogène", 0.5f), new BusinessTrouble("Le prix de la farine a grimpé.", "Changer de fournisseur", 0.6f) },
                AssetName = "Cuisine niveau 3", HasAsset = w => Is(w, Skill.Cooking)
            },
            new BusinessKind
            {
                Id = "gbakas", Name = "Trans-Secousse", Trade = "Cinq gbakas", Icon = "voiture", StockName = "gasoil et pièces",
                Price = 40000000, Monthly = 3500000, Staff = 10, DailyWage = 11000, StockShare = 0.38f, BestCommunes = new[] { "adjame", "abobo" },
                Options = new[] { new BusinessOption("Lignes de quartier", "Courtes, toujours pleines"), new BusinessOption("Entre communes", "Plus long, plus cher"), new BusinessOption("Navettes de bureau", "Abonnement au mois") },
                Troubles = new[] { new BusinessTrouble("Un gbaka est resté au bord du goudron.", "Changer l'embrayage", 0.6f), new BusinessTrouble("Contrôle : un feu arrière ne marche plus.", "Payer l'amende et l'ampoule", 0.4f) },
                AssetName = "Permis de conduire", HasAsset = w => w.Garage.HasLicence
            },
            new BusinessKind
            {
                Id = "evenement", Name = "On Commence à 20 h", Trade = "Mariages et concerts", Icon = "fete", StockName = "salle, sono et décor",
                Price = 50000000, Monthly = 4400000, Staff = 8, DailyWage = 13000, StockShare = 0.35f, Swing = 2.75f, BestCommunes = new[] { "marcory", "cocody" },
                Options = new[] { new BusinessOption("Fêtes de quartier", "Bâches, chaises et sono"), new BusinessOption("Concerts", "L'artiste arrive, promis"), new BusinessOption("Grands mariages", "Huit cents invités, pas un de moins") },
                Troubles = new[] { new BusinessTrouble("L'artiste est annoncé à 20 h. Il est minuit.", "Lui envoyer un chauffeur", 0.5f), new BusinessTrouble("La pluie est entrée sous la bâche.", "Louer une salle", 0.7f) },
                AssetName = "Une licence", HasAsset = w => w.Education >= Education.Licence
            },
            new BusinessKind
            {
                Id = "applications", Name = "Ça Charge Encore", Trade = "Applications", Icon = "telephone", StockName = "serveurs et publicité",
                Price = 65000000, Monthly = 5500000, Staff = 10, DailyWage = 18000, StockShare = 0.22f, Swing = 0.5f, BestCommunes = new[] { "cocody", "plateau" },
                Options = new[] { new BusinessOption("Jeux gratuits", "Beaucoup de joueurs, beaucoup de pubs"), new BusinessOption("Applications de quartier", "Livraisons, annonces, tontines"), new BusinessOption("Logiciels d'entreprise", "Peu de clients, gros contrats") },
                Troubles = new[] { new BusinessTrouble("La mise à jour a tout cassé.", "Payer l'équipe ce week-end", 0.5f), new BusinessTrouble("Un concurrent a copié l'application.", "Lancer une publicité", 0.6f) },
                AssetName = "BTS en informatique", HasAsset = w => Knows(w, StudyField.Computing, Education.Bts)
            },
            new BusinessKind
            {
                Id = "batiment", Name = "Béton Armé de Patience", Trade = "Construction", Icon = "maison", StockName = "ciment, fer et sable",
                Price = 90000000, Monthly = 7500000, Staff = 20, DailyWage = 11000, StockShare = 0.4f, Swing = 0.5f, BestCommunes = new[] { "bingerville", "cocody" },
                Options = new[] { new BusinessOption("Murs et clôtures", "De petits chantiers rapides"), new BusinessOption("Maisons basses", "Du terrain aux clés"), new BusinessOption("Villas et immeubles", "Des plans, des grues, des délais") },
                Troubles = new[] { new BusinessTrouble("Le camion de ciment est bloqué sur le pont.", "Acheter sur place", 0.5f), new BusinessTrouble("Un client veut une piscine en plus, sans payer.", "Faire venir l'architecte", 0.5f) },
                AssetName = "Licence de finance ou de droit", HasAsset = w => Knows(w, StudyField.Finance, Education.Licence) || Knows(w, StudyField.Law, Education.Licence)
            }
        };

        public static BusinessKind Find(string id)
        {
            foreach (BusinessKind kind in All)
                if (kind.Id == id) return kind;
            return null;
        }

        // ---------------------------------------------------------------- Comptes d'un mois ordinaire au niveau 1

        // DailyWage vaut pour les sept journées travaillées dans un mois.
        /// <summary>L'équipe, les marchandises et l'impôt expliquent l'écart entre la recette et le bénéfice.</summary>
        public int Wages => Staff * DailyWage * GameClock.DaysPerWeek;
        public int Taxes => BeforeTax(Monthly) - Monthly;
        public int Stock => (int)((BeforeTax(Monthly) + Wages) * StockShare / (1f - StockShare));
        public int Takings => BeforeTax(Monthly) + Wages + Stock;

        /// <summary>10 % jusqu'à 2 000 000 F par mois, 25 % au-delà.</summary>
        const int FirstBand = 2000000, FirstBandNet = 1800000;
        static int BeforeTax(int net) => net <= FirstBandNet ? (int)(net / 0.9) : FirstBand + (int)((net - FirstBandNet) / 0.75);
    }
}
