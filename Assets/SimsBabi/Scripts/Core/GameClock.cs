using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Horloge du jeu. Une journée dure quarante-huit minutes réelles (voir SharedTime), une semaine sept journées, et un mois quatre-vingt-seize, soit trois jours réels et des poussières :
    /// loyers, salaires et bénéfices sont mensuels, les dépenses courantes restent à leur prix réel.
    /// </summary>
    public sealed class GameClock
    {
        public const double MinutesPerDay = 24 * 60;
        public const int DaysPerWeek = 7, DaysPerMonth = 96;

        /// <summary>Le salaire et les recettes tombent quatre fois par mois : toutes les dix-neuf heures réelles.</summary>
        public const int DaysPerPayday = 24;

        /// <summary>Journées de jeu dans un vrai jour : pour ce qui laisse au joueur le temps de revenir.</summary>
        public const int DaysPerRealDay = 24 * 60 / SharedTime.RealMinutesPerDay;

        /// <summary>Un mois et une paie, dits en temps réel.</summary>
        public const string MonthLength = "3 jours réels", PaydayLength = "19 h";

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
        public int DayOfWeek => (Day - 1) % DaysPerWeek;

        /// <summary>Journées déjà passées dans ce mois, puis celles qui restent, celle-ci comprise.</summary>
        public int DayOfMonth => (Day - 1) % DaysPerMonth;
        public int DaysToMonthEnd => DaysPerMonth - DayOfMonth;
        public bool IsPayday => DayOfMonth % DaysPerPayday == 0;

        /// <summary>Une durée en journées de jeu, dite en temps réel : c'est celui que le joueur attend.</summary>
        public static string RealTime(int days)
        {
            int minutes = days * SharedTime.RealMinutesPerDay, hours = minutes / 60;
            if (hours == 0) return $"{minutes} min";
            if (hours < 24) return minutes % 60 == 0 ? $"{hours} h" : $"{hours} h {minutes % 60}";
            return hours % 24 == 0 || hours > 72 ? $"{hours / 24} j" : $"{hours / 24} j {hours % 24} h";
        }

        /// <summary>1 = janvier, 12 = décembre.</summary>
        public int Month => (Day - 1) / DaysPerMonth % 12 + 1;

        /// <summary>Le nom du mois de ce rang, le premier du jeu étant 0.</summary>
        public static string NameOfMonth(int month) => MonthNames[(month % 12 + 12) % 12];

        public bool IsWorkDay => DayOfWeek < Job.WorkDaysPerWeek;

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
