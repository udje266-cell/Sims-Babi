using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Une discussion à deux : chacun parle à son tour, avec les mains et une voix sans mots ; l'autre écoute.</summary>
    public static class Chat
    {
        /// <summary>Fin de chaque prise de parole, en millisecondes : une longue histoire, un « ah bon ? », une réponse… puis on recommence. Toujours un nombre pair.</summary>
        static readonly int[] Ends = { 4300, 5700, 9900, 12600, 14100, 18300, 21200, 22300, 25600, 29400 };
        const int LaughEvery = 5;

        static long Turn(long now)
        {
            long round = now / Ends[Ends.Length - 1];
            int inside = (int)(now % Ends[Ends.Length - 1]), turn = 0;
            while (inside >= Ends[turn]) turn++;
            return round * Ends.Length + turn;
        }

        /// <param name="isFirst">L'un des deux est le premier, l'autre non : ils ne parlent pas en même temps.</param>
        public static bool IsMyTurn(long now, bool isFirst) => Turn(now) % 2 == 0 == isFirst;

        /// <summary>Anime celui qui parle ou écoute, et fait entendre sa voix.</summary>
        /// <param name="volume">De 0, trop loin, à 1.</param>
        /// <param name="isSeated">Assis, il garde les jambes où elles sont.</param>
        public static void Tick(ClipPlayer player, PlayerLook look, bool isSpeaking, float volume, bool isSeated = false)
        {
            player.Play(isSpeaking ? isSeated ? "SitTalk" : "Talk" : isSeated ? "SitIdle" : "Idle");
            player.Do(isSpeaking ? Habit.None : Habit.Listen);
            if (isSpeaking && volume > 0f) Sounds.Murmur(look, volume);
        }

        /// <summary>Vrai une seule fois, au début d'un tour sur cinq : on rit.</summary>
        public static bool Laughs(long now, ref long lastTurn)
        {
            long turn = Turn(now);
            bool isNew = turn != lastTurn;
            bool wasTalking = lastTurn == turn - 1;
            lastTurn = turn;
            return isNew && wasTalking && turn % LaughEvery == 0;
        }

        /// <summary>De 1, tout près, à 0.</summary>
        public static float Loudness(float meters) => Mathf.Clamp01(1.25f - meters / 11f);
    }
}
