using System.Collections.Generic;
using NUnit.Framework;

namespace SimsBabi.Core.Tests
{
    public class CoreTests
    {
        static FurnitureDefinition Def(string id) => FurnitureCatalog.Get(id);

        [Test]
        public void Clock_ChangesDayAtMidnight()
        {
            var clock = new GameClock(23);
            clock.Advance(90);
            Assert.AreEqual(2, clock.Day);
            Assert.AreEqual("Jour 2  00:30", clock.ToString());
            Assert.IsTrue(clock.IsNight);
        }

        [Test]
        public void Needs_StayWithinBounds()
        {
            var needs = new Needs(50f);
            needs.Decay(1000f);
            Assert.AreEqual(0f, needs[NeedType.Hunger]);
            needs[NeedType.Hunger] = 500f;
            Assert.AreEqual(Needs.Max, needs[NeedType.Hunger]);
        }

        [Test]
        public void Pathfinder_GoesAroundWalls()
        {
            var grid = new HouseGrid(3, 3);
            grid.SetWall(new WallEdge(0, 0, true), true);
            grid.SetWall(new WallEdge(0, 1, true), true);
            List<Cell> path = Pathfinder.Find(grid, new Cell(0, 0), new[] { new Cell(1, 0) });
            Assert.AreEqual(5, path.Count);
            Assert.AreEqual(new Cell(1, 0), path[4]);
        }

        [Test]
        public void Pathfinder_ReturnsNullWhenEnclosed()
        {
            var grid = new HouseGrid(2, 1);
            grid.SetWall(new WallEdge(0, 0, true), true);
            Assert.IsNull(Pathfinder.Find(grid, new Cell(0, 0), new[] { new Cell(1, 0) }));
        }

        [Test]
        public void Buying_ChargesAndBlocksCells_SellingFreesThem()
        {
            var world = new World(6, 6, 100000, 1);
            Assert.IsTrue(world.TryBuy(Def("bed"), new Cell(2, 2), 1));
            Assert.AreEqual(40000, world.Money);
            // Un lit tourné d'un quart de tour occupe deux cases en largeur.
            Assert.IsFalse(world.Grid.IsFree(new Cell(3, 2)));
            Assert.IsTrue(world.Grid.IsFree(new Cell(2, 3)));

            world.Sell(world.FurnitureAt(new Cell(3, 2)));
            Assert.AreEqual(82000, world.Money);
            Assert.IsTrue(world.Grid.IsFree(new Cell(3, 2)));
        }

        [Test]
        public void Buying_IsRefusedWithoutCharge()
        {
            var world = new World(6, 6, 50000, 1);
            Assert.IsFalse(world.TryBuy(Def("bed"), new Cell(2, 2), 0), "trop cher");
            Assert.IsFalse(world.TryBuy(Def("phone"), new Cell(9, 9), 0), "hors du terrain");
            Assert.IsFalse(world.TryBuy(Def("phone"), new Cell(0, 0), 0), "avant bloqué par le bord");
            world.AddSim("Aya", new Cell(3, 3));
            Assert.IsFalse(world.TryBuy(Def("phone"), new Cell(3, 3), 0), "habitant sur place");
            Assert.AreEqual(50000, world.Money);
        }

        [Test]
        public void Wall_CannotCutThroughFurniture()
        {
            var world = new World(6, 6, 100000, 1);
            world.Place(Def("sofa"), new Cell(2, 2), 0);
            Assert.IsFalse(world.TryToggleWall(new WallEdge(2, 2, true)));
            Assert.IsTrue(world.TryToggleWall(new WallEdge(3, 2, true)));
            Assert.AreEqual(100000 - World.WallPrice, world.Money);
        }

        [Test]
        public void PlayerOrder_UsesFurnitureAndFillsNeed()
        {
            var world = new World(8, 8, 10000, 1);
            Furniture shower = world.Place(Def("shower"), new Cell(5, 5), 0);
            SimAgent aya = world.AddSim("Aya", new Cell(0, 0));
            aya.Needs[NeedType.Hygiene] = 10f;
            aya.Command(SimOrder.Use(shower));

            world.Tick(8f);
            Assert.AreEqual(SimState.Using, aya.State);
            Assert.AreEqual(new Cell(5, 4), aya.Cell);
            Assert.AreSame(aya, shower.User);

            world.Tick(30f);
            Assert.Greater(aya.Needs[NeedType.Hygiene], 90f);
            Assert.IsNull(shower.User);
        }

        [Test]
        public void SellingFurnitureInUse_ReleasesTheSim()
        {
            var world = new World(8, 8, 10000, 1);
            Furniture bed = world.Place(Def("bed"), new Cell(2, 2), 0);
            SimAgent aya = world.AddSim("Aya", new Cell(2, 1));
            aya.Needs[NeedType.Energy] = 10f;
            aya.Command(SimOrder.Use(bed));
            world.Tick(3f);
            Assert.IsTrue(aya.IsAsleep);
            world.Sell(bed);
            Assert.AreEqual(SimState.Idle, aya.State);
            Assert.DoesNotThrow(() => world.Tick(60f));
        }

        [Test]
        public void Path_IsRecomputedWhenFurnitureAppears()
        {
            var world = new World(9, 3, 100000, 1);
            SimAgent aya = world.AddSim("Aya", new Cell(0, 1));
            aya.Command(SimOrder.MoveTo(new Cell(8, 1)));
            world.Tick(1.25f);
            Assert.IsTrue(world.TryBuy(Def("phone"), new Cell(5, 1), 0));
            bool crossed = false;
            for (int i = 0; i < 40 && aya.Current != null; i++)
            {
                world.Tick(0.25f);
                crossed |= aya.Cell == new Cell(5, 1);
            }
            Assert.IsFalse(crossed);
            Assert.AreEqual(new Cell(8, 1), aya.Cell);
        }

        [Test]
        public void Talking_HelpsBothSims()
        {
            var world = new World(8, 8, 10000, 1);
            SimAgent aya = world.AddSim("Aya", new Cell(0, 0));
            SimAgent koffi = world.AddSim("Koffi", new Cell(4, 4));
            aya.Needs[NeedType.Social] = koffi.Needs[NeedType.Social] = 20f;
            aya.Command(SimOrder.TalkTo(koffi));
            world.Tick(60f);
            Assert.Greater(aya.Needs[NeedType.Social], 50f);
            Assert.Greater(koffi.Needs[NeedType.Social], 50f);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void StarterHouse_LivesFourteenDaysAlone(int seed)
        {
            World world = StarterHouse.Create(seed);
            float lowest = 100f;
            NeedType lowestNeed = default;
            int lowestMoney = world.Money;
            for (int minute = 0; minute < 14 * 24 * 60; minute++)
            {
                world.Tick(1f);
                lowestMoney = System.Math.Min(lowestMoney, world.Money);
                foreach (SimAgent sim in world.Sims)
                {
                    Assert.IsTrue(world.Grid.IsFree(sim.Cell), $"{sim.Name} est dans un meuble");
                    NeedType need = sim.Needs.Lowest;
                    if (sim.Needs[need] < lowest) { lowest = sim.Needs[need]; lowestNeed = need; }
                }
            }
            TestContext.WriteLine($"pire besoin : {lowestNeed} {lowest:0}, argent min {lowestMoney}, final {world.Money}");
            Assert.Greater(lowest, 5f, $"{lowestNeed} est tombé trop bas");
            Assert.GreaterOrEqual(lowestMoney, 0);
        }
    }
}
