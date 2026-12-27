using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Ce qui occupe un détenu dans la cour. Un travail raccourcit la peine, le reste entretient les besoins.
    /// </summary>
    public sealed class PrisonActivity
    {
        public string Id, Name, Icon, Result;
        public float Hunger, Energy, Hygiene, Fun, Social;

        /// <summary>Un travail retire une minute réelle de peine.</summary>
        public bool IsWork;

        public static readonly IReadOnlyList<PrisonActivity> All = new[]
        {
            new PrisonActivity { Id = "menuiserie", Name = "Menuiserie", Icon = "travail", IsWork = true, Energy = -8f, Result = "Un tabouret de plus." },
            new PrisonActivity { Id = "couture", Name = "Couture", Icon = "travail", IsWork = true, Energy = -5f, Result = "Une chemise cousue." },
            new PrisonActivity { Id = "potager", Name = "Potager", Icon = "plante", IsWork = true, Energy = -8f, Hunger = 6f, Result = "Les gombos sont arrosés." },
            new PrisonActivity { Id = "football", Name = "Football", Icon = "loisirs", Fun = 20f, Social = 8f, Energy = -12f, Hygiene = -10f, Result = "Bloc A 2, Bloc B 1." },
            new PrisonActivity { Id = "cantine", Name = "Cantine", Icon = "repas", Hunger = 30f, Result = "Du riz, encore du riz." },
            new PrisonActivity { Id = "douche", Name = "Douche", Icon = "douche", Hygiene = 35f, Result = "L'eau est froide, mais elle coule." },
            new PrisonActivity { Id = "lecture", Name = "Cours de lecture", Icon = "lecture", Fun = 10f, Social = 8f, Result = "Une leçon de plus." },
            new PrisonActivity { Id = "causerie", Name = "Causerie", Icon = "social", Social = 20f, Fun = 6f, Result = "Chacun a juré qu'il était innocent." },
        };

        public static PrisonActivity Find(string id)
        {
            foreach (PrisonActivity activity in All)
                if (activity.Id == id) return activity;
            return null;
        }

        /// <summary>Rang dans All plus un, pour les messages ; 0 = rien.</summary>
        public byte Number
        {
            get
            {
                for (int i = 0; i < All.Count; i++)
                    if (All[i] == this) return (byte)(i + 1);
                return 0;
            }
        }

        public static PrisonActivity At(byte number) => number > 0 && number <= All.Count ? All[number - 1] : null;
    }
}
