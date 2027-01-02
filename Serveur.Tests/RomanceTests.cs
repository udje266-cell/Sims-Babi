using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>L'amour entre deux joueurs : les refus, le niveau à atteindre, les questions et la rupture.</summary>
    public partial class ServerTests
    {
        const string BusyAnswer = "ne répond pas à ce genre de question";

        /// <summary>Deux amis adultes, l'un à côté de l'autre dans la rue.</summary>
        (Phone, Phone) JoinFriends(int firstBirth = Adult, int secondBirth = Adult)
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.TellBirth, "", firstBirth);
            Do(koffi, ActionKind.TellBirth, "", secondBirth);
            Befriend(aya, koffi);
            Reunite(aya, koffi);
            return (aya, koffi);
        }

        void Reunite(Phone a, Phone b)
        {
            Feed(a);
            Feed(b);
            StreetPlace bar = StreetMap.Of("yopougon").Places[0];
            a.Player.Walk = b.Player.Walk = Walk.Standing(bar.Entrance, new DateTimeOffset(now).ToUnixTimeMilliseconds());
        }

        void Ask(Phone from, Phone to, CourtKind kind)
        {
            Wait(2);
            Do(from, ActionKind.Court, to.Id, (int)kind);
        }

        void Reply(Phone from, Phone to, CourtKind kind, int answer = 1) => Do(from, ActionKind.AnswerCourt, to.Id, (int)kind * 4 + answer);

        void Agree(Phone from, Phone to, CourtKind kind)
        {
            Ask(from, to, kind);
            Reply(to, from, kind);
        }

        static RomanceView StoryOf(Phone phone, Phone other)
        {
            var packets = phone.All(ServerMessage.Romances);
            if (packets.Count == 0) return new RomanceView();
            PacketReader packet = packets.Last();
            RomanceView found = new RomanceView();
            for (int count = packet.Byte(); count > 0; count--)
            {
                RomanceView view = RomanceView.Read(packet);
                if (view.OtherId == other.Id) found = view;
            }
            return found;
        }

        static Romance Stored(Phone a, Phone b) => string.CompareOrdinal(a.Id, b.Id) < 0 ? a.Player.Account.Romances.GetValueOrDefault(b.Id) : b.Player.Account.Romances.GetValueOrDefault(a.Id);

        static int CountCourted(Phone phone) => phone.All(ServerMessage.Courted).Count;
        static string LastWord(Phone phone) => phone.All(ServerMessage.Notice).Last().Text();

        void HaveDate(Phone a, Phone b)
        {
            Agree(a, b, CourtKind.Date);
            for (int i = 0; i < RomanceView.DateSeconds + 2; i++) Wait(1);
        }

        (Phone, Phone) JoinCouple(float heart = 100f)
        {
            (Phone aya, Phone koffi) = JoinFriends();
            Agree(aya, koffi, CourtKind.Confess);
            HaveDate(aya, koffi);
            Stored(aya, koffi).Heart = heart;
            Agree(aya, koffi, CourtKind.Couple);
            Assert.That(StoryOf(koffi, aya).Stage, Is.EqualTo(LoveStage.Couple));
            return (aya, koffi);
        }

        /// <summary>Avance jusqu'au samedi du jeu, à l'heure donnée, sans que personne n'ait faim.</summary>
        void GoToDay(int day, double hour, params Phone[] phones)
        {
            double target = (day - 1) * (double)GameClock.MinutesPerDay + hour * 60;
            while (SharedTime.At(now) < target)
            {
                foreach (Phone phone in phones) Feed(phone);
                Wait(Math.Max(0.1, Math.Min(600, (target - SharedTime.At(now)) / SharedTime.GameMinutesPerSecond)));
            }
        }

        int Today => (int)(SharedTime.At(now) / GameClock.MinutesPerDay) + 1;

        [Test]
        public void Court_WithAMinor_IsRefused_AndTheMinorLearnsNothing()
        {
            (Phone aya, Phone koffi) = JoinFriends(Adult, BornYearsAgo(17));
            foreach (Phone phone in new[] { aya, koffi }) phone.Packets.Clear();
            foreach (CourtKind kind in Enum.GetValues<CourtKind>())
            {
                Ask(koffi, aya, kind);
                Ask(aya, koffi, kind);
            }
            Assert.That(koffi.All(ServerMessage.Courted), Is.Empty);
            Assert.That(koffi.All(ServerMessage.Romances), Is.Empty);
            Assert.That(koffi.All(ServerMessage.Notice), Is.Empty);
            Assert.That(aya.All(ServerMessage.Courted), Is.Empty);
            Assert.That(StoryOf(aya, koffi).IsStarted, Is.False);
        }

        /// <summary>Tout ce que voit l'adulte qui insiste, de loin puis de près. Rien ne doit distinguer un mineur d'un ami qui ne veut plus de questions.</summary>
        string Insist(bool isMinor)
        {
            (Phone aya, Phone koffi) = JoinFriends(Adult, isMinor ? BornYearsAgo(17) : Adult);
            if (!isMinor) Do(koffi, ActionKind.CloseCourt, aya.Id, 1);
            aya.Packets.Clear();
            Do(koffi, ActionKind.GoHome);
            foreach (CourtKind kind in Enum.GetValues<CourtKind>()) Ask(aya, koffi, kind);
            Do(koffi, ActionKind.GoOut);
            Reunite(aya, koffi);
            for (int i = 0; i < 2; i++)
                foreach (CourtKind kind in Enum.GetValues<CourtKind>()) Ask(aya, koffi, kind);
            RomanceView view = StoryOf(aya, koffi);
            return string.Join("|", aya.All(ServerMessage.Notice).Select(packet => packet.Text())) + $" {aya.All(ServerMessage.Romances).Count} {view.Tried} {view.IsStarted}";
        }

        [Test]
        public void AMinor_LooksLikeAnyFriendWhoIsNotFree()
        {
            string minor = Insist(true);
            Assert.That(minor, Is.EqualTo(Insist(false)));
            Assert.That(minor, Does.Contain(BusyAnswer).And.Contain("Approche-toi"));
        }

        [Test]
        public void NeverAgain_AlsoStopsTheWords()
        {
            (Phone aya, Phone koffi) = JoinFriends();
            Agree(aya, koffi, CourtKind.Confess);
            Do(koffi, ActionKind.CloseCourt, aya.Id, 1);
            koffi.Packets.Clear();
            foreach (CourtKind kind in new[] { CourtKind.Compliment, CourtKind.Joke, CourtKind.Secret }) Ask(aya, koffi, kind);
            Assert.That(koffi.All(ServerMessage.Notice), Is.Empty);
            Assert.That(StoryOf(aya, koffi).Heart, Is.EqualTo(12f));
        }

        [Test]
        public void Court_BetweenStrangers_Blocked_OrFarAway_IsRefused()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.TellBirth, "", Adult);
            Do(koffi, ActionKind.TellBirth, "", Adult);
            Reunite(aya, koffi);
            Ask(aya, koffi, CourtKind.Confess);
            Assert.That(CountCourted(koffi), Is.Zero, "pas amis");

            Befriend(aya, koffi);
            Do(koffi, ActionKind.GoHome);
            Ask(aya, koffi, CourtKind.Confess);
            Assert.That(CountCourted(koffi), Is.Zero, "trop loin");
            Assert.That(LastWord(aya), Does.StartWith("Approche-toi"));

            Do(koffi, ActionKind.GoOut);
            Reunite(aya, koffi);
            Do(koffi, ActionKind.Block, aya.Id);
            Ask(aya, koffi, CourtKind.Confess);
            Assert.That(CountCourted(koffi), Is.Zero, "bloqué");
        }

        [Test]
        public void Steps_AreClosed_UntilTheLevelIsReached()
        {
            (Phone aya, Phone koffi) = JoinFriends();
            foreach (CourtKind kind in Enum.GetValues<CourtKind>().Where(kind => kind != CourtKind.Confess))
            {
                Ask(aya, koffi, kind);
                Assert.That(CountCourted(koffi), Is.Zero, kind.ToString());
            }
            Agree(aya, koffi, CourtKind.Confess);
            Assert.That(StoryOf(aya, koffi).Heart, Is.EqualTo(12f));
            Assert.That(StoryOf(koffi, aya).IsStarted);

            Stored(aya, koffi).Heart = 44f;
            int before = CountCourted(koffi);
            foreach (CourtKind kind in new[] { CourtKind.Couple, CourtKind.HoldHand, CourtKind.Home, CourtKind.Engage, CourtKind.Marry }) Ask(aya, koffi, kind);
            Assert.That(CountCourted(koffi), Is.EqualTo(before));
            Stored(aya, koffi).Heart = 45f;
            Ask(aya, koffi, CourtKind.Couple);
            Assert.That(CountCourted(koffi), Is.EqualTo(before), "sans tête-à-tête");
            HaveDate(aya, koffi);
            Agree(aya, koffi, CourtKind.Couple);
            Assert.That(StoryOf(aya, koffi).Stage, Is.EqualTo(LoveStage.Couple));
            Assert.That(aya.World.Love.IsTaken && koffi.World.Love.IsTaken);
        }

        [Test]
        public void Words_CountOnceADay_ForBothTogether()
        {
            (Phone aya, Phone koffi) = JoinFriends();
            Agree(aya, koffi, CourtKind.Confess);
            for (int i = 0; i < 5; i++)
            {
                Ask(aya, koffi, CourtKind.Compliment);
                Ask(koffi, aya, CourtKind.Compliment);
            }
            Assert.That(StoryOf(aya, koffi).Heart, Is.EqualTo(15f));
            GoToDay(Today + 1, 12, aya, koffi);
            Reunite(aya, koffi);
            Ask(aya, koffi, CourtKind.Compliment);
            Assert.That(StoryOf(aya, koffi).Heart, Is.EqualTo(18f));
        }

        [Test]
        public void Refusal_IsSoft_AndNotAskedAgainTheSameDay()
        {
            (Phone aya, Phone koffi) = JoinFriends();
            Ask(aya, koffi, CourtKind.Confess);
            Reply(koffi, aya, CourtKind.Confess, 0);
            Assert.That(LastWord(aya), Does.Contain("en rester là"));
            Assert.That(StoryOf(aya, koffi).IsStarted, Is.False);
            Ask(aya, koffi, CourtKind.Confess);
            Assert.That(CountCourted(koffi), Is.EqualTo(1));
            Reply(koffi, aya, CourtKind.Confess);
            Assert.That(StoryOf(aya, koffi).IsStarted, Is.False, "la question n'attend plus");
            GoToDay(Today + 1, 12, aya, koffi);
            Reunite(aya, koffi);
            Agree(aya, koffi, CourtKind.Confess);
            Assert.That(StoryOf(aya, koffi).IsStarted);
        }

        [Test]
        public void Answer_LateOrForged_ChangesNothing()
        {
            (Phone aya, Phone koffi) = JoinFriends();
            Reply(koffi, aya, CourtKind.Couple);
            Ask(aya, koffi, CourtKind.Confess);
            Reply(aya, koffi, CourtKind.Confess);
            foreach (int value in new[] { -1, 5, int.MaxValue, int.MinValue, (int)CourtKind.Marry * 4 + 1 }) Do(koffi, ActionKind.AnswerCourt, aya.Id, value);
            Assert.That(StoryOf(aya, koffi).IsStarted, Is.False);
            Wait(31);
            Reply(koffi, aya, CourtKind.Confess);
            Assert.That(StoryOf(aya, koffi).IsStarted, Is.False);
            foreach (int value in new[] { -1, 99, int.MaxValue }) Do(aya, ActionKind.Court, koffi.Id, value);
            Do(aya, ActionKind.Court, aya.Id, 0);
            Do(aya, ActionKind.Court, "inconnu", 0);
            Assert.That(CountCourted(koffi), Is.EqualTo(1));
        }

        [Test]
        public void NeverAgain_ClosesTheQuestions_UntilOneAsksOneself()
        {
            (Phone aya, Phone koffi) = JoinFriends();
            Ask(aya, koffi, CourtKind.Confess);
            Reply(koffi, aya, CourtKind.Confess, 2);
            Assert.That(LastWord(aya), Does.Contain(BusyAnswer));
            GoToDay(Today + 1, 12, aya, koffi);
            Reunite(aya, koffi);
            Ask(aya, koffi, CourtKind.Confess);
            Assert.That(CountCourted(koffi), Is.EqualTo(1));
            Assert.That(LastWord(aya), Does.Contain(BusyAnswer));
            Agree(koffi, aya, CourtKind.Confess);
            Assert.That(StoryOf(koffi, aya).IsStarted);
            Assert.That(StoryOf(koffi, aya).IsClosed, Is.False);
        }

        [Test]
        public void Date_NeedsBothToStayTogether()
        {
            (Phone aya, Phone koffi) = JoinFriends();
            Agree(aya, koffi, CourtKind.Confess);
            Agree(aya, koffi, CourtKind.Date);
            Wait(5);
            Do(koffi, ActionKind.GoHome);
            for (int i = 0; i < 120; i++) Wait(1);
            Assert.That(StoryOf(aya, koffi).Dates, Is.Zero);
            Assert.That(StoryOf(aya, koffi).DateEndsAt, Is.Zero);
        }

        [Test]
        public void Couple_IsOneAtATime()
        {
            (Phone aya, Phone koffi) = JoinCouple();
            Phone awa = JoinStreet("Awa");
            Do(awa, ActionKind.TellBirth, "", Adult);
            Befriend(awa, aya);
            Reunite(awa, aya);
            Ask(awa, aya, CourtKind.Confess);
            Assert.That(CountCourted(aya), Is.Zero);
            Assert.That(LastWord(awa), Does.Contain(BusyAnswer));
            Ask(aya, awa, CourtKind.Confess);
            Assert.That(CountCourted(awa), Is.Zero);
            Assert.That(aya.World.Love.ActsFor(Fatou), Is.Empty, "ni avec un habitant du jeu");
        }

        [Test]
        public void Couple_WithANeighbour_CannotCourtAPlayer()
        {
            (Phone aya, Phone koffi) = JoinFriends();
            SaveData data = aya.World.Save();
            data.love.partner = Household.CodeOf(Fatou);
            data.love.stage = (int)LoveStage.Couple;
            data.love.careDay = data.love.since = aya.World.Clock.Day;
            aya.World.ShowLove(data);
            Ask(aya, koffi, CourtKind.Confess);
            Assert.That(CountCourted(koffi), Is.Zero);
            Ask(koffi, aya, CourtKind.Confess);
            Assert.That(CountCourted(aya), Is.Zero);
        }

        [Test]
        public void TenderGestures_NeedAYes_AndNoMinorSeesThem()
        {
            (Phone aya, Phone koffi) = JoinCouple();
            Phone awa = JoinStreet("Awa"), moussa = JoinStreet("Moussa");
            Do(awa, ActionKind.TellBirth, "", Adult);
            foreach (Phone phone in new[] { aya, koffi, awa, moussa }) phone.Packets.Clear();
            Reunite(aya, koffi);
            Ask(aya, koffi, CourtKind.Hug);
            Assert.That(koffi.All(ServerMessage.Gesture), Is.Empty);
            Reply(koffi, aya, CourtKind.Hug);
            foreach (Phone phone in new[] { aya, koffi, awa }) Assert.That(phone.All(ServerMessage.Gesture), Has.Count.EqualTo(1));
            Assert.That(moussa.All(ServerMessage.Gesture), Is.Empty, "il n'a pas dit son âge");
        }

        [Test]
        public void Kiss_OpensAtSixty_ForACouple_AndNeedsAYes()
        {
            (Phone aya, Phone koffi) = JoinCouple(59f);
            Stored(aya, koffi).Heart = 59f;
            Reunite(aya, koffi);
            int before = CountCourted(koffi);
            Ask(aya, koffi, CourtKind.Kiss);
            Assert.That(CountCourted(koffi), Is.EqualTo(before), "niveau 59");
            Stored(aya, koffi).Heart = RomanceView.KissFrom;
            Phone awa = JoinStreet("Awa"), moussa = JoinStreet("Moussa"), lea = JoinStreet("Léa");
            Do(awa, ActionKind.TellBirth, "", Adult);
            Reunite(aya, koffi);
            foreach (Phone phone in new[] { aya, koffi, awa, moussa }) phone.Packets.Clear();
            Ask(aya, koffi, CourtKind.Kiss);
            Assert.That(koffi.All(ServerMessage.Gesture), Is.Empty, "pas encore de réponse");
            Reply(koffi, aya, CourtKind.Kiss);
            foreach (Phone phone in new[] { aya, koffi, awa }) Assert.That(phone.All(ServerMessage.Gesture), Has.Count.EqualTo(1));
            foreach (Phone phone in new[] { moussa, lea }) Assert.That(phone.All(ServerMessage.Gesture), Is.Empty, "âge pas donné");
        }

        [Test]
        public void Kiss_Refused_PlaysNothing()
        {
            (Phone aya, Phone koffi) = JoinCouple();
            Reunite(aya, koffi);
            foreach (Phone phone in new[] { aya, koffi }) phone.Packets.Clear();
            Ask(aya, koffi, CourtKind.Kiss);
            Reply(koffi, aya, CourtKind.Kiss, 0);
            Assert.That(aya.All(ServerMessage.Gesture), Is.Empty);
            Assert.That(koffi.All(ServerMessage.Gesture), Is.Empty);
        }

        [Test]
        public void Home_SharesTheRent_AndEndsWithTheCouple()
        {
            (Phone aya, Phone koffi) = JoinCouple();
            GiveWave(aya);
            GiveWave(koffi);
            aya.World.EarnSale(3000000, "Test");
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.ThreeRooms);
            Do(aya, ActionKind.GoOut);
            Reunite(aya, koffi);
            Agree(aya, koffi, CourtKind.Home);
            Assert.That(aya.Player.Account.Flat?.TenantId, Is.EqualTo(koffi.Id));
            Assert.That(StoryOf(koffi, aya).IsHome);
            Do(koffi, ActionKind.LeaveLove, aya.Id);
            Assert.That(aya.Player.Account.Flat, Is.Null);
            Assert.That(StoryOf(aya, koffi).Stage, Is.EqualTo(LoveStage.None));
        }

        [Test]
        public void Engagement_WaitsSevenDays_AndTheWeddingASaturday()
        {
            (Phone aya, Phone koffi) = JoinCouple();
            int start = Today;
            Ask(aya, koffi, CourtKind.Engage);
            Assert.That(StoryOf(aya, koffi).Stage, Is.EqualTo(LoveStage.Couple));
            GoToDay(start + Love.DaysBeforeEngagement, 10, aya, koffi);
            Reunite(aya, koffi);
            Stored(aya, koffi).Heart = 79f;
            Ask(aya, koffi, CourtKind.Engage);
            Assert.That(LastWord(aya), Does.Contain("Niveau 80"));
            Stored(aya, koffi).Heart = 80f;
            Agree(aya, koffi, CourtKind.Engage);
            RomanceView view = StoryOf(koffi, aya);
            Assert.That(view.Stage, Is.EqualTo(LoveStage.Engaged));
            Assert.That(view.WeddingDay, Is.GreaterThanOrEqualTo(Today + RomanceView.MinEngagedDays));
            Assert.That((view.WeddingDay - 1) % GameClock.DaysPerWeek, Is.EqualTo(RomanceView.WeddingDayOfWeek));

            GoToDay(view.WeddingDay, 7, aya, koffi);
            Reunite(aya, koffi);
            Ask(aya, koffi, CourtKind.Marry);
            Assert.That(StoryOf(aya, koffi).Stage, Is.EqualTo(LoveStage.Engaged), "trop tôt");
            Assert.That(view.MinutesToWedding(SharedTime.At(now)), Is.InRange(60, 121));
            GoToDay(view.WeddingDay, 10, aya, koffi);
            Reunite(aya, koffi);
            Agree(koffi, aya, CourtKind.Marry);
            Assert.That(StoryOf(aya, koffi).Stage, Is.EqualTo(LoveStage.Married));
        }

        [Test]
        public void BreakUp_NeedsNoAgreement_WorksOffline_AndWaitsFiveDays()
        {
            (Phone aya, Phone koffi) = JoinCouple();
            server.Disconnect(koffi.Player, koffi);
            for (int i = 0; i < 40; i++) Wait(30);
            Do(aya, ActionKind.LeaveLove, koffi.Id);
            Assert.That(StoryOf(aya, koffi).Stage, Is.EqualTo(LoveStage.None));
            Assert.That(aya.World.Love.IsTaken, Is.False);
            Phone back = Join("", koffi.Token);
            Assert.That(back.World.Love.IsTaken, Is.False);
            Assert.That(back.All(ServerMessage.Notice).Any(packet => packet.Text().Contains("c'est fini")));
            Assert.That(back.Player.Account.Friends, Does.Contain(aya.Id), "ils restent amis");
            Do(back, ActionKind.GoOut);
            Reunite(aya, back);
            Ask(aya, back, CourtKind.Confess);
            Assert.That(CountCourted(back), Is.Zero);
            GoToDay(Today + Love.CoolDays, 12, aya, back);
            Reunite(aya, back);
            Ask(aya, back, CourtKind.Confess);
            Assert.That(CountCourted(back), Is.EqualTo(1));
        }

        [TestCase(ActionKind.RemoveFriend)]
        [TestCase(ActionKind.Block)]
        public void EndOfFriendship_EndsTheCouple_AndLeavesNoTrace(ActionKind kind)
        {
            (Phone aya, Phone koffi) = JoinCouple();
            Do(koffi, kind, aya.Id);
            Assert.That(Stored(aya, koffi), Is.Null);
            Assert.That(aya.World.Love.IsTaken || koffi.World.Love.IsTaken, Is.False);
            Assert.That(StoryOf(aya, koffi).Stage, Is.EqualTo(LoveStage.None));
        }

        [Test]
        public void Couple_SurvivesARestart_AndAnAbsence()
        {
            (Phone aya, Phone koffi) = JoinCouple(70f);
            float heart = Stored(aya, koffi).Heart;
            foreach (Phone phone in new[] { aya, koffi }) server.Disconnect(phone.Player, phone);
            Wait(1);
            server = NewServer();
            now = now.AddDays(3);
            Phone first = Join("", aya.Token), second = Join("", koffi.Token);
            Assert.That(StoryOf(first, second).Stage, Is.EqualTo(LoveStage.Couple));
            Assert.That(StoryOf(first, second).Heart, Is.EqualTo(heart), "une absence ne coûte rien");
            Assert.That(first.World.Love.IsTaken && second.World.Love.IsTaken);
        }

        [Test]
        public void Neglect_LowersTheLevel_ButNeverBreaksTheCouple()
        {
            (Phone aya, Phone koffi) = JoinCouple(60f);
            float heart = Stored(aya, koffi).Heart;
            GoToDay(Today + 5, 12, aya, koffi);
            Assert.That(Stored(aya, koffi).Heart, Is.LessThan(heart));
            Stored(aya, koffi).Heart = 1f;
            GoToDay(Today + 5, 12, aya, koffi);
            Assert.That(StoryOf(aya, koffi).Heart, Is.Zero);
            Assert.That(StoryOf(aya, koffi).Stage, Is.EqualTo(LoveStage.Couple));
        }
    }
}
