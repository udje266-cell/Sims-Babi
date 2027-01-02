using System;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Besoins du joueur. Seuls ceux à surveiller s'affichent, pour laisser voir le jeu,
    /// au volant, au guichet ou à la pêche, quand la carte des besoins laisse sa place.
    /// </summary>
    public sealed class NeedChips
    {
        const float WatchedNeed = 50f, UrgentNeed = 25f;
        const float ChipWidth = 184f, ChipHeight = 60f, Gap = 8f, BarWidth = 136f;
        static readonly string[] Icons = { "faim", "lit", "douche", "vessie", "humeur", "groupe" };

        readonly RectTransform[] chips = new RectTransform[Needs.Count];
        readonly Image[] icons = new Image[Needs.Count];
        readonly Image[] bars = new Image[Needs.Count];
        readonly HungerPill hunger;
        readonly float top;
        readonly int perRow;

        /// <param name="onHunger">Touche de l'alerte de faim.</param>
        public NeedChips(Transform parent, float top, int perRow, Action onHunger)
        {
            hunger = new HungerPill(parent, new Vector2(0f, 1f), new Vector2(Ui.Margin, -top), onHunger);
            this.top = top;
            this.perRow = perRow;
            for (int i = 0; i < Needs.Count; i++)
            {
                chips[i] = Ui.Capsule(parent, new Vector2(0f, 1f), Vector2.zero, new Vector2(ChipWidth, ChipHeight), "Besoin");
                chips[i].GetComponent<Graphic>().raycastTarget = false;
                icons[i] = Ui.Icon(chips[i], new Rect(20f, 11f, 32f, 32f), Icons[i]);
                Ui.Label(chips[i], new Rect(60f, 4f, ChipWidth - 68f, 44f), Needs.Label((NeedType)i), Ui.Small);
                Ui.Box(chips[i], new Rect(24f, 49f, BarWidth, 5f), new Color(1f, 1f, 1f, 0.2f), "_rond");
                bars[i] = Ui.Box(chips[i], new Rect(24f, 49f, BarWidth, 5f), Ui.Accent, "_rond");
            }
        }

        public void Tick(World world, bool isShown)
        {
            Needs needs = world.Player.Needs;
            hunger.Tick(world.Hospital);
            // L'alerte prend la première rangée et remplace la pastille de la faim.
            bool isStarving = world.Hospital.IsStarving;
            float first = isStarving ? top + HungerPill.Height + Gap : top;
            int shown = 0;
            for (int i = 0; i < chips.Length; i++)
            {
                float value = needs[(NeedType)i];
                bool isVisible = isShown && value < WatchedNeed && !(isStarving && i == (int)NeedType.Hunger);
                if (chips[i].gameObject.activeSelf != isVisible) chips[i].gameObject.SetActive(isVisible);
                if (!isVisible) continue;
                chips[i].anchoredPosition = new Vector2(Ui.Margin + shown % perRow * (ChipWidth + Gap), -first - shown / perRow * (ChipHeight + Gap));
                shown++;
                bars[i].color = Daylight.Surface(chips[i], Ui.Level(value));
                bars[i].rectTransform.sizeDelta = new Vector2(BarWidth * value / Needs.Max, 5f);
                icons[i].color = Daylight.Writing(chips[i], value < UrgentNeed ? Ui.Warning : Color.white);
            }
        }
    }

    /// <summary>Faim à zéro : le temps de jeu qui reste avant l'hôpital, en rouge tant que rien n'est mangé.</summary>
    public sealed class HungerPill
    {
        public const float Width = 376f, Height = 60f;

        readonly GameObject root;
        readonly RectTransform place;
        readonly Text left;

        /// <param name="onClick">Mène à de quoi manger.</param>
        public HungerPill(Transform parent, Vector2 anchor, Vector2 offset, Action onClick)
        {
            RectTransform pill = Ui.Capsule(parent, anchor, offset, new Vector2(Width, Height), "Faim");
            pill.GetComponent<Glass>().color = Daylight.Red;
            if (Daylight.Covers(parent)) pill.GetComponent<Glass>().ShapeFlat(Daylight.Corner, Ui.Red, true);
            place = pill;
            root = pill.gameObject;
            Ui.Icon(pill, new Rect(22f, 13f, 34f, 34f), "faim", Color.white);
            left = Ui.Label(pill, new Rect(68f, 0f, Width - 80f, Height), "", Ui.Small);
            // Zone à toucher plus haute que la pastille.
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, (Height - Ui.Touch) / 2f, Width, Ui.Touch), Color.clear), onClick);
            root.SetActive(false);
        }

        /// <summary>Hauteur de la pastille dans son coin, quand ce qui l'entoure bouge.</summary>
        public void MoveTo(float y) => place.anchoredPosition = new Vector2(place.anchoredPosition.x, y);

        public void Tick(Hospital hospital)
        {
            if (root.activeSelf != hospital.IsStarving) root.SetActive(hospital.IsStarving);
            if (!hospital.IsStarving) return;
            int minutes = Mathf.CeilToInt(hospital.MinutesLeft);
            left.text = $"Hôpital dans {minutes / 60} h {minutes % 60:00}";
        }
    }

    /// <summary>Argent en haut à gauche, heure en haut à droite, dans la maison et dans la rue.</summary>
    public sealed class Purse
    {
        public const float Width = 268f, Height = 64f;
        const float ClockWidth = 262f;

        readonly Text money, bill, time, day;
        readonly GameObject billPanel;
        readonly Image sky;

        /// <param name="onClick">Ouvre le budget ; null dans la rue.</param>
        /// <param name="openBills">Ouvre les factures, d'un appui sur la pastille rouge.</param>
        public Purse(Transform parent, Action onClick = null, Action openBills = null)
        {
            RectTransform cash = Ui.Capsule(parent, new Vector2(0f, 1f), new Vector2(Ui.Margin + (onClick != null ? SettingsButton.Space : 0f), -16f), new Vector2(Width, Height), "Argent");
            if (onClick != null) SettingsButton.Add(parent, Height);
            Ui.Icon(cash, new Rect(22f, 11f, 42f, 42f), "argent", Ui.Accent);
            money = Ui.Label(cash, new Rect(76f, 0f, Width - 86f, Height), "", Ui.Body + 2);
            // Zone à toucher plus haute que la pastille.
            if (onClick != null) Ui.MakeClickable(Ui.Box(cash, new Rect(0f, -14f, Width, Ui.Touch), Color.clear), onClick);

            RectTransform due = Ui.Anchored(parent, new Vector2(0f, 1f), new Vector2(Ui.Margin, -90f), new Vector2(360f, 54f), Ui.Red, "À payer");
            billPanel = due.gameObject;
            bill = Ui.Label(due, new Rect(24f, 0f, 326f, 54f), "", Ui.Small);
            if (openBills != null) Ui.MakeClickable(Ui.Box(due, new Rect(0f, -10f, 360f, 74f), Color.clear), openBills);

            RectTransform clock = Ui.Capsule(parent, Vector2.one, new Vector2(-Ui.Margin, -16f), new Vector2(ClockWidth, Height), "Heure");
            clock.gameObject.AddComponent<UnderPhone>();
            sky = Ui.Icon(clock, new Rect(20f, 11f, 42f, 42f), "soleil");
            time = Ui.Label(clock, new Rect(74f, 0f, 110f, Height), "", Ui.Heading);
            day = Ui.Label(clock, new Rect(ClockWidth - 88f, 0f, 66f, Height), "", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
        }

        public void Tick(World world, GameClock now)
        {
            time.text = now.TimeLabel;
            day.text = now.DayLabel;
            bool isDay = now.HourOfDay >= 6f && now.HourOfDay < 18.5f;
            bool isCut = world != null && world.IsBlackout;
            sky.sprite = Ui.Sprite(isCut ? "coupure" : isDay ? "soleil" : "lune");
            sky.color = isCut ? Daylight.Red : isDay ? Daylight.Amber : Daylight.Ink;
            if (world == null) return;
            money.text = Ui.Money(world.Money);
            money.fontSize = world.Money >= 10000000 ? Ui.Small : Ui.Body + 2;
            // Les factures arrivées, ou en retard ; sinon, ce qui se paie dans les trois dernières heures du mois.
            bool isLate = world.Debt > 0, isHere = world.OpenBills > 0, isTomorrow = world.HasHome && world.MonthlyCharges > 0 && now.DaysToMonthEnd <= 3;
            if (billPanel.activeSelf != (isLate || isHere || isTomorrow)) billPanel.SetActive(isLate || isHere || isTomorrow);
            bill.text = isLate ? $"En retard : {Ui.Money(world.Debt)}" : isHere ? $"Factures : {Ui.Money(world.OpenBills)}" : $"Bientôt : {Ui.Money(world.MonthlyCharges)}";
        }
    }
}
