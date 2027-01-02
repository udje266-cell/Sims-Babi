using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace SimsBabi.Game
{
    /// <summary>
    /// Le jeu sur un ordinateur : clavier, souris et interface plus petite. Le joystick, le volant et les pédales à l'écran disparaissent.
    /// Les touches sont celles d'un emplacement : « W » d'un clavier américain est « Z » chez nous. Les raccourcis n'utilisent que des lettres au même endroit sur les deux.
    /// </summary>
    public static class Desk
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int BabiIsDesk();
        [DllImport("__Internal")] static extern int BabiMemory();

        public static bool IsOn { get; set; } = BabiIsDesk() == 1;

        /// <summary>La mémoire de l'appareil, ou 0 si le navigateur ne la dit pas.</summary>
        public static int Megabytes => IsOn ? 8192 : BabiMemory() * 1024;

        [DllImport("__Internal")] static extern int BabiIsSpare();

        /// <summary>Un navigateur de téléphone qui a peu de mémoire, ne dit pas combien (iPhone), ou s'est déjà arrêté : le jeu y prend l'essentiel.</summary>
        public static bool IsSpare { get; } = BabiIsSpare() == 1;
        public const bool IsWeb = true;
#else
        public static bool IsOn { get; set; }
        public static int Megabytes => SystemInfo.systemMemorySize;
        public static bool IsSpare => false;
        public const bool IsWeb = false;
#endif

        /// <summary>Hauteur de l'écran en unités d'interface : plus il y en a, plus tout est petit.</summary>
        public const float Tall = 1180f;

        static readonly List<RectTransform> pins = new List<RectTransform>();
        static RectTransform badge, nearest;

        static bool IsTyping
        {
            get
            {
                GameObject chosen = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                return chosen != null && chosen.GetComponent<InputField>() is InputField field && field != null && field.isFocused;
            }
        }

        static bool CanRead => IsOn && Keyboard.current != null && !IsTyping;

        public static bool Held(Key key) => CanRead && Keyboard.current[key].isPressed;
        public static bool Pressed(Key key) => CanRead && Keyboard.current[key].wasPressedThisFrame;

        static bool Either(Key one, Key other) => Held(one) || Held(other);

        /// <summary>Les flèches ou ZQSD : x à droite, y devant.</summary>
        public static Vector2 Way => new Vector2(
            (Either(Key.D, Key.RightArrow) ? 1f : 0f) - (Either(Key.A, Key.LeftArrow) ? 1f : 0f),
            (Either(Key.W, Key.UpArrow) ? 1f : 0f) - (Either(Key.S, Key.DownArrow) ? 1f : 0f));

        public static bool IsRunning => Either(Key.LeftShift, Key.RightShift);

        /// <summary>Une pastille posée sur la rue (un comptoir, une portière, un voisin) : la touche E la touche.</summary>
        public static void Pin(RectTransform pin)
        {
            if (!IsOn) return;
            pins.RemoveAll(one => one == null);
            pins.Add(pin);
        }

        /// <summary>Une fois par image : la pastille que E toucherait porte la lettre.</summary>
        public static void Tick()
        {
            if (!IsOn) return;
            // Un bouton cliqué reste choisi : la barre d'espace le toucherait de nouveau en freinant.
            EventSystem events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null && events.currentSelectedGameObject.GetComponent<InputField>() == null) events.SetSelectedGameObject(null);
            RectTransform best = null;
            float least = float.MaxValue;
            foreach (RectTransform pin in pins)
            {
                if (pin == null || !pin.gameObject.activeInHierarchy) continue;
                float away = Mathf.Abs(pin.anchoredPosition.x - Ui.Width / 2f);
                if (away >= least) continue;
                least = away;
                best = pin;
            }
            if (best == nearest) return;
            nearest = best;
            if (badge != null) Object.Destroy(badge.gameObject);
            badge = nearest != null ? Letter(nearest, "E", new Vector2(-14f, 14f)) : null;
        }

        /// <summary>Touche la pastille la plus proche du milieu de l'écran.</summary>
        public static void Act()
        {
            if (nearest == null || !nearest.gameObject.activeInHierarchy) return;
            foreach (Button button in nearest.GetComponentsInChildren<Button>(false))
            {
                if (!button.interactable) continue;
                button.onClick.Invoke();
                return;
            }
        }

        /// <summary>La touche d'un bouton, dans son coin.</summary>
        public static void Hint(Transform button, string key)
        {
            if (IsOn) Letter(button, key, new Vector2(6f, -4f));
        }

        static RectTransform Letter(Transform parent, string key, Vector2 offset)
        {
            float width = Mathf.Max(34f, 18f + 14f * key.Length);
            RectTransform cap = Ui.Anchored(parent, new Vector2(0f, 1f), offset, new Vector2(width, 32f), Daylight.Ink, "Touche");
            Text text = Ui.Label(cap, new Rect(0f, 0f, width, 32f), key, 20, Color.white, TextAnchor.MiddleCenter);
            text.color = Color.white;
            foreach (Graphic graphic in cap.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            return cap;
        }
    }

    /// <summary>La liste des touches, sur un ordinateur.</summary>
    public static class KeysPanel
    {
        static readonly (string Key, string Use)[] Walk =
        {
            ("Z Q S D", "Marcher (ou les flèches)"), ("Maj", "Courir"), ("E", "Agir sur ce qui est devant toi"), ("F", "Monter dans la voiture"), ("Clic droit", "Regarder autour"), ("Molette", "Zoomer"),
            ("Tab", "Menu de la rue"), ("P", "Téléphone"), ("G", "Carte et GPS")
        };
        static readonly (string Key, string Use)[] Other =
        {
            ("Z / S", "Accélérer, freiner"), ("Q / D", "Tourner"), ("Espace", "Frein à main"), ("H", "Klaxon"), ("C", "Changer de vue"), ("F", "Descendre"),
            ("V", "Micro"), ("T", "Écrire aux gens autour"), ("I / O / R", "Sac, amis, gestes")
        };

        static RectTransform shade;

        public static bool IsOpen => shade != null;

        public static void Close()
        {
            if (shade != null) Object.Destroy(shade.gameObject);
            shade = null;
        }

        public static void Toggle(RectTransform parent)
        {
            if (IsOpen) Close();
            else Open(parent);
        }

        public static void Open(RectTransform parent)
        {
            const float column = 590f, row = 64f, top = 176f;
            shade = MenuWindow.Open(parent, "Touches", new Vector2(2f * column + 60f, top + 9f * row + 84f), out RectTransform panel);
            void List(float x, string title, (string Key, string Use)[] lines)
            {
                Ui.Label(panel, new Rect(x, 112f, column, 52f), title, Ui.Body, Ui.Muted);
                for (int i = 0; i < lines.Length; i++)
                {
                    float y = top + i * row;
                    Ui.Label(Ui.Box(panel, new Rect(x, y, 150f, 52f), Ui.Card).transform, new Rect(0f, 0f, 150f, 52f), lines[i].Key, Ui.Small, null, TextAnchor.MiddleCenter);
                    Ui.Label(panel, new Rect(x + 168f, y, column - 180f, 52f), lines[i].Use, Ui.Small);
                }
            }
            List(36f, "À pied", Walk);
            List(36f + column, "Au volant, et partout", Other);
            Ui.Label(panel, new Rect(36f, top + 9f * row + 12f, 2f * column - 12f, 48f), "F1 rouvre cette liste, Échap ferme ce qui est ouvert, F11 met en plein écran.", Ui.Small, Ui.Muted);
        }
    }
}
