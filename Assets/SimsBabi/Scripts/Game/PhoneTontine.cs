using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Les tontines, dans l'application La Vague : celle du quartier, et celle que l'on monte entre amis.</summary>
    public sealed partial class PhoneScreen
    {
        const float PageBottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 12f, MemberRow = 66f;

        Circle Mine => client.Circle;

        void ShowTontines()
        {
            Head("Tontines", ColorOf("vague"));
            float y = TitleHeight + 8f, half = (Column - 50f) / 2f;
            if (client.CircleHost.Length > 0 && Mine == null)
            {
                Glass call = Ui.Pane(page, new Rect(Pad, y, Column, 218f), Ui.Gold, 28f, Ui.GoldEdge);
                Ui.Label(call.transform, new Rect(20f, 10f, Column - 40f, 96f), $"{client.CircleHost} t'invite : {Ui.Money(client.CircleOffer)} par mois.", Ui.Body);
                Ui.Button(call.transform, new Rect(20f, 112f, half, Ui.Touch), "Refuser", Ui.Card, () => client.Do(ActionKind.AnswerCircle, "", 0), Ui.Body);
                Ui.Button(call.transform, new Rect(30f + half, 112f, half, Ui.Touch), "Accepter", Ui.Accent, () => client.Do(ActionKind.AnswerCircle, "", 1), Ui.Body);
                y += 230f;
            }
            // Une invitation attend d'abord sa réponse.
            else y = AddTontine(y, "groupe", "Entre amis", Mine == null ? $"De {Circle.MinMembers} à {Circle.MaxMembers} amis. Chaque mois, tous cotisent pour un membre."
                : Mine.IsRunning ? $"Ce mois-ci : {Mine.Winner.Name}, {Ui.Money(Mine.Pot)}" : $"{Mine.Members.Count} membres, pas encore lancée",
                Mine == null ? "Créer" : "Ouvrir", () => Go(Mine == null ? ShowNewCircle : (Action)ShowCircle));

            Tontine local = world.Tontine;
            AddTontine(y, "maison", "Dans le quartier", local.IsActive ? $"Mois {local.RoundsDone + 1} sur {Tontine.Members}. {Ui.Money(Tontine.Contribution)} en fin de mois."
                : $"Avec quatre voisins : {Ui.Money(Tontine.Contribution)} par mois, {Ui.Money(Tontine.Pot)} à ton tour.",
                local.IsActive ? "Inscrit" : "Rejoindre", local.IsActive ? (Action)null : () => client.Do(ActionKind.JoinTontine));
        }

        /// <returns>Le haut de la carte suivante.</returns>
        float AddTontine(float y, string icon, string title, string detail, string label, Action onClick)
        {
            const float height = 246f;
            Image card = Ui.Box(page, new Rect(Pad, y, Column, height), Ui.Card);
            Ui.Icon(card.transform, new Rect(20f, 18f, 40f, 40f), icon, Ui.GoldEdge);
            Ui.Label(card.transform, new Rect(74f, 12f, Column - 90f, 52f), title, Ui.Heading);
            Ui.Label(card.transform, new Rect(20f, 66f, Column - 40f, 74f), detail, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(card.transform, new Rect(20f, 142f, Column - 40f, Ui.Touch), label, onClick != null ? Ui.Accent : Ui.Disabled, onClick, Ui.Body);
            return y + height + 12f;
        }

        int circleAmount = Circle.Amounts[1];

        void ShowNewCircle()
        {
            Head("Nouvelle tontine", ColorOf("vague"));
            float half = (Column - 10f) / 2f;
            Ui.Label(page, new Rect(Pad + 6f, TitleHeight + 10f, Column, 44f), "Cotisation par mois", Ui.Body);
            for (int i = 0; i < Circle.Amounts.Length; i++)
            {
                int amount = Circle.Amounts[i];
                Ui.Tab(page, new Rect(Pad + i % 2 * (half + 10f), TitleHeight + 66f + i / 2 * 102f, half, Ui.Touch), Ui.Money(amount), amount == circleAmount, () =>
                {
                    circleAmount = amount;
                    Draw();
                });
            }
            Ui.Label(page, new Rect(Pad + 6f, TitleHeight + 290f, Column - 12f, 260f), $"À cinq, chacun reçoit {Ui.Money(4 * circleAmount)} à son tour. L'ordre est tiré au sort au lancement.\n\nInvite des gens de confiance : personne ne rembourse à la place d'un ami qui ne cotise pas.",
                Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(page, new Rect(Pad, PageBottom, Column, Ui.Touch), "Créer la tontine", Ui.Accent, () =>
            {
                client.Do(ActionKind.CreateCircle, "", circleAmount);
                BackTo(ShowTontines);
            }, Ui.Body);
        }

        void ShowCircle()
        {
            if (Mine == null)
            {
                BackTo(ShowTontines);
                return;
            }
            bool isMine = Mine.OrganizerId == client.PlayerId, isReady = Mine.Members.Count >= Circle.MinMembers;
            Head($"{Ui.Money(Mine.Amount)} par mois", ColorOf("vague"));
            float y = TitleHeight + 6f;
            if (Mine.IsRunning)
            {
                double left = Mine.NextRoundAt - world.Clock.TotalMinutes;
                Glass pane = Ui.Pane(page, new Rect(Pad, y, Column, 126f), ColorOf("vague"), 28f, Color.clear);
                Ui.Label(pane.transform, new Rect(20f, 8f, Column - 40f, 38f), Mine.Winner.Id == client.PlayerId ? "Ce mois-ci, c'est ton tour" : $"Ce mois-ci : {Mine.Winner.Name}", Ui.Small);
                Ui.Label(pane.transform, new Rect(20f, 42f, 240f, 70f), Ui.Money(Mine.Pot), Ui.Title);
                Ui.Label(pane.transform, new Rect(Column - 170f, 56f, 150f, 44f), left > GameClock.MinutesPerDay ? $"{Math.Ceiling(left / GameClock.MinutesPerDay):0} jours" : "Cette nuit", Ui.Small, null, TextAnchor.MiddleRight);
                y += 136f;
            }
            for (int i = 0; i < Mine.Members.Count; i++) AddMember(i, y + i * MemberRow);
            if (Mine.IsRunning) return;

            y += Mine.Members.Count * MemberRow + 6f;
            if (!isMine || !isReady)
                Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 80f), isMine ? $"Il faut au moins {Circle.MinMembers} membres pour commencer." : "L'organisateur lancera la tontine.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            float half = (Column - 10f) / 2f;
            if (!isMine)
            {
                Ui.Button(page, new Rect(Pad, PageBottom, Column, Ui.Touch), "Quitter", Ui.Red, () => client.Do(ActionKind.LeaveCircle), Ui.Body);
                return;
            }
            if (!Mine.IsFull)
                Ui.Button(page, new Rect(Pad, PageBottom - Ui.Touch - 10f, Column, Ui.Touch), "Inviter un ami", Ui.Card, () => Go(ShowInvites), Ui.Body, "groupe");
            Ui.Button(page, new Rect(Pad, PageBottom, half, Ui.Touch), "Dissoudre", Ui.Red, () => client.Do(ActionKind.LeaveCircle), Ui.Body);
            Ui.Button(page, new Rect(Pad + half + 10f, PageBottom, half, Ui.Touch), "Lancer", isReady ? Ui.Accent : Ui.Disabled, isReady ? () => client.Do(ActionKind.LaunchCircle) : (Action)null, Ui.Body);
        }

        void AddMember(int index, float y)
        {
            CircleMember member = Mine.Members[index];
            bool isServed = Mine.IsRunning && index < Mine.RoundsDone, isNext = member == Mine.Winner;
            Image row = Ui.Box(page, new Rect(Pad, y, Column, MemberRow - 6f), isNext ? Ui.Gold : Ui.Card);
            Ui.Label(row.transform, new Rect(14f, 0f, 40f, MemberRow - 6f), Mine.IsRunning ? $"{index + 1}." : member.Name.Substring(0, 1).ToUpperInvariant(), Ui.Body, Ui.Muted);
            Ui.Label(row.transform, new Rect(56f, 0f, 200f, MemberRow - 6f), member.Id == client.PlayerId ? "Toi" : member.Name, Ui.Body, isServed ? Ui.Muted : Color.white);
            string state = member.Missed > 0 ? $"{member.Missed} manqué{(member.Missed > 1 ? "s" : "")}" : isServed ? "Servi" : member.Id == Mine.OrganizerId && !Mine.IsRunning ? "Organise" : "";
            Ui.Label(row.transform, new Rect(Column - 176f, 0f, 160f, MemberRow - 6f), state, Ui.Small, member.Missed > 0 ? Ui.Warning : Ui.Muted, TextAnchor.MiddleRight);
        }

        void ShowInvites() => AddContacts("Inviter", ColorOf("vague"), NoFriends, NumberOf, friend => Mine != null && Mine.Find(friend.Id) != null ? "Membre" : "", friend =>
        {
            if (!friend.HasPhone || Mine == null || Mine.Find(friend.Id) != null) return;
            client.Do(ActionKind.InviteToCircle, friend.Id);
            BackTo(ShowCircle);
        });
    }
}
