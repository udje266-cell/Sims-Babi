using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Service des policiers et des soignants, appels à l'aide, contraventions, escorte, et tous les refus.</summary>
    public partial class ServerTests
    {
        long Clock => new DateTimeOffset(now).ToUnixTimeMilliseconds();

        /// <summary>Change la vie d'un joueur comme si elle avait été enregistrée ainsi.</summary>
        static void Alter(Phone phone, Action<SaveData> change)
        {
            SaveData life = phone.World.Save();
            change(life);
            phone.World.ShowLife(life);
        }

        static void SetWanted(Phone phone, int stars) => Alter(phone, life => life.wanted = stars);

        /// <summary>Dans la rue de Yopougon, avec ce métier et le permis, déjà en service, et sans appel du jeu.</summary>
        Phone OnDuty(string name, string job, int level = 1, bool isCalled = false)
        {
            Phone phone = JoinStreet(name);
            Alter(phone, life => { life.jobId = job; life.jobLevel = level; life.garage.hasLicence = true; });
            Do(phone, ActionKind.SetDuty, "", 1);
            Assert.That(phone.Player.OnDuty, Is.EqualTo(Duty.Of(Job.Find(job))), LastNotice(phone));
            if (!isCalled) phone.Player.NextRescue = long.MaxValue;
            return phone;
        }

        static DutyState DutyOf(Phone phone) => DutyState.Read(phone.All(ServerMessage.Duty).Last());
        static HelpStatus HelpOf(Phone phone) => HelpStatus.Read(phone.All(ServerMessage.Help).Last());
        static RemotePlayer Shown(Phone viewer, string id) => viewer.All(ServerMessage.PlayerHere).Select(packet => packet.Player()).Last(player => player.Id == id);

        void Pass(double seconds)
        {
            for (double t = 0; t < seconds; t += 0.5) Wait(0.5);
        }

        /// <summary>L'appel d'un joueur, accepté par celui qui est en service et déjà à côté de lui.</summary>
        string Call(Phone client, Phone worker, HelpKind kind)
        {
            if (kind == HelpKind.Hunger) client.World.Player.Needs[NeedType.Hunger] = 5f;
            if (kind == HelpKind.Faint) client.World.Player.Needs[NeedType.Energy] = 5f;
            Gather(client, worker);
            worker.Player.NextRescue = long.MaxValue;
            Do(client, ActionKind.CallHelp, "", (int)kind);
            Assert.That(worker.Player.Proposed, Is.Not.Null, LastNotice(client));
            string id = DutyOf(worker).Call.Id;
            Do(worker, ActionKind.AnswerHelp, id, 1);
            Assert.That(DutyOf(worker).Call.Step, Is.EqualTo(HelpStep.Going));
            return id;
        }

        /// <summary>De l'arrivée au soin payé et choisi.</summary>
        void Treat(Phone client, Phone worker, string id, bool isPaid = true)
        {
            Do(worker, ActionKind.NextStep, id);
            Pass(6);
            Do(client, ActionKind.AnswerAsked, worker.Id, isPaid ? 1 : 0);
            if (!isPaid) return;
            Do(worker, ActionKind.GiveCare, id, worker.Player.Rescue.Case.Right);
            Pass(10);
        }

        /// <summary>Attend l'appel d'un personnage du jeu du cas voulu, l'accepte et se place à côté.</summary>
        string TakeGameCall(Phone worker, Func<Rescue, bool> isRight = null)
        {
            for (int i = 0; i < 200; i++)
            {
                worker.Player.NextRescue = 0;
                Wait(1);
                Rescue offered = worker.Player.Proposed;
                if (offered == null) continue;
                bool isWanted = offered.District == worker.Player.District && (isRight == null || isRight(offered));
                Do(worker, ActionKind.AnswerHelp, offered.Id, isWanted ? 1 : 0);
                if (!isWanted) continue;
                worker.Player.NextRescue = long.MaxValue;
                worker.Player.Walk = Walk.Standing(offered.Place, Clock);
                return offered.Id;
            }
            Assert.Fail("aucun appel du jeu");
            return "";
        }

        // ---------------------------------------------------------------- Service

        [Test]
        public void Duty_StartsInTheStreet_WithTheRightJob_AndIsSeen()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.SetDuty, "", 1);
            Assert.That(aya.Player.OnDuty, Is.EqualTo(DutyKind.None), "sans métier de service");
            Alter(aya, life => life.jobId = "infirmier");
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.SetDuty, "", 1);
            Assert.That(LastNotice(aya), Does.Contain("dans la rue"));
            Do(aya, ActionKind.GoOut);
            int money = aya.World.Funds;
            Do(aya, ActionKind.SetDuty, "", 1);
            Do(aya, ActionKind.SetDuty, "", 1);
            Assert.That(DutyOf(aya).IsOn);
            Assert.That(Shown(koffi, aya.Id).OnDuty, Is.EqualTo(DutyKind.Health));
            Assert.That(aya.World.Funds, Is.EqualTo(money), "prendre son service ne paie rien");
            Do(aya, ActionKind.SetWorking, "", 1);
            Assert.That(aya.Player.IsWorking, Is.False);
            Do(aya, ActionKind.SetDuty);
            Assert.That(Shown(koffi, aya.Id).OnDuty, Is.EqualTo(DutyKind.None));
        }

        [Test]
        public void Duty_StopsAlone([Values("maison", "métier", "recherché", "réseau")] string why)
        {
            Phone aya = OnDuty("Aya", Job.PoliceId);
            Do(aya, ActionKind.TakeServiceCar, "", 1);
            Assert.That(aya.Player.ServiceCar, Is.Not.Null, LastNotice(aya));
            Instance street = aya.Player.Instance;
            JoinStreet("Koffi");
            if (why == "maison") Do(aya, ActionKind.GoHome);
            else if (why == "métier") Do(aya, ActionKind.QuitJob);
            else if (why == "recherché") SetWanted(aya, 1);
            else
            {
                server.Disconnect(aya.Player, aya);
                Pass(20);
                Assert.That(aya.Player.OnDuty, Is.EqualTo(DutyKind.Police), "le temps de revenir");
                Pass(30);
            }
            Wait(1);
            Assert.That(aya.Player.OnDuty, Is.EqualTo(DutyKind.None));
            Assert.That(aya.Player.ServiceCar, Is.Null);
            Assert.That(street.Cars, Is.Empty);
        }

        [Test]
        public void Duty_IsRefused_ToAWantedPlayer()
        {
            Phone aya = JoinStreet("Aya");
            Alter(aya, life => { life.jobId = Job.PoliceId; life.wanted = 1; });
            Do(aya, ActionKind.SetDuty, "", 1);
            Assert.That(aya.Player.OnDuty, Is.EqualTo(DutyKind.None));
        }

        [Test]
        public void ServiceCar_IsForTheDuty_AndCostsNothing()
        {
            Phone aya = OnDuty("Aya", "ambulancier"), koffi = OnDuty("Koffi", "infirmier"), yao = JoinStreet("Yao");
            Befriend(aya, yao);
            Alter(aya, life => life.garage.hasLicence = false);
            Do(aya, ActionKind.TakeServiceCar, "", 1);
            Assert.That(aya.Player.ServiceCar, Is.Null, "sans permis");
            GetCar(aya);
            Do(aya, ActionKind.TakeServiceCar, "", 1);
            Car car = aya.Player.ServiceCar;
            Assert.That(car.Model, Is.SameAs(CarModel.Ambulance));
            Assert.That(aya.Player.OwnCar, Is.Null, "une seule voiture dehors");
            Do(aya, ActionKind.TakeServiceCar, "", 1);
            Assert.That(aya.Player.ServiceCar, Is.SameAs(car));
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Null);

            Board(yao, aya, false);
            Assert.That(yao.Player.Car, Is.Null, "un ami n'est pas en service");
            Board(koffi, aya, false);
            Board(aya, aya, true);
            Assert.That((koffi.Player.Car, car.Driver), Is.EqualTo((car, aya.Player)), LastNotice(aya));
            Garage garage = aya.World.Garage;
            float fuel = garage.Fuel, wear = garage.Wear;
            car.State = Roads.Of("yopougon").ParkNear(new MapPoint(28.5f, 15.5f), car.Model);
            Gather(yao);
            MapPoint before = car.State.Place;
            int step = 0;
            DriveFor(aya, 2f, 100, ref step);
            Assert.That(StreetMap.Distance(before, car.State.Place), Is.GreaterThan(1.5f));
            Assert.That((garage.Fuel, garage.Wear), Is.EqualTo((fuel, wear)));

            Do(aya, ActionKind.TakeServiceCar);
            Assert.That(aya.Player.ServiceCar, Is.Not.Null, "pas en roulant");
            DriveFor(aya, 3f, -100, ref step);
            DriveFor(aya, 2f, 0, ref step);
            Do(aya, ActionKind.TakeServiceCar);
            Assert.That((aya.Player.Car, koffi.Player.Car, aya.Player.ServiceCar), Is.EqualTo(((Car)null, (Car)null, (Car)null)));
        }

        [Test]
        public void ServiceCar_ForgottenThreeMinutes_GoesBack_AndIsNotAPatrolOfTheGame()
        {
            Phone aya = OnDuty("Aya", Job.PoliceId), koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.TakeServiceCar, "", 1);
            Car car = aya.Player.ServiceCar;
            SetWanted(koffi, 1);
            koffi.Player.Walk = Walk.Standing(car.State.Place, Clock);
            for (int i = 0; i < 20; i++)
            {
                aya.Player.Instance.Officers.Clear();
                koffi.Player.NextSearch = long.MaxValue;
                Wait(0.3);
            }
            Assert.That(car.Suspect, Is.Null, "elle ne poursuit personne toute seule");
            Alter(koffi, life => { life.wanted = 0; life.jailUntil = 0; });
            Pass(185);
            Assert.That(aya.Player.ServiceCar, Is.Null);
            Assert.That(aya.Player.OnDuty, Is.EqualTo(DutyKind.Police));
        }

        // ---------------------------------------------------------------- Appels des joueurs

        [Test]
        public void Help_Hunger_IsTreatedOnTheSpot_AndPaidOnce()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "infirmier", 3);
            string id = Call(aya, koffi, HelpKind.Hunger);
            Assert.That(Shown(koffi, aya.Id).Body, Is.EqualTo(BodyState.Lying));
            Assert.That(HelpOf(aya).Phase, Is.EqualTo(HelpPhase.Coming));
            Assert.That(DutyOf(koffi).Call.CaseId, Is.Empty, "il faut d'abord examiner");
            int paid = aya.World.Funds, earned = koffi.World.Funds;

            Do(koffi, ActionKind.NextStep, id);
            Do(koffi, ActionKind.NextStep, id);
            Assert.That(HelpOf(aya).Phase, Is.EqualTo(HelpPhase.Here));
            Do(koffi, ActionKind.GiveCare, id, 1);
            Pass(6);
            Assert.That(DutyOf(koffi).Call.CaseId, Is.EqualTo("faim"));
            Asked asked = Asked.Read(aya.All(ServerMessage.Asked).Single());
            Assert.That((asked.Kind, asked.FromId, asked.Value), Is.EqualTo((AskKind.Care, koffi.Id, Duty.CareFee)));
            Do(koffi, ActionKind.GiveCare, id, 1);
            Assert.That(koffi.Player.Rescue.IsBusy, Is.False, "pas avant l'accord du malade");
            Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
            Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
            Assert.That(aya.World.Funds, Is.EqualTo(paid - Duty.CareFee));

            Do(koffi, ActionKind.GiveCare, id, 0);
            Assert.That(koffi.Player.Rescue.Errors, Is.EqualTo(1));
            Do(koffi, ActionKind.GiveCare, id, 7);
            Do(koffi, ActionKind.GiveCare, id, 1);
            Pass(6);
            Assert.That(aya.World.Player.Needs[NeedType.Hunger], Is.GreaterThan(35f));
            Assert.That(aya.World.Hospital.Debt, Is.Zero);
            Assert.That(aya.Player.Body, Is.EqualTo(BodyState.Standing));
            Assert.That(HelpOf(aya).Phase, Is.EqualTo(HelpPhase.Rating));
            Assert.That(koffi.World.Funds, Is.EqualTo(earned), "la note d'abord");
            Do(aya, ActionKind.RateHelp, "", 9);
            Do(aya, ActionKind.RateHelp, "", 5);
            Do(aya, ActionKind.RateHelp, "", 5);
            Pass(70);
            Assert.That(koffi.World.Funds, Is.EqualTo(earned + Duty.Bonus * 12 / 10), "échelon 3, une seule fois");
            Assert.That(HelpOf(aya).Phase, Is.EqualTo(HelpPhase.None));
            Assert.That((DutyOf(koffi).Done, DutyOf(koffi).Earned, koffi.Player.Rescue), Is.EqualTo(((byte)1, Duty.Bonus * 12 / 10, (Rescue)null)));
        }

        [Test]
        public void Help_IsRefused_WhenThereIsNoReason()
        {
            Phone aya = JoinStreet("Aya");
            foreach (HelpKind kind in new[] { HelpKind.Hunger, HelpKind.Faint, HelpKind.Suspect, (HelpKind)99, (HelpKind)(-1 & 0xff) }) Do(aya, ActionKind.CallHelp, "", (int)kind);
            Assert.That(aya.Player.Help, Is.Null);
            Assert.That(aya.Player.Body, Is.EqualTo(BodyState.Standing));
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.Fall);
            Rescue first = aya.Player.Help;
            Assert.That(first, Is.Not.Null);
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.LostItem);
            Assert.That(aya.Player.Help, Is.SameAs(first), "un seul à la fois");
            Do(aya, ActionKind.CancelHelp);
            Do(aya, ActionKind.CancelHelp);
            Assert.That(aya.Player.Body, Is.EqualTo(BodyState.Standing));
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.Fall);
            Assert.That(aya.Player.Help, Is.Null, "une minute entre deux appels");
            Pass(61);
            aya.World.TrySpend(aya.World.Money);
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.Fall);
            Assert.That(aya.Player.Help, Is.Null, "sans de quoi payer");
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.Dispute);
            Assert.That(aya.Player.Help, Is.Not.Null, "la police est gratuite");
            Do(aya, ActionKind.GoHome);
            Assert.That(aya.Player.Help, Is.Null);
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.Dispute);
            Assert.That(aya.Player.Help, Is.Null, "pas depuis la maison");
        }

        [Test]
        public void Help_GettingUp_CancelsOnlyBeforeSomeoneIsThere()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "medecin");
            string id = Call(aya, koffi, HelpKind.Fall);
            Do(koffi, ActionKind.NextStep, id);
            MapPoint there = StreetMap.Of("yopougon").Places[1].Entrance;
            Go(aya, there.X, there.Y);
            Assert.That(aya.Player.Help, Is.Not.Null);
            Do(aya, ActionKind.CancelHelp);
            Assert.That((aya.Player.Help, koffi.Player.Rescue), Is.EqualTo(((Rescue)null, (Rescue)null)));
            Pass(61);
            Call(aya, koffi, HelpKind.Fall);
            Go(aya, there.X, there.Y);
            Assert.That((aya.Player.Help, koffi.Player.Rescue), Is.EqualTo(((Rescue)null, (Rescue)null)));
            Assert.That(aya.Player.Walk.At(Clock + 100, out _, out _), "il s'en va");
        }

        [Test]
        public void Help_RefusedCare_CostsNothing_AndSpoilsNoNote()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "medecin");
            int paid = aya.World.Funds, earned = koffi.World.Funds;
            Treat(aya, koffi, Call(aya, koffi, HelpKind.Fall), false);
            Assert.That(aya.Player.Help, Is.Null);
            Pass(61);
            string id = Call(aya, koffi, HelpKind.Fall);
            Do(koffi, ActionKind.NextStep, id);
            Pass(40);
            Assert.That(aya.Player.Help, Is.Null, "sans réponse, c'est non");
            Assert.That((aya.World.Funds, koffi.World.Funds, koffi.Player.Rescue), Is.EqualTo((paid, earned, (Rescue)null)));
            Assert.That(DutyOf(koffi).Done, Is.Zero);
        }

        [Test]
        public void Help_NearestFirst_NeverTheBlocked_ThenTheGame()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "infirmier"), yao = OnDuty("Yao", "infirmier"), police = OnDuty("Awa", Job.PoliceId);
            Do(aya, ActionKind.Block, yao.Id);
            Gather(aya, koffi, yao, police);
            int money = aya.World.Funds;
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.Fall);
            Assert.That((yao.Player.Proposed, police.Player.Proposed), Is.EqualTo(((Rescue)null, (Rescue)null)));
            string id = DutyOf(koffi).Call.Id;
            Do(yao, ActionKind.AnswerHelp, id, 1);
            Assert.That(yao.Player.Rescue, Is.Null);
            Do(koffi, ActionKind.AnswerHelp, id);
            Assert.That(DutyOf(koffi).Call, Is.Null);
            Pass(21);
            Do(koffi, ActionKind.AnswerHelp, id, 1);
            Assert.That(koffi.Player.Rescue, Is.Null, "trop tard");
            Pass(17);
            Asked asked = Asked.Read(aya.All(ServerMessage.Asked).Single());
            Assert.That(asked.Value, Is.EqualTo(Duty.CareFee), "le même prix avec un secours du jeu");
            Assert.That(HelpOf(aya).Phase, Is.EqualTo(HelpPhase.Here));
            Assert.That(Shown(aya, asked.FromId).OnDuty, Is.EqualTo(DutyKind.Health));
            Do(aya, ActionKind.AnswerAsked, asked.FromId, 1);
            Pass(7);
            Assert.That(aya.World.Funds, Is.EqualTo(money - Duty.CareFee));
            Assert.That((aya.Player.Help, aya.Player.Body), Is.EqualTo(((Rescue)null, BodyState.Standing)));
            Assert.That(aya.Player.Instance.Npcs, Is.Empty);
        }

        [Test]
        public void Help_WorkerTooFar_OrTooLate_IsReplacedByTheGame()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId);
            string id = Call(aya, koffi, HelpKind.Dispute);
            Move(koffi, 10f);
            Do(koffi, ActionKind.NextStep, id);
            Assert.That(koffi.Player.Rescue.Step, Is.EqualTo(HelpStep.Going));
            Assert.That(LastNotice(koffi), Does.Contain("Approche"));
            Move(koffi, 0f);
            Do(koffi, ActionKind.NextStep, id);
            Move(koffi, 10f);
            Pass(6);
            Assert.That(koffi.Player.Rescue.Step, Is.EqualTo(HelpStep.Going), "parti avant la fin : à refaire");
            Pass(185);
            Assert.That(koffi.Player.Rescue, Is.Null);
            Pass(17);
            Assert.That(aya.Player.Help, Is.Null);
            Assert.That(DutyOf(koffi).Done, Is.Zero);
        }

        [Test]
        public void Help_WorkerDisappears_AtEveryStep([Values(0, 1, 2)] int step, [Values] bool isBlocked)
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "infirmier");
            int money = aya.World.Funds, earned = koffi.World.Funds;
            string id = Call(aya, koffi, HelpKind.Hunger);
            if (step > 0) Do(koffi, ActionKind.NextStep, id);
            if (step > 1)
            {
                Pass(6);
                Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
            }
            if (isBlocked) Do(aya, ActionKind.Block, koffi.Id);
            else server.Disconnect(koffi.Player, koffi);
            Pass(9);
            Assert.That(koffi.Player.Rescue, Is.Null);
            Pass(18);
            string helper = HelpOf(aya).WorkerId;
            if (step < 2) Do(aya, ActionKind.AnswerAsked, helper, 1);
            Pass(8);
            Assert.That(aya.Player.Help, Is.Null);
            Assert.That(aya.World.Funds, Is.EqualTo(money - Duty.CareFee), "payé une fois en tout");
            Assert.That(aya.World.Player.Needs[NeedType.Hunger], Is.GreaterThan(35f));
            Assert.That(koffi.World.Funds, Is.EqualTo(earned));
        }

        [Test]
        public void Help_ClientDisappears_AtEveryStep([Values(0, 1, 2, 3)] int step)
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "infirmier");
            int money = aya.World.Funds, earned = koffi.World.Funds;
            string id = Call(aya, koffi, HelpKind.Hunger);
            if (step == 3) Treat(aya, koffi, id);
            else if (step > 0)
            {
                Do(koffi, ActionKind.NextStep, id);
                Pass(6);
                if (step > 1) Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
            }
            server.Disconnect(aya.Player, aya);
            Pass(9);
            Assert.That(koffi.Player.Rescue, Is.Null);
            Assert.That(aya.World.Funds, Is.EqualTo(step > 1 ? money - Duty.CareFee : money));
            if (step > 1) Assert.That(aya.World.Player.Needs[NeedType.Hunger], Is.GreaterThan(30f), "payé, donc soigné");
            Pass(40);
            Assert.That(koffi.World.Funds, Is.EqualTo(step == 3 ? earned + Duty.Bonus : earned), "sans note, elle vaut quatre étoiles");
        }

        [Test]
        public void Help_SamePair_EarnsHalfEachTime_AndBadNotesNothing()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId);
            int earned = koffi.World.Funds;
            foreach (int stars in new[] { 5, 3, 2 })
            {
                string id = Call(aya, koffi, HelpKind.LostItem);
                Do(koffi, ActionKind.NextStep, id);
                Pass(6);
                Do(aya, ActionKind.RateHelp, "", stars);
                Pass(61);
            }
            Assert.That(koffi.World.Funds, Is.EqualTo(earned + Duty.Bonus * 3 / 2));
            Assert.That((DutyOf(koffi).Done, DutyOf(koffi).Earned), Is.EqualTo(((byte)3, Duty.Bonus * 3 / 2)));
        }

        [Test]
        public void Help_FromTheNextCommune_NeedsAServiceCar()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "infirmier");
            aya.World.Earn(300000);
            Do(aya, ActionKind.FastTravel, "abobo");
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("abobo"), LastNotice(aya));
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.Fall);
            Wait(1);
            Assert.That(koffi.Player.Proposed, Is.Null, "à pied, c'est trop loin");
            Do(koffi, ActionKind.TakeServiceCar, "", 1);
            Wait(1);
            Assert.That(koffi.Player.Proposed, Is.SameAs(aya.Player.Help));
            Do(koffi, ActionKind.AnswerHelp, koffi.Player.Proposed.Id, 1);
            Pass(3);
            Assert.That((HelpOf(aya).Phase, HelpOf(aya).WorkerName), Is.EqualTo((HelpPhase.Coming, "Koffi")));
        }

        [Test]
        public void Help_InAnotherCopyOfTheStreet_BringsTheWorkerThere([Values] bool drives)
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "infirmier"), yao = JoinStreet("Yao");
            var copy = new Instance { Number = 2 };
            Yopougon.Instances.Add(copy);
            aya.Player.Instance.Players.Remove(aya.Player);
            copy.Players.Add(aya.Player);
            aya.Player.Instance = copy;
            if (drives)
            {
                Do(koffi, ActionKind.TakeServiceCar, "", 1);
                Board(koffi, koffi, true);
                Assert.That(koffi.Player.Car, Is.Not.Null, LastNotice(koffi));
            }
            Do(aya, ActionKind.CallHelp, "", (int)HelpKind.Fall);
            Do(koffi, ActionKind.AnswerHelp, koffi.Player.Proposed.Id, 1);
            Assert.That((koffi.Player.Instance, koffi.Player.Rescue), Is.EqualTo((copy, aya.Player.Help)));
            Assert.That(koffi.Player.OnDuty, Is.EqualTo(DutyKind.Health));
            Assert.That(koffi.Player.Car?.Instance, Is.EqualTo(drives ? copy : null));
            Assert.That(yao.All(ServerMessage.PlayerGone).Last().Text(), Is.EqualTo(koffi.Id));
        }

        [Test]
        public void Suspect_IsCalled_ByAnyone()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId), yao = JoinStreet("Yao");
            Gather(aya, koffi, yao);
            SetWanted(yao, 1);
            yao.Player.ShownWanted = 1;
            Do(aya, ActionKind.CallHelp, yao.Id, (int)HelpKind.Suspect);
            Assert.That(aya.Player.Help?.Kind, Is.EqualTo(HelpKind.Suspect), LastNotice(aya));
            Assert.That(koffi.Player.Proposed, Is.SameAs(aya.Player.Help));
            Pass(21);
            Assert.That(aya.Player.Help, Is.Null, "la police du jeu était déjà en route");
        }

        // ---------------------------------------------------------------- Appels du jeu

        [Test]
        public void Game_CallsAPolicemanWithNothingToDo_AndPaysTenTimesADay()
        {
            GoToHour(1);
            Phone aya = OnDuty("Aya", Job.PoliceId, 1, true);
            long start = Clock;
            for (int i = 0; i < 95 && aya.Player.Proposed == null; i++) Wait(1);
            Assert.That(aya.Player.Proposed, Is.Not.Null);
            Assert.That(Clock - start, Is.GreaterThan(29000));
            Pass(21);
            Assert.That(aya.Player.Proposed, Is.Null, "pas de réponse : il disparaît");

            int money = aya.World.Funds;
            for (int i = 1; i <= Duty.MaxPaidPerDay + 1; i++)
            {
                string id = TakeGameCall(aya);
                Assert.That(aya.Player.Instance.Npcs, Has.Count.EqualTo(1));
                Do(aya, ActionKind.NextStep, id);
                Pass(5.5);
                Assert.That(DutyOf(aya).Done, Is.EqualTo(i));
                Pass(4);
                Assert.That(aya.Player.Rescue, Is.Null);
            }
            Assert.That(aya.World.Funds - money, Is.EqualTo(Duty.MaxPaidPerDay * Duty.Bonus));
            Assert.That(aya.Player.Instance.Npcs, Is.Empty);
        }

        [Test]
        public void Bonus_FollowsTheSalary_OnWave()
        {
            Phone aya = Equip(OnDuty("Aya", Job.PoliceId));
            aya.World.Wave.SetSalary(true);
            int cash = aya.World.Money, wave = aya.World.Wave.Balance;
            Do(aya, ActionKind.NextStep, TakeGameCall(aya));
            Pass(6);
            Assert.That((aya.World.Money, aya.World.Wave.Balance), Is.EqualTo((cash, wave + Duty.Bonus)));
        }

        [Test]
        public void Patient_WrongCares_LowerTheNote_ButNothingElse()
        {
            Phone aya = OnDuty("Aya", "medecin");
            int money = aya.World.Funds;
            string id = TakeGameCall(aya, call => !call.Case.NeedsHospital);
            Rescue rescue = aya.Player.Rescue;
            Assert.That(Shown(aya, rescue.Guest.Id).Body, Is.EqualTo(BodyState.Lying));
            Phone late = JoinStreet("Koffi");
            Assert.That(Shown(late, rescue.Guest.Id).Body, Is.EqualTo(BodyState.Lying), "arrivé après");
            Do(aya, ActionKind.NextStep, id);
            Pass(6);
            for (int i = 0; i < 3; i++) Do(aya, ActionKind.GiveCare, id, (rescue.Case.Right + 1) % 3);
            Do(aya, ActionKind.GiveCare, id, rescue.Case.Right);
            Pass(6);
            Assert.That(rescue.Step, Is.EqualTo(HelpStep.Done));
            Assert.That(aya.World.Funds, Is.EqualTo(money), "deux étoiles : pas de prime");
            Assert.That(DutyOf(aya).Done, Is.EqualTo(1));
        }

        [Test]
        public void Patient_WithoutAmbulance_LeavesWithTheGameOne()
        {
            Phone aya = OnDuty("Aya", "soignant");
            int money = aya.World.Funds;
            string id = TakeGameCall(aya, call => call.Case.NeedsHospital);
            Do(aya, ActionKind.NextStep, id);
            Pass(6);
            Do(aya, ActionKind.GiveCare, id, 0);
            Assert.That(aya.Player.Rescue.Errors, Is.Zero, "un collègue donne le bon soin");
            Pass(6);
            Assert.That(aya.Player.Rescue.Step, Is.EqualTo(HelpStep.Caring), "un peu plus lentement");
            Pass(5);
            Assert.That(aya.Player.Rescue.Step, Is.EqualTo(HelpStep.Carrying));
            Rescue rescue = aya.Player.Rescue;
            Do(aya, ActionKind.NextStep, id);
            Assert.That(Shown(aya, rescue.Guest.Id).Body, Is.EqualTo(BodyState.OnStretcher));
            Pass(6);
            Assert.That(aya.World.Funds, Is.EqualTo(money + Duty.Bonus * 8 / 10));
            Assert.That(aya.Player.Instance.Npcs, Is.Empty);
        }

        [Test]
        public void Patient_IsDrivenToTheExit([Values] bool crosses)
        {
            Phone aya = OnDuty("Aya", "ambulancier");
            int money = aya.World.Funds;
            string id = TakeGameCall(aya, call => call.Case.NeedsHospital);
            Do(aya, ActionKind.TakeServiceCar, "", 1);
            Car car = aya.Player.ServiceCar;
            MapPoint parked = car.State.Place;
            car.State.X += 30f;
            Do(aya, ActionKind.NextStep, id);
            Pass(6);
            Do(aya, ActionKind.NextStep, id);
            Pass(11);
            Do(aya, ActionKind.NextStep, id);
            Assert.That(LastNotice(aya), Does.Contain("Gare ton ambulance"));
            (car.State.X, car.State.Y) = (aya.Player.Rescue.Place.X, aya.Player.Rescue.Place.Y);
            Do(aya, ActionKind.NextStep, id);
            Pass(6);
            Rescue rescue = aya.Player.Rescue;
            Assert.That(rescue.Step, Is.EqualTo(HelpStep.Driving), LastNotice(aya));
            Assert.That(Shown(aya, rescue.Guest.Id).CarId, Is.EqualTo(car.Id));
            Assert.That(aya.World.Funds, Is.EqualTo(money), "pas avant l'arrivée");
            Board(aya, aya, true);
            Assert.That(car.Driver, Is.SameAs(aya.Player));
            RoadExit exit = Roads.Of("yopougon").Exits.First(way => way.IsOnRoad);
            HelpCall call = DutyOf(aya).Call;
            Assert.That(Roads.Of("yopougon").Exits.Any(way => StreetMap.Distance(way.Place, call.Place) < 0.1f));
            car.State = Roads.Of("yopougon").ArriveFrom(exit.To, 0f);
            if (crosses)
            {
                car.State.Heading = Drive.Turn(car.State.Heading, 180f);
                aya.Player.Rescue.Exit = new MapPoint(-500f, -500f);
                int step = 0;
                for (int i = 0; i < 40 && aya.Player.District.Commune.Id == "yopougon"; i++) DriveFor(aya, 0.4f, 100, ref step);
                Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(exit.To));
                Assert.That(aya.Player.ServiceCar, Is.SameAs(car), "elle passe d'une commune à l'autre");
            }
            else
            {
                aya.Player.Rescue.Exit = exit.Place;
                Wait(1);
            }
            Assert.That(rescue.Step, Is.EqualTo(HelpStep.Done));
            Assert.That(aya.World.Funds, Is.EqualTo(money + Duty.Bonus));
            Assert.That(aya.Player.Instance.Npcs, Is.Empty);
        }

        // ---------------------------------------------------------------- Policier

        [Test]
        public void Paper_IsAsked_ThenShownToThePolicemanOnly()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId), yao = JoinStreet("Yao");
            Gather(aya, koffi, yao);
            Do(yao, ActionKind.AskPaper, aya.Id, (int)PaperKind.Identity);
            Do(koffi, ActionKind.AskPaper, aya.Id, 12);
            Assert.That(aya.All(ServerMessage.Asked), Is.Empty);
            Do(koffi, ActionKind.AskPaper, aya.Id, (int)PaperKind.Identity);
            Do(koffi, ActionKind.AskPaper, aya.Id, (int)PaperKind.Identity);
            Assert.That(aya.All(ServerMessage.Asked), Has.Count.EqualTo(1));
            Do(aya, ActionKind.AnswerAsked, yao.Id, 1);
            Assert.That(aya.Player.Question, Is.Not.Null);
            Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
            Assert.That((koffi.All(ServerMessage.Paper).Count, yao.All(ServerMessage.Paper).Count), Is.EqualTo((1, 0)));
            Do(koffi, ActionKind.AskPaper, aya.Id, (int)PaperKind.Licence);
            Assert.That(aya.Player.Question, Is.Null, "une fois par minute");
            Pass(61);
            Gather(aya, koffi);
            Do(koffi, ActionKind.AskPaper, aya.Id, (int)PaperKind.Licence);
            Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
            Assert.That(LastNotice(koffi), Does.Contain("n'a pas ce papier"));
            Assert.That(aya.Player.Offences, Is.Empty, "ne pas avoir le permis à pied n'est pas une faute");
        }

        [Test]
        public void Paper_Refused_IsFinedOnce([Values("non", "ignore", "absent")] string answer)
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId);
            Gather(aya, koffi);
            Do(koffi, ActionKind.AskPaper, aya.Id, (int)PaperKind.Identity);
            now = now.AddSeconds(1);
            if (answer == "non") Do(aya, ActionKind.AnswerAsked, koffi.Id);
            else
            {
                if (answer == "ignore") Do(aya, ActionKind.Say, "Je suis pressée");
                Pass(31);
            }
            Assert.That(aya.Player.Offences, Has.Count.EqualTo(answer == "absent" ? 0 : 1));
            if (answer == "absent") return;
            int money = aya.World.Funds, mine = koffi.World.Funds;
            for (int i = 0; i < 3; i++) Do(koffi, ActionKind.GiveFine, aya.Id, (int)OffenceKind.NoPapers);
            Assert.That(aya.World.Funds, Is.EqualTo(money - Duty.FineAmount));
            Assert.That(koffi.World.Funds, Is.EqualTo(mine), "une amende ne rapporte rien");
            Assert.That(DutyOf(koffi).WrongFines, Is.Zero, "un double appui n'est pas une faute");
        }

        [Test]
        public void Speeding_IsFinedByAPlayer_OrByTheGame_NeverBoth()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId);
            GetCar(aya);
            Board(aya, aya, true);
            Car car = aya.Player.OwnCar;
            CarState start = Roads.Of("yopougon").ParkNear(new MapPoint(28.5f, 15.5f), car.Model);
            koffi.Player.Walk = Walk.Standing(new MapPoint(start.X, start.Y + 3f), Clock);
            void Speed(ref int step)
            {
                car.State = start;
                car.State.Speed = 12.9f;
                DriveFor(aya, 0.2f, 100, ref step);
                car.State = start;
                car.State.Speed = 0f;
                koffi.Player.Walk = Walk.Standing(new MapPoint(start.X, start.Y + 3f), Clock);
            }
            int step = 0, money = aya.World.Funds;
            Speed(ref step);
            Assert.That(aya.Player.Offences.Count(offence => offence.Kind == OffenceKind.Speeding), Is.EqualTo(1));
            Do(koffi, ActionKind.GiveFine, aya.Id, (int)OffenceKind.Speeding);
            Assert.That(aya.World.Funds, Is.EqualTo(money - Duty.FineAmount), LastNotice(koffi));
            aya.Player.Instance.Officers.Add(new Officer { Id = RemotePlayer.OfficerPrefix + "9", Look = new PlayerLook(), Walk = Walk.Standing(start.Place, Clock) });
            car.State.Speed = 12.9f;
            server.Receive(aya.Player, Read(new PacketWriter(ClientMessage.Drive).Add(++step).Add((byte)1).Add((byte)100).Add((byte)0)));
            Assert.That(aya.World.Funds, Is.EqualTo(money - Duty.FineAmount), "le policier du jeu ne la fait pas payer deux fois");

            Pass(61);
            car.State = start;
            car.State.Speed = 12.9f;
            aya.Player.Instance.Officers.Clear();
            aya.Player.Instance.Officers.Add(new Officer { Id = RemotePlayer.OfficerPrefix + "9", Look = new PlayerLook(), Walk = Walk.Standing(new MapPoint(start.X, start.Y + 8f), Clock) });
            money = aya.World.Funds;
            now = now.AddSeconds(0.2);
            server.Receive(aya.Player, Read(new PacketWriter(ClientMessage.Drive).Add(++step).Add((byte)1).Add((byte)100).Add((byte)0)));
            Assert.That(aya.World.Funds, Is.EqualTo(money - Garage.SpeedingFine), "nouvelle infraction, vue par le jeu");
            car.State = start;
            koffi.Player.Walk = Walk.Standing(new MapPoint(start.X, start.Y + 3f), Clock);
            Do(koffi, ActionKind.GiveFine, aya.Id, (int)OffenceKind.Speeding);
            Assert.That(aya.World.Funds, Is.EqualTo(money - Garage.SpeedingFine));
            Assert.That(DutyOf(koffi).WrongFines, Is.Zero);
        }

        [Test]
        public void WrongFines_Suspend_ThenCostAGrade_AndSurviveARestart()
        {
            GoToHour(1);
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId, 3);
            int money = aya.World.Funds;
            void Abuse()
            {
                for (int i = 0; i < Duty.MaxWrongFines; i++)
                {
                    Gather(aya, koffi);
                    Do(koffi, ActionKind.GiveFine, aya.Id, (int)OffenceKind.RedLight);
                }
            }
            Move(koffi, 20f);
            Do(koffi, ActionKind.GiveFine, aya.Id, (int)OffenceKind.RedLight);
            Assert.That(DutyOf(koffi).WrongFines, Is.Zero, "trop loin : rien ne compte");
            Abuse();
            Assert.That(aya.World.Funds, Is.EqualTo(money));
            Assert.That((koffi.Player.OnDuty, DutyOf(koffi).SuspendedDays), Is.EqualTo((DutyKind.None, (byte)Duty.SuspendedDays)));
            Do(koffi, ActionKind.SetDuty, "", 1);
            Assert.That(koffi.Player.OnDuty, Is.EqualTo(DutyKind.None));
            Assert.That(koffi.World.JobLevel, Is.EqualTo(3));

            server.SaveAll();
            server = NewServer();
            now = now.AddSeconds(2 * GameDay);
            koffi = JoinStreet("Koffi", koffi.Token);
            aya = JoinStreet("Aya", aya.Token);
            Alter(koffi, life => { life.jobId = Job.PoliceId; life.jobLevel = 3; });
            Do(koffi, ActionKind.SetDuty, "", 1);
            Assert.That(koffi.Player.OnDuty, Is.EqualTo(DutyKind.Police), LastNotice(koffi));
            Abuse();
            Assert.That(koffi.World.JobLevel, Is.EqualTo(2), "tout de suite");
            Quit(koffi);
            Pass(1);
            koffi = Join("Koffi", koffi.Token);
            Assert.That(koffi.World.JobLevel, Is.EqualTo(2));
            Quit(koffi);
            Pass(1);
            Assert.That(Join("Koffi", koffi.Token).World.JobLevel, Is.EqualTo(2), "une seule fois");
        }

        [Test]
        public void OldAccount_WithoutDuty_StillOpens()
        {
            Phone aya = JoinStreet("Aya");
            Quit(aya);
            server.SaveAll();
            string file = Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories).Single(path => File.ReadAllText(path).Contains(aya.Id));
            var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file)).AsObject();
            Assert.That(node.Remove("Duty") || node.Remove("duty"), "le bilan est bien enregistré");
            File.WriteAllText(file, node.ToJsonString());
            server = NewServer();
            Phone back = Join("Aya", aya.Token);
            Assert.That(back.Player.Account.Duty, Is.Not.Null);
            Assert.That(DutyOf(back).Kind, Is.EqualTo(DutyKind.None));
        }

        [Test]
        public void Frisk_IsForSuspectsOnly_AndTellsNothing()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId), yao = OnDuty("Yao", Job.PoliceId);
            Gather(aya, koffi, yao);
            int money = aya.World.Money;
            Do(koffi, ActionKind.FriskPlayer, aya.Id);
            string refusal = LastNotice(koffi);
            Assert.That((aya.World.Money, refusal), Is.EqualTo((money, "Tu n'as pas de motif pour cette fouille.")));
            Alter(aya, life => life.clues = 50f);
            Do(koffi, ActionKind.FriskPlayer, aya.Id);
            Assert.That(aya.World.Money, Is.EqualTo(money), "une fois par minute");
            Do(yao, ActionKind.FriskPlayer, aya.Id);
            Assert.That(aya.World.Money, Is.EqualTo(Law.SeizureLimit));
            Assert.That(LastNotice(yao), Does.Not.Contain("F"), "le montant ne regarde que le joueur");
            aya.World.Earn(200000);
            aya.Player.Instance.Officers.Clear();
            now = now.AddSeconds(61);
            Do(koffi, ActionKind.FriskPlayer, aya.Id);
            Assert.That((aya.World.Money, LastNotice(koffi)), Is.EqualTo((Law.SeizureLimit + 200000, refusal)), "une fois par trois minutes");
        }

        [Test]
        public void Arrest_NeverPays()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId);
            Gather(aya, koffi);
            SetWanted(aya, 1);
            int money = koffi.World.Funds;
            Do(koffi, ActionKind.Arrest, aya.Id);
            Do(koffi, ActionKind.Arrest, aya.Id);
            Assert.That(aya.World.Law.IsJailed);
            Assert.That((koffi.World.Funds, DutyOf(koffi).Done), Is.EqualTo((money, (byte)1)));
        }

        void ClearOfficers(params Phone[] phones)
        {
            foreach (Phone phone in phones) phone.Player.Instance?.Officers.Clear();
        }

        (Phone Aya, Phone Koffi) Escorted()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId);
            Gather(aya, koffi);
            Do(koffi, ActionKind.EscortPlayer, aya.Id);
            Assert.That(aya.Player.Escort, Is.Null, "pas recherchée");
            SetWanted(aya, 2);
            Do(koffi, ActionKind.EscortPlayer, aya.Id);
            Assert.That(Shown(koffi, aya.Id).Body, Is.EqualTo(BodyState.Cuffed), LastNotice(koffi));
            Assert.That(DutyOf(koffi).EscortId, Is.EqualTo(aya.Id));
            return (aya, koffi);
        }

        [Test]
        public void Escort_OnFoot_EndsAtTheStation_WithAShorterSentence()
        {
            (Phone aya, Phone koffi) = Escorted();
            int money = koffi.World.Funds;
            Walk before = aya.Player.Walk;
            Go(aya, 40f, 20f);
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.EnterShop);
            Assert.That((aya.Player.Walk, aya.Player.Escort), Is.EqualTo((before, koffi.Player)), "menottée, elle ne va nulle part");
            Do(aya, ActionKind.Say, "Je n'ai rien fait");
            Assert.That(koffi.Chats, Has.Count.EqualTo(1));

            StreetMap street = StreetMap.Of("yopougon");
            MapPoint door = street.Places.First(place => place.Use == PlaceUse.EnterStation).Entrance;
            koffi.Player.Walk = Walk.Standing(street.FindPath(door, koffi.Player.Walk.End).Skip(1).First() is var near && StreetMap.Distance(near, door) < 14f ? near : door, Clock);
            aya.Player.Walk = Walk.Standing(koffi.Player.Walk.End, Clock);
            Go(koffi, door.X, door.Y);
            for (int i = 0; i < 60 && !aya.World.Law.IsJailed; i++) Wait(0.5);
            Assert.That(aya.World.Law.IsJailed);
            Assert.That(aya.World.Law.JailSeconds, Is.EqualTo(15 * 60).Within(5), "vingt minutes, moins un quart");
            Assert.That(aya.Player.Body, Is.EqualTo(BodyState.Standing));
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(StreetMap.PrisonId));
            Assert.That((koffi.World.Funds, koffi.Player.Held, DutyOf(koffi).Done), Is.EqualTo((money, (Player)null, (byte)1)));
        }

        [Test]
        public void Escort_InThePatrol()
        {
            (Phone aya, Phone koffi) = Escorted();
            Do(koffi, ActionKind.TakeServiceCar, "", 1);
            Car car = koffi.Player.ServiceCar;
            koffi.Player.Walk = aya.Player.Walk = Walk.Standing(Roads.Of("yopougon").StepOut(car.State, 0), Clock);
            Board(koffi, koffi, true);
            Wait(1);
            Assert.That(aya.Player.Car, Is.SameAs(car), LastNotice(koffi));
            Assert.That(car.PilotColor, Is.EqualTo(RemoteCar.SirenOn));
            Do(aya, ActionKind.LeaveCar);
            Assert.That(aya.Player.Car, Is.SameAs(car));
            MapPoint door = StreetMap.Of("yopougon").Places.First(place => place.Use == PlaceUse.EnterStation).Entrance;
            car.State = Roads.Of("yopougon").ParkNear(door, car.Model);
            koffi.Player.Walk = aya.Player.Walk = Walk.Standing(car.State.Place, Clock);
            Wait(1);
            Assert.That(aya.World.Law.JailSeconds, Is.EqualTo(15 * 60).Within(5));
        }

        [Test]
        public void Escort_LeftHalfway_GoesToThePatrol([Values("temps", "réseau", "maison", "bloqué", "disparu", "loin")] string why)
        {
            (Phone aya, Phone koffi) = Escorted();
            if (why == "réseau") server.Disconnect(koffi.Player, koffi);
            else if (why == "maison") Do(koffi, ActionKind.GoHome);
            else if (why == "bloqué") Do(aya, ActionKind.Block, koffi.Id);
            else if (why == "loin") Move(koffi, 30f);
            else if (why == "disparu")
            {
                server.Disconnect(aya.Player, aya);
                Pass(47);
                Assert.That(koffi.Player.Held, Is.Null);
                aya = Join("Aya", aya.Token);
            }
            Pass(why == "temps" ? 121 : why == "réseau" ? 9 : 1);
            Assert.That(aya.World.Law.IsJailed);
            Assert.That(aya.World.Law.JailSeconds, Is.GreaterThan(18 * 60), "peine entière");
            Assert.That((koffi.Player.Held, aya.Player.Body), Is.EqualTo(((Player)null, BodyState.Standing)));
        }

        [Test]
        public void YouthTown_HasNoCrime_ButKeepsTheRoadAndTheRescues()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId);
            foreach (Phone phone in new[] { aya, koffi }) phone.World.Law.Close();
            Gather(aya, koffi);
            int money = aya.World.Money;
            foreach (ActionKind kind in new[] { ActionKind.FriskPlayer, ActionKind.EscortPlayer, ActionKind.Arrest })
            {
                Do(koffi, kind, aya.Id);
                Assert.That(LastNotice(koffi), Is.EqualTo("Pas dans cette ville."));
            }
            Do(aya, ActionKind.CallHelp, koffi.Id, (int)HelpKind.Suspect);
            Assert.That(LastNotice(aya), Is.EqualTo("Pas dans cette ville."));
            Assert.That((aya.World.Money, aya.Player.Escort, aya.World.Law.IsJailed), Is.EqualTo((money, (Player)null, false)));
            Do(koffi, ActionKind.AskPaper, aya.Id);
            Do(aya, ActionKind.AnswerAsked, koffi.Id);
            Do(koffi, ActionKind.GiveFine, aya.Id, (int)OffenceKind.NoPapers);
            Assert.That(aya.World.Money, Is.EqualTo(money - Duty.FineAmount));
            string id = Call(aya, koffi, HelpKind.LostItem);
            Do(koffi, ActionKind.NextStep, id);
            Pass(6);
            Assert.That(DutyOf(koffi).Done, Is.EqualTo(1));
        }

        [Test]
        public void Police_ActsOnlyOnDuty_AndNeverOnTheBlocked()
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", Job.PoliceId), yao = JoinStreet("Yao");
            Alter(yao, life => life.jobId = Job.PoliceId);
            Gather(aya, koffi, yao);
            SetWanted(aya, 1);
            Do(aya, ActionKind.Block, koffi.Id);
            foreach (Phone phone in new[] { koffi, yao })
                foreach (ActionKind kind in new[] { ActionKind.AskPaper, ActionKind.GiveFine, ActionKind.FriskPlayer, ActionKind.EscortPlayer }) Do(phone, kind, aya.Id);
            Do(koffi, ActionKind.EscortPlayer, "inconnu");
            Assert.That((aya.Player.Question, aya.Player.Escort, DutyOf(koffi).WrongFines), Is.EqualTo(((Question)null, (Player)null, (byte)0)));
        }
    }
}
