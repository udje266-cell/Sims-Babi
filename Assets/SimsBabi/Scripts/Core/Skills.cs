using System;

namespace SimsBabi.Core
{
    public enum Skill : byte { Cooking, Fishing, Repair, Gardening, Writing, Painting, Singing, Producing, Directing, Acting, Comedy, Presence, Football, Gaming, Dancing, Photo }

    /// <summary>Compétences du personnage, de 0 à 10. Elles montent en pratiquant, plus vite quand on réussit.</summary>
    public sealed class Skills
    {
        public const int Count = 16, MaxLevel = 10;
        static readonly string[] Names = { "Cuisine", "Pêche", "Réparation", "Jardinage", "Écriture", "Peinture", "Chant et rap", "Production musicale", "Réalisation", "Jeu d'acteur", "Humour", "Présence", "Football", "Jeux vidéo", "Danse", "Photographie" };

        readonly World world;
        readonly int[] points = new int[Count];

        internal Skills(World world) => this.world = world;

        public static string NameOf(Skill skill) => Names[(int)skill];

        /// <summary>Points à réunir pour un niveau : 100, 300, 600, 1 000…</summary>
        public static int PointsFor(int level) => 50 * level * (level + 1);

        public int Level(Skill skill)
        {
            int level = 0;
            while (level < MaxLevel && points[(int)skill] >= PointsFor(level + 1)) level++;
            return level;
        }

        /// <summary>Chemin parcouru vers le niveau suivant, de 0 à 1.</summary>
        public float Progress(Skill skill)
        {
            int level = Level(skill);
            return level == MaxLevel ? 1f : (points[(int)skill] - PointsFor(level)) / (float)(PointsFor(level + 1) - PointsFor(level));
        }

        internal void Gain(Skill skill, int amount)
        {
            int before = Level(skill);
            amount = (int)Math.Round(amount * world.Feelings.LearningOf(skill));
            points[(int)skill] = Math.Min(points[(int)skill] + amount, PointsFor(MaxLevel));
            if (Level(skill) > before) world.Notify($"{NameOf(skill)} : niveau {Level(skill)} !");
        }

        internal void SaveTo(SaveData data) => data.skills = (int[])points.Clone();

        internal void LoadFrom(SaveData data)
        {
            for (int i = 0; i < Count; i++) points[i] = data.skills != null && i < data.skills.Length ? data.skills[i] : 0;
        }
    }
}
