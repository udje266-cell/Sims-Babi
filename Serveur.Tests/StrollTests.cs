using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les voisins croisés dans la rue de sa commune.</summary>
    public partial class ServerTests
    {
        [Test]
        public void Strolls_StayOffTheRoad_InEveryCommune()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap street = StreetMap.Of(commune.Id);
                Phone aya = Join("Aya " + commune.Id);
                Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
                var seen = new HashSet<Neighbour>();
                World world = aya.World;
                for (int hour = 0; hour < 24 * 7; hour++)
                {
                    SaveData save = world.Save();
                    save.communeId = commune.Id;
                    save.totalMinutes += hour * 60;
                    World then = World.Load(Abidjan.City, save, 1);
                    foreach (Neighbour neighbour in Neighbour.All)
                    {
                        if (!Strolls.At(then, neighbour, hour * 1000003L, out MapPoint place, out _, out _)) continue;
                        seen.Add(neighbour);
                        Assert.That(street.IsFree(place), $"{commune.Name}, {neighbour.Name}, {hour} h");
                        Assert.That(street.GroundAt(place.X, place.Y), Is.Not.EqualTo(Ground.Tarmac), $"{commune.Name}, {neighbour.Name}");
                        Assert.That(then.Quarter.IsAsleep(neighbour), Is.False);
                    }
                }
                Assert.That(seen.Count, Is.GreaterThanOrEqualTo(6), $"{commune.Name} : on croise presque tout le monde en une semaine");
            }
        }

        [Test]
        public void Neighbour_InTheStreet_TalksOnlyWhenHeIsThere()
        {
            Phone aya = JoinStreet("Aya");
            long Moment() => new DateTimeOffset(now).ToUnixTimeMilliseconds();
            Neighbour met = null;
            MapPoint place = default;
            for (int i = 0; i < 400 && met == null; i++)
            {
                Wait(10);
                met = Neighbour.All.FirstOrDefault(each => Strolls.At(aya.World, each, Moment(), out place, out _, out _));
            }
            Assert.That(met, Is.Not.Null);
            Neighbour away = Neighbour.All.First(each => !Strolls.At(aya.World, each, Moment(), out _, out _, out _));
            aya.Player.Walk = Walk.Standing(place, Moment());
            Bond bond = aya.World.Neighbours.Find(met.Id), absent = aya.World.Neighbours.Find(away.Id);
            Topic compliment = Topic.Find("compliment");
            int code = Household.CodeOf(met) + 1, day = aya.World.Clock.Day;

            Do(aya, ActionKind.SayToNeighbour, compliment.Id, Household.CodeOf(away) + 1);
            Assert.That(absent.HasSaid(compliment, day), Is.False, "il n'est pas dans la rue");
            Do(aya, ActionKind.SayToNeighbour, "manger", code);
            Assert.That(bond.HasSaid(Topic.Find("manger"), day), Is.False, "on ne cuisine pas dans la rue");
            Do(aya, ActionKind.SayToNeighbour, compliment.Id, 999);
            Do(aya, ActionKind.SayToNeighbour, "inconnu", code);
            aya.Player.Walk = Walk.Standing(new MapPoint(place.X + 90f, place.Y), Moment());
            Do(aya, ActionKind.SayToNeighbour, compliment.Id, code);
            Assert.That(bond.HasSaid(compliment, day), Is.False, "trop loin");
            // On peut lire son menu pendant une minute et demie : il attend.
            Assert.That(Strolls.CanTalk(aya.World, met, Moment() + 90000, place));

            aya.Player.Walk = Walk.Standing(place, Moment());
            Do(aya, ActionKind.SayToNeighbour, compliment.Id, code);
            Assert.That(bond.HasSaid(compliment, day));
            Assert.That(bond.HasMet);
            float friendship = bond.Friendship;
            Do(aya, ActionKind.SayToNeighbour, compliment.Id, code);
            Assert.That(bond.Friendship, Is.EqualTo(friendship), "une fois par jour");
        }
    }
}
