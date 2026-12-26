using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les portes des immeubles, des cours et des villas d'une rue. Chaque joueur qui habite la commune a la sienne,
    /// toujours la même ; un immeuble en abrite plusieurs.
    /// </summary>
    public static class Doors
    {
        static readonly string[] Homes = { "cour", "immeuble_", "maison_", "tour_" };
        static readonly ConcurrentDictionary<string, List<MapPoint>> Known = new ConcurrentDictionary<string, List<MapPoint>>();

        /// <summary>Le pas de chaque porte, là où l'on s'arrête pour frapper.</summary>
        public static IReadOnlyList<MapPoint> Of(StreetMap street) => Known.GetOrAdd(street.CommuneId, _ => Find(street));

        /// <summary>La porte d'un joueur dans la rue de sa commune.</summary>
        public static MapPoint Of(StreetMap street, string playerId)
        {
            // Calcul maison : GetHashCode change d'un appareil à l'autre.
            uint hash = 17;
            foreach (char letter in playerId) hash = hash * 31 + letter;
            IReadOnlyList<MapPoint> doors = Of(street);
            return doors.Count > 0 ? doors[(int)(hash % (uint)doors.Count)] : street.Spawn;
        }

        static List<MapPoint> Find(StreetMap street)
        {
            var doors = new List<MapPoint>();
            foreach (StreetProp prop in street.Props)
            {
                if (!Array.Exists(Homes, home => prop.Model.StartsWith(home, StringComparison.Ordinal))) continue;
                for (float step = 0.8f; step <= 4f; step += 0.4f)
                {
                    MapPoint way = prop.ToWorld(new MapPoint(0f, -prop.Size.Y / 2f - step));
                    var door = new MapPoint(prop.X + way.X, prop.Y + way.Y);
                    if (!street.IsFree(door) || street.FindPath(street.Spawn, door) == null) continue;
                    doors.Add(door);
                    break;
                }
            }
            return doors;
        }
    }
}
