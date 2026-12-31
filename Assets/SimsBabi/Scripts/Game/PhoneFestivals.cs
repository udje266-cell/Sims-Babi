using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>« Sorties en ville » : les événements prévus et en cours, prendre ou rendre un billet, et y aller. On les organise à la mairie (CivicFestival.cs).</summary>
    public sealed partial class PhoneScreen
    {
        const long FestivalRefresh = 20000;
        static readonly Color FestivalColor = new Color(0.72f, 0.16f, 0.36f);

        long festivalsAskedAt;
        string festivalId = "";

        Festival ChosenFestival
        {
            get
            {
                foreach (Festival one in client.Festivals)
                    if (one.Id == festivalId && one.EndsAt > client.Now) return one;
                return null;
            }
        }

        bool IsFestivalBusy => client.IsWaitingFor(ActionKind.BuyTicket) || client.IsWaitingFor(ActionKind.ReturnTicket) || client.IsWaitingFor(ActionKind.CancelFestival);

        /// <summary>Un événement commence ou finit : sa page se refait à la minute.</summary>
        string FestivalState => $"{client.FestivalVersion} {IsFestivalBusy} {(IsOnPage(ShowFestivals, ShowFestival) ? client.Now / 60000 : 0)}";

        /// <summary>Ouvre l'application, comme si on l'avait touchée.</summary>
        public void OpenFestivals()
        {
            if (!Phone.HasSim || !Phone.IsSmart) return;
            Open(ShowHome);
            Go(ShowFestivals);
        }

        void DoFestival(ActionKind action, string text)
        {
            if (IsFestivalBusy) return;
            client.Do(action, text);
            client.Do(ActionKind.AskFestivals);
        }

        void ShowFestivals()
        {
            if (festivalsAskedAt == 0 || client.Now - festivalsAskedAt >= FestivalRefresh)
            {
                festivalsAskedAt = Math.Max(1, client.Now);
                client.Do(ActionKind.AskFestivals);
            }
            Head("Sorties en ville");
            var coming = new List<Festival>();
            foreach (Festival one in client.Festivals)
                if (one.EndsAt > client.Now && one.Kind != null) coming.Add(one);
            if (coming.Count == 0)
            {
                Empty("Rien de prévu pour l'instant.\nPour organiser une fête, va à l'accueil d'une mairie.");
                return;
            }
            coming.Sort((a, b) => a.StartsAt.CompareTo(b.StartsAt));
            RectTransform list = List(4f, coming.Count * Row);
            for (int i = 0; i < coming.Count; i++)
            {
                Festival one = coming[i];
                bool isOn = one.IsOn(client.Now);
                Image row = AddRow(list, i * Row, one.Kind.Icon, FestivalColor, "", "", () =>
                {
                    festivalId = one.Id;
                    Go(ShowFestival);
                });
                string mark = one.IsMine ? "À toi" : one.HasTicket ? "Billet pris" : "";
                Shorten(Ui.Label(row.transform, new Rect(90f, 8f, Inside - 104f, 44f), one.Title, Ui.Body));
                Shorten(Ui.Label(row.transform, new Rect(90f, 48f, Inside - 104f - (mark.Length > 0 ? 146f : 0f), 38f), isOn ? $"En cours, {RouteTo.NameOf(client, one.CommuneId)}" : $"{RealTime.When(one.StartsAt, client.Now)}, {RouteTo.NameOf(client, one.CommuneId)}",
                    Ui.Small, isOn ? Ui.Gain : Ui.Muted));
                if (mark.Length > 0) Ui.Label(row.transform, new Rect(Inside - 160f, 48f, 146f, 38f), mark, Ui.Small, Ui.Gain, TextAnchor.MiddleRight);
            }
        }

        void ShowFestival()
        {
            Festival one = ChosenFestival;
            if (one?.Kind == null)
            {
                Back();
                return;
            }
            long now = client.Now;
            bool isOn = one.IsOn(now), isFree = one.Kind.IsPublic;
            int left = Mathf.Max(0, Festival.Seats - one.Sold);
            Head(one.Title);
            StartSheet("sortie");
            SheetTitle(one.Kind.Name);
            SheetNote(one.Kind.Effect);
            SheetLine("Commune", RouteTo.NameOf(client, one.CommuneId));
            if (isOn) SheetLine("En cours, encore", RealTime.Left(one.EndsAt, now), Ui.Gain);
            else
            {
                SheetLine("Heure réelle", RealTime.When(one.StartsAt, now));
                SheetLine("Commence dans", RealTime.Left(one.StartsAt, now));
            }
            SheetLine("Organisé par", isFree ? "La mairie" : one.IsMine ? "Toi" : Protocol.FirstName(one.HostName));
            SheetLine("Entrée", isFree ? "Libre" : one.Price > 0 ? Ui.Money(one.Price) : "Gratuite");
            if (!isFree) SheetLine("Places restantes", left > 0 ? $"{left} sur {Festival.Seats}" : "Complet", left > 0 ? (Color?)null : AmberText);
            at += 8f;
            bool isBusy = IsFestivalBusy;
            string id = one.Id;
            bool mayEnter = isFree || one.HasTicket || one.IsMine;
            if (mayEnter || isOn) SheetButton("Y aller", mayEnter ? Ui.Accent : Ui.Card, () =>
            {
                RouteTo.Go(client, one.Title, one.CommuneId, one.Place);
                Close();
            });
            if (!mayEnter && left > 0) SheetButton(one.Price > 0 ? $"Prendre un billet, {Ui.Money(one.Price)}" : "Prendre un billet gratuit", Ui.Accent, isBusy ? (Action)null : () =>
            {
                if (one.Price > 0) Go(ShowTicketBuying);
                else DoFestival(ActionKind.BuyTicket, $"{id}|0");
            });
            if (one.HasTicket && !one.IsMine && !isOn && !isFree) SheetButton(one.Price > 0 ? "Rendre mon billet" : "Laisser ma place", Ui.Card, isBusy ? (Action)null : () => DoFestival(ActionKind.ReturnTicket, id));
            if (one.IsMine && !isOn) SheetButton("Annuler l'événement", Ui.Card, isBusy ? (Action)null : () => Go(ShowFestivalCancelling));
            EndSheet();
        }

        void ShowTicketBuying()
        {
            Festival one = ChosenFestival;
            if (one == null)
            {
                Back();
                return;
            }
            // Le prix lu part avec la demande : s'il a changé, le serveur refuse.
            string wanted = $"{one.Id}|{one.Price}";
            Confirm("Prendre un billet ?", $"{one.Title}, {RealTime.When(one.StartsAt, client.Now)}", one.Price, "Avec La Vague. Tu peux le rendre jusqu'au début, et il est remboursé si la fête est annulée.", "Payer",
                () => DoFestival(ActionKind.BuyTicket, wanted), ShowFestivals);
        }

        void ShowFestivalCancelling()
        {
            Festival one = ChosenFestival;
            if (one == null)
            {
                Back();
                return;
            }
            string id = one.Id;
            Confirm("Annuler l'événement ?", one.Title, null, one.Sold > 0 ? $"Les billets déjà pris, {one.Sold} en tout, sont remboursés." : "Personne n'avait encore pris de billet.", "Annuler l'événement",
                () => DoFestival(ActionKind.CancelFestival, id), ShowFestivals, true);
        }
    }
}
