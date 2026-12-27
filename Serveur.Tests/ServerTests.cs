using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public partial class ServerTests
    {
        sealed class Phone : IConnection
        {
            public readonly List<byte[]> Packets = new List<byte[]>();
            public bool Closed;
            public Player Player;
            public string Token;
            public int Actions;

            public void Send(byte[] packet) => Packets.Add(packet);
            public void Close() => Closed = true;

            public string Id => Player.Account.Id;
            public World World => Player.Account.World;

            public List<PacketReader> All(ServerMessage type) => Packets.Where(p => p[0] == (byte)type).Select(p =>
            {
                var reader = new PacketReader(p, p.Length);
                reader.Byte();
                return reader;
            }).ToList();

            public List<string> Chats => All(ServerMessage.Chat).Select(p => { p.Text(); return p.Text(); }).ToList();
        }

        string folder;
        DateTime now;
        GameServer server;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            now = SharedTime.Epoch.AddDays(100);
            server = NewServer();
        }

        [TearDown]
        public void TearDown() => Directory.Delete(folder, true);

        District Yopougon => server.DistrictOf("yopougon");

        GameServer NewServer() => new GameServer(new FileStore(folder), ChatFilter.FromFile(
            Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now, new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false };

        static PacketReader Read(PacketWriter packet)
        {
            byte[] data = packet.ToArray();
            return new PacketReader(data, data.Length);
        }

        Phone Join(string name, string token = "", GameServer on = null)
        {
            var phone = new Phone();
            phone.Player = (on ?? server).Connect(phone, Read(new PacketWriter(ClientMessage.Hello).Add(Protocol.Version).Add(token)
                .Add(name).Add(new PlayerLook()).Add("gourmand")));
            if (phone.Player == null) return phone;
            PacketReader welcome = phone.All(ServerMessage.Welcome)[0];
            welcome.Text();
            welcome.Text();
            string issued = welcome.Text();
            phone.Token = issued.Length > 0 ? issued : token;
            phone.Actions = phone.Player.Account.LastAction;
            return phone;
        }

        /// <summary>Emménage à Yopougon si besoin, puis sort dans la rue.</summary>
        Phone JoinStreet(string name, string token = "", GameServer on = null)
        {
            Phone phone = Join(name, token, on);
            if (phone.Player == null) return phone;
            if (!phone.World.HasHome) Do(phone, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio, on: on);
            Do(phone, ActionKind.GoOut, on: on);
            return phone;
        }

        void Do(Phone phone, ActionKind kind, string text = "", int value = 0, int? number = null, GameServer on = null) =>
            (on ?? server).Receive(phone.Player, Read(new PacketWriter(ClientMessage.Action).Add(number ?? ++phone.Actions).Add((byte)kind).Add(text).Add(value)));

        void Befriend(Phone a, Phone b)
        {
            Do(a, ActionKind.AskFriend, b.Id);
            Do(b, ActionKind.AcceptFriend, a.Id);
        }

        void Wait(double seconds)
        {
            now = now.AddSeconds(seconds);
            server.Tick();
        }

        [Test]
        public void TwoPlayers_SeeEachOtherWalk()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Assert.That(aya.All(ServerMessage.PlayerHere), Has.Count.EqualTo(2));
            Assert.That(koffi.All(ServerMessage.PlayerHere), Has.Count.EqualTo(2));

            StreetPlace bar = StreetMap.Of("yopougon").Places[0];
            Go(aya, bar.Entrance.X, bar.Entrance.Y);
            PacketReader walk = koffi.All(ServerMessage.PlayerWalks).Single();
            Assert.That(walk.Text(), Is.EqualTo(aya.Id));
            Assert.That(StreetMap.Distance(walk.Walk().End, bar.Entrance), Is.LessThan(0.6f));
        }

        void Go(Phone phone, float x, float y) => server.Receive(phone.Player, Read(new PacketWriter(ClientMessage.Move).Add(x).Add(y)));

        [Test]
        public void Walk_IsLimitedInSpace_AndSpeed()
        {
            Phone aya = JoinStreet("Aya");
            Walk before = aya.Player.Walk;
            StreetMap street = StreetMap.Of("yopougon");
            StreetProp mall = street.Props.Single(prop => prop.Model == "centre_commercial");
            foreach ((float x, float y) in new[] { (-5f, 3f), (1000f, 3f), (float.NaN, 3f), (mall.X, mall.Y) }) Go(aya, x, y);
            Assert.That(aya.Player.Walk, Is.SameAs(before), "hors de la rue ou dans un bâtiment");

            Go(aya, street.Places[1].Entrance.X, street.Places[1].Entrance.Y);
            Assert.That(aya.Player.Walk, Is.Not.SameAs(before));
            now = now.AddSeconds(1);
            long time = new DateTimeOffset(now).ToUnixTimeMilliseconds();
            Assert.That(aya.Player.Walk.At(time, out MapPoint position, out _), Is.True);
            Assert.That(StreetMap.Distance(before.End, position), Is.LessThanOrEqualTo(Walk.MetersPerSecond + 0.01f));
        }

        static IEnumerable<string> CommuneIds => Abidjan.City.Communes.Select(commune => commune.Id);

        [TestCaseSource(nameof(CommuneIds))]
        public void Street_PathsAvoidObstacles(string communeId)
        {
            var random = new Random(3);
            StreetMap street = StreetMap.Of(communeId);
            int found = 0;
            for (int i = 0; i < 200; i++)
            {
                MapPoint a = street.FreeSpot(random.Next());
                var b = new MapPoint((float)random.NextDouble() * street.Width, (float)random.NextDouble() * street.Depth);
                if (!street.IsFree(b)) continue;
                MapPoint[] path = street.FindPath(a, b);
                if (path == null) continue;
                var walk = new Walk(path, 0);
                found++;
                for (long t = 0; walk.At(t, out MapPoint p, out _); t += 100) Assert.That(IsNearFree(street, p), $"{p.X} {p.Y}");
            }
            Assert.That(found, Is.GreaterThan(60));
        }

        /// <summary>Tolère de frôler un coin de quelques centimètres.</summary>
        static bool IsNearFree(StreetMap street, MapPoint p) => new[] { -0.05f, 0f, 0.05f }.Any(dx => new[] { -0.05f, 0f, 0.05f }.Any(
            dy => street.IsFree(new MapPoint(p.X + dx, p.Y + dy))));

        [TestCaseSource(nameof(CommuneIds))]
        public void Street_EveryPlaceIsReachable_FromEveryArrivalPoint(string communeId)
        {
            StreetMap street = StreetMap.Of(communeId);
            Assert.That(street.CommuneId, Is.EqualTo(communeId));
            Assert.That(street.Places, Has.Count.GreaterThanOrEqualTo(3));
            for (int seed = 0; seed < 20; seed++)
            {
                MapPoint start = street.FreeSpot(seed);
                Assert.That(street.IsFree(start), $"arrivée {start.X} {start.Y}");
                foreach (StreetPlace place in street.Places) Assert.That(street.FindPath(start, place.Entrance), Is.Not.Null, place.Name);
            }
            foreach (StreetProp pole in street.Props.Where(prop => prop.Model == "poteau_bois" || prop.Model == "lampadaire"))
                Assert.That(street.GroundAt(pole.X, pole.Y), Is.Not.EqualTo(Ground.Tarmac).And.Not.EqualTo(Ground.Water), $"{pole.Model} {pole.X} {pole.Y}");
        }

        [Test]
        public void Street_EachCommuneHasItsOwnPlan()
        {
            string[] plans = CommuneIds.Select(StreetMap.Of).Select(street => string.Join(";", street.Zones.Select(zone => $"{zone.Ground} {zone.MinX} {zone.MinY} {zone.MaxX} {zone.MaxY}"))).ToArray();
            Assert.That(plans, Is.Unique);
            Assert.That(CommuneIds.SelectMany(id => StreetMap.Of(id).Places.Select(place => id + place.Name)), Is.Unique);
        }

        [Test]
        public void Money_IsDecidedByTheServer_AndResentActionsCountOnce()
        {
            Phone aya = Join("Aya");
            int money = aya.World.Money;
            Do(aya, ActionKind.MoveHome, "cocody", (int)HousingType.Villa);
            Assert.That(aya.World.HasHome, Is.False, "villa trop chère");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Assert.That(aya.World.Money, Is.EqualTo(money - 5 * 40000), "on n'emménage pas deux fois au même endroit");

            money = aya.World.Money;
            Do(aya, ActionKind.BuyGas);
            Do(aya, ActionKind.BuyGas, number: aya.Actions);
            Assert.That(aya.World.Money, Is.EqualTo(money - World.GasPrice));

            Do(aya, ActionKind.MoveHome, "yopougon", 99);
            Do(aya, ActionKind.BuyFurniture, "tv", -1);
            Do(aya, ActionKind.EditHome, "1 0 -99 5 99 5 0");
            Do(aya, ActionKind.EditHome, "7 999 a");
            Do(aya, ActionKind.SellFurniture, "", int.MinValue);
            Do(aya, ActionKind.UseFurniture, "", -7);
            Do(aya, ActionKind.WalkHome, "", int.MaxValue);
            Do(aya, ActionKind.AnswerEvent, "", 3);
            Do(aya, ActionKind.StayWithFamily);
            Assert.That(aya.World.Commune.Id, Is.EqualTo("yopougon"));
            Assert.That(aya.World.Money, Is.EqualTo(money - World.GasPrice));
        }

        /// <summary>Rejoue sur une copie tout ce que le téléphone a reçu, comme le fait OnlineClient.</summary>
        static World Mirror(Phone phone)
        {
            var world = new World(Abidjan.City, "copie", 0);
            foreach (byte[] packet in phone.Packets)
            {
                var reader = new PacketReader(packet, packet.Length);
                switch ((ServerMessage)reader.Byte())
                {
                    case ServerMessage.Life: world.ShowLife(reader.Life()); break;
                    case ServerMessage.Home: world.ShowHome(reader.Home()); break;
                    case ServerMessage.Sims:
                        bool outside = reader.Byte() == 1;
                        world.ShowPoses(outside, reader.Poses());
                        break;
                }
            }
            return world;
        }

        [Test]
        public void Phone_ShowsTheSameHomeAsTheServer()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.TwoRooms);
            Do(aya, ActionKind.BuyFurniture, "radio", Protocol.Encode(new Cell(5, 6), 0));
            Do(aya, ActionKind.BuyFurniture, "plant", Protocol.Encode(new Cell(3, 3), 2));
            Do(aya, ActionKind.EditHome, "1 0 6 4 6 5 0");
            Do(aya, ActionKind.SellFurniture, "", Protocol.Encode(new Cell(3, 3)));
            Do(aya, ActionKind.UseFurniture, "", Protocol.Encode(new Cell(5, 6)));

            // On suit l'habitant pas à pas : sa position à l'écran doit être celle du serveur.
            bool danced = false;
            for (int i = 0; i < 400; i++)
            {
                Wait(0.25);
                World shown = Mirror(aya);
                shown.Player.Follow(new DateTimeOffset(now).ToUnixTimeMilliseconds());
                Assert.That(shown.Player.X, Is.EqualTo(aya.World.Player.X).Within(0.5f), $"X, pas {i}");
                Assert.That(shown.Player.Y, Is.EqualTo(aya.World.Player.Y).Within(0.5f), $"Y, pas {i}");
                Assert.That(shown.Player.ActivityLabel, Is.EqualTo(aya.World.Player.ActivityLabel));
                danced |= shown.Player.State == SimState.Using && shown.Player.Current.Furniture.Definition.Id == "radio";
            }
            Assert.That(danced);

            World copy = Mirror(aya);
            Assert.That(copy.Money, Is.EqualTo(aya.World.Money));
            Assert.That(copy.MonthlyCharges, Is.EqualTo(aya.World.MonthlyCharges));
            Assert.That(copy.Furniture.Select(f => f.Definition.Id + f.Origin), Is.EqualTo(aya.World.Furniture.Select(f => f.Definition.Id + f.Origin)));
            Assert.That(copy.Grid.Walls, Is.EquivalentTo(aya.World.Grid.Walls));
        }

        [Test]
        public void MovingOut_WorksWhereverTheSimStands()
        {
            Phone aya = Join("Aya");
            foreach (HousingType type in new[] { HousingType.Studio, HousingType.TwoRooms })
                for (int x = 0; x < HomeTemplate.LotWidth; x++)
                    for (int y = 0; y < HomeTemplate.LotHeight; y++)
                    {
                        var world = new World(Abidjan.City, "Aya", 1, start: new StartPoint { Money = 4000000 });
                        world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio);
                        SaveData data = world.Save();
                        (data.cellX, data.cellY) = (x, y);
                        world = World.Load(Abidjan.City, data, 1);
                        Assert.DoesNotThrow(() => world.MoveTo(Abidjan.City.Find("yopougon"), type), $"{x} {y}");
                    }
        }

        [Test]
        public void HomeAndStreet_AreSeparate()
        {
            Phone aya = JoinStreet("Aya"), koffi = Join("Koffi");
            Do(koffi, ActionKind.GoOut);
            Assert.That(koffi.Player.Instance, Is.Null, "pas de rue sans logement");
            Do(koffi, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Do(koffi, ActionKind.Say, "vous m'entendez ?");
            Assert.That(aya.Chats, Is.Empty);

            // Chaque commune a sa rue, mais on peut rejoindre un ami dans la sienne.
            Do(koffi, ActionKind.GoOut);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("abobo"));
            Befriend(aya, koffi);
            Do(koffi, ActionKind.JoinFriend, aya.Id);
            Assert.That(koffi.Player.Instance, Is.SameAs(aya.Player.Instance));

            // Dans la rue, l'habitant ne dort pas à la maison en même temps.
            Do(aya, ActionKind.UseFurniture, "", Protocol.Encode(new Cell(3, 6)));
            for (int i = 0; i < 200; i++)
            {
                Wait(0.5);
                Assert.That(aya.World.Player.State, Is.EqualTo(SimState.Idle).Or.EqualTo(SimState.Away));
            }
            Do(aya, ActionKind.GoHome);
            Assert.That(koffi.All(ServerMessage.PlayerGone), Has.Count.EqualTo(1));
            Assert.That(aya.World.Player.IsHome);
        }

        [Test]
        public void Google_RecoversTheAccount_AndClosesTheOldPhone()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Assert.That(server.LinkGoogle(aya.Id, "g1"), Is.Null);
            Assert.That(server.LinkGoogle(koffi.Id, "g1"), Is.Not.Null);
            Assert.That(server.Recover("inconnu"), Is.Null);

            string token = server.Recover("g1");
            Assert.That(aya.Closed);
            Assert.That(Join("", aya.Token).Closed, "l'ancien secret ne vaut plus rien");
            Phone back = Join("", token);
            Assert.That(back.Id, Is.EqualTo(aya.Id));
            Assert.That(Join("", token, NewServer()).Id, Is.EqualTo(aya.Id), "aussi après un redémarrage");
        }

        [Test]
        public void OfflineLife_ContinuesAndSurvivesARestart()
        {
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.TakeJob, "banque");
            int money = aya.World.Money;
            server.Disconnect(aya.Player, aya);
            Wait(60);
            Assert.That(Yopougon.Instances, Is.Empty);

            now = now.AddHours(14);
            GameServer restarted = NewServer();
            Phone back = JoinStreet("", aya.Token, restarted);
            Assert.That(back.Player.Account.Name, Is.EqualTo("Aya"));
            Assert.That(back.World.DaysWorked, Is.InRange(8, 11));
            Assert.That(back.World.Money, Is.GreaterThan(money + 200000), "deux salaires, moins deux mois de loyer");
            Assert.That(back.World.Clock.TotalMinutes, Is.EqualTo(SharedTime.At(now)).Within(0.01));
        }

        [Test]
        public void ShortDisconnection_KeepsThePlaceAndThePosition()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Player before = aya.Player;
            server.Disconnect(aya.Player, aya);
            Wait(20);
            Assert.That(koffi.All(ServerMessage.PlayerGone), Is.Empty);
            Phone back = JoinStreet("", aya.Token);
            Assert.That(back.Player, Is.SameAs(before));
            server.Disconnect(back.Player, aya);
            Assert.That(back.Player.IsConnected, "la vieille connexion ne coupe pas la nouvelle");

            server.Disconnect(back.Player, back);
            Wait(60);
            Assert.That(koffi.All(ServerMessage.PlayerGone), Has.Count.EqualTo(1));
        }

        [Test]
        public void Instances_HoldThirty_AndGatherFriends()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Befriend(aya, koffi);
            server.Disconnect(koffi.Player, koffi);
            Wait(60);
            for (int i = 0; i < 60; i++) JoinStreet("Voisin" + i);
            Assert.That(Yopougon.Instances, Has.Count.EqualTo(3));
            Assert.That(Yopougon.Instances.Max(i => i.Players.Count), Is.EqualTo(30));

            Phone back = JoinStreet("", koffi.Token);
            Assert.That(back.Player.Instance, Is.SameAs(aya.Player.Instance), "place gardée pour un ami");
        }

        [Test]
        public void Block_HidesBothWays()
        {
            Phone aya = JoinStreet("Aya"), lourd = JoinStreet("Lourd");
            Befriend(aya, lourd);
            Do(aya, ActionKind.Block, lourd.Id);
            Assert.That(aya.Player.Account.Friends, Is.Empty);
            Assert.That(lourd.Player.Account.Friends, Is.Empty);
            Assert.That(lourd.All(ServerMessage.PlayerGone), Has.Count.EqualTo(1));

            Do(lourd, ActionKind.Say, "réponds");
            Do(lourd, ActionKind.AskFriend, aya.Id);
            Assert.That(aya.Chats, Is.Empty);
            Assert.That(aya.Player.Account.FriendRequests, Is.Empty);
        }

        [Test]
        public void Chat_IsFiltered_Limited_AndReported()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Do(koffi, ActionKind.Say, "espèce de C0nnaaard, appelle le 07 08 09 10 11 ou va sur gagne-argent.com/x");
            Assert.That(aya.Chats[0], Is.EqualTo("espèce de •••, appelle le [numéro retiré] ou va sur [lien retiré]"));
            Do(koffi, ActionKind.Say, "le loyer est à 45 000 F, on se voit à 18h30 ?");
            Assert.That(aya.Chats[1], Is.EqualTo("le loyer est à 45 000 F, on se voit à 18h30 ?"));
            for (int i = 0; i < 10; i++) Do(koffi, ActionKind.Say, "spam");
            Assert.That(aya.Chats, Has.Count.EqualTo(5));
            Wait(11);
            Do(koffi, ActionKind.Say, "pardon");
            Assert.That(aya.Chats, Has.Count.EqualTo(6));

            Do(aya, ActionKind.Report, koffi.Id, 1);
            string report = File.ReadAllText(Path.Combine(folder, "signalements.jsonl"));
            Assert.That(report, Does.Contain("C0nnaaard").And.Contain(koffi.Id));
        }

        [Test]
        public void Chat_IsHeardOnlyNearby()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.Say, "On dit quoi ?");
            Assert.That(koffi.Chats, Has.Count.EqualTo(1), "côte à côte");

            StreetMap street = StreetMap.Of("yopougon");
            koffi.Player.Walk.At(0, out MapPoint start, out _);
            StreetPlace far = street.Places.OrderByDescending(place => StreetMap.Distance(place.Entrance, start)).First();
            Assert.That(StreetMap.Distance(far.Entrance, start), Is.GreaterThan(Protocol.HearingMeters));
            Go(koffi, far.Entrance.X, far.Entrance.Y);
            Wait(300);
            Do(aya, ActionKind.Say, "Tu m'entends ?");
            Assert.That(koffi.Chats, Has.Count.EqualTo(1), "trop loin");
        }

        [Test]
        public void Unblock_ShowsBothPlayersAgain()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.Block, koffi.Id);
            int seenByAya = aya.All(ServerMessage.PlayerHere).Count, seenByKoffi = koffi.All(ServerMessage.PlayerHere).Count;
            Do(aya, ActionKind.Unblock, koffi.Id);
            Assert.That(aya.All(ServerMessage.PlayerHere), Has.Count.EqualTo(seenByAya + 1));
            Assert.That(koffi.All(ServerMessage.PlayerHere), Has.Count.EqualTo(seenByKoffi + 1));
        }

        [TestCaseSource(nameof(CommuneIds))]
        public void Seats_FitInOneByte_AndCanBeReached(string communeId)
        {
            StreetMap street = StreetMap.Of(communeId);
            Assert.That(street.Seats.Count, Is.LessThan(RemotePlayer.NoSeat));
            foreach (StreetSeat seat in street.Seats)
                Assert.That(street.FindPath(street.Spawn, seat.Access), Is.Not.Null, $"{communeId}, table {seat.Table}");
        }

        /// <summary>Deux joueurs assis à la même table de Yopougon.</summary>
        (Phone, Phone) SitTogether()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            var seats = StreetMap.Of("yopougon").Seats;
            int first = 0;
            while (seats[first].Table != seats[first + 1].Table) first++;
            Do(aya, ActionKind.Sit, "", first);
            Do(koffi, ActionKind.Sit, "", first);
            Assert.That(koffi.Player.Seat, Is.EqualTo(RemotePlayer.NoSeat), "la chaise est prise");
            Do(koffi, ActionKind.Sit, "", first + 1);
            Wait(300);
            return (aya, koffi);
        }

        [Test]
        public void Maquis_ServesOnlySeatedPlayers_AndOnce()
        {
            Phone alone = JoinStreet("Mariam");
            int before = alone.World.Money;
            Do(alone, ActionKind.OrderDish, "garba");
            Assert.That(alone.World.Money, Is.EqualTo(before), "debout, on ne commande pas");

            (Phone aya, _) = SitTogether();
            int money = aya.World.Money;
            Do(aya, ActionKind.OrderDish, "garba");
            Do(aya, ActionKind.OrderDish, "garba", number: aya.Actions);
            Do(aya, ActionKind.OrderDish, "poulet");
            Assert.That(aya.World.Money, Is.EqualTo(money - 500), "ni action renvoyée, ni second plat pendant le premier");
            Assert.That(aya.Player.Dish, Is.Not.Zero);

            Do(aya, ActionKind.StandUp);
            Assert.That(aya.Player.Seat, Is.EqualTo(RemotePlayer.NoSeat));
            Assert.That(aya.Player.Dish, Is.Zero);
        }

        [Test]
        public void Maquis_TreatingTheTable_CostsOnlyTheHost()
        {
            (Phone aya, Phone koffi) = SitTogether();
            int host = aya.World.Money, guest = koffi.World.Money;
            Do(aya, ActionKind.TreatTable, "garba");
            Assert.That(aya.World.Money, Is.EqualTo(host), "on n'offre que des boissons");
            Do(aya, ActionKind.TreatTable, "bissap");
            Assert.That(aya.World.Money, Is.EqualTo(host - 500));
            Assert.That(koffi.World.Money, Is.EqualTo(guest));
            Assert.That(koffi.Player.Dish, Is.Not.Zero);
        }

        /// <summary>Travaille dans l'illégal jusqu'à être recherché, sans sortir de chez soi.</summary>
        void BecomeWanted(Phone phone)
        {
            Do(phone, ActionKind.TakeJob, "essence");
            for (int day = 0; day < 200 && phone.World.Law.Wanted == 0; day++)
            {
                // Une arrestation au travail peut tomber avant : on attend la sortie et on recommence.
                if (phone.World.Job == null) Do(phone, ActionKind.TakeJob, "essence");
                Wait(1800);
                Wait(1800);
            }
            Assert.That(phone.World.Law.Wanted, Is.GreaterThan(0));
        }

        [Test]
        public void Prison_TakesTheCash_ClosesTheStreet_AndEnds()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Do(aya, ActionKind.Surrender);
            Assert.That(aya.World.Law.IsJailed, Is.False, "on n'arrête que les joueurs recherchés");

            BecomeWanted(aya);
            Do(aya, ActionKind.Surrender);
            Assert.That(aya.World.Law.IsJailed);
            Assert.That(aya.World.Money, Is.Zero);
            Assert.That(aya.World.Job, Is.Null);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(StreetMap.PrisonId));

            Do(aya, ActionKind.GoHome);
            Assert.That(aya.Player.Instance, Is.Not.Null, "on ne sort pas en touchant Rentrer");
            Wait(3601);
            Assert.That(aya.World.Law.IsJailed, Is.False);
            Assert.That(aya.Player.Instance, Is.Null, "libre, et chez soi");
            Do(aya, ActionKind.TakeJob, Job.PoliceId);
            Assert.That(aya.World.Job, Is.Null, "casier judiciaire");
        }

        [Test]
        public void Police_CatchesAWantedPlayerWhoStandsStill()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            BecomeWanted(aya);
            Do(aya, ActionKind.GoOut);
            StreetMap street = StreetMap.Of("yopougon");
            aya.Player.Walk = Walk.Standing(street.Spawn, new DateTimeOffset(now).ToUnixTimeMilliseconds());
            for (int i = 0; i < 2400 && !aya.World.Law.IsJailed && aya.World.Law.Wanted > 0; i++) Wait(0.5);
            Assert.That(aya.World.Law.IsJailed || aya.World.Law.Wanted == 0);
            Assert.That(aya.All(ServerMessage.PlayerHere).Count, Is.GreaterThan(1), "les policiers sont visibles");
        }

        /// <summary>Un téléphone, une puce et, si l'on veut, de l'argent sur La Vague, sans passer par le comptoir.</summary>
        Phone Equip(Phone phone, string network = "mandarine", int deposit = 0)
        {
            Assert.That(phone.World.Phone.BuyHandset(Handset.Find("occasion")));
            Assert.That(phone.World.Phone.BuySim(Operator.Find(network)));
            if (deposit > 0) Assert.That(phone.World.Wave.Deposit(deposit));
            return phone;
        }

        [Test]
        public void Counters_AreInEveryCommune_AndCanBeReached()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap street = StreetMap.Of(commune.Id);
                IReadOnlyList<Kiosk> kiosks = Kiosk.Of(street);
                foreach (Operator seller in Operator.All) Assert.That(kiosks.Any(k => k.Operator == seller), $"{commune.Id} : agence {seller.Name}");
                Assert.That(kiosks.Any(k => k.IsWaveAgent), $"{commune.Id} : agent La Vague");
                foreach (Kiosk kiosk in kiosks) Assert.That(street.FindPath(street.Spawn, kiosk.Counter), Is.Not.Null, $"{commune.Id} : {kiosk.Name}");
            }
        }

        [Test]
        public void Handset_IsSoldOnlyAtTheCounter()
        {
            Phone aya = JoinStreet("Aya");
            StreetMap street = StreetMap.Of("yopougon");
            Kiosk agency = Kiosk.Of(street).First(k => k.Operator != null);
            void StandAt(MapPoint place) => aya.Player.Walk = Walk.Standing(place, new DateTimeOffset(now).ToUnixTimeMilliseconds());
            StandAt(new MapPoint(agency.Counter.X + 40f, agency.Counter.Y));
            int money = aya.World.Money;
            Do(aya, ActionKind.BuyHandset, "brique");
            Assert.That(aya.World.Phone.Handset, Is.Null);

            StandAt(agency.Counter);
            Do(aya, ActionKind.BuyHandset, "brique");
            Do(aya, ActionKind.BuyHandset, "brique", number: aya.Actions);
            Do(aya, ActionKind.BuySim, agency.Operator.Id);
            Assert.That(aya.World.Phone.HasSim);
            Assert.That(aya.World.Money, Is.EqualTo(money - Handset.Find("brique").Price - agency.Operator.SimPrice));
            Do(aya, ActionKind.Deposit, "", 10000);
            Assert.That(aya.World.Wave.Balance, Is.Zero, "le dépôt se fait chez l'agent La Vague");
        }

        [Test]
        public void Messages_ReachAnOfflineFriend_AndStopWithoutCredit()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Befriend(aya, koffi);
            Do(aya, ActionKind.SendText, $"{koffi.Id} On dit quoi ?");
            Assert.That(koffi.Player.Account.Talks, Is.Empty, "sans téléphone");
            Equip(aya);
            Do(aya, ActionKind.SendText, $"{koffi.Id} On dit quoi ?");
            Assert.That(koffi.Player.Account.Talks, Is.Empty, "l'ami n'a pas de puce");

            Equip(koffi, "atn");
            server.Disconnect(koffi.Player, koffi);
            Wait(3600);
            Do(aya, ActionKind.SendText, $"{koffi.Id} On dit quoi ?");
            Do(aya, ActionKind.SendText, $"{koffi.Id} Tu es où ?");
            Do(aya, ActionKind.SendText, $"{koffi.Id} Un de trop");
            Assert.That(aya.Player.Account.Talks[koffi.Id].Count, Is.EqualTo(2), "cinq unités gratuites, deux par message vers un autre réseau");
            koffi = Join("Koffi", koffi.Token);
            Assert.That(koffi.Player.Account.Unread[aya.Id], Is.EqualTo(2));
            Do(koffi, ActionKind.OpenTalk, aya.Id);
            Assert.That(koffi.Player.Account.Unread.ContainsKey(aya.Id), Is.False);
        }

        [Test]
        public void Money_MovesBetweenFriends_OnceAndWithoutLoss()
        {
            Phone aya = Equip(Join("Aya"), deposit: 100000), koffi = Equip(Join("Koffi"));
            Do(aya, ActionKind.SendMoney, koffi.Id, 10000);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(100000), "seulement entre amis");
            Befriend(aya, koffi);
            Do(aya, ActionKind.SendMoney, koffi.Id, 10000);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(100000), "compte trop récent");

            Wait(1800);
            Wait(1900);
            Do(aya, ActionKind.SendMoney, koffi.Id, 10000);
            Do(aya, ActionKind.SendMoney, koffi.Id, 10000);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(89900), "le second appui ne compte pas, et les frais sont d'un pour cent");
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(10000));
            Do(aya, ActionKind.SendMoney, koffi.Id, 89900);
            Do(aya, ActionKind.SendMoney, koffi.Id, -500);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(89900));

            Do(aya, ActionKind.CancelSend, "", aya.World.Wave.History[0].id);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(100000));
            Assert.That(koffi.World.Wave.Balance, Is.Zero);
        }

        [Test]
        public void Money_ReachesAnOfflineFriend()
        {
            Phone aya = Equip(Join("Aya"), deposit: 100000), koffi = Equip(Join("Koffi"));
            Befriend(aya, koffi);
            server.Disconnect(koffi.Player, koffi);
            Wait(1800);
            Wait(1900);
            Do(aya, ActionKind.SendMoney, koffi.Id, 10000);
            koffi = Join("Koffi", koffi.Token);
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(10000));
        }

        [Test]
        public void Calls_AreBilledByTheMinute_AndCutWithoutCredit()
        {
            Phone aya = Equip(Join("Aya")), koffi = Equip(Join("Koffi"));
            Befriend(aya, koffi);
            Do(aya, ActionKind.Call, koffi.Id);
            Assert.That(koffi.Player.Call, Is.Not.Null);
            Wait(26);
            Assert.That(aya.Player.Call, Is.Null, "personne n'a décroché");
            Assert.That(aya.World.Phone.FreeLeft(Usage.Call), Is.EqualTo(3), "rien n'est débité");

            Do(aya, ActionKind.Call, koffi.Id);
            Do(koffi, ActionKind.AnswerCall);
            Do(koffi, ActionKind.SayInCall, "Allô ?");
            Assert.That(aya.All(ServerMessage.CallText).Count, Is.EqualTo(1));
            for (int i = 0; i < 4; i++) Wait(61);
            Assert.That(aya.Player.Call, Is.Null, "trois minutes gratuites, puis l'appel est coupé");
            Assert.That(aya.World.Phone.FreeLeft(Usage.Call), Is.Zero);
        }

        // ---------------------------------------------------------------- La voix

        const string VoiceDomain = "essai.vivox.com", VoiceIssuer = "babisims-essai";

        void AddVoice() => server.Voice = new VoiceKeys { Server = "https://essai", Domain = VoiceDomain, Issuer = VoiceIssuer, Key = "secret" };

        /// <summary>Le salon annoncé à ce téléphone, et la portée de la voix.</summary>
        static (string Room, int Meters) RoomOf(Phone phone)
        {
            PacketReader packet = phone.All(ServerMessage.Voice).Last();
            for (int i = 0; i < 3; i++) packet.Text();
            return (packet.Text(), packet.Byte());
        }

        static string AddressOf(Phone phone) => $"sip:.{VoiceIssuer}.{phone.Id}.@{VoiceDomain}";

        /// <summary>Le laissez-passer reçu, vide si le serveur refuse.</summary>
        string PassOf(Phone phone, string text)
        {
            Do(phone, ActionKind.AskVoice, text, 7);
            PacketReader packet = phone.All(ServerMessage.VoicePass).Last();
            Assert.That(packet.Int(), Is.EqualTo(7));
            return packet.Text();
        }

        [Test]
        public void Voice_FollowsTheCall_ThenThePeopleAround()
        {
            AddVoice();
            Phone aya = Equip(JoinStreet("Aya")), koffi = Equip(JoinStreet("Koffi"));
            Befriend(aya, koffi);
            Wait(1);
            Assert.That(RoomOf(aya), Is.EqualTo(RoomOf(koffi)), "la même rue");
            Assert.That(RoomOf(aya).Meters, Is.EqualTo(Protocol.VoiceMeters));
            string street = RoomOf(aya).Room;

            Do(aya, ActionKind.Call, koffi.Id);
            Assert.That(RoomOf(aya).Room, Is.EqualTo(street), "ça sonne encore");
            Do(koffi, ActionKind.AnswerCall);
            Assert.That(RoomOf(aya).Room, Does.StartWith("appel-"));
            Assert.That(RoomOf(koffi), Is.EqualTo(RoomOf(aya)));
            Assert.That(RoomOf(aya).Meters, Is.Zero, "au téléphone, la distance ne compte pas");
            Do(aya, ActionKind.HangUp);
            Assert.That(RoomOf(koffi).Room, Is.EqualTo(street));

            Do(aya, ActionKind.GoHome);
            Wait(1);
            Assert.That(RoomOf(aya).Room, Is.Empty, "seule chez elle");
        }

        [Test]
        public void Voice_PassOpensOnlyItsOwnRoom()
        {
            AddVoice();
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Wait(1);
            string room = RoomOf(aya).Room, around = $"sip:confctl-d-{VoiceIssuer}.{room}!p-{Protocol.VoiceMeters}-1-1.000-2@{VoiceDomain}";
            Assert.That(PassOf(aya, $"login {AddressOf(aya)} "), Is.Not.Empty);
            Assert.That(PassOf(aya, $"login {AddressOf(koffi)} "), Is.Empty, "pas au nom d'un autre");
            string pass = PassOf(aya, $"join {AddressOf(aya)} {around}");
            Assert.That(pass, Is.Not.Empty);
            Assert.That(PassOf(aya, $"join {AddressOf(aya)} {around.Replace("!p-5-", "!p-90-")}"), Is.Empty, "pas de plus loin");
            Assert.That(PassOf(aya, $"join {AddressOf(aya)} {around.Replace(room, room + "2")}"), Is.Empty, "pas dans une autre rue");
            Assert.That(PassOf(aya, $"join {AddressOf(aya)} {around.Replace(room, "appel-1234")}"), Is.Empty, "pas dans l'appel d'un autre");
            Assert.That(PassOf(aya, $"kick {AddressOf(aya)} {around}"), Is.Empty);

            // La signature se vérifie avec la clé, que le téléphone n'a pas.
            string[] parts = pass.Split('.');
            Assert.That(parts[0], Is.EqualTo("e30"));
            byte[] expected = System.Security.Cryptography.HMACSHA256.HashData(System.Text.Encoding.UTF8.GetBytes("secret"), System.Text.Encoding.UTF8.GetBytes(parts[0] + "." + parts[1]));
            Assert.That(parts[2], Is.EqualTo(Convert.ToBase64String(expected).TrimEnd('=').Replace('+', '-').Replace('/', '_')));
        }

        [Test]
        public void Voice_StaysOffWithoutKeys()
        {
            Phone aya = JoinStreet("Aya");
            Wait(1);
            Do(aya, ActionKind.AskVoice, $"login {AddressOf(aya)} ", 1);
            Assert.That(aya.All(ServerMessage.Voice), Is.Empty);
            Assert.That(aya.All(ServerMessage.VoicePass), Is.Empty);
        }

        /// <summary>Aya chez elle, Koffi dans la rue, amis.</summary>
        (Phone Aya, Phone Koffi) Neighbours()
        {
            Phone aya = Join("Aya"), koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Befriend(aya, koffi);
            return (aya, koffi);
        }

        static string LastPlaceHost(Phone phone)
        {
            PacketReader place = phone.All(ServerMessage.Place).Last();
            place.Text();
            place.Text();
            place.Short();
            return place.Text();
        }

        static Facade HouseSeenBy(Phone phone, Phone owner) => phone.All(ServerMessage.Facade).Select(packet => packet.Facade()).LastOrDefault(house => house.Id == owner.Id);

        [Test]
        public void House_IsSeenFromTheStreet_WithoutItsInside()
        {
            (Phone aya, Phone koffi) = Neighbours();
            Phone awa = JoinStreet("Awa");
            Assert.That(HouseSeenBy(awa, aya), Is.Null, "elle n'est pas encore sortie");
            // Elle a reçu sa propre maison en arrivant.
            int own = awa.All(ServerMessage.Home).Count;
            Do(aya, ActionKind.GoOut);
            Wait(1);
            Facade house = HouseSeenBy(awa, aya);
            Assert.That(house, Is.Not.Null);
            Assert.That(house.Name, Is.EqualTo("Aya"));
            // Sa parcelle préférée, ou la suivante si un voisin l'a déjà prise.
            StreetMap street = StreetMap.Of("yopougon");
            int plot = Plots.FavoriteOf(street, aya.Id);
            while (aya.Player.Instance.Houses[plot] != aya.Player) plot = (plot + 1) % Plots.Of(street).Count;
            Assert.That(house.Plot, Is.EqualTo(plot));
            Assert.That(house.House.Floors.Count, Is.EqualTo(aya.World.Grid.Floors.Count));
            Assert.That(house.House.Walls.Count, Is.LessThan(aya.World.Grid.Walls.Count), "la cloison de la douche reste chez elle");
            Assert.That(awa.All(ServerMessage.Home).Count, Is.EqualTo(own), "l'intérieur reste chez elle");

            // La façade repeinte arrive chez les voisins, la chambre non, même quand elle est rentrée.
            Do(aya, ActionKind.GoHome);
            awa.Packets.Clear();
            Do(aya, ActionKind.EditHome, "6 5 4 4 4 4 0");
            Wait(1);
            Assert.That(awa.All(ServerMessage.Facade), Is.Empty);
            Do(aya, ActionKind.EditHome, "6 8 0 0 0 0 0");
            Wait(1);
            Assert.That(HouseSeenBy(awa, aya).House.Walls.All(wall => HouseSeenBy(awa, aya).House.LookOf(wall).PaintA + HouseSeenBy(awa, aya).House.LookOf(wall).PaintB == 8));

            // Bloquée, elle ne voit plus la maison ; celui qui arrive la voit.
            Do(aya, ActionKind.Block, awa.Id);
            Assert.That(awa.All(ServerMessage.Facade).Last().Facade().Id, Is.Empty);
            Phone yao = JoinStreet("Yao");
            Assert.That(HouseSeenBy(yao, aya), Is.Not.Null);

            // Un déménagement libère la parcelle.
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Wait(1);
            Assert.That(yao.All(ServerMessage.Facade).Last().Facade().Id, Is.Empty);
        }

        [Test]
        public void EveryCommune_HasPlotsYouCanWalkTo()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap street = StreetMap.Of(commune.Id);
                Assert.That(Plots.Of(street).Count, Is.GreaterThanOrEqualTo(8), commune.Name);
                foreach (Plot plot in Plots.Of(street))
                {
                    Assert.That(street.FindPath(street.Spawn, plot.Door), Is.Not.Null, commune.Name);
                    Assert.That(Plots.Of(street).Count(other => StreetMap.Distance(other.Door, plot.Door) < 1f), Is.EqualTo(1), commune.Name);
                }
            }
        }

        [Test]
        public void Tontine_PaysWithWave_EvenThoseWhoAreAway()
        {
            Phone[] members = { JoinStreet("Aya"), JoinStreet("Koffi"), JoinStreet("Mariam") };
            foreach (Phone member in members)
            {
                member.World.Phone.BuyHandset(Handset.All[0]);
                member.World.Phone.BuySim(Operator.All[0]);
                Assert.That(member.World.Wave.Deposit(200000));
            }
            Phone aya = members[0], koffi = members[1], mariam = members[2];
            Befriend(aya, koffi);
            Befriend(aya, mariam);
            Do(aya, ActionKind.CreateCircle, "", 12345);
            Assert.That(aya.Player.Account.Circle, Is.Null, "cotisation inconnue");
            Do(aya, ActionKind.CreateCircle, "", 25000);
            Do(aya, ActionKind.InviteToCircle, koffi.Id);
            Do(koffi, ActionKind.AnswerCircle, "", 1);
            Do(aya, ActionKind.LaunchCircle);
            Circle circle = aya.Player.Account.Circle;
            Assert.That(circle.IsRunning, Is.False, "à deux, on ne commence pas");
            Do(aya, ActionKind.InviteToCircle, mariam.Id);
            Do(mariam, ActionKind.AnswerCircle, "", 1);
            Do(aya, ActionKind.LaunchCircle);
            Assert.That(circle.IsRunning);
            Do(koffi, ActionKind.LeaveCircle);
            Assert.That(circle.Members, Has.Count.EqualTo(3), "on ne quitte plus une tontine lancée");

            Account away = mariam.Player.Account;
            server.Disconnect(mariam.Player, mariam);
            Account winner = members.Select(member => member.Player.Account).First(account => account.Id == circle.Winner.Id);
            Account[] payers = members.Select(member => member.Player.Account).Where(account => account != winner).ToArray();
            for (int minute = 0; minute < 8 * 60 && circle.RoundsDone == 0; minute++) Wait(60);
            Assert.That(circle.RoundsDone, Is.EqualTo(1));
            Assert.That(away.World, Is.Null, "hors ligne");
            List<WaveEntry> HistoryOf(Account account) => (account.World?.Save() ?? account.Life).wave.history;
            Assert.That(HistoryOf(winner).Exists(entry => entry.label == "Tontine, ton tour" && entry.amount == 50000));
            foreach (Account payer in payers) Assert.That(HistoryOf(payer).Exists(entry => entry.label == "Tontine" && entry.amount == -25000));
        }

        [Test]
        public void Desk_ServesCustomers_UntilTheAgentWalksAway()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            StreetMap street = StreetMap.Of("yopougon");
            Kiosk kiosk = Kiosk.Of(street).First(k => k.IsWaveAgent);
            foreach (Phone phone in new[] { aya, koffi })
            {
                phone.World.Phone.BuyHandset(Handset.All[0]);
                phone.World.Phone.BuySim(Operator.All[0]);
                phone.World.Wave.Verify();
                phone.Player.Walk = Walk.Standing(kiosk.Counter, 0);
                Do(phone, ActionKind.BuyDesk);
                Do(phone, ActionKind.Deposit, "", 100000);
            }
            Do(aya, ActionKind.SetDesk, "", 1);
            Assert.That(aya.Player.Desk, Is.SameAs(kiosk));
            Do(koffi, ActionKind.SetDesk, "", 1);
            Assert.That(koffi.Player.Desk, Is.Null, "un seul agent par guichet");

            Do(koffi, ActionKind.Deposit, "", 10000);
            Do(koffi, ActionKind.Deposit, "", 10000);
            Assert.That(aya.World.Wave.Desk.Earned, Is.EqualTo(100), "une commission par client et par jour");
            Wait(4);
            DeskCustomer first = aya.Player.Customer;
            Assert.That(first, Is.Not.Null);
            Do(aya, ActionKind.ServeCustomer, "", first.Amount);
            Assert.That(aya.Player.Customer, Is.Not.SameAs(first));

            aya.Player.Walk = Walk.Standing(street.Spawn, 0);
            Wait(1);
            Assert.That(aya.Player.Desk, Is.Null);
            Assert.That(aya.World.Wave.Desk.Earned, Is.Zero, "la commission est versée");
        }

        [Test]
        public void Cooking_RefusesAScoreGivenTooSoon()
        {
            Phone aya = JoinStreet("Aya");
            aya.World.AddProvisions(2);
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.StartCooking, "omelette");
            Assert.That(aya.World.Pastimes.Cooking, Is.Not.Null);
            Do(aya, ActionKind.FinishCooking, "", 100);
            int hurried = 40 * 20 / 100;
            Assert.That(aya.World.Pastimes.Cooking, Is.Null);
            Assert.That(aya.World.Skills.Progress(Skill.Cooking), Is.EqualTo(hurried / 100f).Within(0.001f), "note ramenée à zéro");
        }

        [Test]
        public void Repair_IsDoneAtHome_AndNeverInstantly()
        {
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.GoHome);
            Cell place = default;
            for (int x = 0; x < aya.World.Grid.Width; x++)
                for (int y = 0; y < aya.World.Grid.Height; y++)
                    if (aya.World.WhyCannotPlace(FurnitureCatalog.Get("fan"), new Cell(x, y), 0) == null) place = new Cell(x, y);
            Furniture fan = aya.World.Place(FurnitureCatalog.Get("fan"), place, 0);
            aya.World.Repairs.Break(fan);
            Do(aya, ActionKind.StartRepair, "", Protocol.Encode(fan.Origin));
            Assert.That(aya.World.Repairs.Open, Is.SameAs(fan));
            Do(aya, ActionKind.FinishRepair, "", 100);
            Assert.That(fan.IsBroken, "note rendue trop vite");
            Do(aya, ActionKind.CallTechnician, "", Protocol.Encode(fan.Origin));
            Assert.That(fan.IsBroken, Is.False);
        }

        [Test]
        public void Fishing_OnlyByTheWater()
        {
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.BuyRod);
            Do(aya, ActionKind.CastLine);
            Assert.That(aya.World.Pastimes.Hooked, Is.Null, "pas d'eau à Yopougon");
            Assert.That(Abidjan.City.Communes.Count(c => HasShore(StreetMap.Of(c.Id))), Is.GreaterThanOrEqualTo(5));
        }

        /// <summary>Un bord de l'eau où l'on peut se tenir à pied.</summary>
        static bool HasShore(StreetMap street)
        {
            for (int x = 1; x < street.Width; x += 2)
                for (int y = 1; y < street.Depth; y += 2)
                    if (street.IsFree(new MapPoint(x, y)) && Shore.IsNear(street, new MapPoint(x, y))) return true;
            return false;
        }

        [Test]
        public void EveryCommune_HasTablesAndPassers()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap street = StreetMap.Of(commune.Id);
                Assert.That(street.Seats, Is.Not.Empty, commune.Name);
                Assert.That(Passers.Of(commune).Count, Is.GreaterThanOrEqualTo(commune.Crowd - 2), commune.Name);
                foreach (Passer passer in Passers.Of(commune))
                    for (long now = 0; now < 120000; now += 250)
                    {
                        passer.At(now, out MapPoint here, out MapPoint direction);
                        passer.At(now + 250, out MapPoint next, out _);
                        Assert.That(street.IsFree(here), commune.Name);
                        Assert.That(street.GroundAt(here.X, here.Y), Is.Not.EqualTo(Ground.Tarmac), commune.Name);
                        Assert.That(StreetMap.Distance(here, next), Is.LessThan(0.5f), commune.Name);
                        Assert.That(Math.Abs(direction.X) + Math.Abs(direction.Y), Is.GreaterThan(0.9f), commune.Name);
                    }
            }
        }

        [Test]
        public void Visit_IsForFriendsOnly_AndHidesTheInsideFromStrangers()
        {
            (Phone aya, Phone koffi) = Neighbours();
            Phone awa = JoinStreet("Awa");
            awa.Packets.Clear();
            Do(awa, ActionKind.Visit, aya.Id);
            Wait(1);
            Assert.That(awa.Player.Host, Is.Null);
            Assert.That(aya.World.VisitorCount, Is.Zero);
            Assert.That(awa.All(ServerMessage.Home), Is.Empty, "l'intérieur ne part pas chez un inconnu");

            Do(koffi, ActionKind.Visit, aya.Id);
            Wait(1);
            Assert.That(koffi.Player.Host, Is.SameAs(aya.Player));
            Assert.That(koffi.Player.Instance, Is.Null);
            Assert.That(LastPlaceHost(koffi), Is.EqualTo(aya.Id));
            Assert.That(aya.World.FindVisitor(koffi.Id), Is.Not.Null);
            PacketReader home = koffi.All(ServerMessage.Home).Last();
            Assert.That(home.Home().communeId, Is.EqualTo("yopougon"));
        }

        [Test]
        public void Visitor_UsesFurniture_ButChangesNothing()
        {
            (Phone aya, Phone koffi) = Neighbours();
            Do(koffi, ActionKind.Visit, aya.Id);
            Do(koffi, ActionKind.WalkHome, "", Protocol.Encode(new Cell(5, 5)));
            Wait(0.5);
            Assert.That(aya.World.FindVisitor(koffi.Id).State, Is.EqualTo(SimState.Walking));

            var before = aya.World.Furniture.Select(item => item.Definition.Id + item.Origin).ToList();
            int money = aya.World.Money;
            Do(koffi, ActionKind.BuyFurniture, "radio", Protocol.Encode(new Cell(5, 6), 0));
            Do(koffi, ActionKind.SellFurniture, "", Protocol.Encode(new Cell(3, 6)));
            Do(koffi, ActionKind.EditHome, "1 0 6 4 6 5 0");
            Assert.That(aya.World.Furniture.Select(item => item.Definition.Id + item.Origin), Is.EqualTo(before));
            Assert.That(aya.World.Money, Is.EqualTo(money));

            // La douche se prête, elle ne se prend pas.
            Cell shower = aya.World.Furniture.First(item => item.Definition.Id == "shower").Origin;
            Do(koffi, ActionKind.CancelOrders);
            Do(koffi, ActionKind.UseFurniture, "", Protocol.Encode(shower));
            Wait(0.5);
            Assert.That(aya.World.FindVisitor(koffi.Id).Current, Is.Null);
            Do(aya, ActionKind.SetAccess, "", 3);
            Do(koffi, ActionKind.UseFurniture, "", Protocol.Encode(shower));
            Wait(0.5);
            Assert.That(aya.World.FindVisitor(koffi.Id).Current, Is.Not.Null);
        }

        [Test]
        public void Visit_EndsWhenTheFriendshipEnds()
        {
            (Phone aya, Phone koffi) = Neighbours();
            Do(koffi, ActionKind.Visit, aya.Id);
            Do(aya, ActionKind.RemoveFriend, koffi.Id);
            Assert.That(koffi.Player.Host, Is.Null);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("yopougon"), "il se retrouve devant la porte");
            Assert.That(aya.World.VisitorCount, Is.Zero);
            Assert.That(LastPlaceHost(koffi), Is.Empty);
        }

        [Test]
        public void Host_ClosesTheDoor_AndSeesFriendsOff()
        {
            (Phone aya, Phone koffi) = Neighbours();
            Do(aya, ActionKind.SetAccess, "", 0);
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.Null);
            Do(aya, ActionKind.SetAccess, "", 1);
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.Not.Null);
            Do(aya, ActionKind.SeeOff, koffi.Id);
            Assert.That(koffi.Player.Host, Is.Null);
            Assert.That(koffi.Player.Instance, Is.Not.Null);
        }

        [Test]
        public void Visit_EndsWhenTheHostLeavesTheGame_OrMoves()
        {
            (Phone aya, Phone koffi) = Neighbours();
            Do(koffi, ActionKind.Visit, aya.Id);
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Wait(1);
            Assert.That(koffi.Player.Host, Is.Null);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("yopougon"), "la rue de l'ancienne maison");

            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.Not.Null);
            server.Disconnect(aya.Player, aya);
            Wait(600);
            Assert.That(koffi.Player.Host, Is.Null);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("abobo"));
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.Null, "personne n'ouvre");
        }

        [Test]
        public void Visitor_TalksInside_AndGoesHome()
        {
            (Phone aya, Phone koffi) = Neighbours();
            Phone awa = JoinStreet("Awa");
            Do(koffi, ActionKind.Visit, aya.Id);
            Do(koffi, ActionKind.Say, "belle maison dis donc");
            PacketReader heard = aya.All(ServerMessage.HomeChat).Single();
            Assert.That(heard.Text(), Is.EqualTo("Koffi"));
            Assert.That(heard.Text(), Is.EqualTo("belle maison dis donc"));
            Assert.That(awa.Chats, Is.Empty);
            Assert.That(awa.All(ServerMessage.HomeChat), Is.Empty);

            // Les deux téléphones montrent les deux personnes, chacun à sa place.
            Wait(1);
            Assert.That(Mirror(aya).FindVisitor(koffi.Id), Is.Not.Null);

            Do(koffi, ActionKind.GoHome);
            Wait(1);
            Assert.That(aya.World.VisitorCount, Is.Zero);
            Assert.That(koffi.World.IsOutside, Is.False);
            Assert.That(koffi.World.Player.IsHome);
        }

        static int Offer(HousingType type, int detail) => (int)type + 4 * detail;

        [Test]
        public void Home_IsBoughtThroughThePhone_AndShownToTheOwner()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            aya.World.Earn(5000000);
            Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.TwoRooms, 1));
            Assert.That(aya.World.IsOwner, Is.False, "il faut un téléphone et une puce");

            aya.World.Phone.BuyHandset(Handset.All[1]);
            aya.World.Phone.BuySim(Operator.Find("atn"));
            Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.TwoRooms, 1));
            Assert.That(aya.World.IsOwner);
            Wait(1);
            World shown = Mirror(aya);
            Assert.That(shown.IsOwner);
            Assert.That(shown.HomeResale, Is.EqualTo(aya.World.HomeResale));
            Assert.That(shown.Furniture, Has.Count.EqualTo(aya.World.Furniture.Count));
        }

        [Test]
        public void Land_IsBuiltThroughThePhone_AndShownToTheOwner()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            aya.World.Earn(5000000);
            Do(aya, ActionKind.BuyLand, "abobo", (int)HousingType.Studio);
            Assert.That(aya.World.HasSite, Is.False, "il faut un téléphone et une puce");
            aya.World.Phone.BuyHandset(Handset.All[1]);
            aya.World.Phone.BuySim(Operator.Find("atn"));
            Do(aya, ActionKind.BuyLand, "abobo", (int)HousingType.Studio);
            Do(aya, ActionKind.Build);
            Assert.That(aya.World.IsBuilding);
            Wait(1);
            World shown = Mirror(aya);
            Assert.That(shown.SiteCommune.Id, Is.EqualTo("abobo"));
            Assert.That(shown.SiteStage, Is.EqualTo(BuildStage.Land));
            Assert.That(shown.IsBuilding);
            Do(aya, ActionKind.MoveIn);
            Assert.That(aya.World.IsOwner, Is.False, "la maison n'est pas finie");
        }

        [Test]
        public void Stay_EndsDuringTheAbsence_AndPutsVisitorsOutside()
        {
            (Phone aya, Phone koffi) = Neighbours();
            aya.World.Earn(2000000);
            aya.World.Phone.BuyHandset(Handset.All[1]);
            aya.World.Phone.BuySim(Operator.Find("atn"));
            int before = aya.World.Furniture.Count;
            Do(aya, ActionKind.BookStay, "cocody", Offer(HousingType.TwoRooms, 1));
            Assert.That(aya.World.IsStaying);
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.HostCommune.Id, Is.EqualTo("cocody"));

            // Une nuit dure une heure réelle. Aya quitte le jeu avant la fin.
            Do(aya, ActionKind.EndStay);
            Wait(1);
            Assert.That(koffi.Player.Host, Is.Null);
            Assert.That(aya.World.Commune.Id, Is.EqualTo("yopougon"));

            Do(aya, ActionKind.BookStay, "cocody", Offer(HousingType.Studio, 1));
            server.Disconnect(aya.Player, aya);
            Wait(600);
            now = now.AddHours(2);
            Phone back = Join("", aya.Token);
            Assert.That(back.World.IsStaying, Is.False);
            Assert.That(back.World.Commune.Id, Is.EqualTo("yopougon"));
            Assert.That(back.World.Furniture, Has.Count.EqualTo(before), "ses affaires sont là");
        }

        [Test]
        public void HonestPlayers_AreNeverSearchedNorArrested()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            int money = aya.World.Money;
            for (int i = 0; i < 600; i++) Wait(0.5);
            Do(koffi, ActionKind.Arrest, aya.Id);
            Do(koffi, ActionKind.CallPolice, aya.Id);
            Assert.That(aya.World.Money, Is.EqualTo(money));
            Assert.That(aya.World.Law.IsJailed, Is.False);
        }

        [Test]
        public void WrongTokenOrVersion_IsRefused()
        {
            Assert.That(JoinStreet("Aya", "faux").Closed);
            var old = new Phone();
            Assert.That(server.Connect(old, Read(new PacketWriter(ClientMessage.Hello).Add(0))), Is.Null);
            Assert.That(old.All(ServerMessage.Refused), Has.Count.EqualTo(1));
        }

        [Test]
        public void Bridges_LetPlayersWalkUnder()
        {
            foreach (string commune in new[] { "marcory", "treichville", "koumassi", "port-bouet", "adjame" })
            {
                StreetMap street = StreetMap.Of(commune);
                int crossed = 0;
                foreach (StreetProp prop in street.Props)
                {
                    if (prop.Deck == null || prop.Deck.IsSolid) continue;
                    var under = new MapPoint(prop.X, prop.Y);
                    bool isInside = prop.X > 2 && prop.Y > 2 && prop.X < street.Width - 2 && prop.Y < street.Depth - 2;
                    if (!isInside || StreetMap.IsSunken(street.GroundAt(prop.X, prop.Y))) continue;
                    if (street.GroundAt(prop.X, prop.Y) == Ground.Tarmac) Assert.That(prop.Deck.HasPier, Is.False, commune + " : pile sur la chaussée");
                    foreach ((float dx, float dy) in new[] { (0f, 0f), (5f, 0f), (-5f, 0f), (0f, 5f), (0f, -5f) })
                        if (street.FindPath(street.Spawn, new MapPoint(under.X + dx, under.Y + dy)) != null)
                        {
                            crossed++;
                            break;
                        }
                }
                Assert.That(crossed, Is.GreaterThan(0), commune);
            }
        }

        [Test]
        public void EveryPlace_IsReachable()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap street = StreetMap.Of(commune.Id);
                foreach (StreetPlace place in street.Places)
                    Assert.That(street.FindPath(street.Spawn, place.Entrance), Is.Not.Null, commune.Id + " : " + place.Name);
            }
        }

        // ---------------------------------------------------------------- Voitures

        [Test]
        public void SeizedOrReturnedCar_LeavesTheStreet()
        {
            Phone aya = JoinStreet("Aya");
            GetLicence(aya);
            aya.World.Earn(CarModel.Find("desire").RentPrice);
            Do(aya, ActionKind.RentCar, "desire");
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Not.Null);
            Do(aya, ActionKind.ReturnCar);
            Assert.That(aya.Player.OwnCar, Is.Null);
            Assert.That(aya.World.Garage.Car, Is.Null);
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Null, "plus rien à sortir");
        }

        /// <summary>Permis en poche et voiture achetée, garée dans la rue.</summary>
        void GetCar(Phone phone)
        {
            Garage garage = phone.World.Garage;
            phone.World.Earn(6000000);
            GetLicence(phone);
            Do(phone, ActionKind.BuyCar, "expresso", CarLoan.Encode(3, true, 0, 0));
            Assert.That(garage.Car, Is.Not.Null);
            Do(phone, ActionKind.TakeCar);
            Assert.That(phone.Player.OwnCar, Is.Not.Null);
        }

        void GetLicence(Phone phone)
        {
            Garage garage = phone.World.Garage;
            phone.World.Earn(Garage.ExamPrice);
            Do(phone, ActionKind.StartExam);
            while (garage.ExamStep > 0)
                Do(phone, ActionKind.AnswerExam, "", garage.ExamStep * 4 + Enumerable.Range(0, RoadQuestion.Choices).First(i => RoadQuestion.IsRight(i, garage.Shuffle)));
            Assert.That(garage.HasLicence);
        }

        void Board(Phone phone, Phone owner, bool drives)
        {
            Do(phone, ActionKind.Board, owner.Id, drives ? 1 : 0);
            for (int i = 0; i < 60 && phone.Player.Boarding != null; i++) Wait(1);
        }

        /// <summary>Conduit pendant une durée, comme le fait le téléphone : quatre pas par paquet.</summary>
        void DriveFor(Phone phone, float seconds, int pedals, ref int step)
        {
            // Une patrouille qui passe devant ferait freiner la voiture.
            phone.Player.Instance.Officers.Clear();
            for (float t = 0f; t < seconds; t += 0.2f)
            {
                var packet = new PacketWriter(ClientMessage.Drive).Add(step + 1).Add((byte)4);
                for (int i = 0; i < 4; i++) packet.Add((byte)(sbyte)pedals).Add((byte)0);
                step += 4;
                now = now.AddSeconds(0.2);
                server.Receive(phone.Player, Read(packet));
            }
        }

        [Test]
        public void Car_IsDrivenWithAFriendOnBoard()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi"), yao = JoinStreet("Yao");
            Befriend(aya, koffi);
            GetCar(aya);
            Car car = aya.Player.OwnCar;
            // Garée dans le sens de la rue : selon l'endroit où Aya sort, elle peut l'être en travers, face à un mur.
            car.State = Roads.Of("yopougon").ParkNear(new MapPoint(28.5f, 15.5f), car.Model);
            Board(yao, aya, false);
            Assert.That(yao.Player.Car, Is.Null, "seuls les amis montent");
            Board(koffi, aya, false);
            Board(aya, aya, true);
            Assert.That(car.Driver, Is.SameAs(aya.Player));
            Assert.That(koffi.Player.Car, Is.SameAs(car));

            yao.Player.Walk = Walk.Standing(StreetMap.Of("yopougon").Places[0].Entrance, 0);
            CarState before = car.State;
            float fuel = aya.World.Garage.Fuel;
            yao.Packets.Clear();
            int step = 0;
            DriveFor(aya, 2f, 100, ref step);
            Assert.That(StreetMap.Distance(before.Place, car.State.Place), Is.GreaterThan(1.5f));
            Assert.That(aya.World.Garage.Fuel, Is.LessThan(fuel));
            Assert.That(yao.All(ServerMessage.CarMoves), Is.Not.Empty, "les passants voient rouler la voiture");
            koffi.Player.Walk.At(new DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint seat, out _);
            Assert.That(StreetMap.Distance(seat, car.State.Place), Is.LessThan(0.1f), "le passager suit");

            Do(koffi, ActionKind.LeaveCar);
            Assert.That(koffi.Player.Car, Is.SameAs(car), "on ne descend pas en marche");
            DriveFor(aya, 3f, -100, ref step);
            DriveFor(aya, 2f, 0, ref step);
            Do(koffi, ActionKind.LeaveCar);
            Assert.That(koffi.Player.Car, Is.Null);
            Assert.That(StreetMap.Of("yopougon").IsFree(koffi.Player.Walk.End));
        }

        [Test]
        public void Car_IsNeverFasterThanTheClock()
        {
            Phone aya = JoinStreet("Aya");
            GetCar(aya);
            Board(aya, aya, true);
            CarState before = aya.Player.Car.State;
            for (int i = 0; i < 100; i++)
            {
                var packet = new PacketWriter(ClientMessage.Drive).Add(i * 4 + 1).Add((byte)4);
                for (int j = 0; j < 4; j++) packet.Add((byte)100).Add((byte)0);
                server.Receive(aya.Player, Read(packet));
            }
            // Vingt secondes de gestes reçues d'un coup : une seule est comptée.
            Assert.That(StreetMap.Distance(before.Place, aya.Player.Car.State.Place), Is.LessThan(4f));
        }

        [Test]
        public void Car_IsLentAndTakenBack()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Befriend(aya, koffi);
            GetCar(aya);
            Board(koffi, aya, true);
            Assert.That(koffi.Player.Car, Is.Null, "il faut le permis");
            GetLicence(koffi);
            Board(koffi, aya, true);
            Assert.That(koffi.Player.Car, Is.Null, "Aya ne prête pas le volant");
            Do(aya, ActionKind.LendCar, "", 1);
            Board(koffi, aya, true);
            Assert.That(koffi.Player.Car.Driver, Is.SameAs(koffi.Player));

            Do(aya, ActionKind.GoHome);
            Assert.That(aya.Player.OwnCar, Is.Not.Null, "l'ami continue sans elle");
            Do(aya, ActionKind.StoreCar);
            Assert.That(koffi.Player.Car, Is.Null);
            Assert.That(aya.Player.OwnCar, Is.Null);
            Assert.That(koffi.All(ServerMessage.CarGone), Is.Not.Empty);
        }

        [Test]
        public void Car_GoesToTheNextCommuneWithEveryoneOnBoard()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi"), yao = JoinStreet("Yao");
            Befriend(aya, koffi);
            GetCar(aya);
            Board(koffi, aya, false);
            Board(aya, aya, true);
            RoadExit exit = Roads.Of("yopougon").Exits.First(way => way.To == "attecoube");
            aya.Player.Car.State = new CarState { X = exit.Place.X - 3f, Y = exit.Place.Y, Heading = 90f, Speed = 8f };
            yao.Packets.Clear();
            int step = 0;
            DriveFor(aya, 1f, 100, ref step);

            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("attecoube"));
            Assert.That(koffi.Player.Instance, Is.SameAs(aya.Player.Instance));
            Assert.That(koffi.Player.Car, Is.SameAs(aya.Player.OwnCar));
            Assert.That(aya.Player.Instance.Cars, Has.Count.EqualTo(1));
            Assert.That(yao.All(ServerMessage.PlayerGone), Has.Count.EqualTo(2));
            Assert.That(yao.All(ServerMessage.CarGone), Has.Count.EqualTo(1));
            Do(koffi, ActionKind.GoHome);
            Assert.That(koffi.Player.Car, Is.Null);
        }

        [Test]
        public void Car_StopsForWalkers_AndWhenItsDriverIsCutOff()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            GetCar(aya);
            Board(aya, aya, true);
            Car car = aya.Player.Car;
            car.State = Roads.Of("yopougon").ParkNear(new MapPoint(20f, 14.5f));
            MapPoint ahead = CarState.Direction(car.State.Heading);
            koffi.Player.Walk = Walk.Standing(new MapPoint(car.State.X + ahead.X * 6f, car.State.Y + ahead.Y * 6f), 0);
            int step = 0;
            DriveFor(aya, 4f, 100, ref step);
            Assert.That(StreetMap.Distance(car.State.Place, koffi.Player.Walk.End), Is.GreaterThan(car.Garage.Car.HalfLength));

            koffi.Player.Walk = Walk.Standing(StreetMap.Of("yopougon").Spawn, 0);
            car.State.Speed = 5f;
            Wait(3);
            Assert.That(car.State.Speed, Is.Zero, "sans nouvelles du téléphone, la voiture s'arrête");
            server.Disconnect(aya.Player, aya);
            Wait(120);
            Assert.That(car.Instance.Cars, Is.Empty, "la voiture d'une absente rentre au garage");
        }

        // ---------------------------------------------------------------- UriGo, gbaka et taxi

        static RemoteTrip TripOf(Phone phone)
        {
            PacketReader reader = phone.All(ServerMessage.Trip).Last();
            reader.Byte();
            return reader.Trip();
        }

        static RemoteOffer OfferOf(Phone phone) => phone.All(ServerMessage.Offer).LastOrDefault()?.Offer();

        /// <summary>Laisse tourner le serveur, comme en vrai, jusqu'à ce que la condition soit vraie.</summary>
        void WaitFor(Func<bool> isTrue, double seconds, string what)
        {
            for (double passed = 0; !isTrue(); passed += 0.25)
            {
                Assert.That(passed, Is.LessThan(seconds), what);
                Wait(0.25);
            }
        }

        /// <summary>Un chauffeur en ligne, au volant de sa voiture.</summary>
        Phone JoinDriver(string name)
        {
            Phone driver = JoinStreet(name);
            GetCar(driver);
            Equip(driver);
            Board(driver, driver, true);
            Do(driver, ActionKind.SetWorking, "", 1);
            Assert.That(driver.Player.IsWorking);
            return driver;
        }

        /// <summary>Amène la voiture d'un joueur au bord de la route, à l'arrêt, sans conduire tout le chemin.</summary>
        void ParkAt(Phone driver, MapPoint place)
        {
            Car car = driver.Player.OwnCar;
            car.State = Roads.Of(car.District.Commune.Id).ParkNear(place);
            Wait(0.25);
        }

        /// <summary>Passe dans la commune voisine en roulant vraiment sur la route de sortie.</summary>
        /// <param name="isHeld">Un woro-woro s'arrête à la limite de sa commune.</param>
        void CrossTo(Phone driver, string to, ref int step, bool isHeld = false)
        {
            Car car = driver.Player.OwnCar;
            string from = car.District.Commune.Id;
            Roads roads = Roads.Of(from);
            // Sur le trajet, six mètres avant la sortie : au milieu de la chaussée, il y a parfois un obstacle.
            MapPoint[] path = roads.RouteOut(StreetMap.Of(from).Spawn, roads.ExitTo(to, car.State.Place));
            // Une cité est petite : son entrée est parfois à moins de six mètres de la sortie.
            int start = Math.Max(0, path.Length - Roads.BeyondExit - 7);
            var pilot = new Pilot(path);
            car.State = new CarState { X = path[start].X, Y = path[start].Y, Heading = Pilot.Heading(path[start], path[start + 1], 0f), Speed = 8f };
            driver.Player.Instance.Officers.Clear();
            for (int packets = 0; packets < 12 && car.District.Commune.Id == from; packets++)
            {
                byte wheel = (byte)pilot.Next(car.State, car.Model, roads, new DateTimeOffset(now).ToUnixTimeMilliseconds(), false).Wheel;
                var packet = new PacketWriter(ClientMessage.Drive).Add(step + 1).Add((byte)4);
                for (int i = 0; i < 4; i++) packet.Add((byte)100).Add(wheel);
                step += 4;
                now = now.AddSeconds(0.2);
                server.Receive(driver.Player, Read(packet));
            }
            Assert.That(car.District.Commune.Id, Is.EqualTo(isHeld ? from : to));
        }

        [Test]
        public void Ride_WithAGameDriver_FromTheOrderToTheTip()
        {
            Phone aya = Equip(JoinStreet("Aya"));
            Do(aya, ActionKind.OrderRide, "attecoube");
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Searching));
            WaitFor(() => TripOf(aya).Phase == TripPhase.Coming, 25, "le jeu envoie une voiture");
            RemoteTrip trip = TripOf(aya);
            Assert.That(trip.CarId, Does.StartWith(RemotePlayer.NpcPrefix));
            Do(aya, ActionKind.Board, trip.CarId);
            Assert.That(aya.Player.Boarding, Is.Null, "on attend qu'elle soit là");

            WaitFor(() => TripOf(aya).Phase == TripPhase.Waiting, 185, "la voiture arrive");
            int money = aya.World.Money;
            Do(aya, ActionKind.Board, trip.CarId);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Riding, 60, "Aya monte");
            Assert.That(TripOf(aya).CanSkip);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Rating, 240, "on arrive");
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("attecoube"));
            Assert.That(aya.Player.Car, Is.Null);
            Assert.That(aya.World.Money, Is.EqualTo(money - trip.Price));

            Do(aya, ActionKind.RateRide, "", 5 + 8 * Fares.Tips[1]);
            Assert.That(aya.World.Money, Is.EqualTo(money - trip.Price - Fares.Tips[1]));
            Assert.That(TripOf(aya), Is.Null);
        }

        [Test]
        public void Ride_CanBeSkipped_OrCancelledForFree()
        {
            Phone aya = Equip(JoinStreet("Aya"));
            int money = aya.World.Money;
            Do(aya, ActionKind.OrderRide, "attecoube");
            WaitFor(() => TripOf(aya).Phase == TripPhase.Coming, 25, "une voiture vient");
            Do(aya, ActionKind.CancelRide);
            Assert.That(TripOf(aya), Is.Null);
            Assert.That(aya.World.Money, Is.EqualTo(money));

            Do(aya, ActionKind.OrderRide, "cocody");
            WaitFor(() => TripOf(aya).Phase == TripPhase.Waiting, 210, "la voiture arrive");
            Do(aya, ActionKind.SkipRide);
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Waiting), "pas avant de monter");
            Do(aya, ActionKind.Board, TripOf(aya).CarId);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Riding, 60, "Aya monte");
            Do(aya, ActionKind.SkipRide);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("cocody"));
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Rating));
            Assert.That(aya.World.Money, Is.EqualTo(money - TripOf(aya).Price));
        }

        [Test]
        public void FastTravel_CostsTwoRides_AndArrivesAtOnce()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            int money = aya.World.Money, price = 2 * Fares.UriGo(Roads.Between("yopougon", "cocody").Count, aya.World.Clock.HourOfDay, false, Roads.Toll("yopougon", "cocody"));
            Do(aya, ActionKind.FastTravel, "cocody");
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("cocody"), "sans attendre, et sans téléphone");
            Assert.That(aya.World.Money, Is.EqualTo(money - price));
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("yopougon"));
            Assert.That(TripOf(aya), Is.Null);

            Do(aya, ActionKind.FastTravel, "yopougon");
            Assert.That(StreetMap.Distance(aya.Player.Walk.End, Doors.Of(StreetMap.Of("yopougon"), aya.Id)), Is.LessThan(1f), "devant chez elle");
        }

        [Test]
        public void FastTravel_IsRefused_WithoutMoney_OrWithThePoliceBehind()
        {
            Phone aya = JoinStreet("Aya");
            int money = aya.World.Money;
            Do(aya, ActionKind.FastTravel, "yopougon");
            Do(aya, ActionKind.FastTravel, "nulle-part");
            Do(aya, ActionKind.FastTravel, "cocody", 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"), "déjà là, inconnue, ou sans compte La Vague");
            Assert.That(aya.World.Money, Is.EqualTo(money));

            aya.Player.ChasedUntil = long.MaxValue;
            Do(aya, ActionKind.FastTravel, "cocody");
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"), "la police la suit");
            aya.Player.ChasedUntil = 0;
            Assert.That(aya.World.TrySpend(aya.World.Money - 100));
            Do(aya, ActionKind.FastTravel, "cocody");
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"), "pas assez d'argent");
        }

        [Test]
        public void Ride_BetweenPlayers_PaysLessWhenThePairRepeats()
        {
            Phone koffi = JoinDriver("Koffi"), aya = Equip(JoinStreet("Aya"));
            string[] ends = { "attecoube", "yopougon" };
            int step = 0;
            for (int turn = 0; turn < 2; turn++)
            {
                Do(aya, ActionKind.OrderRide, ends[turn]);
                RemoteOffer offer = OfferOf(koffi);
                Assert.That(offer, Is.Not.Null, "le joueur proche passe avant le jeu");
                Do(koffi, ActionKind.AcceptRide, "", offer.Id);
                Assert.That(TripOf(aya).PartnerName, Is.EqualTo("Koffi"));
                ParkAt(koffi, TripOf(koffi).Target);
                Do(aya, ActionKind.Board, koffi.Id);
                WaitFor(() => TripOf(aya).Phase == TripPhase.Riding, 60, "Aya monte");
                Assert.That(TripOf(aya).CanSkip, Is.False, "avec un joueur, on fait vraiment le trajet");
                int before = koffi.World.Money, paid = aya.World.Money;
                CrossTo(koffi, ends[turn], ref step);
                Assert.That(koffi.World.Money, Is.EqualTo(before), "rien avant l'arrivée");
                ParkAt(koffi, TripOf(koffi).Target);
                Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Rating));
                Assert.That(aya.World.Money, Is.EqualTo(paid - offer.Price));
                Assert.That(koffi.World.Money, Is.EqualTo(before + (offer.Gain >> turn)));
                Do(aya, ActionKind.RateRide, "", 4);
            }
            Assert.That(koffi.World.Garage.Rides, Is.EqualTo(2));
            Assert.That(koffi.World.Garage.Rating, Is.LessThan(5f));
        }

        [Test]
        public void Ride_GoesOnWithAnotherDriver_WhenTheFirstIsCutOff()
        {
            Phone koffi = JoinDriver("Koffi"), aya = Equip(JoinStreet("Aya"));
            Do(aya, ActionKind.OrderRide, "attecoube");
            Do(koffi, ActionKind.AcceptRide, "", OfferOf(koffi).Id);
            ParkAt(koffi, TripOf(koffi).Target);
            Do(aya, ActionKind.Board, koffi.Id);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Riding, 60, "Aya monte");
            int hers = aya.World.Money, his = koffi.World.Money;
            server.Disconnect(koffi.Player, koffi);
            WaitFor(() => TripOf(aya).CarId.StartsWith(RemotePlayer.NpcPrefix), 15, "une autre voiture prend le relais");
            Assert.That(aya.Player.Car, Is.Null);
            Assert.That(aya.World.Money, Is.EqualTo(hers), "elle ne paie pas la course perdue");
            Assert.That(koffi.World.Money, Is.EqualTo(his));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Ride_IsPaidInFull_WhenTheClientLeavesEarly(bool stepsOut)
        {
            Phone koffi = JoinDriver("Koffi"), aya = Equip(JoinStreet("Aya"));
            Do(aya, ActionKind.OrderRide, "attecoube");
            RemoteOffer offer = OfferOf(koffi);
            Do(koffi, ActionKind.AcceptRide, "", offer.Id);
            ParkAt(koffi, TripOf(koffi).Target);
            Do(aya, ActionKind.Board, koffi.Id);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Riding, 60, "Aya monte");
            int hers = aya.World.Money, his = koffi.World.Money;
            World world = aya.World;
            if (stepsOut) Do(aya, ActionKind.LeaveCar);
            else server.Disconnect(aya.Player, aya);
            WaitFor(() => koffi.World.Money > his, 15, "la course est payée quand même");
            Assert.That(world.Money, Is.EqualTo(hers - offer.Price));
            Assert.That(koffi.World.Money, Is.EqualTo(his + offer.Gain));
            Assert.That(TripOf(koffi), Is.Null, "le chauffeur est libre");
        }

        [Test]
        public void Ride_IsNeverOfferedToSomeoneBlocked()
        {
            Phone koffi = JoinDriver("Koffi"), aya = Equip(JoinStreet("Aya"));
            Do(aya, ActionKind.Block, koffi.Id);
            Do(aya, ActionKind.OrderRide, "attecoube");
            Assert.That(OfferOf(koffi), Is.Null);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Coming, 5, "le jeu prend le relais tout de suite");
        }

        [Test]
        public void Driver_ReceivesClientsFromTheGame()
        {
            Phone koffi = JoinDriver("Koffi");
            WaitFor(() => OfferOf(koffi) != null, 12, "un client appelle");
            RemoteOffer offer = OfferOf(koffi);
            Do(koffi, ActionKind.AcceptRide, "", offer.Id);
            Assert.That(TripOf(koffi).IsDriver);
            Assert.That(koffi.Player.Instance.Npcs, Has.Count.EqualTo(1), "le client attend au bord de la route");
            ParkAt(koffi, TripOf(koffi).Target);
            WaitFor(() => TripOf(koffi).Phase == TripPhase.Riding, 3, "le client monte");
            int before = koffi.World.Money + koffi.World.Wave.Balance, step = 0;
            foreach (string next in Roads.Between("yopougon", offer.To)) CrossTo(koffi, next, ref step);
            Assert.That(koffi.Player.Instance.Npcs, Has.Count.EqualTo(1), "le client suit d'une commune à l'autre");
            ParkAt(koffi, TripOf(koffi).Target);
            Assert.That(TripOf(koffi), Is.Null);
            // Le jeu tire la destination : par le pont, le chauffeur avance le péage, compris dans le prix du client.
            Assert.That(koffi.World.Money + koffi.World.Wave.Balance, Is.GreaterThanOrEqualTo(before + offer.Gain - Roads.Toll("yopougon", offer.To)));
            Assert.That(koffi.Player.Instance.Npcs, Is.Empty);
            Assert.That(koffi.World.Garage.Rides, Is.EqualTo(1));
        }

        /// <summary>Un livreur en ligne, sur une moto louée.</summary>
        Phone JoinCourier(string name)
        {
            Phone courier = JoinStreet(name);
            courier.World.Earn(50000);
            GetLicence(courier);
            Do(courier, ActionKind.RentCar, "cryptonne");
            Assert.That(courier.World.Garage.Car.IsMoto);
            Do(courier, ActionKind.TakeCar);
            Equip(courier);
            Board(courier, courier, true);
            Do(courier, ActionKind.SetWorking, "", 1);
            Assert.That(courier.Player.IsWorking);
            return courier;
        }

        static string MealAt(Kitchen kitchen) => $"{kitchen.Id}|{Kitchen.Write(kitchen.Menu.Take(2))}";

        [TestCase(true)]
        [TestCase(false)]
        public void Meal_IsBroughtByAGameCourier(bool isHome)
        {
            Phone aya = Equip(JoinStreet("Aya"));
            if (isHome) Do(aya, ActionKind.GoHome);
            Assert.That(aya.Player.Instance == null, Is.EqualTo(isHome));
            Kitchen kitchen = Kitchen.Of("yopougon")[0];
            Do(aya, ActionKind.OrderMeal, MealAt(kitchen));
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Searching));
            Assert.That(TripOf(aya).IsDelivery);
            // Le livreur se remet en selle juste après.
            WaitFor(() => TripOf(aya).Phase == TripPhase.Riding && (isHome || TripOf(aya).CarId.Length > 0), 40, "le plat part du maquis");
            RemoteTrip trip = TripOf(aya);
            Assert.That(trip.Kitchen, Is.EqualTo(kitchen.Name));
            Assert.That(trip.Food, Is.EqualTo(Kitchen.PriceOf(kitchen.Menu.Take(2))));
            Assert.That(trip.CarId.Length > 0, Is.Not.EqualTo(isHome), "de chez soi, on suit seulement le plan");
            int spent = 0;
            WaitFor(() =>
            {
                if (TripOf(aya).Phase == TripPhase.Rating) return true;
                spent = aya.World.Money;
                return false;
            }, 280, "le plat arrive");
            Assert.That(aya.World.Money, Is.EqualTo(spent - trip.Total));
            Do(aya, ActionKind.RateRide, "", 5);
            Assert.That(TripOf(aya), Is.Null);
        }

        [Test]
        public void Meal_NeedsARealOrder_AndCanBeCancelled()
        {
            Phone aya = JoinStreet("Aya");
            Kitchen kitchen = Kitchen.Of("yopougon")[0];
            Do(aya, ActionKind.OrderMeal, MealAt(kitchen));
            Assert.That(aya.All(ServerMessage.Trip).Count == 0 || TripOf(aya) == null, "il faut un téléphone");
            Equip(aya);
            foreach (string bad in new[] { "", "|", kitchen.Id, kitchen.Id + "|", kitchen.Id + "|villa", kitchen.Id + "|garba,garba,garba,garba", "nulle part|garba" })
            {
                Do(aya, ActionKind.OrderMeal, bad);
                Assert.That(aya.All(ServerMessage.Trip).Count == 0 || TripOf(aya) == null, bad);
            }
            int money = aya.World.Money;
            Do(aya, ActionKind.OrderMeal, MealAt(kitchen));
            WaitFor(() => TripOf(aya).Phase == TripPhase.Coming, 25, "un livreur du jeu");
            Do(aya, ActionKind.CancelRide);
            Assert.That(TripOf(aya), Is.Null);
            Assert.That(aya.World.Money, Is.EqualTo(money));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Meal_BetweenPlayers_PaysTheCourier_LessWhenLate(bool isLate)
        {
            Phone koffi = JoinCourier("Koffi"), aya = Equip(JoinStreet("Aya"));
            Do(aya, ActionKind.GoHome);
            Kitchen kitchen = Kitchen.Of("yopougon")[0];
            Do(aya, ActionKind.OrderMeal, MealAt(kitchen));
            RemoteOffer offer = OfferOf(koffi);
            Assert.That(offer, Is.Not.Null, "le joueur proche passe avant le jeu");
            Assert.That(offer.Kitchen, Is.EqualTo(kitchen.Name));
            Do(koffi, ActionKind.AcceptRide, "", offer.Id);
            Assert.That(TripOf(aya).PartnerName, Is.EqualTo("Koffi"));

            // On écarte d'abord la moto : la commande se prend au maquis, pas de loin.
            ParkAt(koffi, TripOf(koffi).Target);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Riding, 3, "commande prise");
            // Loin de la porte d'Aya, qui peut être juste à côté du maquis : sinon il livre pendant l'attente.
            Roads roads = Roads.Of("yopougon");
            MapPoint door = TripOf(koffi).Target;
            koffi.Player.OwnCar.State = roads.ParkNear(roads.Exits.OrderBy(exit => StreetMap.Distance(exit.Place, door)).Last().Place);
            if (isLate) Wait(100);
            int paid = koffi.World.Money;
            ParkAt(koffi, TripOf(koffi).Target);
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Rating), "livré à la porte");
            Assert.That(koffi.World.Money, Is.EqualTo(paid + (isLate ? Fares.Late(offer.Gain) : offer.Gain)));
            Assert.That(koffi.World.Garage.Deliveries, Is.EqualTo(1));
            Assert.That(koffi.World.Garage.Rides, Is.Zero);
            Assert.That(koffi.Player.Host, Is.Null, "il n'entre pas");
        }

        [Test]
        public void Meal_GoesOnlyToCouriers_AndNeverToSomeoneBlocked()
        {
            Phone driver = JoinDriver("Moussa"), koffi = JoinCourier("Koffi"), aya = Equip(JoinStreet("Aya"));
            Do(aya, ActionKind.Block, koffi.Id);
            Do(aya, ActionKind.OrderMeal, MealAt(Kitchen.Of("yopougon")[0]));
            Assert.That(OfferOf(driver), Is.Null, "en voiture, on fait des courses");
            Assert.That(OfferOf(koffi), Is.Null);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Coming, 5, "le jeu prend le relais tout de suite");
        }

        [Test]
        public void Courier_ReceivesOrdersFromTheGame()
        {
            Phone koffi = JoinCourier("Koffi");
            WaitFor(() => OfferOf(koffi) != null, 12, "quelqu'un a faim");
            RemoteOffer offer = OfferOf(koffi);
            Assert.That(offer.Service, Is.EqualTo(Service.UriDeliver));
            Do(koffi, ActionKind.AcceptRide, "", offer.Id);
            ParkAt(koffi, TripOf(koffi).Target);
            WaitFor(() => TripOf(koffi).Phase == TripPhase.Riding, 3, "commande prise");
            int before = koffi.World.Money + koffi.World.Wave.Balance;
            ParkAt(koffi, TripOf(koffi).Target);
            Assert.That(TripOf(koffi), Is.Null);
            Assert.That(koffi.World.Money + koffi.World.Wave.Balance, Is.GreaterThanOrEqualTo(before + offer.Gain));
            Assert.That(koffi.World.Garage.Deliveries, Is.EqualTo(1));
        }

        [Test]
        public void Gbaka_NeedsNoPhone_AndLosesThePolice()
        {
            Phone aya = JoinStreet("Aya");
            int money = aya.World.Money;
            Do(aya, ActionKind.OrderRide, "attecoube");
            Assert.That(aya.All(ServerMessage.Trip).Count == 0 || TripOf(aya) == null, "UriGo demande un téléphone");
            // Pas de patrouille dans cette rue : un policier tout près empêcherait le départ.
            aya.Player.Instance.Officers.Clear();
            aya.Player.Instance.NextPolice = long.MaxValue;
            aya.Player.ChasedUntil = new DateTimeOffset(now).ToUnixTimeMilliseconds() + 60000;
            Do(aya, ActionKind.TakeTransport, "attecoube", (int)Service.Taxi);
            Wait(5);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"), "le taxi ne s'arrête pas");

            Do(aya, ActionKind.TakeTransport, "attecoube", (int)Service.Gbaka);
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Queue));
            Wait(Fares.Wait(Service.Gbaka) + 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("attecoube"));
            Assert.That(aya.Player.ChasedUntil, Is.Zero);
            Assert.That(aya.World.Money, Is.EqualTo(money - Fares.Street(Service.Gbaka, 1)));
        }

        /// <summary>Quelqu'un reste planté au milieu de la route : les voitures finissent par s'effacer, d'autres arrivent.</summary>
        [Test]
        public void Traffic_KeepsFlowing_WhenAPlayerStandsInTheRoad()
        {
            Phone aya = JoinStreet("Aya");
            server.HasTraffic = true;
            Instance street = aya.Player.Instance;
            var seen = new HashSet<string>();
            for (int i = 0; i < 1500; i++)
            {
                // Sur la voie vers l'ouest de la grande rue.
                aya.Player.Walk = Walk.Standing(new MapPoint(30f, 16f), new DateTimeOffset(now).ToUnixTimeMilliseconds());
                Wait(0.2);
                foreach (Car car in street.Cars) seen.Add(car.Id);
            }
            Assert.That(seen, Has.Count.GreaterThan(5));
        }

        /// <summary>Une rue ne se vide jamais, mais personne ne monte dans un taxi qui passe.</summary>
        [Test]
        public void Traffic_CrossesTheStreet()
        {
            Phone aya = JoinStreet("Aya");
            server.HasTraffic = true;
            Instance street = aya.Player.Instance;
            var seen = new HashSet<string>();
            for (int i = 0; i < 2000; i++)
            {
                Wait(0.2);
                foreach (Car car in street.Cars) seen.Add(car.Id);
                Assert.That(street.Cars, Has.Count.LessThanOrEqualTo(15));
            }
            Assert.That(seen, Has.Count.GreaterThan(3), "elles arrivent et repartent");
            Assert.That(seen, Has.Count.GreaterThan(street.Cars.Count));
            Assert.That(aya.All(ServerMessage.CarHere), Is.Not.Empty);
            Assert.That(aya.All(ServerMessage.CarMoves), Is.Not.Empty);
            foreach (Car car in street.Cars.ToArray())
            {
                Assert.That(car.Driver, Is.Null);
                Do(aya, ActionKind.Board, car.Id);
            }
            Assert.That(aya.Player.Car, Is.Null);
            Do(aya, ActionKind.GoHome);
            Wait(1);
            Assert.That(street.Cars, Is.Empty, "plus personne pour les voir");
        }

        [Test]
        public void RedLight_IsFinedOnlyInFrontOfThePolice()
        {
            Phone aya = JoinStreet("Aya");
            GetCar(aya);
            Board(aya, aya, true);
            CarModel model = aya.Player.Car.Model;
            CarState before = BeforeALight("yopougon", model, out Crossing crossing, out bool isAlongX);
            MapPoint ahead = CarState.Direction(before.Heading);
            int step = 0;
            foreach (bool isSeen in new[] { false, true })
            {
                // Au début du rouge, pour qu'il dure.
                while (crossing.LightFor(isAlongX, new DateTimeOffset(now).ToUnixTimeMilliseconds()) == LightColor.Red) now = now.AddSeconds(0.5);
                while (crossing.LightFor(isAlongX, new DateTimeOffset(now).ToUnixTimeMilliseconds()) != LightColor.Red) now = now.AddSeconds(0.5);
                aya.Player.Car.State = before;
                aya.Player.Car.Time = new DateTimeOffset(now).ToUnixTimeMilliseconds();
                aya.Player.Instance.Officers.Clear();
                if (isSeen) aya.Player.Instance.Officers.Add(new Officer { Id = "essai", Look = new PlayerLook(), Walk = Walk.Standing(new MapPoint(before.X + ahead.Y * 8f, before.Y - ahead.X * 8f), 0) });
                int money = aya.World.Money;
                for (int packets = 0; packets < 5; packets++)
                {
                    var packet = new PacketWriter(ClientMessage.Drive).Add(step + 1).Add((byte)4);
                    for (int i = 0; i < 4; i++) packet.Add((byte)100).Add((byte)0);
                    step += 4;
                    now = now.AddSeconds(0.2);
                    server.Receive(aya.Player, Read(packet));
                }
                Assert.That(StreetMap.Distance(aya.Player.Car.State.Place, before.Place), Is.GreaterThan(3f), "elle passe la ligne");
                Assert.That(aya.World.Money < money, Is.EqualTo(isSeen), isSeen ? "l'amende" : "personne n'a vu");
            }
        }

        /// <summary>Une voiture lancée, juste devant la ligne d'un feu, là où rien n'est garé.</summary>
        static CarState BeforeALight(string communeId, CarModel model, out Crossing crossing, out bool isAlongX)
        {
            Roads roads = Roads.Of(communeId);
            foreach (Crossing light in Crossing.Of(communeId))
                foreach (Side side in new[] { Side.West, Side.East, Side.South, Side.North })
                {
                    if (!light.HasArm(side)) continue;
                    crossing = light;
                    isAlongX = side == Side.West || side == Side.East;
                    float heading = side == Side.West ? 90f : side == Side.East ? 270f : side == Side.South ? 0f : 180f;
                    MapPoint ahead = CarState.Direction(heading);
                    float deep = (isAlongX ? light.MaxX - light.MinX : light.MaxY - light.MinY) / 2f + Crossing.LineMeters + model.HalfLength + 0.6f;
                    float aside = (isAlongX ? light.MaxY - light.MinY : light.MaxX - light.MinX) / 4f;
                    var car = new CarState
                    {
                        X = (light.MinX + light.MaxX) / 2f - ahead.X * deep + ahead.Y * aside, Y = (light.MinY + light.MaxY) / 2f - ahead.Y * deep - ahead.X * aside, Heading = heading, Speed = 4f
                    };
                    CarState past = car;
                    past.X += ahead.X * 5f;
                    past.Y += ahead.Y * 5f;
                    if (roads.IsClear(car, model.HalfWidth, model.HalfLength) && roads.IsClear(past, model.HalfWidth, model.HalfLength)) return car;
                }
            throw new InvalidOperationException("Aucun feu libre à " + communeId);
        }

        [Test]
        public void Toll_IsPaidOnTheBridge()
        {
            Phone aya = Join("Aya");
            aya.World.Earn(3000000);
            Do(aya, ActionKind.MoveHome, "cocody", (int)HousingType.Studio);
            Do(aya, ActionKind.GoOut);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("cocody"));
            GetCar(aya);
            Board(aya, aya, true);
            RoadExit exit = Roads.Of("cocody").Exits.First(way => way.To == "marcory");
            float heading = exit.Side == Side.West ? 270f : exit.Side == Side.East ? 90f : exit.Side == Side.South ? 180f : 0f;
            MapPoint ahead = CarState.Direction(heading);
            aya.Player.Car.State = new CarState { X = exit.Place.X - ahead.X * 3f, Y = exit.Place.Y - ahead.Y * 3f, Heading = heading, Speed = 8f };
            int money = aya.World.Money, step = 0;
            DriveFor(aya, 1f, 100, ref step);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("marcory"));
            Assert.That(aya.World.Money, Is.EqualTo(money - Roads.TollPrice));
        }

        [Test]
        public void PolicePatrol_BlocksADriverWhoStops()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            BecomeWanted(aya);
            Do(aya, ActionKind.GoOut);
            GetCar(aya);
            Board(aya, aya, true);
            Instance street = aya.Player.Instance;
            bool hasSiren = false;
            for (int i = 0; i < 1200 && !aya.World.Law.IsJailed && aya.World.Law.Wanted > 0; i++)
            {
                aya.Player.ChasedUntil = new DateTimeOffset(now).ToUnixTimeMilliseconds() + 10000;
                // Personne à pied : c'est la voiture qui l'arrête.
                foreach (Officer officer in street.Officers) officer.Walk = Walk.Standing(new MapPoint(-500f, -500f), 0);
                Wait(0.2);
                hasSiren |= street.Cars.Exists(car => car.Suspect == aya.Player && car.Model.IsPolice && car.Color == RemoteCar.SirenOn);
            }
            Assert.That(hasSiren, "une patrouille le suit");
            Assert.That(aya.World.Law.IsJailed || aya.World.Law.Wanted == 0);
            Assert.That(aya.Player.Car, Is.Null);
            for (int i = 0; i < 5; i++) Wait(0.2);
            Assert.That(street.Cars.Exists(car => car.Suspect != null), Is.False);
        }

        [Test]
        public void Line_TakesPassengers_AndPaysOnArrival()
        {
            Phone koffi = JoinStreet("Koffi");
            koffi.World.Earn(50000);
            GetLicence(koffi);
            Do(koffi, ActionKind.RentCar, "ligne_gbaka");
            Do(koffi, ActionKind.TakeCar);
            Do(koffi, ActionKind.StartLine, "attecoube");
            Assert.That(koffi.Player.OwnCar.Line, Is.Null, "il faut être au volant");
            Board(koffi, koffi, true);
            Do(koffi, ActionKind.StartLine, "port-bouet");
            Assert.That(koffi.Player.OwnCar.Line, Is.Null, "seulement une commune voisine");

            Do(koffi, ActionKind.StartLine, "attecoube");
            RemoteTrip line = TripOf(koffi);
            Assert.That(line.IsLine);
            Assert.That(line.Phase, Is.EqualTo(TripPhase.Coming));
            Assert.That(koffi.Player.Instance.Npcs, Is.Not.Empty, "des gens attendent");
            Car car = koffi.Player.OwnCar;
            car.State = new CarState { X = line.Target.X, Y = line.Target.Y, Heading = car.State.Heading };
            WaitFor(() => TripOf(koffi).Aboard > 0, 6, "ils montent");
            int people = TripOf(koffi).Aboard, before = koffi.World.Money, step = 0;
            Assert.That(people, Is.LessThanOrEqualTo(car.Model.Places));

            CrossTo(koffi, "attecoube", ref step);
            Wait(0.25);
            Assert.That(TripOf(koffi).Phase, Is.EqualTo(TripPhase.Riding));
            MapPoint drop = TripOf(koffi).Target;
            car.State = Roads.Of("attecoube").ParkNear(drop, car.Model);
            WaitFor(() => TripOf(koffi).To == "yopougon", 2, "la ligne repart dans l'autre sens");
            Assert.That(koffi.World.Money, Is.EqualTo(before + people * Fares.Street(Service.Gbaka, 1)));
            Assert.That(koffi.Player.Instance.Npcs, Is.Not.Empty);
            Do(koffi, ActionKind.CancelRide);
            Assert.That(TripOf(koffi), Is.Null);
            Assert.That(koffi.Player.Instance.Npcs, Is.Empty);
        }

        [Test]
        public void WoroWoro_NeverLeavesItsCommune()
        {
            Phone koffi = JoinStreet("Koffi");
            koffi.World.Earn(50000);
            GetLicence(koffi);
            Do(koffi, ActionKind.RentCar, "ligne_woro");
            Assert.That(koffi.World.Garage.LineCommuneId, Is.EqualTo("yopougon"));
            Do(koffi, ActionKind.TakeCar);
            Board(koffi, koffi, true);
            Do(koffi, ActionKind.StartLine, "attecoube");
            Assert.That(koffi.Player.OwnCar.Line, Is.Null, "une commune voisine, c'est pour le gbaka");

            Do(koffi, ActionKind.StartLine, "Kosmoss Mall");
            RemoteTrip line = TripOf(koffi);
            Assert.That(line.IsLine);
            Assert.That(line.TargetCommuneId, Is.EqualTo("yopougon"));
            Assert.That(koffi.Player.Instance.Npcs, Is.Not.Empty, "des gens attendent");
            string start = line.From;
            Car car = koffi.Player.OwnCar;
            car.State = new CarState { X = line.Target.X, Y = line.Target.Y, Heading = car.State.Heading };
            WaitFor(() => TripOf(koffi).Aboard > 0, 6, "ils montent");
            int people = TripOf(koffi).Aboard, before = koffi.World.Money;
            car.State = Roads.Of("yopougon").ParkNear(WoroWoro.Find("yopougon", "Kosmoss Mall").Entrance, car.Model);
            WaitFor(() => TripOf(koffi).To == start, 8, "la ligne repart dans l'autre sens");
            Assert.That(koffi.World.Money, Is.GreaterThanOrEqualTo(before + people * Fares.Street(Service.WoroWoro, 1)));
            Do(koffi, ActionKind.CancelRide);

            int step = 0;
            CrossTo(koffi, "attecoube", ref step, isHeld: true);
            Assert.That(Roads.Of("yopougon").ExitAt(car.State.X, car.State.Y), Is.Null);
        }

        [Test]
        public void WoroWoro_StaysWhereItWasTaken()
        {
            Phone koffi = JoinStreet("Koffi");
            koffi.World.Earn(50000);
            GetLicence(koffi);
            Do(koffi, ActionKind.RentCar, "ligne_woro");
            Do(koffi, ActionKind.TakeTransport, "attecoube", (int)Service.Gbaka);
            Wait(Fares.Wait(Service.Gbaka) + 1);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("attecoube"));
            Do(koffi, ActionKind.TakeCar);
            Assert.That(koffi.Player.OwnCar, Is.Null, "il est resté à Yopougon");
        }

        [Test]
        public void WoroWoro_DropsAPassengerInTheSameCommune()
        {
            Phone aya = JoinStreet("Aya");
            int money = aya.World.Money;
            Do(aya, ActionKind.TakeTransport, "attecoube", (int)Service.WoroWoro);
            Assert.That(aya.Player.LeavesAt, Is.Zero, "il ne sort pas de sa commune");
            Do(aya, ActionKind.TakeTransport, "Kosmoss Mall", (int)Service.WoroWoro);
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Queue));
            Wait(Fares.Wait(Service.WoroWoro) + 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"));
            aya.Player.Walk.At(new DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint place, out _);
            Assert.That(StreetMap.Distance(place, WoroWoro.Find("yopougon", "Kosmoss Mall").Entrance), Is.LessThan(1f));
            Assert.That(aya.World.Money, Is.EqualTo(money - Fares.Street(Service.WoroWoro, 1)));
            Assert.That(TripOf(aya), Is.Null);
        }

        [Test]
        public void Line_StopsWhenTheDriverLeavesTheWheel()
        {
            Phone koffi = JoinStreet("Koffi");
            koffi.World.Earn(50000);
            GetLicence(koffi);
            Do(koffi, ActionKind.RentCar, "ligne_woro");
            Do(koffi, ActionKind.TakeCar);
            Board(koffi, koffi, true);
            Do(koffi, ActionKind.StartLine, "Kosmoss Mall");
            Equip(koffi);
            Do(koffi, ActionKind.SetWorking, "", 1);
            Assert.That(koffi.Player.IsWorking, Is.False, "UriGo ne prend pas les woro-woros");
            Do(koffi, ActionKind.LeaveCar);
            Wait(0.25);
            Assert.That(TripOf(koffi), Is.Null);
            Assert.That(koffi.Player.Instance.Npcs, Is.Empty);
        }
    }
}
