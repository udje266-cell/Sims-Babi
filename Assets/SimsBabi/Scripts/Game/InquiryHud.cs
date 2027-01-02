using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les enquêtes d'un policier joueur en service : la liste, depuis « Mon service », et une pastille sur place pour relever les traces ou perquisitionner.
    /// Le nom du groupe ne vient du serveur qu'avec assez de relevés.
    /// </summary>
    public sealed class InquiryHud
    {
        const float Width = 640f, Head = 112f, Pad = 18f, Inside = Width - 2f * Pad, Row = 124f, MostRows = 4.4f, Right = 190f;
        const float PinWidth = 330f, PinHeight = 72f, PinRise = 2.4f;
        const long RefreshMilliseconds = 30000;

        readonly OnlineClient client;
        readonly DutyGoal goal;
        readonly Func<Vector2, RectTransform> openCard;
        readonly Action closeCard;
        readonly RectTransform pin;
        readonly Text pinText;
        RectTransform card;
        string drawn = "";
        long askAt;
        InquiryView near;
        bool isFree;

        public InquiryHud(RectTransform parent, OnlineClient client, DutyGoal goal, Func<Vector2, RectTransform> openCard, Action closeCard)
        {
            this.client = client;
            this.goal = goal;
            this.openCard = openCard;
            this.closeCard = closeCard;
            pin = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PinWidth, PinHeight), "Traces");
            pin.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pin, new Rect(22f, 17f, 38f, 38f), "loupe", Ui.Accent);
            pinText = PaperCard.Shrink(Ui.Label(pin, new Rect(72f, 0f, PinWidth - 88f, PinHeight), "", Ui.Small));
            Ui.MakeClickable(Ui.Box(pin, new Rect(0f, -10f, PinWidth, Ui.Touch), Color.clear), () => Act(near));
            pin.gameObject.SetActive(false);
            Desk.Pin(pin);
        }

        bool IsPolicing => GangWords.IsOpen(client) && client.MyDuty.IsOn && client.MyDuty.Kind == DutyKind.Police;
        bool IsWaiting => client.IsWaitingFor(ActionKind.TakeTraces) || client.IsWaitingFor(ActionKind.RaidHideout);

        /// <summary>Combien d'enquêtes ouvertes ; 0 hors service, et le bouton disparaît.</summary>
        public int Count => IsPolicing ? client.Inquiries.Count : 0;

        /// <param name="isOnFoot">Dans la rue, à pied, les mains libres.</param>
        public void Tick(bool isOnFoot)
        {
            isFree = isOnFoot;
            near = null;
            if (!IsPolicing)
            {
                askAt = 0;
                if (card != null) Shut();
                return;
            }
            if (client.Now >= askAt && !client.IsWaitingFor(ActionKind.AskInquiries))
            {
                askAt = client.Now + RefreshMilliseconds;
                client.Do(ActionKind.AskInquiries);
            }
            if (isOnFoot)
                foreach (InquiryView one in client.Inquiries)
                    if (IsNear(one)) near = one;
            if (card != null && drawn != State) Draw();
        }

        bool IsNear(InquiryView one) => client.IsInStreet && client.MyCar == null && one.CommuneId == client.StreetCommuneId && StreetMap.Distance(goal.MyPlace, one.Place) <= GangWords.NearMeters;

        public void TickPin(Camera view, float labelScale)
        {
            bool isShown = isFree && near != null && card == null && !IsWaiting;
            if (pin.gameObject.activeSelf != isShown) pin.gameObject.SetActive(isShown);
            if (!isShown) return;
            pinText.text = near.HasWarrant ? "Perquisitionner" : "Relever les traces";
            pin.anchoredPosition = Ui.Float(view.WorldToScreenPoint(new Vector3(near.Place.X, PinRise, near.Place.Y)), labelScale, PinWidth);
        }

        void Act(InquiryView one)
        {
            if (one == null || IsWaiting) return;
            client.Do(one.HasWarrant ? ActionKind.RaidHideout : ActionKind.TakeTraces, one.Id);
            client.Do(ActionKind.AskInquiries);
        }

        public void Open()
        {
            client.Do(ActionKind.AskInquiries);
            Draw();
        }

        /// <summary>Unity ne détruit la carte qu'en fin d'image : on l'oublie tout de suite, sinon elle se rouvrirait.</summary>
        void Shut()
        {
            card = null;
            closeCard();
        }

        string State => $"{client.GangVersion} {near?.Id} {IsWaiting} {client.StreetCommuneId}";

        void Draw()
        {
            drawn = State;
            int count = client.Inquiries.Count;
            float tall = Mathf.Max(1f, Mathf.Min(MostRows, count)) * Row;
            card = openCard(new Vector2(Width, Head + tall + 8f));
            Ui.Label(card, new Rect(26f, 14f, Width - 52f - Ui.Touch, 84f), "Enquêtes", Ui.Heading);
            if (count == 0)
            {
                Ui.Label(card, new Rect(26f, Head, Width - 52f, 90f), "Plus rien à relever pour l'instant.", Ui.Small, Ui.Muted);
                return;
            }
            RectTransform list = Ui.Scroll(card, new Rect(Pad, Head, Inside, tall), new Vector2(Inside, count * Row));
            for (int i = 0; i < count; i++)
            {
                InquiryView one = client.Inquiries[i];
                Transform line = Ui.Box(list, new Rect(0f, i * Row, Inside, Row - 8f), Ui.Card).transform;
                float wide = Inside - Right - 44f;
                PaperCard.Shrink(Ui.Label(line, new Rect(20f, 2f, wide, 40f), GangJob.Find(one.JobId)?.Name ?? "Groupe organisé", Ui.Body));
                PaperCard.Shrink(Ui.Label(line, new Rect(20f, 40f, wide, 36f), one.GangName.Length > 0 ? one.GangName : "Groupe inconnu", Ui.Small, Ui.Muted));
                PaperCard.Shrink(Ui.Label(line, new Rect(20f, 76f, wide, 36f), $"{RouteTo.NameOf(client, one.CommuneId)}, {(one.HasWarrant ? "mandat accordé" : $"relevés : {one.Reports} sur {Gang.ReportsNeeded}")}", Ui.Small, one.HasWarrant ? Ui.Gain : (Color?)null));
                bool isNear = IsNear(one);
                var place = new Rect(Inside - Right - 12f, (Row - 8f - Ui.Touch) / 2f, Right, Ui.Touch);
                if (isNear) Ui.Button(line, place, one.HasWarrant ? "Fouiller" : "Relever", IsWaiting ? Ui.Disabled : Ui.Accent, IsWaiting ? (Action)null : () => Act(one), Ui.Small);
                else if (one.Place.X != 0f || one.Place.Y != 0f) Ui.Button(line, place, "Y aller", Ui.Card, () =>
                {
                    RouteTo.Go(client, "L'enquête", one.CommuneId, one.Place);
                    Shut();
                }, Ui.Small);
            }
        }
    }
}
