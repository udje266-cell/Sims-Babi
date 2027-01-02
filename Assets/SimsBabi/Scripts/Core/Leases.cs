using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Habiter le bien d'un joueur : comme locataire, dans sa propre maison, ou quelques nuits dans son hôtel.
    /// Le logement vit ici comme les autres ; le bien, son propriétaire et sa caisse sont tenus par le serveur, prévenu par les événements plus bas.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Le bien où l'on habite (Property.Id), puis l'hôtel où l'on dort ; vides sinon. Le téléphone ne les reçoit pas.</summary>
        public string HomeProperty { get; private set; } = "";
        public string StayProperty { get; private set; } = "";

        /// <summary>Il habite l'un de ses biens : l'agence ne rachète pas ce logement-là, il a donc un prix nul.</summary>
        public bool LivesInProperty => IsOwner && HomePrice == 0;

        /// <summary>Locataire d'un joueur.</summary>
        public bool IsTenant => HomeProperty.Length > 0 && !IsOwner;

        /// <summary>Un propriétaire ne reçoit que de l'argent propre ; puis tout ce qui change dans le bail, et la fin d'une nuit d'hôtel. Avec l'identifiant du bien.</summary>
        public Action<string, int> OnRentPaid;
        public Action OnLeaseChanged;
        public Action<string> OnHotelLeft;

        /// <summary>Loyers en retard dus au propriétaire.</summary>
        int OwedRent => IsTenant ? Rent * UnpaidMonths : 0;

        /// <summary>Renvoie null si l'on peut quitter son logement pour le bien d'un joueur, sinon la raison.</summary>
        /// <param name="cost">Premier mois et caution.</param>
        public string WhyCannotRentFrom(int cost)
        {
            if (Law.IsJailed) return "Pas depuis la prison";
            if (IsStaying) return "Termine d'abord ton séjour en résidence";
            if (IsOwner && !LivesInProperty) return "Ton logement est à toi. Vends-le d'abord dans UrImmobilier";
            if (Debt > 0) return "Paie d'abord tes factures en retard";
            long missing = cost - BuyingBudget;
            if (missing <= 0) return null;
            return missing <= DirtyMoney ? "On refuse l'argent sans origine connue" : $"Il manque {Francs.Of(missing)}";
        }

        /// <summary>Déménage dans le logement d'un joueur, meubles de location compris. À vérifier avant avec WhyCannotRentFrom.</summary>
        /// <param name="first">Loyer jusqu'à la fin du mois commun, voir Realty.FirstRent.</param>
        public void RentFrom(string propertyId, Commune commune, HousingType type, int rent, int deposit, int first)
        {
            bool isBigger = HasHome && type > Housing;
            isInDeal = true;
            LeaveHome();
            PayClean(first + deposit, $"Premier loyer et caution, {commune.Name}");
            EndDeal();
            HomeProperty = propertyId;
            Enter(commune, type, rent, deposit);
            if (isBigger) Report(Wish.Deeds.MovedUp);
            Notify($"Bienvenue à {commune.Name} !");
        }

        /// <summary>Renvoie null si l'on peut s'installer dans une de ses maisons, sinon la raison.</summary>
        public string WhyCannotLiveIn() => Law.IsJailed ? "Pas depuis la prison" : IsStaying ? "Termine d'abord ton séjour en résidence"
            : Debt > 0 ? "Paie d'abord tes factures en retard" : null;

        /// <summary>S'installe chez soi : ni loyer ni caution, mais l'eau et le courant. Un ancien logement à soi est revendu à l'agence.</summary>
        public void LiveIn(string propertyId, Commune commune, HousingType type)
        {
            bool isBigger = HasHome && type > Housing;
            LeaveHome(true);
            IsOwner = true;
            HomeProperty = propertyId;
            Enter(commune, type, 0, 0, Fitting.Empty);
            if (isBigger) Report(Wish.Deeds.MovedUp);
            Notify($"Bienvenue chez toi, à {commune.Name} ! Il reste à la meubler.");
        }

        /// <summary>Le bail est fini : la caution couvre les retards, puis lui revient. Un parent l'héberge aussitôt, même s'il dort en résidence.</summary>
        public void EndLease(string reason)
        {
            if (HomeProperty.Length == 0) return;
            bool isAway = IsStaying;
            LeaveHome();
            if (isAway) main = PlaceOf(Plan(HousingType.Studio, Fitting.Rental, City.Communes[0]).Save(), 0);
            else Enter(City.Communes[0], HousingType.Studio, 0, 0);
            Notify($"{reason} Un parent t'héberge en attendant.");
        }

        /// <summary>Le propriétaire a rendu le bien à l'agence : même logement, même loyer, même caution, mais plus de joueur en face.</summary>
        public void RentFromAgency()
        {
            if (!IsTenant) return;
            HomeProperty = "";
            HomeVersion++;
            OnLeaseChanged?.Invoke();
        }

        /// <summary>Quitte le bien, si l'on en habite un : la caution paie d'abord les loyers en retard. À appeler avant d'oublier le contrat.</summary>
        void ForgetProperty()
        {
            if (HomeProperty.Length == 0) return;
            int owed = Math.Min(Math.Min(Deposit, Debt), OwedRent);
            string left = HomeProperty;
            HomeProperty = "";
            if (owed > 0) OnRentPaid?.Invoke(left, owed);
            OnLeaseChanged?.Invoke();
        }

        /// <summary>Paie les charges d'un locataire : la part du propriétaire en argent propre, le reste comme d'habitude. Faux, et rien n'est pris, si l'on ne peut pas.</summary>
        bool TryPayLease(int due, int rent)
        {
            int clean = Math.Min(due, rent);
            if (due > Funds || clean > CleanFunds) return false;
            PayClean(clean, "Loyer");
            return TryPay(due - clean, "Électricité et eau");
        }

        // ---------------------------------------------------------------- Hôtel

        /// <summary>Renvoie null si l'on peut dormir dans l'hôtel d'un joueur, sinon la raison.</summary>
        public string WhyCannotSleepAt(int price)
        {
            if (Law.IsJailed) return "Pas depuis la prison";
            if (!HasHome) return "Trouve d'abord un logement";
            return IsStaying ? "Tu es déjà en résidence" : WhyCannotPayClean(price);
        }

        /// <summary>Paie toutes les nuits d'avance. À vérifier avant avec WhyCannotSleepAt.</summary>
        public void SleepAt(string propertyId, Commune commune, int nights, int price)
        {
            PayClean(price, $"Hôtel, {commune.Name}");
            StartStay(commune, HousingType.Studio, nights);
            StayProperty = propertyId;
            Notify($"Bon séjour à {commune.Name} ! Ton logement et tes affaires t'attendent.");
        }

        void LeaveHotel()
        {
            if (StayProperty.Length == 0) return;
            string left = StayProperty;
            StayProperty = "";
            OnHotelLeft?.Invoke(left);
        }
    }
}
