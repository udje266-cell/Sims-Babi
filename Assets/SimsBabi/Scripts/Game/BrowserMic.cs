using System.Threading.Tasks;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;
#endif

namespace SimsBabi.Game
{
    /// <summary>Le micro du navigateur, tenu par la page elle-même (voir index.html) : l'autorisation se demande à part, et couper coupe vraiment. Ailleurs, rien à faire.</summary>
    public static class BrowserMic
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BabiMicAsk();
        [DllImport("__Internal")] static extern int BabiMicState();
        [DllImport("__Internal")] static extern void BabiMicOpen(int isOpen);

#if VOIX_VIVOX
        [DllImport("__Internal")] static extern void BabiVoiceMend();
        [DllImport("__Internal")] static extern int BabiVoiceHasMic();
        [DllImport("__Internal")] static extern void BabiVoiceDrop(int isLogin);

        /// <summary>Répare le kit de la voix, avant la première connexion (voir Liaison.jslib).</summary>
        public static void Mend() => BabiVoiceMend();

        /// <summary>Le kit tient un micro qui marche ; sinon, il le redemande.</summary>
        public static bool IsHeld => BabiVoiceHasMic() == 1;

        /// <summary>Le kit ne répond plus : on le sort du salon, ou on le déconnecte, sans l'attendre.</summary>
        public static void Drop(bool isLogin) => BabiVoiceDrop(isLogin ? 1 : 0);
#endif

        public static bool IsUsed => true;

        public static void Open(bool isOpen) => BabiMicOpen(isOpen ? 1 : 0);

        /// <summary>Vrai si le joueur a dit oui. Sans réponse au bout de ce temps, c'est non.</summary>
        public static async Task<bool> Ask(float seconds)
        {
            BabiMicAsk();
            for (float waited = 0f; BabiMicState() == 0 && waited < seconds; waited += 0.2f) await Awaitable.WaitForSecondsAsync(0.2f);
            return BabiMicState() == 1;
        }
#else
        public static bool IsUsed => false;
        public static bool IsHeld => true;
        public static void Mend() { }
        public static void Drop(bool isLogin) { }
        public static void Open(bool isOpen) { }
        public static Task<bool> Ask(float seconds) => Task.FromResult(true);
#endif
    }
}
