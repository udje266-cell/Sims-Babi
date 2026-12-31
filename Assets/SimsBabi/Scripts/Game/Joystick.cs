using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le joystick, à pied : à moitié poussé on marche, à fond on court. Il revient au milieu quand on le lâche.</summary>
    public sealed class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Hauteur et largeur qu'il occupe dans le coin, avec un peu d'air.</summary>
        public const float Reach = 290f;

        public const float Size = 236f;
        const float Knob = 104f, DeadZone = 0.18f, RunFrom = 0.88f, RunUntil = 0.78f;

        RectTransform zone, knob;
        Image face, ring;

        /// <summary>De quel côté il est poussé, vu à l'écran ; longueur de 0 à 1.</summary>
        public Vector2 Value { get; private set; }

        /// <summary>0 lâché, 1 à moitié poussé, 2 à fond.</summary>
        public byte Pace { get; private set; }

        /// <summary>Où le doigt qui le tient s'est posé, en pixels ; null si personne ne le tient. La caméra ignore ce doigt-là.</summary>
        public static Vector2? HeldFrom { get; private set; }

        public static Joystick Add(RectTransform parent)
        {
            RectTransform zone = Ui.Anchored(parent, Vector2.zero, new Vector2(Ui.Margin + 8f, 24f), new Vector2(Size, Size), Color.clear, "Joystick");
            // Invisible, mais il attrape le doigt.
            zone.gameObject.AddComponent<Image>().color = Color.clear;
            Image back = Ui.Box(zone, new Rect(0f, 0f, Size, Size), new Color(1f, 1f, 1f, 0.42f), "_rond");
            back.raycastTarget = false;
            var stick = zone.gameObject.AddComponent<Joystick>();
            stick.zone = zone;
            stick.ring = Ui.Box(zone, new Rect(0f, 0f, Size, Size), new Color(1f, 1f, 1f, 0.9f), "_anneau");
            stick.ring.raycastTarget = false;
            stick.face = Ui.Box(zone, new Rect(0f, 0f, Knob, Knob), Daylight.Ink, "_rond");
            stick.face.raycastTarget = false;
            stick.knob = stick.face.rectTransform;
            stick.Set(Vector2.zero);
            return stick;
        }

        public void OnPointerDown(PointerEventData finger)
        {
            HeldFrom = finger.pressPosition;
            Follow(finger);
        }

        public void OnDrag(PointerEventData finger) => Follow(finger);
        public void OnPointerUp(PointerEventData finger) => Release();
        void OnDisable() => Release();

        void Release()
        {
            HeldFrom = null;
            if (knob != null) Set(Vector2.zero);
        }

        void Follow(PointerEventData finger)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, finger.position, finger.pressEventCamera, out Vector2 local)) return;
            Set((local - zone.rect.center) / ((Size - Knob) / 2f + 12f));
        }

        public void Set(Vector2 value)
        {
            value = Vector2.ClampMagnitude(value, 1f);
            float push = value.magnitude;
            Value = value;
            // Une petite marge entre les deux seuils : le pouce qui tremble ne fait pas marcher et courir tour à tour.
            Pace = (byte)(push < DeadZone ? 0 : push >= (Pace == 2 ? RunUntil : RunFrom) ? 2 : 1);
            Vector2 middle = Vector2.one * (Size - Knob) / 2f, at = middle + value * (Size - Knob) / 2f;
            knob.anchoredPosition = new Vector2(at.x, at.y - (Size - Knob));
            face.color = Pace == 2 ? Daylight.Blue : new Color(Daylight.Ink.r, Daylight.Ink.g, Daylight.Ink.b, Pace == 0 ? 0.72f : 0.9f);
            ring.color = Pace == 2 ? Daylight.Blue : new Color(1f, 1f, 1f, 0.9f);
        }
    }
}
