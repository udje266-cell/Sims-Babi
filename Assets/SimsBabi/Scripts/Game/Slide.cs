using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Curseur tenu au doigt, de 0 à 1. Le milieu, qui est la position de départ, attire le doigt.</summary>
    public sealed class Slide : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        const float Knob = 52f, Track = 12f, Magnet = 0.035f;

        RectTransform zone, knob;
        Action<float> changed;
        float value;
        bool hasMiddle;

        /// <param name="hasMiddle">Faux pour une mesure, qui n'a pas de position de départ.</param>
        public static Slide Add(Transform parent, Rect area, float value, Action<float> onChange, bool hasMiddle = true)
        {
            // La zone à toucher est plus haute que le trait dessiné.
            Image touch = Ui.Box(parent, area, Color.clear);
            touch.raycastTarget = true;
            float middle = area.height / 2f;
            Ui.Bar(touch.transform, new Rect(Knob / 2f, middle - Track / 2f, area.width - Knob, Track), 0f, Color.clear);
            if (hasMiddle) Ui.Box(touch.transform, new Rect(area.width / 2f - 2f, middle - 14f, 4f, 28f), new Color(1f, 1f, 1f, 0.35f));
            var slide = touch.gameObject.AddComponent<Slide>();
            slide.zone = touch.rectTransform;
            slide.knob = Ui.Box(touch.transform, new Rect(0f, middle - Knob / 2f, Knob, Knob), parent.GetComponentInParent<Daylight>() != null ? Ui.Accent : Color.white, "_rond").rectTransform;
            slide.changed = onChange;
            slide.hasMiddle = hasMiddle;
            slide.Move(value);
            return slide;
        }

        /// <summary>Déplace le bouton sans prévenir personne.</summary>
        public void Move(float newValue)
        {
            value = newValue;
            knob.anchoredPosition = new Vector2(value * (zone.sizeDelta.x - Knob), knob.anchoredPosition.y);
        }

        public void OnPointerDown(PointerEventData finger) => Follow(finger);
        public void OnDrag(PointerEventData finger) => Follow(finger);

        void Follow(PointerEventData finger)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, finger.position, finger.pressEventCamera, out Vector2 local)) return;
            Rect rect = zone.rect;
            float next = Mathf.Clamp01((local.x - rect.x - Knob / 2f) / (rect.width - Knob));
            if (hasMiddle && Mathf.Abs(next - 0.5f) < Magnet) next = 0.5f;
            if (Mathf.Abs(next - value) < 0.004f) return;
            Move(next);
            changed(value);
        }
    }
}
