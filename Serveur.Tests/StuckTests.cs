using System;
using System.Collections.Generic;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Personne ne reste coincé : ni une épaule dans un mur, ni dans un mur.</summary>
    public sealed partial class ServerTests
    {
        /// <summary>Partout où l'on peut arriver à pied, même au ras d'un mur, au moins une direction reste ouverte.</summary>
        [Test]
        public void Joystick_NeverStuck_InAnyCommune()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap map = StreetMap.Of(commune.Id);
                var random = new Random(5);
                for (int run = 0; run < 40; run++)
                {
                    MapPoint at = map.Spawn;
                    for (int k = 0; k < 200; k++)
                    {
                        var place = new MapPoint((float)random.NextDouble() * map.Width, (float)random.NextDouble() * map.Depth);
                        if (!map.IsFree(place) || map.FindPath(map.Spawn, place) == null) continue;
                        at = place;
                        break;
                    }
                    for (int step = 0; step < 60; step++)
                    {
                        MapPoint? end = null;
                        int first = random.Next(360);
                        for (int turn = 0; turn < 360 && end == null; turn += 15) end = map.Stroll(at, (first + turn) % 360, 2f, null);
                        Assert.That(end, Is.Not.Null, $"{commune.Id} {at.X:0.00} {at.Y:0.00}");
                        Assert.That(map.CanStep(at, end.Value), $"{commune.Id} : jamais à travers un mur");
                        float part = (float)random.NextDouble();
                        at = new MapPoint(at.X + (end.Value.X - at.X) * part, at.Y + (end.Value.Y - at.Y) * part);
                    }
                }
            }
        }

        [Test]
        public void Joystick_ShoulderInTheWall_WalksAway()
        {
            StreetMap map = StreetMap.Of("abobo");
            Assert.That(map.Stroll(new MapPoint(51.97f, 29.31f), 180f, 2f, null) ?? map.Stroll(new MapPoint(51.97f, 29.31f), 0f, 2f, null), Is.Not.Null);
        }

        [Test]
        public void Walker_InsideAWall_IsPutBackInTheStreet([Values] bool withStick)
        {
            Phone aya = JoinStreet("Aya");
            StreetMap map = StreetMap.Of("yopougon");
            MapPoint wall = default;
            for (int x = 1; x < map.Width - 1; x++)
                for (int y = 1; y < map.Depth - 1; y++)
                    if (!map.IsFree(new MapPoint(x + 0.5f, y + 0.5f))) wall = new MapPoint(x + 0.5f, y + 0.5f);
            aya.Player.Walk = Walk.Standing(wall, Clock);
            aya.Packets.Clear();
            if (withStick) Push(aya, 90f, 1);
            else server.Receive(aya.Player, Read(new PacketWriter(ClientMessage.Move).Add(map.Spawn.X).Add(map.Spawn.Y)));
            MapPoint now = PlaceNow(aya);
            Assert.That(map.IsFree(now) && map.FindPath(now, map.Spawn) != null);
            Assert.That(aya.All(ServerMessage.PlayerWalks), Is.Not.Empty, "son téléphone l'apprend");
        }
    }
}
