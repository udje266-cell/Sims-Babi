using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Core.Tests
{
    /// <summary>Musique, cinéma, humour et les autres métiers de scène.</summary>
    public class ShowTests
    {
        static World Star(float fame = 0f, int money = 3000000)
        {
            var world = new World(Abidjan.City, "Aya", 1, start: new StartPoint { Money = money, Education = Education.Bac });
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio));
            if (fame > 0f) world.Arts.Fame.Change(fame, 0f, "essai");
            return world;
        }

        static Work Made(World world, Art art, WorkStage stage, float quality = 0.6f)
        {
            Assert.IsNull(world.Arts.Start(art, 0, 0, "Babi la nuit", "Une histoire.", Groove.Of(0)));
            Work work = world.Arts.Making(art);
            work.stage = stage;
            work.quality = quality;
            if (stage == WorkStage.Out) work.outlet = Outlet.All.First(one => one.Art == art).Id;
            return work;
        }

        /// <summary>Joue la bonne réponse, la moyenne ou la mauvaise, à chaque moment.</summary>
        static float Play(ShowKind kind, int answer)
        {
            var run = new ShowRun(kind, new Random(4));
            while (!run.IsOver)
            {
                string wanted = ShowMoment.Of(kind.Genre).First(one => one.Text == run.Text).Answers[answer];
                run.Play(Enumerable.Range(0, ShowRun.Answers).First(rank => run.AnswerAt(rank) == wanted));
            }
            return run.FinalScore;
        }

        [Test]
        public void EveryShow_HasItsMoments_ItsPlace_AndItsMark()
        {
            foreach (ShowKind kind in ShowKind.All.Concat(new[] { ShowKind.Cinema, ShowKind.Friend }))
            {
                Assert.IsTrue(StreetMap.Of(kind.Plan).Places.Any(place => place.Task?.Id == kind.Mark), $"{kind.Name} : aucune place « {kind.Mark} » dans {kind.Plan}");
                Assert.AreEqual(kind, ShowKind.Find(kind.Id));
                if (kind == ShowKind.Cinema) continue;
                List<ShowMoment> moments = ShowMoment.Of(kind.Genre);
                Assert.GreaterOrEqual(moments.Count, ShowRun.Moments, kind.Name);
                foreach (ShowMoment moment in moments) Assert.AreEqual(ShowRun.Answers, moment.Answers.Distinct().Count(), moment.Text);
                Assert.AreEqual(1f, Play(kind, 0), 0.001f, kind.Name);
                Assert.AreEqual(0f, Play(kind, 2), 0.001f, kind.Name);
            }
            Assert.AreEqual(ShowKind.All.Count, ShowKind.All.Select(kind => kind.Id).Distinct().Count());
        }

        [Test]
        public void Concert_NeedsASongOut_AndARest()
        {
            World world = Star();
            ShowKind maquis = ShowKind.Find("maquis"), palace = ShowKind.Find("palais");
            Work song = Made(world, Art.Song, WorkStage.Ready);
            Assert.AreEqual("Sors d'abord une chanson.", world.Arts.WhyCannotPlay(maquis, song));
            song.stage = WorkStage.Out;
            song.outlet = Outlet.All.First(one => one.Art == Art.Song).Id;
            Assert.IsNotNull(world.Arts.WhyCannotPlay(palace, song), "deux étoiles d'abord");
            int before = world.Funds;
            Assert.IsNull(world.Arts.BeginShow(maquis, song));
            Assert.AreEqual(before - maquis.Hire, world.Funds);
            float fame = world.Arts.Fame.Points;
            ShowResult result = world.Arts.EndShow(maquis, song, 1f);
            Assert.Greater(result.Crowd, 0);
            Assert.LessOrEqual(result.Crowd, maquis.Seats);
            Assert.AreEqual(before - maquis.Hire + result.Pay, world.Funds);
            Assert.Greater(world.Arts.Fame.Points, fame);
            Assert.IsNotNull(world.Arts.BeginShow(maquis, song), "sa voix doit se reposer");
            world.AdvanceTo(world.Clock.TotalMinutes + (maquis.Rest + 1) * GameClock.MinutesPerDay, false);
            Assert.IsNull(world.Arts.WhyCannotPlay(maquis, song));
        }

        [Test]
        public void Show_PlayedBadly_PaysLess_AndHurts()
        {
            ShowResult Evening(float played)
            {
                World world = Star(20f);
                Work song = Made(world, Art.Song, WorkStage.Out);
                Assert.IsNull(world.Arts.BeginShow(ShowKind.Find("maquis"), song));
                return world.Arts.EndShow(ShowKind.Find("maquis"), song, played);
            }
            ShowResult good = Evening(1f), bad = Evening(0f);
            Assert.Greater(good.Pay, bad.Pay);
            Assert.Less(bad.Fame, 0f);
        }

        [Test]
        public void NoEvening_MakesAMillionaireOfABeginner()
        {
            foreach (ShowKind kind in ShowKind.All)
            {
                int most = kind.Seats > 0 ? (int)((long)kind.Seats * kind.Ticket * kind.Percent / 100) - kind.Hire : (int)(kind.Fee * 1.2f);
                if (kind.Stars == 0) Assert.LessOrEqual(most, 60000, kind.Name);
                if (most >= 1000000) Assert.GreaterOrEqual(kind.Stars, 4, kind.Name);
            }
        }

        [Test]
        public void Film_IsWritten_Shot_ThenCut()
        {
            World world = Star();
            Work film = Made(world, Art.Film, WorkStage.Ready, 0.5f);
            ShowKind shoot = ShowKind.Find("tournage");
            int before = world.Funds, cost = Arts.HireOf(shoot, film);
            Assert.Greater(cost, 0);
            Assert.IsNull(world.Arts.BeginShow(shoot, film));
            Assert.AreEqual(before - cost, world.Funds);
            world.Arts.EndShow(shoot, film, 1f, new List<Partner> { new Partner { id = "b", name = "Binta", percent = Arts.CastPercent } });
            Assert.IsTrue(film.isShot);
            Assert.AreEqual(1, film.partners.Count);
            Assert.IsNotNull(world.Arts.WhyCannotPlay(shoot, film), "on ne tourne pas deux fois le même film");
        }

        [Test]
        public void Skit_WearsOut_AfterThreeEvenings()
        {
            World world = Star();
            Work skit = Made(world, Art.Skit, WorkStage.Ready);
            ShowKind night = ShowKind.Find("rire1");
            for (int i = 0; i < Arts.MostPlays; i++)
            {
                world.Player.Needs[NeedType.Energy] = 90f;
                Assert.IsNull(world.Arts.BeginShow(night, skit), $"soir {i + 1}");
                world.Arts.EndShow(night, skit, 0.8f);
                world.AdvanceTo(world.Clock.TotalMinutes + (night.Rest + 1) * GameClock.MinutesPerDay, false);
            }
            Assert.AreEqual(WorkStage.Done, skit.stage);
        }

        [Test]
        public void Groove_StartsRight_AndRewardsATouch()
        {
            for (int style = 0; style < Groove.Genres.Length; style++)
            {
                float model = Groove.ScoreOf(style, Groove.Of(style));
                Assert.GreaterOrEqual(model, 0.5f, Groove.Genres[style]);
                int best = Enumerable.Range(0, Groove.Tracks * Groove.Steps).Max(pad => (int)(1000f * Groove.ScoreOf(style, Groove.Of(style) ^ 1 << pad)));
                Assert.Greater(best, (int)(1000f * model), Groove.Genres[style]);
                Assert.Greater(Groove.BeatOf(style), 100);
            }
            Assert.Less(Groove.ScoreOf(0, 0), 0.2f);
            Assert.Less(Groove.ScoreOf(0, -1), 0.5f, "tout allumé, ce n'est plus un rythme");
        }

        [Test]
        public void Beat_SoldToAPlayer_KeepsItsShare()
        {
            World maker = Star(), singer = Star();
            Work beat = Made(maker, Art.Beat, WorkStage.Ready, 0.7f);
            beat.stage = WorkStage.Out;
            beat.outlet = Outlet.PlayersMarket;
            beat.price = 20000;
            int before = maker.Funds;
            Work sold = maker.Arts.SellBeat(beat.id, "Koffi");
            Assert.IsNotNull(sold);
            Assert.AreEqual(before + 20000, maker.Funds);
            Assert.IsNull(maker.Arts.SellBeat(beat.id, "Koffi"), "une seule fois");
            singer.Arts.TakeBought(sold, "m", "Aya");
            Work mine = singer.Arts.Beats.Single();
            Assert.IsNull(singer.Arts.Start(Art.Song, 0, 0, "Mon premier son", "", 0, mine.id));
            Work song = singer.Arts.Making(Art.Song);
            Assert.AreEqual(beat.title, song.beat);
            Assert.AreEqual(Arts.BeatPercent, song.partners.Single().percent);
            Assert.AreEqual(beat.groove, song.groove);
            Assert.IsEmpty(singer.Arts.Beats);
        }
    }
}
