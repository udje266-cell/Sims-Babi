using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public sealed partial class ServerTests
    {
        /// <summary>Chez elle, avec un téléphone et de l'argent.</summary>
        (Phone, World) Shopper(string name = "Aya")
        {
            Phone aya = AtHomeIn("yopougon", HousingType.ThreeRooms);
            Equip(aya);
            aya.World.Earn(900000);
            return (aya, aya.World);
        }

        static OnlineBasket Want(int ticket, params string[] keys)
        {
            var basket = new OnlineBasket { Ticket = ticket };
            foreach (string key in keys) basket.Set(OnlineItem.Find(key), basket.CountOf(key) + 1);
            basket.Total = (int)basket.Cost;
            return basket;
        }

        static string GarmentFor(Phone phone, int rank = 0) =>
            OnlineStore.In(OnlineStore.Sections[0], phone.Player.Account.Look.Sex).SelectMany(group => group.Value).Where(item => !phone.World.Closet.Has(item.Good.Garment)).ElementAt(rank).Key;

        void Order(Phone phone, OnlineBasket basket, bool withWave = false) => Do(phone, ActionKind.OrderOnline, basket.Write(), withWave ? 1 : 0);

        void UntilDelivered(World world)
        {
            for (int i = 0; i < 400 && world.Orders.Waiting.Count > 0; i++) Wait(1);
            Assert.That(world.Orders.Waiting, Is.Empty);
        }

        [Test]
        public void OnlineStore_ShowsEverythingThatIsModelled_Once()
        {
            var shown = new HashSet<string>();
            foreach (int sex in new[] { 0, 1 })
                foreach (OnlineSection section in OnlineStore.Sections)
                {
                    var keys = OnlineStore.In(section, sex).SelectMany(group => group.Value).Select(item => item.Key).ToList();
                    Assert.That(keys, Is.Not.Empty, section.Name);
                    Assert.That(keys, Is.Unique, section.Name);
                    shown.UnionWith(keys);
                    foreach (string key in keys) Assert.That(OnlineItem.Find(key)?.Key, Is.EqualTo(key));
                }
            foreach (FurnitureDefinition item in FurnitureCatalog.All)
                Assert.That(shown.Contains("f" + item.Id), Is.EqualTo(Family.IsShown || item.Department != Department.Kids), item.Name);
            // Chaque modèle de vêtement vendu neuf y est, avec toutes ses couleurs.
            foreach (Good good in Shop.All.Where(shop => shop.Id == "kiabien" || shop.Id == "hugo").SelectMany(shop => shop.Aisles).SelectMany(aisle => aisle.Goods))
                Assert.That(shown.Contains("g" + OnlineStore.ColorsOf(good)[0].Id) && OnlineStore.ColorsOf(good).Contains(good), good.Id);
            foreach (string service in new[] { "coupe", "nulle" }) Assert.That(OnlineItem.Find("g" + service), Is.Null, service);
            foreach (string bad in new[] { "", "f", "g", "x", "fnulle" }) Assert.That(OnlineItem.Find(bad), Is.Null, bad);
        }

        [Test]
        public void OnlineStore_Search_IgnoresAccentsAndPlurals()
        {
            foreach ((string text, string id) in new[] { ("frigos", "ffridge"), ("CUISINIERE", "fstove"), ("lit", "fbed"), ("canapé", "fsofa"), ("parfum", "gparfum"), ("marmite", null), ("tomates", "gtomate_fraiche"), ("epices", "gpiment_sec"), ("cuisine igname", "gigname") })
            {
                List<OnlineItem> found = OnlineStore.Search(text, 0);
                Assert.That(found, Is.Not.Empty, text);
                if (id != null) Assert.That(found.Select(item => item.Key), Has.Member(id), text);
            }
            Assert.That(OnlineStore.Search("robe", 0).Any(item => item.Good?.IsGarment == true));
            Assert.That(OnlineStore.Search("robe de soiree", 1).Any(item => item.Good?.IsGarment == true && item.Good.Sex == 0), Is.False, "seulement sa coupe");
            Assert.That(OnlineStore.Search("  ", 0), Is.Empty);
            Assert.That(OnlineStore.Search("xyzzy", 0), Is.Empty);
        }

        [Test]
        public void OnlineOrder_IsPaidOnce_ThenDelivered_AndPlacedForFree()
        {
            (Phone aya, World world) = Shopper();
            string dress = GarmentFor(aya);
            OnlineBasket basket = Want(7, "farmchair", "farmchair", dress, "gparfum");
            int money = world.Money;
            Order(aya, basket);
            Order(aya, basket);
            Assert.That(world.Orders.Waiting.Count, Is.EqualTo(1), LastNotice(aya));
            Assert.That(money - world.Money, Is.EqualTo(basket.Total));
            Assert.That(basket.Total, Is.EqualTo(OnlineOrders.Fee + basket.Lines.Sum(line => line.Key.Price * line.Value)));
            Wait(1.1);
            SaveData seen = aya.All(ServerMessage.Orders).Last().Orders();
            Assert.That((seen.orders.Single().items.Count, seen.lastOrder, seen.boxes.Count), Is.EqualTo((4, 7, 0)));
            Assert.That(world.Closet.Has(OnlineItem.Find(dress).Good.Garment), Is.False, "pas avant la livraison");

            UntilDelivered(world);
            Assert.That(world.Closet.Has(OnlineItem.Find(dress).Good.Garment));
            Assert.That(world.Bag.Shelf.Any(item => item.id == "parfum"));
            Assert.That(world.Orders.Boxes, Is.EqualTo(new[] { "armchair", "armchair" }));

            FurnitureDefinition chair = FurnitureCatalog.All.First(item => item.Id == "armchair");
            money = world.Money;
            long wave = world.Wave.Total;
            int before = world.Furniture.Count(item => item.Definition == chair);
            Cell spot = FreeCell(world, chair);
            Assert.That(world.TryBuy(chair, spot, 0));
            Assert.That((world.Money, world.Wave.Total, world.Orders.Boxes.Count), Is.EqualTo((money, wave, 1)), "déjà payé");
            Assert.That(world.Furniture.Count(item => item.Definition == chair), Is.EqualTo(before + 1));

            // Annuler remet en carton, sans rendre d'argent ; refaire le ressort.
            Assert.That(world.UndoEdit());
            Assert.That((world.Money, world.Orders.Boxes.Count), Is.EqualTo((money, 2)));
            Assert.That(world.RedoEdit());
            Assert.That((world.Money, world.Orders.Boxes.Count), Is.EqualTo((money, 1)));
            Assert.That(world.TryBuy(chair, FreeCell(world, chair), 0));
            Assert.That(world.Money, Is.EqualTo(money));
            Assert.That(world.TryBuy(chair, FreeCell(world, chair), 0));
            Assert.That(world.Money + (int)world.Wave.Total, Is.LessThan(money + (int)wave), "plus de carton : elle se paie");
        }

        [Test]
        public void OnlineOrder_Ingredients_GoStraightToTheProvisions()
        {
            OnlineSection food = OnlineStore.Sections.Single(section => section.Name == "Cuisine");
            List<OnlineItem> sold = OnlineStore.In(food, 0).SelectMany(group => group.Value).ToList();
            Assert.That(sold.All(item => item.Good != null), "pas de meuble au rayon des ingrédients");
            Assert.That(sold.Count(item => item.Good.Meals > 0), Is.GreaterThan(25));
            Assert.That(OnlineStore.Sections.Single(section => section.Name == "Coin cuisine").Name, Is.Not.Null, "les appareils restent en vente");

            (Phone aya, World world) = Shopper();
            int meals = world.Provisions, shelf = world.Bag.ShelfUsed;
            Order(aya, Want(3, "griz", "griz", "gtomate_fraiche", "gcapitaine"));
            Assert.That(world.Provisions, Is.EqualTo(meals), "pas avant la livraison");
            UntilDelivered(world);
            Assert.That(world.Provisions, Is.EqualTo(meals + 6 + 6 + 1 + 5).Or.EqualTo(meals + 6 + 6 + 1 + 5 - 1), "un repas a pu être cuisiné entre-temps");
            Assert.That(world.Bag.ShelfUsed, Is.EqualTo(shelf));
        }

        static Cell FreeCell(World world, FurnitureDefinition item)
        {
            for (int x = 0; x < world.Grid.Width; x++)
                for (int y = 0; y < world.Grid.Height; y++)
                    if (world.WhyCannotPlace(item, new Cell(x, y), 0) == null) return new Cell(x, y);
            throw new InvalidOperationException("Aucune place libre");
        }

        [Test]
        public void OnlineOrder_IsRefused_WithoutTakingAnything()
        {
            (Phone aya, World world) = Shopper();
            string dress = GarmentFor(aya);
            void Refuse(OnlineBasket basket, string told, bool withWave = false)
            {
                (int, long, int) before = (world.Money, world.Wave.Total, world.Orders.Waiting.Count);
                Order(aya, basket, withWave);
                Assert.That((world.Money, world.Wave.Total, world.Orders.Waiting.Count), Is.EqualTo(before), told);
                if (told.Length > 0) Assert.That(Told(aya), Does.Contain(told));
            }
            OnlineBasket cheap = Want(1, "fsofa");
            cheap.Total--;
            Refuse(cheap, "prix a changé");
            string other = OnlineStore.In(OnlineStore.Sections[0], 1 - aya.Player.Account.Look.Sex % 2).First().Value[0].Key;
            Refuse(Want(2, other), "pas ta coupe");
            Refuse(Want(3, "farmchair"), "La Vague", true);
            foreach (string bad in new[] { "", "4", "4 100", "0 100 fsofa:1", "4 100 fsofa:0", "4 100 fsofa:21", $"4 100 {dress}:2", "4 100 fsofa:1 fsofa:1", "4 100 gcoupe:1", "4 100 :1" })
            {
                int money = world.Money;
                Do(aya, ActionKind.OrderOnline, bad);
                Assert.That((world.Money, world.Orders.Waiting.Count), Is.EqualTo((money, 0)), bad);
            }

            Order(aya, Want(5, dress));
            Refuse(Want(6, dress), "déjà dans cette couleur");
            for (int i = 0; i < 4; i++) Order(aya, Want(10 + i, "gparfum"));
            Assert.That(world.Orders.Waiting.Count, Is.EqualTo(OnlineOrders.MaxOrders), LastNotice(aya));
            Refuse(Want(20, "gparfum"), "attends-en un");
            UntilDelivered(world);
            world.TrySpend(world.Money - 100);
            Refuse(Want(21, "gparfum"), "liquide");
            Assert.That(aya.All(ServerMessage.Orders), Is.Not.Empty);
        }

        [Test]
        public void OnlineOrder_SurvivesARestart_AndArrivesWhileAway()
        {
            (Phone aya, World world) = Shopper();
            Order(aya, Want(3, "ftv", "gparfum"));
            Assert.That(world.Orders.Waiting.Count, Is.EqualTo(1), LastNotice(aya));
            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.That(copy.Orders.HasPaid(3));
            Assert.That(copy.Orders.Waiting.Single().items, Is.EqualTo(new[] { "ftv", "gparfum" }));
            copy.AdvanceTo(copy.Clock.TotalMinutes + OnlineOrders.DeliveryMinutes + 1, false);
            Assert.That(copy.Orders.Door.Single().items, Is.EqualTo(new[] { "ftv", "gparfum" }), "devant la porte, absent ou pas");
            copy = World.Load(Abidjan.City, copy.Save(), 1);
            Assert.That(copy.Orders.Door.Count, Is.EqualTo(1));
            copy.AdvanceTo(copy.Clock.TotalMinutes + OnlineOrders.DoorMinutes + 1, false);
            Assert.That(copy.Orders.Door, Is.Empty, "oublié un jour entier, le gardien le rentre");
            Assert.That(copy.Orders.Boxes, Is.EqualTo(new[] { "tv" }));
            World again = World.Load(Abidjan.City, copy.Save(), 1);
            Assert.That(again.Orders.Boxes, Is.EqualTo(new[] { "tv" }));
        }

        /// <summary>Un seul passage en caisse pour vingt fois le même article, posé devant la porte, ramassé, puis rangé.</summary>
        [Test]
        public void OnlineOrder_WaitsAtTheDoor_UntilItIsPickedUp_ThenPutAway()
        {
            (Phone aya, World world) = Shopper();
            world.Orders.GoesInside = false;
            world.Earn(900000);
            int meals = world.Provisions;
            var basket = new OnlineBasket { Ticket = 8 };
            basket.Set(OnlineItem.Find("griz"), 40);
            Assert.That(basket.CountOf("griz"), Is.EqualTo(OnlineBasket.MaxCount).And.GreaterThanOrEqualTo(20));
            basket.Set(OnlineItem.Find("gparfum"), 1);
            basket.Set(OnlineItem.Find("farmchair"), 1);
            basket.Total = (int)basket.Cost;
            Do(aya, ActionKind.TakeParcel);
            Assert.That(Told(aya), Does.Contain("Aucun colis"));
            Order(aya, basket);
            UntilDelivered(world);
            Assert.That((world.Orders.Door.Count, world.Orders.Boxes.Count, world.Orders.IsInHands), Is.EqualTo((1, 0, false)));
            Assert.That(world.Provisions, Is.LessThanOrEqualTo(meals), "rien n'est rangé tant que le colis est dehors");
            Assert.That(world.Bag.Shelf.Any(item => item.id == "parfum"), Is.False);
            Wait(1.1);
            SaveData seen = aya.All(ServerMessage.Orders).Last().Orders();
            Assert.That((seen.orders.Count, seen.parcels.Single().items.Count, seen.holdsParcel), Is.EqualTo((0, OnlineBasket.MaxCount + 2, false)));

            Do(aya, ActionKind.StoreParcel);
            Wait(1);
            Assert.That(world.Orders.Door.Count, Is.EqualTo(1), "pas avant de l'avoir ramassé");
            foreach (NeedType need in Enum.GetValues(typeof(NeedType))) world.Player.Needs[need] = 90f;
            Do(aya, ActionKind.CancelOrders);
            Do(aya, ActionKind.TakeParcel);
            Do(aya, ActionKind.TakeParcel);
            for (int i = 0; i < 120 && !world.Orders.IsInHands; i++) Wait(1);
            Assert.That(world.Orders.IsInHands, LastNotice(aya));
            Assert.That(world.Player.Cell, Is.EqualTo(HomeTemplate.Entrance), "il l'a ramassé devant la porte");
            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.That(copy.Orders.IsInHands, "il le garde dans les bras");

            Do(aya, ActionKind.StoreParcel);
            for (int i = 0; i < 120 && world.Orders.Door.Count > 0; i++) Wait(1);
            Assert.That((world.Orders.Door.Count, world.Orders.IsInHands), Is.EqualTo((0, false)), LastNotice(aya));
            Assert.That(world.Provisions, Is.GreaterThanOrEqualTo(meals + 20 * 6 - 3));
            Assert.That(world.Bag.Shelf.Any(item => item.id == "parfum"));
            Assert.That(world.Orders.Boxes, Is.EqualTo(new[] { "armchair" }));
            Assert.That(world.Player.Cell, Is.Not.EqualTo(HomeTemplate.Entrance), "il est rentré le ranger");
        }

        /// <summary>Un jeu d'avant la 0.5.2 ne sait pas ramasser : il ne dit rien à la fin de son salut, et tout se range comme avant.</summary>
        [Test]
        public void OnlineOrder_GoesInside_ForAnOlderGame()
        {
            (Phone aya, World world) = Shopper();
            Assert.That(world.Orders.GoesInside);
            server.Disconnect(aya.Player, aya);
            var phone = new Phone();
            Player back = server.Connect(phone, Read(new PacketWriter(ClientMessage.Hello).Add(Protocol.Version).Add(aya.Token).Add("Aya").Add(new PlayerLook()).Add("gourmand").Add(Protocol.Edition)));
            Assert.That(back, Is.Not.Null);
            Assert.That(back.Account.World.Orders.GoesInside, Is.False);
        }

        /// <summary>Le plus gros tas de colis tient dans un seul message.</summary>
        [Test]
        public void OnlineOrders_FitInOnePacket()
        {
            var data = new SaveData();
            string longest = OnlineStore.Sections.SelectMany(section => OnlineStore.In(section, 0)).SelectMany(group => group.Value).Select(item => item.Key).OrderByDescending(key => key.Length).First();
            for (int i = 0; i < 2 * OnlineOrders.MaxOrders; i++) data.parcels.Add(new OnlineOrder { items = Enumerable.Repeat(longest, OnlineOrders.MaxItems / (2 * OnlineOrders.MaxOrders)).ToList() });
            data.boxes.AddRange(Enumerable.Repeat(longest, OnlineOrders.MaxBoxes));
            Assert.That(new PacketWriter(ServerMessage.Orders).AddOrders(data).ToArray().Length, Is.LessThan(Protocol.MaxPacketBytes));
        }

        /// <summary>Un téléphone d'avant ne reçoit rien de nouveau.</summary>
        [Test]
        public void OnlineOrder_StaysSilent_ForWhoNeverOrdered()
        {
            (Phone aya, _) = Shopper();
            Wait(2);
            Assert.That(aya.All(ServerMessage.Orders), Is.Empty);
        }
    }
}
