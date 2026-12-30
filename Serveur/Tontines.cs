using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Tontines entre amis. Chacune est rangée dans le compte de son organisateur ; les autres membres gardent son identifiant.
    /// Les règles du tour sont dans Circle ; ici, on prend et on donne l'argent, même à ceux qui sont hors ligne.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Tontine dont ce compte est membre, ou null.</summary>
        Circle CircleOf(Account account) => account.CircleId.Length > 0 ? store.Find(account.CircleId)?.Circle : null;

        /// <summary>Vrai si l'action concerne une tontine ; elle est alors appliquée.</summary>
        bool ApplyCircle(Player player, ClientAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.JoinTontine: player.Account.World.JoinTontine(); return true;
                case ActionKind.CreateCircle: CreateCircle(player, action.Value); return true;
                case ActionKind.InviteToCircle: InviteToCircle(player, action.Text); return true;
                case ActionKind.AnswerCircle: AnswerCircle(player, action.Value == 1); return true;
                case ActionKind.LaunchCircle: LaunchCircle(player); return true;
                case ActionKind.LeaveCircle: LeaveCircle(player); return true;
                default: return false;
            }
        }

        /// <summary>Renvoie null si ce compte peut entrer dans une tontine, sinon la raison du refus.</summary>
        string WhyCannotJoin(Account account)
        {
            if (SimOf(account) == null) return "pas encore de puce";
            if (!account.World.Phone.IsSmart) return "pas de téléphone à applications";
            return CircleOf(account) != null ? "déjà dans une tontine" : null;
        }

        void CreateCircle(Player player, int amount)
        {
            Account me = player.Account;
            if (Array.IndexOf(Circle.Amounts, amount) < 0) return;
            string problem = WhyCannotJoin(me);
            if (problem != null)
            {
                player.Notify($"Impossible : {problem}.");
                return;
            }
            me.Circle = new Circle { OrganizerId = me.Id, Amount = amount };
            Enter(me.Circle, me);
            ShowCircle(me.Circle);
        }

        static void Enter(Circle circle, Account account)
        {
            circle.Members.Add(new CircleMember { Id = account.Id, Name = account.Name });
            account.CircleId = circle.OrganizerId;
            account.CircleInvite = "";
        }

        void InviteToCircle(Player player, string id)
        {
            Account friend = FriendWithPhone(player, id), me = player.Account;
            Circle circle = me.Circle;
            if (friend == null || circle == null || circle.IsRunning || circle.IsFull || !IsCalm(player)) return;
            string problem = WhyCannotJoin(friend);
            if (problem != null)
            {
                player.Notify($"{friend.Name} : {problem}.");
                return;
            }
            friend.CircleInvite = me.Id;
            Save(friend);
            player.Notify($"Invitation envoyée à {friend.Name}.");
            players.GetValueOrDefault(id)?.Notify($"{me.Name} t'invite dans une tontine : {Francs.Of(circle.Amount)} par mois.");
            SendCircle(players.GetValueOrDefault(id));
        }

        void AnswerCircle(Player player, bool accepts)
        {
            Account me = player.Account;
            Circle circle = store.Find(me.CircleInvite)?.Circle;
            me.CircleInvite = "";
            string problem = circle == null || circle.IsRunning || circle.IsFull ? "cette tontine n'attend plus personne" : WhyCannotJoin(me);
            if (!accepts || problem != null)
            {
                if (accepts) player.Notify($"Impossible : {problem}.");
                SendCircle(player);
                return;
            }
            Enter(circle, me);
            Save(store.Find(circle.OrganizerId));
            Tell(circle, $"{me.Name} rejoint la tontine.");
            ShowCircle(circle);
        }

        void LaunchCircle(Player player)
        {
            Circle circle = player.Account.Circle;
            if (circle == null || circle.IsRunning || circle.Members.Count < Circle.MinMembers) return;
            circle.Launch(SharedTime.At(utcNow()), new Random(NewSeed()));
            Tell(circle, $"La tontine commence. {circle.Winner.Name} reçoit la première, en fin de mois.");
            ShowCircle(circle);
        }

        /// <summary>Avant le départ seulement. Sans son organisateur, la tontine disparaît.</summary>
        void LeaveCircle(Player player)
        {
            Circle circle = CircleOf(player.Account);
            if (circle == null || circle.IsRunning) return;
            if (circle.OrganizerId == player.Account.Id)
            {
                Close(circle);
                return;
            }
            circle.Members.RemoveAll(member => member.Id == player.Account.Id);
            player.Account.CircleId = "";
            Save(store.Find(circle.OrganizerId));
            SendCircle(player);
            ShowCircle(circle);
        }

        void Close(Circle circle)
        {
            store.Find(circle.OrganizerId).Circle = null;
            foreach (CircleMember member in circle.Members)
            {
                Account account = store.Find(member.Id);
                account.CircleId = "";
                Save(account);
                SendCircle(players.GetValueOrDefault(member.Id));
            }
        }

        // ---------------------------------------------------------------- Fin de mois

        /// <summary>Une tontine n'avance que si l'un de ses membres est là ; les mois manqués se rattrapent alors.</summary>
        void TickCircles()
        {
            double now = SharedTime.At(utcNow());
            foreach (Player player in players.Values.ToArray())
                for (Circle circle = CircleOf(player.Account); circle != null && circle.IsRunning && now >= circle.NextRoundAt; circle = CircleOf(player.Account)) PlayRound(circle);
        }

        void PlayRound(Circle circle)
        {
            CircleMember winner = circle.Winner;
            int pot = circle.Pot, amount = circle.Amount;
            int collected = circle.PlayRound(member => With(store.Find(member.Id), world => world.Wave.TryPay(amount, "Tontine")), (late, waiting) =>
            {
                Pay(waiting, amount, $"Tontine, retard de {late.Name}");
                players.GetValueOrDefault(waiting.Id)?.Notify($"{late.Name} a rattrapé sa cotisation : {Francs.Of(amount)} pour toi.");
            });
            Pay(winner, collected, "Tontine, ton tour");
            foreach (CircleMember member in circle.Members)
            {
                Player online = players.GetValueOrDefault(member.Id);
                if (online == null) continue;
                online.Notify(member == winner ? collected == pot ? $"C'est ton tour : la tontine te verse {Francs.Of(collected)} !" : $"La tontine te verse {Francs.Of(collected)}. Tous n'ont pas cotisé."
                    : circle.Owes(member.Id, winner.Id) ? $"Solde La Vague insuffisant : tu dois ta cotisation à {winner.Name}." : $"Tontine : la cotisation du mois va à {winner.Name}.");
                SendLife(online);
            }
            if (circle.RoundsDone < circle.Members.Count)
            {
                ShowCircle(circle);
                return;
            }
            Tell(circle, "La tontine est finie : chacun a eu son tour.");
            Close(circle);
        }

        void Pay(CircleMember member, int amount, string label) => With(store.Find(member.Id), world =>
        {
            if (amount > 0) world.Wave.ReceivePot(amount, label);
            return true;
        });

        // ---------------------------------------------------------------- Vers les téléphones

        void Tell(Circle circle, string text)
        {
            foreach (CircleMember member in circle.Members) players.GetValueOrDefault(member.Id)?.Notify(text);
        }

        /// <summary>Range la tontine et la montre à tous ses membres.</summary>
        void ShowCircle(Circle circle)
        {
            Save(store.Find(circle.OrganizerId));
            foreach (CircleMember member in circle.Members) SendCircle(players.GetValueOrDefault(member.Id));
        }

        void SendCircle(Player player)
        {
            if (player == null) return;
            Account host = store.Find(player.Account.CircleInvite);
            Circle offered = host?.Circle;
            if (offered != null && offered.IsRunning) offered = null;
            var packet = new PacketWriter(ServerMessage.Circle).Add(offered != null ? host.Name : "").Add(offered?.Amount ?? 0);
            player.Send(packet.Add(CircleOf(player.Account)));
        }
    }
}
