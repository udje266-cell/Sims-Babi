using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Ce qu'on trouve dans un logement en arrivant.</summary>
    public enum Fitting
    {
        /// <summary>En location : lit, réchaud et salle d'eau du propriétaire.</summary>
        Rental,
        /// <summary>Acheté vide : la salle d'eau seulement.</summary>
        Empty,
        /// <summary>Acheté meublé : tout appartient au joueur, sauf la salle d'eau, scellée.</summary>
        Furnished,
        /// <summary>Résidence louée à la nuit : tout y est, rien n'est au joueur.</summary>
        Residence
    }

    /// <summary>UrImmobilier : prix de vente et prix des nuits. Tout part du loyer de la commune.</summary>
    public static class Estate
    {
        /// <summary>Un logement vide coûte quatre ans de loyer, et l'agence le reprend un peu moins cher.</summary>
        public const int PriceMonths = 48, ResalePercent = 85;

        public const int MaxNights = 14, MinutesPerNight = 24 * 60, ReminderMinutes = 4 * 60;
        const int NightsPerMonth = 7, PriceStep = 500;
        const float NightMarkup = 2.5f;

        static readonly int[] Areas = { 31, 45, 72, 108 };
        static readonly int[] FurniturePrices = new int[Housing.Count];

        /// <summary>Type et détail (meublé, nuits) d'une demande, dans un seul nombre.</summary>
        const int DetailStep = 64;
        public static int Encode(HousingType type, int detail) => (int)type + DetailStep * detail;
        public static HousingType DecodeType(int value) => (HousingType)(value % DetailStep);
        public static int DecodeDetail(int value) => value / DetailStep;

        /// <summary>Surface en mètres carrés ; une case du plan en fait un.</summary>
        public static int Area(HousingType type) => Areas[(int)type];
        public static int Rooms(HousingType type) => (int)type + 1;

        public static bool Sells(Commune commune, HousingType type) => commune.Offers(type) || Mansions.Find(commune, type) != null;

        public static int Price(Commune commune, HousingType type, bool isFurnished)
        {
            Mansion mansion = Mansions.Find(commune, type);
            if (mansion != null) return mansion.Price + (isFurnished ? mansion.FurniturePrice : 0);
            return commune.Rent(type) * PriceMonths + (isFurnished ? FurniturePrice(type) : 0);
        }

        public static int ResaleOf(int price) => (int)(price * (long)ResalePercent / 100);

        static int FurniturePrice(HousingType type)
        {
            if (FurniturePrices[(int)type] > 0) return FurniturePrices[(int)type];
            return FurniturePrices[(int)type] = PriceOf(World.Plan(type, Fitting.Furnished));
        }

        internal static int PriceOf(World furnished)
        {
            int total = 0;
            foreach (Furniture item in furnished.Furniture)
                if (!item.Included) total += item.Definition.Price;
            return total;
        }

        public static int NightPrice(Commune commune, HousingType type) =>
            (int)Math.Round(commune.Rent(type) * NightMarkup / NightsPerMonth / PriceStep) * PriceStep;

        /// <summary>Remise des longs séjours, en pour cent.</summary>
        public static int Discount(int nights) => nights >= 7 ? 20 : nights >= 3 ? 10 : 0;

        public static int StayPrice(Commune commune, HousingType type, int nights) =>
            NightPrice(commune, type) * nights / 100 * (100 - Discount(nights));
    }

    public sealed partial class World
    {
        /// <summary>Vrai si le logement du joueur est à lui. Il ne paie alors plus de loyer.</summary>
        public bool IsOwner { get; private set; }

        /// <summary>Prix du logement sans ses meubles, quand il est à lui.</summary>
        public int HomePrice { get; private set; }

        /// <summary>Hébergé chez un parent : ni loyer ni factures.</summary>
        public bool IsWithFamily => HasHome && Rent == 0 && !IsOwner && !IsStaying;

        /// <summary>Fin du séjour en résidence, ou 0. Le vrai logement attend, meubles compris.</summary>
        public double StayUntil { get; private set; }
        public bool IsStaying => StayUntil > 0;

        /// <summary>Le vrai logement, pendant un séjour.</summary>
        SaveData.Place main = new SaveData.Place();
        bool isReminded;

        /// <summary>Commune et type du vrai logement, même pendant un séjour ; null s'il n'en a plus.</summary>
        public Commune MainCommune => IsStaying ? City.Find(main.communeId) : Commune;
        public HousingType MainHousing => IsStaying ? (HousingType)main.housing : Housing;

        /// <summary>Un logement de démonstration, meublé ou non : pour les prix et pour la visite avant achat.</summary>
        /// <param name="parts">Niveaux et équipements ; null pour ceux du catalogue.</param>
        public static World Plan(HousingType type, Fitting fitting, Commune commune = null, HomeParts? parts = null)
        {
            var plan = new World(Abidjan.City, "", 0) { Commune = commune, Housing = type, Parts = parts ?? Mansions.PartsOf(commune, type) };
            plan.BuildLot(type, fitting);
            return plan;
        }

        /// <summary>La commune d'une rue : la sienne, ou celle du quartier.</summary>
        public static Commune ParentOf(Commune street) => Abidjan.City.Find(Core.Area.ParentId(street.Id)) ?? street;

        /// <summary>La maison meublée d'un habitant du jeu (voir Online.Citizens), le temps d'une visite. Elle ne s'enregistre jamais.</summary>
        internal static World HomeOf(Online.Citizen citizen, Commune commune, double now)
        {
            var home = new World(Abidjan.City, citizen.Person.Name, citizen.Seed, now) { Commune = commune, Housing = citizen.Home.Type, Parts = Mansions.PartsOf(commune, citizen.Home.Type), IsFree = true };
            home.BuildLot(citizen.Home.Type, Fitting.Furnished);
            return home;
        }

        // ---------------------------------------------------------------- Acheter et vendre

        /// <summary>Ce que l'agence rend pour le logement actuel, meubles non compris.</summary>
        public int HomeResale => IsOwner ? Estate.ResaleOf(HomePrice) : 0;

        /// <summary>Le notaire refuse l'argent dont l'origine est illégale.</summary>
        public long BuyingBudget => Wealth - DirtyMoney + HomeResale + Math.Max(0, Deposit - Debt);

        /// <summary>Renvoie null si l'achat est possible, sinon la raison.</summary>
        /// <param name="lot">L'adresse précise, dans une cité ; null pour un logement quelque part dans la commune.</param>
        public string WhyCannotBuyHome(Commune commune, HousingType type, bool isFurnished, Lot lot = null)
        {
            if (Law.IsJailed) return "Pas depuis la prison";
            if (IsStaying) return "Termine d'abord ton séjour en résidence";
            if (lot != null ? !commune.Offers(type) : !Estate.Sells(commune, type)) return "Rien à vendre ici";
            Mansion mansion = lot == null ? Mansions.Find(commune, type) : null;
            if (mansion != null && !IsUnlocked(mansion)) return $"Se débloque à {Francs.Of(mansion.UnlockAt)} sur La Vague";
            if (IsOwner && !LivesInProperty && (lot != null ? lot.Equals(HomeLot) : HomeLot == null && Commune == commune && Housing == type)) return "Tu as déjà ce logement";
            if (IsOwner && Debt > 0) return "Paie d'abord tes factures en retard";
            long missing = Estate.Price(commune, type, isFurnished) - BuyingBudget;
            if (missing <= 0) return null;
            return missing <= DirtyMoney ? "Le notaire refuse l'argent sans origine connue" : $"Il manque {Francs.Of(missing)}";
        }

        public bool BuyHome(Commune commune, HousingType type, bool isFurnished, Lot lot = null)
        {
            string problem = WhyCannotBuyHome(commune, type, isFurnished, lot);
            if (problem != null)
            {
                Notify(problem + ".");
                return false;
            }
            bool isBigger = HasHome && type > Housing;
            isInDeal = true;
            LeaveHome();
            PayClean(Estate.Price(commune, type, isFurnished), $"Achat, {commune.Name}");
            EndDeal();
            IsOwner = true;
            HomePrice = Estate.Price(commune, type, false);
            HomeLot = lot;
            Enter(commune, type, 0, 0, isFurnished ? Fitting.Furnished : Fitting.Empty);
            if (isBigger) Report(Wish.Deeds.MovedUp);
            Notify(lot != null ? $"Les clés sont à toi ! Ton adresse : {lot.Address}." : $"Les clés sont à toi ! Bienvenue à {commune.Name}.");
            return true;
        }

        /// <summary>L'agence reprend le logement ; les meubles du joueur partent avec, à leur prix de revente.</summary>
        public bool SellHome()
        {
            if (!IsOwner || IsStaying || Law.IsJailed) return false;
            if (LivesInProperty)
            {
                Notify("Cette maison est dans tes biens : déménage d'abord, puis vends-la là-bas.");
                return false;
            }
            int resale = HomeResale;
            LeaveHome();
            Notify($"Logement vendu : {Francs.Of(resale)}. Il faut en trouver un autre.");
            HomeChanged?.Invoke();
            return true;
        }

        /// <summary>Paie sans toucher à l'argent illégal.</summary>
        internal void PayClean(int amount, string label)
        {
            int fromWave = Wave.CanPay(1) ? Math.Min(amount, Wave.Balance) : 0;
            Wave.TryPay(fromWave, label);
            TakeCash(amount - fromWave, 0);
        }

        /// <summary>Règle tout de suite les factures en retard.</summary>
        public bool PayDebt()
        {
            if (Debt == 0) return false;
            int owed = OwedRent;
            if (owed > 0 ? !TryPayLease(Debt, owed) : !TryPay(Debt, "Factures en retard"))
            {
                Notify(Debt <= Funds ? "Ton propriétaire refuse l'argent sans origine connue." : $"Il te faut {Francs.Of(Debt)}.");
                return false;
            }
            Debt = UnpaidMonths = 0;
            SettleLate();
            if (owed > 0)
            {
                OnRentPaid?.Invoke(HomeProperty, owed);
                OnLeaseChanged?.Invoke();
            }
            Notify("Tes factures sont à jour.");
            return true;
        }

        // ---------------------------------------------------------------- Résidences

        /// <summary>Renvoie null si le séjour est possible, sinon la raison.</summary>
        public string WhyCannotStay(Commune commune, HousingType type, int nights)
        {
            if (Law.IsJailed) return "Pas depuis la prison";
            if (!HasHome) return "Trouve d'abord un logement";
            if (IsStaying) return "Tu es déjà en résidence";
            if (!commune.Offers(type) || nights < 1 || nights > Estate.MaxNights) return "Aucune résidence libre";
            int missing = Estate.StayPrice(commune, type, nights) - Funds;
            return missing > 0 ? $"Il manque {Francs.Of(missing)}" : null;
        }

        public bool BookStay(Commune commune, HousingType type, int nights)
        {
            string problem = WhyCannotStay(commune, type, nights);
            if (problem != null)
            {
                Notify(problem + ".");
                return false;
            }
            TryPay(Estate.StayPrice(commune, type, nights), $"Résidence, {commune.Name}");
            StartStay(commune, type, nights);
            Notify($"Bon séjour à {commune.Name} ! Ton logement et tes affaires t'attendent.");
            return true;
        }

        void StartStay(Commune commune, HousingType type, int nights)
        {
            main = PlaceOf(Save(), UtilityBill);
            EmptyRooms();
            Settle(commune, type, Fitting.Residence);
            StayUntil = Clock.TotalMinutes + nights * Estate.MinutesPerNight;
            isReminded = false;
        }

        static SaveData.Place PlaceOf(SaveData place, int bill) => new SaveData.Place
        {
            communeId = place.communeId, housing = place.housing, bill = bill, furniture = place.furniture, walls = place.walls, floors = place.floors, roof = place.roof, stairs = place.stairs, lift = place.lift,
            parts = place.homeParts, lowestLevel = place.lowestLevel, highestLevel = place.highestLevel
        };

        /// <summary>Le prix d'une nuit de plus dans la résidence actuelle.</summary>
        public int ExtraNightPrice => IsStaying ? Estate.NightPrice(Commune, Housing) : 0;

        public bool ExtendStay()
        {
            if (!IsStaying || Law.IsJailed) return false;
            if (StayProperty.Length > 0)
            {
                Notify("À l'hôtel, on réserve de nouveau à la fin du séjour.");
                return false;
            }
            if (StayUntil + Estate.MinutesPerNight - Clock.TotalMinutes > Estate.MaxNights * Estate.MinutesPerNight)
            {
                Notify($"{Estate.MaxNights} nuits au plus.");
                return false;
            }
            if (!TryPay(ExtraNightPrice, "Une nuit de plus"))
            {
                Notify("Pas assez d'argent.");
                return false;
            }
            StayUntil += Estate.MinutesPerNight;
            isReminded = false;
            Notify("Ton séjour est prolongé d'une nuit.");
            return true;
        }

        void UpdateStay()
        {
            if (!IsStaying) return;
            if (Clock.TotalMinutes >= StayUntil)
            {
                EndStay();
                return;
            }
            if (isReminded || StayUntil - Clock.TotalMinutes > Estate.ReminderMinutes) return;
            isReminded = true;
            Notify("Ton séjour se termine dans quatre heures de jeu." + (StayProperty.Length > 0 ? "" : " Tu peux le prolonger dans UrImmobilier."));
        }

        /// <summary>Retour au vrai logement, comme il a été laissé. Une fin avant l'heure n'est pas remboursée.</summary>
        public void EndStay()
        {
            if (!IsStaying) return;
            LeaveHotel();
            EmptyRooms();
            Player.Teleport(HomeTemplate.Entrance);
            StayUntil = 0;
            SaveData.Place home = main;
            main = new SaveData.Place();
            if (home.communeId.Length > 0)
            {
                ShowHome(new SaveData
                {
                    communeId = home.communeId, housing = home.housing, furniture = home.furniture, walls = home.walls, floors = home.floors, roof = home.roof, stairs = home.stairs, lift = home.lift,
                    homeParts = home.parts, lowestLevel = home.lowestLevel, highestLevel = home.highestLevel
                });
                Notify("Ton séjour est fini : te voilà rentré à la maison.");
            }
            else
            {
                Commune = null;
                Notify("Ton séjour est fini, et tu n'as plus de logement. Il faut en trouver un.");
                HomeChanged?.Invoke();
            }
            HomeVersion++;
        }

        /// <summary>Le vrai logement est repris pendant un séjour : le joueur garde sa résidence jusqu'au bout. Renvoie le prix de ses meubles.</summary>
        int LoseMainHome()
        {
            int back = 0;
            foreach (SaveData.Item item in main.furniture)
                if (!item.included) back += FurnitureCatalog.Get(item.id).ResaleValue;
            main = new SaveData.Place();
            return back;
        }
    }
}
