using System;
using System.Collections.Generic;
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
                // Dans une commune, la circulation garde les grands axes : les petites rues des quartiers restent aux joueurs.
                RoadExit[] avenues = ways.Where(exit => Abidjan.City.Find(exit.To) != null).ToArray();
                if (avenues.Select(exit => exit.Side).Distinct().Count() > 1) ways = avenues;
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

        internal Car NewStreetCar(CarModel model, Instance street, District district, CarState start, Pilot pilot)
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
        static float RoomAhead(Car car, out bool isLight, out Car facing)
        {
            facing = null;
            isLight = false;
            // Sirène allumée, on la laisse passer.
            if (car.Suspect != null) return float.PositiveInfinity;
            float room = Crossing.RoomBefore(car.District.Commune.Id, car.State, car.Model, car.Time);
            isLight = room < LightRoomMeters;
            foreach (Car other in car.Instance.Cars)
            {
                if (other == car) continue;
                room = Math.Min(room, Drive.RoomBehind(car.State, car.Model, other.State, other.Model));
                float before = Drive.RoomFacing(car.State, car.Model, other.State, other.Model);
                // Garée là, ou nez à nez sans issue : une course finit par passer, plutôt que de laisser son client en plan.
                if (before >= room || IsClearedBy(car, other) || !car.IsTraffic && car.FacedSince > 0 && car.Time - car.FacedSince > HeldMilliseconds) continue;
                room = before;
                facing = other;
            }
            return room;
        }

        const long FaceMilliseconds = 700, SwapMilliseconds = 5000, AsideAgainMilliseconds = 1500, AsideMilliseconds = 12000;
        const float FaceRoomMeters = 2.5f, StoppedSpeed = 0.3f, PassedMeters = 1f;
        const int ComingMeters = 18;

        /// <summary>
        /// Nez à nez : les deux s'arrêtent, puis l'une recule et se range pour laisser passer l'autre. Celle du jeu cède toujours à un joueur ;
        /// entre deux voitures du jeu, la dernière arrivée, puis l'autre si la première n'a pas la place.
        /// </summary>
        static void SettleFacing(Car car, Car facing, float room, Roads roads)
        {
            if (car.Pilot.IsGivingWay)
            {
                if (IsPast(car, car.GivesWayTo) || car.Time - car.AsideSince > AsideMilliseconds)
                {
                    car.Pilot.Resume(car.State, car.Time);
                    car.GivesWayTo = null;
                    car.FacedSince = 0;
                }
                return;
            }
            if (facing == null || room > FaceRoomMeters || Math.Abs(car.State.Speed) > StoppedSpeed)
            {
                if (facing == null) car.FacedSince = 0;
                return;
            }
            if (car.FacedSince == 0) car.FacedSince = car.Time;
            long waited = car.Time - car.FacedSince;
            if (waited < FaceMilliseconds || car.Time < car.NextGiveWay || Math.Abs(facing.State.Speed) > StoppedSpeed || facing.Pilot?.IsGivingWay == true) return;
            bool isLast = facing.Pilot == null || car.StreetId.Length != facing.StreetId.Length ? facing.Pilot == null || car.StreetId.Length > facing.StreetId.Length : string.CompareOrdinal(car.StreetId, facing.StreetId) > 0;
            if (!isLast && waited < SwapMilliseconds) return;
            car.NextGiveWay = car.Time + AsideAgainMilliseconds;
            List<CarState> coming = facing.Pilot?.Coming(ComingMeters) ?? Straight(facing.State);
            coming.Add(facing.State);
            List<Car> others = car.Instance.Cars.Where(other => other != car && StreetMap.Distance(other.State.Place, car.State.Place) < FarMeters).ToList();
            if (!car.Pilot.GiveWay(car.State, car.Model, roads, car.Time, coming, facing.Model, place => !others.Exists(other => Drive.Touch(place, car.Model, other.State, other.Model, 0f)))) return;
            car.GivesWayTo = facing;
            car.AsideSince = car.Time;
        }

        /// <summary>Vrai si l'autre s'est déjà rangée pour elle : on regarde son vrai chemin, et plus un couloir tout droit.</summary>
        static bool IsClearedBy(Car car, Car other)
        {
            const float spare = 0.05f;
            return other.GivesWayTo == car && other.Pilot?.IsGivingWay == true && Math.Abs(other.State.Speed) < StoppedSpeed && car.Pilot != null
                && !car.Pilot.Coming(ComingMeters).Exists(place => Drive.Touch(place, car.Model, other.State, other.Model, spare));
        }

        static List<CarState> Straight(CarState car)
        {
            MapPoint ahead = CarState.Direction(car.Heading);
            var places = new List<CarState>();
            for (int meters = 1; meters < ComingMeters; meters++) places.Add(new CarState { X = car.X + ahead.X * meters, Y = car.Y + ahead.Y * meters, Heading = car.Heading });
            return places;
        }

        /// <summary>Vrai si l'autre a dépassé la voiture rangée, ou n'est plus là.</summary>
        static bool IsPast(Car car, Car other)
        {
            if (other == null || other.Instance != car.Instance || !car.Instance.Cars.Contains(other)) return true;
            MapPoint ahead = CarState.Direction(other.State.Heading);
            float forward = (car.State.X - other.State.X) * ahead.X + (car.State.Y - other.State.Y) * ahead.Y;
            return forward < -(car.Model.HalfLength + PassedMeters) || StreetMap.Distance(car.State.Place, other.State.Place) > FarMeters;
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
