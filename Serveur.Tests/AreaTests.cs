using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Quartiers, cités et adresses à vendre, côté serveur.</summary>
    public partial class ServerTests
    {
        const string Papayes = "cocody/papayes", Angre = "cocody/angre";

        /// <summary>Un joueur riche, avec un téléphone, dans la rue de Cocody.</summary>
        Phone JoinCocody(string name)
        {
            Phone phone = Join(name);
            Equip(phone);
            // On ne porte que dix millions : le reste est sur La Vague.
            phone.World.Wave.ReceivePot(200000000, "Test");
            phone.World.Earn(200000);
            Do(phone, ActionKind.MoveHome, "cocody", (int)HousingType.TwoRooms);
            Do(phone, ActionKind.GoOut);
            Assert.That(phone.Player.District.Commune.Id, Is.EqualTo("cocody"));
            return phone;
        }

        AreaSales SalesFor(Phone phone, string area)
        {
            Do(phone, ActionKind.AskLots, area);
            PacketReader packet = phone.All(ServerMessage.Lots).Last();
            Assert.That(packet.Text(), Is.EqualTo("cocody"));
            return packet.Sales(Abidjan.City).Find(sale => sale.AreaId == area);
        }

        static Facade LastFacade(Phone phone, int plot) => phone.All(ServerMessage.Facade).Select(packet => packet.Facade()).LastOrDefault(house => house.Plot == plot);

        [Test]
        public void Lot_MayHaveSeveralOwners_AndEachSeesTheirOwn()
        {
            Phone aya = JoinCocody("Aya"), koffi = JoinCocody("Koffi"), awa = JoinCocody("Awa");
            Do(koffi, ActionKind.GoToArea, Papayes, 1);
            Do(awa, ActionKind.GoToArea, Papayes, 1);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo(Papayes));
            Assert.That(SalesFor(aya, Papayes).Free, Has.Count.EqualTo(10));

            Do(aya, ActionKind.BuyLot, Papayes + "/1/1", (int)HousingType.Studio);
            Assert.That(aya.World.HomeLot?.Id, Is.EqualTo(Papayes + "/1/1"));
            Assert.That(aya.World.Housing, Is.EqualTo(HousingType.Villa), "la maison de l'adresse, pas celle demandée");
            Assert.That(LastFacade(koffi, 0).Name, Is.EqualTo("Aya"));
            Assert.That(SalesFor(aya, Papayes).Free, Has.Count.EqualTo(9), "pas la sienne");
            Assert.That(SalesFor(koffi, Papayes).Free, Has.Count.EqualTo(10), "pour les autres, tout reste à vendre");

            Do(koffi, ActionKind.BuyLot, Papayes + "/2/1");
            Assert.That(koffi.World.HomeLot, Is.Null, "tranche pas encore ouverte");
            Do(koffi, ActionKind.BuyLot, Papayes + "/1/1");
            Assert.That(koffi.World.HomeLot?.Id, Is.EqualTo(Papayes + "/1/1"), "la même maison");
            Assert.That(aya.World.HomeLot?.Id, Is.EqualTo(Papayes + "/1/1"), "et celle d'Aya ne bouge pas");
            Assert.That(LastFacade(koffi, 0).Name, Is.EqualTo("Koffi"), "chacun voit la sienne");
            Assert.That(LastFacade(awa, 0).Name, Is.EqualTo("Aya"), "les autres voient le premier arrivé");

            Do(aya, ActionKind.SellHome);
            Assert.That(LastFacade(awa, 0).Name, Is.EqualTo("Koffi"));
            Do(koffi, ActionKind.SellHome);
            Assert.That(LastFacade(awa, 0).Id, Is.Empty, "de nouveau vide");
            Assert.That(SalesFor(koffi, Papayes).Free, Has.Count.EqualTo(10));
        }

        [Test]
        public void Lot_StaysInSight_WhenItsOwnerIsAway()
        {
            Phone aya = JoinCocody("Aya");
            Do(aya, ActionKind.BuyLot, Papayes + "/1/2", (int)HousingType.Villa);
            server.Disconnect(aya.Player, aya);
            Wait(60);

            // Le registre se refait à partir des comptes.
            server = NewServer();
            Phone koffi = JoinCocody("Koffi");
            Do(koffi, ActionKind.GoToArea, Papayes, 1);
            Assert.That(LastFacade(koffi, 1).Name, Is.EqualTo("Aya"));
            Assert.That(SalesFor(koffi, Papayes).Free.Exists(lot => lot.Number == 2 && lot.Block == 1), Is.True);
        }

        [Test]
        public void NextBlock_Opens_AndHasItsOwnStreet()
        {
            Phone[] buyers = Enumerable.Range(1, 3).Select(i => JoinCocody("Joueur" + i)).ToArray();
            int[] lands = { 3, 6, 9 };
            for (int i = 0; i < buyers.Length; i++) Do(buyers[i], ActionKind.BuyLot, $"{Papayes}/1/{lands[i]}", (int)HousingType.Studio);
            Assert.That(buyers.All(phone => phone.World.SiteLot != null), Is.True);
            Phone koffi = JoinCocody("Koffi");
            Assert.That(SalesFor(koffi, Papayes).Blocks, Is.EqualTo(2));
            // Les façades de la rue de Cocody, vues avant de partir, ne comptent pas.
            koffi.Packets.Clear();
            Do(koffi, ActionKind.GoToArea, Papayes, 2);
            Do(buyers[0], ActionKind.GoToArea, Papayes, 1);
            Assert.That(koffi.Player.Instance, Is.Not.SameAs(buyers[0].Player.Instance));
            Assert.That(LastFacade(koffi, 2), Is.Null, "les terrains vendus sont dans l'autre tranche");
            Assert.That(LastFacade(buyers[0], 2).Stage, Is.EqualTo(BuildStage.Land));
        }

        [Test]
        public void Owner_LeavesHome_InTheStreetOfTheEstate()
        {
            Phone aya = JoinCocody("Aya");
            Do(aya, ActionKind.BuyLot, Papayes + "/1/4", (int)HousingType.ThreeRooms);
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.GoOut);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(Papayes));
            aya.Player.Walk.At(new System.DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint place, out _);
            Assert.That(StreetMap.Distance(place, Plots.Of(StreetMap.Of(Papayes))[3].Door), Is.LessThan(0.5f), "devant sa porte");
        }

        [Test]
        public void Areas_AreReachedOnlyFromTheirCommune()
        {
            Phone aya = JoinCocody("Aya");
            Do(aya, ActionKind.GoToArea, "yopougon/maroc", 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("cocody"));
            Do(aya, ActionKind.GoToArea, Angre, 2);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("cocody"), "un seul îlot est ouvert");
            Do(aya, ActionKind.GoToArea, Angre, 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(Angre));
            Do(aya, ActionKind.GoToArea, "cocody", 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("cocody"));
        }

        [Test]
        public void EveryArea_LivesWithItsTraffic()
        {
            server.HasTraffic = true;
            var cars = new System.Collections.Generic.HashSet<string>();
            foreach (Commune commune in Abidjan.City.Communes)
            {
                Phone player = JoinStreet("Aya" + commune.Id.Length + commune.Id[0]);
                Do(player, ActionKind.FastTravel, commune.Id);
                foreach (Area area in Abidjan.City.Areas.Where(area => area.Parent == commune))
                {
                    player.World.Earn(50000);
                    Do(player, ActionKind.GoToArea, area.Id, 1);
                    Assert.That(player.Player.District.Commune.Id, Is.EqualTo(area.Id));
                    for (int i = 0; i < 40; i++) Wait(0.5);
                    if (player.Player.Instance.Cars.Count > 0) cars.Add(area.Id);
                }
            }
            Assert.That(cars.Count(id => !((Area)Abidjan.City.FindPlace(id)).IsEstate), Is.GreaterThan(30), "les quartiers ont des voitures");
        }

        [Test]
        public void Area_IsServedByRidesAndMeals()
        {
            Phone aya = JoinCocody("Aya");
            Do(aya, ActionKind.GoToArea, Papayes, 1);
            Do(aya, ActionKind.OrderMeal, MealAt(Kitchen.Of(Papayes)[0]));
            Assert.That(TripOf(aya).IsDelivery);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Rating, 320, "le plat arrive dans la cité");
            Do(aya, ActionKind.RateRide, "", 5);

            Do(aya, ActionKind.OrderRide, "abobo");
            Assert.That(TripOf(aya), Is.Not.Null, LastNotice(aya));
            WaitFor(() => TripOf(aya).Phase == TripPhase.Waiting, 210, "la voiture entre dans la cité");
            Do(aya, ActionKind.Board, TripOf(aya).CarId);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Riding, 60, "à bord");
            Do(aya, ActionKind.SkipRide);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("abobo"));
        }

        [Test]
        public void Driver_TakesTheCarToAnEstate_AndBack()
        {
            Phone koffi = JoinCocody("Koffi");
            GetLicence(koffi);
            Do(koffi, ActionKind.RentCar, "expresso");
            Do(koffi, ActionKind.TakeCar);
            Board(koffi, koffi, true);
            Assert.That(koffi.Player.Car, Is.Not.Null);
            Do(koffi, ActionKind.GoToArea, Papayes, 1);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo(Papayes));
            Assert.That(koffi.Player.Car.District, Is.SameAs(koffi.Player.District));
            int step = 0;
            foreach (string next in Roads.Way(koffi.Player.District.Commune.Id, "cocody")) CrossTo(koffi, next, ref step);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("cocody"), "la route de la cité ramène dans la commune");
        }
    }
}
