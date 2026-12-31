using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un comptoir où l'on est servi : l'agence d'un opérateur, une agence La Vague ou un distributeur.</summary>
    public sealed class Kiosk
    {
        const string Model = "kiosque";
        internal const string WaveSign = "vague";

        public StreetProp Prop { get; private set; }

        /// <summary>Rang dans la rue, le même pour tous.</summary>
        public int Index { get; private set; }

        /// <summary>Opérateur de l'agence ; null à l'agence La Vague et au distributeur.</summary>
        public Operator Operator { get; private set; }
        /// <summary>On y dépose et retire. Seule une agence a un guichet à tenir (IsAtm faux).</summary>
        public bool IsWaveAgent => Operator == null;
        public bool IsAtm => Prop.Model == Atms.Model;
        public string Name => IsAtm ? "Distributeur" : IsWaveAgent ? "Agence La Vague" : $"Agence {Operator.Name}";

        /// <summary>Devant le comptoir.</summary>
        public MapPoint Counter
        {
            get
            {
                MapPoint way = Prop.ToWorld(new MapPoint(0f, -Prop.Size.Y / 2f - 0.8f));
                return new MapPoint(Prop.X + way.X, Prop.Y + way.Y);
            }
        }

        static readonly ConcurrentDictionary<string, List<Kiosk>> Known = new ConcurrentDictionary<string, List<Kiosk>>();

        /// <summary>Les agences et les agents d'une rue.</summary>
        public static IReadOnlyList<Kiosk> Of(StreetMap street)
        {
            if (Known.TryGetValue(street.CommuneId, out List<Kiosk> found)) return found;
            found = new List<Kiosk>();
            foreach (StreetProp prop in street.Props)
            {
                if (prop.Model != Model && prop.Model != Atms.Model || prop.Sign == null) continue;
                Operator seller = Operator.Find(prop.Sign);
                if (seller != null || prop.Sign == WaveSign) found.Add(new Kiosk { Index = found.Count, Prop = prop, Operator = seller });
            }
            Known[street.CommuneId] = found;
            return found;
        }

        /// <summary>Le comptoir le plus proche, parmi ceux que « matches » accepte ; null au-delà de la distance.</summary>
        public static Kiosk Near(StreetMap street, MapPoint point, float reach, Func<Kiosk, bool> matches = null)
        {
            Kiosk best = null;
            foreach (Kiosk kiosk in Of(street))
            {
                float distance = StreetMap.Distance(point, kiosk.Counter);
                if (distance >= reach || matches != null && !matches(kiosk)) continue;
                best = kiosk;
                reach = distance;
            }
            return best;
        }

        // Chaque commune a ses trois agences et un agent, pas trop loin de l'arrivée. Les plans en posent déjà quelques-uns.
        static void Add(List<StreetProp> props, string sign, float x, float y, float yaw) =>
            props.Add(new StreetProp { Model = Model, Sign = sign, X = x, Y = y, Yaw = yaw });

        /// <summary>Complète le plan d'une commune.</summary>
        internal static List<StreetProp> Complete(string communeId, List<StreetProp> props)
        {
            switch (communeId)
            {
                case "yopougon":
                    Add(props, "atn", 49.5f, 27f, -90f);
                    Add(props, "bouj", 49.5f, 31.5f, -90f);
                    Add(props, WaveSign, 49.5f, 36f, -90f);
                    break;
                case "abobo":
                    Add(props, WaveSign, 32.7f, 21.2f, 90f);
                    Add(props, "atn", 32.5f, 7.4f, 90f);
                    Add(props, "bouj", 32.5f, 2.9f, 90f);
                    break;
                case "adjame":
                    Add(props, "atn", 48.3f, 10f, -90f);
                    Add(props, "bouj", 48.3f, 14.5f, -90f);
                    break;
                case "attecoube":
                    Add(props, "bouj", 47.6f, 15f, 0f);
                    Add(props, "atn", 52.4f, 15f, 0f);
                    Add(props, WaveSign, 31f, 19.6f, -90f);
                    break;
                case "cocody":
                    Add(props, "mandarine", 49.4f, 27f, -90f);
                    Add(props, WaveSign, 49.4f, 31.5f, -90f);
                    Add(props, "atn", 49.4f, 36f, -90f);
                    Add(props, "bouj", 49.4f, 40.5f, -90f);
                    break;
                case "plateau":
                    Add(props, "mandarine", 29.4f, 18f, 0f);
                    Add(props, WaveSign, 38.4f, 18f, 0f);
                    Add(props, "atn", 41.2f, 12f, -90f);
                    Add(props, "bouj", 41.2f, 7.5f, -90f);
                    break;
                case "treichville":
                    Add(props, "mandarine", 53f, 10.6f, 180f);
                    Add(props, "atn", 57.3f, 10.6f, 180f);
                    Add(props, "bouj", 76f, 14.3f, 180f);
                    Add(props, WaveSign, 80.5f, 14.3f, 180f);
                    break;
                case "marcory":
                    Add(props, "atn", 48.3f, 32f, -90f);
                    Add(props, "bouj", 48.3f, 36.5f, -90f);
                    break;
                case "koumassi":
                    Add(props, "atn", 35.2f, 22.5f, -90f);
                    Add(props, "bouj", 35.2f, 17.5f, -90f);
                    Add(props, WaveSign, 48.6f, 23.4f, 90f);
                    break;
                case "port-bouet":
                    Add(props, WaveSign, 45.9f, 7.5f, 180f);
                    Add(props, "atn", 55.8f, 7.5f, 180f);
                    Add(props, "bouj", 72.5f, 7.5f, 180f);
                    break;
                case "bingerville":
                    Add(props, "atn", 75.5f, 23.3f, 90f);
                    Add(props, "bouj", 75.5f, 18.6f, 90f);
                    Add(props, WaveSign, 64.4f, 19f, -90f);
                    break;
            }
            Atms.Complete(communeId, props);
            Borders.Complete(communeId, props);
            return props;
        }
    }
}
