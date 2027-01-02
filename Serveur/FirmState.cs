using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    public enum FirmPaymentKind : byte { Creation, Deposit, Shares, Meal }

    /// <summary>Une somme déjà payée à une entreprise, rangée avec l'argent du joueur tant que le registre ne l'a pas écrite.</summary>
    public sealed class FirmPayment
    {
        /// <summary>Toujours croissant, d'un compte à l'autre et d'un démarrage à l'autre.</summary>
        public long Number { get; set; }
        public FirmPaymentKind Kind { get; set; }
        public string FirmId { get; set; } = "";
        public int Amount { get; set; }

        /// <summary>Logo, ou parts en pour cent, selon la demande.</summary>
        public int Value { get; set; }

        /// <summary>Création seulement. Plot : la parcelle choisie, ou -1.</summary>
        public int Plot { get; set; } = -1;

        /// <summary>Architecture choisie, ou -1 : la sienne par défaut.</summary>
        public int Paint { get; set; } = -1;
        public string Name { get; set; } = "";
        public string KindId { get; set; } = "";
        public string CommuneId { get; set; } = "";
        public bool IsSociety { get; set; }
    }

    /// <summary>Ce que le registre retient d'un membre, sans le lui montrer.</summary>
    public sealed class StaffNote
    {
        public int JoinedDay { get; set; }

        /// <summary>Service pas encore compté en minutes entières.</summary>
        public long LeftoverMs { get; set; }

        /// <summary>Retraits de cette journée de jeu.</summary>
        public int WithdrawnDay { get; set; }
        public int Withdrawn { get; set; }

        /// <summary>Dernière demande exécutée par le registre : renvoyée après une panne, elle ne compte pas deux fois.</summary>
        public int LastAction { get; set; }
    }

    public sealed class SentOffer
    {
        public CompanyOffer Offer { get; set; } = new CompanyOffer();
        public string FirmId { get; set; } = "";
        public string FromId { get; set; } = "";
        public string ToId { get; set; } = "";
        public DateTime At { get; set; }
    }

    /// <summary>Une entreprise jouée, et ce que ses membres n'ont pas besoin de voir.</summary>
    public sealed class Firm
    {
        public Company Company { get; set; } = new Company();
        public Dictionary<string, StaffNote> Notes { get; set; } = new Dictionary<string, StaffNote>();

        /// <summary>Salaires encore dus à ceux qui sont partis.</summary>
        public Dictionary<string, int> Debts { get; set; } = new Dictionary<string, int>();

        /// <summary>Ceux qui servent en ce moment, puis les rues où elle est montrée, avec sa parcelle.</summary>
        internal readonly List<Player> OnShift = new List<Player>();
        internal readonly Dictionary<Instance, int> Streets = new Dictionary<Instance, int>();
        internal byte[] FacadePacket(int plot) => new PacketWriter(ServerMessage.Facade).Add(new Facade { Plot = plot, Id = Id, Name = Company.Name, BusinessId = Company.KindId, CompanyId = Id, Look = Company.Logo, OnShift = (byte)OnShift.Count, Level = (byte)Company.Level, Helpers = (byte)Company.HelperCount, Paint = Company.Paint }).ToArray();

        internal string Id => Company.Id;
        internal CompanyMember Boss => Company.Team.Find(member => member.Role == CompanyRole.Boss);

        /// <summary>Le matériel et les travaux repris, et les salaires dus.</summary>
        internal int Resale => (int)(Company.Invested * Company.ResalePercent / 100);
        internal long Owed => Company.Team.Sum(member => (long)member.Owed) + Debts.Values.Sum(debt => (long)debt);
        internal bool HasRoom(int amount) => (long)Company.Till + amount <= MostTill;
        const int MostTill = 2000000000;

        internal StaffNote NoteOf(string id)
        {
            if (!Notes.TryGetValue(id, out StaffNote note)) Notes.Add(id, note = new StaffNote());
            return note;
        }

        /// <summary>Note un mouvement, du plus récent au plus ancien. Les ventes d'une journée tiennent sur une ligne.</summary>
        internal void Log(int day, EntryKind kind, string who, int amount)
        {
            List<CompanyEntry> journal = Company.Journal;
            CompanyEntry line = kind == EntryKind.Sales ? journal.Find(old => old.Kind == kind && old.Day == day) : null;
            if (line != null)
            {
                line.Amount = Francs.Sum(line.Amount, amount);
                return;
            }
            journal.Insert(0, new CompanyEntry { Day = day, Kind = kind, Who = who, Amount = amount });
            if (journal.Count > Company.JournalLength) journal.RemoveAt(journal.Count - 1);
        }

        /// <summary>Un article vendu : son prix entre dans la caisse, ses marchandises sortent.</summary>
        internal void Sell(int day, int earned, int stock)
        {
            Company.Till += earned;
            Company.Stock = Math.Max(0, Company.Stock - stock);
            Company.SoldHere = Francs.Sum(Company.SoldHere, earned);
            Log(day, EntryKind.Sales, "", earned);
        }
    }

    /// <summary>Toutes les entreprises jouées d'une ville, écrites d'un seul coup.</summary>
    public sealed class FirmState
    {
        public long Number { get; set; }

        /// <summary>Dernier jour de jeu passé.</summary>
        public int Day { get; set; }
        public List<Firm> Firms { get; set; } = new List<Firm>();
        public List<SentOffer> Offers { get; set; } = new List<SentOffer>();

        /// <summary>Dernière somme écrite de chaque compte, puis versements pas encore écrits chez les joueurs.</summary>
        public Dictionary<string, long> PaymentsSeen { get; set; } = new Dictionary<string, long>();
        public List<Payout> Payouts { get; set; } = new List<Payout>();

        /// <summary>Après une faillite : le jour de jeu où le patron pourra recommencer.</summary>
        public Dictionary<string, int> Failures { get; set; } = new Dictionary<string, int>();
    }

    /// <summary>
    /// Le registre des entreprises, et l'argent entre lui et les comptes : même méthode que les biens (voir PropertyState).
    /// Ce qu'un joueur paie s'écrit d'abord dans son compte, puis le registre l'exécute une seule fois. Ce qu'il reçoit s'écrit d'abord dans le registre.
    /// </summary>
    public sealed partial class GameServer
    {
        const int FirmsMilliseconds = 1000, FirmsSaveMilliseconds = 5000, FirmPaymentsAtOnce = 50, MinBossShares = 51;
        const string FirmLabel = "Entreprise";

        /// <summary>Au-delà, le compte a été réécrit depuis longtemps sans cette somme : inutile de s'en souvenir.</summary>
        const long PaymentMemoryMilliseconds = 24 * 3600 * 1000L;

        FirmState firmState;
        readonly Dictionary<string, Firm> firms = new Dictionary<string, Firm>(), firmOf = new Dictionary<string, Firm>();

        /// <summary>Comptes avec une somme en attente, puis ceux dont le téléphone doit être mis à jour.</summary>
        readonly HashSet<string> firmPayers = new HashSet<string>(), firmViewers = new HashSet<string>();
        bool isFirmDirty, isFirmDiskBroken;
        long lastFirmNumber, nextFirms, nextFirmSave;

        /// <summary>Ouvert au premier besoin : les comptes sont alors déjà connus.</summary>
        FirmState FirmsNow => firmState ?? OpenFirms();
        Firm FirmOf(string accountId) => FirmsNow != null ? firmOf.GetValueOrDefault(accountId) : null;
        Firm FindFirm(string id) => FirmsNow != null ? firms.GetValueOrDefault(id) : null;

        FirmState OpenFirms()
        {
            string json = store.LoadFirms();
            firmState = json == null ? new FirmState { Day = Today } : JsonSerializer.Deserialize<FirmState>(json, CivicJson);
            lastFirmNumber = Math.Max(lastFirmNumber, firmState.Number);
            // Un registre d'avant la 0.5.0 ne connaît pas les façades : sans cela, toutes seraient blanches et pareilles.
            bool isOld = json != null && !json.Contains($"\"{nameof(Company.Paint)}\"", StringComparison.Ordinal);
            foreach (Firm firm in firmState.Firms)
            {
                if (isOld) firm.Company.Paint = Premises.PaintOf(firm.Id);
                firms[firm.Id] = firm;
                foreach (CompanyMember member in firm.Company.Team) firmOf[member.Id] = firm;
            }
            while (firmPayers.Count > 0 && ApplyFirmPayments()) { }
            isFirmDirty = true;
            return firmState;
        }

        /// <summary>Écrit le registre. Faux si le disque a refusé : rien de ce qui en dépend ne doit continuer.</summary>
        bool SaveFirms()
        {
            nextFirmSave = Now + FirmsSaveMilliseconds;
            isFirmDirty = isFirmDiskBroken = true;
            try
            {
                FirmsNow.Number = Math.Max(FirmsNow.Number, lastFirmNumber);
                store.SaveFirms(JsonSerializer.Serialize(FirmsNow, CivicJson));
            }
            catch (IOException) { return false; }
            isFirmDirty = isFirmDiskBroken = false;
            return true;
        }

        // ---------------------------------------------------------------- Du compte au registre

        long NextFirmNumber(Account account) => lastFirmNumber = Math.Max(Math.Max(lastFirmNumber, Math.Max(account.LastFirmPayment, account.FirmPaidOut)) + 1, Now);

        /// <summary>À appeler juste après avoir pris l'argent. Part avec la prochaine écriture du compte.</summary>
        void PayToFirm(Account account, FirmPayment payment)
        {
            payment.Number = account.LastFirmPayment = NextFirmNumber(account);
            account.FirmPayments.Add(payment);
            firmPayers.Add(account.Id);
        }

        /// <summary>Écrit et exécute les sommes en attente. Faux si le disque a refusé quelque part : la boucle réessaie.</summary>
        bool ApplyFirmPayments()
        {
            if (firmPayers.Count == 0) return true;
            var written = new List<Account>();
            bool isFine = true;
            foreach (string id in firmPayers.Take(FirmPaymentsAtOnce).ToList())
            {
                Account account = store.Find(id);
                if (account == null)
                {
                    firmPayers.Remove(id);
                    continue;
                }
                try { Save(account); }
                catch (IOException)
                {
                    isFine = false;
                    continue;
                }
                written.Add(account);
            }
            if (written.Count == 0) return isFine;
            foreach ((Account account, FirmPayment payment) in written.SelectMany(account => account.FirmPayments.Select(payment => (account, payment))).OrderBy(pair => pair.payment.Number).ToList())
            {
                if (payment.Number <= FirmsNow.PaymentsSeen.GetValueOrDefault(account.Id)) continue;
                FirmsNow.PaymentsSeen[account.Id] = payment.Number;
                Execute(account, payment);
            }
            if (!SaveFirms()) return false;
            foreach (Account account in written)
            {
                account.FirmPayments.Clear();
                firmPayers.Remove(account.Id);
                // Un compte absent ne sera pas réécrit de sitôt : le registre finirait par oublier cette somme avant lui.
                if (players.ContainsKey(account.Id)) continue;
                try { Save(account); }
                catch (IOException) { firmPayers.Add(account.Id); }
            }
            return isFine;
        }

        /// <summary>L'argent est déjà pris : ce qui n'est plus possible se rembourse.</summary>
        void Execute(Account payer, FirmPayment payment)
        {
            Firm firm = FindFirm(payment.FirmId);
            int today = Today, back = payment.Amount;
            firmViewers.Add(payer.Id);
            switch (payment.Kind)
            {
                case FirmPaymentKind.Creation when FirmOf(payer.Id) == null:
                    CompanyKind kind = CompanyKind.Find(payment.KindId);
                    firm = new Firm { Company = new Company { Id = payment.FirmId, Name = FreeName(payment.Name) ?? payment.Name, KindId = kind.Id, CommuneId = payment.CommuneId, Plot = payment.Plot, Paint = payment.Paint < 0 ? Premises.PaintOf(payment.FirmId) : (byte)payment.Paint, Logo = (byte)payment.Value, IsSociety = payment.IsSociety } };
                    FirmsNow.Firms.Add(firm);
                    firms[firm.Id] = firm;
                    Join(firm, payer, CompanyRole.Boss, 0, 100);
                    firm.Log(today, EntryKind.Stake, payer.Name, kind.Stake);
                    return;
                case FirmPaymentKind.Creation:
                    // La déclaration est déjà à la commune.
                    back = CompanyKind.Find(payment.KindId).Stake;
                    break;
                case FirmPaymentKind.Deposit when firm != null:
                    firm.Company.Till += payment.Amount;
                    firm.Log(today, EntryKind.Deposit, payer.Name, payment.Amount);
                    PayOwed(firm);
                    return;
                case FirmPaymentKind.Deposit:
                    // Les frais d'un versement qui n'a pas eu lieu.
                    back += payment.Value;
                    break;
                case FirmPaymentKind.Shares when firm != null && WhyNoShares(firm, payer.Id, payment.Value) == null:
                    CompanyMember member = firm.Company.Find(payer.Id) ?? Join(firm, payer, CompanyRole.Partner, 0, 0);
                    // Il vivait de son salaire : ce qu'il a déjà gagné reste dû.
                    Accrue(firm, member);
                    member.Role = CompanyRole.Partner;
                    member.Pay = 0;
                    member.Shares += payment.Value;
                    firm.Boss.Shares -= payment.Value;
                    firm.Company.Till += payment.Amount;
                    firm.Log(today, EntryKind.Shares, payer.Name, payment.Amount);
                    PayOwed(firm);
                    return;
                case FirmPaymentKind.Meal when firm != null:
                    firm.Sell(today, payment.Amount, payment.Amount);
                    PayOwed(firm);
                    return;
            }
            PayFromFirms(payer.Id, back, $"{FirmLabel}, remboursement", $"Ta demande n'a pas pu aboutir : {Francs.Of(back)} te sont rendus.");
        }

        // ---------------------------------------------------------------- Du registre au compte

        void PayFromFirms(string accountId, int amount, string label, string text = "")
        {
            Account account = store.Find(accountId);
            if (amount <= 0 || account == null) return;
            FirmsNow.Payouts.Add(new Payout { Number = NextFirmNumber(account), AccountId = accountId, Amount = amount, Label = label, Text = text });
            isFirmDirty = true;
        }

        /// <summary>Verse ce que le registre a écrit, jamais avant. Un compte que le disque refuse attend le prochain passage.</summary>
        void SettleFirmPayouts()
        {
            if (FirmsNow.Payouts.Count == 0 || isFirmDirty && !SaveFirms()) return;
            var stuck = new HashSet<string>();
            foreach (Payout payout in FirmsNow.Payouts.OrderBy(payout => payout.Number).ToList())
            {
                if (stuck.Contains(payout.AccountId)) continue;
                Account account = store.Find(payout.AccountId);
                if (account != null && !TryWith(account, world =>
                {
                    if (account.FirmPaidOut >= payout.Number) return;
                    account.FirmPaidOut = payout.Number;
                    world.Wave.ReceivePot(payout.Amount, payout.Label);
                    Whisper(account, payout.Text);
                }))
                {
                    stuck.Add(payout.AccountId);
                    continue;
                }
                FirmsNow.Payouts.Remove(payout);
                isFirmDirty = true;
                ShowMoney(payout.AccountId);
            }
        }

        // ---------------------------------------------------------------- Équipe et salaires

        CompanyMember Join(Firm firm, Account account, CompanyRole role, int pay, int shares, int quota = 0)
        {
            var member = new CompanyMember { Id = account.Id, Name = account.Name, Role = role, Pay = pay, Shares = shares, Quota = quota };
            firm.Company.Team.Add(member);
            firmOf[account.Id] = firm;
            StaffNote note = firm.NoteOf(account.Id);
            note.JoinedDay = Today;
            note.LeftoverMs = 0;
            // Les propositions des autres entreprises tombent.
            foreach (SentOffer offer in FirmsNow.Offers.Where(offer => offer.ToId == account.Id && offer.FirmId != firm.Id).ToList()) DropOffer(offer);
            ShowFirm(firm);
            isFirmDirty = true;
            return member;
        }

        void ShowFirm(Firm firm)
        {
            foreach (CompanyMember member in firm.Company.Team) firmViewers.Add(member.Id);
        }

        /// <summary>Ce qu'il a déjà gagné aujourd'hui sans avoir fini son quota : sa part des clients servis.</summary>
        static int PartOf(Company one, CompanyMember member) =>
            member.IsPaid || member.Pay == 0 ? 0 : (int)((long)member.DayPay * Math.Min(member.Served, one.QuotaOf(member)) / one.QuotaOf(member));

        /// <summary>Un contrat d'avant, payé par jour réel : dû s'il a servi un quart d'heure.</summary>
        static int OldPayOf(CompanyMember member) => member.Worked < Company.OldMinutesForPay ? 0 : member.DayPay;

        /// <summary>Il part ou change de contrat avant la fin de sa journée : les clients déjà servis lui sont dus.</summary>
        void Accrue(Firm firm, CompanyMember member)
        {
            if (member.Pay > 0) member.Owed = Francs.Sum(member.Owed, member.Quota > 0 ? PartOf(firm.Company, member) : OldPayOf(member));
            member.StartDay();
            isFirmDirty = true;
        }

        /// <summary>Son quota est rempli : la journée est gagnée tout de suite. À l'appelant de payer (PayOwed).</summary>
        void WinDay(Firm firm, CompanyMember member)
        {
            Company one = firm.Company;
            if (member.Pay == 0 || member.Quota == 0 || member.IsPaid || member.Served < one.QuotaOf(member)) return;
            member.IsPaid = true;
            member.Owed = Francs.Sum(member.Owed, member.DayPay);
            if (!(store.Find(member.Id) is { } account)) return;
            TellSafely(account, $"Quota rempli : {member.Served} clients servis. Ta journée chez {one.Name} est gagnée."
                + (member.Missed > member.Served ? $" Plus de clients perdus que servis : {Company.CutPayPercent} % de la paie." : "") + (member.Owed > one.Till ? " La caisse ne suffit pas encore : ton salaire reste dû." : ""));
            TellOwners(firm, account, $"{member.Name} a rempli son quota chez {one.Name} : {member.Served} clients servis.", $"Un quota est rempli chez {one.Name}.");
        }

        /// <summary>
        /// La fin d'une journée de jeu. Un quota pas fini n'est pas payé, sauf si l'entreprise n'avait plus de clients ou de marchandises : il touche alors sa part.
        /// Un contrat d'avant passe à la journée : son dernier jour réel est payé s'il a servi, puis son salaire est divisé.
        /// </summary>
        void CloseStaffDay(Firm firm)
        {
            Company one = firm.Company;
            foreach (CompanyMember member in one.Team.ToList())
            {
                Account account = member.Pay > 0 ? store.Find(member.Id) : null;
                if (member.Pay > 0 && member.Quota == 0)
                {
                    member.Owed = Francs.Sum(member.Owed, OldPayOf(member));
                    member.Pay = Math.Max(Company.MinPay, (member.Pay / Company.OldPayShare + 250) / 500 * 500);
                    member.Quota = one.MaxQuota;
                    if (account != null)
                    {
                        string terms = $"{Francs.Of(member.Pay)} par jour de jeu, dès que {member.Quota} clients sont servis";
                        TellSafely(account, $"Nouveau contrat chez {one.Name} : {terms}.");
                        TellOwners(firm, account, $"{one.Name} paie maintenant à la journée de jeu. {member.Name} : {terms}.", $"{one.Name} paie maintenant à la journée de jeu.");
                    }
                }
                else if (!one.HasClientsLeft && PartOf(one, member) is > 0 and var part)
                {
                    member.Owed = Francs.Sum(member.Owed, part);
                    if (account != null) TellSafely(account, $"{one.Name} n'avait plus de clients : ta journée est payée pour {member.Served} sur {one.QuotaOf(member)}.");
                }
                member.StartDay();
            }
            PayOwed(firm);
        }

        /// <summary>Règle les salaires dus, chacun en entier, tant que la caisse suit.</summary>
        void PayOwed(Firm firm)
        {
            Company one = firm.Company;
            ShowFirm(firm);
            isFirmDirty = true;
            if (firm.Owed == 0) return;
            foreach (CompanyMember member in one.Team.Where(member => member.Owed > 0).OrderBy(member => member.Owed))
            {
                if (member.Owed > one.Till) continue;
                PayWage(firm, member.Id, member.Name, member.Owed);
                member.Owed = 0;
            }
            foreach (KeyValuePair<string, int> debt in firm.Debts.OrderBy(debt => debt.Value).ToList())
            {
                if (debt.Value > one.Till) continue;
                PayWage(firm, debt.Key, store.Find(debt.Key)?.Name ?? "", debt.Value);
                firm.Debts.Remove(debt.Key);
            }
            if (firm.Owed == 0) one.MissedPays = 0;
        }

        void PayWage(Firm firm, string id, string name, int amount)
        {
            firm.Company.Till -= amount;
            firm.Log(Today, EntryKind.Wages, name, -amount);
            PayFromFirms(id, amount, $"Salaire : {firm.Company.Name}", $"{firm.Company.Name} te verse ton salaire : {Francs.Of(amount)}.");
        }

        /// <summary>Une fois par jour réel : ce qui reste dû se compte comme une paie manquée. Après un long arrêt du serveur, une seule.</summary>
        void CheckDues(Firm firm)
        {
            Company one = firm.Company;
            PayOwed(firm);
            if (firm.Owed == 0) return;
            one.MissedPays++;
            if (one.MissedPays >= Company.MissedBeforeFailure)
            {
                Dissolve(firm, true);
                return;
            }
            TellOwners(firm, null, $"{one.Name} : la caisse ne suffit pas, {Francs.Of(firm.Owed)} de salaires sont dus. Paies manquées de suite : {one.MissedPays} sur {Company.MissedBeforeFailure} avant la faillite.");
        }

        /// <summary>Ce que valent ces parts : la caisse une fois les salaires payés, et le matériel repris.</summary>
        static int WorthOf(Firm firm, int shares) => (int)((Math.Max(0, firm.Company.Till - firm.Owed) + firm.Resale) * shares / 100);

        /// <summary>Il n'est plus de l'équipe. Son salaire dû reste une dette de l'entreprise ; ses parts reviennent au patron.</summary>
        void Depart(Firm firm, CompanyMember member)
        {
            if (players.TryGetValue(member.Id, out Player player)) StopShift(player, "");
            Accrue(firm, member);
            if (member.Owed > 0) firm.Debts[member.Id] = Francs.Sum(firm.Debts.GetValueOrDefault(member.Id), member.Owed);
            firm.Boss.Shares += member.Shares;
            firm.Company.Team.Remove(member);
            firmOf.Remove(member.Id);
            firmViewers.Add(member.Id);
            foreach (SentOffer offer in FirmsNow.Offers.Where(offer => offer.FirmId == firm.Id && offer.FromId == member.Id).ToList()) DropOffer(offer);
            PayOwed(firm);
            SyncStreets(firm);
        }

        /// <summary>
        /// Fermeture ou faillite : le matériel est repris, les salaires passent d'abord, le reste se partage selon les parts.
        /// Des salaires qu'on ne peut pas payer en entier, c'est une faillite. Personne ne paie de sa poche.
        /// </summary>
        void Dissolve(Firm firm, bool isFailure)
        {
            Company one = firm.Company;
            foreach (Player player in firm.OnShift.ToList()) StopShift(player, "");
            foreach (CompanyMember member in one.Team) Accrue(firm, member);
            long total = (long)one.Till + firm.Resale, owed = firm.Owed, paid = Math.Min(total, owed), rest = total - paid;
            if (paid < owed) isFailure = true;
            string bossId = firm.Boss.Id, what = isFailure ? $"{one.Name} est en faillite et ferme." : $"{one.Name} ferme.";
            long left = rest;
            foreach (CompanyMember member in one.Team.Where(member => member.Role != CompanyRole.Boss))
            {
                int part = (int)(rest * member.Shares / 100);
                left -= part;
                PayFromFirms(member.Id, part, $"Fermeture : {one.Name}", $"{one.Name}, tes parts : {Francs.Of(part)}.");
            }
            // L'arrondi va au patron.
            PayFromFirms(bossId, (int)left, $"Fermeture : {one.Name}", $"{one.Name}, tes parts : {Francs.Of(left)}.");
            long unpaid = paid;
            List<(string Id, int Amount)> wages = one.Team.Where(member => member.Owed > 0).Select(member => (member.Id, member.Owed)).Concat(firm.Debts.Select(debt => (debt.Key, debt.Value))).ToList();
            for (int i = 0; i < wages.Count; i++)
            {
                int part = i == wages.Count - 1 ? (int)unpaid : (int)(paid * wages[i].Amount / owed);
                unpaid -= part;
                PayFromFirms(wages[i].Id, part, $"Salaire : {one.Name}", $"{one.Name}, ton salaire dû : {Francs.Of(part)}{(part < wages[i].Amount ? $" sur {Francs.Of(wages[i].Amount)}" : "")}.");
            }
            if (isFailure) FirmsNow.Failures[bossId] = Today + Company.WaitAfterFailure * GameClock.DaysPerMonth;
            FirmsNow.Firms.Remove(firm);
            firms.Remove(firm.Id);
            foreach (SentOffer offer in FirmsNow.Offers.Where(offer => offer.FirmId == firm.Id).ToList()) DropOffer(offer);
            foreach (CompanyMember member in one.Team)
            {
                firmOf.Remove(member.Id);
                firmViewers.Add(member.Id);
                if (store.Find(member.Id) is { } account) TellSafely(account, what);
            }
            SyncStreets(firm);
            isFirmDirty = true;
        }

        // ---------------------------------------------------------------- Le temps

        void TickFirms(long now)
        {
            TickShifts(now);
            if (now < nextFirms) return;
            nextFirms = now + FirmsMilliseconds;
            ApplyFirmPayments();
            PassFirmDays();
            foreach (SentOffer offer in FirmsNow.Offers.Where(IsStale).ToList()) DropOffer(offer);
            SettleFirmPayouts();
            SyncAllStreets();
            ShowFirms();
            if (isFirmDirty && now >= nextFirmSave) SaveFirms();
        }

        void PassFirmDays()
        {
            FirmState state = FirmsNow;
            int today = Today;
            if (state.Day >= today) return;
            int days = Math.Min(today - state.Day, Helpers.MostDays);
            bool isPayday = (today - 1) / GameClock.DaysPerPayday > (state.Day - 1) / GameClock.DaysPerPayday;
            state.Day = today;
            foreach (Firm firm in state.Firms.ToList())
            {
                CloseStaffDay(firm);
                firm.Company.SoldToday = 0;
                RunHelpers(firm, days);
                ShowFirm(firm);
                if (!isPayday || !KeepKnown(firm)) continue;
                CheckDues(firm);
                foreach (string old in firm.Notes.Keys.Where(id => firm.Company.Find(id) == null).ToList()) firm.Notes.Remove(old);
            }
            foreach (string id in state.PaymentsSeen.Where(seen => seen.Value < Now - PaymentMemoryMilliseconds && !firmPayers.Contains(seen.Key)).Select(seen => seen.Key).ToList()) state.PaymentsSeen.Remove(id);
            foreach (string id in state.Failures.Where(failure => failure.Value <= today).Select(failure => failure.Key).ToList()) state.Failures.Remove(id);
            isFirmDirty = true;
        }

        /// <summary>Un compte effacé à la main ne doit pas arrêter l'entreprise des autres. Faux si elle ferme faute de patron.</summary>
        bool KeepKnown(Firm firm)
        {
            foreach (string id in firm.Debts.Keys.Where(id => store.Find(id) == null).ToList()) firm.Debts.Remove(id);
            foreach (CompanyMember member in firm.Company.Team.Where(member => store.Find(member.Id) == null).ToList())
            {
                if (member.Role == CompanyRole.Boss)
                {
                    Dissolve(firm, false);
                    return false;
                }
                Depart(firm, member);
                firm.Debts.Remove(member.Id);
            }
            return true;
        }

        // ---------------------------------------------------------------- Changer de ville

        /// <summary>
        /// Il part dans l'autre ville : un patron ferme son entreprise, un autre la quitte et reprend tout de suite ce que la caisse permet.
        /// Tout est versé avant son départ, sinon une erreur de disque fait recommencer le passage. Renvoie la somme reçue.
        /// </summary>
        long LeaveFirms(Account me)
        {
            if (me.FirmPayments.Count > 0) firmPayers.Add(me.Id);
            while (me.FirmPayments.Count > 0)
                if (!ApplyFirmPayments() && me.FirmPayments.Count > 0) throw new IOException("Registre des entreprises indisponible.");
            if (FirmOf(me.Id) is { } mine)
            {
                CompanyMember member = mine.Company.Find(me.Id);
                if (member.Role == CompanyRole.Boss) Dissolve(mine, false);
                else
                {
                    TakeOut(mine, member, Math.Min(WorthOf(mine, member.Shares), (int)Math.Max(0, mine.Company.Till - mine.Owed)));
                    Depart(mine, member);
                    TellOwners(mine, me, $"{me.Name} n'est plus en ville et quitte {mine.Company.Name}.", $"Quelqu'un de l'équipe quitte {mine.Company.Name}.");
                }
            }
            foreach (Firm firm in FirmsNow.Firms)
            {
                if (!firm.Debts.Remove(me.Id, out int debt)) continue;
                int part = Math.Min(debt, firm.Company.Till);
                if (part > 0) PayWage(firm, me.Id, me.Name, part);
                isFirmDirty = true;
            }
            foreach (SentOffer offer in FirmsNow.Offers.Where(offer => offer.FromId == me.Id || offer.ToId == me.Id).ToList()) DropOffer(offer);
            long total = FirmsNow.Payouts.Where(payout => payout.AccountId == me.Id).Sum(payout => (long)payout.Amount);
            if (isFirmDirty && !SaveFirms()) throw new IOException("Registre des entreprises indisponible.");
            SettleFirmPayouts();
            if (FirmsNow.Payouts.Exists(payout => payout.AccountId == me.Id)) throw new IOException("Registre des entreprises indisponible.");
            return total;
        }

        /// <summary>La part d'un associé qui s'en va sort de la caisse.</summary>
        void TakeOut(Firm firm, CompanyMember member, int worth)
        {
            if (worth <= 0) return;
            firm.Company.Till -= worth;
            firm.Log(Today, EntryKind.Shares, member.Name, -worth);
            PayFromFirms(member.Id, worth, $"Parts : {firm.Company.Name}", $"{firm.Company.Name}, tes parts : {Francs.Of(worth)}.");
        }
    }
}
