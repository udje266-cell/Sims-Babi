using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Retrouver un joueur où qu'il soit dans la ville, par son nom ou par son code.</summary>
    public sealed partial class GameServer
    {
        const int SearchesPerWindow = 10, SearchWindowMilliseconds = 60000, AskedPerDay = 20;

        readonly IPlayerDirectory directory = new PlayerDirectory();

        /// <summary>Heures des dernières recherches, par compte : se reconnecter ne remet pas le compteur à zéro.</summary>
        readonly Dictionary<string, Queue<long>> searches = new Dictionary<string, Queue<long>>();

        /// <summary>Au démarrage, tous les comptes entrent dans l'annuaire. Ceux d'avant reçoivent leur code.</summary>
        void LoadDirectory()
        {
            var newcomers = new List<Account>();
            foreach (Account account in store.All)
                if (string.IsNullOrEmpty(account.Code)) newcomers.Add(account);
                else List(account);
            foreach (Account account in newcomers)
            {
                List(account);
                store.Save(account);
            }
        }

        void List(Account account)
        {
            if (string.IsNullOrEmpty(account.Code)) account.Code = directory.NewCode();
            directory.Put(account.Id, account.Code, account.Name, account.CanBeFoundByName);
        }

        bool ApplySocial(Player player, ClientAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.SearchPlayers: SearchPlayers(player, action.Text); return true;
                case ActionKind.SetFindable:
                    player.Account.IsFindable = action.Value == 1;
                    List(player.Account);
                    SendCard(player);
                    return true;
                default: return false;
            }
        }

        static void SendCard(Player player) =>
            player.Send(new PacketWriter(ServerMessage.Card).Add(player.Account.Code).Add((byte)(player.Account.CanBeFoundByName ? 1 : 0)));

        void SearchPlayers(Player player, string text)
        {
            text = text.Trim();
            if (text.Length > Protocol.MaxSearchLength) text = text[..Protocol.MaxSearchLength];
            string code = Protocol.ReadCode(text);
            if (code == null && PlayerDirectory.WordsOf(text).All(word => word.Length < Protocol.MinSearchLength))
            {
                SendFound(player, SearchState.TooShort, new List<Account>());
                return;
            }
            if (!CanSearch(player.Account.Id))
            {
                SendFound(player, SearchState.TooMany, new List<Account>());
                return;
            }

            var found = new List<Account>();
            if (code != null && Reachable(player.Account, directory.FindByCode(code)) is { } owner) found.Add(owner);
            else
                foreach (string id in directory.FindByName(text))
                {
                    // Un de plus que la page, pour savoir s'il en reste.
                    if (found.Count > Protocol.MaxFound) break;
                    if (Reachable(player.Account, id) is { } other) found.Add(other);
                }
            bool hasMore = found.Count > Protocol.MaxFound;
            if (hasMore) found.RemoveAt(Protocol.MaxFound);
            SendFound(player, hasMore ? SearchState.More : SearchState.Done, found);
        }

        /// <summary>Un blocage, dans un sens ou dans l'autre, rend le compte introuvable : la réponse est la même que s'il n'existait pas.</summary>
        Account Reachable(Account me, string id)
        {
            Account other = id == null ? null : store.Find(id);
            return other == null || other == me || me.Blocked.Contains(other.Id) || other.Blocked.Contains(me.Id) ? null : other;
        }

        void SendFound(Player player, SearchState state, List<Account> found)
        {
            var packet = new PacketWriter(ServerMessage.Found).Add((byte)state).Add((byte)found.Count);
            foreach (Account other in found)
                packet.Add(other.Id).Add(other.Name).Add(other.Code).Add((byte)(other.FriendRequests.Contains(player.Account.Id) ? 1 : 0));
            player.Send(packet);
        }

        bool CanSearch(string id)
        {
            long now = Now;
            if (searches.Count > 5000)
                foreach (string old in searches.Where(pair => now - pair.Value.Last() > SearchWindowMilliseconds).Select(pair => pair.Key).ToList()) searches.Remove(old);
            if (!searches.TryGetValue(id, out Queue<long> times)) searches.Add(id, times = new Queue<long>());
            while (times.Count > 0 && now - times.Peek() > SearchWindowMilliseconds) times.Dequeue();
            if (times.Count >= SearchesPerWindow) return false;
            times.Enqueue(now);
            return true;
        }

        /// <summary>Vingt demandes d'amitié par jour réel : la recherche ne doit pas servir à en envoyer à toute la ville.</summary>
        bool MayAskToday(Account account)
        {
            DateTime today = utcNow().Date;
            if (account.AskedOn != today)
            {
                account.AskedOn = today;
                account.AskedCount = 0;
            }
            if (account.AskedCount >= AskedPerDay) return false;
            account.AskedCount++;
            return true;
        }
    }
}
