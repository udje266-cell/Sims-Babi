using System;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>En haut de la rue : les deux soldes à gauche, le lieu et l'heure à droite.</summary>
    public sealed class StreetBar
    {
        const float Height = 72f, Gap = 24f, Side = 36f, Longest = 460f;

        readonly RectTransform cash, where, split, wave, sky;
        readonly Graphic pin;
        const float PlaceSeconds = 5f;
        float placeUntil;
        readonly Text money, saved, place, time, day, bill;
        readonly Image skyIcon;
        readonly GameObject billPanel;
        string shown = "";

        /// <param name="openBills">Ouvre les factures, d'un appui sur la pastille rouge.</param>
        public StreetBar(Transform parent, Action openBills)
        {
            cash = Ui.Capsule(parent, new Vector2(0f, 1f), new Vector2(Ui.Margin + SettingsButton.Space, -16f), new Vector2(300f, Height), "Argent");
            SettingsButton.Add(parent, Height);
            Ui.Icon(cash, new Rect(Gap, 18f, Side, Side), "argent", Ui.Accent);
            money = Ui.Label(cash, new Rect(Gap + Side + 12f, 0f, 300f, Height), "", Ui.Body);
            split = Line(cash);
            wave = Ui.Icon(cash, new Rect(0f, 18f, Side, Side), "crabe").rectTransform;
            wave.GetComponent<Image>().color = PhoneScreen.ColorOf("vague");
            saved = Ui.Label(cash, new Rect(0f, 0f, 300f, Height), "", Ui.Body);

            where = Ui.Capsule(parent, Vector2.one, new Vector2(-Ui.Margin, -16f), new Vector2(500f, Height), "Lieu et heure");
            where.gameObject.AddComponent<UnderPhone>();
            pin = Ui.Icon(where, new Rect(Gap, 18f, Side, Side), "carte", Ui.Accent);
            place = Ui.Label(where, new Rect(Gap + Side + 12f, 0f, Longest, Height), "", Ui.Body);
            skyIcon = Ui.Icon(where, new Rect(0f, 18f, Side, Side), "soleil");
            sky = skyIcon.rectTransform;
            time = Ui.Label(where, new Rect(0f, 0f, 90f, Height), "", Ui.Body + 2);
            day = Ui.Label(where, new Rect(0f, 0f, 74f, Height), "", Ui.Small, Ui.Muted);

            RectTransform due = Ui.Anchored(parent, new Vector2(0f, 1f), new Vector2(Ui.Margin, -98f), new Vector2(360f, 54f), Ui.Red, "À payer");
            billPanel = due.gameObject;
            bill = Ui.Label(due, new Rect(24f, 0f, 326f, 54f), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(due, new Rect(0f, -10f, 360f, 74f), Color.clear), openBills);
        }

        static RectTransform Line(Transform parent) => Ui.Box(parent, new Rect(0f, 20f, 2f, Height - 40f), Daylight.Track, "_rond").rectTransform;

        public void ShowPlace(string name)
        {
            place.fontSize = Ui.Body;
            place.text = name;
            placeUntil = Time.unscaledTime + PlaceSeconds;
            Ui.Fit(place);
            shown = "";
        }

        /// <param name="isFull">Le menu est ouvert : tout se montre, le compte La Vague et le lieu aussi.</param>
        /// <param name="isDriving">Au volant, seul le nom d'un nouveau quartier passe un instant.</param>
        public void Tick(World world, GameClock now, bool isFull = true, bool isDriving = false)
        {
            bool withPlace = isFull || Time.unscaledTime < placeUntil, isWhere = withPlace || !isDriving, isCash = isFull || !isDriving;
            if (where.gameObject.activeSelf != isWhere) where.gameObject.SetActive(isWhere);
            // Au volant, la petite carte tient le coin : le nom passe à sa gauche.
            where.anchoredPosition = new Vector2(-Ui.Margin - (isDriving ? Gps.DrivingWidth + 12f : 0f), where.anchoredPosition.y);
            if (cash.gameObject.activeSelf != isCash) cash.gameObject.SetActive(isCash);
            time.text = now.TimeLabel;
            day.text = now.DayLabel;
            bool isDay = now.HourOfDay >= 6f && now.HourOfDay < 18.5f, isCut = world != null && world.IsBlackout;
            skyIcon.sprite = Ui.Sprite(isCut ? "coupure" : isDay ? "soleil" : "lune");
            skyIcon.color = isCut ? Daylight.Red : isDay ? Daylight.Amber : Daylight.Ink;
            if (world == null) return;
            money.text = Ui.Money(world.Money);
            bool isOpen = isFull && world.Wave.IsOpen;
            if (isOpen) saved.text = Ui.Money(world.Wave.Total);
            // Les factures arrivées, ou en retard ; sinon, ce qui se paie dans les trois dernières heures du mois.
            bool isLate = world.Debt > 0, isHere = world.OpenBills > 0, isTomorrow = world.HasHome && world.MonthlyCharges > 0 && now.DaysToMonthEnd <= 3;
            if (billPanel.activeSelf != (isLate || isHere || isTomorrow)) billPanel.SetActive(isLate || isHere || isTomorrow);
            bill.text = isLate ? $"En retard : {Ui.Money(world.Debt)}" : isHere ? $"Factures : {Ui.Money(world.OpenBills)}" : $"Bientôt : {Ui.Money(world.MonthlyCharges)}";

            // Les pastilles épousent leur texte ; on ne les remesure que quand il change.
            string state = money.text + saved.text + isOpen + withPlace + place.text;
            if (state == shown) return;
            shown = state;
            float x = Gap + Side + 12f + money.preferredWidth;
            split.gameObject.SetActive(isOpen);
            wave.gameObject.SetActive(isOpen);
            saved.gameObject.SetActive(isOpen);
            if (isOpen)
            {
                x = Put(split, x + 20f) + 18f;
                x = Put(wave, x) + 10f;
                Put(saved.rectTransform, x);
                x += saved.preferredWidth;
            }
            cash.sizeDelta = new Vector2(x + Gap, Height);
            // Un petit écran garde de la place entre les deux pastilles.
            float room = Mathf.Min(Longest, Ui.Width - 2f * Ui.Margin - cash.sizeDelta.x - 340f), width = Mathf.Clamp(place.preferredWidth + 4f, 60f, Mathf.Max(120f, room));
            place.rectTransform.sizeDelta = new Vector2(width, Height);
            place.gameObject.SetActive(withPlace);
            pin.gameObject.SetActive(withPlace);
            x = withPlace ? Gap + Side + 12f + width + 22f : Gap;
            x = Put(sky, x) + 12f;
            x = Put(time.rectTransform, x) + 4f;
            x = Put(day.rectTransform, x);
            where.sizeDelta = new Vector2(x + 6f, Height);
        }

        /// <summary>Pose l'élément à cette distance du bord gauche ; renvoie son bord droit.</summary>
        static float Put(RectTransform item, float x)
        {
            item.anchoredPosition = new Vector2(x, item.anchoredPosition.y);
            return x + item.sizeDelta.x;
        }
    }

    /// <summary>
    /// En bas à gauche de la rue : le visage du joueur et ses cinq besoins. La vessie s'ajoute quand elle presse.
    /// Toucher la carte montre ou cache les noms.
    /// </summary>
    public sealed class NeedCard
    {
        public const float Height = 156f;
        const float Face = 124f, Pad = 16f, BarWidth = 72f, Urgent = 40f;
        static readonly NeedType[] Order = { NeedType.Hunger, NeedType.Energy, NeedType.Hygiene, NeedType.Social, NeedType.Fun, NeedType.Bladder };
        static readonly string[] Icons = { "faim", "lit", "douche", "groupe", "humeur", "vessie" };

        readonly RectTransform card;
        readonly RectTransform[] columns = new RectTransform[Order.Length];
        readonly Image[] icons = new Image[Order.Length], bars = new Image[Order.Length];
        readonly Text[] names = new Text[Order.Length];
        readonly RawImage photo;
        readonly RectTransform touch;
        readonly float start;
        bool isNamed, isPressing, isLaidOut;

        public float Width => card.sizeDelta.x;
        public float Bottom => card.anchoredPosition.y;

        public NeedCard(Transform parent, Texture face, bool isNarrow)
        {
            card = Ui.Anchored(parent, Vector2.zero, new Vector2(Ui.Margin, isNarrow ? 144f : 16f), new Vector2(500f, Height), Ui.Panel, "Besoins");
            start = isNarrow ? Pad : Pad + Face + Pad;
            if (!isNarrow)
            {
                Image frame = Ui.Box(card, new Rect(Pad, Pad, Face, Face), new Color(0.93f, 0.72f, 0.36f), "_rond");
                photo = Ui.Place(Ui.Rect(frame.transform, "Visage"), new Rect(0f, 0f, Face, Face)).gameObject.AddComponent<RoundPhoto>();
                photo.raycastTarget = false;
                ShowFace(face);
            }
            for (int i = 0; i < Order.Length; i++)
            {
                columns[i] = Ui.Place(Ui.Rect(card, "Besoin"), new Rect(0f, 0f, 110f, Height));
                icons[i] = Ui.Icon(columns[i], new Rect(0f, 0f, 42f, 42f), Icons[i]);
                Bar(Daylight.Track);
                bars[i] = Bar(Daylight.Blue);
                names[i] = Ui.Label(columns[i], new Rect(0f, 104f, 110f, 36f), Needs.Label(Order[i]), Ui.Small, null, TextAnchor.MiddleCenter);

                Image Bar(Color color)
                {
                    Image bar = Ui.Box(columns[i], new Rect(0f, 0f, BarWidth, 12f), color);
                    bar.pixelsPerUnitMultiplier = 8f;
                    return bar;
                }
            }
            Image zone = Ui.Box(card, new Rect(0f, 0f, 500f, Height), Color.clear);
            touch = zone.rectTransform;
            Ui.MakeClickable(zone, () =>
            {
                isNamed = !isNamed;
                isLaidOut = false;
            });
        }

        public void ShowFace(Texture face)
        {
            if (photo == null) return;
            photo.texture = face;
            photo.enabled = face != null;
        }

        public void Show(bool isVisible)
        {
            if (card.gameObject.activeSelf != isVisible) card.gameObject.SetActive(isVisible);
        }

        void Layout()
        {
            isLaidOut = true;
            float step = isNamed ? 112f : 86f, top = isNamed ? 24f : 40f;
            int count = isPressing ? Order.Length : Order.Length - 1;
            for (int i = 0; i < Order.Length; i++)
            {
                columns[i].gameObject.SetActive(i < count);
                columns[i].anchoredPosition = new Vector2(start + i * step, 0f);
                icons[i].rectTransform.anchoredPosition = new Vector2((step - 42f) / 2f, -top);
                foreach (Transform child in columns[i])
                    if (child != icons[i].transform && child != names[i].transform)
                        ((RectTransform)child).anchoredPosition = new Vector2((step - BarWidth) / 2f, -top - 54f);
                names[i].gameObject.SetActive(isNamed);
                names[i].rectTransform.sizeDelta = new Vector2(step, 36f);
            }
            card.sizeDelta = touch.sizeDelta = new Vector2(start + count * step + Pad, Height);
        }

        public void Tick(World world)
        {
            Needs needs = world.Player.Needs;
            bool presses = needs[NeedType.Bladder] < Urgent;
            if (presses != isPressing) isLaidOut = false;
            isPressing = presses;
            if (!isLaidOut) Layout();
            for (int i = 0; i < Order.Length; i++)
            {
                float value = needs[Order[i]];
                bars[i].color = Daylight.Level(value);
                // En dessous de sa hauteur, le bout arrondi se déformerait.
                bars[i].rectTransform.sizeDelta = new Vector2(Mathf.Max(12f, BarWidth * value / Needs.Max), 12f);
                icons[i].color = value < 25f ? Daylight.Red : Daylight.Ink;
            }
        }
    }
}
