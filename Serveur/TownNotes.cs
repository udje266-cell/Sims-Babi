using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// UriMairie : les annonces de l'élection aux habitants, et la mairie en lecture seule depuis le téléphone.
    /// Les règles sont dans Core/Online/Civic.cs ; ce qui se décide reste à l'accueil (Mayors.cs).
    /// </summary>
    public sealed partial class GameServer
    {
        // ---------------------------------------------------------------- Demandes du téléphone

        /// <summary>Traite une demande d'UriMairie. Faux si l'action n'en est pas une.</summary>
        bool ApplyTownHall(Player player, ClientAction action)
        {
            Account me = player.Account;
            if (action.Kind == ActionKind.ReadTownNotes)
            {
                // La Brique aussi lit ses annonces, dans ses messages.
                if (!me.World.Phone.HasSim) return true;
                foreach (TownNote note in me.TownNotes) note.IsRead = true;
                SendTownNotes(player);
                return true;
            }
            if (action.Kind != ActionKind.AskTownHall) return false;
            if (!me.World.Phone.IsSmart || !me.World.Phone.HasSim)
            {
                player.Notify("Il faut un téléphone à applications et une puce.");
                return true;
            }
            TurnMonth();
            if (SyncHome(me)) Save(me);
            SendTownHall(player);
            return true;
        }

        // ---------------------------------------------------------------- Annonces

        /// <summary>À chaque passage des mairies : dit à chaque habitant connecté ce qu'il ne sait pas encore, tant que c'est utile.</summary>
        void TellTownNotes()
        {
            foreach (Player player in players.Values)
                if (player.IsConnected) TellTownNotes(player);
        }

        void TellTownNotes(Player player)
        {
            Account me = player.Account;
            // Sans puce, en prison ou avant d'être entré en ville, l'annonce attend.
            if (string.IsNullOrEmpty(me.HomeCommune) || !me.World.Phone.HasSim || me.World.Law.IsJailed || StaysHome(me)) return;
            if (!CivicNow.Halls.TryGetValue(me.HomeCommune, out TownHall hall)) return;
            DateTime now = utcNow();
            string town = $"Mairie {OfTown(CommuneName(me.HomeCommune))}. ";
            // Celui qui a emménagé après l'élection n'a pas manqué un nouveau maire.
            if (hall.ElectedMonth == MonthOf(now) && me.HomeSince < new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc))
                TellOnce(player, TownNoteKind.Mayor, town + (hall.MayorId.Length == 0 ? $"{(hall.Results.Exists(runner => runner.Votes > 0) ? "" : "Personne n'a été élu. ")}{hall.MayorName} assure l'intérim." : hall.IsReelected ? $"{hall.MayorName} reste votre maire." : $"Voici votre nouveau maire : {hall.MayorName}."));
            RacePhase phase = Civic.PhaseAt(now);
            if (phase == RacePhase.Entries) TellOnce(player, TownNoteKind.Entries, $"{town}Les candidatures sont ouvertes, jusqu'au {Civic.DateOf(Civic.PhaseEnd(now).AddDays(-1))}.");
            // Sans candidat, il n'y a rien à voter.
            else if (phase == RacePhase.Voting && hall.Race.Count > 0) TellOnce(player, TownNoteKind.Vote, town + "On vote aujourd'hui, à l'accueil de la mairie, jusqu'à minuit.");
        }

        /// <summary>« d'Abobo », « du Plateau », « de Cocody ».</summary>
        static string OfTown(string name) => name.EndsWith("Plateau", StringComparison.Ordinal) ? "du Plateau" : "AÀEÉIOUY".Contains(name[0]) && !name.StartsWith("Yo", StringComparison.Ordinal) ? "d'" + name : "de " + name;

        /// <summary>Une seule fois par commune et par mois. Le compte s'écrit avant que l'annonce parte : une panne ne la répète pas.</summary>
        void TellOnce(Player player, TownNoteKind kind, string text)
        {
            Account me = player.Account;
            int month = MonthOf(utcNow());
            if (me.TownNotes.Exists(old => old.Kind == kind && old.Month == month && old.CommuneId == me.HomeCommune)) return;
            var note = new TownNote { Kind = kind, CommuneId = me.HomeCommune, Month = month, At = Now, Text = text };
            me.TownNotes.Add(note);
            try { Save(me); }
            catch (IOException)
            {
                // Le disque a refusé : on recommencera au prochain passage.
                me.TownNotes.Remove(note);
                return;
            }
            me.TownNotes.RemoveAll(old => old.Month < month - 1);
            SendTownNotes(player);
            player.Notify(text);
        }

        void SendTownNotes(Player player)
        {
            List<TownNote> shown = player.Account.TownNotes.Skip(player.Account.TownNotes.Count - TownNote.Shown).ToList();
            var packet = new PacketWriter(ServerMessage.TownNotes).Add((byte)shown.Count);
            foreach (TownNote note in shown) note.Write(packet);
            player.Send(packet);
        }

        // ---------------------------------------------------------------- Vue

        const int TownFestivals = 6;

        void SendTownHall(Player player)
        {
            Account me = player.Account;
            TownHall hall = string.IsNullOrEmpty(me.HomeCommune) ? null : CivicNow.Halls.GetValueOrDefault(me.HomeCommune);
            var view = new TownView();
            if (hall != null)
            {
                string communeId = me.HomeCommune;
                DateTime now = utcNow();
                static long Stamp(DateTime utc) => new DateTimeOffset(utc).ToUnixTimeMilliseconds();
                static Candidate Show(Runner runner, int votes) => new Candidate { Id = runner.Id, Name = runner.Name, Look = runner.Look, Promises = runner.Promises, Votes = votes };
                RacePhase phase = Civic.PhaseAt(now);
                (bool mayRun, string run) = AnswerRun(player, communeId, hall);
                (bool mayVote, string vote) = AnswerVote(me, communeId, hall);
                view = new TownView
                {
                    CommuneId = communeId, MayorId = hall.MayorId, MayorName = hall.MayorName, MayorLook = hall.MayorLook, Phase = phase, PhaseEnds = Stamp(Civic.PhaseEnd(now)), TermEnds = Stamp(Civic.TermEnd(now)),
                    Tax = (byte)hall.Tax, Budget = hall.Budget, WorksEnd = CivicWork.All.Select(work => IsRunning(hall, work) ? Stamp(hall.Works[work.Id]) : 0L).ToArray(),
                    Candidates = hall.Race.Select(runner => Show(runner, -1)).ToList(),
                    // Le jour du vote, aucun nombre de voix ne part, pas même ceux de la dernière fois.
                    Results = phase == RacePhase.Voting ? new List<Candidate>() : hall.Results.OrderByDescending(runner => runner.Votes).ThenBy(runner => runner.At).Select(runner => Show(runner, runner.Votes)).ToList(),
                    MayRun = mayRun, RunAnswer = run, MayVote = mayVote, VoteAnswer = vote,
                    Festivals = FestivalsNow.Festivals.Where(one => one.Event.CommuneId == communeId && !one.IsInterrupted && Now < one.Event.EndsAt && MaySeeFestival(me, one) && (!IsApart(me, one) || one.Event.Kind.IsPublic))
                        .OrderBy(one => one.Event.StartsAt).Take(TownFestivals).Select(one => SeenBy(me, one)).ToList()
                };
            }
            var packet = new PacketWriter(ServerMessage.TownHall);
            view.Write(packet);
            player.Send(packet);
        }

        static string MoreDays(int days) => $"Encore {days} jour{(days > 1 ? "s" : "")} à habiter ici";

        /// <summary>« Puis-je me présenter ? » La même règle qu'à l'accueil (WhyCannotRun), dite à l'avance : ce qui manquera encore le jour du dépôt.</summary>
        (bool, string) AnswerRun(Player player, string communeId, TownHall hall)
        {
            Account me = player.Account;
            DateTime now = utcNow();
            if (hall.Race.Exists(runner => runner.Id == me.Id)) return (true, "Tu es candidat");
            RacePhase phase = Civic.PhaseAt(now);
            if (phase == RacePhase.Campaign || phase == RacePhase.Voting) return (false, $"Trop tard ce mois-ci. Prochain dépôt le {Civic.DateOf(Civic.PhaseEnd(Civic.TermEnd(now)))}");
            bool isOpen = phase == RacePhase.Entries;
            DateTime open = isOpen ? now : Civic.PhaseEnd(now), close = isOpen ? Civic.PhaseEnd(now) : open.AddDays(Civic.EntryDays), ready = me.HomeSince.AddDays(Civic.ResidentDays);
            if (ready > open) return (false, MoreDays(DaysLeft(me.HomeSince, now)) + (ready >= close ? ", trop tard pour ce mois-ci" : ""));
            string problem = WhyUnfit(player, communeId, hall);
            // À l'accueil, la phrase est plus longue ; ici elle tient sur une petite carte.
            if (problem.StartsWith("La caution", StringComparison.Ordinal)) problem = $"Il te manque {Francs.Of(Civic.Deposit - me.World.Wave.Balance)} de caution sur La Vague";
            return problem.Length > 0 ? (false, problem) : (true, isOpen ? "Oui, à l'accueil de la mairie" : $"Oui, dès le {Civic.DateOf(open)}");
        }

        /// <summary>« Puis-je voter ? » La même règle qu'à l'accueil (WhyCannotVote), dite à l'avance pour le jour du vote.</summary>
        (bool, string) AnswerVote(Account me, string communeId, TownHall hall)
        {
            DateTime now = utcNow(), end = Civic.TermEnd(now), start = end.AddDays(-Civic.VoteDays);
            RacePhase phase = Civic.PhaseAt(now);
            bool isOpen = phase == RacePhase.Voting;
            if (hall.Voters.Contains(me.Id)) return (true, "Tu as déjà voté");
            if ((isOpen || phase == RacePhase.Campaign) && hall.Race.Count == 0) return (false, "Personne ne se présente");
            DateTime since = me.HomeSince > me.CreatedAt ? me.HomeSince : me.CreatedAt, ready = since.AddDays(Civic.ResidentDays);
            if (isOpen) return ready <= now ? (true, "Oui, aujourd'hui, à l'accueil de la mairie") : (false, MoreDays(DaysLeft(since, now)));
            if (ready >= end) return (false, $"{MoreDays(DaysLeft(since, now))}, trop tard pour le {Civic.DateOf(start)}");
            return (true, $"Oui, le {Civic.DateOf(start)}");
        }
    }
}
