using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Les délestages. Ils ne dépendent que de la date et de la commune : tous les voisins sont dans le noir en même temps, sans rien s'envoyer.
    /// </summary>
    public static class PowerGrid
    {
        /// <summary>Chances sur cent d'une coupure dans la journée, selon Commune.PowerCuts.</summary>
        static readonly int[] DailyChance = { 0, 10, 22, 36 };

        // Le soir, quand tout le monde allume en même temps. La coupure finit toujours avant minuit.
        const int EarliestHour = 17, StartSpread = 210, Shortest = 75, LengthSpread = 120;

        public static bool IsCut(Commune commune, double minutes) => EndOfCut(commune, minutes) > 0;

        /// <summary>Quand le courant revient, si une coupure est en cours ; 0 sinon.</summary>
        public static double EndOfCut(Commune commune, double minutes)
        {
            int day = (int)Math.Floor(minutes / GameClock.MinutesPerDay);
            if (Roll(commune.Id, day, 1) % 100 >= DailyChance[commune.PowerCuts]) return 0;
            double start = day * (double)GameClock.MinutesPerDay + EarliestHour * 60 + Roll(commune.Id, day, 2) % StartSpread;
            double end = start + Shortest + Roll(commune.Id, day, 3) % LengthSpread;
            return minutes >= start && minutes < end ? end : 0;
        }

        // Calcul maison : GetHashCode change d'un appareil à l'autre.
        static int Roll(string communeId, int day, int salt)
        {
            long roll = day * 7919L + salt * 104729L;
            foreach (char letter in communeId) roll = (roll * 31 + (int)letter) % int.MaxValue;
            for (int i = 0; i < 3; i++) roll = roll * 48271 % int.MaxValue;
            return (int)roll;
        }
    }
}
