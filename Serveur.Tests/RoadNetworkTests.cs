using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les quartiers se suivent par la route, sans bouton : aller, retour, place sur la chaussée, GPS et tranches.</summary>
    public sealed partial class ServerTests
    {
        static IEnumerable<string> AllStreets => Communes.Concat(Abidjan.City.Areas.Where(area => !area.IsCenter).Select(area => area.Id));

        static IEnumerable<string> OpenAreas => Abidjan.City.Areas.Where(area => Roads.Of(area.Id).Exits.Count > 0).Select(area => area.Id);

        [Test]
        public void RoadNetwork_EveryExit_ComesBackByTheSameRoad([ValueSource(nameof(Communes))] string town)
        {
            var wrong = new List<string>();
            foreach (string id in AllStreets.Where(id => Area.ParentId(id) == town))
            {
                Roads roads = Roads.Of(id);
                // Entre deux communes, un boulevard peut mener à une seule route : seul le retour compte.
                foreach (RoadExit exit in roads.Exits.Where(exit => Area.ParentId(exit.To) == town))
                {
                    Passage passage = roads.PassageOf(exit);
                    if (passage == null || Abidjan.City.FindPlace(exit.To) == null)
                    {
                        wrong.Add($"{id} {exit.Side} vers {exit.To} : pas de retour");
                        continue;
                    }
                    if (Roads.Of(exit.To).PassageOf(passage.In).In != exit) wrong.Add($"{id} {exit.Side} vers {exit.To} : on revient par une autre route");
                    foreach (CarModel model in new[] { CarModel.Find("karite") ?? CarModel.All[0], CarModel.All.First(car => car.Line == Service.Gbaka) })
                    {
                        MapPoint way = CarState.Direction(exit.Heading);
                        float right = Math.Min(exit.Width / 4f, exit.Width / 2f - model.HalfWidth - 0.3f);
                        var car = new CarState { X = exit.Place.X + way.X * 0.2f + way.Y * right, Y = exit.Place.Y + way.Y * 0.2f - way.X * right, Heading = exit.Heading, Speed = 8f };
                        CarState next = Roads.Pass(roads, exit, car, model);
                        MapPoint entry = passage.Into(car.Place);
                        float jump = StreetMap.Distance(next.Place, entry);
                        if (jump > 3.3f) wrong.Add($"{id} {exit.Side} {exit.Place.X},{exit.Place.Y} l{exit.Width} vers {exit.To} l{passage.In.Width}, {model.Id} : saute de {jump:0.0} m");
                        if (Roads.Of(exit.To).ExitAt(next.X, next.Y) != null) wrong.Add($"{id} vers {exit.To} : ressort aussitôt");
                    }
                }
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [Test]
        public void RoadNetwork_EveryQuartier_IsReachedFromItsCentre_AndBack()
        {
            foreach (string id in OpenAreas)
            {
                string town = Area.ParentId(id);
                foreach ((string from, string to) in new[] { (town, id), (id, town) })
                {
                    IReadOnlyList<string> way = Roads.Way(from, to);
                    Assert.That(way, Is.Not.Empty, $"{from} vers {to}");
                    Assert.That(way[way.Count - 1], Is.EqualTo(to));
                    Assert.That(way.All(step => Area.ParentId(step) == town), $"{from} vers {to} sans quitter la commune");
                    string here = from;
                    foreach (string next in way)
                    {
                        Assert.That(Roads.Of(here).Exits.Any(exit => exit.To == next), $"{here} vers {next}");
                        here = next;
                    }
                }
            }
            Assert.That(OpenAreas.Count(), Is.GreaterThan(55));
        }

        [Test]
        public void RoadNetwork_InsideAQuartier_EveryRoadIsJoined([ValueSource(nameof(Communes))] string town)
        {
            var wrong = new List<string>();
            foreach (string id in AllStreets.Where(id => Area.ParentId(id) == town))
            {
                Roads roads = Roads.Of(id);
                // D'une entrée, on sort par toutes les autres routes sans quitter la chaussée.
                RoadExit first = roads.Exits.FirstOrDefault();
                if (first == null) continue;
                MapPoint way = CarState.Direction(first.Heading);
                var start = new MapPoint(first.Place.X - way.X * 4f, first.Place.Y - way.Y * 4f);
                foreach (RoadExit exit in roads.Exits)
                    if (exit != first && exit.IsOnRoad && (roads.RouteOut(start, exit) == null || roads.RouteOut(start, exit).Length == 0)) wrong.Add($"{id} : de {first.Side} à {exit.Side} vers {exit.To}");
            }
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [Test]
        public void RoadNetwork_ClosedStreet_StopsTheCar()
        {
            int count = 0;
            foreach (string id in AllStreets)
                foreach (RoadExit end in Roads.Of(id).Closed)
                {
                    count++;
                    MapPoint way = CarState.Direction(end.Heading);
                    var car = new CarState { X = end.Place.X - way.X * 9f, Y = end.Place.Y - way.Y * 9f, Heading = end.Heading, Speed = 8f };
                    for (int i = 0; i < 60; i++) Drive.Advance(ref car, new CarInput { Pedals = 100 }, CarModel.All[0], Roads.Of(id), false);
                    Assert.That(Roads.Of(id).ExitAt(car.X, car.Y), Is.Null, id);
                }
            TestContext.Out.WriteLine($"{count} rues barrées");
            Assert.That(count, Is.LessThan(8));
        }

        [Test]
        public void RoadNetwork_Signposts_StandBesideTheRoad([ValueSource(nameof(Communes))] string town)
        {
            foreach (string id in AllStreets.Where(id => Area.ParentId(id) == town))
            {
                Roads roads = Roads.Of(id);
                List<Signpost> posts = roads.Signposts();
                foreach (Signpost post in posts)
                    Assert.That(!roads.IsTarmac(post.Place.X, post.Place.Y) && StreetMap.Of(id).IsFree(post.Place), $"{id} vers {post.To}");
                string[] named = roads.Exits.Select(exit => exit.To).Where(to => Area.IsArea(to) || Area.IsArea(id)).Distinct().ToArray();
                foreach (string to in named)
                    if (!posts.Any(post => post.To == to)) TestContext.Out.WriteLine($"{id} vers {to} : pas de place pour un panneau");
            }
        }

        Phone AtExit(string name, string from, Func<RoadExit, bool> which, float back = 3f)
        {
            Phone phone = JoinStreet(name);
            GetCar(phone);
            Board(phone, phone, true);
            Car car = phone.Player.Car;
            if (from != "yopougon") server.GetType().GetMethod("MoveCar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(server, new object[] { car, from, Roads.Of(from).ParkNear(StreetMap.Of(from).Spawn), 1, null, true });
            RoadExit exit = Roads.Of(from).Exits.First(which);
            MapPoint way = CarState.Direction(exit.Heading);
            car.State = new CarState { X = exit.Place.X - way.X * back + way.Y * exit.Width / 4f, Y = exit.Place.Y - way.Y * back - way.X * exit.Width / 4f, Heading = exit.Heading, Speed = 8f };
            return phone;
        }

        [Test]
        public void Car_RollsFromTheCentreIntoAQuartier_WithoutAWord()
        {
            Phone aya = AtExit("Aya", "yopougon", exit => Area.IsArea(exit.To)), koffi = JoinStreet("Koffi");
            string to = Roads.Of("yopougon").Exits.First(exit => Area.IsArea(exit.To)).To;
            int notices = aya.All(ServerMessage.Notice).Count;
            koffi.Packets.Clear();
            int step = 0;
            DriveFor(aya, 1f, 60, ref step);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(to));
            Assert.That(aya.Player.Car.State.Speed, Is.GreaterThan(6f), "elle ne ralentit pas");
            Assert.That(aya.All(ServerMessage.Notice), Has.Count.EqualTo(notices));
            Assert.That(koffi.All(ServerMessage.CarGone), Has.Count.EqualTo(1), "les autres la voient partir");
            // Elle continue jusqu'à un autre quartier, et revient.
            RoadExit on = Roads.Of(to).Exits.First(exit => exit.To != "yopougon");
            MapPoint way = CarState.Direction(on.Heading);
            aya.Player.Car.State = new CarState { X = on.Place.X - way.X * 3f, Y = on.Place.Y - way.Y * 3f, Heading = on.Heading, Speed = 8f };
            DriveFor(aya, 1f, 60, ref step);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(on.To));
        }

        [Test]
        public void Car_EntersTheChosenBlock_OrTheFirst([Values(1, 2, 999)] int wished)
        {
            RoadExit Into() => Roads.Of("yopougon").Exits.First(exit => Area.IsArea(exit.To));
            Phone aya = AtExit("Aya", "yopougon", exit => exit.To == Into().To);
            Do(aya, ActionKind.HeadTo, Into().To, wished);
            int step = 0;
            DriveFor(aya, 1f, 60, ref step);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(Into().To));
            Assert.That(aya.Player.District.Block, wished == 999 ? Is.EqualTo(1) : Is.LessThanOrEqualTo(wished));
        }

        [Test]
        public void WoroWoro_RollsInItsQuartiers_ButNotIntoAnotherCommune()
        {
            CarModel woro = CarModel.All.First(WoroWoro.StaysHome);
            Roads roads = Roads.Of("yopougon");
            foreach (RoadExit exit in roads.Exits)
            {
                MapPoint way = CarState.Direction(exit.Heading);
                CarState before = new CarState { X = exit.Place.X - way.X, Y = exit.Place.Y - way.Y, Heading = exit.Heading, Speed = 8f }, after = before;
                after.X += way.X * 1.5f;
                after.Y += way.Y * 1.5f;
                Assert.That(WoroWoro.Hold(ref after, before, woro, roads), Is.EqualTo(!Area.IsArea(exit.To)), exit.To);
            }
        }
    }
}
