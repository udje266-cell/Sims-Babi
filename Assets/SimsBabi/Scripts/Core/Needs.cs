using System;

namespace SimsBabi.Core
{
    public enum NeedType { Hunger, Energy, Hygiene, Bladder, Fun, Social }

    /// <summary>Besoins d'un habitant : 0 = critique, 100 = comblé.</summary>
    public sealed class Needs
    {
        public const float Max = 100f;
        public const int Count = 6;

        // Points perdus par heure de jeu, dans l'ordre de NeedType.
        static readonly float[] DecayPerHour = { 5f, 4.5f, 4f, 8f, 5f, 3.5f };

        readonly float[] values = new float[Count];

        public Needs(float initial = 75f)
        {
            for (int i = 0; i < Count; i++) values[i] = Clamp(initial);
        }

        public float this[NeedType need]
        {
            get => values[(int)need];
            set => values[(int)need] = Clamp(value);
        }

        public void Decay(float hours)
        {
            for (int i = 0; i < Count; i++) values[i] = Clamp(values[i] - DecayPerHour[i] * hours);
        }

        public NeedType Lowest
        {
            get
            {
                int lowest = 0;
                for (int i = 1; i < Count; i++)
                    if (values[i] < values[lowest]) lowest = i;
                return (NeedType)lowest;
            }
        }

        /// <summary>Humeur de 0 à 100 : la moyenne, tirée vers le bas par le pire besoin.</summary>
        public float Mood
        {
            get
            {
                float sum = 0f;
                foreach (float v in values) sum += v;
                return 0.7f * sum / Count + 0.3f * this[Lowest];
            }
        }

        public static string Label(NeedType need)
        {
            switch (need)
            {
                case NeedType.Hunger: return "Faim";
                case NeedType.Energy: return "Énergie";
                case NeedType.Hygiene: return "Hygiène";
                case NeedType.Bladder: return "Vessie";
                case NeedType.Fun: return "Loisirs";
                case NeedType.Social: return "Social";
                default: throw new ArgumentOutOfRangeException(nameof(need));
            }
        }

        static float Clamp(float v) => v < 0f ? 0f : v > Max ? Max : v;
    }
}
