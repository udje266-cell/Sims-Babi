using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Passer d'une commune à l'autre à pied et en voiture, sans carte ni ticket.</summary>
    public sealed partial class ServerTests
    {
        static readonly string[] Communes = { "yopougon", "abobo", "adjame", "attecoube", "cocody", "plateau", "treichville", "marcory", "koumassi", "port-bouet", "bingerville" };

        static IEnumerable<string> Walkable(string id)
        {
            StreetMap map = StreetMap.Of(id);
            Roads roads = Roads.Of(id);
            foreach (RoadExit exit in roads.Exits)
                if (roads.WalkOut(map.Spawn, exit.Place, exit, null) != null) yield return exit.To;
        }

        [Test]
        public void Border_EveryCommuneIsReachedOnFoot()
        {
            foreach (string id in Communes)
            {
                foreach (RoadExit exit in Roads.Of(id).Exits)
                {
                    Passage passage = Roads.Of(id).PassageOf(exit);
                    bool walks = Roads.Of(id).WalkOut(StreetMap.Of(id).Spawn, exit.Place, exit, null) != null;
                    TestContext.Out.WriteLine($"{id} {exit.Side} {exit.Place.X},{exit.Place.Y} l{exit.Width} -> {exit.To} {(passage == null ? "SANS RETOUR" : $"{passage.In.Side} l{passage.In.Width} tourne {passage.Turn}")} {(walks ? "" : "BLOQUE")} route {exit.IsOnRoad}");
                    if (passage == null) continue;
                    var point = new MapPoint(exit.Place.X + 3f, exit.Place.Y - 7f);
                    Assert.That(StreetMap.Distance(passage.Back(passage.Into(point)), point), Is.LessThan(0.01f));
                }
                Assert.That(Walkable(id), Is.Not.Empty, id);
            }
            var seen = new HashSet<string> { "yopougon" };
            var queue = new Queue<string>(seen);
            while (queue.Count > 0)
                foreach (string next in Walkable(queue.Dequeue()))
                    if (seen.Add(next)) queue.Enqueue(next);
            Assert.That(seen, Is.SupersetOf(Communes));
        }

        /// <summary>Marche jusqu'à la sortie et la passe.</summary>
        void WalkOutTo(Phone phone, string to, float beyond)
        {
            string here = phone.Player.District.Commune.Id;
            RoadExit exit = Roads.Of(here).Exits.First(way => way.To == to && Roads.Of(here).WalkOut(StreetMap.Of(here).Spawn, way.Place, way, null) != null);
            MapPoint outward = CarState.Direction(exit.Heading);
            server.Receive(phone.Player, Read(new PacketWriter(ClientMessage.Move).Add(exit.Place.X + outward.X * beyond).Add(exit.Place.Y + outward.Y * beyond)));
            Assert.That(phone.Player.Leaving, Is.SameAs(exit));
            for (int i = 0; i < 200 && phone.Player.District.Commune.Id == here; i++) Wait(1);
            Assert.That(phone.Player.District.Commune.Id, Is.EqualTo(to));
        }

        [Test]
        public void Border_WalkingOn_IsFreeAndGoesOn()
        {
            Phone aya = JoinStreet("Aya");
            int cash = aya.World.Money;
            WalkOutTo(aya, "attecoube", 6f);
            aya.Player.Walk.At(new DateTimeOffset(now).ToUnixTimeMilliseconds() + 60000, out MapPoint end, out _);
            RoadExit back = Roads.Of("attecoube").Exits.First(way => way.To == "yopougon");
            Assert.That(StreetMap.Distance(end, back.Place), Is.GreaterThan(3f));
            Assert.That(aya.World.Money, Is.EqualTo(cash));
            WalkOutTo(aya, "yopougon", 3f);
        }

        [Test]
        public void Border_ChasedPlayer_StaysInTheCommune()
        {
            Phone aya = JoinStreet("Aya");
            RoadExit exit = Roads.Of("yopougon").Exits.First(way => way.To == "attecoube");
            aya.Player.Walk = Walk.Standing(new MapPoint(exit.Place.X - 1f, exit.Place.Y), new DateTimeOffset(now).ToUnixTimeMilliseconds());
            server.Receive(aya.Player, Read(new PacketWriter(ClientMessage.Move).Add(exit.Place.X + 5f).Add(exit.Place.Y)));
            aya.Player.ChasedUntil = new DateTimeOffset(now).ToUnixTimeMilliseconds() + 60000;
            Wait(3);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"));
        }

        [Test]
        public void Border_AreaOnFoot_InAndOut()
        {
            Phone aya = JoinStreet("Aya");
            Turning turning = Turnings.Of(Abidjan.City, "yopougon")[0];
            Do(aya, ActionKind.TurnInto, turning.Area.Id, 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"), "trop loin du panneau");
            aya.Player.Walk = Walk.Standing(turning.Post, new DateTimeOffset(now).ToUnixTimeMilliseconds());
            Do(aya, ActionKind.TurnInto, turning.Area.Id, 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(turning.Area.Id));
            // On en repart par n'importe laquelle de ses rues, sans rien toucher, et l'on arrive juste en face.
            string next = Walkable(turning.Area.Id).First();
            WalkOutTo(aya, next, 2f);
            aya.Player.Walk.At(0, out MapPoint place, out _);
            Assert.That(Roads.Of(next).Exits.Where(exit => exit.To == turning.Area.Id).Min(exit => StreetMap.Distance(place, exit.Place)), Is.LessThan(8f));
        }
    }
}
