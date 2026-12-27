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
                case ActionKind.BuyLand:
                case ActionKind.Build:
                case ActionKind.SellLand:
                case ActionKind.MoveIn:
                case ActionKind.BuyHome:
                case ActionKind.BookStay:
                case ActionKind.SellHome:
                case ActionKind.ExtendStay:
                case ActionKind.EndStay: break;
                case ActionKind.AskLots:
                    SendLots(player, action.Text);
                    return true;
                case ActionKind.BuyLot:
                    BuyLot(player, action.Text, (HousingType)(action.Value & 3), action.Value >> 2 == 1);
                    return true;
                default: return false;
            }
            if (!world.Phone.HasSim || !world.Phone.UseApp()) return true;

            Commune commune = world.City.Find(action.Text);
            int type = action.Value & 3, detail = action.Value >> 2;
            switch (action.Kind)
            {
                case ActionKind.BuyHome:
                    if (commune != null) world.BuyHome(commune, (HousingType)type, detail == 1);
                    break;
                case ActionKind.BookStay:
                    if (commune != null) world.BookStay(commune, (HousingType)type, detail);
                    break;
                case ActionKind.BuyLand:
                    if (commune != null) world.BuyLand(commune, (HousingType)type);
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
