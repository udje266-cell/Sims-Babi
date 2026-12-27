using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Un geste ajouté par-dessus l'animation en cours : saluer, danser, rire, se fermer, ou un geste tendre. Les os tournent autour des axes du corps,
    /// après l'animation, et reviennent en place à la fin.
    /// </summary>
    public sealed class BodyGesture : MonoBehaviour
    {
        const float Ease = 0.3f;
        static readonly float[] Seconds = { 2.4f, 7f, 2.2f, 2.2f, 3.2f, 3f, 2f };

        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        Gesture gesture;
        float time;
        bool isHolding, isGesturing;
        float hold;

        /// <summary>Les bras repliés devant soi, tant qu'il porte un bébé.</summary>
        public bool IsHolding
        {
            set
            {
                if (isHolding == value) return;
                isHolding = value;
                enabled = true;
            }
        }

        public static BodyGesture Add(Transform body)
        {
            var added = body.gameObject.AddComponent<BodyGesture>();
            foreach (Transform bone in body.GetComponentsInChildren<Transform>(true)) added.bones[bone.name] = bone;
            added.enabled = false;
            return added;
        }

        public void Play(Gesture newGesture)
        {
            gesture = newGesture;
            time = 0f;
            isGesturing = true;
            enabled = true;
        }

        /// <summary>Après l'animation, qui remet chaque os à sa place à chaque image.</summary>
        void LateUpdate()
        {
            hold = Mathf.MoveTowards(hold, isHolding ? 1f : 0f, Time.deltaTime / Ease);
            if (hold > 0f) Cradle(Mathf.SmoothStep(0f, 1f, hold));
            else if (!isGesturing && !isHolding) enabled = false;
            if (!isGesturing) return;
            time += Time.deltaTime;
            float left = Seconds[(int)gesture] - time;
            if (left <= 0f)
            {
                isGesturing = false;
                return;
            }
            Pose(gesture, time, Mathf.SmoothStep(0f, 1f, Mathf.Min(time, left) / Ease));
        }

        /// <summary>Le bras gauche fait le berceau, la main droite soutient.</summary>
        void Cradle(float strength)
        {
            Turn("LeftArm", Vector3.right, -22f * strength);
            Turn("RightArm", Vector3.right, -22f * strength);
            Turn("LeftForeArm", Vector3.right, -72f * strength);
            Turn("RightForeArm", Vector3.right, -72f * strength);
            Turn("LeftForeArm", Vector3.up, 52f * strength);
            Turn("RightForeArm", Vector3.up, -52f * strength);
            Turn("Head", Vector3.right, 14f * strength);
        }

        void Pose(Gesture shown, float at, float strength)
        {
            switch (shown)
            {
                case Gesture.Wave:
                    // Le bras droit monte sur le côté, puis l'avant-bras se balance.
                    Turn("RightArm", Vector3.forward, 105f * strength);
                    Turn("RightForeArm", Vector3.forward, (55f + 26f * Mathf.Sin(at * 11f)) * strength);
                    Turn("Head", Vector3.forward, 5f * strength);
                    break;
                case Gesture.Dance:
                    // Les coudes pliés devant soi, les bras battent chacun leur tour.
                    float beat = at * 6.4f, sway = Mathf.Sin(beat);
                    Turn("Hips", Vector3.up, 12f * sway * strength);
                    Turn("Spine", Vector3.forward, 10f * sway * strength);
                    Turn("Head", Vector3.forward, -9f * sway * strength);
                    Turn("RightArm", Vector3.forward, (24f + 12f * sway) * strength);
                    Turn("LeftArm", Vector3.forward, (-24f + 12f * sway) * strength);
                    Turn("RightForeArm", Vector3.right, (-95f - 30f * sway) * strength);
                    Turn("LeftForeArm", Vector3.right, (-95f + 30f * sway) * strength);
                    break;
                case Gesture.Laugh:
                    float shake = Mathf.Sin(at * 17f);
                    Turn("Spine", Vector3.right, (-7f + 2.5f * shake) * strength);
                    Turn("Head", Vector3.right, (-13f + 3f * shake) * strength);
                    break;
                case Gesture.HoldHand:
                    // Face à face, chacun tend la main droite.
                    Turn("RightArm", Vector3.right, -38f * strength);
                    Turn("RightForeArm", Vector3.right, -34f * strength);
                    Turn("Head", Vector3.forward, 7f * strength);
                    break;
                case Gesture.Hug:
                    // Les deux bras se referment devant soi.
                    Turn("Spine", Vector3.right, 9f * strength);
                    Turn("RightArm", Vector3.right, -72f * strength);
                    Turn("LeftArm", Vector3.right, -72f * strength);
                    Turn("RightForeArm", Vector3.up, -38f * strength);
                    Turn("LeftForeArm", Vector3.up, 38f * strength);
                    Turn("Head", Vector3.forward, 10f * strength);
                    break;
                case Gesture.CheekKiss:
                    // Le buste se penche, la tête passe sur le côté.
                    Turn("Spine", Vector3.right, 14f * strength);
                    Turn("Head", Vector3.up, 16f * strength);
                    Turn("Head", Vector3.forward, 8f * strength);
                    break;
                default:
                    // Il baisse la tête et fait non.
                    Turn("Spine", Vector3.right, 5f * strength);
                    Turn("Head", Vector3.right, 10f * strength);
                    Turn("Head", Vector3.up, 21f * Mathf.Sin(at * 8f) * strength);
                    break;
            }
        }

        /// <param name="axis">Axe du corps : X vers sa droite, Y vers le haut, Z devant lui.</param>
        void Turn(string bone, Vector3 axis, float degrees)
        {
            if (!bones.TryGetValue(bone, out Transform target)) return;
            target.rotation = Quaternion.AngleAxis(degrees, transform.rotation * axis) * target.rotation;
        }
    }
}
