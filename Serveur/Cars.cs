using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>La voiture d'un joueur, sortie dans une rue. Un joueur n'en a qu'une : elle porte son identifiant.</summary>
    public sealed class Car
    {
        public Player Owner;
        public Instance Instance;
        public District District;
        public CarState State;

        /// <summary>Le conducteur en premier. Une place vide vaut null.</summary>
        public Player[] Riders;

        /// <summary>Dernier pas de conduite appliqué, et l'heure de ce pas.</summary>
        public int LastStep;
        public long Time;

        /// <summary>Pas que le conducteur peut encore faire : personne ne roule plus vite que l'horloge.</summary>
        public float Credit;

        /// <summary>Le nez a passé un feu rouge au pas, voir Crossing.IsRunningRed.</summary>
        public bool IsCreeping;
        public long CreditAt, HeardAt, NextFine, NextHonk;

        /// <summary>Chauffeur géré par le jeu : la voiture n'a alors pas de propriétaire. Pilot = son chemin, ou null à l'arrêt.</summary>
        public Npc Chauffeur;
        public Pilot Pilot;
        public byte PilotColor;

        public long NextSend;

        /// <summary>Voiture de la circulation : ni propriétaire ni chauffeur visible. Vide pour les autres.</summary>
        public string StreetId = "";
        public bool IsTraffic => StreetId.Length > 0;

        /// <summary>Voiture de police : le joueur qu'elle suit, et depuis quand elle le bloque.</summary>
        public Player Suspect;

        /// <summary>Le propriétaire est derrière, le coffre ouvert.</summary>
        public bool IsTrunkOpen;

        /// <summary>Gbaka ou woro-woro en ligne, ou null.</summary>
        public Line Line;
        public long CloseSince, NextPath;

        /// <summary>Voiture du jeu : depuis quand quelqu'un sur la chaussée l'arrête, ou 0.</summary>
        public long HeldSince;

        /// <summary>Nez à nez : depuis quand, quand réessayer de se ranger, pour qui et depuis quand elle attend rangée.</summary>
        public long FacedSince, NextGiveWay, AsideSince;
        public Car GivesWayTo;
        public MapPoint Aim;

        /// <summary>La course UriGo en cours, ou null.</summary>
        public Trip Trip;

        public string Id => Owner != null ? Owner.Account.Id : IsTraffic ? StreetId : Chauffeur.Id;

        /// <summary>Patrouille, ambulance ou dépanneuse d'un joueur en service : ni garage, ni essence, ni usure.</summary>
        public bool IsService;

        /// <summary>Garée devant chez son propriétaire, et pas encore reprise : elle y reste quand il rentre.</summary>
        public bool IsAtHome;

        /// <summary>Posée au pied de la maison, loin de la chaussée : en prenant le volant, on part de la place la plus proche.</summary>
        public bool IsOffRoad;

        /// <summary>Garage.Turn au moment où elle est sortie : s'il change, son propriétaire en conduit une autre.</summary>
        public int Turn;
        public bool CanRun => IsService || Garage.CanRun;

        /// <summary>Null pour une voiture du jeu.</summary>
        public Garage Garage => Owner?.Account.World.Garage;
        public byte Color => Owner != null && !IsService ? (byte)Garage.Color : PilotColor;

        /// <summary>Gardé ici : la banque peut reprendre la voiture pendant qu'elle est dehors.</summary>
        public CarModel Model;
        public Player Driver => Riders.Length > 0 ? Riders[0] : null;
        public bool IsEmpty => Array.TrueForAll(Riders, rider => rider == null);
    }

    /// <summary>Les voitures dans la rue. Le téléphone du conducteur envoie ses gestes, le serveur calcule la route.</summary>
    public sealed partial class GameServer
    {
        const float ParkedSpeed = 0.1f;
        const float BoardMeters = 3f;
        const float MaxCredit = 40f, FirstCredit = 20f;
        const int SilentMilliseconds = 1000, HonkMilliseconds = 700, FineMilliseconds = 60000;
        const float SpeedingSpeed = (Garage.SpeedLimit + 5) / 3.6f;

        /// <summary>Traite une demande de voiture. Faux si l'action n'en est pas une.</summary>
        bool ApplyCar(Player player, ClientAction action)
        {
            Garage garage = player.Account.World.Garage;
            switch (action.Kind)
            {
                case ActionKind.StartExam: garage.StartExam(); return true;
                case ActionKind.AnswerExam: garage.Answer(action.Value >> 2, action.Value & 3); return true;
                case ActionKind.BuyCar:
                    CarModel model = CarModel.Find(action.Text);
                    if (model == null || !CanWorkHere(player, model)) return true;
                    int turn = garage.Turn;
                    if (garage.Buy(model, action.Value, IsCarTaken(player))) Welcome(player, model, turn);
                    return true;
                case ActionKind.SellCar:
                    if (!garage.Sell()) return true;
                    if (player.OwnCar != null) PutAway(player.OwnCar, "La voiture est vendue.");
                    LoseRentedCar(player.Account);
                    return true;
                case ActionKind.RepayCar: garage.Repay(); return true;
                case ActionKind.RentCar:
                    CarModel rented = CarModel.Find(action.Text) ?? garage.Car;
                    // Prolonger la location ne change pas sa commune.
                    bool isLonger = garage.IsRented && garage.Car == rented;
                    int before = garage.Turn;
                    if (rented != null && (isLonger || CanWorkHere(player, rented)) && garage.Rent(rented, action.Value, IsCarTaken(player)) && !isLonger) Welcome(player, rented, before);
                    return true;
                case ActionKind.UseCar: UseCar(player, action.Value); return true;
                case ActionKind.ReturnCar:
                    if (garage.IsRented && player.OwnCar != null) PutAway(player.OwnCar, "La voiture louée est rendue.");
                    garage.ReturnRental();
                    return true;
                case ActionKind.Refuel: garage.Refuel(); return true;
                case ActionKind.BuyFuel: BuyFuel(player, action.Value, action.Text == "vague"); return true;
                case ActionKind.RepairCar: garage.Repair(); return true;
                case ActionKind.PaintCar:
                    if (garage.Paint(action.Value) && player.OwnCar != null) ShowCar(player.OwnCar);
                    return true;
                case ActionKind.LendCar:
                    garage.Lend(action.Value == 1);
                    if (player.OwnCar != null) ShowCar(player.OwnCar);
                    return true;
                case ActionKind.TakeCar:
                    // De chez lui : il sort, et sa voiture l'attend devant la porte.
                    if (player.Instance == null && player.Host == null && garage.Car != null) GoOut(player);
                    TakeCar(player);
                    return true;
                case ActionKind.StoreCar:
                    if (player.OwnCar == null) return true;
                    PutAway(player.OwnCar, $"{player.Account.Name} a repris sa voiture.");
                    // Louée à un joueur, il peut la garder pour lui : elle ne retourne pas dans la rue.
                    if (player.Instance != null && !IsCarTaken(player)) ParkAtHome(player, player.Instance, player.District);
                    return true;
                case ActionKind.Board:
                    player.HasTriedAgain = false;
                    StartBoarding(player, action.Text, action.Value == 1);
                    return true;
                case ActionKind.LeaveCar: LeaveCar(player); return true;
                case ActionKind.OpenTrunk: OpenTrunk(player, action.Value == 1); return true;
                case ActionKind.UseTrunk: UseTrunk(player, action.Text, action.Value == 1); return true;
                case ActionKind.Honk: Honk(player); return true;
                default: return false;
            }
        }

        /// <summary>Là où l'on est, ou sa commune quand on est à la maison.</summary>
        static string PlaceIdOf(Player player) => player.Instance != null ? Area.ParentId(player.District.Commune.Id) : player.Account.World.Commune?.Id ?? "";

        static bool CanWorkHere(Player player, CarModel model)
        {
            string problem = WoroWoro.WhyNotHere(model, PlaceIdOf(player));
            if (problem != null) player.Notify(problem + ".");
            return problem == null;
        }

        /// <summary>Une voiture de plus chez lui. Un woro-woro appartient à la commune où on le prend.</summary>
        /// <param name="turn">Garage.Turn d'avant : s'il n'a pas bougé, la nouvelle attend avec les autres.</param>
        void Welcome(Player player, CarModel model, int turn)
        {
            Garage garage = player.Account.World.Garage;
            bool isAside = garage.Turn == turn;
            if (WoroWoro.StaysHome(model)) garage.AttachTo(PlaceIdOf(player), isAside);
            if (!isAside && player.OwnCar != null) PutAway(player.OwnCar, "");
        }

        /// <summary>Sa voiture sert en ce moment : quelqu'un est dedans, ou un contrat la donne à un autre.</summary>
        bool IsCarTaken(Player player) => player.OwnCar is { IsEmpty: false } || HasRunning(player.Account.Id, DealKind.CarRent, terms => terms.FromId);

        /// <summary>Il prend une autre de ses voitures. Depuis chez lui, il sort avec.</summary>
        void UseCar(Player player, int index)
        {
            string problem = player.OwnCar is { IsEmpty: false } ? "Quelqu'un est dans ta voiture" : IsCarTaken(player) ? "Ta voiture est louée à un joueur : attends la fin du contrat"
                : IsTowed(player) ? "Ta voiture est sur la dépanneuse. Elle revient bientôt" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (!player.Account.World.Garage.Use(index)) return;
            if (player.OwnCar != null) PutAway(player.OwnCar, "");
            if (player.Instance == null && player.Host == null) GoOut(player);
            TakeCar(player);
        }

        static bool IsTowed(Player player) => player.Help != null && player.Help.IsTowed && player.Help.Step != HelpStep.Done;

        /// <summary>À la pompe : c'est le propriétaire au volant qui paie, voiture arrêtée. Un seul geste prend l'argent et remplit.</summary>
        static void BuyFuel(Player player, int amount, bool withWave)
        {
            Car car = player.Car;
            string problem = car == null || car != player.OwnCar || car.Driver != player ? "Prends d'abord le volant de ta voiture"
                : Math.Abs(car.State.Speed) > Stations.StoppedSpeed ? "Arrête-toi devant la pompe" : Stations.Near(car.District.Commune.Id, car.State.Place) == null ? "Il n'y a pas de pompe ici" : null;
            if (problem != null) player.Notify(problem + ".");
            else player.Account.World.Garage.BuyFuel(amount, withWave);
        }

        // ---------------------------------------------------------------- Sortir et ranger

        void TakeCar(Player player)
        {
            if (player.Account.World.Garage.Car == null || player.Instance == null || !IsOutside(player)) return;
            string station = player.Account.World.Garage.LineCommuneId;
            if (station.Length > 0 && station != Area.ParentId(player.District.Commune.Id))
            {
                player.Notify($"Ton woro-woro reste à {player.Account.World.City.Find(station).Name}.");
                return;
            }
            if (player.ServiceCar != null)
            {
                player.Notify("Rends d'abord ta voiture de service.");
                return;
            }
            if (IsTowed(player))
            {
                player.Notify("Ta voiture est sur la dépanneuse. Elle revient bientôt.");
                return;
            }
            if (player.OwnCar != null)
            {
                if (player.OwnCar.Instance == player.Instance && (!player.OwnCar.IsEmpty || StreetMap.Distance(player.OwnCar.State.Place, PlaceOf(player.Walk)) <= NearMeters))
                {
                    player.Notify(player.OwnCar.IsAtHome ? "Ta voiture est garée tout près." : "Ta voiture est déjà dans cette rue.");
                    return;
                }
                if (!player.OwnCar.IsEmpty)
                {
                    player.Notify("Un ami roule avec. Reprends-la d'abord.");
                    return;
                }
                PutAway(player.OwnCar, "");
            }
            Park(player, player.Instance, player.District, PlaceOf(player.Walk));
            player.Notify("Ta voiture est garée tout près.");
        }

        /// <summary>À partir de cette distance, on la fait venir même si elle est déjà dans la rue.</summary>
        const float NearMeters = 20f;

        Car Park(Player player, Instance instance, District district, MapPoint near)
        {
            CarModel model = player.Account.World.Garage.Car;
            var car = new Car
            {
                Owner = player, Model = model, Instance = instance, District = district, Riders = new Player[model.Seats],
                State = ParkingNear(instance, district, near, model), Time = Now, HeardAt = Now, Turn = player.Account.World.Garage.Turn
            };
            player.OwnCar = car;
            instance.Cars.Add(car);
            ShowCar(car);
            return car;
        }

        /// <summary>
        /// Sans garage assez grand, la dernière voiture conduite attend devant la maison : les voisins la voient, même quand il est chez lui
        /// (demandé par le créateur le 2 janvier 2027). Sans effet hors de sa rue.
        /// </summary>
        void ParkAtHome(Player player, Instance instance, District district)
        {
            World world = player.Account.World;
            if (!world.HasHome || world.IsStaying || district != HomeStreetOf(world)) return;
            if (player.OwnCar is { IsAtHome: true } old && old.Instance != instance) PutAway(old, "");
            Garage garage = world.Garage;
            if (player.OwnCar != null || player.ServiceCar != null || garage.Car == null || garage.IsRentOver || world.KeepsCarsInside || IsTowed(player)) return;
            if (garage.LineCommuneId.Length > 0 && garage.LineCommuneId != Area.ParentId(district.Commune.Id)) return;
            StreetMap street = StreetMap.Of(district.Commune.Id);
            Plot plot = player.Street == instance ? Plots.Of(street)[player.Plot] : world.StreetLot != null ? Plots.Of(street)[world.StreetLot.Number - 1] : null;
            Car car = Park(player, instance, district, plot?.Door ?? Doors.HomeOf(world, player.Account.Id));
            car.IsAtHome = true;
            if (plot == null || StreetMap.Distance(car.State.Place, plot.Door) <= RoadsideMeters || !(BesideDoor(street, plot, car.Model) is { } beside)) return;
            car.State = beside;
            car.IsOffRoad = true;
            ShowCar(car);
        }

        /// <summary>Une vraie place au bord de la route, si elle est à moins de tant de mètres de la porte.</summary>
        internal const float RoadsideMeters = 12f;

        /// <summary>Le long de la façade, à côté de la porte, sans toucher un objet du décor ni l'eau ; null si rien n'est libre.</summary>
        internal static CarState? BesideDoor(StreetMap street, Plot plot, CarModel model)
        {
            const float low = 0.3f, margin = 0.1f;
            MapPoint along = CarState.Direction(plot.Yaw + 90f), home = CarState.Direction(plot.Yaw);
            StreetProp[] solid = street.Props.Where(prop => prop.Size.Height > low && StreetMap.Distance(new MapPoint(prop.X, prop.Y), plot.Door) < 40f).ToArray();
            bool IsFree(MapPoint at)
            {
                Ground ground = street.GroundAt(at.X, at.Y);
                if (ground == Ground.Tarmac || StreetMap.IsSunken(ground)) return false;
                foreach (StreetProp prop in solid)
                {
                    MapPoint local = prop.ToLocal(at.X, at.Y);
                    if (Math.Abs(local.X) < prop.Size.X / 2f + margin && Math.Abs(local.Y) < prop.Size.Y / 2f + margin) return false;
                }
                return true;
            }
            foreach (float closer in new[] { 0f, 1f, -1f })
                foreach (float shift in new[] { 3.6f, -3.6f, 4.6f, -4.6f, 6f, -6f, 8f, -8f, 10f, -10f })
                {
                    var middle = new MapPoint(plot.Door.X + along.X * shift + home.X * closer, plot.Door.Y + along.Y * shift + home.Y * closer);
                    bool isFree = true;
                    for (float l = -1f; l <= 1f && isFree; l += 0.25f)
                        foreach (float w in new[] { -model.HalfWidth, model.HalfWidth })
                            isFree &= IsFree(new MapPoint(middle.X + along.X * l * model.HalfLength + home.X * w, middle.Y + along.Y * l * model.HalfLength + home.Y * w));
                    if (isFree) return new CarState { X = middle.X, Y = middle.Y, Heading = plot.Yaw + 90f };
                }
            return null;
        }

        CarState ParkingFor(Player player, CarModel model) => ParkingNear(player.Instance, player.District, PlaceOf(player.Walk), model);

        /// <summary>La place libre la plus proche d'un point.</summary>
        CarState ParkingNear(Instance instance, District district, MapPoint position, CarModel model)
        {
            // Ni sur un passant, ni sur une autre voiture.
            List<MapPoint> people = PeopleIn(instance);
            bool IsFree(MapPoint place) => people.TrueForAll(person => StreetMap.Distance(person, place) > model.HalfLength + 0.5f)
                && !instance.Cars.Exists(other => StreetMap.Distance(other.State.Place, place) < model.HalfLength + other.Model.HalfLength);
            Roads roads = Roads.Of(district.Commune.Id);
            CarState spot = roads.ParkNear(position, model, IsFree);
            // Rue pleine : la place la plus proche, comme avant.
            return spot.Place.X == position.X && spot.Place.Y == position.Y ? roads.ParkNear(position, model) : spot;
        }

        /// <summary>Renvoie la voiture au garage ; ceux qui sont dedans descendent sur place.</summary>
        void PutAway(Car car, string reason)
        {
            foreach (Player rider in car.Riders.ToArray())
            {
                if (rider == null) continue;
                StepOut(rider);
                ShowToAll(rider);
                if (rider != car.Owner && reason.Length > 0) rider.Notify(reason);
            }
            foreach (Npc npc in car.Instance.Npcs.FindAll(npc => npc.Car == car)) RemoveNpc(car.Instance, npc);
            car.Instance.Cars.Remove(car);
            if (car.IsService) car.Owner.ServiceCar = null;
            else car.Owner.OwnCar = null;
            SendAll(car.Instance, new PacketWriter(ServerMessage.CarGone).Add(car.Id));
        }

        /// <summary>Une voiture vide ne reste pas dans une rue où son propriétaire n'est plus.</summary>
        void PutAwayForgotten(Instance instance)
        {
            foreach (Car car in instance.Cars.ToArray())
            {
                if (car.Owner == null || !car.IsEmpty || car.Owner.Instance == instance || car.IsAtHome) continue;
                PutAway(car, "");
                // Laissée dans sa propre rue : elle l'attend devant chez lui.
                if (!car.IsService) ParkAtHome(car.Owner, instance, car.District);
            }
        }

        /// <summary>La voiture telle qu'un joueur la voit ; le nom d'un propriétaire bloqué reste caché.</summary>
        PacketWriter Here(Car car, Player viewer) => new PacketWriter(ServerMessage.CarHere).Add(car.Id)
            .Add(car.IsTraffic ? "" : car.Owner == null ? car.Chauffeur.Name : viewer == car.Owner || CanSee(viewer, car.Owner) ? car.Owner.Account.Name : "").Add(car.Model.Id).Add(car.Color)
            .Add((byte)((car.Owner != null && LendsWheelTo(car, viewer) ? 1 : 0) + (car.IsTrunkOpen ? 2 : 0))).Add(car.LastStep).Add(car.Time).Add(car.State);

        /// <summary>Prêtée à ses amis, ou louée à celui-ci par un contrat. Une voiture de service est à tous ceux du même service.</summary>
        bool LendsWheelTo(Car car, Player driver) => car.IsService ? driver.OnDuty != DutyKind.None && driver.OnDuty == car.Owner.OnDuty : car.Garage.IsLent || IsRentedTo(car.Owner.Account.Id, driver.Account.Id);

        void ShowCar(Car car)
        {
            foreach (Player player in car.Instance.Players) player.Send(Here(car, player));
        }

        // ---------------------------------------------------------------- Monter et descendre

        /// <summary>Marche jusqu'à la voiture, puis monte à l'arrivée (voir TickCars).</summary>
        void StartBoarding(Player player, string ownerId, bool wantsToDrive)
        {
            Car car = player.Instance?.Cars.Find(other => other.Id == ownerId);
            if (car == null || player.Car != null) return;
            string problem = WhyCannotBoard(player, car, wantsToDrive);
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            player.Walk.At(Now, out MapPoint position, out _);
            player.Boarding = car;
            player.WantsToDrive = wantsToDrive;
            // Garée là où aucun trottoir ne mène, il y monte d'où il est : marcher ailleurs ne servirait à rien.
            MapPoint door = Roads.Of(player.District.Commune.Id).StepOut(car.State, wantsToDrive ? 0 : 1);
            if (StreetMap.Distance(position, car.State.Place) <= BoardMeters || StreetMap.Distance(door, car.State.Place) > BoardMeters * 2f) Board(player);
            else
            {
                Move(player, door);
                // Move annule une montée en cours : celle-ci commence avec ce trajet.
                player.Boarding = car;
            }
        }

        string WhyCannotBoard(Player player, Car car, bool wantsToDrive)
        {
            if (car.IsTraffic) return "Il ne s'arrête pas ici : passe par Trajet";
            bool isOwner = player == car.Owner, isDelivery = car.Trip != null && car.Trip.IsDelivery, isClient = car.Trip != null && !isDelivery && car.Trip.Client == player && !wantsToDrive;
            if (isClient && car.Trip.Phase == TripPhase.Coming) return "Attends qu'elle s'arrête près de toi";
            if (car.Chauffeur != null)
            {
                if (wantsToDrive) return "Le chauffeur garde le volant";
                // Un client peut emmener ses amis.
                if (!isClient && (car.Trip == null || isDelivery || car.Trip.Phase != TripPhase.Waiting && car.Trip.Phase != TripPhase.Riding || !car.Trip.Client.Account.Friends.Contains(player.Account.Id)))
                    return "Cette voiture attend quelqu'un d'autre";
            }
            else if (car.IsService && !LendsWheelTo(car, player)) return "Cette voiture est réservée au service";
            else if (!car.IsService && !isOwner && !isClient && !car.Owner.Account.Friends.Contains(player.Account.Id)) return "Seuls ses amis peuvent monter";
            if (car.Riders.Any(rider => rider != null && !CanSee(player, rider))) return "Il n'y a plus de place";
            if (Math.Abs(car.State.Speed) > 0.5f) return "Attends que la voiture s'arrête";
            if (!wantsToDrive) return FreeSeat(car) < 0 ? "Il n'y a plus de place" : null;
            if (car.Driver != null) return $"{car.Driver.Account.Name} est déjà au volant";
            if (!player.Account.World.Garage.HasLicence) return "Il faut le permis pour conduire";
            return isOwner || LendsWheelTo(car, player) ? null : $"{car.Owner.Account.Name} ne prête pas le volant";
        }

        /// <summary>Une place de passager libre, ou -1.</summary>
        static int FreeSeat(Car car)
        {
            for (int seat = 1; seat < car.Riders.Length; seat++)
                if (car.Riders[seat] == null && !car.Instance.Npcs.Exists(npc => npc.Car == car && npc.Seat == seat)) return seat;
            return -1;
        }

        void Board(Player player)
        {
            Car car = player.Boarding;
            player.Boarding = null;
            if (car == null || car.Instance != player.Instance || !car.Instance.Cars.Contains(car)) return;
            string problem = WhyCannotBoard(player, car, player.WantsToDrive);
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            int seat = player.WantsToDrive ? 0 : FreeSeat(car);
            car.Riders[seat] = player;
            player.Car = car;
            player.Seat = RemotePlayer.NoSeat;
            player.Dish = 0;
            player.Walk = Walk.Standing(car.State.Place, Now);
            if (seat == 0 && car.IsOffRoad)
            {
                car.State = ParkingNear(car.Instance, car.District, car.State.Place, car.Model);
                player.Walk = Walk.Standing(car.State.Place, Now);
            }
            if (seat == 0) car.IsAtHome = car.IsOffRoad = false;
            if (seat == 0) RestartDriving(car);
            ShowToAll(player);
            if (seat == 0 && !car.CanRun) player.Notify(car.Garage.IsBroken ? "Elle est en panne. Il faut la réparer." : "Le réservoir est vide.");
        }

        void RestartDriving(Car car)
        {
            car.LastStep = 0;
            car.Time = car.CreditAt = car.HeardAt = Now;
            car.Credit = FirstCredit;
            ShowCar(car);
        }

        void LeaveCar(Player player)
        {
            if (player.Car == null) return;
            if (Math.Abs(player.Car.State.Speed) > 0.5f)
            {
                player.Notify("Attends l'arrêt pour descendre.");
                return;
            }
            StepOut(player);
            ShowToAll(player);
            PutAwayForgotten(player.Instance);
        }

        /// <summary>Fait descendre un joueur, sans prévenir les téléphones.</summary>
        void StepOut(Player player)
        {
            player.Boarding = null;
            Car car = player.Car;
            if (car == null) return;
            int seat = Array.IndexOf(car.Riders, player);
            car.Riders[seat] = null;
            player.Car = null;
            player.Walk = Walk.Standing(Roads.Of(car.District.Commune.Id).StepOut(car.State, seat), Now);
            if (seat == 0 && car.State.Speed != 0f) Halt(car);
        }

        void Halt(Car car)
        {
            car.State.Speed = 0f;
            car.Time = Now;
            SendMove(car);
        }

        void Honk(Player player)
        {
            Car car = player.Car;
            if (car == null || car.Driver != player || Now < car.NextHonk) return;
            car.NextHonk = Now + HonkMilliseconds;
            SendAll(car.Instance, new PacketWriter(ServerMessage.Honk).Add(car.Id));
        }

        // ---------------------------------------------------------------- Rouler

        /// <summary>Applique les gestes du conducteur, pas à pas.</summary>
        void DriveCar(Player player, PacketReader packet)
        {
            int first = packet.Int(), count = packet.Byte();
            var inputs = new CarInput[count];
            for (int i = 0; i < count; i++) inputs[i] = new CarInput { Pedals = (sbyte)packet.Byte(), Wheel = (sbyte)packet.Byte() };
            int hands = packet.IsAtEnd ? 0 : packet.Int(), slides = packet.IsAtEnd ? 0 : packet.Int();
            for (int i = 0; i < count && i < 32; i++)
            {
                inputs[i].IsByHand = (hands >> i & 1) != 0;
                inputs[i].IsSliding = (slides >> i & 1) != 0;
            }
            Car car = player.Car;
            // Des gestes partis avant une descente ou un changement de rue peuvent arriver après.
            if (car == null || car.Driver != player) return;

            long now = Now;
            car.Credit = Math.Min(MaxCredit, car.Credit + (now - car.CreditAt) / (float)Drive.StepMilliseconds);
            car.CreditAt = car.HeardAt = now;
            // Le téléphone se tait à l'arrêt : l'heure des pas reprend avec le premier geste.
            if (first > car.LastStep + 1) car.Time = Math.Max(car.Time, now - count * Drive.StepMilliseconds);
            CarModel model = car.Model;
            Roads roads = Roads.Of(car.District.Commune.Id);
            List<MapPoint> people = PeopleIn(car.Instance);

            for (int i = 0; i < count; i++)
            {
                if (first + i <= car.LastStep) continue;
                if (car.Credit < 1f) break;
                car.Credit--;
                car.LastStep = first + i;
                car.Time += Drive.StepMilliseconds;
                CarInput input = inputs[i];
                if (!car.CanRun) input.Pedals = Math.Min(input.Pedals, (sbyte)0);
                if (!car.CanRun && car.State.Speed <= 0f) input.Pedals = 0;
                CarState before = car.State;
                float shock = Drive.Advance(ref car.State, input, model, roads, Drive.IsBlockedBy(car.State, model, people, input.IsByHand));
                if (Crossing.IsRunningRed(car.District.Commune.Id, before, car.State, model, car.Time, ref car.IsCreeping)) RunRed(car, now);
                if (!car.IsService) car.Garage.Roll(Math.Abs(car.State.Speed) * Drive.StepMilliseconds / 1000f, shock);
                if (shock > StrongShockSpeed) NoteOffence(car, OffenceKind.Shocks, now);
                if (shock > HarmlessShockSpeed && car.Trip != null) car.Trip.Shocks++;
                if (shock > HarmlessShockSpeed && car.Line != null) car.Line.Shocks++;
                if (WoroWoro.Hold(ref car.State, before, model, roads) && before.Speed > 1f) player.Notify("Un woro-woro ne sort pas de sa commune.");
                RoadExit exit = roads.ExitAt(car.State.X, car.State.Y);
                if (exit == null) continue;
                Cross(car, exit);
                // Les gestes suivants du même envoi comptent dans la rue où l'on arrive.
                if (car.Driver != player || car.Instance == null) return;
                roads = Roads.Of(car.District.Commune.Id);
                people = PeopleIn(car.Instance);
            }
            // Le téléphone a pris du retard ou de l'avance : on recale l'heure des pas.
            if (Math.Abs(now - car.Time) > SilentMilliseconds) car.Time = now;
            foreach (Player rider in car.Riders)
                if (rider != null) rider.Walk = Walk.Standing(car.State.Place, now);
            SendMove(car);
            CheckSpeed(car, now);
        }

        /// <summary>Tous ceux qui sont à pied dans une rue : une voiture freine seule devant eux.</summary>
        List<MapPoint> PeopleIn(Instance street)
        {
            var people = new List<MapPoint>();
            foreach (Player player in street.Players)
                if (player.Car == null) people.Add(PlaceOf(player.Walk));
            foreach (Officer officer in street.Officers) people.Add(PlaceOf(officer.Walk));
            foreach (Npc npc in street.Npcs)
                if (npc.Car == null) people.Add(PlaceOf(npc.Walk));
            return people;
        }

        /// <summary>Les voitures arrêtées d'une rue : à pied, on en fait le tour. Celles de la circulation repartent, elles ne comptent pas.</summary>
        static List<ParkedCar> ParkedIn(Instance street)
        {
            var parked = new List<ParkedCar>();
            foreach (Car car in street.Cars)
                if (!car.IsTraffic && Math.Abs(car.State.Speed) < ParkedSpeed)
                    parked.Add(new ParkedCar { Place = car.State.Place, Heading = car.State.Heading, Width = car.Model.HalfWidth * 2f, Length = car.Model.HalfLength * 2f });
            return parked;
        }

        MapPoint PlaceOf(Walk walk)
        {
            walk.At(Now, out MapPoint place, out _);
            return place;
        }

        static void SendMove(Car car) =>
            SendAll(car.Instance, new PacketWriter(ServerMessage.CarMoves).Add(car.Id).Add(car.LastStep).Add(car.Time).Add(car.State));

        void CheckSpeed(Car car, long now)
        {
            if (car.State.Speed >= SpeedingSpeed) FineIfSeen(car, now, OffenceKind.Speeding, $"Contrôle de vitesse : plus de {Garage.SpeedLimit} km/h");
        }

        /// <summary>L'infraction est notée ; un policier du jeu qui la voit la punit, sauf si un joueur policier l'a déjà fait.</summary>
        void FineIfSeen(Car car, long now, OffenceKind kind, string reason)
        {
            Offence offence = NoteOffence(car, kind, now);
            if (offence == null || offence.IsFined || now < car.NextFine) return;
            if (!IsPoliceNear(car.Instance, car.State.Place)) return;
            car.NextFine = now + FineMilliseconds;
            offence.IsFined = true;
            car.Driver.Account.World.Garage.Fine(reason);
            if (car.Trip != null) car.Trip.Fines++;
            SendLife(car.Driver);
        }

        /// <summary>La voiture passe dans la commune voisine, avec tous ceux qui sont dedans.</summary>
        void Cross(Car car, RoadExit exit)
        {
            PayToll(car, car.District.Commune.Id, exit.To);
            ReachExit(car);
            car.State.Speed = Math.Min(car.State.Speed, SpeedingSpeed);
            Roads roads = Roads.Of(car.District.Commune.Id);
            bool isNext = roads.PassageOf(exit) != null && Area.ParentId(exit.To) == Area.ParentId(roads.PlaceId);
            MoveCar(car, exit.To, Roads.Pass(roads, exit, car.State, car.Model), BlockFor(car.Driver, exit.To), null, isNext);
        }

        /// <param name="into">L'exemplaire de la rue où l'on est attendu ; sinon le plus indiqué.</param>
        /// <param name="isQuiet">D'un quartier à l'autre : la barre du haut dit déjà où l'on est.</param>
        void MoveCar(Car car, string to, CarState arrived, int block = 1, Instance into = null, bool isQuiet = false)
        {
            Instance left = car.Instance;
            string from = car.District.Commune.Id;
            Player[] riders = car.Riders.Where(rider => rider != null).ToArray();
            left.Cars.Remove(car);
            SendAll(left, new PacketWriter(ServerMessage.CarGone).Add(car.Id));
            List<Npc> others = left.Npcs.FindAll(npc => npc.Car == car);
            foreach (Npc npc in others) RemoveNpc(left, npc);
            foreach (Player rider in riders)
            {
                Broadcast(rider, new PacketWriter(ServerMessage.PlayerGone).Add(rider.Account.Id));
                car.District.Leave(left, rider);
                rider.Instance = null;
            }
            PutAwayForgotten(left);

            car.District = DistrictOf(to, block);
            car.Instance = into ?? MeetingStreet(car, riders) ?? car.District.Choose(riders[0].Account);
            car.State = arrived;
            car.Time = Now;
            car.Instance.Cars.Add(car);
            foreach (Player rider in riders)
            {
                rider.CameFrom = from;
                rider.PatrolAt = 0;
                rider.District = car.District;
                rider.Instance = car.Instance;
                rider.Walk = Walk.Standing(car.State.Place, Now);
                car.Instance.Players.Add(rider);
            }
            ShowCar(car);
            car.Instance.Npcs.AddRange(others);
            foreach (Npc npc in others) SendAll(car.Instance, Here(npc));
            foreach (Player rider in riders)
            {
                Broadcast(rider, Here(rider));
                SendPlace(rider);
                if (into == null && !isQuiet) rider.Notify(car.District.Area != null ? $"Te voilà ici : {car.District.NameOf(car.Instance)}." : $"Bienvenue à {car.District.Commune.Name}.");
            }
        }

        /// <summary>Fait monter ceux qui arrivent à une voiture, et arrête celles dont le conducteur ne répond plus.</summary>
        void TickCars(long now)
        {
            foreach (Player player in players.Values.ToArray())
                if (player.Boarding != null && (player.Instance == null || !player.Walk.At(now, out _, out _)))
                {
                    if (player.Instance != null && StreetMap.Distance(PlaceOf(player.Walk), player.Boarding.State.Place) <= BoardMeters * 2f) Board(player);
                    else
                    {
                        // Sorti d'un mur, ou gêné en chemin : il repart une fois vers la voiture, d'où il est.
                        Car car = player.Boarding;
                        bool isHere = player.Instance != null && car.Instance == player.Instance, goesOn = !player.HasTriedAgain && isHere;
                        // Deux fois gêné alors qu'elle est tout près : il y monte quand même, sinon il resterait coincé devant.
                        if (isHere && !goesOn && StreetMap.Distance(PlaceOf(player.Walk), car.State.Place) <= NearMeters)
                        {
                            Board(player);
                            continue;
                        }
                        player.Boarding = null;
                        if (goesOn) StartBoarding(player, car.Id, player.WantsToDrive);
                        player.HasTriedAgain = goesOn;
                    }
                }
            TickTrunks(now);
            foreach (Player player in players.Values)
            {
                Garage garage = player.Account.World.Garage;
                // Saisie par la banque : elle disparaît, même avec quelqu'un dedans.
                if (player.OwnCar != null && player.OwnCar.Turn != garage.Turn) PutAway(player.OwnCar, "La banque a repris la voiture.");
                garage.ReturnOverRentals();
                if (!garage.IsRentOver || player.OwnCar != null && !player.OwnCar.IsEmpty) continue;
                if (player.OwnCar != null) PutAway(player.OwnCar, "");
                garage.ReturnRental();
                SendLife(player);
            }
            foreach (Player player in players.Values)
                foreach (Car car in new[] { player.OwnCar, player.ServiceCar })
                    if (car != null && car.State.Speed != 0f && now - car.HeardAt > SilentMilliseconds) Halt(car);
        }
    }
}
