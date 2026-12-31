using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Cuisine et pêche. Le mini-jeu tourne sur le téléphone ; le serveur choisit le poisson, tient l'heure
    /// et refuse une note rendue trop vite pour être vraie.
    /// </summary>
    public sealed partial class GameServer
    {
        const int StepMilliseconds = 700, FightMilliseconds = 2500, RepairMilliseconds = 2000, BiteFromMilliseconds = 2000, BiteToMilliseconds = 7000;

        bool ApplyPastime(Player player, ClientAction action)
        {
            Pastimes pastimes = player.Account.World.Pastimes;
            int score = Math.Clamp(action.Value, 0, 100);
            switch (action.Kind)
            {
                case ActionKind.StartCooking:
                    Recipe recipe = Recipe.Find(action.Text);
                    if (recipe == null || !IsAtHome(player) || !pastimes.StartCooking(recipe, player.Account.World.FurnitureAt(Protocol.DecodeCell(action.Value)))) return true;
                    ShowPastime(player, PastimeKind.Cooking, recipe.Id, Now);
                    return true;
                case ActionKind.FinishCooking:
                    if (pastimes.Cooking != null && Now < player.PastimeAt + StepMilliseconds * pastimes.Cooking.Steps.Length) score = 0;
                    pastimes.FinishCooking(score);
                    ShowPastime(player, PastimeKind.None, "", 0);
                    return true;
                case ActionKind.BuyRod: pastimes.BuyRod(); return true;
                case ActionKind.CastLine:
                    if (!IsByTheWater(player) || !pastimes.Cast(Shore.IsSea(player.District.Commune.Id))) return true;
                    ShowPastime(player, PastimeKind.Fishing, pastimes.Hooked.Id, Now + new Random(NewSeed()).Next(BiteFromMilliseconds, BiteToMilliseconds));
                    return true;
                case ActionKind.ReelIn:
                    if (Now < player.PastimeAt + FightMilliseconds || !IsByTheWater(player)) score = 0;
                    pastimes.Reel(score);
                    ShowPastime(player, pastimes.Catch != null ? PastimeKind.Catch : PastimeKind.None, pastimes.Catch?.Id ?? "", 0);
                    return true;
                case ActionKind.TakeCatch:
                    pastimes.Take(action.Value == 1);
                    ShowPastime(player, PastimeKind.None, "", 0);
                    return true;
                case ActionKind.StartRepair:
                case ActionKind.CallTechnician:
                    World world = player.Account.World;
                    Furniture broken = !IsAtHome(player) ? null : world.BrokenAt(Protocol.DecodeCell(action.Value));
                    if (action.Kind == ActionKind.CallTechnician) world.Repairs.CallTechnician(broken);
                    else if (world.Repairs.Start(broken)) ShowPastime(player, PastimeKind.Repair, broken.Definition.Id, Now);
                    return true;
                case ActionKind.FinishRepair:
                    if (Now < player.PastimeAt + RepairMilliseconds) score = 0;
                    player.Account.World.Repairs.Finish(score);
                    ShowPastime(player, PastimeKind.None, "", 0);
                    return true;
                case ActionKind.PlantCrop: if (IsAtHome(player)) player.Account.World.Garden.Plant(Crop.Find(action.Text)); return true;
                case ActionKind.WaterGarden: if (IsAtHome(player)) player.Account.World.Garden.Water(score); return true;
                case ActionKind.Harvest: if (IsAtHome(player)) player.Account.World.Garden.Harvest(action.Value == 1); return true;
                default: return false;
            }
        }

        static bool IsAtHome(Player player) => player.Instance == null && player.Host == null;

        bool IsByTheWater(Player player)
        {
            if (player.Instance == null || player.Car != null) return false;
            player.Walk.At(Now, out MapPoint position, out _);
            return Shore.IsNear(StreetMap.Of(player.District.Commune.Id), position);
        }

        void ShowPastime(Player player, PastimeKind kind, string id, long at)
        {
            player.PastimeAt = at;
            player.Send(new PacketWriter(ServerMessage.Pastime).Add((byte)kind).Add(id).Add(at));
        }

        /// <summary>Partir au milieu d'un mini-jeu l'abandonne.</summary>
        void DropPastime(Player player)
        {
            player.Account.World.Pastimes.Forget();
            player.Account.World.Repairs.Forget();
            ShowPastime(player, PastimeKind.None, "", 0);
        }
    }
}
