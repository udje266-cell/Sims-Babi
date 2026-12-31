using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Tests
{
    /// <summary>Personne ne passe à travers les objets de la rue.</summary>
    public class WalkTests
    {
        static IEnumerable<StreetMap> Streets() => Abidjan.City.Communes.Select(commune => StreetMap.Of(commune.Id)).Concat(Abidjan.City.Areas.Select(area => StreetMap.Of(area.Id)));

        static bool IsInside(StreetMap map, MapPoint point) => point.X >= 0f && point.Y >= 0f && point.X < map.Width && point.Y < map.Depth;

        [Test]
        public void NothingSolid_IsWalkedThroughItsMiddle()
        {
            foreach (StreetMap map in Streets())
                foreach (StreetProp prop in map.Props)
                {
                    var middle = new MapPoint(prop.X, prop.Y);
                    if (prop.Size.BlockX > 0f && !StreetModels.IsPerson(prop.Model) && IsInside(map, middle)) Assert.IsFalse(map.IsFree(middle), $"{map.CommuneId} : {prop.Model} en {prop.X}, {prop.Y}");
                    foreach (PropPart part in StreetModels.PartsOf(prop.Model))
                    {
                        MapPoint way = prop.ToWorld(new MapPoint(part.X, part.Y));
                        var place = new MapPoint(prop.X + way.X, prop.Y + way.Y);
                        if (IsInside(map, place)) Assert.IsFalse(map.IsFree(place), $"{map.CommuneId} : une partie de {prop.Model} en {place.X}, {place.Y}");
                    }
                }
        }

        [Test]
        public void EveryPlace_CanStillBeReached()
        {
            foreach (StreetMap map in Streets())
                foreach (StreetPlace place in map.Places)
                    Assert.IsNotNull(map.FindPath(map.Spawn, place.Entrance), $"{map.CommuneId} : {place.Use} en {place.Entrance.X}, {place.Entrance.Y}");
        }

        /// <summary>Partout, on trouve un distributeur, on va devant, et il ne bouche ni une porte ni la route.</summary>
        [Test]
        public void Atms_AreEverywhere_AndGetInNobodysWay()
        {
            foreach (StreetMap map in Streets())
            {
                List<Kiosk> atms = Kiosk.Of(map).Where(kiosk => kiosk.IsAtm).ToList();
                Assert.GreaterOrEqual(atms.Count, Area.IsArea(map.CommuneId) ? 1 : 3, map.CommuneId);
                foreach (Kiosk atm in atms)
                {
                    string where = $"{map.CommuneId} : distributeur en {atm.Prop.X}, {atm.Prop.Y}";
                    Assert.IsNotNull(map.FindPath(map.Spawn, atm.Counter), where);
                    Assert.AreNotEqual(Ground.Tarmac, map.GroundAt(atm.Prop.X, atm.Prop.Y), where);
                    Assert.AreSame(atm, Kiosk.Near(map, atm.Counter, Protocol.CounterMeters), where);
                }
                foreach (Plot plot in Plots.Of(map)) Assert.IsNotNull(map.FindPath(map.Spawn, plot.Door), $"{map.CommuneId} : porte en {plot.Door.X}, {plot.Door.Y}");
            }
        }

        [Test]
        public void Passers_NeverCrossABuildingOrATrunk()
        {
            foreach (string id in Abidjan.City.Communes.Select(commune => commune.Id).Concat(Abidjan.City.Areas.Select(area => area.Id)))
            {
                StreetMap map = StreetMap.Of(id);
                foreach (Passer passer in Passers.Of(Abidjan.City.FindPlace(id)))
                    for (int i = 1; i < passer.Path.Length; i++)
                    {
                        MapPoint a = passer.Path[i - 1], b = passer.Path[i];
                        float length = StreetMap.Distance(a, b);
                        for (float done = 0f; done < length; done += 0.1f)
                            Assert.IsTrue(map.IsFree(new MapPoint(a.X + (b.X - a.X) * done / length, a.Y + (b.Y - a.Y) * done / length)), id);
                    }
            }
        }

        /// <summary>Une rue vide de dix mètres sur dix, avec un mur au milieu ouvert à un bout.</summary>
        static StreetMap Yard() => new StreetMap("essai", 20, 20, new MapPoint(2.5f, 10.5f), Ground.Paving, new StreetZone[0],
            new[] { new StreetProp { Model = "muret", X = 10f, Y = 5f, Yaw = 90f } }, new StreetPlace[0]);

        [Test]
        public void AParkedCar_IsWalkedAround_ButNeverLocksAnyoneIn()
        {
            StreetMap yard = Yard();
            MapPoint from = new MapPoint(4.5f, 16.5f), to = new MapPoint(16.5f, 16.5f);
            Assert.AreEqual(2, yard.FindPath(from, to).Length, "tout droit sans voiture");
            var car = new ParkedCar { Place = new MapPoint(10.5f, 16.5f), Heading = 0f, Width = 2f, Length = 4f };
            MapPoint[] around = yard.FindPath(from, to, new[] { car });
            Assert.Greater(around.Length, 2);
            for (int i = 1; i < around.Length; i++)
                for (int step = 0; step <= 50; step++)
                {
                    float x = around[i - 1].X + (around[i].X - around[i - 1].X) * step / 50f, y = around[i - 1].Y + (around[i].Y - around[i - 1].Y) * step / 50f;
                    Assert.IsFalse(x > 9.5f && x < 11.5f && y > 14.5f && y < 18.5f, "dans la voiture");
                }
            Assert.IsNotNull(yard.FindPath(car.Place, to, new[] { car }), "on descend de la voiture");
            Assert.IsNotNull(yard.FindPath(from, car.Place, new[] { car }), "on touche l'endroit où elle est");
            var barrier = new ParkedCar { Place = new MapPoint(10f, 15f), Heading = 0f, Width = 1f, Length = 30f };
            Assert.IsNotNull(yard.FindPath(from, to, new[] { barrier }), "sans détour possible, elle ne bloque personne");
        }

        [Test]
        public void AWall_BetweenTwoCells_StopsWalkers()
        {
            StreetMap yard = Yard();
            Assert.IsFalse(yard.IsFree(new MapPoint(10.2f, 5f)));
            Assert.IsFalse(yard.IsFree(new MapPoint(9.8f, 5f)));
            Assert.Greater(yard.FindPath(new MapPoint(7.5f, 5.5f), new MapPoint(13.5f, 5.5f)).Length, 2, "on en fait le tour");
        }
    }
}
