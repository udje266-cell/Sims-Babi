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

    /// <summary>De l'argent pris à un compte, en route vers un autre.</summary>
    public sealed class DueMoney
    {
        public string Id { get; set; }
        public string ToId { get; set; }
        public int Amount { get; set; }
        public string Label { get; set; } = "";

        /// <summary>En liquide plutôt que sur La Vague ; puis le prêt qui commence quand la somme arrive, ou vide.</summary>
        public bool IsCash { get; set; }
        public string DealId { get; set; } = "";
    }

    /// <summary>
    /// Papiers montrés et factures entre joueurs. Tout commence face à face.
    /// Une facture payée part du compte en même temps que l'argent : un double appui n'en trouve plus.
    /// </summary>
    public sealed partial class GameServer
    {
        const int PapersMilliseconds = 1000, PaperShowsPerWindow = 10, SameReaderMilliseconds = 60000, PaperAsksPerWindow = 5, MaxReceivedBills = 20, MaxPaperNews = 10;

        /// <summary>Après un refus, l'attente avant de redemander à la même personne.</summary>
        const int AfterRefusalMilliseconds = 600000, SameBillMilliseconds = 10000;

        /// <summary>Un personnage tout neuf ne donne pas d'argent : une journée de jeu, comme pour un envoi.</summary>
        static readonly TimeSpan NewcomerTime = TimeSpan.FromSeconds(GameClock.MinutesPerDay / SharedTime.GameMinutesPerSecond);

        readonly Dictionary<string, AskedBill> bills = new Dictionary<string, AskedBill>();

        /// <summary>Factures reçues ou envoyées, par joueur.</summary>
        readonly Dictionary<string, List<AskedBill>> billsOf = new Dictionary<string, List<AskedBill>>();
        readonly Dictionary<string, Queue<long>> paperShows = new Dictionary<string, Queue<long>>(), paperAsks = new Dictionary<string, Queue<long>>();

        /// <summary>« Celui qui montre>celui qui regarde », et l'heure où il peut lui montrer un autre papier.</summary>
        readonly Dictionary<string, long> paperReaders = new Dictionary<string, long>();

        /// <summary>« Celui qui demande>celui qui a refusé », et l'heure où il peut redemander.</summary>
        readonly Dictionary<string, long> refusals = new Dictionary<string, long>();
        readonly Dictionary<string, (int Day, int Count)> cashPaid = new Dictionary<string, (int Day, int Count)>();
        long nextPapers;

        bool ApplyPapers(Player player, ClientAction action)
        {
            ResumeStuck();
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

        /// <summary>L'autre joueur s'il est à portée de main dans la même rue, ou dans la même maison ; sinon null, après avoir dit pourquoi.</summary>
        Player Facing(Player player, string id)
        {
            string problem = WhyNotFacing(player, id, out Player other);
            if (problem == null) return other;
            player.Notify(problem);
            return null;
        }

        /// <summary>Même question, sans rien dire à personne : null s'ils sont face à face.</summary>
        string WhyNotFacing(Player player, string id, out Player other)
        {
            bool isHome = player.Instance == null;
            other = (isHome ? Housemates(player) : player.Instance.Players).Find(someone => someone.Account.Id == id);
            return other == null || other == player || !CanSee(player, other) ? isHome ? "Cette personne n'est pas dans la maison." : "Il faut être côte à côte, dans la même rue ou la même maison."
                : !isHome && StreetMap.Distance(PlaceOf(player.Walk), PlaceOf(other.Walk)) > Protocol.HandMeters ? "Approche-toi d'abord." : null;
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
                : paperReaders.GetValueOrDefault($"{me.Id}>{other.Account.Id}>{kind}") > Now ? $"{other.Account.Name} vient de voir ce papier. Attends une minute."
                : !IsUnder(paperShows, me.Id, PaperShowsPerWindow) ? "Doucement, attends un peu." : null;
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            paperReaders[$"{me.Id}>{other.Account.Id}>{kind}"] = Now + SameReaderMilliseconds;
            if (me.PaperNumber.Length == 0) me.PaperNumber = RandomNumberGenerator.GetString("0123456789", 9);
            bool isIdentity = kind == PaperKind.Identity;
            var paper = new Paper
            {
                Kind = kind, OwnerId = me.Id, OwnerName = me.Name, Look = me.Look,
                Number = $"{(isIdentity ? "CI" : kind == PaperKind.Licence ? "PC" : "CG")} {me.PaperNumber[..3]} {me.PaperNumber[3..6]} {me.PaperNumber[6..]}",
                HomeId = world.Commune?.Id ?? "",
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
            if (parts.Length != 2 || !MaySay(player, parts[1]) || !(Facing(player, parts[0]) is { } other)) return;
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
                        : me.World.CleanMoney < bill.Amount ? "Une partie de ton liquide vient d'argent illégal. Une facture se paie en liquide propre"
                        : seller.World.CashRoom < bill.Amount ? $"{seller.Name} ne peut pas prendre autant de liquide sur lui. Paie avec La Vague" : null;
                    if (problem != null) break;
                    me.World.TakeCash(bill.Amount, 0);
                    me.World.ClaimWaiting();
                    string pair = $"{me.Id}>{seller.Id}";
                    cashPaid[pair] = (Today, CashPaidToday(me.Id, seller.Id) + 1);
                    DueMoney cash = Owe(me, seller, bill.Amount, "");
                    cash.IsCash = true;
                    Settle(bill);
                    HandOver(me, cash);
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
            DueMoney due = null;
            string problem;
            try
            {
                problem = With(from, world =>
                {
                    string why = world.Wave.WhyCannotSend(amount);
                    if (why != null) return why;
                    world.Wave.PayPlayer(amount, to.Id, spent);
                    due = Owe(from, to, amount, received);
                    settle();
                    return null;
                });
                if (problem == null) HandOver(from, due);
            }
            catch
            {
                // Le disque a refusé, mais l'argent est déjà parti en mémoire : on reprend cet envoi, on n'en refait pas un autre.
                if (due != null) stuck.Add((from, due));
                throw;
            }
            if (problem != null) return problem;
            ShowMoney(from.Id);
            ShowMoney(to.Id);
            return null;
        }

        /// <summary>Les envois qu'un disque en panne a coupés en deux.</summary>
        readonly List<(Account From, DueMoney Due)> stuck = new List<(Account, DueMoney)>();

        /// <summary>Termine les envois restés au milieu, avant tout autre geste d'argent.</summary>
        void ResumeStuck()
        {
            while (stuck.Count > 0)
            {
                (Account from, DueMoney due) = stuck[0];
                Save(from);
                if (from.Owed.Contains(due)) HandOver(from, due);
                else store.Find(due.ToId)?.Collected.Remove(due.Id);
                stuck.RemoveAt(0);
                ShowMoney(from.Id);
                ShowMoney(due.ToId);
                SendPapers(from.Id, due.ToId);
            }
        }

        /// <summary>Note chez celui qui paie ce que l'autre doit recevoir. À écrire avec le prélèvement.</summary>
        static DueMoney Owe(Account from, Account to, int amount, string label)
        {
            var due = new DueMoney { Id = Guid.NewGuid().ToString("N"), ToId = to.Id, Amount = amount, Label = label };
            from.Owed.Add(due);
            return due;
        }

        /// <summary>
        /// Remet cet argent, une seule fois : celui qui reçoit garde l'identifiant dans la même écriture que la somme,
        /// et ne l'oublie qu'une fois l'autre compte écrit sans elle. Une panne à n'importe quel moment se rattrape au démarrage.
        /// </summary>
        void HandOver(Account from, DueMoney due)
        {
            Account to = store.Find(due.ToId);
            if (to != null && !to.Collected.Contains(due.Id))
                With(to, world =>
                {
                    to.Collected.Add(due.Id);
                    if (due.IsCash) world.Earn(due.Amount, CashOrigin.Person);
                    else world.Wave.ReceiveShare(due.Amount, due.Label);
                    if (due.DealId.Length > 0 && to.Deals.Find(deal => deal.Terms.Id == due.DealId) is { } loan) Start(loan, GameClock.DaysPerMonth);
                    return true;
                });
            // Déjà remis en mémoire : il faut encore que ce soit écrit avant de l'oublier ici.
            else if (to != null) Save(to);
            from.Owed.Remove(due);
            Save(from);
            to?.Collected.Remove(due.Id);
        }

        /// <summary>Au démarrage : remet ce qu'une panne a laissé en route.</summary>
        void ResumeMoney(List<string> owing, List<string> collecting)
        {
            foreach (string id in owing)
            {
                Account from = store.Find(id);
                foreach (DueMoney due in from.Owed.ToList()) HandOver(from, due);
            }
            foreach (string id in collecting)
            {
                Account to = store.Find(id);
                to.Collected.Clear();
                Save(to);
            }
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
            foreach (string pair in paperReaders.Where(pair => pair.Value <= now).Select(pair => pair.Key).ToList()) paperReaders.Remove(pair);
            int today = Today;
            foreach (string pair in cashPaid.Where(pair => pair.Value.Day != today).Select(pair => pair.Key).ToList()) cashPaid.Remove(pair);
            TickDeals(now);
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
            foreach (SignedDeal deal in deals)
            {
                deal.Terms.NeedsMe = deal.Needs(me);
                deal.Terms.Write(packet);
                deal.Terms.NeedsMe = false;
            }
            player.Send(packet);
        }
    }
}
