using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Retrouver un joueur où qu'il soit dans la ville, par son nom ou par son code.</summary>
    public sealed partial class GameServer
    {
        const int SearchesPerWindow = 10, SearchWindowMilliseconds = 60000, AskedPerDay = 20, ProfilesPerWindow = 40, MaxMet = 200, AwayAfterMilliseconds = 300000;

        readonly IPlayerDirectory directory = new PlayerDirectory();

        /// <summary>Heures des dernières recherches, par compte : se reconnecter ne remet pas le compteur à zéro.</summary>
        readonly Dictionary<string, Queue<long>> searches = new Dictionary<string, Queue<long>>(), profiles = new Dictionary<string, Queue<long>>();

        /// <summary>Au démarrage, tous les comptes entrent dans l'annuaire. Ceux d'avant reçoivent leur code.</summary>
        void LoadAccounts()
        {
            // Un seul passage : avec beaucoup de comptes, c'est la lecture du disque qui coûte.
            List<string> newcomers = new List<string>(), hosts = new List<string>();
            var asked = new List<(string From, string To)>();
            List<string> signers = new List<string>(), owing = new List<string>(), collecting = new List<string>();
            store.Load(account =>
            {
                if (!LoadTown(account)) return;
                LoadLots(account);
                LoadStar(account);
                LoadProperties(account);
                if (account.FirmPayments.Count > 0) firmPayers.Add(account.Id);
                if (string.IsNullOrEmpty(account.Code)) newcomers.Add(account.Id);
                else List(account);
                if (account.Meetups.Count > 0) hosts.Add(account.Id);
                if (account.Bills.Count > 0 || account.Deals.Count > 0) signers.Add(account.Id);
                if (account.Owed.Count > 0) owing.Add(account.Id);
                if (account.Collected.Count > 0) collecting.Add(account.Id);
                foreach (string id in account.FriendRequests) asked.Add((id, account.Id));
            });
            foreach (string id in newcomers)
            {
                Account account = store.Find(id);
                List(account);
                store.Save(account);
            }
            LoadRequests(asked);
            foreach (string id in hosts) LoadMeetups(store.Find(id));
            foreach (string id in signers) LoadPapers(store.Find(id));
            ResumeMoney(owing, collecting);
        }

        void List(Account account)
        {
            if (string.IsNullOrEmpty(account.Code)) account.Code = directory.NewCode();
            directory.Put(account.Id, account.Code, account.Name, account.CanBeFoundByName);
        }

        bool ApplySocial(Player player, ClientAction action)
        {
            if (ApplyOuting(player, action)) return true;
            switch (action.Kind)
            {
                case ActionKind.SearchPlayers: SearchPlayers(player, action.Text); return true;
                case ActionKind.SetFindable:
                    player.Account.IsFindable = action.Value == 1;
                    List(player.Account);
                    SendCard(player);
                    return true;
                case ActionKind.SetPrivacy: SetPrivacy(player, action.Value); return true;
                case ActionKind.SeePlayer: SeePlayer(player, action.Text); return true;
                case ActionKind.CancelRequest: CancelRequest(player, action.Text); return true;
                case ActionKind.SeeRequests: SeeRequests(player); return true;
                case ActionKind.SeeFriends: SeeFriends(player); return true;
                default: return false;
            }
        }

        static void SendCard(Player player) =>
            player.Send(new PacketWriter(ServerMessage.Card).Add(player.Account.Code).Add((byte)(player.Account.CanBeFoundByName ? 1 : 0))
                .Add((byte)player.Account.ShowsPlaceTo).Add((byte)player.Account.ShowsStateTo).Add((byte)player.Account.TakesRequestsFrom)
                .Add((byte)player.Account.ShowsStoryTo).Add(player.Account.Story));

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
            if (!IsUnder(searches, player.Account.Id, SearchesPerWindow))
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
                packet.Add(other.Id).Add(other.Name).Add(other.Code).Add((byte)(IsWaitingFor(player.Account, other.Id) ? 1 : 0))
                    .Add((byte)StateFor(player.Account, other)).Add(other.Look);
            player.Send(packet);
        }

        bool IsUnder(Dictionary<string, Queue<long>> counts, string id, int most)
        {
            long now = Now;
            if (counts.Count > 5000)
                foreach (string old in counts.Where(pair => now - pair.Value.Last() > SearchWindowMilliseconds).Select(pair => pair.Key).ToList()) counts.Remove(old);
            if (!counts.TryGetValue(id, out Queue<long> times)) counts.Add(id, times = new Queue<long>());
            while (times.Count > 0 && now - times.Peek() > SearchWindowMilliseconds) times.Dequeue();
            if (times.Count >= most) return false;
            times.Enqueue(now);
            return true;
        }

        // ---------------------------------------------------------------- Confidentialité

        void SetPrivacy(Player player, int value)
        {
            Account me = player.Account;
            var audience = (Audience)(value & 3);
            if (value < 0 || audience > Audience.Nobody) return;
            switch ((PrivacySetting)(value >> 2))
            {
                // Un inconnu ne voit jamais où l'on est.
                case PrivacySetting.Place when audience != Audience.Everyone: me.PlaceFor = audience; break;
                case PrivacySetting.State: me.StateFor = audience; break;
                case PrivacySetting.Requests: me.RequestsFrom = audience; break;
                case PrivacySetting.Story: me.StoryFor = audience; break;
                default: return;
            }
            SendCard(player);
            TellFriends(player);
        }

        /// <summary>L'état de ce joueur tel que « me » a le droit de le voir. Un ami à qui on le cache voit « hors ligne ».</summary>
        FriendState StateFor(Account me, Account other)
        {
            bool isFriend = other.Friends.Contains(me.Id);
            if (other.ShowsStateTo == Audience.Nobody) return isFriend ? FriendState.Offline : FriendState.Hidden;
            FriendState state = StateOf(other.Id);
            if (isFriend) return state;
            // La prison ne regarde que les amis.
            return other.ShowsStateTo != Audience.Everyone ? FriendState.Hidden : state == FriendState.Jailed ? FriendState.Online : state;
        }

        static bool TakesRequests(Account other, Account me) =>
            other.TakesRequestsFrom == Audience.Everyone || other.TakesRequestsFrom == Audience.Known && other.Met.Contains(me.Id);

        /// <summary>Deux joueurs se retrouvent dans la même rue ou le même magasin.</summary>
        static void Meet(Account a, Account b)
        {
            void Note(Account account, string id)
            {
                account.Met.Remove(id);
                account.Met.Add(id);
                if (account.Met.Count > MaxMet) account.Met.RemoveAt(0);
            }
            Note(a, b.Id);
            Note(b, a.Id);
        }

        bool IsAway(Player player) => !player.IsConnected || Now - player.ActiveAt > AwayAfterMilliseconds;

        void SyncAway(Player player)
        {
            if (IsAway(player) == player.IsShownAway) return;
            player.IsShownAway = !player.IsShownAway;
            TellFriends(player);
        }

        // ---------------------------------------------------------------- Fiche

        void SeePlayer(Player player, string id)
        {
            Account me = player.Account;
            var packet = new PacketWriter(ServerMessage.Profile).Add(id);
            bool isAllowed = IsUnder(profiles, me.Id, ProfilesPerWindow);
            if (!isAllowed || !(Reachable(me, id) is { } other))
            {
                player.Send(packet.Add((byte)(isAllowed ? ProfileState.Unknown : ProfileState.TooMany)));
                return;
            }
            bool isFriend = me.Friends.Contains(id);
            packet.Add((byte)ProfileState.Shown).Add(other.Name).Add(other.Code).Add(other.Look).Add((byte)StateFor(me, other))
                .Add(isFriend ? PlaceFor(me, other) : "").Add(isFriend ? other.World?.Persona.Id ?? other.Life?.persona ?? "" : "");
            // Un métier illégal ne se lit nulle part.
            Job job = isFriend ? other.World?.Job ?? Job.Find(other.Life?.jobId) : null;
            packet.Add(job == null || job.IsIllegal ? "" : job.Id);
            packet.Add((byte)((isFriend ? 1 : 0) | (IsWaitingFor(me, id) ? 2 : 0) | (TakesRequests(other, me) ? 4 : 0)));
            string story = MayWrite(other) && (other.ShowsStoryTo == Audience.Everyone || other.ShowsStoryTo == Audience.Known && isFriend) ? other.Story : "";
            if (story.Length > 0) RememberText(player, other, "histoire", story);
            player.Send(packet.Add(story));
        }

        /// <summary>Le visage et le lieu de chaque ami. À part de la liste, qui part bien plus souvent.</summary>
        void SeeFriends(Player player)
        {
            Account me = player.Account;
            var packet = new PacketWriter(ServerMessage.FriendDetails).Add(me.Friends.Count);
            foreach (string id in me.Friends)
            {
                Account other = store.Find(id);
                packet.Add(id).Add(other.Look).Add(PlaceFor(me, other));
                PrivateMessage last = me.Talks.GetValueOrDefault(id)?.LastOrDefault();
                packet.Add((byte)(last != null ? 1 : 0));
                if (last == null) continue;
                string text = last.Text.Length > FriendDetail.PreviewLength ? last.Text[..FriendDetail.PreviewLength] : last.Text;
                packet.Add(new PrivateMessage { IsMine = last.IsMine, Text = text, At = last.At, Amount = last.Amount });
            }
            player.Send(packet);
        }

        /// <summary>La commune ou le quartier, jamais le logement ni le magasin. Vide si l'ami ne le montre pas.</summary>
        string PlaceFor(Account me, Account other)
        {
            FriendState state = StateFor(me, other);
            if (other.ShowsPlaceTo == Audience.Nobody || state != FriendState.Online && state != FriendState.Away) return "";
            return WhereIs(players[other.Id]);
        }

        static string WhereIs(Player friend)
        {
            if (friend.Host != null) return "en visite";
            if (friend.Instance == null) return "à la maison";
            // Une boutique est dans une galerie, qui est dans un quartier.
            string id = friend.District.Commune.Id;
            while (Shop.InPlan(id) is { } shop) id = shop.CommuneId;
            if (Workplace.Inside(id) is { } work) id = work.CommuneOf(id);
            Commune place = Abidjan.City.FindPlace(id);
            return place is Area area ? area.IsCenter ? area.Parent.Name : $"{area.Name}, {area.Parent.Name}" : place?.Name ?? "";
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
