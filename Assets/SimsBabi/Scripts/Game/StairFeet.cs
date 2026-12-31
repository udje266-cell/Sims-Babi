using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les deux pieds dans un escalier : chacun reste posé sur sa marche pendant que le corps avance, puis passe deux marches plus loin.
    /// Tout se déduit de l'endroit où l'on est, à la montée comme à la descente.
    /// </summary>
    public sealed class StairFeet
    {
        // En marches : le pied se pose un peu avant que le corps arrive au-dessus, et repart un peu après.
        const float Early = 0.1f, Planted = 1.2f, Swing = 2f - Planted;
        const float Clearance = 0.17f, HalfHips = 0.09f, Fade = 1f, ToeDown = 22f, Straighten = 0.55f;

        System.Func<int, Vector3> tread;
        int count;
        float step;
        Vector3 forward;
        Transform home;

        /// <param name="newStep">Où est le corps, compté en marches depuis le pied de l'escalier.</param>
        /// <param name="newTread">Le milieu du dessus d'une marche ; avant la première et après la dernière, les paliers.</param>
        /// <param name="newForward">Vers où il regarde.</param>
        public void Set(int newCount, System.Func<int, Vector3> newTread, float newStep, Vector3 newForward, Transform newHome)
        {
            count = newCount;
            tread = newTread;
            step = newStep;
            forward = newForward;
            home = newHome;
        }

        static float ShareOf(float step, int count) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Min(step, count - step) + Fade) / Fade));

        /// <summary>Le corps se tient au-dessus de la marche où il s'appuie, pas dans la pente : sans cela, il monterait accroupi.</summary>
        /// <param name="rise">Hauteur d'une marche.</param>
        public static float LiftOf(float step, int count, float rise) => ShareOf(step, count) * rise * Straighten;

        /// <returns>Part du geste : zéro sur les paliers, où il marche comme ailleurs.</returns>
        public float Of(bool isLeft, out Vector3 sole, out Quaternion heading, out float tilt)
        {
            float share = ShareOf(step, count);
            // Un pied sur les marches paires, l'autre sur les impaires.
            float along = step + Early;
            int on = 2 * Mathf.FloorToInt((along - (isLeft ? 1 : 0)) / 2f) + (isLeft ? 1 : 0);
            float since = along - on, pass = Mathf.Clamp01((since - Planted) / Swing);
            Vector3 from = tread(on), to = tread(on + 2);
            sole = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, pass)) + Vector3.up * (Mathf.Sin(pass * Mathf.PI) * Clearance);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            sole += right * (isLeft ? -HalfHips : HalfHips);
            if (home != null) sole = home.TransformPoint(sole);
            heading = (home != null ? home.rotation : Quaternion.identity) * Quaternion.LookRotation(forward);
            tilt = Mathf.Sin(pass * Mathf.PI) * ToeDown;
            return share;
        }
    }
}
