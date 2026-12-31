using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum Education { Bac, Bts, Licence, Master, Doctorat }

    /// <summary>
    /// Diplôme préparé à l'université. Chacun coûte bien plus cher que le précédent, et augmente le salaire
    /// de n'importe quel métier.
    /// </summary>
    public sealed class Degree
    {
        public Education Level;
        public string Name;

        /// <summary>Payé en une fois, à l'inscription.</summary>
        public int Price;

        /// <summary>Cours à suivre avant le diplôme.</summary>
        public int Lessons;

        /// <summary>Hausse de salaire par rapport au bac, en pour cent.</summary>
        public int Bonus;

        // Un rang par niveau, dans l'ordre d'Education.
        public static readonly IReadOnlyList<Degree> All = new[]
        {
            new Degree { Level = Education.Bac, Name = "Bac" },
            new Degree { Level = Education.Bts, Name = "BTS", Price = 300000, Lessons = 3, Bonus = 20 },
            new Degree { Level = Education.Licence, Name = "Licence", Price = 750000, Lessons = 5, Bonus = 35 },
            new Degree { Level = Education.Master, Name = "Master", Price = 1500000, Lessons = 7, Bonus = 60 },
            new Degree { Level = Education.Doctorat, Name = "Doctorat", Price = 2500000, Lessons = 10, Bonus = 100 },
        };

        public static Degree Of(Education level) => All[(int)level];

        /// <summary>Le diplôme suivant, ou null après le doctorat.</summary>
        public static Degree After(Education level) => level == Education.Doctorat ? null : All[(int)level + 1];
    }

    /// <summary>Filière de l'université. Chaque diplôme y ouvre un métier ; en changer oblige à reprendre au BTS.</summary>
    public sealed class StudyField
    {
        public string Name, Description;
        /// <summary>Image dans Resources/Objets.</summary>
        public string Picture;

        public static readonly StudyField
            Finance = new StudyField { Name = "Finance", Picture = "pieces", Description = "Compter et placer l'argent des autres." },
            Health = new StudyField { Name = "Santé", Picture = "sante", Description = "Soigner, du dispensaire à l'hôpital." },
            Computing = new StudyField { Name = "Informatique", Picture = "desk", Description = "Réparer, coder, puis inventer." },
            Law = new StudyField { Name = "Droit", Picture = "droit", Description = "Les contrats, les procès et la justice." },
            Teaching = new StudyField { Name = "Enseignement", Picture = "cours", Description = "Transmettre, de l'école à l'université." },
            Networks = new StudyField { Name = "Réseaux et cybersécurité", Picture = "pro_desk", Description = "Relier les machines, puis les protéger." },
            Digital = new StudyField { Name = "Création numérique", Picture = "gamer_laptop", Description = "Sites, applications et jeux vidéo." };

        /// <summary>L'ordre sert de numéro dans les sauvegardes et les messages : une nouvelle filière va à la fin.</summary>
        public static readonly IReadOnlyList<StudyField> All = new[] { Finance, Health, Computing, Law, Teaching, Networks, Digital };

        public int Index
        {
            get
            {
                for (int i = 0; i < All.Count; i++)
                    if (All[i] == this) return i;
                return -1;
            }
        }
    }
}
