using System;
using System.Collections.Generic;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Core.Tests
{
    /// <summary>Les enfants : d'où ils viennent, comment ils grandissent, ce qu'ils coûtent, et tout ce qui doit être refusé.</summary>
    public class FamilyTests
    {
        const double Day = GameClock.MinutesPerDay;
        static readonly Neighbour Fatou = Neighbour.Find("fatou");

        /// <summary>Une villa louée, un dimanche à 10 h, un lit bébé, assez d'argent.</summary>
        static World Home(bool isAdult = true, bool hasPartner = false, int seed = 1, int beds = 5, double minutes = 6 * Day + 600)
        {
            var world = new World(Abidjan.City, "Lili", seed, start: new StartPoint { Money = 900000, Education = Education.Master });
            world.Phone.BuyHandset(Handset.All[0]);
            world.Phone.BuySim(Operator.All[0]);
            world.EarnSale(30000000, "Test");
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("yopougon"), HousingType.Villa));
            for (int x = 0; x < 30 && world.Household.Beds < beds; x++) Put(world, "bed", x);
            for (int x = 0; x < 30 && !world.Owns(Family.CribId); x++) Put(world, Family.CribId, x);
            Assert.IsTrue(world.Owns(Family.CribId));
            SaveData data = world.Save();
            data.totalMinutes = minutes;
            data.nextEventAt = minutes + 500 * Day;
            if (hasPartner)
            {
                int rank = Household.CodeOf(Fatou);
                data.bonds[rank].hasMet = true;
                data.bonds[rank].friendship = 100f;
                data.love.hearts[rank] = 100f;
                data.love.partner = rank;
                data.love.stage = (int)LoveStage.Married;
            }
            world = World.Load(Abidjan.City, data, seed);
            if (isAdult) world.Love.Open();
            if (hasPartner) world.Household.MoveIn(Fatou);
            world.Tick(1f);
            return world;
        }

        [Test]
        public void HiddenChildrenAreKeptAndCostNothing()
        {
            World world = Home(hasPartner: true);
            SaveData data = world.Save();
            data.family.children.Add(new SaveData.ChildState { slot = 0, name = "Awa", isGirl = true, stage = (int)ChildStage.Child, isNamed = true, due = 5000 });
            Family.IsShown = false;
            try
            {
                world = World.Load(Abidjan.City, data, 1);
                world.Love.Open();
                int before = world.MonthlyCharges;
                Pass(world, 3);
                Assert.IsEmpty(world.Family.All);
                foreach (SimAgent sim in world.Sims) Assert.IsFalse(sim.IsChild);
                Assert.IsFalse(world.Family.PlanBaby());
                Assert.IsFalse(world.Family.Adopt(ChildStage.Baby));
                Assert.IsFalse(world.Family.OfferCousin());
                Assert.AreEqual(before, world.MonthlyCharges);
                Assert.AreEqual(LoveStage.Married, world.Love.Stage);
                Assert.IsFalse(HomeStore.Shown.Contains(Department.Kids));
                data = world.Save();
            }
            finally
            {
                Family.IsShown = true;
            }
            Child child = World.Load(Abidjan.City, data, 1).Family.At(0);
            Assert.AreEqual("Awa", child.Name);
            Assert.AreEqual(5000, child.Due);
        }

        static void Put(World world, string id, int seed)
        {
            FurnitureDefinition definition = FurnitureCatalog.Get(id);
            for (int y = 0; y < HomeTemplate.LotHeight; y++)
                if (world.Grid.IsIndoor(new Cell(seed, y)) && world.WhyCannotPlace(definition, new Cell(seed, y), 0) == null)
                {
                    world.Place(definition, new Cell(seed, y), 0);
                    return;
                }
        }

        static void Pass(World world, double days, bool answers = true)
        {
            for (double left = days * Day; left > 0; left -= 10)
            {
                for (int i = 0; i < Needs.Count; i++) world.Player.Needs[(NeedType)i] = 90f;
                world.Tick((float)Math.Min(10, left));
                if (answers && world.PendingEvent != null) world.Answer(Array.Find(world.PendingEvent.Choices, choice => choice.Cost == 0));
            }
        }

        static Child WithCousin(World world)
        {
            Assert.IsTrue(world.Family.OfferCousin(), world.Family.WhyCannotHostCousin());
            for (int i = 0; i < 20 && world.PendingEvent == null; i++) world.Tick(5f);
            Assert.AreEqual("enfant_cousin", world.PendingEvent.Id);
            Assert.IsTrue(world.Answer(world.PendingEvent.Choices[1]));
            world.Tick(1f);
            foreach (Child child in world.Family.All)
                if (child.Origin == ChildOrigin.Cousin) return child;
            Assert.Fail("pas de cousin");
            return null;
        }

        static Child WithBaby(World world)
        {
            Assert.IsTrue(world.Family.Adopt(ChildStage.Baby), world.Family.WhyCannotAdopt(ChildStage.Baby));
            Pass(world, Family.AdoptionDays + 0.1);
            Assert.AreEqual(1, world.Family.All.Count);
            return world.Family.All[0];
        }

        static void Do(World world, string act, Child child)
        {
            Assert.IsTrue(world.Family.Care(CareAct.Find(act), child), world.Family.WhyCannot(CareAct.Find(act), child));
            for (int i = 0; i < 200 && (world.Player.Current != null || world.Player.QueuedCount > 0); i++) world.Tick(1f);
        }

        // ---------------------------------------------------------------- Ce qui ne doit jamais arriver

        [Test]
        public void Children_AreNeverAdults_AndNeverInLove()
        {
            World world = Home(hasPartner: true);
            foreach (Child child in new[] { WithTeen(world), WithBabyToo(world) })
            {
                Assert.IsFalse(child.Person.IsAdult);
                Assert.IsNotNull(child.Person.Kin);
                Assert.IsFalse(world.Love.CanLove(child.Person));
                Assert.AreEqual(0f, world.Love.HeartOf(child.Person));
                Assert.IsEmpty(world.Love.ActsFor(child.Person));
                foreach (LoveAct act in LoveAct.All)
                {
                    Assert.IsNotNull(world.Love.WhyCannot(act, child.Person), act.Id);
                    Assert.IsFalse(world.Love.Do(act, child.Person), act.Id);
                }
                foreach (DatePlace place in DatePlace.All) Assert.IsFalse(world.Love.Date(child.Person, place));
                Assert.IsNull(Neighbour.Find(child.Id));
                Assert.IsNull(Household.Person(child.Id));
                Assert.AreEqual(-1, Household.CodeOf(child.Person));
            }
            Assert.AreSame(Fatou, world.Love.Partner);
        }

        static Child WithTeen(World world)
        {
            Child child = WithCousin(world);
            child.Minutes = Family.ChildDays * Day;
            world.Tick(1f);
            Assert.AreEqual(ChildStage.Teen, child.Stage);
            Pass(world, 0.1);
            return child;
        }

        [Test]
        public void Minor_HasNoBabyAndNoAdoption_ButMayWelcomeACousin()
        {
            World world = Home(isAdult: false);
            Assert.IsNotNull(world.Family.WhyCannotHaveBaby());
            Assert.IsNotNull(world.Family.WhyCannotAdopt(ChildStage.Baby));
            int funds = world.Funds;
            Assert.IsFalse(world.Family.PlanBaby());
            Assert.IsFalse(world.Family.Adopt(ChildStage.Baby));
            Assert.IsFalse(world.Family.Adopt(ChildStage.Child));
            Assert.IsFalse(world.Family.IsExpecting);
            Assert.AreEqual(funds, world.Funds);
            Assert.AreEqual(ChildOrigin.Cousin, WithCousin(world).Origin);
        }

        [Test]
        public void Baby_NeedsAPartnerWhoLivesHere_AndWhoAgrees()
        {
            Assert.IsFalse(Home().Family.PlanBaby());
            int yes = 0, no = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                World world = Home(hasPartner: true, seed: seed);
                if (world.Family.PlanBaby()) yes++;
                else
                {
                    no++;
                    Assert.AreEqual("Reparlez-en demain", world.Family.WhyCannotHaveBaby());
                }
                Assert.IsFalse(world.Family.PlanBaby(), "une seule demande à la fois");
            }
            Assert.Greater(yes, 0);
            Assert.AreEqual(12, yes + no);
        }

        [Test]
        public void Care_IsAlwaysGentle()
        {
            foreach (CareAct act in CareAct.All)
            {
                Assert.IsNotNull(Activity.Find(act.Activity.Id), act.Id);
                Assert.GreaterOrEqual(act.Closeness, 0f, act.Id);
                Assert.IsFalse(act.Activity.Outside, act.Id);
                foreach (string word in new[] { "frapp", "gifl", "puni", "fess", "coup" }) Assert.IsFalse((act.Label + act.Done).ToLowerInvariant().Contains(word), act.Id);
            }
        }

        [Test]
        public void Events_AreHarmlessWithoutAnAnswer()
        {
            int count = 0;
            foreach (LifeEvent lifeEvent in LifeEvents.All)
            {
                if (!lifeEvent.Id.StartsWith("enfant_")) continue;
                count++;
                Assert.IsFalse(lifeEvent.Condition(null), lifeEvent.Id);
                Assert.AreEqual(0, lifeEvent.Choices[0].Cost, lifeEvent.Id);
            }
            Assert.AreEqual(7, count);
            World world = Home();
            world.Family.OfferCousin();
            Pass(world, 1);
            Assert.IsEmpty(world.Family.All, "sans réponse, personne ne s'installe");
        }

        // ---------------------------------------------------------------- L'arrivée

        [Test]
        public void Birth_ArrivesAfterAFewDays_OnlyWhilePlaying()
        {
            World world = null;
            for (int seed = 1; seed < 20; seed++)
            {
                world = Home(hasPartner: true, seed: seed);
                if (world.Family.PlanBaby()) break;
            }
            Assert.IsTrue(world.Family.IsExpecting);
            world.AdvanceTo(world.Clock.TotalMinutes + 10 * Day, false);
            Assert.IsEmpty(world.Family.All, "hors connexion, rien n'avance");
            world.AdvanceTo(world.Clock.TotalMinutes, true);
            Pass(world, Family.BirthDays + 0.2);
            Child baby = world.Family.All[0];
            Assert.AreEqual(ChildStage.Baby, baby.Stage);
            Assert.AreEqual(ChildOrigin.Birth, baby.Origin);
            Assert.IsFalse(world.Family.IsExpecting);
            SimAgent body = world.FindBody(baby);
            Assert.IsTrue(body.IsHome);
            Cell place = body.Cell;
            Pass(world, 0.5);
            Assert.AreEqual(place, body.Cell, "un bébé ne marche pas");
        }

        [Test]
        public void Adoption_IsPaidOnce()
        {
            World world = Home();
            int funds = world.Funds;
            Assert.IsTrue(world.Family.Adopt(ChildStage.Child));
            Assert.IsFalse(world.Family.Adopt(ChildStage.Child));
            Assert.AreEqual(funds - Family.AdoptionCost, world.Funds);
        }

        [Test]
        public void ThreeChildrenAtMost_AndABedForEach()
        {
            World world = Home(beds: 5);
            WithCousin(world);
            Assert.AreEqual("Déjà là", world.Family.WhyCannotHostCousin());
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(world.Family.Adopt(ChildStage.Child), world.Family.WhyCannotAdopt(ChildStage.Child));
                Pass(world, Family.AdoptionDays + 0.1);
            }
            Assert.AreEqual(3, world.Family.All.Count);
            Assert.AreEqual("Déjà trois enfants", world.Family.WhyCannotAdopt(ChildStage.Baby));
            Assert.AreEqual(world.Household.Beds - 4, world.Household.FreeBeds);
        }

        [Test]
        public void Name_IsChosenOnce()
        {
            World world = Home();
            Child baby = WithBaby(world);
            Assert.IsFalse(world.Family.Name(baby, "  "));
            Assert.IsTrue(world.Family.Name(baby, "Awa"));
            Assert.IsFalse(world.Family.Name(baby, "Autre"));
            Assert.AreEqual("Awa", baby.Name);
            Assert.AreEqual("Awa", world.FindBody(baby).Name);
        }

        // ---------------------------------------------------------------- Grandir

        [Test]
        public void Growing_StopsWhenAway_AndAtTeenage()
        {
            World world = Home();
            Child child = WithBaby(world);
            double minutes = child.Minutes;
            float hunger = child.Needs[NeedType.Hunger];
            world.AdvanceTo(world.Clock.TotalMinutes + 40 * Day, false);
            Assert.AreEqual(minutes, child.Minutes, 11.0);
            Assert.AreEqual(hunger, child.Needs[NeedType.Hunger], 1f);
            Assert.IsNull(world.FindBody(child));
            world.AdvanceTo(world.Clock.TotalMinutes, true);
            Pass(world, Family.BabyDays);
            Assert.AreEqual(ChildStage.Child, child.Stage);
            Assert.AreEqual(1, child.Traits.Count);
            Pass(world, Family.ChildDays);
            Assert.AreEqual(ChildStage.Teen, child.Stage);
            Pass(world, Family.TeenTraitDays * 3);
            Assert.AreEqual(ChildStage.Teen, child.Stage);
            Assert.AreEqual(Trait.PerPerson, child.Traits.Count);
            foreach (Trait one in child.Traits)
                foreach (Trait other in child.Traits) Assert.IsFalse(one.IsOpposite(other));
        }

        [Test]
        public void Neglect_NeverHarms()
        {
            World world = Home();
            Child child = WithBaby(world);
            Pass(world, 3);
            for (int i = 0; i < Needs.Count; i++) Assert.GreaterOrEqual(child.Needs[(NeedType)i], 24f);
            Assert.IsTrue(world.Family.All.Count == 1);
        }

        [Test]
        public void Traits_ComeFromCare()
        {
            string[] byPlay = { "drole", "sportif", "aventurier" };
            for (int seed = 1; seed < 6; seed++)
            {
                World world = Home(seed: seed);
                Child child = WithBaby(world);
                for (int i = 0; i < 3; i++)
                {
                    child.Needs[NeedType.Fun] = 40f;
                    Do(world, "jouer", child);
                }
                child.Minutes = Family.BabyDays * Day;
                world.Tick(1f);
                Assert.Contains(child.Traits[0].Id, byPlay);
            }
        }

        [Test]
        public void Care_FillsANeed_AndIsRefusedWhenUseless()
        {
            World world = Home();
            Child baby = WithBaby(world);
            baby.Needs[NeedType.Hunger] = 30f;
            float closeness = baby.Closeness;
            Do(world, "biberon", baby);
            Assert.Greater(baby.Needs[NeedType.Hunger], 85f);
            Assert.Greater(baby.Closeness, closeness);
            baby.Needs[NeedType.Hunger] = 100f;
            Assert.IsFalse(world.Family.Care(CareAct.Find("biberon"), baby));
            Assert.IsFalse(world.Family.Care(CareAct.Find("devoirs"), baby), "pas à son âge");
            Assert.IsFalse(world.Family.Care(null, baby));
            Assert.IsFalse(world.Family.Care(CareAct.Find("biberon"), null));
            world.SetOutside(true);
            baby.Needs[NeedType.Hunger] = 30f;
            Assert.IsFalse(world.Family.Care(CareAct.Find("biberon"), baby), "pas depuis la rue");
        }

        [Test]
        public void Child_UsesOnlySafeFurniture()
        {
            World world = Home();
            foreach (FurnitureDefinition item in FurnitureCatalog.All)
            {
                if (!world.Family.MayUse(item)) continue;
                Assert.IsFalse(item.UsesGas || item.IsPool || item.Need == NeedType.Hygiene || item.Need == NeedType.Bladder, item.Id);
            }
        }

        // ---------------------------------------------------------------- L'école

        [Test]
        public void School_OnWeekdays_ThenHomework()
        {
            World world = Home(minutes: 6 * Day + 18 * 60);
            Child child = WithCousin(world);
            for (int i = 0; i < 400 && world.FindBody(child).State != SimState.Away; i++) Pass(world, 0.01);
            Assert.AreEqual("À l'école", world.FindBody(child).ActivityLabel);
            Assert.AreEqual("À l'école", world.Family.WhyCannot(CareAct.Find("jouer"), child));
            while (world.Clock.HourOfDay < Family.SchoolUntil + 0.1f) Pass(world, 0.01);
            Assert.IsTrue(world.FindBody(child).IsHome);
            Assert.AreEqual(HomeworkState.ToDo, child.Homework);
            float grade = child.Grade;
            Do(world, CareAct.Homework, child);
            Assert.AreEqual(HomeworkState.DoneTogether, child.Homework);
            Assert.IsNotNull(world.Family.WhyCannot(CareAct.Find(CareAct.Homework), child));
            Pass(world, 1);
            Assert.Greater(child.Grade, grade);
        }

        [Test]
        public void Holidays_HaveNoSchool()
        {
            World world = Home(minutes: 6 * GameClock.DaysPerMonth * Day + 9 * 60);
            Assert.AreEqual(7, world.Clock.Month);
            Assert.IsFalse(world.Family.IsSchoolDay);
        }

        [Test]
        public void Month_IsPaidOnce_OrTheFamilyHelps()
        {
            World world = Home();
            WithBaby(world);
            Pass(world, 1);
            int due = world.Family.DueNow;
            Assert.Greater(due, 0);
            int funds = world.Funds;
            world.Family.CloseMonth(false);
            Assert.AreEqual(funds, world.Funds, "rien en son absence");
            world.Family.CloseMonth(true);
            world.Family.CloseMonth(true);
            Assert.AreEqual(funds - due, world.Funds);

            Pass(world, 2);
            Assert.IsTrue(world.TryPay(world.Funds, "Test"));
            int debt = world.Debt;
            world.Family.CloseMonth(true);
            Assert.AreEqual(0, world.Family.DueNow);
            Assert.AreEqual(debt, world.Debt);
        }

        [Test]
        public void Nanny_WatchesTheChildren_AndIsPaidOnceADay()
        {
            World world = Home(minutes: 6 * Day + 600);
            Child child = WithBaby(world);
            while (world.Clock.HourOfDay < 8f || world.Clock.HourOfDay > 9f) Pass(world, 0.01);
            int funds = world.Funds;
            world.SetOutside(true);
            for (int i = 0; i < 50; i++) world.Tick(10f);
            Assert.IsTrue(world.Family.HasNanny);
            Assert.AreEqual(funds - Family.NannyCost, world.Funds);
            Assert.GreaterOrEqual(child.Needs[child.Needs.Lowest], 55f);
        }

        // ---------------------------------------------------------------- Maison et sauvegarde

        [Test]
        public void Cousin_GoingHome_PaysWhatWasDue()
        {
            World world = Home();
            Child cousin = WithCousin(world);
            cousin.Due = 3000;
            long before = world.Wealth;
            Assert.IsTrue(world.Family.TakeCousinHome(cousin));
            Assert.AreEqual(before - 3000, world.Wealth);
        }

        [Test]
        public void Basket_WithoutACrib_StaysInside()
        {
            World world = Home();
            Child baby = WithBaby(world);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("yopougon"), HousingType.Studio));
            Assert.IsNull(world.Family.CribOf(baby));
            Assert.IsTrue(world.Grid.IsIndoor(world.Family.PlaceOf(baby)));
        }

        [Test]
        public void Cousin_CanGoHome_OwnChildrenStay()
        {
            World world = Home();
            Child cousin = WithCousin(world);
            Child baby = WithBabyToo(world);
            Assert.IsFalse(world.Family.TakeCousinHome(baby));
            Assert.IsTrue(world.Family.TakeCousinHome(cousin));
            Assert.IsNull(world.FindBody(cousin));
            Assert.IsNotNull(world.Family.WhyCannotHostCousin(), "pas deux fois dans la même semaine");
            Assert.IsFalse(world.Family.OfferCousin());
            Assert.AreEqual(1, world.Family.All.Count);
        }

        static Child WithBabyToo(World world)
        {
            Assert.IsTrue(world.Family.Adopt(ChildStage.Baby));
            Pass(world, Family.AdoptionDays + 0.1);
            return world.Family.All[1];
        }

        [Test]
        public void GrowingWithoutABed_ChasesNobody()
        {
            World world = Home(hasPartner: true, beds: 0);
            foreach (Furniture item in new List<Furniture>(world.Furniture))
                if (item.Definition.Pose == UsePose.Lie && world.Household.Beds > 2) typeof(World).GetMethod("TakeAway", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(world, new object[] { item });
            Assert.AreEqual(2, world.Household.Beds);
            for (int i = 0; i < 20 && !world.Family.IsExpecting; i++)
            {
                world.Family.PlanBaby();
                if (!world.Family.IsExpecting) Pass(world, 1);
            }
            Pass(world, Family.BirthDays + Family.BabyDays + 2);
            Assert.AreEqual(ChildStage.Child, world.Family.All[0].Stage);
            Assert.IsFalse(world.Household.Find(Fatou).IsLeaving);
        }

        static PacketReader Read(PacketWriter packet)
        {
            byte[] bytes = packet.ToArray();
            return new PacketReader(bytes, bytes.Length);
        }

        [Test]
        public void Family_SurvivesASave_AndReachesThePhone()
        {
            World world = Home();
            Child cousin = WithCousin(world);
            cousin.Closeness = 63f;
            world.Family.ChooseSchool(cousin, true);
            Assert.IsTrue(world.Family.Adopt(ChildStage.Baby));
            World again = World.Load(Abidjan.City, world.Save(), 5);
            var phone = new World(Abidjan.City, "Lili", 9);
            var reader = Read(new PacketWriter(ServerMessage.Life).AddLife(world.Save()));
            reader.Byte();
            phone.ShowLife(reader.Life());
            foreach (World copy in new[] { again, phone })
            {
                Child other = copy.Family.All[0];
                Assert.AreEqual(cousin.Name, other.Name);
                Assert.AreEqual(cousin.Stage, other.Stage);
                Assert.AreEqual(63f, other.Closeness);
                Assert.IsTrue(other.IsPrivateSchool);
                Assert.AreEqual(cousin.Traits[0], other.Traits[0]);
                Assert.IsTrue(copy.Family.IsExpecting);
            }
            SimPose pose = world.Poses(0).Find(each => each.Child != null);
            var read = Read(new PacketWriter(ServerMessage.Sims).Add(pose));
            read.Byte();
            SimPose seen = read.Pose();
            Assert.AreEqual(cousin.Name, seen.Name);
            Assert.AreEqual(cousin.Stage, seen.Child.Stage);
            Assert.AreEqual(cousin.LookSeed, seen.Child.LookSeed);
            Assert.AreEqual(ChildOrigin.Cousin, seen.Child.Origin);
        }

        [Test]
        public void OldSave_StartsWithoutChildren()
        {
            SaveData data = Home().Save();
            data.family = null;
            World world = World.Load(Abidjan.City, data, 1);
            Assert.IsEmpty(world.Family.All);
            Assert.IsFalse(world.Family.IsExpecting);
            world.Tick(60f);
        }

        [Test]
        public void Moving_KeepsTheChildren()
        {
            World world = Home();
            Child child = WithCousin(world);
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("yopougon"), HousingType.ThreeRooms));
            world.Tick(1f);
            Assert.AreSame(child, world.Family.All[0]);
            Assert.IsNotNull(world.FindBody(child));
        }
    }
}
