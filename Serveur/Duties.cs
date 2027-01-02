using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Le service d'un compte : bilan de la journée de jeu, puis suspension du policier.</summary>
    public sealed class DutyRecord
    {
        /// <summary>Journée de jeu du bilan : interventions finies, primes versées et leur total, contraventions sans motif.</summary>
        public int Day { get; set; }
        public int Done { get; set; }
        public int Paid { get; set; }
        public int Earned { get; set; }
        public int WrongFines { get; set; }

        /// <summary>Premier jour de jeu où il pourra reprendre son service, et combien de fois il a été suspendu.</summary>
        public int SuspendedUntil { get; set; }
        public int Suspensions { get; set; }

    }

    /// <summary>
    /// Prendre son service dans la rue, et la voiture qui va avec. Le salaire du métier n'en dépend pas : il tombe toujours seul.
    /// Les interventions sont dans Rescues.cs, le travail du policier dans PoliceWork.cs.
    /// </summary>
    public sealed partial class GameServer
    {
        const int DutyMilliseconds = 250, AbandonedMilliseconds = 180000;
        const int MinRescuePause = 30000, MaxRescuePause = 90000;
        long nextDuties;

        /// <summary>Traite une demande de service, et retient ce qu'un joueur couché ou menotté ne peut pas faire. Faux si l'action continue son chemin.</summary>
        bool ApplyDuty(Player player, ClientAction action)
        {
            if (player.Escort != null && !IsAllowedInCuffs(action))
            {
                player.Notify("Tu es menotté : pas maintenant.");
                return true;
            }
            if (player.Body == BodyState.Lying && !MayAct(player, action.Kind)) return true;
            switch (action.Kind)
            {
                case ActionKind.SetDuty: SetDuty(player, action.Value == 1); return true;
                case ActionKind.TakeServiceCar: TakeServiceCar(player, action.Value == 1); return true;
                case ActionKind.CallHelp: CallHelp(player, action.Value, action.Text); return true;
                case ActionKind.CancelHelp: CancelHelp(player); return true;
                case ActionKind.RateHelp: RateHelp(player, action.Value); return true;
                case ActionKind.AnswerHelp: AnswerHelp(player, action.Text, action.Value == 1); return true;
                case ActionKind.NextStep: NextStep(player, action.Text); return true;
                case ActionKind.GiveCare: GiveCare(player, action.Text, action.Value); return true;
                case ActionKind.OfferPaint: OfferPaint(player, action.Text, action.Value); return true;
                case ActionKind.AskPaper: AskPaper(player, action.Text, action.Value); return true;
                case ActionKind.GiveFine: GiveFine(player, action.Text, action.Value); return true;
                case ActionKind.FriskPlayer: Frisk(player, action.Text); return true;
                case ActionKind.EscortPlayer: StartEscort(player, action.Text); return true;
                case ActionKind.AnswerAsked: AnswerAsked(player, action.Text, action.Value); return true;
                case ActionKind.SetWorking when action.Value == 1 && player.OnDuty != DutyKind.None:
                    player.Notify("Finis d'abord ton service.");
                    return true;
                default: return false;
            }
        }

        // ---------------------------------------------------------------- Bilan

        /// <summary>Le bilan du jour ; il repart de zéro à chaque journée de jeu.</summary>
        static DutyRecord RecordOf(Player player)
        {
            DutyRecord record = player.Account.Duty;
            int day = player.Account.World.Clock.Day;
            if (record.Day == day) return record;
            record.Day = day;
            record.Done = record.Paid = record.Earned = record.WrongFines = 0;
            return record;
        }

        /// <summary>Une intervention de plus dans son bilan, sans argent.</summary>
        void CountDone(Player player)
        {
            RecordOf(player).Done++;
            Save(player.Account);
            SendDuty(player);
        }

        static int SuspendedDaysOf(Player player) => Duty.Of(player.Account.World.Job) == DutyKind.Police ? Math.Max(0, RecordOf(player).SuspendedUntil - player.Account.World.Clock.Day) : 0;

        // ---------------------------------------------------------------- Prendre et finir son service

        /// <summary>Dans une rue de la ville, et non chez soi, dans un magasin ou en prison.</summary>
        static bool IsInStreet(Player player) => player.Instance != null && Abidjan.City.FindPlace(player.District.Commune.Id) != null;

        void SetDuty(Player player, bool isOn)
        {
            if (!isOn)
            {
                if (player.OnDuty == DutyKind.None) return;
                EndDuty(player, "Service terminé.");
                player.Account.World.StopWorkEarly(true);
                Save(player.Account);
                return;
            }
            if (player.OnDuty != DutyKind.None) return;
            World world = player.Account.World;
            DutyKind kind = Duty.Of(world.Job);
            int suspended = SuspendedDaysOf(player);
            string problem = kind == DutyKind.None ? "Ton métier ne se fait pas en service"
                : kind == DutyKind.Law && !world.Law.IsOpen ? "Ici, un avocat travaille au tribunal, pas en service"
                : !IsInStreet(player) ? "Sors d'abord dans la rue" : player.Car != null ? "Descends d'abord de voiture"
                : suspended > 0 ? $"Tu es suspendu encore {Days(suspended)} de jeu"
                : world.Law.Wanted > 0 || player.IsChased ? "La police te cherche : pas de service"
                : player.Help != null && player.Help.Step != HelpStep.Done ? "Quelqu'un vient déjà t'aider"
                : trips.Exists(trip => trip.Driver == player) ? "Termine d'abord ta course" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (player.IsWorking) SetWorking(player, false);
            player.OnDuty = kind;
            world.IsAtPost = true;
            RestBeforeCall(player);
            ShowToAll(player);
            SendDuty(player);
            player.Notify(kind == DutyKind.Law ? "Tu es en service. Les dossiers arrivent ; tu plaides à l'accueil d'un commissariat." : "Tu es en service. Reste dans la rue : les appels arrivent.");
        }

        void RestBeforeCall(Player player) => player.NextRescue = Now + dice.Next(MinRescuePause, MaxRescuePause + 1);

        void EndDuty(Player player, string reason)
        {
            if (player.OnDuty == DutyKind.None) return;
            if (player.Held != null) HandToPatrol(player);
            LeaveRescue(player);
            player.OnDuty = DutyKind.None;
            player.Account.World.IsAtPost = false;
            if (player.ServiceCar != null) PutAway(player.ServiceCar, "La voiture de service est rentrée.");
            if (player.Instance != null) ShowToAll(player);
            SendDuty(player);
            if (reason.Length > 0) player.Notify(reason);
        }

        /// <summary>Lâche l'appel proposé et l'intervention en cours : quelqu'un d'autre s'en charge.</summary>
        void LeaveRescue(Player player)
        {
            if (player.Proposed != null) Refuse(player);
            if (player.Rescue == null) return;
            if (player.Rescue.Step == HelpStep.Done) FreeWorker(player.Rescue);
            else Relay(player.Rescue, "Ton secours a dû partir.", "");
        }

        /// <summary>Il change de rue autrement qu'en voiture, ou rentre chez lui : tout ce qui se faisait face à face s'arrête.</summary>
        void DropDuties(Player player)
        {
            if (player.Held != null) HandToPatrol(player);
            Uncuff(player);
            // Un avocat change de rue pour aller au commissariat. S'il rentre chez lui, KeepDuty finit son service.
            if ((player.Rescue ?? player.Proposed)?.Duty != DutyKind.Law) LeaveRescue(player);
            // Sa voiture est déjà sur la dépanneuse : il peut partir.
            if (player.Help != null && player.Help.Step != HelpStep.Done && !player.Help.IsTowed)
                Close(player.Help, "", player.Help.Duty == DutyKind.Law ? $"{player.Account.Name} est sorti de prison. Intervention arrêtée." : $"{player.Account.Name} est parti. Intervention arrêtée.");
            DropQuestions(player);
            player.Body = BodyState.Standing;
        }

        /// <summary>Il quitte le jeu pour de bon. Les notes en attente tombent, et disparaître menotté compte comme une arrestation.</summary>
        void QuitDuties(Player player)
        {
            foreach (Rescue rescue in rescues.ToArray())
                if (rescue.Step == HelpStep.Done && (rescue.By == player || rescue.Client == player)) Settle(rescue, DefaultStars);
            if (player.Help != null && player.Help.IsTowed) Close(player.Help, "", $"{player.Account.Name} est parti. Intervention arrêtée.");
            if (player.Escort != null)
            {
                player.Escort.Notify($"{player.Account.Name} a disparu : c'est la prison à son retour.");
                Uncuff(player);
                player.Account.World.Law.Arrest("Tu as disparu pendant ton arrestation.");
            }
            EndDuty(player, "");
        }

        // ---------------------------------------------------------------- Voiture de service

        void TakeServiceCar(Player player, bool wantsIt)
        {
            Car car = player.ServiceCar;
            if (!wantsIt)
            {
                if (car == null) return;
                if (Math.Abs(car.State.Speed) > 0.5f) player.Notify("Attends que la voiture s'arrête.");
                else PutAway(car, "La voiture de service est rentrée.");
                SendDuty(player);
                return;
            }
            string problem = player.OnDuty == DutyKind.None ? "Prends d'abord ton service" : player.OnDuty == DutyKind.Law ? "Un avocat n'a pas de voiture de service" : player.OnDuty == DutyKind.Fire ? "Un pompier n'a pas de voiture de service" : !IsInStreet(player) ? "Sors d'abord dans la rue"
                : !player.Account.World.Garage.HasLicence ? "Il faut le permis pour conduire" : player.Car != null ? "Descends d'abord de voiture"
                : car != null && car.Instance == player.Instance ? "Ta voiture de service est déjà dans cette rue" : car != null && !car.IsEmpty ? "Un collègue roule avec"
                : player.OwnCar != null && !player.OwnCar.IsEmpty ? "Quelqu'un roule avec ta voiture. Reprends-la d'abord" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            // Une seule voiture dehors : elles portent toutes les deux l'identifiant du joueur.
            if (car != null) PutAway(car, "");
            if (player.OwnCar != null) PutAway(player.OwnCar, "");
            CarModel model = player.OnDuty == DutyKind.Police ? CarModel.Police : player.OnDuty == DutyKind.Repair ? CarModel.TowTruck : CarModel.Ambulance;
            car = new Car
            {
                Owner = player, IsService = true, Model = model, Instance = player.Instance, District = player.District, Riders = new Player[model.Seats],
                State = ParkingFor(player, model), Time = Now, HeardAt = Now
            };
            player.ServiceCar = car;
            player.CarEmptyAt = Now;
            player.Instance.Cars.Add(car);
            ShowCar(car);
            SendDuty(player);
            player.Notify(player.OnDuty == DutyKind.Police ? "Ta patrouille est garée tout près." : player.OnDuty == DutyKind.Repair ? "Ta dépanneuse est garée tout près." : "Ton ambulance est garée tout près.");
        }

        /// <summary>La sirène en route vers un appel ou avec quelqu'un à bord, et le gyrophare d'une dépanneuse chargée ; et une voiture oubliée rentre seule.</summary>
        void KeepServiceCar(Player player, long now)
        {
            Car car = player.ServiceCar;
            if (car == null) return;
            if (!car.IsEmpty) player.CarEmptyAt = now;
            else if (now - player.CarEmptyAt > AbandonedMilliseconds)
            {
                PutAway(car, "");
                player.Notify("Ta voiture de service est rentrée : personne n'y montait plus.");
                return;
            }
            bool isUrgent = car.Riders.Any(rider => rider != null && (rider.Escort != null || rider.Rescue != null && (rider.Rescue.Step == HelpStep.Going && car.Model != CarModel.TowTruck || rider.Rescue.Step == HelpStep.Driving)));
            byte color = isUrgent ? RemoteCar.SirenOn : RemoteCar.SirenOff;
            if (car.PilotColor == color) return;
            car.PilotColor = color;
            ShowCar(car);
        }

        // ---------------------------------------------------------------- Déroulement

        void TickDuties(long now)
        {
            if (now < nextDuties) return;
            nextDuties = now + DutyMilliseconds;
            foreach (Player player in players.Values.ToArray()) KeepDuty(player, now);
            foreach (Rescue rescue in rescues.ToArray())
                if (rescues.Contains(rescue)) TickRescue(rescue, now);
            foreach (Player player in players.Values)
            {
                if (player.SentDuty == null || player.OnDuty != DutyKind.None || Duty.Of(player.Account.World.Job) != (DutyKind)player.SentDuty[1]) SendDuty(player);
                if (player.SentHelp == null || player.Help != null || player.SentHelp[1] != 0) SendHelp(player);
            }
        }

        void KeepDuty(Player player, long now)
        {
            player.Offences.RemoveAll(offence => now - offence.At >= Duty.OffenceSeconds * 1000L);
            if (player.Question != null && now >= player.Question.Asked.Until) LetQuestionLapse(player);
            if (player.OnDuty == DutyKind.None) return;
            World world = player.Account.World;
            string over = Duty.Of(world.Job) != player.OnDuty ? "Tu as quitté ce métier : service terminé."
                : player.Instance == null || world.Law.IsJailed ? "Tu n'es plus dans la rue : service terminé."
                : world.Law.Wanted > 0 ? "La police te cherche : service terminé." : null;
            if (over != null)
            {
                EndDuty(player, over);
                return;
            }
            if (player.Held != null) KeepEscort(player, now);
            KeepServiceCar(player, now);
            if (now >= player.NextRescue && CanTakeCall(player)) CallGame(player);
        }

        /// <summary>Tout ce que le téléphone doit savoir en arrivant dans le jeu.</summary>
        void TellDuty(Player player)
        {
            player.SentDuty = player.SentHelp = null;
            SendDuty(player);
            SendHelp(player);
            if (player.Question != null) SendQuestion(player);
        }

        void SendDuty(Player player)
        {
            DutyRecord record = RecordOf(player);
            Rescue rescue = player.Rescue ?? player.Proposed;
            DutyKind kind = Duty.Of(player.Account.World.Job);
            var state = new DutyState { Kind = kind };
            if (kind != DutyKind.None)
                state = new DutyState
                {
                    Kind = kind, IsOn = player.OnDuty != DutyKind.None, HasCar = player.ServiceCar != null, SuspendedDays = (byte)Math.Min(byte.MaxValue, SuspendedDaysOf(player)),
                    Done = (byte)Math.Min(byte.MaxValue, record.Done), WrongFines = (byte)record.WrongFines, Earned = record.Earned, EscortId = player.Held?.Account.Id ?? "", Call = rescue == null ? null : Describe(rescue, player)
                };
            var packet = new PacketWriter(ServerMessage.Duty);
            state.Write(packet);
            player.SentDuty = SendIfNew(player, player.SentDuty, packet);
        }

        void SendHelp(Player player)
        {
            var packet = new PacketWriter(ServerMessage.Help);
            StatusOf(player.Help).Write(packet);
            player.SentHelp = SendIfNew(player, player.SentHelp, packet);
        }

        static byte[] SendIfNew(Player player, byte[] sent, PacketWriter packet)
        {
            byte[] data = packet.ToArray();
            if (sent != null && data.AsSpan().SequenceEqual(sent)) return sent;
            player.Connection?.Send(data);
            return data;
        }
    }
}
