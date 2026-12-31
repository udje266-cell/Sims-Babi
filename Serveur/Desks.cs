using System;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Guichets La Vague tenus par des joueurs, devant un kiosque de la rue. L'argent et les pièges sont dans WaveDesk ; ici, les clients vont et viennent.</summary>
    public sealed partial class GameServer
    {
        const int PatienceMilliseconds = 45000, FirstCustomerMilliseconds = 3000;

        bool ApplyDesk(Player player, ClientAction action)
        {
            WaveDesk desk = player.Account.World.Wave.Desk;
            DeskCustomer customer = player.Customer;
            switch (action.Kind)
            {
                case ActionKind.BuyDesk:
                    if (IsAtAgent(player, true)) desk.Buy();
                    return true;
                case ActionKind.SetDesk:
                    if (action.Value == 1) OpenDesk(player);
                    else CloseDesk(player);
                    return true;
                case ActionKind.ServeCustomer:
                    if (customer != null && desk.Serve(customer, action.Value)) NextCustomer(player);
                    return true;
                case ActionKind.RefuseCustomer:
                    if (customer == null) return true;
                    desk.Refuse(customer);
                    NextCustomer(player);
                    return true;
                default: return false;
            }
        }

        void OpenDesk(Player player)
        {
            WaveDesk desk = player.Account.World.Wave.Desk;
            if (player.Desk != null || !desk.IsOwned || !IsAtAgent(player, true)) return;
            Kiosk kiosk = CounterOf(player);
            string problem = desk.WhyCannotOpen;
            if (problem == null && player.IsChased) problem = "Pas maintenant : la police te suit";
            if (problem == null && player.Instance.Players.Any(other => other.Desk == kiosk)) problem = "Un autre agent tient déjà ce guichet";
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }
            player.Desk = kiosk;
            player.CustomerAt = Now + FirstCustomerMilliseconds;
            SendDesk(player);
        }

        void CloseDesk(Player player)
        {
            if (player.Desk == null) return;
            player.Desk = null;
            player.Customer = null;
            player.Account.World.Wave.Desk.Close();
            SendDesk(player);
        }

        void NextCustomer(Player player)
        {
            player.Customer = null;
            player.CustomerAt = Now + (long)(player.Account.World.Wave.Desk.SecondsBetween * 1000.0);
            SendDesk(player);
        }

        void TickDesks(long now)
        {
            foreach (Player player in players.Values)
            {
                if (player.Desk == null) continue;
                // S'éloigner, partir de la rue ou perdre la connexion ferme le guichet.
                if (!player.IsConnected || player.IsChased || CounterOf(player) != player.Desk)
                {
                    CloseDesk(player);
                    SendLife(player);
                    continue;
                }
                if (now < player.CustomerAt) continue;
                WaveDesk desk = player.Account.World.Wave.Desk;
                if (player.Customer != null)
                {
                    desk.Lose(player.Customer);
                    NextCustomer(player);
                    continue;
                }
                player.Customer = desk.NextCustomer();
                player.CustomerAt = now + PatienceMilliseconds;
                SendDesk(player);
            }
        }

        /// <summary>Commission de l'agent quand un joueur dépose ou retire chez lui : une fois par client et par jour, pour que deux amis n'en vivent pas.</summary>
        void PayAgent(Player client, int amount)
        {
            Kiosk kiosk = CounterOf(client);
            Player agent = client.Instance.Players.FirstOrDefault(other => other != client && other.Desk == kiosk);
            int day = client.Account.World.Clock.Day;
            if (agent == null || client.AgentPaidDay == day) return;
            client.AgentPaidDay = day;
            agent.Account.World.Wave.Desk.EarnFrom(amount);
            agent.Notify($"{client.Account.Name} est passé au guichet.");
            SendLife(agent);
        }

        void SendDesk(Player player) =>
            player.Send(new PacketWriter(ServerMessage.Desk).Add((byte)(player.Desk != null ? 1 : 0)).Add(player.CustomerAt).Add(player.Customer));
    }
}
