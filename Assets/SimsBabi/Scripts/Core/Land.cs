using System;

namespace SimsBabi.Core
{
    /// <summary>Étapes d'une construction, dans l'ordre. Chacune se paie avant de commencer.</summary>
    public enum BuildStage : byte { Land, Foundations, Walls, Roof, Finished }

    /// <summary>Prix et durée d'un chantier. Construire coûte moins cher qu'acheter, mais demande du temps.</summary>
    public static class Works
    {
        /// <summary>Part du prix d'un logement vide, en pour cent, puis durée en jours de jeu.</summary>
        static readonly int[] Shares = { 30, 15, 20, 15, 10 };
        static readonly int[] Days = { 0, 1, 2, 1, 1 };
        const int PriceStep = 1000;

        public static string Label(BuildStage stage)
        {
            switch (stage)
            {
                case BuildStage.Land: return "Terrain";
                case BuildStage.Foundations: return "Fondations";
                case BuildStage.Walls: return "Murs";
                case BuildStage.Roof: return "Toit";
                default: return "Finitions";
            }
        }

        public static int Price(Commune commune, HousingType type, BuildStage stage) =>
            (int)(Estate.Price(commune, type, false) * (long)Shares[(int)stage] / 100 / PriceStep) * PriceStep;

        /// <summary>Durée en minutes de jeu.</summary>
        public static float Minutes(BuildStage stage) => Days[(int)stage] * (float)GameClock.MinutesPerDay;

        /// <summary>Tout ce qui est payé jusqu'à cette étape comprise.</summary>
        public static int Spent(Commune commune, HousingType type, BuildStage last)
        {
            int total = 0;
            for (int i = 0; i <= (int)last; i++) total += Price(commune, type, (BuildStage)i);
            return total;
        }
    }

    public sealed partial class World
    {
        /// <summary>Le terrain du joueur, ou null. Il garde son logement actuel pendant les travaux.</summary>
        public Commune SiteCommune { get; private set; }
        public HousingType SiteHousing { get; private set; }

        /// <summary>L'adresse du terrain, dans une cité ou un quartier ; null s'il est ailleurs dans la commune.</summary>
        public Lot SiteLot { get; private set; }

        /// <summary>Dernière étape terminée.</summary>
        public BuildStage SiteStage { get; private set; }

        /// <summary>Fin de l'étape en cours, ou 0 si personne ne travaille.</summary>
        public double WorksUntil { get; private set; }
        public bool HasSite => SiteCommune != null;
        public bool IsBuilding => WorksUntil > 0;
        public BuildStage NextStage => SiteStage == BuildStage.Finished ? BuildStage.Finished : SiteStage + 1;
        public int NextStagePrice => HasSite && SiteStage != BuildStage.Finished ? Works.Price(SiteCommune, SiteHousing, NextStage) : 0;

        /// <summary>L'agence reprend le terrain avec ce qui est déjà payé dessus.</summary>
        public int SiteResale => HasSite ? Estate.ResaleOf(Works.Spent(SiteCommune, SiteHousing, IsBuilding ? NextStage : SiteStage)) : 0;

        /// <summary>Un plan montré à cette étape de sa construction.</summary>
        public BuildStage Stage { get; private set; } = BuildStage.Finished;

        /// <summary>Le chantier tel qu'il est, pour le visiter.</summary>
        public static World PlanSite(HousingType type, BuildStage stage, Commune commune)
        {
            World plan = Plan(type, Fitting.Empty, commune);
            plan.Stage = stage;
            if (stage != BuildStage.Finished) plan.furniture.Clear();
            return plan;
        }

        /// <summary>L'argent que le notaire et les maçons acceptent.</summary>
        int CleanFunds => Funds - DirtyMoney;

        internal string WhyCannotPayClean(int price)
        {
            int missing = price - CleanFunds;
            if (missing <= 0) return null;
            return missing <= DirtyMoney ? "On refuse l'argent sans origine connue" : $"Il manque {Francs.Of(missing)}";
        }

        /// <summary>Renvoie null si l'achat est possible, sinon la raison.</summary>
        public string WhyCannotBuyLand(Commune commune, HousingType type)
        {
            if (Law.IsJailed) return "Pas depuis la prison";
            if (HasSite) return "Finis d'abord ton chantier";
            return commune.Offers(type) ? WhyCannotPayClean(Works.Price(commune, type, BuildStage.Land)) : "Pas de terrain ici";
        }

