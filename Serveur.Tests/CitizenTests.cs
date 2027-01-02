using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public sealed partial class ServerTests
    {
        static Citizen AtHome(string street) => Core.Online.Citizens.Of(street).First(dwelling => dwelling.People.Count > 0).People[0];

        /// <summary>Pose le joueur devant cette porte, à midi.</summary>
        void AtDoor(Phone phone, MapPoint door)
        {
            WaitForHour(12f);
            phone.Player.Walk = Walk.Standing(door, new System.DateTimeOffset(now).ToUnixTimeMilliseconds());
        }

        void WaitForHour(float hour)
        {
            double current = new GameClock(SharedTime.At(now)).HourOfDay;
            Wait((hour - current + 24.0) % 24.0 * 60.0 / SharedTime.GameMinutesPerSecond);
            Wait(1);
        }

        void Say(Phone phone, string id, string topic) => Do(phone, ActionKind.SayToCitizen, id, Topic.IndexOf(Topic.Find(topic)));

        [Test]
        public void Citizen_EveryStreetHasPeopleHomesAndSigns()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                IReadOnlyList<Dwelling> homes = Core.Online.Citizens.Of(commune.Id);
                Assert.That(homes, Is.Not.Empty, commune.Name);
                Assert.That(homes.Any(home => home.IsForRent || home.IsForSale), commune.Name);
                Assert.That(homes.Where(home => !home.IsVacant).All(home => home.People.Count > 0), commune.Name);
                Assert.That(homes.All(home => !Mansions.IsMansion(home.Type)));
                foreach (Passer walk in Passers.Of(commune)) Assert.That(Core.Online.Citizens.Of(commune.Id, walk), Is.Not.Null, "chaque passant habite quelque part");
                foreach (Citizen citizen in homes.SelectMany(home => home.People)) Assert.That(Core.Online.Citizens.Person(citizen.Person.Id), Is.SameAs(citizen.Person));
            }
        }

        [Test]
        public void Citizen_EveryoneInTheStreet_CanBeTalkedTo()
        {
            var places = Abidjan.City.Communes.Select(commune => commune.Id).Concat(Abidjan.City.Areas.Select(area => area.Id)).ToList();
            int standing = 0;
            foreach (string place in places)
            {
                foreach (StreetProp prop in StreetMap.Of(place).Props.Where(prop => StreetModels.IsPerson(prop.Model)))
                {
                    Neighbour person = Core.Online.Citizens.Of(place, prop);
                    Citizen citizen = Core.Online.Citizens.Find(place, person.Id);
                    Assert.That(citizen, Is.Not.Null, $"{place}, {prop.Model} {prop.X} ; {prop.Y}");
                    Assert.That(person.IsWoman, Is.EqualTo(StreetModels.IsWoman(prop.Model)));
                    Assert.That(citizen.Post.Value.X, Is.EqualTo(prop.X).Within(0.01f), $"{place}, deux personnes du même nom");
                    // Le téléphone calcule parfois un cheveu à côté : c'est quand même la même personne.
                    foreach (float hair in new[] { -0.0001f, 0.0001f })
                        Assert.That(Core.Online.Citizens.SeedAt(place, new StreetProp { Model = prop.Model, X = prop.X + hair, Y = prop.Y - hair }), Is.EqualTo(citizen.Seed), $"{place}, {prop.X} ; {prop.Y}");
                    standing++;
                }
                foreach (Passer walk in Passers.Of(Abidjan.City.FindPlace(place))) Assert.That(Core.Online.Citizens.Of(place, walk), Is.Not.Null, place);
            }
            Assert.That(standing, Is.GreaterThan(200));
        }

        [Test]
        public void Citizen_StandingInTheStreet_Answers_ButOnlyNearby()
        {
            Phone aya = JoinStreet("Aya");
            StreetProp prop = StreetMap.Of("yopougon").Props.First(each => StreetModels.IsPerson(each.Model));
            string id = Core.Online.Citizens.Of("yopougon", prop).Id;
            StreetMap street = StreetMap.Of("yopougon");
            AtDoor(aya, new MapPoint(prop.X < street.Width / 2f ? street.Width - 2f : 2f, prop.Y));
            Say(aya, id, Topic.Hello);
            Assert.That(aya.Player.Account.World.Neighbours.Find(id), Is.Null, "trop loin");
            AtDoor(aya, street.FreeNear(new MapPoint(prop.X, prop.Y)));
            Say(aya, id, Topic.Hello);
            Assert.That(aya.Player.Account.World.Neighbours.Find(id).HasMet);
        }

        [Test]
        public void Citizen_BecomesFriend_ThenOpensTheDoor()
        {
            Phone aya = JoinStreet("Aya");
            Citizen citizen = AtHome("yopougon");
            string id = citizen.Person.Id;
            AtDoor(aya, citizen.Home.Door);
            World world = aya.Player.Account.World;
            Do(aya, ActionKind.VisitCitizen, id);
            Assert.That(aya.Player.Host, Is.Null, "pas encore ami");
            Say(aya, id, Topic.Hello);
            Bond bond = world.Neighbours.Find(id);
            Assert.That(bond.HasMet && bond.Friendship > 0f);
            Say(aya, id, Topic.Friends);
            Assert.That(bond.Level, Is.LessThan(BondLevel.Friend), "trop tôt");
            bond.Grow(100f);
            AtDoor(aya, citizen.Home.Door);
            Do(aya, ActionKind.VisitCitizen, id);
            Assert.That(aya.Player.Host?.Account.Id, Is.EqualTo(id));
            Assert.That(aya.Player.Host.Account.World.FindVisitor(aya.Id), Is.Not.Null);
            Assert.That(aya.Player.Host.Account.World.Furniture, Is.Not.Empty);
            Do(aya, ActionKind.GoOut);
            Assert.That(aya.Player.Host, Is.Null);
            Assert.That(StreetMap.Distance(aya.Player.Walk.End, citizen.Home.Door), Is.LessThan(1f), "on ressort devant la porte");
        }

        [Test]
        public void Citizen_SendsVisitorsHomeAtNight()
        {
            Phone aya = JoinStreet("Aya");
            Citizen citizen = AtHome("yopougon");
            AtDoor(aya, citizen.Home.Door);
            aya.Player.Account.World.Neighbours.Encounter(citizen.Person.Id).Grow(100f);
            Do(aya, ActionKind.VisitCitizen, citizen.Person.Id);
            Assert.That(aya.Player.Host, Is.Not.Null);
            WaitForHour(23.2f);
            Assert.That(aya.Player.Host, Is.Null);
            aya.Player.Walk = Walk.Standing(citizen.Home.Door, new System.DateTimeOffset(now).ToUnixTimeMilliseconds());
            Do(aya, ActionKind.VisitCitizen, citizen.Person.Id);
            Assert.That(aya.Player.Host, Is.Null, "la nuit, il dort");
        }

        [Test]
        public void Citizen_TooFarOrUnknown_IsRefused_AndSurvivesSaving()
        {
            Phone aya = JoinStreet("Aya");
            Citizen citizen = Core.Online.Citizens.Of("yopougon").SelectMany(home => home.People).First(each => each.Walk == null || each.Home != null);
            World world = aya.Player.Account.World;
            WaitForHour(3f);
            Say(aya, "hab-123", Topic.Hello);
            Say(aya, "hab-abc", Topic.Hello);
            Assert.That(world.Neighbours.Met, Is.Empty);
            world.Neighbours.Encounter(citizen.Person.Id).Grow(70f);
            World again = World.Load(Abidjan.City, world.Save(), 1);
            Assert.That(again.Neighbours.Find(citizen.Person.Id).Level, Is.GreaterThanOrEqualTo(BondLevel.Friend));
            Assert.That(world.Love.HeartOf(citizen.Person), Is.Zero, "jamais d'histoire d'amour");
        }

        [Test]
        public void Dwelling_IsRentedAndBoughtOnTheSpot()
        {
            Phone aya = JoinStreet("Aya");
            World world = aya.Player.Account.World;
            Commune yop = Abidjan.City.Find("yopougon");
            Dwelling rent = Core.Online.Citizens.Of("yopougon").First(home => home.IsForRent && !world.LivesIn(yop, home.Type)), sale = null;
            Do(aya, ActionKind.TakeDwelling, "yopougon", rent.Plot * 2);
            Assert.That(world.HomePlot, Is.EqualTo(-1), "trop loin");
            AtDoor(aya, rent.Door);
            world.Wave.ReceivePot(500000000, "Test");
            Do(aya, ActionKind.TakeDwelling, "yopougon", rent.Plot * 2);
            Assert.That(world.HomePlot, Is.EqualTo(rent.Plot));
            Assert.That(world.IsOwner, Is.False);
            Assert.That(aya.Player.Plot, Is.EqualTo(rent.Plot), "sa maison se montre à cette place");
            sale = Core.Online.Citizens.Of("yopougon").FirstOrDefault(home => home.IsForSale);
            Assert.That(sale, Is.Not.Null);
            AtDoor(aya, sale.Door);
            Do(aya, ActionKind.TakeDwelling, "yopougon", sale.Plot * 2 + 1);
            Assert.That(world.IsOwner);
            Assert.That(world.HomePlot, Is.EqualTo(sale.Plot));
            Assert.That(World.Load(Abidjan.City, world.Save(), 1).HomePlot, Is.EqualTo(sale.Plot));
            Do(aya, ActionKind.TakeDwelling, "yopougon", 99999);
            Assert.That(world.HomePlot, Is.EqualTo(sale.Plot));

            // Un autre veut la même : il l'a aussi.
            Phone koffi = JoinStreet("Koffi");
            koffi.World.Wave.ReceivePot(500000000, "Test");
            AtDoor(koffi, sale.Door);
            Do(koffi, ActionKind.TakeDwelling, "yopougon", sale.Plot * 2 + 1);
            Assert.That(koffi.World.IsOwner);
            Assert.That(koffi.World.HomePlot, Is.EqualTo(sale.Plot));
            Assert.That(world.HomePlot, Is.EqualTo(sale.Plot), "et celle d'Aya ne bouge pas");
            if (koffi.Player.Instance == aya.Player.Instance) Assert.That(koffi.Player.Plot, Is.Not.EqualTo(aya.Player.Plot), "dans la même rue, l'une à côté de l'autre");
        }
    }
}
