using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Une parcelle au bord de la rue : la maison d'un joueur y tourne sa façade vers les passants.</summary>
    public sealed class Plot
    {
        public float X, Y;

        /// <summary>0 : la façade regarde vers le bas du plan, comme un objet de la rue.</summary>
        public float Yaw;

        /// <summary>Place disponible ; une maison plus grande est montrée plus petite.</summary>
        public float Width, Depth;

        /// <summary>Dans la rue, devant la maison : là où l'on s'arrête pour frapper.</summary>
        public MapPoint Door;
    }

    /// <summary>
    /// Les parcelles d'une commune : les cours et les villas du plan, puis le premier rang de bâtiments tout autour, là où un passant peut venir devant.
    /// Le téléphone y remplace le bâtiment du décor par la maison du joueur qui l'occupe.
    /// </summary>
    public static class Plots
    {
        static readonly string[] Homes = { "cour", "maison_" };
        const float EdgeWidth = 12.6f, EdgeDepth = 11f;
        const float Setback = 8f, Spacing = 13.5f, Room = 7f, LowHeight = 1.7f, FurthestDoor = 6f, SharedDoor = 2f;
        static readonly ConcurrentDictionary<string, List<Plot>> Known = new ConcurrentDictionary<string, List<Plot>>();

        /// <summary>Dans un quartier ou une cité, ce sont les adresses à vendre, dans l'ordre des numéros.</summary>
        public static IReadOnlyList<Plot> Of(StreetMap street) => Area.IsArea(street.CommuneId) ? AreaPlans.LotsOf(street.CommuneId) : Known.GetOrAdd(street.CommuneId, _ => Find(street));

        /// <summary>La parcelle qu'un joueur prend si elle est libre ; toujours la même, ou -1 s'il n'y en a pas dans cette rue.</summary>
        public static int FavoriteOf(StreetMap street, string playerId)
        {
            // Une adresse s'achète : personne n'en a une sans la payer.
            if (Area.IsArea(street.CommuneId)) return -1;
            // Calcul maison : GetHashCode change d'un appareil à l'autre.
            uint hash = 17;
            foreach (char letter in playerId) hash = hash * 31 + letter;
            int count = Of(street).Count;
            return count > 0 ? (int)(hash % (uint)count) : -1;
        }

        static List<Plot> Find(StreetMap street)
        {
            var plots = new List<Plot>();
            foreach (StreetProp prop in street.Props)
                if (Array.Exists(Homes, home => prop.Model.StartsWith(home, StringComparison.Ordinal))) AddFront(street, plots, prop.X, prop.Y, prop.Yaw, prop.Size.X, prop.Size.Y, 0.8f);
            // Les mêmes places que le premier rang du décor (StreetView.BuildHorizon).
            for (float x = -12f; x < street.Width + 14f; x += Spacing)
            {
                Add(street, plots, x, street.Depth + Setback, 0f);
                Add(street, plots, x, -Setback, 180f);
            }
            for (float y = 4f; y < street.Depth; y += Spacing)
            {
                Add(street, plots, -Setback, y, -90f);
                Add(street, plots, street.Width + Setback, y, 90f);
            }
            return plots;
        }

        static void Add(StreetMap street, List<Plot> plots, float x, float y, float yaw)
        {
            if (HasRoom(street, x, y)) AddFront(street, plots, x, y, yaw, EdgeWidth, EdgeDepth, Setback - EdgeDepth / 2f + 0.6f);
        }

        /// <summary>Vrai si le décor pose un bâtiment à cet endroit, autour du plan : jamais sur une route, dans l'eau ou contre un autre.</summary>
        public static bool HasRoom(StreetMap street, float x, float y)
        {
            for (float dx = -Room; dx <= Room; dx += Room)
                for (float dy = -Room; dy <= Room; dy += Room)
                {
                    Ground ground = street.GroundAt(x + dx, y + dy);
                    if (ground == Ground.Tarmac || StreetMap.IsSunken(ground) || ground == Ground.Sand) return false;
                }
            foreach (StreetProp prop in street.Props)
            {
                MapPoint local = prop.ToLocal(x, y);
                if (Math.Abs(local.X) < prop.Size.X / 2f + Room && Math.Abs(local.Y) < prop.Size.Y / 2f + Room && prop.Size.Height > LowHeight) return false;
            }
            return true;
        }

        /// <summary>Cherche devant la façade, à partir de cet écart, un endroit où l'on peut aller à pied.</summary>
        static void AddFront(StreetMap street, List<Plot> plots, float x, float y, float yaw, float width, float depth, float nearest)
        {
            double angle = yaw * Math.PI / 180;
            float frontX = -(float)Math.Sin(angle), frontY = -(float)Math.Cos(angle);
            for (float step = nearest; step <= nearest + FurthestDoor; step += 0.5f)
            {
                var door = new MapPoint(x + frontX * (depth / 2f + step), y + frontY * (depth / 2f + step));
                if (!street.IsFree(door) || street.FindPath(street.Spawn, door) == null) continue;
                if (plots.Exists(other => StreetMap.Distance(other.Door, door) < SharedDoor)) return;
                plots.Add(new Plot { X = x, Y = y, Yaw = yaw, Width = width, Depth = depth, Door = door });
                return;
            }
        }
    }
}
