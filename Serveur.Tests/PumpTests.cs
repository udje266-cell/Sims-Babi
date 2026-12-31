using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>La pompe, et l'entrée d'un quartier sans lâcher le volant.</summary>
    public partial class ServerTests
    {
        /// <summary>Au volant de sa voiture louée, devant la pompe de Cocody, avec cinq litres.</summary>
        Phone AtPump(string name)
        {
            Phone phone = JoinCocody(name);
            GetLicence(phone);
            Do(phone, ActionKind.RentCar, "expresso");
            Do(phone, ActionKind.TakeCar);
            Board(phone, phone, true);
            Damage(phone, 0f, 5f);
            Place(phone.Player.Car, PumpOf("cocody"), 0f);
            return phone;
        }

        static MapPoint PumpOf(string commune)
        {
            StreetProp station = StreetMap.Of(commune).Props.First(Stations.IsStation);
            return new MapPoint(station.X, station.Y);
        }

        static void Place(Car car, MapPoint at, float speed)
        {
            CarState state = car.State;
            (state.X, state.Y, state.Speed) = (at.X, at.Y, speed);
            car.State = state;
        }

        [Test]
        public void Pump_TakesTheMoney_AndFills([Values] bool withWave)
        {
            Phone koffi = AtPump("Koffi");
            Garage garage = koffi.World.Garage;
            long cash = koffi.World.Money, wave = koffi.World.Wave.Balance;
            Do(koffi, ActionKind.BuyFuel, withWave ? "vague" : "", 2000);
            Assert.That(garage.Fuel, Is.EqualTo(5f + 2000f / Garage.FuelPrice).Within(0.05f), LastNotice(koffi));
            Assert.That((cash - koffi.World.Money, wave - koffi.World.Wave.Balance), Is.EqualTo(withWave ? (0L, 2000L) : (2000L, 0L)));
            Do(koffi, ActionKind.BuyFuel, withWave ? "vague" : "", 0);
            Assert.That(garage.Fuel, Is.EqualTo(garage.Car.Tank).Within(0.1f));
            long left = koffi.World.Money + koffi.World.Wave.Balance;
            Do(koffi, ActionKind.BuyFuel, withWave ? "vague" : "", 0);
            Assert.That(koffi.World.Money + koffi.World.Wave.Balance, Is.EqualTo(left), "le deuxième appui ne coûte rien");
        }

        [Test]
        public void Pump_Refuses([Values("roule", "loin", "à pied", "prêtée", "somme négative", "sans argent")] string why)
        {
            Phone koffi = AtPump("Koffi"), payer = koffi;
            Garage garage = koffi.World.Garage;
            Car car = koffi.Player.Car;
            if (why == "roule") Place(car, car.State.Place, 3f);
            else if (why == "loin") Place(car, new MapPoint(PumpOf("cocody").X + 40f, PumpOf("cocody").Y), 0f);
            else if (why == "à pied") Do(koffi, ActionKind.LeaveCar);
            else if (why == "prêtée") payer = AtPump("Aya");
            else if (why == "sans argent") koffi.World.TrySpend((int)koffi.World.Money);
            if (why == "prêtée")
            {
                // Une autre voiture à la pompe : son argent ne remplit que la sienne.
                float before = garage.Fuel;
                Do(payer, ActionKind.BuyFuel, "", 2000);
                Assert.That(garage.Fuel, Is.EqualTo(before));
                return;
            }
            long wealth = koffi.World.Money + koffi.World.Wave.Balance;
            Do(koffi, ActionKind.BuyFuel, "", why == "somme négative" ? -5000 : 2000);
            Assert.That(koffi.World.Money + koffi.World.Wave.Balance, Is.EqualTo(wealth));
            Assert.That(garage.Fuel, Is.EqualTo(5f).Within(0.1f));
        }

        [Test]
        public void Driver_TurnsIntoAQuartier_WithoutStopping()
        {
            Phone koffi = AtPump("Koffi");
            Car car = koffi.Player.Car;
            Turning turning = Turnings.To(koffi.World.City, "cocody", Papayes);
            Place(car, turning.Place, 7f);
            Do(koffi, ActionKind.TurnInto, Papayes, 1);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo(Papayes), LastNotice(koffi));
            Assert.That((koffi.Player.Car.Driver, koffi.Player.Car.District), Is.EqualTo((koffi.Player, koffi.Player.District)));
            Assert.That(koffi.Player.Car.State.Speed, Is.GreaterThan(3f), "elle entre en roulant");
        }

        [Test]
        public void Turning_IsRefused([Values("loin", "trop vite", "autre commune", "inconnu", "tranche absente")] string why)
        {
            Phone koffi = AtPump("Koffi");
            Car car = koffi.Player.Car;
            Turning turning = Turnings.To(koffi.World.City, "cocody", Papayes);
            Place(car, why == "loin" ? new MapPoint(turning.Place.X + 40f, turning.Place.Y) : turning.Place, why == "trop vite" ? 15f : 5f);
            Do(koffi, ActionKind.TurnInto, why == "autre commune" ? "yopougon/maroc" : why == "inconnu" ? "cocody/nulle-part" : Papayes, why == "tranche absente" ? 99 : 1);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("cocody"));
        }

        [Test]
        public void EveryCommune_HasAStation()
        {
            foreach (Commune commune in Abidjan.City.Communes)
                Assert.That(StreetMap.Of(commune.Id).Props.Count(Stations.IsStation), Is.GreaterThan(0), commune.Id);
        }
    }
}
