using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Où sont les planques, et les postes d'un coup : contre un mur, loin de la chaussée et des lieux connus, et toujours atteignables à pied.
    /// Le calcul est stable : le même groupe retrouve la même porte.
    /// </summary>
    public sealed partial class GameServer
    {
        const float EdgeMeters = 6f, KnownMeters = 10f, PostsApartMeters = 12f;
        readonly Dictionary<string, List<MapPoint>> corners = new Dictionary<string, List<MapPoint>>();

        List<MapPoint> CornersOf(string communeId)
        {
            if (corners.TryGetValue(communeId, out List<MapPoint> found)) return found;
            StreetMap street = StreetMap.Of(communeId);
            List<MapPoint> known = street.Places.Select(place => place.Entrance).Concat(Kiosk.Of(street).Select(kiosk => kiosk.Counter)).Concat(Plots.Of(street).Select(plot => plot.Door)).Append(street.Spawn).ToList();
            // Un plan très serré n'a pas de coin à dix mètres de tout : on se rapproche.
            for (float reach = KnownMeters; reach > 1f && (found == null || found.Count < 20); reach -= 3f)
            {
                found = new List<MapPoint>();
                for (float x = EdgeMeters + 0.5f; x < street.Width - EdgeMeters; x++)
                    for (float y = EdgeMeters + 0.5f; y < street.Depth - EdgeMeters; y++)
                    {
                        var place = new MapPoint(x, y);
                        if (IsCorner(street, place) && known.TrueForAll(other => StreetMap.Distance(place, other) >= reach)) found.Add(place);
                    }
            }
            corners.Add(communeId, found);
            return found;
        }

        /// <summary>De la place autour de soi, et un mur à deux ou trois pas.</summary>
        static bool IsCorner(StreetMap street, MapPoint place)
        {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (!street.IsFree(new MapPoint(place.X + x, place.Y + y)) || street.GroundAt(place.X + x, place.Y + y) == Ground.Tarmac) return false;
            return new[] { new MapPoint(2f, 0f), new MapPoint(-2f, 0f), new MapPoint(0f, 2f), new MapPoint(0f, -2f) }.Any(way => !street.IsFree(new MapPoint(place.X + way.X, place.Y + way.Y)));
        }

        /// <param name="away">Endroits dont il faut s'éloigner, autant que la rue le permet.</param>
        MapPoint CornerOf(string communeId, string seed, IReadOnlyList<MapPoint> away)
        {
            List<MapPoint> all = CornersOf(communeId);
            StreetMap street = StreetMap.Of(communeId);
            // Calcul maison : GetHashCode change d'un démarrage à l'autre.
            uint hash = 2166136261;
            foreach (char letter in seed) hash = (hash ^ letter) * 16777619;
            for (float apart = PostsApartMeters; apart >= 0f; apart -= PostsApartMeters / 3f)
                for (int i = 0; i < all.Count; i++)
                {
                    MapPoint place = all[(int)((hash + (uint)i * 7919u) % (uint)all.Count)];
                    if (away.All(other => StreetMap.Distance(place, other) >= apart) && street.FindPath(street.Spawn, place) != null) return place;
                }
            return street.Spawn;
        }

        void OpenHideout(GangRecord gang, string communeId)
        {
            gang.Hideouts++;
            MapPoint door = CornerOf(communeId, $"{gang.Id}{communeId}{gang.Hideouts}", Array.Empty<MapPoint>());
            (gang.CommuneId, gang.DoorX, gang.DoorY, gang.RentUntil) = (communeId, door.X, door.Y, Now + GangMonthMilliseconds);
            isGangDirty = true;
        }

        void CloseHideout(GangRecord gang)
        {
            (gang.CommuneId, gang.DoorX, gang.DoorY, gang.RentUntil) = ("", 0f, 0f, 0L);
            isGangDirty = true;
        }

        /// <summary>À pied ou non, tout près de cet endroit, dans la grande rue de cette commune.</summary>
        bool IsNear(Player player, string communeId, MapPoint place, float reach = PlaceMeters) =>
            player.Instance != null && player.District.Commune.Id == communeId && StreetMap.Distance(PlaceOf(player.Walk), place) <= reach;

        bool IsAtHideout(Player player, GangRecord gang) => gang.HasHideout && IsNear(player, gang.CommuneId, gang.Door);
    }
}
