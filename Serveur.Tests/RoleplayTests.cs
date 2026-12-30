using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using Terms = SimsBabi.Core.Online.Deal;

namespace SimsBabi.Server.Tests
{
    /// <summary>Gestes, action écrite, histoire, papiers, factures et contrats entre joueurs, et les refus.</summary>
    public partial class ServerTests
    {
        const double GameDay = 3600;

        static (List<Bill> Bills, List<Terms> Deals) PapersOf(Phone phone)
        {
            PacketReader packet = phone.All(ServerMessage.Papers).Last();
            var bills = new List<Bill>();
            for (int count = packet.Byte(); count > 0; count--) bills.Add(Bill.Read(packet));
            var deals = new List<Terms>();
            for (int count = packet.Byte(); count > 0; count--) deals.Add(Terms.Read(packet));
            return (bills, deals);
        }

        static int Notices(Phone phone, string part) => phone.All(ServerMessage.Notice).Count(packet => packet.Text().Contains(part));

        /// <summary>Aya et Koffi côte à côte, avec un téléphone, 200 000 F sur La Vague et un compte d'un jour.</summary>
        (Phone Aya, Phone Koffi) SideBySide(bool areFriends = true, int wave = 200000)
        {
            Phone aya = Equip(JoinStreet("Aya"), deposit: wave), koffi = Equip(JoinStreet("Koffi"), deposit: wave);
            if (areFriends) Befriend(aya, koffi);
            Wait(1800);
            Wait(1900);
            // Une fin de mois a pu passer : loyer et factures sont sortis de La Vague.
            foreach (Phone phone in new[] { aya, koffi }) phone.World.Wave.ReceivePot(wave - phone.World.Wave.Balance, "Test");
            Gather(aya, koffi);
            return (aya, koffi);
        }

        void Move(Phone phone, float meters)
        {
            MapPoint place = StreetMap.Of("yopougon").Places[0].Entrance;
            phone.Player.Walk = Walk.Standing(new MapPoint(place.X + meters, place.Y), new DateTimeOffset(now).ToUnixTimeMilliseconds());
        }

        Bill Ask(Phone seller, Phone payer, int amount, string reason = "Coiffure")
        {
            Do(seller, ActionKind.SendBill, $"{payer.Id}|{reason}", amount);
            return PapersOf(payer).Bills.FirstOrDefault(bill => bill.Reason == reason && bill.Amount == amount);
        }

        void Offer(Phone from, Phone to, DealKind kind, int amount, int length, int interest = 0, string task = "Balayer la cour") =>
            Do(from, ActionKind.ProposeDeal, new Terms { ToId = to.Id, Kind = kind, Amount = amount, Length = length, Interest = interest, Task = task }.Encode());

        Terms Sign(Phone from, Phone to, DealKind kind, int amount, int length, int interest = 0)
        {
            Offer(from, to, kind, amount, length, interest);
            Terms offered = PapersOf(to).Deals.Single(deal => deal.State == DealState.Proposed);
            Do(to, ActionKind.AnswerDeal, offered.Id, 1);
            Terms signed = PapersOf(to).Deals.Single(deal => deal.Id == offered.Id);
            Assert.That(signed.State, Is.EqualTo(DealState.Running), LastNotice(to));
            return signed;
        }

        /// <param name="fed">Ceux qui mangent pendant ce temps : la faim mène à l'hôpital, et sa facture vide La Vague.</param>
        void PassDays(double days, params Phone[] fed)
        {
            for (int i = 0; i < days * 4; i++)
            {
                foreach (Phone phone in fed) phone.World.Player.Needs[NeedType.Hunger] = 100f;
                Wait(GameDay / 4);
            }
        }

        /// <summary>Quitte le jeu pour de bon.</summary>
        void Quit(Phone phone)
        {
            server.Disconnect(phone.Player, phone);
            Wait(50);
        }

        int PaidTo(Phone phone, string label) => phone.World.Wave.History.Count(entry => entry.label.Contains(label));

        // ---------------------------------------------------------------- Étape 1

        [Test]
        public void Gesture_ForEveryone_OrForSomeoneClose()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Gather(aya, koffi);
            Do(aya, ActionKind.MakeGesture, "", (int)Gesture.Clap);
            PacketReader seen = koffi.All(ServerMessage.Gesture).Single();
            Assert.That((seen.Text(), (Gesture)seen.Byte(), seen.Text()), Is.EqualTo((aya.Id, Gesture.Clap, "")));
            Assert.That(Notices(koffi, "Aya"), Is.Zero, "personne n'est prévenu");

