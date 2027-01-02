using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Mes factures : loyer, électricité et eau, chacune sur son papier. On les paie une par une, ou on les laisse partir seules à la fin du mois.
    /// S'ouvre depuis la boîte aux lettres, la pastille rouge, le budget et UrImmobilier. Les règles sont dans Core/Bills.cs.
    /// </summary>
    public sealed class BillsScreen
    {
        const float Width = 1180f, Height = 800f, Head = 92f, Pad = 24f, Gap = 16f, Each = (Width - 2f * Pad - 2f * Gap) / 3f, Tall = 424f;

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform panel;

        /// <summary>Le courrier des éditeurs, quand il y en a.</summary>
        readonly Action openMail;
        string drawn = "";

        public bool IsOpen => panel.gameObject.activeSelf;

        public BillsScreen(Transform parent, OnlineClient client, Action openMail = null)
        {
            this.client = client;
            this.openMail = openMail;
            world = client.World;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(Width, Height), Ui.Window, "Mes factures");
            panel.gameObject.SetActive(false);
        }

        public void Open()
        {
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        public void Close() => panel.gameObject.SetActive(false);

        public void Tick()
        {
            if (IsOpen && drawn != State) Draw();
        }

        /// <summary>A-t-il un livre parti par la poste, ou une réponse d'éditeur ?</summary>
        bool HasMail
        {
            get
            {
                foreach (Work work in world.Arts.Works)
                    if (work.stage == WorkStage.Printed || work.isByPost || work.word.Length > 0) return true;
                return false;
            }
        }

        string State
        {
            get
            {
                string state = $"{world.Funds} {world.Debt} {world.Clock.Day} {world.UtilityBill} {world.Rent}";
                foreach (Bill bill in world.Bills) state += $" {(int)bill.state}{bill.month}{bill.amount}";
                return state;
            }
        }

        void Draw()
        {
            drawn = State;
            Ui.Clear(panel);
            Ui.Icon(panel, new Rect(26f, 20f, 50f, 50f), "papier", Ui.Accent);
            Ui.Label(panel, new Rect(92f, 0f, 500f, Head), "Mes factures", Ui.Heading);
            PaperCard.Shrink(Ui.Label(panel, new Rect(560f, 0f, Width - 560f - Ui.Touch - 30f, Head), $"Tu as {Ui.Money(world.Funds)}", Ui.Small, Ui.Muted, TextAnchor.MiddleRight));
            Ui.CloseButton(panel, Width, Close);

            int month = (world.Clock.Day - 1) / GameClock.DaysPerMonth;
            bool isHere = false;
            foreach (Bill bill in world.Bills)
                if (bill.month == month) isHere = true;
            float x = Pad;
            foreach (BillKind kind in new[] { BillKind.Power, BillKind.Water, BillKind.Rent })
            {
                // Une facture en retard passe devant celle du mois.
                Bill shown = null;
                foreach (Bill bill in world.Bills)
                    if (bill.kind == kind && (bill.state == BillState.Late && (shown == null || shown.state != BillState.Late) || bill.month == month && shown == null)) shown = bill;
                int amount = kind == BillKind.Power ? world.PowerCharge : kind == BillKind.Water ? world.WaterCharge : world.Rent;
                Paper(x, shown ?? new Bill { kind = kind, amount = amount, month = month }, shown != null);
                x += Each + Gap;
            }

            float y = Head + 12f + Tall + 18f;
            string word = world.Debt > 0 ? $"En retard : {Ui.Money(world.Debt)}. Après deux mois, c'est coupé" + (world.Rent > 0 ? ", et le propriétaire reprend le logement." : ".")
                : isHere ? $"Sans rien faire, elles se paient seules dans {GameClock.RealTime(world.Clock.DaysToMonthEnd)}, sur La Vague puis en liquide."
                : $"Elles arrivent dans {GameClock.RealTime(Mathf.Max(1, World.BillDay - world.Clock.DayOfMonth))}. Voici ce qu'elles seraient aujourd'hui.";
            Ui.Label(panel, new Rect(Pad + 6f, y, Width - 2f * Pad - 12f, 64f), word, Ui.Small, world.Debt > 0 ? Ui.Warning : Ui.Muted, TextAnchor.UpperLeft);
            y += 70f;
            History(y, month);

            float foot = Height - Pad - Ui.Touch, left = Pad;
            if (world.Debt > 0)
            {
                bool canPay = world.Funds >= world.Debt;
                Ui.Button(panel, new Rect(left, foot, 2f * Each + Gap, Ui.Touch), $"Tout régler, {Ui.Money(world.Debt)}", canPay ? Ui.Accent : Ui.Disabled, canPay ? () => client.Do(ActionKind.PayDebt) : (Action)null, Ui.Body);
                left += 2f * (Each + Gap);
            }
            if (openMail != null && HasMail)
                Ui.Button(panel, new Rect(left, foot, Each, Ui.Touch), "Courrier des éditeurs", Ui.Card, () =>
                {
                    Close();
                    openMail();
                }, Ui.Body);
        }

        /// <summary>Un papier : qui l'envoie, ce que l'on a consommé, le montant, et où l'on en est.</summary>
        void Paper(float x, Bill bill, bool isSent)
        {
            Transform card = Ui.Box(panel, new Rect(x, Head + 12f, Each, Tall), Ui.Card).transform;
            Ui.Icon(card, new Rect(24f, 26f, 56f, 56f), bill.Icon, Ui.GoldEdge);
            PaperCard.Shrink(Ui.Label(card, new Rect(96f, 16f, Each - 116f, 46f), bill.Name, Ui.Body));
            bool isNone = bill.amount == 0;
            string sender = bill.kind == BillKind.Rent && world.IsOwner ? "Tu es chez toi" : bill.Sender;
            PaperCard.Shrink(Ui.Label(card, new Rect(96f, 58f, Each - 116f, 38f), sender, Ui.Small, Ui.Muted));
            if (isNone)
            {
                Ui.Label(card, new Rect(24f, 130f, Each - 48f, 130f), bill.kind != BillKind.Rent ? "On t'héberge : rien à payer." : world.IsOwner ? "Pas de loyer." : "On t'héberge : pas de loyer.", Ui.Body, Ui.Muted, TextAnchor.UpperLeft);
                return;
            }
            void Line(float y, string name, string value)
            {
                Ui.Label(card, new Rect(24f, y, 150f, 40f), name, Ui.Small, Ui.Muted);
                PaperCard.Shrink(Ui.Label(card, new Rect(150f, y, Each - 174f, 40f), value, Ui.Small, null, TextAnchor.MiddleRight));
            }
            Line(112f, "Mois", bill.MonthName);
            Line(152f, bill.kind == BillKind.Rent ? "Pour" : "Consommé", bill.Use);
            PaperCard.Shrink(Ui.Label(card, new Rect(24f, 204f, Each - 48f, 62f), Ui.Money(bill.amount), 40, bill.state == BillState.Late ? Ui.Warning : (Color?)null));
            var place = new Rect(20f, Tall - Ui.Touch - 20f, Each - 40f, Ui.Touch);
            if (!isSent || bill.state == BillState.Paid)
            {
                Ui.Label(card, place, isSent ? "Payée" : "Pas encore arrivée", Ui.Body, isSent ? Ui.Gain : Ui.Muted, TextAnchor.MiddleCenter);
                return;
            }
            string problem = world.WhyCannotPay(bill);
            Ui.Label(card, new Rect(24f, 262f, Each - 48f, 38f), problem ?? (bill.state == BillState.Late ? "En retard" : "À payer"), Ui.Small, bill.state == BillState.Late || problem != null ? Ui.Warning : Ui.GoldEdge);
            int value = (int)bill.kind + 4 * bill.month;
            Ui.Button(card, place, "Payer", problem == null ? Ui.Accent : Ui.Disabled, problem == null ? () => client.Do(ActionKind.PayBill, "", value) : (Action)null, Ui.Body);
        }

        /// <summary>Les mois d'avant, un par ligne.</summary>
        void History(float y, int month)
        {
            var months = new List<int>();
            for (int i = world.Bills.Count - 1; i >= 0 && months.Count < 2; i--)
                if (world.Bills[i].month < month && !months.Contains(world.Bills[i].month)) months.Add(world.Bills[i].month);
            foreach (int one in months)
            {
                int total = 0, late = 0;
                foreach (Bill bill in world.Bills)
                {
                    if (bill.month != one) continue;
                    total += bill.amount;
                    if (bill.state == BillState.Late) late++;
                }
                Ui.Label(panel, new Rect(Pad + 6f, y, 400f, 40f), GameClock.NameOfMonth(one), Ui.Small, Ui.Muted);
                Ui.Label(panel, new Rect(Width - Pad - 606f, y, 600f, 40f), Ui.Money(total) + (late == 0 ? ", payé" : late == 1 ? ", une en retard" : $", {late} en retard"), Ui.Small, late == 0 ? Ui.Gain : Ui.Warning, TextAnchor.MiddleRight);
                y += 40f;
            }
        }
    }
}
