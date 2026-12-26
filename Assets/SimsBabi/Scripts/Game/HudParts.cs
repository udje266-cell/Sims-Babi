using System;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Besoins du joueur. Seuls ceux à surveiller s'affichent, pour laisser voir le jeu ;
    /// Toggle montre les six.
    /// </summary>
    public sealed class NeedChips
    {
        const float WatchedNeed = 50f, UrgentNeed = 25f;
        const float ChipWidth = 184f, ChipHeight = 60f, Gap = 8f, BarWidth = 136f;
        static readonly string[] Icons = { "faim", "energie", "hygiene", "vessie", "loisirs", "social" };

        readonly RectTransform[] chips = new RectTransform[Needs.Count];
        readonly Image[] icons = new Image[Needs.Count];
        readonly Image[] bars = new Image[Needs.Count];
        readonly float top;
        readonly int perRow;
        bool isOpen;

        public NeedChips(Transform parent, float top, int perRow)
        {
            this.top = top;
            this.perRow = perRow;
            for (int i = 0; i < Needs.Count; i++)
            {
                chips[i] = Ui.Capsule(parent, new Vector2(0f, 1f), Vector2.zero, new Vector2(ChipWidth, ChipHeight), "Besoin");
                chips[i].GetComponent<Image>().raycastTarget = false;
                icons[i] = Ui.Icon(chips[i], new Rect(20f, 11f, 32f, 32f), Icons[i]);
                Ui.Label(chips[i], new Rect(60f, 4f, ChipWidth - 68f, 44f), Needs.Label((NeedType)i), Ui.Small);
                Ui.Box(chips[i], new Rect(24f, 49f, BarWidth, 5f), new Color(1f, 1f, 1f, 0.2f), "_rond");
                bars[i] = Ui.Box(chips[i], new Rect(24f, 49f, BarWidth, 5f), Color.white, "_rond");
            }
        }

        public void Toggle() => isOpen = !isOpen;

        public void Tick(Needs needs)
        {
            int shown = 0;
            for (int i = 0; i < chips.Length; i++)
            {
                float value = needs[(NeedType)i];
                bool isVisible = isOpen || value < WatchedNeed;
                if (chips[i].gameObject.activeSelf != isVisible) chips[i].gameObject.SetActive(isVisible);
                if (!isVisible) continue;
                chips[i].anchoredPosition = new Vector2(Ui.Margin + shown % perRow * (ChipWidth + Gap), -top - shown / perRow * (ChipHeight + Gap));
                shown++;
                Color color = Ui.Level(value);
                bars[i].color = color;
                bars[i].rectTransform.sizeDelta = new Vector2(BarWidth * value / Needs.Max, 5f);
                icons[i].color = value < UrgentNeed ? Ui.Warning : Color.white;
            }
        }
    }

    /// <summary>Argent et heure, en haut à droite de la maison et de la rue.</summary>
    public sealed class Purse
    {
        const float Width = 536f, Height = 96f;
        readonly Text money, charges, time, date;

        public Purse(Transform parent)
        {
            RectTransform capsule = Ui.Capsule(parent, Vector2.one, new Vector2(-Ui.Margin, -16f), new Vector2(Width, Height), "Argent");
            money = Ui.Label(capsule, new Rect(34f, 8f, 300f, 46f), "", Ui.Heading);
            charges = Ui.Label(capsule, new Rect(34f, 50f, 300f, 36f), "", Ui.Small, Ui.Muted);
            time = Ui.Label(capsule, new Rect(Width - 214f, 8f, 180f, 46f), "", Ui.Heading, null, TextAnchor.MiddleRight);
            date = Ui.Label(capsule, new Rect(Width - 224f, 50f, 190f, 36f), "", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
        }

        public void Tick(World world, GameClock now)
        {
            time.text = now.TimeLabel;
            date.text = now.DateLabel;
            if (world == null) return;
            money.text = Ui.Money(world.Money);
            charges.text = $"À payer : {Ui.Money(world.MonthlyCharges + world.Debt)}";
        }
    }
}
