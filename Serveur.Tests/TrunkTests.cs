using System;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les courses dans les mains, le coffre de la voiture et les étagères de la maison.</summary>
    public partial class ServerTests
    {
        int bought;

        void Carry(Phone phone, params (string Id, int Count)[] lines)
        {
            Basket basket = Basket.Read(BasketOf(++bought, lines));
            phone.World.Earn(basket.Total);
            Assert.That(phone.World.Bag.Buy(Shop.At("yopougon", "Galaxie Yop"), basket, good => good.Price, false), Is.Null);
            Wait(5);
        }

        void OpenTrunk(Phone phone)
        {
            Do(phone, ActionKind.OpenTrunk, "", 1);
            for (int i = 0; i < 60 && phone.Player.OpeningTrunk; i++) Wait(0.5);
            Wait(0.5);
        }

        [Test]
        public void Trunk_FreesTheHands()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            GetCar(aya);
            Bag bag = aya.World.Bag;
            Carry(aya, ("savon", 1));
            Assert.That((bag.HasHandsFull, bag.Carry), Is.EqualTo((false, (byte)1)), "un petit sac laisse une main libre");
            Carry(aya, ("riz", 2));
            Assert.That(koffi.All(ServerMessage.PlayerHere).Select(packet => packet.Player()).Last(player => player.Id == aya.Id).Carry, Is.EqualTo(2), "les autres voient ses sacs");
            Board(aya, aya, true);
            Assert.That((aya.Player.Car, LastNotice(aya).Contains("coffre")), Is.EqualTo(((Car)null, true)), "les mains prises, on ne conduit pas");

            Do(aya, ActionKind.UseTrunk, "", 1);
            Assert.That(bag.Trunk, Is.Empty, "coffre fermé");
            OpenTrunk(aya);
            Assert.That(aya.Player.OwnCar.IsTrunkOpen, Is.True, LastNotice(aya));
            Do(koffi, ActionKind.UseTrunk, "", 0);
            Do(aya, ActionKind.UseTrunk, "riz", 1);
            Assert.That((bag.Trunk.Count, bag.Items.Count), Is.EqualTo((1, 2)), "un article à la fois");
            Do(aya, ActionKind.UseTrunk, "", 1);
            Assert.That((bag.Trunk.Count, bag.Items.Count, bag.Carry), Is.EqualTo((3, 0, (byte)0)));
            Assert.That(koffi.World.Bag.Items, Is.Empty);

            Board(aya, aya, true);
            Assert.That(aya.Player.Car, Is.Not.Null, LastNotice(aya));
            Wait(0.5);
            Assert.That(aya.Player.OwnCar.IsTrunkOpen, Is.False, "il se referme avant de rouler");
            Do(aya, ActionKind.OpenTrunk, "", 1);
            Assert.That(aya.Player.OpeningTrunk, Is.False, "pas depuis le volant");
            Do(aya, ActionKind.LeaveCar);
            OpenTrunk(aya);
            Do(aya, ActionKind.UseTrunk, "", 0);
            Assert.That((bag.Trunk.Count, bag.Items.Count), Is.EqualTo((0, 3)));
        }

        [Test]
        public void Trunk_IsKept_AndNothingIsLost()
        {
            Phone aya = JoinStreet("Aya");
            GetCar(aya);
            Bag bag = aya.World.Bag;
            Carry(aya, ("riz", 4));
            OpenTrunk(aya);
            Do(aya, ActionKind.UseTrunk, "", 1);
            Carry(aya, ("riz", 4));
            Do(aya, ActionKind.UseTrunk, "", 1);
            Assert.That(bag.TrunkUsed, Is.EqualTo(24));
            Carry(aya, ("riz", 4));
            Do(aya, ActionKind.UseTrunk, "", 1);
            Assert.That(bag.TrunkUsed, Is.LessThanOrEqualTo(bag.TrunkCapacity), "ce qui ne tient pas reste dans les mains");
            SaveData saved = aya.World.Save();
            Assert.That(saved.trunk, Has.Count.EqualTo(bag.Trunk.Count));
            PacketReader sent = aya.All(ServerMessage.Bag).Last();
            Assert.That(sent.Bag().trunk, Has.Count.EqualTo(bag.Trunk.Count), "le téléphone voit le coffre");
            Do(aya, ActionKind.SellCar);
            Assert.That((aya.World.Garage.Car, bag.Trunk.Count, bag.Items.Count, bag.Free), Is.EqualTo(((CarModel)null, 0, 12, 0)), "voiture vendue : les courses reviennent");
        }

        [Test]
        public void Shelf_KeepsWhatIsNotFood()
        {
            Phone aya = JoinStreet("Aya");
            Bag bag = aya.World.Bag;
            Carry(aya, ("savon", 2), ("riz", 1));
            Do(aya, ActionKind.UnpackBag);
            Assert.That(bag.Items, Has.Count.EqualTo(3), "pas dans la rue");
            Do(aya, ActionKind.GoHome);
            int meals = aya.World.Provisions;
            Do(aya, ActionKind.UnpackBag);
            Assert.That((bag.Items.Count, bag.Shelf.Count, aya.World.Provisions), Is.EqualTo((0, 2, meals + 6)));
            Do(aya, ActionKind.UseGood, "savon");
            Assert.That(bag.Shelf.Sum(item => item.uses), Is.EqualTo(9), "on se sert sur l'étagère");
            Do(aya, ActionKind.GoOut);
            Assert.That(bag.Count(Shop.FindGood("savon")), Is.Zero, "elle reste à la maison");
        }

        [Test]
        public void Car_TakesFiveFriends()
        {
            Assert.That(CarModel.Find("karite").Seats, Is.EqualTo(5), "le chauffeur et quatre amis");
            Phone aya = JoinStreet("Aya");
            GetCar(aya);
            Phone[] friends = new[] { "Awa", "Koffi", "Moussa", "Fanta", "Issa" }.Select(name => JoinStreet(name)).ToArray();
            foreach (Phone friend in friends)
            {
                Befriend(aya, friend);
                Board(friend, aya, false);
            }
            Assert.That(friends.Count(friend => friend.Player.Car != null), Is.EqualTo(4));
            Assert.That(aya.Player.OwnCar.Driver, Is.Null, "le volant reste à la propriétaire");
        }
    }
}
