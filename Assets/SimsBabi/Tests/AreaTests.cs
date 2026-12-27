using System.Collections.Generic;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Core.Tests
{
    /// <summary>Quartiers, cités et adresses à vendre.</summary>
    public class AreaTests
    {
        const string Papayes = "cocody/papayes", Angre = "cocody/angre";

        static Area AreaOf(string id) => (Area)Abidjan.City.FindPlace(id);

        static World NewWorld(int money)
        {
            var world = new World(Abidjan.City, "Aya", 1, start: new StartPoint { Money = money, Education = Education.Master });
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio));
            return world;
        }

        [Test]
        public void EveryCommune_HasItsQuartersAndEstates()
        {
            int quarters = 0, estates = 0;
            var ids = new HashSet<string>();
            foreach (Area area in Abidjan.City.Areas)
            {
                if (area.IsEstate) estates++;
                else quarters++;
                Assert.IsTrue(ids.Add(area.Id), area.Id);
                Assert.IsNull(Abidjan.City.Find(area.Id), "les écrans des communes ne la voient pas");
                Assert.AreEqual(area.Parent.Id, Area.ParentId(area.Id));
                foreach (HousingType? type in area.Lots) Assert.IsTrue(type == null || area.Parent.Offers(type.Value), area.Id);
            }
            Assert.AreEqual(44, quarters);
            Assert.AreEqual(22, estates);
        }

        [Test]
        public void EveryLot_IsReachedOnFoot()
        {
            foreach (Area area in Abidjan.City.Areas)
            {
                StreetMap street = StreetMap.Of(area.Id);
                IReadOnlyList<Plot> plots = Plots.Of(street);
                Assert.AreEqual(area.Lots.Count, plots.Count, area.Id);
                for (int i = 0; i < plots.Count; i++)
                {
                    Assert.IsNotNull(street.FindPath(street.Spawn, plots[i].Door), $"{area.Id}, n° {i + 1}");
                    if (plots[i].Width > 0f) Assert.IsFalse(street.IsFree(new MapPoint(plots[i].X, plots[i].Y)), $"{area.Id}, n° {i + 1} : on ne traverse pas la maison");
                }
                foreach (StreetPlace place in street.Places) Assert.IsNotNull(street.FindPath(street.Spawn, place.Entrance), $"{area.Id}, {place.Name}");
            }
        }

        [Test]
        public void EveryArea_HasARoadBackToItsCommune()
        {
            foreach (Area area in Abidjan.City.Areas)
            {
                Roads roads = Roads.Of(area.Id);
                Assert.Greater(roads.Exits.Count, 0, area.Id);
                foreach (RoadExit exit in roads.Exits) Assert.AreEqual(area.Parent.Id, exit.To, area.Id);
                CarState car = roads.ArriveFrom(area.Parent.Id, 0f);
                Assert.IsTrue(roads.IsClear(car, 1f, 2.2f), area.Id);
                Assert.IsNotNull(roads.RouteOut(car.Place, roads.ExitTo(area.Parent.Id, car.Place)), area.Id);
                Assert.AreEqual(area.Parent.Id, Roads.Between(area.Id, "abobo").Count > 0 ? Roads.Between(area.Id, "abobo")[0] : area.Parent.Id);
            }
        }

        [Test]
        public void Lot_IsReadBackFromItsId()
        {
            var lot = new Lot(AreaOf(Papayes), 3, 7);
            Assert.AreEqual("cocody/papayes/3/7", lot.Id);
            Assert.AreEqual("Cité Les Papayés, 3e tranche, n° 7", lot.Address);
            Assert.IsTrue(lot.Equals(Lot.Parse(Abidjan.City, lot.Id)));
            foreach (string wrong in new[] { "", null, "cocody", "cocody/papayes", "cocody/papayes/0/1", "cocody/papayes/1/11", "cocody/papayes/1/0", "cocody/papayes/un/1", "cocody/nulle/1/1", "cocody/papayes/1/1/1" })
                Assert.IsNull(Lot.Parse(Abidjan.City, wrong), wrong ?? "rien");
        }

        [Test]
        public void NextBlock_OpensWhenHomesOrLandsRunOut()
        {
            Area area = AreaOf(Papayes);
            var taken = new HashSet<string>();
            AreaSales Sales(int last) => AreaSales.Of(area, lot => taken.Contains(lot.Id), last);
            Assert.AreEqual(1, Sales(0).Blocks);
            Assert.AreEqual(7, Sales(0).CountHomes);
            Assert.AreEqual(3, Sales(0).CountLands);

            foreach (Lot lot in Sales(0).Free)
                if (lot.IsLand) taken.Add(lot.Id);
            AreaSales next = Sales(1);
            Assert.AreEqual(2, next.Blocks, "plus de terrain : la deuxième tranche s'ouvre");
            Assert.AreEqual(14, next.CountHomes, "les maisons de la première restent à vendre");
            Assert.AreEqual(3, next.CountLands);

            // Quel que soit le nombre de joueurs, il reste toujours les deux.
            for (int player = 0; player < 60; player++)
            {
                AreaSales sales = Sales(next.Blocks);
                Assert.Greater(sales.CountHomes, 0);
                Assert.Greater(sales.CountLands, 0);
                taken.Add(sales.Free.Find(lot => !lot.IsLand).Id);
            }
            taken.Clear();
            Assert.AreEqual(5, Sales(5).Blocks, "une tranche habitée ne se referme pas");
        }

        [Test]
        public void HomeInAnEstate_KeepsItsAddress()
        {
            World world = NewWorld(80000000);
            var lot = new Lot(AreaOf(Papayes), 2, 1);
            Assert.IsTrue(world.BuyHome(lot.Area.Parent, lot.Type.Value, false, lot));
            Assert.AreEqual("cocody", world.Commune.Id, "les prix et les factures sont ceux de la commune");
            Assert.AreEqual(Papayes, world.StreetId);
            Assert.AreEqual(2, world.StreetBlock);
            Assert.IsFalse(world.BuyHome(lot.Area.Parent, lot.Type.Value, false, lot), "déjà à elle");

            World again = World.Load(Abidjan.City, world.Save(), 0);
            Assert.IsTrue(lot.Equals(again.HomeLot));
            Assert.IsTrue(world.SellHome());
            Assert.IsNull(world.HomeLot);
        }

        [Test]
        public void LandInAQuarter_BecomesHome()
        {
            World world = NewWorld(80000000);
            var lot = new Lot(AreaOf(Angre), 1, 3);
            Assert.IsTrue(lot.IsLand);
            Assert.IsTrue(world.BuyLand(lot.Area.Parent, HousingType.TwoRooms, lot));
            Assert.IsTrue(lot.Equals(world.SiteLot));
            Assert.AreEqual("abobo", world.StreetId, "elle garde son logement pendant les travaux");
            Assert.IsTrue(lot.Equals(World.Load(Abidjan.City, world.Save(), 0).SiteLot));
            for (BuildStage stage = BuildStage.Foundations; stage <= BuildStage.Finished; stage++)
            {
                Assert.IsTrue(world.Build(), stage.ToString());
                world.AdvanceTo(world.Clock.TotalMinutes + Works.Minutes(stage) + 5, true);
            }
            Assert.IsTrue(world.MoveIn());
            Assert.IsTrue(lot.Equals(world.HomeLot));
            Assert.IsNull(world.SiteLot);
            Assert.AreEqual(Angre, world.StreetId);
        }
    }
}
