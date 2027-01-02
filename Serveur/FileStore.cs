using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SimsBabi.Server
{
    /// <summary>
    /// Un fichier JSON par compte. Seuls les comptes utiles restent en mémoire ; les autres se relisent à la demande.
    /// Tant que quelqu'un tient un compte, Find rend ce même objet : jamais deux versions du même joueur.
    /// </summary>
    public sealed class FileStore : IStore
    {
        /// <summary>Un compte dont personne n'a eu besoin depuis ce temps retourne sur le disque.</summary>
        const int RestMilliseconds = 300000;

        /// <summary>Au plus ce nombre à chaque appel de Rest : le jeu ne doit pas s'arrêter pour ranger.</summary>
        const int RestAtOnce = 10;

        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };

        sealed class Entry
        {
            public string TokenHash, GoogleId;

            /// <summary>En mémoire, ou null ; puis le dernier objet rendu, peut-être encore tenu ailleurs.</summary>
            public Account Account;
            public WeakReference<Account> Last;
            public long UsedAt;
        }

        readonly string folder;
        readonly Dictionary<string, Entry> byId = new Dictionary<string, Entry>();
        readonly Dictionary<string, string> byToken = new Dictionary<string, string>(), byGoogle = new Dictionary<string, string>();
        readonly HashSet<string> awake = new HashSet<string>(), erased = new HashSet<string>();
        readonly Queue<string> resting = new Queue<string>();
        readonly Func<long> clock;
        readonly Action<string, byte[]> copy;
        bool isLoaded;

        public int AwakeCount => awake.Count;

        /// <param name="clock">Millisecondes écoulées ; à donner seulement dans les tests.</param>
        /// <param name="copy">Reçoit chaque fichier écrit, chemin depuis le dossier de la ville et contenu, null pour un fichier effacé (voir Vault).</param>
        public FileStore(string folder, Func<long> clock = null, Action<string, byte[]> copy = null)
        {
            this.copy = copy;
            this.folder = Path.Combine(folder, "comptes");
            this.clock = clock ?? (() => Environment.TickCount64);
            Directory.CreateDirectory(this.folder);
        }

        string FileOf(string id) => Path.Combine(folder, id + ".json");

        /// <summary>D'une ville à l'autre, un compte passe tel qu'il s'écrit.</summary>
        public static byte[] Pack(Account account) => account.Step != MoveStep.Gone ? JsonSerializer.SerializeToUtf8Bytes(account, Options)
            // Parti : de quoi envoyer son téléphone au bon endroit, rien d'autre. Sans Options, qui sautent les propriétés en lecture seule.
            : JsonSerializer.SerializeToUtf8Bytes(new { account.Id, account.TokenHash, account.Heading, account.Step, account.Moves });

        public static Account Unpack(byte[] data) => JsonSerializer.Deserialize<Account>(data, Options);
        static Account Read(string file) => Unpack(File.ReadAllBytes(file));

        /// <summary>Lit chaque compte une fois, sans le garder. Les fichiers se lisent à plusieurs, visit s'appelle un par un.</summary>
        public void Load(Action<Account> visit)
        {
            isLoaded = true;
            foreach (Account account in Directory.EnumerateFiles(folder, "*.json").AsParallel().Select(Read))
            {
                Index(account);
                visit?.Invoke(account);
            }
        }

        void Prepare()
        {
            if (!isLoaded) Load(null);
        }

        Entry Index(Account account)
        {
            if (!byId.TryGetValue(account.Id, out Entry entry)) byId.Add(account.Id, entry = new Entry());
            // Après une récupération, l'ancien secret ne doit plus ouvrir le compte.
            if (entry.TokenHash != null && entry.TokenHash != account.TokenHash) byToken.Remove(entry.TokenHash);
            if (entry.GoogleId != null && entry.GoogleId != account.GoogleId) byGoogle.Remove(entry.GoogleId);
            entry.TokenHash = account.TokenHash;
            entry.GoogleId = account.GoogleId;
            byToken[account.TokenHash] = account.Id;
            if (account.GoogleId != null) byGoogle[account.GoogleId] = account.Id;
            return entry;
        }

        public Account FindByToken(string tokenHash)
        {
            Prepare();
            return Get(byToken.GetValueOrDefault(tokenHash));
        }

        public Account FindByGoogle(string googleId)
        {
            Prepare();
            return Get(byGoogle.GetValueOrDefault(googleId));
        }

        public Account Find(string id)
        {
            Prepare();
            return Get(id) is { Step: < MoveStep.Ready } account ? account : null;
        }

        Account Get(string id)
        {
            if (id == null || !byId.TryGetValue(id, out Entry entry)) return null;
            if (entry.Account == null) Wake(id, entry, entry.Last != null && entry.Last.TryGetTarget(out Account held) ? held : Read(FileOf(id)));
            entry.UsedAt = clock();
            return entry.Account;
        }

        void Wake(string id, Entry entry, Account account)
        {
            entry.Account = account;
            entry.Last = null;
            if (awake.Add(id)) resting.Enqueue(id);
        }

        public void Save(Account account)
        {
            Prepare();
            if (erased.Contains(account.Id)) return;
            // Celui qui tiendrait encore l'ancien objet ne ramène pas le compte.
            if (account.Step == MoveStep.Gone) account = new Account { Id = account.Id, TokenHash = account.TokenHash, Heading = account.Heading, Step = MoveStep.Gone, Moves = account.Moves };
            Entry entry = Index(account);
            if (entry.Account != account) Wake(account.Id, entry, account);
            entry.UsedAt = clock();
            Write(account.Id, Pack(account));
        }

        public void Erase(string id)
        {
            Prepare();
            if (!byId.TryGetValue(id, out Entry entry)) return;
            // Le fichier d'abord : s'il résiste, le compte existe encore, et l'on recommencera.
            File.Delete(FileOf(id));
            copy?.Invoke("comptes/" + id + ".json", null);
            erased.Add(id);
            byId.Remove(id);
            awake.Remove(id);
            if (entry.TokenHash != null && byToken.GetValueOrDefault(entry.TokenHash) == id) byToken.Remove(entry.TokenHash);
            if (entry.GoogleId != null && byGoogle.GetValueOrDefault(entry.GoogleId) == id) byGoogle.Remove(entry.GoogleId);
        }

        void Write(string id, byte[] data)
        {
            string file = FileOf(id);
            File.WriteAllBytes(file + ".tmp", data);
            File.Move(file + ".tmp", file, true);
            copy?.Invoke("comptes/" + id + ".json", data);
        }

        /// <summary>Range quelques comptes dont personne ne se sert plus. Un changement oublié est écrit avant.</summary>
        public void Rest()
        {
            long now = clock();
            // Chacun passe à son tour ; ceux qui servent encore retournent au bout de la file.
            for (int left = Math.Min(resting.Count, RestAtOnce * 20), rested = 0; left > 0 && rested < RestAtOnce; left--)
            {
                string id = resting.Dequeue();
                if (!byId.TryGetValue(id, out Entry entry)) continue;
                if (entry.Account.World != null || now - entry.UsedAt < RestMilliseconds)
                {
                    resting.Enqueue(id);
                    continue;
                }
                byte[] data = Pack(entry.Account);
                string file = FileOf(id);
                if (!File.Exists(file) || !data.AsSpan().SequenceEqual(File.ReadAllBytes(file))) Write(id, data);
                entry.Last = new WeakReference<Account>(entry.Account);
                entry.Account = null;
                awake.Remove(id);
                rested++;
            }
        }

        string CivicFile => Path.Combine(folder, "..", "mairies.json");
        string PropertyFile => Path.Combine(folder, "..", "biens.json");
        string FirmFile => Path.Combine(folder, "..", "entreprises.json");

        public string LoadCivic() => ReadWhole(CivicFile);
        public void SaveCivic(string json) => WriteWhole(CivicFile, json);
        public string LoadProperties() => ReadWhole(PropertyFile);
        public void SaveProperties(string json) => WriteWhole(PropertyFile, json);

        public string LoadFirms() => ReadWhole(FirmFile);
        public void SaveFirms(string json) => WriteWhole(FirmFile, json);

        string GangFile => Path.Combine(folder, "..", "groupes.json");
        string FestivalFile => Path.Combine(folder, "..", "evenements.json");

        public string LoadGangs() => ReadWhole(GangFile);
        public void SaveGangs(string json) => WriteWhole(GangFile, json);
        public string LoadFestivals() => ReadWhole(FestivalFile);
        public void SaveFestivals(string json) => WriteWhole(FestivalFile, json);

        static string ReadWhole(string file) => File.Exists(file) ? File.ReadAllText(file) : null;

        void WriteWhole(string file, string json)
        {
            File.WriteAllText(file + ".tmp", json);
            File.Move(file + ".tmp", file, true);
            copy?.Invoke(Path.GetFileName(file), File.ReadAllBytes(file));
        }

        public void Add(Report report)
        {
            string file = Path.Combine(folder, "..", "signalements.jsonl");
            File.AppendAllText(file, JsonSerializer.Serialize(report) + "\n");
            copy?.Invoke("signalements.jsonl", File.ReadAllBytes(file));
        }
    }
}
