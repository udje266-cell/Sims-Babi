using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// La police en voiture. Une patrouille passe de temps en temps dans la circulation ; quand un joueur recherché fuit au volant,
    /// une autre arrive, sirène allumée, et le suit d'une commune à l'autre jusqu'à ce qu'il la sème ou s'arrête.
    /// </summary>
    public sealed partial class GameServer
    {
        const float PatrolSightMeters = 26f, BlockMeters = 6f, BlockedSpeed = 1f, AimMeters = 4f, PursuitSpeed = 12.5f;
        const int FollowMilliseconds = 3000, PatrolOdds = 8, TwoPatrols = 3;

        void TickPatrols(Instance street, long now)
        {
            foreach (Car car in street.Cars.ToArray())
                if (car.IsTraffic && car.Model.IsPolice) Pursue(car, now);
            foreach (Player player in street.Players.ToArray())
            {
                if (!player.IsChased || player.Car == null || player.Car.Driver != player) continue;
                if (player.PatrolAt == 0) player.PatrolAt = now + FollowMilliseconds;
                if (now < player.PatrolAt || street.Cars.Count(car => car.Suspect == player) >= (player.ShownWanted < TwoPatrols ? 1 : 2)) continue;
                player.PatrolAt = now + FollowMilliseconds;
                AddPatrol(street, player);
            }
        }

        void AddPatrol(Instance street, Player suspect)
        {
            string commune = suspect.District.Commune.Id;
            Roads roads = Roads.Of(commune);
            // Elle arrive derrière lui s'il vient de changer de commune, sinon par la route la plus proche.
            string from = suspect.CameFrom.Length > 0 ? suspect.CameFrom : roads.ExitTo(null, suspect.Car.State.Place).To;
            Car car = NewStreetCar(CarModel.Police, street, suspect.District, roads.ArriveFrom(from, EntrySpeed), null);
            car.Suspect = suspect;
            car.PilotColor = RemoteCar.SirenOn;
            ShowCar(car);
        }

        /// <summary>Repère, suit, puis arrête celui qui ne roule plus.</summary>
        void Pursue(Car car, long now)
        {
            Instance street = car.Instance;
            StreetMap plan = StreetMap.Of(car.District.Commune.Id);
            MapPoint place = car.State.Place;
            bool wasPursuing = car.Suspect != null;
            Player seen = Nearest(street, place, PatrolSightMeters, player => player.ShownWanted > 0 && !IsHidden(player, plan, place, now));
            if (seen != null) car.Suspect = seen;
            else if (car.Suspect != null && (car.Suspect.Instance != street || !car.Suspect.IsChased)) car.Suspect = null;

            Player suspect = car.Suspect;
            if (suspect == null)
            {
                if (wasPursuing) DriveAway(car);
                return;
            }
            if (!wasPursuing)
            {
                car.PilotColor = RemoteCar.SirenOn;
                ShowCar(car);
            }
            if (seen != null) KeepChasing(street, seen, now, "La police t'a vu ! Sème-la, ou arrête-toi et rends-toi.");

            MapPoint target = PlaceOf(suspect.Walk);
            bool isStopped = suspect.Car == null || Math.Abs(suspect.Car.State.Speed) < BlockedSpeed;
            if (isStopped && StreetMap.Distance(place, target) < BlockMeters)
            {
                car.State.Speed = 0f;
                car.Pilot = null;
                if (car.CloseSince == 0) car.CloseSince = now;
                if (now - car.CloseSince < HoldMilliseconds) return;
                DriveAway(car);
                Imprison(suspect, "La police t'a bloqué la route.");
                return;
            }
            car.CloseSince = 0;
            // Un nouveau trajet lui ferait oublier sa manœuvre : elle n'en change qu'en roulant, si le joueur a bougé.
            bool isDone = car.Pilot == null || car.Pilot.IsDone(car.State);
            if (!isDone && (now < car.NextPath || Math.Abs(car.State.Speed) < BlockedSpeed || StreetMap.Distance(target, car.Aim) < AimMeters)) return;
            car.NextPath = now + PathMilliseconds;
            car.Aim = target;
            car.Pilot = PilotTo(place, car.District.Commune.Id, target, car.Model);
            car.Pilot.Cruise = PursuitSpeed;
        }

        /// <summary>Semée, ou son travail fait : elle éteint la sirène et s'en va.</summary>
        void DriveAway(Car car)
        {
            Roads roads = Roads.Of(car.District.Commune.Id);
            car.Suspect = null;
            car.CloseSince = 0;
            car.PilotColor = RemoteCar.SirenOff;
            car.Pilot = new Pilot(roads.KeepRight(roads.RouteOut(car.State.Place, roads.ExitTo(null, car.State.Place)), car.Model, true));
            ShowCar(car);
        }

        /// <summary>Un policier à pied, ou une patrouille du jeu, à portée de vue. Une patrouille conduite par un joueur verbalise elle-même.</summary>
        bool IsPoliceNear(Instance street, MapPoint place) =>
            street.Officers.Exists(officer => StreetMap.Distance(PlaceOf(officer.Walk), place) < SightMeters)
            || street.Cars.Exists(car => car.IsTraffic && car.Model.IsPolice && StreetMap.Distance(car.State.Place, place) < SightMeters);
    }
}