            foreach (Gesture tender in new[] { Gesture.HoldHand, Gesture.Hug, Gesture.CheekKiss, (Gesture)200 }) Do(aya, ActionKind.MakeGesture, koffi.Id, (int)tender);
            Do(aya, ActionKind.MakeGesture, "", 256 + (int)Gesture.Clap);
            Assert.That(koffi.All(ServerMessage.Gesture), Has.Count.EqualTo(1));

            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Bow);
            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Clap);
            Assert.That(koffi.All(ServerMessage.Gesture), Has.Count.EqualTo(3));
            Assert.That(Notices(koffi, "Aya"), Is.EqualTo(1), "un seul message à la fois");

            Wait(11);
            Move(koffi, 20f);
            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Clap);
            Assert.That(LastNotice(aya), Does.Contain("Approche-toi"));
            for (int i = 0; i < 10; i++) Do(aya, ActionKind.MakeGesture, "", (int)Gesture.Point);
            Assert.That(koffi.All(ServerMessage.Gesture).Count, Is.LessThan(9), "pas en boucle");
        }

        [Test]
        public void Gesture_Standing_NeedsToStandUp()
        {
            Phone aya = JoinStreet("Aya");
            aya.Player.Seat = 0;
            foreach (Gesture gesture in new[] { Gesture.Dance, Gesture.Lean, Gesture.Bow }) Do(aya, ActionKind.MakeGesture, "", (int)gesture);
            Assert.That(aya.All(ServerMessage.Gesture), Is.Empty);
            Do(aya, ActionKind.MakeGesture, "", (int)Gesture.Clap);
            Assert.That(aya.All(ServerMessage.Gesture), Has.Count.EqualTo(1));
        }

        [Test]
        public void Act_IsReadNearby_FilteredAndLimited()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi"), awa = JoinStreet("Awa"), yao = JoinStreet("Yao");
            Gather(aya, koffi, awa, yao);
            Move(awa, 40f);
            Do(yao, ActionKind.Block, aya.Id);
            Do(aya, ActionKind.DoAct, "cherche\nses clés, connard " + new string('a', 200));
            PacketReader act = koffi.All(ServerMessage.Act).Single();
            Assert.That((act.Text(), act.Text()), Is.EqualTo((aya.Id, "Aya")));
            string text = act.Text();
            Assert.That(text, Does.StartWith("cherche ses clés, •••").And.Length.LessThanOrEqualTo(Protocol.MaxActLength));
            Assert.That(aya.All(ServerMessage.Act), Has.Count.EqualTo(1));
            Assert.That(awa.All(ServerMessage.Act), Is.Empty, "trop loin");
            Assert.That(yao.All(ServerMessage.Act), Is.Empty, "bloqué");
            Assert.That(koffi.Player.HeardMessages.Last(), Does.Contain("connard"), "le modérateur lit ce qui a été tapé");

            Do(aya, ActionKind.DoAct, " \n ");
            for (int i = 0; i < 10; i++) Do(aya, ActionKind.DoAct, "danse");
            Assert.That(koffi.All(ServerMessage.Act).Count, Is.LessThanOrEqualTo(5));
        }

        [Test]
        public void Act_IsAlsoReadAtHome()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Befriend(aya, koffi);
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.SetAccess, "", 1);
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.SameAs(aya.Player));
            Do(koffi, ActionKind.DoAct, "frappe à la porte");
            Assert.That(aya.All(ServerMessage.Act), Has.Count.EqualTo(1));
        }

        [Test]
        public void Phrases_FollowTheWayOfAMessage()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Gather(aya, koffi);
            for (int i = 0; i < Phrase.All.Count; i++)
            {
                Do(aya, ActionKind.SayPhrase, "", i);
                Wait(11);
                Gather(aya, koffi);
            }
            Assert.That(koffi.Chats, Is.EqualTo(Phrase.All.Select(phrase => phrase.Text)), "aucune n'est masquée par le filtre");
            Do(aya, ActionKind.SayPhrase, "", -1);
            Do(aya, ActionKind.SayPhrase, "", Phrase.All.Count);
            Assert.That(koffi.Chats, Has.Count.EqualTo(Phrase.All.Count));
        }

        [Test]
        public void Prison_AllowsActsAndPhrases_NotBills()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Bill bill = Ask(koffi, aya, 5000);
            aya.World.Law.Arrest("Test.");
            Wait(1);
            Assert.That(aya.World.Law.IsJailed);
            int before = aya.World.Wave.Balance;
            Do(aya, ActionKind.DoAct, "regarde le mur");
            Do(aya, ActionKind.SayPhrase, "", 0);
            Assert.That(aya.All(ServerMessage.Act), Has.Count.EqualTo(1));
            Assert.That(aya.Chats, Has.Count.EqualTo(1));
            Do(aya, ActionKind.AnswerBill, bill.Id, 2);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(before));
            Do(aya, ActionKind.AnswerBill, bill.Id, 0);
            Assert.That(PapersOf(aya).Bills, Is.Empty, "refuser reste possible");
        }

        string StoryOf(Phone phone, string id)
        {
            Do(phone, ActionKind.SeePlayer, id);
            PacketReader packet = phone.All(ServerMessage.Profile).Last();
            packet.Text();
            packet.Byte();
            packet.Text();
            packet.Text();
            packet.Look();
            packet.Byte();
            for (int i = 0; i < 3; i++) packet.Text();
            packet.Byte();
            return packet.Text();
        }

        [Test]
        public void Story_IsForFriends_UnlessSheChooses()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi"), awa = Join("Awa");
            Befriend(aya, koffi);
            Do(aya, ActionKind.SetStory, "Née à\nBouaké, connard, elle vend du garba. " + new string('x', 400));
            string story = aya.Player.Account.Story;
            Assert.That(story, Does.StartWith("Née à Bouaké, •••, elle vend").And.Length.LessThanOrEqualTo(Protocol.MaxStoryLength));
            Assert.That(StoryOf(koffi, aya.Id), Is.EqualTo(story));
            Assert.That(StoryOf(awa, aya.Id), Is.Empty, "une inconnue ne la lit pas");
            Choose(aya, PrivacySetting.Story, Audience.Everyone);
            Assert.That(StoryOf(awa, aya.Id), Is.EqualTo(story));
            Choose(aya, PrivacySetting.Story, Audience.Nobody);
            Assert.That(StoryOf(koffi, aya.Id), Is.Empty);

            PacketReader card = aya.All(ServerMessage.Card).Last();
            card.Text();
            card.Byte();
            for (int i = 0; i < 3; i++) card.Byte();
            Assert.That(((Audience)card.Byte(), card.Text()), Is.EqualTo((Audience.Nobody, story)));

            for (int i = 0; i < 10; i++) Do(aya, ActionKind.SetStory, "Version " + i);
            Assert.That(aya.Player.Account.Story, Is.EqualTo("Version 2"), "quatre fois par minute");
            Wait(61);
            Do(aya, ActionKind.SetStory);
            Assert.That(aya.Player.Account.Story, Is.Empty);
        }

        // ---------------------------------------------------------------- Papiers

        [Test]
        public void Paper_ShowsTheCharacterOnly_ToTheOneInFront()
        {
            Phone aya = JoinStreet("Aya Koné"), koffi = JoinStreet("Koffi"), awa = JoinStreet("Awa");
            Gather(aya, koffi, awa);
            Do(aya, ActionKind.ShowPaper, koffi.Id, (int)PaperKind.Identity);
            Paper card = Paper.Read(koffi.All(ServerMessage.Paper).Single());
            Assert.That((card.OwnerId, card.OwnerName, card.HomeId, card.JobId, card.CarId), Is.EqualTo((aya.Id, "Aya Koné", "yopougon", "", "")));
            Assert.That(card.Number, Does.Not.Contain(aya.Id).And.Not.Contain(aya.Player.Account.Code));
            Assert.That(awa.All(ServerMessage.Paper), Is.Empty);

            Do(aya, ActionKind.ShowPaper, koffi.Id, (int)PaperKind.Licence);
            Assert.That(LastNotice(aya), Does.Contain("permis"));
            Do(aya, ActionKind.ShowPaper, koffi.Id, (int)PaperKind.CarPapers);
            Assert.That(LastNotice(aya), Does.Contain("voiture"));
            Do(aya, ActionKind.ShowPaper, koffi.Id, 9);
            Move(koffi, 20f);
            Do(aya, ActionKind.ShowPaper, koffi.Id);
            Do(aya, ActionKind.Block, awa.Id);
            Do(aya, ActionKind.ShowPaper, awa.Id);
            Assert.That(koffi.All(ServerMessage.Paper), Has.Count.EqualTo(1));
            Assert.That(awa.All(ServerMessage.Paper), Is.Empty);

            aya.World.TakeJob(Job.All.First(job => job.IsIllegal));
            Assert.That(aya.World.Job, Is.Not.Null);
            server.SaveAll();
            server = NewServer();
            aya = JoinStreet("Aya", aya.Token);
            koffi = JoinStreet("Koffi", koffi.Token);
            Gather(aya, koffi);
            Do(aya, ActionKind.ShowPaper, koffi.Id);
            Paper again = Paper.Read(koffi.All(ServerMessage.Paper).Single());
            Assert.That((again.Number, again.JobId), Is.EqualTo((card.Number, "")), "même numéro, et un métier illégal ne se lit pas");
        }

        [Test]
        public void Paper_ShowsTheCar()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            GetCar(aya);
            Gather(aya, koffi);
            Do(aya, ActionKind.ShowPaper, koffi.Id, (int)PaperKind.Licence);
            Do(aya, ActionKind.ShowPaper, koffi.Id, (int)PaperKind.CarPapers);
            Assert.That(koffi.All(ServerMessage.Paper), Has.Count.EqualTo(1), "un par minute à la même personne");
            Assert.That(LastNotice(aya), Does.Contain("Attends une minute"));
            Wait(61);
            Gather(aya, koffi);
            Do(aya, ActionKind.ShowPaper, koffi.Id, (int)PaperKind.CarPapers);
            List<Paper> shown = koffi.All(ServerMessage.Paper).Select(Paper.Read).ToList();
            Assert.That(shown.Select(paper => (paper.CarId, paper.HomeId)), Is.EqualTo(new[] { ("", "yopougon"), ("expresso", "yopougon") }));
        }

        // ---------------------------------------------------------------- Factures

        [Test]
        public void Bill_IsPaidOnce_WithWave()
        {
            (Phone aya, Phone koffi) = SideBySide(false);
            Bill bill = Ask(koffi, aya, 10000);
            Assert.That((bill.OtherId, bill.OtherName, bill.IsMine), Is.EqualTo((koffi.Id, "Koffi", false)));
            Assert.That(PapersOf(koffi).Bills.Single().IsMine);
            int own = koffi.World.Wave.OwnBalance;
            Do(aya, ActionKind.AnswerBill, bill.Id, 2);
            Do(aya, ActionKind.AnswerBill, bill.Id, 2, number: aya.Actions);
            Do(aya, ActionKind.AnswerBill, bill.Id, 2);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(200000 - 10100), "une fois, frais compris");
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(210000));
            Assert.That(koffi.World.Wave.OwnBalance, Is.EqualTo(own), "l'argent d'un joueur n'ouvre pas de commerce");
            Assert.That(PapersOf(aya).Bills, Is.Empty);
            Assert.That(PapersOf(koffi).Bills, Is.Empty);
            Do(aya, ActionKind.CancelSend, "", aya.World.Wave.History[0].id);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(200000 - 10100), "une facture payée ne s'annule pas");
        }

        [Test]
        public void Bill_Refusals_TakeNothing()
        {
            (Phone aya, Phone koffi) = SideBySide();
            foreach (int amount in new[] { -5, 0, 99, 1000001 }) Do(koffi, ActionKind.SendBill, $"{aya.Id}|Coiffure", amount);
            Do(koffi, ActionKind.SendBill, $"{aya.Id}|  ", 5000);
            Do(koffi, ActionKind.SendBill, aya.Id, 5000);
            Do(koffi, ActionKind.SendBill, $"{koffi.Id}|Moi", 5000);
            Move(koffi, 20f);
            Do(koffi, ActionKind.SendBill, $"{aya.Id}|Coiffure", 5000);
            Assert.That(aya.Player.Account.Bills, Is.Empty);
            Gather(aya, koffi);

            Bill rich = Ask(koffi, aya, 900000);
            int cash = aya.World.Money, wave = aya.World.Wave.Balance;
            Do(aya, ActionKind.AnswerBill, rich.Id, 2);
            Assert.That(LastNotice(aya), Does.Contain("insuffisant"));
            Do(aya, ActionKind.AnswerBill, rich.Id, 1);
            Assert.That(LastNotice(aya), Does.Contain("Pas assez de liquide"));
            Move(koffi, 20f);
            Do(aya, ActionKind.AnswerBill, rich.Id, 1);
            Assert.That(LastNotice(aya), Does.Contain("Approche-toi"));
            Do(aya, ActionKind.AnswerBill, rich.Id, 7);
            Do(aya, ActionKind.AnswerBill, "inconnue", 2);
            Do(koffi, ActionKind.AnswerBill, rich.Id, 0);
            Do(aya, ActionKind.CancelBill, rich.Id);
            Assert.That((aya.World.Money, aya.World.Wave.Balance), Is.EqualTo((cash, wave)));
            Assert.That(aya.Player.Account.Bills, Has.Count.EqualTo(1), "seul celui qui l'a faite la retire");
            Do(koffi, ActionKind.CancelBill, rich.Id);
            Assert.That(PapersOf(aya).Bills, Is.Empty);
        }

        [Test]
        public void Bill_IsNotSpam()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Bill first = Ask(koffi, aya, 1000);
            Ask(koffi, aya, 1000);
            Assert.That(PapersOf(aya).Bills, Has.Count.EqualTo(1), "double appui");
            Ask(koffi, aya, 2000);
            Ask(koffi, aya, 3000);
            Ask(koffi, aya, 4000);
            Assert.That(PapersOf(aya).Bills, Has.Count.EqualTo(Bill.MaxWaiting));
            Do(aya, ActionKind.AnswerBill, first.Id, 0);
            Assert.That(LastNotice(koffi), Does.Contain("refuse"));
            Wait(61);
            Gather(aya, koffi);
            Assert.That(Ask(koffi, aya, 6000), Is.Null, "il vient de refuser");
            Wait(600);
            Gather(aya, koffi);
            Assert.That(Ask(koffi, aya, 6000), Is.Not.Null);
            for (int i = 0; i < 10; i++)
            {
                Do(koffi, ActionKind.CancelBill, PapersOf(aya).Bills.LastOrDefault()?.Id ?? "");
                Ask(koffi, aya, 7000 + i);
            }
            Assert.That(Notices(koffi, "Attends une minute"), Is.GreaterThan(0), "cinq par minute");
        }

        [Test]
        public void Bill_NewcomersCannotGiveMoney()
        {
            Phone aya = Equip(JoinStreet("Aya"), deposit: 100000), koffi = Equip(JoinStreet("Koffi"));
            Gather(aya, koffi);
            Bill bill = Ask(koffi, aya, 5000);
            int cash = aya.World.Money;
            Do(aya, ActionKind.AnswerBill, bill.Id, 1);
            Assert.That(LastNotice(aya), Does.Contain("trop récent"));
            Do(aya, ActionKind.AnswerBill, bill.Id, 2);
            Assert.That(LastNotice(aya), Does.Contain("trop récent"));
            Assert.That((aya.World.Money, aya.World.Wave.Balance), Is.EqualTo((cash, 100000)));
        }

        [Test]
        public void Bill_InCash_TakesCleanMoneyOnly_AndGiftsStayGifts()
        {
            (Phone aya, Phone koffi) = SideBySide();
            aya.World.TakeBack(30000, 30000);
            int clean = aya.World.CleanMoney, cash = koffi.World.Money, own = koffi.World.Wave.OwnBalance;
            Bill rich = Ask(koffi, aya, clean + 100);
            int told = koffi.All(ServerMessage.Notice).Count;
            Do(aya, ActionKind.AnswerBill, rich.Id, 1);
            Assert.That(LastNotice(aya), Does.Contain("argent illégal"));
            Assert.That((aya.World.Money, aya.World.DirtyMoney, koffi.World.Money), Is.EqualTo((clean + 30000, 30000, cash)));
            Assert.That(koffi.All(ServerMessage.Notice), Has.Count.EqualTo(told), "l'autre n'en sait rien");
            Assert.That(PapersOf(aya).Bills, Has.Count.EqualTo(1));

            Do(aya, ActionKind.AnswerBill, Ask(koffi, aya, 50000).Id, 1);
            Assert.That((aya.World.Money, aya.World.DirtyMoney), Is.EqualTo((clean - 20000, 30000)), "la part illégale reste chez elle");
            Assert.That((koffi.World.Money, koffi.World.DirtyMoney), Is.EqualTo((cash + 50000, 0)));

            Kiosk agent = Kiosk.Of(StreetMap.Of("yopougon")).First(kiosk => kiosk.IsWaveAgent);
            koffi.Player.Walk = Walk.Standing(agent.Counter, new DateTimeOffset(now).ToUnixTimeMilliseconds());
            Do(koffi, ActionKind.Deposit, "", 50000);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(250000), LastNotice(koffi));
            Assert.That(koffi.World.Wave.OwnBalance, Is.EqualTo(own), "déposé, cela reste l'argent d'un autre");
        }

        [Test]
        public void Bill_InCash_NotDuringAChase()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Bill bill = Ask(koffi, aya, 5000);
            int cash = aya.World.Money;
            foreach (Phone chased in new[] { aya, koffi })
            {
                chased.Player.ChasedUntil = long.MaxValue;
                Do(aya, ActionKind.AnswerBill, bill.Id, 1);
                chased.Player.ChasedUntil = 0;
                Assert.That(LastNotice(aya), Does.Contain("police"));
            }
            Assert.That(aya.World.Money, Is.EqualTo(cash));
        }

        [Test]
        public void Bill_TwentyWaiting_AreEnough()
        {
            (Phone aya, Phone koffi) = SideBySide();
            for (int i = 0; i < 20; i++)
                aya.Player.Account.Bills.Add(new AskedBill { Id = "b" + i, FromId = "autre" + i, Reason = "Test", Amount = 1000, At = now });
            Assert.That(Ask(koffi, aya, 5000), Is.Null);
            Assert.That(LastNotice(koffi), Does.Contain("trop de factures"));
            aya.Player.Account.Bills.RemoveAt(0);
            Assert.That(Ask(koffi, aya, 5000), Is.Not.Null);
        }

        [Test]
        public void Papers_AlsoPassInsideAHome()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Phone awa = Join("Awa");
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.SetAccess, "", 1);
            Do(aya, ActionKind.ShowPaper, koffi.Id);
            Assert.That(LastNotice(aya), Does.Contain("pas dans la maison"));
            Do(koffi, ActionKind.Visit, aya.Id);
            Do(koffi, ActionKind.ShowPaper, aya.Id);
            Assert.That(aya.All(ServerMessage.Paper), Has.Count.EqualTo(1));
            int cash = koffi.World.Money;
            Do(aya, ActionKind.AnswerBill, Ask(koffi, aya, 5000).Id, 1);
            Assert.That(koffi.World.Money, Is.EqualTo(cash + 5000), LastNotice(aya));
            Sign(aya, koffi, DealKind.Work, 5000, 2);
            Do(awa, ActionKind.ShowPaper, aya.Id);
            Assert.That(aya.All(ServerMessage.Paper), Has.Count.EqualTo(1), "pas dans cette maison");
        }

        [Test]
        public void Bill_InCash_StopsAtWhatCanBeCarried()
        {
            (Phone aya, Phone koffi) = SideBySide();
            koffi.World.Earn(koffi.World.CashRoom - 1000);
            int cash = aya.World.Money, full = koffi.World.Money;
            Bill bill = Ask(koffi, aya, 5000);
            Do(aya, ActionKind.AnswerBill, bill.Id, 1);
            Assert.That(LastNotice(aya), Does.Contain("autant de liquide"));
            Assert.That((aya.World.Money, koffi.World.Money), Is.EqualTo((cash, full)));
        }

        [Test]
        public void Bill_RepeatedPayments_RaiseAnAlert()
        {
            (Phone aya, Phone koffi) = SideBySide();
            for (int i = 1; i <= 3; i++) Do(aya, ActionKind.AnswerBill, Ask(koffi, aya, 1000 * i).Id, i == 2 ? 1 : 2);
            Assert.That(LastNotice(aya), Does.Contain("3e envoi"));
            Assert.That(File.ReadAllText(Path.Combine(folder, "signalements.jsonl")), Does.Contain(koffi.Id));
        }

        [Test]
        public void Bill_WaitsForAnAbsentPlayer_ThenExpires()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Bill bill = Ask(koffi, aya, 10000);
            Ask(koffi, aya, 20000);
            Quit(koffi);
            server.SaveAll();
            server = NewServer();
            aya = Join("Aya", aya.Token);
            Assert.That(PapersOf(aya).Bills, Has.Count.EqualTo(2), "le redémarrage n'oublie rien");
            Do(aya, ActionKind.AnswerBill, bill.Id, 2);
            koffi = Join("Koffi", koffi.Token);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(210000));
            Assert.That(LastNotice(koffi), Does.Contain("a payé ta facture"));
            now = now.AddDays(Bill.Days);
            server.Tick();
            Assert.That(PapersOf(aya).Bills, Is.Empty);
            Assert.That(PapersOf(koffi).Bills, Is.Empty);
        }

        [Test]
        public void Block_CancelsWhatWasWaiting()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Bill bill = Ask(koffi, aya, 10000);
            Offer(aya, koffi, DealKind.Work, 5000, 3);
            string deal = PapersOf(koffi).Deals.Single().Id;
            Do(aya, ActionKind.Block, koffi.Id);
            Assert.That(PapersOf(aya).Bills.Count + PapersOf(koffi).Bills.Count + PapersOf(aya).Deals.Count + PapersOf(koffi).Deals.Count, Is.Zero);
            Do(aya, ActionKind.AnswerBill, bill.Id, 2);
            Do(koffi, ActionKind.AnswerDeal, deal, 1);
            Do(koffi, ActionKind.SendBill, $"{aya.Id}|Coiffure", 5000);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(200000));
            Assert.That(PapersOf(aya).Bills, Is.Empty);
        }

        // ---------------------------------------------------------------- Contrats

        [Test]
        public void Deal_RefusesBadTerms()
        {
            (Phone aya, Phone koffi) = SideBySide(false);
            Offer(aya, koffi, DealKind.Work, 999, 3);
            Offer(aya, koffi, DealKind.Work, 5000, 15);
            Offer(aya, koffi, DealKind.Work, 5000, 3, task: " ");
            Offer(aya, koffi, (DealKind)9, 5000, 3);
            Offer(aya, koffi, DealKind.Loan, 50000, 3);
            Assert.That(LastNotice(aya), Does.Contain("entre amis"));
            Befriend(aya, koffi);
            Offer(aya, koffi, DealKind.Loan, 500001, 3);
            Offer(aya, koffi, DealKind.Loan, 50000, 3, 11);
            Offer(aya, koffi, DealKind.Loan, 300000, 3);
            Assert.That(LastNotice(aya), Does.Contain("insuffisant"));
            Offer(aya, koffi, DealKind.CarRent, 5000, 3);
            Assert.That(LastNotice(aya), Does.Contain("voiture"));
            Do(aya, ActionKind.ProposeDeal, "n'importe|quoi");
            Move(koffi, 20f);
            Offer(aya, koffi, DealKind.Work, 5000, 3);
            Assert.That(aya.Player.Account.Deals.Concat(koffi.Player.Account.Deals), Is.Empty);
        }

        [Test]
        public void Deal_ProposalExpires_AndOnlyTheOtherSigns()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Offer(aya, koffi, DealKind.Work, 5000, 3);
            Offer(aya, koffi, DealKind.Work, 90000, 3);
            Terms offered = PapersOf(koffi).Deals.Single();
            Assert.That((offered.Amount, offered.Task, offered.FromName), Is.EqualTo((5000, "Balayer la cour", "Aya")), "une seule à la fois, aux termes d'origine");
            Do(aya, ActionKind.AnswerDeal, offered.Id, 1);
            Assert.That(PapersOf(aya).Deals.Single().State, Is.EqualTo(DealState.Proposed), "on ne signe pas pour l'autre");
            Wait(601);
            Assert.That(PapersOf(koffi).Deals, Is.Empty);
            Do(koffi, ActionKind.AnswerDeal, offered.Id, 1);
            Assert.That(LastNotice(koffi), Does.Contain("n'attend plus"));

            Gather(aya, koffi);
            Offer(aya, koffi, DealKind.Work, 5000, 3);
            Do(koffi, ActionKind.AnswerDeal, PapersOf(koffi).Deals.Single().Id, 0);
            Offer(aya, koffi, DealKind.Work, 5000, 3);
            Assert.That(PapersOf(koffi).Deals, Is.Empty, "refusé : on n'insiste pas");
        }

        [Test]
        public void Work_IsPaidEachDay_ThenEnds()
        {
            (Phone aya, Phone koffi) = SideBySide(false);
            Sign(aya, koffi, DealKind.Work, 5000, 2);
            PassDays(0.75, aya, koffi);
            Assert.That(PaidTo(koffi, "Salaire de chez Aya"), Is.Zero, "une journée entière d'abord");
            PassDays(0.25, aya, koffi);
            Wait(1);
            Assert.That(PaidTo(koffi, "Salaire de chez Aya"), Is.EqualTo(1));
            Assert.That(aya.World.Wave.History.First(entry => entry.label.Contains("Salaire")).amount, Is.EqualTo(-5050));
            Assert.That(PapersOf(koffi).Deals.Single().Paid, Is.EqualTo(1));
            PassDays(2, aya, koffi);
            Assert.That(PaidTo(koffi, "Salaire de chez Aya"), Is.EqualTo(2));
            Assert.That(PapersOf(aya).Deals, Is.Empty);
        }

        [Test]
        public void Work_FallsOnceEach_OfflineAndAfterARestart()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Sign(aya, koffi, DealKind.Work, 5000, 5);
            Quit(aya);
            Quit(koffi);
            Wait(GameDay);
            server.SaveAll();
            server = NewServer();
            now = now.AddSeconds(2 * GameDay);
            server.Tick();
            server = NewServer();
            server.Tick();
            Wait(5);
            koffi = Join("Koffi", koffi.Token);
            Assert.That(PaidTo(koffi, "Salaire de chez Aya"), Is.EqualTo(3));
            Assert.That(PapersOf(koffi).Deals.Single().Paid, Is.EqualTo(3));
            aya = Join("Aya", aya.Token);
            Assert.That(PaidTo(aya, "Salaire de Koffi"), Is.EqualTo(3));
        }

        [Test]
        public void Work_Unpaid_StopsAfterTwoDays()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Sign(aya, koffi, DealKind.Work, 50000, 5);
            aya.World.Wave.TryPay(aya.World.Wave.Balance, "Folie");
            Quit(koffi);
            PassDays(1);
            Terms late = PapersOf(aya).Deals.Single();
            Assert.That((late.State, late.Missed, late.Paid), Is.EqualTo((DealState.Late, 1, 0)));
            PassDays(1);
            Assert.That(PapersOf(aya).Deals, Is.Empty);
            koffi = Join("Koffi", koffi.Token);
            Assert.That(Notices(koffi, "deux jours de suite"), Is.EqualTo(1), "il l'apprend à son retour");
        }

        [Test]
        public void Work_TheOneWhoBreaks_LosesTheDay()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Terms deal = Sign(aya, koffi, DealKind.Work, 5000, 5);
            Do(koffi, ActionKind.EndDeal, deal.Id);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(200000));
            deal = Sign(aya, koffi, DealKind.Work, 5000, 5);
            Do(aya, ActionKind.RemoveFriend, koffi.Id);
            Do(aya, ActionKind.EndDeal, deal.Id);
            Assert.That(PapersOf(koffi).Deals, Is.Empty);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(205000), "la journée commencée est payée, une fois");
        }

        [Test]
        public void Loan_IsPaidBackEachMonth_EvenAfterABlock()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Terms loan = Sign(aya, koffi, DealKind.Loan, 100000, 3, 10);
            Do(koffi, ActionKind.AnswerDeal, loan.Id, 1);
            Assert.That((aya.World.Wave.Balance, koffi.World.Wave.Balance), Is.EqualTo((200000 - 101000, 300000)));
            Assert.That(koffi.World.Wave.OwnBalance, Is.EqualTo(200000));
            Offer(aya, koffi, DealKind.Loan, 10000, 1);
            Do(koffi, ActionKind.AnswerDeal, PapersOf(koffi).Deals.Single(deal => deal.State == DealState.Proposed).Id, 1);
            Assert.That(LastNotice(koffi), Does.Contain("prêt en cours"));

            Do(koffi, ActionKind.Block, aya.Id);
            Assert.That(PapersOf(koffi).Deals.Single().Id, Is.EqualTo(loan.Id));
            Quit(koffi);
            Quit(aya);
            now = now.AddSeconds(7 * GameDay);
            server.Tick();
            now = now.AddSeconds(14 * GameDay);
            server.Tick();
            aya = Join("Aya", aya.Token);
            Assert.That(aya.World.Wave.History.Where(entry => entry.label == "Prêt à Koffi" && entry.amount > 0).Sum(entry => entry.amount), Is.EqualTo(110000));
            Assert.That(PapersOf(aya).Deals, Is.Empty);
        }

        [Test]
        public void Loan_Late_IsTriedAgainEachDay()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Terms loan = Sign(aya, koffi, DealKind.Loan, 100000, 2);
            koffi.World.Wave.TryPay(koffi.World.Wave.Balance, "Folie");
            Do(koffi, ActionKind.EndDeal, loan.Id);
            Assert.That(LastNotice(koffi), Does.Contain("il faut rendre"));
            Assert.That(PapersOf(koffi).Deals, Has.Count.EqualTo(1), "tant qu'il doit, il reste lié");
            koffi.World.QuitJob();
            now = now.AddSeconds(7 * GameDay + 60);
            server.Tick();
            Terms late = PapersOf(koffi).Deals.Single();
            Assert.That((late.State, late.Missed, late.Paid), Is.EqualTo((DealState.Late, 1, 0)));
            koffi.World.Wave.ReceivePot(80000, "Test");
            PassDays(1);
            Terms back = PapersOf(koffi).Deals.Single();
            Assert.That((back.State, back.Missed, back.Paid), Is.EqualTo((DealState.Running, 0, 1)));
            Assert.That(aya.World.Wave.History.Count(entry => entry.label == "Prêt à Koffi" && entry.amount == 50000), Is.EqualTo(1), "sans intérêt de plus");
        }

        [Test]
        public void Loan_EndsEarly_PaidOrForgiven()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Terms loan = Sign(aya, koffi, DealKind.Loan, 100000, 3, 10);
            Do(koffi, ActionKind.EndDeal, loan.Id);
            Do(koffi, ActionKind.EndDeal, loan.Id);
            Assert.That((aya.World.Wave.Balance, koffi.World.Wave.Balance), Is.EqualTo((99000 + 110000, 300000 - 111100)));
            loan = Sign(aya, koffi, DealKind.Loan, 50000, 1);
            Do(aya, ActionKind.EndDeal, loan.Id);
            Assert.That(PapersOf(koffi).Deals, Is.Empty, "dette effacée");
        }

        [Test]
        public void Signature_ChecksEverythingAgain()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Offer(aya, koffi, DealKind.Loan, 100000, 2);
            string id = PapersOf(koffi).Deals.Single().Id;
            aya.World.Wave.TryPay(150000, "Folie");
            Do(koffi, ActionKind.AnswerDeal, id, 1);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(200000));
            Assert.That(LastNotice(koffi), Does.Contain("pour le moment").And.Not.Contain("olde"), "son solde ne se dit pas");
            Assert.That(LastNotice(aya), Does.Contain("insuffisant"));
        }

        (Phone Owner, Phone Renter) Renting()
        {
            (Phone aya, Phone koffi) = SideBySide();
            GetCar(aya);
            Offer(aya, koffi, DealKind.CarRent, 10000, 2);
            Assert.That(LastNotice(aya), Does.Contain("n'a pas le permis"));
            GetLicence(koffi);
            Gather(aya, koffi);
            return (aya, koffi);
        }

        [Test]
        public void CarRent_GivesTheWheel_ThenTakesItBack()
        {
            (Phone aya, Phone koffi) = Renting();
            Board(koffi, aya, true);
            Assert.That(koffi.Player.Car, Is.Null);
            Gather(koffi);
            int owner = aya.World.Wave.Balance, renter = koffi.World.Wave.Balance;
            Sign(aya, koffi, DealKind.CarRent, 10000, 2);
            Assert.That((aya.World.Wave.Balance, koffi.World.Wave.Balance), Is.EqualTo((owner, renter - 10100)), "payé d'avance, versé une fois la journée passée");
            Board(koffi, aya, true);
            Assert.That(koffi.Player.Car?.Driver, Is.SameAs(koffi.Player), LastNotice(koffi));
            PassDays(1, aya, koffi);
            Assert.That(PaidTo(aya, "Voiture louée à Koffi"), Is.EqualTo(1));
            Assert.That(koffi.Player.Car, Is.Not.Null, "deuxième jour");
            PassDays(1, aya, koffi);
            Assert.That(PaidTo(aya, "Voiture louée à Koffi"), Is.EqualTo(2));
            Assert.That(PaidTo(koffi, "Voiture de Aya, un jour"), Is.EqualTo(2));
            Assert.That(PapersOf(koffi).Deals, Is.Empty);
            Assert.That(koffi.Player.Car, Is.Null, "il rend le volant");
        }

        [Test]
        public void CarRent_CarSold_GivesTheDayBack()
        {
            (Phone aya, Phone koffi) = Renting();
            int before = koffi.World.Wave.Balance;
            Sign(aya, koffi, DealKind.CarRent, 10000, 3);
            Do(aya, ActionKind.SellCar);
            Assert.That(aya.World.Garage.Car, Is.Null);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(before), "frais compris");
            Assert.That(PapersOf(koffi).Deals, Is.Empty);
            Assert.That(PaidTo(aya, "Voiture louée"), Is.Zero);
        }

        [Test]
        public void CarRent_BreakingIt_AndAnAbsentOwner()
        {
            (Phone aya, Phone koffi) = Renting();
            int renter = koffi.World.Wave.Balance;
            Terms deal = Sign(aya, koffi, DealKind.CarRent, 10000, 3);
            Do(aya, ActionKind.EndDeal, deal.Id);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(renter), "le propriétaire rompt : jour rendu");
            deal = Sign(aya, koffi, DealKind.CarRent, 10000, 3);
            Do(koffi, ActionKind.EndDeal, deal.Id);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(renter), "le locataire rompt sans avoir eu la voiture");
            Wait(61);
            Gather(aya, koffi);
            deal = Sign(aya, koffi, DealKind.CarRent, 10000, 3);
            Wait(290);
            Wait(15);
            Do(koffi, ActionKind.EndDeal, deal.Id);
            Assert.That(PaidTo(aya, "Voiture louée à Koffi"), Is.EqualTo(1), "il l'a eue cinq minutes : jour dû");

            Gather(aya, koffi);
            Sign(aya, koffi, DealKind.CarRent, 10000, 3);
            Wait(301);
            Quit(aya);
            PassDays(3, koffi);
            Assert.That(PapersOf(koffi).Deals, Is.Empty);
            Assert.That(PaidTo(koffi, "jour rendu"), Is.EqualTo(3));
            aya = Join("Aya", aya.Token);
            Assert.That(PaidTo(aya, "Voiture louée à Koffi"), Is.EqualTo(2), "seul le jour où la voiture est sortie est dû");
        }

        [Test]
        public void CarRent_CarLeftInTheGarage_IsNotDue()
        {
            (Phone aya, Phone koffi) = Renting();
            int renter = koffi.World.Wave.Balance, owner = aya.World.Wave.Balance;
            Sign(aya, koffi, DealKind.CarRent, 10000, 2);
            Do(aya, ActionKind.StoreCar);
            PassDays(1, aya, koffi);
            Assert.That(PapersOf(koffi).Deals.Single().Paid, Is.EqualTo(1));
            Assert.That(Notices(koffi, "reportée"), Is.EqualTo(1), "elle est là, mais pas sa voiture");
            PassDays(1, aya, koffi);
            Assert.That(PapersOf(koffi).Deals, Is.Empty);
            Assert.That(PaidTo(aya, "Voiture louée"), Is.Zero);
            Assert.That(PaidTo(koffi, "jour rendu"), Is.EqualTo(1));
        }

        [Test]
        public void CarRent_DayGivenBack_KeepsItsOrigin()
        {
            (Phone aya, Phone koffi) = Renting();
            Wave wave = koffi.World.Wave;
            // 4 000 F à lui, le reste reçu d'un ami.
            wave.TryPay(wave.Balance - 4000, "Folie");
            wave.ReceiveShare(50000, "Cadeau");
            Terms deal = Sign(aya, koffi, DealKind.CarRent, 10000, 2);
            Assert.That((wave.Balance, wave.OwnBalance), Is.EqualTo((43900, 0)));
            Do(aya, ActionKind.EndDeal, deal.Id);
            Assert.That((wave.Balance, wave.OwnBalance), Is.EqualTo((54000, 4000)), "ni plus, ni moins à lui");
        }

        [Test]
        public void CarRent_CarTakenByTheBank_GivesTheDayBack()
        {
            (Phone aya, Phone koffi) = Renting();
            int before = koffi.World.Wave.Balance;
            Sign(aya, koffi, DealKind.CarRent, 10000, 3);
            SaveData life = aya.World.Save();
            life.garage.loanLeft = 5000000;
            life.garage.loanPayment = 5000000;
            life.garage.loanMonths = 1;
            life.garage.loanMissed = 1;
            aya.World.Garage.LoadFrom(life);
            aya.World.Wave.TryPay(aya.World.Wave.Balance, "Folie");
            aya.World.Garage.CloseMonth(true);
            Assert.That(aya.World.Garage.Car, Is.Null);
            Wait(2);
            Assert.That(PapersOf(koffi).Deals, Is.Empty);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(before));
        }

        /// <summary>Un disque qui lâche après quelques écritures.</summary>
        sealed class BrokenStore : IStore
        {
            readonly FileStore store;
            public int Left = int.MaxValue;
            public BrokenStore(string folder) => store = new FileStore(folder);
            public Account FindByToken(string tokenHash) => store.FindByToken(tokenHash);
            public Account Find(string id) => store.Find(id);
            public Account FindByGoogle(string googleId) => store.FindByGoogle(googleId);
            public void Load(Action<Account> visit) => store.Load(visit);
            public void Rest() => store.Rest();
            public void Add(Report report) => store.Add(report);

            public void Save(Account account)
            {
                if (Left-- <= 0) throw new IOException("Panne");
                store.Save(account);
            }
        }

        /// <summary>Coupe après chaque écriture, redémarre, renvoie l'action comme le fait le téléphone : à la fin, tout doit être comme sans panne.</summary>
        [TestCase(1), TestCase(2), TestCase(3), TestCase(4)]
        public void Crash_NeitherLosesNorCreatesMoney(int scene)
        {
            string home = folder;
            (int, int, int)? expected = null;
            bool hasCrashed = true;
            int crashes = 0;
            // Le premier passage, sans panne, donne le résultat attendu.
            for (int writes = -1; hasCrashed; writes++)
            {
                Assert.That(writes, Is.LessThan(20));
                folder = Path.Combine(home, "panne" + writes);
                now = SharedTime.Epoch.AddDays(100);
                var disk = new BrokenStore(folder);
                server = new GameServer(disk, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now, new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false };
                (Phone aya, Phone koffi) = scene == 4 ? Renting() : SideBySide();
                ActionKind kind;
                string id;
                int value;
                if (scene <= 2)
                {
                    (kind, id, value) = (ActionKind.AnswerBill, Ask(aya, koffi, 10000).Id, scene);
                }
                else if (scene == 3)
                {
                    Offer(aya, koffi, DealKind.Loan, 100000, 2);
                    (kind, id, value) = (ActionKind.AnswerDeal, PapersOf(koffi).Deals.Single().Id, 1);
                }
                else
                {
                    Terms rent = Sign(aya, koffi, DealKind.CarRent, 10000, 2);
                    Wait(301);
                    (kind, id, value) = (ActionKind.EndDeal, rent.Id, 0);
                }
                server.SaveAll();
                // On compare ce que l'action a changé : souhaits et factures diffèrent d'un passage à l'autre.
                int ayaBefore = aya.World.Money + aya.World.Wave.Balance, koffiBefore = koffi.World.Money + koffi.World.Wave.Balance;
                disk.Left = writes < 0 ? int.MaxValue : writes;
                hasCrashed = writes < 0;
                int number = ++koffi.Actions;
                try
                {
                    Do(koffi, kind, id, value, number);
                }
                catch (IOException)
                {
                    hasCrashed = true;
                    crashes++;
                }
                if (writes >= 0)
                {
                    server = NewServer();
                    aya = Join("Aya", aya.Token);
                    koffi = Join("Koffi", koffi.Token);
                    if (scene == 1)
                    {
                        // Payer en liquide demande d'être face à face.
                        Do(aya, ActionKind.GoOut);
                        Do(koffi, ActionKind.GoOut, number: koffi.Player.Account.LastAction + 1);
                        koffi.Player.Account.LastAction = number - 1;
                        Gather(aya, koffi);
                    }
                    Do(koffi, kind, id, value, number);
                }
                (int, int, int) found = (aya.World.Money + aya.World.Wave.Balance - ayaBefore, koffi.World.Money + koffi.World.Wave.Balance - koffiBefore, koffi.Player.Account.Deals.Count(deal => deal.Terms.State == DealState.Running));
                expected ??= found;
                Assert.That(found, Is.EqualTo(expected.Value), $"panne après {writes} écritures");
                Assert.That(aya.Player.Account.Owed.Count + koffi.Player.Account.Owed.Count, Is.Zero);
            }
            folder = home;
            Assert.That(crashes, Is.GreaterThanOrEqualTo(3), "la panne est passée entre les deux comptes");
        }

        [Test]
        public void OldAccounts_KeepTheirPlace()
        {
            Phone aya = Join("Aya");
            string file = Path.Combine(folder, "comptes", aya.Id + ".json");
            server.SaveAll();
            var saved = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file)).AsObject();
            foreach (string name in new[] { "Story", "StoryFor", "PaperNumber", "Bills", "Deals", "Owed", "Collected", "PaperNews", "GivenCash" }) Assert.That(saved.Remove(name), name);
            File.WriteAllText(file, saved.ToJsonString());
            server = NewServer();
            aya = Join("Aya", aya.Token);
            Assert.That((aya.Player.Account.Story, aya.Player.Account.ShowsStoryTo), Is.EqualTo(("", Audience.Known)));
            Assert.That(PapersOf(aya).Deals, Is.Empty);
        }
    }
}
