using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le service dans une entreprise jouée : la commande du client, puis deux touches, l'article et la façon.
    /// Entre deux clients, il ne reste qu'une ligne : la rue se voit.
    /// </summary>
    public sealed class CompanyHud
    {
        public const float Width = 760f;
        const float Pad = 16f, Gap = 10f, Inside = Width - 2f * Pad, Head = 112f, Full = Head + 26f + 2f * (Ui.Touch + Gap) + 6f, EndWidth = 130f;

        readonly OnlineClient client;
        readonly RectTransform panel;
        RectTransform bar;
        Text detail;

        /// <summary>Déjà touchés pour ce client, ou -1.</summary>
        int item = -1, extra = -1;

        /// <summary>Le client de ces deux touches, puis le dernier à qui l'on a répondu : une commande ne part qu'une fois.</summary>
        int number, answered;

        /// <summary>Ce qui est déjà dessiné, pour ne rien refaire à chaque image.</summary>
        (int Version, int Item, int Extra, bool IsAsked, bool IsEnding) shown;
        int shownTime = -1;

        public CompanyHud(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(Width, Head), Ui.Panel, "Service");
            panel.gameObject.SetActive(false);
        }

        public bool IsOn => client.CompanyShift.IsOnShift && client.MyCompany.Id.Length > 0 && client.MyCompany.Kind != null;

        /// <summary>Le haut du panneau quand un client attend : la discussion se pose au-dessus.</summary>
        public float Top { get; private set; }

        /// <param name="bottom">Au-dessus des menus et de la carte des besoins.</param>
        public void Tick(bool isVisible, float bottom)
        {
            bool isShown = isVisible && IsOn;
            if (panel.gameObject.activeSelf != isShown)
            {
                panel.gameObject.SetActive(isShown);
                shown = (-1, -1, -1, false, false);
            }
            if (!isShown) return;
            Top = bottom + Full;
            panel.anchoredPosition = new Vector2(0f, bottom);
            CompanyOrder order = client.CompanyShift;
            if (order.Number != number)
            {
                number = order.Number;
                item = extra = -1;
            }
            long left = order.Until - client.Now;
            bool isAsked = order.Number != 0 && order.Number != answered && left > 0;
            var state = (client.CompanyVersion, item, extra, isAsked, client.IsWaitingFor(ActionKind.WorkInCompany));
            if (state != shown)
            {
                shown = state;
                shownTime = -1;
                Draw(order, isAsked);
            }
            if (!isAsked) return;
            // Quatre fois par seconde suffisent : la jauge avance, sans refaire l'écran à chaque image.
            int time = (int)(left / 250);
            if (time == shownTime) return;
            shownTime = time;
            float part = Mathf.Clamp01(left / (CompanyOrder.PatienceSeconds * 1000f));
            bar.sizeDelta = new Vector2(Mathf.Max(12f, Inside * part), 12f);
            bar.GetComponent<Image>().color = Daylight.Level(part * 100f);
            detail.text = $"{Mathf.CeilToInt(left / 1000f)} s  ·  {Score(order)}";
        }

        /// <summary>Un employé suit son quota du jour ; le patron, son service.</summary>
        string Score(CompanyOrder order)
        {
            CompanyMember me = client.MyCompany.Find(client.PlayerId);
            return me == null || me.Pay == 0 ? Total(order) : (me.IsPaid ? "Journée gagnée" : $"Quota : {me.Served} sur {client.MyCompany.QuotaOf(me)}") + $", {order.Missed} raté{(order.Missed > 1 ? "s" : "")}, {Ui.Money(order.Earned)}";
        }

        static string Total(CompanyOrder order) => $"{order.Served} servi{(order.Served > 1 ? "s" : "")}, {order.Missed} raté{(order.Missed > 1 ? "s" : "")}, {Ui.Money(order.Earned)}";

        void Draw(CompanyOrder order, bool isAsked)
        {
            Ui.Clear(panel);
            Company company = client.MyCompany;
            CompanyKind kind = company.Kind;
            isAsked = isAsked && order.Item < kind.Items.Length && order.Extra < kind.Extras.Length;
            float wide = Inside - EndWidth - 20f;
            // Un vendeur ne connaît pas le stock : lui, le jeu ne lui dit pas qu'il manque.
            bool isEmpty = company.Stock == 0 && company.Find(client.PlayerId)?.Role >= CompanyRole.Manager;
            string title = isAsked ? $"« {kind.Items[order.Item].Name}, {kind.Extras[order.Extra]} »" : isEmpty ? "Plus de marchandises" : "Le prochain client arrive…";
            PaperCard.Shrink(Ui.Label(panel, new Rect(Pad + 8f, 10f, wide, 50f), title, isAsked ? Ui.Heading : Ui.Body));
            detail = PaperCard.Shrink(Ui.Label(panel, new Rect(Pad + 8f, 60f, wide, 40f), Score(order), Ui.Small, Ui.Muted));
            bool isEnding = client.IsWaitingFor(ActionKind.WorkInCompany);
            Ui.Button(panel, new Rect(Width - Pad - EndWidth, 10f, EndWidth, Ui.Touch), "Finir", isEnding ? Ui.Disabled : Ui.Card, isEnding ? (System.Action)null : () => client.Do(ActionKind.WorkInCompany, "", 0), Ui.Small);
            panel.sizeDelta = new Vector2(Width, isAsked ? Full : Head);
            if (!isAsked) return;

            var track = new Rect(Pad, Head, Inside, 12f);
            Ui.Box(panel, track, Daylight.Track).pixelsPerUnitMultiplier = 8f;
            Image level = Ui.Box(panel, track, Daylight.Blue);
            level.pixelsPerUnitMultiplier = 8f;
            bar = level.rectTransform;
            float y = Head + 26f;
            Row(kind.Items.Length, item, rank => kind.Items[rank].Name, rank => item = rank);
            Row(kind.Extras.Length, extra, rank => kind.Extras[rank], rank => extra = rank);

            void Row(int count, int chosen, System.Func<int, string> nameOf, System.Action<int> choose)
            {
                float each = (Inside - (count - 1) * Gap) / count;
                for (int i = 0; i < count; i++)
                {
                    int rank = i;
                    Ui.Button(panel, new Rect(Pad + i * (each + Gap), y, each, Ui.Touch), nameOf(i), i == chosen ? Ui.Accent : Ui.Card, () =>
                    {
                        choose(rank);
                        Serve(order);
                    }, Ui.Small);
                }
                y += Ui.Touch + Gap;
            }
        }

        /// <summary>Le deuxième choix sert le client ; l'ordre des deux touches est libre.</summary>
        void Serve(CompanyOrder order)
        {
            if (item < 0 || extra < 0 || order.Number != number || answered == number) return;
            answered = number;
            client.Do(ActionKind.ServeOrder, order.Number.ToString(), item * 8 + extra);
        }
    }
}
