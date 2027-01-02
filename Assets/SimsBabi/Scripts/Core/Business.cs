using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Un commerce du joueur, tel qu'il est enregistré.</summary>
    [Serializable]
    public sealed class Business
    {
        public string kindId = "", communeId = "";
        public int level = 1, option;

        /// <summary>L'argent qui attend sur place. Négatif quand une mauvaise soirée a coûté plus qu'elle n'a rapporté.</summary>
        public int till;

        /// <summary>Jours de marchandises restants.</summary>
        public int stock;
        public int visitDay, optionDay;

        /// <summary>Ennui en cours : son rang plus un, ou 0 ; puis le jour où il est arrivé.</summary>
        public int trouble, troubleDay;
        public bool hasManager;

        /// <summary>Bénéfice du dernier jour ouvert, puis depuis l'achat.</summary>
        public int lastProfit, totalProfit;

        public const int MaxLevel = 3, StockLimit = 4 * GameClock.DaysPerRealDay, StockGiven = AloneDays;

        /// <summary>Journées pendant lesquelles le commerce tourne sans voir son patron : un jour réel, ou quatre avec un gérant.</summary>
        public const int AloneDays = GameClock.DaysPerRealDay, ManagedDays = 4 * GameClock.DaysPerRealDay;
        public const int ManagerShare = 20, ResaleShare = 70;
        static readonly float[] Growth = { 1f, 1.5f, 2.1f }, UpgradeShare = { 0f, 0.6f, 0.8f }, Fits = { 1f, 0.9f, 0.75f };
        const float BestCommuneBonus = 1.05f, AssetBonus = 1.1f;
        const int PopularRent = 50000, MiddleRent = 80000;

        public BusinessKind Kind => BusinessKind.Find(kindId);
        public BusinessOption Option => Kind.Options[option];
        public BusinessTrouble Trouble => trouble > 0 ? Kind.Troubles[trouble - 1] : null;

        /// <summary>Ce que le niveau multiplie : bénéfice, équipe et marchandises.</summary>
        public float Size => Growth[level - 1];
        public int UpgradePrice => level < MaxLevel ? (int)(Kind.Price * UpgradeShare[level]) : 0;

        /// <summary>L'objectif avant d'agrandir : ce qu'il doit avoir gagné depuis l'achat. Un demi-mois ordinaire, puis deux (proposé).</summary>
        public int GrowthGoal => level == 1 ? Kind.Monthly / 2 : level == 2 ? Kind.Monthly * 2 : 0;

        /// <summary>Ce qui manque avant les travaux, ou null.</summary>
        public string WhyCannotGrow => level >= MaxLevel ? "On ne peut pas faire plus grand" : totalProfit < GrowthGoal ? $"Objectif : gagner encore {Francs.Of(GrowthGoal - totalProfit)}" : trouble > 0 ? "Règle d'abord l'ennui en cours" : null;

        /// <summary>Ce qui a été investi, repris à 70 %.</summary>
        public int ResaleValue
        {
            get
            {
                float invested = 1f;
                for (int i = 1; i < level; i++) invested += UpgradeShare[i];
                return (int)Math.Round(Kind.Price * (double)invested * ResaleShare / 100);
            }
        }

        /// <summary>Marchandises d'une journée.</summary>
        public int StockPrice => (int)(Kind.Stock * Size / GameClock.DaysPerMonth);
        public int DaysLeft(int today) => Math.Max(0, visitDay + (hasManager ? ManagedDays : AloneDays) - today);

        /// <summary>Quartier populaire, moyen ou chic, d'après le loyer d'un studio.</summary>
        public static int StandingOf(Commune commune)
        {
            int rent = commune.Rent(HousingType.Studio);
            return rent <= PopularRent ? 0 : rent <= MiddleRent ? 1 : 2;
        }

        /// <summary>1 quand la formule plaît vraiment au quartier.</summary>
        public static float FitOf(int option, Commune commune) => Fits[Math.Abs(option - StandingOf(commune))];

        /// <summary>Bénéfice d'un mois sans ennui, avant la part du gérant.</summary>
        public double MonthlyProfit(World world)
        {
            Commune commune = world.City.Find(communeId);
            float factor = Size * FitOf(option, commune);
            if (Array.IndexOf(Kind.BestCommunes, communeId) >= 0) factor *= BestCommuneBonus;
            if (Kind.HasAsset(world)) factor *= AssetBonus;
            return Kind.Monthly * (double)factor;
        }

        /// <summary>La solution d'un ennui, moitié prix pour qui a l'atout.</summary>
        public int FixPrice(World world) => Trouble == null ? 0
            : (int)(Trouble.Days * Kind.Monthly * Size / GameClock.DaysPerMonth * (Kind.HasAsset(world) ? 0.5f : 1f));

        /// <summary>Pourquoi le rideau est baissé, ou null si le commerce tourne.</summary>
        public string WhyClosed(int today) => stock <= 0 ? $"Plus de {Kind.StockName}" : DaysLeft(today) <= 0 ? "L'équipe attend ton passage" : null;
    }

    /// <summary>
    /// Les commerces du joueur, trois au plus. Ils rapportent chaque jour, qu'il soit en ligne ou non, tant qu'il passe de temps en temps.
    /// </summary>
    public sealed class Businesses
    {
        /// <summary>Solde La Vague qui ouvre les commerces. D'où que vienne l'argent.</summary>
        public const int OpenBalance = 5000000;
        public const int Limit = 3;
        const double TroubleChance = 0.12;
        const float TroubleLoss = 0.3f;
        const int TroubleDays = 3;

        readonly World world;
        readonly List<Business> owned = new List<Business>();
        int day;

        internal Businesses(World world)
        {
            this.world = world;
            day = world.Clock.Day;
        }

        /// <summary>Une fois ouvert, le reste, même si le solde redescend.</summary>
        public bool IsOpen { get; private set; }
        public IReadOnlyList<Business> Owned => owned;
        /// <summary>Branchés par le serveur : la taxe d'une commune, puis ce qu'une journée lui a rapporté.</summary>
        public Func<string, int> TaxOf;
        public Action<string, int> OnTaxed;

        public Business Find(string kindId) => owned.Find(business => business.kindId == kindId);

        // ---------------------------------------------------------------- Le temps

        internal void Tick(bool isOnline)
        {
            world.Wave.Settle();
            if (!IsOpen && world.Wave.IsOpen && world.Wave.SettledBalance >= OpenBalance)
            {
                IsOpen = true;
                world.Notify("Tu peux devenir ton propre patron. Regarde ton téléphone.");
            }
            if (day == world.Clock.Day) return;
            int closing = day;
            day = world.Clock.Day;
            foreach (Business business in owned) CloseDay(business, closing, isOnline);
        }

        /// <param name="today">La journée qui se termine.</param>
        void CloseDay(Business business, int today, bool isOnline)
        {
            if (business.WhyClosed(today) != null) return;
            BusinessKind kind = business.Kind;
            double profit = business.MonthlyProfit(world) / GameClock.DaysPerMonth * (1 + kind.Swing * (2 * world.Random.NextDouble() - 1));
            if (business.Trouble != null)
            {
                profit -= Math.Abs(profit) * TroubleLoss;
                if (business.hasManager)
                {
                    profit -= business.FixPrice(world);
                    business.trouble = 0;
                }
                else if (today - business.troubleDay >= TroubleDays - 1) business.trouble = 0;
            }
            // Le bénéfice affiché compte déjà une taxe de 5 % : seul l'écart décidé par le maire change quelque chose.
            if (profit > 0 && TaxOf != null)
            {
                profit = Math.Round(profit);
                int share = (int)(profit * TaxOf(business.communeId) / 100);
                OnTaxed?.Invoke(business.communeId, share);
                profit -= share - (int)(profit * Online.Civic.UsualTax / 100);
            }
            // Le gérant prend sa part des bons jours seulement.
            if (business.hasManager && profit > 0) profit *= (100 - Business.ManagerShare) / 100.0;
            business.lastProfit = (int)Math.Round(profit);
            business.totalProfit = (int)Math.Min(int.MaxValue, (long)business.totalProfit + business.lastProfit);
            // Les marchandises sont déjà payées : leur prix revient dans la caisse avec le bénéfice.
            business.till = (int)Math.Min(int.MaxValue, (long)business.till + business.lastProfit + business.StockPrice);
            business.stock--;

            string closed = business.WhyClosed(today + 1);
            if (closed != null) world.Notify($"{kind.Name} a fermé. {closed}.");
            else if (isOnline && business.Trouble == null && world.Random.NextDouble() < TroubleChance)
            {
                business.trouble = 1 + world.Random.Next(kind.Troubles.Length);
                business.troubleDay = today + 1;
                world.Notify($"{kind.Name} : {business.Trouble.Text}");
            }
        }

        // ---------------------------------------------------------------- Acheter et vendre

        /// <summary>Renvoie null si l'achat est possible, sinon la raison du refus.</summary>
        public string WhyCannotBuy(BusinessKind kind)
        {
            if (!IsOpen) return "Pas encore à vendre";
            if (world.Law.IsJailed) return "Pas depuis la prison";
            if (Find(kind.Id) != null) return "Il est déjà à toi";
            if (owned.Count >= Limit) return $"{Limit} commerces au plus";
            if (world.Law.RecordDaysLeft > 0) return $"Casier judiciaire : encore {world.Law.RecordDaysLeft} jours";
            if (world.Wave.IsBlocked) return "Compte La Vague bloqué";
            if (!world.Wave.CanPay(kind.Price)) return $"Il te manque {Francs.Of(kind.Price - world.Wave.Balance)} sur La Vague";
            return null;
        }

        public bool Buy(BusinessKind kind, Commune commune)
        {
            string problem = WhyCannotBuy(kind);
            if (problem != null) return Refuse(problem);
            world.Wave.TryPay(kind.Price, kind.Name);
            owned.Add(new Business
            {
                kindId = kind.Id, communeId = commune.Id, option = 1, stock = Business.StockGiven, visitDay = world.Clock.Day
            });
            world.Notify($"{kind.Name} est à toi. Il t'attend dans la rue, à {commune.Name}.");
            return true;
        }

        /// <summary>L'acheteur reprend tout, avec ce qu'il y a dans la caisse. Les marchandises restent.</summary>
        public bool Sell(Business business)
        {
            int amount = Math.Max(0, business.ResaleValue + business.till);
            if (!owned.Remove(business)) return false;
            world.Wave.EarnBusiness(amount, $"Vente : {business.Kind.Name}");
            world.Notify($"{business.Kind.Name} est vendu pour {Francs.Of(amount)}.");
            return true;
        }

        // ---------------------------------------------------------------- Depuis le téléphone

        public string WhyCannotChoose(Business business) => business.optionDay == world.Clock.Day ? "Une seule fois par jour" : null;

        public bool Choose(Business business, int option)
        {
            if (option < 0 || option >= business.Kind.Options.Length || option == business.option) return false;
            string problem = WhyCannotChoose(business);
            if (problem != null) return Refuse(problem);
            business.option = option;
            business.optionDay = world.Clock.Day;
            return true;
        }

        public void SetManager(Business business, bool isHired)
        {
            if (business.hasManager == isHired) return;
            business.hasManager = isHired;
            world.Notify(isHired ? $"Un gérant s'occupe de {business.Kind.Name}. Il garde {Business.ManagerShare} % du bénéfice." : $"Tu reprends {business.Kind.Name} en main.");
        }

        // ---------------------------------------------------------------- Sur place

        /// <summary>Le patron est passé : l'équipe continue, et la caisse part sur La Vague.</summary>
        public bool Collect(Business business)
        {
            if (business.till < 0 && !world.Wave.TryPay(-business.till, $"Pertes : {business.Kind.Name}"))
                return Refuse($"Il manque {Francs.Of(-business.till)} en caisse, et ton solde La Vague ne suffit pas");
            if (business.till > 0) world.Wave.EarnBusiness(business.till, business.Kind.Name);
            world.Notify(business.till > 0 ? $"{Francs.Of(business.till)} arrivent sur La Vague." : business.till < 0 ? "Tu as remis la caisse à zéro." : "L'équipe t'a vu, tout va bien.");
            business.till = 0;
            business.visitDay = world.Clock.Day;
            return true;
        }

        /// <summary>Remplit la réserve jusqu'à ce nombre de jours.</summary>
        public bool Restock(Business business, int days)
        {
            int missing = Math.Min(days, Business.StockLimit) - business.stock;
            if (missing <= 0) return false;
            if (!world.Wave.TryPay(missing * business.StockPrice, $"{business.Kind.Name}, réserve")) return Refuse("Solde La Vague insuffisant");
            business.stock += missing;
            business.visitDay = world.Clock.Day;
            return true;
        }

        public bool Fix(Business business)
        {
            if (business.Trouble == null) return false;
            if (!world.Wave.TryPay(business.FixPrice(world), business.Trouble.Fix)) return Refuse("Solde La Vague insuffisant");
            business.trouble = 0;
            business.visitDay = world.Clock.Day;
            world.Notify("C'est réglé.");
            return true;
        }

        public bool Upgrade(Business business)
        {
            if (business.level >= Business.MaxLevel) return false;
            if (business.WhyCannotGrow is { } goal) return Refuse(goal);
            if (!world.Wave.TryPay(business.UpgradePrice, $"{business.Kind.Name}, travaux")) return Refuse("Solde La Vague insuffisant");
            // Un commerce plus grand vide la même réserve plus vite.
            float before = business.Size;
            business.level++;
            business.stock = (int)(business.stock * before / business.Size);
            business.visitDay = world.Clock.Day;
            world.Notify($"{business.Kind.Name} passe au niveau {business.level}.");
            return true;
        }

        bool Refuse(string problem)
        {
            world.Notify($"{problem}.");
            return false;
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            data.hasBusinesses = IsOpen;
            data.businesses = new List<Business>(owned);
        }

        internal void LoadFrom(SaveData data)
        {
            IsOpen = data.hasBusinesses;
            owned.Clear();
            if (data.businesses != null) owned.AddRange(data.businesses.FindAll(business => business.Kind != null));
            // Une journée de marchandises coûte moins depuis que le mois est plus long : la réserve déjà payée garde sa valeur.
            if (data.version < 2)
                foreach (Business business in owned) business.stock = Math.Min(byte.MaxValue, business.stock * GameClock.DaysPerMonth / GameClock.DaysPerWeek);
            day = world.Clock.Day;
        }
    }
}
