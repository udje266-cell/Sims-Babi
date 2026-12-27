using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SimsBabi.Server
{
    /// <summary>Un fichier JSON par compte, tous chargés au démarrage.</summary>
    public sealed class FileStore : IStore
    {
        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };

        readonly string folder;
        readonly Dictionary<string, Account> byId = new Dictionary<string, Account>();
        readonly Dictionary<string, Account> byToken = new Dictionary<string, Account>();
        readonly Dictionary<string, Account> byGoogle = new Dictionary<string, Account>();
        readonly Dictionary<string, string> tokens = new Dictionary<string, string>();

        public FileStore(string folder)
        {
            this.folder = Path.Combine(folder, "comptes");
            Directory.CreateDirectory(this.folder);
            foreach (string file in Directory.GetFiles(this.folder, "*.json"))
                Index(JsonSerializer.Deserialize<Account>(File.ReadAllText(file), Options));
        }

        void Index(Account account)
        {
            byId[account.Id] = account;
            // Après une récupération, l'ancien secret ne doit plus ouvrir le compte.
            if (tokens.TryGetValue(account.Id, out string old) && old != account.TokenHash) byToken.Remove(old);
            tokens[account.Id] = account.TokenHash;
            byToken[account.TokenHash] = account;
            if (account.GoogleId != null) byGoogle[account.GoogleId] = account;
        }

        public Account FindByToken(string tokenHash) => byToken.GetValueOrDefault(tokenHash);
        public Account FindByGoogle(string googleId) => byGoogle.GetValueOrDefault(googleId);
        public IEnumerable<Account> All => byId.Values;
        public Account Find(string id) => byId.GetValueOrDefault(id);

        public void Save(Account account)
        {
            Index(account);
            string file = Path.Combine(folder, account.Id + ".json");
            File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(account, Options));
            File.Move(file + ".tmp", file, true);
        }

        public void Add(Report report) =>
            File.AppendAllText(Path.Combine(folder, "..", "signalements.jsonl"), JsonSerializer.Serialize(report) + "\n");
    }
}
