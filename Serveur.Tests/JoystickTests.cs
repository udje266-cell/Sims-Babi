using System;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Le joystick : marcher, courir, longer les murs, s'arrêter, sortir de la rue, et ne pas tricher.</summary>
    public sealed partial class ServerTests
    {
        MapPoint PlaceNow(Phone phone)
        {
            phone.Player.Walk.At(Clock, out MapPoint place, out _);
            return place;
        }

        void Push(Phone phone, float heading, byte pace, MapPoint? told = null)
        {
            MapPoint place = told ?? PlaceNow(phone);
            server.Receive(phone.Player, Read(new PacketWriter(ClientMessage.Stroll).Add(place.X).Add(place.Y).Add((short)heading).Add(pace)));
        }

        /// <summary>Un cap où l'on peut marcher longtemps.</summary>
        static float FreeHeading(StreetMap map, MapPoint from) =>
            Enumerable.Range(0, 24).Select(i => i * 15f).OrderByDescending(heading => map.Stroll(from, heading, 9f, null) is MapPoint end ? StreetMap.Distance(from, end) : 0f).First();

        [Test]
        public void Joystick_HalfWalks_FullRuns_ReleaseStops([Values(1, 2)] int pace)
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            StreetMap map = StreetMap.Of("yopougon");
            MapPoint start = PlaceNow(aya);
            float heading = FreeHeading(map, start), before = aya.World.Player.Needs[NeedType.Energy];
            aya.Packets.Clear();
            koffi.Packets.Clear();
            for (int i = 0; i < 8; i++)
            {
                Push(aya, heading, (byte)pace);
                now = now.AddSeconds(0.25);
            }
            float expected = 2f * (pace == 2 ? Walk.RunSpeed : Walk.MetersPerSecond);
            Assert.That(StreetMap.Distance(start, PlaceNow(aya)), Is.EqualTo(expected).Within(0.5f));
            Assert.That(aya.Player.Walk.Speed, Is.EqualTo(pace == 2 ? Walk.RunSpeed : Walk.MetersPerSecond));
            Assert.That(aya.All(ServerMessage.PlayerWalks), Is.Empty, "son téléphone le sait déjà");
            Assert.That(koffi.All(ServerMessage.PlayerWalks), Has.Count.EqualTo(8));
            Push(aya, heading, 0);
            MapPoint stopped = PlaceNow(aya);
            now = now.AddSeconds(2);
            Assert.That(StreetMap.Distance(stopped, PlaceNow(aya)), Is.LessThan(0.01f));
            Assert.That(aya.World.Player.Needs[NeedType.Energy], Is.EqualTo(before).Within(1f), "courir ne vide pas l'énergie");
        }

        [Test]
        public void Joystick_FarFromTheTruth_IsPutBack()
        {
            Phone aya = JoinStreet("Aya");
            MapPoint start = PlaceNow(aya);
            aya.Packets.Clear();
            Push(aya, 0f, 1, new MapPoint(start.X + 12f, start.Y));
            Assert.That(StreetMap.Distance(start, PlaceNow(aya)), Is.LessThan(0.1f));
            Assert.That(aya.All(ServerMessage.PlayerWalks), Has.Count.EqualTo(1), "on lui dit où il est vraiment");
            // De petites avances répétées ne donnent pas une course gratuite.
            float heading = FreeHeading(StreetMap.Of("yopougon"), start);
            MapPoint way = CarState.Direction(heading);
            for (int i = 0; i < 40; i++)
            {
                MapPoint here = PlaceNow(aya);
                Push(aya, heading, 0, new MapPoint(here.X + way.X * 0.4f, here.Y + way.Y * 0.4f));
                Push(aya, heading, 1, new MapPoint(here.X + way.X * 0.4f, here.Y + way.Y * 0.4f));
                now = now.AddSeconds(0.05);
            }
            Assert.That(StreetMap.Distance(start, PlaceNow(aya)), Is.LessThan(2f * Walk.MetersPerSecond + 3f));
        }

        [Test]
        public void Joystick_NeverEntersAWall()
        {
            foreach (string id in new[] { "yopougon", "cocody", "adjame", "plateau" })
            {
                StreetMap map = StreetMap.Of(id);
                var dice = new Random(3);
                MapPoint place = map.Spawn;
                float far = 0f;
                for (int i = 0; i < 1500; i++)
                {
                    MapPoint? end = map.Stroll(place, dice.Next(360), 4f, null);
                    if (end == null) continue;
                    Assert.That(map.IsFree(end.Value) && map.CanStep(place, end.Value), id);
                    place = end.Value;
                    far = Math.Max(far, StreetMap.Distance(place, map.Spawn));
                }
                Assert.That(far, Is.GreaterThan(12f), id);
            }
        }

        [Test]
        public void Joystick_GoesOutByTheRoad()
        {
            Phone aya = JoinStreet("Aya");
            RoadExit exit = Roads.Of("yopougon").Exits.First(way => way.To == "attecoube");
            MapPoint outward = CarState.Direction(exit.Heading);
            aya.Player.Walk = Walk.Standing(new MapPoint(exit.Place.X - outward.X * 3f, exit.Place.Y - outward.Y * 3f), Clock);
            for (int i = 0; i < 24 && aya.Player.District.Commune.Id == "yopougon"; i++)
            {
                Push(aya, exit.Heading, 2);
                Wait(0.25);
            }
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("attecoube"));
        }

        [Test]
        public void Joystick_GetsUpFromAChair()
        {
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.Sit, "", 0);
            Assert.That(aya.Player.Seat, Is.Not.EqualTo(RemotePlayer.NoSeat));
            Wait(30);
            Push(aya, 0f, 0);
            Assert.That(aya.Player.Seat, Is.Not.EqualTo(RemotePlayer.NoSeat), "relâcher ne lève pas");
            Push(aya, FreeHeading(StreetMap.Of("yopougon"), PlaceNow(aya)), 1);
            Assert.That(aya.Player.Seat, Is.EqualTo(RemotePlayer.NoSeat));
        }
    }
}
