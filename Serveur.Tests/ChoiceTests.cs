using System;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public sealed partial class ServerTests
    {
        Phone AtHomeIn(string commune, HousingType type)
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, commune, (int)type);
            return aya;
        }

        static Furniture First(World world, string id) => world.Furniture.First(item => item.Definition.Kind == id);

        [Test]
        public void Choice_EveryUsefulFurnitureSaysWhatItIsFor()
        {
            foreach (FurnitureDefinition definition in FurnitureCatalog.All)
            {
                if (definition.IsUsable) Assert.That(FurnitureUse.Of(definition), Is.Not.Empty, definition.Name);
                foreach (FurnitureUse use in FurnitureUse.Of(definition))
                {
                    Assert.That(use.Label, Is.Not.Empty);
                    Assert.That(use.Doing, Is.Not.Empty);
                    if (use.NeedOf(definition).HasValue) Assert.That(use.RateOf(definition), Is.GreaterThan(0f), definition.Name);
                }
            }
            Assert.That(FurnitureUse.Of(FurnitureCatalog.All.First(one => one.Kind == "toilet")).Select(use => use.Label), Is.EqualTo(new[] { "Faire pipi", "Faire caca" }));
        }

        [Test]
        public void Choice_EveryObjectOfTheHouseIsUseful_ExceptRugsAndTheGarden()
        {
            string[] idle = FurnitureCatalog.All.Where(one => !one.IsFlat && one.Id != Garden.FurnitureId && FurnitureUse.Of(one).Count == 0).Select(one => one.Name).ToArray();
            Assert.That(idle, Is.Empty);
            foreach (FurnitureDefinition one in FurnitureCatalog.All.Where(one => !one.IsUsable))
                foreach (FurnitureUse use in FurnitureUse.Of(one))
                {
                    // Imprimer ou peindre sert à l'œuvre, pas à un besoin ; son propre plat est déjà payé en cuisinant.
                    if (use.Craft != null || use.IsPlate) continue;
                    Assert.That(use.NeedOf(one), Is.Not.Null, one.Name);
                    Assert.That(use.Most, Is.GreaterThan(0f), $"{one.Name}, {use.Label} : un gain sans limite");
                    Assert.That(use.NeedOf(one) == NeedType.Hunger, Is.EqualTo(use.UsesProvision), "manger coûte une provision");
                }
        }

        [Test]
        public void Choice_TheDiningTableFeeds_AndTheAquariumAmuses()
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            World world = aya.World;
            Furniture table = Put("table");
            world.Player.Needs[NeedType.Hunger] = 30f;
            world.AddProvisions(2);
            int meals = world.Provisions;
            Use(table, 0, "Mange à table");
            Assert.That(world.Provisions, Is.EqualTo(meals - 1));
            Assert.That(world.Player.Needs[NeedType.Hunger], Is.GreaterThan(70f));

            Furniture plant = Put("plant");
            world.Player.Needs[NeedType.Fun] = 40f;
            Use(plant, 0, "Arrose les plantes");
            Assert.That(world.Player.Needs[NeedType.Fun], Is.GreaterThan(44f).And.LessThan(55f));
            Assert.That(world.Provisions, Is.EqualTo(meals - 1));

            Do(aya, ActionKind.UseFurniture, "", Protocol.Encode(plant.Origin));
            Wait(0.5);
            Assert.That(world.Player.State, Is.Not.EqualTo(SimState.Using), "un ancien jeu n'envoie pas de rang");

            Furniture Put(string id)
            {
                FurnitureDefinition definition = FurnitureCatalog.Get(id);
                foreach (Furniture one in world.Furniture)
                    if (one.Definition == definition) return one;
                world.Earn(definition.Price);
                for (int x = 0; x < 30; x++)
                    for (int y = 0; y < 30; y++)
                        if (world.WhyCannotPlace(definition, new Cell(x, y), 0) == null && world.TryBuy(definition, new Cell(x, y), 0)) return world.FurnitureAt(new Cell(x, y));
                throw new InvalidOperationException("pas de place pour " + id);
            }

            void Use(Furniture item, int rank, string doing)
            {
                Do(aya, ActionKind.UseFurniture, rank.ToString(), Protocol.Encode(item.Origin));
                for (int i = 0; i < 400 && world.Player.State != SimState.Using; i++) Wait(0.25);
                Assert.That(world.Player.ActivityLabel, Is.EqualTo(doing));
                for (int i = 0; i < 2000 && world.Player.State == SimState.Using; i++) Wait(0.25);
                Assert.That(world.Player.State, Is.Not.EqualTo(SimState.Using));
            }
        }

        [TestCase(0, "Fait pipi")]
        [TestCase(1, "Fait caca")]
        [TestCase(99, "Fait pipi")]
        public void Choice_ShowsWhatHeDoes_AndHowLongItTakes(int use, string doing)
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            World world = aya.World;
            world.Player.Needs[NeedType.Bladder] = 40f;
            Do(aya, ActionKind.UseFurniture, use.ToString(), Protocol.Encode(First(world, "toilet").Origin));
            for (int i = 0; i < 400 && world.Player.State != SimState.Using; i++) Wait(0.25);
            Assert.That(world.Player.ActivityLabel, Is.EqualTo(doing));

            SimPose pose = Read(new PacketWriter(ServerMessage.Sims).Add(world.Poses(Clock).First())).Skipped().Pose();
            Assert.That(pose.Since, Is.LessThanOrEqualTo(Clock));
            Assert.That(pose.Until, Is.GreaterThan(Clock));
            // La jauge finit quand il a fini, à une seconde près.
            while (world.Player.State == SimState.Using && Clock < pose.Until + 5000) Wait(0.25);
            Assert.That(Clock, Is.EqualTo(pose.Until).Within(1000));
        }

        [Test]
        public void Choice_LongerUseTakesLonger_AndNapIsShort()
        {
            Assert.That(Seconds("toilet", NeedType.Bladder, 1), Is.GreaterThan(Seconds("toilet", NeedType.Bladder, 0) * 1.5));
            Assert.That(Seconds("bed", NeedType.Energy, 1), Is.LessThan(Seconds("bed", NeedType.Energy, 0) / 2));

            double Seconds(string kind, NeedType need, int use)
            {
                Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
                aya.World.Player.Needs[need] = 20f;
                Furniture item = kind == "bed" ? aya.World.Furniture.First(one => one.Definition.Need == NeedType.Energy) : First(aya.World, kind);
                Do(aya, ActionKind.UseFurniture, use.ToString(), Protocol.Encode(item.Origin));
                for (int i = 0; i < 400 && aya.World.Player.State != SimState.Using; i++) Wait(0.25);
                SimPose pose = aya.World.Poses(Clock).First();
                return (pose.Until - pose.Since) / 1000.0;
            }
        }

        [Test]
        public void Move_ChangesPlaceForFree_AndUndoes()
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            World world = aya.World;
            Furniture item = First(world, "toilet");
            Assert.That(item.Included, "ceux de la maison bougent aussi");
            Cell from = item.Origin, to = Free(world, item);
            long money = world.Funds;
            int count = world.Furniture.Count;
            MoveTo(aya, from, to, item.Rotation);
            Furniture moved = world.FurnitureAt(to);
            Assert.That(moved?.Definition, Is.EqualTo(item.Definition));
            Assert.That(moved.Included, "il reste au propriétaire");
            Assert.That(world.Furniture, Has.Count.EqualTo(count));
            Assert.That(world.Funds, Is.EqualTo(money));
            Assert.That(world.UndoEdit());
            Assert.That(world.FurnitureAt(from)?.Definition, Is.EqualTo(item.Definition));
            Assert.That(world.Furniture, Has.Count.EqualTo(count));
        }

        [Test]
        public void Move_RefusesWallsOthersAndNothing()
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            World world = aya.World;
            Furniture item = First(world, "toilet"), other = First(world, "shower");
            string before = Places();
            MoveTo(aya, item.Origin, other.Origin, item.Rotation);
            MoveTo(aya, item.Origin, new Cell(500, 500), item.Rotation);
            MoveTo(aya, new Cell(500, 500), item.Origin, 0);
            Do(aya, ActionKind.MoveFurniture, "n'importe quoi", 5);
            Do(aya, ActionKind.MoveFurniture, Protocol.Encode(item.Origin).ToString(), -4);
            Assert.That(Places(), Is.EqualTo(before));

            string Places() => string.Join(" ", world.Furniture.Select(one => $"{one.Definition.Id} {one.Origin.X} {one.Origin.Y} {one.Rotation}").OrderBy(text => text));
        }

        void MoveTo(Phone phone, Cell from, Cell to, int rotation) =>
            Do(phone, ActionKind.MoveFurniture, Protocol.Encode(from).ToString(), Protocol.Encode(to, Protocol.TurnAndShade(rotation, 0)));

        static Cell Free(World world, Furniture item)
        {
            for (int x = 0; x < world.Grid.Width; x++)
                for (int y = 0; y < world.Grid.Height; y++)
                    if (new Cell(x, y) is Cell cell && cell != item.Origin && world.WhyCannotShift(item, cell, item.Rotation) == null) return cell;
            throw new InvalidOperationException("nulle part où le poser");
        }

        [Test]
        public void Choice_InsultingACitizen_NeverGoesWell()
        {
            Phone aya = JoinStreet("Aya");
            Citizen citizen = AtHome("yopougon");
            AtDoor(aya, citizen.Home.Door);
            Say(aya, citizen.Person.Id, Topic.Hello);
            Bond bond = aya.World.Neighbours.Find(citizen.Person.Id);
            bond.Grow(40f);
            float before = bond.Friendship;
            AtDoor(aya, citizen.Home.Door);
            Say(aya, citizen.Person.Id, Topic.Insult);
            Assert.That(bond.Friendship, Is.LessThan(before));
            Assert.That(aya.World.Neighbours.IsUpset(bond), "il attend des excuses");
        }

        [Test]
        public void Gift_GoesOnceToOneAccount()
        {
            const long wanted = 999_000_000_000_000_000L;
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            server.Gift = $"BABI-{aya.Player.Account.Code}:{wanted}";
            Wait(1);
            Assert.That(aya.World.Wave.Total, Is.EqualTo(0L), "pas encore de compte La Vague");
            aya.World.Wave.Open();
            koffi.World.Wave.Open();
            Wait(1);
            Assert.That(aya.World.Wave.Total, Is.EqualTo(wanted));
            Assert.That(koffi.World.Wave.Total, Is.LessThan(1_000_000L));
            Assert.That(Francs.Of(wanted), Does.StartWith("999"));
            Wait(1);
            Assert.That(aya.World.Wave.Total, Is.EqualTo(wanted), "une seule fois");

            // Gardé après un redémarrage, sans être versé de nouveau.
            server.SaveAll();
            GameServer next = NewServer();
            next.Gift = server.Gift;
            Phone back = Join("Aya", aya.Token, next);
            Assert.That(back.World.Wave.Total, Is.EqualTo(wanted));
            next.Tick();
            Assert.That(back.World.Wave.Total, Is.EqualTo(wanted));
        }

        [Test]
        public void Gift_ByName_GoesToTheOldestAccountOnly()
        {
            Phone mine = Join("Awa Koné"), later = null;
            Wait(5);
            later = Join("Awa Kone");
            server.SaveAll();
            server.Gift = "Awa Kone:5000000000";
            Assert.That(server.Gift, Is.EqualTo($"{mine.Player.Account.Code}:5000000000"));
            mine.World.Wave.Open();
            later.World.Wave.Open();
            Wait(1);
            Assert.That(mine.World.Wave.Total, Is.EqualTo(5000000000L));
            Assert.That(later.World.Wave.Total, Is.EqualTo(0L));
            // Le compte lié à Google passe avant un homonyme plus ancien.
            Phone linked = Join("Awa Kone");
            linked.Player.Account.GoogleId = "essai";
            server.SaveAll();
            server.Gift = "Awa Kone:5000000000";
            Assert.That(server.Gift, Is.EqualTo($"{linked.Player.Account.Code}:5000000000"));
            server.Gift = "Personne Ici:5000000000";
            Assert.That(server.Gift, Is.Empty);
        }

        [TestCase("")]
        [TestCase("BABI-XXXXXX")]
        [TestCase("XXXXXX:-5")]
        [TestCase("XXXXXX:beaucoup")]
        public void Gift_BadSettingGivesNothing(string setting)
        {
            server.Gift = setting;
            Assert.That(server.Gift, Is.Empty);
        }

        [Test]
        public void Route_OnFoot_ReachesPlacesAndExits()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap map = StreetMap.Of(commune.Id);
                Roads roads = Roads.Of(commune.Id);
                foreach (Core.Online.Spot spot in Spots.Of(commune.Id).Take(4))
                {
                    MapPoint goal = map.FreeNear(spot.Front);
                    MapPoint[] path = roads.Footpath(map.Spawn, goal, null);
                    Assert.That(StreetMap.Distance(path[0], map.Spawn), Is.LessThan(1f));
                    for (int i = 1; i < path.Length; i++) Assert.That(StreetMap.Distance(path[i - 1], path[i]), Is.LessThan(2f), $"{commune.Id}, {spot.Name}");
                    Assert.That(StreetMap.Distance(path[path.Length - 1], goal), Is.LessThan(2f), $"{commune.Id}, {spot.Name}");
                }
                foreach (RoadExit exit in roads.Exits)
                {
                    MapPoint[] path = roads.Footpath(map.Spawn, exit.Place, exit);
                    Assert.That(roads.ExitToward(path[path.Length - 1])?.To, Is.EqualTo(exit.To), commune.Id);
                }
            }
        }
    }

    static class PacketExtensions
    {
        /// <summary>Saute l'octet du message.</summary>
        public static PacketReader Skipped(this PacketReader reader)
        {
            reader.Byte();
            return reader;
        }
    }
}
