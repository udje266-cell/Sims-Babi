using System;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public sealed partial class ServerTests
    {
        /// <summary>Une télé contre un mur et un canapé en face, dans un logement vidé de ses meubles gênants.</summary>
        static (Furniture tv, Furniture sofa) LivingRoom(World world)
        {
            FurnitureDefinition tv = FurnitureCatalog.Get("tv"), sofa = FurnitureCatalog.All.First(one => one.Kind == "sofa" && !one.IsLuxury && one.Price < 200000);
            for (int turn = 0; turn < 4; turn++)
                for (int x = 0; x < world.Grid.Width; x++)
                    for (int y = 0; y < world.Grid.Height; y++)
                    {
                        if (world.WhyCannotPlace(tv, new Cell(x, y), turn) != null || !world.Grid.IsIndoor(new Cell(x, y))) continue;
                        Furniture screen = world.Place(tv, new Cell(x, y), turn);
                        if (screen == null) continue;
                        for (int far = 2; far < 5; far++)
                            for (int aside = -1; aside < 2; aside++)
                            {
                                var place = new Cell(x + screen.Front.X * far + screen.Front.Y * aside, y + screen.Front.Y * far + screen.Front.X * aside);
                                if (!world.Grid.IsIndoor(place) || world.WhyCannotPlace(sofa, place, (turn + 2) % 4) != null) continue;
                                Furniture seat = world.Place(sofa, place, (turn + 2) % 4);
                                if (seat != null && world.SeatFor(screen) == seat && world.Route(world.Player.Cell, world.CellsToUse(seat)) != null) return (screen, seat);
                                if (seat != null) world.Sell(seat);
                            }
                        world.Sell(screen);
                    }
            throw new InvalidOperationException("pas de place pour un salon");
        }

        (Phone, World, Furniture, Furniture) InLivingRoom()
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            aya.World.Earn(5000000);
            foreach (NeedType need in Enum.GetValues(typeof(NeedType))) aya.World.Player.Needs[need] = 90f;
            (Furniture tv, Furniture sofa) = LivingRoom(aya.World);
            return (aya, aya.World, tv, sofa);
        }

        void Watch(Phone who, World world, Furniture item)
        {
            world.Player.Needs[NeedType.Fun] = 20f;
            Do(who, ActionKind.UseFurniture, "0", Protocol.Encode(item.Origin));
            for (int i = 0; i < 600 && world.Player.State != SimState.Using; i++) Wait(0.25);
            Assert.That(world.Player.State, Is.EqualTo(SimState.Using), LastNotice(who));
        }

        [Test]
        public void Screen_IsWatchedFromTheSofa_AndComesOnAlone()
        {
            (Phone aya, World world, Furniture tv, Furniture sofa) = InLivingRoom();
            Assert.That(tv.IsOn, Is.False);
            Watch(aya, world, tv);
            Assert.That(world.Player.Current.Seat, Is.SameAs(sofa));
            Assert.That(tv.IsOn);
            SimPose pose = Read(new PacketWriter(ServerMessage.Sims).Add(world.Poses(Clock).First())).Skipped().Pose();
            Assert.That(pose.Seat, Is.EqualTo(world.Furniture.ToList().IndexOf(sofa)));
            Assert.That(pose.Furniture, Is.EqualTo(world.Furniture.ToList().IndexOf(tv)));
        }

        [Test]
        public void Screen_SwitchedOff_GetsHimUp_AndIsKept()
        {
            (Phone aya, World world, Furniture tv, Furniture sofa) = InLivingRoom();
            Watch(aya, world, tv);
            Do(aya, ActionKind.SwitchScreen, "", Protocol.Encode(tv.Origin));
            Assert.That(tv.IsOn, Is.False);
            Assert.That(world.Player.State, Is.Not.EqualTo(SimState.Using));
            Assert.That(sofa.IsFull, Is.False, "la place est rendue");
            Do(aya, ActionKind.SwitchScreen, "1", Protocol.Encode(tv.Origin));
            Assert.That(tv.IsOn);
            SaveData home = Read(new PacketWriter(ServerMessage.Home).AddHome(world.Save())).Skipped().Home();
            Assert.That(home.furniture.Single(one => one.on).id, Is.EqualTo("tv"));
        }

        [Test]
        public void Screen_SwitchIsRefused_ForNothing_OrFromTheStreet()
        {
            (Phone aya, World world, Furniture tv, _) = InLivingRoom();
            Do(aya, ActionKind.SwitchScreen, "1", Protocol.Encode(First(world, "stove").Origin));
            Do(aya, ActionKind.SwitchScreen, "1", -7);
            Assert.That(world.Furniture.Any(one => one.IsOn), Is.False);
            world.Repairs.Break(tv);
            Do(aya, ActionKind.SwitchScreen, "1", Protocol.Encode(tv.Origin));
            Assert.That(tv.IsOn, Is.False, "en panne");
            tv = world.Furniture.First(one => one.Definition.Kind == "tv");
            Do(aya, ActionKind.GoOut);
            Do(aya, ActionKind.SwitchScreen, "1", Protocol.Encode(tv.Origin));
            Assert.That(tv.IsOn, Is.False);
        }

        [Test]
        public void Computer_IsUsed_EvenWithAChairPushedAgainstIt()
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            World world = aya.World;
            world.Earn(5000000);
            FurnitureDefinition desk = FurnitureCatalog.Get("laptop"), chair = FurnitureCatalog.All.First(one => FurnitureUse.IsSeat(one) && one.Width == 1 && one.Depth == 1 && !one.IsLuxury);
            Furniture item = null;
            for (int x = 0; x < world.Grid.Width && item == null; x++)
                for (int y = 0; y < world.Grid.Height && item == null; y++)
                    for (int turn = 0; turn < 4 && item == null; turn++)
                    {
                        if (!world.Grid.IsIndoor(new Cell(x, y)) || world.WhyCannotPlace(desk, new Cell(x, y), turn) != null) continue;
                        item = world.Place(desk, new Cell(x, y), turn);
                        if (item == null) continue;
                        if (world.WhyCannotPlace(chair, item.Origin + item.Front, (turn + 2) % 4) == null && world.Place(chair, item.Origin + item.Front, (turn + 2) % 4) != null && item.AccessCells(world.Grid).Count == 0
                            && world.Route(world.Player.Cell, world.CellsToUse(item)) != null) break;
                        world.Sell(item);
                        item = null;
                    }
            Assert.That(item, Is.Not.Null, "il faut la situation du joueur : une chaise devant l'ordinateur");
            Watch(aya, world, item);
            Assert.That(item.IsOn);
        }

        [Test]
        public void Cooking_HappensInFrontOfTheStove_UntilTheDishIsDone()
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            World world = aya.World;
            world.AddProvisions(2);
            Furniture stove = First(world, "stove");
            Do(aya, ActionKind.StartCooking, "omelette", Protocol.Encode(stove.Origin));
            for (int i = 0; i < 400 && world.Player.State != SimState.Using; i++) Wait(0.25);
            Assert.That(world.Player.Current?.Furniture, Is.SameAs(stove));
            int provisions = world.Provisions;
            Wait(20);
            Assert.That(world.Player.State, Is.EqualTo(SimState.Using), "il reste devant ses fourneaux");
            Assert.That(world.Provisions, Is.EqualTo(provisions), "la recette est déjà payée");
            Do(aya, ActionKind.FinishCooking, "", 80);
            Assert.That(world.Player.State, Is.Not.EqualTo(SimState.Using));
            Assert.That(stove.IsFull, Is.False);
        }

        /// <summary>Un caissier à son poste, à mi-journée ou presque.</summary>
        Phone AtWork(float share)
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            World world = aya.World;
            foreach (NeedType need in Enum.GetValues(typeof(NeedType))) world.Player.Needs[need] = 95f;
            world.TakeJob(Job.All.First(job => !job.IsIllegal && world.WhyCannotTake(job) == null));
            for (int i = 0; i < 20000 && !world.IsAtWork; i++)
            {
                foreach (NeedType need in Enum.GetValues(typeof(NeedType))) world.Player.Needs[need] = 95f;
                Wait(1);
            }
            Assert.That(world.IsAtWork);
            float whole = world.Player.AwayMinutesLeft;
            while (world.Player.AwayMinutesLeft > whole * (1f - share)) Wait(1);
            return aya;
        }

        [TestCase(0.25f)]
        [TestCase(0.75f)]
        public void EarlyReturn_PaysTheHoursDone_Once(float share)
        {
            Phone aya = AtWork(share);
            World world = aya.World;
            long before = Due();
            int whole = (int)((long)world.PayFor(world.Job, world.JobLevel) * GameClock.DaysPerWeek / (GameClock.DaysPerMonth * Job.WorkDaysPerWeek));
            Do(aya, ActionKind.EndWorkDay);
            Assert.That(world.IsAtWork, Is.False);
            Assert.That(world.Player.IsHome);
            long paid = Due() - before;
            Assert.That(paid, Is.EqualTo(whole * share).Within(whole * 0.1 + 2));
            Do(aya, ActionKind.EndWorkDay);
            Do(aya, ActionKind.EndWorkDay);
            Assert.That(Due() - before, Is.EqualTo(paid), "payé une seule fois");
            Wait(30);
            Assert.That(world.IsAtWork, Is.False, "il ne repart pas le même jour");

            // Le salaire tombe une fois par jour réel : jusque-là, il est dû.
            long Due() => world.Funds + world.Save().unpaidPay;
        }

        [Test]
        public void EarlyReturn_DoesNothing_WhenHeIsNotAtWork()
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            long before = aya.World.Funds;
            Do(aya, ActionKind.EndWorkDay);
            Assert.That(aya.World.Funds, Is.EqualTo(before));
        }

        [Test]
        public void Car_ComesOutFromHome_ButOnlyHisOwn()
        {
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.Instance, Is.Null, "sans voiture, il reste chez lui");
            Do(aya, ActionKind.GoOut);
            GetLicence(aya);
            aya.World.EarnSale(1000000, "Test");
            Do(aya, ActionKind.RentCar, "expresso");
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.Instance, Is.Not.Null);
            Assert.That(aya.Player.OwnCar, Is.Not.Null, LastNotice(aya));
        }
    }
}
