using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Une question restée sans réponse : un papier demandé par un policier, une peinture, ou le prix d'un soin, d'un dépannage ou d'un avocat.</summary>
    public sealed class Question
    {
        public Asked Asked;
        public long At;

        /// <summary>L'intervention dont on demande le prix, ou null pour un papier ou une peinture.</summary>
        public Rescue Rescue;
    }

    /// <summary>Ce qu'un joueur vient de faire de mal sur la route, ou un papier refusé. Une infraction ne se paie qu'une fois.</summary>
    public sealed class Offence
    {
        public OffenceKind Kind;
        public long At;
        public bool IsFined;
    }

    /// <summary>
    /// Ce que peut faire un joueur policier en service : demander un papier, verbaliser, fouiller et emmener au commissariat.
    /// Le serveur vérifie chaque motif, et rien de tout cela ne rapporte une prime.
    /// </summary>
    public sealed partial class GameServer
    {
        const int AnswerPaperMilliseconds = 30000, SameAimMilliseconds = 60000, SameOffenceMilliseconds = 60000, SuspensionsPerGrade = 2;
        const float CarReachMeters = 5f, StrongShockSpeed = 4f, WitnessMeters = 30f, FollowMeters = 1.6f, LostEscortMeters = 15f, StationDoorMeters = 8f;
        const float EscortedShare = 0.75f;
        const string NotInThisTown = "Pas dans cette ville.";

        /// <summary>« Policier>joueur », et l'heure où il peut le viser de nouveau.</summary>
        readonly Dictionary<string, long> aims = new Dictionary<string, long>();

        /// <summary>Le joueur visé par un policier en service, à pied et tout près ; sinon null, après avoir dit pourquoi.</summary>
        Player TargetOf(Player player, string id)
        {
            Player target = player.Instance?.Players.Find(other => other.Account.Id == id);
            string problem = player.OnDuty != DutyKind.Police ? "Il faut être policier et en service." : player.Car != null ? "Descends d'abord de voiture."
                : target == null || target == player || !CanSee(player, target) ? "Cette personne n'est plus ici."
                : DistanceBetween(player.Walk, target.Walk) > (target.Car != null ? CarReachMeters : Duty.ReachMeters) ? "Approche-toi d'abord."
                : target.Car != null && Math.Abs(target.Car.State.Speed) > 0.5f ? "Attends que la voiture s'arrête." : null;
            if (problem == null) return target;
            player.Notify(problem);
            return null;
        }

        /// <summary>Un policier ne s'acharne pas : une demande par minute à la même personne, papier et fouille compris.</summary>
        bool MayAim(Player player, Player target)
        {
            string pair = $"{player.Account.Id}>{target.Account.Id}";
            if (aims.GetValueOrDefault(pair) > Now)
            {
                player.Notify("Laisse cette personne tranquille une minute.");
                return false;
            }
            if (aims.Count > 5000)
                foreach (string old in aims.Where(aim => aim.Value <= Now).Select(aim => aim.Key).ToList()) aims.Remove(old);
            aims[pair] = Now + SameAimMilliseconds;
            return true;
        }

        // ---------------------------------------------------------------- Questions

        static void SendQuestion(Player player)
        {
            var packet = new PacketWriter(ServerMessage.Asked);
            player.Question.Asked.Write(packet);
            player.Send(packet);
        }

        void Ask(Player target, Question question)
        {
            question.At = Now;
            target.Question = question;
            SendQuestion(target);
        }

        void AskPaper(Player player, string id, int number)
        {
            if (number < 0 || number > (int)PaperKind.CarPapers || !(TargetOf(player, id) is { } target)) return;
            if (target.Question != null)
            {
                player.Notify("On lui demande déjà quelque chose. Attends sa réponse.");
                return;
            }
            if (!MayAim(player, target)) return;
            Ask(target, new Question { Asked = new Asked { Kind = AskKind.Paper, FromId = player.Account.Id, FromName = player.Account.Name, Value = number, Until = Now + AnswerPaperMilliseconds } });
            player.Notify($"Tu demandes {NameOf((PaperKind)number)} à {target.Account.Name}.");
        }

        static string NameOf(PaperKind kind) => kind == PaperKind.Identity ? "sa carte d'identité" : kind == PaperKind.Licence ? "son permis" : "sa carte grise";

        void AnswerAsked(Player player, string fromId, int reply)
        {
            Question question = player.Question;
            if (question == null || question.Asked.FromId != fromId) return;
            // Réponse à une question déjà remplacée par une autre de la même personne : elle ne vaut pas pour la nouvelle.
            if (reply > 1 && reply / 2 != (int)question.Asked.Kind + 1) return;
            bool isYes = reply % 2 == 1;
            player.Question = null;
            if (question.Rescue != null)
            {
                AnswerCare(question.Rescue, isYes, question.Rescue.Duty == DutyKind.Health ? "Soin refusé. Rien n'est payé." : "C'est refusé. Rien n'est payé.");
                return;
            }
            if (question.Asked.Kind == AskKind.Paint)
            {
                AnswerPaint(player, question, isYes);
                return;
            }
            Player officer = players.GetValueOrDefault(fromId);
            // Le policier est parti, a fini son service, ou l'un des deux a bloqué l'autre : la question n'existe plus.
            if (officer == null || officer.OnDuty != DutyKind.Police || officer.Instance != player.Instance || !CanSee(officer, player)) return;
            if (!isYes)
            {
                RefusePaper(player, officer);
                return;
            }
            var kind = (PaperKind)question.Asked.Value;
            Garage garage = player.Account.World.Garage;
            if (kind == PaperKind.Licence && !garage.HasLicence || kind == PaperKind.CarPapers && garage.Car == null)
            {
                officer.Notify($"{player.Account.Name} n'a pas ce papier.");
                player.Notify("Tu n'as pas ce papier. Tu le dis au policier.");
                return;
            }
            // Montré tout à l'heure de lui-même : le policier peut quand même le revoir.
            paperReaders.Remove($"{player.Account.Id}>{officer.Account.Id}>{kind}");
            ShowPaper(player, officer.Account.Id, (int)kind);
        }

        void RefusePaper(Player player, Player officer)
        {
            AddOffence(player, OffenceKind.NoPapers, Now);
            officer.Notify($"{player.Account.Name} refuse de montrer ce papier. Tu peux verbaliser.");
            player.Notify("Tu refuses de montrer ce papier. Tu risques une contravention.");
        }

        /// <summary>Plus le temps de répondre. Celui qui joue sans répondre refuse ; celui qui a posé son téléphone n'a rien fait de mal.</summary>
        void LetQuestionLapse(Player player)
        {
            Question question = player.Question;
            player.Question = null;
            if (question.Rescue != null)
            {
                AnswerCare(question.Rescue, false, question.Rescue.Duty == DutyKind.Health ? "Sans réponse, les soins s'arrêtent. Rien n'est payé." : "Sans réponse, c'est non. Rien n'est payé.");
                return;
            }
            if (question.Asked.Kind == AskKind.Paint)
            {
                AnswerPaint(player, question, false);
                return;
            }
            Player officer = players.GetValueOrDefault(question.Asked.FromId);
            if (officer == null || officer.OnDuty != DutyKind.Police || officer.Instance != player.Instance || !CanSee(officer, player)) return;
            if (player.IsConnected && player.ActiveAt > question.At) RefusePaper(player, officer);
            else officer.Notify($"{player.Account.Name} ne répond pas.");
        }

        /// <summary>Il quitte la rue : ses questions en attente tombent.</summary>
        void DropQuestions(Player player)
        {
            if (player.Question != null && player.Question.Rescue == null) player.Question = null;
            foreach (Player other in players.Values)
                if (other.Question != null && other.Question.Rescue == null && other.Question.Asked.FromId == player.Account.Id) other.Question = null;
        }

        // ---------------------------------------------------------------- Infractions et contraventions

        /// <summary>Retient une infraction du conducteur. La même, dans la minute, n'en fait qu'une. Null pour une voiture de service.</summary>
        Offence NoteOffence(Car car, OffenceKind kind, long now)
        {
            if (car.IsService || car.Driver == null) return null;
            Offence same = car.Driver.Offences.Find(offence => offence.Kind == kind && now - offence.At < SameOffenceMilliseconds);
            if (same != null) return same;
            Offence added = AddOffence(car.Driver, kind, now);
            foreach (Player officer in car.Instance.Players)
                if (officer != car.Driver && officer.OnDuty == DutyKind.Police && CanSee(officer, car.Driver) && StreetMap.Distance(PlaceOf(officer.Walk), car.State.Place) < WitnessMeters)
                    officer.Notify($"{car.Driver.Account.Name} {(kind == OffenceKind.Speeding ? "roule trop vite" : kind == OffenceKind.RedLight ? "a grillé un feu" : "a cogné fort")}.");
            return added;
        }

        static Offence AddOffence(Player player, OffenceKind kind, long now)
        {
            var offence = new Offence { Kind = kind, At = now };
            player.Offences.Add(offence);
            return offence;
        }

        void GiveFine(Player player, string id, int number)
        {
            if (number < 0 || number > (int)OffenceKind.NoPapers || !(TargetOf(player, id) is { } target)) return;
            var kind = (OffenceKind)number;
            List<Offence> recent = target.Offences.FindAll(offence => offence.Kind == kind && Now - offence.At < Duty.OffenceSeconds * 1000L);
            Offence found = recent.Find(offence => !offence.IsFined);
            if (found != null)
            {
                found.IsFined = true;
                target.Account.World.PayFine(Duty.FineAmount);
                Save(target.Account);
                SendLife(target);
                target.Notify($"{player.Account.Name} te verbalise : {ReasonOf(kind)}. {Francs.Of(Duty.FineAmount)} d'amende.");
                player.Notify($"Contravention donnée à {target.Account.Name} : {ReasonOf(kind)}.");
                return;
            }
            // Un double appui, ou un policier du jeu passé avant : ce n'est pas une faute.
            if (recent.Count > 0)
            {
                player.Notify("Cette infraction est déjà payée.");
                return;
            }
            DutyRecord record = RecordOf(player);
            record.WrongFines++;
            if (record.WrongFines < Duty.MaxWrongFines)
            {
                player.Notify($"Aucune infraction vérifiée : contravention annulée ({record.WrongFines} sur {Duty.MaxWrongFines}).");
                Save(player.Account);
                SendDuty(player);
                return;
            }
            Suspend(player, record);
        }

        static string ReasonOf(OffenceKind kind) => kind == OffenceKind.Speeding ? "excès de vitesse" : kind == OffenceKind.RedLight ? "feu rouge grillé" : kind == OffenceKind.Shocks ? "conduite dangereuse" : "refus de montrer ses papiers";

        void Suspend(Player player, DutyRecord record)
        {
            record.WrongFines = 0;
            record.SuspendedUntil = player.Account.World.Clock.Day + Duty.SuspendedDays;
            bool losesGrade = ++record.Suspensions % SuspensionsPerGrade == 0 && player.Account.World.JobLevel > 1;
            if (losesGrade) player.Account.World.LoseGrade();
            EndDuty(player, $"Trop de contraventions sans motif : tu es suspendu {Days(Duty.SuspendedDays)} de jeu."
                + (losesGrade ? " Tu perds aussi un échelon : ton salaire baisse." : ""));
            Save(player.Account);
        }

        // ---------------------------------------------------------------- Fouille

        void Frisk(Player player, string id)
        {
            if (!player.Account.World.Law.IsOpen)
            {
                player.Notify(NotInThisTown);
                return;
            }
            if (!(TargetOf(player, id) is { } target) || !MayAim(player, target)) return;
            Law law = target.Account.World.Law;
            // Le même refus dans tous les cas : le policier n'apprend rien sur un joueur.
            if (law.IsJailed || !law.IsSuspect || Now < target.NextSearch)
            {
                player.Notify("Tu n'as pas de motif pour cette fouille.");
                return;
            }
            target.NextSearch = Now + SearchPauseMilliseconds;
            law.Search();
            Save(target.Account);
            SendLife(target);
            player.Notify($"Tu as fouillé {target.Account.Name}. Ton rapport est transmis.");
        }

        // ---------------------------------------------------------------- Escorte

        /// <summary>Menotté, on parle, on montre ses papiers, on bloque et on signale, mais on ne va nulle part.</summary>
        static bool IsAllowedInCuffs(ClientAction action) => action.Kind == ActionKind.ShowPaper || action.Kind == ActionKind.AnswerAsked
            || action.Value == 0 && (action.Kind == ActionKind.AnswerBill || action.Kind == ActionKind.AnswerDeal || action.Kind == ActionKind.AnswerCompany)
            || IsAllowedInPrison(action.Kind) && action.Kind != ActionKind.CallHelp && action.Kind != ActionKind.CancelHelp && action.Kind != ActionKind.Sit && action.Kind != ActionKind.StandUp && action.Kind != ActionKind.AnswerInvite && action.Kind != ActionKind.AnswerMeetup;

        void StartEscort(Player player, string id)
        {
            if (!player.Account.World.Law.IsOpen)
            {
                player.Notify(NotInThisTown);
                return;
            }
            if (!(TargetOf(player, id) is { } target) || player.Held == target) return;
            string problem = player.Held != null ? "Tu escortes déjà quelqu'un." : target.Escort != null ? "Un collègue s'en occupe déjà."
                : target.Account.World.Law.Wanted == 0 || target.Account.World.Law.IsJailed ? $"{target.Account.Name} n'est pas recherché." : null;
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            EndDuty(target, "");
            if (target.Help != null && target.Help.Step != HelpStep.Done) Close(target.Help, "", $"{target.Account.Name} vient d'être arrêté. Intervention arrêtée.");
            if (target.Car != null) StepOut(target);
            ForgetTrips(target);
            CloseDesk(target);
            DropPastime(target);
            target.Boarding = null;
            target.ChasedUntil = 0;
            SendChase(target);
            SendTrip(target);
            target.Seat = RemotePlayer.NoSeat;
            target.Dish = target.Doing = 0;
            target.Walk = Walk.Standing(PlaceOf(target.Walk), Now);
            target.Escort = player;
            player.Held = target;
            player.EscortUntil = Now + Duty.EscortSeconds * 1000;
            SetBody(target, BodyState.Cuffed);
            SendDuty(player);
            target.Notify($"{player.Account.Name} t'emmène au commissariat. Au bout du chemin, ta peine baisse d'un quart.");
            player.Notify($"Emmène {target.Account.Name} au commissariat : tu as {Duty.EscortSeconds / 60} minutes.");
        }

        /// <summary>Retire les menottes, sans rien décider de la suite.</summary>
        void Uncuff(Player target)
        {
            Player officer = target.Escort;
            if (officer == null) return;
            target.Escort = null;
            officer.Held = null;
            SetBody(target, BodyState.Standing);
            SendDuty(officer);
        }

        /// <summary>L'escorte s'arrête là : une patrouille du jeu fait le reste, et la peine est entière.</summary>
        void HandToPatrol(Player officer)
        {
            Player target = officer.Held;
            Uncuff(target);
            officer.Notify($"Une patrouille emmène {target.Account.Name}.");
            Imprison(target, "Une patrouille t'a emmené.");
        }

        void KeepEscort(Player officer, long now)
        {
            Player target = officer.Held;
            Law law = target.Account.World.Law;
            if (law.IsJailed || law.Wanted == 0)
            {
                Uncuff(target);
                return;
            }
            bool isLost = !officer.IsConnected && now - officer.LostAt > LostMilliseconds;
            if (isLost || now >= officer.EscortUntil || target.Instance != officer.Instance || !CanSee(officer, target) || DistanceBetween(officer.Walk, target.Walk) > LostEscortMeters)
            {
                HandToPatrol(officer);
                return;
            }
            Car car = officer.Car;
            if (IsAtStationDoor(officer, target))
            {
                Deliver(officer, target);
                return;
            }
            if (target.Car != null)
            {
                if (target.Car == car || Math.Abs(target.Car.State.Speed) > 0.5f) return;
                StepOut(target);
                ShowToAll(target);
            }
            if (car != null)
            {
                int seat = car.IsService && car.Model.IsPolice && Math.Abs(car.State.Speed) < 0.5f && DistanceBetween(officer.Walk, target.Walk) <= AmbulanceMeters ? FreeSeat(car) : -1;
                if (seat < 0) return;
                car.Riders[seat] = target;
                target.Car = car;
                target.Walk = Walk.Standing(car.State.Place, now);
                ShowToAll(target);
                return;
            }
            Follow(officer, target, now);
        }

        /// <summary>Il marche derrière le policier, un peu plus vite que lui pour ne pas se faire distancer.</summary>
        void Follow(Player officer, Player target, long now)
        {
            MapPoint goal = PlaceOf(officer.Walk);
            if (StreetMap.Distance(PlaceOf(target.Walk), goal) <= FollowMeters)
            {
                if (!target.Walk.At(now, out _, out _)) return;
                target.Walk = Walk.Standing(PlaceOf(target.Walk), now);
            }
            else
            {
                MapPoint[] path = StreetMap.Of(target.District.Commune.Id).FindPath(PlaceOf(target.Walk), goal);
                if (path == null || path.Length > byte.MaxValue) return;
                target.Walk = new Walk(path, now, RunSpeed);
            }
            PacketWriter packet = new PacketWriter(ServerMessage.PlayerWalks).Add(target.Account.Id).Add(target.Walk);
            target.Send(packet);
            Broadcast(target, packet);
        }

        /// <summary>Les deux sont devant l'entrée du commissariat, à pied ou dans la voiture arrêtée.</summary>
        bool IsAtStationDoor(Player officer, Player target)
        {
            StreetMap street = StreetMap.Of(officer.District.Commune.Id);
            Car car = officer.Car;
            // La porte est parfois loin de la chaussée : se garer au plus près suffit.
            if (car != null) return target.Car == car && Math.Abs(car.State.Speed) < 0.5f && street.Places.Any(place => place.Use == PlaceUse.EnterStation && Near(car, place.Entrance, StationDoorMeters));
            return street.NearestUse(PlaceOf(officer.Walk), PlaceMeters, place => place.Use == PlaceUse.EnterStation) != null
                && street.NearestUse(PlaceOf(target.Walk), PlaceMeters + FollowMeters, place => place.Use == PlaceUse.EnterStation) != null;
        }

        void Deliver(Player officer, Player target)
        {
            Uncuff(target);
            World world = target.Account.World;
            world.Law.Arrest($"{officer.Account.Name} t'a conduit au commissariat.");
            // La peine se range et se relit comme dans une partie enregistrée : Law reste seule à la modifier.
            var sentence = new SaveData();
            world.Law.SaveTo(sentence);
            sentence.jailUntil = world.Clock.TotalMinutes + (sentence.jailUntil - world.Clock.TotalMinutes) * EscortedShare;
            world.Law.LoadFrom(sentence);
            target.Notify("Tu t'es laissé emmener : un quart de peine en moins.");
            SyncPrison(target);
            CountDone(officer);
            officer.Notify($"{target.Account.Name} est en prison. Escorte terminée.");
        }
    }
}
