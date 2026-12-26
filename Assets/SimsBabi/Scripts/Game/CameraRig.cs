using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Caméra à la troisième personne : un doigt pour tourner autour du personnage, deux pour zoomer.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        const float MinDistance = 3f, MaxDistance = 18f;
        const float MinPitch = 12f, MaxPitch = 60f;
        const float DegreesPerScreen = 180f;

        float yaw = 12f, pitch = 22f, distance = 8.5f;
        Vector3 target;

        public Vector3 Target => target;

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
            target = Vector3.Lerp(target, newTarget, 1f - Mathf.Exp(-8f * Time.deltaTime));
            yaw += gestures.Drag.x / Screen.height * DegreesPerScreen + gestures.Twist;
            pitch = Mathf.Clamp(pitch - gestures.Drag.y / Screen.height * DegreesPerScreen * 0.5f, MinPitch, MaxPitch);
            distance = Mathf.Clamp(distance / gestures.Pinch, MinDistance, MaxDistance);
            Apply();
        }

        void Apply()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(target + Vector3.up * 1.2f - rotation * Vector3.forward * distance, rotation);
        }
    }
}