        public bool BuyLand(Commune commune, HousingType type, Lot lot = null)
        {
            string problem = WhyCannotBuyLand(commune, type);
            if (problem != null)
            {
                Notify(problem + ".");
                return false;
            }
            PayClean(Works.Price(commune, type, BuildStage.Land), $"Terrain, {commune.Name}");
            SiteCommune = commune;
            SiteHousing = type;
            SiteLot = lot;
            SiteStage = BuildStage.Land;
            Notify($"{(lot != null ? $"Terrain acheté : {lot.Address}" : $"Le terrain de {commune.Name} est à toi")}. Les maçons attendent ton feu vert.");
            return true;
        }

        /// <summary>Renvoie null si l'étape suivante peut commencer, sinon la raison.</summary>
        public string WhyCannotBuild()
        {
            if (!HasSite || SiteStage == BuildStage.Finished) return "Rien à construire";
            if (Law.IsJailed) return "Pas depuis la prison";
            return IsBuilding ? "Les maçons y travaillent déjà" : WhyCannotPayClean(NextStagePrice);
        }

        /// <summary>Paie l'étape suivante et lance les travaux.</summary>
        public bool Build()
        {
            string problem = WhyCannotBuild();
            if (problem != null)
            {
                Notify(problem + ".");
                return false;
            }
            PayClean(NextStagePrice, $"Chantier : {Works.Label(NextStage).ToLowerInvariant()}");
            WorksUntil = Clock.TotalMinutes + Works.Minutes(NextStage);
            Notify($"C'est parti pour l'étape « {Works.Label(NextStage)} ».");
            return true;
        }

        /// <summary>Les travaux avancent aussi quand le joueur n'est pas là.</summary>
        void UpdateWorks()
        {
            if (!IsBuilding || Clock.TotalMinutes < WorksUntil) return;
            SiteStage = NextStage;
            WorksUntil = 0;
            Notify(SiteStage == BuildStage.Finished ? $"Ta maison de {SiteCommune.Name} est finie ! Tu peux emménager."
                : $"{Works.Label(SiteStage)} : c'est fait. Étape suivante : {Works.Label(NextStage).ToLowerInvariant()}.");
        }

        public bool SellLand()
        {
            if (!HasSite || Law.IsJailed) return false;
            int resale = SiteResale;
            ForgetSite();
            EarnSale(resale, "Vente du terrain");
            Notify($"Terrain vendu : {Francs.Of(resale)}.");
            return true;
        }

        void ForgetSite()
        {
            SiteCommune = null;
            SiteLot = null;
            SiteStage = BuildStage.Land;
            WorksUntil = 0;
        }

        /// <summary>Renvoie null si le joueur peut s'installer dans sa maison, sinon la raison.</summary>
        public string WhyCannotMoveIn()
        {
            if (!HasSite || SiteStage != BuildStage.Finished) return "La maison n'est pas finie";
            if (Law.IsJailed) return "Pas depuis la prison";
            if (IsStaying) return "Termine d'abord ton séjour en résidence";
            return IsOwner && Debt > 0 ? "Paie d'abord tes factures en retard" : null;
        }

        /// <summary>S'installe dans la maison construite. L'ancien logement est rendu, ou revendu s'il était à lui.</summary>
        public bool MoveIn()
        {
            string problem = WhyCannotMoveIn();
            if (problem != null)
            {
                Notify(problem + ".");
                return false;
            }
            Commune commune = SiteCommune;
            HousingType type = SiteHousing;
            Lot lot = SiteLot;
            bool isBigger = HasHome && type > Housing;
            ForgetSite();
            LeaveHome(true);
            IsOwner = true;
            HomePrice = Estate.Price(commune, type, false);
            HomeLot = lot;
            Enter(commune, type, 0, 0, Fitting.Empty);
            if (isBigger) Report(Wish.Deeds.MovedUp);
            Notify($"Bienvenue chez toi, à {commune.Name} ! Il reste à la meubler.");
            return true;
        }

        void SaveSite(SaveData data)
        {
            data.siteCommuneId = SiteCommune != null ? SiteCommune.Id : "";
            data.siteHousing = (int)SiteHousing;
            data.siteLot = SiteLot?.Id ?? "";
            data.siteStage = (int)SiteStage;
            data.worksUntil = WorksUntil;
        }

        void ShowSite(SaveData data)
        {
            SiteCommune = City.Find(data.siteCommuneId);
            SiteHousing = (HousingType)data.siteHousing;
            SiteLot = Lot.Parse(City, data.siteLot);
            SiteStage = (BuildStage)data.siteStage;
            WorksUntil = data.worksUntil;
        }
    }
}
