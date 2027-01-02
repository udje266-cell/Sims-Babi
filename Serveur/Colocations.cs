using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Deux joueurs amis qui habitent ensemble. Rangé dans le compte de celui qui reçoit ; l'autre garde son identifiant.
    /// Chacun garde son argent, ses affaires et son propre logement : la colocation est une clé, un lit et une part du loyer.
    /// </summary>
    public sealed class Flat
    {
        public string TenantId { get; set; }

        /// <summary>Somme acceptée, par mois de jeu ; elle ne monte jamais sans nouvel accord.</summary>
        public int Share { get; set; }

        /// <summary>Prochain paiement, en minutes de jeu, et mois de suite sans payer.</summary>
        public double NextAt { get; set; }
        public int Missed { get; set; }
    }

    /// <summary>Ceux qui habitent avec le joueur : les gens du jeu (règles dans Household), et un autre joueur.</summary>
    public sealed partial class GameServer
    {
        const double FlatMonth = GameClock.DaysPerMonth * GameClock.MinutesPerDay;
        const int MaxMissedRent = 2;

        /// <summary>Vrai si l'action concerne ceux qui habitent ensemble ; elle est alors appliquée.</summary>
        bool ApplyHousehold(Player player, ClientAction action)
        {
            World world = player.Account.World;
            Neighbour person = Household.Person(action.Text);
            bool isAtHome = player.Host == null && player.Instance == null;
            switch (action.Kind)
            {
                case ActionKind.InviteHousemate:
                    if (person != null) world.Household.Invite(person);
                    return true;
                case ActionKind.SendHousemateAway:
                    if (person != null) world.Household.AskToLeave(person);
                    return true;
                case ActionKind.KeepHousemate:
                    if (person != null) world.Household.Keep(person);
                    return true;
                case ActionKind.AskChore:
                    if (person != null && isAtHome) world.Household.AskChore(person);
                    return true;
                case ActionKind.WashDishes:
                    if (isAtHome) world.Household.Wash();
                    return true;
                case ActionKind.TakeParcel:
                case ActionKind.StoreParcel:
                    string problem = isAtHome ? world.Orders.WhyCannotHandle() : "Rentre d'abord chez toi";
                    if (problem != null) player.Notify(problem + ".");
                    else if (action.Kind == ActionKind.TakeParcel) world.Orders.Take();
                    else world.Orders.Store();
                    return true;
                case ActionKind.EatPlate:
                case ActionKind.ClearTable:
                case ActionKind.WashPlate:
                    if (!isAtHome) player.Notify("Rentre d'abord chez toi.");
                    else if (action.Kind == ActionKind.EatPlate) world.Meals.GoAndEat();
                    else if (action.Kind == ActionKind.ClearTable) world.Meals.Clear(action.Value != 0 ? world.FurnitureAt(Protocol.DecodeCell(action.Value)) : null);
                    else world.Meals.Wash();
                    return true;
                case ActionKind.InviteFlatmate: InviteFlatmate(player, action.Text); return true;
                case ActionKind.AnswerFlatmate: AnswerFlatmate(player, action.Text, action.Value); return true;
                case ActionKind.EndFlat:
                    Account host = HostOfFlat(player.Account);
                    if (host != null) EndFlat(host, $"{player.Account.Name} met fin à la colocation.");
                    return true;
                default: return false;
            }
        }

        /// <summary>Celui chez qui vit ce compte, lui-même s'il reçoit quelqu'un, ou null.</summary>
        Account HostOfFlat(Account account) => account.Flat != null ? account : account.FlatId.Length > 0 ? store.Find(account.FlatId) : null;

        /// <summary>Renvoie null si l'hôte peut recevoir un colocataire, sinon la raison.</summary>
        string WhyCannotReceive(Account host) =>
            HostOfFlat(host) != null ? $"{host.Name} habite déjà avec quelqu'un" : host.World.Household.WhyNoRoom() is { } problem ? char.ToUpperInvariant(problem[0]) + problem[1..] : null;

        /// <summary>Le loyer passe par La Vague : l'argent sans origine connue ne change pas de mains.</summary>
        string WhyCannotShare(Account tenant, World world) =>
            HostOfFlat(tenant) != null ? $"{tenant.Name} habite déjà avec quelqu'un" : !world.HasHome ? $"{tenant.Name} n'a pas encore de logement à soi" : !world.Wave.IsOpen ? $"{tenant.Name} n'a pas de compte La Vague" : null;

        void InviteFlatmate(Player player, string id)
        {
            Account me = player.Account, friend = store.Find(id);
            if (friend == null || friend == me) return;
            string problem = !me.Friends.Contains(id) ? "Seulement entre amis" : !me.World.Wave.IsOpen ? "Il te faut un compte La Vague" : WhyCannotReceive(me);
            if (problem == null && HostOfFlat(friend) != null) problem = $"{friend.Name} habite déjà avec quelqu'un";
            // Une seule invitation à la fois : insister ne sert à rien.
            if (problem == null && friend.FlatInvite == me.Id) problem = $"{friend.Name} n'a pas encore répondu";
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (!IsCalm(player)) return;
            friend.FlatInvite = me.Id;
            friend.FlatInviteShare = me.World.Household.FlatmateShare;
            Save(friend);
            player.Notify($"Proposition envoyée à {friend.Name} : {Francs.Of(friend.FlatInviteShare)} par mois.");
            Player online = players.GetValueOrDefault(id);
            online?.Notify($"{me.Name} te propose d'habiter ensemble : {Francs.Of(friend.FlatInviteShare)} par mois. Réponds chez toi, dans Amis, puis Porte.");
            SendFlat(online);
        }

        /// <param name="asker">Le nom affiché sur la proposition.</param>
        /// <param name="answer">0 pour refuser ; sinon la part affichée, plus un.</param>
        void AnswerFlatmate(Player player, string asker, int answer)
        {
            Account me = player.Account, host = store.Find(me.FlatInvite);
            int share = me.FlatInviteShare;
            if (host == null) return;
            bool accepts = answer > 0;
            // Une autre proposition est arrivée pendant qu'il lisait : on n'engage personne sans qu'il l'ait vue.
            if (accepts && (asker != host.Name || answer != share + 1))
            {
                player.Notify("La proposition a changé : relis-la avant de répondre.");
                SendFlat(player);
                return;
            }
            me.FlatInvite = "";
            me.FlatInviteShare = 0;
            Player other = players.GetValueOrDefault(host.Id);
            // Tout se vérifie de nouveau : l'invitation a pu attendre longtemps.
            string problem = !me.Friends.Contains(host.Id) ? "Seulement entre amis" : other == null || !other.IsConnected ? $"{host.Name} n'est pas là pour te donner la clé, demande-lui une nouvelle invitation"
                : WhyCannotReceive(host) ?? WhyCannotShare(me, me.World);
            if (!accepts || problem != null)
            {
                if (accepts) player.Notify(problem + ".");
                else other?.Notify($"{me.Name} préfère garder son logement.");
                SendFlat(player);
                return;
            }
            StartFlat(player, other, share);
        }

        /// <summary>Le colocataire reçoit la clé. Tout est déjà vérifié.</summary>
        void StartFlat(Player player, Player other, int share)
        {
            Account me = player.Account, host = other.Account;
            host.Flat = new Flat { TenantId = me.Id, Share = share, NextAt = SharedTime.At(utcNow()) + FlatMonth };
            me.FlatId = host.Id;
            host.World.Household.SetFlatmate(me.Id, me.Name);
            Save(host);
            player.Notify($"Tu habites avec {host.Name}. Sa porte t'est ouverte quand {host.Name} joue, lit et douche compris.");
            other.Notify($"{me.Name} habite avec toi, et te verse {Francs.Of(share)} par mois sur La Vague.");
            ShowFlat(host);
            SendFriends(player);
        }

        /// <summary>Départ immédiat, dans la rue s'il était à l'intérieur. Ses affaires sont restées dans sa propre partie.</summary>
        void EndFlat(Account host, string reason)
        {
            Account tenant = store.Find(host.Flat.TenantId);
            host.Flat = null;
            With(host, world =>
            {
                world.Household.SetFlatmate("", "");
                return true;
            });
            Player home = players.GetValueOrDefault(host.Id), guest = null;
            if (tenant != null)
            {
                tenant.FlatId = "";
                Save(tenant);
                guest = players.GetValueOrDefault(tenant.Id);
            }
            if (guest != null && guest.Host != null && guest.Host == home) PutOutside(guest, reason);
            else guest?.Notify(reason);
            home?.Notify(reason);
            SendFlat(home);
            SendFlat(guest);
            SendFriends(guest);
        }

        /// <summary>Plus amis, ou bloqués : la colocation et l'invitation tombent avec l'amitié.</summary>
        void ForgetFlat(Account a, Account b)
        {
            foreach ((Account me, Account other) in new[] { (a, b), (b, a) })
            {
                if (me.FlatInvite == other.Id)
                {
                    me.FlatInvite = "";
                    me.FlatInviteShare = 0;
                    Save(me);
                    SendFlat(players.GetValueOrDefault(me.Id));
                }
                if (me.Flat?.TenantId == other.Id) EndFlat(me, "La colocation est terminée.");
            }
        }

        /// <summary>Le loyer partagé se paie quand le colocataire joue : une longue absence ne coûte qu'un mois.</summary>
        void TickFlats()
        {
            double now = SharedTime.At(utcNow());
            foreach (Player player in players.Values.ToArray())
            {
                Account me = player.Account;
                if (me.Flat != null && player.IsConnected && me.World.Household.WhyIsNoHome() != null)
                {
                    EndFlat(me, $"{me.Name} n'a plus de logement à partager.");
                    continue;
                }
                if (me.FlatId.Length == 0 || !player.IsConnected) continue;
                Account host = store.Find(me.FlatId);
                if (host?.Flat == null || host.Flat.TenantId != me.Id)
                {
                    me.FlatId = "";
                    SendFlat(player);
                    continue;
                }
                if (now >= host.Flat.NextAt) PayFlat(player, host, now);
            }
        }

        void PayFlat(Player player, Account host, double now)
        {
            Flat flat = host.Flat;
            flat.NextAt = now + FlatMonth;
            // Un loyer qui a baissé profite aux deux ; un loyer plus cher ne regarde que l'hôte.
            int amount = With(host, world => Math.Min(flat.Share, world.Household.FlatmateShare));
            if (amount > 0 && !player.Account.World.Wave.TryPay(amount, $"Loyer partagé, {host.Name}"))
            {
                if (++flat.Missed >= MaxMissedRent)
                {
                    EndFlat(host, "Deux mois de loyer partagé impayés : la colocation est terminée.");
                    return;
                }
                player.Notify($"Solde La Vague insuffisant : {Francs.Of(amount)} de loyer partagé impayés. Encore un mois comme ça et la colocation s'arrête.");
                players.GetValueOrDefault(host.Id)?.Notify($"{player.Account.Name} n'a pas pu payer sa part du loyer.");
            }
            else
            {
                flat.Missed = 0;
                if (amount > 0)
                    With(host, world =>
                    {
                        world.Wave.ReceiveShare(amount, $"Loyer partagé, {player.Account.Name}");
                        return true;
                    });
                Save(player.Account);
                player.Notify($"Loyer partagé payé : {Francs.Of(amount)} à {host.Name}.");
                players.GetValueOrDefault(host.Id)?.Notify($"{player.Account.Name} a payé sa part du loyer : {Francs.Of(amount)}.");
            }
            Save(host);
            ShowFlat(host);
        }

        void ShowFlat(Account host)
        {
            SendFlat(players.GetValueOrDefault(host.Id));
            if (host.Flat != null) SendFlat(players.GetValueOrDefault(host.Flat.TenantId));
        }

        void SendFlat(Player player)
        {
            if (player == null || !player.IsConnected) return;
            Account me = player.Account, asking = me.FlatInvite.Length > 0 ? store.Find(me.FlatInvite) : null, host = HostOfFlat(me);
            var packet = new PacketWriter(ServerMessage.Flat).Add(asking?.Name).Add(me.FlatInviteShare);
            Account other = host?.Flat == null ? null : host == me ? store.Find(host.Flat.TenantId) : host;
            if (other == null) player.Send(packet.Add(""));
            else player.Send(packet.Add(other.Id).Add(other.Name).Add((byte)(host == me ? 1 : 0)).Add(host.Flat.Share).Add((byte)host.Flat.Missed));
        }
    }
}
