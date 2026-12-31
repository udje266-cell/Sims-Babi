using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    public enum SpotKind : byte { Home, Place, Food, Agency, Wave, Station, Toll, Cash }

    /// <summary>Un lieu utile d'une commune, montré sur la carte et où le GPS sait mener.</summary>
    public sealed class Spot
    {
        public SpotKind Kind;
        public string Name;

        /// <summary>Le milieu du bâtiment : c'est là que la carte pose l'icône.</summary>
        public MapPoint Mark;

        /// <summary>Devant l'entrée.</summary>
        public MapPoint Front;
    }

    /// <summary>Les lieux utiles de chaque commune, relevés sur son plan : jamais un lieu que l'on ne trouverait pas dans la rue.</summary>
    public static class Spots
    {
        const float Doorstep = 0.8f;
        static readonly ConcurrentDictionary<string, List<Spot>> Known = new ConcurrentDictionary<string, List<Spot>>();

        /// <summary>Les lieux connus d'abord, puis les maquis, les agences, et les agents La Vague.</summary>
        public static IReadOnlyList<Spot> Of(string communeId) => Known.GetOrAdd(communeId, id => Find(StreetMap.Of(id)));

        static List<Spot> Find(StreetMap street)
        {
            var spots = new List<Spot>();
            foreach (StreetProp prop in street.Props)
            {
                string kitchen = prop.Model == "maquis" || prop.Model == "garbadrome" ? Kitchen.NameOf(prop.Sign) : null;
                if (kitchen != null) spots.Add(Beside(prop, SpotKind.Food, kitchen));
                if (Stations.IsStation(prop)) spots.Add(Beside(prop, SpotKind.Station, Stations.NameOf(prop)));
            }
            foreach (Kiosk kiosk in Kiosk.Of(street))
                spots.Add(Beside(kiosk.Prop, kiosk.IsAtm ? SpotKind.Cash : kiosk.IsWaveAgent ? SpotKind.Wave : SpotKind.Agency, kiosk.IsAtm ? "Distributeur" : kiosk.IsWaveAgent ? "La Vague" : kiosk.Operator.Name));
            int known = 0;
            foreach (StreetPlace place in street.Places)
            {
                // Un maquis peut aussi être un lieu connu : une seule icône suffit.
                if (spots.Exists(spot => place.Name.EndsWith(spot.Name, StringComparison.Ordinal))) continue;
                spots.Insert(known++, new Spot { Kind = KindOf(place.Name), Name = place.Name, Mark = place.Entrance, Front = place.Entrance });
            }
            return spots;
        }

        static Spot Beside(StreetProp prop, SpotKind kind, string name)
        {
            MapPoint way = prop.ToWorld(new MapPoint(0f, -prop.Size.Y / 2f - Doorstep));
            return new Spot { Kind = kind, Name = name, Mark = new MapPoint(prop.X, prop.Y), Front = new MapPoint(prop.X + way.X, prop.Y + way.Y) };
        }

        static SpotKind KindOf(string place) =>
            place.StartsWith("Station", StringComparison.Ordinal) ? SpotKind.Station
            : place.StartsWith("Péage", StringComparison.Ordinal) ? SpotKind.Toll
            : place == "Allokodrome" ? SpotKind.Food : SpotKind.Place;
    }
}
