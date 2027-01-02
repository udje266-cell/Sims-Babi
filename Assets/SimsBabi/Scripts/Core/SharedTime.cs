using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Heure du jeu, la même pour tous et calculée depuis l'heure du serveur. Ni pause ni accéléré.
    /// Une journée de jeu dure quarante-huit minutes réelles, soit deux minutes par heure de jeu (demandé par le créateur le 2 janvier 2027 ; une heure avant).
    /// </summary>
    public static class SharedTime
    {
        /// <summary>Une journée de jeu, en minutes réelles.</summary>
        public const int RealMinutesPerDay = 48;
        public const double GameMinutesPerSecond = GameClock.MinutesPerDay / (RealMinutesPerDay * 60.0);

        /// <summary>Minutes de jeu dans une minute réelle.</summary>
        public const double GameMinutesPerMinute = 60.0 * GameMinutesPerSecond;
        const double FormerMinutesPerSecond = GameClock.MinutesPerDay / 3600.0;
        public static readonly DateTime Epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Jusque-là, une journée durait une heure. L'horloge repart du même point, un peu plus vite : personne ne saute de journée.</summary>
        public static DateTime Faster = new DateTime(2027, 1, 2, 22, 0, 0, DateTimeKind.Utc);

        public static double At(DateTime utc) => utc <= Faster ? (utc - Epoch).TotalSeconds * FormerMinutesPerSecond
            : (Faster - Epoch).TotalSeconds * FormerMinutesPerSecond + (utc - Faster).TotalSeconds * GameMinutesPerSecond;
    }
}
