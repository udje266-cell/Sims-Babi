using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le joystick, à pied : à moitié poussé on marche, à fond on court. Il se pose sous le pouce, n'importe où à gauche de l'écran, et le suit s'il s'éloigne.
    /// Un toucher bref au même endroit reste un toucher : une personne, une porte ou le sol.
    /// </summary>
    public sealed class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Hauteur et largeur qu'il occupe dans le coin, avec un peu d'air.</summary>
        public const float Reach = 290f;

        public const float Size = 236f;
        const float Knob = 104f, DeadZone = 0.18f, RunFrom = 0.88f, RunUntil = 0.78f;

        /// <summary>Part de la largeur et hauteur où le pouce peut se poser ; les boutons passent toujours devant.</summary>
        const float Wide = 0.46f, Tall = 690f, TapSeconds = 0.35f, TapInches = 0.1f;

        RectTransform zone, disc, knob;
        Image back, face, ring;
        Vector2 center;
        int finger;
        float heldAt;
        bool isMoving;
        static Vector2? tapped;

        static Vector2 Corner => new Vector2(Ui.Margin + 8f + Size / 2f, 24f + Size / 2f);

        /// <summary>De quel côté il est poussé, vu à l'écran ; longueur de 0 à 1.</summary>
        public Vector2 Value { get; private set; }

        /// <summary>0 lâché, 1 à moitié poussé, 2 à fond.</summary>
        public byte Pace { get; private set; }

        /// <summary>Où le doigt qui le tient s'est posé, en pixels ; null si personne ne le tient. La caméra ignore ce doigt-là.</summary>
        public static Vector2? HeldFrom { get; private set; }

        public static Joystick Add(RectTransform parent)
        {
            RectTransform zone = Ui.Anchored(parent, Vector2.zero, Vector2.zero, new Vector2(Ui.Width * Wide, Tall), Color.clear, "Joystick");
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

        /// <summary>Un toucher bref sur la zone, que la rue n'a pas vu passer.</summary>
        public static bool TakeTap(out Vector2 position)
        {
            position = tapped ?? Vector2.zero;
            bool hasTap = tapped != null;
            tapped = null;
            return hasTap;
        }

        public void OnPointerDown(PointerEventData touch)
        {
            // Un deuxième doigt ne prend pas la place du premier.
            if (HeldFrom != null) return;
            if (!Find(touch, touch.pressPosition, out Vector2 at)) return;
            HeldFrom = touch.pressPosition;
            finger = touch.pointerId;
            heldAt = Time.unscaledTime;
            isMoving = false;
            // Il naît sous le pouce, sans sortir de l'écran.
            center = new Vector2(Mathf.Max(at.x, Size * 0.4f), Mathf.Max(at.y, Size * 0.4f));
            Set(Vector2.zero);
        }

        public void OnDrag(PointerEventData touch)
        {
            if (HeldFrom == null || touch.pointerId != finger) return;
            if (!isMoving && (touch.position - touch.pressPosition).magnitude < TapDistance) return;
            isMoving = true;
            if (!Find(touch, touch.position, out Vector2 at)) return;
            const float reach = (Size - Knob) / 2f + 12f;
            Vector2 way = at - center;
            // Le pouce va plus loin que le bord : le rond le suit, et un demi-tour répond tout de suite.
            if (way.magnitude > reach) center += way - way.normalized * reach;
            Set((at - center) / reach);
        }

        public void OnPointerUp(PointerEventData touch)
        {
            if (HeldFrom == null || touch.pointerId != finger) return;
            if (!isMoving && Time.unscaledTime - heldAt < TapSeconds) tapped = touch.position;
            Rest();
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

        static float TapDistance => TapInches * (Screen.dpi > 0f ? Screen.dpi : 160f);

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
