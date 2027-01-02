using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Extensions.Configuration;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Clés de Vivox, qui transporte la voix : Vivox__Server, Vivox__Domain, Vivox__Issuer et Vivox__Key.
    /// Sans elles, le jeu marche mais on ne fait qu'écrire. La clé ne quitte jamais le serveur : il signe un laissez-passer à la fois.
    /// </summary>
    public sealed class VoiceKeys
    {
        const int LifeSeconds = 90;

        public string Server, Domain, Issuer, Key;
        int passes;

        public bool IsReady => !string.IsNullOrEmpty(Server) && !string.IsNullOrEmpty(Domain) && !string.IsNullOrEmpty(Issuer) && !string.IsNullOrEmpty(Key);

        public static VoiceKeys From(IConfiguration configuration)
        {
            IConfigurationSection vivox = configuration.GetSection("Vivox");
            return new VoiceKeys { Server = Clean(vivox["Server"]), Domain = Clean(vivox["Domain"]), Issuer = Clean(vivox["Issuer"]), Key = Clean(vivox["Key"]) };
        }

        /// <summary>Une valeur collée depuis un téléphone garde souvent une espace ou un retour à la ligne : la signature serait fausse.</summary>
        static string Clean(string value) => value?.Trim() ?? "";

        /// <summary>L'adresse Vivox de ce joueur, et de lui seul.</summary>
        public bool IsPlayer(string address, string playerId) =>
            Regex.IsMatch(address, $@"^sip:\.{Regex.Escape(Issuer)}\.{Regex.Escape(playerId)}\.([0-9A-Za-z-]+\.)?@{Regex.Escape(Domain)}\z");

        /// <summary>L'adresse de ce salon. Les jeux d'avant la 0.6.2 demandent encore un salon à distance, que les navigateurs ne connaissent pas : il leur reste ouvert, avec sa portée.</summary>
        public bool IsRoom(string address, string room, int meters) =>
            IsRoom(address, "g", room, "") || meters > 0 && IsRoom(address, "d", room, $@"!p-{meters}-[0-9]+-[0-9.]+-[0-9]");

        bool IsRoom(string address, string kind, string room, string range) =>
            Regex.IsMatch(address, $@"^sip:confctl-{kind}-{Regex.Escape(Issuer)}\.{Regex.Escape(room)}(\.[0-9A-Za-z-]+)?{range}(\.[0-9A-Za-z-]+)?@{Regex.Escape(Domain)}\z");

        /// <param name="action">« login » pour se connecter, « join » pour entrer dans un salon.</param>
        public string Sign(string action, string player, string room, DateTime utcNow)
        {
            var claims = new Dictionary<string, object>
            {
                ["iss"] = Issuer, ["exp"] = new DateTimeOffset(utcNow).ToUnixTimeSeconds() + LifeSeconds, ["vxa"] = action, ["vxi"] = Interlocked.Increment(ref passes), ["f"] = player
            };
            if (room.Length > 0) claims["t"] = room;
            string signed = Encode(Encoding.UTF8.GetBytes("{}")) + "." + Encode(JsonSerializer.SerializeToUtf8Bytes(claims));
            return signed + "." + Encode(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Key), Encoding.UTF8.GetBytes(signed)));
        }

        static string Encode(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>
    /// La voix : de loin pendant un appel, de près entre gens de la même rue ou de la même maison.
    /// Le serveur dit dans quel salon chacun peut entrer, et refuse tous les autres. Le son, lui, ne passe pas par ici.
    /// </summary>
    public sealed partial class GameServer
    {
        const int VoiceMilliseconds = 500;

        /// <summary>On entre dans le cercle de quelqu'un un peu avant de l'entendre, et l'on en sort un peu après : la connexion a le temps de se faire.</summary>
        public const float CircleEnter = 8f, CircleLeave = 12f;

        long nextVoice;

        /// <summary>Null : pas de voix.</summary>
        public VoiceKeys Voice;

        /// <summary>Où s'écrivent les pannes de la voix. Jamais un nom, une adresse ni un laissez-passer.</summary>
        public Action<string> VoiceLog = Console.WriteLine;

        /// <summary>Le salon où ce joueur a sa place, ou vide. L'appel passe avant les gens autour.</summary>
        string RoomOf(Player player, out int meters)
        {
            meters = 0;
            if (!MaySpeak(player.Account) || StaysHome(player.Account)) return "";
            // Les deux villes ont les mêmes rues : jamais le même salon.
            string town = Town == Town.Youth ? "jeunes-" : "";
            if (player.Call != null && player.Call.AnsweredAt > 0) return $"{town}appel-{player.Call.VoiceId}";
            meters = Protocol.VoiceMeters;
            if (player.Instance != null)
            {
                // Chez les jeunes, on ne se parle qu'entre amis : pas dans une rue ouverte à tous.
                if (Town == Town.Youth) return "";
                return "cercle-" + CircleOf(player);
            }
            Player host = player.Host ?? player;
            if (player.Host == null && player.Account.World.VisitorCount == 0) return "";
            // Bloqué par quelqu'un de la maison : il ne l'entend plus et n'est plus entendu.
            foreach (Player other in Housemates(player))
                if (other.Account.Blocked.Contains(player.Account.Id) || Town == Town.Youth && !other.Account.Friends.Contains(player.Account.Id)) return "";
            return $"{town}maison-" + host.Account.Id;
        }

        static string NewCircle() => Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();

        /// <summary>Le cercle de voix où il se tient. Une autre rue : un autre cercle.</summary>
        static string CircleOf(Player player)
        {
            if (player.CircleStreet != player.Instance) (player.CircleStreet, player.Circle) = (player.Instance, null);
            return player.Circle ??= NewCircle();
        }

        MapPoint EarOf(Player player)
        {
            if (player.Car != null) return player.Car.State.Place;
            player.Walk.At(Now, out MapPoint place, out _);
            return place;
        }

        /// <summary>
        /// Ceux qui sont proches partagent un salon, et eux seuls : on ne peut pas écouter toute la rue. Le jeu baisse ensuite chaque voix avec la distance.
        /// Quand un cercle se coupe ou se rejoint, le plus grand garde son nom, pour que la conversation ne saute pas.
        /// </summary>
        void GatherCircles(List<Player> people)
        {
            var left = people.Where(player => player.IsConnected).ToList();
            if (left.Count == 0) return;
            var ears = left.ToDictionary(player => player, EarOf);
            var circles = new List<List<Player>>();
            while (left.Count > 0)
            {
                var circle = new List<Player> { left[0] };
                left.RemoveAt(0);
                for (int i = 0; i < circle.Count; i++)
                {
                    Player here = circle[i];
                    foreach (Player other in left.Where(other => StreetMap.Distance(ears[here], ears[other]) < (CircleOf(here) == CircleOf(other) ? CircleLeave : CircleEnter)).ToList())
                    {
                        circle.Add(other);
                        left.Remove(other);
                    }
                }
                circles.Add(circle);
            }
            var taken = new HashSet<string>();
            foreach (List<Player> circle in circles.OrderByDescending(one => one.Count))
            {
                string name = circle.GroupBy(CircleOf).Where(same => !taken.Contains(same.Key)).OrderByDescending(same => same.Count()).ThenBy(same => same.Key, StringComparer.Ordinal).FirstOrDefault()?.Key ?? NewCircle();
                taken.Add(name);
                foreach (Player player in circle) player.Circle = name;
            }
        }

        /// <summary>Dit au téléphone dans quel salon il peut entrer, quand ça change.</summary>
        void SyncVoice(Player player)
        {
            if (Voice == null || !player.IsConnected) return;
            string room = RoomOf(player, out int meters);
            if (player.VoiceRoom == room) return;
            player.VoiceRoom = room;
            player.Send(new PacketWriter(ServerMessage.Voice).Add(Voice.Server).Add(Voice.Domain).Add(Voice.Issuer).Add(room).Add((byte)meters));
        }

        void TickVoice(long now)
        {
            if (Voice == null || now < nextVoice) return;
            nextVoice = now + VoiceMilliseconds;
            foreach (Instance street in players.Values.Where(player => player.Instance != null).Select(player => player.Instance).Distinct().ToList()) GatherCircles(street.Players);
            foreach (Player player in players.Values) SyncVoice(player);
        }

        /// <summary>Le téléphone demande à entrer. Text = « login » ou « join », l'adresse du joueur, puis celle du salon.</summary>
        void AskVoice(Player player, string text, int ticket)
        {
            if (Voice == null) return;
            string[] parts = text.Split(' ');
            string room = RoomOf(player, out int meters), pass = "";
            if (room.Length > 0 && parts.Length > 1 && Voice.IsPlayer(parts[1], player.Account.Id))
            {
                if (parts[0] == "login") pass = Voice.Sign("login", parts[1], "", utcNow());
                else if (parts[0] == "join" && parts.Length > 2 && Voice.IsRoom(parts[2], room, meters)) pass = Voice.Sign("join", parts[1], parts[2], utcNow());
            }
            if (pass.Length == 0) VoiceLog($"Voix : laissez-passer refusé ({(room.Length == 0 ? "aucun salon pour ce joueur" : parts[0] == "login" ? "adresse du joueur" : parts[0] == "join" ? "adresse du salon" : "action inconnue")}).");
            player.Send(new PacketWriter(ServerMessage.VoicePass).Add(ticket).Add(pass));
        }

        /// <summary>Un téléphone dit si la voix marche. Le texte vient de lui : il est raccourci et nettoyé avant d'aller au journal, quarante fois par joueur au plus.</summary>
        void HearReport(Player player, string text, int step)
        {
            if (Voice == null || ++player.VoiceReports > 40) return;
            text = Regex.Replace(text, "sip:[^ ]*|[0-9A-Za-z_.@+/=-]{40,}", "…");
            text = Regex.Replace(text, @"[^\p{L}\p{N} .,:;()'’…_/-]+", " ");
            if (text.Length > Protocol.MaxVoiceReport) text = text.Substring(0, Protocol.MaxVoiceReport);
            VoiceLog(step == 0 ? $"Voix : connectée, {text}" : $"Voix : échec à l'étape {step}, {text}");
        }
    }
}
