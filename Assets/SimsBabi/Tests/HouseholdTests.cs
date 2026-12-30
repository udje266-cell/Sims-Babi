using System;
using System.Collections.Generic;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Core.Tests
{
    /// <summary>Vivre à plusieurs : qui peut venir, ce qu'il paie, ce qu'il laisse traîner, et comment il part.</summary>
    public class HouseholdTests
    {
        const double Day = GameClock.MinutesPerDay;
        static readonly Neighbour Aya = Neighbour.Find("aya"), Fatou = Neighbour.Find("fatou");
        static Neighbour Serge => Neighbour.Family[0];
        static Neighbour Rosalie => Neighbour.Family[2];

        /// <summary>Une villa louée, un dimanche à 10 h, avec tous les voisins comme amis.</summary>
        static World Home(HousingType type = HousingType.Villa, Action<SaveData> change = null, int seed = 1, double minutes = 6 * Day + 600)
        {
            var world = new World(Abidjan.City, "Lili", seed, start: new StartPoint { Money = 900000, Education = Education.Master });
            world.EarnSale(20000000, "Test");
            if (!world.Wave.IsOpen)
            {
                world.Phone.BuyHandset(Handset.All[0]);
                world.Phone.BuySim(Operator.All[0]);
                world.EarnSale(20000000, "Test");
            }
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("yopougon"), type), type.ToString());
            SaveData data = world.Save();
            data.totalMinutes = minutes;
            data.nextEventAt = minutes + 50 * Day;
            foreach (SaveData.BondState bond in data.bonds)
            {
                bond.hasMet = true;
                bond.friendship = 90f;
            }
            change?.Invoke(data);
            return World.Load(Abidjan.City, data, seed);
        }

        static World With(Neighbour person, HousingType type = HousingType.Villa, int seed = 1)
        {
            World world = Home(type, null, seed);
            world.Household.MoveIn(person);
            Assert.IsTrue(world.Household.Has(person));
            world.Tick(1f);
            return world;
        }

        /// <summary>Les jours passent sans que le joueur ait faim.</summary>
        static void Pass(World world, double days)
        {
            for (double left = days * Day; left > 0; left -= 30)
            {
                for (int i = 0; i < Needs.Count; i++) world.Player.Needs[(NeedType)i] = 90f;
                world.Tick((float)Math.Min(30, left));
            }
        }

        [Test]
        public void Family_IsAdult_AndHasItsOwnNames()
        {
            var names = new List<string>();
            foreach (Neighbour neighbour in Neighbour.All) names.Add(neighbour.Name);
            foreach (Neighbour parent in Neighbour.Family)
            {
                Assert.IsTrue(parent.IsAdult, parent.Name);
                Assert.IsFalse(names.Contains(parent.Name), parent.Name);
                names.Add(parent.Name);
                Assert.IsNotNull(Trade.Named(parent.Trade), parent.Name);
                Assert.AreEqual(Trait.PerPerson, parent.Traits.Count);
                foreach (Trait trait in parent.Traits) Assert.IsNotNull(trait, parent.Name);
                Assert.AreSame(parent, Household.At(Household.CodeOf(parent)));
                Assert.AreSame(parent, Household.Person(parent.Id));
            }
            foreach (Trade trade in Trade.All) Assert.Greater(trade.Pay, 0, trade.Name);
            Assert.IsNull(Household.At(-1));
            Assert.IsNull(Household.At(255));
        }

        [Test]
        public void NoFreeBed_NobodyMovesIn()
        {
            World world = Home(HousingType.Studio);
            Assert.AreEqual(0, world.Household.FreeBeds);
            foreach (Neighbour person in new[] { Aya, Serge })
            {
                Assert.AreEqual("Il faut un lit libre", world.Household.WhyCannotInvite(person));
                Assert.IsFalse(world.Household.Invite(person));
                world.Household.MoveIn(person);
            }
            Assert.AreEqual(0, world.Household.All.Count);
            Assert.IsTrue(world.TryBuy(FurnitureCatalog.Get("sofa"), FreeSpot(world, "sofa"), 0));
            Assert.AreEqual(0, world.Household.FreeBeds, "un canapé n'est pas un lit");
            Assert.IsTrue(world.TryBuy(FurnitureCatalog.Get("bed"), FreeSpot(world, "bed"), 0));
            Assert.IsNull(world.Household.WhyCannotHost(Serge), "un lit de plus suffit, même dans un studio");
        }

        static World StudioWithTwoBeds(out Furniture bed)
        {
            World world = Home(HousingType.Studio);
            Assert.IsTrue(world.TryBuy(FurnitureCatalog.Get("bed"), FreeSpot(world, "bed"), 0));
            bed = OwnBed(world);
            return world;
        }

        /// <summary>Le lit acheté : celui du logement ne se vend pas.</summary>
        static Furniture OwnBed(World world)
        {
            foreach (Furniture item in world.Furniture)
                if (item.Definition.Id == "bed" && !item.Included) return item;
            return null;
        }

        static Cell FreeSpot(World world, string id)
        {
            for (int y = 0; y < HomeTemplate.LotHeight; y++)
                for (int x = 0; x < HomeTemplate.LotWidth; x++)
                    if (world.WhyCannotPlace(FurnitureCatalog.Get(id), new Cell(x, y), 0) == null) return new Cell(x, y);
            Assert.Fail("pas de place pour " + id);
            return default;
        }

        [Test]
        public void OnlyUnmarriedFriends_CanMoveIn()
        {
            World stranger = Home(change: data => data.bonds.Find(bond => bond.id == "aya").friendship = 59f);
            Assert.AreEqual("Pas encore assez amis", stranger.Household.WhyCannotHost(Aya));
            Assert.IsFalse(stranger.Household.Invite(Aya));

            World upset = Home(change: data => data.bonds.Find(bond => bond.id == "aya").calmDay = 1000);
            Assert.AreEqual("Excuse-toi d'abord", upset.Household.WhyCannotHost(Aya));

            World engaged = Home();
            engaged.Quarter.Engage(0, 1);
            Assert.AreEqual("Se marie bientôt", engaged.Household.WhyCannotHost(Aya));
            Assert.IsNull(engaged.Household.WhyCannotHost(Fatou));

            World married = Home(change: data =>
            {
                data.quarter.spouses[0] = 1;
                data.quarter.spouses[1] = 0;
            });
            Assert.AreEqual("Habite avec Koffi", married.Household.WhyCannotHost(Aya));
            married.Household.MoveIn(Aya);
            Assert.IsFalse(married.Household.Has(Aya));
        }

        [Test]
        public void ThreePeopleAtMost_AndNobodyTwice()
        {
            World world = Home();
            for (int i = 0; i < 4; i++) Assert.IsTrue(world.TryBuy(FurnitureCatalog.Get("sleeping_mat"), FreeSpot(world, "sleeping_mat"), 0));
            world.Household.MoveIn(Aya);
            world.Household.MoveIn(Aya);
            Assert.AreEqual(1, world.Household.All.Count, "un double appui n'installe qu'une personne");
            Assert.AreEqual("Vous habitez déjà ensemble", world.Household.WhyCannotInvite(Aya));
            world.Household.MoveIn(Serge);
            world.Household.MoveIn(Rosalie);
            Assert.AreEqual("Déjà trois personnes chez toi", world.Household.WhyCannotHost(Fatou));
            world.Household.MoveIn(Fatou);
            Assert.AreEqual(Household.MaxHousemates, world.Household.All.Count);
            world.Tick(1f);
            Assert.AreEqual(4, world.Sims.Count);
        }

        [Test]
        public void Invite_MayBeRefused_OncePerDay()
        {
            bool saidYes = false, saidNo = false;
            for (int seed = 1; seed < 60 && !(saidYes && saidNo); seed++)
            {
                World world = Home(seed: seed);
                if (world.Household.Invite(Serge))
                {
                    saidYes = true;
                    continue;
                }
                saidNo = true;
                Assert.IsFalse(world.Household.Has(Serge));
                Assert.AreEqual("A déjà dit non aujourd'hui", world.Household.WhyCannotInvite(Serge));
                Assert.IsFalse(world.Household.Invite(Serge));
                Assert.IsNull(world.Household.WhyCannotInvite(Rosalie));
                world.Tick((float)Day);
                Assert.IsNull(world.Household.WhyCannotInvite(Serge));
            }
            Assert.IsTrue(saidYes && saidNo);
        }

        static World Asked(int asker)
        {
            World world = Home(change: data =>
            {
                data.household.asker = asker;
                data.household.askDay = 7;
            });
            world.Tick(1f);
            Assert.AreEqual(LifeEvents.MovingIn, world.PendingEvent?.Id);
            return world;
        }

        [Test]
        public void Request_WaitsForThePlayersAnswer()
        {
            int aya = Household.CodeOf(Aya), serge = Household.CodeOf(Serge);
            World yes = Asked(serge);
            StringAssert.Contains("Ton cousin Serge", yes.Quarter.Fill(yes.PendingEvent.Text));
            StringAssert.Contains(Francs.Of(yes.Household.OfferOf(Serge)), yes.Quarter.Fill(yes.PendingEvent.Text), "la part s'affiche avant d'accepter");
            Assert.IsTrue(yes.Answer(yes.PendingEvent.Choices[1]));
            Assert.IsTrue(yes.Household.Has(Serge));

            World no = Asked(aya);
            Assert.IsTrue(no.Answer(no.PendingEvent.Choices[0]));
            Assert.AreEqual(0, no.Household.All.Count);
            no.Tick(30f);
            Assert.IsNull(no.PendingEvent, "un refus ne se redemande pas tout de suite");

            World silent = Asked(aya);
            silent.Tick(7 * 60f);
            Assert.IsNull(silent.PendingEvent);
            Assert.AreEqual(0, silent.Household.All.Count, "sans réponse, personne ne s'installe");
        }

        [Test]
        public void Request_FallsWhenTheBedIsGone()
        {
            World home = StudioWithTwoBeds(out _);
            SaveData data = home.Save();
            data.household.asker = Household.CodeOf(Serge);
            data.household.askDay = 7;
            World world = World.Load(Abidjan.City, data, 1);
            world.Tick(1f);
            Assert.AreEqual(LifeEvents.MovingIn, world.PendingEvent?.Id);
            Assert.IsTrue(world.Sell(OwnBed(world)));
            Assert.AreEqual(0, world.Household.FreeBeds);
            world.Answer(world.PendingEvent.Choices[1]);
            Assert.AreEqual(0, world.Household.All.Count);
        }

        [Test]
        public void SomeoneAsks_OnlyWhenThereIsRoom()
        {
            bool isAsked = false;
            World villa = Home(), studio = Home(HousingType.Studio);
            for (int day = 0; day < 30; day++)
            {
                villa.Household.NewDay(true);
                studio.Household.NewDay(true);
                isAsked |= villa.Household.Pending() != null;
                Assert.IsNull(studio.Household.Pending());
                villa.Household.NewDay(false);
            }
            Assert.IsTrue(isAsked);
        }

        [Test]
        public void Neighbour_LeavesTheOldAddress()
        {
            World world = With(Aya);
            Bond bond = world.Neighbours.Find("aya");
            Assert.AreEqual("chez toi", world.Quarter.PlaceOf(Aya));
            StringAssert.Contains("habite chez toi", world.Quarter.LabelOf(Aya));
            Assert.AreEqual("Vous habitez ensemble", world.Neighbours.WhyCannotInvite(bond));
            Assert.AreEqual("Vous habitez ensemble", world.Neighbours.WhyCannotMeet(bond));
            for (int i = 0; i < 200; i++) Assert.AreNotSame(bond, world.Neighbours.Visitor());
            Assert.IsNull(world.Household.WhyCannotHost(Fatou));
        }

        [Test]
        public void Guest_WhoMovesIn_IsNotThereTwice()
        {
            World world = Home();
            Assert.IsTrue(world.Receive(world.Neighbours.Find("aya"), true));
            world.Household.MoveIn(Aya);
            world.Tick(1f);
            Assert.IsNull(world.Guest);
            Assert.AreEqual(2, world.Sims.Count);
            Assert.IsNotNull(world.FindBody(Aya));
        }

        [Test]
        public void Housemate_LivesWithTheirOwnNeeds_AndGoesToWork()
        {
            World world = With(Aya);
            int provisions = world.Provisions, funds = world.Funds, money = world.Money;
            SimAgent body = world.FindBody(Aya);
            Assert.AreNotSame(world.Player.Needs, body.Needs);
            // Lundi à midi, la couturière est à l'atelier ; le soir, elle est rentrée.
            Pass(world, 1.05);
            Assert.AreEqual(12, world.Clock.HourOfDay, 1.5f);
            Assert.AreEqual(SimState.Away, body.State);
            Assert.AreEqual("au travail", world.Quarter.PlaceOf(Aya));
            Pass(world, 0.3);
            Assert.IsTrue(body.IsHome);
            Assert.AreEqual("chez toi", world.Quarter.PlaceOf(Aya));
            Pass(world, 3);
            for (int i = 0; i < Needs.Count; i++) Assert.Greater(body.Needs[(NeedType)i], 5f, ((NeedType)i).ToString());
            Assert.Greater(body.Needs[NeedType.Hunger] + body.Needs[NeedType.Energy], 50f);
            Assert.LessOrEqual(world.Provisions, provisions);
            Assert.AreEqual(1, world.Household.All.Count);
        }

        [Test]
        public void Housemate_NeverUsesThePlayersProvisions()
        {
            World world = Home(change: data => data.provisions = 0);
            world.Household.MoveIn(Rosalie);
            world.Tick(1f);
            SimAgent body = world.FindBody(Rosalie);
            Furniture stove = null;
            foreach (Furniture item in world.Furniture)
                if (item.Definition.Kind == "stove") stove = item;
            if (stove == null) Assert.IsTrue(world.TryBuy(FurnitureCatalog.Get("stove"), FreeSpot(world, "stove"), 0));
            foreach (Furniture item in world.Furniture)
                if (item.Definition.Kind == "stove") stove = item;
            Assert.IsNotNull(world.WhyCannotUse(stove), "le joueur n'a plus rien");
            Assert.IsNull(world.WhyCannotUse(stove, body), "elle a ses propres courses");
            world.Consume(stove.Definition, body);
            Assert.AreEqual(0, world.Provisions);
            Assert.AreEqual(0, world.Household.Dishes, "une maniaque lave son assiette");
        }

        [Test]
        public void Share_LowersTheBill_ButNeverPaysItAll()
        {
            const double lastDay = (GameClock.DaysPerMonth - 1) * Day + 600;
            World alone = Home(minutes: lastDay), world = Home(minutes: lastDay);
            world.Household.MoveIn(Fatou);
            world.Tick(1f);
            Housemate mate = world.Household.Find(Fatou);
            int share = world.Household.ShareOf(mate);
            Assert.Greater(share, 0);
            Assert.LessOrEqual(share, world.Household.TradeOf(Fatou).Pay / 4);
            Assert.LessOrEqual(share, (world.Rent + world.UtilityBill) / 2);
            Assert.AreEqual(alone.UtilityBill + Household.BillPerHousemate, world.UtilityBill);
            Assert.Less(world.MonthlyCharges, alone.MonthlyCharges);

            // Installée la veille de la fin du mois : elle ne paie qu'une journée.
            int due = world.Rent + world.UtilityBill, before = world.Funds;
            world.Household.LoadFrom(world.Save());
            Assert.AreEqual(0, world.Household.Collect(false), "le jour même, rien");
            Pass(world, 0.7);
            Assert.AreEqual(GameClock.DaysPerMonth + 1, world.Clock.Day);
            int paid = before - world.Funds;
            Assert.Less(paid, due);
            Assert.GreaterOrEqual(paid, due - share);
        }

        [Test]
        public void Share_IsNotAskedInAResidence_NorWithFamily()
        {
            World world = Home();
            Assert.IsTrue(world.BookStay(Abidjan.City.Find("abobo"), HousingType.Studio, 1));
            Assert.AreEqual("Pas dans une résidence", world.Household.WhyCannotHost(Serge));
            var poor = new World(Abidjan.City, "Lili", 1, start: new StartPoint { Money = 0 });
            Assert.AreEqual("Trouve d'abord un logement", poor.Household.WhyCannotHost(Serge));
            poor.StayWithFamily();
            Assert.AreEqual("Tu es toi-même hébergé", poor.Household.WhyCannotHost(Serge));
        }

        [Test]
        public void UnpaidShare_StaysOnThePlayer_AndEndsTheStay()
        {
            World world = Home();
            world.Household.MoveIn(Serge);
            Housemate mate = world.Household.Find(Serge);
            mate.SinceDay = world.Clock.Day - GameClock.DaysPerMonth;
            bool isLate = false;
            for (int month = 0; month < 400 && !mate.IsLeaving; month++)
            {
                int missed = mate.Missed, paid = world.Household.Collect(true);
                Assert.AreEqual(mate.Missed > missed ? 0 : world.Household.ShareOf(mate), paid);
                isLate |= mate.Missed > 0;
            }
            Assert.IsTrue(isLate);
            Assert.AreEqual(Household.MaxMissed, mate.Missed);
            Assert.IsTrue(mate.IsLeaving && mate.IsOwnChoice);
            Assert.IsFalse(world.Household.Keep(Serge), "sa décision est prise");
        }

        [Test]
        public void AskedToLeave_GoesAfterTwoDays_AndOnlyOnce()
        {
            World world = With(Aya);
            Bond bond = world.Neighbours.Find("aya");
            float friendship = bond.Friendship;
            Assert.IsFalse(world.Household.AskToLeave(Fatou), "n'habite pas ici");
            Assert.IsTrue(world.Household.AskToLeave(Aya));
            Assert.IsFalse(world.Household.AskToLeave(Aya), "un double appui ne compte pas");
            Assert.AreEqual(friendship - 8f, bond.Friendship, 0.01f);
            Pass(world, 1);
            Assert.IsTrue(world.Household.Has(Aya), "un délai raisonnable");
            Assert.IsTrue(world.Household.Keep(Aya));
            Assert.IsFalse(world.Household.Keep(Aya));
            Pass(world, 2);
            Assert.IsTrue(world.Household.Has(Aya));

            Assert.IsTrue(world.Household.AskToLeave(Aya));
            Pass(world, 2.1);
            Assert.IsFalse(world.Household.Has(Aya));
            Assert.IsNull(world.FindBody(Aya));
            Assert.AreNotEqual("chez toi", world.Quarter.PlaceOf(Aya));
            Assert.IsNotNull(world.Neighbours.Find("aya"), "l'amitié reste");
        }

        [Test]
        public void SoldBed_MakesTheLastOneLookElsewhere()
        {
            World world = StudioWithTwoBeds(out Furniture bed);
            world.Household.MoveIn(Aya);
            world.Household.NewDay(true);
            Assert.IsFalse(world.Household.Find(Aya).IsLeaving);
            Assert.IsTrue(world.Sell(bed));
            world.Household.NewDay(true);
            Assert.IsTrue(world.Household.Find(Aya).IsLeaving);
        }

        [Test]
        public void Dishes_PileUp_AnnoyAndGetWashed()
        {
            World world = Home();
            Assert.IsNotNull(world.Household.WhyCannotWash());
            Assert.IsFalse(world.Household.Wash());
            world.Household.MoveIn(Serge);
            world.Household.MoveIn(Rosalie);
            world.Tick(1f);
            for (int i = 0; i < 40; i++) world.Household.OnMeal(Serge);
            Assert.AreEqual(Household.MaxDishes, world.Household.Dishes);
            Assert.IsTrue(world.Household.IsMessy);
            float tidy = world.Household.Find(Rosalie).Spirit, careless = world.Household.Find(Serge).Spirit;
            world.Household.NewDay(true);
            Assert.Less(world.Household.Find(Rosalie).Spirit, tidy);
            Assert.Greater(world.Household.Find(Serge).Spirit, careless);

            Assert.IsTrue(world.Household.Wash());
            world.Tick(0.5f);
            Assert.AreSame(Activity.Dishes, world.Player.Current?.Activity);
            Assert.IsFalse(world.Household.Wash(), "déjà en train de laver");
            world.Tick(30f);
            Assert.Less(world.Household.Dishes, 3);
        }

        [Test]
        public void Chore_IsAskedOncePerDay_AndMayBeRefused()
        {
            bool saidYes = false, saidNo = false;
            for (int seed = 1; seed < 40 && !(saidYes && saidNo); seed++)
            {
                World world = With(Serge, seed: seed);
                Assert.AreEqual("Tout est propre", world.Household.WhyCannotAskChore(Serge));
                world.Household.Dishes = 6;
                Assert.IsFalse(world.Household.AskChore(Rosalie), "n'habite pas ici");
                bool accepts = world.Household.AskChore(Serge);
                Assert.IsFalse(world.Household.AskChore(Serge));
                saidYes |= accepts;
                saidNo |= !accepts;
                world.Tick(40f);
                if (accepts) Assert.Less(world.Household.Dishes, 3, seed.ToString());
            }
            Assert.IsTrue(saidYes && saidNo);
        }

        [Test]
        public void Unhappy_LeavesOnTheirOwn()
        {
            World world = With(Rosalie);
            for (int day = 0; day < 12 && world.Household.Has(Rosalie); day++)
            {
                world.Household.Dishes = Household.MaxDishes;
                world.Household.NewDay(true);
            }
            Assert.IsTrue(world.Household.Find(Rosalie).IsOwnChoice);
        }

        [Test]
        public void Offline_NobodyRuinsThePlayer()
        {
            World world = With(Serge);
            world.Household.MoveIn(Aya);
            world.Tick(1f);
            int dishes = world.Household.Dishes, gas = world.GasPercent;
            float spirit = world.Household.Find(Aya).Spirit;
            Assert.IsTrue(world.Household.AskToLeave(Aya));
            world.AdvanceTo(world.Clock.TotalMinutes + 20 * Day, false);
            Assert.AreEqual(2, world.Household.All.Count, "on ne part pas en cachette");
            Assert.AreEqual(1, world.Sims.Count, "la maison attend le retour du joueur");
            Assert.AreEqual(dishes, world.Household.Dishes);
            Assert.AreEqual(spirit, world.Household.Find(Aya).Spirit);
            Assert.AreEqual(0, world.Household.Find(Serge).Missed);
            Assert.LessOrEqual(world.GasPercent, gas);
            world.AdvanceTo(world.Clock.TotalMinutes + 1, true);
            Assert.IsFalse(world.Household.Has(Aya), "au retour, le délai est passé");
            Assert.IsNotNull(world.FindBody(Serge));
        }

        [Test]
        public void Housemates_FollowToANewHome_ButNotToTheFamily()
        {
            World world = With(Serge);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.ThreeRooms));
            world.Tick(1f);
            Assert.IsNotNull(world.FindBody(Serge));

            Assert.IsTrue(world.BookStay(Abidjan.City.Find("yopougon"), HousingType.Studio, 1));
            world.Tick(1f);
            Assert.IsNull(world.FindBody(Serge), "il garde la maison");
            Assert.IsTrue(world.Household.Has(Serge));
            world.EndStay();
            world.Tick(1f);
            Assert.IsNotNull(world.FindBody(Serge));

            SaveData data = world.Save();
            data.communeId = "";
            World homeless = World.Load(Abidjan.City, data, 1);
            homeless.Tick(1f);
            Assert.AreEqual(0, homeless.Household.All.Count);
            Assert.AreEqual(1, homeless.Sims.Count);
        }

        [Test]
        public void Household_SurvivesASave_AndReachesThePhone()
        {
            World world = With(Aya);
            world.Household.MoveIn(Serge);
            world.Household.AskToLeave(Serge);
            world.Household.Dishes = 5;
            world.Household.SetFlatmate("ami", "Koffi Yao");
            world.Tick(1f);
            SaveData data = world.Save();
            World loaded = World.Load(Abidjan.City, data, 2);
            Assert.AreEqual(2, loaded.Household.All.Count);
            Assert.AreEqual(world.Household.Find(Serge).LeavesDay, loaded.Household.Find(Serge).LeavesDay);
            Assert.AreEqual(5, loaded.Household.Dishes);
            Assert.AreEqual("ami", loaded.Household.FlatmateId);
            loaded.Tick(1f);
            Assert.AreEqual(3, loaded.Sims.Count);

            byte[] packet = new PacketWriter(ServerMessage.Life).AddLife(data).ToArray();
            var reader = new PacketReader(packet, packet.Length);
            reader.Byte();
            var phone = new World(Abidjan.City, "copie", 0);
            phone.ShowLife(reader.Life());
            Assert.Throws<System.IO.EndOfStreamException>(() => reader.Byte(), "tout est lu, rien de trop");
            Housemate shown = phone.Household.Find(Aya);
            Assert.AreEqual(world.Household.Find(Aya).Spirit, shown.Spirit, 1f);
            phone.ShowLife(data);
            Assert.AreSame(shown, phone.Household.Find(Aya), "le même objet, plusieurs fois par seconde");

            packet = new PacketWriter(ServerMessage.Sims).Add(world.Poses(0).Find(pose => pose.Housemate == Aya)).ToArray();
            reader = new PacketReader(packet, packet.Length);
            reader.Byte();
            Assert.AreSame(Aya, reader.Pose().Housemate);
        }

        [Test]
        public void OldSave_HasNoHousemates()
        {
            World world = Home(change: data => data.household = null);
            world.Tick(5f);
            Assert.AreEqual(0, world.Household.All.Count);
            Assert.AreEqual(1, world.Sims.Count);
        }

        [Test]
        public void Housemate_IsSpokenTo_LikeAnyNeighbour()
        {
            World world = With(Aya);
            Bond bond = world.Neighbours.Find("aya");
            Topic news = Topic.Find(Topic.News);
            Assert.IsFalse(world.Neighbours.Say(news), "personne de passage");
            Assert.IsFalse(world.Neighbours.Say(news, Fatou), "n'habite pas ici");
            Assert.IsTrue(world.Neighbours.Say(news, Aya));
            for (int i = 0; i < 60 && !bond.HasSaid(news, world.Clock.Day); i++) world.Tick(0.5f);
            Assert.IsTrue(bond.HasSaid(news, world.Clock.Day));
        }
    }
}
