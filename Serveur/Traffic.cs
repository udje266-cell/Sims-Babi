using System;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// La circulation : gbakas et taxis du jeu traversent les rues où il y a quelqu'un, plus nombreux aux heures de bouchons.
    /// Les woro-woros vont d'un coin à l'autre de leur commune.
    /// Ils s'arrêtent aux feux et derrière la voiture qui précède. Et le péage du pont, entre Cocody et Marcory.
    /// </summary>
    public sealed partial class GameServer
    {
        const int NightTraffic = 1, DayTraffic = 3, JamTraffic = 7, WideStreet = 120;
        const int TrafficMilliseconds = 1500;
        const float SpawnRoomMeters = 9f, FarMeters = 25f;

        /// <summary>Les essais la coupent pour compter les voitures.</summary>
        public bool HasTraffic = true;

        void TickTraffic(long now)
        {
            if (!HasTraffic) return;
            foreach (District district in districts.Values)
            {
                if (district.Instances.Count == 0) continue;
                Roads roads = Roads.Of(district.Commune.Id);
                RoadExit[] ways = roads.Exits.Where(exit => exit.IsOnRoad).ToArray();
                // Sans deuxième sortie, une voiture ne ferait que tourner en rond.
                if (ways.Length < 2) continue;
                foreach (Instance street in district.Instances)
                {
                    if (now < street.NextTraffic || street.Players.Count == 0) continue;
                    street.NextTraffic = now + TrafficMilliseconds;
                    if (street.Cars.Count(car => car.IsTraffic) < WantedTraffic(street, district.Commune.Id)) AddTraffic(district, street, roads, ways);
                }
            }
        }

        static int WantedTraffic(Instance street, string communeId)
        {
            float hour = street.Players[0].Account.World.Clock.HourOfDay;
            int wanted = Fares.IsJam(hour) ? JamTraffic : Fares.IsNight(hour) ? NightTraffic : DayTraffic;
            return StreetMap.Of(communeId).Width >= WideStreet ? wanted * 2 : wanted;
        }

        void AddTraffic(District district, Instance street, Roads roads, RoadExit[] ways)
        {
            RoadExit from = ways[dice.Next(ways.Length)], to = ways[dice.Next(ways.Length)];
            // Pas de demi-tour : deux routes du même côté mènent souvent au même endroit.
            if (from.Side == to.Side) return;
            CarModel model = dice.Next(PatrolOdds) == 0 ? CarModel.Police : CarModel.Street[dice.Next(CarModel.Street.Length)];
            if (model.File == WoroWoro.Yellow)
            {
                if (WoroWoro.IsIn(district.Commune.Id)) AddWoroWoro(model, district, street, roads);
                return;
            }
            CarState start = roads.ArriveFrom(from.To, EntrySpeed);
            if (street.Cars.Exists(other => StreetMap.Distance(other.State.Place, start.Place) < SpawnRoomMeters)) return;
            ShowCar(NewStreetCar(model, street, district, start, new Pilot(roads.KeepRight(roads.RouteOut(start.Place, to), model, true))));
        }

        /// <summary>Il part d'une place loin des joueurs et se gare loin d'eux.</summary>
        void AddWoroWoro(CarModel model, District district, Instance street, Roads roads)
        {
            MapPoint near = PlaceOf(street.Players[0].Walk);
            CarState start = roads.AnySpot(dice, near, FarMeters), end = roads.AnySpot(dice, near, FarMeters);
            if (StreetMap.Distance(start.Place, end.Place) < FarMeters || street.Cars.Exists(other => StreetMap.Distance(other.State.Place, start.Place) < SpawnRoomMeters)) return;
            ShowCar(NewStreetCar(model, street, district, start, PilotTo(start.Place, district.Commune.Id, end.Place, model)));
        }

        Car NewStreetCar(CarModel model, Instance street, District district, CarState start, Pilot pilot)
        {
            var car = new Car
            {
                StreetId = $"{RemotePlayer.NpcPrefix}auto-{++lastNpc}", Model = model, Instance = street, District = district, Riders = Array.Empty<Player>(), State = start, Time = Now, HeardAt = Now, Pilot = pilot
            };
            pilots.Add(car);
            street.Cars.Add(car);
            return car;
        }

        const float EntrySpeed = 6f;

        /// <summary>La place libre devant une voiture du jeu : un feu, ou une autre voiture.</summary>
        static float RoomAhead(Car car, out bool isLight)
        {
            isLight = false;
            // Sirène allumée, on la laisse passer.
            if (car.Suspect != null) return float.PositiveInfinity;
            float room = Crossing.RoomBefore(car.District.Commune.Id, car.State, car.Model, car.Time);
            isLight = room < LightRoomMeters;
            foreach (Car other in car.Instance.Cars)
                if (other != car) room = Math.Min(room, Drive.RoomBehind(car.State, car.Model, other.State, other.Model));
            return room;
        }

        const float LightRoomMeters = 3f;

        /// <summary>Un joueur grille un feu : amende si un policier est là, et le client du jeu le sent passer.</summary>
        void RunRed(Car car, long now)
        {
            if (car.Trip != null) car.Trip.Shocks++;
            FineIfSeen(car, now, OffenceKind.RedLight, "Feu rouge grillé");
        }

        /// <summary>Le pont à péage : les voitures paient ; les motos et les voitures de service passent.</summary>
        static void PayToll(Car car, string from, string to)
        {
            int toll = car.Model.IsMoto || car.IsService || car.Driver == null ? 0 : Roads.Toll(from, to);
            if (toll == 0) return;
            World world = car.Driver.Account.World;
            world.PayRide(toll, !world.CanPay(toll, false) && world.CanPay(toll, true), "Péage");
            car.Driver.Notify($"Péage du pont : {toll} F.");
        }
    }
}
