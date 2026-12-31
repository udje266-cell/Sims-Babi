using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Style « Clair », choisi par le créateur le 30 décembre 2026 : panneaux blancs, texte presque noir, bleu pour agir.
    /// Posé sur un écran, il traduit les couleurs de tout ce que Ui construit dedans. Depuis le 31 décembre 2026, tout le jeu est dedans.
    /// </summary>
    public sealed class Daylight : MonoBehaviour
    {
        public const float Corner = 24f;

        public static readonly Color Panel = new Color(1f, 1f, 1f, 0.95f), Window = new Color(1f, 1f, 1f, 0.985f);
        public static readonly Color Card = new Color(0.914f, 0.929f, 0.949f), Disabled = new Color(0.953f, 0.961f, 0.973f);
        public static readonly Color Ink = new Color(0.082f, 0.125f, 0.173f), Muted = new Color(0.333f, 0.388f, 0.435f);
        public static readonly Color Blue = new Color(0.114f, 0.306f, 0.847f), Red = new Color(0.827f, 0.184f, 0.184f);
        public static readonly Color Amber = new Color(0.851f, 0.467f, 0.024f), Track = new Color(0.867f, 0.89f, 0.918f);
        public static readonly Color Shadow = new Color(0.04f, 0.08f, 0.14f, 0.2f);
        /// <summary>Le jaune des avertissements légers, dans les anciens écrans.</summary>
        static readonly Color Careful = new Color(1f, 0.8f, 0.24f);
        static readonly Color Refusal = new Color(0.72f, 0.12f, 0.12f), DarkGold = new Color(0.36f, 0.27f, 0.08f);

        /// <summary>Bleu quand tout va, ambre à surveiller, rouge quand c'est urgent.</summary>
        public static Color Level(float value) => value >= 50f ? Blue : value >= 25f ? Amber : Red;

        /// <summary>L'écran vert de La Brique : tout y devient deux teintes de vert.</summary>
        public bool IsGreenScreen;
        static readonly Color Lit = new Color(0.91f, 0.945f, 0.847f), Unlit = new Color(0.08f, 0.13f, 0.12f), GreenCard = new Color(0.8f, 0.85f, 0.72f);

        static Color Tint(Daylight skin, Color color)
        {
            if (!skin.IsGreenScreen) return color;
            float light = color.r * 0.3f + color.g * 0.6f + color.b * 0.1f;
            Color green = Color.Lerp(Unlit, Lit, Mathf.InverseLerp(0.36f, 0.93f, light));
            green.a = color.a;
            return green;
        }

        static Daylight Of(Transform place) => place != null ? place.GetComponentInParent<Daylight>(true) : null;

        public static bool Covers(Transform place) => Of(place) != null;

        /// <summary>Couleur d'un fond, d'un bouton ou d'une jauge posés dans parent.</summary>
        public static Color Surface(Transform parent, Color color)
        {
            Daylight skin = color.a > 0f ? Of(parent) : null;
            if (skin == null) return color;
            Color clear = SurfaceOf(parent, color);
            return skin.IsGreenScreen && clear == Card ? GreenCard : Tint(skin, clear);
        }

        /// <summary>Change la couleur d'un fond déjà posé.</summary>
        public static void Paint(Graphic back, Color color) => back.color = Surface(back.transform.parent, color);

        /// <summary>Change la couleur d'un texte ou d'une icône déjà posés.</summary>
        public static void Write(Graphic text, Color color) => text.color = Writing(text.transform.parent, color);

        static Color SurfaceOf(Transform parent, Color color)
        {
            if (color == Ui.Panel) return Panel;
            if (color == Ui.Window) return Window;
            if (color == Ui.Accent || color == Ui.Selected) return Blue;
            if (color == Ui.Red) return Red;
            if (color == Ui.GoldEdge) return Blue;
            if (color == Ui.Gold) return DarkGold;
            if (color == Ui.Warning) return Refusal;
            if (color == Careful) return Amber;
            if (color == Ui.Level(30f)) return Amber;
            if (color == Ui.Level(0f)) return Red;
            // Les voiles blancs ne se voient pas sur du blanc. Sur un fond sombre, ils restent.
            if (color.r < 1f || color.g < 1f || color.b < 1f || color.a > 0.6f || IsDark(parent)) return color;
            return color == Ui.Card ? Card : color == Ui.Disabled ? Disabled : Track;
        }

        /// <summary>Couleur d'un texte ou d'une icône posés dans parent.</summary>
        public static Color Writing(Transform parent, Color color)
        {
            Daylight skin = color.a > 0f ? Of(parent) : null;
            return skin == null ? color : Tint(skin, WritingOf(parent, color));
        }

        static Color WritingOf(Transform parent, Color color)
        {
            bool isDark = IsDark(parent);
            if (color == Color.white || color == Ui.Ink) return isDark ? Color.white : Ink;
            if (isDark) return color;
            return color == Ui.Muted ? Muted : color == Ui.Disabled ? Track : SurfaceOf(parent, color);
        }

        /// <summary>Le fond le plus proche est foncé ; posé à même le jeu, un texte reste blanc.</summary>
        static bool IsDark(Transform place)
        {
            for (; place != null && place.GetComponent<Daylight>() == null; place = place.parent)
                if (place.TryGetComponent(out Graphic back) && (back is Image || back is Glass) && back.color.a > 0.6f)
                    return Ui.On(back.color) == Color.white;
            return true;
        }
    }
}
