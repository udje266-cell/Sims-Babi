using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Le vrai serveur et le vrai client du jeu, par le réseau.</summary>
    public class NetworkTests
    {
        const string Address = "127.0.0.1:18080", FakeGoogle = "127.0.0.1:18081";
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
            $"\"{Path.Combine(AppContext.BaseDirectory, "Serveur.dll")}\" --urls http://{Address} --donnees \"{folder}\" --Google:ClientId jeu --Google:ClientSecret secret "
            + $"--Google:AdressePublique http://{Address} --Google:AuthorizeUrl http://{FakeGoogle}/auth --Google:TokenUrl http://{FakeGoogle}/token") { RedirectStandardOutput = true });

        void Stop()
        {
            server.Kill();
            server.WaitForExit();
        }

        static OnlineClient NewClient(string name) => new OnlineClient($"ws://{Address}/jeu", "", name, new PlayerLook());

        /// <summary>Joueurs visibles, sans les policiers du serveur.</summary>
        static int Seen(OnlineClient client) => client.Players.Values.Count(player => !player.IsNpc);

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

        /// <summary>Une liste pleine dépasse la taille habituelle d'un paquet : elle doit arriver sans couper la connexion.</summary>
        [Test]
        public void TwoHundredFriends_ReachThePhone()
        {
            const int count = 200;
            using OnlineClient aya = NewClient("Aya");
            Until(() => aya.IsConnected && aya.Token.Length > 0 && aya.PlayerId != null, "connexion", aya);
            string token = aya.Token, id = aya.PlayerId;
            aya.Dispose();
            Thread.Sleep(300);
            Stop();
            var store = new FileStore(folder);
            Account me = store.Find(id);
            me.HasToldBirth = me.IsAdult = true;
            for (int i = 0; i < count; i++)
            {
                var friend = new Account { Id = Guid.NewGuid().ToString("N"), Name = $"Kouassi Jean-Baptiste Ouattara Coulibaly {i}", TokenHash = Guid.NewGuid().ToString("N"), Look = new PlayerLook(), HasToldBirth = true, IsAdult = true };
                friend.Friends.Add(id);
                store.Save(friend);
                me.Friends.Add(friend.Id);
                me.Talks[friend.Id] = new System.Collections.Generic.List<PrivateMessage> { new PrivateMessage { Text = new string('e', Protocol.MaxChatLength), At = i } };
            }
            store.Save(me);
            Start();
            using var phone = new OnlineClient($"ws://{Address}/jeu", token, "", new PlayerLook());
            Until(() => phone.Friends.Count == count, "liste d'amis", phone);
            phone.Do(ActionKind.SeeFriends);
            Until(() => phone.DetailsVersion > 0, "écran social", phone);
            foreach (Friend friend in phone.Friends) Assert.That(phone.DetailOf(friend.Id).Last.Text, Has.Length.EqualTo(FriendDetail.PreviewLength));
            Assert.That(phone.IsConnected);
        }

        [Test]
        public void TwoClients_WalkTalk_AndRecoverFromCuts()
        {
            using OnlineClient aya = NewClient("Aya"), koffi = NewClient("Koffi");
            foreach (OnlineClient client in new[] { aya, koffi })
            {
                client.Do(ActionKind.TellBirth, "", 19950317);
                client.Do(ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
                client.Do(ActionKind.GoOut);
            }
            Until(() => Seen(aya) == 2 && Seen(koffi) == 2, "se voir", aya, koffi);
            string token = aya.Token, id = aya.PlayerId;

            aya.MoveTo(new MapPoint(45f, 8f));
            Until(() => koffi.Players[id].Walk.End.X == 45f, "voir marcher", aya, koffi);
            koffi.Players[id].Walk.At(koffi.Now, out MapPoint seen, out _);
            aya.Players[id].Walk.At(aya.Now, out MapPoint own, out _);
            Assert.That(StreetMap.Distance(seen, own), Is.LessThan(0.5f), "même position sur les deux téléphones");

            // Coupure : les actions faites hors réseau partent au retour, une seule fois.
            int money = aya.World.Money;
            aya.DropConnection();
            Until(() => !aya.IsConnected, "coupure", aya, koffi);
            aya.Do(ActionKind.BuyGas);
            string heard = null;
            koffi.ChatReceived += (_, text) => heard = text;
            aya.Do(ActionKind.Say, "je suis revenue");
            Until(() => heard == "je suis revenue" && aya.World.Money < money, "reprise", aya, koffi);
            Assert.That(aya.World.Money, Is.EqualTo(money - World.GasPrice));

            // Panne du serveur : tout le monde revient seul, avec le même compte.
            aya.Do(ActionKind.AskFriend, koffi.PlayerId);
            Until(() => koffi.Friends.Count == 1, "demande reçue", aya, koffi);
            koffi.Do(ActionKind.AcceptFriend, id);
            Until(() => aya.Friends.Any(f => f.State == FriendState.Online), "amis", aya, koffi);
            Stop();
            Until(() => !aya.IsConnected && !koffi.IsConnected, "panne", aya, koffi);
            Start();
            Until(() => aya.IsConnected && koffi.IsConnected && Seen(aya) == 2, "retour", aya, koffi);
            Assert.That(aya.Token, Is.EqualTo(token));
            Assert.That(aya.PlayerId, Is.EqualTo(id));
            Assert.That(aya.Friends.Single().Name, Is.EqualTo("Koffi"));
        }

        /// <summary>Joue le rôle de Google : renvoie toujours vers le jeu, puis donne un jeton pour le joueur « 42 ».</summary>
        static async Task ServeFakeGoogle(HttpListener listener, string audience)
        {
            string nonce = null, challenge = null;
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync(); }
                catch (Exception) { return; }
                if (context.Request.Url.AbsolutePath == "/auth")
                {
                    nonce = context.Request.QueryString["nonce"];
                    challenge = context.Request.QueryString["code_challenge"];
                    context.Response.Redirect($"{context.Request.QueryString["redirect_uri"]}?code=abc&state={context.Request.QueryString["state"]}");
                }
                else
                {
                    string body = await new StreamReader(context.Request.InputStream).ReadToEndAsync();
                    string verifier = Regex.Match(body, "code_verifier=([^&]+)").Groups[1].Value;
                    Assert.That(Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))).TrimEnd('=').Replace('+', '-').Replace('/', '_'),
                        Is.EqualTo(challenge));
                    string claims = $"{{\"iss\":\"https://accounts.google.com\",\"aud\":\"{audience}\",\"sub\":\"42\",\"nonce\":\"{nonce}\",\"exp\":4102444800}}";
                    byte[] answer = Encoding.UTF8.GetBytes($"{{\"id_token\":\"x.{Convert.ToBase64String(Encoding.UTF8.GetBytes(claims)).TrimEnd('=')}.x\"}}");
                    context.Response.OutputStream.Write(answer);
                }
                context.Response.Close();
            }
        }

        static string Try(Func<Task<string>> action)
        {
            try { return action().GetAwaiter().GetResult(); }
            catch (AccountException error) { return "refus : " + error.Message; }
        }

        [TestCase("jeu")]
        [TestCase("autre-application")]
        public void Google_LinksThenRecoversOnANewPhone(string audience)
        {
            using var google = new HttpListener();
            google.Prefixes.Add($"http://{FakeGoogle}/");
            google.Start();
            _ = ServeFakeGoogle(google, audience);
            using var browser = new HttpClient();
            string ReadCode(string page) => Regex.Match(browser.GetStringAsync(page).Result, @"<h1[^>]*>(\d{6})</h1>").Groups[1].Value;

            using OnlineClient aya = NewClient("Aya");
            Until(() => aya.IsConnected, "connexion", aya);
            var link = new AccountLink($"ws://{Address}/jeu", aya.Token);
            string code = ReadCode(link.StartAsync().Result);
            if (audience != "jeu")
            {
                Assert.That(code, Is.Empty, "jeton destiné à une autre application");
                return;
            }
            Assert.That(Try(() => link.FinishAsync(code == "000000" ? "000001" : "000000")), Does.StartWith("refus"));
            Assert.That(Try(() => link.FinishAsync(code)), Is.Empty);
            Assert.That(Try(() => link.FinishAsync(code)), Does.StartWith("refus"), "un code ne sert qu'une fois");

            var recovery = new AccountLink($"ws://{Address}/jeu", "");
            string address = recovery.StartAsync().Result;
            Assert.That(Try(() => recovery.FinishAsync("123456")), Does.StartWith("refus"), "pas encore passé par Google");
            string token = Try(() => recovery.FinishAsync(ReadCode(address)));
            using var phone = new OnlineClient($"ws://{Address}/jeu", token, "", new PlayerLook());
            Until(() => phone.IsConnected && aya.Refusal != null, "nouveau téléphone", phone, aya);
            Assert.That(phone.PlayerId, Is.EqualTo(aya.PlayerId));
            Assert.That(phone.IsLinked);

            // Depuis la page web : Google ramène droit au jeu, le code dans l'adresse. Depuis l'application : un bouton la rouvre.
            using var still = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
            var fromPage = new AccountLink($"ws://{Address}/jeu", "");
            Uri next = new Uri(fromPage.StartAsync(AccountLink.FromPage).Result);
            for (int i = 0; i < 4 && AccountLink.CodeIn(next.ToString()).Length == 0; i++) next = still.GetAsync(next).Result.Headers.Location;
            Assert.That(next.ToString(), Does.StartWith($"http://{Address}/#compte="));
            Assert.That(Try(() => new AccountLink($"ws://{Address}/jeu", "").FinishAsync(AccountLink.CodeIn(next.ToString()))), Does.StartWith("refus"), "le code ne sert à rien sans le secret de la demande");
            Assert.That(Try(() => AccountLink.Resume($"ws://{Address}/jeu", fromPage.Secret).FinishAsync(AccountLink.CodeIn(next.ToString()))), Is.Not.Empty.And.Not.StartsWith("refus"));
            string shown = browser.GetStringAsync(new AccountLink($"ws://{Address}/jeu", "").StartAsync(AccountLink.FromApp).Result).Result;
            Assert.That(AccountLink.CodeIn(Regex.Match(shown, @"href=""(babisims:[^""]+)""").Groups[1].Value), Is.EqualTo(Regex.Match(shown, @"<h1[^>]*>(\d{6})</h1>").Groups[1].Value).And.Not.Empty);
            foreach (string wrong in new[] { null, "", "https://x/", "https://x/#compte=12345", "https://x/#compte=12345a", "babisims://compte/1234567" }) Assert.That(AccountLink.CodeIn(wrong), Is.Empty);
        }

        /// <summary>L'application 0.4.1 ne peut plus entrer, ni montrer son bouton Google : elle lit un code, et la partie se lie dans le navigateur.</summary>
        [Test]
        public void OldGame_LinksItsSaveInTheBrowser()
        {
            using var google = new HttpListener();
            google.Prefixes.Add($"http://{FakeGoogle}/");
            google.Start();
            _ = ServeFakeGoogle(google, "jeu");
            using var browser = new HttpClient();
            string Type(string code) => browser.PostAsync($"http://{Address}/lier", new FormUrlEncodedContent(new Dictionary<string, string> { { "code", code } })).Result.Content.ReadAsStringAsync().Result;

            using OnlineClient aya = NewClient("Aya <b>");
            Until(() => aya.IsConnected && aya.Token.Length > 0, "connexion", aya);
            string WordsFor(int version, string token)
            {
                using var phone = new ClientWebSocket();
                phone.ConnectAsync(new Uri($"ws://{Address}/jeu"), CancellationToken.None).Wait();
                byte[] hello = new PacketWriter(ClientMessage.Hello).Add(version).Add(token).Add("").Add(new PlayerLook()).Add("").ToArray();
                phone.SendAsync(hello, WebSocketMessageType.Binary, true, CancellationToken.None).Wait();
                var buffer = new byte[4096];
                int length = phone.ReceiveAsync(buffer, CancellationToken.None).Result.Count;
                var answer = new PacketReader(buffer, length);
                Assert.That((ServerMessage)answer.Byte(), Is.EqualTo(ServerMessage.Refused));
                string words = answer.Text();
                Assert.That(answer.Byte(), Is.Zero, "surtout pas de bouton qui oublierait le compte");
                return words;
            }

            // La 0.5.0 entre toujours, et on lui rappelle de lier sa partie avant de désinstaller.
            using (var phone = new ClientWebSocket())
            {
                phone.ConnectAsync(new Uri($"ws://{Address}/jeu"), CancellationToken.None).Wait();
                phone.SendAsync(new PacketWriter(ClientMessage.Hello).Add(Protocol.Version).Add(aya.Token).Add("").Add(new PlayerLook()).Add("").ToArray(), WebSocketMessageType.Binary, true, CancellationToken.None).Wait();
                var buffer = new byte[Protocol.MaxPacketBytes];
                string told = "";
                for (int i = 0; i < 200 && told != GameServer.LinkFirst; i++)
                {
                    int length = phone.ReceiveAsync(buffer, CancellationToken.None).Result.Count;
                    var packet = new PacketReader(buffer, length);
                    var kind = (ServerMessage)packet.Byte();
                    Assert.That(kind, Is.Not.EqualTo(ServerMessage.Refused));
                    if (kind == ServerMessage.Notice) told = packet.Text();
                }
                Assert.That(told, Is.EqualTo(GameServer.LinkFirst));
            }

            Assert.That(WordsFor(54, aya.Token), Does.StartWith("Mets le jeu à jour"));
            Assert.That(WordsFor(58, "inconnu"), Does.StartWith("Mets le jeu à jour"));
            Assert.That(WordsFor(58, ""), Does.StartWith("Mets le jeu à jour"));
            string CodeIn(string words) => Regex.Match(words, @"([A-Z2-9]{4}-[A-Z2-9]{4})$").Groups[1].Value;
            string first = CodeIn(WordsFor(58, aya.Token)), shown = WordsFor(55, aya.Token), code = CodeIn(shown);
            Assert.That(shown, Does.Contain($"{Address}/lier"));
            Assert.That(shown.Split('\n'), Has.Length.EqualTo(3).And.All.Length.LessThanOrEqualTo(45), "trois lignes dans la fenêtre de l'ancien jeu");
            Assert.That(code, Is.Not.Empty.And.Not.EqualTo(first));

            Assert.That(browser.GetStringAsync($"http://{Address}/lier").Result, Does.Contain("name=\"code\""));
            Assert.That(Type("AAAA-AAAA"), Does.Contain("ne marche pas"));
            Assert.That(Type(first), Does.Contain("ne marche pas"), "un code neuf remplace l'ancien");
            string page = Type(code.ToLowerInvariant().Replace("-", " "));
            Assert.That(page, Does.Contain("Aya &lt;b&gt;").Or.Contain("Aya"));
            Assert.That(page, Does.Not.Contain("<b>"));
            string next = Regex.Match(page, @"href=""(/compte/google/aller/[^""]+)""").Groups[1].Value;
            Assert.That(browser.GetStringAsync($"http://{Address}{next}").Result, Does.Contain("liée à Google"));

            Assert.That(WordsFor(58, aya.Token), Does.StartWith("Ta partie est gardée"));
            Assert.That(Type(code), Does.Contain("ne marche pas"), "un code ne sert plus une fois la partie liée");
            var recovery = new AccountLink($"ws://{Address}/jeu", "");
            string number = Regex.Match(browser.GetStringAsync(recovery.StartAsync().Result).Result, @"<h1[^>]*>(\d{6})</h1>").Groups[1].Value;
            using var fresh = new OnlineClient($"ws://{Address}/jeu", Try(() => recovery.FinishAsync(number)), "", new PlayerLook());
            Until(() => fresh.IsConnected, "nouveau jeu", fresh);
            Assert.That(fresh.PlayerId, Is.EqualTo(aya.PlayerId), "la même partie");
        }
    }
}
