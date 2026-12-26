using System;
using System.Collections.Generic;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Core.Tests
{
    public class CoreTests
    {
        static FurnitureDefinition Def(string id) => FurnitureCatalog.Get(id);

        static World NewWorld(int money = 700000, Education education = Education.Master, string commune = "abobo", HousingType type = HousingType.Studio)
        {
            World world = Homeless(money, education);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find(commune), type));
            return world;
        }

        static World Homeless(int money, Education education = Education.Bac, int seed = 1) =>
            new World(Abidjan.City, "Aya", seed, start: new StartPoint { Money = money, Education = education });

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
            var world = Homeless(200000);
            Assert.IsTrue(world.CanAfford(Abidjan.City.Find("abobo"), HousingType.Studio));
            Assert.IsFalse(world.CanAfford(Abidjan.City.Find("cocody"), HousingType.Studio));
            Assert.IsFalse(world.MoveTo(Abidjan.City.Find("cocody"), HousingType.Studio));
            Assert.IsFalse(Abidjan.City.Find("plateau").Offers(HousingType.Villa));
        }

        [Test]
        public void EveryHome_IsFullyReachable([Values] HousingType type)
        {
            var world = Homeless(4000000);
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
        public void Everyone_StartsWithTheSameMoneyAndLevel()
        {
            var world = new World(Abidjan.City, "Aya", 1);
            Assert.AreEqual(300000, world.Money);
            Assert.AreEqual(Education.Bac, world.Education);
        }

        [Test]
        public void Degrees_ArePaid_RaiseTheSalary_AndOpenOnlyTheirField()
        {
            World world = NewWorld(1600000, Education.Bac);
            Job accountant = Job.Find("comptable"), controller = Job.Find("controleur"), nurse = Job.Find("infirmier"), cashier = Job.Find("caisse");
            Assert.IsFalse(world.TakeJob(accountant), "sans BTS");
            Assert.IsFalse(world.Do(Activity.Find(Activity.Course)), "pas encore inscrit");
            Assert.AreEqual(110000, world.PayFor(cashier, 1));

            int before = world.Money;
            Assert.IsTrue(world.Enroll(StudyField.Finance));
            Assert.AreEqual(before - 300000, world.Money);
            Assert.IsFalse(world.Enroll(StudyField.Health), "une seule inscription à la fois");
            Study(world);
            Assert.AreEqual(Education.Bts, world.LevelIn(StudyField.Finance));
            Assert.IsNull(world.WhyCannotTake(accountant));
            Assert.IsNotNull(world.WhyCannotTake(controller), "la licence manque");

            Assert.IsTrue(world.Enroll(StudyField.Finance));
            Study(world);
            Assert.IsNull(world.WhyCannotTake(controller));
            Assert.IsNotNull(world.WhyCannotTake(nurse), "autre filière");
            Assert.AreEqual(110000 * 135 / 100, world.PayFor(cashier, 1), "même poste, meilleur salaire");

            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(Education.Licence, copy.LevelIn(StudyField.Finance));
            Assert.AreEqual(Education.Bac, copy.LevelIn(StudyField.Health));
        }

        [Test]
        public void EveryField_OpensOneJobPerDegree()
        {
            foreach (StudyField field in StudyField.All)
                foreach (Degree degree in Degree.All)
                    if (degree.Price > 0) Assert.IsNotNull(Job.For(field, degree.Level), $"{field.Name} {degree.Name}");
        }

        static void Study(World world)
        {
            for (int i = world.Study.Lessons; i > 0; i--)
            {
                Assert.IsTrue(world.Do(Activity.Find(Activity.Course)));
                Live(world, 200);
            }
            Assert.IsNull(world.Study);
        }

        [Test]
        public void TwoUnpaidMonths_LoseTheHome()
        {
            var world = Homeless(200000);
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

            var idle = Homeless(200000);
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
        public void SixMonths_AreLivable([Values(200000, 300000)] int money, [Values(1, 2, 3)] int seed)
        {
            var world = Homeless(money, Education.Bac, seed);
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
                        if (job.Investment == 0 && job.ExamFee == 0 && !job.IsIllegal && world.WhyCannotTake(job) == null && (best == null || job.MonthlyPay > best.MonthlyPay)) best = job;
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
            TestContext.WriteLine($"{money} {seed} : argent {world.Money}, impayés max {unpaid}, humeur {mood:0}, événements {events}, échelon {world.JobLevel}, " +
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
        public void Sentences_DoubleEachTime_AndSurrenderHalvesThem()
        {
            World world = NewWorld();
            world.Law.Arrest("Test.");
            Assert.AreEqual(600, world.Law.JailSeconds, 1);
            Assert.AreEqual(0, world.Money);
            Assert.IsTrue(world.Law.DoInPrison(PrisonActivity.Find("couture")));
            Assert.IsFalse(world.Law.DoInPrison(PrisonActivity.Find("menuiserie")), "une seule remise de peine à la fois");
            Assert.AreEqual(540, world.Law.JailSeconds, 1);
            Assert.AreEqual("Tu es en prison", world.WhyCannotTake(Job.Find("livreur")));
            world.Tick(world.Law.JailSeconds * (float)SharedTime.GameMinutesPerSecond + 1f);
            Assert.IsFalse(world.Law.IsJailed);
            StringAssert.StartsWith("Casier", world.WhyCannotTake(Job.Find(Job.PoliceId)));
            Assert.IsNull(world.WhyCannotTake(Job.Find("livreur")));
            world.Law.Arrest("Test.", true);
            Assert.AreEqual(600, world.Law.JailSeconds, 1, "vingt minutes, divisées par deux");
        }

        [Test]
        public void Law_SurvivesASave()
        {
            World world = NewWorld();
            world.Law.Arrest("Test.");
            World loaded = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(world.Law.JailUntil, loaded.Law.JailUntil);
            Assert.AreEqual(1, loaded.Law.Arrests);
            Assert.AreEqual(world.Law.RecordUntilDay, loaded.Law.RecordUntilDay);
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

        [Test]
        public void Complaint_IsAnsweredTheNextDay_AndNeverPaysTwice()
        {
            int solved = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var world = new World(Abidjan.City, "Awa", seed);
                world.MoveTo(Abidjan.City.Find("yopougon"), HousingType.Studio);
                Assert.IsFalse(world.Law.ReportTheft(), "rien n'a été volé");
                LifeEvents.Find("sac").OnStart(world);
                Assert.AreEqual(15000, world.Law.Stolen);
                Assert.IsTrue(world.Law.ReportTheft());
                Assert.IsFalse(world.Law.ReportTheft());
                bool isFound = false;
                world.Message += text => isFound |= text.StartsWith("Ta plainte a abouti");
                world.Tick((float)(2 * GameClock.MinutesPerDay));
                Assert.AreEqual(0, world.Law.ComplaintDay);
                if (isFound) solved++;
            }
            Assert.That(solved, Is.InRange(8, 28));
        }

        [Test]
        public void StationsAndPrison_AreReachable()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap street = StreetMap.Of(commune.Id);
                StreetPlace door = street.NearestUse(street.Spawn, float.MaxValue, place => place.Use == PlaceUse.EnterStation);
                Assert.IsNotNull(door, commune.Id);
                Assert.IsNotNull(street.FindPath(street.Spawn, door.Entrance), commune.Id);
            }
            foreach (string id in new[] { StreetMap.PrisonId, StreetMap.StationOf("yopougon") })
            {
                StreetMap inside = StreetMap.Of(id);
                foreach (StreetPlace place in inside.Places) Assert.IsNotNull(inside.FindPath(inside.Spawn, place.Entrance), id + " " + place.Name);
            }
            foreach (PrisonActivity activity in PrisonActivity.All)
                Assert.IsNotNull(StreetMap.Of(StreetMap.PrisonId).NearestUse(new MapPoint(0f, 0f), float.MaxValue, place => place.Activity == activity), activity.Id);
        }
    }
}
