using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>UrImmobilier : achat, vente et séjours, depuis le téléphone du joueur.</summary>
    public sealed partial class GameServer
    {
        /// <summary>Traite une demande de logement. Faux si l'action n'en est pas une.</summary>
        bool ApplyHousing(Player player, ClientAction action)
        {
            World world = player.Account.World;
            switch (action.Kind)
            {
                case ActionKind.PayDebt: world.PayDebt(); return true;
                case ActionKind.PayBill:
                    string unpaid = !world.Phone.IsSmart || !world.Phone.HasSim ? "Il faut un téléphone à applications et une puce." : action.Value < 0 ? "Cette facture n'existe pas." : world.PayBill((BillKind)(action.Value % 4), action.Value / 4);
                    if (unpaid != null) player.Notify(unpaid);
                    return true;
                case ActionKind.BuyLand:
                case ActionKind.Build:
                case ActionKind.SellLand:
                case ActionKind.MoveIn:
                case ActionKind.Extend:
                case ActionKind.BuyHome:
                case ActionKind.BookStay:
                case ActionKind.SellHome:
                case ActionKind.ExtendStay:
                case ActionKind.EndStay: break;
                case ActionKind.AskLots:
                    SendLots(player, action.Text);
                    return true;
                case ActionKind.BuyLot:
                    if (action.Value >= 0) BuyLot(player, action.Text, Estate.DecodeType(action.Value), Estate.DecodeDetail(action.Value) == 1);
                    return true;
                default: return false;
            }
            if (!world.Phone.HasSim || !world.Phone.UseApp()) return true;

            Commune commune = world.City.Find(action.Text);
            if (action.Value < 0) return true;
            HousingType type = Estate.DecodeType(action.Value);
            int detail = Estate.DecodeDetail(action.Value);
            if ((int)type >= Housing.TotalCount) return true;
            if ((action.Kind == ActionKind.BuyHome && !OwnsHome(world) || action.Kind == ActionKind.BuyLand && !world.HasSite) && WhyTooMany(player.Account) is { } tooMany)
            {
                player.Notify(tooMany + ".");
                return true;
            }
            switch (action.Kind)
            {
                case ActionKind.BuyHome:
                    if (commune != null) world.BuyHome(commune, type, detail == 1);
                    break;
                case ActionKind.BookStay:
                    if (commune != null) world.BookStay(commune, type, detail);
                    break;
                case ActionKind.BuyLand:
                    if (commune != null) world.BuyLand(commune, type);
                    break;
                case ActionKind.Extend:
                    ExtensionOffer extension = Mansions.OfferOf((HomeParts)action.Value);
                    if (extension != null) world.Extend(extension);
                    break;
                case ActionKind.Build: world.Build(); break;
                case ActionKind.SellLand: world.SellLand(); break;
                case ActionKind.MoveIn: world.MoveIn(); break;
                case ActionKind.SellHome: world.SellHome(); break;
                case ActionKind.ExtendStay: world.ExtendStay(); break;
                case ActionKind.EndStay: world.EndStay(); break;
            }
            SyncLots(player.Account);
            // Son adresse a pu changer : ses amis ne doivent pas frapper à l'ancienne porte.
            TellFriends(player);
            return true;
        }
    }
}
