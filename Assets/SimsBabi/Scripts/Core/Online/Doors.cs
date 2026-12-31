using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les portes d'une rue : immeubles, cours, villas et parcelles. Chaque joueur qui habite la commune a la sienne, devant sa parcelle préférée ;
    /// si un autre l'a prise avant lui, sa maison est montrée plus loin (voir Facade).
    /// </summary>
    public static class Doors
    {
        static readonly string[] Homes = { "cour", "concession", "immeuble_", "maison_", "villa_close", "residence", "bureaux", "tour_" };
        static readonly ConcurrentDictionary<string, List<MapPoint>> Known = new ConcurrentDictionary<string, List<MapPoint>>();

        /// <summary>Le pas de chaque porte, là où l'on s'arrête pour frapper.</summary>
        public static IReadOnlyList<MapPoint> Of(StreetMap street) => Known.GetOrAdd(street.CommuneId, _ => Find(street));

        /// <summary>La porte d'un joueur dans la rue de sa commune.</summary>
        public static MapPoint Of(StreetMap street, string playerId)
        {
            int plot = Plots.FavoriteOf(street, playerId);
            return plot >= 0 ? Plots.Of(street)[plot].Door : street.Spawn;
        }

        /// <summary>La porte de ce joueur : à son adresse s'il en a une, sinon dans la rue de sa commune.</summary>
        public static MapPoint HomeOf(World world, string playerId)
        {
            StreetMap street = StreetMap.Of(world.StreetId);
            return world.StreetLot != null ? Plots.Of(street)[world.StreetLot.Number - 1].Door
                : world.HomePlot >= 0 && !world.IsStaying && world.HomePlot < Plots.Of(street).Count ? Plots.Of(street)[world.HomePlot].Door
                : Mansions.IsMansion(world.MainHousing) && Plots.EstateOf(street, playerId) is int estate && estate >= 0 ? Plots.Of(street)[estate].Door : Of(street, playerId);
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
            foreach (Plot plot in Plots.Of(street))
                if (!doors.Exists(known => StreetMap.Distance(known, plot.Door) < 0.5f)) doors.Add(plot.Door);
            return doors;
        }
    }
}
