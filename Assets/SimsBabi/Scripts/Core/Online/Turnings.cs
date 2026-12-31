using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>L'entrée d'un quartier ou d'une cité, au bord d'une rue de sa commune : on y tourne sans s'arrêter.</summary>
    public sealed class Turning
    {
        public Area Area;

        /// <summary>L'endroit de la chaussée où l'on tourne.</summary>
        public MapPoint Place;

        /// <summary>Le pied du panneau, au bord de la route, et le côté vers lequel il regarde.</summary>
        public MapPoint Post;
        public float Yaw;
    }

    /// <summary>Où l'on tourne vers chaque quartier. Le calcul est le même sur le serveur et sur le téléphone.</summary>
    public static class Turnings
    {
        /// <summary>À cette distance et à cette vitesse, on peut tourner (m et m/s).</summary>
        public const float TurnMeters = 7f, TurnSpeed = 8.5f;
        static readonly ConcurrentDictionary<string, List<Turning>> Known = new ConcurrentDictionary<string, List<Turning>>();

        /// <summary>Les entrées de quartier d'une commune ; aucune depuis un quartier, dont toutes les routes ramènent au centre.</summary>
        public static IReadOnlyList<Turning> Of(City city, string communeId) => Known.GetOrAdd(communeId, id => Find(city, id));

        public static Turning To(City city, string communeId, string areaId)
        {
            foreach (Turning turning in Of(city, communeId))
                if (turning.Area.Id == areaId) return turning;
            return null;
        }

        /// <summary>L'entrée la plus proche de la voiture, ou null.</summary>
        public static Turning Near(City city, string communeId, MapPoint place)
        {
            Turning best = null;
            float nearest = TurnMeters;
            foreach (Turning turning in Of(city, communeId))
            {
                float distance = StreetMap.Distance(place, turning.Place);
                if (distance >= nearest) continue;
                nearest = distance;
                best = turning;
            }
            return best;
        }

        static List<Turning> Find(City city, string communeId)
        {
            var turnings = new List<Turning>();
            if (Area.IsArea(communeId)) return turnings;
            var areas = new List<Area>();
            foreach (Area area in city.Areas)
                if (area.Parent.Id == communeId) areas.Add(area);
            areas.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            List<Turning> spots = Roads.Of(communeId).Kerbs();
            // Loin des sorties de la commune et des autres entrées : chaque panneau reste seul dans son coin.
            var taken = new List<MapPoint>();
            foreach (RoadExit exit in Roads.Of(communeId).Exits) taken.Add(exit.Place);
            foreach (Area area in areas)
            {
                Turning best = null;
                float farthest = 0f;
                foreach (Turning spot in spots)
                {
                    float alone = float.MaxValue;
                    foreach (MapPoint other in taken) alone = System.Math.Min(alone, StreetMap.Distance(spot.Place, other));
                    if (alone <= farthest) continue;
                    farthest = alone;
                    best = spot;
                }
                if (best == null) break;
                taken.Add(best.Place);
                turnings.Add(new Turning { Area = area, Place = best.Place, Post = best.Post, Yaw = best.Yaw });
            }
            return turnings;
        }
    }
}
