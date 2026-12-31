using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les distributeurs : déposer, retirer, et les forcer chez les adultes.</summary>
    public partial class ServerTests
    {
        static Kiosk AtmOf(string commune, int rank = 0) => Kiosk.Of(StreetMap.Of(commune)).Where(kiosk => kiosk.IsAtm).ElementAt(rank);

        Phone AtAtm(string name, int rank = 0)
        {
            Phone phone = JoinCocody(name);
            StandAt(phone, AtmOf("cocody", rank).Counter);
            return phone;
        }

        static AtmState AtmsSeenBy(Phone phone) => AtmState.Read(phone.All(ServerMessage.Atms).Last());

        /// <summary>Reste devant jusqu'au bout.</summary>
        void FinishRobbery()
        {
            for (int i = 0; i < Atms.RobSeconds + 1; i++) Wait(1);
        }

        [Test]
        public void Atm_TakesAndGivesCash_WithoutAnAgent()
        {
            Phone aya = AtAtm("Aya");
            int cash = aya.World.Money;
            long wave = aya.World.Wave.Balance;
            Do(aya, ActionKind.Deposit, "", 50000);
            Do(aya, ActionKind.Deposit, "", 50000, number: aya.Actions);
            Assert.That((cash - aya.World.Money, aya.World.Wave.Balance - wave), Is.EqualTo((50000, 50000L)), "un double appui ne dépose qu'une fois");
            Do(aya, ActionKind.Withdraw, "", 20000);
            Assert.That((cash - aya.World.Money, aya.World.Wave.Balance - wave), Is.EqualTo((30000, 30000L)));
            Do(aya, ActionKind.Deposit, "", aya.World.Money + 1);
            Do(aya, ActionKind.Deposit, "", -5000);
            Do(aya, ActionKind.Withdraw, "", World.CashLimit);
            Assert.That((cash - aya.World.Money, aya.World.Wave.Balance - wave), Is.EqualTo((30000, 30000L)), "ni plus qu'on n'a, ni plus qu'on ne peut porter");
            StandAt(aya, new MapPoint(AtmOf("cocody").Counter.X + 12f, AtmOf("cocody").Counter.Y));
            Do(aya, ActionKind.Deposit, "", 5000);
            Assert.That(cash - aya.World.Money, Is.EqualTo(30000), "trop loin");
        }

        [Test]
        public void Atm_HasNoDeskToKeep()
        {
            Phone aya = AtAtm("Aya");
            Do(aya, ActionKind.BuyDesk, "", 1);
            Assert.That(aya.World.Wave.Desk.IsOwned, Is.False);
        }

        [Test]
        public void Robbery_IsOneTry_ThenTheMachineIsDown()
        {
            Phone aya = AtAtm("Aya"), koffi = AtAtm("Koffi");
            int cash = aya.World.Money, day = aya.World.Clock.Day;
            Do(aya, ActionKind.RobAtm, "", 1);
            Do(aya, ActionKind.RobAtm, "", 1);
            Wait(1);
            Assert.That((aya.World.Money, aya.World.Law.NextRobberyDay), Is.EqualTo((cash, day + Atms.RestDays)));
            Assert.That(AtmsSeenBy(aya).RobbingUntil, Is.GreaterThan(0));
            Assert.That(AtmsSeenBy(koffi).RobbingUntil, Is.Zero);
            Assert.That(AtmsSeenBy(koffi).Broken.Keys, Is.EqualTo(new[] { AtmOf("cocody").Index }));
            int his = koffi.World.Money;
            Do(koffi, ActionKind.Deposit, "", 5000);
            Do(koffi, ActionKind.RobAtm, "", 1);
            Assert.That((koffi.World.Money, koffi.Player.Robbing), Is.EqualTo((his, (Kiosk)null)), "elle est hors service pour tous");

            FinishRobbery();
            int gain = aya.World.Money - cash;
            Assert.That(aya.Player.Robbing, Is.Null);
            if (gain == 0) Assert.That(aya.World.Law.Wanted, Is.GreaterThan(0), "ratée, elle donne son nom");
            else
            {
                Assert.That(gain, Is.InRange(Atms.MinGain, Atms.MaxGain));
                Assert.That(aya.World.DirtyMoney, Is.EqualTo(gain));
                Assert.That(aya.World.Law.Clues, Is.GreaterThanOrEqualTo(Atms.WonClues - 5f));
            }
            Wait(Atms.BrokenSeconds);
            Wait(1);
            Assert.That(AtmsSeenBy(koffi).Broken, Is.Empty);
            Do(koffi, ActionKind.Deposit, "", 5000);
            Assert.That(koffi.World.Wave.Balance, Is.GreaterThan(0));
        }

        [Test]
        public void Robbery_WinsOnceInThree_AndAnyAmount()
        {
            Phone aya = AtAtm("Aya");
            var gains = new List<int>();
            const int tries = 6000;
            for (int i = 0; i < tries; i++)
            {
                aya.World.TrySpend(aya.World.Money);
                gains.Add(aya.World.Law.FinishRobbery());
            }
            List<int> won = gains.Where(gain => gain > 0).ToList();
            Assert.That(won.Count / (double)tries, Is.EqualTo(1.0 / Atms.WinOdds).Within(0.03));
            Assert.That(won.All(gain => gain >= Atms.MinGain && gain <= Atms.MaxGain && gain % Atms.GainStep == 0));
            Assert.That(won.Average(), Is.EqualTo((Atms.MinGain + Atms.MaxGain) / 2.0).Within(25000), "aucun montant n'est favorisé");
            Assert.That((won.Min(), won.Max()), Is.EqualTo((Atms.MinGain, Atms.MaxGain)).Using<(int, int)>((a, b) => Math.Abs(a.Item1 - b.Item1) < 15000 && Math.Abs(a.Item2 - b.Item2) < 15000 ? 0 : 1));
        }

        [Test]
        public void Robbery_IsRefused([Values("loin", "agence", "déjà essayé", "police", "au travail", "à terre")] string why)
        {
            Phone aya = why == "police" ? OnDuty("Aya", Job.PoliceId) : AtAtm("Aya");
            if (why == "loin") StandAt(aya, new MapPoint(AtmOf("cocody").Counter.X + 12f, AtmOf("cocody").Counter.Y));
            else if (why == "agence") StandAt(aya, Kiosk.Of(StreetMap.Of("cocody")).First(kiosk => kiosk.IsWaveAgent && !kiosk.IsAtm).Counter);
            else if (why == "déjà essayé") aya.World.Law.StartRobbery();
            else if (why == "police")
            {
                Do(aya, ActionKind.SetDuty, "", 0);
                StandAt(aya, AtmOf(aya.Player.District.Commune.Id).Counter);
            }
            else if (why == "au travail") aya.Player.HasPost = true;
            else aya.Player.Body = BodyState.Lying;
            int next = aya.World.Law.NextRobberyDay;
            Do(aya, ActionKind.RobAtm, "", 1);
            Assert.That((aya.Player.Robbing, aya.World.Law.NextRobberyDay), Is.EqualTo(((Kiosk)null, next)), why);
            if (why == "police") Assert.That(LastNotice(aya), Does.Contain("police"));
        }

        [Test]
        public void Robbery_LeftBeforeTheEnd_GivesNothing([Values("part", "laisse", "coupure")] string how)
        {
            Phone aya = AtAtm("Aya");
            int cash = aya.World.Money;
            Do(aya, ActionKind.RobAtm, "", 1);
            Wait(5);
            if (how == "part") StandAt(aya, new MapPoint(AtmOf("cocody").Counter.X + 12f, AtmOf("cocody").Counter.Y));
            else if (how == "laisse") Do(aya, ActionKind.RobAtm, "", 0);
            else server.Disconnect(aya.Player, aya);
            FinishRobbery();
            Assert.That((aya.World.Money, aya.World.DirtyMoney), Is.EqualTo((cash, 0)));
            Assert.That(aya.World.Law.Clues, Is.GreaterThan(0));
            Assert.That(aya.World.Law.WhyCannotRob, Is.Not.Null, "son essai du jour est passé");
        }

        [Test]
        public void Robbery_LimitSurvivesASave()
        {
            Phone aya = AtAtm("Aya");
            Do(aya, ActionKind.RobAtm, "", 1);
            SaveData data = aya.World.Save();
            Assert.That(data.nextRobberyDay, Is.EqualTo(aya.World.Clock.Day + Atms.RestDays));
        }

        [Test]
        public void YoungTown_HasMachines_ButNoRobbery()
        {
            OpenTowns();
            Phone aya = JoinYoung("Aya");
            StandAt(aya, AtmOf("yopougon").Counter);
            Do(aya, ActionKind.RobAtm, "", 1, on: youth);
            Assert.That((aya.Player.Robbing, aya.World.Law.NextRobberyDay, aya.World.Law.FinishRobbery()), Is.EqualTo(((Kiosk)null, 0, 0)));
        }
    }
}
