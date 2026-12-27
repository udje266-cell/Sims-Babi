using System;
using System.Collections.Generic;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Core.Tests
{
    /// <summary>L'amour avec un voisin du jeu : qui y a droit, avec qui, comment ça avance et comment ça finit.</summary>
    public class LoveTests
    {
        const double Day = GameClock.MinutesPerDay;
        static readonly Neighbour Aya = Neighbour.Find("aya"), Koffi = Neighbour.Find("koffi"), Moussa = Neighbour.Find("moussa");
        static int RankOf(Neighbour person) => Household.CodeOf(person);

        /// <summary>Une villa, un dimanche à 10 h, tous les voisins amis proches. Adulte sauf mention contraire.</summary>
        static World Home(bool isAdult = true, Action<SaveData> change = null, int seed = 1, double minutes = 6 * Day + 600)
        {
            var world = new World(Abidjan.City, "Lili", seed, start: new StartPoint { Money = 900000, Education = Education.Master });
            world.Phone.BuyHandset(Handset.All[0]);
            world.Phone.BuySim(Operator.All[0]);
            world.EarnSale(20000000, "Test");
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("yopougon"), HousingType.Villa));
            SaveData data = world.Save();
            data.totalMinutes = minutes;
            data.nextEventAt = minutes + 90 * Day;
            foreach (SaveData.BondState bond in data.bonds)
            {
                bond.hasMet = true;
                bond.friendship = 90f;
            }
            change?.Invoke(data);
            World home = World.Load(Abidjan.City, data, seed);
            if (isAdult) home.Love.Open();
            home.AdvanceTo(home.Clock.TotalMinutes, true);
            home.ChooseTraits("drole,optimiste,sociable");
            return home;
        }

        /// <summary>Une histoire déjà commencée.</summary>
        static Action<SaveData> With(Neighbour person, LoveStage stage, float heart = 90f, Action<SaveData.LoveState> more = null) => data =>
        {
            SaveData.LoveState love = data.love;
            love.hearts[RankOf(person)] = heart;
            love.outings[RankOf(person)] = 2;
            love.partner = stage == LoveStage.None ? -1 : RankOf(person);
            love.stage = (int)stage;
            // La veille : personne n'a encore été négligé.
            love.careDay = 6;
            more?.Invoke(love);
        };

        static void Pass(World world, double minutes)
        {
            for (double left = minutes; left > 0; left -= 10)
            {
                for (int i = 0; i < Needs.Count; i++) world.Player.Needs[(NeedType)i] = 80f;
                world.Tick((float)Math.Min(10, left));
            }
        }

        static LoveAct Act(string id) => LoveAct.Find(id);

        /// <summary>Recommence avec d'autres dés jusqu'à un oui : les refus ont leur propre test.</summary>
        static World Until(string act, Neighbour person, Action<SaveData> change, Func<World, bool> isYes)
        {
            for (int seed = 1; seed < 40; seed++)
            {
                World world = Home(true, change, seed);
                Assert.IsNull(world.Love.WhyCannot(Act(act), person), act);
                world.Love.Settle(Act(act), person);
                if (isYes(world)) return world;
            }
            Assert.Fail($"{act} : jamais oui");
            return null;
        }

        // ---------------------------------------------------------------- Qui

        [Test]
        public void Closed_NothingExists_AndNothingCanBeDone()
        {
            World world = Home(false, With(Aya, LoveStage.Couple));
            var notices = new List<string>();
            world.Message += notices.Add;
            Assert.IsFalse(world.Love.IsOpen);
            foreach (Neighbour person in Neighbour.All)
            {
                Assert.IsFalse(world.Love.CanLove(person));
                Assert.IsEmpty(world.Love.ActsFor(person));
                Assert.AreEqual("", world.Love.LabelOf(person));
                Assert.IsNull(world.Love.TitleFor(person));
                Assert.AreEqual(0f, world.Love.HeartOf(person));
                foreach (LoveAct act in LoveAct.All)
                {
                    Assert.IsFalse(world.Love.Do(act, person));
                    world.Love.Settle(act, person);
                }
                foreach (DatePlace place in DatePlace.All) Assert.IsFalse(world.Love.Date(person, place));
                Assert.IsFalse(world.Love.BreakUp(person));
            }
            foreach (string wish in new[] { "tete_a_tete", "oui", "changer_idees" }) world.Inspire(wish);
            Assert.IsNull(world.Love.Pending());
            Assert.IsEmpty(notices, "même un refus ne dit rien");
            Pass(world, 12 * Day);
            foreach (ActiveWish wish in world.Wishes) Assert.IsFalse(wish.Wish.Id == "tete_a_tete" || wish.Wish.Id == "oui" || wish.Wish.Id == "changer_idees");
            foreach (QuarterNews news in world.Quarter.News) Assert.Less((int)news.Kind, (int)NewsKind.Together);
        }

        [Test]
        public void Save_NeverOpensLove()
        {
            World copy = World.Load(Abidjan.City, Home(true, With(Aya, LoveStage.Couple)).Save(), 1);
            Assert.IsFalse(copy.Love.IsOpen, "seul le compte le dit");
        }

        [Test]
        public void Family_AndChildren_AreNeverPossible()
        {
            World world = Home();
            foreach (Neighbour parent in Neighbour.Family)
            {
                Assert.IsFalse(world.Love.CanLove(parent), parent.Name);
                Assert.IsEmpty(world.Love.ActsFor(parent));
                foreach (LoveAct act in LoveAct.All) Assert.IsFalse(world.Love.Do(act, parent));
                foreach (DatePlace place in DatePlace.All) Assert.IsFalse(world.Love.Date(parent, place));
            }
            Assert.IsFalse(world.Love.CanLove(null));
            Assert.IsFalse(world.Love.CanLove(new Neighbour { Id = "petit", Name = "Petit", Character = new string[0] }), "pas dit adulte");
            Moussa.IsAdult = false;
            try
            {
                Assert.IsFalse(world.Love.CanLove(Moussa));
                Assert.IsEmpty(world.Love.ActsFor(Moussa));
            }
            finally { Moussa.IsAdult = true; }
            foreach (Neighbour person in Neighbour.All) Assert.IsTrue(world.Love.CanLove(person), person.Name);
        }

        [Test]
        public void MarriedOrPromised_AreNeverPossible()
        {
            World world = Home(true, data =>
            {
                With(Aya, LoveStage.None, 50f)(data);
                data.quarter.spouses[RankOf(Aya)] = RankOf(Koffi);
                data.quarter.spouses[RankOf(Koffi)] = RankOf(Aya);
            });
            foreach (Neighbour person in new[] { Aya, Koffi })
            {
                Assert.IsFalse(world.Love.CanLove(person));
                Assert.IsFalse(world.Love.Do(Act(LoveAct.Confess), person));
                Assert.IsFalse(world.Love.Date(person, DatePlace.All[0]));
            }
            World promised = Home();
            promised.Quarter.Engage(RankOf(Aya), RankOf(Koffi));
            Assert.IsFalse(promised.Love.CanLove(Aya));
            Assert.IsFalse(promised.Love.CanLove(Koffi));
        }

        [Test]
        public void Partner_NeverMarriesANeighbour()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                World world = Home(true, With(Aya, LoveStage.Couple), seed);
                for (int day = 0; day < 200; day++) world.Quarter.NewDay(true);
                Assert.IsNull(world.Quarter.SpouseOf(Aya));
                Assert.IsFalse(world.Quarter.IsPromised(Aya));
            }
        }

        [Test]
        public void AnyoneFree_WomanOrMan_CanBeChosen()
        {
            foreach (Neighbour person in new[] { Aya, Koffi })
            {
                World world = Until(LoveAct.Together, person, With(person, LoveStage.None), each => each.Love.Partner != null);
                Assert.AreSame(person, world.Love.Partner);
                Assert.AreEqual(LoveStage.Couple, world.Love.Stage);
            }
        }

        // ---------------------------------------------------------------- Pas à pas

        [Test]
        public void Steps_CannotBeSkipped()
        {
            World world = Home(true, data => data.bonds[RankOf(Aya)].friendship = 70f);
            Assert.AreEqual("Soyez d'abord amis proches", world.Love.WhyCannot(Act(LoveAct.Confess), Aya));
            Assert.AreEqual("Sortez d'abord ensemble", world.Love.WhyCannot(Act(LoveAct.Together), Aya));
            foreach (string id in new[] { LoveAct.Hands, LoveAct.Hug, LoveAct.Kiss, LoveAct.Home, LoveAct.Propose })
            {
                Assert.IsNotNull(world.Love.WhyCannot(Act(id), Aya), id);
                world.Love.Settle(Act(id), Aya);
            }
            Assert.AreEqual("Avoue d'abord ton faible", world.Love.WhyCannotDate(Aya, DatePlace.All[0]));
            Assert.IsNull(world.Love.Partner);
            Assert.AreEqual(0f, world.Love.HeartOf(Aya));
        }

        [Test]
        public void Neighbour_MaySayNo_AndIsAskedOncePerDay()
        {
            int yes = 0, no = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                World world = Home(true, null, seed);
                world.Love.Settle(Act(LoveAct.Confess), Neighbour.Find("yao"));
                if (world.Love.HeartOf(Neighbour.Find("yao")) > 0f) yes++;
                else no++;
                Assert.AreEqual("Déjà fait aujourd'hui", world.Love.WhyCannot(Act(LoveAct.Confess), Neighbour.Find("yao")));
            }
            Assert.Greater(yes, 0);
            Assert.Greater(no, yes, "un solitaire pessimiste se laisse prier");
        }

        [Test]
        public void Confess_IsSaidFaceToFace()
        {
            World world = Home();
            Assert.IsFalse(world.Love.Do(Act(LoveAct.Confess), Aya), "elle n'est pas là");
            Assert.IsTrue(world.Neighbours.Invite(world.Neighbours.Find("aya")));
            Assert.IsTrue(world.Love.Do(Act(LoveAct.Confess), Aya));
            Pass(world, 60);
            Assert.AreEqual("Déjà fait aujourd'hui", world.Love.WhyCannot(Act(LoveAct.Confess), Aya));
        }

        [Test]
        public void Date_IsPaid_AsksAQuestion_AndCounts([Values(0, 1, 2, 3)] int place)
        {
            World world = null;
            for (int seed = 1; seed < 30; seed++)
            {
                world = Home(true, With(Aya, LoveStage.None, 40f, love => love.outings[RankOf(Aya)] = 0), seed);
                Assert.IsNull(world.Love.WhyCannotDate(Aya, DatePlace.All[place]));
                if (world.Love.Date(Aya, DatePlace.All[place])) break;
                Assert.AreEqual("Déjà demandé aujourd'hui", world.Love.WhyCannotDate(Aya, DatePlace.All[place]));
            }
            int money = world.Money;
            Pass(world, 20);
            Assert.AreEqual(money - DatePlace.All[place].Activity.Cost, world.Money);
            Assert.AreEqual(SimState.Away, world.Player.State);
            Assert.IsNotNull(world.PendingEvent);
            Assert.IsTrue(LifeEvents.IsLove(world.PendingEvent));
            StringAssert.DoesNotContain("{", world.Quarter.Fill(world.PendingEvent.Title) + world.Quarter.Fill(world.PendingEvent.Text));
            float before = world.Love.HeartOf(Aya);
            Assert.IsTrue(world.Answer(world.PendingEvent.Choices[0]));
            Assert.AreNotEqual(before, world.Love.HeartOf(Aya));
            Pass(world, DatePlace.All[place].Activity.Minutes);
            Assert.IsNull(world.Love.WhyCannot(Act(LoveAct.Confess), Aya));
            Assert.AreNotEqual("Sortez d'abord ensemble", world.Love.WhyCannot(Act(LoveAct.Together), Aya));
            Assert.IsNotNull(Activity.Find(DatePlace.All[place].Activity.Id), "le téléphone doit pouvoir la montrer");
        }

        [Test]
        public void Reply_DependsOnTheirCharacter()
        {
            float funny = 0f, caring = 0f;
            for (int seed = 1; seed <= 80; seed++)
                foreach (LoveTone tone in new[] { LoveTone.Funny, LoveTone.Caring })
                {
                    World world = Home(true, With(Aya, LoveStage.None, 40f, love => love.sceneWith = RankOf(Aya)), seed);
                    world.Love.Reply(tone);
                    if (tone == LoveTone.Funny) funny += world.Love.HeartOf(Aya);
                    else caring += world.Love.HeartOf(Aya);
                }
            Assert.Greater(funny, caring, "Aya est drôle et têtue");
        }

        [Test]
        public void Gestures_AreShown_AndOnlyTenderOnes()
        {
            var shown = new List<Gesture>();
            for (int seed = 1; seed <= 20; seed++)
            {
                World world = Home(true, With(Aya, LoveStage.Couple), seed);
                world.Love.Shown += (person, gesture) =>
                {
                    Assert.AreSame(Aya, person);
                    shown.Add(gesture);
                };
                foreach (LoveAct act in LoveAct.All)
                    if (act.Gesture != null) world.Love.Settle(act, Aya);
            }
            foreach (Gesture gesture in new[] { Gesture.HoldHand, Gesture.Hug, Gesture.CheekKiss }) Assert.IsTrue(shown.Contains(gesture), gesture.ToString());
            Assert.IsTrue(shown.TrueForAll(gesture => gesture >= Gesture.HoldHand));
        }

        [Test]
        public void MovingIn_UsesTheHousehold()
        {
            World world = Until(LoveAct.Home, Aya, With(Aya, LoveStage.Couple), each => each.Household.Has(Aya));
            Assert.AreEqual(1, world.Household.All.Count);
            Assert.IsFalse(world.Love.ActsFor(Aya).Contains(Act(LoveAct.Home)));
        }

        [Test]
        public void Engagement_ThenWedding_WaitsForAYes()
        {
            World world = Until(LoveAct.Propose, Aya, With(Aya, LoveStage.Couple, 95f), each => each.Love.Stage == LoveStage.Engaged);
            Assert.AreEqual("ta fiancée", world.Love.TitleFor(Aya));
            Assert.GreaterOrEqual(world.Love.DaysToWedding, 3);
            Assert.AreEqual(NewsKind.Betrothed, world.Quarter.News[0].Kind);

            World due = Home(true, With(Aya, LoveStage.Engaged, 95f, love => love.weddingDay = 6));
            due.Tick(1f);
            Assert.AreEqual(LifeEvents.LoveWedding, due.PendingEvent.Id);
            StringAssert.Contains("Koffi", due.Quarter.Fill(due.PendingEvent.Text), "le quartier est invité");
            Assert.IsTrue(due.Answer(due.PendingEvent.Choices[0]));
            Assert.AreEqual(LoveStage.Engaged, due.Love.Stage, "sans oui, personne n'est marié");
            Assert.Greater(due.Love.DaysToWedding, 0);

            foreach (int choice in new[] { 1, 2 })
            {
                World wed = Home(true, With(Aya, LoveStage.Engaged, 95f, love => love.weddingDay = 6));
                wed.Tick(1f);
                int money = wed.Money;
                Assert.IsTrue(wed.Answer(wed.PendingEvent.Choices[choice]));
                Assert.AreEqual(LoveStage.Married, wed.Love.Stage);
                Assert.AreEqual(choice == 1 ? 0 : Love.PartyCost, money - wed.Money);
                Assert.AreEqual("ta femme", wed.Love.TitleFor(Aya));
                Assert.AreEqual(NewsKind.Wed, wed.Quarter.News[0].Kind);
                Assert.IsNull(wed.Love.Pending());
            }
        }

        // ---------------------------------------------------------------- Disputes et rupture

        [Test]
        public void Neglect_MakesAQuarrel_AndExcusesEndIt()
        {
            World world = null;
            for (int seed = 1; seed < 60; seed++)
            {
                world = Home(true, With(Aya, LoveStage.Couple, 90f, love => love.careDay = 0), seed);
                world.Love.NewDay(true);
                if (world.Love.Pending() != null) break;
            }
            LifeEvent quarrel = world.Love.Pending();
            Assert.AreEqual(LifeEvents.LoveQuarrel, quarrel.Id);
            Bond bond = world.Neighbours.Find("aya");
            Assert.IsTrue(world.Neighbours.IsUpset(bond));
            Assert.AreEqual("Excuse-toi d'abord", world.Love.WhyCannot(Act(LoveAct.Hug), Aya));
            world.StartEvent(quarrel);
            StringAssert.Contains("mot gentil", world.Quarter.Fill(quarrel.Text));
            for (int day = 0; day < 40 && world.Neighbours.IsUpset(bond); day++) world.Love.MakeUp(0.65);
            Assert.IsFalse(world.Neighbours.IsUpset(bond));
            Assert.AreSame(Aya, world.Love.Partner, "une dispute n'est pas une rupture");
        }

        [Test]
        public void Quarrel_ForgottenDuringAnAbsence_DoesNotBlockTheWedding()
        {
            World world = Home(true, With(Aya, LoveStage.Engaged, 90f, love => { love.weddingDay = 1; love.quarrel = 1; }));
            Assert.IsFalse(world.Neighbours.IsUpset(world.Neighbours.Find("aya")), "le temps a passé");
            world.AdvanceTo((world.Clock.Day - 1) * Day + 11 * 60 + (world.Clock.HourOfDay >= 11f ? Day : 0), true);
            for (int i = 0; i < 48 && world.Love.Pending()?.Id != LifeEvents.LoveWedding; i++) world.AdvanceTo(world.Clock.TotalMinutes + 30, true);
            Assert.AreEqual(LifeEvents.LoveWedding, world.Love.Pending()?.Id);
        }

        [Test]
        public void Absence_IsNotNeglect()
        {
            World world = Home(true, With(Aya, LoveStage.Couple, 40f));
            world.AdvanceTo(world.Clock.TotalMinutes + 30 * Day, false);
            Assert.AreSame(Aya, world.Love.Partner);
            Assert.AreEqual(40f, world.Love.HeartOf(Aya));
        }

        [Test]
        public void BreakUp_IsFree_AtAnyStage([Values(LoveStage.Couple, LoveStage.Engaged, LoveStage.Married)] LoveStage stage)
        {
            World world = Home(true, With(Aya, stage));
            world.Household.MoveIn(Aya);
            int money = world.Funds;
            Assert.IsFalse(world.Love.BreakUp(Koffi), "ce n'est pas lui");
            Assert.IsTrue(world.Love.BreakUp(Aya));
            Assert.IsFalse(world.Love.BreakUp(Aya), "une seule fois");
            Assert.AreEqual(money, world.Funds);
            Assert.IsNull(world.Love.Partner);
            Assert.AreEqual(LoveStage.None, world.Love.Stage);
            Assert.IsTrue(world.Household.Find(Aya).IsLeaving);
            Assert.AreEqual("peine", world.Feelings.Now[0].Emotion.Id);
            Assert.AreEqual("Laisse passer un peu de temps", world.Love.WhyCannot(Act(LoveAct.Confess), Aya));
            Pass(world, 6 * Day);
            Assert.IsFalse(world.Feelings.Now.Exists(feeling => feeling.Emotion.Id == "peine"), "la peine passe");
            Assert.IsFalse(world.Household.Has(Aya));
            Assert.AreNotEqual("Laisse passer un peu de temps", world.Love.WhyCannot(Act(LoveAct.Confess), Aya));
        }

        [Test]
        public void OnlyOnePartner()
        {
            World world = Home(true, With(Aya, LoveStage.Couple));
            Assert.IsEmpty(world.Love.ActsFor(Koffi));
            Assert.AreEqual("Tu es déjà en couple", world.Love.WhyCannot(Act(LoveAct.Confess), Koffi));
            Assert.AreEqual("Tu es déjà en couple", world.Love.WhyCannotDate(Koffi, DatePlace.All[0]));
        }

        // ---------------------------------------------------------------- Sauvegarde et paquets

        [Test]
        public void Love_SurvivesASave_AndReachesThePhone()
        {
            World world = Home(true, With(Aya, LoveStage.Engaged, 77f, love => { love.weddingDay = 13; love.quarrel = 1; }));
            SaveData data = world.Save();
            World copy = World.Load(Abidjan.City, data, 1);
            copy.Love.Open();
            byte[] packet = new PacketWriter(ServerMessage.Love).AddLove(data.love).ToArray();
            var reader = new PacketReader(packet, packet.Length);
            Assert.AreEqual((byte)ServerMessage.Love, reader.Byte());
            World phone = Home(true);
            phone.ShowLove(reader.Love());
            Assert.Throws<System.IO.EndOfStreamException>(() => reader.Byte(), "tout est lu");
            foreach (World each in new[] { copy, phone })
            {
                Assert.AreSame(Aya, each.Love.Partner);
                Assert.AreEqual(LoveStage.Engaged, each.Love.Stage);
                Assert.AreEqual(77f, each.Love.HeartOf(Aya));
                Assert.AreEqual(world.Love.DaysToWedding, each.Love.DaysToWedding);
                Assert.AreEqual(world.Love.LabelOf(Aya), each.Love.LabelOf(Aya));
            }
        }

        [Test]
        public void OldSave_StartsWithoutLove()
        {
            foreach (SaveData.LoveState old in new[] { null, new SaveData.LoveState() })
            {
                World world = Home(true, data => data.love = old);
                Assert.IsNull(world.Love.Partner);
                Assert.IsNull(world.Love.WhyCannot(Act(LoveAct.Confess), Aya));
            }
        }

        [Test]
        public void Orders_StayTheSame()
        {
            Assert.AreEqual("avouer,ensemble,main,calin,bisou,habiter,fiancer", string.Join(",", new List<LoveAct>(LoveAct.All).ConvertAll(act => act.Id)));
            Assert.AreEqual("maquis,bassam,balade,cinema", string.Join(",", new List<DatePlace>(DatePlace.All).ConvertAll(place => place.Activity.Id)));
            foreach (DatePlace place in DatePlace.All)
                foreach (string scene in place.Scenes) Assert.IsNotNull(LifeEvents.Find(scene), scene);
        }
    }
}
