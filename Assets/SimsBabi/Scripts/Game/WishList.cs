using System;
using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Souhaits, sous l'heure : un seul est affiché ; le toucher ouvre les quatre.</summary>
    public sealed class WishList
    {
        const float Width = 490f, Top = 92f, Row = 100f, Header = 92f;

        readonly World world;
        readonly Action<string> replace;
        readonly RectTransform pill, panel;
        readonly Image icon;
        readonly Text text, progress;
        bool isOpen;
        string drawn = "";

        /// <param name="onReplace">Reçoit le souhait à changer contre un autre.</param>
        public WishList(Transform parent, World world, Action<string> onReplace)
        {
            this.world = world;
            replace = onReplace;
            pill = Ui.Capsule(parent, Vector2.one, new Vector2(-Ui.Margin, -Top), new Vector2(Width, 66f), "Souhait");
            Tint(pill);
            icon = Ui.Icon(pill, new Rect(24f, 13f, 40f, 40f), "maison");
            text = Ui.Label(pill, new Rect(78f, 0f, 316f, 66f), "", Ui.Small);
            progress = Ui.Label(pill, new Rect(Width - 104f, 0f, 80f, 66f), "", Ui.Small, Ui.GoldEdge, TextAnchor.MiddleRight);
            // Zone à toucher plus haute que la pastille.
            Image touch = Ui.Box(pill, new Rect(0f, -13f, Width, Ui.Touch), Color.clear);
            Ui.MakeClickable(touch, Toggle);

            panel = Ui.Anchored(parent, Vector2.one, new Vector2(-Ui.Margin, -Top), new Vector2(Width, Header + Wish.MaxActive * Row + 12f), Ui.Window, "Souhaits");
            panel.gameObject.SetActive(false);
        }

        static void Tint(RectTransform rect)
        {
            var glass = rect.GetComponent<Glass>();
            glass.color = Ui.Gold;
            glass.Shape(33f, 2.5f, Ui.GoldEdge);
        }

        public bool IsOpen => isOpen;

        void Toggle()
        {
            isOpen = !isOpen;
            drawn = "";
            panel.gameObject.SetActive(isOpen);
        }

        public void Tick()
        {
            IReadOnlyList<ActiveWish> wishes = world.Wishes;
            bool isPillVisible = !isOpen && wishes.Count > 0;
            if (pill.gameObject.activeSelf != isPillVisible) pill.gameObject.SetActive(isPillVisible);
            if (isPillVisible)
            {
                icon.sprite = Ui.Sprite(wishes[0].Wish.Icon);
                text.text = wishes[0].Wish.Text;
                progress.text = wishes[0].Label;
            }
            if (!isOpen) return;

            // Refait seulement quand un souhait change ou avance.
            string state = "";
            foreach (ActiveWish wish in wishes) state += $"{wish.Wish.Id} {wish.Done} ";
            if (state == drawn) return;
            drawn = state;
            Build(wishes);
        }

        void Build(IReadOnlyList<ActiveWish> wishes)
        {
            Ui.Clear(panel);
            Ui.Icon(panel, new Rect(26f, 26f, 40f, 40f), "fete", Ui.GoldEdge);
            Ui.Label(panel, new Rect(80f, 0f, 260f, Header), "Souhaits", Ui.Heading);
            Ui.CloseButton(panel, Width, Toggle);
            for (int i = 0; i < wishes.Count; i++)
            {
                ActiveWish wish = wishes[i];
                float y = Header + 10f + i * Row;
                Glass row = Ui.Pane(panel, new Rect(12f, y, Width - 24f, Row - 8f), Ui.Gold, 28f, i == 0 ? Ui.GoldEdge : new Color(1f, 1f, 1f, 0.2f));
                if (i > 0) row.color = new Color(1f, 1f, 1f, 0.07f);
                Ui.Icon(row.transform, new Rect(20f, 26f, 40f, 40f), wish.Wish.Icon);
                Ui.Label(row.transform, new Rect(74f, 6f, 304f, 44f), wish.Wish.Text, Ui.Small);
                Ui.Label(row.transform, new Rect(74f, 46f, 90f, 38f), wish.Label, Ui.Small, Ui.GoldEdge);
                Ui.Label(row.transform, new Rect(170f, 46f, 180f, 38f), $"+{Ui.Money(wish.Wish.Reward)}", Ui.Small, Ui.Gain);
                if (wish.Wish.ComesFirst) continue;
                Image other = Ui.Box(row.transform, new Rect(Width - 24f - Ui.Touch, 0f, Ui.Touch, Row - 8f), Color.clear);
                Ui.Icon(other.transform, new Rect(26f, 26f, 40f, 40f), "tourner", Ui.Muted);
                Ui.MakeClickable(other, () => replace(wish.Wish.Id));
            }
        }
    }
}
