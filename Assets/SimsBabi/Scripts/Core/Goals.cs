using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Objectifs successifs, pour guider les premiers mois.</summary>
    public sealed class Goal
    {
        public string Text;
        public Func<World, bool> IsDone;

        public static readonly IReadOnlyList<Goal> All = new[]
        {
            new Goal { Text = "Trouver un travail", IsDone = w => w.Job != null },
            new Goal { Text = "Faire des provisions au marché", IsDone = w => w.Provisions >= 8 },
            new Goal { Text = "Payer un premier mois de loyer", IsDone = w => w.MonthsPaid >= 1 },
            new Goal { Text = "Acheter un ventilateur", IsDone = w => w.Owns("fan") },
            new Goal { Text = "Installer une télé", IsDone = w => w.Owns("tv") },
            new Goal { Text = "Devenir ami avec un voisin", IsDone = w => w.Friendship >= 60 },
            new Goal { Text = "Avoir 500 000 F de côté", IsDone = w => w.Money >= 500000 },
            new Goal { Text = "Emménager dans un 3 pièces", IsDone = w => w.HasHome && w.Housing >= HousingType.ThreeRooms },
            new Goal { Text = "Habiter une villa", IsDone = w => w.HasHome && w.Housing == HousingType.Villa },
        };
    }
}
