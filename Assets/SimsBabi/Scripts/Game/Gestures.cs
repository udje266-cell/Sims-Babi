using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SimsBabi.Game
{
    /// <summary>
    /// Traduit doigts ou souris en gestes : toucher, glisser, pincer, tourner.
    /// Un geste commencé sur l'interface est ignoré jusqu'à ce que tous les doigts soient levés.
    /// </summary>
    public sealed class Gestures
    {
        const float TapMaxInches = 0.12f;

        readonly List<Vector2> fingers = new List<Vector2>();
        readonly List<RaycastResult> hits = new List<RaycastResult>();
        Vector2 lastCenter, lastSpread;
        int lastCount;
        float travelled;
        bool ignored, multiTouch;

        /// <summary>Vrai l'image où un toucher court se termine.</summary>
        public bool Tapped { get; private set; }
        public bool Started { get; private set; }
        public bool Dragging { get; private set; }
        public bool Held => fingers.Count > 0;
        public bool HasTwoFingers => fingers.Count > 1;
        public Vector2 Position { get; private set; }
        public Vector2 Drag { get; private set; }

        /// <summary>Facteur de zoom : plus grand que 1 quand les doigts s'écartent.</summary>
        public float Pinch { get; private set; }

        /// <summary>Rotation en degrés.</summary>
        public float Twist { get; private set; }

        public void Tick()
        {
            Tapped = Started = Dragging = false;
            Drag = Vector2.zero;
            Pinch = 1f;
            Twist = 0f;
            ReadPointers();

            bool hasTap = Joystick.TakeTap(out Vector2 tap);
            if (fingers.Count == 0)
            {
                Tapped = lastCount > 0 && !ignored && !multiTouch && travelled < TapDistance;
                if (hasTap)
                {
                    Tapped = true;
                    Position = tap;
                }
                lastCount = 0;
                return;
            }

            Vector2 center = fingers[0], spread = Vector2.zero;
            if (fingers.Count > 1)
            {
                center = (fingers[0] + fingers[1]) / 2f;
                spread = fingers[1] - fingers[0];
                multiTouch = true;
            }

            if (lastCount == 0)
            {
                ignored = IsOverUi(center);
                multiTouch = fingers.Count > 1;
                travelled = 0f;
                Started = !ignored;
            }
            else if (lastCount == fingers.Count && !ignored)
            {
                travelled += (center - lastCenter).magnitude;
                Dragging = travelled >= TapDistance;
                if (Dragging) Drag = center - lastCenter;
                if (fingers.Count > 1 && spread.magnitude > 1f && lastSpread.magnitude > 1f)
                {
                    Pinch = spread.magnitude / lastSpread.magnitude;
                    Twist = Vector2.SignedAngle(lastSpread, spread);
                }
            }

            Position = center;
            lastCenter = center;
            lastSpread = spread;
            lastCount = fingers.Count;
        }

        static float TapDistance => TapMaxInches * (Screen.dpi > 0f ? Screen.dpi : 160f);

        void ReadPointers()
        {
            fingers.Clear();
            Touchscreen screen = Touchscreen.current;
            if (screen != null)
                foreach (TouchControl touch in screen.touches)
                    // Le pouce sur le joystick n'empêche pas l'autre doigt de tourner la vue.
                    if (touch.press.isPressed && fingers.Count < 2 && !IsOnStick(touch.startPosition.ReadValue())) fingers.Add(touch.position.ReadValue());

            Mouse mouse = Mouse.current;
            if (mouse == null || fingers.Count > 0) return;
            if (mouse.leftButton.isPressed && Joystick.HeldFrom == null) fingers.Add(mouse.position.ReadValue());
            if (IsOverUi(mouse.position.ReadValue())) return;
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f) Pinch = scroll > 0f ? 1.1f : 0.9f;
            if (mouse.rightButton.isPressed) Twist = mouse.delta.ReadValue().x * -0.25f;
        }

        static bool IsOnStick(Vector2 start) => Joystick.HeldFrom is Vector2 held && (held - start).sqrMagnitude < 9f;

        bool IsOverUi(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
            return hits.Count > 0;
        }
    }
}
