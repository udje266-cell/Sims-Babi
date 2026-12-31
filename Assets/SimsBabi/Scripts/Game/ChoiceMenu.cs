using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Ce que l'on peut faire de ce que l'on vient de toucher, à côté du doigt. Toucher ailleurs le ferme.</summary>
    public sealed class ChoiceMenu
    {
        public sealed class Choice
        {
            public string Label, Icon;

            /// <summary>Pourquoi c'est impossible maintenant ; null si on peut.</summary>
            public string Problem;
            public Action Do;
        }

        const float Width = 470f, Row = 92f, Pad = 14f, Head = 62f, FromFinger = 46f;
        const int MostRows = 7;

        readonly RectTransform parent;
        RectTransform root;

        public ChoiceMenu(RectTransform parent) => this.parent = parent;

        public bool IsOpen => root != null;

        /// <param name="finger">Où le doigt a touché, en pixels de l'écran.</param>
        public void Open(string title, List<Choice> choices, Vector2 finger)
        {
            Close();
            root = Ui.Fill(parent, "Choix");
            root.SetAsLastSibling();
            Ui.MakeClickable(Ui.Box(root, new Rect(0f, 0f, Ui.Width + 400f, Ui.Height), Color.clear), Close);
            int rows = Mathf.Min(MostRows, choices.Count);
            float height = Head + rows * Row + Pad, scale = Ui.Height / Screen.height, x = finger.x * scale + FromFinger, y = Ui.Height - finger.y * scale - height / 2f;
            // Du côté où il y a la place, sans cacher ce que l'on a touché.
            if (x + Width > Ui.Width - Ui.Margin) x = finger.x * scale - FromFinger - Width;
            x = Mathf.Clamp(x, Ui.Margin, Ui.Width - Width - Ui.Margin);
            y = Mathf.Clamp(y, 12f, Ui.Height - height - 12f);
            RectTransform panel = Ui.Anchored(root, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(Width, height), Ui.Window, "Choix possibles");
            Ui.Label(panel, new Rect(24f, 4f, Width - 48f, Head - 6f), title, Ui.Small, Ui.Muted);
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, Head, Width - 2f * Pad, rows * Row), new Vector2(Width - 2f * Pad, choices.Count * Row));
            for (int i = 0; i < choices.Count; i++)
            {
                Choice choice = choices[i];
                bool isFree = choice.Problem == null;
                Image row = Ui.Box(list, new Rect(0f, i * Row, Width - 2f * Pad, Row - 8f), isFree ? Ui.Card : Ui.Disabled);
                if (choice.Icon != null) Ui.Icon(row.transform, new Rect(20f, 22f, 40f, 40f), choice.Icon, isFree ? (Color?)null : Ui.Muted);
                Ui.Label(row.transform, new Rect(78f, isFree ? 0f : -14f, Width - 2f * Pad - 92f, Row - 8f), choice.Label, Ui.Body, isFree ? (Color?)null : Ui.Muted);
                if (!isFree) Ui.Label(row.transform, new Rect(78f, 40f, Width - 2f * Pad - 92f, 40f), choice.Problem, Ui.Small, Ui.Warning);
                else
                    Ui.MakeClickable(row, () =>
                    {
                        Close();
                        choice.Do();
                    });
            }
        }

        public void Close()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            root = null;
        }
    }
}
