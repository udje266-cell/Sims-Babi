using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// La discussion générale : tous ceux qui sont en ligne lisent et écrivent, où qu'ils soient. Mêmes filtres qu'une parole dans la rue.
    /// Rien n'est enregistré : elle repart de zéro quand le serveur redémarre.
    /// Elle n'existe pas dans la ville des jeunes, où l'on ne se parle librement qu'entre amis.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Entre deux phrases de la même personne, et avant de pouvoir redire la même : une personne seule ne remplit pas l'écran de tous.</summary>
        public const int TownTalkMilliseconds = 3000, TownRepeatMilliseconds = 60000;

        readonly List<TownLine> townLines = new List<TownLine>();

        void FollowTown(Player player)
        {
            player.FollowsTown = Town == Town.Main;
            // Un jeu d'avant la 0.7.3 ne pose jamais cette question, et n'a pas les missions des échelons.
            player.KnowsGrades = true;
            SendTownTalk(player);
        }

        bool HearsTown(Player player) => player.FollowsTown && player.IsConnected && !StaysHome(player.Account);

        int OnlineCount => players.Values.Count(player => player.IsConnected);

        void SendTownTalk(Player player)
        {
            if (!HearsTown(player)) return;
            List<TownLine> seen = townLines.Where(line => !player.Account.Blocked.Contains(line.Id) && store.Find(line.Id)?.Blocked.Contains(player.Account.Id) != true).ToList();
            PacketWriter packet = new PacketWriter(ServerMessage.TownTalk).Add((byte)1).Add(OnlineCount).Add(seen.Count);
            foreach (TownLine line in seen) line.Write(packet);
            player.Send(packet);
        }

        void SayToTown(Player player, string text)
        {
            if (Town != Town.Main) return;
            if (text.Length > Protocol.MaxChatLength) text = text[..Protocol.MaxChatLength];
            if (!MaySay(player, text)) return;
            string clean = filter.Clean(text);
            if (clean.Length == 0) return;
            long now = Now;
            if (player.TownAt > 0 && now - player.TownAt < TownTalkMilliseconds)
            {
                player.Notify("Doucement : laisse quelques secondes entre deux messages à tout le monde.");
                return;
            }
            if (clean == player.TownText && now - player.TownAt < TownRepeatMilliseconds)
            {
                player.Notify("Tu viens de l'écrire.");
                return;
            }
            if (!IsCalm(player)) return;
            (player.TownText, player.TownAt) = (clean, now);
            var line = new TownLine { Id = player.Account.Id, Name = player.Account.Name, Text = clean, At = now };
            townLines.Add(line);
            if (townLines.Count > TownLine.Kept) townLines.RemoveAt(0);
            PacketWriter packet = new PacketWriter(ServerMessage.TownTalk).Add((byte)0).Add(OnlineCount).Add(1);
            line.Write(packet);
            foreach (Player other in players.Values)
            {
                if (!HearsTown(other) || !CanSee(player, other)) continue;
                other.Send(packet);
                if (other != player) Remember(other, player, "(à tous) " + text);
            }
        }
    }
}
