using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La Vague, forfaits et crédit, sur le téléphone du jeu.</summary>
    public sealed partial class PhoneScreen
    {
        int sendAmount;
        bool isAsking;

        Wave Wave => world.Wave;

        // ---------------------------------------------------------------- La Vague

        void ShowWave()
        {
            Head("La Vague", ColorOf("vague"));
            Ui.Icon(page, new Rect(Inside - 78f, 14f, 56f, 56f), "crabe");
            Glass card = Ui.Pane(page, new Rect(Pad, TitleHeight + 4f, Column, 124f), ColorOf("vague"), 30f, Color.clear);
            Ui.Label(card.transform, new Rect(24f, 8f, Column - 48f, 36f), Wave.IsBlocked ? "Compte bloqué pour vérification" : Wave.Slogan, Ui.Small);
            Ui.Label(card.transform, new Rect(24f, 44f, Column - 48f, 64f), Ui.Money(Wave.Balance), Ui.Title);

            float half = (Column - 10f) / 2f, y = TitleHeight + 138f;
            Ui.Button(page, new Rect(Pad, y, half, Ui.Touch), "Envoyer", Ui.Accent, () => Pick(false), Ui.Body);
            Ui.Button(page, new Rect(Pad + half + 10f, y, half, Ui.Touch), "Demander", Ui.Card, () => Pick(true), Ui.Body);
            y += Ui.Touch + 10f;
            float third = (Column - 20f) / 3f;
            Ui.Button(page, new Rect(Pad, y, third, Ui.Touch), "Payer", Ui.Card, () => Go(ShowQrHelp), Ui.Small);
            Ui.Button(page, new Rect(Pad + third + 10f, y, third, Ui.Touch), "Tontine", client.CircleHost.Length > 0 && Mine == null ? Ui.Gold : Ui.Card, () => Go(ShowTontines), Ui.Small);
            Ui.Button(page, new Rect(Pad + 2f * (third + 10f), y, third, Ui.Touch), "Réglages", Ui.Card, () => Go(ShowWaveSettings), Ui.Small);
            y += Ui.Touch + 8f;

            Ui.Label(page, new Rect(Pad + 6f, y, Column, 40f), "Historique", Ui.Small, Ui.Muted);
            y += 40f;
            IReadOnlyList<WaveEntry> history = Wave.History;
            if (history.Count == 0)
                Ui.Label(page, new Rect(30f, y + 20f, Inside - 60f, 160f), "Dépose du liquide chez un agent La Vague, dans la rue.", Ui.Small, Ui.Muted, TextAnchor.UpperCenter);
            const float step = Ui.Touch + 6f;
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, Height - 2f * Edge - StatusHeight - y - 8f), new Vector2(Inside, history.Count * step));
            for (int i = 0; i < history.Count; i++)
            {
                WaveEntry entry = history[i];
                Image row = Ui.Box(list, new Rect(Pad, i * step, Column, step - 6f), Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    receipt = entry.id;
                    Go(ShowReceipt);
                });
                Ui.Label(row.transform, new Rect(16f, 10f, Column - 32f, 38f), entry.label, Ui.Small, entry.isCanceled ? Ui.Muted : Color.white);
                Ui.Label(row.transform, new Rect(16f, 46f, 150f, 36f), new GameClock(entry.at).TimeLabel, Ui.Small, Ui.Muted);
                Ui.Label(row.transform, new Rect(Column - 226f, 46f, 210f, 36f), Signed(entry.amount), Ui.Small, entry.amount > 0 ? Ui.Gain : Color.white, TextAnchor.MiddleRight);
            }
        }

        static string Signed(int amount) => (amount > 0 ? "+" : "−") + Ui.Money(Mathf.Abs(amount));

        int receipt;

        void ShowReceipt()
        {
            WaveEntry entry = null;
            foreach (WaveEntry candidate in Wave.History)
                if (candidate.id == receipt) entry = candidate;
            Head("Reçu", ColorOf("vague"));
            if (entry == null) return;
            var moment = new GameClock(entry.at);
            float y = TitleHeight + 24f;
            void Line(string label, string value, Color? color = null)
            {
                Ui.Label(page, new Rect(Pad + 6f, y, Column, 38f), label, Ui.Small, Ui.Muted);
                Ui.Label(page, new Rect(Pad + 6f, y + 34f, Column, 48f), value, Ui.Body, color);
                y += 96f;
            }
            Line("Opération", entry.label);
            Line("Montant", Signed(entry.amount), entry.amount > 0 ? Ui.Gain : Color.white);
            if (entry.fee > 0) Line("Dont frais", Ui.Money(entry.fee));
            Line("Date", $"{moment.DateLabel}, {moment.TimeLabel}");
            Line("Numéro du reçu", $"LV-{entry.id:00000}");
            if (entry.isCanceled) Ui.Label(page, new Rect(Pad + 6f, y, Column, 44f), "Envoi annulé", Ui.Body, Ui.Warning);
            else if (Wave.CanCancel(entry))
                Ui.Button(page, new Rect(Pad, Height - 2f * Edge - StatusHeight - Ui.Touch - 20f, Column, Ui.Touch), "Annuler cet envoi", Ui.Red, () =>
                {
                    client.Do(ActionKind.CancelSend, "", entry.id);
                    BackTo(ShowWave);
                }, Ui.Body);
        }

        void ShowQrHelp()
        {
            Head("Payer", ColorOf("vague"));
            Image code = Ui.Icon(page, new Rect((Inside - 230f) / 2f, TitleHeight + 50f, 230f, 230f), "qr");
            code.color = Color.white;
            Ui.Label(page, new Rect(30f, TitleHeight + 310f, Inside - 60f, 220f),
                "Au maquis, choisis « La Vague » sur la carte : le code se scanne tout seul.\n\nLoyer, factures et études se paient aussi d'ici, sans frais.", Ui.Small, Ui.Muted, TextAnchor.UpperCenter);
        }

        void ShowWaveSettings()
        {
            Head("Réglages", ColorOf("vague"));
            float y = TitleHeight + 16f, half = (Column - 10f) / 2f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 40f), "Recevoir mon salaire", Ui.Body);
            Ui.Tab(page, new Rect(Pad, y + 48f, half, Ui.Touch), "En liquide", !Wave.GetsSalary, () => client.Do(ActionKind.ChooseSalary, "", 0));
            Ui.Tab(page, new Rect(Pad + half + 10f, y + 48f, half, Ui.Touch), "La Vague", Wave.GetsSalary, () => client.Do(ActionKind.ChooseSalary, "", 1));
            y += 176f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 40f), "Plafond du mois", Ui.Body);
            Ui.Bar(page, new Rect(Pad + 6f, y + 52f, Column - 12f, 22f), 1f - Wave.CeilingLeft / (float)Wave.Ceiling, ColorOf("vague"));
            Ui.Label(page, new Rect(Pad + 6f, y + 82f, Column, 40f), $"Reste {Ui.Money(Wave.CeilingLeft)}", Ui.Small, Ui.Muted);
            Ui.Label(page, new Rect(Pad + 6f, y + 130f, Column, 140f),
                Wave.IsVerified ? "Compte vérifié." : $"Fais vérifier ton compte dans une agence : le plafond passe à {Ui.Money(Wave.VerifiedCeiling)}.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            // Cette ligne n'apparaît qu'à ceux qui ont de l'argent à cacher.
            if (world.DirtyMoney == 0 && !Wave.HasFront) return;
            Ui.Button(page, new Rect(Pad, Height - 2f * Edge - StatusHeight - Ui.Touch - 20f, Column, Ui.Touch), "Numéro masqué", Ui.Card, () => Go(ShowLaundering), Ui.Body, "alerte");
        }

        // ---------------------------------------------------------------- Envoyer et demander

        void Pick(bool asking)
        {
            isAsking = asking;
            Go(ShowPayees);
        }

        void ShowPayees() => AddContacts(isAsking ? "Demander à" : "Envoyer à", ColorOf("vague"), NoFriends, NumberOf, _ => "", friend =>
        {
            if (!friend.HasPhone) return;
            chosenId = friend.Id;
            StartSend(isAsking);
        });

        void StartSend(bool asking)
        {
            isAsking = asking;
            sendAmount = 0;
            Go(ShowAmount);
        }

        void ShowAmount()
        {
            Head(isAsking ? "Combien demander ?" : "Combien envoyer ?", ColorOf("vague"));
            Text amount = Ui.Label(page, new Rect(Pad, TitleHeight + 10f, Column, 80f), Ui.Money(sendAmount), 52, null, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(Pad, TitleHeight + 88f, Column, 40f), $"Solde : {Ui.Money(Wave.Balance)}", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            Keypad(TitleHeight + 140f, amount, () => sendAmount, value => sendAmount = value);
            Ui.Button(page, new Rect(Pad, Height - 2f * Edge - StatusHeight - Ui.Touch - 12f, Column, Ui.Touch), "Continuer", Ui.Accent, () =>
            {
                if (sendAmount > 0) Go(ShowConfirm);
            }, Ui.Body);
        }

        /// <summary>Clavier de chiffres : pas besoin de celui du vrai téléphone, qui cacherait le jeu.</summary>
        void Keypad(float top, Text shown, Func<int> get, Action<int> set)
        {
            const float gap = 8f, width = (Column - 2f * gap) / 3f, height = 92f;
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "000", "0", "<" };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var area = new Rect(Pad + i % 3 * (width + gap), top + i / 3 * (height + gap), width, height);
                Ui.Button(page, area, key == "<" ? null : key, Ui.Card, () =>
                {
                    long value = get();
                    value = key == "<" ? value / 10 : key == "000" ? value * 1000 : value * 10 + int.Parse(key);
                    if (value > Wave.VerifiedCeiling) return;
                    set((int)value);
                    shown.text = Ui.Money((int)value);
                }, Ui.Heading, key == "<" ? "precedent" : null);
            }
        }

        void ShowConfirm()
        {
            Friend friend = Chosen;
            Head(isAsking ? "Demander" : "Envoyer", ColorOf("vague"));
            if (friend == null) return;
            // Le nom d'abord : c'est lui qu'il faut vérifier.
            Ui.Box(page, new Rect((Inside - 96f) / 2f, TitleHeight + 24f, 96f, 96f), ColorOf(friend.OperatorId), "_rond");
            Ui.Label(page, new Rect((Inside - 96f) / 2f, TitleHeight + 24f, 96f, 96f), friend.Name.Substring(0, 1).ToUpperInvariant(), Ui.Title, null, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(Pad, TitleHeight + 126f, Column, 56f), friend.Name, 38, null, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(Pad, TitleHeight + 180f, Column, 40f), friend.Number, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            int fee = isAsking ? 0 : Wave.FeeOf(sendAmount);
            float y = TitleHeight + 244f;
            void Line(string label, string value, int size, Color? color = null)
            {
                Ui.Label(page, new Rect(Pad + 10f, y, 180f, 48f), label, Ui.Small, Ui.Muted);
                Ui.Label(page, new Rect(Pad + 130f, y, Column - 140f, 48f), value, size, color, TextAnchor.MiddleRight);
                y += 54f;
            }
            Line(isAsking ? "Demandé" : "Montant reçu", Ui.Money(sendAmount), Ui.Heading);
            if (!isAsking)
            {
                Line($"Frais, {Wave.FeePercent} %", Ui.Money(fee), Ui.Body);
                Line("Tu paies", Ui.Money(sendAmount + fee), Ui.Heading, Ui.GoldEdge);
            }
            string problem = isAsking ? null : Wave.WhyCannotSend(sendAmount);
            Ui.Label(page, new Rect(Pad + 10f, y + 8f, Column - 20f, 110f), problem ?? (isAsking ? "Ton ami reçoit un message et choisit." : "Annulable pendant cinq minutes, si l'argent n'est pas dépensé."),
                Ui.Small, problem != null ? Ui.Warning : Ui.Muted, TextAnchor.UpperLeft);
            Action confirm = () =>
            {
                client.Do(isAsking ? ActionKind.AskMoney : ActionKind.SendMoney, friend.Id, sendAmount);
                // La page change aussitôt : un double appui ne peut pas payer deux fois.
                path.Clear();
                path.Add(ShowHome);
                Go(ShowWave);
            };
            Ui.Button(page, new Rect(Pad, Height - 2f * Edge - StatusHeight - Ui.Touch - 12f, Column, Ui.Touch), isAsking ? "Demander" : "Envoyer",
                problem == null ? Ui.Accent : Ui.Disabled, problem == null ? confirm : null, Ui.Heading);
        }

        // ---------------------------------------------------------------- Mon réseau

        void ShowNetwork()
        {
            SimCard sim = Phone.Sim;
            Head("Mon réseau", ColorOf(sim.operatorId));
            float y = TitleHeight + 4f, half = (Column - 10f) / 2f;
            if (Phone.Sims.Count > 1)
            {
                for (int i = 0; i < Phone.Sims.Count; i++)
                {
                    int index = i;
                    SimCard card = Phone.Sims[i];
                    Ui.Tab(page, new Rect(Pad + i * (half + 10f), y, half, 88f), card.Operator.Name, card == sim, () => client.Do(ActionKind.SelectSim, "", index));
                }
                y += 98f;
            }
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 44f), sim.number, 32);
            Ui.Label(page, new Rect(Pad + 6f, y + 44f, Column, 38f), sim.Operator.Slogan, Ui.Small, Ui.Muted);
            y += 94f;

            double left = sim.validUntil - world.Clock.TotalMinutes;
            string length = left > GameClock.MinutesPerDay ? $"{Math.Ceiling(left / GameClock.MinutesPerDay):0} jours" : $"{Math.Ceiling(left / 60.0):0} h";
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 40f), left > 0 ? $"Forfait, encore {length}" : "Pas de forfait", Ui.Small, left > 0 ? Ui.Gain : Ui.Warning);
            y += 44f;
            void Gauge(string icon, string name, Usage usage)
            {
                Image row = Ui.Box(page, new Rect(Pad, y, Column, 78f), Ui.Card);
                Ui.Icon(row.transform, new Rect(18f, 21f, 36f, 36f), icon);
                Ui.Label(row.transform, new Rect(68f, 4f, 170f, 38f), name, Ui.Small);
                Ui.Label(row.transform, new Rect(68f, 38f, Column - 84f, 36f), $"+ {Phone.FreeLeft(usage)} gratuits aujourd'hui", Ui.Small, Ui.Muted);
                Ui.Label(row.transform, new Rect(Column - 150f, 4f, 134f, 38f), Phone.PlanLeft(sim, usage).ToString(), Ui.Body, null, TextAnchor.MiddleRight);
                y += 84f;
            }
            Gauge("message", "Messages", Usage.Message);
            Gauge("telephone", "Minutes", Usage.Call);
            Gauge("reseau", "Mégaoctets", Usage.Data);
            Ui.Label(page, new Rect(Pad + 6f, y + 4f, Column, 44f), $"Crédit : {Ui.Money(sim.credit)}", Ui.Body);
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 12f;
            Ui.Button(page, new Rect(Pad, bottom, half, Ui.Touch), "Forfaits", Ui.Accent, () => Go(ShowPlans), Ui.Body);
            Ui.Button(page, new Rect(Pad + half + 10f, bottom, half, Ui.Touch), "Crédit", Ui.Card, () => Go(ShowCredit), Ui.Body);
        }

        int planDays = 1;

        void ShowPlans()
        {
            Operator seller = Phone.Sim.Operator;
            Head($"Forfaits {seller.Name}", ColorOf(seller.Id));
            var lengths = new List<int>();
            var plans = new List<Plan>();
            foreach (Plan plan in Plan.All)
            {
                if (plan.Operator != seller) continue;
                if (!lengths.Contains(plan.Days)) lengths.Add(plan.Days);
                if (plan.Days == planDays) plans.Add(plan);
            }
            float tab = (Column - 16f) / lengths.Count;
            for (int i = 0; i < lengths.Count; i++)
            {
                int days = lengths[i];
                string label = days == 1 ? "Jour" : days == GameClock.DaysPerMonth ? "Mois" : $"{days} jours";
                Ui.Tab(page, new Rect(Pad + i * (tab + 8f), TitleHeight, tab, Ui.Touch), label, days == planDays, () =>
                {
                    planDays = days;
                    Draw();
                });
            }
            for (int i = 0; i < plans.Count; i++)
            {
                Plan plan = plans[i];
                bool canPay = Wave.CanPay(plan.Price);
                Image row = Ui.Box(page, new Rect(Pad, TitleHeight + 104f + i * 126f, Column, 118f), canPay ? Ui.Card : Ui.Disabled);
                if (canPay)
                    Ui.MakeClickable(row, () =>
                    {
                        client.Do(ActionKind.BuyPlan, plan.Id, 1);
                        Back();
                    });
                Ui.Label(row.transform, new Rect(20f, 8f, 200f, 46f), plan.Name, 30);
                Ui.Label(row.transform, new Rect(Column - 190f, 8f, 170f, 46f), Ui.Money(plan.Price), Ui.Body, canPay ? Ui.Gain : Ui.Warning, TextAnchor.MiddleRight);
                Ui.Label(row.transform, new Rect(20f, 56f, Column - 36f, 50f), Contents(plan), Ui.Small, Ui.Muted);
            }
            Ui.Label(page, new Rect(Pad + 6f, TitleHeight + 104f + plans.Count * 126f, Column - 12f, 76f),
                $"Payé avec La Vague : {Ui.Money(Wave.Balance)}.\nEn liquide, va en agence.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
        }

        /// <summary>« 40 SMS · 15 min · 80 Mo ».</summary>
        public static string Contents(Plan plan)
        {
            var parts = new List<string>();
            if (plan.Messages > 0) parts.Add($"{plan.Messages} SMS");
            if (plan.Minutes > 0) parts.Add($"{plan.Minutes} min");
            if (plan.Megabytes > 0) parts.Add($"{plan.Megabytes} Mo");
            return string.Join(" · ", parts);
        }

        void ShowCredit()
        {
            SimCard sim = Phone.Sim;
            Head($"Crédit {sim.Operator.Name}", ColorOf(sim.operatorId));
            Ui.Label(page, new Rect(Pad + 6f, TitleHeight + 8f, Column, 90f), $"Sert quand il n'y a plus de forfait.\nLa Vague : {Ui.Money(Wave.Balance)}", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            for (int i = 0; i < Phone.Recharges.Length; i++)
            {
                int amount = Phone.Recharges[i];
                bool canPay = Wave.CanPay(amount);
                Action buy = () =>
                {
                    client.Do(ActionKind.BuyCredit, "vague", amount);
                    Back();
                };
                Ui.Button(page, new Rect(Pad, TitleHeight + 104f + i * 106f, Column, 96f), Ui.Money(amount), canPay ? Ui.Card : Ui.Disabled, canPay ? buy : null, Ui.Heading);
            }
        }

        // ---------------------------------------------------------------- Le numéro masqué

        void ShowLaundering()
        {
            Head("Numéro masqué", new Color(0.16f, 0.16f, 0.2f));
            int amount = sendAmount;
            Ui.Label(page, new Rect(Pad + 6f, TitleHeight, Column, 40f), $"À blanchir : {Ui.Money(world.DirtyMoney)}", Ui.Small, Ui.GoldEdge);
            Text shown = Ui.Label(page, new Rect(Pad, TitleHeight + 34f, Column, 60f), Ui.Money(amount), 42, null, TextAnchor.MiddleCenter);
            Keypad(TitleHeight + 98f, shown, () => sendAmount, value => sendAmount = value);
            float y = TitleHeight + 500f;
            void Offer(string label, Color color, Action act)
            {
                Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), label, color, act, Ui.Small);
                y += Ui.Touch + 8f;
            }
            Offer($"Intermédiaire : il garde {Wave.MiddlemanLoss} %", Ui.Card, () => Launder(ActionKind.UseMiddleman));
            if (Wave.HasFront) Offer($"Mon lavage auto : {Wave.FrontLoss} % de perte", Ui.Card, () => Launder(ActionKind.UseFront));
            else Offer($"Lavage auto, {Ui.Money(Wave.FrontPrice)}", Ui.Card, () => client.Do(ActionKind.BuyFront));
        }

        void Launder(ActionKind kind)
        {
            if (sendAmount == 0) return;
            client.Do(kind, "", sendAmount);
            sendAmount = 0;
            Draw();
        }
    }
}
