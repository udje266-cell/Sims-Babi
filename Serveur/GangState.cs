using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    public enum GangPaymentKind : byte { Deposit, Rent }

    /// <summary>Du liquide déjà pris à un joueur pour son groupe, rangé avec son argent tant que le registre ne l'a pas écrit.</summary>
    public sealed class GangPayment
    {
        /// <summary>Toujours croissant pour un compte.</summary>
        public long Number { get; set; }
        public GangPaymentKind Kind { get; set; }
        public string GangId { get; set; } = "";
        public int Amount { get; set; }

        /// <summary>Loyer seulement : la commune de la planque.</summary>
        public string CommuneId { get; set; } = "";
    }

    /// <summary>Ce qu'un coup laisse à un poste. Relevé une seule fois, par un seul policier.</summary>
    public sealed class GangTrace
    {
        public string CommuneId { get; set; } = "";
        public string JobId { get; set; } = "";
        public float X { get; set; }
        public float Y { get; set; }
        public long Until { get; set; }
        public bool IsTaken { get; set; }
        internal MapPoint Place => new MapPoint(X, Y);
    }

    /// <summary>Un groupe tel que le registre le garde. Les membres en reçoivent une copie (Gang), les policiers presque rien (InquiryView).</summary>
    public sealed class GangRecord
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string CommuneId { get; set; } = "";
        public int Till { get; set; }
        public int Clues { get; set; }
        public int Reports { get; set; }
        public long RentUntil { get; set; }
        public long ClosedUntil { get; set; }
        public float DoorX { get; set; }
        public float DoorY { get; set; }

        /// <summary>Planques déjà eues : la suivante est ailleurs.</summary>
        public int Hideouts { get; set; }

        /// <summary>Du plus ancien au plus récent.</summary>
        public List<GangMember> Members { get; set; } = new List<GangMember>();

        /// <summary>Moins de MinCrew membres depuis cette heure, ou 0.</summary>
        public long SmallSince { get; set; }

        /// <summary>L'enquête en cours, sous un autre identifiant que le groupe : une invitation ne doit pas mener à elle. Puis les policiers qui y ont travaillé.</summary>
        public string CaseId { get; set; } = "";
        public List<string> Reporters { get; set; } = new List<string>();
        public List<GangTrace> Traces { get; set; } = new List<GangTrace>();

        /// <summary>Quelqu'un a parlé : heures où la police s'en sert et où le groupe l'apprend.</summary>
        public List<long> Talks { get; set; } = new List<long>();

        /// <summary>Dernière demande exécutée, par membre : renvoyée après une panne, elle ne compte pas deux fois.</summary>
        public Dictionary<string, int> LastActions { get; set; } = new Dictionary<string, int>();

        internal MapPoint Door => new MapPoint(DoorX, DoorY);
        internal bool HasHideout => RentUntil > 0;
        internal bool HasWarrant => HasHideout && Reports >= Gang.ReportsNeeded && Clues >= Gang.WarrantClues;
        internal GangMember Chief => Members.Find(member => member.Rank == GangRank.Chief);
        internal GangMember Find(string id) => Members.Find(member => member.Id == id);

        internal void CloseCase()
        {
            Reports = 0;
            Reporters.Clear();
            Traces.Clear();
            Talks.Clear();
            CaseId = Guid.NewGuid().ToString("N");
        }
    }

    public sealed class SentGangInvite
    {
        public string GangId { get; set; } = "";
        public string FromId { get; set; } = "";
        public string ToId { get; set; } = "";
        public long Until { get; set; }
    }

    /// <summary>Ce qu'un joueur a déjà fait ce jour réel. Gardé hors du groupe : en changer n'efface rien.</summary>
    public sealed class GangDay
    {
        public bool HasTried { get; set; }
        public int Withdrawn { get; set; }
    }

    /// <summary>Tous les groupes de la ville des adultes, écrits d'un seul coup.</summary>
    public sealed class GangState
    {
        public long Number { get; set; }

        /// <summary>Dernier jour réel passé, depuis 1970.</summary>
        public int Day { get; set; }
        public List<GangRecord> Gangs { get; set; } = new List<GangRecord>();
        public List<SentGangInvite> Invites { get; set; } = new List<SentGangInvite>();
        public Dictionary<string, GangDay> Days { get; set; } = new Dictionary<string, GangDay>();

        /// <summary>Dernière somme écrite de chaque compte, jamais oubliée : un compte peut revenir des mois après une panne.</summary>
        public Dictionary<string, long> PaymentsSeen { get; set; } = new Dictionary<string, long>();
        public List<Payout> Payouts { get; set; } = new List<Payout>();
    }

    /// <summary>
    /// Le registre des groupes, et l'argent entre lui et les comptes : même méthode que les entreprises (voir FirmState).
    /// Ce qu'un joueur verse s'écrit d'abord dans son compte, ce qu'il reçoit d'abord dans le registre. Tout ce qui en sort est de l'argent illégal.
    /// </summary>
    public sealed partial class GameServer
    {
        const int GangsMilliseconds = 1000, GangsRetryMilliseconds = 5000;
        const long RealDayMilliseconds = 24 * 3600 * 1000L, GangMonthMilliseconds = RealDayMilliseconds * GameClock.DaysPerMonth / GameClock.DaysPerPayday;

        GangState gangState;
        readonly Dictionary<string, GangRecord> gangOf = new Dictionary<string, GangRecord>();
        bool isGangDirty, isGangDiskBroken;
        long lastGangNumber, nextGangs, nextGangRetry;

        GangState GangsNow => gangState ?? OpenGangs();
        GangRecord GangOf(string accountId) => GangsNow != null ? gangOf.GetValueOrDefault(accountId) : null;
        int RealDay => (int)(Now / RealDayMilliseconds);

        GangState OpenGangs()
        {
            string json = store.LoadGangs();
            gangState = json == null ? new GangState { Day = RealDay } : JsonSerializer.Deserialize<GangState>(json, CivicJson);
            lastGangNumber = Math.Max(lastGangNumber, gangState.Number);
            foreach (GangRecord gang in gangState.Gangs)
                foreach (GangMember member in gang.Members) gangOf[member.Id] = gang;
            return gangState;
        }

        /// <summary>Écrit le registre. Faux si le disque a refusé : rien de ce qui en dépend ne doit continuer.</summary>
        bool SaveGangs()
        {
            isGangDirty = isGangDiskBroken = true;
            nextGangRetry = Now + GangsRetryMilliseconds;
            try
            {
                GangsNow.Number = lastGangNumber;
                store.SaveGangs(JsonSerializer.Serialize(GangsNow, CivicJson));
            }
            catch (IOException) { return false; }
            isGangDirty = isGangDiskBroken = false;
            return true;
        }

        GangDay DayOf(string accountId)
        {
            if (!GangsNow.Days.TryGetValue(accountId, out GangDay day)) GangsNow.Days.Add(accountId, day = new GangDay());
            return day;
        }

        bool HasTried(string accountId) => GangsNow.Days.GetValueOrDefault(accountId)?.HasTried == true;

        // ---------------------------------------------------------------- Du compte au registre

        long NextGangNumber(Account account) => lastGangNumber = Math.Max(Math.Max(lastGangNumber, Math.Max(account.LastGangPayment, account.GangPaidOut)) + 1, Now);

        /// <summary>À appeler juste après avoir pris le liquide.</summary>
        void PayToGang(Account account, GangPayment payment)
        {
            payment.Number = account.LastGangPayment = NextGangNumber(account);
            account.GangPayments.Add(payment);
        }

        /// <summary>Écrit et exécute les sommes en attente de ce compte. Faux si le disque a refusé : on réessaie plus tard.</summary>
        bool FlushGangPayments(Account account)
        {
            if (account.GangPayments.Count == 0) return true;
            try { Save(account); }
            catch (IOException) { return false; }
            foreach (GangPayment payment in account.GangPayments.OrderBy(payment => payment.Number).ToList())
            {
                if (payment.Number <= GangsNow.PaymentsSeen.GetValueOrDefault(account.Id)) continue;
                GangsNow.PaymentsSeen[account.Id] = payment.Number;
                Execute(account, payment);
            }
            if (!SaveGangs()) return false;
            account.GangPayments.Clear();
            return true;
        }

        /// <summary>L'argent est déjà pris : ce qui n'est plus possible se rend.</summary>
        void Execute(Account payer, GangPayment payment)
        {
            GangRecord gang = GangOf(payer.Id);
            GangMember member = gang?.Id == payment.GangId ? gang.Find(payer.Id) : null;
            if (member != null && payment.Kind == GangPaymentKind.Deposit && gang.Till + payment.Amount <= Gang.MaxTill)
            {
                gang.Till += payment.Amount;
                member.Given = Francs.Sum(member.Given, payment.Amount);
                return;
            }
            if (member != null && payment.Kind == GangPaymentKind.Rent && Now >= gang.ClosedUntil && (!gang.HasHideout || gang.CommuneId == payment.CommuneId))
            {
                if (gang.HasHideout) gang.RentUntil += GangMonthMilliseconds;
                else OpenHideout(gang, payment.CommuneId);
                return;
            }
            PayFromGangs(payer.Id, payment.Amount, $"Ta demande n'a pas pu aboutir : {Francs.Of(payment.Amount)} te sont rendus.");
        }

        // ---------------------------------------------------------------- Du registre au compte

        void PayFromGangs(string accountId, int amount, string text)
        {
            Account account = store.Find(accountId);
            if (amount <= 0 || account == null) return;
            GangsNow.Payouts.Add(new Payout { Number = NextGangNumber(account), AccountId = accountId, Amount = amount, Text = text });
            isGangDirty = true;
        }

        /// <summary>Remet, en liquide d'origine illégale, ce que le registre a écrit, jamais avant.</summary>
        void SettleGangPayouts()
        {
            if (GangsNow.Payouts.Count == 0 || isGangDirty && !SaveGangs()) return;
            var stuck = new HashSet<string>();
            foreach (Payout payout in GangsNow.Payouts.OrderBy(payout => payout.Number).ToList())
            {
                if (stuck.Contains(payout.AccountId)) continue;
                Account account = store.Find(payout.AccountId);
                if (account != null && !TryWith(account, world =>
                {
                    if (account.GangPaidOut >= payout.Number) return;
                    account.GangPaidOut = payout.Number;
                    Whisper(account, payout.Text);
                    world.EarnDirty(payout.Amount);
                }))
                {
                    stuck.Add(payout.AccountId);
                    continue;
                }
                GangsNow.Payouts.Remove(payout);
                isGangDirty = true;
                ShowMoney(payout.AccountId);
            }
        }

        // ---------------------------------------------------------------- Le temps

        void TickGangs(long now)
        {
            // Dans la ville des jeunes, les groupes n'existent pas.
            if (Town != Town.Main) return;
            TickHeists(now);
            if (now < nextGangs) return;
            nextGangs = now + GangsMilliseconds;
            foreach (Player player in players.Values)
                if (player.Account.GangPayments.Count > 0) FlushGangPayments(player.Account);
            PassGangDays();
            foreach (GangRecord gang in GangsNow.Gangs.ToList()) KeepGang(gang, now);
            foreach (SentGangInvite invite in GangsNow.Invites.Where(invite => !IsWaiting(invite)).ToList()) DropInvite(invite);
            SettleGangPayouts();
            if (isGangDirty && (!isGangDiskBroken || now >= nextGangRetry)) SaveGangs();
            foreach (Player player in players.Values) ShowGang(player);
        }

        void PassGangDays()
        {
            GangState state = GangsNow;
            int today = RealDay, passed = today - state.Day;
            if (passed <= 0) return;
            state.Day = today;
            state.Days.Clear();
            foreach (GangRecord gang in state.Gangs.ToList())
            {
                gang.Clues = (int)Math.Max(0, gang.Clues - (long)passed * Gang.CluesLostPerDay);
                // Un compte effacé à la main ne doit pas bloquer les autres.
                foreach (GangMember member in gang.Members.Where(member => store.Find(member.Id) == null).ToList()) LeaveGang(gang, member);
            }
            isGangDirty = true;
        }

        void KeepGang(GangRecord gang, long now)
        {
            // Partis dans l'autre ville.
            foreach (GangMember member in gang.Members.Where(member => gone.ContainsKey(member.Id) || moving.ContainsKey(member.Id)).ToList()) LeaveGang(gang, member);
            if (gang.Members.Count == 0) return;
            if (gang.HasHideout && now >= gang.RentUntil)
            {
                CloseHideout(gang);
                TellGang(gang, $"Le loyer de la planque de {gang.Name} n'est plus payé : elle est fermée. La caisse attend la prochaine.");
            }
            for (int told = gang.Talks.RemoveAll(time => now >= time); told > 0; told--)
            {
                gang.Reports++;
                isGangDirty = true;
                TellGang(gang, $"Quelqu'un de {gang.Name} a parlé à la police.");
            }
            if (gang.Traces.RemoveAll(trace => now >= trace.Until) > 0) isGangDirty = true;
            // Plus rien contre le groupe : l'enquête est classée.
            if (gang.Clues == 0 && gang.Traces.Count == 0 && gang.Reports > 0)
            {
                gang.CloseCase();
                isGangDirty = true;
            }
            if (gang.SmallSince == 0 || gang.Clues > 0 || now - gang.SmallSince < SmallGangDays * RealDayMilliseconds) return;
            TellGang(gang, $"{gang.Name} n'a pas réuni {Gang.MinCrew} membres en {SmallGangDays} jours : le groupe est fermé.");
            Dissolve(gang, gang.Chief);
        }
    }
}
