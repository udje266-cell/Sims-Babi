using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Une demande envoyée. Annulée, elle reste ici sans être ouverte, le temps de la semaine d'attente.</summary>
    public sealed class SentRequest
    {
        public DateTime At { get; set; }
        public bool IsOpen { get; set; }
    }

    /// <summary>Une nouvelle gardée pour un joueur absent.</summary>
    public sealed class SocialNews
    {
        public NewsKind Kind { get; set; }
        public string From { get; set; }
        public DateTime At { get; set; }

        /// <summary>Annoncée au joueur, puis vue dans l'onglet « Demandes ».</summary>
        public bool IsTold { get; set; }
        public bool IsRead { get; set; }
    }

    public enum NewsKind { Asked, Accepted }

    /// <summary>Demandes d'amitié reçues et envoyées, et nouvelles gardées. Un refus et un blocage ne se disent jamais à celui qui a demandé.</summary>
    public sealed partial class GameServer
    {
        const int DaysBetweenRequests = 7, MaxNews = 40, NewsDays = 14;

        /// <summary>Les demandes d'avant n'étaient notées que chez celui qui les a reçues.</summary>
        void LoadRequests(List<(string From, string To)> asked)
        {
            foreach ((string from, string to) in asked)
            {
                if (store.Find(from) is not { } asker || !asker.AskedTo.TryAdd(to, new SentRequest { At = utcNow(), IsOpen = true })) continue;
                store.Save(asker);
            }
        }

        static bool IsWaitingFor(Account me, string id) => me.AskedTo.TryGetValue(id, out SentRequest sent) && sent.IsOpen;

        /// <summary>Jours à attendre avant de demander de nouveau au même joueur, 0 s'il n'y a plus à attendre.</summary>
        int DaysLeft(SentRequest sent) => Math.Max(0, (int)Math.Ceiling((sent.At.AddDays(DaysBetweenRequests) - utcNow()).TotalDays));

        static string InDays(int days) => days <= 1 ? "demain" : $"dans {days} jours";

        void AskFriend(Player player, string id)
        {
            Account other = store.Find(id), me = player.Account;
            if (other == null || other == me || me.Friends.Contains(id)) return;
            if (me.FriendRequests.Contains(id))
            {
                AcceptFriend(player, id);
                return;
            }
            string problem = WhyCannotAsk(me, other);
            if (problem != null) player.Notify(problem);
            else
            {
                me.AskedTo[id] = new SentRequest { At = utcNow(), IsOpen = true };
                // Réponse identique en cas de blocage ou de refus récent : la personne n'a pas à le savoir.
                player.Notify($"Demande envoyée à {other.Name}.");
                Deliver(me, other);
                Save(me);
            }
            // Même refusée par le serveur : l'écran avait peut-être déjà écrit « Demande envoyée ».
            SendRequests(player);
        }

        string WhyCannotAsk(Account me, Account other)
        {
            if (me.Blocked.Contains(other.Id)) return $"Débloque d'abord {other.Name}.";
            // Le réglage se dit avant tout le reste : un joueur bloqué reçoit la même réponse que les autres.
            if (!TakesRequests(other, me))
                return other.TakesRequestsFrom == Audience.Nobody ? $"{other.Name} ne prend pas de demandes d'ami." : $"{other.Name} ne prend que les demandes de joueurs déjà croisés.";
            if (me.AskedTo.TryGetValue(other.Id, out SentRequest sent) && DaysLeft(sent) is int days && days > 0)
                return sent.IsOpen ? $"{other.Name} a déjà ta demande." : $"Tu as annulé ta demande à {other.Name}. Tu pourras la refaire {InDays(days)}.";
            if (sent == null && me.AskedTo.Values.Count(request => request.IsOpen) >= MaxFriends) return "Trop de demandes sans réponse. Annules-en d'abord.";
            return MayAskToday(me) ? null : "Tu as envoyé beaucoup de demandes. Réessaie demain.";
        }

        void Deliver(Account me, Account other)
        {
            if (other.Blocked.Contains(me.Id) || other.FriendRequests.Count >= MaxFriends) return;
            if (other.Refused.TryGetValue(me.Id, out DateTime at) && utcNow() < at.AddDays(DaysBetweenRequests)) return;
            other.Refused.Remove(me.Id);
            if (!other.FriendRequests.Add(me.Id)) return;
            AddNews(other, NewsKind.Asked, me, $"{me.Name} veut devenir ton ami.");
            Save(other);
            Player online = players.GetValueOrDefault(other.Id);
            SendFriends(online);
            SendRequests(online);
        }

        void AcceptFriend(Player player, string id)
        {
            Account other = store.Find(id), me = player.Account;
            if (other == null || !me.FriendRequests.Contains(id)) return;
            // La demande reste : elle s'acceptera quand il y aura de la place.
            if (me.Friends.Count >= MaxFriends || other.Friends.Count >= MaxFriends)
            {
                player.Notify(me.Friends.Count >= MaxFriends ? "Ta liste d'amis est pleine." : $"La liste d'amis de {other.Name} est pleine.");
                return;
            }
            me.Friends.Add(id);
            other.Friends.Add(me.Id);
            Forget(me, other);
            Forget(other, me);
            player.Notify($"{other.Name} et toi êtes amis !");
            me.World.Report(Wish.MadeFriend);
            Player online = players.GetValueOrDefault(id);
            online?.Account.World.Report(Wish.MadeFriend);
            AddNews(other, NewsKind.Accepted, me, $"{me.Name} et toi êtes amis !");
            Save(me);
            Save(other);
            foreach (Player one in new[] { player, online })
            {
                SendFriends(one);
                SendRequests(one);
            }
        }

        /// <summary>Efface de ce compte tout ce qui reste d'une demande avec l'autre.</summary>
        static void Forget(Account account, Account other)
        {
            account.FriendRequests.Remove(other.Id);
            account.AskedTo.Remove(other.Id);
            account.Refused.Remove(other.Id);
            account.News.RemoveAll(news => news.From == other.Id);
        }

        /// <summary>Refuse une demande, sans que l'autre l'apprenne. Faux s'il n'y en avait pas.</summary>
        bool RefuseFriend(Account me, string id)
        {
            if (!me.FriendRequests.Remove(id)) return false;
            foreach (string old in me.Refused.Where(pair => utcNow() >= pair.Value.AddDays(DaysBetweenRequests)).Select(pair => pair.Key).ToList()) me.Refused.Remove(old);
            me.Refused[id] = utcNow();
            me.News.RemoveAll(news => news.From == id);
            return true;
        }

        void CancelRequest(Player player, string id)
        {
            Account me = player.Account;
            if (!IsWaitingFor(me, id)) return;
            foreach (string old in me.AskedTo.Where(pair => !pair.Value.IsOpen && DaysLeft(pair.Value) == 0).Select(pair => pair.Key).ToList()) me.AskedTo.Remove(old);
            me.AskedTo[id].IsOpen = false;
            TakeBack(me, store.Find(id));
            Save(me);
            player.Notify("Demande annulée.");
            SendRequests(player);
        }

        /// <summary>Retire à l'autre la demande qu'il n'a pas encore lue.</summary>
        void TakeBack(Account me, Account other)
        {
            if (other == null || !other.FriendRequests.Remove(me.Id)) return;
            other.News.RemoveAll(news => news.From == me.Id);
            Save(other);
            Player online = players.GetValueOrDefault(other.Id);
            SendFriends(online);
            SendRequests(online);
        }

        // ---------------------------------------------------------------- Nouvelles

        /// <summary>Dite tout de suite à un joueur connecté, gardée pour les autres.</summary>
        void AddNews(Account account, NewsKind kind, Account from, string text)
        {
            Player online = players.GetValueOrDefault(account.Id);
            bool isTold = online != null && online.IsConnected;
            if (isTold) online.Notify(text);
            account.News.RemoveAll(news => news.From == from.Id || utcNow() > news.At.AddDays(NewsDays));
            account.News.Add(new SocialNews { Kind = kind, From = from.Id, At = utcNow(), IsTold = isTold, IsRead = isTold });
            if (account.News.Count > MaxNews) account.News.RemoveAt(0);
        }

        /// <summary>À la connexion, une seule phrase pour tout ce qui est arrivé entre-temps.</summary>
        void TellNews(Player player)
        {
            List<SocialNews> untold = player.Account.News.Where(news => !news.IsTold).ToList();
            if (untold.Count == 0) return;
            foreach (SocialNews news in untold) news.IsTold = true;
            string Names(NewsKind kind, string one, string many)
            {
                string[] names = untold.Where(news => news.Kind == kind).Select(news => store.Find(news.From)?.Name).Where(name => name != null).ToArray();
                return names.Length == 0 ? null : names.Length == 1 ? $"{names[0]} {one}." : $"{names.Length} joueurs {many}.";
            }
            string text = string.Join(" ", new[]
            {
                Names(NewsKind.Accepted, "a accepté ta demande d'ami", "ont accepté ta demande d'ami"), Names(NewsKind.Asked, "veut devenir ton ami", "veulent devenir tes amis")
            }.Where(part => part != null));
            if (text.Length > 0) player.Notify("Pendant ton absence : " + text);
        }

        static void SeeRequests(Player player)
        {
            foreach (SocialNews news in player.Account.News) news.IsTold = news.IsRead = true;
        }

        /// <summary>Demandes reçues, demandes envoyées, puis demandes acceptées par d'autres. Les plus récentes d'abord.</summary>
        void SendRequests(Player player)
        {
            if (player == null || !player.IsConnected) return;
            Account me = player.Account;
            var packet = new PacketWriter(ServerMessage.Requests);
            void List(IEnumerable<(string Id, DateTime? At, bool Flag)> rows)
            {
                var known = rows.Select(row => (Other: store.Find(row.Id), row.At, row.Flag)).Where(row => row.Other != null).OrderByDescending(row => row.At ?? DateTime.MinValue).ToList();
                packet.Add(known.Count);
                foreach ((Account other, DateTime? at, bool flag) in known)
                    packet.Add(other.Id).Add(other.Name).Add(other.Code).Add(other.Look)
                        .Add((byte)(at == null ? PlayerNote.NoDate : Math.Clamp((utcNow().Date - at.Value.Date).Days, 0, PlayerNote.NoDate - 1))).Add((byte)(flag ? 1 : 0));
            }
            List(me.FriendRequests.Select(id => (id, me.News.Find(news => news.From == id)?.At, false)));
            List(me.AskedTo.Where(pair => pair.Value.IsOpen).Select(pair => (pair.Key, (DateTime?)pair.Value.At, DaysLeft(pair.Value) == 0)));
            List(me.News.Where(news => news.Kind == NewsKind.Accepted && utcNow() <= news.At.AddDays(NewsDays)).Select(news => (news.From, (DateTime?)news.At, news.IsRead)));
            player.Send(packet);
        }
    }
}
