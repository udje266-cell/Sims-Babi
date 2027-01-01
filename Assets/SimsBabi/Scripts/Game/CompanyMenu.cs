using System;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Devant l'entreprise d'un joueur. Un membre prend son service ; un client lit la carte et achète à celui qui sert.
    /// Le serveur vérifie la distance, encaisse et nourrit.
    /// </summary>
    public sealed class CompanyMenu
    {
        const float Width = 660f, Header = 116f, Pad = 18f, Gap = 10f, Inside = Width - 2f * Pad, Half = (Inside - Gap) / 2f, CardHeight = 148f;

        readonly OnlineClient client;
        readonly RectTransform panel;
        readonly Action openPhone;
        Facade shop;
        string drawn = "";

        /// <summary>Avec La Vague, sinon en liquide.</summary>
        bool withWave;

        public bool IsOpen => panel.gameObject.activeSelf;

        /// <param name="openPhone">Ouvre « Mon entreprise » sur le téléphone.</param>
        public CompanyMenu(Transform parent, OnlineClient client, Action openPhone)
        {
            this.client = client;
            this.openPhone = openPhone;
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header), Ui.Window, "Entreprise");
            panel.gameObject.SetActive(false);
        }

        public void Open(Facade company)
        {
            shop = company;
            withWave = false;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        public void Close()
        {
            if (IsOpen) panel.gameObject.SetActive(false);
        }

        /// <param name="near">L'entreprise devant laquelle on se tient, ou null.</param>
        public void Tick(Facade near)
        {
            if (!IsOpen) return;
            if (near == null || near.CompanyId != shop.CompanyId || client.CompanyShift.IsOnShift)
            {
                Close();
                return;
            }
            shop = near;
            if (drawn != State) Draw();
        }

        bool IsMember => client.MyCompany.Id == shop.CompanyId;
        long Purse => withWave ? client.World.Wave.Total : client.World.Money;
        string State => $"{shop.Name} {shop.Look} {shop.OnShift} {shop.Helpers} {shop.Level} {client.CompanyVersion} {Purse} {client.World.Wave.IsOpen} {client.IsWaitingFor(ActionKind.WorkInCompany)} {client.IsWaitingFor(ActionKind.BuyFromCompany)}";

        /// <summary>Un joueur en service, ou les PNJ qui tiennent la maison.</summary>
        int Serving => shop.OnShift > 0 ? shop.OnShift : shop.Helpers;

        void Draw()
        {
            drawn = State;
            Ui.Clear(panel);
            CompanyKind kind = CompanyKind.Find(shop.BusinessId);
            Ui.CloseButton(panel, Width, Close);
            CompanyLogo.Draw(panel, new Rect(Pad, 16f, 84f, 84f), shop.Look);
            float left = Pad + 100f, wide = Width - left - Ui.Touch - 28f;
            PaperCard.Shrink(Ui.Label(panel, new Rect(left, 12f, wide, 52f), shop.Name, Ui.Heading));
            Ui.Label(panel, new Rect(left, 62f, wide, 38f), kind == null ? "" : $"{kind.At(shop.Level).Name}, niveau {shop.Level}", Ui.Small, Ui.Muted);
            float y = Header;
            if (kind != null && IsMember) DrawService(kind, ref y);
            if (kind != null && kind.Id == CompanyKind.HotelId)
            {
                Ui.Button(panel, new Rect(Pad, y, Inside, Ui.Touch), "Entrer dans l'hôtel", Ui.Card, () => client.Do(ActionKind.EnterHotel, shop.CompanyId), Ui.Small, "sortie");
                y += Ui.Touch + Gap;
            }
            if (kind != null) DrawCard(kind, ref y);
            panel.sizeDelta = new Vector2(Width, y + 8f);
        }

        void DrawService(CompanyKind kind, ref float y)
        {
            bool canManage = client.World.Phone.IsSmart && client.World.Phone.HasSim, isFull = shop.OnShift >= kind.At(shop.Level).MaxOnShift, isWaiting = client.IsWaitingFor(ActionKind.WorkInCompany);
            var place = new Rect(Pad, y, canManage ? Half : Inside, Ui.Touch);
            if (isFull) Ui.Label(panel, place, $"Déjà {shop.OnShift} en service", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            else Ui.Button(panel, place, "Prendre mon service", isWaiting ? Ui.Disabled : Ui.Accent, isWaiting ? (Action)null : () => client.Do(ActionKind.WorkInCompany, "", 1), Ui.Small);
            if (canManage) Ui.Button(panel, new Rect(Pad + Half + Gap, y, Half, Ui.Touch), "Gérer", Ui.Card, () =>
            {
                Close();
                openPhone();
            }, Ui.Small, "telephone");
            y += Ui.Touch + Gap;
        }

        void DrawCard(CompanyKind kind, ref float y)
        {
            if (Serving == 0)
            {
                Ui.Label(panel, new Rect(Pad, y, Inside, 64f), "Personne ne sert en ce moment", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
                y += 72f;
            }
            else if (client.World.Wave.IsOpen)
            {
                Ui.Tab(panel, new Rect(Pad, y, Half, Ui.Touch), "Liquide", !withWave, () => withWave = false);
                Ui.Tab(panel, new Rect(Pad + Half + Gap, y, Half, Ui.Touch), "La Vague", withWave, () => withWave = true, "qr");
                y += Ui.Touch + Gap;
            }
            bool isOpen = Serving != 0 && !client.IsWaitingFor(ActionKind.BuyFromCompany);
            for (int i = 0; i < kind.Items.Length; i++)
            {
                int rank = i;
                CompanyItem item = kind.Items[i];
                int price = kind.PriceAt(i, shop.Level);
                bool canPay = price <= Purse;
                Image card = Ui.Box(panel, new Rect(Pad + i % 2 * (Half + Gap), y + i / 2 * (CardHeight + Gap), Half, CardHeight), isOpen && canPay ? Ui.Card : Ui.Disabled);
                if (isOpen && canPay) Ui.MakeClickable(card, () => client.Do(ActionKind.BuyFromCompany, $"{shop.CompanyId}|{rank}", withWave ? 1 : 0));
                PaperCard.Shrink(Ui.Label(card.transform, new Rect(22f, 10f, Half - 40f, 44f), item.Name, Ui.Body));
                Ui.Label(card.transform, new Rect(22f, 52f, Half - 40f, 38f), item.Effect, Ui.Small, Ui.Muted);
                Ui.Label(card.transform, new Rect(22f, 92f, Half - 40f, 44f), Ui.Money(price), Ui.Body, canPay ? Ui.Gain : Ui.Warning);
            }
            y += (kind.Items.Length + 1) / 2 * (CardHeight + Gap);
        }
    }
}
