using System;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Le mécanicien et l'avocat joués : parcours complets, refus, coupures, et l'argent compté au franc près.</summary>
    public partial class ServerTests
    {
        const int WornPrice = 50000, WornShare = 20000;

        // ---------------------------------------------------------------- Aides

        /// <summary>Il ne reste que cette somme au joueur, en liquide.</summary>
        static void LeaveOnly(Phone phone, int amount)
        {
            Assert.That(phone.World.TryPay(phone.World.Funds, "Test"));
            phone.World.Earn(amount);
            Assert.That(phone.World.Funds, Is.EqualTo(amount));
        }

        void Damage(Phone owner, float wear, float fuel) => Alter(owner, life => { life.garage.wear = wear; life.garage.fuel = fuel; });

        void StandByCar(Phone owner, params Phone[] phones)
        {
            MapPoint door = Roads.Of("yopougon").StepOut(owner.Player.OwnCar.State, 0);
            foreach (Phone phone in phones) StandAt(phone, door);
        }

        /// <summary>Dans la rue avec sa voiture dans cet état, et de quoi payer.</summary>
        Phone Stranded(string name, float wear = 50f, float fuel = 10f)
        {
            Phone phone = JoinStreet(name);
            GetCar(phone);
            Damage(phone, wear, fuel);
            StandByCar(phone, phone);
            return phone;
        }

        void CallBreakdown(Phone client) => Do(client, ActionKind.CallHelp, "", (int)HelpKind.Breakdown);
        void CallDefence(Phone client) => Do(client, ActionKind.CallHelp, "", (int)HelpKind.Lawyer);

        /// <summary>L'appel est accepté par le mécanicien, déjà à côté de la voiture.</summary>
        string TakeBreakdown(Phone client, Phone worker)
        {
            StandByCar(client, client, worker);
            CallBreakdown(client);
            Assert.That(worker.Player.Proposed, Is.Not.Null.And.SameAs(client.Player.Help), LastNotice(client));
            string id = worker.Player.Proposed.Id;
            Do(worker, ActionKind.AnswerHelp, id, 1);
            Assert.That(worker.Player.Rescue, Is.SameAs(client.Player.Help));
            return id;
        }

        /// <summary>Diagnostic ou lecture du dossier, jusqu'à la question du prix.</summary>
        void ReachPrice(Phone client, Phone worker, string id, AskKind kind, int price)
        {
            Do(worker, ActionKind.NextStep, id);
            Pass(6);
            Asked asked = Asked.Read(client.All(ServerMessage.Asked).Last());
            Assert.That((asked.Kind, asked.FromId, asked.Value), Is.EqualTo((kind, worker.Id, price)), LastNotice(worker));
        }

        void Agree(Phone client, Phone worker, string id, AskKind kind, int price)
        {
            ReachPrice(client, worker, id, kind, price);
            Do(client, ActionKind.AnswerAsked, worker.Id, 1);
            Assert.That(worker.Player.Rescue?.IsAgreed, Is.True, LastNotice(client));
        }

        void Finish(Phone worker, string id)
        {
            Do(worker, ActionKind.GiveCare, id, worker.Player.Rescue.Case.Right);
            Pass(6);
        }

        /// <summary>Le personnage du jeu arrive et pose sa question.</summary>
        string WaitForGameHelper(Phone client, double seconds)
        {
            Pass(seconds);
            Assert.That(HelpOf(client).Phase, Is.EqualTo(HelpPhase.Here), LastNotice(client));
            return HelpOf(client).WorkerId;
        }

        /// <summary>La voiture est chargée, il reste à rouler jusqu'à la sortie.</summary>
        (Phone Aya, Phone Koffi, Rescue Rescue) Towed()
        {
            Phone aya = Stranded("Aya", 100f), koffi = OnDuty("Koffi", "mecanicien");
            Do(koffi, ActionKind.TakeServiceCar, "", 1);
            Car truck = koffi.Player.ServiceCar;
            Assert.That(truck?.Model, Is.SameAs(CarModel.TowTruck), LastNotice(koffi));
            string id = TakeBreakdown(aya, koffi);
            Agree(aya, koffi, id, AskKind.Repair, 100000);
            truck.State.X += 40f;
            Do(koffi, ActionKind.GiveCare, id, 2);
            Assert.That(LastNotice(koffi), Does.Contain("Gare ta dépanneuse"));
            (truck.State.X, truck.State.Y) = (aya.Player.OwnCar.State.X, aya.Player.OwnCar.State.Y);
            Finish(koffi, id);
            Assert.That(koffi.Player.Rescue.Step, Is.EqualTo(HelpStep.Driving), LastNotice(koffi));
            Assert.That(aya.Player.OwnCar, Is.Null, "elle est sur la dépanneuse");
            return (aya, koffi, koffi.Player.Rescue);
        }

        Phone Jailed(string name, int wave = 100000, int stars = 2, int arrests = 1)
        {
            Phone phone = JoinStreet(name);
            if (wave > 0) Equip(phone, deposit: wave);
            Jail(phone, stars, arrests);
            return phone;
        }

        void Jail(Phone phone, int stars = 2, int arrests = 1)
        {
            Alter(phone, life => { life.wanted = stars; life.arrests = arrests - 1; });
            Do(phone, ActionKind.Surrender);
            Assert.That(phone.World.Law.IsJailed, LastNotice(phone));
        }

        void WalkToDesk(Phone lawyer)
        {
            if (lawyer.Player.District.Commune.Id == "yopougon")
            {
                Stand(lawyer, PlaceUse.EnterStation);
                Do(lawyer, ActionKind.EnterStation);
            }
            Stand(lawyer, PlaceUse.Complain);
        }

        /// <summary>L'appel du détenu est accepté, et l'avocat est à l'accueil.</summary>
        string TakeDefence(Phone client, Phone lawyer)
        {
            CallDefence(client);
            Assert.That(lawyer.Player.Proposed, Is.Not.Null.And.SameAs(client.Player.Help), LastNotice(client));
            string id = lawyer.Player.Proposed.Id;
            Do(lawyer, ActionKind.AnswerHelp, id, 1);
            WalkToDesk(lawyer);
            Assert.That(lawyer.Player.Rescue, Is.SameAs(client.Player.Help));
            return id;
        }

        // ---------------------------------------------------------------- Mécanicien : parcours

        [Test]
        public void Repair_ByAPlayer_TakesTheExactPriceOnce_AndSharesFortyPercent()
        {
            Phone aya = Stranded("Aya", 50.5f), koffi = OnDuty("Koffi", "mecanicien");
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            string id = TakeBreakdown(aya, koffi);
            Assert.That((HelpOf(aya).Phase, HelpOf(aya).WorkerId), Is.EqualTo((HelpPhase.Coming, koffi.Id)));
            Do(koffi, ActionKind.GiveCare, id, 0);
            Assert.That(DutyOf(koffi).Call.CaseId, Is.Empty, "il faut d'abord regarder");
            ReachPrice(aya, koffi, id, AskKind.Repair, 51000);
            Rescue rescue = koffi.Player.Rescue;
            Assert.That(DutyOf(koffi).Call.CaseId, Is.EqualTo(rescue.Case.Id).And.Not.EqualTo("seche").And.Not.EqualTo("moteur"));
            Do(koffi, ActionKind.GiveCare, id, rescue.Case.Right);
            Assert.That(rescue.IsBusy, Is.False, "pas avant l'accord");
            for (int i = 0; i < 2; i++) Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
            Assert.That(Wealth(aya.World), Is.EqualTo(mine), "on paie à la fin");

            Do(koffi, ActionKind.GiveCare, id, (rescue.Case.Right + 1) % 3);
            Do(koffi, ActionKind.GiveCare, id, 9);
            Assert.That((rescue.Errors, aya.World.Garage.Wear), Is.EqualTo((1, 50.5f)));
            for (int i = 0; i < 2; i++) Do(koffi, ActionKind.GiveCare, id, rescue.Case.Right);
            Pass(6);
            Do(koffi, ActionKind.GiveCare, id, rescue.Case.Right);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Wear), Is.EqualTo((mine - 51000, his + 20400, 0f)), LastNotice(aya));
            Assert.That((aya.World.Garage.Fuel, aya.Player.OwnCar != null), Is.EqualTo((10f, true)), "réparée sur place");
            for (int i = 0; i < 2; i++) Do(aya, ActionKind.RateHelp, "", 5);
            Pass(65);
            Assert.That((Wealth(aya.World), Wealth(koffi.World)), Is.EqualTo((mine - 51000, his + 20400 + Duty.Bonus)));
            Assert.That((aya.Player.Help, koffi.Player.Rescue, (int)DutyOf(koffi).Done), Is.EqualTo(((Rescue)null, (Rescue)null, 1)));
        }

        [Test]
        public void Repair_SamePair_EarnsHalfEachTime()
        {
            Phone aya = Stranded("Aya"), koffi = OnDuty("Koffi", "mecanicien");
            aya.World.Wave.ReceivePot(200000, "Test");
            foreach (int half in new[] { 1, 2, 4 })
            {
                Damage(aya, 50f, 10f);
                long mine = Wealth(aya.World), his = Wealth(koffi.World);
                string id = TakeBreakdown(aya, koffi);
                Agree(aya, koffi, id, AskKind.Repair, WornPrice);
                Finish(koffi, id);
                Do(aya, ActionKind.RateHelp, "", 5);
                Assert.That((Wealth(aya.World), Wealth(koffi.World)), Is.EqualTo((mine - WornPrice, his + (WornShare + Duty.Bonus) / half)), $"divisé par {half}");
                Pass(61);
            }
        }

        [Test]
        public void Repair_WithoutAPlayer_TheGameComesAfterTwentySeconds_AtTheSamePrice([Values] bool isAccepted)
        {
            Phone aya = Stranded("Aya"), koffi = OnDuty("Koffi", "mecanicien");
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            CallBreakdown(aya);
            string id = koffi.Player.Proposed.Id;
            Do(koffi, ActionKind.AnswerHelp, id);
            Pass(19);
            Assert.That(aya.Player.Help.IsGame, Is.False);
            Pass(2);
            Assert.That(aya.Player.Help.IsGame);
            Do(koffi, ActionKind.AnswerHelp, id, 1);
            Assert.That(koffi.Player.Rescue, Is.Null, "trop tard");
            string helper = WaitForGameHelper(aya, 16);
            Asked asked = Asked.Read(aya.All(ServerMessage.Asked).Single());
            Assert.That((asked.Kind, asked.FromId, asked.Value), Is.EqualTo((AskKind.Repair, helper, WornPrice)));
            Assert.That(Shown(aya, helper).OnDuty, Is.EqualTo(DutyKind.Repair));
            for (int i = 0; i < 2; i++) Do(aya, ActionKind.AnswerAsked, helper, isAccepted ? 1 : 0);
            Assert.That(Wealth(aya.World), Is.EqualTo(mine));
            Pass(6);
            Assert.That((Wealth(aya.World), aya.World.Garage.Wear), Is.EqualTo(isAccepted ? (mine - WornPrice, 0f) : (mine, 50f)));
            Assert.That((aya.Player.Help, Wealth(koffi.World)), Is.EqualTo(((Rescue)null, his)));
            Assert.That(aya.Player.Instance.Npcs, Is.Empty, "il repart");
        }

        [Test]
        public void Repair_DryTank_GetsACan_AndKeepsItsWear()
        {
            Phone aya = Stranded("Aya", 20f, 0f), koffi = OnDuty("Koffi", "mecanicien");
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            string id = TakeBreakdown(aya, koffi);
            Agree(aya, koffi, id, AskKind.Repair, 11000);
            Assert.That(DutyOf(koffi).Call.CaseId, Is.EqualTo("seche"));
            Finish(koffi, id);
            Assert.That((aya.World.Garage.Fuel, aya.World.Garage.Wear, Wealth(aya.World), Wealth(koffi.World)), Is.EqualTo((10f, 20f, mine - 11000, his + 4400)));
        }

        [TestCase(50f, 2f, 8300, 3320)]
        [TestCase(20f, 0f, 4400, 1760)]
        public void Repair_Moto_CostsLess(float wear, float fuel, int price, int share)
        {
            Phone aya = JoinStreet("Aya"), koffi = OnDuty("Koffi", "mecanicien");
            BuyPhone(aya);
            aya.World.EarnSale(1000000, "Test");
            GetLicence(aya);
            Do(aya, ActionKind.BuyCar, "cryptonne", CarLoan.Encode(0, true, 0, 0));
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar?.Model.IsMoto, Is.True, LastNotice(aya));
            Damage(aya, wear, fuel);
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            string id = TakeBreakdown(aya, koffi);
            Agree(aya, koffi, id, AskKind.Repair, price);
            Finish(koffi, id);
            Assert.That((Wealth(aya.World), Wealth(koffi.World)), Is.EqualTo((mine - price, his + share)));
            Assert.That((aya.World.Garage.Wear, aya.World.Garage.Fuel), Is.EqualTo(fuel > 0f ? (0f, fuel) : (wear, 4f)));
        }

        [Test]
        public void Engine_WithoutTowTruck_LeavesWithTheGameOne()
        {
            Phone aya = Stranded("Aya", 100f), koffi = OnDuty("Koffi", "mecanicien");
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            string id = TakeBreakdown(aya, koffi);
            Agree(aya, koffi, id, AskKind.Repair, 100000);
            Assert.That(DutyOf(koffi).Call.CaseId, Is.EqualTo("moteur"));
            Finish(koffi, id);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Wear), Is.EqualTo((mine - 100000, his + 40000, 0f)));
            Assert.That(aya.Player.OwnCar, Is.Null, "rentrée au garage");
            Do(aya, ActionKind.RateHelp, "", 5);
            Assert.That(Wealth(koffi.World), Is.EqualTo(his + 40000 + Duty.Bonus * 8 / 10), "prime réduite sans sa dépanneuse");
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Not.Null, "elle ressort, réparée");
        }

        [Test]
        public void Engine_WithTowTruck_IsPaidAtTheExit_EvenIfTheOwnerWentHome()
        {
            (Phone aya, Phone koffi, Rescue rescue) = Towed();
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Null, "pas deux voitures");
            Do(aya, ActionKind.GoHome);
            Pass(1);
            Assert.That((aya.Player.Instance, aya.Player.Help), Is.EqualTo(((Instance)null, rescue)));
            Assert.That(Wealth(aya.World), Is.EqualTo(mine), "pas avant l'arrivée");
            Car truck = koffi.Player.ServiceCar;
            StandAt(koffi, truck.State.Place);
            Board(koffi, koffi, true);
            Assert.That(truck.Driver, Is.SameAs(koffi.Player), LastNotice(koffi));
            (truck.State.X, truck.State.Y) = (rescue.Exit.X, rescue.Exit.Y);
            Pass(1);
            Assert.That(rescue.Step, Is.EqualTo(HelpStep.Done));
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Wear), Is.EqualTo((mine - 100000, his + 40000, 0f)));
            Do(aya, ActionKind.RateHelp, "", 5);
            Pass(5);
            Assert.That(Wealth(koffi.World), Is.EqualTo(his + 40000 + Duty.Bonus));
        }

        [Test]
        public void Engine_TowTruckGivenBackOnTheWay_TheGameFinishes([Values("rendue", "service", "réseau", "bloqué")] string why)
        {
            (Phone aya, Phone koffi, Rescue rescue) = Towed();
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            if (why == "rendue") Do(koffi, ActionKind.TakeServiceCar);
            else if (why == "service") Do(koffi, ActionKind.SetDuty);
            else if (why == "réseau") server.Disconnect(koffi.Player, koffi);
            else Do(aya, ActionKind.Block, koffi.Id);
            Pass(why == "réseau" ? 9 : 1);
            Assert.That((koffi.Player.Rescue, rescue.IsGame), Is.EqualTo(((Rescue)null, true)));
            Pass(16);
            Assert.That((Wealth(aya.World), aya.World.Garage.Wear, aya.Player.Help), Is.EqualTo((mine - 100000, 0f, (Rescue)null)), LastNotice(aya));
            Assert.That(Wealth(koffi.World), Is.EqualTo(his), "travail pas fini, pas de part");
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Not.Null);
        }

        [Test]
        public void Repair_OfAGuestOfTheGame_PaysTenTimesADay()
        {
            Phone koffi = OnDuty("Koffi", "mecanicien");
            for (int i = 1; i <= Duty.MaxPaidPerDay + 1; i++)
            {
                long his = Wealth(koffi.World);
                string id = TakeGameCall(koffi, call => !call.Case.NeedsHospital);
                Do(koffi, ActionKind.NextStep, id);
                Pass(6);
                Finish(koffi, id);
                Assert.That(DutyOf(koffi).Done, Is.EqualTo(i));
                Assert.That(Wealth(koffi.World) - his, Is.EqualTo(i > Duty.MaxPaidPerDay ? 0 : GameServer.GuestRepairPay + Duty.Bonus), $"client {i}");
                Pass(4);
            }
        }

        // ---------------------------------------------------------------- Mécanicien : refus et coupures

        [Test]
        public void Breakdown_Call_IsRefused([Values("usure", "roule", "rangée", "loin", "argent", "maison", "sans voiture")] string why)
        {
            Phone koffi = OnDuty("Koffi", "mecanicien"), aya = why == "sans voiture" ? JoinStreet("Aya") : Stranded("Aya", why == "usure" ? 39.9f : 50f);
            if (why == "roule") aya.Player.OwnCar.State.Speed = 3f;
            else if (why == "rangée") Do(aya, ActionKind.StoreCar);
            else if (why == "loin") StandAt(aya, new MapPoint(aya.Player.OwnCar.State.X + 9f, aya.Player.OwnCar.State.Y));
            else if (why == "argent") LeaveOnly(aya, WornPrice - 1);
            else if (why == "maison") Do(aya, ActionKind.GoHome);
            long mine = Wealth(aya.World);
            CallBreakdown(aya);
            string expected = why == "usure" ? "roule encore bien" : why == "roule" ? "Arrête d'abord" : why == "loin" || why == "rangée" ? "Approche-toi" : why == "argent" ? "Ce dépannage coûte" : why == "maison" ? "dans la rue" : "n'est pas dans cette rue";
            Assert.That(LastNotice(aya), Does.Contain(expected));
            Assert.That((aya.Player.Help, koffi.Player.Proposed, Wealth(aya.World)), Is.EqualTo(((Rescue)null, (Rescue)null, mine)));
        }

        [Test]
        public void Breakdown_Call_AtTheVeryLimit_IsAccepted_Once()
        {
            Phone aya = Stranded("Aya", Duty.WornEnough);
            LeaveOnly(aya, 40000);
            CallBreakdown(aya);
            Rescue first = aya.Player.Help;
            Assert.That(first?.Price, Is.EqualTo(40000), LastNotice(aya));
            CallBreakdown(aya);
            Assert.That(aya.Player.Help, Is.SameAs(first));
            Do(aya, ActionKind.CancelHelp);
            CallBreakdown(aya);
            Assert.That(aya.Player.Help, Is.Null, "une minute entre deux appels");
        }

        [Test]
        public void Repair_NotEnoughMoney_TakesNothing([Values("accord", "fin")] string when, [Values] bool isGame)
        {
            Phone aya = Stranded("Aya"), koffi = isGame ? null : OnDuty("Koffi", "mecanicien");
            long his = isGame ? 0 : Wealth(koffi.World);
            string id = "", from;
            if (isGame)
            {
                CallBreakdown(aya);
                from = WaitForGameHelper(aya, 37);
            }
            else
            {
                id = TakeBreakdown(aya, koffi);
                ReachPrice(aya, koffi, id, AskKind.Repair, WornPrice);
                from = koffi.Id;
            }
            if (when == "accord") LeaveOnly(aya, WornPrice - 1);
            Do(aya, ActionKind.AnswerAsked, from, 1);
            if (when == "fin")
            {
                LeaveOnly(aya, WornPrice - 1);
                if (isGame) Pass(6);
                else Finish(koffi, id);
            }
            Assert.That((Wealth(aya.World), aya.World.Garage.Wear, aya.Player.Help), Is.EqualTo(((long)WornPrice - 1, 50f, (Rescue)null)));
            Assert.That(LastNotice(aya), Does.Contain("Rien n'est pris"));
            if (!isGame) Assert.That((Wealth(koffi.World), koffi.Player.Rescue, (int)DutyOf(koffi).Done), Is.EqualTo((his, (Rescue)null, 0)));
        }

        [Test]
        public void Engine_NotEnoughMoneyAtTheExit_TheCarComesBackBroken()
        {
            (Phone aya, Phone koffi, Rescue rescue) = Towed();
            LeaveOnly(aya, 99999);
            long his = Wealth(koffi.World);
            StandAt(koffi, koffi.Player.ServiceCar.State.Place);
            Board(koffi, koffi, true);
            (koffi.Player.ServiceCar.State.X, koffi.Player.ServiceCar.State.Y) = (rescue.Exit.X, rescue.Exit.Y);
            Pass(1);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Wear, aya.Player.Help), Is.EqualTo((99999L, his, 100f, (Rescue)null)));
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Not.Null, "la voiture n'est pas perdue");
        }

        [Test]
        public void Engine_CarSoldOnTheTowTruck_IsClosedForFree()
        {
            (Phone aya, Phone koffi, Rescue _) = Towed();
            Do(aya, ActionKind.SellCar);
            Assert.That(aya.World.Garage.Car, Is.Null);
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            Pass(20);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.Player.Help, koffi.Player.Rescue), Is.EqualTo((mine, his, (Rescue)null, (Rescue)null)));
        }

        [Test]
        public void Repair_IsOnlyForMechanicsOnDuty_AndTheFirstWhoAnswers()
        {
            Phone aya = Stranded("Aya"), koffi = OnDuty("Koffi", "mecanicien"), yao = OnDuty("Yao", "mecanicien"), off = OnDuty("Awa", "mecanicien"), nurse = OnDuty("Ismo", "infirmier");
            Do(off, ActionKind.SetDuty);
            CallBreakdown(aya);
            Rescue rescue = aya.Player.Help;
            Assert.That((koffi.Player.Proposed, yao.Player.Proposed, off.Player.Proposed, nurse.Player.Proposed), Is.EqualTo((rescue, rescue, (Rescue)null, (Rescue)null)));
            foreach (Phone phone in new[] { off, nurse, koffi, yao }) Do(phone, ActionKind.AnswerHelp, rescue.Id, 1);
            Assert.That((rescue.Worker, koffi.Player.Rescue, yao.Player.Rescue, off.Player.Rescue, nurse.Player.Rescue), Is.EqualTo((koffi.Player, rescue, (Rescue)null, (Rescue)null, (Rescue)null)));
            Assert.That(LastNotice(yao), Does.Contain("Trop tard"));
            StandByCar(aya, yao);
            Do(yao, ActionKind.NextStep, rescue.Id);
            Do(yao, ActionKind.GiveCare, rescue.Id, 0);
            Assert.That(rescue.Step, Is.EqualTo(HelpStep.Going), "seul celui qui a pris l'appel agit");
            StandAt(koffi, new MapPoint(aya.Player.OwnCar.State.X + 12f, aya.Player.OwnCar.State.Y));
            Do(koffi, ActionKind.NextStep, rescue.Id);
            Assert.That((rescue.Step, LastNotice(koffi)), Is.EqualTo((HelpStep.Going, "Approche-toi d'abord.")));
        }

        [Test]
        public void Repair_BlockedMechanic_IsNeverCalled([Values] bool byTheClient)
        {
            Phone aya = Stranded("Aya"), koffi = OnDuty("Koffi", "mecanicien");
            if (byTheClient) Do(aya, ActionKind.Block, koffi.Id);
            else Do(koffi, ActionKind.Block, aya.Id);
            CallBreakdown(aya);
            Pass(5);
            Assert.That(aya.Player.Help, Is.Not.Null);
            Assert.That(koffi.Player.Proposed, Is.Null);
        }

        /// <summary>Étapes : en route, prix demandé, prix accepté, réparation en cours.</summary>
        void ReachRepairStep(Phone aya, Phone koffi, int step)
        {
            string id = TakeBreakdown(aya, koffi);
            if (step == 1) ReachPrice(aya, koffi, id, AskKind.Repair, WornPrice);
            if (step >= 2) Agree(aya, koffi, id, AskKind.Repair, WornPrice);
            if (step == 3) Do(koffi, ActionKind.GiveCare, id, koffi.Player.Rescue.Case.Right);
        }

        /// <summary>Une peinture proposée pendant l'examen : la question du prix de la réparation la remplace aussitôt.</summary>
        [Test]
        public void Paint_AnsweredAfterTheRepairPrice_NeitherAcceptsNorRefusesTheRepair([Values] bool isYes)
        {
            Phone aya = Stranded("Aya"), koffi = OnDuty("Koffi", "mecanicien");
            ReachRepairStep(aya, koffi, 1);
            long mine = Wealth(aya.World);
            Rescue rescue = aya.Player.Help;
            Do(aya, ActionKind.AnswerAsked, koffi.Id, Duty.Reply(AskKind.Paint, isYes));
            Assert.That((aya.Player.Question?.Asked.Kind, rescue.IsAgreed, aya.Player.Help, Wealth(aya.World)), Is.EqualTo(((AskKind?)AskKind.Repair, false, rescue, mine)));
            Do(aya, ActionKind.AnswerAsked, koffi.Id, Duty.Reply(AskKind.Repair, true));
            Assert.That((aya.Player.Question, rescue.IsAgreed), Is.EqualTo(((Question)null, true)), "la bonne réponse marche");
        }

        [Test]
        public void Repair_MechanicDisappears_TheGameFinishes_AndTheClientPaysOnce([Values(0, 1, 2, 3)] int step, [Values] bool isBlocked)
        {
            Phone aya = Stranded("Aya"), koffi = OnDuty("Koffi", "mecanicien");
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            ReachRepairStep(aya, koffi, step);
            Rescue rescue = aya.Player.Help;
            // Coupé en plein geste, il a huit secondes pour revenir : on coupe donc avant que le geste compte.
            if (!isBlocked && step == 3) rescue.Until = long.MaxValue;
            if (isBlocked) Do(aya, ActionKind.Block, koffi.Id);
            else server.Disconnect(koffi.Player, koffi);
            Pass(isBlocked ? 1 : 9);
            Assert.That((koffi.Player.Rescue, rescue.IsGame, aya.Player.Question), Is.EqualTo(((Rescue)null, true, (Question)null)));
            string helper = WaitForGameHelper(aya, 16);
            if (step < 2) Do(aya, ActionKind.AnswerAsked, helper, 1);
            Pass(6);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Wear, aya.Player.Help), Is.EqualTo((mine - WornPrice, his, 0f, (Rescue)null)));
        }

        [Test]
        public void Repair_ClientDisappears_PaysNothing([Values(0, 1, 2, 3, 4)] int step)
        {
            Phone aya, koffi;
            if (step == 4) (aya, koffi, _) = Towed();
            else
            {
                aya = Stranded("Aya");
                koffi = OnDuty("Koffi", "mecanicien");
                ReachRepairStep(aya, koffi, step);
                if (step == 3) aya.Player.Help.Until = long.MaxValue;
            }
            float wear = aya.World.Garage.Wear;
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            server.Disconnect(aya.Player, aya);
            Pass(9);
            Assert.That((koffi.Player.Rescue, Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Wear), Is.EqualTo(((Rescue)null, mine, his, wear)));
            Pass(45);
            aya = JoinStreet("Aya", aya.Token);
            Assert.That((aya.Player.Help, Wealth(aya.World)), Is.EqualTo(((Rescue)null, mine)));
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Not.Null, "sa voiture est toujours à elle");
        }

        [Test]
        public void Repair_ServerRestart_TakesNothing()
        {
            Phone aya = Stranded("Aya"), koffi = OnDuty("Koffi", "mecanicien");
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            ReachRepairStep(aya, koffi, 3);
            server.SaveAll();
            server = NewServer();
            aya = JoinStreet("Aya", aya.Token);
            koffi = JoinStreet("Koffi", koffi.Token);
            Pass(6);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Wear), Is.EqualTo((mine, his, 50f)));
            Do(aya, ActionKind.TakeCar);
            StandByCar(aya, aya);
            CallBreakdown(aya);
            Assert.That(aya.Player.Help, Is.Not.Null, "elle peut rappeler");
        }

        [Test]
        public void Repair_CarNoLongerThereOrFixed_IsClosedForFree([Values("rangée", "déplacée", "garage", "vendue")] string why, [Values(1, 3)] int step)
        {
            Phone aya = Stranded("Aya"), koffi = OnDuty("Koffi", "mecanicien");
            long his = Wealth(koffi.World);
            ReachRepairStep(aya, koffi, step);
            if (why == "rangée") Do(aya, ActionKind.StoreCar);
            else if (why == "déplacée") aya.Player.OwnCar.State.X += 3f;
            else if (why == "garage") Do(aya, ActionKind.RepairCar);
            else Do(aya, ActionKind.SellCar);
            long after = Wealth(aya.World);
            Pass(6);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.Player.Help, koffi.Player.Rescue, aya.Player.Question), Is.EqualTo((after, his, (Rescue)null, (Rescue)null, (Question)null)));
        }

        // ---------------------------------------------------------------- Peinture

        (Phone Aya, Phone Koffi) Painter()
        {
            Phone aya = Stranded("Aya", 0f), koffi = OnDuty("Koffi", "mecanicien");
            StandByCar(aya, aya, koffi);
            Assert.That(aya.World.Garage.Color, Is.EqualTo(3));
            return (aya, koffi);
        }

        [Test]
        public void Paint_Accepted_IsPaidOnce_ThenHalfForTheSamePair()
        {
            (Phone aya, Phone koffi) = Painter();
            foreach ((int color, int share) in new[] { (1, Duty.PainterShare), (2, Duty.PainterShare / 2) })
            {
                long mine = Wealth(aya.World), his = Wealth(koffi.World);
                int asked = aya.All(ServerMessage.Asked).Count;
                for (int i = 0; i < 2; i++) Do(koffi, ActionKind.OfferPaint, aya.Id, color);
                Assert.That(aya.All(ServerMessage.Asked), Has.Count.EqualTo(asked + 1));
                Asked question = Asked.Read(aya.All(ServerMessage.Asked).Last());
                Assert.That((question.Kind, question.FromId, question.Value), Is.EqualTo((AskKind.Paint, koffi.Id, color)));
                Assert.That((Wealth(aya.World), aya.World.Garage.Color == color), Is.EqualTo((mine, false)), "rien avant l'accord");
                Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
                Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
                Do(aya, ActionKind.AnswerAsked, koffi.Id, 1, aya.Actions);
                Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Color), Is.EqualTo((mine - Duty.PaintPrice, his + share, color)));
                Pass(61);
                StandByCar(aya, aya, koffi);
            }
        }

        [Test]
        public void Paint_NotDone_CostsNothing([Values("non", "silence", "argent", "loin", "rangée", "bloqué", "service")] string why)
        {
            (Phone aya, Phone koffi) = Painter();
            Do(koffi, ActionKind.OfferPaint, aya.Id, 1);
            Assert.That(aya.Player.Question, Is.Not.Null, LastNotice(koffi));
            if (why == "argent") LeaveOnly(aya, Duty.PaintPrice - 1);
            else if (why == "loin") StandAt(koffi, new MapPoint(aya.Player.OwnCar.State.X + 12f, aya.Player.OwnCar.State.Y));
            else if (why == "rangée") Do(aya, ActionKind.StoreCar);
            else if (why == "bloqué") Do(aya, ActionKind.Block, koffi.Id);
            else if (why == "service") Do(koffi, ActionKind.SetDuty);
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            if (why == "silence") Pass(31);
            Do(aya, ActionKind.AnswerAsked, koffi.Id, why == "non" ? 0 : 1);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.World.Garage.Color, aya.Player.Question), Is.EqualTo((mine, his, 3, (Question)null)));
        }

        [Test]
        public void Paint_Offer_IsRefused([Values("même couleur", "inconnue", "négative", "sans service", "bloqué", "loin", "à soi")] string why)
        {
            (Phone aya, Phone koffi) = Painter();
            if (why == "sans service") Do(koffi, ActionKind.SetDuty);
            else if (why == "bloqué") Do(aya, ActionKind.Block, koffi.Id);
            else if (why == "loin") StandAt(koffi, new MapPoint(aya.Player.OwnCar.State.X + 12f, aya.Player.OwnCar.State.Y));
            Do(koffi, ActionKind.OfferPaint, why == "à soi" ? koffi.Id : aya.Id, why == "même couleur" ? 3 : why == "inconnue" ? 99 : why == "négative" ? -1 : 1);
            Assert.That((aya.Player.Question, koffi.Player.Question), Is.EqualTo(((Question)null, (Question)null)));
            Assert.That(aya.All(ServerMessage.Asked), Is.Empty);
        }

        // ---------------------------------------------------------------- Avocat : parcours

        [Test]
        public void Defence_CutsTheSentence_ByTheErrors_AndIsPaidOnce([Values(0, 1, 2, 4)] int errors, [Values(1, 3)] int arrests)
        {
            Phone aya = Jailed("Aya", arrests: arrests), koffi = Equip(OnDuty("Koffi", "avocat"));
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            int wave = koffi.World.Wave.Balance;
            CallDefence(aya);
            Rescue rescue = aya.Player.Help;
            Assert.That(koffi.Player.Proposed, Is.SameAs(rescue), LastNotice(aya));
            Do(koffi, ActionKind.AnswerHelp, rescue.Id, 1);
            HelpCall call = DutyOf(koffi).Call;
            MapPoint door = StreetMap.Of("yopougon").Places.First(place => place.Use == PlaceUse.EnterStation).Entrance;
            Assert.That((call.CommuneId, StreetMap.Distance(call.Place, door) < 0.1f), Is.EqualTo(("yopougon", true)), "on lui montre le commissariat");
            Do(koffi, ActionKind.NextStep, rescue.Id);
            Assert.That((rescue.Step, LastNotice(koffi)), Is.EqualTo((HelpStep.Going, "Va d'abord à l'accueil d'un commissariat.")));
            WalkToDesk(koffi);
            Assert.That((koffi.Player.OnDuty, koffi.Player.Rescue), Is.EqualTo((DutyKind.Law, rescue)));
            Agree(aya, koffi, rescue.Id, AskKind.Defence, Duty.LawyerFee);
            Assert.That(rescue.Case.Id == "recidive", Is.EqualTo(arrests > 1), "le dossier dit vrai");
            Do(aya, ActionKind.CancelHelp);
            Assert.That(aya.Player.Help, Is.SameAs(rescue), "on ne change pas d'avocat en route");
            for (int i = 0; i < errors; i++) Do(koffi, ActionKind.GiveCare, rescue.Id, (rescue.Case.Right + 1) % 3);
            Assert.That(rescue.Errors, Is.EqualTo(errors));
            for (int i = 0; i < 2; i++) Do(koffi, ActionKind.GiveCare, rescue.Id, rescue.Case.Right);
            int left = aya.World.Law.JailSeconds, bail = aya.World.Law.Bail;
            Assert.That(Wealth(aya.World), Is.EqualTo(mine), "rien avant le résultat");
            Pass(6);
            int cut = errors == 0 ? 30 : errors == 1 ? 20 : 10;
            Assert.That(aya.World.Law.BailCut, Is.EqualTo(cut));
            Assert.That(aya.World.Law.JailSeconds, Is.EqualTo((left - 5) * (100 - cut) / 100.0).Within(3));
            Assert.That(aya.World.Law.Bail, Is.LessThan(bail));
            Assert.That((Wealth(aya.World), Wealth(koffi.World)), Is.EqualTo((mine - Duty.LawyerFee, his + Duty.LawyerFee)), "tout va à l'avocat");
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(wave + Duty.LawyerFee), "avec La Vague");
            Do(koffi, ActionKind.GiveCare, rescue.Id, rescue.Case.Right);
            for (int i = 0; i < 2; i++) Do(aya, ActionKind.RateHelp, "", 4);
            Pass(6);
            Assert.That((Wealth(aya.World), Wealth(koffi.World)), Is.EqualTo((mine - Duty.LawyerFee, his + Duty.LawyerFee + Duty.Bonus)));
        }

        [Test]
        public void Defence_OfTheGame_IsFree_AndCutsTenPercent([Values("pauvre", "personne", "refus", "silence", "solde à l'accord", "solde à la fin", "service", "réseau", "bloqué", "parti")] string why)
        {
            Phone aya = Jailed("Aya", why == "pauvre" ? Duty.LawyerFee - 1 : 100000), koffi = why == "personne" ? null : Equip(OnDuty("Koffi", "avocat"));
            long his = why == "personne" ? 0 : Wealth(koffi.World);
            if (why == "pauvre" || why == "personne") CallDefence(aya);
            else
            {
                string id = TakeDefence(aya, koffi);
                ReachPrice(aya, koffi, id, AskKind.Defence, Duty.LawyerFee);
                if (why == "solde à l'accord") LeaveOnly(aya, 0);
                if (why == "refus") Do(aya, ActionKind.AnswerAsked, koffi.Id);
                else if (why == "silence") Pass(31);
                else Do(aya, ActionKind.AnswerAsked, koffi.Id, 1);
                if (why == "solde à la fin")
                {
                    LeaveOnly(aya, 0);
                    Finish(koffi, id);
                }
                else if (why == "service") Do(koffi, ActionKind.SetDuty);
                else if (why == "réseau") server.Disconnect(koffi.Player, koffi);
                else if (why == "bloqué") Do(aya, ActionKind.Block, koffi.Id);
                else if (why == "parti")
                {
                    Stand(koffi, PlaceUse.LeaveStation);
                    Do(koffi, ActionKind.LeaveStation);
                }
            }
            if (why == "pauvre") Assert.That(koffi.Player.Proposed, Is.Null, "on ne dérange pas un avocat pour rien");
            long mine = Wealth(aya.World);
            Pass(why == "personne" ? 21 : why == "réseau" ? 9 : 1);
            Assert.That(aya.Player.Help?.IsGame, Is.True, LastNotice(aya));
            Assert.That(aya.World.Law.WasDefended, Is.False);
            int left = aya.World.Law.JailSeconds;
            Pass(16);
            Assert.That((aya.World.Law.WasDefended, aya.World.Law.BailCut, aya.Player.Help), Is.EqualTo((true, Duty.GameLawyerCut, (Rescue)null)), LastNotice(aya));
            Assert.That(aya.World.Law.JailSeconds, Is.LessThan(left * 0.91));
            Assert.That(Wealth(aya.World), Is.EqualTo(mine));
            if (koffi != null) Assert.That((Wealth(koffi.World), koffi.Player.Rescue), Is.EqualTo((his, (Rescue)null)));
        }

        [Test]
        public void Defence_OfAGuestOfTheGame_PaysOnlyTheBonus()
        {
            Phone koffi = OnDuty("Koffi", "avocat");
            WalkToDesk(koffi);
            long his = Wealth(koffi.World);
            for (int i = 0; i < 100 && koffi.Player.Proposed == null; i++)
            {
                koffi.Player.NextRescue = 0;
                Wait(0.5);
            }
            Rescue rescue = koffi.Player.Proposed;
            Assert.That(rescue, Is.Not.Null);
            koffi.Player.NextRescue = long.MaxValue;
            Do(koffi, ActionKind.AnswerHelp, rescue.Id, 1);
            Assert.That(koffi.Player.Instance.Npcs, Does.Contain(rescue.Guest));
            Do(koffi, ActionKind.NextStep, rescue.Id);
            Pass(6);
            Finish(koffi, rescue.Id);
            Pass(4);
            Assert.That((Wealth(koffi.World), koffi.Player.Rescue), Is.EqualTo((his + Duty.Bonus, (Rescue)null)));
            Assert.That(koffi.Player.Instance.Npcs, Is.Empty);
        }

        // ---------------------------------------------------------------- Avocat : refus et coupures

        [Test]
        public void Defence_OncePerSentence_EvenAfterARestart_ThenAgainForANewOne()
        {
            Phone aya = Jailed("Aya", 200000, 3), koffi = Equip(OnDuty("Koffi", "avocat"));
            string id = TakeDefence(aya, koffi);
            Agree(aya, koffi, id, AskKind.Defence, Duty.LawyerFee);
            Finish(koffi, id);
            Do(aya, ActionKind.RateHelp, "", 5);
            Pass(61);
            CallDefence(aya);
            Assert.That((aya.Player.Help, LastNotice(aya)), Is.EqualTo(((Rescue)null, "Un avocat a déjà plaidé pour cette peine.")));
            int left = aya.World.Law.JailSeconds;
            long mine = Wealth(aya.World);

            server.SaveAll();
            server = NewServer();
            aya = Join("Aya", aya.Token);
            koffi = JoinStreet("Koffi", koffi.Token);
            Pass(1);
            Assert.That((aya.World.Law.IsJailed, aya.World.Law.WasDefended, aya.World.Law.BailCut), Is.EqualTo((true, true, Duty.MaxCut)));
            Assert.That(aya.World.Law.JailSeconds, Is.EqualTo(left).Within(3), "la baisse ne s'applique pas deux fois");
            CallDefence(aya);
            Assert.That(aya.Player.Help, Is.Null);
            Assert.That(Wealth(aya.World), Is.EqualTo(mine));

            Do(aya, ActionKind.PayBail);
            Pass(1);
            Assert.That(aya.World.Law.IsJailed, Is.False, LastNotice(aya));
            Jail(aya, 2, 2);
            Assert.That((aya.World.Law.WasDefended, aya.World.Law.BailCut), Is.EqualTo((false, 0)));
            aya.World.Wave.ReceivePot(100000, "Test");
            Alter(koffi, life => life.jobId = "avocat");
            Do(koffi, ActionKind.SetDuty, "", 1);
            koffi.Player.NextRescue = long.MaxValue;
            id = TakeDefence(aya, koffi);
            Agree(aya, koffi, id, AskKind.Defence, Duty.LawyerFee);
            Finish(koffi, id);
            Assert.That(aya.World.Law.BailCut, Is.EqualTo(Duty.MaxCut));
        }

        [Test]
        public void Defence_SamePair_EarnsHalf()
        {
            Phone aya = Jailed("Aya", 200000), koffi = Equip(OnDuty("Koffi", "avocat"));
            foreach (int half in new[] { 1, 2 })
            {
                if (half > 1)
                {
                    aya.World.Wave.ReceivePot(200000, "Test");
                    Do(aya, ActionKind.PayBail);
                    Pass(61);
                    Jail(aya, 2, 1);
                }
                long mine = Wealth(aya.World), his = Wealth(koffi.World);
                string id = TakeDefence(aya, koffi);
                Agree(aya, koffi, id, AskKind.Defence, Duty.LawyerFee);
                Finish(koffi, id);
                Do(aya, ActionKind.RateHelp, "", 5);
                Assert.That((Wealth(aya.World), Wealth(koffi.World)), Is.EqualTo((mine - Duty.LawyerFee, his + (Duty.LawyerFee + Duty.Bonus) / half)));
            }
        }

        [Test]
        public void Defence_ClientFreedBeforeTheEnd_PaysNothing([Values("peine finie", "caution")] string how, [Values(0, 1, 2, 3)] int step)
        {
            Phone aya = Jailed("Aya"), koffi = Equip(OnDuty("Koffi", "avocat"));
            if (how == "caution") aya.World.Wave.ReceivePot(200000, "Test");
            string id = TakeDefence(aya, koffi);
            if (step == 1) ReachPrice(aya, koffi, id, AskKind.Defence, Duty.LawyerFee);
            if (step >= 2) Agree(aya, koffi, id, AskKind.Defence, Duty.LawyerFee);
            if (step == 3) Do(koffi, ActionKind.GiveCare, id, koffi.Player.Rescue.Case.Right);
            if (how == "caution") Do(aya, ActionKind.PayBail);
            else Alter(aya, life => life.jailUntil = 0);
            Assert.That(aya.World.Law.IsJailed, Is.False);
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            Pass(7);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), aya.Player.Help, koffi.Player.Rescue, aya.Player.Question), Is.EqualTo((mine, his, (Rescue)null, (Rescue)null, (Question)null)));
            Assert.That((PaidTo(aya, "Honoraires"), (int)DutyOf(koffi).Done), Is.EqualTo((0, 0)));
        }

        [Test]
        public void Defence_ClientLosesTheNetwork_PaysNothing()
        {
            Phone aya = Jailed("Aya"), koffi = Equip(OnDuty("Koffi", "avocat"));
            string id = TakeDefence(aya, koffi);
            Agree(aya, koffi, id, AskKind.Defence, Duty.LawyerFee);
            long mine = Wealth(aya.World), his = Wealth(koffi.World);
            server.Disconnect(aya.Player, aya);
            Pass(9);
            Assert.That((Wealth(aya.World), Wealth(koffi.World), koffi.Player.Rescue, aya.World.Law.WasDefended), Is.EqualTo((mine, his, (Rescue)null, false)));
        }

        [Test]
        public void Defence_Call_IsRefused_OutsidePrison_AndTwice()
        {
            Phone aya = Equip(JoinStreet("Aya"), deposit: 100000), koffi = OnDuty("Koffi", "avocat"), yao = OnDuty("Yao", "avocat");
            CallDefence(aya);
            Assert.That((aya.Player.Help, koffi.Player.Proposed), Is.EqualTo(((Rescue)null, (Rescue)null)));
            Jail(aya);
            Do(aya, ActionKind.Block, yao.Id);
            CallDefence(aya);
            Rescue rescue = aya.Player.Help;
            CallDefence(aya);
            Assert.That((aya.Player.Help, koffi.Player.Proposed, yao.Player.Proposed), Is.EqualTo((rescue, rescue, (Rescue)null)), "jamais un avocat bloqué");
            Do(yao, ActionKind.AnswerHelp, rescue.Id, 1);
            Assert.That(yao.Player.Rescue, Is.Null);
        }

        [Test]
        public void Lawyer_HasNoServiceCar_AndStopsAtHome()
        {
            Phone koffi = OnDuty("Koffi", "avocat");
            Do(koffi, ActionKind.TakeServiceCar, "", 1);
            Assert.That((koffi.Player.ServiceCar, LastNotice(koffi)), Is.EqualTo(((Car)null, "Un avocat n'a pas de voiture de service.")));
            Do(koffi, ActionKind.GoHome);
            Pass(1);
            Assert.That(koffi.Player.OnDuty, Is.EqualTo(DutyKind.None));
        }

        [Test]
        public void Lawyer_InTheYouthTown_IsRefusedPolitely()
        {
            OpenTowns();
            Phone awa = JoinYoung("Awa"), ismo = JoinYoung("Ismo");
            Alter(awa, life => life.jobId = "avocat");
            Alter(ismo, life => { life.wanted = 2; life.jailUntil = life.totalMinutes + 1000; });
            long hers = Wealth(awa.World), his = Wealth(ismo.World);
            Do(awa, ActionKind.SetDuty, "", 1, on: youth);
            Assert.That((awa.Player.OnDuty, LastNotice(awa)), Is.EqualTo((DutyKind.None, "Ici, un avocat travaille au tribunal, pas en service.")));
            Do(ismo, ActionKind.CallHelp, "", (int)HelpKind.Lawyer, on: youth);
            Assert.That((ismo.Player.Help, LastNotice(ismo)), Is.EqualTo(((Rescue)null, "Pas dans cette ville.")));
            for (int i = 0; i < 40; i++) TickBoth();
            Assert.That((ismo.World.Law.IsJailed, awa.Player.Proposed, Wealth(awa.World), Wealth(ismo.World)), Is.EqualTo((false, (Rescue)null, hers, his)));
        }
    }
}
