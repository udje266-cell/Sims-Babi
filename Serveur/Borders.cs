using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// D'une commune à l'autre, à pied : on marche jusqu'au bout de la route et l'on continue de l'autre côté, sans payer ni choisir sur une carte.
    /// En voiture, voir Cross dans Cars.cs.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Marche vers une sortie de la rue. Faux si ce point n'en vise aucune.</summary>
        bool WalkOut(Player player, MapPoint position, MapPoint goal)
        {
            string here = player.District.Commune.Id;
            if (Abidjan.City.FindPlace(here) == null) return false;
            Roads roads = Roads.Of(here);
            RoadExit exit = roads.ExitToward(goal);
            if (exit == null) return false;
            MapPoint[] path = roads.WalkOut(position, goal, exit, ParkedIn(player.Instance));
            if (path == null) return false;
            StartWalk(player, path);
            player.Leaving = exit;
            player.LeavingTo = goal;
            return true;
        }

        void TickBorders(long now)
        {
            // Un peu avant la fin de ses pas : le temps que son téléphone l'apprenne, il ne s'arrête pas sur la limite.
            const long ahead = 150;
            foreach (Player player in players.Values.ToArray())
            {
                RoadExit exit = player.Leaving;
                if (exit == null || player.Instance != null && player.Walk.At(now + ahead, out _, out _)) continue;
                player.Leaving = null;
                if (player.Instance == null || player.Car != null || player.Escort != null || !player.IsConnected || StreetMap.Distance(PlaceOf(player.Walk), exit.Place) > exit.Width) continue;
                if (player.IsChased) player.Notify("La police te suit : tu ne peux pas quitter la rue à pied.");
                else CrossOnFoot(player, exit);
            }
        }

        void CrossOnFoot(Player player, RoadExit exit)
        {
            const float step = 1f, onward = 4f;
            string from = player.District.Commune.Id;
            Passage passage = Roads.Of(from).PassageOf(exit);
            StreetMap street = StreetMap.Of(exit.To);
            MapPoint? spot = null;
            if (passage != null)
            {
                // Le même endroit de la route, de l'autre côté de la limite.
                MapPoint outward = CarState.Direction(exit.Heading), place = player.Walk.End, over = passage.Into(new MapPoint(place.X + outward.X * step, place.Y + outward.Y * step));
                MapPoint inward = CarState.Direction(passage.In.Heading + 180f), middle = passage.In.Place;
                foreach (MapPoint point in new[] { over, new MapPoint(middle.X + inward.X * step, middle.Y + inward.Y * step) })
                    if (spot == null && street.IsFree(point) && street.FindPath(point, street.Spawn) != null) spot = point;
            }
            else if (Turnings.To(Abidjan.City, exit.To, from) is { } turning) spot = Beside(street, turning);
            MapPoint goal = player.LeavingTo;
            District district = DistrictOf(exit.To, BlockFor(player, exit.To));
            Leave(player);
            Enter(player, district, district.Choose(player.Account), spot);
            SendPlace(player);
            SendTrip(player);
            if (passage == null || Area.ParentId(exit.To) != Area.ParentId(from)) player.Notify(passage != null ? $"Bienvenue à {district.Commune.Name}." : $"Te revoilà à {district.Commune.Name}.");
            // Il visait plus loin que la limite : il continue sur sa lancée.
            if (passage == null || spot == null) return;
            Move(player, passage.Into(goal));
            // Un mur à cet endroit : quelques pas quand même, pour ne pas s'arrêter net sur la limite.
            MapPoint ahead = CarState.Direction(passage.In.Heading + 180f), start = PlaceOf(player.Walk);
            if (player.Walk.Points.Length < 2) Move(player, new MapPoint(start.X + ahead.X * onward, start.Y + ahead.Y * onward));
        }

        /// <summary>Le bord de la route, au pied du panneau d'un quartier.</summary>
        static MapPoint? Beside(StreetMap street, Turning turning)
        {
            for (float t = 0.8f; t >= 0f; t -= 0.2f)
            {
                var point = new MapPoint(turning.Place.X + (turning.Post.X - turning.Place.X) * t, turning.Place.Y + (turning.Post.Y - turning.Place.Y) * t);
                if (street.IsFree(point) && street.FindPath(point, street.Spawn) != null) return point;
            }
            return null;
        }

        /// <summary>L'entrée d'un quartier, à pied : au bout de la route par laquelle on en sort.</summary>
        static MapPoint? EntryOf(string areaId)
        {
            const float step = 2f;
            StreetMap street = StreetMap.Of(areaId);
            foreach (RoadExit exit in Roads.Of(areaId).Exits)
            {
                MapPoint outward = CarState.Direction(exit.Heading);
                var point = new MapPoint(exit.Place.X - outward.X * step, exit.Place.Y - outward.Y * step);
                if (street.IsFree(point) && street.FindPath(point, street.Spawn) != null) return point;
            }
            return null;
        }
    }
}
