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
            (on ?? server).Receive(phone.Player, Read(new PacketWriter(ClientMessage.Action).Add(number ?? ++phone.Actions).Add((short)kind).Add(text).Add(value)));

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
            StreetProp mall = street.Props.Single(prop => prop.Model == "galaxie_yop");
            foreach ((float x, float y) in new[] { (float.NaN, 3f), (mall.X, mall.Y) }) Go(aya, x, y);
            Assert.That(aya.Player.Walk, Is.SameAs(before), "nulle part, ou dans un bâtiment");

            // Viser au-delà du plan mène à la route qui sort, jamais plus loin.
            Go(aya, 1000f, 3f);
            Assert.That(aya.Player.Walk.End.X, Is.InRange(0f, street.Width));
            Assert.That(aya.Player.Walk.End.Y, Is.InRange(0f, street.Depth));
            before = aya.Player.Walk;
            before.At(new DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint start, out _);

            Go(aya, street.Places[1].Entrance.X, street.Places[1].Entrance.Y);
            Assert.That(aya.Player.Walk, Is.Not.SameAs(before));
            now = now.AddSeconds(1);
            long time = new DateTimeOffset(now).ToUnixTimeMilliseconds();
            Assert.That(aya.Player.Walk.At(time, out MapPoint position, out _), Is.True);
            Assert.That(StreetMap.Distance(start, position), Is.LessThanOrEqualTo(Walk.MetersPerSecond + 0.01f));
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
                    case ServerMessage.Neighbours: world.ShowNeighbours(reader.Neighbours()); break;
                    case ServerMessage.Sims:
                        bool outside = reader.Byte() == 1;
                        world.ShowPoses(outside, reader.Poses());
                        break;
                }
            }
            return world;
        }

        [Test]
        public void Character_IsChosenOnce_AndShownToThePlayer()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Do(aya, ActionKind.ChooseTraits, "zen,nerveux,drole");
            Assert.That(aya.World.Traits.AreChosen, Is.False, "deux contraires");
            Do(aya, ActionKind.ChooseTraits, "zen,melomane,drole");
            Assert.That(aya.World.Traits.Has("melomane"));
            Do(aya, ActionKind.ChooseTraits, "tetu,sportif,sociable");
            Assert.That(aya.World.Traits.Has("tetu"), Is.False, "on ne change pas de caractère");

            aya.World.Report(Wish.MadeFriend);
            Do(aya, ActionKind.SetAutonomy);
            Wait(1);
            World shown = Mirror(aya);
            Assert.That(shown.Traits.Has("zen") && shown.Traits.Has("melomane") && shown.Traits.Has("drole"));
            Assert.That(shown.IsFree, Is.False);
            Assert.That(shown.Feelings.Now.Exists(feeling => feeling.Emotion.Id == "ami" && feeling.Left > 0f));
            Assert.That(shown.Player.Mood, Is.EqualTo(aya.World.Player.Mood).Within(1f));
        }

        [Test]
        public void Dream_IsChosenAmongThree_AndShownToThePlayer()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Do(aya, ActionKind.ChooseDream, "quartier");
            Assert.That(aya.World.Dreams.Current, Is.Null, "il faut d'abord un caractère");
            Do(aya, ActionKind.ChooseTraits, "sociable,optimiste,drole");
            Do(aya, ActionKind.ChooseDream, "inconnu");
            Assert.That(aya.World.Dreams.Current, Is.Null);
            Do(aya, ActionKind.ChooseDream, "quartier");
            aya.World.Dreams.Gain(200);
            Do(aya, ActionKind.TakePerk, "frais");
            Do(aya, ActionKind.TakePerk, "inconnu");
            Wait(1);
            World shown = Mirror(aya);
            Assert.That(shown.Dreams.Current.Id, Is.EqualTo("quartier"));
            Assert.That(shown.Dreams.Has(Perk.Find("frais")));
            Assert.That(shown.Dreams.Joy, Is.EqualTo(aya.World.Dreams.Joy));
            Assert.That(shown.Dreams.Proposals().ConvertAll(dream => dream.Id), Is.EqualTo(aya.World.Dreams.Proposals().ConvertAll(dream => dream.Id)));
        }

        [Test]
        public void Neighbour_HearsTheTopic_AndThePlayerSeesTheBond()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Bond koffi = aya.World.Neighbours.Find("koffi");
            koffi.Grow(40f);
            Assert.That(aya.World.Receive(koffi, true));
            Assert.That(Mirror(aya).Neighbours.Find("koffi").HasMet, Is.False, "rien n'est encore parti");
            int money = aya.World.Funds;
            Topic gift = Topic.Find("cadeau");
            Do(aya, ActionKind.SayToNeighbour, gift.Id);
            for (int i = 0; i < 40 && !koffi.HasSaid(gift, aya.World.Clock.Day); i++) Wait(0.5);
            Wait(1);
            Assert.That(aya.World.Funds, Is.EqualTo(money - gift.Cost));
            Do(aya, ActionKind.SayToNeighbour, gift.Id);
            Do(aya, ActionKind.SayToNeighbour, "inconnu");
            Do(aya, ActionKind.CallNeighbour, "inconnu");
            Wait(1);
            Assert.That(aya.World.Funds, Is.EqualTo(money - gift.Cost), "un seul cadeau par jour");

            Bond shown = Mirror(aya).Neighbours.Find("koffi");
            Assert.That(shown.HasMet);
            Assert.That(shown.Friendship, Is.EqualTo(koffi.Friendship).Within(1f));
            Assert.That(shown.HasSaid(gift, aya.World.Clock.Day));
            Assert.That(shown.Memories.Count, Is.EqualTo(koffi.Memories.Count));
        }

        [Test]
        public void Quarter_ReachesThePhone_AndItsNewsAreRead()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            aya.World.Quarter.Quarrel(0, 5);
            aya.World.Quarter.Engage(2, 3);
            Wait(1);
            Quarter shown = Mirror(aya).Quarter;
            Assert.That(shown.Unread, Is.EqualTo(2));
            Assert.That(shown.News.Select(news => news.Text), Is.EqualTo(aya.World.Quarter.News.Select(news => news.Text)));
            Assert.That(shown.RivalOf(Neighbour.Find("koffi")), Is.EqualTo(Neighbour.Find("yao")));
            Do(aya, ActionKind.ReadNews);
            Wait(1);
            Assert.That(Mirror(aya).Quarter.Unread, Is.EqualTo(0));
        }

        void Gather(params Phone[] phones)
        {
            foreach (Phone phone in phones) phone.Player.Walk = Walk.Standing(StreetMap.Of("yopougon").Places[0].Entrance, new DateTimeOffset(now).ToUnixTimeMilliseconds());
        }

        [Test]
        public void Gesture_Answered_IsAMomentShared()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi"), awa = JoinStreet("Awa");
            Gather(aya, koffi);
            foreach (Phone phone in new[] { aya, koffi }) phone.World.Player.Needs[NeedType.Social] = 40f;
            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Dance);
            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Dance);
            Assert.That(koffi.All(ServerMessage.Notice).Select(p => p.Text()).Count(t => t.Contains("danser")), Is.EqualTo(1), "insister ne sert à rien");
            Assert.That(koffi.World.Player.Needs[NeedType.Social], Is.LessThan(41f), "il n'a pas encore répondu");
            Do(koffi, ActionKind.MakeGesture, aya.Id, (int)Gesture.Dance);
            foreach (Phone phone in new[] { aya, koffi }) Assert.That(phone.World.Player.Needs[NeedType.Social], Is.GreaterThan(47f));

            PacketReader seen = awa.All(ServerMessage.Gesture).Last();
            Assert.That(seen.Text(), Is.EqualTo(koffi.Id));
            Assert.That((Gesture)seen.Byte(), Is.EqualTo(Gesture.Dance));
            Assert.That(seen.Text(), Is.EqualTo(aya.Id));

            // Le même moment ne se compte pas en boucle.
            float social = aya.World.Player.Needs[NeedType.Social];
            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Dance);
            Do(koffi, ActionKind.MakeGesture, aya.Id, (int)Gesture.Dance);
            Assert.That(aya.World.Player.Needs[NeedType.Social], Is.EqualTo(social).Within(0.5f));
        }

        [Test]
        public void Gesture_NeedsToBeClose_AndNotBlocked()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Gather(aya, koffi);
            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Hug);
            Do(aya, ActionKind.MakeGesture, aya.Id, (int)Gesture.Wave);
            Do(aya, ActionKind.MakeGesture, koffi.Id, -1);
            MapPoint place = StreetMap.Of("yopougon").Places[0].Entrance;
            koffi.Player.Walk = Walk.Standing(new MapPoint(place.X + 20f, place.Y), new DateTimeOffset(now).ToUnixTimeMilliseconds());
            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Wave);
            Assert.That(koffi.All(ServerMessage.Gesture), Is.Empty, "trop loin, ou pas un geste à faire");
            Gather(aya, koffi);
            Do(koffi, ActionKind.Block, aya.Id);
            Do(aya, ActionKind.MakeGesture, koffi.Id, (int)Gesture.Wave);
            Assert.That(koffi.All(ServerMessage.Gesture), Is.Empty);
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
            Share(aya);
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
            Assert.That(server.LinkGoogle(koffi.Id, "g1"), Is.EqualTo(AccountLink.TakenWords), "le jeu propose alors d'ouvrir l'autre");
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

            now = now.AddSeconds(26 * GameDay);
            GameServer restarted = NewServer();
            Phone back = JoinStreet("", aya.Token, restarted);
            Assert.That(back.Player.Account.Name, Is.EqualTo("Aya"));
            Assert.That(back.World.DaysWorked, Is.InRange(16, 21));
            Assert.That(back.World.Money, Is.GreaterThan(money), "ce qu'il a gagné dépasse ce qu'il a mangé");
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

        static List<TownLine> TownLines(Phone phone)
        {
            var lines = new List<TownLine>();
            foreach (PacketReader packet in phone.All(ServerMessage.TownTalk))
            {
                if (packet.Byte() == 1) lines.Clear();
                packet.Int();
                for (int left = packet.Int(); left > 0; left--) lines.Add(TownLine.Read(packet));
            }
            return lines;
        }

        [Test]
        public void TownTalk_ReachesEveryoneOnline_ButNotOlderGames()
        {
            Phone aya = JoinStreet("Aya"), koffi = Join("Koffi"), old = JoinStreet("Ancien");
            Do(aya, ActionKind.AskTownTalk);
            Do(koffi, ActionKind.AskTownTalk);
            Do(aya, ActionKind.SayToTown, "Bonsoir Babi, C0nnaaard, appelle le 07 08 09 10 11");
            Assert.That(TownLines(koffi).Single().Text, Is.EqualTo("Bonsoir Babi, •••, appelle le [numéro retiré]"), "chez lui, pas dans la rue");
            Assert.That(TownLines(koffi).Single().Id, Is.EqualTo(aya.Id));
            Assert.That(TownLines(aya), Has.Count.EqualTo(1), "il se relit");
            Assert.That(old.All(ServerMessage.TownTalk), Is.Empty, "une version plus ancienne ne connaît pas ce message");
            Assert.That(koffi.Chats, Is.Empty);

            // Qui arrive après lit la fin de la discussion.
            Phone late = Join("Awa");
            Do(late, ActionKind.AskTownTalk);
            Assert.That(TownLines(late), Has.Count.EqualTo(1));
            Wait(4);
            Do(late, ActionKind.SayToTown, "", 1);
            Assert.That(TownLines(aya).Last().Text, Is.EqualTo(Phrase.At(0).Text), "une phrase toute faite");

            Do(koffi, ActionKind.Report, aya.Id, 1);
            Assert.That(File.ReadAllText(Path.Combine(folder, "signalements.jsonl")), Does.Contain("C0nnaaard"));
        }

        [Test]
        public void TownTalk_IsLimited_AndHidesBlockedPlayers()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Do(aya, ActionKind.AskTownTalk);
            Do(koffi, ActionKind.AskTownTalk);
            Do(koffi, ActionKind.SayToTown, "Salut");
            Do(koffi, ActionKind.SayToTown, "Trop vite");
            Assert.That(TownLines(aya), Has.Count.EqualTo(1));
            Wait(5);
            Do(koffi, ActionKind.SayToTown, "Salut");
            Assert.That(TownLines(aya), Has.Count.EqualTo(1), "deux fois la même phrase");
            Do(koffi, ActionKind.SayToTown, "   ");
            Assert.That(TownLines(aya), Has.Count.EqualTo(1));
            Do(koffi, ActionKind.SayToTown, "Ça va ?");
            Assert.That(TownLines(aya), Has.Count.EqualTo(2));

            Do(aya, ActionKind.Block, koffi.Id);
            Wait(5);
            Do(koffi, ActionKind.SayToTown, "Et maintenant ?");
            Assert.That(TownLines(aya).Any(line => line.Text == "Et maintenant ?"), Is.False);
            Do(aya, ActionKind.AskTownTalk);
            Assert.That(TownLines(aya), Is.Empty, "ses phrases d'avant disparaissent aussi");
            Assert.That(TownLines(koffi), Has.Count.EqualTo(3));

            for (int i = 0; i < TownLine.Kept + 5; i++)
            {
                Wait(6);
                Do(aya, ActionKind.SayToTown, "phrase " + i);
            }
            Do(aya, ActionKind.AskTownTalk);
            Assert.That(TownLines(aya), Has.Count.EqualTo(TownLine.Kept));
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

        void PutAt(Phone phone, PlaceUse use, string activity = null)
        {
            StreetMap street = StreetMap.Of(phone.Player.District.Commune.Id);
            StreetPlace place = street.NearestUse(street.Spawn, float.MaxValue, p => p.Use == use && (activity == null || p.Activity.Id == activity));
            phone.Player.Walk = Walk.Standing(place.Entrance, new DateTimeOffset(now).ToUnixTimeMilliseconds());
        }

        [Test]
        public void Station_IsEnteredByItsDoor_AndTakesComplaints()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Do(koffi, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            BecomeWanted(koffi);
            float clues = koffi.World.Law.Clues;
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Do(aya, ActionKind.GoOut);
            aya.Player.Walk = Walk.Standing(StreetMap.Of("yopougon").Spawn, new DateTimeOffset(now).ToUnixTimeMilliseconds());
            Do(aya, ActionKind.EnterStation);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"), "trop loin de la porte");
            PutAt(aya, PlaceUse.EnterStation);
            Do(aya, ActionKind.EnterStation);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(StreetMap.StationOf("yopougon")));
            Wait(1);
            Assert.That(aya.Player.Instance.Officers.Count, Is.EqualTo(2));

            aya.World.Law.Robbed(20000);
            Do(aya, ActionKind.ReportTheft);
            Assert.That(aya.World.Law.ComplaintDay, Is.Zero, "il faut être à l'accueil");
            PutAt(aya, PlaceUse.Complain);
            Do(aya, ActionKind.ReportTheft);
            Assert.That(aya.World.Law.ComplaintDay, Is.GreaterThan(0));
            Do(aya, ActionKind.Accuse, koffi.Player.Account.Id);
            Assert.That(koffi.World.Law.Clues, Is.GreaterThan(clues).Or.EqualTo(100f));
            clues = koffi.World.Law.Clues;
            Do(aya, ActionKind.Accuse, koffi.Player.Account.Id);
            Assert.That(koffi.World.Law.Clues, Is.EqualTo(clues), "une plainte par jour");

            PutAt(aya, PlaceUse.LeaveStation);
            Do(aya, ActionKind.LeaveStation);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"));
        }

        [Test]
        public void Accusing_AnInnocent_ChangesNothing()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            PutAt(aya, PlaceUse.EnterStation);
            Do(aya, ActionKind.EnterStation);
            PutAt(aya, PlaceUse.Complain);
            Do(aya, ActionKind.Accuse, koffi.Player.Account.Id);
            Assert.That(koffi.World.Law.Clues, Is.Zero);
            Assert.That(koffi.World.Law.Wanted, Is.Zero);
        }

        [Test]
        public void Prison_HasInmates_Work_AndVisits()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            BecomeWanted(aya);
            // Koffi n'arrive qu'après : des jours dans la rue sans manger l'enverraient à l'hôpital.
            Phone koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.AskFriend, koffi.Player.Account.Id);
            Do(koffi, ActionKind.AcceptFriend, aya.Player.Account.Id);
            Do(aya, ActionKind.Surrender);
            Wait(1);
            Assert.That(aya.Player.Instance.Inmates.Count, Is.EqualTo(9));
            for (int i = 0; i < 120; i++) Wait(0.5);
            Assert.That(aya.Player.Instance.Inmates.Exists(inmate => inmate.Doing != 0), "ils s'occupent");

            double until = aya.World.Law.JailUntil;
            Do(aya, ActionKind.DoInPrison, "couture");
            Assert.That(aya.World.Law.JailUntil, Is.EqualTo(until), "trop loin de l'atelier");
            PutAt(aya, PlaceUse.PrisonActivity, "couture");
            Do(aya, ActionKind.DoInPrison, "couture");
            Assert.That(aya.World.Law.JailUntil, Is.LessThan(until));
            Assert.That(aya.Player.Doing, Is.Not.Zero);
            Do(aya, ActionKind.EnterStation);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(StreetMap.PrisonId), "on ne s'évade pas par le menu");

            int money = koffi.World.Money;
            PutAt(koffi, PlaceUse.VisitPrison);
            Do(koffi, ActionKind.VisitPrisoner, aya.Player.Account.Id);
            Assert.That(koffi.World.Money, Is.EqualTo(money - GameServer.VisitPrice));
            Do(koffi, ActionKind.VisitPrisoner, aya.Player.Account.Id);
            Assert.That(koffi.World.Money, Is.EqualTo(money - GameServer.VisitPrice), "double appui");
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
            if (!phone.World.Wave.IsOpen)
            {
                Assert.That(phone.World.Phone.BuyHandset(Handset.Find("occasion")));
                Assert.That(phone.World.Phone.BuySim(Operator.Find(network)));
            }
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
            Assert.That(aya.World.Wave.Balance, Is.Zero, "le dépôt se fait à l'agence La Vague");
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
            Wait(GameDay);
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
        public void KeypadPhone_OnlyCallsAndWrites()
        {
            Phone aya = Join("Aya"), koffi = Equip(Join("Koffi"));
            aya.World.Phone.BuyHandset(Handset.Find("brique"));
            aya.World.Phone.BuySim(Operator.All[0]);
            Assert.That(aya.World.Wave.Deposit(50000));
            Befriend(aya, koffi);
            Wait(GameDay);
            Do(aya, ActionKind.SendMoney, koffi.Id, 10000);
            Do(aya, ActionKind.AskMoney, koffi.Id, 10000);
            Do(aya, ActionKind.CreateCircle, "", 25000);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(50000));
            Assert.That(koffi.Player.Account.Talks, Is.Empty);
            Assert.That(aya.Player.Account.Circle, Is.Null);
            Do(aya, ActionKind.SendText, $"{koffi.Id} On dit quoi ?");
            Assert.That(koffi.Player.Account.Talks[aya.Id].Count, Is.EqualTo(1));
            Assert.That(aya.World.Wave.Withdraw(10000), "l'argent se retire en agence");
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
            StandAt(koffi, PlaceOf(aya));
            Wait(1);
            Assert.That(RoomOf(aya), Is.EqualTo(RoomOf(koffi)), "côte à côte");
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

        MapPoint PlaceOf(Phone phone)
        {
            phone.Player.Walk.At(new DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint place, out _);
            return place;
        }

        [Test]
        public void Voice_GathersOnlyThoseWhoAreClose()
        {
            AddVoice();
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi"), awa = JoinStreet("Awa");
            MapPoint here = PlaceOf(aya);
            void Stand(Phone phone, float meters) => StandAt(phone, new MapPoint(here.X + meters, here.Y));
            string Circle(Phone phone) => RoomOf(phone).Room;
            Stand(koffi, 30f);
            Stand(awa, 60f);
            Wait(1);
            Assert.That(new[] { Circle(aya), Circle(koffi), Circle(awa) }.Distinct().Count(), Is.EqualTo(3), "chacun dans son coin");

            Stand(koffi, 3f);
            Wait(1);
            string both = Circle(aya);
            Assert.That(Circle(koffi), Is.EqualTo(both));
            Assert.That(Circle(awa), Is.Not.EqualTo(both));
            Assert.That(both, Does.Not.Contain("_"), "un navigateur refuse ce signe");
            Stand(koffi, 10f);
            Wait(1);
            Assert.That(Circle(koffi), Is.EqualTo(both), "deux pas de plus ne coupent pas la conversation");

            // Awa s'approche : le cercle le plus grand garde son nom.
            Stand(koffi, 3f);
            Stand(awa, 5f);
            Wait(1);
            Assert.That(new[] { Circle(aya), Circle(koffi), Circle(awa) }, Is.All.EqualTo(both));
            Stand(awa, 40f);
            Wait(1);
            Assert.That(Circle(awa), Is.Not.EqualTo(both));
            Assert.That((Circle(aya), Circle(koffi)), Is.EqualTo((both, both)));
            string left = $"sip:confctl-g-{VoiceIssuer}.{both}@{VoiceDomain}";
            Assert.That(PassOf(koffi, $"join {AddressOf(koffi)} {left}"), Is.Not.Empty);
            Assert.That(PassOf(awa, $"join {AddressOf(awa)} {left}"), Is.Empty, "partie, elle n'écoute plus");

            Do(koffi, ActionKind.GoHome);
            Do(koffi, ActionKind.GoOut);
            Wait(1);
            Stand(koffi, 30f);
            Wait(1);
            Assert.That(Circle(koffi), Is.Not.EqualTo(both));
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
            string group = $"sip:confctl-g-{VoiceIssuer}.{room}@{VoiceDomain}";
            Assert.That(PassOf(aya, $"join {AddressOf(aya)} {group}"), Is.Not.Empty, "le salon que les navigateurs connaissent");
            Assert.That(PassOf(aya, $"join {AddressOf(aya)} {group.Replace(room, room + "2")}"), Is.Empty);

            // La signature se vérifie avec la clé, que le téléphone n'a pas.
            string[] parts = pass.Split('.');
            Assert.That(parts[0], Is.EqualTo("e30"));
            byte[] expected = System.Security.Cryptography.HMACSHA256.HashData(System.Text.Encoding.UTF8.GetBytes("secret"), System.Text.Encoding.UTF8.GetBytes(parts[0] + "." + parts[1]));
            Assert.That(parts[2], Is.EqualTo(Convert.ToBase64String(expected).TrimEnd('=').Replace('+', '-').Replace('/', '_')));
        }

        [Test]
        public void Voice_SaysWhyItFails_WithoutSecrets()
        {
            AddVoice();
            var log = new List<string>();
            server.VoiceLog = log.Add;
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Wait(1);
            string pass = PassOf(aya, $"login {AddressOf(aya)} ");
            Assert.That(log, Is.Empty, "tout va bien");
            PassOf(aya, $"login {AddressOf(koffi)} ");
            Assert.That(log.Single(), Does.Contain("adresse du joueur"));

            Do(aya, ActionKind.ReportVoice, $"Android 0.5.3 Panne : {AddressOf(aya)}\nligne {pass}", 1);
            Assert.That(log.Last(), Does.StartWith("Voix : échec à l'étape 1, Android 0.5.3 Panne"));
            Assert.That(log.Last(), Does.Not.Contain(aya.Id).And.Not.Contain(pass).And.Not.Contain("\n"));
            for (int i = 0; i < 60; i++) Do(aya, ActionKind.ReportVoice, "Android", 2);
            Assert.That(log.Count, Is.EqualTo(41), "un téléphone ne remplit pas le journal");
        }

        static Microsoft.Extensions.Configuration.IConfiguration Settings(Dictionary<string, string> values)
        {
            var settings = new Microsoft.Extensions.Configuration.ConfigurationManager();
            foreach (KeyValuePair<string, string> value in values) settings[value.Key] = value.Value;
            return settings;
        }

        [Test]
        public void Voice_KeysLoseTheSpacesOfACopy()
        {
            var values = new Dictionary<string, string> { ["Vivox:Server"] = " https://essai\n", ["Vivox:Domain"] = "essai.vivox.com ", ["Vivox:Issuer"] = "babi", ["Vivox:Key"] = "\tsecret \n" };
            VoiceKeys keys = VoiceKeys.From(Settings(values));
            Assert.That(keys.IsReady);
            Assert.That(keys.Server + keys.Domain + keys.Key, Is.EqualTo("https://essaiessai.vivox.comsecret"));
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
            while (aya.Player.Instance.Houses[plot] != aya.Player) plot = (plot + 1) % Plots.CommonCount(street);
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
                Assert.That(Plots.Of(street).Count, Is.GreaterThanOrEqualTo(7), commune.Name);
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
                member.World.Phone.BuyHandset(Handset.Find("occasion"));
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
            // Le tour tombe tout de suite : un mois entier viderait les comptes de ceux qui ne travaillent pas.
            circle.NextRoundAt = SharedTime.At(now) + 60;
            for (int minute = 0; minute < 10 && circle.RoundsDone == 0; minute++) Wait(60);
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

        static int Offer(HousingType type, int detail) => Estate.Encode(type, detail);

        [Test]
        public void Home_IsBoughtThroughThePhone_AndShownToTheOwner()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            aya.World.EarnSale(5000000, "Test");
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
            aya.World.EarnSale(5000000, "Test");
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
        public void Mansion_IsLocked_ThenBought_ThenExtendedThroughThePhone()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            aya.World.Phone.BuyHandset(Handset.All[1]);
            aya.World.Phone.BuySim(Operator.Find("atn"));
            aya.World.Wave.Receive(100000000, "koffi", "Koffi");
            Do(aya, ActionKind.BuyHome, "bingerville", Offer(HousingType.LowVilla, 0));
            Assert.That(aya.World.IsOwner, Is.False, "l'argent d'un ami n'ouvre pas une maison de luxe");

            // Une vente trop grosse pour être portée arrive sur La Vague : le quart du prix y est.
            aya.World.EarnSale(13500000, "Vente");
            Do(aya, ActionKind.BuyHome, "bingerville", Offer(HousingType.LowVilla, 0));
            Assert.That(aya.World.Housing, Is.EqualTo(HousingType.LowVilla));
            Do(aya, ActionKind.Extend, "", (int)HomeParts.Lift);
            Assert.That(aya.World.Extension, Is.EqualTo(HomeParts.None), "pas d'ascenseur sans étage");
            Do(aya, ActionKind.Extend, "", (int)HomeParts.Storey);
            Assert.That(aya.World.Extension, Is.EqualTo(HomeParts.Storey));

            // Quatre jours de jeu, soit un peu plus de trois heures.
            now = now.AddSeconds(4.1 * GameDay);
            Wait(1);
            Assert.That(aya.World.Parts, Is.EqualTo(HomeParts.Storey));
            World shown = Mirror(aya);
            Assert.That(shown.Parts, Is.EqualTo(HomeParts.Storey));
            Assert.That(shown.Grid.Walls, Is.EquivalentTo(aya.World.Grid.Walls));
        }

        [Test]
        public void Stay_EndsDuringTheAbsence_AndPutsVisitorsOutside()
        {
            (Phone aya, Phone koffi) = Neighbours();
            aya.World.EarnSale(2000000, "Test");
            aya.World.Phone.BuyHandset(Handset.All[1]);
            aya.World.Phone.BuySim(Operator.Find("atn"));
            int before = aya.World.Furniture.Count;
            Do(aya, ActionKind.BookStay, "cocody", Offer(HousingType.TwoRooms, 1));
            Assert.That(aya.World.IsStaying);
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.HostCommune.Id, Is.EqualTo("cocody"));

            // Une nuit dure quarante-huit minutes réelles. Aya quitte le jeu avant la fin.
            Do(aya, ActionKind.EndStay);
            Wait(1);
            Assert.That(koffi.Player.Host, Is.Null);
            Assert.That(aya.World.Commune.Id, Is.EqualTo("yopougon"));

            Do(aya, ActionKind.BookStay, "cocody", Offer(HousingType.Studio, 1));
            server.Disconnect(aya.Player, aya);
            Wait(600);
            now = now.AddSeconds(2 * GameDay);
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
        public void Names_KeepAFamilyName()
        {
            Assert.That(Join("Aya Kouassi").Player.Account.Name, Is.EqualTo("Aya Kouassi"));
            Assert.That(Join("Marie Ange Koné").Player.Account.Name, Is.EqualTo("Marie Ange Koné"));
            Assert.That(Join("Aya").Player.Account.Name, Is.EqualTo("Aya"));
            Assert.That(Join(new string('a', 40) + " " + new string('b', 40)).Player.Account.Name.Length, Is.EqualTo(2 * Protocol.MaxNameLength + 1));
            Assert.That(Protocol.FirstName("Marie Ange Koné"), Is.EqualTo("Marie Ange"));
            Assert.That(Protocol.FullName("Aya", "Kouassi Bi"), Is.EqualTo("Aya Kouassi-Bi"));
        }

        // ---------------------------------------------------------------- Supermarché

        void GoToHour(double hour)
        {
            double current = new GameClock(SharedTime.At(now)).HourOfDay;
            now = now.AddMinutes(((hour - current + 24) % 24) * SharedTime.RealMinutesPerDay / 24.0);
            server.Tick();
        }

        void Stand(Phone phone, PlaceUse use) => phone.Player.Walk = Walk.Standing(
            StreetMap.Of(phone.Player.District.Commune.Id).Places.First(place => place.Use == use).Entrance, new DateTimeOffset(now).ToUnixTimeMilliseconds());

        /// <summary>Entre au Tombola en pleine journée et se tient à la caisse.</summary>
        Phone JoinShop(string name)
        {
            Phone phone = JoinStreet(name);
            Stand(phone, PlaceUse.EnterShop);
            Do(phone, ActionKind.EnterShop);
            Assert.That(phone.Player.District.Commune.Id, Is.EqualTo("galaxie_yop"));
            Stand(phone, PlaceUse.Checkout);
            return phone;
        }

        static string BasketOf(int ticket, params (string Id, int Count)[] lines)
        {
            var basket = new Basket { Ticket = ticket };
            foreach ((string id, int count) in lines) basket.Lines.Add(Shop.FindGood(id), count);
            basket.Total = basket.Cost(good => good.Price);
            return basket.Write();
        }

        static int StockOf(Phone phone, string id)
        {
            PacketReader last = phone.All(ServerMessage.Shelves).Last();
            for (int count = last.Byte(); count > 0; count--)
            {
                string good = last.Text();
                last.Int();
                int stock = last.Int();
                if (good == id) return stock;
            }
            return -1;
        }

        [Test]
        public void Shop_SellsFillsTheBag_AndFeedsTheHome()
        {
            GoToHour(10);
            Phone aya = JoinShop("Aya");
            int money = aya.World.Money, meals = aya.World.Provisions;
            Do(aya, ActionKind.BuyBasket, BasketOf(1, ("riz", 1), ("savon", 2)));
            Assert.That(aya.World.Money, Is.EqualTo(money - 4500));
            Assert.That(aya.World.Bag.Used, Is.EqualTo(5));
            Assert.That(StockOf(aya, "riz"), Is.EqualTo(39));

            // Rien ne se range ni ne se lave dans le magasin.
            Do(aya, ActionKind.UnpackBag);
            Do(aya, ActionKind.UseGood, "savon");
            Assert.That(aya.World.Bag.Used, Is.EqualTo(5));
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.UnpackBag);
            Assert.That(aya.World.Provisions, Is.EqualTo(meals + 6));
            aya.World.Player.Needs[NeedType.Hygiene] = 20f;
            Do(aya, ActionKind.UseGood, "savon");
            Assert.That(aya.World.Player.Needs[NeedType.Hygiene], Is.EqualTo(38f).Within(1f));
            Assert.That((aya.World.Bag.Used, aya.World.Bag.Shelf.Count), Is.EqualTo((0, 2)), "le savon est sur l'étagère, et sert encore");
        }

        [Test]
        public void Shop_ChargesOnce_AfterADoubleTapOrACut()
        {
            GoToHour(10);
            Phone aya = JoinShop("Aya");
            int money = aya.World.Money;
            string basket = BasketOf(7, ("eau", 2));
            Do(aya, ActionKind.BuyBasket, basket);
            // Double appui : deux actions, un seul panier.
            Do(aya, ActionKind.BuyBasket, basket);
            // Coupure pendant le paiement : la même action revient.
            server.Disconnect(aya.Player, aya);
            Phone back = Join("", aya.Token);
            Do(back, ActionKind.BuyBasket, basket, number: aya.Actions);
            Assert.That(back.World.Money, Is.EqualTo(money - 800));
            Assert.That(back.World.Bag.Items, Has.Count.EqualTo(2));
            Assert.That(back.All(ServerMessage.Bag), Is.Not.Empty);
        }

        [Test]
        public void Shop_RefusesWithoutTakingAnything()
        {
            GoToHour(10);
            Phone aya = JoinShop("Aya");
            int money = aya.World.Money;
            // La Vague sans compte, prix inventé, quantités folles, texte cassé.
            Do(aya, ActionKind.BuyBasket, BasketOf(1, ("eau", 1)), 1);
            Do(aya, ActionKind.BuyBasket, "2 1 riz:1");
            foreach (string broken in new[] { "", "3", "3 0", "3 400 eau:-1", "3 400 eau:99", "3 400 or:1", "3 800 eau:1 eau:1", "0 400 eau:1", "x y z" })
                Do(aya, ActionKind.BuyBasket, broken);
            // Sac plein : refusé avant de payer.
            Do(aya, ActionKind.BuyBasket, BasketOf(4, ("riz", 5)));
            Assert.That(aya.World.Money, Is.EqualTo(money));
            // Loin des caisses.
            Stand(aya, PlaceUse.Shelf);
            Do(aya, ActionKind.BuyBasket, BasketOf(5, ("eau", 1)));
            Assert.That(aya.World.Money, Is.EqualTo(money));
            // Plus assez de liquide.
            Stand(aya, PlaceUse.Checkout);
            aya.World.TrySpend(aya.World.Money - 300);
            Do(aya, ActionKind.BuyBasket, BasketOf(6, ("eau", 1)));
            Assert.That(aya.World.Money, Is.EqualTo(300));
            Assert.That(aya.World.Bag.Items, Is.Empty);
            Assert.That(StockOf(aya, "eau"), Is.EqualTo(80));
        }

        [Test]
        public void Shop_AcceptsTheWave_AndRefundsTheSameWay()
        {
            GoToHour(10);
            Phone aya = JoinShop("Aya");
            Assert.That(aya.World.Phone.BuyHandset(Handset.All[0]));
            Assert.That(aya.World.Phone.BuySim(Operator.Find("atn")));
            Assert.That(aya.World.Wave.Deposit(10000));
            int money = aya.World.Money;
            Do(aya, ActionKind.BuyBasket, BasketOf(1, ("poulet", 1), ("eau", 1)), 1);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(6300));
            Do(aya, ActionKind.ReturnGood, "poulet", 1);
            Do(aya, ActionKind.ReturnGood, "poulet", 1);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(9600));
            // Entamée, la bouteille ne se rend plus.
            Do(aya, ActionKind.UseGood, "eau");
            Do(aya, ActionKind.ReturnGood, "eau", 1);
            Assert.That(aya.World.Wave.Balance, Is.EqualTo(9600));
            Assert.That(aya.World.Money, Is.EqualTo(money));
        }

        [Test]
        public void Shop_TakesBackOnlyWithinADay()
        {
            GoToHour(10);
            Phone aya = JoinShop("Aya");
            Do(aya, ActionKind.BuyBasket, BasketOf(1, ("savon", 2)));
            Do(aya, ActionKind.ReturnGood, "savon", 1);
            Assert.That(aya.World.Bag.Items, Has.Count.EqualTo(1));
            GoToHour(23);
            GoToHour(11);
            Stand(aya, PlaceUse.EnterShop);
            Do(aya, ActionKind.EnterShop);
            Stand(aya, PlaceUse.Checkout);
            int money = aya.World.Money;
            Do(aya, ActionKind.ReturnGood, "savon", 1);
            Assert.That(aya.World.Money, Is.EqualTo(money));
            Assert.That(aya.World.Bag.Items, Has.Count.EqualTo(1));
        }

        [Test]
        public void Shop_TheLastItem_GoesToOnePlayerOnly()
        {
            GoToHour(10);
            Phone aya = JoinShop("Aya"), koffi = JoinShop("Koffi"), awa = JoinShop("Awa"), yao = JoinShop("Yao");
            // Vingt poulets en rayon, six par sac.
            Do(aya, ActionKind.BuyBasket, BasketOf(1, ("poulet", 6)));
            Do(koffi, ActionKind.BuyBasket, BasketOf(1, ("poulet", 6)));
            Do(awa, ActionKind.BuyBasket, BasketOf(1, ("poulet", 6)));
            Do(aya, ActionKind.ReturnGood, "poulet", 1);
            Do(yao, ActionKind.BuyBasket, BasketOf(1, ("poulet", 2)));
            Assert.That(StockOf(awa, "poulet"), Is.EqualTo(1));
            Do(aya, ActionKind.BuyBasket, BasketOf(2, ("poulet", 1)));
            int money = koffi.World.Money;
            Do(koffi, ActionKind.ReturnGood, "eau", 1);
            Do(yao, ActionKind.BuyBasket, BasketOf(2, ("poulet", 1)));
            Assert.That(yao.World.Bag.Items, Has.Count.EqualTo(2));
            Assert.That(koffi.World.Money, Is.EqualTo(money));
            Assert.That(StockOf(yao, "poulet"), Is.EqualTo(0));
            // Le lendemain, les rayons sont pleins.
            GoToHour(23);
            GoToHour(9);
            Stand(yao, PlaceUse.EnterShop);
            Do(yao, ActionKind.EnterShop);
            Assert.That(StockOf(yao, "poulet"), Is.EqualTo(20));
        }

        [Test]
        public void Shop_WarnsThenClosesWithCustomersInside()
        {
            GoToHour(21.9);
            Phone aya = JoinShop("Aya");
            Do(aya, ActionKind.BuyBasket, BasketOf(1, ("eau", 1)));
            GoToHour(22.1);
            Phone late = JoinStreet("Koffi");
            Stand(late, PlaceUse.EnterShop);
            Do(late, ActionKind.EnterShop);
            Assert.That(late.Player.District.Commune.Id, Is.EqualTo("yopougon"));
            // La caisse sert encore une demi-heure de jeu.
            Do(aya, ActionKind.BuyBasket, BasketOf(2, ("eau", 1)));
            Assert.That(aya.World.Bag.Items, Has.Count.EqualTo(2));
            GoToHour(22.6);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"));
            Assert.That(aya.All(ServerMessage.Notice).Select(p => p.Text()).Count(t => t.Contains("ferme")), Is.EqualTo(2));
            Assert.That(aya.World.Bag.Items, Has.Count.EqualTo(2));
        }

        [Test]
        public void Shop_IsReachable_AndFriendsMeetInside()
        {
            GoToHour(10);
            StreetMap plan = StreetMap.Of("galaxie_yop");
            List<MapPoint> starts = Landings(plan);
            Assert.That(starts, Has.Count.EqualTo(2), "le rez-de-chaussée et l'étage");
            foreach (StreetPlace place in plan.Places) Assert.That(starts.Any(start => plan.FindPath(start, place.Entrance) != null), Is.True, $"{place.Name} {place.Entrance.X} {place.Entrance.Y}");
            Phone aya = JoinShop("Aya"), koffi = JoinStreet("Koffi");
            Befriend(aya, koffi);
            Share(aya);
            Do(koffi, ActionKind.JoinFriend, aya.Id);
            Assert.That(koffi.Player.Instance, Is.SameAs(aya.Player.Instance));
            Assert.That(koffi.All(ServerMessage.PlayerHere).Select(p => p.Player()).Count(p => p.IsNpc && !p.IsOfficer), Is.EqualTo(3));
            Stand(koffi, PlaceUse.LeaveShop);
            Do(koffi, ActionKind.LeaveShop);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("yopougon"));
        }

        [Test]
        public void Shop_BagAndReceipts_SurviveAServerRestart()
        {
            GoToHour(10);
            Phone aya = JoinShop("Aya");
            Do(aya, ActionKind.BuyBasket, BasketOf(1, ("savon", 1), ("riz", 1)));
            server.SaveAll();
            GameServer next = NewServer();
            Phone back = Join("", aya.Token, next);
            Assert.That(back.World.Bag.Used, Is.EqualTo(4));
            Assert.That(back.World.Bag.FindReceipt(1).lines, Has.Count.EqualTo(2));
        }

        // ---------------------------------------------------------------- Vêtements

        /// <summary>Entre dans un magasin de vêtements : par la galerie pour Kiabien et Hugo Stagiaire, par la rue pour la friperie.</summary>
        Phone JoinClothes(string name, string shopId, int sex = 0)
        {
            Shop shop = Shop.All.First(s => s.Id == shopId);
            Phone phone = JoinStreet(name);
            phone.Player.Account.Look.Sex = (byte)sex;
            if (shop.CommuneId == "galaxie_yop")
            {
                Stand(phone, PlaceUse.EnterShop);
                Do(phone, ActionKind.EnterShop);
            }
            StandAtPlace(phone, shop.PlaceName);
            Do(phone, ActionKind.EnterShop);
            Assert.That(phone.Player.District.Commune.Id, Is.EqualTo(shop.PlanId));
            Stand(phone, PlaceUse.Checkout);
            return phone;
        }

        void StandAtPlace(Phone phone, string place) => phone.Player.Walk = Walk.Standing(
            StreetMap.Of(phone.Player.District.Commune.Id).Places.First(p => p.Name == place).Entrance, new DateTimeOffset(now).ToUnixTimeMilliseconds());

        static string LastNotice(Phone phone) => phone.All(ServerMessage.Notice).Last().Text();

        [Test]
        public void Clothes_AreBoughtWornAndSeenByOthers()
        {
            GoToHour(10);
            Phone aya = JoinClothes("Aya", "kiabien");
            Good dress = Shop.FindGood("k_f_robe_en_pagne.0");
            int before = aya.World.Closet.Garments.Count, money = aya.World.Money;
            Do(aya, ActionKind.BuyBasket, BasketOf(1, (dress.Id, 1)));
            Assert.That(aya.World.Money, Is.EqualTo(money - dress.Price));
            // Pas encore à soi tant qu'on ne l'a pas mis ou rangé, et on ne se change pas en rue avec sa garde-robe.
            Do(aya, ActionKind.Wear, dress.Garment.ToString());
            Assert.That(Garment.WornBy(aya.Player.Account.Look, GarmentSlot.Top), Is.Not.EqualTo(dress.Garment));
            // Un achat neuf se met tout de suite, et les autres le voient.
            Phone koffi = JoinStreet("Koffi");
            Befriend(aya, koffi);
            Share(aya);
            Do(koffi, ActionKind.JoinFriend, aya.Id);
            Do(aya, ActionKind.UseGood, dress.Id);
            Assert.That(Garment.WornBy(aya.Player.Account.Look, GarmentSlot.Top), Is.EqualTo(dress.Garment));
            PlayerLook seen = koffi.All(ServerMessage.PlayerHere).Select(p => p.Player()).Last(p => p.Id == aya.Id).Look;
            Assert.That(Garment.WornBy(seen, GarmentSlot.Top), Is.EqualTo(dress.Garment));
            Assert.That(aya.World.Closet.Garments, Has.Count.EqualTo(before + 1));
            Assert.That(aya.World.Bag.Used, Is.Zero);

            // On n'achète pas deux fois le même.
            money = aya.World.Money;
            Do(aya, ActionKind.BuyBasket, BasketOf(2, (dress.Id, 1)));
            Assert.That(aya.World.Money, Is.EqualTo(money));
        }

        [Test]
        public void Clothes_ChangeOnlyAtHome_AndOnlyWhatYouOwn()
        {
            GoToHour(10);
            Phone aya = Join("Aya");
            Garment start = Garment.WornBy(aya.Player.Account.Look, GarmentSlot.Top);
            foreach (string stolen in new[] { "0.10.0", "9.0.0", "", "0.300.1", "a.b.c" }) Do(aya, ActionKind.Wear, stolen);
            Assert.That(Garment.WornBy(aya.Player.Account.Look, GarmentSlot.Top), Is.EqualTo(start));
            Assert.That(aya.World.Closet.Has(start), Is.True, "la tenue de départ est à soi");
        }

        [Test]
        public void Clothes_NewAccounts_CannotStartInLuxury()
        {
            var look = new PlayerLook { Sex = 1, Top = 10, Bottom = 6, Shoes = 4 };
            Closet.KeepToStart(look);
            Assert.That(look.Top, Is.LessThan(Closet.StartCount(1, GarmentSlot.Top)));
            Assert.That(look.Bottom, Is.LessThan(Closet.StartCount(1, GarmentSlot.Bottom)));
            Assert.That(look.Shoes, Is.LessThan(Closet.StartCount(1, GarmentSlot.Shoes)));
        }

        [Test]
        public void Clothes_OfTheWrongCut_AreRefused()
        {
            GoToHour(10);
            Phone koffi = JoinClothes("Koffi", "kiabien", 1);
            int money = koffi.World.Money;
            Do(koffi, ActionKind.BuyBasket, BasketOf(1, ("k_f_jean.0", 1)));
            Assert.That(koffi.World.Money, Is.EqualTo(money));
            Assert.That(LastNotice(koffi), Does.Contain("coupe"));
            // Un vêtement neuf se rend.
            Do(koffi, ActionKind.BuyBasket, BasketOf(2, ("k_h_polo.3", 1)));
            Assert.That(koffi.World.Money, Is.LessThan(money));
            Do(koffi, ActionKind.ReturnGood, "k_h_polo.3", 2);
            Assert.That(koffi.World.Money, Is.EqualTo(money));
        }

        [Test]
        public void Thrift_IsHaggled_WashedAtHome_AndNeverReturned()
        {
            GoToHour(10);
            Phone aya = JoinClothes("Aya", "friperie_yop");
            var prices = new Dictionary<string, int>();
            PacketReader shelves = aya.All(ServerMessage.Shelves).Last();
            for (int count = shelves.Byte(); count > 0; count--)
            {
                string id = shelves.Text();
                prices[id] = shelves.Int();
                shelves.Int();
            }
            Good piece = Shop.FindGood(prices.Keys.First(id => Shop.FindGood(id).Sex == 0 && prices[id] >= 500));
            int label = prices[piece.Id];

            // On discute au rayon, pas à la caisse.
            Do(aya, ActionKind.Haggle, piece.Id, label - 50);
            Assert.That(PriceOf(aya, piece.Id), Is.EqualTo(label));
            Stand(aya, PlaceUse.Shelf);
            Do(aya, ActionKind.Haggle, piece.Id, 1);
            Do(aya, ActionKind.Haggle, piece.Id, -500);
            Do(aya, ActionKind.Haggle, piece.Id, 1);
            Do(aya, ActionKind.Haggle, piece.Id, 1);
            int price = PriceOf(aya, piece.Id);
            Assert.That(price, Is.LessThan(label));
            Assert.That(price, Is.GreaterThanOrEqualTo(label / 2));
            Do(aya, ActionKind.Haggle, piece.Id, price - 50);
            Assert.That(PriceOf(aya, piece.Id), Is.EqualTo(price), "trois offres, pas plus");

            Stand(aya, PlaceUse.Checkout);
            int money = aya.World.Money;
            var basket = new Basket { Ticket = 1, Total = price };
            basket.Lines.Add(piece, 1);
            Do(aya, ActionKind.BuyBasket, basket.Write());
            Assert.That(aya.World.Money, Is.EqualTo(money - price));
            Do(aya, ActionKind.ReturnGood, piece.Id, 1);
            Assert.That(aya.World.Money, Is.EqualTo(money - price), "ni repris ni échangé");
            Do(aya, ActionKind.UseGood, piece.Id);
            Assert.That(aya.World.Closet.Has(piece.Garment), Is.False, "à laver d'abord");
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.UnpackBag);
            Assert.That(aya.World.Closet.Has(piece.Garment), Is.True);
            Do(aya, ActionKind.Wear, piece.Garment.ToString());
            Assert.That(Garment.WornBy(aya.Player.Account.Look, piece.Garment.Slot), Is.EqualTo(piece.Garment));

            // La garde-robe et la tenue survivent à un redémarrage.
            server.SaveAll();
            Phone back = Join("", aya.Token, NewServer());
            Assert.That(back.World.Closet.Has(piece.Garment), Is.True);
            Assert.That(Garment.WornBy(back.Player.Account.Look, piece.Garment.Slot), Is.EqualTo(piece.Garment));
        }

        [Test]
        public void Malls_LetPlayersRide_BuyAtCounters_AndRefuseTheRest()
        {
            GoToHour(10);
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.FastTravel, "marcory");
            StreetPlace Find(Func<StreetPlace, bool> match) => StreetMap.Of(aya.Player.District.Commune.Id).Places.First(match);
            void StandAt(StreetPlace place) => aya.Player.Walk = Walk.Standing(place.Entrance, new DateTimeOffset(now).ToUnixTimeMilliseconds());
            MapPoint Here()
            {
                aya.Player.Walk.At(new DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint place, out _);
                return place;
            }
            StandAt(Find(place => place.Name == "La Plasse" && place.Use == PlaceUse.EnterShop));
            Do(aya, ActionKind.EnterShop);
            StreetMap plan = StreetMap.Of(aya.Player.District.Commune.Id);
            Assert.That(plan.Levels, Is.EqualTo(2));

            // Loin de l'escalator, rien ne bouge ; à son pied, on monte. Aucun ascenseur ici : l'étage demandé ne compte pas.
            Do(aya, ActionKind.TakeLift);
            Assert.That(plan.LevelOf(Here().Y), Is.EqualTo(0));
            StandAt(Find(place => place.Lift == LiftKind.EscalatorUp && place.Use == PlaceUse.Lift));
            Do(aya, ActionKind.TakeLift, "", 7);
            Assert.That(plan.LevelOf(Here().Y), Is.EqualTo(1));

            // Au comptoir : on paie une partie d'arcade, elle se joue ici et pas ailleurs.
            StandAt(Find(place => place.Name == "Paradis Pixel, caisse"));
            int money = aya.World.Money;
            Do(aya, ActionKind.BuyBasket, BasketOf(1, ("partie", 2)));
            Assert.That(aya.World.Money, Is.EqualTo(money - 2 * Shop.FindGood("partie").Price));
            Do(aya, ActionKind.BuyBasket, BasketOf(2, ("riz", 1)));
            Assert.That(aya.World.Bag.Items, Has.Count.EqualTo(2), "le riz se vend à l'hypermarché, pas ici");
            Do(aya, ActionKind.UseGood, "partie");
            Assert.That(aya.World.Bag.Items, Has.Count.EqualTo(1));

            StandAt(Find(place => place.Lift == LiftKind.EscalatorDown && place.Use == PlaceUse.Lift));
            now = now.AddSeconds(4);
            aya.Player.ChasedUntil = new DateTimeOffset(now).ToUnixTimeMilliseconds() + 30000;
            Do(aya, ActionKind.TakeLift);
            Assert.That(plan.LevelOf(Here().Y), Is.EqualTo(1), "on ne sème pas la police par l'escalator");
            aya.Player.ChasedUntil = 0;
            Do(aya, ActionKind.TakeLift);
            Assert.That(plan.LevelOf(Here().Y), Is.EqualTo(0));

            // Un magasin dans le centre : on en ressort dans la galerie, puis dans la rue.
            StandAt(Find(place => place.Name == StoreLooks.Of("rond_point_hyper").Name && place.Use == PlaceUse.EnterShop));
            Do(aya, ActionKind.EnterShop);
            Assert.That(aya.Player.District.Commune.Id, Does.StartWith("magasin-rond_point_hyper"));
            Stand(aya, PlaceUse.LeaveShop);
            Do(aya, ActionKind.LeaveShop);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(plan.CommuneId));
            Stand(aya, PlaceUse.LeaveShop);
            Do(aya, ActionKind.LeaveShop);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("marcory"));
            Do(aya, ActionKind.UseGood, "partie");
            Assert.That(aya.World.Bag.Items, Has.Count.EqualTo(1), "à jouer sur place");
        }

        [Test]
        public void NobodyWalksOutOfAShop_ThroughTheWalls()
        {
            foreach (Shop shop in Shop.All.GroupBy(shop => shop.PlanId).Select(group => group.First()))
            {
                StreetMap plan = StreetMap.Of(shop.PlanId);
                float door = plan.Places.First(place => place.Use == PlaceUse.LeaveShop).Entrance.Y;
                for (float x = 0.5f; x < plan.Width; x++)
                    Assert.That(plan.FindPath(plan.Spawn, new MapPoint(x, door - 2.6f)), Is.Null, $"{shop.PlanId} : {x}, devant la porte");
                for (float y = 0.5f; y < plan.Depth; y++)
                {
                    Assert.That(plan.FindPath(plan.Spawn, new MapPoint(0.5f, y)), Is.Null, $"{shop.PlanId} : à l'ouest, {y}");
                    Assert.That(plan.FindPath(plan.Spawn, new MapPoint(plan.Width - 0.5f, y)), Is.Null, $"{shop.PlanId} : à l'est, {y}");
                }
            }
        }

        [Test]
        public void Markets_HaveStairs_AndPricesToDiscuss()
        {
            GoToHour(10);
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.FastTravel, "adjame");
            void StandAt(string name) => aya.Player.Walk = Walk.Standing(StreetMap.Of(aya.Player.District.Commune.Id).Places.First(place => place.Name == name).Entrance, new DateTimeOffset(now).ToUnixTimeMilliseconds());
            StandAt("Foroum des Marchés");
            Do(aya, ActionKind.EnterShop);
            StreetMap plan = StreetMap.Of(aya.Player.District.Commune.Id);
            Assert.That(plan.Levels, Is.EqualTo(3));
            Assert.That(plan.Places.Any(place => place.Lift == LiftKind.StairsUp && place.Use == PlaceUse.Lift), Is.True);

            // L'étiquette laisse de la marge ; la moitié du prix ne passe jamais du premier coup sous le plancher.
            Good fish = Shop.FindGood("capitaine");
            int label = PriceOf(aya, fish.Id);
            Assert.That(label, Is.GreaterThan(fish.Price));
            Do(aya, ActionKind.Haggle, fish.Id, label * 9 / 10);
            Assert.That(PriceOf(aya, fish.Id), Is.EqualTo(label), "loin de l'étal, personne ne répond");
            StandAt("Poisson Bien Réveillé");
            Do(aya, ActionKind.Haggle, fish.Id, label * 9 / 10);
            int price = PriceOf(aya, fish.Id);
            Assert.That(price, Is.EqualTo(label * 9 / 10));
            Do(aya, ActionKind.Haggle, "montre", 100);

            StandAt("Poisson Bien Réveillé, caisse");
            int money = aya.World.Money;
            Do(aya, ActionKind.BuyBasket, new Basket { Ticket = 1, Total = price, Lines = { [fish] = 1 } }.Write());
            Assert.That(aya.World.Money, Is.EqualTo(money - price));

            // À l'étage, la friperie ; en sortant, on revient au marché.
            StreetPlace up = plan.Places.First(place => place.Lift == LiftKind.StairsUp && place.Use == PlaceUse.Lift);
            aya.Player.Walk = Walk.Standing(up.Entrance, new DateTimeOffset(now).ToUnixTimeMilliseconds());
            Do(aya, ActionKind.TakeLift);
            StandAt("Friperie Yougou-Yougou");
            Do(aya, ActionKind.EnterShop);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("friperie_adjame"));
            Stand(aya, PlaceUse.LeaveShop);
            Do(aya, ActionKind.LeaveShop);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(plan.CommuneId));
        }

        static int PriceOf(Phone phone, string id)
        {
            PacketReader last = phone.All(ServerMessage.Shelves).Last();
            for (int count = last.Byte(); count > 0; count--)
            {
                string good = last.Text();
                int price = last.Int();
                last.Int();
                if (good == id) return price;
            }
            return -1;
        }

        /// <summary>Un point d'arrivée par niveau, en montant par les escalators, l'ascenseur ou les deux.</summary>
        static List<MapPoint> Landings(StreetMap plan)
        {
            var starts = new List<MapPoint> { plan.Spawn };
            for (int i = 0; i < starts.Count; i++)
                foreach (StreetPlace lift in plan.Places.Where(place => place.Use == PlaceUse.Lift && plan.FindPath(starts[i], place.Entrance) != null))
                    for (int level = 0; level < plan.Levels; level++)
                    {
                        MapPoint target = lift.Lift == LiftKind.Elevator ? new MapPoint(lift.Entrance.X, lift.Entrance.Y + (level - plan.LevelOf(lift.Entrance.Y)) * plan.LevelDepth) : lift.Target;
                        if (!starts.Any(start => plan.FindPath(start, target) != null)) starts.Add(target);
                    }
            return starts;
        }

        [Test]
        public void ClothesShops_AreReachable_EverywhereInside()
        {
            foreach (Shop shop in Shop.All)
            {
                StreetMap plan = StreetMap.Of(shop.PlanId);
                List<MapPoint> starts = Landings(plan);
                Assert.That(starts.Count, Is.EqualTo(plan.Levels), $"{shop.Name} : tous les niveaux, et seulement par là");
                foreach (StreetPlace place in plan.Places)
                    Assert.That(starts.Any(start => plan.FindPath(start, place.Entrance) != null), Is.True, $"{shop.Name} : {place.Name} {place.Entrance.X} {place.Entrance.Y}");
                foreach (Aisle aisle in shop.Aisles) Assert.That(plan.Places.Any(place => place.AisleId == aisle.Id), Is.True, aisle.Id);
                StreetMap street = StreetMap.Of(shop.CommuneId);
                StreetPlace door = street.Places.First(place => place.Name == shop.PlaceName && place.Use == PlaceUse.EnterShop);
                Assert.That(Landings(street).Any(start => street.FindPath(start, door.Entrance) != null), Is.True, shop.PlaceName);
            }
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
        public void UriMotor_IsOpenedByTheServer()
        {
            Phone aya = JoinStreet("Aya");
            GetLicence(aya);
            BuyPhone(aya);
            int cash = CarLoan.Encode(1, false, 0, 0);
            aya.World.Wave.Receive(90000000, "ami", "Awa");
            Wait(5);
            Do(aya, ActionKind.BuyCar, "neufsansonze", cash);
            Do(aya, ActionKind.RentCar, "neufsansonze", 1);
            Assert.That(aya.World.Garage.Car, Is.Null, "une demande forgée ne passe pas avant l'ouverture");
            aya.World.Wave.Receive(20000000, "ami", "Awa");
            Wait(5);
            Assert.That(aya.World.Garage.HasMotor);
            int before = aya.World.Funds, number = ++aya.Actions;
            Do(aya, ActionKind.BuyCar, "neufsansonze", cash, number);
            Do(aya, ActionKind.BuyCar, "neufsansonze", cash, number);
            Assert.That(before - aya.World.Funds, Is.EqualTo(85000000), "un double appui ne paie qu'une fois");
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar.Riders.Length, Is.EqualTo(2));
            Assert.That(aya.Player.OwnCar.Color, Is.EqualTo(1));
            aya.Player.Walk.At(new DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint feet, out _);
            Assert.That(StreetMap.Distance(feet, aya.Player.OwnCar.State.Place), Is.GreaterThan(2.7f), "pas garée sur elle");
        }

        [Test]
        public void SeizedOrReturnedCar_LeavesTheStreet()
        {
            Phone aya = JoinStreet("Aya");
            GetLicence(aya);
            aya.World.EarnSale(CarModel.Find("desire").RentPrice, "Test");
            Do(aya, ActionKind.RentCar, "desire");
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Not.Null);
            Do(aya, ActionKind.ReturnCar);
            Assert.That(aya.Player.OwnCar, Is.Null);
            Assert.That(aya.World.Garage.Car, Is.Null);
            Do(aya, ActionKind.TakeCar);
            Assert.That(aya.Player.OwnCar, Is.Null, "plus rien à sortir");
        }

        /// <summary>Demandé le 2 janvier 2027 : sans garage, la dernière voiture conduite attend devant la maison, et les voisins la voient.</summary>
        [Test]
        public void LastCar_WaitsInFrontOfTheHouse_EvenWhenHeIsHome()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            GetCar(aya);
            Do(aya, ActionKind.GoHome);
            Car parked = aya.Player.OwnCar;
            Assert.That(parked, Is.Not.Null, "elle reste dehors");
            Assert.That(parked.IsAtHome);
            Assert.That(koffi.All(ServerMessage.CarHere).Last().Text(), Is.EqualTo(aya.Id), "le voisin la voit");

            // Une deuxième voiture : elle la prend en sortant, et la première laisse la place.
            aya.World.EarnSale(6000000, "Test");
            Do(aya, ActionKind.BuyCar, "desire", CarLoan.Encode(2, true, 0, 0));
            Assert.That(aya.World.Garage.Count, Is.EqualTo(2), LastNotice(aya));
            Assert.That(aya.World.Garage.Car.Id, Is.EqualTo("desire"));
            Do(aya, ActionKind.UseCar, "", 0);
            Assert.That(aya.Player.Instance, Is.Not.Null, "elle est sortie");
            Assert.That(aya.Player.OwnCar.Model.Id, Is.EqualTo("expresso"));
            Wait(2);
            Assert.That(aya.All(ServerMessage.Life).Last().Life().garage.others.Single().car, Is.EqualTo("desire"), "son téléphone le sait");
            Assert.That(aya.Player.Instance.Cars.Count(car => car.Owner == aya.Player), Is.EqualTo(1), "une seule dans la rue");
        }

        [Test]
        public void LastCar_IsReallyInFrontOfTheDoor()
        {
            int all = 0, far = 0;
            CarModel model = CarModel.Find("karite");
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap street = StreetMap.Of(commune.Id);
                foreach (Plot plot in Plots.Of(street))
                {
                    all++;
                    if (StreetMap.Distance(Roads.Of(commune.Id).ParkNear(plot.Door, model).Place, plot.Door) > GameServer.RoadsideMeters && GameServer.BesideDoor(street, plot, model) == null) far++;
                }
            }
            TestContext.Out.WriteLine($"{far} maisons sur {all} sans place devant");
            Assert.That(far, Is.LessThan(all / 10), $"{far} sur {all}");
        }

        [Test]
        public void Chat_KeepsEmojis_ButNoHiddenLetters()
        {
            ChatFilter filter = ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt"));
            foreach (string text in new[] { "On dit quoi 😂😂", "🇨🇮 Babi ❤️‍🔥", "👍🏾", "🤷🏾‍♂️ je sais pas" }) Assert.That(filter.Clean(text), Is.EqualTo(text));
            Assert.That(filter.Clean("a\u200db\u200bc"), Is.EqualTo("abc"));
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.Say, "Bonsoir 👋🏾🇨🇮");
            Assert.That(aya.Chats.Last(), Is.EqualTo("Bonsoir 👋🏾🇨🇮"));
        }

        /// <summary>Un téléphone et une puce : les grosses sommes sont payées sur La Vague.</summary>
        static void BuyPhone(Phone phone)
        {
            if (phone.World.Wave.IsOpen) return;
            phone.World.Earn(100000);
            phone.World.Phone.BuyHandset(Handset.Find("occasion"));
            Assert.That(phone.World.Phone.BuySim(Operator.All[0]));
        }

        /// <summary>Permis en poche et voiture achetée, garée dans la rue.</summary>
        void GetCar(Phone phone)
        {
            Garage garage = phone.World.Garage;
            BuyPhone(phone);
            phone.World.EarnSale(6000000, "Test");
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
            for (int i = 0; i < 150 && phone.Player.Boarding != null; i++) Wait(1);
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
            // Le pilote vise le premier point de son trajet : on ne lui donne que la fin.
            var pilot = new Pilot(path[start..]);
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
                int before = koffi.World.Funds, paid = aya.World.Funds;
                CrossTo(koffi, ends[turn], ref step);
                Assert.That(koffi.World.Funds, Is.EqualTo(before), "rien avant l'arrivée");
                ParkAt(koffi, TripOf(koffi).Target);
                Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Rating));
                Assert.That(aya.World.Funds, Is.EqualTo(paid - offer.Price));
                Assert.That(koffi.World.Funds, Is.EqualTo(before + (offer.Gain >> turn)));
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
            int hers = aya.World.Funds, his = koffi.World.Funds;
            server.Disconnect(koffi.Player, koffi);
            WaitFor(() => TripOf(aya).CarId.StartsWith(RemotePlayer.NpcPrefix), 15, "une autre voiture prend le relais");
            Assert.That(aya.Player.Car, Is.Null);
            Assert.That(aya.World.Funds, Is.EqualTo(hers), "elle ne paie pas la course perdue");
            Assert.That(koffi.World.Funds, Is.EqualTo(his));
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
            int hers = aya.World.Funds, his = koffi.World.Funds;
            World world = aya.World;
            if (stepsOut) Do(aya, ActionKind.LeaveCar);
            else server.Disconnect(aya.Player, aya);
            WaitFor(() => koffi.World.Funds > his, 15, "la course est payée quand même");
            Assert.That(world.Funds, Is.EqualTo(hers - offer.Price));
            Assert.That(koffi.World.Funds, Is.EqualTo(his + offer.Gain));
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
            int before = koffi.World.Funds, step = 0;
            // Le péage du pont sort de la poche du chauffeur.
            string at = "yopougon";
            foreach (string next in Roads.Between("yopougon", offer.To))
            {
                before -= Roads.Toll(at, next);
                at = next;
                CrossTo(koffi, next, ref step);
            }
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
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Riding), "pas encore livré");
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
                // Une seconde de grâce après l'orange : on la laisse passer.
                now = now.AddSeconds(1);
                aya.Player.Car.State = before;
                aya.Player.Car.Time = new DateTimeOffset(now).ToUnixTimeMilliseconds();
                aya.Player.Instance.Officers.Clear();
                if (isSeen) aya.Player.Instance.Officers.Add(new Officer { Id = "essai", Look = new PlayerLook(), Walk = Walk.Standing(new MapPoint(before.X + ahead.Y * 8f, before.Y - ahead.X * 8f), 0) });
                int money = aya.World.Funds;
                for (int packets = 0; packets < 5; packets++)
                {
                    var packet = new PacketWriter(ClientMessage.Drive).Add(step + 1).Add((byte)4);
                    for (int i = 0; i < 4; i++) packet.Add((byte)100).Add((byte)0);
                    step += 4;
                    now = now.AddSeconds(0.2);
                    server.Receive(aya.Player, Read(packet));
                }
                Assert.That(StreetMap.Distance(aya.Player.Car.State.Place, before.Place), Is.GreaterThan(3f), "elle passe la ligne");
                Assert.That(aya.World.Funds < money, Is.EqualTo(isSeen), isSeen ? "l'amende" : "personne n'a vu");
            }
        }

        [Test]
        public void RedLight_PassedAtAWalk_CountsOnceItGoesOn()
        {
            CarModel model = CarModel.Find("desire");
            CarState car = BeforeALight("yopougon", model, out Crossing crossing, out bool isAlongX);
            MapPoint ahead = CarState.Direction(car.Heading);
            long red = 0;
            while (crossing.LightFor(isAlongX, red) == LightColor.Red) red += 100;
            while (crossing.LightFor(isAlongX, red) != LightColor.Red) red += 100;
            red += 1500;
            bool isCreeping = false;
            car.Speed = 0.8f;
            for (int i = 0; i < 400 && !isCreeping; i++)
            {
                CarState before = car;
                car.X += ahead.X * 0.05f;
                car.Y += ahead.Y * 0.05f;
                Assert.IsFalse(Crossing.IsRunningRed("yopougon", before, car, model, red, ref isCreeping), "au pas, rien");
            }
            Assert.IsTrue(isCreeping, "le nez est passé");
            CarState faster = car;
            faster.Speed = 3f;
            bool again = isCreeping;
            Assert.IsTrue(Crossing.IsRunningRed("yopougon", car, faster, model, red, ref isCreeping), "il repart au rouge");
            while (crossing.LightFor(isAlongX, red) == LightColor.Red) red += 100;
            Assert.IsFalse(Crossing.IsRunningRed("yopougon", car, faster, model, red, ref again), "au vert, il a le droit");
        }

        [TestCase("plateau")]
        [TestCase("yopougon")]
        [TestCase("cocody")]
        [TestCase("marcory")]
        [TestCase("treichville")]
        [TestCase("koumassi")]
        [TestCase("bingerville")]
        public void StopLines_StayClearOfZebras(string communeId)
        {
            StreetMap street = StreetMap.Of(communeId);
            int pulled = 0;
            foreach (Crossing light in Crossing.Of(communeId))
                foreach (Side side in new[] { Side.West, Side.East, Side.South, Side.North })
                {
                    if (!light.HasArm(side)) continue;
                    if (light.LineBefore(side) > Crossing.LineMeters) pulled++;
                    bool isAlongX = side == Side.West || side == Side.East;
                    float line = light.LineBefore(side);
                    float at = side == Side.West ? light.MinX - line : side == Side.East ? light.MaxX + line : side == Side.South ? light.MinY - line : light.MaxY + line;
                    float x = isAlongX ? at : (light.MinX + light.MaxX) / 2f, y = isAlongX ? (light.MinY + light.MaxY) / 2f : at;
                    foreach (StreetProp prop in street.Props)
                    {
                        if (prop.Model != Crossing.Zebra) continue;
                        MapPoint local = prop.ToLocal(x, y);
                        Assert.That(Math.Abs(local.X) > prop.Size.X / 2f || Math.Abs(local.Y) > prop.Size.Y / 2f, side + " : la ligne est sur le passage");
                    }
                }
            // À Yopougon et à Bingerville, les passages sont déjà loin des feux : aucune ligne à reculer.
            if (communeId != "yopougon" && communeId != "bingerville") Assert.That(pulled, Is.GreaterThanOrEqualTo(1));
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
                    float deep = (isAlongX ? light.MaxX - light.MinX : light.MaxY - light.MinY) / 2f + light.LineBefore(side) + model.HalfLength + 0.6f;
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
            aya.World.EarnSale(3000000, "Test");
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

            // La recette du jour est faite : personne ne monte plus, même après une reconnexion, jusqu'au lendemain.
            GuestTakings takings = koffi.Player.Account.Guests;
            Assert.That(takings.Earned, Is.EqualTo(people * Fares.Street(Service.Gbaka, 1)));
            takings.Earned = Fares.GuestLimit(Service.Gbaka);
            Do(koffi, ActionKind.StartLine, "yopougon");
            Assert.That(koffi.Player.OwnCar.Line, Is.Null);
            Assert.That(LastNotice(koffi), Does.Contain("recette"));
            takings.Day--;
            Do(koffi, ActionKind.StartLine, "yopougon");
            Assert.That(koffi.Player.OwnCar.Line, Is.Not.Null, "un nouveau jour");
        }

        [Test]
        public void Guests_StopCalling_OnceTheDayIsMade_ButPlayersDoNot()
        {
            Phone koffi = JoinDriver("Koffi"), aya = Equip(JoinStreet("Aya"));
            koffi.Player.Account.Guests = new GuestTakings { Day = koffi.World.Clock.Day, Earned = Fares.GuestLimit(Service.UriGo) };
            for (int i = 0; i < 45; i++)
            {
                Wait(1);
                Assert.That(koffi.Player.Offered, Is.Null);
            }
            Assert.That(koffi.All(ServerMessage.Notice).Count(packet => packet.Text().Contains("recette")), Is.EqualTo(1), "dit une seule fois");
            Do(aya, ActionKind.OrderRide, "attecoube");
            Wait(1);
            Assert.That(koffi.Player.Offered?.Client, Is.EqualTo(aya.Player));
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

            Do(koffi, ActionKind.StartLine, "Galaxie Yop");
            RemoteTrip line = TripOf(koffi);
            Assert.That(line.IsLine);
            Assert.That(line.TargetCommuneId, Is.EqualTo("yopougon"));
            Assert.That(koffi.Player.Instance.Npcs, Is.Not.Empty, "des gens attendent");
            string start = line.From;
            Car car = koffi.Player.OwnCar;
            car.State = new CarState { X = line.Target.X, Y = line.Target.Y, Heading = car.State.Heading };
            WaitFor(() => TripOf(koffi).Aboard > 0, 6, "ils montent");
            int people = TripOf(koffi).Aboard, before = koffi.World.Money;
            car.State = Roads.Of("yopougon").ParkNear(WoroWoro.Find("yopougon", "Galaxie Yop").Entrance, car.Model);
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
            Do(aya, ActionKind.TakeTransport, "Galaxie Yop", (int)Service.WoroWoro);
            Assert.That(TripOf(aya).Phase, Is.EqualTo(TripPhase.Queue));
            Wait(Fares.Wait(Service.WoroWoro) + 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"));
            aya.Player.Walk.At(new DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint place, out _);
            Assert.That(StreetMap.Distance(place, WoroWoro.Find("yopougon", "Galaxie Yop").Entrance), Is.LessThan(1f));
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
            Do(koffi, ActionKind.StartLine, "Galaxie Yop");
            Equip(koffi);
            Do(koffi, ActionKind.SetWorking, "", 1);
            Assert.That(koffi.Player.IsWorking, Is.False, "UriGo ne prend pas les woro-woros");
            Do(koffi, ActionKind.LeaveCar);
            Wait(0.25);
            Assert.That(TripOf(koffi), Is.Null);
            Assert.That(koffi.Player.Instance.Npcs, Is.Empty);
        }

        // ---------------------------------------------------------------- Commerces

        static Facade ShopSeenBy(Phone phone, Phone owner) => phone.All(ServerMessage.Facade).Select(packet => packet.Facade()).LastOrDefault(shop => shop.Id == owner.Id && shop.IsBusiness);

        void StandAt(Phone phone, MapPoint place) => phone.Player.Walk = Walk.Standing(place, new DateTimeOffset(now).ToUnixTimeMilliseconds());

        [Test]
        public void Business_IsBoughtOnce_SeenByAll_AndRunOnTheSpot()
        {
            Phone aya = JoinStreet("Aya"), awa = JoinStreet("Awa");
            BuyPhone(aya);
            Do(aya, ActionKind.BuyBusiness, "lavage yopougon");
            Assert.That(aya.World.Businesses.Owned, Is.Empty, "une demande forgée ne passe pas avant l'ouverture");
            aya.World.EarnSale(20000000, "Vente");
            Wait(5);
            Assert.That(aya.World.Businesses.IsOpen);
            foreach (string forged in new[] { "", "lavage", "lavage nulle-part", "rien yopougon", "lavage yopougon x" })
                Assert.DoesNotThrow(() => Do(aya, ActionKind.BuyBusiness, forged));
            Assert.That(aya.World.Businesses.Owned, Is.Empty);

            int before = aya.World.Wave.Balance, number = ++aya.Actions;
            Do(aya, ActionKind.BuyBusiness, "lavage yopougon", 0, number);
            Do(aya, ActionKind.BuyBusiness, "lavage yopougon", 0, number);
            Do(aya, ActionKind.BuyBusiness, "lavage yopougon");
            Assert.That(before - aya.World.Wave.Balance, Is.EqualTo(4500000), "payé une seule fois");
            Facade shop = ShopSeenBy(awa, aya);
            Assert.That(shop, Is.Not.Null);
            Assert.That(shop.BusinessId, Is.EqualTo("lavage"));
            Assert.That(aya.Player.Instance.Houses.ContainsKey(shop.Plot), Is.False, "chacun sa parcelle");

            // De loin, rien ne se passe ; devant, la caisse se vide.
            StreetMap street = StreetMap.Of("yopougon");
            MapPoint door = Plots.Of(street)[shop.Plot].Door;
            Business wash = aya.World.Businesses.Find("lavage");
            wash.till = 1000;
            StandAt(aya, Plots.Of(street).OrderByDescending(plot => StreetMap.Distance(plot.Door, door)).First().Door);
            Do(aya, ActionKind.CollectBusiness, "lavage");
            Assert.That(wash.till, Is.EqualTo(1000));
            StandAt(aya, door);
            Do(aya, ActionKind.CollectBusiness, "lavage");
            Assert.That(wash.till, Is.Zero);
            Do(aya, ActionKind.StockBusiness, "lavage", 30);
            Assert.That(wash.stock, Is.EqualTo(30));

            // Celui qui arrive le voit, celui qui est bloqué non.
            Phone yao = JoinStreet("Yao");
            Assert.That(ShopSeenBy(yao, aya), Is.Not.Null);
            Do(aya, ActionKind.Block, awa.Id);
            Assert.That(awa.All(ServerMessage.Facade).Select(packet => packet.Facade()).Last(house => house.Plot == shop.Plot).Id, Is.Empty);

            // Le téléphone reçoit le commerce tel qu'il est, et un autre joueur ne peut pas y toucher.
            Business copy = aya.All(ServerMessage.Life).Last().Life().businesses.Single();
            Assert.That((copy.kindId, copy.stock, copy.communeId), Is.EqualTo(("lavage", 30, "yopougon")));
            Do(yao, ActionKind.SellBusiness, "lavage");
            Assert.That(aya.World.Businesses.Owned.Count, Is.EqualTo(1));

            Do(aya, ActionKind.SellBusiness, "lavage");
            Assert.That(aya.World.Businesses.Owned, Is.Empty);
            Assert.That(yao.All(ServerMessage.Facade).Last().Facade().Id, Is.Empty);
        }

        [Test]
        public void Business_SurvivesARestart()
        {
            Phone aya = JoinStreet("Aya");
            BuyPhone(aya);
            aya.World.EarnSale(20000000, "Vente");
            Wait(5);
            Do(aya, ActionKind.BuyBusiness, "maquis yopougon");
            Do(aya, ActionKind.SetManager, "maquis", 1);
            string id = aya.Id;
            server.Disconnect(aya.Player, aya);
            server = NewServer();
            Account again = server.FindByToken(aya.Token);
            Assert.That(again.Id, Is.EqualTo(id));
            Phone back = Join("Aya", aya.Token);
            Business business = back.World.Businesses.Find("maquis");
            Assert.That(business, Is.Not.Null);
            Assert.That(business.hasManager);
        }

        [Test]
        public void Job_CanBeLeft()
        {
            Phone aya = JoinStreet("Aya");
            aya.World.TakeJob(Job.All.First(job => aya.World.WhyCannotTake(job) == null));
            Do(aya, ActionKind.QuitJob);
            Assert.That(aya.World.Job, Is.Null);
        }

        [Test]
        public void OldAccount_FromBeforeTheMerge_StillOpens()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            int money = aya.World.Money, furniture = aya.World.Furniture.Count;
            server.Disconnect(aya.Player, aya);

            // Le même compte, sans rien de ce que les maisons de luxe, les commerces, l'hôpital, le caractère et le quartier ont ajouté.
            string file = Directory.GetFiles(Path.Combine(folder, "comptes"), "*.json").Single();
            var account = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file)).AsObject();
            var life = account["Life"].AsObject();
            foreach (string added in new[] { "traits", "isPassive", "feelings", "workBonus", "dream", "dreamSteps", "dreamsLived", "perks", "joy", "treatDay", "bonds", "quarter", "awayWith",
                "homeParts", "extension", "extensionUntil", "stairs", "lift", "hasBusinesses", "businesses", "hungryMinutes", "hospitalDebt", "hospitalPaid", "isWakingUp" })
                Assert.That(life.Remove(added), added);
            Assert.That(life["wave"].AsObject().Remove("best"));
            foreach (var item in life["furniture"].AsArray()) Assert.That(item.AsObject().Remove("shade"));
            life["friendship"] = 30;
            File.WriteAllText(file, account.ToJsonString());

            GameServer restarted = NewServer();
            Phone back = Join("", aya.Token, restarted);
            Assert.That(back.World.Money, Is.EqualTo(money));
            Assert.That(back.World.Furniture, Has.Count.EqualTo(furniture));
            Assert.That(back.World.Traits.AreChosen, Is.False);
            Assert.That(back.World.Hospital.Debt, Is.Zero);
            Assert.That(back.World.Neighbours.Closest.Friendship, Is.GreaterThan(0), "l'amitié du quartier est gardée");
            World shown = Mirror(back);
            Assert.That(shown.Furniture, Has.Count.EqualTo(furniture));
            Do(back, ActionKind.ChooseTraits, "drole,tetu,melomane", on: restarted);
            Assert.That(back.World.Traits.AreChosen);
        }

        // ---------------------------------------------------------------- Hôpital

        /// <summary>Plus que quelques secondes avant l'évanouissement.</summary>
        static void Starve(Phone phone)
        {
            SaveData life = phone.World.Save();
            life.needs[(int)NeedType.Hunger] = 0f;
            life.hungryMinutes = Hospital.FatalMinutes - 0.5f;
            phone.World.ShowLife(life);
        }

        [Test]
        public void Hospital_BringsThePlayerHome_AndTheBillWaitsForHim()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            aya.World.TrySpend(aya.World.Money - 100000);
            Starve(aya);
            koffi.Packets.Clear();
            Wait(3);
            Assert.That(aya.Player.Instance, Is.Null);
            Assert.That(aya.World.IsOutside, Is.False);
            Assert.That(koffi.All(ServerMessage.PlayerGone), Has.Count.EqualTo(1));
            Assert.That(aya.World.Hospital.Debt, Is.EqualTo(150000));

            server.Disconnect(aya.Player, aya);
            Wait(60);
            GameServer restarted = NewServer();
            Phone back = Join("", aya.Token, restarted);
            SaveData seen = back.All(ServerMessage.Life).Last().Life();
            Assert.That(seen.isWakingUp, "l'écran revient après une coupure");
            Assert.That((seen.hospitalPaid, seen.hospitalDebt), Is.EqualTo((100000, 150000)));
            Do(back, ActionKind.GoOut, on: restarted);
            Assert.That(back.Player.Instance, Is.Null, "la facture d'abord");
            Do(back, ActionKind.LeaveHospital, on: restarted);
            Assert.That(back.All(ServerMessage.Life).Last().Life().isWakingUp, Is.False);

            Do(back, ActionKind.PayHospital, on: restarted);
            Assert.That(back.World.Hospital.Debt, Is.EqualTo(150000), "pas de quoi payer");
            back.World.Earn(400000);
            int money = back.World.Money;
            Do(back, ActionKind.PayHospital, on: restarted);
            Do(back, ActionKind.PayHospital, number: back.Actions, on: restarted);
            Do(back, ActionKind.PayHospital, on: restarted);
            Assert.That(back.World.Hospital.Debt, Is.Zero);
            Assert.That(back.World.Money, Is.EqualTo(money - 150000), "payé une seule fois");
        }

        [Test]
        public void Hospital_DoesNotClearAWantedPlayer()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            BecomeWanted(aya);
            Do(aya, ActionKind.GoOut);
            int wanted = aya.World.Law.Wanted;
            aya.Player.ChasedUntil = new DateTimeOffset(now).ToUnixTimeMilliseconds() + 30000;
            Starve(aya);
            Wait(3);
            Assert.That(aya.World.Hospital.IsWakingUp);
            Assert.That(aya.Player.Instance, Is.Null);
            Assert.That(aya.Player.IsChased, Is.False);
            Assert.That(aya.World.Law.Wanted, Is.EqualTo(wanted), "la police le cherche toujours");
        }

        [Test]
        public void Hospital_LeavesTheCarAndTheFriendsHouse()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Befriend(aya, koffi);
            GetCar(aya);
            Car car = aya.Player.OwnCar;
            Board(koffi, aya, false);
            Board(aya, aya, true);
            Starve(aya);
            Wait(3);
            Assert.That(aya.Player.Car, Is.Null);
            Assert.That(aya.Player.Instance, Is.Null);
            Assert.That(car.Driver, Is.Null);
            Assert.That(aya.World.Garage.Car, Is.Not.Null, "on garde tout");
            Assert.That(koffi.Player.Instance, Is.Not.Null, "le passager reste dans la rue");

            Do(koffi, ActionKind.LeaveCar);
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.SameAs(aya.Player));
            Starve(koffi);
            Wait(3);
            Assert.That(koffi.Player.Host, Is.Null);
            Assert.That(aya.World.VisitorCount, Is.Zero);
        }

        [Test]
        public void Hospital_WithoutAHome_EndsInTheStreet()
        {
            Phone aya = Join("Aya");
            Starve(aya);
            Wait(3);
            Assert.That(aya.World.Hospital.IsWakingUp);
            Assert.That(aya.Player.Instance, Is.Not.Null);
            Do(aya, ActionKind.LeaveHospital);
            Do(aya, ActionKind.GoHome);
            Assert.That(aya.Player.Instance, Is.Null, "il peut chercher un logement");
        }
    }
}
