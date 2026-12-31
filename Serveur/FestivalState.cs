using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    public sealed class FestivalTicket
    {
        public string Id { get; set; } = "";
        public string AccountId { get; set; } = "";
        public int Amount { get; set; }
    }

    /// <summary>Un événement, ses billets, et ce que les joueurs n'ont pas besoin de voir.</summary>
    public sealed class PlannedFestival
    {
        public Festival Event { get; set; } = new Festival();
        public List<FestivalTicket> Tickets { get; set; } = new List<FestivalTicket>();

        /// <summary>L'autre marié quand c'est un joueur, ou vide.</summary>
        public string PartnerId { get; set; } = "";
        public bool HasReminded { get; set; }

        /// <summary>Le serveur était arrêté pendant l'événement : tout se rembourse.</summary>
        internal bool IsInterrupted;
        internal bool HasStarted, IsGuardChecked;

        /// <summary>Le plus de monde vu à la fois, puis ceux qui sont devant la scène, avec ou sans billet.</summary>
        internal int Peak;
        internal HashSet<string> There = new HashSet<string>();

        internal FestivalTicket TicketOf(string accountId) => Tickets.Find(ticket => ticket.AccountId == accountId);
        internal bool IsInvited(string accountId) => Event.Kind.IsPublic || Event.HostId == accountId || PartnerId.Length > 0 && PartnerId == accountId || TicketOf(accountId) != null;
        internal long Middle => Event.StartsAt + Event.Kind.Minutes * 30000L;
    }

    /// <summary>Une somme à verser sur La Vague, une seule fois.</summary>
    public sealed class FestivalPayout
    {
        public long Number { get; set; }
        public string AccountId { get; set; } = "";
        public int Amount { get; set; }
        public string Label { get; set; } = "";
        public string Text { get; set; } = "";

        /// <summary>Le billet ou l'événement que cette somme solde (Account.FestivalsPaid).</summary>
        public string PaidId { get; set; } = "";

        /// <summary>La part de la commune sur les billets, versée dans la même écriture.</summary>
        public int CityAmount { get; set; }
        public string CommuneId { get; set; } = "";
    }

    public sealed class FestivalState
    {
        public long Number { get; set; }
        public List<PlannedFestival> Festivals { get; set; } = new List<PlannedFestival>();
        public List<FestivalPayout> Payouts { get; set; } = new List<FestivalPayout>();
    }

    /// <summary>
    /// Le registre des événements, et l'argent entre lui et les comptes. L'événement ou le billet s'écrit d'abord ici, puis le compte paie et le note
    /// dans la même écriture : au démarrage, ce qu'aucun compte n'a payé disparaît. Ce qu'un joueur reçoit s'écrit d'abord ici, puis chez lui, avec son numéro.
    /// </summary>
    public sealed partial class GameServer
    {
        const int FestivalSaveMilliseconds = 5000;
        FestivalState festivalState;
        bool isFestivalDirty;
        long nextFestivalSave;

        /// <summary>Change dès que les téléphones doivent revoir la liste.</summary>
        int festivalVersion;

        /// <summary>Comptes qui ont payé, mais que le disque a refusé d'écrire.</summary>
        readonly HashSet<string> festivalUnwritten = new HashSet<string>();

        /// <summary>Ouvert au premier besoin : les comptes sont alors déjà connus.</summary>
        FestivalState FestivalsNow => festivalState ?? OpenFestivals();

        FestivalState OpenFestivals()
        {
            string json = store.LoadFestivals();
            FestivalState state = json == null ? new FestivalState() : JsonSerializer.Deserialize<FestivalState>(json, CivicJson);
            festivalState = state;
            foreach (PlannedFestival one in state.Festivals.ToList())
            {
                // Le plan a pu changer avec une nouvelle version du jeu.
                one.Event.Place = Festival.PlaceIn(one.Event.CommuneId);
                one.Tickets.RemoveAll(ticket => store.Find(ticket.AccountId) is not { } buyer || ticket.Amount > 0 && !buyer.FestivalsPaid.Contains(ticket.Id));
                one.Event.Sold = one.Tickets.Count;
                bool isPaid = one.Event.Kind.IsPublic ? HallOf(one.Event.CommuneId)?.FestivalsPaid.Contains(one.Event.Id) == true : store.Find(one.Event.HostId)?.FestivalsPaid.Contains(one.Event.Id) == true;
                if (!isPaid) Annul(one, "n'a pas pu être enregistré");
                else one.IsInterrupted = Now >= one.Event.StartsAt;
            }
            foreach (TownHall hall in CivicNow.Halls.Values) hall.FestivalsPaid.RemoveWhere(id => !state.Festivals.Exists(one => one.Event.Id == id));
            if (json != null) isFestivalDirty = true;
            return state;
        }

        /// <summary>Écrit le registre. Faux si le disque a refusé : rien de ce qui en dépend ne doit continuer.</summary>
        bool SaveFestivals()
        {
            nextFestivalSave = Now + FestivalSaveMilliseconds;
            isFestivalDirty = true;
            try { store.SaveFestivals(JsonSerializer.Serialize(FestivalsNow, CivicJson)); }
            catch (IOException) { return false; }
            isFestivalDirty = false;
            return true;
        }

        // ---------------------------------------------------------------- Du compte au registre

        /// <summary>L'argent vient d'être pris : le compte s'écrit tout de suite, ou dès que le disque accepte.</summary>
        void WritePayer(Account account)
        {
            try { Save(account); }
            catch (IOException) { festivalUnwritten.Add(account.Id); }
        }

        /// <summary>Vrai si ce que chacun a payé est écrit. Sans cela, rendre l'argent puis tomber en panne en créerait.</summary>
        bool ArePayersWritten(PlannedFestival one)
        {
            foreach (string id in one.Tickets.Select(ticket => ticket.AccountId).Append(one.Event.HostId).Where(festivalUnwritten.Contains).ToList())
            {
                if (store.Find(id) is { } account)
                    try { Save(account); }
                    catch (IOException) { return false; }
                festivalUnwritten.Remove(id);
            }
            return !one.Event.Kind.IsPublic || !isCivicDirty || SaveCivic();
        }

        /// <summary>Oublie les paiements dont le registre n'a plus besoin.</summary>
        void ForgetFestivals(Account account)
        {
            if (account.FestivalsPaid.Count == 0) return;
            FestivalState state = FestivalsNow;
            // Le registre sur le disque s'en sert peut-être encore.
            if (isFestivalDirty) return;
            account.FestivalsPaid.RemoveWhere(id => !state.Festivals.Exists(one => one.Event.Id == id || one.Tickets.Exists(ticket => ticket.Id == id)) && !state.Payouts.Exists(payout => payout.PaidId == id));
        }

        // ---------------------------------------------------------------- Du registre au compte

        void PayFromFestival(string accountId, int amount, string paidId, string label, string text, int cityAmount = 0, string communeId = "")
        {
            if (amount <= 0 || store.Find(accountId) is not { } account) return;
            FestivalState state = FestivalsNow;
            state.Number = Math.Max(Math.Max(state.Number, account.FestivalPaidOut) + 1, Now);
            state.Payouts.Add(new FestivalPayout { Number = state.Number, AccountId = accountId, Amount = amount, PaidId = paidId, Label = label, Text = text, CityAmount = cityAmount, CommuneId = communeId });
            isFestivalDirty = true;
        }

        /// <summary>Verse ce que le registre a écrit, jamais avant. Un compte que le disque refuse attend le prochain passage.</summary>
        void SettleFestivalPayouts()
        {
            if (FestivalsNow.Payouts.Count == 0 || isFestivalDirty && !SaveFestivals()) return;
            var stuckAccounts = new HashSet<string>();
            foreach (FestivalPayout payout in FestivalsNow.Payouts.OrderBy(payout => payout.Number).ToList())
            {
                if (stuckAccounts.Contains(payout.AccountId)) continue;
                Account account = store.Find(payout.AccountId);
                if (account != null && !TryWith(account, world =>
                {
                    if (account.FestivalPaidOut >= payout.Number) return;
                    account.FestivalPaidOut = payout.Number;
                    account.FestivalsPaid.Remove(payout.PaidId);
                    world.Wave.ReceivePot(payout.Amount, payout.Label);
                    if (payout.CityAmount > 0) OweCity(account, payout.CommuneId, payout.CityAmount, "Billets d'événements");
                    Whisper(account, payout.Text);
                }))
                {
                    stuckAccounts.Add(payout.AccountId);
                    continue;
                }
                FestivalsNow.Payouts.Remove(payout);
                isFestivalDirty = true;
                ShowMoney(payout.AccountId);
            }
            if (isFestivalDirty) SaveFestivals();
        }

        /// <summary>La commune le reçoit comme une taxe : une seule fois, même après une panne.</summary>
        void OweCity(Account account, string communeId, int amount, string text)
        {
            if (amount <= 0) return;
            account.Taxes.Add(new TaxDue { Number = ++account.TaxNumber, CommuneId = communeId, Amount = amount, Text = text });
            taxed.Add(account.Id);
        }

        // ---------------------------------------------------------------- Finir

        /// <summary>Retire l'événement et rend tous les billets. À appeler une fois les paiements écrits ; l'argent part après l'écriture du registre.</summary>
        void Annul(PlannedFestival one, string why)
        {
            string title = $"« {one.Event.Title} »";
            foreach (FestivalTicket ticket in one.Tickets)
                if (ticket.Amount > 0) PayFromFestival(ticket.AccountId, ticket.Amount, ticket.Id, $"Billet rendu : {one.Event.Title}", $"{title} {why} : {Francs.Of(ticket.Amount)} te sont rendus.");
                else if (store.Find(ticket.AccountId) is { } guest) TellSafely(guest, $"{title} {why}.");
            Forget(one);
        }

        void Forget(PlannedFestival one)
        {
            FestivalsNow.Festivals.Remove(one);
            festivalVersion++;
            isFestivalDirty = true;
        }

        /// <summary>Le jeu s'est arrêté pendant l'événement : les billets sont rendus, la location et les agents aussi. Les droits restent à la commune.</summary>
        void Interrupt(PlannedFestival one)
        {
            const string why = "a été coupé par une panne du jeu";
            int back = one.Event.Kind.Cost(one.Event.Guards) - one.Event.Kind.Permit;
            if (one.Event.Kind.IsPublic)
            {
                // Le budget et sa marque s'écrivent ensemble, avant le registre : jamais rendu deux fois.
                if (HallOf(one.Event.CommuneId) is { } hall && hall.FestivalsPaid.Remove(one.Event.Id)) Move(hall, $"{one.Event.Kind.Name} coupée, rendu", back);
                if (isCivicDirty && !SaveCivic()) return;
                if (store.Find(one.Event.HostId) is { } mayor) TellSafely(mayor, $"« {one.Event.Title} » {why}. Le budget de la commune est remboursé.");
            }
            else PayFromFestival(one.Event.HostId, back, one.Event.Id, $"{one.Event.Kind.Name}, remboursement", $"« {one.Event.Title} » {why} : la location et les agents te sont rendus, {Francs.Of(back)}.");
            Annul(one, why);
        }

        /// <summary>La fin normale : la commune prend sa part des billets, le reste va à l'organisateur.</summary>
        void Finish(PlannedFestival one)
        {
            Account host = store.Find(one.Event.HostId);
            if (host == null)
            {
                Annul(one, "n'a plus d'organisateur");
                return;
            }
            int total = one.Tickets.Sum(ticket => ticket.Amount), city = total * Festival.CityPercent / 100;
            if (total > 0)
                PayFromFestival(host.Id, total - city, one.Event.Id, $"Billets : {one.Event.Title}", $"« {one.Event.Title} » est fini : {Francs.Of(total - city)} de billets pour toi, {Francs.Of(city)} pour la commune.", city, one.Event.CommuneId);
            else TellSafely(host, $"« {one.Event.Title} » est fini. Merci pour la fête !");
            Forget(one);
        }

        /// <summary>Il part dans l'autre ville : ses événements s'annulent, ses billets lui sont rendus. Une erreur de disque fait recommencer le passage.</summary>
        void LeaveFestivals(Account me)
        {
            foreach (PlannedFestival one in FestivalsNow.Festivals.ToList())
            {
                FestivalTicket mine = one.TicketOf(me.Id);
                bool isHost = one.Event.HostId == me.Id;
                if (mine == null && !isHost) continue;
                if (!ArePayersWritten(one)) throw new IOException("Registre des événements indisponible.");
                if (isHost) Annul(one, "est annulé");
                else TakeBack(one, mine);
            }
            if (isFestivalDirty && !SaveFestivals()) throw new IOException("Registre des événements indisponible.");
            SettleFestivalPayouts();
            if (FestivalsNow.Payouts.Exists(payout => payout.AccountId == me.Id)) throw new IOException("Registre des événements indisponible.");
            me.FestivalsPaid.Clear();
        }

        void TakeBack(PlannedFestival one, FestivalTicket ticket)
        {
            one.Tickets.Remove(ticket);
            one.Event.Sold = one.Tickets.Count;
            PayFromFestival(ticket.AccountId, ticket.Amount, ticket.Id, $"Billet rendu : {one.Event.Title}", $"Ton billet est rendu : {Francs.Of(ticket.Amount)}.");
            festivalVersion++;
            isFestivalDirty = true;
        }
    }
}
