using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Les stations-service : où elles sont, leur nom, et jusqu'où vont leurs tuyaux. Le carburant et l'argent sont dans Garage.</summary>
    public static class Stations
    {
        /// <summary>Du bord de la dalle au milieu de la voiture.</summary>
        public const float ReachMeters = 4.5f;

        /// <summary>Au-dessus, on ne se sert pas : la voiture doit être arrêtée.</summary>
        public const float StoppedSpeed = 0.5f;

        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            ["petroleo"] = "Pétroléo", ["totalement_vide"] = "Totalement Vide", ["oryxygene"] = "Oryxygène", ["coquillage"] = "Coquillage"
        };

        public static bool IsStation(StreetProp prop) => prop.Model.StartsWith("station", StringComparison.Ordinal) && prop.Sign != null;
        public static string NameOf(StreetProp prop) => "Station " + (Names.TryGetValue(prop.Sign, out string name) ? name : Names["petroleo"]);

        /// <summary>La station dont les tuyaux atteignent cet endroit, ou null.</summary>
        public static StreetProp Near(string placeId, MapPoint place)
        {
            foreach (StreetProp prop in StreetMap.Of(placeId).Props)
            {
                if (!IsStation(prop)) continue;
                double angle = prop.Yaw * Math.PI / 180;
                float x = place.X - prop.X, y = place.Y - prop.Y, sin = (float)Math.Sin(angle), cos = (float)Math.Cos(angle);
                float aside = Math.Max(0f, Math.Abs(x * cos - y * sin) - prop.Size.X / 2f), ahead = Math.Max(0f, Math.Abs(x * sin + y * cos) - prop.Size.Y / 2f);
                if (aside * aside + ahead * ahead < ReachMeters * ReachMeters) return prop;
            }
            return null;
        }
    }
}
