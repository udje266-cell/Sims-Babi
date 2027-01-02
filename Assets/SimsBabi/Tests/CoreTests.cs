using System;
using System.Collections.Generic;
using System.Linq;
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
        public void Clock_MonthLastsThreeRealDays()
        {
            var clock = new GameClock();
            Assert.AreEqual("Lun · Janvier 09:00", clock.ToString());
            clock.Advance(95 * GameClock.MinutesPerDay);
            Assert.AreEqual("Ven · Janvier 09:00", clock.ToString());
            Assert.AreEqual(1, clock.DaysToMonthEnd);
            clock.Advance(GameClock.MinutesPerDay);
            Assert.AreEqual("Sam · Février 09:00", clock.ToString());
            Assert.AreEqual("18 h 24", GameClock.RealTime(23));
            Assert.AreEqual("1 j 2 h", GameClock.RealTime(33));
            Assert.AreEqual("3 j", GameClock.RealTime(clock.DaysToMonthEnd));
            clock.Advance(4 * GameClock.DaysPerMonth * GameClock.MinutesPerDay);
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
                if (!item.Definition.IsLoose)
                    Assert.IsNotNull(Pathfinder.Find(world.Grid, HomeTemplate.Entrance, item.AccessCells(world.Grid)), $"{item.Definition.Name} inaccessible");
            for (int level = world.Grid.LowestLevel; level <= world.Grid.HighestLevel; level++)
                for (int x = 0; x < world.Grid.Width; x++)
                    for (int y = 0; y < world.Grid.Height; y++)
                        if (world.Grid.IsFree(new Cell(x, y, level)))
                            Assert.IsNotNull(Pathfinder.Find(world.Grid, HomeTemplate.Entrance, new[] { new Cell(x, y, level) }), $"case {x},{y}, niveau {level}");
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
        public void Shop_HasEveryScreenSize_AndEveryItemHasItsPlace()
        {
            foreach (int inches in new[] { 24, 32, 40, 50, 55, 58, 65, 75, 85 }) Assert.AreEqual("tv", Def($"tv_{inches}").Kind);
            int count = 0;
            for (int i = 0; i < HomeStore.DepartmentCount; i++)
            {
                List<FurnitureDefinition> items = HomeStore.In((Department)i);
                Assert.IsNotEmpty(items, HomeStore.NameOf((Department)i));
                count += items.Count;
                for (int j = 0; j < items.Count; j++)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(items[j].Brand), items[j].Name);
                    if (j > 0 && items[j].Group == items[j - 1].Group) Assert.GreaterOrEqual(items[j].Price, items[j - 1].Price, items[j].Name);
                }
            }
            Assert.AreEqual(FurnitureCatalog.All.Count, count);
            var ids = new HashSet<string>();
            foreach (FurnitureDefinition item in FurnitureCatalog.All)
            {
                Assert.IsTrue(ids.Add(item.Id), item.Id);
                Assert.Less(item.Shades.Count, 25, "la couleur doit tenir dans Protocol.TurnAndShade");
            }
        }

        [Test]
        public void Furniture_KeepsItsColor_ThroughSavesAndUndo()
        {
            World world = NewWorld(900000);
            var place = new Cell(4, 5);
            int shade = Def("sofa").Shades.Count - 1;
            Assert.IsTrue(world.TryBuy(Def("sofa"), place, 0, shade));
            Assert.AreEqual(shade, world.FurnitureAt(place).Shade);
            Assert.AreEqual(shade, World.Load(Abidjan.City, world.Save(), 1).FurnitureAt(place).Shade);
            Assert.IsTrue(world.UndoEdit());
            Assert.IsNull(world.FurnitureAt(place));
            Assert.IsTrue(world.RedoEdit());
            Assert.AreEqual(shade, world.FurnitureAt(place).Shade);

            int sent = Online.Protocol.Encode(new Cell(4, 5, -1), Online.Protocol.TurnAndShade(3, 9));
            Assert.AreEqual(new Cell(4, 5, -1), Online.Protocol.DecodeCell(sent));
            Assert.AreEqual(39, Online.Protocol.DecodeExtra(sent));
        }

        [Test]
        public void Pictures_NeedAWall_AndLeaveTheFloorFree()
        {
            World world = NewWorld(900000);
            var place = new Cell(-1, -1);
            int turn = 0;
            for (int x = 0; x < world.Grid.Width; x++)
                for (int y = 0; y < world.Grid.Height; y++)
                    for (int rotation = 0; rotation < 4 && place.X < 0; rotation++)
                        if (world.Grid.IsIndoor(new Cell(x, y)) && world.Grid.IsFree(new Cell(x, y)) && world.WhyCannotPlace(Def("painting"), new Cell(x, y), rotation) == null)
                        {
                            place = new Cell(x, y);
                            turn = rotation;
                        }
            Assert.GreaterOrEqual(place.X, 0);
            Assert.IsTrue(world.TryBuy(Def("painting"), place, turn));
            Assert.IsTrue(world.Grid.IsFree(place), "on passe dessous");
            Assert.IsFalse(world.TryBuy(Def("wall_clock"), place, turn), "déjà pris");
            Assert.IsTrue(world.TryBuy(Def("ceiling_light"), place, 0), "le plafond reste libre");
            Furniture painting = null;
            foreach (Furniture item in world.Furniture)
                if (item.Definition.Id == "painting") painting = item;
            WallEdge wall = WallEdge.Between(place, place + painting.Back);
            StringAssert.Contains("Décroche", world.Prepare(Stroke.On(EditTool.Break, 0, wall)).Problem);
        }

        [Test]
        public void StairsAndLift_ChangeForTheWholeHouse()
        {
            World world = OwnerWorld();
            Assert.IsFalse(world.Draw(Line(EditTool.Stairs, 0, 0, 0, 0, 1)), "pas d'étage");
            world = Rich(1500000000);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("cocody"), HousingType.Triplex, false), "achat");
            int style = (world.Grid.StairStyle + 1) % Finish.Stairs.Length, before = world.Funds;
            Assert.IsTrue(world.Draw(Line(EditTool.Stairs, 0, 0, 0, 0, style)), "escalier");
            Assert.AreEqual(before - 2 * Finish.Stairs[style].Price, world.Funds, "deux volées");
            Assert.IsTrue(world.Draw(Line(EditTool.Lift, 0, 0, 0, 0, 1)), "ascenseur");
            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(style, copy.Grid.StairStyle);
            Assert.AreEqual(1, copy.Grid.LiftStyle);
        }

        [Test]
        public void LandlordFurniture_CannotBeSold()
        {
            World world = NewWorld();
            Assert.IsFalse(world.Sell(world.FurnitureAt(new Cell(3, 6))));
        }

        static Stroke Line(EditTool tool, int fromX, int fromY, int toX, int toY, int style = 0) => new Stroke(tool, style, new Cell(fromX, fromY), new Cell(toX, toY));

        static World OwnerWorld()
        {
            World world = Rich(90000000);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("yopougon"), HousingType.TwoRooms, false));
            return world;
        }

        [Test]
        public void Editor_DrawsARoom_AndUndoGivesTheMoneyBack()
        {
            World world = OwnerWorld();
            int before = world.Funds, value = world.HomePrice, cells = world.Grid.Floors.Count, walls = world.Grid.Walls.Count;
            // Trois cases sur deux, contre le mur du fond du séjour (la ligne 8).
            HomeDraft draft = world.Prepare(Line(EditTool.Room, 3, 8, 5, 9));
            Assert.IsNull(draft.Problem);
            Assert.AreEqual(6 * (world.LandCellPrice + Finish.Floors[0].Price) + 7 * World.WallPrice, draft.Price);
            Assert.IsTrue(world.Draw(Line(EditTool.Room, 3, 8, 5, 9)));
            Assert.AreEqual(before - draft.Price, world.Funds);
            Assert.AreEqual(value + draft.LandPrice, world.HomePrice);
            Assert.AreEqual(cells + 6, world.Grid.Floors.Count);
            Assert.AreEqual(walls + 7, world.Grid.Walls.Count);

            // Une porte dans le mur du fond, puis on revient en arrière jusqu'au début.
            Assert.IsTrue(world.Draw(Line(EditTool.Door, 4, 8, 5, 8)));
            Assert.IsTrue(world.Grid.CanStep(new Cell(4, 7), new Cell(4, 8)));
            Assert.IsTrue(world.UndoEdit());
            Assert.IsFalse(world.Grid.CanStep(new Cell(4, 7), new Cell(4, 8)));
            Assert.IsTrue(world.UndoEdit());
            Assert.AreEqual(before, world.Funds);
            Assert.AreEqual(value, world.HomePrice);
            Assert.AreEqual(walls, world.Grid.Walls.Count);
            Assert.IsFalse(world.UndoEdit());
            Assert.IsTrue(world.RedoEdit());
            Assert.AreEqual(before - draft.Price, world.Funds);
            Assert.AreEqual(1, world.RedoCount);
        }

        [Test]
        public void Editor_KeepsAWayIn()
        {
            World world = OwnerWorld();
            // La porte d'entrée rebouchée, puis une cloison autour de l'habitant.
            Assert.IsFalse(world.Draw(Line(EditTool.Door, 5, 3, 6, 3, 1)));
            Assert.IsFalse(world.Draw(Line(EditTool.Floor, 5, 2, 5, 2)));
            Assert.IsFalse(world.Draw(Line(EditTool.Wall, 0, 0, 40, 0)), "hors du terrain");
            Assert.IsFalse(world.Draw(Line(EditTool.Door, 4, 5, 5, 5)), "pas de mur ici");
            Assert.IsFalse(world.Draw(new Stroke(EditTool.Wall, 0, new Cell(3, 5, 1), new Cell(5, 5, 1))), "étage pas construit");
        }

        [Test]
        public void Editor_LetsTenantsDecorate_ButNotExtend()
        {
            World world = NewWorld();
            Assert.IsFalse(world.Draw(Line(EditTool.Room, 3, 8, 5, 9)));
            Assert.IsFalse(world.Draw(Line(EditTool.Roof, 0, 0, 0, 0, 2)));
            Assert.IsTrue(world.Draw(Line(EditTool.Floor, 3, 3, 4, 4, 2)));
            Assert.AreEqual(2, world.Grid.FloorOf(new Cell(4, 4)));
            Assert.IsTrue(world.Draw(Line(EditTool.Paint, 4, 4, 4, 4, 8)));
            // La façade garde sa couleur : seul l'intérieur de la pièce est peint.
            WallLook look = world.Grid.LookOf(new WallEdge(2, 4, true));
            Assert.AreEqual(0, look.PaintA);
            Assert.AreEqual(8, look.PaintB);
            Assert.IsFalse(world.Draw(Line(EditTool.Paint, 4, 4, 4, 4, 8)), "déjà cette couleur");
        }

        [Test]
        public void Undo_BringsBackSoldFurniture()
        {
            World world = NewWorld();
            Assert.IsTrue(world.TryBuy(Def("tv"), new Cell(4, 7), 0));
            int bought = world.Money;
            Assert.IsTrue(world.Sell(world.FurnitureAt(new Cell(4, 7))));
            Assert.IsTrue(world.UndoEdit());
            Assert.AreEqual(bought, world.Money);
            Assert.AreEqual("tv", world.FurnitureAt(new Cell(4, 7)).Definition.Id);
            Assert.IsTrue(world.UndoEdit());
            Assert.AreEqual(bought + 95000, world.Money);
            Assert.IsNull(world.FurnitureAt(new Cell(4, 7)));
        }

        [Test]
        public void Facade_KeepsOnlyTheOutside()
        {
            World world = NewWorld(type: HousingType.TwoRooms);
            Assert.IsTrue(world.Draw(Line(EditTool.Paint, 0, 0, 0, 0, 3)));
            Assert.IsTrue(world.Draw(Line(EditTool.Paint, 4, 4, 4, 4, 5)));
            HouseGrid house = Online.Facade.Of(world.Grid);
            Assert.AreEqual(world.Grid.Floors.Count, house.Floors.Count);
            Assert.Less(house.Walls.Count, world.Grid.Walls.Count);
            foreach (WallEdge wall in house.Walls)
            {
                Assert.AreNotEqual(house.IsIndoor(wall.SideA), house.IsIndoor(wall.SideB));
                Assert.AreEqual(3, house.LookOf(wall).PaintA + house.LookOf(wall).PaintB);
            }
        }

        [Test]
        public void Stairs_JoinTwoLevels()
        {
            var grid = new HouseGrid(6, 6) { HighestLevel = 1 };
            for (int x = 0; x < 3; x++) grid.SetFloor(new Cell(x, 0, 1), 0);
            Assert.IsNull(Pathfinder.Find(grid, new Cell(0, 3), new[] { new Cell(2, 0, 1) }));
            grid.Link(new Cell(1, 1), new Cell(1, 0, 1));
            List<Cell> path = Pathfinder.Find(grid, new Cell(0, 3), new[] { new Cell(2, 0, 1) });
            Assert.AreEqual(new Cell(2, 0, 1), path[path.Count - 1]);
            foreach (Cell cell in new[] { new Cell(5, 4), new Cell(5, 4, 2), new Cell(5, 4, -1) }) Assert.AreEqual(cell, Online.Protocol.DecodeCell(Online.Protocol.Encode(cell, 3)));
            Assert.AreEqual(3, Online.Protocol.DecodeExtra(Online.Protocol.Encode(new Cell(5, 4, -1), 3)));
        }

        [Test]
        public void Wall_CannotCutThroughFurniture()
        {
            World world = NewWorld();
            Assert.IsTrue(world.TryBuy(Def("sofa"), new Cell(4, 5), 0));
            Assert.IsFalse(world.Draw(Line(EditTool.Wall, 5, 5, 5, 6)));
            Assert.IsTrue(world.Draw(Line(EditTool.Wall, 6, 5, 6, 6)));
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
            Commune abobo = Abidjan.City.Find("abobo");
            double start = 9 * 60;
            while (!PowerGrid.IsCut(abobo, start)) start++;
            var world = new World(Abidjan.City, "Aya", 1, start - 20, start: new StartPoint { Money = 700000 });
            world.MoveTo(abobo, HousingType.Studio);
            world.TryBuy(Def("tv"), new Cell(4, 7), 0);
            world.Player.Needs[NeedType.Fun] = 10f;
            world.Player.Command(SimOrder.Use(world.FurnitureAt(new Cell(4, 7))));
            world.Tick(6f);
            Assert.AreEqual(SimState.Using, world.Player.State);
            world.AdvanceTo(start + 1, true);
            Assert.AreNotEqual(SimState.Using, world.Player.State);
            StringAssert.StartsWith("Délestage", world.WhyCannotUse(Def("tv")));
            Assert.AreEqual("delestage", world.PendingEvent.Id);

            // Une seule annonce par coupure.
            Assert.IsTrue(world.Answer(world.PendingEvent.Choices[0]));
            world.Tick(5f);
            Assert.IsNull(world.PendingEvent);
            world.AdvanceTo(PowerGrid.EndOfCut(abobo, world.Clock.TotalMinutes) + 1, true);
            Assert.IsTrue(world.HasPower);
        }

        [Test]
        public void Circle_NeverCreatesMoney_AndRepaysThoseWhoWaited()
        {
            var circle = new Circle { OrganizerId = "a", Amount = 25000 };
            var purse = new Dictionary<string, int> { { "a", 100000 }, { "b", 100000 }, { "c", 0 } };
            foreach (string id in purse.Keys) circle.Members.Add(new CircleMember { Id = id, Name = id });
            circle.Launch(3 * GameClock.MinutesPerDay, new Random(4));
            Assert.AreEqual(GameClock.DaysPerMonth * GameClock.MinutesPerDay, circle.NextRoundAt);
            circle.Members.Sort((x, y) => string.CompareOrdinal(x.Id, y.Id));

            bool Pay(CircleMember member)
            {
                if (purse[member.Id] < circle.Amount) return false;
                purse[member.Id] -= circle.Amount;
                return true;
            }

            void Round()
            {
                string winner = circle.Winner.Id;
                int collected = circle.PlayRound(Pay, (late, waiting) => purse[waiting.Id] += circle.Amount);
                purse[winner] += collected;
                Assert.AreEqual(200000, purse["a"] + purse["b"] + purse["c"]);
            }

            // « c » n'a rien : « a » ne reçoit que la part de « b ».
            Round();
            Assert.AreEqual(125000, purse["a"]);
            Assert.AreEqual(1, circle.Find("c").Missed);
            Assert.IsTrue(circle.Owes("c", "a"));

            // Il se rattrape le mois suivant, et cotise aussi pour « b ».
            purse["c"] = 50000;
            purse["a"] -= 50000;
            Round();
            Assert.IsFalse(circle.Owes("c", "a"));
            Assert.AreEqual(125000, purse["b"]);

            Round();
            Assert.AreEqual(50000, purse["c"]);
            Assert.IsNull(circle.Winner);
        }

        [Test]
        public void Circle_WhoDidNotPayForYou_GetsNothingFromYou()
        {
            var circle = new Circle { Amount = 10000, IsRunning = true };
            foreach (string id in new[] { "a", "b", "c" }) circle.Members.Add(new CircleMember { Id = id });
            circle.PlayRound(member => member.Id != "b", (late, waiting) => { });
            Assert.AreEqual(10000, circle.PlayRound(member => member.Id != "b", (late, waiting) => { }), "« a » ne verse rien à « b »");
            Assert.IsFalse(circle.Owes("b", "a"), "ils sont quittes");
        }

        static World Agent()
        {
            World world = NewWorld();
            world.Phone.BuyHandset(Handset.All[0]);
            world.Phone.BuySim(Operator.All[0]);
            Assert.IsTrue(world.Wave.Desk.Buy());
            Assert.IsTrue(world.Wave.Deposit(200000));
            return world;
        }

        [Test]
        public void Cooking_BetterGesturesMakeBetterMeals()
        {
            World world = NewWorld();
            world.Do(Activity.Find("marche"));
            Live(world, 120);
            Recipe omelette = Recipe.Find("omelette"), kedjenou = Recipe.Find("kedjenou");
            int provisions = world.Provisions;
            Assert.IsFalse(world.Pastimes.StartCooking(kedjenou), "pas encore le niveau");
            Assert.AreEqual(provisions, world.Provisions);

            float Eat(int score)
            {
                world.Player.Needs[NeedType.Hunger] = 10f;
                Assert.IsTrue(world.Pastimes.StartCooking(omelette));
                Assert.IsFalse(world.Pastimes.StartCooking(omelette), "un seul plat à la fois");
                world.Pastimes.FinishCooking(score);
                return world.Player.Needs[NeedType.Hunger];
            }
            float burnt = Eat(0), perfect = Eat(100);
            Assert.Greater(burnt, 10f);
            Assert.Greater(perfect, burnt);
            Assert.AreEqual(provisions - 2, world.Provisions);
            Eat(100);
            Eat(100);
            Assert.AreEqual(1, world.Skills.Level(Skill.Cooking));
        }

        [Test]
        public void SkilledJobs_OpenWithPractice()
        {
            World world = NewWorld();
            world.Do(Activity.Find("marche"));
            Live(world, 120);
            world.Do(Activity.Find("marche"));
            Live(world, 120);
            Job cook = Job.Find("cuisinier");
            Assert.IsNotNull(world.WhyCannotTake(cook));
            for (int i = 0; i < 16 && world.Skills.Level(Skill.Cooking) < cook.CraftLevel; i++)
            {
                Assert.IsTrue(world.Pastimes.StartCooking(Recipe.All[Math.Min(world.Skills.Level(Skill.Cooking), 2)]));
                world.Pastimes.FinishCooking(100);
            }
            Assert.IsNull(world.WhyCannotTake(cook));
            for (int i = 0; i < Skills.Count; i++)
                // Les artistes vivent de leurs œuvres et de leurs cachets, sans patron.
                Assert.IsTrue((Skill)i >= Skill.Writing || Exists(job => job.Craft == (Skill)i), $"{Skills.NameOf((Skill)i)} n'ouvre aucun métier");
        }

        static bool Exists(Predicate<Job> match)
        {
            foreach (Job job in Job.All)
                if (match(job)) return true;
            return false;
        }

        [Test]
        public void Fishing_NeedsARod_AndPaysInCashOrFood()
        {
            World world = NewWorld();
            Assert.IsFalse(world.Pastimes.Cast(false));
            int money = world.Money;
            Assert.IsTrue(world.Pastimes.BuyRod());
            Assert.AreEqual(money - Pastimes.RodPrice, world.Money);

            Assert.IsTrue(world.Pastimes.Cast(false));
            Assert.AreEqual(0, world.Pastimes.Hooked.Level, "un débutant ne ferre pas un capitaine");
            world.Pastimes.Reel(0);
            Assert.IsNull(world.Pastimes.Catch);

            Assert.IsTrue(world.Pastimes.Cast(true));
            Fish fish = world.Pastimes.Hooked;
            Assert.IsTrue(fish.InSea);
            world.Pastimes.Reel(100);
            money = world.Money;
            world.Pastimes.Take(true);
            world.Pastimes.Take(true);
            Assert.AreEqual(money + fish.Price, world.Money, "vendu une seule fois");

            world.Player.Needs[NeedType.Energy] = 5f;
            Assert.IsFalse(world.Pastimes.Cast(true), "trop fatigué");
        }

        [Test]
        public void Repairs_BringTheApplianceBack()
        {
            World world = NewWorld();
            Cell place = FreePlace(world, "fan");
            Assert.IsTrue(world.TryBuy(Def("fan"), place, 0));
            Furniture fan = world.FurnitureAt(place);
            Assert.IsTrue(world.HasWorking("fan"));
            world.Repairs.Break(fan);
            Assert.IsFalse(world.HasWorking("fan"));
            Assert.IsNotNull(world.WhyCannotUse(fan));

            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.IsTrue(copy.FurnitureAt(fan.Origin).IsBroken, "la panne est sauvegardée");

            int money = world.Money;
            Assert.IsTrue(world.Repairs.Start(fan));
            world.Repairs.Finish(0);
            Assert.IsTrue(fan.IsBroken, "raté");
            Assert.IsTrue(world.Repairs.Start(fan));
            world.Repairs.Finish(100);
            Assert.IsFalse(fan.IsBroken);
            Assert.AreEqual(money - 2 * Repairs.PartsPrice(fan), world.Money);
            Assert.IsFalse(world.Repairs.CallTechnician(fan), "rien à réparer");
            Assert.Greater(Repairs.TechnicianPrice(fan), Repairs.PartsPrice(fan));
        }

        [Test]
        public void Garden_GrowsOnlyWhenWatered_OnceADay()
        {
            World world = NewWorld();
            Assert.IsFalse(world.Garden.Plant(Crop.Find("gombo")), "pas de bac");
            Assert.IsTrue(world.TryBuy(Def(Garden.FurnitureId), FreePlace(world, Garden.FurnitureId), 0));
            Assert.IsFalse(world.Garden.Plant(Crop.Find("aubergine")), "pas le niveau");
            Assert.IsTrue(world.Garden.Plant(Crop.Find("gombo")));
            Assert.IsTrue(world.Garden.Water(100));
            Assert.IsFalse(world.Garden.Water(100), "une fois par jour");
            Assert.IsFalse(world.Garden.Harvest(true));
            Live(world, 24 * 60);
            Assert.IsTrue(world.Garden.Water(0));
            Assert.IsTrue(world.Garden.IsRipe);

            Assert.AreEqual(0.5f, world.Garden.Care, 0.001f);
            int price = world.Garden.SalePrice, money = world.Money;
            Assert.Less(price, Crop.Find("gombo").Price, "mal arrosé, moins de récolte");
            Assert.IsTrue(world.Garden.Harvest(true));
            Assert.AreEqual(money + price, world.Money);
            Assert.IsNull(world.Garden.Crop);
        }

        static Cell FreePlace(World world, string id)
        {
            for (int x = 0; x < world.Grid.Width; x++)
                for (int y = 0; y < world.Grid.Height; y++)
                    if (world.WhyCannotPlace(Def(id), new Cell(x, y), 0) == null) return new Cell(x, y);
            Assert.Fail("aucune place");
            return default;
        }

        [Test]
        public void Desk_KeepsTheMoney_AndMakesMistakesCostly()
        {
            World world = Agent();
            WaveDesk desk = world.Wave.Desk;
            int before = world.Money + world.Wave.Balance;

            var honest = new DeskCustomer { Name = "Awa", IsDeposit = true, Amount = 15000 };
            honest.Notes.AddRange(new[] { 10000, 5000 });
            Assert.IsTrue(desk.Serve(honest, 0));
            Assert.AreEqual(before, world.Money + world.Wave.Balance, "un dépôt ne crée pas d'argent");
            Assert.AreEqual(150, desk.Earned);

            var trap = new DeskCustomer { Name = "Yao", IsDeposit = true, Amount = 15000, Fake = 0 };
            trap.Notes.AddRange(new[] { 10000, 5000 });
            int trust = desk.Trust;
            desk.Refuse(trap);
            Assert.Greater(desk.Trust, trust);
            Assert.IsTrue(desk.Serve(trap, 0));
            Assert.AreEqual(before - 10000, world.Money + world.Wave.Balance, "le faux billet est perdu");

            var withdrawal = new DeskCustomer { Name = "Serge", Amount = 20000 };
            Assert.IsFalse(desk.Serve(withdrawal, 15000), "il recompte");
            Assert.IsTrue(desk.Serve(withdrawal, 20000));
            Assert.AreEqual(before - 10000, world.Money + world.Wave.Balance);
            trust = desk.Trust;
            desk.Refuse(honest);
            Assert.Less(desk.Trust, trust);

            int earned = desk.Earned, balance = world.Wave.Balance;
            desk.Close();
            Assert.AreEqual(balance + earned, world.Wave.Balance);
            Assert.AreEqual(0, desk.Earned);
        }

        [Test]
        public void Desk_CustomersBringTheRightNotes_MostOfTheTime()
        {
            WaveDesk desk = Agent().Wave.Desk;
            int deposits = 0, traps = 0;
            for (int i = 0; i < 400; i++)
            {
                DeskCustomer customer = desk.NextCustomer();
                Assert.AreEqual(0, customer.Amount % 500);
                Assert.LessOrEqual(customer.Notes.Count, 20);
                if (!customer.IsDeposit) continue;
                deposits++;
                if (!customer.IsHonest) traps++;
                Assert.LessOrEqual(customer.RealSum, customer.Amount);
            }
            Assert.Greater(deposits, 150);
            Assert.Greater(traps, deposits / 8);
            Assert.Less(traps, deposits / 2);
        }

        [Test]
        public void PowerCuts_DependOnTheCommune()
        {
            int CutsIn(string communeId)
            {
                Commune commune = Abidjan.City.Find(communeId);
                int cuts = 0;
                for (int day = 0; day < 200; day++)
                    for (int minute = 0; minute < 24 * 60; minute += 30)
                    {
                        double end = PowerGrid.EndOfCut(commune, day * GameClock.MinutesPerDay + minute);
                        if (end == 0) continue;
                        Assert.LessOrEqual(end, (day + 1) * GameClock.MinutesPerDay);
                        cuts++;
                        break;
                    }
                return cuts;
            }

            Assert.AreEqual(0, CutsIn("plateau"));
            Assert.Greater(CutsIn("treichville"), 5);
            Assert.Greater(CutsIn("yopougon"), CutsIn("treichville"));
            Assert.Greater(CutsIn("abobo"), CutsIn("yopougon"));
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
        public void FormalJob_PaysEachRealDay_AndRentWaitsForTheMonth()
        {
            World world = NewWorld();
            Assert.IsTrue(world.TakeJob(Job.Find("banque")));
            Live(world, 5 * 24 * 60);
            Assert.AreEqual(4, world.DaysWorked, "embauché lundi à 9h : premier jour le mardi");
            int before = world.Money;
            Live(world, 20 * 24 * 60);
            Assert.Greater(world.Money, before + 60000);
            Assert.AreEqual(0, world.MonthsPaid);
            Live(world, 72 * 24 * 60);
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
                Assert.AreNotEqual(SimState.Away, world.Player.State, "le cours se passe chez soi");
                while (world.Quiz.IsOpen) world.Quiz.Answer(world.Quiz.Step, LessonQuestion.RightChoice(world.Quiz.Shuffle));
            }
            Assert.IsNull(world.Study);
        }

        [Test]
        public void TwoUnpaidMonths_LoseTheHome()
        {
            var world = Homeless(200000);
            world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio);
            Live(world, (2 * GameClock.DaysPerMonth + 1) * 24 * 60);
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
            worker.AdvanceTo(worker.Clock.TotalMinutes + 25 * GameClock.MinutesPerDay, false);
            Assert.Greater(worker.DaysWorked, 7);
            Assert.Greater(worker.Money, before);
            Assert.IsNull(worker.PendingEvent);

            var idle = Homeless(200000);
            idle.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio);
            idle.AdvanceTo(idle.Clock.TotalMinutes + 300 * GameClock.MinutesPerDay, false);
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
            Assert.AreEqual(GameClock.MinutesPerDay, SharedTime.At(start.AddHours(1)) - SharedTime.At(start), 0.001, "une heure, avant le 2 janvier 2027");
            start = SharedTime.Faster.AddDays(3);
            Assert.AreEqual(GameClock.MinutesPerDay, SharedTime.At(start.AddMinutes(48)) - SharedTime.At(start), 0.001, "quarante-huit minutes depuis");
            Assert.AreEqual(SharedTime.At(SharedTime.Faster), SharedTime.At(SharedTime.Faster.AddTicks(1)), 0.001, "personne ne saute de journée");
        }

        [TestCase(1, "48 min")]
        [TestCase(3, "2 h 24")]
        [TestCase(5, "4 h")]
        [TestCase(30, "1 j")]
        [TestCase(60, "2 j")]
        [TestCase(96, "3 j")]
        public void RealTime_SpeaksInRealTime(int days, string words)
        {
            Assert.AreEqual(words, GameClock.RealTime(days));
            Assert.AreEqual($"{GameClock.DaysPerMonth / GameClock.DaysPerRealDay} jours réels", GameClock.MonthLength);
        }

        [Test]
        public void Promotion_EveryGradeHasItsTitleItsWorkAndItsPay()
        {
            foreach (Job job in Job.All)
            {
                if (job.IsIllegal)
                {
                    Assert.IsFalse(Promotion.IsEarned(job), job.Id);
                    continue;
                }
                Assert.IsTrue(Promotion.IsEarned(job), job.Id);
                var titles = new HashSet<string>();
                for (int level = 1; level <= Job.MaxLevel; level++)
                {
                    string title = Promotion.TitleOf(job, level);
                    Assert.IsTrue(titles.Add(title) && !title.StartsWith("Échelon"), $"{job.Id} {title}");
                    if (level == 1) continue;
                    Assert.Greater(job.PayAtLevel(level), job.PayAtLevel(level - 1), job.Id);
                    Assert.AreEqual(1, WorkMission.ForJob(job).FindAll(mission => mission.Grade == level).Count, $"{job.Id} {level}");
                    for (int day = 1; day < 12; day++)
                    {
                        Assert.AreEqual(level, WorkMission.Now(job, day, 0, level).Grade, "la journée commence par le travail de l'échelon");
                        WorkMission second = WorkMission.Now(job, day, WorkMission.StepsPerMission, level);
                        Assert.IsTrue(second.Grade < level && second.Grade >= level - 2, $"{job.Id} {level} {second.Title}");
                    }
                }
                Assert.AreEqual(2 * job.PayAtLevel(1), job.PayAtLevel(Job.MaxLevel), job.Id);
            }
        }

        [Test]
        public void Promotion_IsWonByMissions_AndKeptInTheSave()
        {
            World world = NewWorld();
            world.TakeJob(Job.Find("caisse"));
            int pay = world.Salary;
            for (int i = 1; i < Promotion.MissionsFor(1); i++) Assert.IsFalse(world.OnMissionDone());
            Assert.AreEqual((1, Promotion.MissionsFor(1) - 1), (world.JobLevel, world.Merits));
            World copy = World.Load(Abidjan.City, world.Save(), 5);
            Assert.AreEqual(world.Merits, copy.Merits);
            Assert.IsTrue(copy.OnMissionDone());
            Assert.AreEqual((2, 0), (copy.JobLevel, copy.Merits));
            Assert.Greater(copy.Salary, pay);
            for (int i = 0; i < 200; i++) copy.OnMissionDone();
            Assert.AreEqual(Job.MaxLevel, copy.JobLevel);
            copy.LoseGrade();
            Assert.AreEqual((Job.MaxLevel - 1, 0), (copy.JobLevel, copy.Merits));
            copy.QuitJob();
            Assert.AreEqual((1, 0), (copy.JobLevel, copy.Merits));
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
            world.Draw(Line(EditTool.Wall, 6, 5, 6, 6));
            world.Draw(Line(EditTool.Paint, 4, 4, 4, 4, 5));
            Live(world, 3 * 24 * 60 + 200);

            World copy = World.Load(Abidjan.City, world.Save(), 5);
            Assert.AreEqual(world.Money, copy.Money);
            Assert.AreEqual(world.Clock.ToString(), copy.Clock.ToString());
            Assert.AreEqual(world.Commune, copy.Commune);
            Assert.AreEqual(world.Job, copy.Job);
            Assert.AreEqual(world.Furniture.Count, copy.Furniture.Count);
            Assert.AreEqual(world.Grid.Walls.Count, copy.Grid.Walls.Count);
            Assert.AreEqual(world.Grid.Floors.Count, copy.Grid.Floors.Count);
            foreach (WallEdge wall in world.Grid.Walls) Assert.IsTrue(world.Grid.LookOf(wall).Equals(copy.Grid.LookOf(wall)));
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
        public void TwoMonths_AreLivable([Values(200000, 300000)] int money, [Values(1, 2, 3)] int seed)
        {
            var world = Homeless(money, Education.Bac, seed);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio));
            var lowest = new float[Needs.Count];
            for (int i = 0; i < lowest.Length; i++) lowest[i] = 100f;
            double mood = 0;
            int minutes = 2 * GameClock.DaysPerMonth * 24 * 60, unpaid = 0, events = 0;

            var told = new List<string>();
            int had = world.Funds;
            world.Message += text =>
            {
                if (Math.Abs(world.Funds - had) > 2500) told.Add($"{world.Clock.Day} {text} [{world.Funds}]");
                had = world.Funds;
            };
            for (int minute = 0; minute < minutes; minute++)
            {
                if (world.PendingEvent != null) events++;
                Live(world, 1);
                if (!world.HasHome) Assert.Fail("logement perdu : " + string.Join(" / ", told.Skip(Math.Max(0, told.Count - 90))));
                Assert.GreaterOrEqual(world.Money, 0);
                unpaid = Math.Max(unpaid, world.UnpaidMonths);
                // On ne monte plus en grade tout seul : il fait une mission par jour, sur les deux possibles.
                if (minute % GameClock.MinutesPerDay == 0 && world.Job != null) world.OnMissionDone();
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
                        world.Do(Activity.Find(world.Money > 100000 ? "maquis" : "football"));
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

        /// <summary>Un joueur aisé : l'essentiel est sur La Vague, puisqu'on ne porte que dix millions.</summary>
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
        public void Cash_StopsAtOneMillion_AndTheRestIsLost()
        {
            World world = WithPhone();
            int before = world.Wave.Balance;
            string message = "";
            world.Message += text => message = text;
            world.Earn(150000000);
            Assert.AreEqual(World.CashLimit, world.Money);
            Assert.AreEqual(before, world.Wave.Balance, "rien ne part tout seul sur La Vague");
            StringAssert.Contains("perdus", message);
            Assert.IsTrue(world.Wave.Deposit(World.CashLimit, true), "le dépôt fait de la place");
            world.Earn(World.CashLimit);
            Assert.AreEqual(before + 2 * World.CashLimit, world.Money + world.Wave.Balance);
            world.EarnSale(150000000, "Vente");
            Assert.AreEqual(before + World.CashLimit + 150000000, world.Wave.Balance, "une vente trop grosse est payée sur La Vague, sans plafond");
            Assert.IsFalse(world.Wave.Withdraw(1), "plus de place en liquide");
            Assert.IsTrue(world.TrySpend(200000));
            Assert.IsFalse(world.Wave.Withdraw(200001));
            Assert.IsTrue(world.Wave.Withdraw(200000));
            Assert.IsNotNull(world.Wave.WhyCannotSend(int.MaxValue));

            World without = NewWorld();
            int start = without.Money;
            without.EarnSale(World.CashLimit, "Vente");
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
            Assert.IsTrue(world.Wave.Deposit(world.DirtyMoney), "sous la limite du jour, sans question");
            Assert.Greater(world.Law.Clues, clues);
        }

        /// <summary>Du liquide en poche, dont une part illégale, et rien d'autre de changé.</summary>
        static World WithCash(int money, int dirty, int seed, params int[] origins)
        {
            SaveData data = WithPhone().Save();
            data.money = money;
            data.dirtyMoney = dirty;
            data.cashOrigins = origins.Length > 0 ? origins : new int[4];
            return World.Load(Abidjan.City, data, seed);
        }

        /// <summary>Un million en poche, le double de ce qui passe en un jour.</summary>
        const int Million = 1000000;

        /// <summary>La première graine où l'agent pose sa question pour ce dépôt.</summary>
        static World Asked(int amount, int dirty, params int[] origins)
        {
            for (int seed = 0; seed < 100; seed++)
            {
                World world = WithCash(Million, dirty, seed, origins);
                if (!world.Wave.Deposit(amount) && world.Wave.IsAsked) return world;
            }
            Assert.Fail("jamais de question");
            return null;
        }

        [Test]
        public void IllegalDeposit_TakesHalfAMillionADay_AndNotOneFrancMore([Values] bool isMachine, [Values(1, 2, 5)] int times)
        {
            Assert.AreEqual(500000, Wave.SmallDeposit);
            for (int seed = 0; seed < 20; seed++)
            {
                World world = WithCash(Million, Million, seed);
                float clues = world.Law.Clues;
                int before = world.Wave.Balance;
                for (int i = 0; i < times; i++) Assert.IsTrue(world.Wave.Deposit(500000 / times, isMachine));
                Assert.AreEqual(before + 500000, world.Wave.Balance);
                Assert.AreEqual(500000, world.DirtyMoney);
                Assert.AreEqual(clues + 8f, world.Law.Clues, 0.01f, "huit indices pour toute la limite");
                Assert.IsFalse(world.Wave.IsBlocked, "sans question");

                Assert.IsFalse(world.Wave.Deposit(1, isMachine), "un franc de plus");
                Assert.AreEqual(before + 500000, world.Wave.Balance);
                Assert.AreEqual(500000, world.Money, "il repart avec");
                Assert.AreEqual(clues + 20f, world.Law.Clues, 0.01f);
                if (isMachine) Assert.IsFalse(world.Wave.IsAsked, "une machine ne demande rien");
            }
        }

        [Test]
        public void IllegalDeposit_OverTheLimit_BlocksAboutOneInThree_ForTwoHours([Values] bool isMachine)
        {
            int blocked = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                World world = WithCash(Million, Million, seed);
                Assert.IsFalse(world.Wave.Deposit(500001, isMachine));
                if (!world.Wave.IsBlocked) continue;
                blocked++;
                Assert.AreEqual(!isMachine, world.Wave.IsAsked);
                Assert.AreEqual(world.Clock.TotalMinutes + 120 * SharedTime.GameMinutesPerMinute, world.Save().wave.blockedUntil, 0.01);
            }
            Assert.That(blocked, Is.InRange(70, 140));
        }

        [Test]
        public void IllegalDeposit_StartsAgainTheNextDay([Values] bool isMachine)
        {
            World world = WithCash(Million, Million, 3);
            Assert.IsTrue(world.Wave.Deposit(500000, isMachine));
            SaveData data = world.Save();
            data.totalMinutes += Day;
            world = World.Load(Abidjan.City, data, 3);
            Assert.IsTrue(world.Wave.Deposit(500000, isMachine));
            Assert.AreEqual(0, world.Money);
        }

        [Test]
        public void Agent_LetsTheTruthPass_AndBlocksALie()
        {
            World world = Asked(700000, 0, 0, 900000, 0, 0);
            int before = (int)world.Wave.Total;
            Assert.AreEqual(700000, world.Wave.AskedAmount);
            Assert.AreEqual(Million, world.Money, "rien n'est pris avant la réponse");
            Assert.AreEqual(0f, world.Law.Clues, "l'honnête homme n'y gagne aucun indice");
            SaveData asked = world.Save();
            Assert.AreEqual(700000, world.Wave.Answer(CashOrigin.Sale));
            Assert.IsFalse(world.Wave.IsBlocked);
            Assert.AreEqual(before + 700000, world.Wave.Total);
            Assert.AreEqual(Million - 700000, world.Money);
            Assert.IsTrue(world.Wave.Deposit(300000), "une seule question par jour");

            foreach (CashOrigin lie in new[] { CashOrigin.Work, CashOrigin.Withdrawal, CashOrigin.Person, CashOrigin.Illegal })
            {
                // La question survit à une coupure du serveur, et se taire ne débloque rien.
                world = World.Load(Abidjan.City, asked, 5);
                Assert.IsTrue(world.Wave.IsAsked);
                Assert.IsFalse(world.Wave.Deposit(1000));
                Assert.AreEqual(0, world.Wave.Answer(lie));
                Assert.IsTrue(world.Wave.IsBlocked);
                Assert.IsFalse(world.Wave.IsAsked);
                Assert.AreEqual(0, world.Wave.Answer(CashOrigin.Sale), "une seule réponse");
                Assert.IsTrue(world.Wave.IsBlocked);
                Assert.AreEqual(Million, world.Money);
            }
            asked.totalMinutes += 120 * SharedTime.GameMinutesPerMinute + 1;
            world = World.Load(Abidjan.City, asked, 5);
            Assert.IsFalse(world.Wave.IsAsked, "deux heures plus tard, c'est oublié");
            Assert.IsFalse(world.Wave.IsBlocked);
        }

        [Test]
        public void Agent_BlocksIllegalMoney_WhateverTheAnswer([Values] CashOrigin origin)
        {
            World world = Asked(Million, 900000, 25000, 25000, 25000, 25000);
            Assert.AreEqual(0, world.Wave.Answer(origin));
            Assert.IsTrue(world.Wave.IsBlocked);
            Assert.AreEqual(Million, world.Money);
        }

        [Test]
        public void Agent_BelievesASaveFromBefore_AndKnowsWhereNewCashComesFrom()
        {
            World old = Asked(600000, 0);
            Assert.AreEqual(600000, old.Wave.Answer(CashOrigin.Person), "on n'en sait rien : on le croit");

            World world = WithCash(0, 0, 1);
            world.Earn(500000, CashOrigin.Work);
            world.EarnSale(100000, "Vente");
            world.Earn(5000, CashOrigin.Person);
            Assert.AreEqual(new[] { 500000, 100000, 0, 5000 }, world.Save().cashOrigins);
            Assert.IsTrue(world.TrySpend(605000));
            Assert.AreEqual(new int[4], world.Save().cashOrigins, "dépensé, oublié");
            world = World.Load(Abidjan.City, WithCash(0, 0, 1).Save(), 1);
            world.Earn(1000);
            Assert.AreEqual(new int[4], world.Save().cashOrigins);
        }

        [Test]
        public void Agent_NeverAsksBelowTheLimit_NorAMachine()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                World world = WithCash(Million, 0, seed);
                Assert.IsTrue(world.Wave.Deposit(500000));
                Assert.IsTrue(WithCash(Million, 0, seed).Wave.Deposit(Million, true));
            }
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

        /// <summary>Riche, avec ce solde sur La Vague au moins une fois.</summary>
        static World Rich(int cash, int best)
        {
            SaveData data = NewWorld().Save();
            data.money = cash;
            data.wave.best = best;
            return World.Load(Abidjan.City, data, 1);
        }

        [Test]
        public void Mansions_AreSortedByPrice_AndNoneHasEverything()
        {
            int before = 0;
            foreach (Mansion mansion in Mansions.All)
            {
                Commune commune = Abidjan.City.Find(mansion.CommuneId);
                Assert.IsNotNull(commune);
                Assert.IsFalse(commune.Offers(mansion.Type), "une maison de luxe ne se loue pas");
                Assert.GreaterOrEqual(mansion.Price, before);
                before = mansion.Price;
                int missing = 0;
                foreach (HomeParts part in new[] { HomeParts.Storey, HomeParts.SecondStorey, HomeParts.Basement, HomeParts.Lift, HomeParts.Pool })
                    if (!Mansions.Has(mansion.Parts, part)) missing++;
                Assert.Greater(missing, 0);
            }
        }

        [Test]
        public void Mansion_PlansAreReachable()
        {
            // Les 16 maisons du catalogue partagent quelques plans ; on essaie aussi celui qui a tout.
            var seen = new HashSet<HomeParts> { HomeParts.Storey | HomeParts.SecondStorey | HomeParts.Basement | HomeParts.Lift | HomeParts.SmallPool };
            foreach (Mansion mansion in Mansions.All) seen.Add(mansion.Parts);
            foreach (HomeParts parts in seen) CheckReachable(World.Plan(HousingType.LowVilla, Fitting.Furnished, null, parts));
        }

        [Test]
        public void DrawnMansions_AreAllDifferent_Reachable_AndFurnished()
        {
            var shapes = new HashSet<string>();
            int rank = 0, drawn = 0;
            foreach (Mansion mansion in Mansions.All)
            {
                Commune commune = Abidjan.City.Find(mansion.CommuneId);
                string name = $"{mansion.Type} à {mansion.CommuneId}";
                if (Mansions.Describe(mansion.Type) == null)
                {
                    Assert.AreEqual(rank++ % 5 + 1, Mansions.LookOf(World.Plan(mansion.Type, Fitting.Empty, commune)), "les maisons d'avant gardent leur style : " + name);
                    continue;
                }
                drawn++;
                World home = World.Plan(mansion.Type, Fitting.Furnished, commune);
                CheckReachable(home);
                foreach (string kind in new[] { "tv", "stove", "fridge", "shower", "toilet", "sofa", "bigbed" }) Assert.IsTrue(home.Owns(kind), $"{name} : {kind}");
                Assert.AreEqual(Mansions.Has(mansion.Parts, HomeParts.Pool), home.Owns("pool"), name);
                Assert.Greater(home.Furniture.Count, 60, name);
                Assert.AreEqual(home.Grid.Floors.Count > 0, true);
                CheckReachable(World.Plan(mansion.Type, Fitting.Empty, commune));
                CheckReachable(World.Plan(mansion.Type, Fitting.Rental, commune));

                // Avec tous les travaux que son plan permet.
                HomeParts all = mansion.Parts;
                foreach (HomeParts part in new[] { HomeParts.Storey, HomeParts.SecondStorey, HomeParts.Basement, HomeParts.Lift })
                    if (Mansions.Allows(mansion.Type, part)) all |= part;
                if (all != mansion.Parts) CheckReachable(World.Plan(mansion.Type, Fitting.Furnished, commune, all));

                var shape = new System.Text.StringBuilder();
                foreach (Cell cell in home.Grid.Floors)
                    if (cell.Level >= 0) shape.Append(cell.X).Append(',').Append(cell.Y).Append(',').Append(cell.Level).Append(' ');
                Assert.IsTrue(shapes.Add(shape.ToString()), name + " a la même forme qu'une autre");

                byte[] packet = new Online.PacketWriter(Online.ServerMessage.Facade).Add(new Online.Facade { Plot = 2, Id = "aya", Name = "Aya", House = Online.Facade.Of(home.Grid), Look = Mansions.LookOf(home), Pool = mansion.Parts & HomeParts.Pool }).ToArray();
                Assert.Less(packet.Length, Online.Protocol.MaxPacketBytes, name);
                var reader = new Online.PacketReader(packet, packet.Length);
                reader.Byte();
                Assert.IsTrue(Mansions.IsPlanLook(reader.Facade().Look), name);
            }
            Assert.AreEqual(16, rank);
            Assert.AreEqual(9, drawn);
        }

        [Test]
        public void DrawnMansion_IsBought_Kept_AndRefusesWorksItsPlanHasNoRoomFor()
        {
            World world = Rich(900000000);
            Commune cocody = Abidjan.City.Find("cocody"), bingerville = Abidjan.City.Find("bingerville");
            Assert.IsFalse(world.BuyHome(bingerville, HousingType.VillaPatio, true), "elle n'existe qu'à Cocody");
            Assert.IsFalse(Rich(900000000, 79999999).BuyHome(cocody, HousingType.VillaPatio, true), "pas encore ouverte");
            Assert.IsTrue(world.BuyHome(cocody, HousingType.VillaPatio, true));
            Assert.AreEqual("Villa Patio", world.MainLabel);
            foreach (ExtensionOffer offer in Mansions.Extensions) Assert.IsNotNull(world.WhyCannotExtend(offer), offer.Name);
            World copy = World.Load(Abidjan.City, world.Save(), 2);
            Assert.AreEqual(HousingType.VillaPatio, copy.Housing);
            Assert.AreEqual(world.Furniture.Count, copy.Furniture.Count);
            CheckReachable(copy);

            world = Rich(900000000);
            Assert.IsTrue(world.BuyHome(bingerville, HousingType.TriplexSteps, true));
            ExtensionOffer lift = Mansions.OfferOf(HomeParts.Lift);
            Assert.IsNotNull(world.WhyCannotExtend(Mansions.OfferOf(HomeParts.Basement)));
            int count = world.Furniture.Count;
            Assert.IsTrue(world.Extend(lift), world.WhyCannotExtend(lift));
            copy = World.Load(Abidjan.City, world.Save(), 2);
            copy.AdvanceTo(world.Clock.TotalMinutes + lift.Days * Day + 1, false);
            Assert.IsTrue(Mansions.Has(copy.Parts, HomeParts.Lift));
            Assert.AreEqual(count, copy.Furniture.Count);
            CheckReachable(copy);
            Assert.AreEqual(1, copy.Route(HomeTemplate.LiftStop(HousingType.TriplexSteps, 0), new[] { HomeTemplate.LiftStop(HousingType.TriplexSteps, 2) }).Count);

            // Un sous-sol creusé après coup arrive avec son spa.
            world = Rich(900000000);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("marcory"), HousingType.TriplexTower, false));
            ExtensionOffer cellar = Mansions.OfferOf(HomeParts.Basement);
            Assert.IsTrue(world.Extend(cellar), world.WhyCannotExtend(cellar));
            world.AdvanceTo(world.Clock.TotalMinutes + cellar.Days * Day + 1, false);
            Assert.AreEqual(-1, world.Grid.LowestLevel);
            CheckReachable(world);
        }

        [Test]
        public void Facade_ShowsTheStoreysAndTerraces_ButNotTheBasement()
        {
            HomeParts parts = HomeParts.Storey | HomeParts.SecondStorey | HomeParts.Basement;
            HouseGrid home = World.Plan(HousingType.Triplex, Fitting.Empty, Abidjan.City.Find("cocody"), parts).Grid;
            byte[] packet = new Online.PacketWriter(Online.ServerMessage.Facade).Add(new Online.Facade { Plot = 2, Id = "aya", Name = "Aya", House = Online.Facade.Of(home) }).ToArray();
            Assert.Less(packet.Length, Online.Protocol.MaxPacketBytes);

            var reader = new Online.PacketReader(packet, packet.Length);
            reader.Byte();
            HouseGrid house = reader.Facade().House;
            Assert.AreEqual(2, house.HighestLevel);
            foreach (Cell cell in home.Floors)
            {
                Assert.AreEqual(cell.Level >= 0, house.IsIndoor(cell));
                if (cell.Level >= 0) Assert.AreEqual(home.IsRoom(cell), house.IsRoom(cell));
            }
            foreach (WallEdge wall in house.Walls)
                Assert.IsTrue(house.LookOf(wall).Kind == WallKind.Rail || house.IsRoom(wall.SideA) != house.IsRoom(wall.SideB));
        }

        [Test]
        public void Luxury_ReplacesTheBasics_AndRugsStayWalkable()
        {
            World world = World.Plan(HousingType.LowVilla, Fitting.Furnished);
            foreach (string kind in new[] { "tv", "stove", "fridge", "shower", "toilet", "sofa", "bigbed" }) Assert.IsTrue(world.Owns(kind), kind);
            var basics = new HashSet<string> { "tv", "stove", "fridge", "shower", "toilet", "sofa", "bigbed" };
            foreach (Furniture item in world.Furniture)
                if (basics.Contains(item.Definition.Kind)) Assert.IsTrue(item.Definition.IsLuxury, item.Definition.Name);

            World home = NewWorld(3000000);
            var place = new Cell(4, 4);
            Assert.IsTrue(home.TryBuy(Def("big_rug"), place, 0));
            Assert.IsTrue(home.Grid.IsFree(place), "on marche sur le tapis");
            Assert.IsFalse(home.TryBuy(Def("soft_rug"), place, 0), "un seul tapis");
            Assert.IsTrue(home.TryBuy(Def("plant"), place, 0));
            Assert.AreEqual("plant", home.FurnitureAt(place).Definition.Id, "le meuble passe avant le tapis");
            Assert.IsTrue(home.Sell(home.FurnitureAt(place)));
            Assert.AreEqual("big_rug", home.FurnitureAt(place).Definition.Id);
        }

        [Test]
        public void Mansion_OpensWithTheWave()
        {
            Commune bingerville = Abidjan.City.Find("bingerville");
            World poor = Rich(100000000, 12499999);
            poor.Wave.Receive(50000000, "ami", "Awa");
            Assert.AreEqual(12499999, poor.Wave.Best, "Awa peut encore annuler son envoi");
            Assert.IsFalse(poor.BuyHome(bingerville, HousingType.LowVilla, false));
            Assert.AreEqual(HousingType.LowVilla, poor.NextMansion.Type);
            poor.AdvanceTo(poor.Clock.TotalMinutes + GameClock.MinutesPerDay, true);
            Assert.Greater(poor.Wave.Best, 12500000, "passé le délai, l'argent reçu est à lui");
            Assert.IsTrue(poor.BuyHome(bingerville, HousingType.LowVilla, false));
            World paid = Rich(100000000, 12499999);
            paid.Wave.ReceiveShare(20000000, "Facture payée");
            Assert.GreaterOrEqual(paid.Wave.Best, 20000000, "une facture payée ne s'annule pas");
            World world = Rich(100000000, 12500000);
            Assert.IsTrue(world.BuyHome(bingerville, HousingType.LowVilla, true));
            Assert.AreEqual("Villa basse", world.MainLabel);
            Assert.IsNull(world.WhyCannotVisit());
        }

        [Test]
        public void Extension_IsPaid_Built_AndKeepsTheFurniture()
        {
            World world = Rich(200000000);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("bingerville"), HousingType.LowVilla, true));
            ExtensionOffer storey = Mansions.OfferOf(HomeParts.Storey);
            Assert.IsNotNull(world.WhyCannotExtend(Mansions.OfferOf(HomeParts.SecondStorey)), "pas de deuxième étage sans le premier");
            Assert.IsNotNull(world.WhyCannotExtend(Mansions.OfferOf(HomeParts.Lift)));

            Assert.IsTrue(world.TryBuy(Def("plant"), new Cell(9, 8), 0));
            Assert.IsFalse(world.Extend(storey), "la plante est à la place de l'escalier");
            Assert.IsTrue(world.Sell(world.FurnitureAt(new Cell(9, 8))));
            int count = world.Furniture.Count, funds = world.Funds, value = world.HomeResale;
            Assert.IsTrue(world.Extend(storey));
            Assert.AreEqual(funds - storey.Price, world.Funds);
            Assert.Greater(world.HomeResale, value);
            Assert.IsNotNull(world.WhyCannotPlace(Def("plant"), new Cell(9, 8), 0), "réservé aux travaux");
            Assert.IsNotNull(world.WhyCannotExtend(Mansions.OfferOf(HomeParts.SmallPool)), "un seul chantier à la fois");

            World copy = World.Load(Abidjan.City, world.Save(), 2);
            copy.AdvanceTo(world.Clock.TotalMinutes + storey.Days * Day + 1, false);
            Assert.AreEqual(HomeParts.Storey, copy.Parts);
            Assert.AreEqual("Duplex", copy.MainLabel);
            Assert.AreEqual(count + 4, copy.Furniture.Count, "les meubles restent, une salle d'eau arrive");
            CheckReachable(copy);
            Assert.IsNull(copy.WhyCannotExtend(Mansions.OfferOf(HomeParts.Lift)));
        }

        [Test]
        public void Stairs_TakeTime_AndTheLiftStopsWithoutPower()
        {
            World world = Rich(400000000);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("cocody"), HousingType.Triplex, true));
            Cell stop = HomeTemplate.LiftStop(0), up = HomeTemplate.LiftStop(2);
            Assert.AreEqual(1, world.Route(stop, new[] { up }).Count);
            SaveData data = world.Save();
            data.unpaidMonths = World.MaxUnpaidMonths;
            world = World.Load(Abidjan.City, data, 1);
            Assert.IsFalse(world.HasPower);
            Assert.Greater(world.Route(stop, new[] { up }).Count, 3, "sans courant, on prend l'escalier");

            // Trois mètres à plat, puis les quatre de l'escalier.
            Cell foot = HomeTemplate.StairFoot(0), head = HomeTemplate.StairHead(1);
            var walk = new Online.Walk(new[] { new MapPoint(foot.X, foot.Y - 3), new MapPoint(foot.X, foot.Y), new MapPoint(head.X, head.Y) }, 0);
            Assert.AreEqual(0f, walk.LastStep(1000, out float length));
            Assert.AreEqual(4f, length, 0.01f);
            Assert.AreEqual((1.6f * 3f - 3f) / 4f, walk.LastStep(3000, out _), 0.01f);
            Assert.AreEqual(1f, walk.LastStep(9000, out _));
        }

        [Test]
        public void Editor_WorksUpstairs_AndKeepsTheStairs()
        {
            World world = Rich(300000000);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("bingerville"), HousingType.Duplex, false));
            Assert.IsNull(world.Prepare(new Stroke(EditTool.Wall, 0, new Cell(4, 4, 1), new Cell(4, 7, 1))).Problem);
            Assert.IsNotNull(world.Prepare(new Stroke(EditTool.Wall, 0, new Cell(9, 8, 1), new Cell(10, 8, 1))).Problem, "l'escalier passe là");
            Assert.IsNotNull(world.Prepare(Stroke.At(EditTool.Floor, 0, new Cell(5, 5, 2))).Problem, "pas de deuxième étage");
            Assert.IsTrue(world.Draw(new Stroke(EditTool.Wall, 0, new Cell(4, 4, 1), new Cell(4, 7, 1))));
            Assert.IsNotNull(world.Route(HomeTemplate.Entrance, new[] { new Cell(3, 5, 1) }));
            Assert.IsTrue(world.UndoEdit());
            Assert.IsNotNull(world.Route(HomeTemplate.Entrance, new[] { new Cell(3, 5, 1) }));
        }

        [Test]
        public void VeryRichPlayer_HasNoCeilingOnLaVague()
        {
            Commune abobo = Abidjan.City.Find("abobo");
            World world = Rich(4500000);
            Assert.IsTrue(world.BuyHome(abobo, HousingType.TwoRooms, true));
            for (int i = 0; i < 4; i++) world.EarnSale(700000000, "Vente");
            long total = world.Wave.Total;
            Assert.GreaterOrEqual(total, 2800000000);
            Assert.AreEqual(int.MaxValue, world.Funds, "les prix se comparent sans devenir négatifs");
            Assert.Greater(world.BuyingBudget, total);
            // Au-delà de deux milliards, dépenser et recevoir comptent toujours au franc près.
            Assert.IsTrue(world.TryPay(1000000 + world.Money, "Test"));
            Assert.IsTrue(world.Wave.Total + world.Money < total);
            world.EarnSale(700000000, "Vente");
            Assert.Greater(world.Wave.Total, total);
            total = world.Wave.Total;
            World again = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(total, again.Wave.Total, "la partie enregistrée garde tout");
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("yopougon"), HousingType.TwoRooms, true));
            Assert.Greater(world.Wave.Total, 2147483647L);
        }

        [Test]
        public void Owner_PaysNoRent_AndCanResell()
        {
            Commune abobo = Abidjan.City.Find("abobo");
            World world = Rich(4500000);
            int budget = (int)world.BuyingBudget, price = Estate.Price(abobo, HousingType.TwoRooms, true);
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
        public void BuyingWithLaVague_NeverFillsThePocketsWithCash()
        {
            World world = Rich(900000000);
            int cash = world.Money;
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("yopougon"), HousingType.TwoRooms, true));
            Assert.AreEqual(cash, world.Money, "la caution revient sur La Vague");
            long wave = world.Wave.Total;
            int resale = world.HomeResale, price = Estate.Price(Abidjan.City.Find("cocody"), HousingType.Triplex, false);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("cocody"), HousingType.Triplex, false));
            Assert.AreEqual(cash, world.Money, "l'ancienne maison aussi");
            Assert.GreaterOrEqual(world.Wave.Total, wave + resale - price);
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
                world.Tick(GameClock.DaysPerMonth * Day);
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
            AreaTests.LoadShops();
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
            AreaTests.LoadShops();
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
            AreaTests.LoadShops();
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

        // ---------------------------------------------------------------- Permis et voiture

        static void PassExam(World world)
        {
            Assert.IsTrue(world.Garage.StartExam());
            while (world.Garage.ExamStep > 0)
                for (int choice = 0; choice < RoadQuestion.Choices; choice++)
                    if (RoadQuestion.IsRight(choice, world.Garage.Shuffle))
                    {
                        world.Garage.Answer(world.Garage.ExamStep, choice);
                        break;
                    }
        }

        [Test]
        public void Licence_NeedsFourRightAnswers()
        {
            World world = Homeless(200000);
            Assert.IsFalse(world.Garage.Buy(CarModel.All[0], Used), "pas de voiture sans permis");
            Assert.IsTrue(world.Garage.StartExam());
            Assert.AreEqual(200000 - Garage.ExamPrice, world.Money);
            int wrong = RoadQuestion.IsRight(0, world.Garage.Shuffle) ? 1 : 0;
            world.Garage.Answer(1, wrong);
            world.Garage.Answer(1, wrong);
            Assert.AreEqual(1, world.Garage.Mistakes, "un double appui ne compte qu'une fois");
            wrong = RoadQuestion.IsRight(0, world.Garage.Shuffle) ? 1 : 0;
            world.Garage.Answer(2, wrong);
            Assert.AreEqual(0, world.Garage.ExamStep);
            Assert.IsFalse(world.Garage.HasLicence);
            PassExam(world);
            Assert.IsTrue(world.Garage.HasLicence);
        }

        /// <summary>Une voiture d'occasion payée comptant.</summary>
        static readonly int Used = CarLoan.Encode(4, true, 0, 0);

        [Test]
        public void Car_IsBoughtWithCleanMoney_AndIsSaved()
        {
            World world = Rich(6000000);
            PassExam(world);
            Assert.IsNotNull(world.Garage.WhyCannotBuy(CarModel.All[0], CarLoan.Encode(4, false, 0, 0)), "trop chère neuve");
            Assert.IsTrue(world.Garage.Buy(CarModel.All[0], Used));
            world.Garage.Lend(true);
            world.Garage.Roll(4000f, 0f);
            World again = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(world.Garage.Car, again.Garage.Car);
            Assert.AreEqual(4, again.Garage.Color);
            Assert.AreEqual(world.Garage.Fuel, again.Garage.Fuel);
            Assert.IsTrue(again.Garage.IsLent);
            int before = world.Funds, resale = world.Garage.Resale;
            Assert.Less(resale, CarModel.All[0].UsedPrice);
            Assert.IsTrue(world.Garage.Sell());
            Assert.AreEqual(before + resale, world.Funds);
            Assert.IsNull(world.Garage.Car);
        }

        /// <summary>Demandé le 2 janvier 2027 : cinq voitures au plus, et la dernière conduite est la sienne.</summary>
        [Test]
        public void Garage_HoldsFiveCars_EachKeepsItsOwnState()
        {
            World world = Rich(60000000);
            PassExam(world);
            CarModel[] models = { CarModel.Find("expresso"), CarModel.Find("desire"), CarModel.Find("karite"), CarModel.Find("cryptonne") };
            foreach (CarModel model in models) Assert.IsTrue(world.Garage.Buy(model, Used), model.Name);
            Assert.AreEqual("cryptonne", world.Garage.Car.Id, "la dernière achetée");
            Assert.AreEqual(4, world.Garage.Count);
            Assert.IsTrue(world.Garage.Rent(models[0]));
            Assert.IsTrue(world.Garage.IsRented);
            Assert.IsFalse(world.Garage.Rent(models[1]), "une seule location");
            StringAssert.Contains("vends-en un", world.Garage.WhyCannotBuy(models[0], Used));

            int turn = world.Garage.Turn;
            Assert.IsTrue(world.Garage.Use(3));
            Assert.AreEqual("expresso", world.Garage.Car.Id);
            Assert.IsFalse(world.Garage.IsRented, "la sienne, pas la louée");
            Assert.AreNotEqual(turn, world.Garage.Turn);
            world.Garage.Roll(4000f, 0f);
            float fuel = world.Garage.Fuel;
            Assert.IsTrue(world.Garage.Use(1));
            Assert.AreEqual("cryptonne", world.Garage.Car.Id);
            World again = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(5, again.Garage.Count);
            Assert.IsTrue(again.Garage.Use(0));
            Assert.AreEqual("expresso", again.Garage.Car.Id);
            Assert.AreEqual(fuel, again.Garage.Fuel, 0.001f);
            Assert.IsFalse(again.Garage.Use(9));

            // La location se termine toute seule, et vendre laisse la place à la suivante.
            NextDay(again, 2);
            again.Garage.ReturnOverRentals();
            Assert.AreEqual(4, again.Garage.Count);
            Assert.IsTrue(again.Garage.Sell());
            Assert.AreEqual("cryptonne", again.Garage.Car.Id);
            Assert.AreEqual(3, again.Garage.Count);
        }

        [Test]
        public void Garage_EveryCarPaysItsOwnLoan_AndOnlyTheUnpaidOneLeaves()
        {
            World world = Rich(20000000);
            PassExam(world);
            SaveData data = world.Save();
            SaveData.CarState Car(string id, int left) => new SaveData.CarState { car = id, fuel = 5f, loanLeft = left, loanPayment = 50000, loanMonths = 10 };
            data.garage.car = "karite";
            data.garage.others = new List<SaveData.CarState> { Car("expresso", 450000), Car("desire", 450000) };
            world = World.Load(Abidjan.City, data, 1);
            Assert.AreEqual(100000, world.Garage.AllPayments);
            int before = world.Funds;
            world.Garage.CloseMonth(true);
            Assert.AreEqual(before - 100000, world.Funds);
            Assert.AreEqual("karite", world.Garage.Car.Id);
            CollectionAssert.AreEqual(new[] { "expresso", "desire" }, world.Garage.Others.Select(car => car.car).ToArray());
            Assert.AreEqual(9, world.Garage.Others[0].loanMonths);

            data = world.Save();
            data.money = 0;
            data.wave.balance = 0;
            data.garage.others[1].loanMissed = Garage.MaxMissed - 1;
            world = World.Load(Abidjan.City, data, 1);
            int turn = world.Garage.Turn;
            world.Garage.CloseMonth(true);
            Assert.AreEqual("karite", world.Garage.Car.Id, "celle qui est payée reste");
            Assert.AreEqual(turn, world.Garage.Turn);
            CollectionAssert.AreEqual(new[] { "expresso" }, world.Garage.Others.Select(car => car.car).ToArray());
        }

        [Test]
        public void Garage_OfABigHouse_HoldsThemAll()
        {
            Assert.AreEqual(0, Mansions.GarageOf(HousingType.Villa));
            Assert.AreEqual(2, Mansions.GarageOf(HousingType.LowVilla));
            Assert.AreEqual(Garage.MaxCars, Mansions.GarageOf(HousingType.TriplexPool));
            Assert.AreEqual(Garage.MaxCars, Mansions.GarageOf(HousingType.VillaPatio));
        }

        [Test]
        public void UriMotor_OpensAtAHundredMillion_AndStaysOpen()
        {
            CarModel cheapest = CarModel.Prestige[0], next = CarModel.Prestige[1];
            int cash = CarLoan.Encode(6, false, 0, 0);
            World world = Rich(Garage.MotorBalance - 1000000);
            PassExam(world);
            world.Tick(1f);
            Assert.IsFalse(world.Garage.HasMotor);
            Assert.IsNotNull(world.Garage.WhyCannotBuy(cheapest, cash), "assez d'argent, mais pas encore d'application");
            Assert.IsFalse(world.Garage.Rent(cheapest));

            world.Wave.Receive(2000000, "ami", "Awa");
            world.Tick(1f);
            Assert.IsTrue(world.Garage.HasMotor, "ouverte");
            Assert.IsNotNull(world.Garage.WhyCannotBuy(cheapest, cash), "La Brique n'a pas d'applications");
            Assert.IsTrue(world.Phone.BuyHandset(Handset.Find("occasion")));
            Assert.IsNotNull(world.Garage.WhyCannotBuy(cheapest, CarLoan.Encode(6, true, 0, 0)), "jamais d'occasion");
            Assert.IsNotNull(world.Garage.WhyCannotBuy(cheapest, CarLoan.Encode(6, false, 1, 3)), "jamais à crédit");
            Assert.IsFalse(world.Garage.Buy(next, cash), "trop chère");
            int before = world.Funds;
            Assert.IsNull(world.Garage.WhyCannotBuy(cheapest, cash));
            Assert.IsTrue(world.Garage.Buy(cheapest, cash));
            Assert.AreEqual(before - cheapest.Price, world.Funds);
            Assert.AreEqual(6, world.Garage.Color, "la septième couleur");

            // Le solde est redescendu : l'application reste, après une sauvegarde et chez le joueur aussi.
            world.Tick(1f);
            World again = World.Load(Abidjan.City, world.Save(), 1);
            Assert.IsTrue(again.Garage.HasMotor);
            Assert.AreEqual(cheapest, again.Garage.Car);
            Assert.AreEqual(6, again.Garage.Color);
            Assert.IsTrue(again.Garage.Sell());
            int funds = again.Funds;
            Assert.IsNull(again.Garage.WhyCannotRent(next));
            Assert.IsTrue(again.Garage.Rent(next, 5));
            Assert.AreEqual(funds - next.RentPrice, again.Funds);
            Assert.AreEqual(5, again.Garage.Color);
            Assert.AreEqual(0f, again.Garage.Wear);
        }

        [Test]
        public void PrestigeCars_AreNowhereElse()
        {
            foreach (CarModel model in CarModel.Prestige)
            {
                Assert.IsFalse(new List<CarModel>(CarModel.All).Contains(model), model.Name);
                Assert.IsFalse(model.IsPassing, model.Name);
                Assert.AreSame(model, CarModel.Find(model.Id));
                foreach (Commune commune in Abidjan.City.Communes)
                {
                    Online.Roads roads = Online.Roads.Of(commune.Id);
                    Online.CarState car = roads.ParkNear(Online.StreetMap.Of(commune.Id).Spawn, model);
                    Assert.IsTrue(roads.IsClear(car, model.HalfWidth, model.HalfLength), $"{model.Name}, {commune.Id}");
                }
            }
        }

        /// <summary>La plus longue et la plus rapide sortent de chaque commune.</summary>
        [Test]
        public void PrestigeCars_CrossEveryCommune() => CrossEveryCommune(CarModel.Find("fantoche"), CarModel.Find("aventadort"));

        [Test]
        public void Car_BurnsFuelWearsOutAndIsRepaired()
        {
            World world = Rich(6000000);
            PassExam(world);
            world.Garage.Buy(CarModel.All[0], Used);
            float fuel = world.Garage.Fuel;
            world.Garage.Roll(2000f, 0f);
            Assert.AreEqual(fuel - 1f, world.Garage.Fuel, 0.01f);
            world.Garage.Roll(100000f, 0f);
            Assert.AreEqual(0f, world.Garage.Fuel);
            Assert.IsFalse(world.Garage.CanRun, "panne sèche");
            Assert.IsTrue(world.Garage.Refuel());
            Assert.AreEqual(Duty.CanLitres, world.Garage.Fuel, "un bidon");
            int before = world.Funds;
            Assert.IsTrue(world.Garage.BuyFuel(1810, false));
            Assert.AreEqual(Duty.CanLitres + 2f, world.Garage.Fuel, 0.01f, "deux litres");
            Assert.AreEqual(before - 1810, world.Funds);
            Assert.IsFalse(world.Garage.BuyFuel(-1, false));
            Assert.IsTrue(world.Garage.BuyFuel(0, false));
            Assert.IsFalse(world.Garage.BuyFuel(0, false), "déjà plein");
            Assert.AreEqual(CarModel.All[0].Tank, world.Garage.Fuel);
            for (int i = 0; i < 20; i++) world.Garage.Roll(1f, 13f);
            Assert.IsTrue(world.Garage.IsBroken, "trop de chocs");
            Assert.IsTrue(world.Garage.Repair());
            Assert.IsTrue(world.Garage.CanRun);
        }

        [Test]
        public void CarLoan_IsPaidMonthByMonth_LikeAtTheBank()
        {
            var loan = new CarLoan(4500000, 20, 60);
            Assert.AreEqual(900000, loan.Deposit);
            Assert.AreEqual(3600000, loan.Borrowed);
            Assert.AreEqual(78300, loan.Payment, 100);
            double left = loan.Borrowed;
            for (int month = 0; month < loan.Months; month++) left = left * (1.0 + CarLoan.RatePercent / 1200.0) - loan.Payment;
            Assert.LessOrEqual(left, 0.0, "la dernière mensualité solde le crédit");
            Assert.Greater(left, -loan.Payment);
            Assert.IsFalse(new CarLoan(4500000, 100, 60).IsLoan);
        }

        [Test]
        public void CarLoan_NeedsASalary_AndTheBankTakesTheCarBack()
        {
            World world = Rich(1200000);
            PassExam(world);
            int deal = CarLoan.Encode(2, true, 1, 3);
            CarModel model = CarModel.All[0];
            world.QuitJob();
            StringAssert.Contains("salaire", world.Garage.WhyCannotBuy(model, deal));
            SaveData data = world.Save();
            data.jobId = "comptable";
            data.jobLevel = 3;
            world = World.Load(Abidjan.City, data, 1);
            Assert.GreaterOrEqual(world.Salary, CarLoan.Of(model, deal).SalaryNeeded);
            StringAssert.Contains("jours de travail", world.Garage.WhyCannotBuy(model, deal));
            StringAssert.Contains("manque", world.Garage.WhyCannotBuy(model, CarLoan.Encode(2, true, 0, 0)), "au comptant, rien d'autre que l'argent");
            data.daysWorked = CarLoan.WorkDaysNeeded;
            world = World.Load(Abidjan.City, data, 1);
            Assert.IsNull(world.Garage.WhyCannotBuy(model, deal));
            int before = world.Funds;
            Assert.IsTrue(world.Garage.Buy(model, deal));
            Assert.AreEqual(before - 900000, world.Funds, "seul l'apport est payé");
            Assert.AreEqual(3600000, world.Garage.LoanLeft);

            world = World.Load(Abidjan.City, data, 1);
            world.Earn(500000);
            world.Garage.Buy(model, deal);
            int payment = world.Garage.LoanPayment, funds = world.Funds;
            world.Garage.CloseMonth(true);
            Assert.AreEqual(funds - payment, world.Funds);
            Assert.AreEqual(59, world.Garage.LoanMonths);
            Assert.Less(world.Garage.LoanLeft, 3600000);

            world.TryPay(world.Funds, "tout");
            world.Garage.CloseMonth(true);
            Assert.AreEqual(1, world.Garage.LoanMissed);
            Assert.IsNotNull(world.Garage.Car, "un mois de retard ne suffit pas");
            world.Garage.CloseMonth(false);
            Assert.IsNotNull(world.Garage.Car, "pas de saisie en son absence");
            world.Garage.CloseMonth(true);
            Assert.IsNull(world.Garage.Car);
            Assert.AreEqual(0, world.Garage.LoanLeft);
        }

        [Test]
        public void Land_IsBuiltStepByStep()
        {
            World world = Rich(200000000);
            Commune commune = Abidjan.City.Find("bingerville");
            int price = Estate.Price(commune, HousingType.Villa, false), before = world.Funds;
            Assert.IsNotNull(world.WhyCannotBuild(), "pas encore de terrain");
            Assert.IsTrue(world.BuyLand(commune, HousingType.Villa));
            Assert.IsFalse(world.BuyLand(commune, HousingType.Studio), "un seul chantier");
            Assert.AreEqual("abobo", world.Commune.Id, "il garde son logement pendant les travaux");
            int land = before - world.Funds;
            Assert.Less(world.SiteResale, land, "revendre fait perdre un peu");
            for (BuildStage stage = BuildStage.Foundations; stage <= BuildStage.Finished; stage++)
            {
                Assert.IsNotNull(world.WhyCannotMoveIn());
                Assert.IsTrue(world.Build(), stage.ToString());
                Assert.IsFalse(world.Build(), "les maçons travaillent déjà");
                world = World.Load(Abidjan.City, world.Save(), 1);
                Assert.IsTrue(world.IsBuilding);
                world.AdvanceTo(world.Clock.TotalMinutes + Works.Minutes(stage) + 5, true);
                Assert.AreEqual(stage, world.SiteStage);
            }
            Assert.Less(Works.Spent(commune, HousingType.Villa, BuildStage.Finished), price, "construire coûte moins cher qu'acheter");
            Assert.IsTrue(world.MoveIn());
            Assert.AreEqual("bingerville", world.Commune.Id);
            Assert.IsTrue(world.IsOwner);
            Assert.IsFalse(world.HasSite);
        }

        [Test]
        public void Land_RefusesDirtyMoney_AndCanBeSold()
        {
            World world = Rich(200000000);
            Commune commune = Abidjan.City.Find("bingerville");
            SaveData data = world.Save();
            data.dirtyMoney = data.money;
            data.wave.balance = 0;
            World thief = World.Load(Abidjan.City, data, 1);
            Assert.IsFalse(thief.BuyLand(commune, HousingType.Villa));
            Assert.IsTrue(world.BuyLand(commune, HousingType.Villa));
            int funds = world.Funds, resale = world.SiteResale;
            Assert.IsTrue(world.SellLand());
            Assert.AreEqual(funds + resale, world.Funds);
            Assert.IsFalse(world.HasSite);
        }

        [Test]
        public void RentedCar_GoesBackAfterADay()
        {
            World world = Homeless(200000);
            PassExam(world);
            Assert.IsTrue(world.Garage.Rent(CarModel.Find("desire")));
            Assert.IsTrue(world.Garage.IsRented);
            Assert.AreEqual(0, world.Garage.Resale);
            Assert.IsFalse(world.Garage.Sell(), "elle n'est pas à lui");
            Assert.IsFalse(world.Garage.Paint(3));
            world = World.Load(Abidjan.City, world.Save(), 1);
            Assert.IsFalse(world.Garage.IsRentOver);
            Assert.AreEqual(GameClock.MinutesPerDay, world.Garage.RentLeft, 1.0);
            world.AdvanceTo(world.Clock.TotalMinutes + GameClock.MinutesPerDay + 5, true);
            Assert.IsTrue(world.Garage.IsRentOver);
            world.Garage.ReturnRental();
            Assert.IsNull(world.Garage.Car);
        }

        [Test]
        public void WorkVehicles_AreRentedOrBoughtUsed()
        {
            World world = Rich(5000000);
            PassExam(world);
            CarModel woro = CarModel.Find("ligne_woro"), gbaka = CarModel.Find("ligne_gbaka");
            Assert.IsTrue(woro.IsWork);
            Assert.IsFalse(CarModel.Find("desire").IsWork);
            Assert.IsFalse(world.Garage.Buy(woro, CarLoan.Encode(0, false, 0, 0)), "jamais neuf");
            Assert.IsTrue(world.Garage.Buy(woro, CarLoan.Encode(0, true, 0, 0)));
            Assert.IsFalse(world.Garage.Paint(3), "la couleur du métier");
            foreach (CarModel model in new[] { woro, gbaka })
            {
                Assert.GreaterOrEqual(Fares.MaxWaiting(model.Line, 8f), Fares.MaxWaiting(model.Line, 12f));
                Assert.GreaterOrEqual(Fares.MaxWaiting(model.Line, 23f), 1);
                Assert.Greater(model.Places * Fares.Street(model.Line, 1), Fares.Shaken(model.Places * Fares.Street(model.Line, 1)));
            }
            foreach (CarModel model in CarModel.Street) Assert.IsNotNull(world.Garage.WhyCannotBuy(model, 0));
        }

        [Test]
        public void WoroWoros_WearTheColorOfTheirCommune()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                Assert.AreEqual(commune.Id != "plateau", Online.WoroWoro.IsIn(commune.Id), commune.Name);
                foreach (Online.StreetProp prop in Online.StreetMap.Of(commune.Id).Props)
                    if (prop.Model.StartsWith(Online.WoroWoro.Yellow)) Assert.AreEqual(Online.WoroWoro.File(commune.Id), prop.Model, commune.Name);
                if (commune.Id == "plateau") continue;
                foreach (Online.StreetPlace end in Online.StreetMap.Of(commune.Id).Places) Assert.AreNotSame(end, Online.WoroWoro.Opposite(commune.Id, end), end.Name);
                Assert.IsNotEmpty(Online.WoroWoro.From(commune.Id, Online.StreetMap.Of(commune.Id).Spawn), commune.Name);
            }
            CarModel line = CarModel.Find("ligne_woro");
            Assert.IsNull(Online.WoroWoro.WhyNotHere(line, "abobo"));
            Assert.IsNotNull(Online.WoroWoro.WhyNotHere(line, "plateau"));
            Assert.IsNull(Online.WoroWoro.WhyNotHere(CarModel.Find("ligne_gbaka"), "plateau"));
            Assert.AreEqual("gbaka", Online.WoroWoro.Repaint("abobo", "gbaka"));
        }

        [Test]
        public void Fares_AreCheaperWithoutAPhone()
        {
            for (int steps = 1; steps < 6; steps++)
            {
                Assert.Less(Fares.Street(Service.Gbaka, steps), Fares.Street(Service.Taxi, steps));
                Assert.AreEqual(Fares.Street(Service.WoroWoro, 1), Fares.Street(Service.WoroWoro, steps), "il reste dans sa commune");
                Assert.Less(Fares.Street(Service.Taxi, steps), Fares.UriGo(steps, 12f, false));
                Assert.Less(Fares.UriGo(steps, 12f, false), Fares.UriGo(steps, 18f, false), "bouchons du soir");
                Assert.Less(Fares.Gain(Fares.UriGo(steps, 12f, false)), Fares.UriGo(steps, 12f, false));
            }
        }

        [Test]
        public void Delivery_CostsMoreWhenFarOrLate()
        {
            Assert.Less(Fares.Delivery(20f, 12f), Fares.Delivery(80f, 12f));
            Assert.Less(Fares.Delivery(50f, 12f), Fares.Delivery(50f, 18f), "bouchons du soir");
            int gain = Fares.Gain(Fares.Delivery(50f, 12f));
            Assert.Less(Fares.Late(gain), gain);
            Assert.Greater(Fares.Late(gain), 0);
        }

        [Test]
        public void Map_ShowsTheUsefulPlaces_OfEveryCommune()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                Online.StreetMap street = Online.StreetMap.Of(commune.Id);
                IReadOnlyList<Online.Spot> spots = Online.Spots.Of(commune.Id);
                int CountOf(Online.SpotKind kind)
                {
                    int count = 0;
                    foreach (Online.Spot spot in spots)
                        if (spot.Kind == kind) count++;
                    return count;
                }
                Assert.GreaterOrEqual(CountOf(Online.SpotKind.Agency), Operator.All.Count, commune.Id);
                Assert.Greater(CountOf(Online.SpotKind.Wave), 0, commune.Id);
                Assert.Greater(CountOf(Online.SpotKind.Food), 0, commune.Id);
                Assert.Greater(CountOf(Online.SpotKind.Place), 0, commune.Id);
                foreach (Online.Spot spot in spots)
                {
                    string name = $"{commune.Id}, {spot.Name}";
                    Assert.IsTrue(spot.Mark.X >= 0f && spot.Mark.X <= street.Width && spot.Mark.Y >= 0f && spot.Mark.Y <= street.Depth, name);
                    // Le GPS y mène : une voiture peut s'arrêter à quelques pas.
                    Assert.Less(Online.StreetMap.Distance(Online.Roads.Of(commune.Id).ParkNear(spot.Front).Place, spot.Front), 40f, name);
                }
            }
        }

        [Test]
        public void RouteLine_StaysOnTheRoad_AndIsStraightOnAStraightRoad()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                Online.StreetMap street = Online.StreetMap.Of(commune.Id);
                Online.Roads roads = Online.Roads.Of(commune.Id);
                foreach (Online.RoadExit exit in roads.Exits)
                {
                    // Le GPS ne choisit jamais une sortie que la chaussée n'atteint pas.
                    if (!exit.IsOnRoad) continue;
                    string name = $"{commune.Id} vers {exit.To}";
                    MapPoint[] path = roads.RouteOut(street.Spawn, exit);
                    MapPoint[] line = Online.RouteLine.Of(street, roads, path, roads.KeepRight(path, CarModel.All[0], true));
                    Assert.Greater(line.Length, 1, name);
                    for (int i = 0; i < line.Length; i++)
                    {
                        bool isInside = line[i].X >= 0f && line[i].X < street.Width && line[i].Y >= 0f && line[i].Y < street.Depth;
                        Assert.IsTrue(!isInside || roads.IsTarmac(line[i].X, line[i].Y), $"{name}, {line[i].X:0.0} ; {line[i].Y:0.0}");
                        if (i > 0) Assert.Less(Online.StreetMap.Distance(line[i - 1], line[i]), 2.1f, name);
                    }
                    // Une fois sur la route de sortie, plus aucun écart.
                    MapPoint end = line[line.Length - 1], before = line[line.Length - 5];
                    Assert.Less(System.Math.Min(System.Math.Abs(end.X - before.X), System.Math.Abs(end.Y - before.Y)), 0.03f, name);
                }
            }
        }

        [Test]
        public void Kitchens_AreInEveryCommune_AndReadTheirMenu()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                IReadOnlyList<Online.Kitchen> kitchens = Online.Kitchen.Of(commune.Id);
                Assert.Greater(kitchens.Count, 0, commune.Id);
                foreach (Online.Kitchen kitchen in kitchens)
                {
                    var menu = new List<Dish>(kitchen.Menu);
                    CollectionAssert.AllItemsAreNotNull(menu, kitchen.Name);
                    string meal = Online.Kitchen.Write(menu.GetRange(0, Online.Kitchen.MaxDishes));
                    Assert.AreEqual(Online.Kitchen.PriceOf(menu.GetRange(0, Online.Kitchen.MaxDishes)), Online.Kitchen.PriceOf(kitchen.Read(meal)));
                    Assert.IsNull(kitchen.Read(Online.Kitchen.Write(menu.GetRange(0, Online.Kitchen.MaxDishes + 1))), "trois plats au plus");
                    Assert.IsNull(kitchen.Read("villa"));
                    Assert.IsTrue(Online.Roads.Of(commune.Id).IsTarmac(kitchen.Stop.X, kitchen.Stop.Y), $"{commune.Id}, {kitchen.Name}");
                }
            }
        }

        [Test]
        public void RentedMoto_IsForDeliveries()
        {
            World world = Homeless(60000);
            CarModel moto = CarModel.Find("cryptonne");
            Assert.IsTrue(moto.IsMoto);
            Assert.IsFalse(world.Garage.Rent(moto), "il faut le permis");
            PassExam(world);
            Assert.IsTrue(world.Garage.Rent(moto));
            Assert.IsFalse(world.Garage.Rent(CarModel.Find("desire")), "une seule location à la fois");
            world.Garage.AddDelivery();
            world = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(1, world.Garage.Deliveries);
            Assert.AreEqual("cryptonne", world.Garage.Car.Id);
        }

        [Test]
        public void Roads_LeadSomewhereAndBack()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                Online.Roads roads = Online.Roads.Of(commune.Id);
                Online.CarState parked = roads.ParkNear(Online.StreetMap.Of(commune.Id).Spawn);
                Assert.IsTrue(roads.IsClear(parked, 0.85f, 2f), commune.Id);
                Assert.Greater(roads.Exits.Count, 0, commune.Id);
                foreach (Online.RoadExit exit in roads.Exits)
                {
                    Assert.IsNotNull(Abidjan.City.FindPlace(exit.To), exit.To);
                    Online.CarState arrived = Online.Roads.Of(exit.To).ArriveFrom(commune.Id, 5f);
                    Assert.IsTrue(Online.Roads.Of(exit.To).IsClear(arrived, 0.85f, 2f), $"{commune.Id} vers {exit.To}");
                    Assert.IsNull(Online.Roads.Of(exit.To).ExitAt(arrived.X, arrived.Y), $"{commune.Id} vers {exit.To}, aussitôt ressorti");
                }
            }
        }

        [Test]
        public void Drive_AcceleratesTurnsBrakesAndStopsForPeople()
        {
            CarModel model = CarModel.All[0];
            Online.Roads roads = Online.Roads.Of("cocody");
            Online.CarState car = roads.ParkNear(new MapPoint(40f, 9f));
            var gas = new Online.CarInput { Pedals = 100 };
            float start = car.X;
            for (int i = 0; i < 60; i++) Online.Drive.Advance(ref car, new Online.CarInput { Pedals = 100, Wheel = Online.Drive.Help(car, model, roads) }, model, roads, false);
            Assert.Greater(System.Math.Abs(car.X - start), 8f, "la voiture avance");
            Assert.LessOrEqual(car.Speed, model.TopSpeed);

            MapPoint ahead = Online.CarState.Direction(car.Heading);
            var walker = new[] { new MapPoint(car.X + ahead.X * 12f, car.Y + ahead.Y * 12f) };
            for (int i = 0; i < 100; i++) Online.Drive.Advance(ref car, gas, model, roads, Online.Drive.IsBlockedBy(car, model, walker));
            Assert.AreEqual(0f, car.Speed, "elle s'arrête seule");
            Assert.Greater(Online.StreetMap.Distance(car.Place, walker[0]), model.HalfLength, "sans toucher le piéton");
            for (int i = 0; i < 40; i++) Online.Drive.Advance(ref car, new Online.CarInput { Pedals = -100 }, model, roads, false);
            Assert.Less(car.Speed, 0f, "marche arrière");
        }

        /// <summary>Une place de ce sol où l'on tourne sans rien toucher.</summary>
        static Online.CarState Open(Online.Roads roads, Online.StreetMap map, System.Func<Online.Ground, bool> isWanted)
        {
            for (float x = 3f; x < map.Width - 3f; x += 0.5f)
                for (float y = 3f; y < map.Depth - 3f; y += 0.5f)
                    if (isWanted(roads.GroundAt(x, y)) && roads.IsClear(new Online.CarState { X = x, Y = y }, 3f, 3f) && roads.IsClear(new Online.CarState { X = x, Y = y, Heading = 45f }, 3f, 3f)) return new Online.CarState { X = x, Y = y };
            Assert.Fail("pas de place");
            return default;
        }

        [Test]
        public void ByHand_TheCarIsLively_AndTheSidewalkDoesNotPlantIt()
        {
            CarModel model = CarModel.Find("karite");
            Online.Roads roads = Online.Roads.Of("cocody");
            Online.StreetMap map = Online.StreetMap.Of("cocody");
            Online.CarState road = Open(roads, map, ground => ground == Online.Ground.Tarmac), soil = Open(roads, map, ground => ground != Online.Ground.Tarmac && ground != Online.Ground.Laterite);

            // Sur place, comme sur un banc d'essai : seuls l'allure et le cap avancent.
            Online.CarState Run(Online.CarState car, sbyte pedals, sbyte wheel, bool isByHand, int steps, out float turned)
            {
                turned = 0f;
                float x = car.X, y = car.Y;
                for (int i = 0; i < steps; i++)
                {
                    float from = car.Heading;
                    Online.Drive.Advance(ref car, new Online.CarInput { Pedals = pedals, Wheel = wheel, IsByHand = isByHand }, model, roads, false);
                    turned += System.Math.Abs(Online.Drive.Between(from, car.Heading));
                    car.X = x;
                    car.Y = y;
                }
                return car;
            }
            float calm = Run(road, 100, 0, false, 40, out _).Speed, lively = Run(road, 100, 0, true, 40, out _).Speed;
            Assert.Greater(lively, calm * 1.25f, "deux secondes d'accélération");
            Assert.LessOrEqual(Run(road, 100, 0, true, 400, out _).Speed, model.TopSpeed * 1.3f + 0.01f);

            road.Speed = 8.3f;
            Run(road, 30, 100, false, 30, out float before);
            Run(road, 30, 100, true, 30, out float after);
            Assert.Greater(after, 75f, "à 30 km/h, un quart de tour tient en une seconde et demie");
            Assert.Greater(after, before * 1.2f);
            road.Speed = 12f;
            Assert.AreEqual(0f, Run(road, -100, 0, true, 19, out _).Speed, 0.01f, "de 43 km/h à l'arrêt en une seconde");

            soil.Speed = 12f;
            Assert.Greater(Run(soil, 100, 0, true, 2, out _).Speed, 11.5f, "pas de coup de frein au bord du trottoir");
            Assert.Greater(Run(soil, 100, 0, true, 100, out _).Speed, 6.5f);
        }

        [Test]
        public void Handbrake_SwingsTheTail_ThenTheTyresGripAgain()
        {
            CarModel model = CarModel.Find("karite");
            Online.Roads roads = Online.Roads.Of("cocody");
            Online.CarState car = Open(roads, Online.StreetMap.Of("cocody"), ground => ground == Online.Ground.Tarmac);
            float x = car.X, y = car.Y, turned = 0f, most = 0f;
            car.Speed = 12f;
            for (int i = 0; i < 20; i++)
            {
                float from = car.Heading;
                Online.Drive.Advance(ref car, new Online.CarInput { Wheel = 100, IsByHand = true, IsSliding = true }, model, roads, false);
                turned += Online.Drive.Between(from, car.Heading);
                most = System.Math.Min(most, car.Slide);
                car.X = x;
                car.Y = y;
            }
            Assert.Greater(turned, 60f, "en une seconde, le nez a tourné");
            Assert.Less(most, -20f, "et la voiture glisse encore tout droit");
            Assert.Less(car.Speed, 8.5f);
            car.Speed = 10f;
            for (int i = 0; i < 20; i++)
            {
                Online.Drive.Advance(ref car, new Online.CarInput { Pedals = 100, IsByHand = true }, model, roads, false);
                car.X = x;
                car.Y = y;
            }
            Assert.AreEqual(0f, car.Slide, 0.01f, "lâché, elle se remet en ligne");
            Online.Drive.Advance(ref car, new Online.CarInput { Pedals = 100, Wheel = 100, IsSliding = true }, model, roads, false);
            Assert.AreEqual(0f, car.Slide, "un pilote du jeu ne dérape jamais");
        }

        [Test]
        public void ByHand_TheCarFollowsAWall_InsteadOfStopping()
        {
            CarModel model = CarModel.All[0];
            int runs = 0;
            float held = 0f, lost = 0f;
            foreach (string id in new[] { "yopougon", "cocody", "marcory" })
            {
                Online.Roads roads = Online.Roads.Of(id);
                Online.StreetMap map = Online.StreetMap.Of(id);
                for (float x = 4f; x < map.Width - 4f; x += 3f)
                    for (float y = 4f; y < map.Depth - 4f; y += 3f)
                        foreach (float axis in new[] { 0f, 90f, 180f, 270f })
                        {
                            // Lancée un peu de biais, gaz à fond, sans toucher au volant.
                            var car = new Online.CarState { X = x, Y = y, Heading = axis + 12f, Speed = 7f };
                            if (roads.GroundAt(x, y) != Online.Ground.Tarmac || !roads.IsClear(car, model.HalfWidth, model.HalfLength)) continue;
                            Online.CarState calm = car;
                            bool hasTouched = false;
                            for (int i = 0; i < 40; i++)
                            {
                                hasTouched |= Online.Drive.Advance(ref calm, new Online.CarInput { Pedals = 100 }, model, roads, false) > 0f;
                                Online.Drive.Advance(ref car, new Online.CarInput { Pedals = 100, IsByHand = true }, model, roads, false);
                                Assert.IsTrue(roads.IsClear(car, model.HalfWidth, model.HalfLength));
                            }
                            if (!hasTouched) continue;
                            runs++;
                            held += System.Math.Abs(car.Speed);
                            lost += System.Math.Abs(calm.Speed);
                        }
            }
            Assert.Greater(runs, 50);
            Assert.Greater(held / runs, 1.2f * lost / runs, $"{runs} murs : {held / runs:0.0} m/s à la main, {lost / runs:0.0} avant");
        }

        [Test]
        public void Drive_NeverLeavesTheRoadNetwork([Values] bool isByHand)
        {
            CarModel model = CarModel.All[1];
            var dice = new System.Random(3);
            foreach (string id in new[] { "yopougon", "marcory" })
            {
                Online.Roads roads = Online.Roads.Of(id);
                Online.CarState car = roads.ParkNear(Online.StreetMap.Of(id).Spawn);
                var input = new Online.CarInput();
                for (int i = 0; i < 600; i++)
                {
                    if (i % 15 == 0) input = new Online.CarInput { Pedals = (sbyte)(dice.Next(4) == 0 ? -100 : 100), Wheel = (sbyte)dice.Next(-100, 101), IsByHand = isByHand, IsSliding = isByHand && dice.Next(5) == 0 };
                    Online.Drive.Advance(ref car, input, model, roads, false);
                    Assert.IsTrue(roads.IsClear(car, model.HalfWidth, model.HalfLength), $"{id}, pas {i}");
                    if (roads.ExitAt(car.X, car.Y) != null) car = roads.ParkNear(Online.StreetMap.Of(id).Spawn);
                }
            }
        }

        [Test]
        public void GameDriver_ReachesItsClient_InEveryCommune()
        {
            CarModel model = CarModel.All[0];
            foreach (Commune commune in Abidjan.City.Communes)
            {
                Online.Roads roads = Online.Roads.Of(commune.Id);
                foreach (Online.RoadExit exit in roads.Exits)
                {
                    MapPoint place = Online.StreetMap.Of(commune.Id).Spawn;
                    Online.CarState car = roads.ArriveFrom(exit.To, 0f);
                    var pilot = new Online.Pilot(roads.Route(car.Place, place));
                    int steps = 0;
                    // Deux minutes au plus, à vingt pas par seconde.
                    while (!pilot.IsDone(car) && steps++ < 2400) pilot.Advance(ref car, model, roads, 100000 + steps * Online.Drive.StepMilliseconds, false);
                    Assert.Less(steps, 2400, $"{commune.Id}, depuis {exit.To}");
                    Assert.Less(Online.StreetMap.Distance(car.Place, roads.ParkNear(place).Place), 6f, $"{commune.Id}, depuis {exit.To}");
                }
            }
        }

        [Test]
        public void WideVan_NeverStandsAcrossAPost()
        {
            // À Adjamé, un étal d'un mètre de large : un gbaka se glissait par-dessus et y restait coincé.
            CarModel van = CarModel.Find("gbaka");
            Online.Roads roads = Online.Roads.Of("adjame");
            for (float x = 49f; x <= 51f; x += 0.05f)
                Assert.IsFalse(roads.IsClear(new Online.CarState { X = x, Y = 4f, Heading = 180f }, van.HalfWidth, van.HalfLength), $"x = {x}");
        }

        [Test]
        public void AutoDrive_CrossesEveryCommune_ToEveryExit() => CrossEveryCommune(CarModel.Find("desire"), CarModel.Find("cryptonne"), CarModel.Find("gbaka"));

        static void CrossEveryCommune(params CarModel[] models)
        {
            var stuck = new List<string>();
            foreach (Commune commune in Abidjan.City.Communes)
            {
                Online.Roads roads = Online.Roads.Of(commune.Id);
                foreach (CarModel model in models)
                    foreach (Online.RoadExit exit in roads.Exits)
                    {
                        Online.CarState car = roads.ParkNear(Online.StreetMap.Of(commune.Id).Spawn, model);
                        MapPoint[] way = roads.RouteOut(car.Place, roads.ExitTo(exit.To, car.Place));
                        var pilot = new Online.Pilot(roads.KeepRight(way, model, true));
                        long now = 100000;
                        int steps = 0;
                        bool isCreeping = false;
                        // Quatre minutes au plus, à vingt pas par seconde, avec les feux.
                        while (roads.ExitAt(car.X, car.Y) == null && steps++ < 4800)
                        {
                            now += Online.Drive.StepMilliseconds;
                            Online.CarState before = car;
                            float room = Online.Crossing.RoomBefore(commune.Id, car, model, now);
                            Online.Drive.Advance(ref car, pilot.Next(car, model, roads, now, false, room), model, roads, false);
                            Assert.IsFalse(Online.Crossing.IsRunningRed(commune.Id, before, car, model, now, ref isCreeping), $"{commune.Id}, vers {exit.To}, {model.Name} : feu grillé");
                        }
                        Online.RoadExit reached = roads.ExitAt(car.X, car.Y);
                        if (steps >= 4800 || reached.To != exit.To) stuck.Add($"{commune.Id} vers {exit.To}, {model.Name}, en {car.X:0.0} ; {car.Y:0.0} cap {car.Heading:0}");
                    }
            }
            Assert.IsEmpty(stuck, string.Join("\n", stuck));
        }

        [Test]
        public void Lights_NeverLetBothRoadsGo()
        {
            int count = 0;
            foreach (Commune commune in Abidjan.City.Communes)
                foreach (Online.Crossing crossing in Online.Crossing.Of(commune.Id))
                {
                    count++;
                    for (long now = 0; now < 60000; now += 250)
                        Assert.IsTrue(crossing.LightFor(true, now) == Online.LightColor.Red ^ crossing.LightFor(false, now) == Online.LightColor.Red, commune.Id);
                }
            Assert.Greater(count, 10);
        }

        [Test]
        public void Cars_KeepTheirDistance()
        {
            CarModel model = CarModel.Find("desire");
            var mine = new Online.CarState { X = 10f, Y = 10f, Heading = 90f, Speed = 8f };
            var ahead = new Online.CarState { X = 20f, Y = 10.3f, Heading = 85f };
            float room = Online.Drive.RoomBehind(mine, model, ahead, model);
            Assert.Greater(room, 3f);
            Assert.Less(room, 10f);
            Assert.Less(Online.Pilot.SafeSpeed(room), 8f);
            Assert.IsTrue(float.IsPositiveInfinity(Online.Drive.RoomBehind(mine, model, new Online.CarState { X = 20f, Y = 13f, Heading = 90f }, model)), "dans l'autre voie");
            Assert.IsTrue(float.IsPositiveInfinity(Online.Drive.RoomBehind(mine, model, new Online.CarState { X = 20f, Y = 10f, Heading = 270f }, model)), "en face");
            Assert.IsTrue(float.IsPositiveInfinity(Online.Drive.RoomBehind(ahead, model, mine, model)), "derrière");
        }

        [Test]
        public void Toll_IsOnlyOnTheBridge()
        {
            Assert.AreEqual(Online.Roads.TollPrice, Online.Roads.Toll("cocody", "marcory"));
            Assert.AreEqual(Online.Roads.TollPrice, Online.Roads.Toll("marcory", "cocody"));
            Assert.AreEqual(0, Online.Roads.Toll("yopougon", "abobo"));
            Assert.AreEqual(Fares.UriGo(1, 12f, false) + Online.Roads.TollPrice, Fares.UriGo(1, 12f, false, Online.Roads.TollPrice));
        }

        // ---------------------------------------------------------------- Commerces

        static World Boss(int onWave = 400000000)
        {
            World world = Rich(onWave, Education.Bac);
            world.Tick(1f);
            return world;
        }

        static Business Owned(World world, string kind, string commune)
        {
            Assert.IsTrue(world.Businesses.Buy(BusinessKind.Find(kind), Abidjan.City.Find(commune)), kind);
            return world.Businesses.Find(kind);
        }

        static void NextDay(World world, int days = 1, bool isOnline = false) => world.AdvanceTo(world.Clock.TotalMinutes + days * GameClock.MinutesPerDay, isOnline);

        [Test]
        public void Businesses_OpenAtFiveMillion_OnceAGiftIsSettled()
        {
            World world = Rich(4000000);
            world.Wave.Receive(3000000, "ami", "Awa");
            world.Tick(1f);
            Assert.IsFalse(world.Businesses.IsOpen, "envoi encore annulable");
            Assert.IsNotNull(world.Businesses.WhyCannotBuy(BusinessKind.All[0]));
            Assert.AreEqual(4000000, World.Load(Abidjan.City, world.Save(), 1).Wave.SettledBalance, "gardé dans la sauvegarde");
            Assert.IsTrue(world.Wave.GiveBack(3000000, "Awa"));
            world.Tick(1f);
            Assert.IsFalse(world.Businesses.IsOpen, "envoi annulé");
            world.Wave.Receive(3000000, "ami", "Awa");
            NextDay(world);
            world.Tick(1f);
            Assert.IsTrue(world.Businesses.IsOpen, "l'argent reçu est à lui");
            Assert.IsTrue(world.Wave.TryPay(world.Wave.Balance, "tout"));
            Assert.IsTrue(World.Load(Abidjan.City, world.Save(), 1).Businesses.IsOpen, "ouvert pour toujours");
        }

        [Test]
        public void Businesses_PayWhatTheirTableSays()
        {
            foreach (BusinessKind kind in BusinessKind.All)
            {
                Assert.AreEqual(3, kind.Options.Length, kind.Id);
                Assert.AreEqual(kind.Monthly, kind.Takings - kind.Stock - kind.Wages - kind.Taxes, kind.Id);
                foreach (string commune in kind.BestCommunes) Assert.IsNotNull(Abidjan.City.Find(commune), commune);
                World world = Boss();
                // Une commune de standing moyen, hors de ses préférées, avec la formule du milieu.
                string place = Array.IndexOf(kind.BestCommunes, "koumassi") < 0 ? "koumassi" : "treichville";
                Business business = Owned(world, kind.Id, place);
                if (!kind.HasAsset(world)) Assert.AreEqual(kind.Monthly, business.MonthlyProfit(world), 1.0, kind.Id);
                const int months = 12;
                for (int day = 0; day < months * GameClock.DaysPerMonth; day++)
                {
                    business.visitDay = world.Clock.Day;
                    business.stock = 5;
                    NextDay(world);
                }
                double expected = business.MonthlyProfit(world) * months;
                Assert.AreEqual(expected, business.totalProfit, expected * (kind.Swing > 1f ? 0.25 : 0.05), kind.Id);
                Assert.AreEqual(business.totalProfit + (long)business.StockPrice * months * GameClock.DaysPerMonth, business.till, 1.0, kind.Id);
            }
        }

        [Test]
        public void Business_ClosesWithoutItsBoss_AndLosesNothing()
        {
            World world = Boss();
            Business business = Owned(world, "lavage", "yopougon");
            Assert.AreEqual(Business.StockGiven, business.stock);
            Assert.IsTrue(world.Businesses.Restock(business, Business.StockLimit));
            Assert.IsFalse(world.Businesses.Restock(business, Business.StockLimit), "déjà pleine");
            NextDay(world, Business.AloneDays + 16);
            Assert.AreEqual(Business.StockLimit - Business.AloneDays, business.stock, "un jour réel sans patron, puis fermé");
            int till = business.till, before = world.Wave.Balance;
            Assert.Greater(till, 0);
            Assert.IsTrue(world.Businesses.Collect(business));
            Assert.AreEqual(before + till, world.Wave.Balance);
            Assert.AreEqual(0, business.till);

            world.Businesses.SetManager(business, true);
            NextDay(world, Business.StockLimit - Business.AloneDays + 4);
            Assert.AreEqual(0, business.stock, "le gérant tient jusqu'au bout de la réserve");
            Assert.IsNotNull(business.WhyClosed(world.Clock.Day));
            Business copy = World.Load(Abidjan.City, world.Save(), 1).Businesses.Find("lavage");
            Assert.AreEqual(business.till, copy.till);
        }

        [Test]
        public void Business_RefusesWhatItMust()
        {
            World world = Boss(75000000);
            Businesses all = world.Businesses;
            Commune yopougon = Abidjan.City.Find("yopougon");
            Assert.IsFalse(all.Buy(BusinessKind.Find("batiment"), yopougon), "trop cher");
            Business wash = Owned(world, "lavage", "yopougon");
            Assert.IsFalse(all.Buy(BusinessKind.Find("lavage"), yopougon), "un seul de chaque");
            Owned(world, "coiffure", "treichville");
            Owned(world, "maquis", "yopougon");
            Assert.IsFalse(all.Buy(BusinessKind.Find("ferme"), yopougon), "trois au plus");
            Assert.IsFalse(all.Choose(wash, 9));
            Assert.IsTrue(all.Choose(wash, 0));
            Assert.IsFalse(all.Choose(wash, 1), "une fois par jour");

            Assert.IsFalse(all.Upgrade(wash), "un objectif d'abord");
            wash.totalProfit = Math.Max(wash.totalProfit, wash.GrowthGoal);
            Assert.IsTrue(all.Upgrade(wash));
            Assert.AreEqual(1.5f, wash.Size);
            Assert.AreEqual((int)(4500000 * 1.6 * 0.7), wash.ResaleValue, 1);
            Assert.IsTrue(world.Wave.TryPay(world.Wave.Balance, "tout"));
            Assert.IsFalse(all.Upgrade(wash));
            Assert.IsFalse(all.Restock(wash, 14));
            wash.till = -1000;
            Assert.IsFalse(all.Collect(wash), "la perte se paie");
            wash.till = 500;
            Assert.IsTrue(all.Sell(wash));
            Assert.AreEqual(wash.ResaleValue + 500, world.Wave.Balance);
            Assert.IsFalse(all.Sell(wash), "déjà vendu");
            Assert.AreEqual(2, all.Owned.Count);

            world.Law.Arrest("test");
            Assert.IsNotNull(all.WhyCannotBuy(BusinessKind.Find("lavage")), "pas en prison ni avec un casier");
        }

        [Test]
        public void Business_TroubleCostsLessWithTheRightSkill_AndPasses()
        {
            World world = Boss();
            Business business = Owned(world, "gbakas", "adjame");
            business.trouble = 1;
            business.troubleDay = world.Clock.Day;
            int full = business.FixPrice(world);
            PassExam(world);
            Assert.AreEqual(full / 2, business.FixPrice(world), 1);
            NextDay(world, 3);
            Assert.IsNull(business.Trouble, "il passe tout seul après trois jours");
            business.trouble = 2;
            int before = world.Wave.Balance, price = business.FixPrice(world);
            Assert.IsTrue(world.Businesses.Fix(business));
            Assert.AreEqual(before - price, world.Wave.Balance);
            Assert.IsFalse(world.Businesses.Fix(business), "un double appui ne paie qu'une fois");
        }

        // ---------------------------------------------------------------- Hôpital

        /// <summary>Dehors et le ventre vide : personne ne mange à sa place.</summary>
        static World Starving(World world)
        {
            world.SetOutside(true);
            world.Player.Needs[NeedType.Hunger] = 0f;
            return world;
        }

        static void Pass(World world, double minutes, bool isOnline = true) => world.AdvanceTo(world.Clock.TotalMinutes + minutes, isOnline);

        [Test]
        public void Hunger_LeadsToHospital_AfterTwelveHoursAndThreeWarnings()
        {
            World world = Starving(NewWorld());
            var notices = new List<string>();
            world.Message += notices.Add;
            int Warnings() => notices.FindAll(text => text.Contains("hôpital dans") || text.Contains("évanouir")).Count;
            foreach (NeedType need in new[] { NeedType.Energy, NeedType.Hygiene, NeedType.Social }) world.Player.Needs[need] = 10f;
            Pass(world, 1);
            Assert.AreEqual(1, Warnings());
            Pass(world, 6 * 60);
            Assert.AreEqual(2, Warnings());
            Pass(world, 4 * 60);
            Assert.AreEqual(3, Warnings());
            Pass(world, 58);
            Assert.IsTrue(world.Hospital.IsStarving);
            Assert.IsFalse(world.Hospital.IsWakingUp);
            Pass(world, 65);
            Assert.IsTrue(world.Hospital.IsWakingUp);
            Assert.IsFalse(world.Hospital.IsStarving);
            Assert.AreEqual(3, Warnings());
            Assert.Greater(world.Player.Needs[NeedType.Hunger], 55f);
            Assert.Greater(world.Player.Needs[NeedType.Energy], 35f);
            Assert.IsTrue(world.HasHome);
            Assert.IsTrue(world.Hospital.TakePatient());
            Assert.IsFalse(world.Hospital.TakePatient(), "une seule fois");
        }

        [Test]
        public void Hunger_DoesNotCountOffline_InPrison_AtWork_NorAfterAMeal()
        {
            World world = Starving(NewWorld());
            Pass(world, 60);
            float left = world.Hospital.MinutesLeft;
            Pass(world, 20 * 60, false);
            Assert.AreEqual(left, world.Hospital.MinutesLeft, "hors connexion, rien n'avance");
            Pass(world, 60);
            Assert.Less(world.Hospital.MinutesLeft, left);

            Dish.Find("garba").ApplyTo(world.Player.Needs);
            Pass(world, 1);
            Assert.AreEqual(Hospital.FatalMinutes, world.Hospital.MinutesLeft, "manger remet à zéro");

            Starving(world);
            Pass(world, 11 * 60);
            world.Law.Arrest("test");
            world.Player.Needs[NeedType.Hunger] = 0f;
            Pass(world, 3 * 60);
            Assert.IsTrue(world.Law.IsJailed);
            Assert.IsFalse(world.Hospital.IsWakingUp, "nourri en prison");

            World worker = NewWorld();
            worker.Do(Activity.Find("bassam"));
            Pass(worker, 10);
            Assert.AreEqual(SimState.Away, worker.Player.State);
            worker.Player.Needs[NeedType.Hunger] = 0f;
            Pass(worker, 60);
            Assert.IsFalse(worker.Hospital.IsStarving, "en sortie, on se dépanne");
        }

        [Test]
        public void Hospital_TakesWhatThePlayerHas_AndNoMore()
        {
            World rich = WithPhone(700000);
            Assert.IsTrue(rich.Wave.Deposit(100000));
            Starving(rich);
            int funds = rich.Funds;
            Pass(rich, 12 * 60);
            Assert.AreEqual(funds - Hospital.Bill, rich.Funds);
            Assert.AreEqual(0, rich.Wave.Balance, "La Vague d'abord");
            Assert.AreEqual(Hospital.Bill, rich.Hospital.Paid);
            Assert.AreEqual(0, rich.Hospital.Debt);

            World modest = NewWorld(300000);
            int cash = modest.Money;
            Pass(Starving(modest), 12 * 60);
            Assert.AreEqual(0, modest.Money);
            Assert.AreEqual(cash, modest.Hospital.Paid);
            Assert.AreEqual(Hospital.Bill - cash, modest.Hospital.Debt);
            Assert.AreEqual(0, modest.Debt, "rien dans les factures en retard");

            World broke = Homeless(0);
            Pass(Starving(broke), 12 * 60);
            Assert.AreEqual(0, broke.Hospital.Paid);
            Pass(Starving(broke), 12 * 60);
            Assert.AreEqual(2 * Hospital.Bill, broke.Hospital.Debt, "la dette s'ajoute");
        }

        /// <summary>Passe la prochaine fin de mois en ligne.</summary>
        static void CloseMonth(World world)
        {
            double month = GameClock.DaysPerMonth * GameClock.MinutesPerDay, now = world.Clock.TotalMinutes;
            world.AdvanceTo((Math.Floor(now / month) + 1) * month - 5, false);
            Pass(world, 10);
        }

        [Test]
        public void HospitalDebt_IsRepaidEachMonth_AndNeverEvicts()
        {
            World world = Homeless(0);
            world.StayWithFamily();
            Pass(Starving(world), 12 * 60);
            for (int month = 0; month < 3; month++)
            {
                world.TrySpend(world.Money);
                CloseMonth(world);
            }
            Assert.AreEqual(Hospital.Bill, world.Hospital.Debt, "ni prélèvement ni pénalité sans argent");
            Assert.AreEqual(0, world.Debt);
            Assert.AreEqual(0, world.UnpaidMonths);
            Assert.IsTrue(world.HasHome);

            Assert.IsFalse(world.Hospital.PayAll(), "pas de quoi tout payer");
            world.Earn(400000);
            CloseMonth(world);
            Assert.AreEqual(Hospital.Bill - Hospital.MonthlyPayment, world.Hospital.Debt);
            int before = world.Funds, debt = world.Hospital.Debt;
            Assert.IsTrue(world.Hospital.PayAll());
            Assert.IsFalse(world.Hospital.PayAll(), "un double appui ne paie qu'une fois");
            Assert.AreEqual(before - debt, world.Funds);
        }

        [Test]
        public void Hospital_SurvivesASave_AndTheTripToThePhone()
        {
            World world = Homeless(0);
            Pass(Starving(world), 12 * 60);
            Pass(Starving(world), 90);
            World copy = World.Load(Abidjan.City, world.Save(), 1);
            byte[] data = new PacketWriter(ServerMessage.Life).AddLife(world.Save()).ToArray();
            var packet = new PacketReader(data, data.Length);
            packet.Byte();
            World shown = Homeless(0);
            shown.ShowLife(packet.Life());
            foreach (World other in new[] { copy, shown })
            {
                Assert.IsTrue(other.Hospital.IsWakingUp);
                Assert.AreEqual(Hospital.Bill, other.Hospital.Debt);
                Assert.AreEqual(0, other.Hospital.Paid);
                Assert.AreEqual(world.Hospital.MinutesLeft, other.Hospital.MinutesLeft);
            }
            copy.Hospital.Leave();
            Assert.IsFalse(World.Load(Abidjan.City, copy.Save(), 1).Hospital.IsWakingUp);
        }

        // ---------------------------------------------------------------- Caractère et émotions

        /// <summary>Un personnage qui a choisi ses trois traits, bien installé et comblé.</summary>
        static World WithTraits(string ids)
        {
            World world = NewWorld();
            Assert.IsTrue(world.ChooseTraits(ids));
            foreach (NeedType need in Enum.GetValues(typeof(NeedType))) world.Player.Needs[need] = 90f;
            return world;
        }

        [Test]
        public void Traits_AreThree_GoTogether_AndAreChosenOnce()
        {
            World world = NewWorld();
            Assert.IsFalse(world.Traits.AreChosen);
            Assert.IsFalse(world.ChooseTraits("drole,tetu"), "il en faut trois");
            Assert.IsFalse(world.ChooseTraits("drole,drole,tetu"), "trois différents");
            Assert.IsFalse(world.ChooseTraits("drole,zen,nerveux"), "deux contraires");
            Assert.IsFalse(world.ChooseTraits("drole,tetu,inconnu"));
            Assert.IsFalse(world.ChooseTraits(""));
            Assert.IsTrue(world.ChooseTraits("drole,tetu,melomane"));
            Assert.IsTrue(world.Traits.Has("tetu"));
            Assert.IsFalse(world.ChooseTraits("zen,sociable,sportif"), "on ne change pas de caractère");
            Assert.IsFalse(world.Traits.Has("zen"));
        }

        [Test]
        public void EveryTrait_HasAHabitAndAnIcon()
        {
            var seen = new List<string>();
            foreach (Trait trait in Trait.All)
            {
                Assert.IsFalse(seen.Contains(trait.Id), trait.Id);
                seen.Add(trait.Id);
                Assert.IsTrue(trait.Habit.IsHabit && !trait.Habit.Outside && trait.Habit.Cost == 0, trait.Id);
                Assert.AreSame(trait.Habit, Activity.Find(trait.Habit.Id), "le téléphone doit pouvoir la montrer");
                Assert.IsNotNull(trait.Icon);
                foreach (string id in trait.Likes) Assert.IsNotNull(FurnitureCatalog.Get(id));
                Assert.IsFalse(trait.IsOpposite(trait));
            }
            foreach (Activity activity in Activity.All) Assert.IsFalse(activity.IsHabit, "une habitude ne se commande pas");
            foreach (Emotion emotion in Emotion.All)
            {
                Assert.AreEqual(emotion.While == null, emotion.Minutes > 0, emotion.Id);
                Assert.AreNotEqual(0, emotion.Points, emotion.Id);
            }
        }

        [Test]
        public void Emotions_ChangeTheMood_ThenFade()
        {
            World world = WithTraits("drole,tetu,bricoleur");
            float before = world.Player.Mood;
            world.Report("augmentation");
            Assert.AreEqual("promu", world.Feelings.Now[0].Emotion.Id);
            Assert.Greater(world.Player.Mood, before);
            float left = world.Feelings.Now[0].Left;
            world.Tick(60f);
            Assert.AreEqual(left - 60f, world.Feelings.Now.Find(f => f.Emotion.Id == "promu").Left, 1f);
            for (int hour = 0; hour < 9; hour++) world.Tick(60f);
            Assert.IsFalse(world.Feelings.Now.Exists(f => f.Emotion.Id == "promu"), "elle finit par passer");
        }

        [Test]
        public void Emotions_WaitForThePlayer()
        {
            World world = WithTraits("optimiste,tetu,bricoleur");
            world.Report("augmentation");
            float left = world.Feelings.Now[0].Left;
            Assert.AreEqual(Emotion.Find("promu").Minutes * 1.5f, left, 0.01f, "un optimiste en profite plus longtemps");
            world.AdvanceTo(world.Clock.TotalMinutes + Day, false);
            Assert.AreEqual(0, world.Feelings.Now.Count);
            Assert.AreEqual(0f, world.Feelings.Points);
            world.AdvanceTo(world.Clock.TotalMinutes, true);
            Assert.AreEqual(left, world.Feelings.Now.Find(f => f.Emotion.Id == "promu").Left, 0.01f, "rien ne s'use en son absence");
        }

        [Test]
        public void Emotions_FollowTheTraits()
        {
            World clean = WithTraits("maniaque,tetu,bricoleur"), careless = WithTraits("neglige,tetu,bricoleur");
            foreach (World world in new[] { clean, careless }) world.Player.Needs[NeedType.Hygiene] = 20f;
            Assert.IsTrue(clean.Feelings.Now.Exists(f => f.Emotion.Id == "sale"));
            Assert.IsFalse(careless.Feelings.Now.Exists(f => f.Emotion.Id == "sale"), "ça ne le gêne pas");

            World calm = WithTraits("zen,tetu,bricoleur"), edgy = WithTraits("nerveux,tetu,bricoleur");
            foreach (World world in new[] { calm, edgy }) world.Law.Robbed(10000);
            Assert.AreEqual(-6f, calm.Feelings.Points, 0.01f);
            Assert.Less(edgy.Feelings.Points, -16f);

            World none = NewWorld();
            none.Law.Robbed(10000);
            Assert.AreEqual(0f, none.Feelings.Points, "pas d'émotion avant d'avoir choisi son caractère");
        }

        [Test]
        public void GoodMood_TeachesFaster_AndPaysMore()
        {
            World happy = WithTraits("drole,travailleur,cordon_bleu"), sad = WithTraits("drole,optimiste,zen"), stubborn = WithTraits("drole,tetu,zen");
            Assert.AreEqual(Spirit.High, happy.Feelings.Spirit);
            Assert.AreEqual(1.25f, happy.Feelings.LearningOf(Skill.Repair), 0.001f);
            Assert.AreEqual(1.25f * 1.5f, happy.Feelings.LearningOf(Skill.Cooking), 0.001f, "un cordon-bleu apprend plus vite en cuisine");
            Assert.AreEqual(15, happy.Feelings.WorkBonus);
            foreach (World world in new[] { sad, stubborn })
                foreach (NeedType need in Enum.GetValues(typeof(NeedType))) world.Player.Needs[need] = 22f;
            Assert.AreEqual(Spirit.Low, sad.Feelings.Spirit);
            Assert.AreEqual(0.75f, sad.Feelings.LearningOf(Skill.Repair), 0.001f);
            Assert.AreEqual(1f, stubborn.Feelings.LearningOf(Skill.Repair), 0.001f, "un têtu ne se laisse pas ralentir");
            Assert.AreEqual(1f, NewWorld().Feelings.LearningOf(Skill.Repair));
        }

        [Test]
        public void Character_ActsOnItsTraits_OnlyWhenFree()
        {
            World free = WithTraits("melomane,zen,sportif"), held = WithTraits("melomane,zen,sportif");
            held.SetFree(false);
            Assert.IsTrue(HasHabit(free), "il se laisse aller à ses habitudes");
            Assert.IsFalse(HasHabit(held), "il attend ce qu'on lui demande");

            bool HasHabit(World world)
            {
                for (int i = 0; i < 180; i++)
                {
                    world.Tick(1f);
                    if (world.Player.Current?.Activity != null && world.Player.Current.Activity.IsHabit) return true;
                }
                return false;
            }
        }

        [Test]
        public void Character_SurvivesASave()
        {
            World world = WithTraits("melomane,zen,sportif");
            world.Report("diplome");
            world.SetFree(false);
            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.IsTrue(copy.Traits.AreChosen && copy.Traits.Has("zen"));
            Assert.IsFalse(copy.IsFree);
            Assert.AreEqual("diplome", copy.Feelings.Now[0].Emotion.Id);
            Assert.AreEqual(world.Feelings.Points, copy.Feelings.Points, 0.01f);

            var old = new SaveData { cityId = Abidjan.City.Id, playerName = "Awa" };
            Assert.IsFalse(World.Load(Abidjan.City, old, 1).Traits.AreChosen, "un ancien personnage choisira à sa connexion");
        }

        // ---------------------------------------------------------------- Les voisins

        /// <summary>Chez soi, un dimanche, avec un téléphone et un voisin que l'on connaît déjà.</summary>
        static World Knowing(string neighbour, float friendship, string traits = "", int seed = 1, float hour = 10f)
        {
            World world = WithPhone();
            if (traits.Length > 0) Assert.IsTrue(world.ChooseTraits(traits));
            SaveData data = world.Save();
            // Un dimanche : personne n'est au travail.
            data.totalMinutes = 6 * Day + hour * 60;
            // Le saut jusqu'au dimanche ne doit pas faire tomber un imprévu, comme un vol, au milieu du test.
            data.nextEventAt = data.totalMinutes + Day;
            data.provisions = 4;
            SaveData.BondState state = data.bonds.Find(bond => bond.id == neighbour);
            state.friendship = friendship;
            state.hasMet = true;
            return World.Load(Abidjan.City, data, seed);
        }

        /// <summary>Le voisin invité est là, et les deux discutent.</summary>
        static World Hosting(string neighbour, float friendship, string traits = "", int seed = 1)
        {
            World world = Knowing(neighbour, friendship, traits, seed);
            Assert.IsTrue(world.Neighbours.Invite(world.Neighbours.Find(neighbour)));
            return world;
        }

        static void Tell(World world, string topic)
        {
            Assert.IsNull(world.Neighbours.WhyCannotSay(world.Neighbours.Present, Topic.Find(topic)), topic);
            Assert.IsTrue(world.Neighbours.Say(Topic.Find(topic)));
            for (int i = 0; i < 40 && !world.Neighbours.Present.HasSaid(Topic.Find(topic), world.Clock.Day); i++) world.Tick(0.5f);
            Assert.IsTrue(world.Neighbours.Present.HasSaid(Topic.Find(topic), world.Clock.Day), topic);
        }

        [Test]
        public void EightNeighbours_HaveAJobACharacterAndNews()
        {
            Assert.AreEqual(8, Neighbour.All.Count);
            var names = new List<string>();
            foreach (Neighbour neighbour in Neighbour.All)
            {
                Assert.IsFalse(names.Contains(neighbour.Name), neighbour.Name);
                names.Add(neighbour.Name);
                Assert.IsNotNull(neighbour.Trade);
                Assert.Greater(neighbour.News.Length, 0);
                Assert.AreEqual(Trait.PerPerson, neighbour.Traits.Count);
                foreach (Trait trait in neighbour.Traits)
                {
                    Assert.IsNotNull(trait, neighbour.Name);
                    foreach (Trait other in neighbour.Traits) Assert.IsFalse(trait.IsOpposite(other), neighbour.Name);
                }
            }
            foreach (Topic topic in Topic.All)
            {
                Assert.IsNotNull(Emotion.Find(topic.Joy), topic.Id);
                if (topic.Talent != null) Assert.IsNotNull(Trait.Find(topic.Talent), topic.Id);
                foreach (string id in topic.Likes) Assert.IsNotNull(Trait.Find(id), id);
                foreach (string id in topic.Dislikes) Assert.IsNotNull(Trait.Find(id), id);
            }
        }

        [Test]
        public void SameJoke_DependsOnBothCharacters()
        {
            int amused = Laughs("aya", "drole,tetu,sportif"), polite = Laughs("yao", "drole,tetu,sportif"), clumsy = Laughs("yao", "optimiste,tetu,sportif");
            Assert.Greater(amused, polite, "Aya aime rire, pas Yao");
            Assert.Greater(polite, clumsy, "un personnage drôle s'y prend mieux");

            int Laughs(string neighbour, string traits)
            {
                int count = 0;
                for (int seed = 0; seed < 100; seed++)
                {
                    World world = Hosting(neighbour, 40f, traits, seed);
                    Tell(world, "blague");
                    if (world.Neighbours.Present.Memories.Count > 0 && world.Neighbours.Present.Memories[0].IsGood) count++;
                }
                return count;
            }
        }

        [Test]
        public void News_RevealTheCharacter_OnceADay()
        {
            World world = null;
            for (int seed = 0; seed < 20 && (world == null || world.Neighbours.Present.Known == 0); seed++)
            {
                world = Hosting("adjoua", 40f, "sociable,zen,sportif", seed);
                Tell(world, Topic.News);
            }
            Bond bond = world.Neighbours.Present;
            Assert.AreEqual(1, bond.Known);
            Assert.AreEqual("tu as pris de ses nouvelles", bond.Memories[0].Text);
            Assert.IsNotNull(world.Neighbours.WhyCannotSay(bond, Topic.Find(Topic.News)), "une fois par jour");
            Assert.IsNull(world.Neighbours.WhyCannotSay(bond, Topic.Find("blague")));
        }

        [Test]
        public void Meals_AndGifts_CostSomething()
        {
            World world = Hosting("drissa", 40f);
            Bond bond = world.Neighbours.Present;
            int meals = world.Provisions, money = world.Funds;
            Tell(world, "cadeau");
            Assert.AreEqual(money - Topic.Find("cadeau").Cost, world.Funds);
            Tell(world, "manger");
            Assert.AreEqual(meals - 2, world.Provisions);
            Assert.Greater(bond.Friendship, 40f);
        }

        [Test]
        public void Complaint_CanUpset_UntilTheApology()
        {
            World world = null;
            for (int seed = 0; seed < 30 && (world == null || !world.Neighbours.IsUpset(world.Neighbours.Present)); seed++)
            {
                world = Hosting("aya", 50f, "nerveux,tetu,sportif", seed);
                Tell(world, "plainte");
            }
            Bond bond = world.Neighbours.Present;
            Assert.IsTrue(world.Neighbours.IsUpset(bond));
            Assert.Less(bond.Friendship, 41f);
            Assert.AreEqual("tu lui as reproché le bruit", bond.Memories[0].Text);
            Assert.IsNotNull(world.Neighbours.WhyCannotSay(bond, Topic.Find("blague")));
            Assert.IsNotNull(world.Neighbours.WhyCannotInvite(bond));
            Assert.AreEqual(Topic.Sorry, world.Neighbours.CallTopic(bond).Id);
            Assert.AreEqual("Me réconcilier avec Aya", world.Wishes[0].Wish.Text, "la dispute lui reste en tête");

            World later = World.Load(Abidjan.City, world.Save(), 1);
            Live(later, 4 * Day);
            Assert.IsFalse(later.Neighbours.IsUpset(later.Neighbours.Find("aya")), "ça finit par passer");

            bool isForgiven = false;
            for (int seed = 0; seed < 30 && !isForgiven; seed++)
            {
                World copy = World.Load(Abidjan.City, world.Save(), seed);
                Bond aya = copy.Neighbours.Find("aya");
                copy.Neighbours.Call(aya);
                isForgiven = !copy.Neighbours.IsUpset(aya);
                if (isForgiven) Assert.IsNull(copy.Neighbours.WhyCannotSay(aya, Topic.Find("blague")));
            }
            Assert.IsTrue(isForgiven, "on peut s'excuser par téléphone");
        }

        [Test]
        public void Invitation_NeedsAnAcquaintance_AndADecentHour()
        {
            World world = Knowing("koffi", 5f);
            Assert.IsNotNull(world.Neighbours.WhyCannotInvite(world.Neighbours.Find("koffi")), "vous vous connaissez à peine");
            Assert.IsNotNull(world.Neighbours.WhyCannotCall(world.Neighbours.Find("yao")), "jamais rencontré");
            world = Knowing("koffi", 40f, hour: 23f);
            Assert.IsFalse(world.Neighbours.Invite(world.Neighbours.Find("koffi")), "il dort");

            world = Hosting("koffi", 40f);
            Assert.AreEqual("Koffi", world.Guest.Name);
            Assert.IsNotNull(world.Neighbours.WhyCannotInvite(world.Neighbours.Find("koffi")));
            for (int i = 0; i < 155; i++) world.Tick(1f);
            Assert.IsNull(world.Guest, "il repart");
            Assert.IsFalse(world.Neighbours.Invite(world.Neighbours.Find("koffi")), "une fois par jour");
        }

        [Test]
        public void Maquis_WithANeighbour_IsRemembered()
        {
            World world = Knowing("moussa", 20f, hour: 18f);
            Assert.IsNotNull(world.Neighbours.WhyCannotMeet(world.Neighbours.Find("moussa")), "pas encore assez proches");
            world = Knowing("moussa", 50f, "melomane,zen,sociable", 3, 18f);
            Bond bond = world.Neighbours.Find("moussa");
            Assert.IsTrue(world.Neighbours.Meet(bond), world.Neighbours.WhyCannotMeet(bond));
            for (int i = 0; i < 60 && world.Player.State != SimState.Away; i++) world.Tick(1f);
            Assert.AreEqual(SimState.Away, world.Player.State);
            world = World.Load(Abidjan.City, world.Save(), 3);
            bond = world.Neighbours.Find("moussa");
            for (int i = 0; i < 300 && !bond.HasSaid(Topic.Find(Topic.Outing), world.Clock.Day); i++) world.Tick(1f);
            Assert.Greater(bond.Friendship, 50f, "même après une reconnexion");
        }

        [Test]
        public void Neighbours_SurviveASave_AndInheritTheOldGauge()
        {
            World world = Hosting("clarisse", 62f);
            Tell(world, "cadeau");
            Bond bond = world.Neighbours.Present, copy = World.Load(Abidjan.City, world.Save(), 1).Neighbours.Find("clarisse");
            Assert.AreEqual(bond.Friendship, copy.Friendship, 0.01f);
            Assert.AreEqual(BondLevel.Friend, copy.Level);
            Assert.AreEqual("Amie", copy.LevelLabel);
            Assert.AreEqual(bond.Memories.Count, copy.Memories.Count);
            Assert.IsTrue(copy.HasSaid(Topic.Find("cadeau"), world.Clock.Day));

            var old = new SaveData { cityId = Abidjan.City.Id, playerName = "Awa", friendship = 80f };
            foreach (Bond each in World.Load(Abidjan.City, old, 1).Neighbours.All) Assert.AreEqual(40f, each.Friendship);
        }

        // ---------------------------------------------------------------- Le quartier

        /// <summary>Une partie où l'on connaît déjà tout le monde, retouchée avant d'être reprise.</summary>
        static World InQuarter(double minutes, Action<SaveData> change = null, int seed = 1)
        {
            SaveData data = WithPhone().Save();
            data.totalMinutes = minutes;
            foreach (SaveData.BondState bond in data.bonds)
            {
                bond.hasMet = true;
                bond.friendship = 40f;
            }
            change?.Invoke(data);
            return World.Load(Abidjan.City, data, seed);
        }

        [Test]
        public void Trades_StartWithTheNeighbours()
        {
            var world = NewWorld();
            foreach (Neighbour neighbour in Neighbour.All) Assert.AreEqual(neighbour.Trade, world.Quarter.TradeOf(neighbour).NameFor(neighbour.IsWoman));
            foreach (Trade trade in Trade.All)
            {
                Assert.Greater(trade.News.Length, 0, trade.Name);
                Assert.Greater(trade.Until, trade.From, trade.Name);
                foreach (string trait in trade.Suits) Assert.IsNotNull(Trait.Find(trait), trait);
            }
            foreach (string id in new[] { LifeEvents.Wedding, LifeEvents.Dispute }) Assert.IsNotNull(LifeEvents.Find(id));
        }

        [Test]
        public void Neighbours_HaveTheirOwnDays()
        {
            World monday = InQuarter(10 * 60);
            Assert.AreEqual(Spot.Market, monday.Quarter.WhereIs(Neighbour.Find("adjoua")), "elle y travaille");
            Assert.AreEqual(Spot.Work, monday.Quarter.WhereIs(Neighbour.Find("koffi")));
            Assert.IsNotNull(monday.Neighbours.WhyCannotInvite(monday.Neighbours.Find("koffi")), "il travaille");
            Assert.IsTrue(InQuarter(3 * 60).Quarter.IsAsleep(Neighbour.Find("koffi")));
            Assert.AreEqual(Spot.Home, InQuarter(6 * Day + 14 * 60).Quarter.WhereIs(Neighbour.Find("koffi")), "le dimanche, il se repose");
            int outings = 0;
            for (int day = 0; day < 14; day++)
            {
                World evening = InQuarter(day * Day + 20 * 60);
                if (evening.Quarter.WhereIs(Neighbour.Find("moussa")) == Spot.Maquis) outings++;
                Assert.AreNotEqual(Spot.Maquis, evening.Quarter.WhereIs(Neighbour.Find("yao")), "Yao est solitaire");
            }
            Assert.That(outings, Is.InRange(4, 10));
        }

        [Test]
        public void Quarter_LivesByItself()
        {
            var seen = new List<NewsKind>();
            for (int seed = 0; seed < 4; seed++)
            {
                World world = InQuarter(8 * 60, null, seed);
                for (int day = 0; day < 60; day++)
                {
                    int today = world.Clock.Day;
                    Live(world, Day);
                    int count = 0;
                    foreach (QuarterNews news in world.Quarter.News)
                    {
                        if (!seen.Contains(news.Kind)) seen.Add(news.Kind);
                        if (news.Day == today + 1) count++;
                        Assert.Greater(news.Text.Length, 10);
                    }
                    Assert.LessOrEqual(count, 3, "pas un feuilleton par heure");
                }
                Assert.LessOrEqual(world.Quarter.News.Count, Quarter.MaxNews);
                var trades = new List<Trade>();
                int married = 0;
                foreach (Neighbour neighbour in Neighbour.All)
                {
                    Assert.IsFalse(trades.Contains(world.Quarter.TradeOf(neighbour)), "chacun son métier");
                    trades.Add(world.Quarter.TradeOf(neighbour));
                    Neighbour spouse = world.Quarter.SpouseOf(neighbour);
                    if (spouse == null) continue;
                    married++;
                    Assert.AreEqual(neighbour, world.Quarter.SpouseOf(spouse));
                }
                Assert.LessOrEqual(married, 2 * Quarter.MaxCouples);
            }
            // L'histoire du joueur ne s'écrit jamais toute seule (voir LoveTests).
            foreach (NewsKind kind in Enum.GetValues(typeof(NewsKind))) Assert.AreEqual(kind < NewsKind.Together, seen.Contains(kind), kind.ToString());
        }

        [Test]
        public void Neighbours_MarryBetweenAdultsOnly()
        {
            foreach (Neighbour neighbour in Neighbour.All) Assert.IsTrue(neighbour.IsAdult, neighbour.Name);
            Assert.Greater(CountCouples(), 0, "très proches, des adultes finissent par se marier");
            try
            {
                foreach (Neighbour neighbour in Neighbour.All) neighbour.IsAdult = false;
                Assert.AreEqual(0, CountCouples(), "jamais un enfant ni un adolescent");
                // Un seul mineur : lui reste seul, avec qui que ce soit.
                foreach (Neighbour neighbour in Neighbour.All) neighbour.IsAdult = neighbour.Id != "aya";
                CountCouples("aya");
            }
            finally
            {
                foreach (Neighbour neighbour in Neighbour.All) neighbour.IsAdult = true;
            }
        }

        /// <summary>Fiançailles et mariages en trente jours, quand tous les voisins sont au plus haut de leur amitié.</summary>
        static int CountCouples(string minor = null)
        {
            int couples = 0;
            for (int seed = 0; seed < 3; seed++)
            {
                World world = InQuarter(8 * 60, data =>
                {
                    for (int i = 0; i < data.quarter.ties.Length; i++) data.quarter.ties[i] = 100;
                }, seed);
                for (int day = 0; day < 30; day++)
                {
                    Live(world, Day);
                    foreach (QuarterNews news in world.Quarter.News)
                    {
                        if (news.Kind != NewsKind.Engaged && news.Kind != NewsKind.Married) continue;
                        couples++;
                        if (minor != null) Assert.IsFalse(news.Concerns(Neighbour.Find(minor)));
                    }
                }
            }
            return couples;
        }

        [Test]
        public void Quarter_WaitsForThePlayer()
        {
            World world = InQuarter(8 * 60);
            string message = "";
            world.Message += text => message += text;
            world.AdvanceTo(20 * Day, false);
            Assert.AreEqual(Quarter.MaxAway, world.Quarter.News.Count);
            Assert.AreEqual(Quarter.MaxAway, world.Quarter.Unread);
            World copy = World.Load(Abidjan.City, world.Save(), 1);
            copy.Message += text => message += text;
            copy.AdvanceTo(20 * Day + 10, true);
            StringAssert.Contains("Pendant ton absence", message);
            copy.Quarter.MarkRead();
            Assert.AreEqual(0, copy.Quarter.Unread);
        }

        [Test]
        public void NeighboursWedding_InvitesThePlayer()
        {
            World world = InQuarter(5 * Day + 9 * 60, data =>
            {
                data.quarter.groom = 0;
                data.quarter.bride = 1;
                data.quarter.weddingDay = 6;
            });
            Neighbour koffi = Neighbour.Find("koffi"), aya = Neighbour.Find("aya");
            for (int i = 0; i < 60 && world.PendingEvent == null; i++) world.Tick(1f);
            Assert.AreEqual(LifeEvents.Wedding, world.PendingEvent.Id);
            Assert.AreEqual("Le mariage de Koffi et Aya", world.Quarter.Fill(world.PendingEvent.Title));
            string message = "";
            world.Message += text => message += text;
            Assert.IsTrue(world.Answer(world.PendingEvent.Choices[0]));
            StringAssert.Contains("Koffi et Aya s'en souviendront", message);
            Assert.AreEqual(aya, world.Quarter.SpouseOf(koffi));
            Assert.AreEqual(52f, world.Neighbours.Find("aya").Friendship, 0.5f);
            Assert.AreEqual("Couturière, mariée à Koffi", World.Load(Abidjan.City, world.Save(), 1).Quarter.LabelOf(aya));
        }

        /// <summary>Koffi et Yao viennent de se fâcher, et Koffi le raconte au joueur.</summary>
        static World BetweenTwo(int seed = 1)
        {
            World world = InQuarter(6 * Day + 9 * 60, data =>
            {
                data.quarter.feuds.Add(new SaveData.FeudState { a = 0, b = 5, reason = 3 });
                data.quarter.askA = 0;
                data.quarter.askB = 5;
                data.quarter.askReason = 3;
                data.quarter.askDay = 7;
            }, seed);
            for (int i = 0; i < 60 && world.PendingEvent == null; i++) world.Tick(1f);
            Assert.AreEqual(LifeEvents.Dispute, world.PendingEvent.Id);
            return world;
        }

        [Test]
        public void NeighboursDispute_LetsThePlayerChoose()
        {
            Neighbour koffi = Neighbour.Find("koffi"), yao = Neighbour.Find("yao");
            World world = BetweenTwo();
            Assert.AreEqual(yao, world.Quarter.RivalOf(koffi));
            StringAssert.Contains("un coq qui chante", world.Quarter.Fill(world.PendingEvent.Text));
            Assert.IsTrue(world.Answer(world.PendingEvent.Choices[0]));
            Assert.IsNull(world.Quarter.RivalOf(koffi), "un repas réconcilie");
            Assert.Greater(world.Neighbours.Find("yao").Friendship, 45f);
            StringAssert.StartsWith("Grâce à toi", world.Quarter.News[0].Text);

            world = BetweenTwo();
            Assert.IsTrue(world.Answer(world.PendingEvent.Choices[3]));
            Assert.AreEqual(yao, world.Quarter.RivalOf(koffi), "prendre parti n'arrange rien");
            Assert.Greater(world.Neighbours.Find("koffi").Friendship, 45f);
            Assert.Less(world.Neighbours.Find("yao").Friendship, 35f);

            int calmed = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                world = BetweenTwo(seed);
                world.Answer(world.PendingEvent.Choices[2]);
                if (world.Quarter.RivalOf(koffi) == null) calmed++;
            }
            Assert.That(calmed, Is.InRange(8, 34));
        }

        [Test]
        public void Market_IsAPlaceToMeetNeighbours()
        {
            SaveData data = WithPhone().Save();
            data.totalMinutes = 9 * 60;
            World world = World.Load(Abidjan.City, data, 1);
            Assert.IsTrue(world.Do(Activity.Find("marche")));
            for (int i = 0; i < 200 && world.Provisions < 8; i++) world.Tick(1f);
            Bond adjoua = world.Neighbours.Find("adjoua");
            Assert.IsTrue(adjoua.HasMet, "elle y vend ses tomates");
            Assert.Greater(adjoua.Friendship, 2f);
        }

        // ---------------------------------------------------------------- Le rêve de vie

        static World Dreaming(string traits, string dream)
        {
            World world = NewWorld();
            Assert.IsTrue(world.ChooseTraits(traits));
            Assert.IsTrue(world.Dreams.Choose(dream), dream);
            return world;
        }

        [Test]
        public void Dreams_AreThree_AndFollowTheCharacter()
        {
            foreach (Dream dream in Dream.All) Assert.AreEqual(Dream.StepCount, dream.Steps.Length, dream.Id);
            foreach (Trait trait in Trait.All)
                Assert.IsTrue(new List<Dream>(Dream.All).Exists(dream => Array.IndexOf(dream.Suits, trait.Id) >= 0), trait.Id + " ne rêve de rien");

            World world = NewWorld();
            Assert.IsFalse(world.Dreams.Choose("quartier"), "sans caractère, pas de rêve");
            Assert.IsTrue(world.ChooseTraits("sociable,optimiste,drole"));
            List<Dream> proposed = world.Dreams.Proposals();
            Assert.AreEqual(Dreams.Choices, proposed.Count);
            Assert.AreEqual("quartier", proposed[0].Id);
            Assert.AreEqual("sociable", world.Dreams.ReasonFor(proposed[0]).Id);
            Assert.IsTrue(proposed[0].Theme != proposed[1].Theme && proposed[1].Theme != proposed[2].Theme && proposed[0].Theme != proposed[2].Theme, "trois envies différentes");
            foreach (Dream dream in Dream.All)
                if (!proposed.Contains(dream)) Assert.IsFalse(world.Dreams.Choose(dream.Id), "pas proposé");
            Assert.IsTrue(world.Dreams.Choose("quartier"));
            Assert.IsFalse(world.Dreams.Proposals().Contains(world.Dreams.Current));
        }

        [Test]
        public void Dream_ComesTrueInThreeSteps_ThenAnotherCalls()
        {
            World world = Dreaming("sportif,neglige,couche_tard", "terrain");
            string news = "";
            world.Message += text => news += text;
            for (int i = 0; i < 15; i++) world.Report("football");
            Assert.AreEqual(1, world.Dreams.StepsDone);
            Assert.AreEqual(Dreams.StepJoy, world.Dreams.Joy);
            StringAssert.Contains("Un pas vers ton rêve", news);
            world.Report("garba", 9);
            Assert.AreEqual(9, world.Dreams.DoneOf(1));
            world.Report("garba");
            world.Report("maquis", 5);
            int joy = world.Dreams.Joy;
            world.Tick(0.25f);
            Assert.IsNull(world.Dreams.Current);
            Assert.GreaterOrEqual(world.Dreams.Joy, joy + Dreams.DreamJoy);
            Assert.AreEqual("terrain", world.Dreams.Lived[0].Id);
            StringAssert.Contains("Rêve réalisé : La légende du maracana", news);
            Assert.AreEqual(Dreams.Choices, world.Dreams.Proposals().Count);
            Assert.IsFalse(world.Dreams.Proposals().Contains(Dream.Find("terrain")));
        }

        [Test]
        public void DreamSteps_AlreadyTrue_AreKeptButGiveNothing()
        {
            World world = NewWorld();
            Assert.IsTrue(world.ChooseTraits("tetu,solitaire,pessimiste"));
            SaveData data = world.Save();
            data.money = 1000000;
            world = World.Load(Abidjan.City, data, 1);
            Assert.IsTrue(world.Dreams.Choose("libre"));
            Assert.IsTrue(world.Dreams.IsStepDone(0));
            Assert.AreEqual(0, world.Dreams.Joy, "changer de rêve n'enrichit pas");
            Assert.IsTrue(world.BuyGas());
            world.Tick(0.25f);
            Assert.IsTrue(world.Dreams.IsStepDone(0), "un pas franchi le reste");

            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual("libre", copy.Dreams.Current.Id);
            Assert.AreEqual(1, copy.Dreams.StepsDone);
        }

        [Test]
        public void Dreams_NeverRunOut()
        {
            World world = NewWorld();
            Assert.IsTrue(world.ChooseTraits("zen,main_verte,sociable"));
            SaveData data = world.Save();
            foreach (Dream dream in Dream.All) data.dreamsLived.Add(dream.Id);
            world = World.Load(Abidjan.City, data, 1);
            Assert.AreEqual(Dreams.Choices, world.Dreams.Proposals().Count, "les plus anciens reviennent");
            Assert.IsTrue(world.Dreams.Choose(world.Dreams.Proposals()[0].Id));
        }

        [Test]
        public void Perks_CostJoy_AndLast()
        {
            World world = NewWorld();
            Assert.IsNotNull(world.Dreams.WhyCannotTake(Perk.Find("appetit")), "pas encore de bonheur");
            SaveData data = world.Save();
            data.joy = 400;
            World happy = World.Load(Abidjan.City, data, 1), plain = World.Load(Abidjan.City, data, 1);
            Assert.IsTrue(happy.Dreams.Take(Perk.Find("appetit")));
            Assert.IsFalse(happy.Dreams.Take(Perk.Find("appetit")), "une seule fois");
            Assert.AreEqual(250, happy.Dreams.Joy);
            var slow = new Needs(80f);
            var fast = new Needs(80f);
            slow.Decay(5f, happy);
            fast.Decay(5f, plain);
            Assert.AreEqual(72.5f, slow[NeedType.Hunger], 0.01f);
            Assert.AreEqual(70f, fast[NeedType.Hunger], 0.01f);
            Assert.AreEqual(fast[NeedType.Energy], slow[NeedType.Energy]);

            World copy = World.Load(Abidjan.City, happy.Save(), 1);
            Assert.IsTrue(copy.Dreams.Has(Perk.Find("appetit")));
            Perk treat = Perk.Find("journee");
            Assert.IsTrue(copy.Dreams.Take(treat));
            Assert.AreEqual(Needs.Max, copy.Player.Needs[copy.Player.Needs.Lowest]);
            Assert.IsFalse(copy.Dreams.Take(treat), "une fois par jour");
            Assert.IsFalse(copy.Dreams.Has(treat), "elle se reprend un autre jour");
            Assert.AreEqual(150, copy.Dreams.Joy);
        }

        [Test]
        public void Wishes_AreBornFromWhatHappens()
        {
            World world = NewWorld();
            Assert.IsTrue(world.ChooseTraits("zen,melomane,drole"));
            world.Tick(0.25f);
            world.Law.Robbed(5000);
            Assert.AreEqual("plainte", world.Wishes[0].Wish.Id);
            Assert.AreEqual(Wish.MaxActive, world.Wishes.Count);
            Assert.IsTrue(new List<ActiveWish>(world.Wishes).Exists(active => active.Wish.Id == "emploi"), "l'essentiel garde sa place");
            int money = world.Money;
            Assert.IsTrue(world.Law.ReportTheft());
            world.Tick(0.25f);
            Assert.AreNotEqual("plainte", world.Wishes[0].Wish.Id);
            Assert.AreEqual(Wish.Find("plainte").Joy, world.Dreams.Joy);
            Assert.AreEqual(money, world.Money, "du bonheur, pas d'argent");
        }

        [Test]
        public void MissedFriend_ComesToMind()
        {
            World world = Knowing("aya", 70f);
            SaveData data = world.Save();
            data.totalMinutes = 7 * GameClock.MinutesPerDay - 5;
            world = World.Load(Abidjan.City, data, 1);
            for (int i = 0; i < 10; i++) world.Tick(1f);
            Assert.AreEqual("Prendre des nouvelles d'Aya", world.Wishes[0].Wish.Text);
        }

        // ---------------------------------------------------------------- Quand les règles se croisent

        [Test]
        public void Traits_LikeEveryModelOfTheShop()
        {
            // Une enceinte de luxe vaut une radio, une télé du catalogue vaut une télé.
            World world = WithTraits("melomane,zen,sportif");
            FurnitureDefinition speaker = null;
            foreach (FurnitureDefinition item in FurnitureCatalog.All)
                if (item.Kind == "radio" && item.Id != "radio" && (speaker == null || item.Price < speaker.Price)) speaker = item;
            Assert.IsTrue(world.TryBuy(speaker, FreePlace(world, speaker.Id), 0));
            world.Player.Needs[NeedType.Fun] = 30f;
            Assert.IsTrue(world.Player.Command(SimOrder.Use(world.Furniture[world.Furniture.Count - 1])));
            bool Hears() => world.Feelings.Now.Exists(feeling => feeling.Emotion.Id == "musique");
            for (int i = 0; i < 180 && !Hears(); i++) world.Tick(1f);
            Assert.IsTrue(Hears(), speaker.Name);
        }

        [Test]
        public void Dream_OfAVilla_ComesTrueInAMansion()
        {
            World world = Rich(100000000);
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("bingerville"), HousingType.LowVilla, false));
            DreamStep villa = Array.Find(Dream.Find("maison").Steps, step => step.Text.Contains("villa"));
            Assert.AreEqual(villa.Target, villa.Measure(world));
        }

        [Test]
        public void Till_IsNeverLost_EvenWithFullPockets()
        {
            World world = Boss();
            Business business = Owned(world, "batiment", "cocody");
            world.Earn(World.CashLimit);
            Assert.AreEqual(0, world.CashRoom);
            business.till = 7500000;
            int before = world.Wave.Balance;
            Assert.IsTrue(world.Businesses.Collect(business));
            Assert.AreEqual(before + 7500000, world.Wave.Balance);
            Assert.AreEqual(World.CashLimit, world.Money);
        }

        [Test]
        public void Hospital_LeavesTheMansionItsWorksAndTheCharacter()
        {
            World world = Rich(200000000);
            Assert.IsTrue(world.ChooseTraits("drole,tetu,bricoleur"));
            Assert.IsTrue(world.BuyHome(Abidjan.City.Find("bingerville"), HousingType.LowVilla, true));
            Assert.IsTrue(world.Extend(Mansions.OfferOf(HomeParts.Storey)));
            int before = world.Funds, furniture = world.Furniture.Count;
            Pass(Starving(world), Hospital.FatalMinutes + 5);
            Assert.IsTrue(world.Hospital.IsWakingUp);
            Assert.AreEqual(before - Hospital.Bill, world.Funds);
            Assert.AreEqual(0, world.Hospital.Debt);
            Assert.AreEqual(HousingType.LowVilla, world.Housing);
            Assert.AreEqual(HomeParts.Storey, world.Extension);
            Assert.AreEqual(furniture, world.Furniture.Count);
            Assert.IsTrue(world.Traits.Has("tetu"));
        }

        [Test]
        public void Life_ReachesThePhoneWhole()
        {
            World world = Boss();
            Owned(world, "lavage", "yopougon");
            Owned(world, "ferme", "cocody").till = -5000;
            Assert.IsTrue(world.ChooseTraits("melomane,zen,sportif"));
            Assert.IsTrue(world.Dreams.Choose(world.Dreams.Proposals()[0].Id));
            world.Report("diplome");
            SaveData data = world.Save();
            data.hungryMinutes = 90f;
            data.hospitalDebt = 125000;
            data.hospitalPaid = 1000;
            data.isWakingUp = true;
            data.extension = (int)HomeParts.Lift;
            byte[] packet = new Online.PacketWriter(Online.ServerMessage.Life).AddLife(data).ToArray();
            Assert.Less(packet.Length, Online.Protocol.MaxPacketBytes);
            var reader = new Online.PacketReader(packet, packet.Length);
            reader.Byte();
            SaveData read = reader.Life();
            Assert.Throws<System.IO.EndOfStreamException>(() => reader.Byte(), "tout est lu, rien de trop");
            Assert.AreEqual(2, read.businesses.Count);
            Assert.AreEqual(-5000, read.businesses[1].till);
            Assert.AreEqual(90f, read.hungryMinutes);
            Assert.AreEqual(125000, read.hospitalDebt);
            Assert.AreEqual(1000, read.hospitalPaid);
            Assert.IsTrue(read.isWakingUp);
            Assert.AreEqual((int)HomeParts.Lift, read.extension);
            Assert.AreEqual(data.traits, read.traits);
            Assert.AreEqual(data.dream, read.dream);
            Assert.AreEqual(data.feelings.Count, read.feelings.Count);
            Assert.AreEqual(data.dreamSteps, read.dreamSteps);
        }
    }
}
