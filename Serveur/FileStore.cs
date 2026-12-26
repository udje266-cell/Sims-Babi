using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace SimsBabi.Server
{
    /// <summary>Un fichier JSON par compte, tous chargés au démarrage.</summary>
    public sealed class FileStore : IStore
    {
        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true };

        readonly string folder;
        readonly Dictionary<string, Account> byId = new Dictionary<string, Account>();
        readonly Dictionary<string, Account> byToken = new Dictionary<string, Account>();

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
            byToken[account.TokenHash] = account;
        }

        public Account FindByToken(string tokenHash) => byToken.GetValueOrDefault(tokenHash);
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
