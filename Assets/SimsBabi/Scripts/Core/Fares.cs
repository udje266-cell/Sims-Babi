using System;

namespace SimsBabi.Core
{
    /// <summary>Façons de se déplacer ou de se faire livrer. Les trois dernières se prennent dans la rue, sans téléphone.</summary>
    public enum Service : byte { UriGo, UriDeliver, Gbaka, WoroWoro, Taxi }

    /// <summary>Prix des courses. Une étape = une commune traversée.</summary>
    public static class Fares
    {
        /// <summary>Part gardée par l'application.</summary>
        public const int CommissionPercent = 20;

        /// <summary>UriGo Confort : bien noté, et après assez de courses.</summary>
        public const float ComfortRating = 4.6f;
        public const int ComfortRides = 10;
        const int ComfortPercent = 140, JamPercent = 130, NightPercent = 120;
        public static readonly int[] Tips = { 0, 200, 500 };

        public static bool IsJam(float hour) => hour >= 7f && hour < 9.5f || hour >= 17f && hour < 20f;
        public static bool IsNight(float hour) => hour >= 22f || hour < 5f;

        /// <summary>Ce que le client voit avant de commander.</summary>
        /// <param name="steps">Communes traversées, au moins une.</param>
        /// <param name="toll">Péage du pont, payé par le chauffeur en route.</param>
        public static int UriGo(int steps, float hour, bool isComfort, int toll = 0)
        {
            int price = 400 + 400 * Math.Max(1, steps);
            if (IsJam(hour)) price = price * JamPercent / 100;
            else if (IsNight(hour)) price = price * NightPercent / 100;
            if (isComfort) price = price * ComfortPercent / 100;
            return Round(price) + toll;
        }

        /// <summary>Le voyage rapide coûte deux fois le même trajet en VTC.</summary>
        public static int Fast(int ride) => ride * 2;

        /// <summary>MyBusiness : s'y rendre ou visiter un terrain. Le prix du voyage rapide entre deux communes, rien dans la sienne.</summary>
        public static int ToBusiness(string from, string to, float hour)
        {
            from = Area.ParentId(from);
            return from == to ? 0 : Fast(UriGo(Online.Roads.Between(from, to).Count, hour, false, Online.Roads.Toll(from, to)));
        }

        /// <summary>Raison du prix, montrée au client ; vide aux heures normales.</summary>
        public static string Reason(float hour) => IsJam(hour) ? "Bouchons : +30 %" : IsNight(hour) ? "Nuit : +20 %" : "";

        /// <summary>Livraison d'un repas dans la commune : une base, puis la distance.</summary>
        public static int Delivery(float meters, float hour)
        {
            int price = 500 + (int)(meters * 10f);
            return Round(IsJam(hour) ? price * JamPercent / 100 : IsNight(hour) ? price * NightPercent / 100 : price);
        }

        /// <summary>Un livreur en retard perd un quart de sa course.</summary>
        public static int Late(int gain) => gain * 3 / 4;

        public static int Gain(int price) => Round(price * (100 - CommissionPercent) / 100);

        // ---------------------------------------------------------------- Sans téléphone

        public static string Name(Service service)
        {
            switch (service)
            {
                case Service.UriGo: return "UriGo";
                case Service.UriDeliver: return "UriDeliver";
                case Service.Gbaka: return "Gbaka";
                case Service.WoroWoro: return "Woro-woro";
                default: return "Taxi";
            }
        }

        const int WoroWoroPrice = 300;

        public static bool IsStreet(Service service) => service >= Service.Gbaka;

        /// <summary>En liquide seulement. Le woro-woro reste dans sa commune : un seul prix.</summary>
        public static int Street(Service service, int steps)
        {
            steps = Math.Max(1, steps);
            return service == Service.Gbaka ? 100 + 100 * steps : service == Service.WoroWoro ? WoroWoroPrice : 300 + 300 * steps;
        }

        /// <summary>Attente avant le départ, en secondes : le gbaka part quand il est plein.</summary>
        public static int Wait(Service service) => service == Service.Gbaka ? 15 : service == Service.WoroWoro ? 9 : 4;

        // ---------------------------------------------------------------- Conduire une ligne

        /// <summary>Arrêts sur le chemin d'une ligne.</summary>
        public static int Stops(Service service) => service == Service.Gbaka ? 3 : 2;

        /// <summary>Monde à un arrêt : au moins une personne, et le plus aux heures de bouchons.</summary>
        public static int MaxWaiting(Service service, float hour)
        {
            bool isGbaka = service == Service.Gbaka;
            return IsJam(hour) ? isGbaka ? 5 : 2 : isGbaka ? IsNight(hour) ? 2 : 3 : 1;
        }

        /// <summary>Recette d'une journée de jeu avec les clients du jeu, validée par le créateur. La location d'un gbaka ou d'un woro-woro se paie dessus.</summary>
        public static int GuestLimit(Service service) => service == Service.Gbaka ? 40000 : service == Service.WoroWoro ? 25000 : 15000;

        /// <summary>Trop secoués, les passagers paient moins.</summary>
        public static int Shaken(int price) => Round(price * 3 / 4);

        /// <summary>Serré dans un gbaka, on arrive en sueur, mais on a causé.</summary>
        internal static void Ride(Service service, Needs needs)
        {
            if (service == Service.Taxi) return;
            bool isGbaka = service == Service.Gbaka;
            needs[NeedType.Hygiene] -= isGbaka ? 6f : 3f;
            needs[NeedType.Fun] -= isGbaka ? 3f : 0f;
            needs[NeedType.Social] += isGbaka ? 4f : 3f;
        }

        static int Round(int price) => (price + 25) / 50 * 50;
    }
}
