using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// L'appli Factures, demandée par le créateur : l'électricité, l'eau et le loyer arrivent ici chaque mois, et se paient d'un appui.
    /// Sans rien faire, elles se paient seules le dernier jour. Les règles sont dans Core/Bills.cs.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color BillsColor = new Color(0.9f, 0.45f, 0.08f);

        /// <summary>Ce qu'il y a à payer, pour la pastille de l'appli.</summary>
        int BillsToPay
        {
            get
            {
                int count = 0;
                foreach (HomeBill bill in world.Bills)
                    if (bill.state != BillState.Paid) count++;
                return count;
            }
        }

        string BillsState
        {
            get
            {
                string state = $"{world.UtilityBill} {world.Rent} {world.Clock.Day}";
                foreach (HomeBill bill in world.Bills) state += $" {(int)bill.state}{bill.month}{bill.Total}";
                return state;
            }
        }

        /// <summary>Depuis la pastille rouge en haut de l'écran. Un téléphone à touches n'a pas d'applications : il montre son accueil.</summary>
        public void OpenBills()
        {
            if (Phone.Handset == null) shop.SetActive(true);
            else if (IsBrick || !Phone.HasSim) Open(ShowHome);
            else
            {
                Open(ShowHome);
                Go(ShowBills);
            }
        }

        void ShowBills()
        {
            Head("Factures");
            StartSheet("factures");
            int month = (world.Clock.Day - 1) / GameClock.DaysPerMonth;
            var late = new List<HomeBill>();
            var mine = new List<HomeBill>();
            foreach (HomeBill bill in world.Bills)
                if (bill.state == BillState.Late) late.Add(bill);
                else if (bill.month == month) mine.Add(bill);

            if (world.Debt > 0)
            {
                SheetNote($"En retard : {HomeBill.InterestPercent} % de plus tous les {HomeBill.InterestDays} jours. Après deux mois, c'est coupé" + (world.Rent > 0 ? ", et le propriétaire reprend le logement." : "."), Ui.Warning);
                bool canPay = world.Funds >= world.Debt;
                SheetButton(canPay ? $"Tout régler, {Ui.Money(world.Debt)}" : $"Il te manque {Ui.Money(world.Debt - world.Funds)}", Ui.Accent, canPay ? () => client.Do(ActionKind.PayDebt) : (Action)null);
                foreach (HomeBill bill in late) AddBill(bill, true);
            }
            SheetTitle(GameClock.NameOfMonth(month));
            if (mine.Count > 0)
            {
                foreach (HomeBill bill in mine) AddBill(bill, true);
                if (world.OpenBills > 0) SheetNote($"Sans rien faire, elles se paient seules dans {GameClock.RealTime(world.Clock.DaysToMonthEnd)} : La Vague d'abord, puis le liquide.");
            }
            else if (world.Rent + world.UtilityBill == 0) SheetNote("On t'héberge : tu n'as rien à payer.");
            else
            {
                SheetNote($"Elles arrivent dans {GameClock.RealTime(Mathf.Max(1, World.BillDay - world.Clock.DayOfMonth))}. Pour l'instant, compte :");
                foreach ((BillKind kind, int amount) in new[] { (BillKind.Power, world.PowerCharge), (BillKind.Water, world.WaterCharge), (BillKind.Rent, world.Rent) })
                    if (amount > 0) AddBill(new HomeBill { kind = kind, amount = amount, month = month }, false);
            }
            if (world.IsOwner) SheetNote("Tu es chez toi : pas de loyer.", Ui.Gain);

            var months = new List<int>();
            for (int i = world.Bills.Count - 1; i >= 0; i--)
                if (world.Bills[i].month < month && world.Bills[i].state == BillState.Paid && !months.Contains(world.Bills[i].month)) months.Add(world.Bills[i].month);
            if (months.Count > 0) SheetTitle("Déjà payé");
            foreach (int one in months)
            {
                int total = 0;
                foreach (HomeBill bill in world.Bills)
                    if (bill.month == one && bill.state == BillState.Paid) total += bill.Total;
                SheetLine(GameClock.NameOfMonth(one), Ui.Money(total));
            }
            EndSheet();
        }

        /// <summary>Une facture : qui l'envoie, ce que l'on a consommé, le montant, et son bouton.</summary>
        void AddBill(HomeBill bill, bool isSent)
        {
            string problem = world.WhyCannotPay(bill);
            bool isPaid = bill.state == BillState.Paid, isLate = bill.state == BillState.Late, hasButton = isSent && !isPaid && problem == null, hasNote = isSent && !isPaid && problem != null;
            float tall = 118f + (hasButton ? Ui.Touch + 14f : hasNote ? 46f : 0f);
            Transform card = Ui.Box(sheet, new Rect(Pad, at, Column, tall), Ui.Card).transform;
            Ui.Icon(Ui.Box(card, new Rect(16f, 22f, 72f, 72f), TintOf(bill.kind), "_rond").transform, new Rect(17f, 17f, 38f, 38f), bill.Icon, Color.white);
            const float money = 170f;
            PaperCard.Shrink(Ui.Label(card, new Rect(104f, 14f, Column - 104f - money - 18f, 46f), bill.Name, Ui.Body));
            PaperCard.Shrink(Ui.Label(card, new Rect(104f, 60f, Column - 122f, 38f), isLate ? bill.MonthName + (bill.interest > 0 ? $", {Ui.Money(bill.interest)} d'intérêts" : ", en retard") : bill.kind == BillKind.Rent ? bill.Sender : $"{bill.Sender}, {bill.Use}", Ui.Small, isLate ? Ui.Warning : Ui.Muted));
            PaperCard.Shrink(Ui.Label(card, new Rect(Column - money - 16f, 14f, money, 46f), Ui.Money(bill.Total), Ui.Body, isPaid ? Ui.Gain : isLate ? Ui.Warning : (Color?)null, TextAnchor.MiddleRight));
            if (isPaid) Ui.Icon(card, new Rect(Column - 52f, 64f, 32f, 32f), "ok", Ui.Gain);
            int value = (int)bill.kind + 4 * bill.month;
            if (hasButton) Ui.Button(card, new Rect(14f, 112f, Column - 28f, Ui.Touch), "Payer", Ui.Accent, () => client.Do(ActionKind.PayBill, "", value), Ui.Body);
            else if (hasNote) Ui.Label(card, new Rect(20f, 108f, Column - 40f, 40f), problem, Ui.Small, Ui.GoldEdge);
            at += tall + 10f;
        }

        static Color TintOf(BillKind kind) => kind == BillKind.Power ? new Color(0.93f, 0.62f, 0.05f) : kind == BillKind.Water ? new Color(0.1f, 0.5f, 0.85f) : new Color(0.486f, 0.227f, 0.929f);
    }
}
