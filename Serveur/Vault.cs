using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Npgsql;

namespace SimsBabi.Server
{
    /// <summary>
    /// Copie chaque fichier de parties dans une base PostgreSQL, et les remet en place au démarrage : un hébergeur gratuit efface son disque à chaque arrêt.
    /// Le jeu n'attend jamais la base. Tout ce qui a changé part ensemble, toutes les deux secondes : un paiement entre deux joueurs n'est pas coupé en deux.
    /// </summary>
    public sealed class Vault : IDisposable
    {
        const int BatchMilliseconds = 2000;
        readonly NpgsqlDataSource source;
        readonly Action<string, Exception> report;
        readonly Dictionary<string, byte[]> waiting = new Dictionary<string, byte[]>();
        readonly ManualResetEventSlim stop = new ManualResetEventSlim();
        readonly Thread thread;
        long turn;

        /// <summary>Un serveur plus récent a pris la suite : celui-ci n'écrit plus rien.</summary>
        public bool IsReplaced { get; private set; }

        public Vault(string address, Action<string, Exception> report)
        {
            this.report = report;
            source = NpgsqlDataSource.Create(Connection(address));
            thread = new Thread(Loop) { IsBackground = true };
        }

        /// <summary>Accepte l'adresse « postgres://nom:secret@serveur:port/base » des hébergeurs.</summary>
        static string Connection(string address)
        {
            if (!address.StartsWith("postgres", StringComparison.Ordinal)) return address;
            var url = new Uri(address);
            string[] user = url.UserInfo.Split(':', 2);
            return new NpgsqlConnectionStringBuilder
            {
                Host = url.Host, Port = url.Port > 0 ? url.Port : 5432, Database = url.AbsolutePath.TrimStart('/'), Username = Uri.UnescapeDataString(user[0]),
                Password = user.Length > 1 ? Uri.UnescapeDataString(user[1]) : null, MaxPoolSize = 2
            }.ConnectionString;
        }

        /// <summary>Prend la suite, remet les fichiers à leur place, puis commence à copier. À appeler avant d'ouvrir le jeu.</summary>
        public int Restore(string root)
        {
            using NpgsqlConnection link = source.OpenConnection();
            Run(link, "create table if not exists fichiers (chemin text primary key, contenu bytea not null, ecrit timestamptz not null default now())");
            Run(link, "create table if not exists garde (un int primary key, tour bigint not null)");
            using (var take = new NpgsqlCommand("insert into garde values (1, 1) on conflict (un) do update set tour = garde.tour + 1 returning tour", link)) turn = (long)take.ExecuteScalar();
            int count = 0;
            using (var read = new NpgsqlCommand("select chemin, contenu from fichiers", link))
            using (NpgsqlDataReader rows = read.ExecuteReader())
                while (rows.Read())
                {
                    string file = Path.Combine(root, rows.GetString(0));
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    File.WriteAllBytes(file, rows.GetFieldValue<byte[]>(1));
                    count++;
                }
            thread.Start();
            return count;
        }

        static void Run(NpgsqlConnection link, string text)
        {
            using var command = new NpgsqlCommand(text, link);
            command.ExecuteNonQuery();
        }

        /// <param name="path">Depuis le dossier commun, avec des « / ».</param>
        /// <param name="data">Null : le fichier est effacé, sa copie aussi.</param>
        public void Keep(string path, byte[] data)
        {
            lock (waiting) waiting[path] = data;
        }

        void Loop()
        {
            while (!stop.Wait(BatchMilliseconds)) Flush();
        }

        /// <summary>Écrit tout ce qui attend, ou rien. Base injoignable : on garde, et on réessaie au tour suivant.</summary>
        public bool Flush()
        {
            KeyValuePair<string, byte[]>[] batch;
            lock (waiting)
            {
                if (IsReplaced || waiting.Count == 0) return true;
                batch = waiting.ToArray();
                waiting.Clear();
            }
            try
            {
                using NpgsqlConnection link = source.OpenConnection();
                using NpgsqlTransaction all = link.BeginTransaction();
                using (var check = new NpgsqlCommand("select tour from garde where un = 1 for update", link, all))
                    if ((long)check.ExecuteScalar() != turn)
                    {
                        IsReplaced = true;
                        report("Un autre serveur a pris la suite : celui-ci n'enregistre plus.", null);
                        return false;
                    }
                using (var write = new NpgsqlBatch(link, all))
                {
                    foreach (KeyValuePair<string, byte[]> one in batch)
                        write.BatchCommands.Add(one.Value == null ? new NpgsqlBatchCommand("delete from fichiers where chemin = $1") { Parameters = { new NpgsqlParameter { Value = one.Key } } } : new NpgsqlBatchCommand("insert into fichiers values ($1, $2, now()) on conflict (chemin) do update set contenu = excluded.contenu, ecrit = now()")
                        {
                            Parameters = { new NpgsqlParameter { Value = one.Key }, new NpgsqlParameter { Value = one.Value } }
                        });
                    write.ExecuteNonQuery();
                }
                all.Commit();
                return true;
            }
            catch (Exception error)
            {
                lock (waiting)
                    foreach (KeyValuePair<string, byte[]> one in batch) waiting.TryAdd(one.Key, one.Value);
                report("La base ne répond pas : les parties attendent.", error);
                return false;
            }
        }

        /// <summary>À l'arrêt, une fois tout enregistré : quelques essais pour ne rien laisser.</summary>
        public void Dispose()
        {
            stop.Set();
            if (thread.IsAlive) thread.Join();
            for (int i = 0; i < 5 && !Flush() && !IsReplaced; i++) Thread.Sleep(1000);
            source.Dispose();
        }
    }
}
