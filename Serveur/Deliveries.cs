using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// UriDeliver. Le livreur prend la commande au maquis, puis s'arrête à la porte du client, ou là où il est dans la rue. Il n'entre jamais.
    /// Recherche du livreur, annulation, note et paiement sont ceux des courses.
    /// </summary>
    public sealed partial class GameServer
    {
        const int CookMilliseconds = 12000, DeliverMilliseconds = 90000, LateMilliseconds = 180000, PlaceMilliseconds = 1500;
        const float DropMeters = 10f, MotoMetersPerSecond = 7f;
        const string MotoId = "cryptonne";

        /// <summary>Où livrer ce client : sa porte s'il est chez lui, sa place dans la rue sinon. Faux en visite et en prison.</summary>
        bool FindEater(Player player, out string communeId, out MapPoint place)
        {
            communeId = "";
            place = default;
            World world = player.Account.World;
            if (world.Law.IsJailed || player.Host != null) return false;
            if (player.Instance != null)
            {
                communeId = player.District.Commune.Id;
                place = PlaceOf(player.Walk);
                return true;
            }
            if (!world.HasHome) return false;
            communeId = world.StreetId;
            place = Doors.HomeOf(world, player.Account.Id);
            return true;
        }

        void OrderMeal(Player player, string text, bool withWave)
        {
            int bar = text.IndexOf('|');
            if (bar < 0) return;
            World world = player.Account.World;
            if (!FindEater(player, out string commune, out MapPoint place))
            {
                player.Notify("Commande depuis chez toi ou dans la rue.");
                return;
            }
            Kitchen kitchen = Kitchen.Find(commune, text.Substring(0, bar));
            string meal = text.Substring(bar + 1);
            List<Dish> dishes = kitchen?.Read(meal);
            if (dishes == null) return;
            int food = DishPriceIn(commune, Kitchen.PriceOf(dishes)), price = Fares.Delivery(StreetMap.Distance(kitchen.Stop, place), world.Clock.HourOfDay);
            string problem = !world.Phone.IsSmart || !world.Phone.HasSim ? "Il faut un téléphone à applications et une puce" : TripOf(player) != null || player.LeavesAt > 0 ? "Termine d'abord ta course ou ta commande en cours"
                : player.IsChased ? "Aucun livreur ne vient : la police te suit" : !world.CanPay(price + food, withWave) ? withWave ? "Solde La Vague insuffisant" : "Pas assez de liquide" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (!world.Phone.UseApp()) return;
            trips.RemoveAll(old => old.Client == player);
            var trip = new Trip
            {
                Id = ++lastTrip, Service = Service.UriDeliver, Client = player, From = commune, To = commune, Kitchen = kitchen, Meal = meal, Food = food, Price = price, WithWave = withWave,
                Pickup = kitchen.Stop, Drop = place, Place = kitchen.Stop
            };
            trips.Add(trip);
            Search(trip);
        }

        /// <summary>Quelqu'un du quartier a faim : une livraison pour un joueur à moto.</summary>
        void CallHungryGuest(Player driver)
        {
            string commune = driver.District.Commune.Id;
            IReadOnlyList<Kitchen> kitchens = Kitchen.Of(commune);
            IReadOnlyList<MapPoint> doors = Doors.Of(StreetMap.Of(commune));
            if (kitchens.Count == 0 || doors.Count == 0) return;
            Kitchen kitchen = kitchens[dice.Next(kitchens.Count)];
            Dish[] menu = kitchen.Menu.ToArray(), dishes = { menu[dice.Next(menu.Length)], menu[dice.Next(menu.Length)] };
            Npc guest = NewNpc(doors[dice.Next(doors.Count)]);
            MapPoint door = PlaceOf(guest.Walk);
            var trip = new Trip
            {
                Id = ++lastTrip, Service = Service.UriDeliver, Guest = guest, From = commune, To = commune, Kitchen = kitchen, Meal = Kitchen.Write(dishes), Food = Kitchen.PriceOf(dishes),
                Price = Fares.Delivery(StreetMap.Distance(kitchen.Stop, door), driver.Account.World.Clock.HourOfDay), WithWave = dice.Next(5) < 2,
                Pickup = kitchen.Stop, Drop = door, Place = kitchen.Stop, Until = Now + SearchMilliseconds
            };
            trips.Add(trip);
            trip.Asked.Add(driver.Account.Id);
            driver.Offered = trip;
            SendOffer(driver);
        }

        /// <summary>Personne n'a accepté : un livreur du jeu attend que le plat soit prêt.</summary>
        void SendCourier(Trip trip)
        {
            trip.Driver = null;
            trip.Car = null;
            trip.Path = null;
            trip.Place = trip.Pickup;
            trip.DriverName = NpcNames[dice.Next(NpcNames.Length)];
            trip.DriverRating = 4.3f + dice.Next(7) / 10f;
            trip.Phase = TripPhase.Coming;
            trip.Until = Now + CookMilliseconds;
            trip.Client.Notify($"{trip.Kitchen.Name} prépare ta commande. {trip.DriverName} te l'apporte.");
            SendTrip(trip);
        }

        void TickDelivery(Trip trip, long now)
        {
            if (trip.Client != null && !FollowEater(trip)) return;
            if (trip.Driver != null) Deliver(trip, now);
            else if (trip.Phase == TripPhase.Coming)
            {
                if (now >= trip.Until) TakeAway(trip, now);
            }
            else if (trip.Client.Instance != null) RideMoto(trip, now);
            else RideUnseen(trip, now);
        }

        /// <summary>Le client a pu bouger, sortir ou rentrer. Faux s'il est parti trop loin.</summary>
        bool FollowEater(Trip trip)
        {
            if (!FindEater(trip.Client, out string commune, out MapPoint place) || commune != trip.To)
            {
                End(trip, "Tu as quitté la commune : ta commande est annulée.", "Le client est parti : la commande est annulée.");
                return false;
            }
            if (StreetMap.Distance(place, trip.Drop) < MovedMeters) return true;
            trip.Drop = place;
            trip.Path = null;
            if (trip.Car?.Chauffeur != null) SetRoute(trip.Car);
            SendTrip(trip);
            return true;
        }

        /// <summary>Le plat quitte le maquis.</summary>
        void TakeAway(Trip trip, long now)
        {
            trip.Phase = TripPhase.Riding;
            trip.StartedAt = now;
            trip.Until = now + DeliverMilliseconds;
            trip.Client?.Notify("Ta commande est en route.");
            SendTrip(trip);
        }

        /// <summary>Un joueur livre : il s'arrête au maquis, puis chez le client.</summary>
        void Deliver(Trip trip, long now)
        {
            Car car = trip.Car;
            trip.Place = car.State.Place;
            if (trip.Client != null && trip.Client.Instance != car.Instance) SendCourierPlace(trip, now);
            if (car.District.Commune.Id != trip.From || Math.Abs(car.State.Speed) > 0.5f) return;
            if (trip.Phase == TripPhase.Coming)
            {
                if (!Near(car, trip.Pickup, MeetMeters)) return;
                trip.Driver.Notify($"Commande prise : {MealText(trip.Meal)}.");
                TakeAway(trip, now);
            }
            else if (Near(car, trip.Drop, DropMeters)) HandOver(trip);
        }

        /// <summary>Le client est dans la rue : il voit la moto venir.</summary>
        void RideMoto(Trip trip, long now)
        {
            Instance street = trip.Client.Instance;
            if (trip.Car != null && trip.Car.Instance != street)
            {
                RemovePilot(trip.Car);
                LoseMoto(trip);
            }
            if (trip.Car == null)
            {
                Roads roads = Roads.Of(trip.To);
                CarModel model = CarModel.Find(MotoId);
                CarState start = roads.ParkNear(trip.Place);
                Npc courier = NewNpc(start.Place);
                courier.Name = trip.DriverName;
                var car = new Car
                {
                    Chauffeur = courier, Model = model, PilotColor = (byte)dice.Next(Garage.ColorCount), Instance = street, District = trip.Client.District,
                    Riders = new Player[model.Seats], State = start, Time = now, HeardAt = now, Trip = trip
                };
                courier.Car = car;
                pilots.Add(car);
                street.Cars.Add(car);
                trip.Car = car;
                SetRoute(car);
                ShowCar(car);
                AddNpc(street, courier);
                SendTrip(trip);
                return;
            }
            trip.Place = trip.Car.State.Place;
            if (trip.Car.Pilot != null) return;
            // Trop long pour un livreur du jeu, ou déjà arrivé : le plat est remis.
            if (Near(trip.Car, trip.Drop, DropMeters) || now > trip.Until + LateMilliseconds) HandOver(trip);
            else SetRoute(trip.Car);
        }

        /// <summary>Le client est chez lui : personne ne voit la moto, sa place se calcule sur le chemin.</summary>
        void RideUnseen(Trip trip, long now)
        {
            if (trip.Car != null)
            {
                trip.Place = trip.Car.State.Place;
                RemovePilot(trip.Car);
                LoseMoto(trip);
            }
            if (trip.Path == null)
            {
                trip.Path = Roads.Of(trip.To).Route(trip.Place, trip.Drop);
                trip.PathAt = now;
            }
            int meter = (int)((now - trip.PathAt) / 1000f * MotoMetersPerSecond);
            trip.Place = trip.Path[Math.Min(meter, trip.Path.Length - 1)];
            if (meter >= trip.Path.Length - 1) HandOver(trip);
            else SendCourierPlace(trip, now);
        }

        static void LoseMoto(Trip trip)
        {
            trip.Place = trip.Car?.State.Place ?? trip.Place;
            trip.Car = null;
            trip.Path = null;
        }

        /// <summary>Le client suit la moto sur le plan de son téléphone.</summary>
        void SendCourierPlace(Trip trip, long now)
        {
            if (now < trip.NextLook) return;
            trip.NextLook = now + PlaceMilliseconds;
            SendTrip(trip.Client);
        }

        /// <summary>À la porte : le client paie, et mange.</summary>
        void HandOver(Trip trip)
        {
            Player client = trip.Client;
            if (client != null)
            {
                int total = trip.Price + trip.Food;
                client.Account.World.EatDelivered(Kitchen.DishesOf(trip.Meal), total, trip.WithWave);
                client.Notify($"{MealText(trip.Meal)} : bon appétit ! {total} F payés {(trip.WithWave ? "avec La Vague" : "en liquide")}.");
            }
            if (trip.Driver != null) PayDriver(trip);
            Settle(trip);
        }

        /// <summary>Le client quitte le jeu : sa commande s'arrête là.</summary>
        void ForgetMeals(Player player)
        {
            foreach (Trip trip in trips.ToArray())
                if (trip.IsDelivery && trip.Client == player && trip.Phase != TripPhase.Rating) End(trip, "", "Le client est parti : la commande est annulée.");
        }

        static string MealText(string meal) => string.Join(", ", Kitchen.DishesOf(meal).Select(dish => dish.Name));

        void DescribeDelivery(Trip trip, RemoteTrip shown)
        {
            shown.Kitchen = trip.Kitchen.Name;
            shown.Meal = trip.Meal;
            shown.Food = trip.Food;
            shown.Place = trip.Car?.State.Place ?? trip.Place;
            // Le livreur vise le bord de la route, pas le fond de la cour.
            if (shown.IsDriver && trip.Phase == TripPhase.Riding) shown.Target = Roads.Of(trip.To).ParkNear(trip.Drop).Place;
        }
    }
}
