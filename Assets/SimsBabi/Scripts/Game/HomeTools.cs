using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Le rythme des gestes de la maison, partagé entre les bras (BodyGesture) et ce que l'on tient (CookTools).</summary>
    public static class HomeTools
    {
        const float BiteSeconds = 3.2f, SipSeconds = 5.5f, PourSeconds = 5f;

        /// <summary>De 0, la cuillère dans l'assiette, à 1, à la bouche.</summary>
        public static float Bite(float at) => Mathf.Clamp01(1.7f * Mathf.Sin(at / BiteSeconds * 2f * Mathf.PI) - 0.2f);

        /// <summary>De 0, la tasse devant soi, à 1, aux lèvres.</summary>
        public static float Sip(float at) => Mathf.Clamp01(2.6f * Mathf.Sin(at / SipSeconds * 2f * Mathf.PI) - 1.2f);

        /// <summary>De 0, l'arrosoir droit, à 1, penché : il verse presque tout le temps.</summary>
        public static float Pour(float at) => Mathf.Clamp01(2f * Mathf.Sin(at / PourSeconds * 2f * Mathf.PI) + 1.3f);
    }
}
