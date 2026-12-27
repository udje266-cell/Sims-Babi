using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Dans la rue, un doigt tourne autour du personnage. À la maison, un doigt déplace la vue et deux la tournent.
    /// Deux doigts zooment partout.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        const float MinDistance = 3f, MaxDistance = 18f;
        // En dessous de zéro, on lève les yeux vers les tours : la caméra reste au ras du sol.
        const float MinPitch = -25f, MaxPitch = 60f;
        const float LowestCamera = 0.5f;
        const float CarDistance = 5f, CarPitch = 17f, JumpMeters = 15f;
        const float DegreesPerScreen = 180f;
        const float HomeMinDistance = 4.5f, HomeMaxDistance = 27f;
        // Plus on s'approche, plus on descend à hauteur d'habitant.
        const float HomeMinPitch = 24f, HomeMaxPitch = 52f;

        float yaw = 12f, pitch = 22f, distance = 8.5f;
        Vector3 target;

        public Vector3 Target => target;
        public Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        public void LookAt(Vector3 newTarget, float newYaw, float newPitch, float newDistance)
        {
            target = newTarget;
            yaw = newYaw;
            pitch = newPitch;
            distance = newDistance;
            Apply();
        }

        public void Follow(Vector3 newTarget, Gestures gestures)
        {
            // Un autre étage : on y est d'un coup, sans traverser le vide entre les deux.
            target = (newTarget - target).magnitude > JumpMeters ? newTarget : Vector3.Lerp(target, newTarget, 1f - Mathf.Exp(-8f * Time.deltaTime));
            yaw += gestures.Drag.x / Screen.height * DegreesPerScreen + gestures.Twist;
            pitch = Mathf.Clamp(pitch - gestures.Drag.y / Screen.height * DegreesPerScreen * 0.5f, MinPitch, MaxPitch);
            distance = Mathf.Clamp(distance / gestures.Pinch, MinDistance, MaxDistance);
            Apply();
        }

        /// <summary>Derrière la voiture. Un doigt regarde ailleurs ; la caméra revient quand on le lève.</summary>
        /// <param name="halfLength">Moitié de la voiture : derrière un gbaka, on recule plus.</param>
        public void FollowCar(Vector3 newTarget, float heading, float speed, float halfLength, Gestures gestures)
        {
            // Plus vite, on recule un peu : la route se voit de plus loin.
            float wanted = CarDistance + halfLength * 1.05f + Mathf.Abs(speed) * 0.16f;
            // Une autre commune : on y est d'un coup, sans traverser le décor.
            target = (newTarget - target).magnitude > JumpMeters ? newTarget : Vector3.Lerp(target, newTarget, 1f - Mathf.Exp(-14f * Time.deltaTime));
            if (gestures.Dragging)
            {
                yaw += gestures.Drag.x / Screen.height * DegreesPerScreen;
                pitch = Mathf.Clamp(pitch - gestures.Drag.y / Screen.height * DegreesPerScreen * 0.5f, MinPitch, MaxPitch);
            }
            else if (!gestures.Held || !gestures.Started)
            {
                float ease = 1f - Mathf.Exp(-3.5f * Time.deltaTime);
                yaw = Mathf.LerpAngle(yaw, heading, ease);
                pitch = Mathf.Lerp(pitch, CarPitch, ease);
            }
            distance = Mathf.Lerp(distance, wanted, 1f - Mathf.Exp(-3f * Time.deltaTime));
            Apply();
        }

        /// <param name="limits">Coin opposé du terrain ; l'autre est à l'origine.</param>
        /// <param name="canPan">Faux pendant qu'on déplace un meuble au doigt.</param>
        public void Pan(Gestures gestures, Vector2 limits, bool canPan)
        {
            if (canPan)
            {
                // Le sol suit le doigt : largeur visible à cette distance, rapportée aux pixels.
                float metersPerPixel = 2f * distance * Mathf.Tan(GetComponent<Camera>().fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
                var move = new Vector3(-gestures.Drag.x, 0f, -gestures.Drag.y / Mathf.Sin(pitch * Mathf.Deg2Rad));
                target += Quaternion.Euler(0f, yaw, 0f) * move * metersPerPixel;
            }
            target = new Vector3(Mathf.Clamp(target.x, -1f, limits.x + 1f), 0f, Mathf.Clamp(target.z, -3f, limits.y + 1f));
            yaw += gestures.Twist;
            distance = Mathf.Clamp(distance / gestures.Pinch, HomeMinDistance, HomeMaxDistance);
            pitch = Mathf.Lerp(HomeMinPitch, HomeMaxPitch, Mathf.InverseLerp(HomeMinDistance, HomeMaxDistance * 0.8f, distance));
            Apply();
        }

        void Apply()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 position = target + Vector3.up * 1.2f - rotation * Vector3.forward * distance;
            position.y = Mathf.Max(position.y, LowestCamera);
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
