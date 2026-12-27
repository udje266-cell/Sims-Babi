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

        /// <summary>Grande parcelle d'une maison de luxe : les deux bâtiments du décor dont elle prend la place. Vide pour les autres.</summary>
        public MapPoint[] Slots = Array.Empty<MapPoint>();
        public bool IsEstate => Slots.Length > 0;

        /// <summary>Parcelles ordinaires qui se trouvent à ces places.</summary>
        public int[] Covers = Array.Empty<int>();

        /// <summary>Rang de la grande parcelle qui passe sur celle-ci, ou -1.</summary>
        public int CoveredBy = -1;
    }

    /// <summary>
    /// Les parcelles d'une commune : les cours et les villas du plan, puis le premier rang de bâtiments tout autour, là où un passant peut venir devant.
    /// Le téléphone y remplace le bâtiment du décor par la maison du joueur qui l'occupe.
    /// </summary>
    public static class Plots
    {
        static readonly string[] Homes = { "cour", "maison_", "concession", "villa_close", "residence" };
        const float EdgeWidth = 12.6f, EdgeDepth = 11f;
        public const float EstateWidth = 26f, EstateDepth = 14f;
        const int MostEstates = 8;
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
            int count = CommonCount(street);
            return count > 0 ? (int)(hash % (uint)count) : -1;
        }

        /// <summary>La grande parcelle préférée d'un joueur qui a une maison de luxe, ou -1 si la rue n'en a pas.</summary>
        public static int EstateOf(StreetMap street, string playerId)
        {
            if (Area.IsArea(street.CommuneId)) return -1;
            int common = CommonCount(street), count = Of(street).Count - common;
            return count > 0 ? common + FavoriteOf(street, playerId) % count : -1;
        }

        /// <summary>Une grande parcelle hors de toute rue, tournée vers -Z, pour la photo d'une maison.</summary>
        public static Plot SampleEstate() => new Plot { Width = EstateWidth, Depth = EstateDepth, Slots = new MapPoint[2] };

        /// <summary>Nombre de parcelles ordinaires ; les grandes viennent après elles.</summary>
        public static int CommonCount(StreetMap street)
        {
            IReadOnlyList<Plot> plots = Of(street);
            int count = plots.Count;
            while (count > 0 && plots[count - 1].IsEstate) count--;
            return count;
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
            AddEstates(street, plots);
            return plots;
        }

        /// <summary>Une grande parcelle à la place de deux bâtiments voisins du premier rang, à vraie taille, loin des coins.</summary>
        static void AddEstates(StreetMap street, List<Plot> plots)
        {
            if (!Mansions.AreIn(street.CommuneId)) return;
            int common = plots.Count;
            for (int side = 0; side < 4; side++)
            {
                bool isAlongX = side < 2;
                float length = isAlongX ? street.Width : street.Depth;
                for (float at = isAlongX ? -12f : 4f; at + Spacing < length + 7f && plots.Count < common + MostEstates; at += Spacing)
                    if (AddEstate(street, plots, common, side, at, length)) at += Spacing;
            }
        }

        static bool AddEstate(StreetMap street, List<Plot> plots, int common, int side, float at, float length)
        {
            float middle = at + Spacing / 2f, yaw = side == 0 ? 0f : side == 1 ? 180f : side == 2 ? -90f : 90f;
            if (middle < EstateWidth / 2f - 1f || middle > length - EstateWidth / 2f + 1f) return false;
            MapPoint On(float along, float outward) => side == 0 ? new MapPoint(along, street.Depth + outward) : side == 1 ? new MapPoint(along, -outward)
                : side == 2 ? new MapPoint(-outward, along) : new MapPoint(street.Width + outward, along);
            MapPoint first = On(at, Setback), second = On(at + Spacing, Setback), center = On(middle, Setback + (EstateDepth - EdgeDepth) / 2f);
            if (!HasRoom(street, first.X, first.Y) || !HasRoom(street, second.X, second.Y) || !HasRoom(street, center.X, center.Y)) return false;
            int rank = plots.Count;
            AddFront(street, plots, center.X, center.Y, yaw, EstateWidth, EstateDepth, Setback - EdgeDepth / 2f + 0.6f);
            if (plots.Count == rank) return false;
            plots[rank].Slots = new[] { first, second };
            var covers = new List<int>();
            for (int i = 0; i < common; i++)
            {
                var place = new MapPoint(plots[i].X, plots[i].Y);
                if (StreetMap.Distance(place, first) > 0.1f && StreetMap.Distance(place, second) > 0.1f) continue;
                covers.Add(i);
                plots[i].CoveredBy = rank;
            }
            plots[rank].Covers = covers.ToArray();
            return true;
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
