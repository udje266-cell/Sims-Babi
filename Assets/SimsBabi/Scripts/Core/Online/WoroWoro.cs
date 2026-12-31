using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les taxis communaux : chaque commune a sa couleur, et un woro-woro n'en sort jamais. Il relie les lieux de la commune.
    /// Couleurs relevées dans la presse (voir Docs/PRIX_VEHICULES.md) ; le Plateau n'en a pas.
    /// </summary>
    public static class WoroWoro
    {
        /// <summary>Le modèle jaune, qui sert de nom à tous.</summary>
        public const string Yellow = "woro";

        /// <summary>Pour un passager : sa propre porte.</summary>
        public const string Door = "Chez toi";

        /// <summary>Le modèle aux couleurs de la commune, ou null s'il n'y a pas de woro-woro.</summary>
        public static string File(string communeId)
        {
            switch (Area.ParentId(communeId))
            {
                case "cocody": return Yellow;
                case "treichville":
                case "yopougon": return "woro_bleu";
                case "adjame":
                case "attecoube":
                case "marcory":
                case "koumassi": return "woro_vert";
                case "abobo": return "woro_beige";
                case "port-bouet": return "woro_bande";
                case "bingerville": return "woro_orange";
                default: return null;
            }
        }

        public static bool IsIn(string communeId) => File(communeId) != null;

        /// <summary>Un modèle posé dans la rue, aux couleurs de la commune. Les autres objets ne changent pas.</summary>
        public static string Repaint(string communeId, string model) =>
            model != null && model.StartsWith(Yellow, StringComparison.Ordinal) ? File(communeId) ?? "taxi" : model;

        public static bool StaysHome(CarModel model) => model.File == Yellow;

        /// <summary>Raison de ne pas prendre ce véhicule dans cette commune, ou null.</summary>
        public static string WhyNotHere(CarModel model, string communeId) =>
            StaysHome(model) && !IsIn(communeId) ? "Il n'y a pas de woro-woro au Plateau" : null;

        /// <summary>Le lieu où il s'arrête, ou null.</summary>
        public static StreetPlace Find(string communeId, string name)
        {
            foreach (StreetPlace place in StreetMap.Of(communeId).Places)
                if (place.Name == name) return place;
            return null;
        }

        const float ShortMeters = 20f;
        static readonly ConcurrentDictionary<string, List<MapPoint>> Known = new ConcurrentDictionary<string, List<MapPoint>>();

        /// <summary>Où la voiture se gare pour chaque lieu, dans l'ordre de StreetMap.Places. Deux lieux peuvent partager une place.</summary>
        static List<MapPoint> Stops(string communeId) => Known.GetOrAdd(communeId, id =>
        {
            var stops = new List<MapPoint>();
            foreach (StreetPlace place in StreetMap.Of(id).Places) stops.Add(Roads.Of(id).ParkNear(place.Entrance, CarModel.Find(Yellow)).Place);
            return stops;
        });

        /// <summary>Les terminus possibles : les lieux de la commune, sauf ceux où l'on est déjà.</summary>
        public static List<StreetPlace> From(string communeId, MapPoint here)
        {
            List<MapPoint> stops = Stops(communeId);
            var places = new List<StreetPlace>();
            for (int i = 0; i < stops.Count; i++)
                if (StreetMap.Distance(stops[i], here) >= ShortMeters) places.Add(StreetMap.Of(communeId).Places[i]);
            if (places.Count == 0 && stops.Count > 0) places.Add(Farthest(communeId, here));
            return places;
        }

        /// <summary>L'autre bout de la ligne : le lieu le plus loin.</summary>
        public static StreetPlace Opposite(string communeId, StreetPlace end)
        {
            int index = 0;
            while (StreetMap.Of(communeId).Places[index] != end) index++;
            return Farthest(communeId, Stops(communeId)[index]);
        }

        static StreetPlace Farthest(string communeId, MapPoint from)
        {
            List<MapPoint> stops = Stops(communeId);
            int farthest = 0;
            for (int i = 1; i < stops.Count; i++)
                if (StreetMap.Distance(stops[i], from) > StreetMap.Distance(stops[farthest], from)) farthest = i;
            return StreetMap.Of(communeId).Places[farthest];
        }

        /// <summary>À la sortie de la commune, il s'arrête net : ce pas ne compte pas. Même calcul sur le téléphone et le serveur.</summary>
        internal static bool Hold(ref CarState state, CarState before, CarModel model, Roads roads)
        {
            if (!StaysHome(model) || !(roads.ExitAt(state.X, state.Y) is RoadExit exit) || Area.ParentId(exit.To) == Area.ParentId(roads.PlaceId)) return false;
            state = before;
            state.Speed = 0f;
            return true;
        }
    }
}
