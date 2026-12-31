using System;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Un trajet daté. Le serveur l'envoie une seule fois ; chaque téléphone en déduit la position à tout instant,
    /// ce qui coûte très peu de données et reste fluide même si le réseau coupe en chemin.
    /// </summary>
    public sealed class Walk
    {
        public const float MetersPerSecond = 1.6f;

        /// <summary>L'allure de celui qui court, et l'énergie sous laquelle il ne peut plus.</summary>
        public const float RunSpeed = 3.2f, TiredEnergy = 10f;

        /// <summary>Au joystick, le trajet envoyé couvre ce temps : assez pour attendre le geste suivant.</summary>
        public const float StrollSeconds = 1.3f;

        public readonly MapPoint[] Points;

        /// <summary>Départ, en millisecondes de l'heure du serveur.</summary>
        public readonly long StartedAt;

        /// <summary>Allure en mètres par seconde.</summary>
        public readonly float Speed;

        /// <summary>Part de cette allure sur le dernier pas : on monte un escalier moins vite que l'on ne marche.</summary>
        public float LastPace { get; set; } = 1f;

        public Walk(MapPoint[] points, long startedAt, float speed = MetersPerSecond)
        {
            Speed = speed;
            Points = points;
            StartedAt = startedAt;
        }

        public static Walk Standing(MapPoint point, long now) => new Walk(new[] { point }, now);

        public MapPoint End => Points[Points.Length - 1];

        /// <param name="direction">Sens de la marche, ou du dernier pas si l'on est arrivé ; (0,0) si l'on n'a pas marché.</param>
        /// <returns>Vrai tant que l'on marche.</returns>
        public bool At(long now, out MapPoint position, out MapPoint direction)
        {
            float left = Math.Max(0L, now - StartedAt) / 1000f * Speed;
            direction = new MapPoint(0f, 0f);
            for (int i = 1; i < Points.Length; i++)
            {
                MapPoint a = Points[i - 1], b = Points[i];
                float length = StreetMap.Distance(a, b);
                if (length < 0.001f) continue;
                direction = new MapPoint((b.X - a.X) / length, (b.Y - a.Y) / length);
                if (i == Points.Length - 1) left *= LastPace;
                if (left < length)
                {
                    position = new MapPoint(a.X + direction.X * left, a.Y + direction.Y * left);
                    return true;
                }
                left -= length;
            }
            position = End;
            return false;
        }

        /// <summary>Part déjà faite du dernier pas, de 0 à 1, et la longueur de ce pas : c'est celui qui change d'étage.</summary>
        public float LastStep(long now, out float length)
        {
            float left = Math.Max(0L, now - StartedAt) / 1000f * Speed;
            for (int i = 1; i < Points.Length - 1; i++) left -= StreetMap.Distance(Points[i - 1], Points[i]);
            length = Points.Length < 2 ? 0f : StreetMap.Distance(Points[Points.Length - 2], End);
            return left < 0f ? 0f : length < 0.001f ? 1f : Math.Min(1f, left * LastPace / length);
        }

        /// <summary>L'heure où l'on arrive au bout.</summary>
        public long EndsAt
        {
            get
            {
                float seconds = 0f;
                for (int i = 1; i < Points.Length; i++) seconds += StreetMap.Distance(Points[i - 1], Points[i]) / (Speed * (i == Points.Length - 1 ? LastPace : 1f));
                return StartedAt + (long)(seconds * 1000f);
            }
        }
    }
}
