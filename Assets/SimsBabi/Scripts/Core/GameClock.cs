using System;

namespace SimsBabi.Core
{
    /// <summary>Horloge du jeu, en minutes de jeu depuis le jour 1 à minuit.</summary>
    public sealed class GameClock
    {
        public const double MinutesPerDay = 24 * 60;

        public double TotalMinutes { get; private set; }

        public GameClock(int startHour = 8)
        {
            TotalMinutes = startHour * 60;
        }

        public int Day => (int)(TotalMinutes / MinutesPerDay) + 1;

        /// <summary>Heure décimale, de 0 à 24 (ex. 13,5 = 13h30).</summary>
        public float HourOfDay => (float)(TotalMinutes % MinutesPerDay / 60.0);

        public bool IsNight => HourOfDay >= 22f || HourOfDay < 6f;

        public void Advance(double minutes)
        {
            if (minutes < 0) throw new ArgumentOutOfRangeException(nameof(minutes));
            TotalMinutes += minutes;
        }

        public override string ToString()
        {
            int minuteOfDay = (int)(TotalMinutes % MinutesPerDay);
            return $"Jour {Day}  {minuteOfDay / 60:00}:{minuteOfDay % 60:00}";
        }
    }
}
