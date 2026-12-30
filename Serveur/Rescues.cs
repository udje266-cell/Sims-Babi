using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Un appel à l'aide, de la demande à la note.</summary>
    public sealed class Rescue
    {
        public string Id;
        public HelpKind Kind;
        public DutyKind Duty => Core.Online.Duty.Of(Kind);

        /// <summary>Celui qui a besoin d'aide : un joueur, ou un personnage du jeu avec sa posture.</summary>
        public Player Client;
        public Npc Guest;
        public BodyState GuestBody;

        /// <summary>Où c'est. Street = la rue où le personnage du jeu est montré, ou null tant que personne n'y est.</summary>
        public District District;
        public Instance Street;
        public MapPoint Place;

        /// <summary>Celui qui y va, et celui qui l'a finie. Worker est vide pendant la recherche, ou quand le jeu s'en charge.</summary>
        public Player Worker, By;
        public readonly HashSet<string> Asked = new HashSet<string>();

        public HelpStep Step = HelpStep.Offered;

        /// <summary>Fin de l'étape en cours, de l'attente montrée au joueur, ou de la note.</summary>
        public long Until;

        /// <summary>Un geste est en train de se faire, jusqu'à Until ; puis l'heure où l'on n'attend plus celui qui ne fait rien.</summary>
        public bool IsBusy;
        public long Deadline, AcceptedAt, ArrivedAt;

        public Case Case;
        public bool IsExamined, IsPaid, IsSettled;

        /// <summary>Le client n'a pas encore répondu pour le prix du soin.</summary>
        public bool IsAsking;
        public int Errors;

        /// <summary>L'ambulance du joueur, et la sortie de la commune où elle va ; HasGameAmbulance : celle du jeu a emmené le malade.</summary>
        public Car Ambulance;
        public MapPoint Exit;
        public bool HasGameAmbulance;

        /// <summary>Le jeu s'en charge, avec ce secours une fois arrivé.</summary>
        public bool IsGame;
        public Npc Helper;

        public string ClientName => Client != null ? Client.Account.Name : Guest.Name;
    }

    /// <summary>Les appels à l'aide : aux joueurs en service les plus proches, puis au jeu. Personne ne s'aggrave jamais par la faute d'un autre.</summary>
    public sealed partial class GameServer
    {
        const int MaxRescuers = 3, FarRescueSteps = 1, DefaultStars = 4, MaxStars = 5;
        const int StageMilliseconds = 5000, SlowCareMilliseconds = 9000, HelperMilliseconds = 15000, DriveMilliseconds = 240000, DoneMilliseconds = 3000, LateRescueMilliseconds = 120000;
        const float AmbulanceMeters = 9f, ExitMeters = 8f, LyingMeters = 1f;

        /// <summary>En dessous, on peut appeler pour la faim ou un malaise ; puis l'énergie rendue par le soin.</summary>
        const float HungryNeed = 15f, FaintNeed = 15f, CaredEnergy = 30f;

        /// <summary>Part de la prime quand l'ambulance du jeu emmène le malade.</summary>
        const int NoAmbulancePercent = 80;

        readonly List<Rescue> rescues = new List<Rescue>();

        /// <summary>Interventions déjà finies ensemble dans la journée de jeu, par paire.</summary>
        readonly Dictionary<string, int> rescuePairs = new Dictionary<string, int>();
        int lastRescue, rescuePairsDay;

        // ---------------------------------------------------------------- Appeler

        void CallHelp(Player player, int number, string id)
        {
            if (number < 0 || number > (int)HelpKind.Hunger) return;
            var kind = (HelpKind)number;
            World world = player.Account.World;
            bool isHealth = Duty.Of(kind) == DutyKind.Health;
            // On peut rappeler sans avoir noté le secours d'avant.
            if (player.Help != null && player.Help.Step == HelpStep.Done) Settle(player.Help, DefaultStars);
            Player suspect = kind == HelpKind.Suspect && world.Law.IsOpen ? SeenSuspect(player, id) : null;
            string problem = !IsInStreet(player) ? "Sors d'abord dans la rue" : player.Car != null ? "Descends d'abord de voiture"
                : player.IsChased ? "Pas maintenant : la police te suit" : player.Help != null ? "Tu as déjà appelé" : player.Rescue != null || player.Held != null ? "Termine d'abord ton intervention"
                : kind == HelpKind.Suspect && !world.Law.IsOpen ? "Pas dans cette ville" : kind == HelpKind.Suspect && suspect == null ? "Tu ne vois personne de recherché ici"
                : kind == HelpKind.Hunger && world.Player.Needs[NeedType.Hunger] >= HungryNeed ? "Tu n'as pas si faim que ça : mange quelque chose"
                : kind == HelpKind.Faint && world.Player.Needs[NeedType.Energy] >= FaintNeed ? "Tu tiens encore debout : va te reposer"
                : isHealth && world.Funds < Duty.CareFee ? $"Un soin coûte {Francs.Of(Duty.CareFee)}"
                : Now < player.NextCall ? "Attends une minute entre deux appels" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            // Les policiers du jeu qui sont dans la rue viennent aussi, comme avant.
            if (suspect != null) CallPolice(player, suspect.Account.Id);
            player.NextCall = Now + CallPauseMilliseconds;
            if (player.Proposed != null) Refuse(player);
            if (isHealth)
            {
                player.Boarding = null;
                player.Seat = RemotePlayer.NoSeat;
                player.Dish = player.Doing = 0;
                player.Walk = Walk.Standing(PlaceOf(player.Walk), Now);
                SetBody(player, BodyState.Lying);
            }
            var rescue = new Rescue
            {
                Id = $"appel-{++lastRescue}", Kind = kind, Client = player, District = player.District, Place = PlaceOf(player.Walk), Case = isHealth ? CaseFor(kind) : null, Until = Now + Duty.OfferSeconds * 1000
            };
            player.Help = rescue;
            rescues.Add(rescue);
            Offer(rescue);
            SendHelp(player);
            if (suspect == null) player.Notify(isHealth ? "Appel envoyé. Reste allongé, les secours arrivent." : "Appel envoyé. Reste dans la rue, la police arrive.");
        }

        /// <summary>Le joueur recherché que l'on désigne, ou le plus proche que l'on voit.</summary>
        Player SeenSuspect(Player player, string id) => player.Instance?.Players.Where(other => other != player && other.ShownWanted > 0 && other.Escort == null && CanSee(player, other) && (id.Length == 0 || other.Account.Id == id))
            .OrderBy(other => DistanceBetween(player.Walk, other.Walk)).FirstOrDefault();

        /// <summary>Un joueur se soigne toujours sur place : jamais un cas qui demande l'hôpital.</summary>
        Case CaseFor(HelpKind kind) => Case.Find(kind == HelpKind.Hunger ? "faim" : kind == HelpKind.Faint ? "chaleur" : dice.Next(2) == 0 ? "cheville" : "coupure");

        void CancelHelp(Player player)
        {
            if (player.Help == null || player.Help.Step == HelpStep.Done) return;
            Close(player.Help, "Appel annulé.", $"{player.Account.Name} a annulé son appel.");
        }

        /// <summary>Un malade couché peut se relever tant que personne n'est arrivé : son appel s'annule. Menotté, on ne bouge plus seul.</summary>
        bool MayMove(Player player)
        {
            if (player.Escort != null) return false;
            if (player.Body != BodyState.Lying || player.Help == null) return true;
            if (StatusOf(player.Help).Phase == HelpPhase.Here) return false;
            Close(player.Help, "Tu te relèves : appel annulé.", $"{player.Account.Name} s'est relevé. Appel annulé.");
            return true;
        }

        bool MayAct(Player player, ActionKind kind)
        {
            if (kind == ActionKind.MakeGesture || (kind == ActionKind.Sit || kind == ActionKind.Board) && !MayMove(player))
            {
                player.Notify("Reste allongé, ou annule ton appel.");
                return false;
            }
            return true;
        }

        void SetBody(Player player, BodyState body)
        {
            if (player.Body == body) return;
            player.Body = body;
            if (player.Instance != null) ShowToAll(player);
        }

        // ---------------------------------------------------------------- Proposer

        /// <summary>Prêt à recevoir un appel : en service, dans la rue, et les mains libres.</summary>
        static bool CanTakeCall(Player player) => player.OnDuty != DutyKind.None && player.IsConnected && player.Rescue == null && player.Proposed == null && player.Held == null && player.Help == null && !player.IsChased && IsInStreet(player);

        /// <summary>Communes à traverser pour y aller, ou -1 si c'est trop loin pour lui.</summary>
        static int StepsTo(Player player, Rescue rescue)
        {
            if (player.District == rescue.District) return player.Instance == rescue.Client?.Instance || rescue.Client == null || rescue.Client.Instance.Players.Count < District.CapacityForFriends ? 0 : -1;
            if (player.District.Area != null || rescue.District.Area != null || player.ServiceCar == null || player.ServiceCar.Instance != player.Instance) return -1;
            int steps = Roads.Between(player.District.Commune.Id, rescue.District.Commune.Id).Count;
            return steps <= FarRescueSteps ? steps : -1;
        }

        /// <summary>Propose l'appel d'un joueur à ceux qui sont les plus près. Il passe avant celui d'un personnage du jeu.</summary>
        void Offer(Rescue rescue)
        {
            int open = MaxRescuers - players.Values.Count(player => player.Proposed == rescue);
            if (open <= 0) return;
            foreach (Player worker in players.Values.Where(player => player != rescue.Client && player.OnDuty == rescue.Duty && !rescue.Asked.Contains(player.Account.Id)
                && (player.Proposed?.Guest != null ? player.IsConnected && player.Help == null && IsInStreet(player) : CanTakeCall(player)) && CanSee(player, rescue.Client) && StepsTo(player, rescue) >= 0)
                .OrderBy(player => StepsTo(player, rescue)).ThenBy(player => StreetMap.Distance(PlaceOf(player.Walk), rescue.Place)).Take(open).ToArray())
            {
                if (worker.Proposed != null) Remove(worker.Proposed);
                Propose(rescue, worker);
            }
        }

        void Propose(Rescue rescue, Player worker)
        {
            rescue.Asked.Add(worker.Account.Id);
            worker.Proposed = rescue;
            SendDuty(worker);
        }

        /// <summary>Un personnage du jeu appelle un joueur en service qui n'a rien à faire.</summary>
        void CallGame(Player worker)
        {
            string here = worker.District.Commune.Id;
            District district = worker.District;
            if (district.Area == null && worker.ServiceCar != null && worker.ServiceCar.Instance == worker.Instance && dice.Next(3) == 0)
            {
                string[] near = Roads.Of(here).Exits.Where(exit => exit.IsOnRoad && Abidjan.City.Find(exit.To) != null).Select(exit => exit.To).Distinct().ToArray();
                if (near.Length > 0) district = DistrictOf(near[dice.Next(near.Length)]);
            }
            Npc guest = NewNpc(CurbSpot(district.Commune.Id, district == worker.District ? PlaceOf(worker.Walk) : StreetMap.Of(district.Commune.Id).Spawn));
            Case found = worker.OnDuty == DutyKind.Health ? Case.All[dice.Next(Case.All.Count)] : null;
            var rescue = new Rescue
            {
                Id = $"appel-{++lastRescue}", Guest = guest, District = district, Place = PlaceOf(guest.Walk), Case = found, GuestBody = found != null ? BodyState.Lying : BodyState.Standing,
                Kind = found == null ? (HelpKind)dice.Next((int)HelpKind.Suspect) : found.Id == "faim" ? HelpKind.Hunger : found.Id == "chaleur" || found.Id == "malaise" ? HelpKind.Faint : HelpKind.Fall,
                Until = Now + Duty.OfferSeconds * 1000
            };
            rescues.Add(rescue);
            Propose(rescue, worker);
        }

        /// <summary>Un trottoir au hasard, où l'on vient à pied.</summary>
        MapPoint CurbSpot(string communeId, MapPoint away)
        {
            Roads roads = Roads.Of(communeId);
            StreetMap street = StreetMap.Of(communeId);
            MapPoint place = street.Spawn;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                place = roads.StepOut(roads.AnySpot(dice, away, FarStartMeters), 1);
                if (street.GroundAt(place.X, place.Y) != Ground.Tarmac) break;
            }
            return place;
        }

        void Refuse(Player player)
        {
            Rescue rescue = player.Proposed;
            player.Proposed = null;
            RestBeforeCall(player);
            if (rescue.Guest != null) Remove(rescue);
            SendDuty(player);
        }

        void AnswerHelp(Player player, string id, bool isYes)
        {
            Rescue rescue = player.Proposed;
            if (rescue == null || rescue.Id != id)
            {
                if (player.Rescue?.Id == id)
                {
                    if (isYes || player.Rescue.Step == HelpStep.Done) return;
                    Relay(player.Rescue, $"{player.Account.Name} ne peut plus venir. Un autre arrive.", "Intervention laissée. Pas de prime.");
                }
                else if (isYes) player.Notify("Trop tard, l'appel est pris.");
                return;
            }
            if (!isYes)
            {
                Refuse(player);
                return;
            }
            if (rescue.Client != null && !CanSee(player, rescue.Client) || StepsTo(player, rescue) < 0)
            {
                Refuse(player);
                player.Notify("Cet appel est trop loin maintenant.");
                return;
            }
            foreach (Player other in players.Values)
                if (other.Proposed == rescue)
                {
                    other.Proposed = null;
                    SendDuty(other);
                }
            JoinStreetOf(player, rescue);
            player.Rescue = rescue;
            rescue.Worker = rescue.By = player;
            rescue.Step = HelpStep.Going;
            rescue.AcceptedAt = Now;
            rescue.Until = rescue.Deadline = Now + Duty.ArriveSeconds * 1000;
            rescue.Client?.Notify($"{player.Account.Name} arrive.");
            KeepGuest(rescue);
            ShowProgress(rescue);
        }

        /// <summary>La même rue peut exister en plusieurs exemplaires : celui qui répond passe dans celui du client.</summary>
        void JoinStreetOf(Player player, Rescue rescue)
        {
            Instance street = rescue.Client?.Instance;
            if (street == null || player.Instance == street || player.District != rescue.District) return;
            if (player.Car != null)
            {
                if (player.Car.Driver == player) MoveCar(player.Car, player.District.Commune.Id, player.Car.State, player.District.Block, street);
                return;
            }
            District district = player.District;
            MapPoint place = PlaceOf(player.Walk);
            Leave(player);
            Enter(player, district, street, place);
            SendPlace(player);
        }

        /// <summary>L'exemplaire de rue où l'un des passagers est attendu, ou null.</summary>
        static Instance MeetingStreet(Car car, Player[] riders)
        {
            foreach (Player rider in riders)
                if (rider.Rescue?.Client is { Instance: { } street } client && client.District == car.District && street.Players.Count + riders.Length <= District.CapacityForFriends) return street;
            return null;
        }

        // ---------------------------------------------------------------- Intervenir

        bool IsBeside(Player worker, Rescue rescue)
        {
            Instance street = rescue.Client != null ? rescue.Client.Instance : rescue.Street;
            return worker.Instance != null && worker.Instance == street && StreetMap.Distance(PlaceOf(worker.Walk), rescue.Place) <= Duty.ReachMeters;
        }

        /// <summary>Peut agir tout de suite sur son intervention ; sinon le jeu lui dit pourquoi.</summary>
        bool CanWorkOn(Player player, Rescue rescue)
        {
            if (rescue.IsBusy || rescue.Step == HelpStep.Done || rescue.Step == HelpStep.Driving || rescue.Client != null && !CanSee(player, rescue.Client)) return false;
            string problem = player.Car != null ? "Descends d'abord de voiture." : !IsBeside(player, rescue) ? "Approche-toi d'abord." : rescue.IsAsking ? $"{rescue.ClientName} doit d'abord accepter le prix du soin." : null;
            if (problem == null) return true;
            player.Notify(problem);
            return false;
        }

        void NextStep(Player player, string id)
        {
            Rescue rescue = player.Rescue;
            if (rescue == null || rescue.Id != id || !CanWorkOn(player, rescue)) return;
            switch (rescue.Step)
            {
                case HelpStep.Going:
                    if (rescue.ArrivedAt == 0)
                    {
                        rescue.ArrivedAt = Now;
                        rescue.Client?.Notify($"{player.Account.Name} est là.");
                    }
                    Work(rescue, rescue.Duty == DutyKind.Police ? HelpStep.Talking : HelpStep.Examining, StageMilliseconds);
                    break;
                case HelpStep.Caring when !Duty.CanCare(player.Account.World.Job?.Id):
                    player.Notify("Un collègue donne le soin.");
                    Work(rescue, HelpStep.Caring, SlowCareMilliseconds);
                    break;
                case HelpStep.Caring: player.Notify("Choisis un soin."); break;
                case HelpStep.Carrying: Carry(player, rescue); break;
            }
        }

        void Work(Rescue rescue, HelpStep step, int milliseconds)
        {
            rescue.Step = step;
            rescue.IsBusy = true;
            rescue.Until = Now + milliseconds;
            ShowProgress(rescue);
        }

        /// <summary>L'étape attend un geste de celui qui intervient.</summary>
        void Await(Rescue rescue, HelpStep step)
        {
            rescue.Step = step;
            rescue.IsBusy = false;
            rescue.Deadline = Now + Duty.ArriveSeconds * 1000;
            rescue.Until = step == HelpStep.Going ? rescue.Deadline : 0;
            ShowProgress(rescue);
        }

        void ShowProgress(Rescue rescue)
        {
            if (rescue.Worker != null) SendDuty(rescue.Worker);
            if (rescue.Client != null) SendHelp(rescue.Client);
        }

        void GiveCare(Player player, string id, int choice)
        {
            Rescue rescue = player.Rescue;
            if (rescue == null || rescue.Id != id || rescue.Step != HelpStep.Caring || !CanWorkOn(player, rescue)) return;
            if (!Duty.CanCare(player.Account.World.Job?.Id))
            {
                NextStep(player, id);
                return;
            }
            if (choice < 0 || choice >= rescue.Case.Cares.Length) return;
            if (choice == rescue.Case.Right)
            {
                Work(rescue, HelpStep.Caring, StageMilliseconds);
                return;
            }
            // Un mauvais soin ne fait jamais de mal : il fait seulement perdre du temps et des étoiles.
            rescue.Errors++;
            rescue.Deadline = Now + Duty.ArriveSeconds * 1000;
            player.Notify("Ce n'est pas le bon soin. Regarde encore les signes.");
        }

        /// <summary>Sur le brancard, puis dans son ambulance si elle est tout près ; sinon celle du jeu vient.</summary>
        void Carry(Player player, Rescue rescue)
        {
            Car car = player.ServiceCar;
            bool isHere = car != null && car.Instance == player.Instance;
            if (isHere && (StreetMap.Distance(car.State.Place, rescue.Place) > AmbulanceMeters || Math.Abs(car.State.Speed) > 0.5f))
            {
                player.Notify("Gare ton ambulance tout près, ou rends-la : une ambulance du jeu viendra.");
                return;
            }
            if (isHere && FreeSeat(car) < 0)
            {
                player.Notify("Il n'y a plus de place dans l'ambulance.");
                return;
            }
            rescue.Ambulance = isHere ? car : null;
            rescue.GuestBody = BodyState.OnStretcher;
            ShowGuest(rescue);
            Work(rescue, HelpStep.Carrying, StageMilliseconds);
        }

        /// <summary>Le geste est fini.</summary>
        void EndStage(Rescue rescue)
        {
            Player worker = rescue.Worker;
            if (!IsBeside(worker, rescue) || worker.Car != null)
            {
                worker.Notify("Tu t'es éloigné : recommence cette étape.");
                Await(rescue, rescue.Step == HelpStep.Talking || rescue.Step == HelpStep.Examining ? HelpStep.Going : rescue.Step);
                return;
            }
            switch (rescue.Step)
            {
                case HelpStep.Talking: Complete(rescue); break;
                case HelpStep.Examining:
                    rescue.IsExamined = true;
                    Await(rescue, HelpStep.Caring);
                    if (rescue.Client != null && !rescue.IsPaid) AskCare(rescue, worker.Account.Id, worker.Account.Name);
                    break;
                case HelpStep.Caring:
                    if (rescue.Client != null) Heal(rescue);
                    else if (rescue.Case.NeedsHospital)
                    {
                        Await(rescue, HelpStep.Carrying);
                        break;
                    }
                    Complete(rescue);
                    break;
                case HelpStep.Carrying: Load(rescue); break;
            }
        }

        void Load(Rescue rescue)
        {
            Car car = rescue.Ambulance;
            RoadExit exit = car == null ? null : Roads.Of(car.District.Commune.Id).ExitTo(null, car.State.Place);
            if (exit == null)
            {
                rescue.HasGameAmbulance = true;
                Complete(rescue);
                RemoveNpc(rescue.Street, rescue.Guest);
                return;
            }
            int seat = FreeSeat(car);
            if (car.Instance != rescue.Street || !rescue.Street.Cars.Contains(car) || seat < 0 || StreetMap.Distance(car.State.Place, rescue.Place) > AmbulanceMeters)
            {
                rescue.Worker.Notify("L'ambulance n'est plus là : recommence.");
                Await(rescue, HelpStep.Carrying);
                return;
            }
            rescue.Guest.Car = car;
            rescue.Guest.Seat = (byte)seat;
            ShowGuest(rescue);
            rescue.Exit = exit.Place;
            Await(rescue, HelpStep.Driving);
            rescue.Until = rescue.Deadline = Now + DriveMilliseconds;
            SendDuty(rescue.Worker);
            rescue.Worker.Notify("Le malade est à bord. Conduis jusqu'à la sortie de la commune.");
        }

        /// <summary>L'ambulance sort de la commune : l'hôpital prend le malade, et l'intervention est finie si celui qui s'en occupe est à bord.</summary>
        void ReachExit(Car car)
        {
            foreach (Rescue rescue in rescues.ToArray())
            {
                if (rescue.Step != HelpStep.Driving || rescue.Guest.Car != car) continue;
                if (rescue.Worker.Car == car) Arrive(rescue);
                else Relay(rescue, "", "L'ambulance est partie sans toi. Pas de prime.");
            }
        }

        void Arrive(Rescue rescue)
        {
            RemoveNpc(rescue.Guest.Car.Instance, rescue.Guest);
            rescue.Guest.Car = null;
            Complete(rescue);
        }

        // ---------------------------------------------------------------- Le prix du soin

        void AskCare(Rescue rescue, string fromId, string fromName)
        {
            rescue.IsAsking = true;
            rescue.Until = Now + AnswerPaperMilliseconds;
            Ask(rescue.Client, new Question { Rescue = rescue, Asked = new Asked { Kind = AskKind.Care, FromId = fromId, FromName = fromName, Value = Duty.CareFee, Until = rescue.Until } });
            ShowProgress(rescue);
        }

        /// <summary>Le malade paie le jeu, jamais le soignant. S'il refuse, rien n'est pris et personne n'a de mauvaise note.</summary>
        void AnswerCare(Rescue rescue, bool isYes, string refusal)
        {
            if (!rescues.Contains(rescue) || !rescue.IsAsking) return;
            rescue.IsAsking = false;
            Player client = rescue.Client;
            if (!isYes || !client.Account.World.TryPay(Duty.CareFee, "Soin sur place"))
            {
                Close(rescue, isYes ? "Tu n'as plus de quoi payer. Les soins s'arrêtent, rien n'est pris." : refusal, $"{client.Account.Name} n'a pas pris le soin. Ta note ne baisse pas.");
                return;
            }
            rescue.IsPaid = true;
            Save(client.Account);
            SendLife(client);
            client.Notify($"Soin payé : {Francs.Of(Duty.CareFee)}.");
            if (rescue.IsGame)
            {
                rescue.Until = Now + StageMilliseconds;
                ShowProgress(rescue);
            }
            else Await(rescue, HelpStep.Caring);
        }

        /// <summary>Le soin fait son effet.</summary>
        void Heal(Rescue rescue)
        {
            World world = rescue.Client.Account.World;
            if (rescue.Kind == HelpKind.Hunger) world.Hospital.FeedOnSpot();
            else if (rescue.Kind == HelpKind.Faint) world.Player.Needs[NeedType.Energy] = Math.Max(world.Player.Needs[NeedType.Energy], CaredEnergy);
            rescue.IsPaid = false;
            Save(rescue.Client.Account);
            SendLife(rescue.Client);
        }

        // ---------------------------------------------------------------- Finir

        /// <summary>Terminée. Un joueur a une minute pour noter ; un personnage du jeu note tout de suite.</summary>
        void Complete(Rescue rescue)
        {
            rescue.Step = HelpStep.Done;
            rescue.IsBusy = false;
            rescue.Until = Now + DoneMilliseconds;
            CountDone(rescue.Worker);
            if (rescue.Guest != null)
            {
                rescue.GuestBody = BodyState.Standing;
                if (rescue.Guest.Car == null && !rescue.HasGameAmbulance) ShowGuest(rescue);
                bool isLate = rescue.ArrivedAt - rescue.AcceptedAt > LateRescueMilliseconds;
                Settle(rescue, Math.Max(1, MaxStars - rescue.Errors - (isLate ? 1 : 0)));
                return;
            }
            rescue.Deadline = Now + RateMilliseconds;
            SetBody(rescue.Client, BodyState.Standing);
            rescue.Client.Notify($"C'est fini. Note {rescue.Worker.Account.Name}.");
            ShowProgress(rescue);
        }

        void RateHelp(Player player, int stars)
        {
            if (player.Help == null || player.Help.Step != HelpStep.Done || stars < 1 || stars > MaxStars) return;
            Settle(player.Help, stars);
            player.Notify("Merci pour ta note.");
        }

        /// <summary>La note est là : la prime part, une seule fois.</summary>
        void Settle(Rescue rescue, int stars)
        {
            if (rescue.IsSettled) return;
            rescue.IsSettled = true;
            if (rescue.Client != null)
            {
                rescue.Client.Help = null;
                SendHelp(rescue.Client);
            }
            PayBonus(rescue, stars);
            if (rescue.Worker == null) Remove(rescue);
        }

        void PayBonus(Rescue rescue, int stars)
        {
            Player worker = rescue.By;
            World world = worker.Account.World;
            if (world == null || !players.ContainsValue(worker)) return;
            DutyRecord record = RecordOf(worker);
            int amount = Duty.Bonus / 10 * (9 + (Duty.Of(world.Job) == rescue.Duty ? worker.Account.World.JobLevel : 1));
            if (rescue.HasGameAmbulance) amount = amount * NoAmbulancePercent / 100;
            if (rescue.Client != null)
            {
                if (rescuePairsDay != world.Clock.Day) rescuePairs.Clear();
                rescuePairsDay = world.Clock.Day;
                // Dans un sens ou dans l'autre, c'est la même paire.
                string one = worker.Account.Id, two = rescue.Client.Account.Id, pair = string.CompareOrdinal(one, two) < 0 ? one + two : two + one;
                rescuePairs.TryGetValue(pair, out int done);
                rescuePairs[pair] = done + 1;
                amount >>= Math.Min(done, 8);
            }
            string note = $"{rescue.ClientName} : {stars} étoile{(stars > 1 ? "s" : "")}.";
            if (stars < Duty.MinStars) worker.Notify($"{note} Pas de prime cette fois.");
            else if (record.Paid >= Duty.MaxPaidPerDay) worker.Notify($"{note} Tu as déjà touché tes {Duty.MaxPaidPerDay} primes du jour.");
            else
            {
                record.Paid++;
                record.Earned += amount;
                world.EarnRide(amount, world.Wave.GetsSalary, "Prime de service");
                worker.Notify($"{note} Prime : {Francs.Of(amount)}.");
            }
            Save(worker.Account);
            SendLife(worker);
            SendDuty(worker);
        }

        /// <summary>Celui qui s'en occupait est libre.</summary>
        void FreeWorker(Rescue rescue)
        {
            Player worker = rescue.Worker;
            rescue.Worker = null;
            if (worker != null)
            {
                worker.Rescue = null;
                RestBeforeCall(worker);
                SendDuty(worker);
            }
            if (rescue.IsSettled) Remove(rescue);
        }

        /// <summary>Celui qui y allait ne peut plus : le jeu prend le relais auprès d'un joueur. Un soin déjà payé ne se paie pas deux fois.</summary>
        void Relay(Rescue rescue, string toClient, string toWorker)
        {
            Player worker = rescue.Worker;
            FreeWorker(rescue);
            if (toWorker.Length > 0) worker?.Notify(toWorker);
            if (rescue.Guest != null)
            {
                Remove(rescue);
                return;
            }
            if (toClient.Length > 0) rescue.Client.Notify(toClient);
            SendGame(rescue);
        }

        /// <summary>Personne n'a pu venir : un secours du jeu arrive bientôt.</summary>
        void SendGame(Rescue rescue)
        {
            foreach (Player player in players.Values)
                if (player.Proposed == rescue)
                {
                    player.Proposed = null;
                    SendDuty(player);
                }
            if (rescue.Client.Question?.Rescue == rescue) rescue.Client.Question = null;
            rescue.IsGame = true;
            rescue.IsBusy = rescue.IsAsking = false;
            rescue.Step = HelpStep.Going;
            rescue.Until = Now + HelperMilliseconds;
            SendHelp(rescue.Client);
        }

        /// <summary>Arrêt sans note ni prime. Un soin déjà payé fait quand même son effet.</summary>
        void Close(Rescue rescue, string toClient, string toWorker)
        {
            if (!rescues.Contains(rescue)) return;
            Player client = rescue.Client, worker = rescue.Worker;
            if (rescue.IsPaid) Heal(rescue);
            Remove(rescue);
            if (toWorker.Length > 0) worker?.Notify(toWorker);
            if (client == null) return;
            SetBody(client, BodyState.Standing);
            if (toClient.Length > 0) client.Notify(toClient);
        }

        /// <summary>Oublie l'appel, et tout ce qui s'y rattache.</summary>
        void Remove(Rescue rescue)
        {
            if (!rescues.Remove(rescue)) return;
            foreach (Player player in players.Values)
                if (player.Proposed == rescue)
                {
                    player.Proposed = null;
                    RestBeforeCall(player);
                    SendDuty(player);
                }
            if (rescue.Worker != null) FreeWorker(rescue);
            // À bord d'une ambulance, il a pu changer de rue avec elle.
            if (rescue.Guest != null) RemoveNpc(rescue.Guest.Car?.Instance ?? rescue.Street, rescue.Guest);
            if (rescue.Client == null) return;
            if (rescue.Helper != null) RemoveNpc(rescue.Street, rescue.Helper);
            if (rescue.Client.Question?.Rescue == rescue) rescue.Client.Question = null;
            if (rescue.Client.Help != rescue) return;
            rescue.Client.Help = null;
            SendHelp(rescue.Client);
        }

        // ---------------------------------------------------------------- Déroulement

        void TickRescue(Rescue rescue, long now)
        {
            if (rescue.Step == HelpStep.Done)
            {
                if (!rescue.IsSettled && now >= rescue.Deadline) Settle(rescue, DefaultStars);
                if (rescue.Worker != null && now >= rescue.Until) FreeWorker(rescue);
                return;
            }
            Player client = rescue.Client, worker = rescue.Worker;
            if (client != null)
            {
                if (!client.IsConnected && now - client.LostAt > LostMilliseconds)
                {
                    Close(rescue, "", $"{client.Account.Name} a perdu le réseau. Intervention arrêtée.");
                    return;
                }
                MapPoint place = PlaceOf(client.Walk);
                if (client.Instance == null || client.District != rescue.District || rescue.Duty == DutyKind.Health && StreetMap.Distance(place, rescue.Place) > LyingMeters)
                {
                    Close(rescue, "Tu es parti : appel annulé.", $"{client.Account.Name} est parti. Intervention arrêtée.");
                    return;
                }
                rescue.Place = place;
            }
            if (worker != null)
            {
                KeepGuest(rescue);
                bool hasLeft = rescue.Step != HelpStep.Going && worker.District != rescue.District;
                string why = !worker.IsConnected && now - worker.LostAt > LostMilliseconds ? "Ton secours a perdu le réseau. Un autre arrive." : client != null && !CanSee(worker, client) ? "Un autre secours arrive."
                    : hasLeft ? "Ton secours est parti. Un autre arrive." : !rescue.IsBusy && !rescue.IsAsking && now >= rescue.Deadline ? "Ton secours tarde trop. Un autre arrive." : null;
                if (why != null) Relay(rescue, why, "Intervention passée à un collègue. Pas de prime.");
                else if (rescue.Step == HelpStep.Driving) TickDriving(rescue);
                else if (rescue.IsBusy && now >= rescue.Until) EndStage(rescue);
            }
            else if (rescue.IsGame) TickGame(rescue, now);
            else if (now < rescue.Until)
            {
                if (client != null) Offer(rescue);
            }
            else if (client == null) Remove(rescue);
            else if (rescue.Kind == HelpKind.Suspect) Close(rescue, "La police du jeu s'en occupe.", "");
            else SendGame(rescue);
        }

        void TickDriving(Rescue rescue)
        {
            Car car = rescue.Guest.Car;
            if (!car.Instance.Cars.Contains(car) || !car.Instance.Npcs.Contains(rescue.Guest)) Relay(rescue, "", "Ton ambulance est rentrée : le malade part avec une autre. Pas de prime.");
            else if (rescue.Worker.Car == car && StreetMap.Distance(car.State.Place, rescue.Exit) <= ExitMeters) Arrive(rescue);
        }

        /// <summary>Le secours du jeu : il arrive, demande le même prix, soigne et repart. Il ne se note pas.</summary>
        void TickGame(Rescue rescue, long now)
        {
            if (rescue.IsAsking || now < rescue.Until) return;
            if (rescue.Duty == DutyKind.Police)
            {
                Close(rescue, "Un agent est passé : c'est réglé.", "");
                return;
            }
            if (rescue.Helper == null)
            {
                rescue.Helper = NewNpc(BesideOf(rescue));
                rescue.Street = rescue.Client.Instance;
                AddNpc(rescue.Street, rescue.Helper);
                SendAll(rescue.Street, HereHelper(rescue));
                if (rescue.IsPaid)
                {
                    rescue.Until = now + StageMilliseconds;
                    SendHelp(rescue.Client);
                }
                else AskCare(rescue, rescue.Helper.Id, rescue.Helper.Name);
                return;
            }
            Close(rescue, "Te voilà soigné. Prends soin de toi.", "");
        }

        /// <summary>Une place libre à un mètre du malade.</summary>
        MapPoint BesideOf(Rescue rescue)
        {
            StreetMap street = StreetMap.Of(rescue.District.Commune.Id);
            foreach ((float x, float y) in new[] { (1f, 0f), (-1f, 0f), (0f, 1f), (0f, -1f) })
            {
                var place = new MapPoint(rescue.Place.X + x, rescue.Place.Y + y);
                if (street.IsFree(place)) return place;
            }
            return rescue.Place;
        }

        // ---------------------------------------------------------------- Vers les téléphones

        /// <summary>Le personnage du jeu n'apparaît que dans la rue de celui qui s'en occupe.</summary>
        void KeepGuest(Rescue rescue)
        {
            if (rescue.Guest == null || rescue.Worker == null || rescue.Step == HelpStep.Done) return;
            Instance street = rescue.Worker.District == rescue.District ? rescue.Worker.Instance : null;
            if (street == rescue.Street) return;
            RemoveNpc(rescue.Street, rescue.Guest);
            rescue.Street = street;
            if (street == null) return;
            AddNpc(street, rescue.Guest);
            ShowGuest(rescue);
        }

        /// <summary>Envoyé après la fiche ordinaire d'un personnage du jeu, qui ne dit rien de sa posture.</summary>
        static void ShowGuest(Rescue rescue)
        {
            if (rescue.Street != null) SendAll(rescue.Street, HereGuest(rescue));
        }

        static PacketWriter HereGuest(Rescue rescue) => new PacketWriter(ServerMessage.PlayerHere).Add(new RemotePlayer
        {
            Id = rescue.Guest.Id, Name = rescue.Guest.Name, Look = rescue.Guest.Look, Walk = rescue.Guest.Walk, CarId = rescue.Guest.Car?.Id ?? "", CarSeat = rescue.Guest.Seat, Body = rescue.GuestBody
        });

        static PacketWriter HereHelper(Rescue rescue) => new PacketWriter(ServerMessage.PlayerHere).Add(new RemotePlayer
        {
            Id = rescue.Helper.Id, Name = rescue.Helper.Name, Look = rescue.Helper.Look, Walk = rescue.Helper.Walk, OnDuty = rescue.Duty
        });

        /// <summary>À celui qui arrive dans une rue : les malades couchés et les secours du jeu.</summary>
        void SendGuests(Player player)
        {
            foreach (Rescue rescue in rescues)
            {
                if (rescue.Street != player.Instance) continue;
                if (rescue.Guest != null && rescue.Street.Npcs.Contains(rescue.Guest)) player.Send(HereGuest(rescue));
                if (rescue.Helper != null && rescue.Street.Npcs.Contains(rescue.Helper)) player.Send(HereHelper(rescue));
            }
        }

        static HelpCall Describe(Rescue rescue) => new HelpCall
        {
            Id = rescue.Id, ClientId = rescue.Client?.Account.Id ?? rescue.Guest.Id, ClientName = rescue.ClientName, CommuneId = rescue.District.Commune.Id, CaseId = rescue.IsExamined ? rescue.Case.Id : "",
            Kind = rescue.Kind, Step = rescue.Step, Place = rescue.Step == HelpStep.Driving ? rescue.Exit : rescue.Place, Until = rescue.Until
        };

        static HelpStatus StatusOf(Rescue rescue)
        {
            if (rescue == null) return new HelpStatus();
            HelpPhase phase = rescue.Step == HelpStep.Done ? HelpPhase.Rating : rescue.IsGame ? rescue.Helper != null ? HelpPhase.Here : HelpPhase.Coming
                : rescue.Worker == null ? HelpPhase.Searching : rescue.Step == HelpStep.Going ? HelpPhase.Coming : HelpPhase.Here;
            Player worker = rescue.IsGame ? null : rescue.Worker ?? (phase == HelpPhase.Rating ? rescue.By : null);
            return new HelpStatus { Phase = phase, Kind = rescue.Kind, WorkerId = worker?.Account.Id ?? rescue.Helper?.Id ?? "", WorkerName = worker?.Account.Name ?? rescue.Helper?.Name ?? "" };
        }
    }
}
