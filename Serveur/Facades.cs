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
            // Il a acheté une maison de luxe sans changer de commune, ou l'a quittée : la parcelle suit.
            if (player.Street != null && NeedsOtherPlot(player)) TakePlot(player, player.Street, player.StreetCommune);
            if (livesHere && player.Instance != null && player.Instance != player.Street && player.District.Commune == world.Commune) TakePlot(player, player.Instance, player.District.Commune);
            if (player.Street == null) return;

            byte[] packet = PacketOf(player);
            if (player.ShownHouse != null && packet.SequenceEqual(player.ShownHouse)) return;
            player.ShownHouse = packet;
            foreach (Player neighbour in player.Street.Players)
                if (CanSee(player, neighbour)) neighbour.Connection?.Send(packet);
        }

        /// <summary>Une maison de luxe sur une petite parcelle alors qu'une grande est libre, ou l'inverse.</summary>
        static bool NeedsOtherPlot(Player player)
        {
            StreetMap street = StreetMap.Of(player.StreetCommune.Id);
            bool isMansion = Mansions.IsMansion(player.Account.World.Housing);
            return Plots.Of(street)[player.Plot].IsEstate != isMansion && (!isMansion || FreeEstate(player.Street, street, player.Account.Id) >= 0);
        }

        /// <summary>Il peut être chez lui : sa maison se montre quand même dans sa rue.</summary>
        void TakePlot(Player player, Instance instance, Commune commune)
        {
            HideHouse(player);
            StreetMap street = StreetMap.Of(commune.Id);
            // Une maison de luxe prend d'abord une grande parcelle ; s'il n'en reste pas, une ordinaire.
            int taken = Mansions.IsMansion(player.Account.World.Housing) ? FreeEstate(instance, street, player.Account.Id) : -1;
            if (taken < 0) taken = FreePlot(instance, street, player);
            if (taken < 0) return;
            var moved = new List<Player>();
            foreach (int plot in Plots.Of(street)[taken].Covers.Append(taken))
            {
                if (!instance.Houses.TryGetValue(plot, out Player tenant)) continue;
                HideHouse(tenant);
                if (plot != taken || player.Account.World.HomePlot == taken && tenant.Account.World.HomePlot != taken) moved.Add(tenant);
            }
            instance.Houses[taken] = player;
            player.Street = instance;
            player.StreetCommune = commune;
            player.Plot = taken;
            // Les voisins délogés par la grande parcelle se retrouvent un peu plus loin.
            foreach (Player tenant in moved)
            {
                TakePlot(tenant, instance, commune);
                ShowHouse(tenant);
            }
        }

        static int FreePlot(Instance instance, StreetMap street, Player player)
        {
            int count = Plots.CommonCount(street), chosen = player.Account.World.HomePlot;
            if (chosen >= count || instance.Shops.ContainsKey(chosen) || chosen >= 0 && IsCovered(instance, street, chosen)) chosen = -1;
            // Une maison choisie devant son panneau passe avant celui qui s'y trouvait par hasard.
            if (chosen >= 0 && (!instance.Houses.TryGetValue(chosen, out Player there) || there.Account.World.HomePlot != chosen)) return chosen;
            int first = chosen >= 0 ? chosen : Plots.FavoriteOf(street, player.Account.Id), taken = -1;
            for (int i = 0; i < count; i++)
            {
                int plot = (first + i) % count;
                if (instance.Shops.ContainsKey(plot) || IsCovered(instance, street, plot)) continue;
                if (!instance.Houses.TryGetValue(plot, out Player resident)) return plot;
                if (taken < 0 && player.Account.World.IsOwner && !resident.Account.World.IsOwner) taken = plot;
            }
            return taken;
        }

        /// <summary>Une grande parcelle où personne n'habite et qu'aucun commerce ne gêne, ou -1.</summary>
        static int FreeEstate(Instance instance, StreetMap street, string playerId)
        {
            IReadOnlyList<Plot> plots = Plots.Of(street);
            int common = Plots.CommonCount(street), count = plots.Count - common, first = Plots.EstateOf(street, playerId) - common;
            for (int i = 0; i < count; i++)
            {
                int estate = common + (first + i) % count;
                if (!instance.Houses.ContainsKey(estate) && !instance.Buildings.ContainsKey(estate) && !plots[estate].Covers.Any(instance.Shops.ContainsKey)) return estate;
            }
            return -1;
        }

        /// <summary>Vrai si une maison de luxe ou un immeuble occupe déjà cette place.</summary>
        static bool IsCovered(Instance instance, StreetMap street, int plot)
        {
            int estate = Plots.Of(street)[plot].CoveredBy;
            return estate >= 0 && (instance.Houses.ContainsKey(estate) || instance.Buildings.ContainsKey(estate));
        }

        void HideHouse(Player player)
        {
            if (player.Street == null) return;
            if (player.OwnCar is { IsAtHome: true } car && car.Instance == player.Street && player.Instance != player.Street) PutAway(car, "");
            player.Street.Houses.Remove(player.Plot);
            SendAll(player.Street, EmptyPlot(player.Plot));
            player.Street = null;
            player.StreetCommune = null;
            player.ShownHouse = null;
        }

        static PacketWriter EmptyPlot(int plot) => new PacketWriter(ServerMessage.Facade).Add(new Facade { Plot = plot });

        static byte[] PacketOf(Player player) => new PacketWriter(ServerMessage.Facade).Add(new Facade
        {
            Plot = player.Plot, Id = player.Account.Id, Name = player.Account.Name, House = Facade.Of(player.Account.World.Grid),
            Look = Mansions.LookOf(player.Account.World), Pool = player.Account.World.Parts & (HomeParts.Pool | HomeParts.SmallPool)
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
