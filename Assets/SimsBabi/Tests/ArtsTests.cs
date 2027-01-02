using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Core.Tests
{
    /// <summary>Écrivain, peintre, notoriété et stars du jeu.</summary>
    public class ArtsTests
    {
        const double Day = GameClock.MinutesPerDay;
        static readonly Cell Seat = new Cell(4, 7);

        static World NewWorld(string tool = "desk", int seed = 1)
        {
            var world = new World(Abidjan.City, "Aya", seed, start: new StartPoint { Money = 2000000, Education = Education.Bac });
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio));
            Assert.IsTrue(world.TryBuy(FurnitureCatalog.All.First(item => item.Id == tool), Seat, 0));
            return world;
        }

        static int RankOf(World world, Craft craft)
        {
            IReadOnlyList<FurnitureUse> uses = FurnitureUse.Of(world.FurnitureAt(Seat).Definition);
            for (int i = 0; i < uses.Count; i++)
                if (uses[i].Craft == craft) return i;
            Assert.Fail($"{craft} n'est pas proposé");
            return -1;
        }

        /// <summary>Il s'y met, et on attend qu'il ait fini ; il s'y remet s'il s'est arrêté.</summary>
        static void Practice(World world, Craft craft, Func<bool> isDone)
        {
            int rank = RankOf(world, craft);
            for (int i = 0; i < 3000 && !isDone(); i++)
            {
                for (int need = 0; need < Needs.Count; need++) world.Player.Needs[(NeedType)need] = 90f;
                if (world.Player.State == SimState.Idle) world.Player.Command(SimOrder.Use(world.FurnitureAt(Seat), false, rank));
                world.Tick(1f);
            }
            Assert.IsTrue(isDone(), $"{craft} ne finit jamais");
        }

        static void Skip(World world, double days) => world.AdvanceTo(world.Clock.TotalMinutes + days * Day, false);

        static Work Finished(World world, Art art, float quality, string title)
        {
            Assert.IsNull(world.Arts.Start(art, 0, 1, title, "Une histoire."));
            Work work = world.Arts.Making(art);
            work.stage = WorkStage.Ready;
            work.quality = quality;
            return work;
        }

        [Test]
        public void Song_IsMixedAtTheComputer_WithoutAStudioAtHome()
        {
            World world = NewWorld();
            Work song = Finished(world, Art.Song, 0.4f, "Babi la nuit");
            Furniture computer = world.FurnitureAt(Seat);
            Assert.AreSame(computer, world.ToolFor(Craft.Mix, computer));
            Assert.IsNull(world.ToolFor(Craft.Sing, computer), "on n'enregistre pas sans micro");
            Practice(world, Craft.Mix, () => song.isReread);
            Assert.Greater(song.quality, 0.4f);
        }

        [Test]
        public void Tool_IsFoundElsewhereAtHome_WhenTheTouchedOneCannot()
        {
            World world = NewWorld("easel");
            Furniture easel = world.FurnitureAt(Seat);
            Assert.AreSame(easel, world.ToolFor(Craft.Paint, null));
            Furniture other = world.ToolFor(Craft.Mix, easel);
            Assert.IsTrue(other == null || FurnitureUse.RankOf(other.Definition, Craft.Mix) >= 0);
        }

        [Test]
        public void Book_IsWrittenAtTheComputer_ThenSold()
        {
            World world = NewWorld();
            Assert.AreEqual("Choisis d'abord le titre de ton livre.", world.WhyCannotUse(world.FurnitureAt(Seat), null, FurnitureUse.At(world.FurnitureAt(Seat).Definition, RankOf(world, Craft.Write))));
            Assert.IsNull(world.Arts.Start(Art.Book, 1, 0, "Le taxi jaune", "Un chauffeur cherche son frère."));
            Assert.IsNotNull(world.Arts.Start(Art.Book, 1, 0, "Un autre", ""), "un seul à la fois");
            Work work = world.Arts.Works[0];
            double before = world.Clock.TotalMinutes;
            Practice(world, Craft.Write, () => work.stage == WorkStage.Ready);
            Assert.GreaterOrEqual(world.Clock.TotalMinutes - before, work.Kind.Sizes[0].Minutes);
            Assert.Greater(world.Skills.Progress(Skill.Writing), 0f);
            float rough = work.quality;
            Practice(world, Craft.Reread, () => work.isReread);
            Assert.Greater(work.quality, rough);

            Assert.IsNotNull(world.Arts.Send(work.id, "cahiers", true), "pas encore imprimé");
            Assert.IsNull(world.Arts.Send(work.id, "seul", false));
            Assert.AreEqual(WorkStage.Out, work.stage);
            Skip(world, Arts.VerdictDay - 1);
            Assert.AreEqual(Reception.Unknown, work.Seen, "le public hésite encore");
            Assert.AreEqual(0, work.earned);
            Skip(world, 1.1);
            Assert.AreNotEqual(Reception.Unknown, work.Seen);
            Assert.AreEqual(1, world.Arts.Fame.Notes.Count);
            Skip(world, Arts.SellDays);
            Assert.AreEqual(WorkStage.Done, work.stage);
            Assert.AreEqual(work.target, work.sold);
            Assert.AreEqual((long)work.sold * work.price / 2, work.earned, 2);
        }

        [Test]
        public void Book_IsPrintedThenPosted_AndThePublisherAnswers()
        {
            World world = NewWorld("printer_stand");
            Work work = Finished(world, Art.Book, 0.9f, "La cour commune");
            int money = world.Funds;
            Practice(world, Craft.Print, () => work.stage == WorkStage.Printed);
            Assert.AreEqual(money - Arts.PaperPrice, world.Funds);
            Assert.IsNull(world.Arts.Send(work.id, "cahiers", true));
            Assert.AreEqual(money - Arts.PaperPrice - Arts.StampPrice, world.Funds);
            Assert.IsNotNull(world.Arts.Drop(work.id), "il n'est plus chez lui");
            Skip(world, 3.1);
            Assert.That(work.stage, Is.EqualTo(WorkStage.Accepted).Or.EqualTo(WorkStage.Out).Or.EqualTo(WorkStage.Printed));
            Assert.IsNotEmpty(work.word);
        }

        [Test]
        public void Publisher_TakesGoodBooks_AndRefusesPoorOnes_OnceForAll()
        {
            int good = 0, poor = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                World world = NewWorld(seed: seed);
                Work work = Finished(world, Art.Book, seed % 2 == 0 ? 0.9f : 0.2f, "Essai");
                Assert.IsNull(world.Arts.Send(work.id, "fromager", false));
                Skip(world, 2.1);
                if (work.stage >= WorkStage.Accepted) { if (seed % 2 == 0) good++; else poor++; }
                else Assert.IsNotNull(world.Arts.Send(work.id, "fromager", false), "déjà refusé");
            }
            Assert.Greater(good, 15);
            Assert.Less(poor, 5);
        }

        [Test]
        public void Canvas_IsPainted_AndAPasserBuysIt()
        {
            World world = NewWorld("easel");
            int money = world.Funds;
            Assert.IsNull(world.Arts.Start(Art.Painting, 2, 0, "Lagune du soir", ""));
            Work work = world.Arts.Works[0];
            Assert.AreEqual(money - work.Kind.Sizes[0].Cost, world.Funds);
            Practice(world, Craft.Paint, () => work.stage == WorkStage.Ready);
            Practice(world, Craft.Retouch, () => work.isReread);
            Assert.IsNull(world.Arts.Send(work.id, "route", false));
            Skip(world, 7);
            Assert.AreEqual(WorkStage.Done, work.stage, "au sixième jour, quelqu'un marchande");
            Assert.Greater(work.earned, 0);
            Assert.Greater(world.Arts.Fame.Points, 0f);
        }

        [Test]
        public void Gallery_OpensWithThreeCanvases_AndSplitsThePrice()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                World world = NewWorld("easel", seed);
                var shown = new List<Work>();
                for (int i = 0; i < Arts.CanvasesToOpen; i++)
                {
                    shown.Add(Finished(world, Art.Painting, 0.95f, "Toile " + i));
                    Assert.IsNull(world.Arts.Send(shown[i].id, "galerie", false));
                }
                Skip(world, 2.1);
                if (shown.Any(work => work.stage != WorkStage.Accepted)) continue;
                Assert.GreaterOrEqual(world.Arts.OpensAt, world.Clock.TotalMinutes);
                Assert.AreEqual(18 * 60, world.Arts.OpensAt % Day, 0.01);
                Skip(world, 2.1);
                Assert.Less(world.Arts.OpensAt, 0);
                Assert.IsTrue(shown.All(work => work.stage == WorkStage.Done || work.stage == WorkStage.Ready), "vendue, ou rendue");
                foreach (Work work in shown.Where(work => work.stage == WorkStage.Done)) Assert.AreEqual(work.price / 2, work.earned);
                Assert.AreEqual(1, world.Arts.Fame.Notes.Count, "un vernissage, une seule critique");
                return;
            }
            Assert.Fail("la galerie n'a jamais pris trois toiles");
        }

        [Test]
        public void Reception_FollowsTheQuality_ButStaysOpen()
        {
            int[] Count(float quality)
            {
                var count = new int[6];
                for (int i = 0; i < 1000; i++) count[(int)Arts.Draw(quality, (i + 0.5) / 1000)]++;
                return count;
            }
            Assert.AreEqual(new[] { 0, 200, 350, 300, 120, 30 }, Count(0.5f));
            int[] low = Count(0.1f), high = Count(0.95f);
            Assert.Less(high[1], 60, "presque jamais un bide");
            Assert.Less(low[5], 10, "presque jamais un phénomène");
            Assert.Greater(low[4], 0);
            Assert.Greater(high[5], 100);
        }

        [Test]
        public void Fame_FallsInSilence_ButAStarIsNeverForgotten()
        {
            World world = NewWorld();
            Fame fame = world.Arts.Fame;
            Assert.AreEqual("Inconnu", Fame.TitleOf(fame.Stars));
            fame.OnRelease();
            fame.Change(40f, 10f, "Un succès");
            Assert.AreEqual(3, fame.Stars);
            Skip(world, 13);
            Assert.AreEqual(40f, fame.Points, 0.01f);
            Skip(world, 10);
            Assert.Less(fame.Points, 40f);
            fame.Change(60f, 0f, "Un phénomène");
            Assert.AreEqual(5, fame.Stars);
            fame.Change(-1000f, -1000f, "Le silence");
            Assert.AreEqual(2, fame.Stars, "une vraie star ne retombe jamais à zéro");
            Assert.AreEqual(-Fame.MostImage, fame.Image);
        }

        [Test]
        public void Arts_SurviveSaving_AndThePacketKeepsTheSecret()
        {
            World world = NewWorld();
            Work work = Finished(world, Art.Book, 0.7f, "Minuit");
            Assert.IsNull(world.Arts.Send(work.id, "seul", false));
            world.Arts.Fame.Change(6f, 3f, "Un début");
            World again = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(1, again.Arts.Fame.Stars);
            Assert.AreEqual(work.reception, again.Arts.Works[0].reception);

            byte[] packet = new PacketWriter(ServerMessage.Arts).AddArts(world.Save()).ToArray();
            var reader = new PacketReader(packet, packet.Length);
            reader.Byte();
            ArtsState seen = reader.Arts().arts;
            Assert.IsTrue(reader.IsAtEnd);
            Assert.AreEqual(Reception.Unknown, seen.works[0].reception, "l'accueil reste secret");
            Assert.AreEqual(0, seen.works[0].target);
            Assert.AreEqual(("Minuit", "Une histoire.", "seul"), (seen.works[0].title, seen.works[0].about, seen.works[0].outlet));
            Assert.AreEqual("Un début", seen.notes[0].text);
        }

        [Test]
        public void StarCast_AlwaysTellsTheSameStory()
        {
            double now = SharedTime.At(new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc));
            List<StarRow> rows = StarCast.Rows(now).ToList();
            Assert.AreEqual(StarCast.Count, rows.Count);
            Assert.IsTrue(rows.All(row => row.Stars >= 1), "toutes sont connues");
            Assert.AreEqual(rows.Select(row => row.Fame), StarCast.Rows(now).Select(row => row.Fame));
            List<StarWork> news = StarCast.Since(now, 72).ToList(), soon = StarCast.Soon(now, 30).ToList();
            Assert.Greater(news.Count, 8);
            Assert.Greater(soon.Count, 2);
            Assert.IsTrue(news.All(work => work.At <= now && work.Title.Length > 0));
            Assert.IsTrue(soon.All(work => work.At > now && work.Reception == Reception.Unknown && work.Count.Length == 0));
            StarCard card = StarCast.CardOf(StarCast.IdOf(0), now);
            Assert.AreEqual(StarCard.Shown, card.Works.Count);
            Assert.AreEqual(card.Works.Count, card.Works.Select(work => work.Title).Distinct().Count(), "aucun titre répété d'affilée");
            Assert.IsNull(StarCast.CardOf("star-99", now));
            // Un verdict rendu ne change plus.
            StarWork known = news.First(work => work.Reception != Reception.Unknown);
            Assert.AreEqual(known.Reception, StarCast.Since(now + 5 * Day, 90).First(work => work.StarId == known.StarId && work.At == known.At).Reception);
        }
    }
}
