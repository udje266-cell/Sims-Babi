using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using SimsBabi.Server;

/// <summary>
/// Remplit un dossier de comptes fictifs, puis mesure le serveur dessus, sans réseau.
///   dotnet run -c Release --project Outils/Charge -- creer DOSSIER 100000
///   dotnet run -c Release --project Outils/Charge -- mesurer DOSSIER 500
/// Le dernier nombre est celui des joueurs connectés en même temps. DOSSIER doit être vide ou créé par cet outil : jamais les vraies données.
/// </summary>
static class Charge
{
    /// <summary>Avance l'heure du serveur, pour que les enregistrements de la minute tombent pendant la mesure.</summary>
    static TimeSpan ahead;

    const string Mark = "fictif.txt";
    static readonly string[] First = { "Awa", "Koffi", "Aya", "Yao", "Fatou", "Moussa", "Adjoua", "Kouadio", "Mariam", "Serge", "Affoué", "Ibrahim", "Akissi", "Didier", "Aminata", "Kouamé", "Nadège", "Salif", "Amenan", "Hervé", "Rokia", "Yann", "Clarisse", "Issouf", "Bintou", "Franck" };
    static readonly string[] Family = { "Kouassi", "Koné", "Traoré", "Bamba", "Ouattara", "N'Guessan", "Coulibaly", "Yao", "Kouamé", "Touré", "Diallo", "Konan", "Koffi", "Cissé", "Zadi", "Gnagne", "Sangaré", "Doumbia", "Assi", "Tano", "Dago", "Kra", "Soro", "Fofana", "Bakayoko", "Amani" };

    sealed class Phone : IConnection
    {
        public long Bytes;
        public Player Player;
        public int Actions;
        public void Send(byte[] packet) => Bytes += packet.Length;
        public void Close() { }
    }

    static string IdOf(int i) => (i + 1).ToString("x12");
    static string TokenOf(int i) => "jeton" + i;
    static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    static GameServer Open(string folder) => new GameServer(new FileStore(folder), ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => DateTime.UtcNow + ahead);

    static PacketReader Read(PacketWriter packet)
    {
        byte[] data = packet.ToArray();
        return new PacketReader(data, data.Length);
    }

    static Phone Join(GameServer game, string token, string name)
    {
        var phone = new Phone();
        phone.Player = game.Connect(phone, Read(new PacketWriter(ClientMessage.Hello).Add(Protocol.Version).Add(token).Add(name).Add(new PlayerLook()).Add("gourmand")));
        phone.Actions = phone.Player.Account.LastAction;
        return phone;
    }

    static void Do(GameServer game, Phone phone, ActionKind kind, string text = "", int value = 0) =>
        game.Receive(phone.Player, Read(new PacketWriter(ClientMessage.Action).Add(++phone.Actions).Add((byte)kind).Add(text).Add(value)));

