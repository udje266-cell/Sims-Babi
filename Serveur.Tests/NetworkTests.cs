using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Le vrai serveur et le vrai client du jeu, par le réseau.</summary>
    public class NetworkTests
    {
        const string Address = "127.0.0.1:18080";
        string folder;
        Process server;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Start();
        }

        [TearDown]
        public void TearDown()
        {
            Stop();
            Directory.Delete(folder, true);
        }

        void Start() => server = Process.Start(new ProcessStartInfo("dotnet",
            $"\"{Path.Combine(AppContext.BaseDirectory, "Serveur.dll")}\" --urls http://{Address} --donnees \"{folder}\"") { RedirectStandardOutput = true });

        void Stop()
        {
            server.Kill();
            server.WaitForExit();
        }

        static OnlineClient NewClient(string name) => new OnlineClient($"ws://{Address}/jeu", "", name, "diplome", new PlayerLook());

        static void Until(Func<bool> condition, string what, params OnlineClient[] clients)
        {
            var watch = Stopwatch.StartNew();
            while (true)
            {
                foreach (OnlineClient client in clients) client.Poll();
                if (condition()) return;
                Assert.That(watch.Elapsed.TotalSeconds, Is.LessThan(20), what);
                Thread.Sleep(10);
            }
        }

        [Test]
        public void TwoClients_WalkTalk_AndRecoverFromCuts()
        {
            using OnlineClient aya = NewClient("Aya"), koffi = NewClient("Koffi");
            Until(() => aya.Players.Count == 2 && koffi.Players.Count == 2, "se voir", aya, koffi);
            string token = aya.Token, id = aya.PlayerId;

            aya.MoveTo(new MapPoint(45f, 8f));
            Until(() => koffi.Players[id].Walk.End.X == 45f, "voir marcher", aya, koffi);
            koffi.Players[id].Walk.At(koffi.Now, out MapPoint seen, out _);
            aya.Players[id].Walk.At(aya.Now, out MapPoint own, out _);
            Assert.That(StreetMap.Distance(seen, own), Is.LessThan(0.5f), "même position sur les deux téléphones");

            // Coupure : les actions faites hors réseau partent au retour, une seule fois.
            int money = aya.Life.Money;
            aya.DropConnection();
            Until(() => !aya.IsConnected, "coupure", aya, koffi);
            aya.Do(ActionKind.BuyGas);
            string heard = null;
            koffi.ChatReceived += (_, text) => heard = text;
            aya.Do(ActionKind.Say, "je suis revenue");
            Until(() => heard == "je suis revenue" && aya.Life.Money < money, "reprise", aya, koffi);
            Assert.That(aya.Life.Money, Is.EqualTo(money - World.GasPrice));

            // Panne du serveur : tout le monde revient seul, avec le même compte.
            aya.Do(ActionKind.AskFriend, koffi.PlayerId);
            koffi.Do(ActionKind.AcceptFriend, id);
            Until(() => aya.Friends.Any(f => f.State == FriendState.Online), "amis", aya, koffi);
            Stop();
            Until(() => !aya.IsConnected && !koffi.IsConnected, "panne", aya, koffi);
            Start();
            Until(() => aya.IsConnected && koffi.IsConnected && aya.Players.Count == 2, "retour", aya, koffi);
            Assert.That(aya.Token, Is.EqualTo(token));
            Assert.That(aya.PlayerId, Is.EqualTo(id));
            Assert.That(aya.Friends.Single().Name, Is.EqualTo("Koffi"));
        }
    }
}
