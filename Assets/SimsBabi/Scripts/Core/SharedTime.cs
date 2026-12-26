using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Heure du jeu, la même pour tous et calculée depuis l'heure du serveur. Ni pause ni accéléré.
    /// Une journée de jeu dure une heure réelle : une nuit de sommeil du joueur vaut à peu près un mois de jeu.
    /// </summary>
    public static class SharedTime
    {
        public const double GameMinutesPerSecond = GameClock.MinutesPerDay / 3600.0;
        public static readonly DateTime Epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static double At(DateTime utc) => (utc - Epoch).TotalSeconds * GameMinutesPerSecond;
    }
}
