using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Fait tourner le jeu sur un seul fil ; les connexions y déposent leur travail.</summary>
    public sealed class GameLoop
    {
        const int TickMilliseconds = 50;

        readonly BlockingCollection<Action> work = new BlockingCollection<Action>();
        readonly ILogger logger;

        public GameServer Game { get; }

        public GameLoop(GameServer game, ILogger logger)
        {
            Game = game;
            this.logger = logger;
        }

        public void Post(Action action) => work.Add(action);

        /// <summary>Pose une question au jeu depuis un autre fil.</summary>
        public Task<T> Ask<T>(Func<T> question)
        {
            var answer = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            Post(() =>
            {
                try { answer.SetResult(question()); }
                catch (Exception error) { answer.SetException(error); }
            });
            return answer.Task;
        }

        public void Run(CancellationToken stopping)
        {
            long nextTick = 0;
            while (!stopping.IsCancellationRequested)
            {
                int wait = (int)Math.Max(0, nextTick - Environment.TickCount64);
                if (work.TryTake(out Action action, wait)) Guard(action);
                if (Environment.TickCount64 < nextTick) continue;
                nextTick = Environment.TickCount64 + TickMilliseconds;
                Guard(Game.Tick);
                Guard(Game.SaveSome);
            }
            Guard(Game.SaveAll);
        }

        /// <summary>L'erreur d'un joueur ne doit pas arrêter le quartier.</summary>
        void Guard(Action action)
        {
            try { action(); }
            catch (Exception error) { logger.LogError(error, "Erreur dans le jeu"); }
        }
    }

    sealed class SocketConnection : IConnection
    {
        /// <summary>Un téléphone trop lent pour vider sa file est déconnecté : il se resynchronisera en revenant.</summary>
        const int MaxWaitingPackets = 512;

        readonly Channel<byte[]> outgoing = Channel.CreateBounded<byte[]>(MaxWaitingPackets);
        readonly CancellationTokenSource closing;
        readonly WebSocket socket;

        public SocketConnection(WebSocket socket, CancellationTokenSource closing)
        {
            this.socket = socket;
            this.closing = closing;
        }

        public void Send(byte[] packet)
        {
            if (!outgoing.Writer.TryWrite(packet)) Close();
        }

        /// <summary>Termine après l'envoi de ce qui est déjà en file.</summary>
        public void Close() => outgoing.Writer.TryComplete();

        public async Task SendLoop()
        {
            try
            {
                await foreach (byte[] packet in outgoing.Reader.ReadAllAsync(closing.Token))
                    await socket.SendAsync(packet, WebSocketMessageType.Binary, true, closing.Token);
            }
            catch (Exception) { /* Connexion perdue. */ }
            closing.Cancel();
        }
    }

    public static class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            builder.Logging.SetMinimumLevel(LogLevel.Warning);
            WebApplication app = builder.Build();
            if (string.IsNullOrEmpty(builder.Configuration["urls"])) app.Urls.Add("http://0.0.0.0:8080");

            string data = builder.Configuration["donnees"] ?? "donnees";
            ChatFilter filter = ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt"));
            VoiceKeys voice = VoiceKeys.From(builder.Configuration);
            // Essais privés seulement : la ville des jeunes écrit et parle aussi, sans âge vérifié.
            bool isTrial = builder.Configuration["essai"] == "oui";
            // La date de naissance déclarée suffit : on écrit et on parle librement dans la ville principale, jamais dans celle des jeunes.
            // Hébergeur sans disque : l'adresse d'une base, dans la variable « base », garde les parties.
            string address = builder.Configuration["base"], root = Path.GetDirectoryName(Path.GetFullPath(data));
            Vault vault = string.IsNullOrEmpty(address) ? null : new Vault(address, (text, error) => app.Logger.LogError(error, text));
            if (vault != null) Console.WriteLine($"Parties remises en place : {vault.Restore(root)} fichier(s).");
            Action<string, byte[]> CopyOf(string folder) => vault == null ? null : (path, bytes) => vault.Keep(Path.GetFileName(folder) + "/" + path, bytes);
            GameLoop Open(Town town, string folder) => new GameLoop(new GameServer(new FileStore(folder, null, CopyOf(folder)), filter, () => DateTime.UtcNow)
            {
                Town = town, Gift = town == Town.Main ? builder.Configuration["cadeau"] ?? "" : "", AsksAgeFirst = true, IsStrict = town == Town.Youth, IsTrial = isTrial, Voice = voice.IsReady ? voice : null
            }, app.Logger);
            GameLoop main = Open(Town.Main, data), youth = Open(Town.Youth, data.TrimEnd('/', '\\') + "-jeunes");
            GameServer.Connect(main.Game, main.Post, youth.Game, youth.Post);
            Thread[] threads = Array.ConvertAll(new[] { main, youth }, loop => new Thread(() => loop.Run(app.Lifetime.ApplicationStopping)));
            foreach (Thread thread in threads) thread.Start();

            app.UseWebSockets();
            // La page passe avant tout le reste ; sans jeu web, l'accueil dit seulement que le serveur marche.
            string home = WebPage.Map(app, builder.Configuration["page"] ?? "page") ? "/etat" : "/";
            app.MapGet(home, () => $"Sims Babi : {main.Game.ConnectedCount + youth.Game.ConnectedCount} joueur(s) en ligne.");
            new GoogleAccounts(new[] { main, youth }, GoogleOptions.From(builder.Configuration), () => DateTime.UtcNow).Map(app);
            app.Map(Towns.MainPath, context => Serve(context, main, app.Lifetime.ApplicationStopping));
            app.Map(Towns.YouthPath, context => Serve(context, youth, app.Lifetime.ApplicationStopping));
            if (isTrial) Console.WriteLine("ATTENTION, MODE ESSAI (essai=oui) : tout le monde peut écrire et parler, même dans la ville des jeunes. Jamais en public.");
            app.Lifetime.ApplicationStarted.Register(() => Console.WriteLine($"Serveur prêt : {string.Join(", ", app.Urls)}"));
            app.Run();
            foreach (Thread thread in threads) thread.Join();
            vault?.Dispose();
        }

        static async Task Serve(HttpContext context, GameLoop loop, CancellationToken stopping)
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                return;
            }
            using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
            using var closing = CancellationTokenSource.CreateLinkedTokenSource(stopping);
            var connection = new SocketConnection(socket, closing);
            Task sending = connection.SendLoop();
            Player player = null;
            bool greeted = false;
            var buffer = new byte[Protocol.MaxPacketBytes];
            try
            {
                while (true)
                {
                    // Un téléphone silencieux est considéré perdu, sans attendre le TCP.
                    closing.CancelAfter(Protocol.SilenceMilliseconds);
                    int length = 0;
                    ValueWebSocketReceiveResult part;
                    do
                    {
                        if (length == buffer.Length) return;
                        part = await socket.ReceiveAsync(buffer.AsMemory(length), closing.Token);
                        length += part.Count;
                    } while (!part.EndOfMessage);
                    if (part.MessageType == WebSocketMessageType.Close) return;

                    byte[] packet = buffer.AsSpan(0, length).ToArray();
                    bool isHello = !greeted;
                    greeted = true;
                    loop.Post(() =>
                    {
                        try
                        {
                            if (isHello) player = loop.Game.Connect(connection, new PacketReader(packet, packet.Length));
                            else if (player != null && player.Connection == connection) loop.Game.Receive(player, new PacketReader(packet, packet.Length));
                        }
                        catch (Exception error) when (error is IOException || error is InvalidDataException || error is FormatException)
                        {
                            connection.Close();
                        }
                    });
                }
            }
            catch (Exception error) when (error is OperationCanceledException || error is WebSocketException || error is IOException) { }
            finally
            {
                loop.Post(() => { if (player != null) loop.Game.Disconnect(player, connection); });
                closing.Cancel();
                await sending;
            }
        }
    }
}
