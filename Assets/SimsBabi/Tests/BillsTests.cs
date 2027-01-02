using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SimsBabi.Core.Tests
{
    /// <summary>Les factures du mois : loyer, électricité et eau, chacune à part.</summary>
    public class BillsTests
    {
        const double Day = GameClock.MinutesPerDay;

        static World Tenant(int money = 2000000)
        {
            var world = new World(Abidjan.City, "Aya", 1, start: new StartPoint { Money = money, Education = Education.Bac });
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio));
            return world;
        }

        static void Skip(World world, int days) => world.AdvanceTo(world.Clock.TotalMinutes + days * Day, false);

        /// <summary>Avec juste cette somme à la dernière minute du mois : le personnage, qui mange seul, n'a pas le temps d'y toucher.</summary>
        static void CloseMonthWith(World world, int money)
        {
            double end = (Math.Floor(world.Clock.TotalMinutes / Day) + GameClock.DaysPerMonth - world.Clock.DayOfMonth) * Day;
            world.AdvanceTo(end - 1, false);
            Empty(world);
            world.Earn(money);
            world.AdvanceTo(end + 1, false);
        }

        static void Empty(World world) => world.TrySpend(world.Money);
        static HomeBill Of(World world, BillKind kind) => world.Bills.Last(bill => bill.kind == kind);

        [Test]
        public void Bills_ArriveOneRealDayBefore_EachOnItsOwn()
        {
            World world = Tenant();
            Skip(world, World.BillDay - 1);
            Assert.IsEmpty(world.Bills);
            Skip(world, 1);
            CollectionAssert.AreEqual(new[] { BillKind.Rent, BillKind.Power, BillKind.Water }, world.Bills.Select(bill => bill.kind));
            Assert.AreEqual(world.Rent, Of(world, BillKind.Rent).amount);
            Assert.AreEqual(world.UtilityBill, Of(world, BillKind.Power).amount + Of(world, BillKind.Water).amount);
            Assert.GreaterOrEqual(Of(world, BillKind.Power).amount, Of(world, BillKind.Water).amount);
            Assert.AreEqual(world.Rent + world.UtilityBill, world.OpenBills);
            Skip(world, 1);
            Assert.AreEqual(3, world.Bills.Count, "une seule fois par mois");
        }

        [Test]
        public void Bill_PaidEarly_IsNotPaidTwice()
        {
            World world = Tenant();
            Skip(world, World.BillDay);
            HomeBill power = Of(world, BillKind.Power);
            int before = world.Funds, charges = world.MonthlyCharges;
            Assert.IsNull(world.PayBill(BillKind.Power, power.month));
            Assert.AreEqual(before - power.amount, world.Funds);
            Assert.AreEqual(charges - power.amount, world.MonthlyCharges);
            Assert.IsNotNull(world.PayBill(BillKind.Power, power.month), "déjà payée");
            Assert.IsNotNull(world.PayBill(BillKind.Water, power.month + 1), "pas encore écrite");
            Assert.IsNull(world.PayBill(BillKind.Rent, power.month));
            Assert.AreEqual(1, world.MonthsPaid);
            Skip(world, GameClock.DaysPerMonth - World.BillDay);
            Assert.IsTrue(world.Bills.All(bill => bill.state == BillState.Paid));
            Assert.AreEqual(1, world.MonthsPaid, "un mois, un loyer");
            Assert.AreEqual(0, world.Debt);
        }

        [Test]
        public void ShortOfMoney_TheRentGoesFirst_ThenTheRestIsLate()
        {
            World world = Tenant();
            CloseMonthWith(world, world.Rent + 500);
            Assert.AreEqual(BillState.Paid, Of(world, BillKind.Rent).state);
            Assert.AreEqual(BillState.Late, Of(world, BillKind.Power).state);
            Assert.AreEqual(BillState.Late, Of(world, BillKind.Water).state);
            Assert.AreEqual(world.Debt, Of(world, BillKind.Power).amount + Of(world, BillKind.Water).amount);
            Assert.AreEqual(1, world.UnpaidMonths);
            world.Earn(1000000);
            Assert.IsNull(world.PayBill(BillKind.Water, Of(world, BillKind.Water).month));
            Assert.AreEqual(Of(world, BillKind.Power).amount, world.Debt);
            Assert.IsTrue(world.PayDebt());
            Assert.AreEqual((0, 0), (world.Debt, world.UnpaidMonths));
            Assert.IsTrue(world.Bills.All(bill => bill.state == BillState.Paid));
        }

        [Test]
        public void TwoLateMonths_CutTheWater_UntilItIsPaid()
        {
            World world = Tenant();
            for (int i = 0; i < 2; i++) CloseMonthWith(world, world.Rent);
            Assert.IsTrue(world.HasHome, "le loyer est payé : il garde son toit");
            Assert.IsTrue(world.IsWaterCut);
            Assert.IsTrue(world.IsPowerCutForDebt);
            Furniture shower = world.Furniture.First(item => item.Definition.Need == NeedType.Hygiene);
            StringAssert.Contains("eau", world.WhyCannotUse(shower));
            world.Earn(1000000);
            world.PayDebt();
            Assert.IsFalse(world.IsWaterCut);
            Assert.IsFalse(world.IsPowerCutForDebt);
        }

        [Test]
        public void LateBill_GrowsByOnePercent_EveryTwoDays_WhileThePlayerIsThere()
        {
            World world = Tenant();
            Skip(world, GameClock.DaysPerMonth - 1);
            Empty(world);
            Skip(world, 1);
            HomeBill power = Of(world, BillKind.Power);
            int debt = world.Debt;
            Assert.AreEqual(world.Rent + world.UtilityBill, debt);
            Skip(world, 4);
            Assert.AreEqual(debt, world.Debt, "en son absence, rien ne grossit");
            for (int i = 0; i < 4; i++) world.AdvanceTo(world.Clock.TotalMinutes + Day, true);
            Assert.AreEqual(2 * (power.amount / 100), power.interest);
            Assert.AreEqual(world.Bills.Sum(bill => bill.Total), world.Debt);
            Empty(world);
            world.Earn(1000000);
            int before = world.Funds;
            Assert.IsNull(world.PayBill(BillKind.Power, power.month));
            Assert.AreEqual(before - power.Total, world.Funds);
            Assert.AreEqual(world.Bills.Where(bill => bill.state == BillState.Late).Sum(bill => bill.Total), world.Debt);
        }

        [Test]
        public void Bills_SurviveSaving_AndTheMove()
        {
            World world = Tenant();
            Skip(world, World.BillDay);
            World again = World.Load(Abidjan.City, world.Save(), 1);
            CollectionAssert.AreEqual(world.Bills.Select(bill => (bill.kind, bill.state, bill.amount, bill.month)), again.Bills.Select(bill => (bill.kind, bill.state, bill.amount, bill.month)));
            Assert.IsTrue(again.MoveTo(Abidjan.City.Find("yopougon"), HousingType.Studio));
            Assert.AreEqual(0, again.OpenBills, "les factures restent à l'ancien logement");
            Skip(again, 1);
            Assert.AreEqual(again.Rent, Of(again, BillKind.Rent).amount);
        }
    }
}
