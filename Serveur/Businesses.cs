using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Un commerce posé sur une parcelle de la rue, et le paquet qui le montre.</summary>
    public sealed class StreetShop
    {
        public Player Owner;
        public string KindId;

        /// <summary>L'entreprise jouée qui s'y trouve, sans Owner ; null pour un commerce.</summary>
        public Firm Firm;
        public byte[] Packet;
    }

    /// <summary>
    /// Les commerces des joueurs : l'achat au téléphone, les visites sur place, et leur bâtiment dans la rue.
    /// Un commerce apparaît quand son patron arrive dans la rue de sa commune et y reste tant qu'il joue. L'argent est dans Businesses.
    /// </summary>
    public sealed partial class GameServer
    {
        bool ApplyBusiness(Player player, ClientAction action)
        {
            World world = player.Account.World;
            Businesses businesses = world.Businesses;
            if (action.Kind == ActionKind.BuyBusiness)
            {
                string[] parts = action.Text.Split(' ');
                BusinessKind kind = BusinessKind.Find(parts[0]);
                Commune commune = parts.Length == 2 ? world.City.Find(parts[1]) : null;
                if (kind != null && commune != null && HasSmartphone(player) && businesses.Buy(kind, commune)) ShowShops(player);
                return true;
            }
            if (action.Kind < ActionKind.SellBusiness || action.Kind > ActionKind.UpgradeBusiness) return false;

            Business business = businesses.Find(action.Text);
            if (business == null) return true;
            switch (action.Kind)
            {
                case ActionKind.SellBusiness:
                    if (!HasSmartphone(player) || !businesses.Sell(business)) break;
                    HideShops(player, business.kindId);
                    break;
                case ActionKind.SetBusiness: businesses.Choose(business, action.Value); break;
                case ActionKind.SetManager: businesses.SetManager(business, action.Value == 1); break;
                default:
                    if (!IsAtShop(player, business)) player.Notify("Va devant ton commerce.");
                    else if (action.Kind == ActionKind.CollectBusiness) businesses.Collect(business);
                    else if (action.Kind == ActionKind.StockBusiness) businesses.Restock(business, action.Value);
                    else if (action.Kind == ActionKind.FixBusiness) businesses.Fix(business);
                    else if (businesses.Upgrade(business)) ShowGrowth(player, business);
                    break;
            }
            return true;
        }

        static bool HasSmartphone(Player player)
        {
            Phone phone = player.Account.World.Phone;
            if (phone.HasSim && phone.IsSmart) return true;
            player.Notify("Il te faut un téléphone à applications et une puce.");
            return false;
        }

        bool IsAtShop(Player player, Business business)
        {
            if (player.Instance == null || player.District.Commune.Id != business.communeId) return false;
            player.Walk.At(Now, out MapPoint position, out _);
            IReadOnlyList<Plot> plots = Plots.Of(StreetMap.Of(business.communeId));
            foreach (KeyValuePair<int, StreetShop> shop in player.Instance.Shops)
                if (shop.Value.Owner == player && shop.Value.KindId == business.kindId) return StreetMap.Distance(position, plots[shop.Key].Door) <= Protocol.CounterMeters;
            // Rue pleine, son commerce n'a pas trouvé de place : l'équipe vient jusqu'à lui.
            return true;
        }

        // ---------------------------------------------------------------- Dans la rue

        /// <summary>Pose dans la rue où il est les commerces qu'il y possède.</summary>
        void ShowShops(Player player)
        {
            if (player.Instance == null) return;
            foreach (Business business in player.Account.World.Businesses.Owned)
            {
                if (business.communeId != player.District.Commune.Id || HasShop(player.Instance, player, business.kindId)) continue;
                HideShops(player, business.kindId);
                PlaceShop(player, business);
            }
        }

        static bool HasShop(Instance street, Player owner, string kindId) => street.Shops.Values.Any(shop => shop.Owner == owner && shop.KindId == kindId);

        /// <param name="street">Sa rue, s'il n'y est plus.</param>
        void PlaceShop(Player player, Business business, Instance street = null)
        {
            street ??= player.Instance;
            int taken = TakeShopPlot(street, StreetMap.Of(business.communeId), player.Account.Id + business.kindId);
            if (taken < 0) return;
            var shop = new StreetShop
            {
                Owner = player, KindId = business.kindId,
                Packet = PacketOf(player, business, taken)
            };
            street.Shops[taken] = shop;
            foreach (Player neighbour in street.Players)
                if (CanSee(player, neighbour)) neighbour.Connection?.Send(shop.Packet);
        }

        static byte[] PacketOf(Player player, Business business, int plot) => new PacketWriter(ServerMessage.Facade).Add(new Facade { Plot = plot, Id = player.Account.Id, Name = player.Account.Name, BusinessId = business.kindId, Level = (byte)business.level }).ToArray();

        /// <summary>Après des travaux, la rue voit la nouvelle devanture sans attendre.</summary>
        void ShowGrowth(Player player, Business business)
        {
            foreach (KeyValuePair<int, StreetShop> shop in player.Instance.Shops)
            {
                if (shop.Value.Owner != player || shop.Value.KindId != business.kindId) continue;
                shop.Value.Packet = PacketOf(player, business, shop.Key);
                foreach (Player neighbour in player.Instance.Players)
                    if (CanSee(player, neighbour)) neighbour.Connection?.Send(shop.Value.Packet);
            }
        }

        /// <summary>Une parcelle pour un commerce, vidée de son locataire s'il le faut, ou -1 si la rue est pleine.</summary>
        int TakeShopPlot(Instance street, StreetMap map, string key, int wanted = -1)
        {
            int count = Plots.CommonCount(map), first = wanted >= 0 && wanted < count ? wanted : Plots.FavoriteOf(map, key), taken = -1;
            for (int i = 0; i < count; i++)
            {
                int plot = (first + i) % count;
                if (street.Shops.ContainsKey(plot) || IsCovered(street, map, plot)) continue;
                if (!street.Houses.TryGetValue(plot, out Player resident))
                {
                    taken = plot;
                    break;
                }
                // Faute de parcelle libre, un locataire laisse la sienne.
                if (taken < 0 && !resident.Account.World.IsOwner) taken = plot;
            }
            if (taken >= 0 && street.Houses.TryGetValue(taken, out Player tenant)) HideHouse(tenant);
            return taken;
        }

        /// <summary>Retire ses commerces de toutes les rues, ou un seul.</summary>
        void HideShops(Player player, string kindId = null)
        {
            foreach (District district in districts.Values)
                foreach (Instance street in district.Instances)
                    foreach (int plot in street.Shops.Where(shop => shop.Value.Owner == player && (kindId == null || shop.Value.KindId == kindId)).Select(shop => shop.Key).ToArray())
                    {
                        street.Shops.Remove(plot);
                        SendAll(street, EmptyPlot(plot));
                    }
        }

        /// <summary>Tous les commerces de la rue, pour celui qui arrive.</summary>
        void SendStreetShops(Player player)
        {
            foreach (StreetShop shop in player.Instance.Shops.Values)
                if (shop.Firm != null ? SeesFirm(player.Account, shop.Firm) : CanSee(player, shop.Owner)) player.Connection?.Send(shop.Packet);
        }

        /// <summary>Après un blocage ou un pardon.</summary>
        static void ShowShopsTo(Player owner, Player viewer)
        {
            if (viewer.Instance == null) return;
            foreach (KeyValuePair<int, StreetShop> shop in viewer.Instance.Shops)
            {
                if (shop.Value.Owner != owner) continue;
                if (CanSee(owner, viewer)) viewer.Connection?.Send(shop.Value.Packet);
                else viewer.Send(EmptyPlot(shop.Key));
            }
        }
    }
}
