using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Caméra 3D : un doigt pour se déplacer, deux pour zoomer et tourner.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        const float MinDistance = 4.5f, MaxDistance = 30f;
        // Plus on s'approche, plus on descend à hauteur d'habitant.
        const float LowPitch = 24f, HighPitch = 52f;

        Camera view;
        Vector2 limits;
        float yaw, distance;

        public Vector3 Target { get; private set; }
        public Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        public void Initialize(int width, int height)
        {
            view = GetComponent<Camera>();
            view.fieldOfView = 38f;
            limits = new Vector2(width - 1, height - 1);
            LookAt(new Vector3(limits.x * 0.45f, 0f, limits.y * 0.42f), 28f, 17f);
        }

        public void LookAt(Vector3 target, float newYaw, float newDistance)
        {
            Target = target;
            yaw = newYaw;
            distance = newDistance;
            Apply();
        }

        /// <param name="canPan">Faux pendant qu'on déplace un meuble au doigt.</param>
        public void Tick(Gestures gestures, bool canPan)
        {
            if (canPan && gestures.Drag != Vector2.zero)
            {
                // Le sol suit le doigt : largeur visible à cette distance, rapportée aux pixels.
                float metersPerPixel = 2f * distance * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
                var move = new Vector3(-gestures.Drag.x, 0f, -gestures.Drag.y / Mathf.Sin(Pitch * Mathf.Deg2Rad));
                Target += Quaternion.Euler(0f, yaw, 0f) * move * metersPerPixel;
            }
            distance = Mathf.Clamp(distance / gestures.Pinch, MinDistance, MaxDistance);
            yaw += gestures.Twist;
            Target = new Vector3(Mathf.Clamp(Target.x, -1f, limits.x + 1f), 0f, Mathf.Clamp(Target.z, -3f, limits.y + 1f));
            Apply();
        }

        float Pitch => Mathf.Lerp(LowPitch, HighPitch, Mathf.InverseLerp(MinDistance, MaxDistance * 0.8f, distance));

        void Apply()
        {
            Quaternion rotation = Quaternion.Euler(Pitch, yaw, 0f);
            transform.SetPositionAndRotation(Target + Vector3.up * 0.9f - rotation * Vector3.forward * distance, rotation);
        }
    }
}
