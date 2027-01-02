using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un article de la carte : ce que demande le client, son prix au premier niveau et le bien que cela fait.</summary>
    public sealed class CompanyItem
    {
        public readonly string Name;
        public readonly int Price, Hunger;
        public int Energy, Hygiene, Fun;
        public CompanyItem(string name, int price, int hunger = 0) { Name = name; Price = price; Hunger = hunger; }

        /// <summary>Ce qu'il fait au client, le plus fort d'abord.</summary>
        public string Effect => Energy > 0 ? $"Énergie +{Energy}" : Hygiene > 0 ? $"Hygiène +{Hygiene}" : Hunger >= Fun ? $"Faim +{Hunger}" : $"Moral +{Fun}";
    }

    /// <summary>
    /// Une entreprise que des joueurs font tourner eux-mêmes. À ne pas confondre avec BusinessKind, un commerce qui tourne sans eux.
    /// Prix de départ validés par le créateur ; le reste est réglé ici.
    /// </summary>
    public sealed class CompanyKind
    {
        public const string HotelId = "hotel";
        public string Id, Name, Icon, StockName, Story;

        /// <summary>Mise de départ, emplacement et matériel compris ; personnes au plus, patron et associés compris ; employés en service en même temps.</summary>
        public int Stake, MaxTeam, MaxOnShift;

        /// <summary>Recette avec les clients du jeu par journée de jeu, pour toute l'entreprise. Les achats des joueurs ne comptent pas.</summary>
        public int DayLimit;
        public CompanyItem[] Items;

        /// <summary>Ce que vendent tous ses PNJ réunis, en pour cent de la recette du jour.</summary>
        public int HelperPercent;

        /// <summary>Du plus petit au plus grand ; le premier est celui de la création.</summary>
        public CompanyStage[] Stages;
        public CompanyStage At(int level) => Stages[Math.Max(1, Math.Min(level, Stages.Length)) - 1];

        /// <summary>Le prix d'un article à ce niveau, sur un compte rond.</summary>
        public int PriceAt(int rank, int level)
        {
            int price = (int)((long)Items[rank].Price * At(level).PricePercent / 100), step = price < 5000 ? 50 : 500;
            return level <= 1 ? Items[rank].Price : Math.Max(Items[rank].Price, (price + step / 2) / step * step);
        }

        /// <summary>La façon de le servir. Une commande est un article et une façon : trouver les deux, c'est bien servir.</summary>
        public string[] Extras;

        public static readonly IReadOnlyList<CompanyKind> All = new[]
        {
            Make(new CompanyKind
            {
                Id = "garba", Name = "Table de garba", Icon = "repas", StockName = "attiéké, thon et piment", Story = "Le plus petit départ : une table, du thon et du piment.", Stake = 500000, MaxTeam = 3, MaxOnShift = 2, DayLimit = 25000, HelperPercent = 10,
                Items = new[] { new CompanyItem("Garba simple", 500, 35), new CompanyItem("Garba double", 1000, 55), new CompanyItem("Garba et œuf", 800, 45), new CompanyItem("Alloco", 500, 30) },
                Extras = new[] { "bien pimenté", "sans piment", "à emporter" }
            }, 2, "Table de garba", "Garbadrome", "Grand garbadrome", "Garbadrome à étage", "Maison du garba"),
            Make(new CompanyKind
            {
                Id = "glacier", Name = "Glacier", Icon = "soleil", StockName = "lait, fruits et cornets", Story = "Il fait chaud toute l'année : la clientèle est déjà là.", Stake = 900000, MaxTeam = 3, MaxOnShift = 2, DayLimit = 32000, HelperPercent = 13,
                Items = new[] { new CompanyItem("Cornet vanille", 500, 8) { Fun = 12 }, new CompanyItem("Pot mangue", 800, 10) { Fun = 16 }, new CompanyItem("Dêguê glacé", 1000, 24) { Fun = 14 }, new CompanyItem("Coupe coco", 1500, 14) { Fun = 24 } },
                Extras = new[] { "avec chantilly", "nature", "à emporter" }
            }, 2, "Chariot de glaces", "Petit glacier", "Salon de glaces", "Glacier à étage", "Palais des glaces"),
            Make(new CompanyKind
            {
                Id = "kiosque", Name = "Kiosque à café", Icon = "cuisine", StockName = "café, pain et lait", Story = "On y passe tous les matins, et on y revient.", Stake = 1200000, MaxTeam = 4, MaxOnShift = 2, DayLimit = 40000, HelperPercent = 14,
                Items = new[] { new CompanyItem("Café au lait", 500, 15), new CompanyItem("Pain omelette", 1000, 45), new CompanyItem("Pain avocat", 800, 35), new CompanyItem("Spaghetti sauté", 1200, 55) },
                Extras = new[] { "bien sucré", "sans sucre", "à emporter" }
            }, 2, "Kiosque à café", "Café du coin", "Café terrasse", "Grand café", "Maison du café"),
            Make(new CompanyKind
            {
                Id = "salon", Name = "Salon de coiffure", Icon = "hygiene", StockName = "mèches, huiles et shampoings", Story = "Tresses, coupes et soins : les clients repartent tête haute.", Stake = 1500000, MaxTeam = 4, MaxOnShift = 2, DayLimit = 46000, HelperPercent = 15,
                Items = new[] { new CompanyItem("Coupe simple", 1500) { Hygiene = 20, Fun = 6 }, new CompanyItem("Barbe nette", 1000) { Hygiene = 14, Fun = 4 }, new CompanyItem("Tresses", 5000) { Hygiene = 26, Fun = 20 }, new CompanyItem("Soin complet", 4000) { Hygiene = 40, Fun = 12 } },
                Extras = new[] { "court", "mi-long", "long" }
            }, 2, "Fauteuil de coin", "Petit salon", "Salon de quartier", "Grand salon", "Institut de beauté"),
            Make(new CompanyKind
            {
                Id = "boulangerie", Name = "Boulangerie", Icon = "repas", StockName = "farine, beurre et levure", Story = "Debout avant le soleil, mais tout le quartier en a besoin.", Stake = 2000000, MaxTeam = 5, MaxOnShift = 3, DayLimit = 56000, HelperPercent = 16,
                Items = new[] { new CompanyItem("Baguettes", 600, 22), new CompanyItem("Croissants", 1000, 26), new CompanyItem("Pain au lait", 800, 24), new CompanyItem("Gâteau", 4000, 50) { Fun = 14 } },
                Extras = new[] { "bien cuit", "pas trop cuit", "tranché" }
            }, 3, "Four de quartier", "Petite boulangerie", "Boulangerie", "Boulangerie pâtisserie", "Maison du pain"),
            Make(new CompanyKind
            {
                Id = "boutique", Name = "Boutique de mode", Icon = "vetement", StockName = "pagnes, tissus et vêtements", Story = "Du pagne au costume : on habille Abidjan.", Stake = 2500000, MaxTeam = 5, MaxOnShift = 3, DayLimit = 66000, HelperPercent = 18,
                Items = new[] { new CompanyItem("Foulard", 2000) { Fun = 10 }, new CompanyItem("Chemise en pagne", 7000) { Fun = 24 }, new CompanyItem("Robe du dimanche", 9000) { Fun = 30 }, new CompanyItem("Sac à main", 5000) { Fun = 18 } },
                Extras = new[] { "petite taille", "taille moyenne", "grande taille" }
            }, 3, "Étal de pagnes", "Petite boutique", "Boutique", "Grande boutique", "Maison de mode"),
            Make(new CompanyKind
            {
                Id = "maquis", Name = "Maquis", Icon = "fete", StockName = "poisson, poulet et attiéké", Story = "Braise, musique et grandes tablées jusqu'au soir.", Stake = 3000000, MaxTeam = 8, MaxOnShift = 4, DayLimit = 75000, HelperPercent = 19,
                Items = new[] { new CompanyItem("Poulet braisé", 4000, 70), new CompanyItem("Poisson braisé", 5000, 75), new CompanyItem("Kedjenou", 3500, 70), new CompanyItem("Choukouya", 3000, 60) },
                Extras = new[] { "avec attiéké", "avec alloco", "avec frites d'igname" }
            }, 4, "Maquis", "Maquis couvert", "Grand maquis", "Restaurant", "Grand restaurant"),
            Make(new CompanyKind
            {
                Id = "superette", Name = "Supérette", Icon = "courses", StockName = "riz, huile, savon et boissons", Story = "Un peu de tout, à toute heure, près de chez eux.", Stake = 4000000, MaxTeam = 6, MaxOnShift = 3, DayLimit = 95000, HelperPercent = 20,
                Items = new[] { new CompanyItem("Panier du jour", 4000, 45), new CompanyItem("Goûter", 1500, 25), new CompanyItem("Boisson fraîche", 1000, 8) { Energy = 10 }, new CompanyItem("Lot de savons", 2500) { Hygiene = 25 } },
                Extras = new[] { "en sachet", "dans un carton", "à livrer" }
            }, 3, "Boutique de coin", "Alimentation", "Supérette", "Supermarché", "Grand supermarché"),
            Make(new CompanyKind
            {
                Id = "sport", Name = "Salle de sport", Icon = "trophee", StockName = "eau, serviettes et matériel", Story = "Des abonnés réguliers, de la sueur et de la musique.", Stake = 5000000, MaxTeam = 6, MaxOnShift = 3, DayLimit = 115000, HelperPercent = 21,
                Items = new[] { new CompanyItem("Séance libre", 2500) { Fun = 16 }, new CompanyItem("Cours de danse", 4000) { Fun = 28 }, new CompanyItem("Coaching", 8000) { Fun = 34 }, new CompanyItem("Jus frais", 1500, 15) { Energy = 15 } },
                Extras = new[] { "débutant", "confirmé", "en groupe" }
            }, 3, "Coin musculation", "Petite salle", "Salle de sport", "Club de sport", "Grand complexe"),
            Make(new CompanyKind
            {
                Id = HotelId, Name = "Hôtel", Icon = "lit", StockName = "draps, savons et petits déjeuners", Story = "On commence par une auberge. Au bout, une tour de 50 étages.", Stake = 8000000, MaxTeam = 6, MaxOnShift = 3, DayLimit = 160000, HelperPercent = 24,
                Items = new[] { new CompanyItem("Petit déjeuner", 2500, 45), new CompanyItem("Chambre simple", 9000) { Energy = 60 }, new CompanyItem("Chambre double", 14000) { Energy = 80, Fun = 10 }, new CompanyItem("Buffet du soir", 6000, 80) { Fun = 10 } },
                Extras = new[] { "côté rue", "côté calme", "au dernier étage" }
            }, 3),

            // L'informatique (demandée par le créateur le 2 janvier 2027). Prix et recettes proposés.
            Make(new CompanyKind
            {
                Id = "cyber", IsTech = true, Name = "Cybercafé", Icon = "bureau", StockName = "connexion, papier et encre", Story = "Deux ordinateurs et du réseau : tout le quartier vient imprimer, jouer et chercher du travail.", Stake = 1000000, MaxTeam = 4, MaxOnShift = 2, DayLimit = 34000, HelperPercent = 13,
                Items = new[] { new CompanyItem("Heure de connexion", 500) { Fun = 12 }, new CompanyItem("Impression", 300) { Fun = 5 }, new CompanyItem("Partie en réseau", 1000) { Fun = 20 }, new CompanyItem("CV mis en page", 2000) { Fun = 14 } },
                Extras = new[] { "au fond, au calme", "sous le ventilateur", "près de la porte" }
            }, 2, "Deux ordinateurs", "Petit cyber", "Cybercafé", "Grand cyber", "Centre numérique"),
            Make(new CompanyKind
            {
                Id = "depannage", IsTech = true, Name = "Réparation de téléphones", Icon = "reglages", StockName = "écrans, batteries et pièces", Story = "Écran cassé, batterie fatiguée : tes mains remettent tout en marche.", Stake = 1800000, MaxTeam = 4, MaxOnShift = 2, DayLimit = 52000, HelperPercent = 15,
                Items = new[] { new CompanyItem("Écran changé", 6000) { Fun = 24 }, new CompanyItem("Batterie neuve", 4000) { Fun = 18 }, new CompanyItem("Nettoyage", 1500) { Fun = 8 }, new CompanyItem("Photos retrouvées", 5000) { Fun = 26 } },
                Extras = new[] { "en urgence", "pour demain", "avec garantie" }
            }, 2, "Table de dépannage", "Petit atelier", "Atelier", "Grand atelier", "Clinique des téléphones"),
            Make(new CompanyKind
            {
                Id = "informatique", IsTech = true, Name = "Boutique informatique", Icon = "tele", StockName = "claviers, casques et câbles", Story = "Claviers, casques, manettes : tout ce qui se branche, et le conseil en plus.", Stake = 3500000, MaxTeam = 6, MaxOnShift = 3, DayLimit = 85000, HelperPercent = 19,
                Items = new[] { new CompanyItem("Chargeur et câble", 2500) { Fun = 8 }, new CompanyItem("Souris et clavier", 6000) { Fun = 18 }, new CompanyItem("Casque audio", 9000) { Fun = 28 }, new CompanyItem("Manette de jeu", 11000) { Fun = 32 } },
                Extras = new[] { "en noir", "en blanc", "en couleur" }
            }, 3, "Étal de câbles", "Petite boutique", "Boutique informatique", "Grande boutique", "Palais du numérique"),
            Make(new CompanyKind
            {
                Id = "web", IsTech = true, Name = "Agence web", Icon = "reseau", StockName = "licences et matériel", Story = "Logos, affiches et sites : tu donnes un visage aux commerces d'Abidjan.", Stake = 4500000, MaxTeam = 6, MaxOnShift = 3, DayLimit = 105000, HelperPercent = 20,
                Items = new[] { new CompanyItem("Affiche", 3000) { Fun = 10 }, new CompanyItem("Logo", 5000) { Fun = 16 }, new CompanyItem("Page web", 10000) { Fun = 28 }, new CompanyItem("Site de boutique", 15000) { Fun = 36 } },
                Extras = new[] { "sobre", "coloré", "animé" }
            }, 3, "Bureau partagé", "Petite agence", "Agence web", "Grande agence", "Maison du web"),
            Make(new CompanyKind
            {
                Id = "jeux", IsTech = true, Name = "Studio de jeux vidéo", Icon = "loisirs", StockName = "licences et ordinateurs", Story = "Une idée, une équipe, et un jour tout Babi joue à ton jeu.", Stake = 6000000, MaxTeam = 7, MaxOnShift = 3, DayLimit = 130000, HelperPercent = 22,
                Items = new[] { new CompanyItem("Jeu de mots", 3000) { Fun = 14 }, new CompanyItem("Jeu de ludo", 5000) { Fun = 20 }, new CompanyItem("Jeu de course", 9000) { Fun = 30 }, new CompanyItem("Jeu d'aventure", 14000) { Fun = 40 } },
                Extras = new[] { "pour téléphone", "pour ordinateur", "à deux" }
            }, 3, "Deux amis", "Petit studio", "Studio de jeux", "Grand studio", "Géant du jeu vidéo"),
            Make(new CompanyKind
            {
                Id = "donnees", IsTech = true, Name = "Centre de données", Icon = "energie", StockName = "serveurs, disques et courant", Story = "Des machines qui ne dorment jamais, et un groupe pour les jours de délestage.", Stake = 10000000, MaxTeam = 7, MaxOnShift = 3, DayLimit = 190000, HelperPercent = 24,
                Items = new[] { new CompanyItem("Photos en sécurité", 3000) { Fun = 10 }, new CompanyItem("Site hébergé", 9000) { Fun = 20 }, new CompanyItem("Serveur de jeu", 15000) { Fun = 34 }, new CompanyItem("Secours d'entreprise", 20000) { Fun = 38 } },
                Extras = new[] { "en double", "côté froid", "sous alarme" }
            }, 3, "Armoire de serveurs", "Salle des machines", "Centre de données", "Grand centre", "Tour des données"),
        };

        /// <summary>Un business d'informatique : rangé à part dans MyBusiness, avec son matériel et l'architecture Techno par défaut.</summary>
        public bool IsTech;

        static CompanyKind Make(CompanyKind kind, int helpers, params string[] names)
        {
            kind.Stages = CompanyStages.Of(kind, names, helpers);
            return kind;
        }

        public static CompanyKind Find(string id)
        {
            foreach (CompanyKind kind in All)
                if (kind.Id == id) return kind;
            return null;
        }
    }

    /// <summary>Boss : le fondateur. Partner : il a des parts. Manager : il embauche, achète et retire un peu. Seller : il sert.</summary>
    public enum CompanyRole : byte { Seller, Manager, Partner, Boss }

    public sealed class CompanyMember
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public CompanyRole Role { get; set; }

        /// <summary>Salaire d'une journée de jeu, 0 pour qui vit de ses parts. Gagné quand il a servi lui-même tout son quota de clients.</summary>
        public int Pay { get; set; }

        /// <summary>Clients à servir dans la journée de jeu (voir Company.QuotaOf). 0 : un contrat d'avant le 2 janvier 2027, payé par jour réel, converti au changement de jour.</summary>
        public int Quota { get; set; }

        /// <summary>Son quota est rempli : la journée est payée, ou due.</summary>
        public bool IsPaid { get; set; }

        /// <summary>Parts en pour cent. Le total fait toujours cent.</summary>
        public int Shares { get; set; }

        /// <summary>Minutes réelles de service dans la journée de jeu, puis salaires qu'on lui doit encore.</summary>
        public int Worked { get; set; }
        public int Owed { get; set; }

        /// <summary>Clients servis, puis partis par sa faute, dans la journée de jeu.</summary>
        public int Served { get; set; }
        public int Missed { get; set; }

        /// <summary>Plus de clients perdus que servis. Sans client, ce n'est pas sa faute : paie entière.</summary>
        public bool IsPayCut => Missed > Served;
        public int DayPay => IsPayCut ? (int)((long)Pay * Company.CutPayPercent / 100) : Pay;

        /// <summary>Un nouveau jour de jeu : tout repart de zéro.</summary>
        public void StartDay()
        {
            Worked = Served = Missed = 0;
            IsPaid = false;
        }

        /// <summary>Rempli à l'envoi : il sert en ce moment.</summary>
        public bool IsOnShift;

        internal void Write(PacketWriter packet) => packet.Add(Id).Add(Name).Add((byte)Role).Add(Pay).Add((byte)Shares).Add(Worked).Add(Owed).Add(Served).Add(Missed).Add((byte)(IsOnShift ? 1 : 0));

        internal static CompanyMember Read(PacketReader packet) => new CompanyMember
        {
            Id = packet.Text(), Name = packet.Text(), Role = (CompanyRole)packet.Byte(), Pay = packet.Int(), Shares = packet.Byte(), Worked = packet.Int(), Owed = packet.Int(), Served = packet.Int(), Missed = packet.Int(), IsOnShift = packet.Byte() == 1
        };
    }

    public enum EntryKind : byte { Stake, Sales, Stock, Wages, Deposit, Withdrawal, Profit, Shares, Fees, Closing, Works, Helpers, Training }

    /// <summary>Une ligne du journal de caisse, que toute l'équipe peut lire à partir du gérant.</summary>
    public sealed class CompanyEntry
    {
        public int Day { get; set; }
        public EntryKind Kind { get; set; }

        /// <summary>Qui l'a fait ; vide pour le jeu. Les ventes d'une journée tiennent sur une ligne.</summary>
        public string Who { get; set; } = "";

        /// <summary>Négatif quand l'argent sort.</summary>
        public int Amount { get; set; }

        internal void Write(PacketWriter packet) => packet.Add(Day).Add((byte)Kind).Add(Who).Add(Amount);
        internal static CompanyEntry Read(PacketReader packet) => new CompanyEntry { Day = packet.Int(), Kind = (EntryKind)packet.Byte(), Who = packet.Text(), Amount = packet.Int() };
    }

    /// <summary>L'entreprise telle que la voit un membre. Le journal, la caisse et les salaires des autres ne partent que vers le gérant, les associés et le patron.</summary>
    public sealed class Company
    {
        /// <summary>Déclaration à la mairie : seul, ou en société avec des associés.</summary>
        public const int SoloFee = 25000, SocietyFee = 150000, MaxPartners = 4;
        public const int MinName = 3, MaxName = 24, LogoIcons = 8, LogoColors = 8;

        /// <summary>Salaire d'une journée de jeu, et le plus petit quota (demandé par le créateur : à la journée, jusqu'à remplir un quota).</summary>
        public const int MinPay = 2000, MaxPay = 50000, MinQuota = 3;

        /// <summary>Contrats d'avant : les minutes de service qui rendaient dû le salaire d'un jour réel, et par combien il se divise pour une journée de jeu.</summary>
        public const int OldMinutesForPay = 15, OldPayShare = 3;

        /// <summary>Part du salaire versée à qui a perdu plus de clients qu'il n'en a servi (décidé par le créateur).</summary>
        public const int CutPayPercent = 85;

        /// <summary>Retraits par journée de jeu. Les associés et le patron se partagent surtout le bénéfice, voir ShareProfit.</summary>
        public const int ManagerLimit = 25000, PartnerLimit = 100000;

        /// <summary>Marchandises : leur part du prix de vente, et le stock le plus grand, en journées de recette.</summary>
        public const int StockPercent = 40, StockDays = 24;

        /// <summary>Paies manquées de suite avant la faillite (deux mois), reprise du matériel, puis attente avant d'en créer une autre, en mois de jeu.</summary>
        public const int MissedBeforeFailure = 8, ResalePercent = 70, WaitAfterFailure = 1;
        public const int JournalLength = 40, OfferMinutes = 10;

        public string Id = "", Name = "", KindId = "", CommuneId = "";

        /// <summary>Icône et couleur : icône * LogoColors + couleur.</summary>
        public byte Logo;

        /// <summary>Son architecture et ses murs (Premises.Encode).</summary>
        public byte Paint;
        public bool IsSociety;

        /// <summary>Marchandises restantes, en francs de vente. Le reste vaut 0 pour un simple vendeur.</summary>
        public int Stock, Till, SoldToday, MissedPays;

        /// <summary>Son niveau, à partir de 1 ; puis clients servis à la main et recette depuis qu'elle y est ; puis ses PNJ.</summary>
        public int Level = 1, ServedHere, SoldHere, HelperCount;

        /// <summary>Toute l'équipe, patron et PNJ compris.</summary>
        public int Crew => Team.Count + HelperCount;
        public bool IsFull => Crew >= Stage.Seats;

        /// <summary>La parcelle choisie dans sa commune (rang dans Plots.Of), ou -1 : la première libre.</summary>
        public int Plot = -1;

        /// <summary>Salaires encore dus à ceux qui sont partis ; 0 pour un simple vendeur.</summary>
        public int OldDues;
        public List<CompanyMember> Team = new List<CompanyMember>();
        public List<CompanyEntry> Journal = new List<CompanyEntry>();

        public CompanyKind Kind => CompanyKind.Find(KindId);
        public CompanyStage Stage => Kind.At(Level);

        /// <summary>Le niveau d'après, ou null tout en haut.</summary>
        public CompanyStage Next => Level < Kind.Stages.Length ? Kind.At(Level + 1) : null;
        public int PriceOf(int rank) => Kind.PriceAt(rank, Level);

        public int AveragePrice
        {
            get
            {
                long total = 0;
                for (int i = 0; i < Kind.Items.Length; i++) total += PriceOf(i);
                return (int)(total / Kind.Items.Length);
            }
        }

        /// <summary>La moitié des clients d'une journée : il en reste pour les autres, et le quota se remplit toujours.</summary>
        public int MaxQuota => Math.Max(MinQuota + 1, Math.Min(20, Stage.DayLimit / AveragePrice / 2));
        public int DefaultQuota => (MinQuota + MaxQuota) / 2;

        /// <summary>Ce que ce membre doit servir dans la journée.</summary>
        public int QuotaOf(CompanyMember member) => member.Quota <= 0 ? MaxQuota : Math.Min(member.Quota, MaxQuota);

        /// <summary>Le salaire proposé pour ce quota : environ un tiers de ce qu'il rapporte.</summary>
        public int PayFor(int quota) => Math.Max(MinPay, Math.Min(MaxPay, (int)((long)quota * AveragePrice * 30 / 100 + 250) / 500 * 500));

        /// <summary>Encore au moins un article à vendre aux clients du jeu aujourd'hui.</summary>
        public bool HasClientsLeft
        {
            get
            {
                for (int i = 0; i < Kind.Items.Length; i++)
                    if (PriceOf(i) <= Stage.DayLimit - SoldToday && PriceOf(i) <= Stock) return true;
                return false;
            }
        }

        /// <summary>Où en est un objectif. Les salaires en retard ne se comptent pas : voir IsReached.</summary>
        public int Reached(CompanyGoal goal)
        {
            switch (goal.Kind)
            {
                case GoalKind.Clients: return ServedHere;
                case GoalKind.Sales: return SoldHere;
                case GoalKind.Team: return Crew;
                default: return 0;
            }
        }
        public bool IsReached(CompanyGoal goal) => goal.Kind == GoalKind.Wages ? OwedToAll == 0 : Reached(goal) >= goal.Target;
        public int GoalsLeft
        {
            get
            {
                int left = 0;
                foreach (CompanyGoal goal in Stage.Goals)
                    if (!IsReached(goal)) left++;
                return left;
            }
        }

        public long OwedToAll
        {
            get
            {
                long total = OldDues;
                foreach (CompanyMember member in Team) total += member.Owed;
                return total;
            }
        }

        /// <summary>Ce que le matériel et les travaux ont coûté jusqu'ici : la base de la reprise.</summary>
        public long Invested
        {
            get
            {
                long total = Kind.Stake;
                for (int i = 1; i < Level; i++) total += Kind.Stages[i].Works;
                return total;
            }
        }

        /// <summary>Refaire la façade : deux pour cent de ce que l'entreprise a coûté (proposé).</summary>
        public int RepaintCost => (int)(Invested / 50);

        public int MaxStock => Stage.DayLimit * StockDays;
        public static int StockCost(int stock) => (int)((long)stock * StockPercent / 100);
        /// <summary>Frais d'un versement, comme un envoi à un ami. Le patron met son propre argent : rien.</summary>
        public static int DepositFee(CompanyRole role, int amount) => role == CompanyRole.Boss || amount <= 0 ? 0 : Wave.FeeOf(amount);
        public static int CreationCost(CompanyKind kind, bool isSociety) => kind.Stake + (isSociety ? SocietyFee : SoloFee);

        public CompanyMember Find(string playerId) => Team.Find(member => member.Id == playerId);

        /// <summary>Le premier mot puis le second : dans la ville des jeunes, le nom se compose au lieu de s'écrire.</summary>
        public static readonly string[] FirstWords = { "Chez", "Le Coin de", "La Table de", "Au Bon", "Tonton", "Tantie" };
        public static readonly string[] SecondWords = { "la Lagune", "Babi", "Goût", "Carrefour", "Soleil", "Quartier", "Champion", "Sourire" };

        public void Write(PacketWriter packet)
        {
            packet.Add(Id);
            if (Id.Length == 0) return;
            packet.Add(Name).Add(KindId).Add((byte)Level).Add(ServedHere).Add(SoldHere).Add((byte)HelperCount).Add(Plot).Add(CommuneId).Add(Logo).Add(Paint).Add((byte)(IsSociety ? 1 : 0)).Add(Stock).Add(Till).Add(SoldToday).Add((byte)MissedPays).Add(OldDues).Add((byte)Team.Count);
            foreach (CompanyMember member in Team) member.Write(packet);
            packet.Add((byte)Journal.Count);
            foreach (CompanyEntry entry in Journal) entry.Write(packet);
            // À la fin : les jeux d'avant la 0.7.3 ne lisent pas plus loin.
            foreach (CompanyMember member in Team) packet.Add((byte)member.Quota).Add((byte)(member.IsPaid ? 1 : 0));
        }

        public static Company Read(PacketReader packet)
        {
            var one = new Company { Id = packet.Text() };
            if (one.Id.Length == 0) return one;
            one.Name = packet.Text();
            one.KindId = packet.Text();
            one.Level = packet.Byte();
            one.ServedHere = packet.Int();
            one.SoldHere = packet.Int();
            one.HelperCount = packet.Byte();
            one.Plot = packet.Int();
            one.CommuneId = packet.Text();
            one.Logo = packet.Byte();
            one.Paint = packet.Byte();
            one.IsSociety = packet.Byte() == 1;
            one.Stock = packet.Int();
            one.Till = packet.Int();
            one.SoldToday = packet.Int();
            one.MissedPays = packet.Byte();
            one.OldDues = packet.Int();
            for (int left = packet.Byte(); left > 0; left--) one.Team.Add(CompanyMember.Read(packet));
            for (int left = packet.Byte(); left > 0; left--) one.Journal.Add(CompanyEntry.Read(packet));
            foreach (CompanyMember member in one.Team)
            {
                if (packet.IsAtEnd) break;
                member.Quota = packet.Byte();
                member.IsPaid = packet.Byte() == 1;
            }
            return one;
        }
    }

    public enum CompanyOfferKind : byte { Job, Shares }

    /// <summary>Une embauche ou des parts proposées à ce joueur. Les termes ne changent plus une fois envoyés.</summary>
    public sealed class CompanyOffer
    {
        public string Id { get; set; } = "";
        public CompanyOfferKind Kind { get; set; }
        public string CompanyName { get; set; } = "";
        public string KindId { get; set; } = "";
        public string FromName { get; set; } = "";

        /// <summary>Job : Role et Amount = salaire. Shares : Percent et Amount = prix, versé dans la caisse de l'entreprise.</summary>
        public CompanyRole Role { get; set; }
        public int Percent { get; set; }
        public int Amount { get; set; }

        /// <summary>Job : clients à servir par journée de jeu. Envoyé à part, après toutes les propositions.</summary>
        public int Quota { get; set; }

        public void Write(PacketWriter packet) => packet.Add(Id).Add((byte)Kind).Add(CompanyName).Add(KindId).Add(FromName).Add((byte)Role).Add((byte)Percent).Add(Amount);
        public static CompanyOffer Read(PacketReader packet) => new CompanyOffer
        {
            Id = packet.Text(), Kind = (CompanyOfferKind)packet.Byte(), CompanyName = packet.Text(), KindId = packet.Text(), FromName = packet.Text(), Role = (CompanyRole)packet.Byte(), Percent = packet.Byte(), Amount = packet.Int()
        };
    }

    /// <summary>Un client du jeu devant celui qui sert, ou rien (Number = 0). Il attend jusqu'à Until (horloge du serveur), puis s'en va.</summary>
    public sealed class CompanyOrder
    {
        public const int PatienceSeconds = 25, PauseSeconds = 8;

        public bool IsOnShift;
        public int Number;
        public byte Item, Extra;
        public long Until;

        /// <summary>Servis et ratés pendant ce service, puis recette apportée.</summary>
        public int Served, Missed, Earned;

        public void Write(PacketWriter packet) => packet.Add((byte)(IsOnShift ? 1 : 0)).Add(Number).Add(Item).Add(Extra).Add(Until).Add(Served).Add(Missed).Add(Earned);
        public static CompanyOrder Read(PacketReader packet) => new CompanyOrder
        {
            IsOnShift = packet.Byte() == 1, Number = packet.Int(), Item = packet.Byte(), Extra = packet.Byte(), Until = packet.Long(), Served = packet.Int(), Missed = packet.Int(), Earned = packet.Int()
        };
    }
}
