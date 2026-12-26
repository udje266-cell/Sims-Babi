using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Horloge du jeu. Un mois de jeu dure une semaine, du lundi au dimanche :
    /// loyers et salaires sont mensuels, les dépenses courantes restent à leur prix réel.
    /// </summary>
    public sealed class GameClock
    {
        public const double MinutesPerDay = 24 * 60;
        public const int DaysPerMonth = 7;

        static readonly string[] DayNames = { "Lun", "Mar", "Mer", "Jeu", "Ven", "Sam", "Dim" };
        static readonly string[] MonthNames =
        {
            "Janvier", "Février", "Mars", "Avril", "Mai", "Juin",
            "Juillet", "Août", "Septembre", "Octobre", "Novembre", "Décembre"
        };

        public double TotalMinutes { get; private set; }

        public GameClock(double totalMinutes = 9 * 60)
        {
            TotalMinutes = totalMinutes;
        }

        public int Day => (int)(TotalMinutes / MinutesPerDay) + 1;

        /// <summary>0 = lundi, 6 = dimanche.</summary>
        public int DayOfWeek => (Day - 1) % DaysPerMonth;

        /// <summary>1 = janvier, 12 = décembre.</summary>
        public int Month => (Day - 1) / DaysPerMonth % 12 + 1;

        public bool IsWorkDay => DayOfWeek < Job.WorkDaysPerMonth;

        /// <summary>Heure décimale, de 0 à 24 (ex. 13,5 = 13h30).</summary>
        public float HourOfDay => (float)(TotalMinutes % MinutesPerDay / 60.0);

        public bool IsNight => HourOfDay >= 21.5f || HourOfDay < 5.5f;

        /// <summary>Grande saison des pluies de mai à juillet, petite en octobre et novembre.</summary>
        public bool IsRainySeason => (Month >= 5 && Month <= 7) || Month == 10 || Month == 11;

        public void Advance(double minutes)
        {
            if (minutes < 0) throw new ArgumentOutOfRangeException(nameof(minutes));
            TotalMinutes += minutes;
        }

        public string DayLabel => $"{DayNames[DayOfWeek]}.";

        public string DateLabel => $"{DayNames[DayOfWeek]} · {MonthNames[Month - 1]}";

        public string TimeLabel
        {
            get
            {
                int minuteOfDay = (int)(TotalMinutes % MinutesPerDay);
                return $"{minuteOfDay / 60:00}:{minuteOfDay % 60:00}";
            }
        }

        public override string ToString() => $"{DateLabel} {TimeLabel}";
    }
}
