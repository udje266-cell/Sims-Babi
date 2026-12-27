using System;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using SimsBabi.Server;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les grandes parcelles des maisons de luxe, dans la rue.</summary>
    public partial class ServerTests
    {
        [Test]
        public void Estates_FitInTheirStreet_InEveryMansionCommune()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap street = StreetMap.Of(commune.Id);
                Plot[] estates = Plots.Of(street).Where(plot => plot.IsEstate).ToArray();
                if (!Mansions.AreIn(commune.Id))
                {
                    Assert.That(estates, Is.Empty, commune.Name);
                    Assert.That(Plots.EstateOf(street, "a"), Is.EqualTo(-1), commune.Name);
                    continue;
                }
                TestContext.WriteLine($"{commune.Name} : {estates.Length} grandes parcelles");
                Assert.That(estates.Length, Is.GreaterThanOrEqualTo(2), commune.Name);
                Assert.That(Plots.Of(street)[Plots.EstateOf(street, "a")].IsEstate, commune.Name);
                Assert.That(Plots.Of(street)[Plots.FavoriteOf(street, "a")].IsEstate, Is.False, commune.Name);
                int[] covered = estates.SelectMany(plot => plot.Covers).ToArray();
                Assert.That(covered.Distinct().Count(), Is.EqualTo(covered.Length), "deux maisons de luxe ne se touchent pas");
                // Chaque plus grande maison y tient à vraie taille, avec son jardin.
                foreach (Mansion mansion in Mansions.All.Where(mansion => mansion.CommuneId == commune.Id))
                {
                    HouseGrid house = Facade.Of(World.Plan(mansion.Type, Fitting.Empty, commune).Grid);
                    Assert.That(house.Floors.Max(cell => cell.X) - house.Floors.Min(cell => cell.X) + 1, Is.LessThanOrEqualTo(16));
                    Assert.That(house.Floors.Max(cell => cell.Y) - house.Floors.Min(cell => cell.Y) + 1, Is.LessThanOrEqualTo(10));
                }
            }
        }

        [Test]
        public void Mansion_TakesAnEstate_AndMovesTheNeighbours()
        {
            Phone aya = Join("Aya"), koffi = JoinStreet("Koffi");
            Do(koffi, ActionKind.GoHome);
            Do(koffi, ActionKind.MoveHome, "bingerville", (int)HousingType.Studio);
            Do(koffi, ActionKind.GoOut);
            Wait(1);
            StreetMap street = StreetMap.Of("bingerville");
            int estate = Plots.EstateOf(street, aya.Id);
            // Koffi habite à l'endroit même où la maison d'Aya va se dresser.
            Instance instance = koffi.Player.Instance;
            instance.Houses.Remove(koffi.Player.Plot);
            koffi.Player.Plot = Plots.Of(street)[estate].Covers[0];
            instance.Houses[koffi.Player.Plot] = koffi.Player;

            Mansion mansion = Mansions.All.First(one => one.CommuneId == "bingerville" && Mansions.Has(one.Parts, HomeParts.SmallPool | HomeParts.Pool));
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            aya.World.Phone.BuyHandset(Handset.All[1]);
            aya.World.Phone.BuySim(Operator.Find("atn"));
            aya.World.EarnSale(2 * mansion.Price, "Vente");
            Do(aya, ActionKind.BuyHome, "bingerville", Offer(mansion.Type, 0));
            Assert.That(aya.World.Housing, Is.EqualTo(mansion.Type));
            Do(aya, ActionKind.GoOut);
            Wait(1);
            Assert.That(aya.Player.Instance, Is.SameAs(instance));

            Assert.That(aya.Player.Plot, Is.EqualTo(estate));
            Assert.That(koffi.Player.Plot, Is.GreaterThanOrEqualTo(0));
            Assert.That(Plots.Of(street)[estate].Covers, Has.No.Member(koffi.Player.Plot), "personne n'habite sous la maison");
            Assert.That(instance.Houses.Values.Count(owner => owner == koffi.Player), Is.EqualTo(1));
            Facade house = HouseSeenBy(koffi, aya);
            Assert.That(house.Plot, Is.EqualTo(estate));
            Assert.That(house.Look, Is.EqualTo(Mansions.LookOf(aya.World)).And.GreaterThan(0));
            Assert.That(house.Pool, Is.Not.EqualTo(HomeParts.None));
            Assert.That(HouseSeenBy(koffi, koffi).Look, Is.EqualTo(0), "un studio n'a ni mur ni piscine");

            // Tant qu'elle est là, aucun nouveau venu ne se met à sa place.
            for (int i = 0; i < 12; i++)
            {
                Phone other = JoinStreet("Voisin" + (char)('a' + i));
                if (other.Player.Instance != instance || !instance.Houses.ContainsValue(other.Player)) continue;
                Assert.That(Plots.Of(street)[estate].Covers, Has.No.Member(other.Player.Plot));
            }
        }
    }
}
