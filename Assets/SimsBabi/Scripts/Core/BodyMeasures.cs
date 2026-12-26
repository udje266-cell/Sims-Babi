using System;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    /// <summary>
    /// Relie la taille en centimètres et le poids en kilos à la forme du corps.
    /// Chiffres mesurés sur le volume des corps d'UMA (Outils/Uma/mesure.py) ; le poids est juste à quatre pour cent près.
    /// </summary>
    public static class BodyMeasures
    {
        public const int MinHeight = 145, MaxHeight = 205;

        /// <summary>Taille du modèle d'origine, en centimètres.</summary>
        public const float ModelHeight = 198.8f;

        /// <summary>Premier curseur du corps dans PlayerLook.Shape : ventre, muscles, épaules, hanches.</summary>
        const int FirstBodyShape = PlayerLook.ShapeCount - 4;
        const int Fatness = 4;
        const int Points = 9;

        // Poids du modèle d'origine, femme puis homme, tous les curseurs au milieu.
        static readonly float[] ModelWeights = { 81.9f, 92.6f };

        // Par sexe, puis ventre, muscles, épaules, hanches et corpulence : part du poids à neuf positions du curseur.
        static readonly float[][][] Shares =
        {
            new[]
            {
                new[] { 0.911f, 0.924f, 0.954f, 0.985f, 1f, 1.01f, 1.05f, 1.08f, 1.1f },
                new[] { 0.732f, 0.786f, 0.854f, 0.929f, 1f, 1.07f, 1.15f, 1.23f, 1.31f },
                new[] { 0.959f, 0.966f, 0.979f, 0.994f, 1f, 1.01f, 1.02f, 1.04f, 1.04f },
                new[] { 0.963f, 0.972f, 0.981f, 0.991f, 1f, 1.01f, 1.02f, 1.03f, 1.04f },
                new[] { 0.734f, 0.791f, 0.852f, 0.92f, 1f, 1.16f, 1.34f, 1.56f, 1.8f }
            },
            new[]
            {
                new[] { 0.908f, 0.921f, 0.952f, 0.985f, 1f, 1.02f, 1.05f, 1.09f, 1.1f },
                new[] { 0.748f, 0.798f, 0.862f, 0.933f, 1f, 1.07f, 1.15f, 1.23f, 1.3f },
                new[] { 0.946f, 0.955f, 0.973f, 0.991f, 1f, 1.01f, 1.03f, 1.05f, 1.06f },
                new[] { 0.98f, 0.985f, 0.99f, 0.995f, 1f, 1f, 1.01f, 1.02f, 1.02f },
                new[] { 0.736f, 0.794f, 0.854f, 0.922f, 1f, 1.16f, 1.35f, 1.58f, 1.82f }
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
