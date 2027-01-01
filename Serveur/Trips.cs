using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Un personnage géré par le serveur dans la rue : un chauffeur ou un client d'UriGo.</summary>
    public sealed class Npc
    {
        public string Id, Name;
        public PlayerLook Look;
        public Walk Walk;

        /// <summary>Voiture où il est assis, ou null, et sa place.</summary>
        public Car Car;
        public byte Seat;
    }

    /// <summary>Une course, de la commande à la note.</summary>
    public sealed class Trip
    {
        public int Id;
        public Service Service;

        /// <summary>Le client : un joueur, ou un personnage du jeu.</summary>
        public Player Client;
        public Npc Guest;

        /// <summary>Le chauffeur joueur ; null tant qu'on cherche, ou si le jeu conduit.</summary>
        public Player Driver;
        public Car Car;
        public string From, To;
        public MapPoint Pickup, Drop;
        public int Price;
        public bool WithWave, IsComfort;
        public TripPhase Phase = TripPhase.Searching;
        public long Until, NextLook;
        public string DriverName = "";
        public float DriverRating = 5f;

        /// <summary>Ce qui baisse la note donnée par un client du jeu.</summary>
        public int Shocks, Fines;
        public long StartedAt;

        /// <summary>Chauffeurs qui ont dit non, ou à qui on a déjà proposé.</summary>
        public readonly HashSet<string> Asked = new HashSet<string>();

        /// <summary>Le chauffeur noté après la course.</summary>
        public Player Rated;

        /// <summary>UriDeliver : le maquis, les plats et leur prix. Price est alors celui de la livraison.</summary>
        public Kitchen Kitchen;
        public string Meal = "";
        public int Food;
        public bool IsDelivery => Service == Service.UriDeliver;

        /// <summary>
        /// Livreur du jeu : où il est, et le chemin qu'il suit de tête quand son client est chez lui.
        /// Dès que le client est dans la rue, une vraie moto roule vers lui.
        /// </summary>
        public MapPoint Place;
        public MapPoint[] Path;
        public long PathAt;
        public string ClientName => Client != null ? Client.Account.Name : Guest.Name;
    }

    /// <summary>UriGo, le gbaka, le woro-woro et le taxi. Les prix sont dans Fares.</summary>
    public sealed partial class GameServer
    {
        const float MeetMeters = 9f, ArriveMeters = 9f, FarStartMeters = 18f, MovedMeters = 14f;
        const int SearchMilliseconds = 20000, QuickSearchMilliseconds = 2500, WaitMilliseconds = 60000, RateMilliseconds = 60000;
        const int ComeMilliseconds = 180000, LostMilliseconds = 8000, LookMilliseconds = 3000, SendMilliseconds = 200;
        const int FirstGuestSeconds = 8, NextGuestSeconds = 14, OfferSteps = 2, MaxGuestSteps = 3;
        const float SlowRideMilliseconds = 150000f, TooLongFactor = 2f, HarmlessShockSpeed = 2.5f;

        static readonly string[] NpcNames =
        {
            "Kouamé", "Awa", "Serge", "Mariam", "Didier", "Affoué", "Ibrahim", "Rokia", "Hervé", "Akissi", "Bakary", "Nadège", "Konan", "Salimata", "Franck", "Estelle"
        };

        readonly List<Trip> trips = new List<Trip>();

        /// <summary>Voitures conduites par le jeu, y compris celles qui repartent après une course.</summary>
        readonly List<Car> pilots = new List<Car>();

        /// <summary>Courses déjà faites ensemble aujourd'hui, par paire : deux complices ne s'enrichissent pas en boucle.</summary>
        readonly Dictionary<string, int> pairs = new Dictionary<string, int>();
        int lastTrip, lastNpc, pairsDay;

        Trip TripOf(Player player) => trips.Find(trip => trip.Client == player && trip.Phase != TripPhase.Rating || trip.Driver == player);

        /// <summary>Traite une demande de transport. Faux si l'action n'en est pas une.</summary>
        bool ApplyTrip(Player player, ClientAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.OrderRide: OrderRide(player, action.Text, (action.Value & 1) != 0, (action.Value & 2) != 0); return true;
                case ActionKind.CancelRide: CancelRide(player); return true;
                case ActionKind.SkipRide: SkipRide(player); return true;
                case ActionKind.RateRide: RateRide(player, action.Value & 7, action.Value >> 3); return true;
                case ActionKind.SetWorking: SetWorking(player, action.Value == 1); return true;
                case ActionKind.AcceptRide: AcceptRide(player, action.Value); return true;
                case ActionKind.RefuseRide: RefuseRide(player, action.Value); return true;
                case ActionKind.TakeTransport: TakeTransport(player, (Service)action.Value, action.Text); return true;
                case ActionKind.FastTravel:
                    if (action.Text == Gang.HideoutTravel) TravelToHideout(player, action.Value == 1);
                    else FastTravel(player, action.Text, action.Value == 1);
                    return true;
                case ActionKind.GoToArea: GoToArea(player, action.Text, action.Value); return true;
                case ActionKind.TurnInto: TurnInto(player, action.Text, action.Value); return true;
                case ActionKind.HeadTo: HeadTo(player, action.Text, action.Value); return true;
                case ActionKind.StartLine: StartLine(player, action.Text); return true;
                case ActionKind.OrderMeal: OrderMeal(player, action.Text, action.Value == 1); return true;
                default: return false;
            }
        }

        // ---------------------------------------------------------------- Le client

        void OrderRide(Player player, string to, bool withWave, bool isComfort)
        {
            World world = player.Account.World;
            Commune commune = world.City.Find(to);
            if (commune == null || player.Instance == null || !IsOutside(player)) return;
            if (TripOf(player) != null)
            {
                player.Notify("Termine d'abord ta course ou ta commande en cours.");
                return;
            }
            string from = player.District.Commune.Id;
            int steps = Roads.Between(from, to).Count, price = Fares.UriGo(steps, world.Clock.HourOfDay, isComfort, Roads.Toll(from, to));
            string problem = !world.Phone.IsSmart || !world.Phone.HasSim ? "Il faut un téléphone à applications et une puce" : steps == 0 ? "Tu es déjà là-bas" : player.Car != null ? "Descends d'abord de voiture"
                : player.IsChased ? "Aucun chauffeur ne vient : la police te suit" : !world.CanPay(price, withWave) ? withWave ? "Solde La Vague insuffisant" : "Pas assez de liquide" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (!world.Phone.UseApp()) return;
            trips.RemoveAll(old => old.Client == player);
            player.LeavesAt = 0;
            var trip = new Trip
            {
                Id = ++lastTrip, Client = player, From = from, To = to, Pickup = PlaceOf(player.Walk), Drop = DropFor(player, commune), Price = price, WithWave = withWave, IsComfort = isComfort
            };
            trips.Add(trip);
            Search(trip);
        }

        /// <summary>Devant sa porte si l'on rentre chez soi, sinon au centre de la commune ; toujours au bord d'une route.</summary>
        static MapPoint DropFor(Player player, Commune commune)
        {
            StreetMap street = StreetMap.Of(commune.Id);
            World world = player.Account.World;
            // Une cité ou un quartier n'est pas sur sa route : il dépose au centre.
            bool isHome = world.HasHome && world.StreetId == commune.Id;
            return Roads.Of(commune.Id).ParkNear(isHome ? Doors.HomeOf(world, player.Account.Id) : street.Spawn).Place;
        }

        void Search(Trip trip)
        {
            trip.Phase = TripPhase.Searching;
            trip.Driver = null;
            trip.Car = null;
            trip.Until = Now + (Offer(trip) ? SearchMilliseconds : QuickSearchMilliseconds);
            SendTrip(trip);
        }

        void CancelRide(Player player)
        {
            Line line = LineOf(player);
            if (line != null)
            {
                EndLine(line, line.Aboard > 0 ? "Ligne finie. Tes passagers descendent sans payer." : "Ligne finie.");
                return;
            }
            if (player.LeavesAt > 0)
            {
                player.LeavesAt = 0;
                SendTrip(player);
                return;
            }
            Trip trip = TripOf(player);
            if (trip == null || trip.Phase == TripPhase.Riding && trip.Driver != player) return;
            if (trip.Driver == player)
            {
                player.Notify("Course abandonnée. Elle n'est pas payée.");
                Replace(trip, "Ton chauffeur a annulé. Un autre arrive.");
            }
            else End(trip, "Course annulée.", "Le client a annulé la course.");
        }

        /// <summary>Le client saute le trajet. Seulement avec un chauffeur du jeu : un joueur, lui, roule vraiment.</summary>
        void SkipRide(Player player)
        {
            Trip trip = TripOf(player);
            if (trip == null || trip.Client != player || trip.IsDelivery || trip.Phase != TripPhase.Riding || trip.Car?.Chauffeur == null) return;
            if (trip.Car.District.Commune.Id != trip.To) MoveCar(trip.Car, trip.To, Roads.Of(trip.To).ParkNear(trip.Drop, trip.Car.Model));
            else trip.Car.State = Roads.Of(trip.To).ParkNear(trip.Drop, trip.Car.Model);
            Finish(trip);
        }

        void RateRide(Player player, int stars, int tip)
        {
            Trip trip = trips.Find(done => done.Client == player && done.Phase == TripPhase.Rating);
            if (trip == null) return;
            trips.Remove(trip);
            SendTrip(player);
            stars = Math.Max(0, Math.Min(5, stars));
            World world = player.Account.World;
            if (Array.IndexOf(Fares.Tips, tip) < 0 || tip > 0 && !world.CanPay(tip, trip.WithWave)) tip = 0;
            if (tip > 0) world.PayRide(tip, trip.WithWave, "Pourboire");
            Player driver = trip.Rated;
            if (driver == null || !players.ContainsValue(driver)) return;
            driver.Account.World.Garage.Rate(stars);
            if (tip > 0) driver.Account.World.EarnRide(tip, trip.WithWave, "Pourboire");
            if (stars > 0 || tip > 0) driver.Notify($"{player.Account.Name} : {(stars > 0 ? $"{stars} étoiles" : "pas de note")}{(tip > 0 ? $", {tip} F de pourboire" : "")}.");
            SendLife(driver);
        }

        // ---------------------------------------------------------------- Le chauffeur joueur

        void SetWorking(Player player, bool isWorking)
        {
            Garage garage = player.Account.World.Garage;
            string problem = !isWorking ? null : !player.Account.World.Phone.IsSmart || !player.Account.World.Phone.HasSim ? "Il faut un téléphone à applications et une puce"
                : !garage.HasLicence ? "Il faut le permis" : garage.Car == null ? "Il te faut une voiture ou une moto, achetée ou louée"
                : garage.Car.IsWork ? "UriGo ne prend pas les gbakas ni les woro-woros : fais une ligne" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            player.IsWorking = isWorking;
            player.NextGuest = Now + FirstGuestSeconds * 1000;
            if (!isWorking) Withdraw(player);
            SendTrip(player);
        }

        /// <summary>Un chauffeur libre : en ligne, au volant, et sans course. En voiture il prend des clients, à moto il livre des repas.</summary>
        bool IsFree(Player player) => player.IsWorking && player.IsConnected && !player.IsChased && player.Car != null && player.Car == player.OwnCar && player.Car.Driver == player
            && !player.Car.Model.IsWork && player.Car.Garage.CanRun && !player.Car.Garage.IsRentOver && player.Offered == null && TripOf(player) == null;

        /// <summary>Propose la course aux chauffeurs proches. Vrai si quelqu'un la reçoit.</summary>
        bool Offer(Trip trip)
        {
            bool isSent = false;
            foreach (Player driver in players.Values)
            {
                if (driver == trip.Client || trip.Asked.Contains(driver.Account.Id) || !IsFree(driver) || driver.Car.Model.IsMoto != trip.IsDelivery) continue;
                if (trip.Client != null && !CanSee(driver, trip.Client) || trip.IsComfort && !driver.Account.World.Garage.HasComfort) continue;
                string here = driver.District.Commune.Id;
                // Dans un quartier ou une cité, seules les voitures du jeu viennent chercher les clients.
                if (Area.IsArea(trip.From)) continue;
                if (here != trip.From && Roads.Between(here, trip.From).Count > OfferSteps) continue;
                trip.Asked.Add(driver.Account.Id);
                driver.Offered = trip;
                SendOffer(driver);
                isSent = true;
            }
            return isSent;
        }

        void SendOffer(Player player)
        {
            Trip trip = player.Offered;
            var packet = new PacketWriter(ServerMessage.Offer).Add(trip?.Id ?? 0);
            if (trip != null)
                packet.Add((byte)trip.Service).Add(trip.ClientName).Add(trip.From).Add(trip.To).Add(trip.Price).Add((byte)(trip.WithWave ? 1 : 0)).Add(Now + SearchMilliseconds).Add(trip.Kitchen?.Name ?? "");
            player.Send(packet);
        }

        void Withdraw(Player player)
        {
            if (player.Offered == null) return;
            player.Offered = null;
            SendOffer(player);
        }

        void WithdrawAll(Trip trip)
        {
            foreach (Player player in players.Values)
                if (player.Offered == trip) Withdraw(player);
        }

        void RefuseRide(Player player, int id)
        {
            if (player.Offered == null || player.Offered.Id != id) return;
            Trip trip = player.Offered;
            Withdraw(player);
            player.NextGuest = Now + NextGuestSeconds * 1000;
            // Plus personne à attendre : le jeu prend le relais tout de suite.
            if (trip.Phase == TripPhase.Searching && !players.Values.Any(other => other.Offered == trip)) trip.Until = Now;
        }

        void AcceptRide(Player player, int id)
        {
            Trip trip = player.Offered;
            if (trip == null || trip.Id != id) return;
            Withdraw(player);
            if (trip.Phase != TripPhase.Searching || !trips.Contains(trip))
            {
                player.Notify("Trop tard, la course est prise.");
                return;
            }
            if (!IsFree(player)) return;
            WithdrawAll(trip);
            Garage garage = player.Account.World.Garage;
            trip.Driver = player;
            trip.Car = player.OwnCar;
            trip.Car.Trip = trip;
            trip.DriverName = player.Account.Name;
            trip.DriverRating = garage.Rating;
            trip.Phase = TripPhase.Coming;
            trip.Until = Now + ComeMilliseconds;
            if (trip.Guest != null)
            {
                Instance street = player.District.Commune.Id == trip.From ? player.Instance : null;
                if (street != null) AddNpc(street, trip.Guest);
            }
            trip.Client?.Notify(trip.IsDelivery ? $"{trip.DriverName} va chercher ta commande." : $"{trip.DriverName} arrive en {trip.Car.Model.Name}.");
            SendTrip(trip);
        }

        /// <summary>Un client du jeu appelle un chauffeur qui n'a pas de course.</summary>
        void CallGuest(Player driver)
        {
            driver.NextGuest = Now + (NextGuestSeconds + dice.Next(NextGuestSeconds)) * 1000;
            if (HasNoMoreGuests(driver, driver.Car.Model.IsMoto ? Service.UriDeliver : Service.UriGo))
            {
                TellNoMoreGuests(driver);
                return;
            }
            if (driver.Car.Model.IsMoto)
            {
                CallHungryGuest(driver);
                return;
            }
            string from = driver.District.Commune.Id;
            string[] places = Abidjan.City.Communes.Select(commune => commune.Id).Where(id => id != from && Roads.Between(from, id).Count <= MaxGuestSteps).ToArray();
            if (places.Length == 0) return;
            string to = places[dice.Next(places.Length)];
            Roads roads = Roads.Of(from), there = Roads.Of(to);
            CarState stop = roads.AnySpot(dice, driver.Car.State.Place, FarStartMeters);
            Npc guest = NewNpc(roads.StepOut(stop, 1));
            bool isComfort = driver.Account.World.Garage.HasComfort && dice.Next(3) == 0;
            var trip = new Trip
            {
                Id = ++lastTrip, Guest = guest, From = from, To = to, Pickup = PlaceOf(guest.Walk), Drop = there.AnySpot(dice, StreetMap.Of(to).Spawn, 0f).Place, IsComfort = isComfort,
                Price = Fares.UriGo(Roads.Between(from, to).Count, driver.Account.World.Clock.HourOfDay, isComfort, Roads.Toll(from, to)), WithWave = dice.Next(5) < 2, Until = Now + SearchMilliseconds
            };
            trips.Add(trip);
            // Ce client-là n'appelle que lui : les autres auront le leur.
            trip.Asked.Add(driver.Account.Id);
            driver.Offered = trip;
            SendOffer(driver);
        }

        // ---------------------------------------------------------------- Personnages et chauffeurs du jeu

        Npc NewNpc(MapPoint place)
        {
            int number = ++lastNpc;
            byte Any(int count) => (byte)dice.Next(count);
            var look = new PlayerLook
            {
                Sex = Any(2), Skin = Any(4), Hair = Any(8), HairColor = Any(3), Top = Any(6), TopColor = Any(8), Bottom = Any(4), BottomColor = Any(6), Shoes = Any(4), ShoesColor = Any(4),
                Height = (byte)(160 + dice.Next(25)), Weight = (byte)(56 + dice.Next(28))
            };
            return new Npc { Id = RemotePlayer.NpcPrefix + number, Name = NpcNames[number % NpcNames.Length], Look = look, Walk = Walk.Standing(place, Now) };
        }

        static PacketWriter Here(Npc npc) => new PacketWriter(ServerMessage.PlayerHere).Add(new RemotePlayer
        {
            Id = npc.Id, Name = npc.Name, Look = npc.Look, Walk = npc.Walk, CarId = npc.Car?.Id ?? "", CarSeat = npc.Seat
        });

        static void AddNpc(Instance street, Npc npc)
        {
            if (!street.Npcs.Contains(npc)) street.Npcs.Add(npc);
            SendAll(street, Here(npc));
        }

        static void RemoveNpc(Instance street, Npc npc)
        {
            if (street != null && street.Npcs.Remove(npc)) SendAll(street, new PacketWriter(ServerMessage.PlayerGone).Add(npc.Id));
        }

        /// <summary>Personne n'a accepté : le jeu envoie sa voiture, qui entre par une des routes de la commune.</summary>
        void SendPilot(Trip trip)
        {
            Player client = trip.Client;
            trip.From = client.District.Commune.Id;
            trip.Pickup = PlaceOf(client.Walk);
            Roads roads = Roads.Of(trip.From);
            CarState start = roads.ParkNear(StreetMap.Of(trip.From).Spawn);
            foreach (RoadExit exit in roads.Exits.OrderBy(_ => dice.Next()))
            {
                start = roads.ArriveFrom(exit.To, 0f);
                if (StreetMap.Distance(start.Place, trip.Pickup) > FarStartMeters) break;
            }
            Npc chauffeur = NewNpc(start.Place);
            CarModel model = CarModel.Find(trip.IsComfort ? "karite" : dice.Next(2) == 0 ? "expresso" : "desire");
            var car = new Car
            {
                Chauffeur = chauffeur, Model = model, PilotColor = (byte)dice.Next(Garage.ColorCount), Instance = client.Instance, District = client.District,
                Riders = new Player[model.Seats], State = start, Time = Now, HeardAt = Now, Trip = trip, Pilot = PilotTo(start.Place, trip.From, trip.Pickup, model)
            };
            chauffeur.Car = car;
            pilots.Add(car);
            client.Instance.Cars.Add(car);
            ShowCar(car);
            AddNpc(client.Instance, chauffeur);
            trip.Car = car;
            trip.DriverName = chauffeur.Name;
            trip.DriverRating = 4.3f + dice.Next(7) / 10f;
            trip.Phase = TripPhase.Coming;
            trip.Until = Now + ComeMilliseconds;
            client.Notify($"{chauffeur.Name} arrive en {model.Name}.");
            SendTrip(trip);
        }

        const int HeldMilliseconds = 20000;

        /// <summary>Fait rouler les voitures du jeu, au rythme de l'horloge.</summary>
        void DrivePilots(long now)
        {
            foreach (Car car in pilots.ToArray())
            {
                // Tout le monde est parti : la rue a disparu avec eux.
                if (car.Instance.Players.Count == 0)
                {
                    RemovePilot(car);
                    continue;
                }
                if (now - car.Time > SilentMilliseconds) car.Time = now - Drive.StepMilliseconds;
                if (car.Pilot == null)
                {
                    car.Time = now;
                    continue;
                }
                Roads roads = Roads.Of(car.District.Commune.Id);
                List<MapPoint> people = PeopleIn(car.Instance);
                bool isRolling = false;
                for (; car.Time + Drive.StepMilliseconds <= now; car.Time += Drive.StepMilliseconds)
                {
                    bool mustBrake = Drive.IsBlockedBy(car.State, car.Model, people);
                    if (!mustBrake) car.HeldSince = 0;
                    else if (car.HeldSince == 0) car.HeldSince = car.Time;
                    // Un joueur immobile sur la chaussée : elle s'efface, sinon la rue se viderait.
                    if (car.IsTraffic && car.Suspect == null && car.HeldSince > 0 && car.Time - car.HeldSince > HeldMilliseconds)
                    {
                        Stop(car);
                        break;
                    }
                    float room = RoomAhead(car, out bool isLight, out Car facing);
                    SettleFacing(car, facing, room, roads);
                    if (car.IsTraffic && car.FacedSince > 0 && car.Time - car.FacedSince > HeldMilliseconds)
                    {
                        Stop(car);
                        break;
                    }
                    CarState before = car.State;
                    car.Pilot.Advance(ref car.State, car.Model, roads, car.Time, mustBrake, room, isLight);
                    WoroWoro.Hold(ref car.State, before, car.Model, roads);
                    isRolling = true;
                    // Son client est juste devant : inutile d'aller plus loin.
                    if (car.Trip != null && (car.Trip.Phase == TripPhase.Coming || car.Trip.IsDelivery) && mustBrake && car.State.Speed == 0f && StreetMap.Distance(car.State.Place, PlaceOf(car.Trip.Client.Walk)) < MeetMeters) Stop(car);
                    else if (car.Pilot.IsDone(car.State)) Stop(car);
                    if (car.Pilot == null) break;
                    RoadExit exit = roads.ExitAt(car.State.X, car.State.Y);
                    if (exit == null) continue;
                    if (car.Trip == null || car.IsEmpty)
                    {
                        Trip trip = car.Trip;
                        RemovePilot(car);
                        // Sortie par erreur sans son client : une autre voiture vient. Le livreur, lui, repart de là.
                        if (trip != null && trip.IsDelivery) LoseMoto(trip);
                        else if (trip != null) SendPilot(trip);
                    }
                    else
                    {
                        Cross(car, exit);
                        SetRoute(car);
                    }
                    isRolling = false;
                    break;
                }
                foreach (Player rider in car.Riders)
                    if (rider != null) rider.Walk = Walk.Standing(car.State.Place, now);
                // Bloquée avant sa sortie, une voiture de la circulation s'efface.
                if (car.IsTraffic && car.Suspect == null && car.Pilot == null && pilots.Contains(car))
                {
                    RemovePilot(car);
                    continue;
                }
                if (!isRolling || now < car.NextSend && car.Pilot != null) continue;
                car.NextSend = now + SendMilliseconds;
                SendMove(car);
            }
        }

        static void Stop(Car car)
        {
            car.Pilot = null;
            car.State.Speed = 0f;
        }

        /// <summary>Le chemin vers la commune suivante, ou jusqu'à l'arrivée.</summary>
        static void SetRoute(Car car)
        {
            string here = car.District.Commune.Id;
            Roads roads = Roads.Of(here);
            Trip trip = car.Trip;
            if (trip != null && here == trip.To)
            {
                car.Pilot = PilotTo(car.State.Place, here, trip.Drop, car.Model);
                return;
            }
            string next = trip != null ? Roads.Way(here, trip.To)[0] : null;
            RoadExit way = roads.ExitTo(next, car.State.Place);
            car.Pilot = new Pilot(roads.KeepRight(roads.RouteOut(car.State.Place, way), car.Model, true));
        }

        static Pilot PilotTo(MapPoint from, string communeId, MapPoint to, CarModel model)
        {
            Roads roads = Roads.Of(communeId);
            return new Pilot(roads.KeepRight(roads.Route(from, to), model, false));
        }

        void RemovePilot(Car car)
        {
            pilots.Remove(car);
            foreach (Player rider in car.Riders.ToArray())
                if (rider != null)
                {
                    StepOut(rider);
                    ShowToAll(rider);
                }
            RemoveNpc(car.Instance, car.Chauffeur);
            if (car.Instance.Cars.Remove(car)) SendAll(car.Instance, new PacketWriter(ServerMessage.CarGone).Add(car.Id));
        }

        // ---------------------------------------------------------------- Déroulement

        void TickTrips(long now)
        {
            DrivePilots(now);
            TickLines(now);
            foreach (Trip trip in trips.ToArray())
            {
                if (!trips.Contains(trip)) continue;
                if (trip.Client != null && trip.Phase != TripPhase.Rating && !trip.Client.IsConnected && now - trip.Client.LostAt > LostMilliseconds)
                {
                    if (trip.Phase == TripPhase.Riding && !trip.IsDelivery) Finish(trip, true);
                    else End(trip, "", "Le client a perdu le réseau. Course annulée.");
                    continue;
                }
                if (trip.Driver != null && !StillDrives(trip, now)) continue;
                switch (trip.Phase)
                {
                    case TripPhase.Searching:
                        if (now < trip.Until) break;
                        WithdrawAll(trip);
                        if (trip.Client == null) trips.Remove(trip);
                        else if (trip.IsDelivery) SendCourier(trip);
                        else SendPilot(trip);
                        break;
                    case TripPhase.Coming when trip.IsDelivery:
                    case TripPhase.Riding when trip.IsDelivery: TickDelivery(trip, now); break;
                    case TripPhase.Coming: Come(trip, now); break;
                    case TripPhase.Waiting:
                        if (IsAboard(trip)) StartRide(trip, now);
                        else if (now > trip.Until) End(trip, "Ton chauffeur est reparti sans toi.", "Le client n'est pas monté. Course annulée.");
                        break;
                    case TripPhase.Riding: Ride(trip); break;
                    case TripPhase.Rating:
                        if (now < trip.Until) break;
                        trips.Remove(trip);
                        SendTrip(trip.Client);
                        break;
                }
            }
            foreach (Player player in players.Values.ToArray())
            {
                if (player.Offered != null && !trips.Contains(player.Offered)) Withdraw(player);
                if (now >= player.NextGuest && IsFree(player)) CallGuest(player);
                if (player.LeavesAt > 0 && now >= player.LeavesAt) Depart(player);
            }
        }

        /// <summary>Faux si le chauffeur joueur a lâché la course : un autre prend le relais.</summary>
        bool StillDrives(Trip trip, long now)
        {
            Player driver = trip.Driver;
            bool isLost = !driver.IsConnected && now - driver.LostAt > LostMilliseconds;
            if (!isLost && driver.OwnCar == trip.Car && driver.Instance != null)
            {
                // Un repas ne se livre pas une heure après : au-delà du retard permis, un autre s'en charge.
                bool isTooLong = trip.Phase == TripPhase.Coming && now >= trip.Until || trip.IsDelivery && trip.Phase == TripPhase.Riding && now >= trip.Until + LateMilliseconds;
                if (!isTooLong) return true;
                driver.Notify("Trop long : la course est passée à un autre.");
            }
            Replace(trip, isLost ? "Ton chauffeur a perdu le réseau. Un autre arrive." : "Ton chauffeur a abandonné. Un autre arrive.");
            return false;
        }

        /// <summary>Le client garde sa course, sans rien payer de plus ; le chauffeur, lui, ne touche rien.</summary>
        void Replace(Trip trip, string reason)
        {
            Player driver = trip.Driver;
            Release(trip);
            if (driver != null) SendTrip(driver);
            if (trip.Client == null)
            {
                trips.Remove(trip);
                return;
            }
            trip.Driver = null;
            if (trip.IsDelivery)
            {
                trip.Client.Notify(reason);
                SendCourier(trip);
                return;
            }
            if (trip.Client.Car != null)
            {
                StepOut(trip.Client);
                ShowToAll(trip.Client);
            }
            trip.Client.Notify(reason);
            if (trip.Client.Instance == null || trip.Client.District.Commune.Id == trip.To) End(trip, "Course terminée ici, sans rien payer.", "");
            else SendPilot(trip);
        }

        /// <summary>Libère la voiture d'une course, et fait partir le client du jeu.</summary>
        void Release(Trip trip)
        {
            if (trip.Guest != null)
            {
                Instance street = trip.Guest.Car?.Instance ?? trip.Driver?.Instance;
                trip.Guest.Car = null;
                foreach (Instance instance in districts.Values.SelectMany(district => district.Instances)) RemoveNpc(instance, trip.Guest);
                if (street != null) RemoveNpc(street, trip.Guest);
            }
            Car car = trip.Car;
            trip.Car = null;
            if (trip.Driver != null) trip.Driver.NextGuest = Now + NextGuestSeconds * 1000;
            if (car == null) return;
            car.Trip = null;
            // La voiture du jeu repart par la route la plus proche.
            if (car.Chauffeur != null && pilots.Contains(car)) SetRoute(car);
        }

        /// <summary>Fin sans paiement.</summary>
        void End(Trip trip, string toClient, string toDriver)
        {
            WithdrawAll(trip);
            trips.Remove(trip);
            Player driver = trip.Driver, client = trip.Client;
            if (client?.Car != null && client.Car == trip.Car)
            {
                StepOut(client);
                ShowToAll(client);
            }
            Release(trip);
            if (driver != null)
            {
                if (toDriver.Length > 0) driver.Notify(toDriver);
                SendTrip(driver);
            }
            if (client == null) return;
            if (toClient.Length > 0) client.Notify(toClient);
            SendTrip(client);
        }

        void Come(Trip trip, long now)
        {
            Car car = trip.Car;
            if (car.Chauffeur != null && trip.Client.Instance != car.Instance)
            {
                End(trip, "Tu n'es plus dans la rue où ta voiture arrivait. Course annulée.", "");
                return;
            }
            // Trop long pour une voiture du jeu : elle se gare tout de suite au bon endroit.
            if (car.Chauffeur != null && now > trip.Until)
            {
                car.State = Roads.Of(trip.From).ParkNear(trip.Pickup);
                Stop(car);
                SendMove(car);
            }
            if (trip.Client != null && now >= trip.NextLook)
            {
                trip.NextLook = now + LookMilliseconds;
                MapPoint place = PlaceOf(trip.Client.Walk);
                // Le client a bougé : la voiture vient là où il est.
                if (StreetMap.Distance(place, trip.Pickup) > MovedMeters)
                {
                    trip.Pickup = place;
                    if (car.Chauffeur != null) car.Pilot = PilotTo(car.State.Place, trip.From, place, car.Model);
                    SendTrip(trip);
                }
            }
            bool isHere = car.District.Commune.Id == trip.From && car.State.Speed < 0.5f && (trip.Client == null || trip.Client.Instance == car.Instance);
            if (car.Chauffeur != null) isHere &= car.Pilot == null;
            else isHere &= Near(car, trip.Pickup, MeetMeters);
            if (!isHere) return;
            trip.Phase = TripPhase.Waiting;
            trip.Until = now + WaitMilliseconds;
            if (trip.Guest != null) SeatGuest(trip);
            else trip.Client.Notify($"{trip.DriverName} est là. Tu peux monter.");
            SendTrip(trip);
        }

        /// <summary>Assez près d'un point, ou de la route la plus proche de ce point.</summary>
        static bool Near(Car car, MapPoint point, float meters) => StreetMap.Distance(car.State.Place, point) < meters
            || StreetMap.Distance(car.State.Place, Roads.Of(car.District.Commune.Id).ParkNear(point).Place) < meters;

        void SeatGuest(Trip trip)
        {
            int seat = FreeSeat(trip.Car);
            if (seat < 0)
            {
                trip.Driver.Notify("Il n'y a plus de place pour ton client.");
                Replace(trip, "");
                return;
            }
            trip.Guest.Car = trip.Car;
            trip.Guest.Seat = (byte)seat;
            AddNpc(trip.Car.Instance, trip.Guest);
        }

        static bool IsAboard(Trip trip) => trip.Guest != null ? trip.Guest.Car == trip.Car : trip.Client.Car == trip.Car;

        void StartRide(Trip trip, long now)
        {
            trip.Phase = TripPhase.Riding;
            trip.StartedAt = now;
            trip.Until = 0;
            if (trip.Car.Chauffeur != null) SetRoute(trip.Car);
            SendTrip(trip);
        }

        void Ride(Trip trip)
        {
            Car car = trip.Car;
            if (!IsAboard(trip))
            {
                Finish(trip, true);
                return;
            }
            if (car.District.Commune.Id != trip.To || Math.Abs(car.State.Speed) > 0.5f) return;
            if (car.Chauffeur != null ? car.Pilot == null : Near(car, trip.Drop, ArriveMeters)) Finish(trip);
        }

        /// <summary>
        /// Arrivé : le client paie, le chauffeur touche sa part, puis vient la note. Une fois monté, le client paie toute la course,
        /// même s'il descend avant ou quitte le jeu : sinon, tout le monde voyagerait gratuitement.
        /// </summary>
        void Finish(Trip trip, bool isCutShort = false)
        {
            // Un chauffeur qui traîne exprès ne retient pas son client : passé ce délai, on descend sans payer.
            if (isCutShort && trip.Driver != null && Now - trip.StartedAt > TooLongFactor * SlowRideMilliseconds * Roads.Way(trip.From, trip.To).Count)
            {
                End(trip, "Trajet trop long : tu ne paies pas.", "Trajet trop long : le client est parti sans payer.");
                return;
            }
            Player client = trip.Client, driver = trip.Driver;
            Car car = trip.Car;
            if (car.Chauffeur != null)
            {
                Stop(car);
                SendMove(car);
                // Les amis qui l'accompagnent descendent aussi.
                foreach (Player rider in car.Riders.ToArray())
                    if (rider != null)
                    {
                        StepOut(rider);
                        ShowToAll(rider);
                    }
            }
            else if (client?.Car != null && client.Car == car)
            {
                StepOut(client);
                ShowToAll(client);
            }
            if (client != null)
            {
                client.Account.World.PayRide(trip.Price, trip.WithWave, "UriGo");
                client.Notify($"{(isCutShort ? "Course arrêtée avant l'arrivée" : "Tu es à destination")}. {trip.Price} F payés {(trip.WithWave ? "avec La Vague" : "en liquide")}.");
            }
            if (driver != null && isCutShort) driver.Notify("Ton client est parti avant l'arrivée, mais il a payé.");
            if (driver != null) PayDriver(trip);
            Settle(trip);
        }

        /// <summary>La course est payée : chacun est libre, et le client peut laisser une note.</summary>
        void Settle(Trip trip)
        {
            Player client = trip.Client, driver = trip.Driver;
            trip.Rated = driver;
            Release(trip);
            trip.Driver = null;
            if (driver != null)
            {
                SendTrip(driver);
                SendLife(driver);
            }
            if (client == null)
            {
                trips.Remove(trip);
                return;
            }
            trip.Phase = TripPhase.Rating;
            trip.Until = Now + RateMilliseconds;
            SendTrip(trip);
            SendLife(client);
        }

        void PayDriver(Trip trip)
        {
            Player driver = trip.Driver;
            World world = driver.Account.World;
            int gain = Fares.Gain(trip.Price);
            bool isLate = trip.IsDelivery && Now > trip.Until;
            if (isLate) gain = Fares.Late(gain);
            if (trip.Client != null)
            {
                if (pairsDay != world.Clock.Day) pairs.Clear();
                pairsDay = world.Clock.Day;
                // Dans un sens ou dans l'autre, c'est la même paire.
                string one = driver.Account.Id, two = trip.Client.Account.Id, pair = string.CompareOrdinal(one, two) < 0 ? one + two : two + one;
                pairs.TryGetValue(pair, out int done);
                pairs[pair] = done + 1;
                gain >>= Math.Min(done, 4);
                if (done > 0) driver.Notify("Même client qu'avant : la course rapporte moins.");
            }
            world.EarnRide(gain, trip.WithWave, trip.IsDelivery ? "Livraison UriDeliver" : "Course UriGo");
            if (trip.IsDelivery) world.Garage.AddDelivery();
            else world.Garage.AddRide();
            string outcome = isLate ? "Livré en retard" : trip.IsDelivery ? "Livré" : "Course finie";
            if (trip.Guest == null)
            {
                driver.Notify($"{outcome} : +{gain} F.");
                return;
            }
            int stars = Math.Max(1, 5 - Math.Min(2, trip.Shocks) - Math.Min(1, trip.Fines) - (isLate || !trip.IsDelivery && Now - trip.StartedAt > SlowRideMilliseconds * Roads.Way(trip.From, trip.To).Count ? 1 : 0));
            int tip = stars == 5 && dice.Next(3) == 0 ? Fares.Tips[1] : 0;
            if (tip > 0) world.EarnRide(tip, trip.WithWave, "Pourboire");
            AddTakings(driver, gain + tip);
            world.Garage.Rate(stars);
            driver.Notify($"{outcome} : +{gain + tip} F, {stars} étoile{(stars > 1 ? "s" : "")}.");
        }

        /// <summary>Le joueur quitte la rue ou le jeu : ses courses s'arrêtent.</summary>
        void ForgetTrips(Player player)
        {
            player.LeavesAt = 0;
            Withdraw(player);
            Line line = LineOf(player);
            if (line != null) EndLine(line, "");
            foreach (Trip trip in trips.ToArray())
                if (trip.Driver == player) Replace(trip, "Ton chauffeur a abandonné. Un autre arrive.");
                // Une commande suit son client de la rue à sa porte.
                else if (trip.IsDelivery) continue;
                else if (trip.Client == player && trip.Phase == TripPhase.Riding) Finish(trip, true);
                else if (trip.Client == player && trip.Phase != TripPhase.Rating) End(trip, "", "Le client est parti. Course annulée.");
        }

        // ---------------------------------------------------------------- Gbaka, woro-woro et taxi

        void TakeTransport(Player player, Service service, string to)
        {
            bool isLocal = service == Service.WoroWoro;
            Commune commune = player.Account.World.City.Find(to);
            if (!isLocal && commune == null || !Fares.IsStreet(service) || service > Service.Taxi || player.Instance == null || player.Car != null || !IsOutside(player)) return;
            if (commune == player.District.Commune || TripOf(player) != null) return;
            if (isLocal && (!WoroWoro.IsIn(player.District.Commune.Id) || !TryStop(player, to, out _))) return;
            int price = StreetPrice(player, service, to);
            if (player.IsChased && service != Service.Gbaka) player.Notify("Il ne s'arrête pas : la police te suit.");
            else if (price > player.Account.World.Money) player.Notify($"Il faut {price} F en liquide.");
            else
            {
                player.Transport = service;
                player.TransportTo = to;
                player.LeavesAt = Now + Fares.Wait(service) * 1000;
                SendTrip(player);
            }
        }

        /// <summary>Depuis la carte : on paie le double d'un VTC, et l'on est dans l'autre commune.</summary>
        void FastTravel(Player player, string to, bool withWave)
        {
            World world = player.Account.World;
            Commune commune = world.City.Find(to);
            if (commune == null || player.Instance == null || !IsOutside(player)) return;
            string from = Area.ParentId(player.District.Commune.Id);
            int price = from == to ? 0 : Fares.Fast(Fares.UriGo(Roads.Between(from, to).Count, world.Clock.HourOfDay, false, Roads.Toll(from, to)));
            string problem = from == to ? "Tu es déjà là-bas" : player.IsChased ? "Pas maintenant : la police te suit" : player.Car != null ? "Descends d'abord de voiture"
                : TripOf(player) != null ? "Termine d'abord ta course ou ta commande en cours" : !world.CanPay(price, withWave) ? withWave ? "Solde La Vague insuffisant" : "Pas assez de liquide" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            world.PayRide(price, withWave, "Voyage rapide");
            bool isHome = world.HasHome && world.Commune == commune;
            District district = isHome ? HomeStreetOf(world) : DistrictOf(to);
            Leave(player);
            Enter(player, district, district.Choose(player.Account), isHome ? Doors.HomeOf(world, player.Account.Id) : (MapPoint?)null);
            SendPlace(player);
            SendTrip(player);
            player.Notify($"Te voilà {(isHome ? "devant chez toi" : $"à {commune.Name}")}. {price} F payés {(withWave ? "avec La Vague" : "en liquide")}.");
        }

        /// <summary>Depuis « Le Cercle » : on est déposé devant la porte de la planque, de chez soi comme de la rue, sans la chercher.</summary>
        void TravelToHideout(Player player, bool withWave)
        {
            World world = player.Account.World;
            GangRecord gang = GangOf(player.Account.Id);
            if (gang == null || !gang.HasHideout)
            {
                player.Notify(gang == null ? NoGangText + "." : NoHideoutText + ".");
                return;
            }
            if (world.Law.IsJailed || world.Hospital.IsWakingUp || player.Instance == null && player.Host == null && !world.HasHome || player.Instance != null && !IsOutside(player)) return;
            if (IsNear(player, gang.CommuneId, gang.Door))
            {
                player.Notify("Tu y es déjà.");
                return;
            }
            string from = player.Instance != null ? player.District.Commune.Id : player.Host != null ? player.HostCommune.Id : world.Commune.Id;
            int price = Gang.HideoutFare(from, gang.CommuneId, world.Clock.HourOfDay);
            string problem = WhyNotCalm(player) ?? (TripOf(player) != null ? "Termine d'abord ta course ou ta commande en cours"
                : !world.CanPay(price, withWave) ? withWave ? "Solde La Vague insuffisant" : "Pas assez de liquide" : null);
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            world.PayRide(price, withWave, "Voyage rapide");
            District district = DistrictOf(gang.CommuneId);
            Leave(player);
            Enter(player, district, district.Choose(player.Account), gang.Door);
            SendPlace(player);
            SendTrip(player);
            player.Notify($"Te voilà devant la planque. {price} F payés {(withWave ? "avec La Vague" : "en liquide")}.");
        }

        static int StreetPrice(Player player, Service service, string to) =>
            Fares.Street(service, service == Service.WoroWoro ? 1 : Roads.Between(player.District.Commune.Id, to).Count);

        /// <summary>Où un woro-woro dépose ce passager, dans la commune où il est.</summary>
        static bool TryStop(Player player, string to, out MapPoint stop)
        {
            string here = player.District.Commune.Id;
            StreetPlace place = WoroWoro.Find(here, to);
            World world = player.Account.World;
            bool isDoor = to == WoroWoro.Door && world.StreetId == here && world.StreetBlock == player.District.Block;
            stop = isDoor ? Doors.HomeOf(world, player.Account.Id) : place != null ? place.Entrance : default;
            return isDoor || place != null;
        }

        void Depart(Player player)
        {
            player.LeavesAt = 0;
            World world = player.Account.World;
            string from = player.District?.Commune.Id;
            if (player.Instance == null || player.Car != null || player.TransportTo == from) return;
            MapPoint place = PlaceOf(player.Walk);
            if (player.IsChased && player.Instance.Officers.Exists(officer => StreetMap.Distance(PlaceOf(officer.Walk), place) < HideMeters))
            {
                player.Notify("Le policier t'a rattrapé avant le départ.");
                SendTrip(player);
                return;
            }
            if (!world.TrySpend(StreetPrice(player, player.Transport, player.TransportTo)))
            {
                player.Notify("Pas assez de liquide.");
                SendTrip(player);
                return;
            }
            Fares.Ride(player.Transport, world.Player.Needs);
            // Monter dans un gbaka fait perdre sa trace ; il reste recherché.
            player.ChasedUntil = 0;
            if (player.Transport == Service.WoroWoro)
            {
                TryStop(player, player.TransportTo, out MapPoint stop);
                player.Seat = RemotePlayer.NoSeat;
                player.Dish = 0;
                player.Walk = Walk.Standing(stop, Now);
                ShowToAll(player);
                SendTrip(player);
                SendLife(player);
                player.Notify($"Woro-woro : arrêt {player.TransportTo}.");
                return;
            }
            District district = DistrictOf(player.TransportTo);
            Leave(player);
            Enter(player, district, district.Choose(player.Account));
            SendPlace(player);
            SendTrip(player);
            SendLife(player);
            player.Notify($"{Fares.Name(player.Transport)} : tu descends à {district.Commune.Name}.");
        }

        // ---------------------------------------------------------------- Vers les téléphones

        void SendTrip(Trip trip)
        {
            if (trip.Client != null) SendTrip(trip.Client);
            if (trip.Driver != null) SendTrip(trip.Driver);
        }

        void SendTrip(Player player)
        {
            if (player == null || !player.IsConnected) return;
            Trip trip = TripOf(player) ?? trips.Find(done => done.Client == player);
            var shown = new RemoteTrip();
            Line line = LineOf(player);
            if (line != null) shown = Describe(line);
            else if (player.LeavesAt > 0)
                shown = new RemoteTrip
                {
                    Phase = TripPhase.Queue, Service = player.Transport, From = player.District.Commune.Id, To = player.TransportTo, Until = player.LeavesAt,
                    Price = StreetPrice(player, player.Transport, player.TransportTo)
                };
            else if (trip != null)
            {
                bool isDriver = trip.Driver == player, isRiding = trip.Phase == TripPhase.Riding;
                shown = new RemoteTrip
                {
                    Phase = trip.Phase, Service = trip.Service, IsDriver = isDriver, PartnerName = isDriver ? trip.ClientName : trip.DriverName, Rating = isDriver ? 0f : trip.DriverRating,
                    CarId = trip.Car?.Id ?? "", ModelId = trip.Car?.Model.Id ?? "", Color = trip.Car?.Color ?? 0, CarCommuneId = trip.Car?.District.Commune.Id ?? "",
                    From = trip.From, To = trip.To, Price = trip.Price, WithWave = trip.WithWave, CanSkip = isRiding && trip.Car?.Chauffeur != null && !trip.IsDelivery,
                    TargetCommuneId = isRiding ? trip.To : trip.From, Target = isRiding ? trip.Drop : trip.Pickup, Until = trip.Until
                };
                if (trip.IsDelivery) DescribeDelivery(trip, shown);
            }
            player.Send(new PacketWriter(ServerMessage.Trip).Add((byte)(player.IsWorking ? 1 : 0)).Add(shown));
        }
    }
}
