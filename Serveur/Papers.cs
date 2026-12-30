using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Une facture en attente, rangée dans le compte de celui qui doit la payer.</summary>
    public sealed class AskedBill
    {
        public string Id { get; set; }
        public string FromId { get; set; }
        public string Reason { get; set; }
        public int Amount { get; set; }
        public DateTime At { get; set; }

        internal Account Payer;
    }

    /// <summary>
    /// Papiers montrés et factures entre joueurs. Tout commence face à face.
    /// Une facture payée part du compte en même temps que l'argent : un double appui n'en trouve plus.
    /// </summary>
    public sealed partial class GameServer
    {
        const int PapersMilliseconds = 1000, PaperShowsPerWindow = 10, PaperAsksPerWindow = 5, MaxReceivedBills = 20, MaxPaperNews = 10;

        /// <summary>Après un refus, l'attente avant de redemander à la même personne.</summary>
        const int AfterRefusalMilliseconds = 600000, SameBillMilliseconds = 10000;

        /// <summary>Un personnage tout neuf ne donne pas d'argent : une journée de jeu, comme pour un envoi.</summary>
        static readonly TimeSpan NewcomerTime = TimeSpan.FromSeconds(GameClock.MinutesPerDay / SharedTime.GameMinutesPerSecond);

        readonly Dictionary<string, AskedBill> bills = new Dictionary<string, AskedBill>();

        /// <summary>Factures reçues ou envoyées, par joueur.</summary>
        readonly Dictionary<string, List<AskedBill>> billsOf = new Dictionary<string, List<AskedBill>>();
        readonly Dictionary<string, Queue<long>> paperShows = new Dictionary<string, Queue<long>>(), paperAsks = new Dictionary<string, Queue<long>>();

        /// <summary>« Celui qui demande>celui qui a refusé », et l'heure où il peut redemander.</summary>
        readonly Dictionary<string, long> refusals = new Dictionary<string, long>();
        readonly Dictionary<string, (int Day, int Count)> cashPaid = new Dictionary<string, (int Day, int Count)>();
        long nextPapers;

        bool ApplyPapers(Player player, ClientAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.ShowPaper: ShowPaper(player, action.Text, action.Value); return true;
                case ActionKind.SendBill: SendBill(player, action.Text, action.Value); return true;
                case ActionKind.AnswerBill: AnswerBill(player, action.Text, action.Value); return true;
                case ActionKind.CancelBill: CancelBill(player, action.Text); return true;
                default: return false;
            }
        }

        /// <summary>Au démarrage : les factures et les contrats gardent leur compte en mémoire tant qu'ils durent.</summary>
        void LoadPapers(Account payer)
        {
            foreach (AskedBill bill in payer.Bills) Track(bill, payer);
            foreach (SignedDeal deal in payer.Deals) Track(deal, payer);
        }

        static void AddTo<T>(Dictionary<string, List<T>> index, string id, T item)
        {
            if (!index.TryGetValue(id, out List<T> items)) index.Add(id, items = new List<T>());
            items.Add(item);
        }

        static void RemoveFrom<T>(Dictionary<string, List<T>> index, string id, T item)
        {
            if (index.TryGetValue(id, out List<T> items) && items.Remove(item) && items.Count == 0) index.Remove(id);
        }

        void Track(AskedBill bill, Account payer)
        {
            bill.Payer = payer;
            bills[bill.Id] = bill;
            AddTo(billsOf, payer.Id, bill);
            AddTo(billsOf, bill.FromId, bill);
        }

        IReadOnlyList<AskedBill> BillsOf(string id) => billsOf.TryGetValue(id, out List<AskedBill> mine) ? mine : Array.Empty<AskedBill>();

        /// <summary>L'autre joueur s'il est à portée de main dans la même rue, ou null après avoir dit pourquoi.</summary>
        Player Facing(Player player, string id)
        {
            Player other = player.Instance?.Players.Find(someone => someone.Account.Id == id);
            string problem = other == null || other == player || !CanSee(player, other) ? "Il faut être côte à côte, dans la même rue."
                : StreetMap.Distance(PlaceOf(player.Walk), PlaceOf(other.Walk)) > Protocol.HandMeters ? "Approche-toi d'abord." : null;
            if (problem == null) return other;
            player.Notify(problem);
            return null;
        }

        // ---------------------------------------------------------------- Papiers

        void ShowPaper(Player player, string id, int number)
        {
            if (number < 0 || number > (int)PaperKind.CarPapers || !(Facing(player, id) is { } other)) return;
            var kind = (PaperKind)number;
            Account me = player.Account;
            World world = me.World;
            string problem = kind == PaperKind.Licence && !world.Garage.HasLicence ? "Tu n'as pas encore le permis."
                : kind == PaperKind.CarPapers && world.Garage.Car == null ? "Tu n'as pas de voiture."
                : !IsUnder(paperShows, me.Id, PaperShowsPerWindow) ? "Doucement, attends un peu." : null;
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            if (me.PaperNumber.Length == 0) me.PaperNumber = RandomNumberGenerator.GetString("0123456789", 9);
            bool isIdentity = kind == PaperKind.Identity;
            var paper = new Paper
            {
                Kind = kind, OwnerId = me.Id, OwnerName = me.Name, Look = me.Look,
                Number = $"{(isIdentity ? "CI" : kind == PaperKind.Licence ? "PC" : "CG")} {me.PaperNumber[..3]} {me.PaperNumber[3..6]} {me.PaperNumber[6..]}",
                HomeId = isIdentity ? world.Commune?.Id ?? "" : "",
                // Un métier illégal ne se lit nulle part.
                JobId = isIdentity && world.Job is { IsIllegal: false } job ? job.Id : "",
                CarId = kind == PaperKind.CarPapers ? world.Garage.Car.Id : "",
                CarColor = (byte)(kind == PaperKind.CarPapers ? world.Garage.Color : 0)
            };
            var packet = new PacketWriter(ServerMessage.Paper);
            paper.Write(packet);
            other.Send(packet);
            player.Notify($"{other.Account.Name} regarde {(isIdentity ? "ta carte d'identité" : kind == PaperKind.Licence ? "ton permis" : "ta carte grise")}.");
        }

        // ---------------------------------------------------------------- Factures

        string WhyCannotInsist(Account me, Account other) =>
            refusals.GetValueOrDefault($"{me.Id}>{other.Id}") > Now ? $"{other.Name} vient de refuser. Laisse-lui un peu de temps." : null;

        void SendBill(Player player, string text, int amount)
        {
            string[] parts = text.Split('|', 2);
            if (parts.Length != 2 || !(Facing(player, parts[0]) is { } other)) return;
            Account me = player.Account, payer = other.Account;
            string reason = Tidy(parts[1], Bill.MaxReasonLength);
            List<AskedBill> waiting = payer.Bills.FindAll(bill => bill.FromId == me.Id);
            string problem = amount < Bill.MinAmount || amount > Bill.MaxAmount ? $"Une facture va de {Francs.Of(Bill.MinAmount)} à {Francs.Of(Bill.MaxAmount)}."
                : !reason.Any(char.IsLetterOrDigit) ? "Écris d'abord le motif."
                : waiting.Exists(bill => bill.Amount == amount && bill.Reason == reason && (utcNow() - bill.At).TotalMilliseconds < SameBillMilliseconds) ? "Cette facture vient de partir."
                : waiting.Count >= Bill.MaxWaiting ? $"{payer.Name} a déjà {Bill.MaxWaiting} factures de toi en attente."
                : payer.Bills.Count >= MaxReceivedBills ? $"{payer.Name} a déjà trop de factures en attente."
                : WhyCannotInsist(me, payer) ?? (IsUnder(paperAsks, me.Id, PaperAsksPerWindow) ? null : "Beaucoup de papiers d'un coup. Attends une minute.");
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            var bill = new AskedBill { Id = Guid.NewGuid().ToString("N"), FromId = me.Id, Reason = reason, Amount = amount, At = utcNow() };
            payer.Bills.Add(bill);
            Track(bill, payer);
            Save(payer);
            RememberText(other, me, "facture", Cut(parts[1], Bill.MaxReasonLength));
            player.Notify($"Facture de {Francs.Of(amount)} donnée à {payer.Name}.");
            other.Notify($"{me.Name} te tend une facture de {Francs.Of(amount)} : {reason}.");
            SendPapers(me.Id, payer.Id);
        }

        void AnswerBill(Player player, string id, int answer)
        {
            Account me = player.Account;
            AskedBill bill = me.Bills.Find(one => one.Id == id);
            Account seller = bill == null ? null : store.Find(bill.FromId);
            if (bill == null || seller == null)
            {
                player.Notify("Cette facture n'attend plus.");
                SendPapers(player);
                return;
            }
            string problem = null;
            switch (answer)
            {
                case 0:
                    refusals[$"{seller.Id}>{me.Id}"] = Now + AfterRefusalMilliseconds;
                    Drop(bill);
                    Tell(seller, $"{me.Name} refuse ta facture : {bill.Reason}.");
                    break;
                case 1:
                    if (!(Facing(player, seller.Id) is { } other)) return;
                    problem = player.IsChased || other.IsChased ? "Pas maintenant : la police est là"
                        : utcNow() - me.CreatedAt < NewcomerTime ? "Personnage trop récent : attends un jour de jeu"
                        : me.World.Money < bill.Amount ? "Pas assez de liquide"
                        : seller.World.CashRoom < bill.Amount ? $"{seller.Name} ne peut pas prendre autant de liquide sur lui. Paie avec La Vague" : null;
                    if (problem != null) break;
                    me.World.GiveCash(seller.World, bill.Amount);
                    seller.GivenCash += bill.Amount;
                    string pair = $"{me.Id}>{seller.Id}";
                    cashPaid[pair] = (Today, CashPaidToday(me.Id, seller.Id) + 1);
                    Settle(bill);
                    Save(seller);
                    break;
                case 2:
                    problem = !me.World.Phone.IsSmart ? NeedsSmart : me.World.Wave.WhyCannotSend(bill.Amount)
                        ?? (IsWaveOpen(seller) ? null : $"{seller.Name} n'a pas de compte La Vague");
                    if (problem != null) break;
                    if (!me.World.Phone.UseApp()) return;
                    problem = Transfer(me, seller, bill.Amount, $"Facture : {bill.Reason}", $"Facture payée : {bill.Reason}", () => Settle(bill));
                    break;
                default: return;
            }
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }
            if (answer == 0) return;
            player.Notify($"Facture payée à {seller.Name} : {Francs.Of(bill.Amount)}.");
            Tell(seller, $"{me.Name} a payé ta facture : {Francs.Of(bill.Amount)}{(answer == 1 ? " en liquide" : " sur La Vague")}.");
            ShowMoney(seller.Id);
            SendPapers(me.Id, seller.Id);
            WarnRepeats(me, seller);
        }

        /// <summary>Retire la facture et enregistre celui qui la payait, avec son nouveau solde.</summary>
        void Settle(AskedBill bill)
        {
            bills.Remove(bill.Id);
            RemoveFrom(billsOf, bill.Payer.Id, bill);
            RemoveFrom(billsOf, bill.FromId, bill);
            bill.Payer.Bills.Remove(bill);
            Save(bill.Payer);
        }

        void Drop(AskedBill bill)
        {
            Settle(bill);
            SendPapers(bill.Payer.Id, bill.FromId);
        }

        void CancelBill(Player player, string id)
        {
            AskedBill bill = bills.GetValueOrDefault(id);
            if (bill == null || bill.FromId != player.Account.Id)
            {
                player.Notify("Cette facture n'attend plus.");
                SendPapers(player);
                return;
            }
            Drop(bill);
            player.Notify("Facture retirée.");
        }

        // ---------------------------------------------------------------- Argent entre deux comptes

        int Today => (int)(SharedTime.At(utcNow()) / GameClock.MinutesPerDay) + 1;

        int CashPaidToday(string from, string to) => cashPaid.TryGetValue($"{from}>{to}", out var paid) && paid.Day == Today ? paid.Count : 0;

        bool IsWaveOpen(Account account) => account.World?.Wave.IsOpen ?? account.Life?.wave?.isOpen ?? false;

        /// <summary>
        /// De La Vague à La Vague, même hors ligne, avec les règles d'un envoi. Renvoie la raison du refus, ou null.
        /// « settle » change la facture ou le contrat rangé chez celui qui paie : tout s'écrit d'un coup, donc une échéance ne part jamais deux fois.
        /// </summary>
        string Transfer(Account from, Account to, int amount, string spent, string received, Action settle)
        {
            string problem = With(from, world =>
            {
                string why = world.Wave.WhyCannotSend(amount);
                if (why != null) return why;
                world.Wave.PayPlayer(amount, to.Id, spent);
                settle?.Invoke();
                return null;
            });
            if (problem != null) return problem;
            With(to, world =>
            {
                world.Wave.ReceiveShare(amount, received);
                return true;
            });
            ShowMoney(from.Id);
            ShowMoney(to.Id);
            return null;
        }

        void ShowMoney(string id)
        {
            if (players.TryGetValue(id, out Player online)) SendLife(online);
        }

        // ---------------------------------------------------------------- Nouvelles, rappels et envoi

        /// <summary>Dit tout de suite à un joueur connecté, gardé pour les autres.</summary>
        void Tell(Account account, string text)
        {
            if (players.TryGetValue(account.Id, out Player online) && online.IsConnected)
            {
                online.Notify(text);
                return;
            }
            account.PaperNews.Add(text);
            if (account.PaperNews.Count > MaxPaperNews) account.PaperNews.RemoveAt(0);
            Save(account);
        }

        static void TellPapers(Player player)
        {
            foreach (string text in player.Account.PaperNews) player.Notify("Pendant ton absence : " + text);
            player.Account.PaperNews.Clear();
        }

        void TickPapers(long now)
        {
            if (now < nextPapers) return;
            nextPapers = now + PapersMilliseconds;
            foreach (AskedBill bill in bills.Values.Where(bill => utcNow() >= bill.At.AddDays(Bill.Days)).ToList()) Drop(bill);
            foreach (string pair in refusals.Where(pair => pair.Value <= now).Select(pair => pair.Key).ToList()) refusals.Remove(pair);
            int today = Today;
            foreach (string pair in cashPaid.Where(pair => pair.Value.Day != today).Select(pair => pair.Key).ToList()) cashPaid.Remove(pair);
            TickDeals();
        }

        /// <summary>Plus amis, ou bloqué : factures et propositions tombent, travail et location s'arrêtent. Un prêt continue de se rembourser.</summary>
        /// <param name="me">Celui qui rompt.</param>
        void ForgetPapers(Account me, Account other)
        {
            foreach (AskedBill bill in BillsOf(me.Id).Where(bill => bill.Payer == other || bill.FromId == other.Id).ToList()) Drop(bill);
            foreach (SignedDeal deal in DealsOf(me.Id).Where(deal => deal.Has(other.Id)).ToList())
                if (deal.Terms.State == DealState.Proposed) Drop(deal);
                else if (deal.Terms.Kind != DealKind.Loan) Break(deal, me);
        }

        void SendPapers(params string[] ids)
        {
            foreach (string id in ids) SendPapers(players.GetValueOrDefault(id));
        }

        void SendPapers(Player player)
        {
            if (player == null || !player.IsConnected) return;
            string me = player.Account.Id;
            var packet = new PacketWriter(ServerMessage.Papers);
            List<AskedBill> mine = BillsOf(me).OrderByDescending(bill => bill.At).Take(byte.MaxValue).ToList();
            packet.Add((byte)mine.Count);
            foreach (AskedBill bill in mine)
            {
                bool isMine = bill.FromId == me;
                string other = isMine ? bill.Payer.Id : bill.FromId;
                new Bill { Id = bill.Id, OtherId = other, OtherName = store.Find(other)?.Name ?? "", Reason = bill.Reason, Amount = bill.Amount, IsMine = isMine }.Write(packet);
            }
            IReadOnlyList<SignedDeal> deals = DealsOf(me);
            packet.Add((byte)deals.Count);
            foreach (SignedDeal deal in deals) deal.Terms.Write(packet);
            player.Send(packet);
        }
    }
}
