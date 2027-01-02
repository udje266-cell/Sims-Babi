using System;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// L'appareil lui-même, vu de face : La Brique et ses touches, Presque Neuf et son coin fissuré, Galère Zéro impeccable.
    /// Les pages sont les mêmes sur les trois ; seuls changent la coque, l'écran et l'accueil.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        const float ShellCorner = 66f, ScreenCorner = 52f;
        /// <summary>L'accueil de La Brique : un petit écran en haut, le clavier dessous.</summary>
        const float SmallScreenTop = 44f, SmallScreenHeight = 332f;
        static readonly Color Bezel = new Color(0.043f, 0.067f, 0.094f);

        RectTransform body, screen;
        GameObject keys;
        Image wallpaper;
        string dressed;
        int brickRow;
        /// <summary>Ce qu'ouvrent les touches 1, 2, 3… de La Brique.</summary>
        Action[] shortcuts = Array.Empty<Action>();

        bool IsBrick => Phone.Handset != null && !Phone.Handset.IsSmart;

        /// <summary>Refait la coque quand le joueur a changé de téléphone.</summary>
        void Dress()
        {
            string id = Phone.Handset?.Id;
            if (dressed == id) return;
            dressed = id;
            Ui.Clear(frame);
            var shell = frame.GetComponent<Glass>();
            if (IsBrick) shell.ShapeMetal(ShellCorner, new Color(0.19f, 0.45f, 0.42f), new Color(0.1f, 0.27f, 0.25f));
            else if (id == "occasion") shell.ShapeMetal(ShellCorner, new Color(0.62f, 0.66f, 0.7f), new Color(0.36f, 0.4f, 0.45f));
            else shell.ShapeMetal(ShellCorner, new Color(0.96f, 0.97f, 0.98f), new Color(0.6f, 0.65f, 0.71f));

            // À côté du téléphone, qui couvre le menu d'où on l'a sorti.
            Ui.Button(frame, new Rect(-Ui.Touch - 12f, 0f, Ui.Touch, Ui.Touch), null, Ui.Window, Close, Ui.Body, "fermer");
            if (IsBrick) Ui.Box(frame, new Rect(Width / 2f - 46f, 18f, 92f, 9f), Bezel);
            else Ui.Box(frame, new Rect(-5f, 196f, 6f, 110f), id == "occasion" ? new Color(0.36f, 0.4f, 0.45f) : new Color(0.6f, 0.65f, 0.71f));

            body = Ui.Place(Ui.Rect(frame, "Écran"), new Rect(0f, 0f, Width, Height));
            body.gameObject.AddComponent<Daylight>().IsGreenScreen = IsBrick;
            AddFlat(body, "Contour", Bezel);
            screen = AddFlat(body, "Dalle", Ui.Window);
            wallpaper = null;
            if (!IsBrick) wallpaper = Ui.Box(screen, new Rect(0f, 0f, Inside, Height - 2f * Edge), Color.white, "_telephone_fond");
            time = Ui.Label(screen, new Rect(32f, 2f, 110f, StatusHeight), "", Ui.Small);
            network = Ui.Label(screen, new Rect(238f, 2f, Inside - 238f - 100f, StatusHeight), "", Ui.Small, null, TextAnchor.MiddleRight);
            Ui.Fit(network);
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i] = Ui.Box(screen, new Rect(Inside - 90f + i * 13f, 30f - i * 6f, 8f, 8f + i * 6f), Color.white);
                bars[i].pixelsPerUnitMultiplier = 12f;
            }
            page = Ui.Place(Ui.Rect(screen, "Page"), new Rect(0f, StatusHeight, Inside, Height - 2f * Edge - StatusHeight));
            keys = null;
            if (IsBrick) AddKeys();
            else Ui.Box(screen, new Rect(Inside / 2f - 11f, 14f, 22f, 22f), Bezel, "_rond");
            if (id == "occasion") Ui.Box(screen, new Rect(Inside - 142f, -8f, 150f, 170f), new Color(1f, 1f, 1f, 0.75f), "_telephone_fissure");
        }

        static RectTransform AddFlat(Transform parent, string name, Color color)
        {
            Glass glass = Ui.Pane(parent, new Rect(0f, 0f, 10f, 10f), color, ScreenCorner, Color.clear);
            glass.name = name;
            return glass.rectTransform;
        }

        /// <summary>Place l'écran. Celui de La Brique est petit à l'accueil ; une application prend toute la face, pour rester lisible.</summary>
        void FitScreen(bool isHome)
        {
            bool isSmall = IsBrick && isHome;
            var place = isSmall ? new Rect(Edge + 8f, SmallScreenTop, Inside - 16f, SmallScreenHeight) : new Rect(Edge, Edge, Inside, Height - 2f * Edge);
            float corner = isSmall ? 20f : ScreenCorner;
            Ui.Place(screen, place);
            Shape(screen, corner);
            var contour = (RectTransform)body.GetChild(0);
            Ui.Place(contour, new Rect(place.x - 8f, place.y - 8f, place.width + 16f, place.height + 16f));
            Shape(contour, corner + 8f);
            if (keys != null) keys.SetActive(isSmall);
            if (wallpaper != null) wallpaper.enabled = isHome;

            void Shape(RectTransform flat, float round)
            {
                var glass = flat.GetComponent<Glass>();
                glass.ShapeFlat(round, glass.color, false);
            }
        }

        // ---------------------------------------------------------------- La Brique

        void AddKeys()
        {
            RectTransform pad = Ui.Place(Ui.Rect(frame, "Touches"), new Rect(Edge + 8f, SmallScreenTop + SmallScreenHeight + 24f, Inside - 16f, 460f));
            keys = pad.gameObject;
            const float gap = 12f, width = (Inside - 16f - 2f * gap) / 3f, height = 78f;
            Color dark = new Color(0.25f, 0.31f, 0.39f);
            Key(0, 0, null, "telephone", new Color(0.12f, 0.62f, 0.34f), () => Shortcut(brickRow));
            Key(1, 0, null, "descendre", new Color(0.8f, 0.84f, 0.82f), () =>
            {
                if (shortcuts.Length == 0) return;
                brickRow = (brickRow + 1) % shortcuts.Length;
                Draw();
            });
            Key(2, 0, null, "fermer", new Color(0.79f, 0.21f, 0.21f), Close);
            const string signs = "123456789*0#";
            for (int i = 0; i < signs.Length; i++)
            {
                int index = i;
                Key(i % 3, 1 + i / 3, signs[i].ToString(), null, dark, () => Shortcut(index));
            }

            void Key(int column, int row, string label, string icon, Color color, Action onClick)
            {
                var area = new Rect(column * (width + gap), row * (height + gap), width, height);
                // La tranche de la touche.
                Ui.Box(pad, new Rect(area.x, area.y + 5f, area.width, area.height), new Color(color.r * 0.6f, color.g * 0.6f, color.b * 0.6f));
                Ui.Button(pad, area, label, color, onClick, 38, icon);
            }
        }

        void Shortcut(int index)
        {
            if (index >= shortcuts.Length) return;
            brickRow = index;
            Go(shortcuts[index]);
        }

        void ShowBrickHome()
        {
            shortcuts = Array.Empty<Action>();
            const float wide = Inside - 16f;
            if (!Phone.HasSim)
            {
                Ui.Label(page, new Rect(24f, 14f, wide - 48f, 200f), "Il te manque une puce.\n\nVa dans une agence, dans la rue, avec du liquide.", Ui.Body, null, TextAnchor.UpperLeft);
                return;
            }
            // Un téléphone à touches ne fait que ça : ni La Vague, ni applications.
            int unread = client.Unread + client.UnreadTownNotes;
            string[] names = { "Appels", unread > 0 ? $"Messages ({unread})" : "Messages" };
            shortcuts = new Action[] { ShowCallers, ShowTalks };
            const float step = 70f;
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                bool isCurrent = i == brickRow;
                Image row = Ui.Box(page, new Rect(12f, 26f + i * step, wide - 24f, step - 8f), isCurrent ? Ui.Accent : Color.clear);
                row.pixelsPerUnitMultiplier = 6f;
                Ui.MakeClickable(row, () => Shortcut(index));
                Ui.Label(row.transform, new Rect(16f, 0f, wide - 60f, step - 8f), $"{i + 1}  {names[i]}", 36);
            }
            Ui.Label(page, new Rect(24f, 210f, wide - 48f, 40f), world.Clock.DateLabel, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }
    }
}
