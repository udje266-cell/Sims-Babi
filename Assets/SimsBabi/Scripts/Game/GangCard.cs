using System;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// « Le Cercle » sans téléphone à applications : un bouton du menu de la rue ouvre l'essentiel sur une carte.
    /// Avec un téléphone, tout est dans son application (PhoneGang.cs), et ce bouton n'existe pas.
    /// </summary>
    public sealed class GangCard
    {
        const float Width = 560f, Head = 112f, Pad = 18f, Gap = 10f, Inside = Width - 2f * Pad, Line = 44f, Step = Ui.Touch + Gap;

        /// <summary>Au-dessus du bouton du service.</summary>
        const float PillBottom = DutyHud.PillBottom + Ui.Touch + 12f;

        readonly OnlineClient client;
        readonly Func<Vector2, RectTransform> openCard;
        readonly Action closeCard;
        readonly RectTransform pill;
        readonly Text pillText;
        RectTransform card;
        string drawn = "", name = "";
        bool isLeaving;

        public GangCard(RectTransform parent, OnlineClient client, Func<Vector2, RectTransform> openCard, Action closeCard)
        {
            this.client = client;
            this.openCard = openCard;
            this.closeCard = closeCard;
            pill = DutyHud.Pill(parent, PillBottom, DutyHud.PillWidth, 0f, "groupe", Toggle, out pillText, out _);
        }

        bool HasApp => client.World.Phone.HasSim && client.World.Phone.IsSmart;

        /// <param name="isMenuOpen">Dans la rue, à pied, menu ouvert.</param>
        public void Tick(bool isMenuOpen)
        {
            bool isShown = isMenuOpen && GangWords.IsOpen(client) && !HasApp;
            if (pill.gameObject.activeSelf != isShown) pill.gameObject.SetActive(isShown);
            if (isShown) pillText.text = GangWords.HasGang(client) ? client.MyGang.Name : client.GangInvites.Count > 0 ? "Le Cercle, on t'invite" : "Le Cercle";
            if (card != null && drawn != State) Draw();
        }

        /// <summary>Unity ne détruit la carte qu'en fin d'image : on l'oublie tout de suite, sinon elle se rouvrirait.</summary>
        void Shut()
        {
            card = null;
            closeCard();
        }

        string State => $"{client.GangVersion} {GangWords.IsBusy(client)} {isLeaving} {client.StreetCommuneId}";

        void Toggle()
        {
            if (card != null)
            {
                Shut();
                return;
            }
            Open();
        }

        public void Open()
        {
            isLeaving = false;
            client.Do(ActionKind.AskGang);
            Draw();
        }

        void Start(string title, float height)
        {
            card = openCard(new Vector2(Width, height));
            PaperCard.Shrink(Ui.Label(card, new Rect(26f, 14f, Width - 52f - Ui.Touch, 84f), title, Ui.Heading));
        }

        void Button(float x, float y, float wide, string label, Color color, Action onClick)
        {
            bool isOn = !GangWords.IsBusy(client);
            Ui.Button(card, new Rect(x, y, wide, Ui.Touch), label, isOn ? color : Ui.Disabled, isOn ? onClick : null, Ui.Small);
        }

        void Draw()
        {
            drawn = State;
            if (GangWords.HasGang(client)) DrawGang();
            else if (client.GangInvites.Count > 0) DrawInvite(client.GangInvites[0]);
            else DrawFounding();
        }

        void DrawInvite(GangInvite invite)
        {
            const float half = (Inside - Gap) / 2f;
            Start(invite.GangName, Head + 80f + Step + 8f);
            Ui.Label(card, new Rect(26f, Head, Width - 52f, 72f), $"{Protocol.FirstName(invite.FromName)} te propose d'entrer dans son groupe.", Ui.Small, Ui.Muted);
            Button(Pad, Head + 80f, half, "Refuser", Ui.Card, () => GangWords.Do(client, ActionKind.AnswerGang, invite.GangId, 0));
            Button(Pad + half + Gap, Head + 80f, half, "Accepter", Ui.Accent, () => GangWords.Do(client, ActionKind.AnswerGang, invite.GangId, 1));
        }

        void DrawFounding()
        {
            Start("Fonder un groupe", Head + 116f + (client.MayWrite ? 2f * Step : 0f) + 8f);
            Ui.Label(card, new Rect(26f, Head, Width - 52f, 108f), client.MayWrite ? $"Des coups à plusieurs, à {Gang.MinCrew} au moins. Jamais contre un autre joueur. La police peut remonter jusqu'à vous." : "Tu ne peux pas écrire de nom pour le moment.",
                Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            if (!client.MayWrite) return;
            PhoneScreen.NameField(card, new Rect(Pad, Head + 116f, Inside, Ui.Touch), "Le nom du groupe", Gang.MaxName, name, text => name = text);
            Button(Pad, Head + 116f + Step, Inside, "Fonder", Ui.Accent, () =>
            {
                string wanted = name.Trim();
                if (wanted.Length < Gang.MinName) Overlay.Current?.Say($"Un nom de {Gang.MinName} lettres au moins.");
                else GangWords.Do(client, ActionKind.FoundGang, wanted);
            });
        }

        void DrawGang()
        {
            Gang gang = client.MyGang;
            const float half = (Inside - Gap) / 2f;
            bool hasHideout = GangWords.HasHideout(client), canRent = !hasHideout && GangWords.IsChief(client) && gang.ClosedUntil <= client.Now && GangWords.CanRentHere(client);
            if (isLeaving)
            {
                Start("Quitter le groupe ?", Head + 80f + Step + 8f);
                Ui.Label(card, new Rect(26f, Head, Width - 52f, 72f), "Ce que tu as versé reste dans la caisse.", Ui.Small, Ui.Muted);
                Button(Pad, Head + 80f, half, "Non", Ui.Card, () => isLeaving = false);
                Button(Pad + half + Gap, Head + 80f, half, "Quitter", Ui.Red, () =>
                {
                    GangWords.Do(client, ActionKind.LeaveGang);
                    Shut();
                });
                return;
            }
            Start(gang.Name, Head + 4f * Line + 12f + (hasHideout || canRent ? Step : 0f) + Step + 8f);
            float y = Head;
            void Fact(string label, string value)
            {
                Ui.Label(card, new Rect(26f, y, Width - 52f, Line), label, Ui.Small, Ui.Muted);
                Ui.Label(card, new Rect(26f, y, Width - 52f, Line), value, Ui.Small, null, TextAnchor.MiddleRight);
                y += Line;
            }
            Fact("Membres prêts", $"{GangWords.ReadyCount(gang)} sur {gang.Members.Count}");
            Fact("Caisse", Ui.Money(gang.Till));
            Fact("Planque", hasHideout ? RouteTo.NameOf(client, gang.CommuneId) : gang.ClosedUntil > client.Now ? $"Fermée, {RealTime.Left(gang.ClosedUntil, client.Now)}" : "Aucune");
            Ui.Label(card, new Rect(26f, y, Width - 52f, Line), GangWords.HeatText(gang), Ui.Small, GangWords.HeatColor(gang));
            y += Line + 12f;
            if (hasHideout)
            {
                const float side = (Inside - Gap) / 3f;
                Button(Pad, y, side, "GPS", Ui.Card, () =>
                {
                    RouteTo.Go(client, "La planque", gang.CommuneId, gang.Door);
                    Shut();
                });
                Button(Pad + side + Gap, y, Inside - Gap - side, $"Planque, {Ui.Money(GangWords.HideoutFare(client))}", Ui.Accent, () =>
                {
                    if (!GangWords.RideToHideout(client)) Overlay.Current?.Say("Pas assez d'argent. Le GPS est gratuit.");
                    else Shut();
                });
            }
            else if (canRent) Button(Pad, y, Inside, $"Louer une planque ici, {Ui.Money(Gang.HideoutRent)}", Ui.Accent, () => GangWords.Do(client, ActionKind.RentHideout));
            if (hasHideout || canRent) y += Step;
            Button(Pad, y, Inside, "Quitter le groupe", Ui.Card, () => isLeaving = true);
        }
    }
}
