using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>La caution d'un candidat, rangée avec son argent : ce qu'il faut pour rétablir sa candidature après une panne.</summary>
    public sealed class Stake
    {
        public string Id { get; set; } = "";
        public string CommuneId { get; set; } = "";

        /// <summary>Le mois où l'on vote (voir CivicState.Month).</summary>
        public int Month { get; set; }
        public DateTime At { get; set; }
        public string[] Promises { get; set; } = Array.Empty<string>();
    }

    /// <summary>La taxe d'une journée, rangée avec l'argent du patron tant que la mairie ne l'a pas écrite.</summary>
    public sealed class TaxDue
    {
        public int Number { get; set; }
        public string CommuneId { get; set; } = "";
        public int Amount { get; set; }

        /// <summary>Sa ligne dans le budget ; vide pour la taxe des commerces.</summary>
        public string Text { get; set; } = "";
    }

    public sealed class Runner
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string StakeId { get; set; } = "";
        public PlayerLook Look { get; set; }
        public string[] Promises { get; set; } = Array.Empty<string>();
        public DateTime At { get; set; }
        public int Votes { get; set; }
        /// <summary>Il a été maire pendant ce mandat et il est parti : il ne revient pas avant la prochaine élection.</summary>
        public bool HasLeft { get; set; }
    }

    /// <summary>Une caution à rendre ou à garder, notée avant de toucher au compte : la refaire deux fois ne change rien.</summary>
    public sealed class StakeEnd
    {
        public string AccountId { get; set; } = "";
        public string StakeId { get; set; } = "";
        public bool IsBack { get; set; }
        public string Text { get; set; } = "";
    }

    public sealed class TownHall
    {
        /// <summary>Compte du maire élu ; vide pour le maire du jeu.</summary>
        public string MayorId { get; set; } = "";
        public string MayorName { get; set; } = "";
        public PlayerLook MayorLook { get; set; }

        /// <summary>Dernière fois que le maire élu était connecté.</summary>
        public DateTime MayorSeen { get; set; }
        public int Tax { get; set; } = Civic.UsualTax;

        /// <summary>Jours réels du dernier changement de taxe, de la dernière subvention, et du dernier passage du maire du jeu.</summary>
        public DateTime TaxDay { get; set; }
        public DateTime GrantDay { get; set; }
        public DateTime SpentDay { get; set; }
        public int Budget { get; set; }

        /// <summary>Fêtes de quartier déjà payées sur ce budget, tant que leur registre s'en sert (voir FestivalState).</summary>
        public HashSet<string> FestivalsPaid { get; set; } = new HashSet<string>();

        /// <summary>Fin des travaux, par CivicWork.Id.</summary>
        public Dictionary<string, DateTime> Works { get; set; } = new Dictionary<string, DateTime>();

        /// <summary>Du plus récent au plus ancien.</summary>
        public List<LedgerLine> Ledger { get; set; } = new List<LedgerLine>();
        public List<Runner> Race { get; set; } = new List<Runner>();

        /// <summary>Qui a voté, jamais pour qui.</summary>
        public HashSet<string> Voters { get; set; } = new HashSet<string>();

        /// <summary>La dernière élection : ses résultats, et combien de personnes ont voté.</summary>
        public List<Runner> Results { get; set; } = new List<Runner>();
        public int LastVoters { get; set; }

        /// <summary>Le mois dont le maire sort de cette élection, pour l'annoncer ; 0 avant la première annonce. Puis : le même maire qu'avant a été réélu.</summary>
        public int ElectedMonth { get; set; }
        public bool IsReelected { get; set; }
        public HashSet<string> Recallers { get; set; } = new HashSet<string>();
    }

    /// <summary>Toutes les mairies d'une ville, écrites d'un seul coup.</summary>
    public sealed class CivicState
    {
        /// <summary>Mois en cours, en mois depuis l'an 0 : quand il change, on compte les voix.</summary>
        public int Month { get; set; }

        /// <summary>Le serveur tournait encore à cette heure : un maire n'est pas absent quand le jeu est arrêté.</summary>
        public DateTime AliveAt { get; set; }
        public Dictionary<string, TownHall> Halls { get; set; } = new Dictionary<string, TownHall>();
        public List<StakeEnd> Ends { get; set; } = new List<StakeEnd>();

        /// <summary>Dernière taxe reçue de chaque patron (TaxDue.Number) : une taxe relue après une panne ne compte pas deux fois.</summary>
        public Dictionary<string, int> TaxesSeen { get; set; } = new Dictionary<string, int>();
    }

    /// <summary>
    /// L'état des mairies : lecture, écriture, passage du 1er du mois et cautions.
    /// Le compte dit qui a payé sa caution, le fichier des mairies dit qui se présente ; au démarrage, le premier corrige le second.
    /// Une caution n'est réglée qu'une fois la décision écrite.
    /// </summary>
    public sealed partial class GameServer
    {
        const string TaxText = "Taxe des commerces", GrantText = "Subvention de la ville";
        const int CivicMilliseconds = 1000, CivicSaveMilliseconds = 5000;
        static readonly JsonSerializerOptions CivicJson = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };

        /// <summary>Les maires du jeu, inventés : toujours le même dans une commune.</summary>
        static readonly (string Name, byte Sex, byte Skin, byte Hair, byte Top, byte Color)[] StandIns =
        {
            ("Adjoua Gnamien-Bosson", 0, 2, 3, 2, 1), ("Yacou Sangaré-Tiémoko", 1, 3, 1, 1, 4), ("Akissi Amoikon", 0, 1, 5, 4, 2), ("Zadi Gnépa", 1, 2, 2, 3, 0),
            ("Massandjé Doumbouya", 0, 3, 1, 1, 6), ("Ettien Kablan-Noé", 1, 1, 0, 2, 3), ("Tchonté Soro-Wélé", 0, 2, 6, 3, 5), ("Lohourou Zokora", 1, 3, 3, 4, 7),
            ("Ahou Brindou", 0, 1, 2, 5, 4), ("Gbêgbê Séri-Tapé", 1, 2, 4, 5, 2),
        };

        CivicState civic;

        /// <summary>Comptes qui avaient une caution au démarrage.</summary>
        readonly List<string> staked = new List<string>();
        bool isCivicDirty;

        /// <summary>Patrons dont une taxe attend.</summary>
        readonly HashSet<string> taxed = new HashSet<string>();
        const int TaxesAtOnce = 50;
        long nextCivic, nextCivicSave;

        static int MonthOf(DateTime utc) => utc.Year * 12 + utc.Month;

        /// <summary>Ouvert au premier besoin : les comptes sont alors déjà connus.</summary>
        CivicState CivicNow => civic ?? OpenCivic();

        TownHall HallOf(string communeId) => CivicNow.Halls.GetValueOrDefault(Area.ParentId(communeId));

        CivicState OpenCivic()
        {
            DateTime now = utcNow();
            string json = store.LoadCivic();
            CivicState state = json == null ? new CivicState { Month = MonthOf(now), AliveAt = now } : JsonSerializer.Deserialize<CivicState>(json, CivicJson);
            TimeSpan stopped = now - state.AliveAt;
            foreach (Commune commune in Abidjan.City.Communes)
            {
                if (!state.Halls.TryGetValue(commune.Id, out TownHall hall))
                {
                    state.Halls.Add(commune.Id, hall = new TownHall { GrantDay = now.Date.AddDays(-1) });
                    SeatStandIn(commune.Id, hall);
                }
                if (stopped.TotalHours > 2) hall.MayorSeen += stopped;
                // Une candidature écrite sans sa caution : la panne est tombée avant le paiement.
                hall.Race.RemoveAll(runner => store.Find(runner.Id)?.Stake?.Id != runner.StakeId);
            }
            state.AliveAt = now;
            foreach (string id in staked)
            {
                Account account = store.Find(id);
                Stake stake = account?.Stake;
                if (stake == null || state.Ends.Exists(end => end.StakeId == stake.Id)) continue;
                TownHall hall = state.Halls.GetValueOrDefault(stake.CommuneId);
                if (hall != null && hall.Race.Exists(runner => runner.StakeId == stake.Id)) continue;
                // La panne inverse : payée, mais la candidature n'a pas été écrite. L'élection est passée sans lui : on rend tout.
                if (hall != null && stake.Month == state.Month) Enlist(hall, account);
                else state.Ends.Add(new StakeEnd { AccountId = id, StakeId = stake.Id, IsBack = true, Text = "ta candidature n'a pas pu être enregistrée." });
            }
            staked.Clear();
            isCivicDirty = true;
            return civic = state;
        }

        static void Enlist(TownHall hall, Account account)
        {
            Stake stake = account.Stake;
            hall.Race.Add(new Runner { Id = account.Id, Name = account.Name, Look = account.Look, StakeId = stake.Id, Promises = stake.Promises, At = stake.At });
            hall.Race = hall.Race.OrderBy(runner => runner.At).ToList();
        }

        /// <summary>Écrit les mairies. Faux si le disque a refusé : rien de ce qui en dépend ne doit continuer.</summary>
        bool SaveCivic()
        {
            try
            {
                store.SaveCivic(JsonSerializer.Serialize(CivicNow, CivicJson));
            }
            catch (IOException)
            {
                isCivicDirty = true;
                nextCivicSave = Now + CivicSaveMilliseconds;
                return false;
            }
            isCivicDirty = false;
            nextCivicSave = Now + CivicSaveMilliseconds;
            return true;
        }

        // ---------------------------------------------------------------- Maires

        static string CommuneName(string id) => Abidjan.City.Find(id)?.Name ?? id;

        /// <summary>Le maire du jeu prend la place, avec la taxe habituelle.</summary>
        static void SeatStandIn(string communeId, TownHall hall)
        {
            int rank = 0;
            while (rank < Abidjan.City.Communes.Count - 1 && Abidjan.City.Communes[rank].Id != communeId) rank++;
            var one = StandIns[rank % StandIns.Length];
            hall.MayorId = "";
            hall.MayorName = one.Name;
            hall.MayorLook = new PlayerLook { Sex = one.Sex, Skin = one.Skin, Hair = one.Hair, HairColor = (byte)(rank % 3), Top = one.Top, TopColor = one.Color, Bottom = (byte)(rank % 4), BottomColor = (byte)(rank % 6), Height = (byte)(163 + rank * 2), Weight = (byte)(62 + rank * 2) };
            hall.Tax = Civic.UsualTax;
            hall.TaxDay = default;
            hall.Recallers.Clear();
            hall.IsReelected = false;
        }

        /// <summary>Pourquoi ce maire ne peut pas rester, ou null.</summary>
        string WhyMustLeave(string communeId, TownHall hall)
        {
            Account mayor = store.Find(hall.MayorId);
            if (mayor == null || mayor.HomeCommune != communeId) return "tu n'habites plus la commune";
            if (IsJailedWithRecord(mayor)) return "la prison et la mairie ne vont pas ensemble";
            return (utcNow() - hall.MayorSeen).TotalDays >= Civic.AbsentDays ? $"{Civic.AbsentDays} jours d'absence" : null;
        }

        bool IsJailedWithRecord(Account account)
        {
            if (account.World != null) return account.World.Law.IsJailed && account.World.Law.RecordDaysLeft > 0;
            return Town == Town.Main && account.Life != null && account.Life.jailUntil > SharedTime.At(utcNow()) && account.Life.recordUntilDay > Today;
        }

        void Dismiss(string communeId, TownHall hall, string reason, bool isRecalled = false)
        {
            Account mayor = store.Find(hall.MayorId), next = Succeed(communeId, hall, isRecalled);
            SaveCivic();
            if (mayor != null) TellSafely(mayor, $"Tu n'es plus maire de {CommuneName(communeId)} : {reason}.");
            if (next != null) TellSafely(next, $"Le maire de {CommuneName(communeId)} est parti. Tu étais le suivant à l'élection : c'est toi le maire.");
        }

        /// <summary>
        /// Le suivant de l'élection prend la place, sinon le maire du jeu. Renvoie le nouveau maire, ou null.
        /// Après un départ demandé par les habitants, c'est toujours le maire du jeu : sinon, les battus auraient intérêt à le demander.
        /// </summary>
        Account Succeed(string communeId, TownHall hall, bool isRecalled)
        {
            foreach (Runner runner in hall.Results.Where(runner => runner.Id == hall.MayorId)) runner.HasLeft = true;
            Runner best = isRecalled ? null : hall.Results.Where(runner => !runner.HasLeft && runner.Votes > 0 && store.Find(runner.Id) is { } account && account.HomeCommune == communeId && !IsJailedWithRecord(account))
                .OrderByDescending(runner => runner.Votes).ThenBy(runner => runner.At).FirstOrDefault();
            SeatStandIn(communeId, hall);
            if (best == null) return null;
            hall.MayorId = best.Id;
            hall.MayorName = best.Name;
            hall.MayorLook = best.Look;
            hall.MayorSeen = utcNow();
            return store.Find(best.Id);
        }

        /// <summary>Un disque en panne ne doit pas arrêter les élections pour un message.</summary>
        void TellSafely(Account account, string text)
        {
            try { Tell(account, text); }
            catch (IOException) { }
        }

        // ---------------------------------------------------------------- Élection

        /// <summary>Retire une candidature. La caution n'est rendue que pendant le dépôt.</summary>
        void Withdraw(TownHall hall, Runner runner, string reason)
        {
            bool isBack = CivicNow.Month == MonthOf(utcNow()) && Civic.PhaseAt(utcNow()) == RacePhase.Entries;
            hall.Race.Remove(runner);
            CivicNow.Ends.Add(new StakeEnd { AccountId = runner.Id, StakeId = runner.StakeId, IsBack = isBack, Text = $"{reason} : ta candidature est retirée. {(isBack ? "Ta caution t'est rendue" : "La campagne a commencé, ta caution est perdue")}." });
            if (SaveCivic()) SettleStakes();
        }

        /// <summary>Le 1er du mois, ou au premier démarrage après : compte les voix une seule fois.</summary>
        void TurnMonth()
        {
            CivicState state = CivicNow;
            int month = MonthOf(utcNow());
            if (state.Month >= month) return;
            CheckRunners();
            foreach (KeyValuePair<string, TownHall> hall in state.Halls)
            {
                string before = hall.Value.MayorId;
                CountVotes(hall.Key, hall.Value);
                hall.Value.ElectedMonth = month;
                hall.Value.IsReelected = before.Length > 0 && before == hall.Value.MayorId;
                // Serveur arrêté plus d'un mois : ce mandat-là est fini aussi, et personne n'a pu voter pour le suivant.
                if (state.Month < month - 1) SeatStandIn(hall.Key, hall.Value);
            }
            state.Month = month;
            if (SaveCivic()) SettleStakes();
        }

        void CountVotes(string communeId, TownHall hall)
        {
            int total = hall.Race.Sum(runner => runner.Votes);
            // À égalité, la candidature la plus ancienne : le tri garde l'ordre.
            Runner winner = total == 0 ? null : hall.Race.OrderByDescending(runner => runner.Votes).ThenBy(runner => runner.At).First();
            foreach (Runner runner in hall.Race)
            {
                bool isBack = runner == winner || (long)runner.Votes * 100 >= (long)total * Civic.RefundPercent;
                string votes = $"{runner.Votes} voix sur {total}", name = CommuneName(communeId);
                CivicNow.Ends.Add(new StakeEnd
                {
                    AccountId = runner.Id, StakeId = runner.StakeId, IsBack = isBack,
                    Text = (runner == winner ? $"tu es élu maire de {name} avec {votes}." : total == 0 ? $"personne n'a voté à {name}." : $"élection à {name} : {votes}, tu n'es pas élu.")
                        + (isBack ? " Ta caution t'est rendue." : $" Moins de {Civic.RefundPercent} % des voix : ta caution est perdue.")
                });
            }
            if (winner == null) SeatStandIn(communeId, hall);
            else
            {
                hall.MayorId = winner.Id;
                hall.MayorName = winner.Name;
                hall.MayorLook = winner.Look;
                hall.MayorSeen = utcNow();
                hall.TaxDay = default;
                hall.Recallers.Clear();
            }
            hall.LastVoters = hall.Voters.Count;
            hall.Results = hall.Race;
            hall.Race = new List<Runner>();
            hall.Voters = new HashSet<string>();
        }

        /// <summary>Applique les décisions écrites. La somme et l'oubli de la caution partent dans la même écriture du compte : jamais rendue deux fois.</summary>
        void SettleStakes()
        {
            foreach (StakeEnd end in CivicNow.Ends.ToList())
            {
                Account account = store.Find(end.AccountId);
                if (account != null)
                {
                    bool isOnline = players.TryGetValue(account.Id, out Player player) && player.IsConnected;
                    try
                    {
                        With(account, world =>
                        {
                            if (account.Stake?.Id != end.StakeId) return false;
                            account.Stake = null;
                            if (end.IsBack) world.Wave.Refund(Civic.Deposit, "Caution de candidat rendue");
                            if (isOnline) player.Notify(char.ToUpperInvariant(end.Text[0]) + end.Text.Substring(1));
                            else account.PaperNews.Add(end.Text);
                            return true;
                        });
                    }
                    catch (IOException)
                    {
                        isCivicDirty = true;
                        continue;
                    }
                    // Resté ouvert après une écriture ratée.
                    if (player == null) account.World = null;
                    if (isOnline) SendLife(player);
                }
                CivicNow.Ends.Remove(end);
                isCivicDirty = true;
            }
        }

        // ---------------------------------------------------------------- Habitants

        /// <summary>Note depuis quand il habite sa commune. Un compte d'avant les mairies compte depuis sa création.</summary>
        bool SyncHome(Account account)
        {
            string commune = account.World.MainCommune?.Id ?? "";
            if (account.HomeCommune == commune) return false;
            account.HomeSince = account.HomeCommune == null ? account.CreatedAt : utcNow();
            account.HomeCommune = commune;
            return true;
        }

        void CheckRunners()
        {
            foreach (KeyValuePair<string, TownHall> hall in CivicNow.Halls)
                foreach (Runner runner in hall.Value.Race.ToList())
                    if (store.Find(runner.Id)?.HomeCommune != hall.Key) Withdraw(hall.Value, runner, "tu n'habites plus la commune");
        }

        /// <summary>Il part dans l'autre ville : ni mandat ni candidature ne le suivent. L'appelant écrit le compte.</summary>
        void LeaveCivic(Account account, World world)
        {
            LeaveFestivals(account);
            foreach (KeyValuePair<string, TownHall> hall in CivicNow.Halls)
            {
                hall.Value.Race.RemoveAll(runner => runner.Id == account.Id);
                foreach (Runner runner in hall.Value.Results.Where(runner => runner.Id == account.Id)) runner.HasLeft = true;
                if (hall.Value.MayorId == account.Id) Succeed(hall.Key, hall.Value, false);
            }
            if (account.Stake != null)
            {
                StakeEnd decided = CivicNow.Ends.Find(end => end.StakeId == account.Stake.Id);
                if (decided?.IsBack ?? (account.Stake.Month == MonthOf(utcNow()) && Civic.PhaseAt(utcNow()) == RacePhase.Entries)) world.Wave.Refund(Civic.Deposit, "Caution de candidat rendue");
                account.Stake = null;
            }
            account.Taxes.Clear();
            taxed.Remove(account.Id);
            SaveCivic();
        }

        // ---------------------------------------------------------------- Taxes

        /// <summary>
        /// Le compte du patron s'écrit d'abord, avec la taxe due ; puis la mairie la reçoit et note son numéro ; enfin le compte l'oublie.
        /// Une coupure entre deux écritures ne perd donc rien et ne double rien.
        /// </summary>
        void CollectTaxes()
        {
            if (taxed.Count == 0) return;
            var paid = new List<Account>();
            foreach (string id in taxed.Take(TaxesAtOnce).ToList())
            {
                Account account = store.Find(id);
                if (account == null || account.Taxes.Count == 0)
                {
                    taxed.Remove(id);
                    continue;
                }
                try { Save(account); }
                catch (IOException) { continue; }
                foreach (TaxDue due in account.Taxes)
                {
                    if (due.Number <= CivicNow.TaxesSeen.GetValueOrDefault(id)) continue;
                    CivicNow.TaxesSeen[id] = due.Number;
                    if (HallOf(due.CommuneId) is { } hall) Move(hall, due.Text.Length > 0 ? due.Text : TaxText, due.Amount);
                }
                paid.Add(account);
            }
            if (paid.Count == 0 || !SaveCivic()) return;
            foreach (Account account in paid)
            {
                account.Taxes.Clear();
                taxed.Remove(account.Id);
            }
        }

        // ---------------------------------------------------------------- Budget

        /// <summary>Note un mouvement. Les taxes d'un même jour tiennent sur une ligne.</summary>
        void Move(TownHall hall, string text, int amount)
        {
            hall.Budget = Francs.Sum(hall.Budget, amount);
            LedgerLine line = text == TaxText ? hall.Ledger.Find(old => old.Text == text && DateTimeOffset.FromUnixTimeMilliseconds(old.At).UtcDateTime.Date == utcNow().Date) : null;
            if (line != null) line.Amount = Francs.Sum(line.Amount, amount);
            else hall.Ledger.Insert(0, new LedgerLine { At = Now, Text = text, Amount = amount });
            if (hall.Ledger.Count > Civic.LedgerSize) hall.Ledger.RemoveRange(Civic.LedgerSize, hall.Ledger.Count - Civic.LedgerSize);
            isCivicDirty = true;
        }

        void Grant(TownHall hall)
        {
            int days = (int)(utcNow().Date - hall.GrantDay.Date).TotalDays;
            if (days <= 0) return;
            hall.GrantDay = utcNow().Date;
            Move(hall, days == 1 ? GrantText : $"{GrantText}, {days} jours", Francs.Sum(0, (long)days * Civic.DailyGrant));
        }

        bool IsRunning(TownHall hall, CivicWork work) => hall.Works.TryGetValue(work.Id, out DateTime end) && end > utcNow();

        void StartWork(TownHall hall, CivicWork work)
        {
            hall.Works[work.Id] = utcNow().AddDays(CivicWork.Days);
            Move(hall, $"Travaux : {work.Name}", -work.Price);
        }

        /// <summary>Le maire du jeu : un chantier par jour au plus, et toujours autant en réserve que ce qu'il dépense.</summary>
        void SpendWisely(TownHall hall)
        {
            if (hall.MayorId.Length > 0 || hall.SpentDay == utcNow().Date) return;
            CivicWork next = CivicWork.All.Where(work => !IsRunning(hall, work) && hall.Budget >= work.Price * 2L).OrderBy(work => hall.Works.GetValueOrDefault(work.Id)).ThenBy(work => work.Price).FirstOrDefault();
            if (next == null) return;
            hall.SpentDay = utcNow().Date;
            StartWork(hall, next);
        }

        byte WorksIn(TownHall hall)
        {
            int bits = 0;
            foreach (CivicWork work in CivicWork.All)
                if (IsRunning(hall, work)) bits |= work.Bit;
            return (byte)bits;
        }
    }
}
