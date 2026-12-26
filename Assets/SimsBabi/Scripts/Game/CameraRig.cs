using UnityEngine;
using UnityEngine.InputSystem;

namespace SimsBabi.Game
{
    /// <summary>Caméra : ZQSD ou flèches, molette pour zoomer, A/E ou clic molette pour tourner.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        const float Pitch = 52f;
        const float MinDistance = 8f;
        const float MaxDistance = 40f;

        Vector3 target;
        Vector2 limits;
        float yaw = 25f;
        float distance = 24f;

        public void Initialize(int width, int height)
        {
            limits = new Vector2(width - 1, height - 1);
            target = new Vector3(limits.x * 0.5f, 0f, limits.y * 0.5f);
            Apply();
        }

        /// <param name="allowZoom">Faux quand la souris survole l'interface.</param>
        public void Tick(bool allowZoom)
        {
            float delta = Time.unscaledDeltaTime;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                // Touches repérées par leur position : wKey est Z sur un clavier AZERTY, aKey est Q, qKey est A.
                float x = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                    keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
                float z = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                    keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
                Vector3 move = Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 0f, z);
                target += Vector3.ClampMagnitude(move, 1f) * (distance * 0.6f * delta);
                yaw += Axis(keyboard.qKey.isPressed, keyboard.eKey.isPressed) * 90f * delta;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (allowZoom && scroll != 0f) distance *= scroll > 0f ? 0.9f : 1.1f;
                if (mouse.middleButton.isPressed) yaw += mouse.delta.ReadValue().x * 0.25f;
            }

            distance = Mathf.Clamp(distance, MinDistance, MaxDistance);
            target.x = Mathf.Clamp(target.x, 0f, limits.x);
            target.z = Mathf.Clamp(target.z, 0f, limits.y);
            Apply();
        }

        static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

        void Apply()
        {
            Quaternion rotation = Quaternion.Euler(Pitch, yaw, 0f);
            transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        }
    }
}
