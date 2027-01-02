using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Le rythme d'une instru : quatre pistes de huit temps, un pad par bit. Il se pose au doigt, s'écoute, et compte dans la qualité.
    /// Aucune règle n'est cachée : un pied au début, un clap qui répond, des trous pour danser.
    /// </summary>
    public static class Groove
    {
        public const int Tracks = 4, Steps = 8;
        public const int Kick = 0, Clap = 1, Hat = 2, Bell = 3;

        public static readonly string[] Names = { "Pied", "Clap", "Charley", "Cloche" };
        public static readonly string[] Genres = { "Coupé-décalé", "Zouglou", "Rap ivoire", "Afro", "Reggae", "Gospel", "Zouk", "Électro" };

        /// <summary>Un temps toutes les tant de millisecondes, par genre.</summary>
        static readonly int[] Beats = { 205, 240, 330, 285, 390, 340, 320, 235 };

        static readonly string[] Patterns =
        {
            "x..x..x. ..x...x. xxxxxxxx x.xx.x.x",
            "x...x... ..x..xx. x.x.x.x. xx.x..x.",
            "x..x.... ....x... x.xxx.xx .......x",
            "x..x..x. ....x... x.x.x.x. .x..x..x",
            "....x... ....x... ..x...x. x......x",
            "x...x..x ..x...x. xxxxxxxx ....x...",
            "x..xx..x ..x..x.. x.x.x.x. ........",
            "x.x.x.x. ..x...x. .x.x.x.x x..x...."
        };

        public static int BeatOf(int style) => Beats[style < 0 || style >= Beats.Length ? 0 : style];

        /// <summary>Le rythme habituel d'un genre : on part de là.</summary>
        public static int Of(int style)
        {
            string pattern = Patterns[style < 0 || style >= Patterns.Length ? 0 : style].Replace(" ", "");
            int groove = 0;
            for (int i = 0; i < pattern.Length; i++)
                if (pattern[i] == 'x') groove |= 1 << i;
            return groove;
        }

        public static bool IsOn(int groove, int track, int step) => (groove >> track * Steps + step & 1) != 0;
        public static int Toggle(int groove, int track, int step) => groove ^ 1 << track * Steps + step;

        static int CountOf(int groove, int track)
        {
            int count = 0;
            for (int step = 0; step < Steps; step++)
                if (IsOn(groove, track, step)) count++;
            return count;
        }

        /// <summary>De 0 à 1. Recopier le modèle du genre donne un rythme correct ; le faire à sa manière, sans l'étouffer, fait mieux.</summary>
        public static float ScoreOf(int style, int groove)
        {
            float score = 0f;
            int kicks = CountOf(groove, Kick), claps = CountOf(groove, Clap), hats = CountOf(groove, Hat), all = kicks + claps + hats + CountOf(groove, Bell);
            if (IsOn(groove, Kick, 0) || style == 4 && kicks > 0) score += 0.2f;
            if (claps >= 1 && claps <= 3 && !IsOn(groove, Clap, 0)) score += 0.2f;
            if (kicks >= 1 && kicks <= 4) score += 0.15f;
            if (hats >= 2) score += 0.1f;
            if (all >= 7 && all <= 21) score += 0.15f;
            int model = Of(style), changed = 0;
            for (int i = 0; i < Tracks * Steps; i++)
                if ((groove >> i & 1) != (model >> i & 1)) changed++;
            score += changed == 0 ? 0f : changed <= 8 ? 0.2f : 0.1f;
            return Math.Min(1f, score);
        }

        public static string WordOf(float score) => score < 0.35f ? "Ça ne tient pas encore" : score < 0.6f ? "Ça commence à bouger" : score < 0.85f ? "Bon rythme" : "Ça va faire danser";
    }
}
