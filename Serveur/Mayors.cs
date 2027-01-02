using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// La mairie : maire élu par les habitants, taxe, budget public et travaux. Règles dans Core/Online/Civic.cs, état dans CivicState.cs.
    /// Tout se demande à l'accueil de la mairie de la commune, et chaque réponse renvoie la vue à jour.
    /// </summary>
    public sealed partial class GameServer
    {
        const byte LampsBit = 1, CleanBit = 2, TreesBit = 8;

        /// <summary>Hors de chez soi, les besoins baissent moins vite (voir SimAgent.AwayDecay) ; puis le moral gagné par heure de jeu parmi les arbres.</summary>
        const float StreetDecay = 0.6f, TreesFunPerHour = 3f;

        /// <summary>Traite une demande faite à la mairie. Faux si l'action continue son chemin.</summary>
        bool ApplyCivic(Player player, ClientAction action)
        {
            if (action.Kind < ActionKind.SeeCivic || action.Kind > ActionKind.VoteRecall) return false;
            if (InsideOf(player)?.Id != "mairie" || !IsAt(player, PlaceUse.CivicDesk))
            {
                player.Notify("Va à l'accueil de la mairie.");
                return true;
            }
            string communeId = InsideOf(player).CommuneOf(player.District.Commune.Id);
            TurnMonth();
            TownHall hall = HallOf(communeId);
            if (hall == null) return true;
            SyncHome(player.Account);
            string problem = action.Kind switch
            {
                ActionKind.RunForMayor => Run(player, communeId, hall, action.Text),
                ActionKind.QuitRace => QuitRace(player, hall),
                ActionKind.VoteMayor => Vote(player, communeId, hall, action.Text),
                ActionKind.SetTax => SetTax(player, hall, action.Value),
                ActionKind.OrderWork => OrderWork(player, hall, CivicWork.Find(action.Text)),
                ActionKind.VoteRecall => Recall(player, communeId, hall),
                _ => ""
            };
            if (problem.Length > 0) player.Notify(problem + ".");
            SendCivic(player, communeId, hall);
            return true;
        }

        // ---------------------------------------------------------------- Refus : vide = permis

        static int DaysLeft(DateTime since, DateTime now) => (int)Math.Ceiling(Civic.ResidentDays - (now - since).TotalDays);

        string WhyNotResident(Account account, string communeId)
        {
            if (account.HomeCommune != communeId) return $"Il faut habiter {CommuneName(communeId)}";
            int left = DaysLeft(account.HomeSince, utcNow());
            return left > 0 ? $"Il faut habiter ici depuis {Civic.ResidentDays} jours, encore {left}" : "";
        }

        string WhyCannotRun(Player player, string communeId, TownHall hall)
        {
            Account me = player.Account;
            DateTime now = utcNow();
            if (hall.Race.Exists(runner => runner.Id == me.Id)) return "Tu es déjà candidat";
            RacePhase phase = Civic.PhaseAt(now);
            if (phase == RacePhase.Closed) return $"Les candidatures ouvrent le {Civic.PhaseEnd(now):dd'/'MM}";
            if (phase != RacePhase.Entries) return "Les candidatures sont closes";
            string home = WhyNotResident(me, communeId);
            return home.Length > 0 ? home : WhyUnfit(player, communeId, hall);
        }

        /// <summary>Ce qui empêche de se présenter, en dehors des dates et du temps passé dans la commune.</summary>
        string WhyUnfit(Player player, string communeId, TownHall hall)
        {
            Account me = player.Account;
            World world = me.World;
            if (me.Stake != null || CivicNow.Halls.Any(other => other.Key != communeId && other.Value.MayorId == me.Id)) return "Un seul mandat à la fois";
            if (world.Law.IsJailed || world.Law.Wanted > 0 || player.IsChased) return "Pas tant que la police te cherche";
            if (world.Law.RecordDaysLeft > 0) return $"Casier judiciaire : encore {world.Law.RecordDaysLeft} jours";
            if (hall.Race.Count >= Civic.MaxCandidates) return $"Déjà {Civic.MaxCandidates} candidats";
            if (!world.Wave.IsOpen) return "Il te faut un compte La Vague pour la caution";
            if (world.Wave.IsBlocked) return "Compte La Vague bloqué";
            return world.Wave.CanPay(Civic.Deposit) ? "" : $"La caution est de {Francs.Of(Civic.Deposit)}, il te manque {Francs.Of(Civic.Deposit - world.Wave.Balance)} sur La Vague";
        }

        string WhyCannotVote(Account me, string communeId, TownHall hall)
        {
            DateTime now = utcNow();
            if (Civic.PhaseAt(now) != RacePhase.Voting) return $"On vote le {Civic.TermEnd(now).AddDays(-Civic.VoteDays):dd'/'MM}";
            if (hall.Voters.Contains(me.Id)) return "Tu as déjà voté";
            string home = WhyNotResident(me, communeId);
            if (home.Length > 0) return home;
            int left = DaysLeft(me.CreatedAt, now);
            if (left > 0) return $"Ton compte doit avoir {Civic.ResidentDays} jours, encore {left}";
            return hall.Race.Count == 0 ? "Personne ne se présente" : "";
        }

        string WhyCannotRecall(Account me, string communeId, TownHall hall)
        {
            if (hall.MayorId.Length == 0) return "Ce maire n'a pas été élu, il part à la prochaine élection";
            if (hall.MayorId == me.Id) return "C'est toi le maire";
            return hall.Recallers.Contains(me.Id) ? "Tu as déjà demandé son départ" : WhyNotResident(me, communeId);
        }

        static int RecallNeeded(TownHall hall) => Math.Max(Civic.RecallMinimum, (int)(((long)hall.LastVoters * Civic.RecallPercent + 99) / 100));

        // ---------------------------------------------------------------- Élection

        string Run(Player player, string communeId, TownHall hall, string text)
        {
            string problem = WhyCannotRun(player, communeId, hall);
            if (problem.Length > 0) return problem;
            string[] promises = text.Split('|');
            if (promises.Length != Civic.PromiseCount || promises.Distinct().Count() != Civic.PromiseCount || promises.Any(id => Promise.Find(id) == null)) return $"Choisis {Civic.PromiseCount} promesses différentes";
            Account me = player.Account;
            if (!me.World.Wave.TryPay(Civic.Deposit, $"Caution, mairie de {CommuneName(communeId)}")) return "Solde La Vague insuffisant";
            me.Stake = new Stake { Id = Guid.NewGuid().ToString("N"), CommuneId = communeId, Month = CivicNow.Month, At = utcNow(), Promises = promises };
            Enlist(hall, me);
            isCivicDirty = true;
            player.Notify($"Tu es candidat à la mairie de {CommuneName(communeId)}. Caution : {Francs.Of(Civic.Deposit)}.");
            // Le compte d'abord : c'est lui qui prouve la caution.
            Save(me);
            SaveCivic();
            return "";
        }

        string QuitRace(Player player, TownHall hall)
        {
            Runner mine = hall.Race.Find(runner => runner.Id == player.Account.Id);
            if (mine == null) return "Tu n'es pas candidat ici";
            Withdraw(hall, mine, "c'est noté");
            return "";
        }

        string Vote(Player player, string communeId, TownHall hall, string candidateId)
        {
            string problem = WhyCannotVote(player.Account, communeId, hall);
            if (problem.Length > 0) return problem;
            Runner chosen = hall.Race.Find(runner => runner.Id == candidateId);
            if (chosen == null) return "Ce candidat n'est plus en course";
            hall.Voters.Add(player.Account.Id);
            chosen.Votes++;
            SaveCivic();
            player.Notify("A voté ! Résultat ce soir, à minuit.");
            return "";
        }

        string Recall(Player player, string communeId, TownHall hall)
        {
            string problem = WhyCannotRecall(player.Account, communeId, hall);
            if (problem.Length > 0) return problem;
            hall.Recallers.Add(player.Account.Id);
            if (hall.Recallers.Count >= RecallNeeded(hall))
            {
                Dismiss(communeId, hall, "les habitants ont demandé ton départ", true);
                player.Notify("Les habitants sont assez nombreux : le maire s'en va.");
                return "";
            }
            SaveCivic();
            player.Notify($"Ta demande est notée : {hall.Recallers.Count} sur {RecallNeeded(hall)}.");
            return "";
        }

        // ---------------------------------------------------------------- Pouvoirs du maire

        const string TaxOncePerDay = "Une seule fois par jour. Reviens demain";

        string SetTax(Player player, TownHall hall, int tax)
        {
            if (hall.MayorId != player.Account.Id) return "Seul le maire décide de la taxe";
            if (tax < Civic.MinTax || tax > Civic.MaxTax) return $"La taxe va de {Civic.MinTax} à {Civic.MaxTax} %";
            if (tax == hall.Tax) return $"La taxe est déjà à {tax} %";
            if (hall.TaxDay == utcNow().Date) return TaxOncePerDay;
            hall.Tax = tax;
            hall.TaxDay = utcNow().Date;
            SaveCivic();
            player.Notify($"La taxe sur les commerces passe à {tax} %.");
            return "";
        }

        string OrderWork(Player player, TownHall hall, CivicWork work)
        {
            if (hall.MayorId != player.Account.Id) return "Seul le maire lance des travaux";
            if (work == null) return "Ces travaux n'existent pas";
            if (IsRunning(hall, work)) return $"{work.Name} : déjà en cours";
            if (hall.Budget < work.Price) return $"Il manque {Francs.Of(work.Price - hall.Budget)} dans le budget de la commune";
            StartWork(hall, work);
            SaveCivic();
            player.Notify($"{work.Name} : c'est parti pour {CivicWork.Days} jours.");
            return "";
        }

        // ---------------------------------------------------------------- Vue

        /// <summary>Pendant le vote, le téléphone ne reçoit ni les voix ni qui a voté pour qui. Entre deux élections, il voit le dernier résultat.</summary>
        void SendCivic(Player player, string communeId, TownHall hall)
        {
            Account me = player.Account;
            DateTime now = utcNow();
            RacePhase phase = Civic.PhaseAt(now);
            bool isOver = phase == RacePhase.Closed;
            static long Stamp(DateTime utc) => new DateTimeOffset(utc).ToUnixTimeMilliseconds();
            var view = new CivicView
            {
                CommuneId = communeId, MayorId = hall.MayorId, MayorName = hall.MayorName, MayorLook = hall.MayorLook,
                Phase = phase, PhaseEnds = Stamp(Civic.PhaseEnd(now)), TermEnds = Stamp(Civic.TermEnd(now)), Tax = (byte)hall.Tax, Budget = hall.Budget, Works = WorksIn(hall),
                WorksEnd = CivicWork.All.Select(work => IsRunning(hall, work) ? Stamp(hall.Works[work.Id]) : 0L).ToArray(),
                Candidates = (isOver ? hall.Results : hall.Race).Select(runner => new Candidate { Id = runner.Id, Name = runner.Name, Look = runner.Look, Promises = runner.Promises, Votes = isOver ? runner.Votes : -1 }).ToList(),
                Ledger = hall.Ledger,
                IsMayor = hall.MayorId == me.Id, IsCandidate = hall.Race.Exists(runner => runner.Id == me.Id), HasVoted = hall.Voters.Contains(me.Id), HasAskedRecall = hall.Recallers.Contains(me.Id),
                RecallVotes = hall.Recallers.Count, RecallNeeded = RecallNeeded(hall),
                RunProblem = WhyCannotRun(player, communeId, hall), VoteProblem = WhyCannotVote(me, communeId, hall), RecallProblem = WhyCannotRecall(me, communeId, hall),
                TaxProblem = hall.MayorId == me.Id && hall.TaxDay == now.Date ? TaxOncePerDay : ""
            };
            var packet = new PacketWriter(ServerMessage.Civic);
            view.Write(packet);
            player.Send(packet);
        }

        // ---------------------------------------------------------------- Le temps

        /// <summary>À chaque passage de la boucle : élections, fin des travaux, subvention du jour.</summary>
        void TickCivic(long now)
        {
            bool isTime = now >= nextCivic;
            if (isTime)
            {
                float seconds = Math.Min(now - (nextCivic - CivicMilliseconds), 5 * CivicMilliseconds) / 1000f;
                nextCivic = now + CivicMilliseconds;
                RunTownHalls();
                CollectTaxes();
                foreach (Player player in players.Values)
                    if (player.IsConnected) EnjoyStreet(player, (float)(seconds * SharedTime.GameMinutesPerSecond));
            }
            foreach (Player player in players.Values) SendWorks(player);
            if (isCivicDirty && now >= nextCivicSave && SaveCivic() && CivicNow.Ends.Count > 0) SettleStakes();
        }

        void RunTownHalls()
        {
            DateTime now = utcNow();
            foreach (Player player in players.Values)
                if (SyncHome(player.Account)) Save(player.Account);
            TurnMonth();
            CheckRunners();
            foreach (KeyValuePair<string, TownHall> hall in CivicNow.Halls)
            {
                Grant(hall.Value);
                if (hall.Value.MayorId.Length > 0)
                {
                    if (players.TryGetValue(hall.Value.MayorId, out Player mayor) && mayor.IsConnected) hall.Value.MayorSeen = now;
                    if (WhyMustLeave(hall.Key, hall.Value) is { } reason) Dismiss(hall.Key, hall.Value, reason);
                }
                SpendWisely(hall.Value);
            }
            TellTownNotes();
            if ((now - CivicNow.AliveAt).TotalHours < 1) return;
            CivicNow.AliveAt = now;
            isCivicDirty = true;
        }

        /// <summary>Quand une partie s'ouvre : note sa commune, et branche sa taxe sur les mairies.</summary>
        void ListenCivic(Account account)
        {
            SyncHome(account);
            ForgetFestivals(account);
            account.World.Businesses.TaxOf = communeId => HallOf(communeId)?.Tax ?? Civic.UsualTax;
            account.World.Businesses.OnTaxed = (communeId, amount) =>
            {
                if (amount <= 0) return;
                account.Taxes.Add(new TaxDue { Number = ++account.TaxNumber, CommuneId = communeId, Amount = amount });
                taxed.Add(account.Id);
            };
            if (account.Taxes.Count > 0) taxed.Add(account.Id);
        }

        // ---------------------------------------------------------------- Travaux, dans la rue

        /// <summary>Travaux de la commune dont ce joueur est dans une rue ; 0 ailleurs.</summary>
        byte StreetWorksOf(Player player) => player.Instance != null && Abidjan.City.FindPlace(player.District.Commune.Id) != null && HallOf(player.District.Commune.Id) is { } hall ? WorksIn(hall) : (byte)0;

        void SendWorks(Player player)
        {
            if (!player.IsConnected || player.Instance != null && Abidjan.City.FindPlace(player.District.Commune.Id) == null) return;
            // Chez lui, il peut commander à manger : les prix sont ceux de sa rue.
            byte works = player.Instance != null ? StreetWorksOf(player) : player.Account.World.HasHome && HallOf(player.Account.World.StreetId) is { } hall ? WorksIn(hall) : (byte)0;
            if (player.SentWorks == works) return;
            player.SentWorks = works;
            player.Send(new PacketWriter(ServerMessage.Works).Add(works));
        }

        /// <summary>Rend ce que la rue lui a pris depuis le dernier passage, avec ses propres traits.</summary>
        void EnjoyStreet(Player player, float minutes)
        {
            byte works = StreetWorksOf(player);
            if (works == 0) return;
            World world = player.Account.World;
            var lost = new Needs(Needs.Max);
            lost.Decay(minutes / 60f * StreetDecay, world);
            Needs needs = world.Player.Needs;
            bool hasTrees = (works & TreesBit) != 0;
            if ((works & CleanBit) != 0) needs[NeedType.Hygiene] += (Needs.Max - lost[NeedType.Hygiene]) / 2f;
            if (hasTrees || (works & LampsBit) != 0 && world.Clock.IsNight) needs[NeedType.Fun] += Needs.Max - lost[NeedType.Fun];
            if (hasTrees) needs[NeedType.Fun] += TreesFunPerHour * minutes / 60f;
        }

        /// <summary>Le prix d'un plat de maquis dans la rue de ce joueur : 5 % de moins quand le marché est refait.</summary>
        int DishPrice(Player player, int price) => DishPriceIn(player.District.Commune.Id, price);

        int DishPriceIn(string communeId, int price) =>
            HallOf(communeId) is { } hall ? CivicWork.DishPrice(price, WorksIn(hall)) : price;
    }
}
