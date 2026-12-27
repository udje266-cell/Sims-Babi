using System;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    /// <summary>
    /// Relie la taille en centimètres et le poids en kilos à la forme du corps.
    /// Chiffres mesurés sur le volume des corps d'UMA (Outils/Uma/mesure.py) ; le poids est juste à deux pour cent près.
    /// </summary>
    public static class BodyMeasures
    {
        public const int MinHeight = 145, MaxHeight = 205;

        /// <summary>Taille du modèle d'origine, en centimètres.</summary>
        public const float ModelHeight = 201.5f;

        /// <summary>Premier curseur du corps dans PlayerLook.Shape : ventre, muscles, épaules, hanches.</summary>
        const int FirstBodyShape = PlayerLook.ShapeCount - 4;
        const int Fatness = 4;
        const int Points = 9;

        // Poids du modèle d'origine, femme puis homme, tous les curseurs au milieu.
        static readonly float[] ModelWeights = { 105.6f, 117.2f };

        // Par sexe, puis ventre, muscles, épaules, hanches et corpulence : part du poids à neuf positions du curseur.
        static readonly float[][][] Shares =
        {
            new[]
            {
                new[] { 0.985f, 0.989f, 0.992f, 0.996f, 1f, 1.011f, 1.021f, 1.032f, 1.043f },
                new[] { 0.912f, 0.933f, 0.955f, 0.977f, 1f, 1.058f, 1.117f, 1.179f, 1.243f },
                new[] { 0.975f, 0.983f, 0.991f, 0.998f, 1f, 1.002f, 1.009f, 1.017f, 1.026f },
                new[] { 0.973f, 0.98f, 0.987f, 0.993f, 1f, 1.014f, 1.027f, 1.042f, 1.056f },
                new[] { 0.649f, 0.724f, 0.803f, 0.899f, 1f, 1.125f, 1.257f, 1.408f, 1.567f }
            },
            new[]
            {
                new[] { 0.986f, 0.989f, 0.993f, 0.996f, 1f, 1.01f, 1.02f, 1.031f, 1.041f },
                new[] { 0.915f, 0.936f, 0.957f, 0.978f, 1f, 1.055f, 1.113f, 1.171f, 1.232f },
                new[] { 0.967f, 0.978f, 0.989f, 0.997f, 1f, 1.003f, 1.011f, 1.022f, 1.034f },
                new[] { 0.978f, 0.983f, 0.989f, 0.994f, 1f, 1.012f, 1.023f, 1.035f, 1.047f },
                new[] { 0.669f, 0.74f, 0.815f, 0.905f, 1f, 1.117f, 1.24f, 1.38f, 1.527f }
            }
        };

        /// <summary>Corpulence, de 0 à 1, qui donne au corps le poids choisi.</summary>
        public static float FatnessOf(PlayerLook look)
        {
            float wanted = look.Weight / WeightAtMiddle(look);
            float[] shares = Shares[look.Sex % 2][Fatness];
            for (int i = 1; i < Points; i++)
                if (wanted <= shares[i]) return Math.Max(0f, (i - 1 + (wanted - shares[i - 1]) / (shares[i] - shares[i - 1])) / (Points - 1));
            return 1f;
        }

        public static int LightestFor(PlayerLook look) => (int)Math.Ceiling(WeightAtMiddle(look) * Shares[look.Sex % 2][Fatness][0]);
        public static int HeaviestFor(PlayerLook look) => (int)Math.Floor(WeightAtMiddle(look) * Shares[look.Sex % 2][Fatness][Points - 1]);

        /// <summary>Ramène la taille et le poids à ce que le corps sait montrer.</summary>
        public static void Clamp(PlayerLook look)
        {
            look.Height = (byte)Math.Max(MinHeight, Math.Min(MaxHeight, (int)look.Height));
            look.Weight = (byte)Math.Max(LightestFor(look), Math.Min(HeaviestFor(look), (int)look.Weight));
        }

        /// <summary>Poids pour cette taille et ces curseurs, avec une corpulence au milieu.</summary>
        static float WeightAtMiddle(PlayerLook look)
        {
            int sex = look.Sex % 2;
            float scale = look.Height / ModelHeight;
            float weight = ModelWeights[sex] * scale * scale * scale;
            for (int i = 0; i < Fatness; i++) weight *= At(Shares[sex][i], look.Shape[FirstBodyShape + i] / 255f);
            return weight;
        }

        static float At(float[] shares, float value)
        {
            float place = value * (Points - 1);
            int i = Math.Min((int)place, Points - 2);
            return shares[i] + (shares[i + 1] - shares[i]) * (place - i);
        }
    }
}
