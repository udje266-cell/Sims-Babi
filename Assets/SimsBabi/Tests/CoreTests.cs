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
            foreach (Fitting fitting in new[] { Fitting.Rental, Fitting.Empty, Fitting.Furnished }) CheckReachable(World.Plan(type, fitting));
        }

        static void CheckReachable(World world)
        {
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
            Assert.IsTrue(shower.IsUsedBy(world.Player));
            world.Tick(30f);
            Assert.Greater(world.Player.Needs[NeedType.Hygiene], 90f);
            Assert.IsFalse(shower.IsFull);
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
            World world = Rich(1600000, Education.Bac);
            Job accountant = Job.Find("comptable"), controller = Job.Find("controleur"), nurse = Job.Find("infirmier"), cashier = Job.Find("caisse");
            Assert.IsFalse(world.TakeJob(accountant), "sans BTS");
            Assert.IsFalse(world.Do(Activity.Find(Activity.Course)), "pas encore inscrit");
            Assert.AreEqual(110000, world.PayFor(cashier, 1));

            int before = world.Funds;
            Assert.IsTrue(world.Enroll(StudyField.Finance));
            Assert.AreEqual(before - 300000, world.Funds);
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
            Assert.AreEqual("telephone", world.Wishes[1].Wish.Id);

            string dropped = world.Wishes[2].Wish.Id;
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

        const int Day = 24 * 60;

        /// <summary>Un joueur équipé : téléphone, puce Mandarine et compte La Vague.</summary>
        static World WithPhone(int money = 700000, Education education = Education.Master)
        {
            World world = NewWorld(money, education);
            Assert.IsTrue(world.Phone.BuyHandset(Handset.Find("brique")));
            Assert.IsTrue(world.Phone.BuySim(Operator.Find("mandarine")));
            return world;
        }

        /// <summary>Un joueur aisé : l'essentiel est sur La Vague, puisqu'on ne porte qu'un million.</summary>
        static World Rich(int onWave, Education education = Education.Master)
        {
            SaveData data = WithPhone(700000, education).Save();
            data.wave.balance = onWave;
            return World.Load(Abidjan.City, data, 1);
        }

        [Test]
        public void Phone_IsBoughtFirst_ThenTheSim()
        {
            World world = NewWorld();
            Operator mandarine = Operator.Find("mandarine");
            Assert.IsNull(world.Phone.Handset, "personne n'a de téléphone au départ");
            Assert.IsFalse(world.Phone.BuySim(mandarine), "pas de puce sans téléphone");
            Assert.IsFalse(world.Phone.Use(Usage.Message, "atn"));
            int money = world.Money;
            Handset handset = Handset.Find("brique");
            Assert.IsTrue(world.Phone.BuyHandset(handset));
            Assert.IsFalse(world.Phone.BuyHandset(handset), "deux fois le même");
            Assert.IsFalse(world.Wave.IsOpen);
            Assert.IsTrue(world.Phone.BuySim(mandarine));
            Assert.AreEqual(money - handset.Price - mandarine.SimPrice, world.Money);
            Assert.IsTrue(world.Wave.IsOpen, "la première puce ouvre La Vague");

            Assert.IsTrue(world.Phone.BuySim(Operator.Find("atn")));
            Assert.IsFalse(world.Phone.BuySim(Operator.Find("bouj")), "deux puces au maximum");
        }

        [Test]
        public void Messages_UseTheFreeQuota_ThenThePlan_ThenTheCredit()
        {
            World world = WithPhone();
            Phone phone = world.Phone;
            for (int i = 0; i < 5; i++) Assert.IsTrue(phone.Use(Usage.Message, "mandarine"), "cinq messages gratuits par jour");
            Assert.AreEqual(UsageSource.None, phone.CostOf(Usage.Message, "mandarine").Source);
            Assert.IsFalse(phone.Use(Usage.Message, "mandarine"));

            Plan plan = Plan.Find("mandarine-messages-1");
            Assert.IsTrue(phone.BuyPlan(plan, false));
            Assert.IsTrue(phone.Use(Usage.Message, "atn"));
            Assert.AreEqual(plan.Messages - 2, phone.PlanLeft(phone.Sim, Usage.Message), "vers un autre réseau, tout compte double");

            Live(world, Day + 10);
            Assert.AreEqual(0, phone.PlanLeft(phone.Sim, Usage.Message), "forfait terminé");
            Assert.AreEqual(5, phone.FreeLeft(Usage.Message), "le quota gratuit revient chaque jour");
            for (int i = 0; i < 5; i++) phone.Use(Usage.Message, "mandarine");
            Assert.IsTrue(phone.BuyCredit(200, false));
            Assert.IsTrue(phone.Use(Usage.Message, "mandarine"));
            Assert.AreEqual(200 - phone.Sim.Operator.MessagePrice, phone.Sim.credit);
        }

        [Test]
        public void Wave_SendingCostsOnePercent()
        {
            World world = WithPhone();
            Wave wave = world.Wave;
            Assert.IsTrue(wave.Deposit(200000));
            Assert.AreEqual(200000, wave.Balance);
            Assert.IsNotNull(wave.WhyCannotSend(1000), "un compte neuf attend une journée");
            Live(world, Day + 10);
            Assert.IsNull(wave.WhyCannotSend(1000));
            Assert.IsNotNull(wave.WhyCannotSend(200000), "il faut aussi de quoi payer les frais");
            Assert.AreEqual(1, Wave.FeeOf(1), "arrondi au franc supérieur");

            WaveEntry sent = wave.Send(50000, "koffi", "Koffi");
            Assert.AreEqual(149500, wave.Balance);
            Assert.IsTrue(wave.IsRepeat("koffi", 50000), "double appui");
            Assert.IsNotNull(wave.Cancelable(sent.id));
            wave.Cancel(sent);
            Assert.AreEqual(200000, wave.Balance);
            Assert.IsNull(wave.Cancelable(sent.id), "une seule annulation");
        }

        [Test]
        public void Cash_StopsAtOneMillion_AndTheRestGoesToTheWave()
        {
            World world = WithPhone();
            int before = world.Money + world.Wave.Balance;
            world.Earn(150000000);
            Assert.AreEqual(World.CashLimit, world.Money);
            Assert.AreEqual(before + 150000000, world.Money + world.Wave.Balance, "rien ne se perd, et La Vague n'a pas de plafond");
            Assert.IsFalse(world.Wave.Withdraw(1), "plus de place en liquide");
            Assert.IsTrue(world.TrySpend(200000));
            Assert.IsFalse(world.Wave.Withdraw(200001));
            Assert.IsTrue(world.Wave.Withdraw(200000));
            Assert.IsNotNull(world.Wave.WhyCannotSend(int.MaxValue));

            World without = NewWorld();
            int start = without.Money;
            without.Earn(World.CashLimit);
            Assert.AreEqual(World.CashLimit, without.Money);
            Assert.IsTrue(without.TrySpend(100000));
            Assert.AreEqual(World.CashLimit, without.Money, "ce qui attendait reprend la place");
            Assert.IsTrue(without.TrySpend(World.CashLimit));
            Assert.AreEqual(start - 100000, without.Money);
        }

        [Test]
        public void Moving_WithFullPockets_UsesTheDeposit_AndNeverGoesBelowZero()
        {
            World world = NewWorld();
            world.Earn(World.CashLimit);
            int before = world.MovingBudget;
            Commune cocody = Abidjan.City.Find("cocody");
            HousingType type = HousingType.Studio;
            foreach (HousingType other in System.Enum.GetValues(typeof(HousingType)))
                if (world.CanAfford(cocody, other)) type = other;
            int cost = world.EntryCost(cocody, type);
            Assert.IsTrue(world.MoveTo(cocody, type));
            Assert.LessOrEqual(world.Money, World.CashLimit);
            Assert.GreaterOrEqual(world.Money, Math.Min(World.CashLimit, before - cost), "l'entrée est payée une fois, le reste est rendu");
        }

        [Test]
        public void IllegalMoney_IsHardToDeposit_AndPrisonTakesOnlyTheCash()
        {
            World world = WithPhone();
            world.TrySpend(world.Money);
            Assert.IsTrue(world.TakeJob(Job.Find("essence")));
            for (int day = 0; day < 60 && world.DirtyMoney < 60000; day++)
            {
                Live(world, Day);
                if (world.Law.IsJailed || world.Job == null) break;
            }
            if (world.DirtyMoney < 60000) Assert.Inconclusive("arrêté trop tôt avec cette graine");

            float clues = world.Law.Clues;
            int clean = world.Money - world.DirtyMoney;
            if (clean > 0) Assert.IsTrue(world.Wave.Deposit(clean), "l'argent honnête passe d'abord");
            Assert.AreEqual(clues, world.Law.Clues);
            Assert.IsFalse(world.Wave.Deposit(Wave.SmallDeposit + 1000), "l'agent demande d'où vient l'argent");
            Assert.Greater(world.Law.Clues, clues);
        }

        [Test]
        public void Bail_IsPaidWithTheWave_NotWithCash()
        {
            World world = WithPhone();
            world.Law.Arrest("Test.");
            Assert.AreEqual(0, world.Money);
            Assert.IsFalse(world.Law.PayBail(), "rien sur La Vague");
            Assert.IsTrue(world.Law.IsJailed);

            World rich = WithPhone();
            rich.Wave.Deposit(250000);
            rich.Law.Arrest("Test.");
            Assert.AreEqual(250000, rich.Wave.Balance, "la prison ne prend que le liquide");
            int bail = rich.Law.Bail;
            Assert.IsTrue(rich.Law.PayBail());
            Assert.IsFalse(rich.Law.IsJailed);
            Assert.AreEqual(250000 - bail, rich.Wave.Balance);
            Assert.Greater(rich.Law.RecordDaysLeft, 0, "le casier reste");
        }

        [Test]
        public void PhoneAndWave_SurviveASave()
        {
            World world = WithPhone();
            world.Phone.BuyPlan(Plan.Find("mandarine-mixte-3"), false);
            world.Phone.Use(Usage.Call, "mandarine");
            world.Wave.Deposit(100000);
            World copy = World.Load(Abidjan.City, world.Save(), 3);
            Assert.AreEqual(world.Phone.Handset, copy.Phone.Handset);
            Assert.AreEqual(world.Phone.Sim.number, copy.Phone.Sim.number);
            Assert.AreEqual(world.Phone.PlanLeft(world.Phone.Sim, Usage.Data), copy.Phone.PlanLeft(copy.Phone.Sim, Usage.Data));
            Assert.AreEqual(world.Phone.FreeLeft(Usage.Call), copy.Phone.FreeLeft(Usage.Call));
            Assert.AreEqual(100000, copy.Wave.Balance);
            Assert.AreEqual(1, copy.Wave.History.Count);
        }

        static SimAgent Visitor(World host, out World own, string id = "k1")
        {
            own = new World(Abidjan.City, "Koffi", 2, start: new StartPoint { Money = 50000, Education = Education.Bac });
            return host.Welcome(id, "Koffi", new Online.PlayerLook(), own);
        }

        [Test]
        public void Visitor_KeepsHisOwnNeeds_AndDoesNotGetTired()
        {
            World world = NewWorld();
            SimAgent visitor = Visitor(world, out World own);
            Assert.AreSame(own.Player.Needs, visitor.Needs);
            float hunger = visitor.Needs[NeedType.Hunger];
            world.Tick(60f);
            Assert.AreEqual(hunger, visitor.Needs[NeedType.Hunger], "ses besoins baissent dans sa partie, pas deux fois");
            Assert.IsNull(visitor.Current, "il attend les ordres de son joueur");
            Assert.AreEqual(1, world.VisitorCount);
        }

        [Test]
        public void Visitor_NeedsPermission_ForTheShower()
        {
            World world = NewWorld();
            SimAgent visitor = Visitor(world, out _);
            FurnitureDefinition shower = Def("shower");
            Assert.IsNull(world.WhyCannotUse(shower));
            Assert.IsNotNull(world.WhyCannotUse(shower, visitor));
            world.SetAccess(true, true);
            Assert.IsNull(world.WhyCannotUse(shower, visitor));
        }

        [Test]
        public void Visitor_PaysForWhatHeCooks()
        {
            World world = NewWorld();
            SimAgent visitor = Visitor(world, out World own);
            FurnitureDefinition stove = null;
            foreach (FurnitureDefinition item in FurnitureCatalog.All)
                if (item.UsesProvision) stove = item;
            int provisions = world.Provisions, hostMoney = world.Funds, before = own.Funds;
            world.Consume(stove, visitor);
            Assert.AreEqual(provisions, world.Provisions);
            Assert.AreEqual(hostMoney, world.Funds);
            Assert.AreEqual(before - World.IngredientPrice, own.Funds);
        }

        [Test]
        public void Sofa_SeatsTwo_AndNoMore()
        {
            World world = NewWorld();
            Assert.IsTrue(world.TryBuy(Def("sofa"), new Cell(4, 5), 0));
            Furniture sofa = world.FurnitureAt(new Cell(4, 5));
            var visitors = new List<SimAgent> { Visitor(world, out _, "a1"), Visitor(world, out _, "b1"), Visitor(world, out _, "c1") };
            foreach (SimAgent visitor in visitors) visitor.Command(SimOrder.Use(sofa));
            for (int i = 0; i < 20; i++) world.Tick(0.5f);
            List<SimAgent> seated = visitors.FindAll(visitor => visitor.State == SimState.Using);
            Assert.AreEqual(2, seated.Count);
            Assert.IsTrue(sofa.IsFull);
            Assert.AreNotEqual(seated[0].Seat, seated[1].Seat);
            world.SeeOff(seated[0].Id);
            Assert.IsFalse(sofa.IsFull, "sa place se libère");
        }

        [Test]
        public void Door_CanBeClosed_AndHoldsSixFriends()
        {
            World world = NewWorld();
            Assert.IsNull(world.WhyCannotVisit());
            world.SetAccess(false, false);
            Assert.IsNotNull(world.WhyCannotVisit());
            Assert.IsFalse(World.Load(Abidjan.City, world.Save(), 1).IsHomeOpen, "le réglage est gardé");
            world.SetAccess(true, false);
            for (int i = 0; i < World.MaxVisitors; i++) Visitor(world, out _, "v" + i);
            Assert.IsNotNull(world.WhyCannotVisit());
            Assert.IsNotNull(Homeless(1000).WhyCannotVisit(), "pas de logement");
        }

        [Test]
        public void Moving_SendsVisitorsAway()
        {
            World world = Rich(1500000);
            Visitor(world, out _);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("yopougon"), HousingType.Studio));
            Assert.AreEqual(0, world.VisitorCount);
        }

        [Test]
        public void Areas_MatchThePlans()
        {
            for (int i = 0; i < Housing.Count; i++)
            {
                HouseGrid grid = World.Plan((HousingType)i, Fitting.Empty).Grid;
                int area = 0;
                for (int x = 0; x < grid.Width; x++)
                    for (int y = 0; y < grid.Height; y++)
                        if (grid.IsIndoor(new Cell(x, y))) area++;
                Assert.AreEqual(area, Estate.Area((HousingType)i));
            }
        }

        [Test]
        public void Owner_PaysNoRent_AndCanResell()
        {
            Commune abobo = Abidjan.City.Find("abobo");
            World world = Rich(4500000);
            int budget = world.BuyingBudget, price = Estate.Price(abobo, HousingType.TwoRooms, true);
            Assert.IsTrue(world.BuyHome(abobo, HousingType.TwoRooms, true));
            Assert.AreEqual(budget - price, world.Funds, "caution rendue, prix payé");
            Assert.IsTrue(world.IsOwner);
            Assert.AreEqual(0, world.Rent);
            Assert.Greater(world.UtilityBill, 0, "l'eau et le courant restent à payer");
            Assert.IsTrue(world.Sell(world.FurnitureAt(new Cell(3, 7))), "les meubles sont à lui");
            Assert.IsFalse(world.MoveTo(abobo, HousingType.Studio), "il faut vendre avant de louer");
            Assert.IsTrue(world.SellHome());
            Assert.IsFalse(world.HasHome);
            Assert.Less(world.Funds, budget, "revendre fait perdre un peu");
        }

        [Test]
        public void EmptyHome_IsCheaper_AndHasNoBed()
        {
            Commune yop = Abidjan.City.Find("yopougon");
            Assert.Less(Estate.Price(yop, HousingType.Studio, false), Estate.Price(yop, HousingType.Studio, true));
            World world = Rich(4500000);
            Assert.IsTrue(world.BuyHome(yop, HousingType.Studio, false));
            Assert.IsFalse(world.Owns("bed"));
            Assert.IsTrue(world.Owns("toilet"));
        }

        [Test]
        public void Home_CannotBeBoughtWithDirtyMoney()
        {
            Commune abobo = Abidjan.City.Find("abobo");
            SaveData data = NewWorld(400000).Save();
            data.money += 3000000;
            data.dirtyMoney = 3000000;
            World world = World.Load(Abidjan.City, data, 1);
            Assert.IsFalse(world.BuyHome(abobo, HousingType.Studio, false));
            Assert.AreEqual(3000000, world.DirtyMoney);
        }

        [Test]
        public void OwnerInDebt_LosesPower_NotTheHome()
        {
            World world = Rich(4500000);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("abobo"), HousingType.Studio, true));
            world.TryPay(world.Funds, "Test");
            for (int i = 0; i < World.MaxUnpaidMonths; i++)
            {
                world.Tick(7 * Day);
                world.TryPay(world.Funds, "Test");
            }
            Assert.IsTrue(world.HasHome);
            Assert.IsFalse(world.HasPower);
            world.Earn(world.Debt);
            Assert.IsTrue(world.PayDebt());
            Assert.IsFalse(world.IsPowerCutForDebt);
        }

        [Test]
        public void Stay_KeepsTheHomeAsItWas()
        {
            World world = Rich(1500000);
            Assert.IsTrue(world.TryBuy(Def("tv"), new Cell(4, 7), 0));
            int count = world.Furniture.Count, rent = world.Rent, bill = world.UtilityBill;
            Commune cocody = Abidjan.City.Find("cocody");
            Assert.IsTrue(world.BookStay(cocody, HousingType.TwoRooms, 2));
            Assert.AreEqual(cocody, world.Commune);
            Assert.AreEqual("abobo", world.MainCommune.Id);
            Assert.AreEqual(bill, world.UtilityBill, "les factures sont celles du vrai logement");
            Assert.IsFalse(world.TryBuy(Def("plant"), new Cell(4, 4), 0), "on ne change rien");
            Assert.IsFalse(world.Sell(world.Furniture[0]));
            Assert.IsNull(world.WhyCannotVisit(), "les amis peuvent venir");

            // Enregistrée en plein séjour, la partie reprend au même point.
            World copy = World.Load(Abidjan.City, world.Save(), 4);
            copy.AdvanceTo(world.Clock.TotalMinutes + 2 * Day + 10, false);
            Assert.IsFalse(copy.IsStaying);
            Assert.AreEqual("abobo", copy.Commune.Id);
            Assert.AreEqual(count, copy.Furniture.Count);
            Assert.AreEqual(rent, copy.Rent);
            Assert.IsNotNull(copy.FurnitureAt(new Cell(4, 7)));
        }

        [Test]
        public void Stay_CanBeExtended_AndCostsLessByTheWeek()
        {
            Commune yop = Abidjan.City.Find("yopougon");
            Assert.Less(Estate.StayPrice(yop, HousingType.Studio, 7), 7 * Estate.NightPrice(yop, HousingType.Studio));
            World world = Rich(1500000);
            Assert.IsTrue(world.BookStay(yop, HousingType.Studio, 1));
            double until = world.StayUntil;
            int before = world.Funds;
            Assert.IsTrue(world.ExtendStay());
            Assert.AreEqual(until + Day, world.StayUntil);
            Assert.AreEqual(before - world.ExtraNightPrice, world.Funds);
        }

        [Test]
        public void Body_WeighsWhatWasAsked()
        {
            var look = new Online.PlayerLook { Sex = 1, Height = 186, Weight = 75 };
            BodyMeasures.Clamp(look);
            Assert.AreEqual(75, look.Weight);
            Assert.That(BodyMeasures.FatnessOf(look), Is.InRange(0.15f, 0.45f), "21,7 kg/m² : ni maigre, ni rond");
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

        [Test]
        public void Shops_EveryGoodIsUseful()
        {
            Shop.Load(MapText.Shops());
            Shop shop = Shop.At("yopougon", "Galaxie Yop");
            Assert.IsNotNull(shop);
            StreetMap plan = StreetMap.Of(shop.PlanId);
            foreach (Aisle aisle in shop.Aisles)
            {
                Assert.IsNotNull(plan.NearestUse(plan.Spawn, float.MaxValue, place => place.AisleId == aisle.Id), aisle.Id);
                foreach (Good good in aisle.Goods)
                {
                    Assert.Greater(good.Meals + good.Hunger + good.Energy + good.Hygiene + good.Fun + good.Social, 0f, good.Id);
                    Assert.LessOrEqual(good.Size, Bag.Capacity);
                    Assert.Greater(good.Price * good.Stock * good.Uses, 0, good.Id);
                    // Un repas du magasin coûte à peu près celui du marché (625 F).
                    if (good.Meals > 0) Assert.That(good.Price / good.Meals, Is.InRange(450, 700), good.Id);
                }
            }
            foreach (StreetPlace place in plan.Places)
                if (place.AisleId != null) Assert.IsNotNull(shop.FindAisle(place.AisleId), place.AisleId);
        }

        [Test]
        public void Garments_AreReadAndWrittenTheSame()
        {
            Shop.Load(MapText.Shops());
            int clothes = 0;
            foreach (Shop shop in Shop.All)
                foreach (Aisle aisle in shop.Aisles)
                    foreach (Good good in aisle.Goods)
                    {
                        if (!good.IsGarment) continue;
                        clothes++;
                        Assert.IsTrue(Garment.TryParse(good.Garment.ToString(), out Garment read), good.Id);
                        Assert.AreEqual(good.Garment, read);
                        Assert.AreEqual(1, good.Size);
                        // Une friperie coûte toujours moins cher que le neuf.
                        if (!shop.IsSecondHand) continue;
                        foreach (Aisle other in Shop.All[1].Aisles)
                            foreach (Good fresh in other.Goods)
                                if (fresh.Sex == good.Sex && fresh.Garment.Equals(good.Garment)) Assert.Less(good.Price, fresh.Price, good.Id);
                    }
            Assert.Greater(clothes, 300);
            foreach (string broken in new[] { "", "3.0.0", "0.256.0", "0.0", "a.b.c", "0.0.0.0" }) Assert.IsFalse(Garment.TryParse(broken, out _), broken);
        }

        [Test]
        public void Returns_NeverLaunderMoney()
        {
            Shop.Load(MapText.Shops());
            World world = NewWorld();
            SaveData data = world.Save();
            data.money = 10000;
            data.dirtyMoney = 10000;
            world.ShowLife(data);
            var basket = new Basket { Ticket = 1, Total = 3500 };
            basket.Lines.Add(Shop.FindGood("riz"), 1);
            Assert.IsNull(world.Bag.Buy(Shop.All[0], basket, good => good.Price, false));
            Assert.AreEqual(6500, world.DirtyMoney);
            Assert.IsNull(world.Bag.Return(1, "riz"));
            Assert.AreEqual(10000, world.Money);
            Assert.AreEqual(10000, world.DirtyMoney);
        }
    }
}
