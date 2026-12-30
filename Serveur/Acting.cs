using System.Collections.Generic;
using System.Text;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Jouer son personnage : l'action écrite, les phrases toutes faites et l'histoire sur sa fiche.</summary>
    public sealed partial class GameServer
    {
        const int StoriesPerWindow = 4;

        readonly Dictionary<string, Queue<long>> storyTimes = new Dictionary<string, Queue<long>>();

        bool ApplyActing(Player player, ClientAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.DoAct: DoAct(player, action.Text); return true;
                case ActionKind.SayPhrase:
                    if (Phrase.At(action.Value) is { } phrase) Say(player, phrase.Text);
                    return true;
                case ActionKind.SetStory: SetStory(player, action.Text); return true;
                default: return false;
            }
        }

        /// <summary>« Koffi cherche ses clés » : même portée et mêmes limites qu'un message.</summary>
        void DoAct(Player player, string text)
        {
            if (!MaySay(player, text)) return;
            if (player.Instance == null && Housemates(player).Count == 0 || !IsCalm(player)) return;
            string clean = Tidy(text, Protocol.MaxActLength);
            if (clean.Length == 0) return;
            string typed = "(action) " + Cut(text, Protocol.MaxActLength);
            PacketWriter packet = new PacketWriter(ServerMessage.Act).Add(player.Account.Id).Add(player.Account.Name).Add(clean);
            player.Send(packet);
            foreach (Player other in player.Instance == null ? Housemates(player) : player.Instance.Players)
            {
                if (other == player || !CanSee(player, other)) continue;
                if (player.Instance != null && StreetMap.Distance(PlaceOf(player.Walk), PlaceOf(other.Walk)) > Protocol.HearingMeters) continue;
                other.Send(packet);
                Remember(other, player, typed);
            }
        }

        void SetStory(Player player, string text)
        {
            Account me = player.Account;
            // Effacer reste possible.
            if (text.Length > 0 && !MayWrite(me))
            {
                player.Notify("Tu ne peux pas écrire d'histoire pour le moment.");
                SendCard(player);
                return;
            }
            string clean = Tidy(text, Protocol.MaxStoryLength);
            if (clean != me.Story)
            {
                if (IsUnder(storyTimes, me.Id, StoriesPerWindow)) me.Story = clean;
                else player.Notify("Attends une minute avant de changer encore ton histoire.");
            }
            // Même refusée : l'écran reprend ce que le serveur garde.
            SendCard(player);
        }

        /// <summary>Un texte sur une seule ligne, filtré, qui tient dans la place donnée.</summary>
        string Tidy(string text, int most)
        {
            var line = new StringBuilder();
            foreach (char c in Cut(text, most * 2))
            {
                bool isSpace = char.IsWhiteSpace(c) || char.IsControl(c);
                if (!isSpace) line.Append(c);
                else if (line.Length > 0 && line[^1] != ' ') line.Append(' ');
            }
            return Cut(filter.Clean(Cut(line.ToString(), most)), most).Trim();
        }

        /// <summary>Coupe sans laisser la moitié d'un émoji.</summary>
        static string Cut(string text, int most) => text.Length <= most ? text : text[..(char.IsHighSurrogate(text[most - 1]) ? most - 1 : most)];

        /// <summary>Un texte écrit par quelqu'un, peut-être absent, que ce joueur vient de lire : il part avec un signalement.</summary>
        static void RememberText(Player reader, Account writer, string kind, string text)
        {
            string line = $"{writer.Id} {writer.Name} ({kind}) : {text}";
            if (reader.HeardMessages.Contains(line)) return;
            reader.HeardMessages.Enqueue(line);
            if (reader.HeardMessages.Count > HeardMessagesKept) reader.HeardMessages.Dequeue();
        }
    }
}
