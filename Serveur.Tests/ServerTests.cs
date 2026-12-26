using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public class ServerTests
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

        GameServer NewServer() => new GameServer(new FileStore(folder), ChatFilter.FromFile(
            Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now);

        static PacketReader Read(PacketWriter packet)
        {
            byte[] data = packet.ToArray();
            return new PacketReader(data, data.Length);
        }

        Phone Join(string name, string token = "", GameServer on = null)
        {
            var phone = new Phone();
            phone.Player = (on ?? server).Connect(phone, Read(new PacketWriter(ClientMessage.Hello).Add(Protocol.Version).Add(token)
                .Add(name).Add("diplome").Add(new PlayerLook())));
            if (phone.Player == null) return phone;
            PacketReader welcome = phone.All(ServerMessage.Welcome)[0];
            welcome.Text();
            welcome.Text();
            string issued = welcome.Text();
            phone.Token = issued.Length > 0 ? issued : token;
            phone.Actions = phone.Player.Account.LastAction;
            return phone;
        }

        void Do(Phone phone, ActionKind kind, string text = "", int value = 0, int? number = null) =>
            server.Receive(phone.Player, Read(new PacketWriter(ClientMessage.Action).Add(number ?? ++phone.Actions).Add((byte)kind).Add(text).Add(value)));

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
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Assert.That(aya.All(ServerMessage.PlayerHere), Has.Count.EqualTo(2));
            Assert.That(koffi.All(ServerMessage.PlayerHere), Has.Count.EqualTo(2));

            server.Receive(aya.Player, Read(new PacketWriter(ClientMessage.Move).Add(45f).Add(8f)));
            PacketReader walk = koffi.All(ServerMessage.PlayerWalks).Single();
            Assert.That(walk.Text(), Is.EqualTo(aya.Id));
            Assert.That(walk.Walk().End.X, Is.EqualTo(45f));
        }

        [Test]
        public void Walk_IsLimitedInSpace_AndSpeed()
        {
            Phone aya = Join("Aya");
            Walk before = aya.Player.Walk;
            foreach ((float x, float y) in new[] { (-5f, 3f), (1000f, 3f), (float.NaN, 3f), (24f, 13.6f) })
                server.Receive(aya.Player, Read(new PacketWriter(ClientMessage.Move).Add(x).Add(y)));
            Assert.That(aya.Player.Walk, Is.SameAs(before), "hors de la rue ou dans un parasol");

            server.Receive(aya.Player, Read(new PacketWriter(ClientMessage.Move).Add(55f).Add(8f)));
            now = now.AddSeconds(1);
            long time = new DateTimeOffset(now).ToUnixTimeMilliseconds();
            Assert.That(aya.Player.Walk.At(time, out MapPoint position, out _), Is.True);
            Assert.That(StreetMap.Distance(before.End, position), Is.LessThanOrEqualTo(Walk.MetersPerSecond + 0.01f));
        }

        [Test]
        public void Street_PathsAvoidObstacles()
        {
            var random = new Random(3);
            StreetMap street = StreetMap.Yopougon;
            int found = 0;
            for (int i = 0; i < 500; i++)
            {
                var a = new MapPoint((float)random.NextDouble() * 60f, (float)random.NextDouble() * 16f);
                var b = new MapPoint((float)random.NextDouble() * 60f, (float)random.NextDouble() * 16f);
                if (!street.IsFree(a) || !street.IsFree(b)) continue;
                var walk = new Walk(street.FindPath(a, b), 0);
                found++;
                for (long t = 0; walk.At(t, out MapPoint p, out _); t += 100) Assert.That(IsNearFree(p), $"{p.X} {p.Y}");
            }
            Assert.That(found, Is.GreaterThan(200));
        }

        /// <summary>Tolère de frôler un coin de quelques centimètres.</summary>
        static bool IsNearFree(MapPoint p) => new[] { -0.05f, 0f, 0.05f }.Any(dx => new[] { -0.05f, 0f, 0.05f }.Any(
            dy => StreetMap.Yopougon.IsFree(new MapPoint(p.X + dx, p.Y + dy))));

        [Test]
        public void Money_IsDecidedByTheServer_AndResentActionsCountOnce()
        {
            Phone aya = Join("Aya");
            int money = aya.World.Money;
            Do(aya, ActionKind.BuyGas, number: 1);
            Do(aya, ActionKind.BuyGas, number: 1);
            Assert.That(aya.World.Money, Is.EqualTo(money - World.GasPrice));

            Do(aya, ActionKind.MoveHome, "cocody", (int)HousingType.Villa, 2);
            Assert.That(aya.World.Commune.Id, Is.EqualTo("abobo"), "villa trop chère");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio, 3);
            Assert.That(aya.World.Commune.Id, Is.EqualTo("yopougon"));
            Assert.That(aya.World.Money, Is.EqualTo(money - World.GasPrice - 5 * 40000));
            Do(aya, ActionKind.MoveHome, "yopougon", 99, 4);
            Do(aya, ActionKind.BuyFurniture, "tv", -1, 5);
            Do(aya, ActionKind.AnswerEvent, "", 3, 6);
        }

        [Test]
        public void OfflineLife_ContinuesAndSurvivesARestart()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TakeJob, "banque");
            int money = aya.World.Money;
            server.Disconnect(aya.Player, aya);
            Wait(60);
            Assert.That(server.District.Instances, Is.Empty);

            now = now.AddHours(14);
            GameServer restarted = NewServer();
            Phone back = Join("", aya.Token, restarted);
            Assert.That(back.Player.Account.Name, Is.EqualTo("Aya"));
            Assert.That(back.World.DaysWorked, Is.InRange(8, 11));
            Assert.That(back.World.Money, Is.GreaterThan(money + 300000));
            Assert.That(back.World.Clock.TotalMinutes, Is.EqualTo(SharedTime.At(now)).Within(0.01));
        }

        [Test]
        public void ShortDisconnection_KeepsThePlaceAndThePosition()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Player before = aya.Player;
            server.Disconnect(aya.Player, aya);
            Wait(20);
            Assert.That(koffi.All(ServerMessage.PlayerGone), Is.Empty);
            Phone back = Join("", aya.Token);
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
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Befriend(aya, koffi);
            server.Disconnect(koffi.Player, koffi);
            Wait(60);
            for (int i = 0; i < 60; i++) Join("Voisin" + i);
            Assert.That(server.District.Instances, Has.Count.EqualTo(3));
            Assert.That(server.District.Instances.Max(i => i.Players.Count), Is.EqualTo(30));

            Phone back = Join("", koffi.Token);
            Assert.That(back.Player.Instance, Is.SameAs(aya.Player.Instance), "place gardée pour un ami");
        }

        [Test]
        public void Block_HidesBothWays()
        {
            Phone aya = Join("Aya"), lourd = Join("Lourd");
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
            Phone aya = Join("Aya"), koffi = Join("Koffi");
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
        public void WrongTokenOrVersion_IsRefused()
        {
            Assert.That(Join("Aya", "faux").Closed);
            var old = new Phone();
            Assert.That(server.Connect(old, Read(new PacketWriter(ClientMessage.Hello).Add(0))), Is.Null);
            Assert.That(old.All(ServerMessage.Refused), Has.Count.EqualTo(1));
        }
    }
}