    static void Time(string what, int times, Action<int> run)
    {
        run(0);
        var each = new double[times];
        for (int i = 0; i < times; i++)
        {
            long start = Stopwatch.GetTimestamp();
            run(i);
            each[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        Array.Sort(each);
        Console.WriteLine($"{what,-46} moyenne {each.Average(),9:0.000} ms   99 % sous {each[(int)(times * 0.99)],9:0.000} ms   pire {each[^1],9:0.000} ms");
    }

    static double Seconds(Action run)
    {
        var watch = Stopwatch.StartNew();
        run();
        return watch.Elapsed.TotalSeconds;
    }

    static int Main(string[] args)
    {
        if (args.Length < 3) return 1;
        if (args[0] == "creer") return Create(args[1], int.Parse(args[2]));
        Measure(args[1], int.Parse(args[2]));
        return 0;
    }

    static int Create(string folder, int count)
    {
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
        {
            Console.WriteLine("Ce dossier n'est pas vide : je n'y touche pas.");
            return 1;
        }
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, Mark), "Comptes inventés pour un essai de charge.");
        // Une vraie partie sert de modèle à toutes les autres.
        string model = Path.Combine(folder, "modele");
        GameServer game = Open(model);
        Phone one = Join(game, "", "Modèle Essai");
        Do(game, one, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
        game.SaveAll();
        SaveData life = one.Player.Account.Life;
        PlayerLook look = one.Player.Account.Look;
        Directory.Delete(model, true);

        string accounts = Path.Combine(folder, "comptes");
        Directory.CreateDirectory(accounts);
        // Amitiés réciproques : des cercles de 21 joueurs, donc 20 amis chacun.
        const int circle = 21;
        var options = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
        double seconds = Seconds(() => Parallel.For(0, count, i =>
        {
            var random = new Random(i);
            var account = new Account
            {
                Id = IdOf(i), Name = $"{First[random.Next(First.Length)]} {Family[random.Next(Family.Length)]}", TokenHash = Hash(TokenOf(i)), CreatedAt = DateTime.UtcNow,
                Look = look, Life = life, IsFindable = random.Next(10) < 7, Code = CodeOf(i), PlaceFor = Audience.Known
            };
            int start = i / circle * circle;
            for (int j = start; j < Math.Min(count, start + circle); j++)
                if (j != i) account.Friends.Add(IdOf(j));
            foreach (string id in account.Friends.Take(5))
                account.Talks[id] = Enumerable.Range(0, 20).Select(n => new PrivateMessage { IsMine = n % 2 == 0, Text = "On se retrouve au maquis ce soir vers 20 h ?", At = 1 }).ToList();
            for (int n = 0; n < 60; n++) account.Met.Add(IdOf(random.Next(count)));
            if (i % 10 == 0 && account.Friends.Count > 0)
                account.Meetups.Add(new PlannedMeetup { Id = "r" + i, CommuneId = "cocody", Place = "Allokodrome", At = DateTime.UtcNow.AddHours(3 + random.Next(20)), Guests = account.Friends.Take(4).ToDictionary(id => id, _ => MeetupAnswer.Waiting) });
            File.WriteAllText(Path.Combine(accounts, account.Id + ".json"), JsonSerializer.Serialize(account, options));
        }));
        Console.WriteLine($"{count} comptes fictifs en {seconds:0} s, environ {new FileInfo(Path.Combine(accounts, IdOf(0) + ".json")).Length / 1024} Ko chacun");
        return 0;
    }

    static string CodeOf(int i)
    {
        var code = new char[Protocol.CodeLength];
        for (int k = 0; k < code.Length; k++, i /= Protocol.CodeSigns.Length) code[k] = Protocol.CodeSigns[i % Protocol.CodeSigns.Length];
        return new string(code);
    }

    static void Measure(string folder, int online)
    {
        if (!File.Exists(Path.Combine(folder, Mark)))
        {
            Console.WriteLine("Ce dossier n'a pas été créé par cet outil : je n'y touche pas.");
            return;
        }
        GameServer game = null;
        Console.WriteLine($"Démarrage                                      {Seconds(() => game = Open(folder)):0.0} s");
        GC.Collect();
        int count = Directory.EnumerateFiles(Path.Combine(folder, "comptes"), "*.json").Count();
        Console.WriteLine($"Mémoire                                        {GC.GetTotalMemory(true) / 1048576} Mo pour {count} comptes ({Environment.WorkingSet / 1048576} Mo pris au système)");

        // Des cercles d'amis entiers se connectent : le cas le plus bavard.
        var phones = new List<Phone>();
        Time($"Connexion, jusqu'à {online} joueurs", online - 1, i => { if (phones.Count < online) phones.Add(Join(game, TokenOf(phones.Count), "")); });
        while (phones.Count < online) phones.Add(Join(game, TokenOf(phones.Count), ""));
        foreach (Phone phone in phones) Do(game, phone, ActionKind.GoOut);
        for (int i = 0; i < 40; i++) game.Tick();

        string[] names = { "koffi", "awa kone", "tra", "kouassi", "zzz" };
        Time("Recherche par nom", online, i => Do(game, phones[i], ActionKind.SearchPlayers, names[i % names.Length]));
        Time("Recherche par code", online, i => Do(game, phones[i], ActionKind.SearchPlayers, CodeOf(count - 1 - i)));
        Time("Fiche d'un joueur", online, i => Do(game, phones[i], ActionKind.SeePlayer, IdOf(count - 1 - i)));
        Time("Écran social (20 amis)", online, i => Do(game, phones[i], ActionKind.SeeFriends));
        Time("Demande d'amitié", online, i => Do(game, phones[i], ActionKind.AskFriend, IdOf(count - 1 - i)));
        Time("Rendez-vous proposé", online, i => Do(game, phones[i], ActionKind.PlanMeetup, "cocody|Allokodrome|" + phones[i].Player.Account.Friends.First(), 30));
        ahead = TimeSpan.FromSeconds(65);
        for (int i = 0; i < 5; i++) game.Tick();
        double pausesBefore = GC.GetTotalPauseDuration().TotalMilliseconds, inTick = 0, inSave = 0;
        var turns = new double[400];
        long next = Environment.TickCount64;
        for (int i = 0; i < turns.Length; i++)
        {
            next += 50;
            System.Threading.Thread.Sleep((int)Math.Max(0, next - Environment.TickCount64));
            turns[i] = Seconds(() =>
            {
                double tick = Seconds(game.Tick) * 1000.0, save = Seconds(game.SaveSome) * 1000.0;
                inTick = Math.Max(inTick, tick);
                inSave = Math.Max(inSave, save);
            }) * 1000.0;
        }
        Array.Sort(turns);
        Console.WriteLine($"{"Un tour du jeu (20 par seconde)",-46} moyenne {turns.Average(),9:0.000} ms   99 % sous {turns[395],9:0.000} ms   pire {turns[^1],9:0.000} ms");
        Console.WriteLine($"  au pire : jeu {inTick:0.0} ms, enregistrement {inSave:0.0} ms ; nettoyage de la mémoire {GC.GetTotalPauseDuration().TotalMilliseconds - pausesBefore:0} ms en 20 s");
        Console.WriteLine($"Mémoire, jeu lancé                             {GC.GetTotalMemory(true) / 1048576} Mo ({Environment.WorkingSet / 1048576} Mo pris au système), pauses de nettoyage {GC.GetTotalPauseDuration().TotalMilliseconds:0} ms en tout");
        Time($"Arrêt : enregistrement des {online} joueurs", 3, _ => game.SaveAll());
    }
}
