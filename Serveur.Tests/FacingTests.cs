using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Deux voitures nez à nez ne se traversent plus : l'une recule et se range, l'autre passe.</summary>
    public sealed partial class ServerTests
    {
        static int Overlaps(Instance street, HashSet<string> pairs)
        {
            int count = 0;
            for (int i = 0; i < street.Cars.Count; i++)
                for (int j = i + 1; j < street.Cars.Count; j++)
                {
                    Car a = street.Cars[i], b = street.Cars[j];
                    if (!Drive.Touch(a.State, a.Model, b.State, b.Model, -0.25f)) continue;
                    count++;
                    pairs.Add(a.Id + " " + b.Id);
                }
            return count;
        }

        [TestCase("yopougon")]
        [TestCase("cocody")]
        [TestCase("marcory")]
        public void Facing_OneGivesWay_AndBothGoOn(string communeId)
        {
            Phone aya = JoinStreet("Aya");
            if (communeId != "yopougon") Do(aya, ActionKind.FastTravel, communeId);
            Instance street = aya.Player.Instance;
            District district = aya.Player.District;
            // Loin de la chaussée : devant quelqu'un, une voiture attend, et ce n'est pas ce qu'on regarde ici.
            aya.Player.Walk = Walk.Standing(new MapPoint(1f, 1f), aya.Player.Walk.StartedAt);
            Roads roads = Roads.Of(district.Commune.Id);
            RoadExit[] ways = roads.Exits.Where(exit => exit.IsOnRoad).ToArray();
            RoadExit from = ways[0], to = ways.First(exit => exit.Side != from.Side);
            CarModel model = CarModel.Find("karite");
            CarState start = roads.ArriveFrom(from.To, 0f);
            MapPoint[] path = roads.KeepRight(roads.RouteOut(start.Place, to), model, true);
            MapPoint[] back = path.Reverse().ToArray();
            CarState At(MapPoint[] way, int index) => new CarState { X = way[index].X, Y = way[index].Y, Heading = Pilot.Heading(way[index], way[index + 1], 0f) };
            int at = Enumerable.Range(8, path.Length - 40).First(i => Math.Abs(Drive.Between(At(path, i).Heading, At(path, i + 24).Heading)) < 5f && roads.IsClear(At(path, i), model.HalfWidth, model.HalfLength) && roads.IsClear(At(back, back.Length - 2 - i - 22), model.HalfWidth, model.HalfLength));
            Car one = server.NewStreetCar(model, street, district, At(path, at), new Pilot(path.Skip(at).ToArray()));
            int other = back.Length - 2 - at - 22;
            Car two = server.NewStreetCar(model, street, district, At(back, other), new Pilot(back.Skip(other).ToArray()));
            CarState first = one.State, second = two.State;
            bool gave = false;
            int touches = 0;
            var pairs = new HashSet<string>();
            float far = 0f;
            for (int i = 0; i < 300; i++)
            {
                Wait(0.2);
                bool isOneHere = street.Cars.Contains(one), isTwoHere = street.Cars.Contains(two);
                if (!isOneHere && !isTwoHere) break;
                gave |= one.Pilot?.IsGivingWay == true || two.Pilot?.IsGivingWay == true;
                touches += Overlaps(street, pairs);
                // Sortie de la rue, elle est bien passée ; on attend que l'autre reparte aussi.
                far = Math.Min(isOneHere ? StreetMap.Distance(one.State.Place, first.Place) : 99f, isTwoHere ? StreetMap.Distance(two.State.Place, second.Place) : 99f);
                if (i % 10 == 0) TestContext.Out.WriteLine($"{i / 5f} {one.State.X:0.0},{one.State.Y:0.0} {one.Pilot?.IsGivingWay} | {two.State.X:0.0},{two.State.Y:0.0} {two.Pilot?.IsGivingWay}");
                if (far > 24f) break;
            }
            Assert.That(gave, "l'une s'est rangée");
            Assert.That(touches, Is.Zero, "elles ne se touchent pas");
            Assert.That(far, Is.GreaterThan(9f), "les deux ont continué");
        }

        [TestCase("yopougon")]
        [TestCase("cocody")]
        [TestCase("adjame")]
        [TestCase("plateau")]
        public void Facing_TrafficStaysAliveWithoutCrossing(string communeId)
        {
            Phone aya = JoinStreet("Aya");
            if (communeId != "yopougon") Do(aya, ActionKind.FastTravel, communeId);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(communeId));
            server.HasTraffic = true;
            Instance street = aya.Player.Instance;
            var seen = new HashSet<string>();
            var pairs = new HashSet<string>();
            int touches = 0, cars = 0, still = 0;
            for (int i = 0; i < 1500; i++)
            {
                Wait(0.2);
                foreach (Car car in street.Cars) seen.Add(car.Id);
                cars += street.Cars.Count;
                still += street.Cars.Count(car => car.Time - car.FacedSince > 10000 && car.FacedSince > 0);
                touches += Overlaps(street, pairs);
            }
            TestContext.Out.WriteLine($"{communeId} vues {seen.Count} présentes {cars / 1500f:0.0} touches {touches} paires {pairs.Count} bloquées {still}");
            Assert.That(seen, Has.Count.GreaterThan(5));
            Assert.That(pairs.Count, Is.LessThanOrEqualTo(seen.Count / 10), "presque jamais l'une dans l'autre");
        }
    }
}
