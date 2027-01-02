using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Où en est l'élection, la même pour toutes les communes. Closed : rien à faire avant le prochain dépôt.</summary>
    public enum RacePhase : byte { Closed, Entries, Campaign, Voting }

    /// <summary>
    /// Règles de la mairie. Tout suit le calendrier réel, à l'heure d'Abidjan (UTC) : le mandat dure un mois,
    /// et l'élection occupe les neuf derniers jours : cinq de dépôt, trois de campagne, un de vote. Le nouveau maire commence le 1er.
    /// </summary>
    public static class Civic
    {
        public const int EntryDays = 5, CampaignDays = 3, VoteDays = 1;

        /// <summary>Jours réels d'habitation pour se présenter ou voter ; pour voter, le compte doit avoir le même âge.</summary>
        public const int ResidentDays = 7;

        /// <summary>Caution, payée avec La Vague, rendue à partir de cette part des voix ou si l'on se retire avant la campagne.</summary>
        public const int Deposit = 2000000, RefundPercent = 10;
        public const int MaxCandidates = 8, PromiseCount = 3;

        /// <summary>Taxe sur le bénéfice des commerces. Le maire la change une fois par jour réel.</summary>
        public const int MinTax = 2, UsualTax = 5, MaxTax = 10;

        /// <summary>Un maire absent aussi longtemps laisse la place au maire du jeu.</summary>
        public const int AbsentDays = 5;

        /// <summary>Destitution : au moins ce nombre d'habitants, et cette part de ceux qui ont voté à la dernière élection.</summary>
        public const int RecallMinimum = 5, RecallPercent = 50;

        /// <summary>Versé chaque jour réel par la ville, pour qu'une petite commune puisse agir.</summary>
        public const int DailyGrant = 100000;

        /// <summary>Lignes gardées dans le journal du budget.</summary>
        public const int LedgerSize = 20;

        /// <summary>Le premier du mois suivant.</summary>
        public static DateTime TermEnd(DateTime utc) => new DateTime(utc.Year, utc.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);

        public static RacePhase PhaseAt(DateTime utc)
        {
            double left = (TermEnd(utc) - utc).TotalDays;
            return left <= VoteDays ? RacePhase.Voting : left <= VoteDays + CampaignDays ? RacePhase.Campaign : left <= VoteDays + CampaignDays + EntryDays ? RacePhase.Entries : RacePhase.Closed;
        }

        /// <summary>Quand l'étape en cours se termine.</summary>
        public static DateTime PhaseEnd(DateTime utc)
        {
            DateTime end = TermEnd(utc);
            switch (PhaseAt(utc))
            {
                case RacePhase.Closed: return end.AddDays(-VoteDays - CampaignDays - EntryDays);
                case RacePhase.Entries: return end.AddDays(-VoteDays - CampaignDays);
                case RacePhase.Campaign: return end.AddDays(-VoteDays);
                default: return end;
            }
        }

        static readonly string[] MonthNames = { "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre" };

        /// <summary>« 1er février ».</summary>
        public static string DateOf(DateTime utc) => $"{(utc.Day == 1 ? "1er" : utc.Day.ToString())} {MonthNames[utc.Month - 1]}";
        public static string DateOf(long at) => DateOf(DateTimeOffset.FromUnixTimeMilliseconds(at).UtcDateTime);
    }

    /// <summary>Une promesse de campagne, choisie dans la liste : ni vrai parti, ni texte libre.</summary>
    public sealed class Promise
    {
        public string Id, Text;

        public static readonly IReadOnlyList<Promise> All = new[]
        {
            new Promise { Id = "lampes", Text = "Des lampadaires partout" },
            new Promise { Id = "proprete", Text = "Des rues propres" },
            new Promise { Id = "marche", Text = "Un marché moins cher" },
            new Promise { Id = "arbres", Text = "Des arbres et des fleurs" },
            new Promise { Id = "taxe_basse", Text = "Une taxe légère" },
            new Promise { Id = "budget", Text = "Un budget lisible par tous" },
            new Promise { Id = "fetes", Text = "Des fêtes de quartier" },
            new Promise { Id = "ecoute", Text = "Passer chaque jour à la mairie" },
        };

        public static Promise Find(string id)
        {
            foreach (Promise promise in All)
                if (promise.Id == id) return promise;
            return null;
        }
    }

    /// <summary>Des travaux payés sur le budget public. Ils se voient dans la rue et durent sept jours réels.</summary>
    public sealed class CivicWork
    {
        public const int Days = 7;
        const int MarketDiscount = 5;

        public string Id, Name, Icon, Effect;
        public int Price;
        public byte Bit;

        public static readonly IReadOnlyList<CivicWork> All = new[]
        {
            new CivicWork { Id = "lampes", Bit = 1, Name = "Lampadaires", Icon = "lampe", Price = 600000, Effect = "La nuit, le moral ne baisse plus dans la rue." },
            new CivicWork { Id = "proprete", Bit = 2, Name = "Propreté", Icon = "menage", Price = 400000, Effect = "Dans la rue, l'hygiène baisse deux fois moins vite." },
            new CivicWork { Id = "marche", Bit = 4, Name = "Marché", Icon = "courses", Price = 800000, Effect = "5 % de moins sur les plats des maquis." },
            new CivicWork { Id = "arbres", Bit = 8, Name = "Plantations", Icon = "plante", Price = 500000, Effect = "Dans la rue, le moral remonte doucement." },
        };

        /// <summary>Prix d'un plat ou d'une boisson de maquis dans une commune où ces travaux tournent.</summary>
        public static int DishPrice(int price, int works) => (works & Find("marche").Bit) != 0 ? price - price * MarketDiscount / 100 : price;

        public static CivicWork Find(string id)
        {
            foreach (CivicWork work in All)
                if (work.Id == id) return work;
            return null;
        }
    }

    public sealed class Candidate
    {
        public string Id = "", Name = "";
        public PlayerLook Look = new PlayerLook();
        public string[] Promises = Array.Empty<string>();

        /// <summary>Voix de la dernière élection ; -1 tant que l'on vote, pour n'influencer personne.</summary>
        public int Votes = -1;

        public void Write(PacketWriter packet)
        {
            packet.Add(Id).Add(Name).Add(Look).Add((byte)Promises.Length);
            foreach (string promise in Promises) packet.Add(promise);
            packet.Add(Votes);
        }

        public static Candidate Read(PacketReader packet)
        {
            var one = new Candidate { Id = packet.Text(), Name = packet.Text(), Look = packet.Look(), Promises = new string[packet.Byte()] };
            for (int i = 0; i < one.Promises.Length; i++) one.Promises[i] = packet.Text();
            one.Votes = packet.Int();
            return one;
        }
    }

    /// <summary>Un mouvement du budget, lisible par tous. Amount est négatif pour une dépense.</summary>
    public sealed class LedgerLine
    {
        public long At;
        public string Text = "";
        public int Amount;
    }

    /// <summary>Une mairie, vue par un joueur. Problèmes vides = l'action est permise.</summary>
    public sealed class CivicView
    {
        public string CommuneId = "", MayorId = "", MayorName = "";
        public PlayerLook MayorLook = new PlayerLook();
        public RacePhase Phase;

        /// <summary>Fin de l'étape, puis fin du mandat, en millisecondes UTC.</summary>
        public long PhaseEnds, TermEnds;
        public byte Tax;
        public int Budget;

        /// <summary>Travaux en cours (Bit), puis l'heure où chacun finit, dans l'ordre de CivicWork.All, ou 0.</summary>
        public byte Works;
        public long[] WorksEnd = Array.Empty<long>();
        public List<Candidate> Candidates = new List<Candidate>();
        public List<LedgerLine> Ledger = new List<LedgerLine>();

        public bool IsMayor, IsCandidate, HasVoted, HasAskedRecall;
        public int RecallVotes, RecallNeeded;

        /// <summary>Pourquoi il ne peut pas se présenter, voter, demander le départ du maire, ou changer la taxe quand il est maire.</summary>
        public string RunProblem = "", VoteProblem = "", RecallProblem = "", TaxProblem = "";

        public void Write(PacketWriter packet)
        {
            packet.Add(CommuneId).Add(MayorId).Add(MayorName).Add(MayorLook).Add((byte)Phase).Add(PhaseEnds).Add(TermEnds).Add(Tax).Add(Budget).Add(Works).Add((byte)WorksEnd.Length);
            foreach (long end in WorksEnd) packet.Add(end);
            packet.Add((byte)Candidates.Count);
            foreach (Candidate one in Candidates) one.Write(packet);
            packet.Add((byte)Ledger.Count);
            foreach (LedgerLine line in Ledger) packet.Add(line.At).Add(line.Text).Add(line.Amount);
            packet.Add((byte)((IsMayor ? 1 : 0) | (IsCandidate ? 2 : 0) | (HasVoted ? 4 : 0) | (HasAskedRecall ? 8 : 0))).Add(RecallVotes).Add(RecallNeeded).Add(RunProblem).Add(VoteProblem).Add(RecallProblem).Add(TaxProblem);
        }

        public static CivicView Read(PacketReader packet)
        {
            var view = new CivicView
            {
                CommuneId = packet.Text(), MayorId = packet.Text(), MayorName = packet.Text(), MayorLook = packet.Look(), Phase = (RacePhase)packet.Byte(),
                PhaseEnds = packet.Long(), TermEnds = packet.Long(), Tax = packet.Byte(), Budget = packet.Int(), Works = packet.Byte(), WorksEnd = new long[packet.Byte()]
            };
            for (int i = 0; i < view.WorksEnd.Length; i++) view.WorksEnd[i] = packet.Long();
            for (int left = packet.Byte(); left > 0; left--) view.Candidates.Add(Candidate.Read(packet));
            for (int left = packet.Byte(); left > 0; left--) view.Ledger.Add(new LedgerLine { At = packet.Long(), Text = packet.Text(), Amount = packet.Int() });
            byte flags = packet.Byte();
            view.IsMayor = (flags & 1) != 0;
            view.IsCandidate = (flags & 2) != 0;
            view.HasVoted = (flags & 4) != 0;
            view.HasAskedRecall = (flags & 8) != 0;
            view.RecallVotes = packet.Int();
            view.RecallNeeded = packet.Int();
            view.RunProblem = packet.Text();
            view.VoteProblem = packet.Text();
            view.RecallProblem = packet.Text();
            view.TaxProblem = packet.Text();
            return view;
        }
    }
}
