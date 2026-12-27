using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les maisons montrées dans la rue. Un joueur prend une parcelle en entrant dans la rue de sa commune et la garde quand il rentre chez lui :
    /// les voisins peuvent ainsi venir frapper. Quand tout est pris, un propriétaire passe avant un locataire.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Met sa maison dans la rue où il est, ou la retire s'il n'habite plus là. Sans effet si rien n'a changé.</summary>
        void ShowHouse(Player player)
        {
            World world = player.Account.World;
            player.HouseVersion = world.HomeVersion;
            // Une maison qui a une adresse se montre là-bas (voir Lots.cs).
            bool livesHere = world.HasHome && !world.IsStaying && world.HomeLot == null;
            if (player.Street != null && (!livesHere || world.Commune != player.StreetCommune)) HideHouse(player);
            if (livesHere && player.Instance != null && player.Instance != player.Street && player.District.Commune == world.Commune) TakePlot(player);
            if (player.Street == null) return;

            byte[] packet = PacketOf(player);
            if (player.ShownHouse != null && packet.SequenceEqual(player.ShownHouse)) return;
            player.ShownHouse = packet;
            foreach (Player neighbour in player.Street.Players)
                if (CanSee(player, neighbour)) neighbour.Connection?.Send(packet);
        }

        void TakePlot(Player player)
        {
            HideHouse(player);
            StreetMap street = StreetMap.Of(player.District.Commune.Id);
            int count = Plots.Of(street).Count, first = Plots.FavoriteOf(street, player.Account.Id), taken = -1;
            Dictionary<int, Player> houses = player.Instance.Houses;
            for (int i = 0; i < count; i++)
            {
                int plot = (first + i) % count;
                if (player.Instance.Shops.ContainsKey(plot)) continue;
                if (!houses.ContainsKey(plot))
                {
                    taken = plot;
                    break;
                }
                if (taken < 0 && player.Account.World.IsOwner && !houses[plot].Account.World.IsOwner) taken = plot;
            }
            if (taken < 0) return;
            if (houses.TryGetValue(taken, out Player tenant)) HideHouse(tenant);
            houses[taken] = player;
            player.Street = player.Instance;
            player.StreetCommune = player.District.Commune;
            player.Plot = taken;
        }

        void HideHouse(Player player)
        {
            if (player.Street == null) return;
            player.Street.Houses.Remove(player.Plot);
            SendAll(player.Street, EmptyPlot(player.Plot));
            player.Street = null;
            player.StreetCommune = null;
            player.ShownHouse = null;
        }

        static PacketWriter EmptyPlot(int plot) => new PacketWriter(ServerMessage.Facade).Add(new Facade { Plot = plot });

        static byte[] PacketOf(Player player) => new PacketWriter(ServerMessage.Facade).Add(new Facade
        {
            Plot = player.Plot, Id = player.Account.Id, Name = player.Account.Name, House = Facade.Of(player.Account.World.Grid)
        }).ToArray();

        /// <summary>Toutes les maisons de la rue, pour celui qui arrive.</summary>
        void SendHouses(Player player)
        {
            if (player.District.Area != null)
            {
                SendLotHouses(player);
                return;
            }
            foreach (Player owner in player.Instance.Houses.Values)
                if (owner.ShownHouse != null && CanSee(player, owner)) player.Connection?.Send(owner.ShownHouse);
        }

        /// <summary>Après un blocage ou un pardon : montre ou cache la maison de l'un dans la rue de l'autre.</summary>
        void ShowHouseTo(Player owner, Player viewer)
        {
            if (viewer.Instance != null && viewer.District.Area != null)
            {
                SendLotHouses(viewer);
                return;
            }
            if (owner.Street == null || viewer.Instance != owner.Street || owner.ShownHouse == null) return;
            if (CanSee(owner, viewer)) viewer.Connection?.Send(owner.ShownHouse);
            else viewer.Send(EmptyPlot(owner.Plot));
        }
    }
}
