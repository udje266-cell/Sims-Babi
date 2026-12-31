using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Des gens au bord de la route, qui attendent un gbaka ou un woro-woro.</summary>
    public sealed class LineStop
    {
        public MapPoint Place;
        public int Count;
        public Instance Street;
        public List<Npc> People = new List<Npc>();
    }

    /// <summary>Une ligne entre deux communes voisines, ou entre deux lieux de la commune pour un woro-woro, faite dans les deux sens jusqu'à ce que le chauffeur s'arrête.</summary>
    public sealed class Line
    {
        public Player Driver;
        public Car Car;
        public string From, To, CommuneId;
        public readonly List<LineStop> Stops = new List<LineStop>();
        public int Aboard, Shocks;

        /// <summary>L'arrêt où l'on monte en ce moment, et la fin de la montée.</summary>
        public LineStop Boarding;
        public long Until;

        /// <summary>Où tout le monde descend.</summary>
        public MapPoint Drop;
        public Service Service => Car.Model.Line;

        /// <summary>From et To sont alors des lieux de la commune.</summary>
        public bool IsLocal => Service == Service.WoroWoro;
        public int Price => Aboard * Fares.Street(Service, 1);
    }

    /// <summary>Le gbaka et le woro-woro comme outils de travail : on ramasse des passagers du jeu, et ils paient à l'arrivée.</summary>
    public sealed partial class GameServer
    {
        const int BoardMilliseconds = 1200, BoardOneMilliseconds = 350, ShownPeople = 3, RoughShocks = 2, FirstStopMeters = 12;

        readonly List<Line> lines = new List<Line>();

        Line LineOf(Player player) => lines.Find(line => line.Driver == player);

        void StartLine(Player player, string to)
        {
            Car car = player.Car;
            string problem = car == null || car.Driver != player || !car.Model.IsWork ? "Prends d'abord le volant d'un gbaka ou d'un woro-woro"
                : car.Garage.IsRentOver ? "Ta journée de location est finie" : car.District.Area != null ? "Les lignes partent du centre de la commune" : player.IsChased ? "Personne ne monte : la police te suit" : HasNoMoreGuests(player, WoroWoro.StaysHome(car.Model) ? Service.WoroWoro : Service.Gbaka) ? NoMoreGuests : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            string from = car.District.Commune.Id;
            bool isLocal = WoroWoro.StaysHome(car.Model);
            StreetPlace end = isLocal ? WoroWoro.Find(from, to) : null;
            if (LineOf(player) != null || TripOf(player) != null || (isLocal ? end == null : Abidjan.City.Find(to) == null || !Roads.Of(from).Exits.Any(exit => exit.To == to))) return;
            if (isLocal) from = WoroWoro.Opposite(from, end).Name;
            var line = new Line { CommuneId = car.District.Commune.Id, Driver = player, Car = car, From = from, To = to };
            car.Line = line;
            lines.Add(line);
            FillStops(line);
        }

        /// <summary>Pose des gens le long du trajet, et prévoit où ils descendront.</summary>
        void FillStops(Line line)
        {
            Car car = line.Car;
            string here = car.District.Commune.Id;
            Roads roads = Roads.Of(here);
            line.Drop = line.IsLocal ? roads.ParkNear(WoroWoro.Find(here, line.To).Entrance, car.Model).Place : Roads.Of(line.To).ParkNear(StreetMap.Of(line.To).Spawn, car.Model).Place;
            MapPoint[] path = roads.KeepRight(line.IsLocal ? roads.Route(car.State.Place, line.Drop) : roads.RouteOut(car.State.Place, roads.ExitTo(line.To, car.State.Place)), car.Model, !line.IsLocal);
            int count = Fares.Stops(line.Service), last = path.Length - 1 - (line.IsLocal ? 0 : Roads.BeyondExit), first = Math.Min(FirstStopMeters, last / 3), most = Fares.MaxWaiting(line.Service, line.Driver.Account.World.Clock.HourOfDay);
            for (int i = 0; i < count; i++)
            {
                int index = first + (last - first) * i / count;
                if (index <= 0 || index >= last) continue;
                var stop = new LineStop { Place = path[index], Count = 1 + dice.Next(most), Street = car.Instance };
                float heading = Pilot.Heading(path[index], path[index + 1], 0f);
                MapPoint ahead = CarState.Direction(heading);
                for (int person = 0; person < Math.Min(stop.Count, ShownPeople); person++)
                {
                    // Un mètre à droite de la voie : une voiture qui passe ne freine pas pour eux.
                    var beside = new CarState { X = path[index].X + ahead.Y + ahead.X * person * 0.8f, Y = path[index].Y - ahead.X + ahead.Y * person * 0.8f, Heading = heading };
                    Npc npc = NewNpc(roads.StepOut(beside, 1));
                    stop.People.Add(npc);
                    AddNpc(stop.Street, npc);
                }
                line.Stops.Add(stop);
            }
            SendTrip(line.Driver);
        }

        static void ClearStop(Line line, LineStop stop)
        {
            foreach (Npc npc in stop.People) RemoveNpc(stop.Street, npc);
            line.Stops.Remove(stop);
            if (line.Boarding == stop) line.Boarding = null;
        }

        static void ClearStops(Line line)
        {
            foreach (LineStop stop in line.Stops.ToArray()) ClearStop(line, stop);
        }

        void EndLine(Line line, string message)
        {
            ClearStops(line);
            lines.Remove(line);
            line.Car.Line = null;
            if (message.Length > 0) line.Driver.Notify(message);
            SendTrip(line.Driver);
        }

        void TickLines(long now)
        {
            foreach (Line line in lines.ToArray())
            {
                Car car = line.Car;
                Player driver = line.Driver;
                bool isLost = !driver.IsConnected && now - driver.LostAt > LostMilliseconds;
                if (isLost || driver.Car != car || car.Driver != driver || driver.Instance == null)
                {
                    EndLine(line, line.Aboard > 0 ? "Tu as quitté le volant : tes passagers sont partis sans payer." : "");
                    continue;
                }
                string here = car.District.Commune.Id;
                if (line.IsLocal ? here != line.CommuneId : here != line.From && here != line.To)
                {
                    EndLine(line, line.Aboard > 0 ? "Ce n'est pas la ligne ! Tes passagers descendent sans payer." : "Tu as quitté ta ligne.");
                    continue;
                }
                if (here == line.To && line.Stops.Count > 0)
                {
                    ClearStops(line);
                    SendTrip(driver);
                }
                bool isStopped = Math.Abs(car.State.Speed) < 0.5f, isThere = isStopped && Near(car, line.Drop, ArriveMeters);
                // Dans la commune, on peut passer un arrêt et aller droit au bout.
                if (line.IsLocal && isThere && line.Aboard > 0 && line.Boarding == null && !line.Stops.Exists(stop => Near(car, stop.Place, MeetMeters))) ClearStops(line);
                if (line.IsLocal ? line.Stops.Count > 0 : here == line.From) TickBoarding(line, isStopped, now);
                else if (isThere) Arrive(line);
            }
        }

        /// <summary>On monte à l'arrêt, tant qu'il reste de la place et que la voiture ne bouge pas.</summary>
        void TickBoarding(Line line, bool isStopped, long now)
        {
            Car car = line.Car;
            if (line.Boarding == null)
            {
                if (!isStopped) return;
                LineStop stop = line.Stops.Find(other => Near(car, other.Place, MeetMeters));
                if (stop == null) return;
                if (line.Driver.IsChased)
                {
                    line.Driver.Notify("La police te suit : personne ne veut monter.");
                    ClearStop(line, stop);
                    SendTrip(line.Driver);
                    return;
                }
                line.Boarding = stop;
                line.Until = now + BoardMilliseconds + stop.Count * BoardOneMilliseconds;
                SendTrip(line.Driver);
                return;
            }
            if (!isStopped)
            {
                line.Boarding = null;
                SendTrip(line.Driver);
                return;
            }
            if (now < line.Until) return;
            int friends = car.Riders.Count(rider => rider != null) - 1, free = car.Model.Places - line.Aboard - friends;
            line.Aboard += Math.Max(0, Math.Min(free, line.Boarding.Count));
            ClearStop(line, line.Boarding);
            // Plein : les autres arrêts attendront le suivant.
            if (line.Aboard + friends >= car.Model.Places) ClearStops(line);
            SendTrip(line.Driver);
        }

        /// <summary>Tout le monde descend et paie, puis la ligne repart dans l'autre sens.</summary>
        void Arrive(Line line)
        {
            Player driver = line.Driver;
            int people = line.Aboard, pay = line.Price;
            bool isRough = line.Shocks > RoughShocks;
            if (isRough) pay = Fares.Shaken(pay);
            if (people > 0)
            {
                driver.Account.World.EarnRide(pay, false, Fares.Name(line.Service));
                AddTakings(driver, pay);
                driver.Notify($"{people} passager{(people > 1 ? "s" : "")}, +{pay} F{(isRough ? ". Trop secoués, ils ont payé moins" : "")}.");
                SendLife(driver);
            }
            line.Aboard = line.Shocks = 0;
            if (HasNoMoreGuests(driver, line.Service))
            {
                EndLine(line, NoMoreGuests + ", heure du jeu.");
                return;
            }
            (line.From, line.To) = (line.To, line.From);
            FillStops(line);
        }

        static RemoteTrip Describe(Line line)
        {
            LineStop next = line.Boarding ?? line.Stops.FirstOrDefault();
            string here = line.Car.District.Commune.Id;
            return new RemoteTrip
            {
                Phase = line.Boarding != null ? TripPhase.Waiting : next != null ? TripPhase.Coming : TripPhase.Riding, Service = line.Service, IsDriver = true, CarId = line.Car.Id, ModelId = line.Car.Model.Id,
                CarCommuneId = here, From = line.From, To = line.To, Price = line.Price, TargetCommuneId = line.IsLocal ? here : next != null ? line.From : line.To, Target = next?.Place ?? line.Drop,
                Until = line.Boarding != null ? line.Until : 0, Aboard = (byte)line.Aboard, Places = (byte)line.Car.Model.Places, Waiting = (byte)(next?.Count ?? 0)
            };
        }
    }
}
