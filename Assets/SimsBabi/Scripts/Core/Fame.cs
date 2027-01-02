using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Ce qui a fait bouger la notoriété, du plus ancien au plus récent.</summary>
    [Serializable]
    public sealed class FameNote
    {
        /// <summary>Heure commune du jeu, en minutes.</summary>
        public double at;
        public string text = "";
        public float change;
    }

    /// <summary>
    /// La notoriété, de 0 à 5 étoiles, et l'image, de mauvaise à bonne (validées le 2 janvier 2027).
    /// On peut être très connu et mal aimé. Sans rien sortir pendant deux semaines de jeu, on perd un peu chaque jour ; une vraie star ne retombe jamais à zéro.
    /// </summary>
    public sealed class Fame
    {
        public const float Most = 100f, MostImage = 100f;
        const int QuietDays = 2 * GameClock.DaysPerWeek, NotesKept = 8;
        const float LostPerDay = 0.25f, StarFloor = 18f, ArrestPoints = 1f, ArrestImage = 20f;

        /// <summary>Points qu'il faut pour chaque étoile.</summary>
        static readonly float[] Steps = { 5f, StarFloor, 38f, 62f, 88f };
        static readonly string[] Titles = { "Inconnu", "Connu du quartier", "Connu de la commune", "Vedette d'Abidjan", "Star nationale", "Star d'Afrique" };

        readonly World world;
        float points, image, best;
        double lastOut = -1;
        readonly List<FameNote> notes = new List<FameNote>();

        internal Fame(World world) => this.world = world;

        public float Points => points;
        public float Image => image;
        public int Stars => StarsOf(points);
        public IReadOnlyList<FameNote> Notes => notes;

        public static int StarsOf(float points)
        {
            int stars = 0;
            while (stars < Steps.Length && points >= Steps[stars]) stars++;
            return stars;
        }

        public static string TitleOf(int stars) => Titles[Math.Max(0, Math.Min(Titles.Length - 1, stars))];

        public static string ImageOf(float image) => image < -35f ? "Mal aimé" : image < -8f ? "Discuté" : image <= 8f ? "Neutre" : image <= 45f ? "Apprécié" : "Adoré";

        /// <summary>Ceux qui suivent : une centaine au quartier, des centaines de milliers pour une star d'Afrique.</summary>
        public static int FansOf(float points) => points <= 0f ? 0 : (int)(40 * Math.Pow(points, 2.1));

        /// <summary>Chemin vers l'étoile suivante, de 0 à 1.</summary>
        public static float ProgressOf(float points)
        {
            int stars = StarsOf(points);
            if (stars == Steps.Length) return 1f;
            float from = stars == 0 ? 0f : Steps[stars - 1];
            return (points - from) / (Steps[stars] - from);
        }

        /// <summary>Un phénomène : au moins une étoile de plus.</summary>
        internal float ToNextStar => Stars == Steps.Length ? Most - points : Steps[Stars] - points + 1f;

        /// <summary>Il a sorti quelque chose : le silence repart de zéro.</summary>
        internal void OnRelease() => lastOut = world.Clock.TotalMinutes;

        internal int Changes { get; private set; }

        internal void Change(float gain, float liking, string why)
        {
            Changes++;
            int before = Stars;
            float old = points;
            points = Math.Max(Floor, Math.Min(Most, points + gain));
            best = Math.Max(best, points);
            image = Math.Max(-MostImage, Math.Min(MostImage, image + liking));
            notes.Add(new FameNote { at = world.Clock.TotalMinutes, text = why, change = points - old });
            if (notes.Count > NotesKept) notes.RemoveAt(0);
            if (Stars > before) world.Notify($"Ta notoriété monte à {Stars} étoile{(Stars > 1 ? "s" : "")} : {TitleOf(Stars)} !");
            else if (Stars < before) world.Notify($"Ta notoriété baisse : {TitleOf(Stars)}.");
        }

        /// <summary>Quatre étoiles une fois : on se souviendra toujours un peu de lui.</summary>
        float Floor => StarsOf(best) >= 4 ? StarFloor : 0f;

        internal bool NewDay()
        {
            if (points <= Floor || lastOut < 0 || world.Clock.TotalMinutes - lastOut < QuietDays * GameClock.MinutesPerDay) return false;
            int before = Stars;
            points = Math.Max(Floor, points - LostPerDay);
            if (Stars < before) world.Notify($"On parle moins de toi : {TitleOf(Stars)}. Sors quelque chose de nouveau.");
            return true;
        }

        /// <summary>Une arrestation se sait, dès que l'on est un peu connu.</summary>
        internal bool OnArrest()
        {
            if (Stars == 0) return false;
            Change(-ArrestPoints, -ArrestImage, "Ton arrestation fait parler");
            return true;
        }

        internal void SaveTo(ArtsState data)
        {
            data.fame = points;
            data.image = image;
            data.best = best;
            data.lastOut = lastOut;
            data.notes = new List<FameNote>(notes);
        }

        internal void LoadFrom(ArtsState data)
        {
            points = data.fame;
            image = data.image;
            best = data.best;
            lastOut = data.lastOut;
            notes.Clear();
            if (data.notes != null) notes.AddRange(data.notes);
        }
    }
}
