using SimsBabi.Core;

namespace SimsBabi.Server
{
    /// <summary>L'arrivée à l'hôpital. La faim, la facture et la dette sont dans Hospital.</summary>
    public sealed partial class GameServer
    {
        /// <summary>
        /// Sort le joueur de là où il est tombé et le ramène chez lui, ou dans la rue s'il n'a pas de logement.
        /// La poursuite s'arrête, mais ses étoiles restent : la police le cherche toujours.
        /// </summary>
        void SyncHospital(Player player)
        {
            World world = player.Account.World;
            // Arrêté au même moment : la prison passe avant (voir SyncPrison).
            if (!world.Hospital.TakePatient() || world.Law.IsJailed) return;
            player.ChasedUntil = 0;
            EndCall(player, "Appel coupé.");
            Leave(player);
            if (world.HasHome) world.SetOutside(false);
            else
            {
                Commune last = player.District != null ? world.City.Find(Area.ParentId(player.District.Commune.Id)) : null;
                District district = DistrictOf((last ?? world.City.Communes[0]).Id);
                Enter(player, district, district.Choose(player.Account));
            }
            SendPlace(player);
            SendLife(player);
            Save(player.Account);
        }
    }
}
