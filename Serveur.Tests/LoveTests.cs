using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>L'âge des joueurs et l'amour, côté serveur : surtout ce qui doit être refusé, et ce qui ne doit jamais partir.</summary>
    public partial class ServerTests
    {
        const int Adult = 19950317;
        static readonly Neighbour Fatou = Neighbour.Find("fatou");
        static readonly ServerMessage[] LoveMessages = { ServerMessage.Love, ServerMessage.Tender };
        static readonly ActionKind[] LoveActions = { ActionKind.LoveAct, ActionKind.AskOnDate, ActionKind.BreakUp };

        int BornYearsAgo(int years, int days = 0)
        {
            DateTime birth = now.Date.AddYears(-years).AddDays(-days);
            return birth.Year * 10000 + birth.Month * 100 + birth.Day;
        }

        static bool AsksBirth(Phone phone) => phone.All(ServerMessage.AskBirth).Last().Byte() == 1;

        /// <summary>Chez soi, avec Fatou comme compagne et à la maison. L'âge reste à dire.</summary>
        void LiveWithFatou(Phone phone)
        {
            phone.World.EarnSale(900000, "Test");
            Do(phone, ActionKind.MoveHome, "yopougon", (int)HousingType.ThreeRooms);
            int rank = Household.CodeOf(Fatou);
            SaveData data = phone.World.Save();
            data.bonds[rank].hasMet = true;
            data.bonds[rank].friendship = 100f;
            phone.World.ShowNeighbours(data);
            for (int day = 0; day < 30 && !phone.World.Household.Has(Fatou); day++)
            {
                Do(phone, ActionKind.InviteHousemate, Fatou.Id);
                Wait(GameDay);
            }
            Assert.That(phone.World.Household.Has(Fatou));
            for (int minutes = 0; minutes < 200 && !phone.World.Love.IsHere(Fatou); minutes++) Wait(60);
            // En couple une fois installée : une dispute ne doit pas tomber pendant ces préparatifs.
            data = phone.World.Save();
            data.love.hearts[rank] = 90f;
            data.love.outings[rank] = 1;
            data.love.partner = rank;
            data.love.stage = (int)LoveStage.Couple;
            data.love.careDay = data.love.since = phone.World.Clock.Day;
            phone.World.ShowLove(data);
            Feed(phone);
        }

        static void Feed(Phone phone)
        {
            for (int i = 0; i < Needs.Count; i++) phone.World.Player.Needs[(NeedType)i] = 90f;
        }

        /// <summary>Tente les gestes tendres pendant plusieurs jours. Renvoie ceux que le joueur a reçus.</summary>
        int TryGestures(Phone phone, params Phone[] others)
        {
            for (int i = 0; i < 60; i++)
            {
                Feed(phone);
                foreach (Phone other in others) Feed(other);
                foreach (string id in new[] { LoveAct.Hands, LoveAct.Hug, LoveAct.Kiss })
                {
                    Do(phone, ActionKind.LoveAct, Fatou.Id, LoveAct.IndexOf(LoveAct.Find(id)));
                    Wait(20);
                }
                Wait(120);
                if (phone.All(ServerMessage.Tender).Count > 0) break;
            }
            return phone.All(ServerMessage.Tender).Count;
        }

        static void AssertNoLove(Phone phone)
        {
            foreach (ServerMessage type in LoveMessages) Assert.That(phone.All(type), Is.Empty, type.ToString());
            string[] words = { "amour", "faible", "rendez-vous", "ensemble", "câlin", "bisou", "main dans", "couple", "fianc", "mariage", "Impossible" };
            foreach (string notice in phone.All(ServerMessage.Notice).Select(packet => packet.Text()))
                foreach (string word in words) Assert.That(notice, Does.Not.Contain(word));
        }

        // ---------------------------------------------------------------- La date de naissance

        [Test]
        public void Birth_IsAskedOnce_AndCannotBeChanged()
        {
            Phone aya = Join("Aya");
            Assert.That(AsksBirth(aya));
            Do(aya, ActionKind.TellBirth, "", BornYearsAgo(12));
            Assert.That(AsksBirth(aya), Is.False);
            Do(aya, ActionKind.TellBirth, "", Adult);
            Assert.That(aya.Player.Account.IsAdult, Is.False, "on ne change pas sa réponse");
            Assert.That(aya.World.Love.IsOpen, Is.False);
            Phone back = Join("Aya", aya.Token);
            Assert.That(AsksBirth(back), Is.False);

            Phone koffi = Join("Koffi");
            Do(koffi, ActionKind.TellBirth, "", Adult);
            Do(koffi, ActionKind.TellBirth, "", BornYearsAgo(12));
            Assert.That(koffi.Player.Account.IsAdult);
        }

        [TestCase(18, 0, true)]
        [TestCase(18, -1, false)]
        [TestCase(17, 0, false)]
        [TestCase(40, 0, true)]
        [TestCase(0, 0, false)]
        public void Birth_Eighteen_IsCountedToTheDay(int years, int days, bool isAdult)
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", BornYearsAgo(years, days));
            Assert.That(aya.Player.Account.HasToldBirth);
            Assert.That(aya.Player.Account.IsAdult, Is.EqualTo(isAdult));
        }

        [Test]
        public void Birth_ImpossibleDate_IsAskedAgain([Values(19950231, 1, -5, 99999999, 18000101, int.MaxValue, int.MinValue, 20991231)] int date)
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", date);
            Assert.That(aya.Player.Account.HasToldBirth, Is.False);
            Assert.That(aya.Player.Account.IsAdult, Is.False);
            Assert.That(AsksBirth(aya));
        }

        [Test]
        public void Birth_NoAnswer_MeansNotAdult_ForGood()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", 0);
            Assert.That(AsksBirth(aya), Is.False);
            Do(aya, ActionKind.TellBirth, "", Adult);
            Assert.That(aya.Player.Account.IsAdult, Is.False);
        }

        [Test]
        public void Birth_IsNeverWritten_NorSentBack()
        {
            TextWriter output = Console.Out, errors = Console.Error;
            var written = new StringWriter();
            Phone aya;
            try
            {
                Console.SetOut(written);
                Console.SetError(written);
                aya = Join("Aya");
                Do(aya, ActionKind.TellBirth, "", Adult);
                Do(aya, ActionKind.TellBirth, "", 19950231);
                Wait(120);
                server.Disconnect(aya.Player, aya);
            }
            finally
            {
                Console.SetOut(output);
                Console.SetError(errors);
            }
            var texts = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(File.ReadAllText).ToList();
            Assert.That(texts, Is.Not.Empty);
            texts.Add(written.ToString());
            foreach (PacketReader notice in aya.All(ServerMessage.Notice)) texts.Add(notice.Text());
            foreach (string text in texts)
            {
                foreach (string trace in new[] { "19950317", "1995-03", "17/03" }) Assert.That(text, Does.Not.Contain(trace));
                // L'année seule peut tomber par hasard dans l'empreinte d'un secret : on la cherche isolée.
                Assert.That(text, Does.Not.Match("(?<![0-9A-Za-z+/])1995(?![0-9A-Za-z+/=])"));
            }
            byte[] number = BitConverter.GetBytes(Adult);
            foreach (byte[] packet in aya.Packets) Assert.That(packet.AsSpan().IndexOf(number), Is.EqualTo(-1));
            string account = File.ReadAllText(Directory.GetFiles(folder, aya.Id + ".json", SearchOption.AllDirectories).Single());
            Assert.That(account, Does.Contain("\"IsAdult\":true"));
        }

        [Test]
        public void Birth_OldAccount_IsNotAdult_UntilItAnswers()
        {
            Phone aya = Join("Aya");
            LiveWithFatou(aya);
            server.Disconnect(aya.Player, aya);
            // Un compte d'avant cette étape n'a pas ces deux champs.
            string file = Directory.GetFiles(folder, aya.Id + ".json", SearchOption.AllDirectories).Single();
            string text = File.ReadAllText(file);
            string old = text.Replace("\"IsAdult\":false,", "").Replace("\"HasToldBirth\":false,", "");
            Assert.That(old.Length, Is.LessThan(text.Length));
            File.WriteAllText(file, old);

            GameServer later = NewServer();
            Phone back = Join("Aya", aya.Token, later);
            Assert.That(back.Player.Account.IsAdult, Is.False);
            Assert.That(back.World.Love.IsOpen, Is.False);
            Assert.That(AsksBirth(back));
            AssertNoLove(back);
            Do(back, ActionKind.TellBirth, "", Adult, on: later);
            Assert.That(back.World.Love.IsOpen);
            Assert.That(back.All(ServerMessage.Love), Is.Not.Empty);
        }

        // ---------------------------------------------------------------- Refus

        [TestCase(true)]
        [TestCase(false)]
        public void Love_ForgedByAMinor_OrUnknownAge_DoesNothing(bool hasAnswered)
        {
            Phone aya = Join("Aya");
            if (hasAnswered) Do(aya, ActionKind.TellBirth, "", BornYearsAgo(15));
            LiveWithFatou(aya);
            aya.Packets.Clear();
            foreach (Neighbour person in Neighbour.All)
                foreach (ActionKind kind in LoveActions)
                    for (int value = -1; value <= LoveAct.All.Count; value++) Do(aya, kind, person.Id, value);
            Assert.That(TryGestures(aya), Is.EqualTo(0));
            Assert.That(aya.World.Player.State, Is.Not.EqualTo(SimState.Away));
            AssertNoLove(aya);
            Assert.That(aya.World.Save().love.acts, Is.All.EqualTo(0));
        }

        [Test]
        public void NeighbourActs_NeverReachAnotherPlayer()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            foreach (Phone phone in new[] { aya, koffi }) Do(phone, ActionKind.TellBirth, "", Adult);
            Befriend(aya, koffi);
            aya.Packets.Clear();
            koffi.Packets.Clear();
            foreach (ActionKind kind in LoveActions)
                for (int value = 0; value < LoveAct.All.Count; value++) Do(aya, kind, koffi.Id, value);
            foreach (Gesture gesture in new[] { Gesture.HoldHand, Gesture.Hug, Gesture.CheekKiss })
            {
                Do(aya, ActionKind.MakeGesture, koffi.Id, (int)gesture);
                Wait(5);
            }
            Assert.That(koffi.All(ServerMessage.Gesture), Is.Empty);
            Assert.That(koffi.All(ServerMessage.Notice), Is.Empty);
            Assert.That(koffi.All(ServerMessage.Tender), Is.Empty);
            Assert.That(aya.All(ServerMessage.Notice), Is.Empty);
            Assert.That(aya.World.Love.Partner, Is.Null);
            Assert.That(koffi.World.Love.Partner, Is.Null);
        }

        [Test]
        public void Love_FamilyAndUnknown_AreRefused()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", Adult);
            LiveWithFatou(aya);
            string before = System.Text.Json.JsonSerializer.Serialize(aya.World.Save().love, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
            foreach (string id in Neighbour.Family.Select(parent => parent.Id).Append("").Append("personne").Append(aya.Id))
                foreach (ActionKind kind in LoveActions)
                    for (int value = -1; value <= LoveAct.All.Count; value++) Do(aya, kind, id, value);
            foreach (int value in new[] { -1, 99, int.MaxValue, int.MinValue })
            {
                Do(aya, ActionKind.LoveAct, Fatou.Id, value);
                Do(aya, ActionKind.AskOnDate, Fatou.Id, value);
            }
            Assert.That(System.Text.Json.JsonSerializer.Serialize(aya.World.Save().love, new System.Text.Json.JsonSerializerOptions { IncludeFields = true }), Is.EqualTo(before));
        }

        // ---------------------------------------------------------------- Qui voit quoi

        [Test]
        public void Tender_ReachesOnlyAdultVisitors_AndNobodyInTheStreet()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", Adult);
            LiveWithFatou(aya);
            Phone minor = JoinStreet("Awa"), unknown = JoinStreet("Koffi"), adult = JoinStreet("Yao"), passer = JoinStreet("Moussa");
            Do(minor, ActionKind.TellBirth, "", BornYearsAgo(14));
            Do(adult, ActionKind.TellBirth, "", Adult);
            Do(passer, ActionKind.TellBirth, "", Adult);
            foreach (Phone friend in new[] { minor, unknown, adult })
            {
                Befriend(aya, friend);
                Do(friend, ActionKind.Visit, aya.Id);
                Assert.That(friend.Player.Host, Is.SameAs(aya.Player));
            }
            foreach (Phone friend in new[] { minor, unknown, adult, passer }) friend.Packets.Clear();
            Assert.That(TryGestures(aya, minor, unknown, adult, passer), Is.GreaterThan(0));
            Assert.That(adult.All(ServerMessage.Tender), Has.Count.EqualTo(aya.All(ServerMessage.Tender).Count));
            AssertNoLove(minor);
            AssertNoLove(unknown);
            Assert.That(passer.All(ServerMessage.Tender), Is.Empty);
            // Ce qui part vers eux tous ne porte que des gestes ordinaires.
            foreach (Phone friend in new[] { minor, unknown, passer })
                foreach (PacketReader packet in friend.All(ServerMessage.Gesture))
                {
                    packet.Text();
                    Assert.That((Gesture)packet.Byte(), Is.LessThan(Gesture.HoldHand));
                }
        }

        [Test]
        public void Love_IsNeverPlayedFromTheStreet()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", Adult);
            LiveWithFatou(aya);
            Do(aya, ActionKind.GoOut);
            Assert.That(TryGestures(aya), Is.EqualTo(0));
        }

        [Test]
        public void BreakUp_IsFree_AndSurvivesARestart()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", Adult);
            LiveWithFatou(aya);
            Assert.That(aya.World.Love.Partner, Is.SameAs(Fatou));
            server.Disconnect(aya.Player, aya);
            GameServer later = NewServer();
            Phone back = Join("Aya", aya.Token, later);
            Assert.That(back.World.Love.Partner, Is.SameAs(Fatou), "l'histoire est enregistrée");
            int money = back.World.Funds;
            Do(back, ActionKind.BreakUp, Fatou.Id, on: later);
            Assert.That(back.World.Love.Partner, Is.Null);
            Assert.That(back.World.Funds, Is.EqualTo(money));
            Phone last = Join("Aya", aya.Token, NewServer());
            Assert.That(last.World.Love.Partner, Is.Null);
            Assert.That(last.World.Love.IsOpen);
        }
    }
}
