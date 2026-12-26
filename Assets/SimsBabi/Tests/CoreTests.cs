using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SimsBabi.Core.Tests
{
    public class CoreTests
    {
        static FurnitureDefinition Def(string id) => FurnitureCatalog.Get(id);

        static World NewWorld(string profile = "diplome", string commune = "abobo", HousingType type = HousingType.Studio)
        {
            var world = new World(Abidjan.City, Profile(profile), "Aya", 1);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find(commune), type));
            return world;
        }

        static StartProfile Profile(string id)
        {
            foreach (StartProfile p in StartProfile.All)
                if (p.Id == id) return p;
            throw new ArgumentException(id);
        }

        [Test]
        public void Clock_MonthLastsSevenDays()
        {
            var clock = new GameClock();
            Assert.AreEqual("Lun · Janvier 09:00", clock.ToString());
            clock.Advance(7 * GameClock.MinutesPerDay);
            Assert.AreEqual("Lun · Février 09:00", clock.ToString());
            clock.Advance(4 * 7 * GameClock.MinutesPerDay);
            Assert.IsTrue(clock.IsRainySeason, "juin");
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
        public void EntryCost_IsFiveMonthsOfRent()
        {
            World world = NewWorld();
            Assert.AreEqual(700000 - 5 * 35000, world.Money);
            Assert.AreEqual(70000, world.Deposit);
        }

        [Test]
        public void Budget_LimitsCommunes()
        {
            var world = new World(Abidjan.City, Profile("village"), "Aya", 1);
            Assert.IsTrue(world.CanAfford(Abidjan.City.Find("abobo"), HousingType.Studio));
            Assert.IsFalse(world.CanAfford(Abidjan.City.Find("cocody"), HousingType.Studio));
            Assert.IsFalse(world.MoveTo(Abidjan.City.Find("cocody"), HousingType.Studio));
            Assert.IsFalse(Abidjan.City.Find("plateau").Offers(HousingType.Villa));
        }

        [Test]
        public void EveryHome_IsFullyReachable([Values] HousingType type)
        {
            var world = new World(Abidjan.City, Profile("binguiste"), "Aya", 1);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), type));
            foreach (Furniture item in world.Furniture)
                Assert.IsNotNull(Pathfinder.Find(world.Grid, HomeTemplate.Entrance, item.AccessCells(world.Grid)),
                    $"{item.Definition.Name} inaccessible");
            for (int x = 0; x < world.Grid.Width; x++)
                for (int y = 0; y < world.Grid.Height; y++)
                    if (world.Grid.IsFree(new Cell(x, y)))
                        Assert.IsNotNull(Pathfinder.Find(world.Grid, HomeTemplate.Entrance, new[] { new Cell(x, y) }), $"case {x},{y}");
        }

        [Test]
        public void Buying_Charges_AndSellingRefunds()
        {
            World world = NewWorld();
            int before = world.Money;
            Assert.IsTrue(world.TryBuy(Def("tv"), new Cell(4, 7), 0));
            Assert.AreEqual(before - 95000, world.Money);
            Assert.IsFalse(world.TryBuy(Def("plant"), new Cell(5, 7), 0), "case occupée");
            Assert.IsTrue(world.Sell(world.FurnitureAt(new Cell(5, 7))));
            Assert.AreEqual(before - 95000 + 66500, world.Money);
        }

        [Test]
        public void LandlordFurniture_CannotBeSold()
        {
            World world = NewWorld();
            Assert.IsFalse(world.Sell(world.FurnitureAt(new Cell(3, 6))));
        }

        [Test]
        public void Wall_CannotCutThroughFurniture()
        {
            World world = NewWorld();
            Assert.IsTrue(world.TryBuy(Def("sofa"), new Cell(4, 5), 0));
            Assert.IsFalse(world.TryToggleWall(new WallEdge(4, 5, true)));
            Assert.IsTrue(world.TryToggleWall(new WallEdge(5, 5, true)));
        }

        [Test]
        public void Shower_FillsHygiene()
        {
            World world = NewWorld();
            world.Player.Needs[NeedType.Hygiene] = 10f;
            Furniture shower = world.FurnitureAt(new Cell(8, 7));
            Assert.AreEqual("shower", shower.Definition.Id);
            world.Player.Command(SimOrder.Use(shower));
            world.Tick(8f);
            Assert.AreSame(world.Player, shower.User);
            world.Tick(30f);
            Assert.Greater(world.Player.Needs[NeedType.Hygiene], 90f);
            Assert.IsNull(shower.User);
        }

        [Test]
        public void PowerCut_StopsElectricFurniture()
        {
            World world = NewWorld();
            world.TryBuy(Def("tv"), new Cell(4, 7), 0);
            world.Player.Needs[NeedType.Fun] = 10f;
            world.Player.Command(SimOrder.Use(world.FurnitureAt(new Cell(4, 7))));
            world.Tick(6f);
            Assert.AreEqual(SimState.Using, world.Player.State);
            world.CutPower(60f);
            world.Tick(1f);
            Assert.AreNotEqual(SimState.Using, world.Player.State);
            Assert.AreEqual("Pas de courant.", world.WhyCannotUse(Def("tv")));
        }

        [Test]
        public void Cooking_NeedsProvisions()
        {
            World world = NewWorld();
            Assert.IsNotNull(world.WhyCannotUse(Def("stove")));
            world.Do(Activity.Find("marche"));
            Live(world, 120);
            Assert.AreEqual(8, world.Provisions);
            Assert.IsNull(world.WhyCannotUse(Def("stove")));
        }

        [Test]
        public void FormalJob_PaysAtMonthEnd_AfterFiveDays()
        {
            World world = NewWorld();
            Assert.IsTrue(world.TakeJob(Job.Find("banque")));
            Live(world, 5 * 24 * 60);
            Assert.AreEqual(4, world.DaysWorked, "embauché lundi à 9h : premier jour le mardi");
            int before = world.Money;
            Live(world, 2 * 24 * 60);
            Assert.Greater(world.Money, before + 150000);
            Assert.AreEqual(1, world.MonthsPaid);
        }

        [Test]
        public void Job_RequiresDiploma_AndStudyUnlocksIt()
        {
            World world = NewWorld("etudiant");
            Job teacher = Job.Find("enseignant");
            Assert.IsFalse(world.TakeJob(teacher));
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(world.Do(Activity.Find("cours")));
                Live(world, 200);
            }
            Assert.AreEqual(Education.Bac2, world.Education);
            Assert.IsTrue(world.TakeJob(teacher));
        }

        [Test]
        public void TwoUnpaidMonths_LoseTheHome()
        {
            var world = new World(Abidjan.City, Profile("village"), "Aya", 1);
            world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio);
            Live(world, 15 * 24 * 60);
            Assert.IsFalse(world.HasHome);
            Assert.GreaterOrEqual(world.Money, 0);
            world.StayWithFamily();
            Live(world, 14 * 24 * 60);
            Assert.IsTrue(world.HasHome);
        }

        [Test]
        public void Offline_LifeGoesOn_ButNobodyIsEvicted()
        {
            World worker = NewWorld();
            worker.TakeJob(Job.Find("banque"));
            int before = worker.Money;
            worker.AdvanceTo(worker.Clock.TotalMinutes + 14 * GameClock.MinutesPerDay, false);
            Assert.Greater(worker.DaysWorked, 7);
            Assert.Greater(worker.Money, before);
            Assert.IsNull(worker.PendingEvent);

            var idle = new World(Abidjan.City, Profile("village"), "Aya", 1);
            idle.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio);
            idle.AdvanceTo(idle.Clock.TotalMinutes + 100 * GameClock.MinutesPerDay, false);
            Assert.IsTrue(idle.HasHome);
            Assert.LessOrEqual(idle.Debt, 2 * idle.MonthlyCharges);
            Assert.Greater(idle.Player.Needs[NeedType.Hunger], 0f);

            // Sans un sou, on mange quand même chez le voisin : la faim ne reste jamais à zéro.
            for (int hour = 0; hour < 10 * 24; hour++)
            {
                idle.AdvanceTo(idle.Clock.TotalMinutes + 60, false);
                Assert.Greater(idle.Player.Needs[NeedType.Hunger], 0f, $"heure {hour}");
            }
        }

        [Test]
        public void SharedTime_IsTheSameForEveryone()
        {
            DateTime start = SharedTime.Epoch.AddDays(200);
            Assert.AreEqual(GameClock.MinutesPerDay, SharedTime.At(start.AddHours(1)) - SharedTime.At(start), 0.001);
        }

        [Test]
        public void EveryEvent_HasAFreeChoice()
        {
            foreach (LifeEvent e in LifeEvents.All)
                Assert.IsTrue(Array.Exists(e.Choices, c => c.Cost == 0) || e.Id == "proprietaire" && e.Choices[0].Cost == 0, e.Id);
        }

        [Test]
        public void SaveAndLoad_KeepsTheGame()
        {
            World world = NewWorld();
            world.TakeJob(Job.Find("comptable"));
            world.TryBuy(Def("tv"), new Cell(4, 7), 0);
            world.TryToggleWall(new WallEdge(5, 5, true));
            Live(world, 3 * 24 * 60 + 200);

            World copy = World.Load(Abidjan.City, world.Save(), 5);
            Assert.AreEqual(world.Money, copy.Money);
            Assert.AreEqual(world.Clock.ToString(), copy.Clock.ToString());
            Assert.AreEqual(world.Commune, copy.Commune);
            Assert.AreEqual(world.Job, copy.Job);
            Assert.AreEqual(world.Furniture.Count, copy.Furniture.Count);
            Assert.AreEqual(world.Grid.Walls.Count, copy.Grid.Walls.Count);
            Assert.AreEqual(world.Player.State == SimState.Away, copy.Player.State == SimState.Away);
            Assert.IsFalse(copy.Grid.IsFree(new Cell(5, 7)));
            Assert.AreEqual(world.Player.Needs.Mood, copy.Player.Needs.Mood, 0.001f);
            Live(copy, 24 * 60);
        }

        [Test]
        public void Map_ContainsEveryCommune()
        {
            CityMap map = CityMap.Parse(MapText.Load());
            foreach (Commune commune in Abidjan.City.Communes)
            {
                MapArea area = map.AreaAt(new MapPoint(commune.X, commune.Y));
                Assert.IsNotNull(area, commune.Name);
                Assert.AreEqual(commune.Id, area.CommuneId);
            }
        }

        // Un joueur raisonnable : le logement le moins cher, le meilleur emploi accessible, des provisions.
        [Test]
        public void SixMonths_AreLivableForEveryProfile(
            [Values("village", "etudiant", "diplome", "binguiste")] string profile, [Values(1, 2, 3)] int seed)
        {
            var world = new World(Abidjan.City, Profile(profile), "Aya", seed);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio));
            var lowest = new float[Needs.Count];
            for (int i = 0; i < lowest.Length; i++) lowest[i] = 100f;
            double mood = 0;
            int minutes = 6 * 7 * 24 * 60, unpaid = 0, events = 0;

            for (int minute = 0; minute < minutes; minute++)
            {
                if (world.PendingEvent != null) events++;
                Live(world, 1);
                Assert.IsTrue(world.HasHome, "logement perdu");
                Assert.GreaterOrEqual(world.Money, 0);
                unpaid = Math.Max(unpaid, world.UnpaidMonths);
                if (minute % 60 == 0 && world.Player.State != SimState.Away)
                {
                    Job best = null;
                    foreach (Job job in Job.All)
                        if (job.Investment == 0 && world.WhyCannotTake(job) == null && (best == null || job.MonthlyPay > best.MonthlyPay)) best = job;
                    if (world.Job == null) world.TakeJob(best);
                    if (world.GasPercent == 0) world.BuyGas();
                    if (world.Provisions < 2 && world.Clock.HourOfDay > 17f && world.Clock.HourOfDay < 20f && world.Money > 6000)
                        world.Do(Activity.Find("marche"));
                    if (world.Player.Needs[NeedType.Fun] < 30f && !world.Clock.IsNight && world.Player.QueuedCount == 0)
                        world.Do(Activity.Find(world.Money > 60000 ? "maquis" : "football"));
                }
                for (int i = 0; i < lowest.Length; i++) lowest[i] = Math.Min(lowest[i], world.Player.Needs[(NeedType)i]);
                mood += world.Player.Mood / minutes;
            }
            TestContext.WriteLine($"{profile} {seed} : argent {world.Money}, impayés max {unpaid}, humeur {mood:0}, événements {events}, échelon {world.JobLevel}, " +
                $"mini faim {lowest[0]:0} énergie {lowest[1]:0} hygiène {lowest[2]:0} vessie {lowest[3]:0} loisirs {lowest[4]:0} social {lowest[5]:0}");
            Assert.Greater(lowest[(int)NeedType.Hunger], 0f, "affamé");
            Assert.Greater(mood, 45.0);
        }

        /// <summary>Fait passer le temps en répondant aux événements par un choix gratuit.</summary>
        static void Live(World world, int minutes)
        {
            for (int i = 0; i < minutes; i++)
            {
                if (world.PendingEvent != null)
                    Assert.IsTrue(world.Answer(Array.Find(world.PendingEvent.Choices, c => c.Cost == 0)));
                world.Tick(1f);
            }
        }

        [Test]
        public void Wishes_AreFour_AndTheJobComesFirst()
        {
            World world = NewWorld();
            world.Tick(0.25f);
            Assert.AreEqual(Wish.MaxActive, world.Wishes.Count);
            Assert.AreEqual("emploi", world.Wishes[0].Wish.Id);
            world.DropWish("emploi");
            Assert.AreEqual("emploi", world.Wishes[0].Wish.Id, "sans travail, ce souhait reste");

            string dropped = world.Wishes[1].Wish.Id;
            world.DropWish(dropped);
            Assert.AreEqual(Wish.MaxActive, world.Wishes.Count);
            foreach (ActiveWish wish in world.Wishes) Assert.AreNotEqual(dropped, wish.Wish.Id);
        }

        [Test]
        public void Wish_GivesItsReward_WhenItComesTrue()
        {
            World world = NewWorld();
            world.Tick(0.25f);
            Job job = Job.Find("livreur");
            Assert.IsTrue(world.TakeJob(job));
            string news = "";
            world.Message += text => news += text;
            world.Tick(0.25f);
            StringAssert.Contains("Souhait réalisé : Trouver un travail", news);
            foreach (ActiveWish wish in world.Wishes) Assert.AreNotEqual("emploi", wish.Wish.Id);
        }

        [Test]
        public void Wishes_SurviveASave()
        {
            World world = NewWorld();
            world.Tick(0.25f);
            world.Report(world.Wishes[1].Wish.Deed);
            World copy = World.Load(Abidjan.City, world.Save(), 2);
            Assert.AreEqual(world.Wishes.Count, copy.Wishes.Count);
            for (int i = 0; i < copy.Wishes.Count; i++)
            {
                Assert.AreEqual(world.Wishes[i].Wish.Id, copy.Wishes[i].Wish.Id);
                Assert.AreEqual(world.Wishes[i].Done, copy.Wishes[i].Done);
            }
        }

        [Test]
        public void Body_WeighsWhatWasAsked()
        {
            var look = new Online.PlayerLook { Sex = 1, Height = 186, Weight = 75 };
            BodyMeasures.Clamp(look);
            Assert.AreEqual(75, look.Weight);
            Assert.AreEqual(0.5f, BodyMeasures.FatnessOf(look), 0.05f, "corps moyen");
            look.Height = 250;
            look.Weight = 255;
            BodyMeasures.Clamp(look);
            Assert.AreEqual(BodyMeasures.MaxHeight, look.Height);
            Assert.AreEqual(1f, BodyMeasures.FatnessOf(look), 0.02f);
        }
    }
}
