using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le joystick, à pied : à moitié poussé on marche, à fond on court. Il reste dans son coin, assez grand pour le trouver sans regarder ;
    /// le pouce peut en sortir sans le lâcher. Le reste de l'écran tourne la vue.
    /// </summary>
    public sealed class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Hauteur et largeur qu'il occupe dans le coin, avec un peu d'air.</summary>
        public const float Reach = Size + 54f;

        public const float Size = 292f;
        const float Knob = 126f, DeadZone = 0.18f, RunFrom = 0.88f, RunUntil = 0.78f;

        /// <summary>De quoi l'attraper un peu à côté ; les boutons passent toujours devant.</summary>
        const float Around = 44f;

        RectTransform zone, disc, knob;
        Image back, face, ring;
        Vector2 center;
        int finger;

        static Vector2 Corner => new Vector2(Ui.Margin + 8f + Size / 2f, 24f + Size / 2f);

        /// <summary>De quel côté il est poussé, vu à l'écran ; longueur de 0 à 1.</summary>
        public Vector2 Value { get; private set; }

        /// <summary>0 lâché, 1 à moitié poussé, 2 à fond.</summary>
        public byte Pace { get; private set; }

        /// <summary>Où le doigt qui le tient s'est posé, en pixels ; null si personne ne le tient. La caméra ignore ce doigt-là.</summary>
        public static Vector2? HeldFrom { get; private set; }

        public static Joystick Add(RectTransform parent)
        {
            RectTransform zone = Ui.Anchored(parent, Vector2.zero, Vector2.zero, Corner + Vector2.one * (Size / 2f + Around), Color.clear, "Joystick");
            // Derrière tout le reste : un bouton posé sur la zone garde son doigt.
            zone.SetAsFirstSibling();
            // Invisible, mais il attrape le doigt.
            zone.gameObject.AddComponent<Image>().color = Color.clear;
            RectTransform disc = Ui.Anchored(zone, Vector2.zero, Vector2.zero, new Vector2(Size, Size), Color.clear, "Rond");
            var stick = zone.gameObject.AddComponent<Joystick>();
            stick.zone = zone;
            stick.disc = disc;
            stick.back = Ui.Box(disc, new Rect(0f, 0f, Size, Size), Color.white, "_rond");
            stick.back.raycastTarget = false;
            stick.ring = Ui.Box(disc, new Rect(0f, 0f, Size, Size), new Color(1f, 1f, 1f, 0.9f), "_anneau");
            stick.ring.raycastTarget = false;
            stick.face = Ui.Box(disc, new Rect(0f, 0f, Knob, Knob), Daylight.Ink, "_rond");
            stick.face.raycastTarget = false;
            stick.knob = stick.face.rectTransform;
            stick.Rest();
            return stick;
        }

        public void OnPointerDown(PointerEventData touch)
        {
            // Un deuxième doigt ne prend pas la place du premier.
            if (HeldFrom != null) return;
            if (!Find(touch, touch.pressPosition, out Vector2 at)) return;
            HeldFrom = touch.pressPosition;
            finger = touch.pointerId;
            Push(at);
        }

        public void OnDrag(PointerEventData touch)
        {
            if (HeldFrom == null || touch.pointerId != finger) return;
            if (Find(touch, touch.position, out Vector2 at)) Push(at);
        }

        void Push(Vector2 at) => Set((at - center) / ((Size - Knob) / 2f + 12f));

        public void OnPointerUp(PointerEventData touch)
        {
            if (HeldFrom == null || touch.pointerId != finger) return;
            Rest();
        }

        /// <summary>Sur un ordinateur, les touches le poussent, et il ne se voit pas.</summary>
        void Update()
        {
            if (!Desk.IsOn) return;
            if (disc.gameObject.activeSelf)
            {
                disc.gameObject.SetActive(false);
                zone.GetComponent<Image>().raycastTarget = false;
            }
            Set(Vector2.ClampMagnitude(Desk.Way, 1f) * (Desk.IsRunning ? 1f : 0.6f));
        }

        void OnDisable()
        {
            if (knob != null) Rest();
        }

        /// <summary>Lâché, il attend dans son coin, discret.</summary>
        void Rest()
        {
            HeldFrom = null;
            center = Corner;
            Set(Vector2.zero);
        }

        /// <summary>Le doigt, compté depuis le coin en bas à gauche.</summary>
        bool Find(PointerEventData touch, Vector2 screen, out Vector2 at)
        {
            bool isFound = RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, screen, touch.pressEventCamera, out at);
            at -= zone.rect.min;
            return isFound;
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
            disc.anchoredPosition = center - Vector2.one * (Size / 2f);
            bool isHeld = HeldFrom != null;
            back.color = new Color(1f, 1f, 1f, isHeld ? 0.42f : 0.26f);
            face.color = Pace == 2 ? Daylight.Blue : new Color(Daylight.Ink.r, Daylight.Ink.g, Daylight.Ink.b, isHeld ? 0.9f : 0.5f);
            ring.color = Pace == 2 ? Daylight.Blue : new Color(1f, 1f, 1f, isHeld ? 0.9f : 0.6f);
        }
    }
}
