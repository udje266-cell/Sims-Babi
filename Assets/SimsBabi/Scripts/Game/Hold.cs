using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Une pédale : appuyée tant que le doigt reste dessus.</summary>
    public sealed class Hold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        Graphic face;
        Color rest;

        public bool IsHeld { get; private set; }

        public static Hold Add(Graphic face)
        {
            face.raycastTarget = true;
            var hold = face.gameObject.AddComponent<Hold>();
            hold.face = face;
            hold.rest = face.color;
            return hold;
        }

        public void OnPointerDown(PointerEventData finger) => Set(true);
        public void OnPointerUp(PointerEventData finger) => Set(false);

        // Le doigt peut être encore posé quand le conducteur descend.
        void OnDisable() => Set(false);

        void Set(bool isHeld)
        {
            IsHeld = isHeld;
            if (face != null) face.color = isHeld ? Color.Lerp(rest, Color.white, 0.35f) : rest;
        }
    }

    /// <summary>Le volant : une barre où le pouce glisse, et qui revient au milieu quand on la lâche. Là où le pouce se pose au milieu, c'est tout droit : il n'a pas besoin de viser. Posé au bout, il tourne déjà.</summary>
    public sealed class SteeringPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const float Knob = 116f;
        /// <summary>Course du pouce jusqu'au bout, en part de la demi-largeur.</summary>
        const float Reach = 0.62f, DeadZone = 0.04f, Middle = 0.55f, FirstTurn = 0.6f;

        /// <summary>Où le pouce va tout droit, en unités de la barre.</summary>
        float straight;

        RectTransform zone, knob;
        Image icon;

        /// <summary>De -1, à gauche, à 1, à droite.</summary>
        public float Value { get; private set; }
        public bool IsHeld { get; private set; }

        public static SteeringPad Add(RectTransform zone)
        {
            var pad = zone.gameObject.AddComponent<SteeringPad>();
            pad.zone = zone;
            Rect Side(float x) => new Rect(x, zone.sizeDelta.y / 2f - 26f, 52f, 52f);
            Ui.Icon(zone, Side(26f), "precedent", Ui.Muted);
            Ui.Icon(zone, Side(zone.sizeDelta.x - 78f), "suivant", Ui.Muted);
            pad.knob = Ui.Box(zone, new Rect(0f, (zone.sizeDelta.y - Knob) / 2f, Knob, Knob), Color.white, "_rond").rectTransform;
            pad.icon = Ui.Icon(pad.knob, new Rect(26f, 26f, 64f, 64f), "voiture", Ui.Ink);
            pad.Set(0f);
            return pad;
        }

        /// <summary>Montre une moto ou une voiture au milieu du volant.</summary>
        public void Show(string name) => icon.sprite = Ui.Sprite(name);

        public void OnPointerDown(PointerEventData finger)
        {
            IsHeld = true;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, finger.position, finger.pressEventCamera, out Vector2 local))
            {
                float half = zone.rect.width / 2f, part = (local.x - zone.rect.center.x) / half;
                straight = Mathf.Abs(part) < Middle ? local.x : local.x - Mathf.Sign(part) * FirstTurn * half * Reach;
            }
            Follow(finger);
        }

        public void OnDrag(PointerEventData finger) => Follow(finger);

        public void OnPointerUp(PointerEventData finger) => Release();
        void OnDisable() => Release();

        void Release()
        {
            IsHeld = false;
            if (knob != null) Set(0f);
        }

        void Follow(PointerEventData finger)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, finger.position, finger.pressEventCamera, out Vector2 local)) return;
            float part = Mathf.Clamp((local.x - straight) / (zone.rect.width / 2f * Reach), -1f, 1f);
            Set(Mathf.Abs(part) < DeadZone ? 0f : part);
        }

        void Set(float value)
        {
            Value = value;
            knob.anchoredPosition = new Vector2((value + 1f) / 2f * (zone.sizeDelta.x - Knob), knob.anchoredPosition.y);
        }
    }
}
