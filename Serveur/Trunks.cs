using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les courses que l'on porte et le coffre de la voiture. Les bras chargés, on marche et on fait encore ses courses, mais rien qui demande les deux mains :
    /// il faut poser ses sacs dans le coffre, ou les ranger chez soi.
    /// </summary>
    public sealed partial class GameServer
    {
        const float TrunkMeters = 2f;

        /// <summary>Dehors, ce qui demande les deux mains.</summary>
        static readonly HashSet<ActionKind> TwoHands = new HashSet<ActionKind>
        {
            ActionKind.OrderDish, ActionKind.TreatTable, ActionKind.TakePost, ActionKind.DoTask, ActionKind.GoToWork, ActionKind.StartLine, ActionKind.BuyFuel, ActionKind.RobAtm, ActionKind.GiveCare,
            ActionKind.WorkInCompany, ActionKind.ServeOrder, ActionKind.RepairCar, ActionKind.PaintCar, ActionKind.Court
        };

        /// <summary>Vrai si l'action est refusée parce qu'il a les bras chargés, après l'avoir dit.</summary>
        static bool HasHandsFull(Player player, ClientAction action)
        {
            World world = player.Account.World;
            bool isDriving = action.Kind == ActionKind.Board && action.Value == 1;
            if (player.Instance == null || !world.Bag.HasHandsFull || !isDriving && !TwoHands.Contains(action.Kind)) return false;
            // Prendre ou quitter son poste passe par la même action : le quitter reste possible.
            if (action.Kind == ActionKind.TakePost && action.Value != 1 || action.Kind == ActionKind.RobAtm && action.Value != 1) return false;
            player.Notify(world.Garage.Car != null ? "Tu as les mains prises : mets d'abord tes courses dans le coffre." : "Tu as les mains prises : dépose d'abord tes courses chez toi.");
            return true;
        }

        /// <summary>Juste derrière la voiture, face au coffre.</summary>
        static MapPoint BehindOf(Car car)
        {
            MapPoint ahead = CarState.Direction(car.State.Heading);
            float back = car.Model.HalfLength + 0.55f;
            return new MapPoint(car.State.X - ahead.X * back, car.State.Y - ahead.Y * back);
        }

        void OpenTrunk(Player player, bool wantsIt)
        {
            Car car = player.OwnCar;
            player.OpeningTrunk = false;
            if (!wantsIt)
            {
                if (car != null) ShutTrunk(car);
                return;
            }
            if (car == null || car.Instance != player.Instance || player.Car != null || car.IsTrunkOpen) return;
            if (Math.Abs(car.State.Speed) > ParkedSpeed || car.Driver != null)
            {
                player.Notify("Le coffre s'ouvre à l'arrêt, sans personne au volant.");
                return;
            }
            MapPoint behind = BehindOf(car), spot = StreetMap.Of(car.District.Commune.Id).FreeNear(behind);
            if (StreetMap.Distance(spot, behind) > TrunkMeters)
            {
                player.Notify("Pas la place derrière la voiture : gare-la un peu plus loin.");
                return;
            }
            if (StreetMap.Distance(PlaceOf(player.Walk), behind) > 0.6f) Move(player, spot);
            // Move annule ce qui attendait la fin d'une marche : ceci commence avec elle.
            player.OpeningTrunk = true;
        }

        void ShutTrunk(Car car)
        {
            if (!car.IsTrunkOpen) return;
            car.IsTrunkOpen = false;
            ShowCar(car);
        }

        void UseTrunk(Player player, string id, bool isPutting)
        {
            if (player.OwnCar?.IsTrunkOpen != true || !IsBehind(player, player.OwnCar)) return;
            Good good = id.Length == 0 ? null : Shop.FindGood(id);
            if (id.Length > 0 && good == null) return;
            Bag bag = player.Account.World.Bag;
            if (bag.UseTrunk(good, isPutting) == 0) player.Notify(isPutting ? bag.Items.Count == 0 ? "Tu n'as rien dans les mains." : "Le coffre est plein." : bag.Trunk.Count == 0 ? "Le coffre est vide." : "Tu ne peux pas en porter plus.");
        }

        bool IsBehind(Player player, Car car) => player.Instance == car.Instance && player.Car == null && StreetMap.Distance(PlaceOf(player.Walk), BehindOf(car)) <= TrunkMeters;

        /// <summary>Le coffre s'ouvre à l'arrivée derrière la voiture, et se referme quand on s'éloigne ou qu'elle démarre.</summary>
        void TickTrunks(long now)
        {
            foreach (Player player in players.Values.ToArray())
            {
                Car car = player.OwnCar;
                if (car == null)
                {
                    player.OpeningTrunk = false;
                    continue;
                }
                if (player.OpeningTrunk && (player.Instance != car.Instance || !player.Walk.At(now, out _, out _)))
                {
                    player.OpeningTrunk = false;
                    if (!car.IsTrunkOpen && car.Driver == null && IsBehind(player, car))
                    {
                        car.IsTrunkOpen = true;
                        ShowCar(car);
                    }
                }
                else if (car.IsTrunkOpen && (car.Driver != null || !IsBehind(player, car))) ShutTrunk(car);
            }
        }
    }
}
