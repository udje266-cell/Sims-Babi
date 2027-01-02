using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Extensions.Configuration;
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

        /// <summary>L'adresse de ce salon. La portée de la voix en fait partie : un téléphone modifié ne peut pas écouter de plus loin.</summary>
        public bool IsRoom(string address, string room, int meters)
        {
            string kind = meters > 0 ? "d" : "g", range = meters > 0 ? $@"!p-{meters}-[0-9]+-[0-9.]+-[0-9]" : "";
            return Regex.IsMatch(address, $@"^sip:confctl-{kind}-{Regex.Escape(Issuer)}\.{Regex.Escape(room)}(\.[0-9A-Za-z-]+)?{range}(\.[0-9A-Za-z-]+)?@{Regex.Escape(Domain)}\z");
        }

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
                // Pas de barre dans un nom de salon.
                string street = player.District.Area != null ? $"{player.District.Commune.Id.Replace('/', '.')}.{player.District.Block}" : player.District.Commune.Id;
                return $"rue-{street}-{player.Instance.Number}";
            }
            Player host = player.Host ?? player;
            if (player.Host == null && player.Account.World.VisitorCount == 0) return "";
            // Bloqué par quelqu'un de la maison : il ne l'entend plus et n'est plus entendu.
            foreach (Player other in Housemates(player))
                if (other.Account.Blocked.Contains(player.Account.Id) || Town == Town.Youth && !other.Account.Friends.Contains(player.Account.Id)) return "";
            return $"{town}maison-" + host.Account.Id;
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

        /// <summary>Un téléphone dit si la voix marche. Le texte vient de lui : il est raccourci et nettoyé avant d'aller au journal, dix fois par joueur au plus.</summary>
        void HearReport(Player player, string text, int step)
        {
            if (Voice == null || ++player.VoiceReports > 10) return;
            text = Regex.Replace(text, "sip:[^ ]*|[0-9A-Za-z_.@+/=-]{40,}", "…");
            text = Regex.Replace(text, @"[^\p{L}\p{N} .,:;()'’…_/-]+", " ");
            if (text.Length > Protocol.MaxVoiceReport) text = text.Substring(0, Protocol.MaxVoiceReport);
            VoiceLog(step == 0 ? $"Voix : connectée, {text}" : $"Voix : échec à l'étape {step}, {text}");
        }
    }
}
