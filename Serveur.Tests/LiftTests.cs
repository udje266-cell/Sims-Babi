using System;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Entre deux étages, ce que voit le téléphone : jamais de saut, même quand le trajet est renvoyé en chemin.</summary>
    public sealed class LiftTests
    {
        [TestCase(0, 2, true)]
        [TestCase(2, 0, true)]
        [TestCase(0, 1, false)]
        [TestCase(1, 0, false)]
        public void BetweenFloors_TheBodyNeverJumps(int from, int to, bool isLift)
        {
            Commune cocody = Abidjan.City.Find("cocody");
            World home = World.Plan(HousingType.Triplex, Fitting.Furnished, cocody), seen = World.Plan(HousingType.Triplex, Fitting.Furnished, cocody);
            // Au bout de l'escalier ou devant la cabine, puis à l'autre étage.
            Cell start = isLift ? HomeTemplate.LiftStop(from) : from < to ? HomeTemplate.StairFoot(from) : HomeTemplate.StairHead(from);
            Cell end = isLift ? HomeTemplate.LiftStop(to) : from < to ? HomeTemplate.StairHead(to) : HomeTemplate.StairFoot(to);
            if (!isLift) home.Grid.IsLiftOn = seen.Grid.IsLiftOn = false;
            SimAgent real = home.Player, shown = seen.Player;
            real.Teleport(start);
            real.Command(SimOrder.MoveTo(end));

            const int step = 50;
            float before = from, most = 0f;
            int seconds = 0, ridden = 0, climbed = 0, closed = 0;
            for (long now = 1000000; now < 1012000; now += step)
            {
                // Le serveur renvoie la maison toutes les 0,7 s : le trajet doit continuer sans à-coup.
                if (now % 700 == 0 || real.State == SimState.Idle) shown.Show(real.Pose(now));
                shown.Follow(now);
                float height = shown.Cell.Level + shown.Climb;
                most = Math.Max(most, Math.Abs(height - before));
                before = height;
                if (shown.IsInLift) ridden++;
                if (shown.IsInLift && !shown.AreDoorsOpen) closed++;
                if (shown.IsOnStairs) climbed++;
                if (real.State == SimState.Idle && real.Cell == end) break;
                real.Tick((float)(step / 1000.0 * SharedTime.GameMinutesPerSecond));
                seconds++;
            }
            Assert.That(real.Cell, Is.EqualTo(end));
            Assert.That(before, Is.EqualTo(to).Within(0.02f));
            Assert.That(most, Is.LessThan(0.06f), "un étage franchi d'un coup");
            Assert.That(isLift ? ridden : climbed, Is.GreaterThan(60));
            Assert.That(isLift ? climbed : ridden, Is.Zero);
            if (isLift) Assert.That(closed, Is.GreaterThan(40), "les portes se ferment pendant le trajet");
            Assert.That(seconds * step, Is.InRange(4000, 6500));
        }
    }
}
