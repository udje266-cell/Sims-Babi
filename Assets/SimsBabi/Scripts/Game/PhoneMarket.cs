using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UrImmobilier : louer, acheter ou dormir chez un autre joueur, puis son bail et la note de l'hôtel.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly string[] MarketTabs = { "À louer", "À vendre", "Hôtels" };
        static readonly string[] Grades = { "Décevant", "Moyen", "Correct", "Très bien", "Parfait" };
        ListingKind marketTab;
        Commune marketCommune;
        long marketAskedAt;
        string marketAskedFor = "", listingId = "";
        int hotelNights = 1, grade;

        /// <summary>La dernière annonce ouverte, relue dans la liste du serveur : son prix a pu changer.</summary>
        Listing Shown => client.MarketCommuneId == marketCommune?.Id ? client.Market.Find(one => one.PropertyId == listingId && one.Kind == marketTab) : null;

        void AskMarket(bool isNow = false)
        {
            if (!isNow && marketAskedFor == marketCommune.Id && client.Now - marketAskedAt < RealtyRefresh) return;
            marketAskedFor = marketCommune.Id;
            marketAskedAt = client.Now;
            client.Do(ActionKind.AskMarket, marketCommune.Id);
        }

        void OpenMarket(ListingKind tab)
        {
            marketTab = tab;
            marketCommune = wantedCommune ?? marketCommune ?? world.Commune ?? world.City.Communes[0];
            Go(ShowMarket);
        }

        /// <summary>Depuis la rue, devant l'immeuble ou l'hôtel d'un joueur : ses annonces, ou ses propres biens.</summary>
        public void OpenBuilding(string communeId, Facade building)
        {
            if (Phone.Handset == null)
            {
                shop.SetActive(true);
                return;
            }
            if (!Phone.HasSim || !Phone.IsSmart) return;
            Open(ShowHome);
            Go(ShowEstate);
            if (building.Id == client.PlayerId)
            {
                Go(ShowProperties);
                return;
            }
            marketCommune = world.City.Find(communeId);
            Listing found = ListingOf(client, communeId, building);
            marketTab = found != null ? found.Kind : BuildingKind.Find(building.BuildingId)?.IsHotel == true ? ListingKind.Hotel : ListingKind.Rent;
            Go(ShowMarket);
        }

        /// <summary>Une annonce ouverte pour ce bâtiment, ou null. La façade ne dit pas quel bien c'est : on compare le propriétaire et le bâtiment.</summary>
        internal static Listing ListingOf(OnlineClient client, string communeId, Facade building) => client.MarketCommuneId != communeId ? null
            : client.Market.Find(one => one.KindId == building.BuildingId && one.Look == building.Look && one.OwnerName == building.Name && (one.Kind == ListingKind.Sale || one.Free > 0));

        // ---------------------------------------------------------------- Les annonces d'une commune

        void ShowMarket()
        {
            AskMarket();
            Head("Annonces des joueurs");
            IReadOnlyList<Commune> communes = world.City.Communes;
            void Pick(int step)
            {
                int index = 0;
                while (communes[index] != marketCommune) index++;
                marketCommune = communes[(index + step + communes.Count) % communes.Count];
                spots.Remove("annonces");
                held = null;
            }
            Turn(TitleHeight, marketCommune.Name, () => Pick(-1), () => Pick(1));
            float y = TitleHeight + Ui.Touch + 8f, third = (Column - 16f) / 3f;
            for (int i = 0; i < MarketTabs.Length; i++)
            {
                var tab = (ListingKind)i;
                Ui.Tab(page, new Rect(Pad + i * (third + 8f), y, third, Ui.Touch), MarketTabs[i], tab == marketTab, () =>
                {
                    marketTab = tab;
                    held = null;
                    spots.Remove("annonces");
                    Draw();
                });
            }
            StartSheet("annonces", y + Ui.Touch + 10f);
            if (client.MarketCommuneId != marketCommune.Id) SheetNote("On cherche les annonces…");
            else
            {
                List<Listing> listings = client.Market.FindAll(one => one.Kind == marketTab);
                listings.Sort((a, b) => a.Price.CompareTo(b.Price));
                if (listings.Count == 0) SheetNote(marketTab == ListingKind.Hotel ? "Aucun hôtel de joueur ici pour l'instant." : "Rien ici pour l'instant. Essaie une autre commune.");
                else if (marketTab == ListingKind.Rent) SheetNote(PerMonth + ".");
                foreach (Listing one in listings) AddListingCard(one);
            }
            EndSheet();
        }

        static string TitleOf(Listing one) => BuildingKind.Find(one.KindId)?.Name ?? "Terrain nu";
        static BuildStage StageOf(Listing one) => (BuildStage)one.Stage;

        static string PriceOf(Listing one) => Ui.Money(one.Price) + (one.Kind == ListingKind.Rent ? " / mois" : one.Kind == ListingKind.Hotel ? " / nuit" : "");

        void AddListingCard(Listing one)
        {
            const float row = 144f, photoWidth = 110f, left = photoWidth + 22f;
            Image card = Ui.Box(sheet, new Rect(Pad, at, Column, row - 8f), Ui.Card);
            Ui.MakeClickable(card, () =>
            {
                listingId = one.PropertyId;
                hotelNights = 1;
                spots.Remove("annonce");
                Go(ShowListing);
            });
            AddPropertyPhoto(cars, card.transform, new Rect(10f, 10f, photoWidth, photoWidth * PhotoRatio), one.CommuneId, BuildingKind.Find(one.KindId), one.Look, StageOf(one));
            Shorten(Ui.Label(card.transform, new Rect(left, 8f, Column - left - 8f, 40f), TitleOf(one), Ui.Small));
            Shorten(Ui.Label(card.transform, new Rect(left, 48f, Column - left - 8f, 38f), one.IsMine ? "Ton annonce" : one.OwnerName, Ui.Small, one.IsMine ? Ui.GoldEdge : Ui.Muted));
            if (one.Kind == ListingKind.Hotel) AddStars(card.transform, 14f, 97f, one.Stars, 24f, 5);
            else Ui.Label(card.transform, new Rect(14f, 92f, 150f, 38f), one.Kind == ListingKind.Rent ? Plural(one.Free, "libre", "libres") : SizeLabel(one.Size), Ui.Small, Ui.Muted);
            Ui.Label(card.transform, new Rect(150f, 92f, Column - 164f, 38f), PriceOf(one), Ui.Small, one.Problem.Length > 0 ? Ui.Muted : Ui.Gain, TextAnchor.MiddleRight);
            at += row;
        }

        // ---------------------------------------------------------------- Une annonce

        /// <summary>Le même calcul que pour les séjours du jeu (Estate.StayPrice).</summary>
        static int NightsTotal(int price, int nights) => (int)((long)price * nights / 100 * (100 - Estate.Discount(nights)));

        void ShowListing()
        {
            Listing one = Shown;
            if (one == null)
            {
                Head("Annonce");
                Empty("Cette annonce n'est plus là.");
                return;
            }
            BuildingKind building = BuildingKind.Find(one.KindId);
            bool isOpen = one.IsMine || one.Problem.Length == 0;
            Head(TitleOf(one));
            StartSheet("annonce", TitleHeight, Ui.Touch + 14f);
            const float photo = 176f;
            AddPropertyPhoto(cars, sheet, new Rect(Pad + (Column - photo / PhotoRatio) / 2f, 0f, photo / PhotoRatio, photo), one.CommuneId, building, one.Look, StageOf(one));
            at = photo + 6f;
            Ui.Label(sheet, new Rect(Pad + 6f, at, Column - 12f, 40f), one.IsMine ? "Ton annonce" : $"Propriétaire : {PaperName(one.OwnerName)}", Ui.Small, one.IsMine ? Ui.GoldEdge : (Color?)null);
            at += 42f;
            if (!isOpen) SheetNote(one.Problem, Ui.Warning);
            if (one.Kind == ListingKind.Rent) AddRentLines(one, building);
            else if (one.Kind == ListingKind.Sale) AddSaleLines(one, building);
            else AddHotelLines(one);
            EndSheet();
            string label = one.IsMine ? "Gérer" : one.Kind == ListingKind.Rent ? "Louer" : one.Kind == ListingKind.Sale ? "Acheter" : "Réserver";
            bool canAct = isOpen && !IsRealtyBusy;
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), label, canAct ? Ui.Accent : Ui.Disabled, !canAct ? (Action)null : () =>
            {
                if (!one.IsMine) Go(ShowListingConfirm);
                else
                {
                    Go(ShowProperties);
                    OpenProperty(one.PropertyId);
                }
            }, Ui.Body);
        }

        static string PaperName(string name)
        {
            if (name.Length > 14) name = Protocol.FirstName(name);
            return name.Length > 14 ? name.Substring(0, 13) + "…" : name;
        }

        void AddRentLines(Listing one, BuildingKind building)
        {
            if (building != null) SheetLine("Logement", building.IsHouse ? "toute la maison" : ShortLabel(building.UnitType));
            SheetLine("État", $"{one.Condition} %");
            SheetLine("Loyer du mois", Ui.Money(one.Price));
            SheetLine(one.DepositMonths > 0 ? $"Caution, {one.DepositMonths} mois" : "Caution", one.DepositMonths > 0 ? Ui.Money((long)one.Price * one.DepositMonths) : "aucune");
            SheetNote($"Loyer payé en fin de mois, dans {GameClock.RealTime(client.World.Clock.DaysToMonthEnd)}. En entrant, seulement les jours qui restent.");
            SheetLine("Aujourd'hui", Ui.Money(DueToday(one)), Ui.GoldEdge, Ui.Body);
        }

        /// <summary>Tout ce que l'on paie en signant ; le serveur refait le compte.</summary>
        int DueToday(Listing one) => one.Kind == ListingKind.Rent ? Realty.FirstRent(one.Price, client.World.Clock) + one.Price * one.DepositMonths : one.Kind == ListingKind.Hotel ? NightsTotal(one.Price, hotelNights) : one.Price;

        void AddSaleLines(Listing one, BuildingKind building)
        {
            SheetLine("Terrain", SizeLabel(one.Size));
            if (building != null)
            {
                if (StageOf(one) != BuildStage.Finished) SheetLine("Chantier, fait", Works.Label(StageOf(one)));
                else SheetLine("État", $"{one.Condition} %");
                AddUsual(one.CommuneId, building);
            }
            SheetLine("Prix", Ui.Money(one.Price), Ui.GoldEdge, Ui.Body);
            SheetLine("J'ai", Ui.Money(world.Wealth - world.DirtyMoney));
        }

        void AddHotelLines(Listing one)
        {
            SheetStars("Étoiles", one.Stars);
            SheetLine("Chambres libres", one.Free.ToString());
            SheetStep(Plural(hotelNights, "nuit", "nuits"), "48 min réelles / nuit", hotelNights > 1 ? () => hotelNights-- : (Action)null, hotelNights < Realty.MaxNights ? () => hotelNights++ : (Action)null);
            int full = one.Price * hotelNights, total = DueToday(one);
            SheetLine("Prix d'une nuit", Ui.Money(one.Price));
            if (full > total) SheetLine($"Remise {Estate.Discount(hotelNights)} %", "−" + Ui.Money(full - total), Ui.Gain);
            SheetLine("Total", Ui.Money(total), Ui.GoldEdge, Ui.Body);
        }

        void ShowListingConfirm()
        {
            Listing one = Shown;
            if (one == null || one.IsMine || one.Problem.Length > 0)
            {
                Back();
                return;
            }
            string what = $"{TitleOf(one)}, {CommuneName(one.CommuneId)}";
            int price = one.Price;
            string id = one.PropertyId;
            void Act(ActionKind action, string text, int value)
            {
                DoRealty(action, text, value);
                AskMarket(true);
            }
            if (one.Kind == ListingKind.Rent) Confirm("Louer ce logement ?", what, DueToday(one), one.DepositMonths > 0 ? "Loyer jusqu'à la fin du mois, et caution. Tu quittes ton logement actuel. La caution reste gardée par l'agence." : "Loyer jusqu'à la fin du mois. Tu quittes ton logement actuel.", "Louer",
                () => Act(ActionKind.RentUnit, $"{id}|{one.DepositMonths}", price));
            else if (one.Kind == ListingKind.Sale) Confirm("Acheter ce bien ?", what, price, "Il rejoint tes biens dès que l'argent est versé.", "Acheter", () => Act(ActionKind.BuyProperty, id, price), ShowMarket);
            else Confirm("Réserver ?", $"{what}, {Plural(hotelNights, "nuit", "nuits")}", DueToday(one), "Tes affaires restent chez toi. Partir plus tôt n'est pas remboursé.", "Réserver", () => Act(ActionKind.BookHotel, $"{id}|{price}", hotelNights));
        }

        // ---------------------------------------------------------------- Mon bail et ma note

        /// <summary>Dans « Chez moi » : le bail chez un joueur, puis l'hôtel à noter. Rien si l'on n'a ni l'un ni l'autre.</summary>
        void AddLeaseCards(ref float y)
        {
            void Card(ref float top, string title, string detail, Color color, Action onClick)
            {
                Image card = Ui.Button(page, new Rect(Pad, top, Column, Ui.Touch), null, Ui.Card, onClick);
                Shorten(Ui.Label(card.transform, new Rect(20f, 6f, Column - 90f, 42f), title, Ui.Small));
                Shorten(Ui.Label(card.transform, new Rect(20f, 46f, Column - 90f, 38f), detail, Ui.Small, color));
                Ui.Icon(card.transform, new Rect(Column - 58f, 28f, 36f, 36f), "suivant");
                top += Ui.Touch + 10f;
            }
            PropertyBook book = client.MyProperties;
            if (book.ToRateId.Length > 0) Card(ref y, "Note ton hôtel", book.ToRateName, Ui.Muted, () =>
            {
                grade = 0;
                Go(ShowRate);
            });
            if (book.LeaseId.Length == 0 || book.Lease == null) return;
            Tenancy lease = book.Lease;
            Card(ref y, $"Mon bail, chez {PaperName(book.LandlordName)}", lease.UnpaidMonths > 0 ? "Loyer en retard" : lease.EndDay > 0 ? EndLabel(lease) : "Loyer, caution et congé",
                lease.UnpaidMonths > 0 ? Ui.Warning : lease.EndDay > 0 ? AmberText : Ui.Muted, () => Go(ShowLease));
        }

        void ShowLease()
        {
            PropertyBook book = client.MyProperties;
            Tenancy lease = book.Lease;
            if (book.LeaseId.Length == 0 || lease == null)
            {
                Back();
                return;
            }
            Head("Mon bail");
            StartSheet("bail");
            SheetLine("Propriétaire", PaperName(book.LandlordName));
            SheetLine("Loyer du mois", Ui.Money(lease.Rent), Ui.GoldEdge);
            SheetLine("Caution", lease.Deposit > 0 ? Ui.Money(lease.Deposit) : "aucune");
            SheetLine("Fin du bail", lease.EndDay == 0 ? "pas prévue" : LeaseLeft(lease) is { Length: > 0 } left ? left : "maintenant", lease.EndDay > 0 ? AmberText : (Color?)null);
            if (lease.UnpaidMonths > 0) SheetNote($"{lease.UnpaidMonths} mois impayé{(lease.UnpaidMonths > 1 ? "s" : "")}. Paie vite, ou le bail s'arrête.", Ui.Warning);
            SheetNote($"Prochain loyer dans {GameClock.RealTime(client.World.Clock.DaysToMonthEnd)}, puis tous les {GameClock.MonthLength}. Il part tout seul.");
            if (lease.EndDay > 0) SheetNote("Pense à chercher un autre logement.", AmberText);
            else SheetButton("Donner mon congé", Ui.Card, () => Go(ShowLeaveConfirm));
            EndSheet();
        }

        void ShowLeaveConfirm()
        {
            PropertyBook book = client.MyProperties;
            if (book.LeaseId.Length == 0 || book.Lease == null || book.Lease.EndDay > 0)
            {
                Back();
                return;
            }
            Confirm("Donner ton congé ?", "Ta caution, gardée par l'agence :", book.Lease.Deposit, "Le bail finira bientôt et il te faudra un autre logement. Un loyer impayé est pris sur la caution.", "Donner mon congé", () => DoRealty(ActionKind.LeaveUnit, book.LeaseId), ShowLease);
        }

        void ShowRate()
        {
            PropertyBook book = client.MyProperties;
            if (book.ToRateId.Length == 0)
            {
                Back();
                return;
            }
            Head("Note ton hôtel");
            Shorten(Ui.Label(page, new Rect(Pad + 6f, TitleHeight - 6f, Column - 12f, 40f), book.ToRateName, Ui.Small, Ui.Muted));
            for (int i = 1; i <= Grades.Length; i++)
            {
                int stars = i;
                Image row = Ui.Box(page, new Rect(Pad, TitleHeight + 42f + (Grades.Length - i) * (Ui.Touch + 8f), Column, Ui.Touch), Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    grade = stars;
                    Draw();
                });
                if (grade == stars) Ui.Outline(row.transform, new Rect(0f, 0f, Column, Ui.Touch), Ui.Accent);
                AddStars(row.transform, 18f, 30f, stars, 32f, 5);
                Ui.Label(row.transform, new Rect(214f, 0f, Column - 230f, Ui.Touch), Grades[i - 1], Ui.Small, null, TextAnchor.MiddleRight);
            }
            bool canSend = grade > 0 && !IsRealtyBusy;
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Envoyer ma note", canSend ? Ui.Accent : Ui.Disabled, canSend ? () =>
            {
                DoRealty(ActionKind.RateHotel, book.ToRateId, grade);
                BackTo(ShowEstate);
            } : (Action)null, Ui.Body);
        }
    }
}
