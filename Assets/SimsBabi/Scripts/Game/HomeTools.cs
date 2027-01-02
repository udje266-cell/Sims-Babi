using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Le rythme des gestes de la maison, partagé entre les bras (BodyGesture) et ce que l'on tient (CookTools).</summary>
    public static class HomeTools
    {
        const float BiteSeconds = 3.2f, SipSeconds = 5.5f, PourSeconds = 5f, ScoopSeconds = 1.5f, RinseSeconds = 4.6f;

        /// <summary>De 0, la cuillère dans l'assiette, à 1, à la bouche.</summary>
        public static float Bite(float at) => Mathf.Clamp01(1.7f * Mathf.Sin(at / BiteSeconds * 2f * Mathf.PI) - 0.2f);

        /// <summary>De 0, la tasse devant soi, à 1, aux lèvres.</summary>
        public static float Sip(float at) => Mathf.Clamp01(2.6f * Mathf.Sin(at / SipSeconds * 2f * Mathf.PI) - 1.2f);

        /// <summary>De 0, la cuillère dans la marmite, à 1, au-dessus de l'assiette.</summary>
        public static float Scoop(float at) => Mathf.SmoothStep(0f, 1f, 0.5f + 0.9f * Mathf.Sin(at / ScoopSeconds * 2f * Mathf.PI));

        /// <summary>De 0, l'assiette que l'on frotte devant soi, à 1, plongée dans l'eau.</summary>
        public static float Rinse(float at) => Mathf.SmoothStep(0f, 1f, 2.4f * Mathf.Sin(at / RinseSeconds * 2f * Mathf.PI) - 1.2f);

        /// <summary>De 0, l'arrosoir droit, à 1, penché : il verse presque tout le temps.</summary>
        public static float Pour(float at) => Mathf.Clamp01(2f * Mathf.Sin(at / PourSeconds * 2f * Mathf.PI) + 1.3f);
    }
}
