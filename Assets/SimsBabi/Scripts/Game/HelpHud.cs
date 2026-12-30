using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Appeler à l'aide dans la rue : choisir pourquoi, suivre celui qui vient, puis lui donner une note.</summary>
    public sealed class HelpHud
    {
        const float Width = 560f, Header = 116f, Pad = 18f, Gap = 12f, Row = Ui.Touch + Gap, Title = 44f;
        const float PillWidth = DutyHud.PillWidth - Ui.Touch - Gap;

        /// <summary>En dessous, le besoin est déjà rouge : on propose d'appeler. Le serveur vérifie de plus près.</summary>
        const float LowNeed = 25f;

        readonly OnlineClient client;
        readonly Func<Vector2, RectTransform> openCard;
        readonly Action closeCard;
        readonly RectTransform pill;
        readonly Text pillText;
        readonly GameObject caregiver;
        RectTransform card;
        string drawn = "";
        HelpPhase last;

        public HelpHud(RectTransform parent, OnlineClient client, Func<Vector2, RectTransform> openCard, Action closeCard)
        {
            this.client = client;
            this.openCard = openCard;
            this.closeCard = closeCard;
            // À gauche du bouton des papiers, sur la même rangée.
            pill = DutyHud.Pill(parent, 144f, PillWidth, Ui.Touch + Gap, "alerte", Toggle, out pillText, out Image icon);
            icon.color = Daylight.Amber;

            // À côté du compte à rebours de la faim, en haut à gauche.
            RectTransform offer = Ui.Anchored(parent, new Vector2(0f, 1f), new Vector2(Ui.Margin + HungerPill.Width + Gap, -144f), new Vector2(330f, Ui.Touch), Color.clear, "Soignant");
            Ui.Button(offer, new Rect(0f, 0f, 330f, Ui.Touch), "Appeler un soignant", Ui.Accent, () => Call(HelpKind.Hunger), Ui.Small, "sante");
            caregiver = offer.gameObject;
            caregiver.SetActive(false);
        }

        static string NameOf(HelpKind kind)
        {
            switch (kind)
            {
                case HelpKind.Accident: return "Un accident";
                case HelpKind.Dispute: return "Une dispute";
                case HelpKind.LostItem: return "Objet perdu";
                case HelpKind.Suspect: return "Un suspect";
                case HelpKind.Faint: return "Un malaise";
                case HelpKind.Fall: return "Une chute";
                default: return "J'ai trop faim";
            }
        }

        bool IsStarving => client.World != null && client.World.Hospital.IsStarving;
        /// <summary>Les raisons qui ont un sens maintenant : on ne signale que quelqu'un que l'on voit, et un malaise ne s'invente pas.</summary>
        List<HelpKind> Reasons(DutyKind duty)
        {
            var kinds = new List<HelpKind>();
            if (duty == DutyKind.Police)
            {
                kinds.AddRange(new[] { HelpKind.Accident, HelpKind.Dispute, HelpKind.LostItem });
                if (client.Town == Town.Youth) return kinds;
                foreach (RemotePlayer player in client.Players.Values)
                    if (player.Wanted > 0 && !player.IsNpc && player.Id != client.PlayerId)
                    {
                        kinds.Add(HelpKind.Suspect);
                        break;
                    }
                return kinds;
            }
            Needs needs = client.World.Player.Needs;
            if (needs[NeedType.Hunger] < LowNeed) kinds.Add(HelpKind.Hunger);
            if (needs[NeedType.Energy] < LowNeed) kinds.Add(HelpKind.Faint);
            kinds.Add(HelpKind.Fall);
            return kinds;
        }

        string Worker => client.MyHelp.WorkerName.Length > 0 ? Protocol.FirstName(client.MyHelp.WorkerName) : IsPolice ? "Un policier" : "Un soignant";
        bool IsPolice => Duty.Of(client.MyHelp.Kind) == DutyKind.Police;

        void Call(HelpKind kind)
        {
            if (!client.IsWaitingFor(ActionKind.CallHelp)) client.Do(ActionKind.CallHelp, "", (int)kind);
        }

        /// <param name="isOnFoot">Dans la rue, à pied, les mains libres.</param>
        /// <param name="isTopFree">Rien d'autre n'occupe le haut de l'écran.</param>
        public void Tick(bool isOnFoot, bool isTopFree)
        {
            HelpStatus help = client.MyHelp;
            if (pill.gameObject.activeSelf != isOnFoot) pill.gameObject.SetActive(isOnFoot);
            bool isOffered = isOnFoot && isTopFree && IsStarving && help.Phase == HelpPhase.None;
            if (caregiver.activeSelf != isOffered) caregiver.SetActive(isOffered);
            if (!isOnFoot) return;
            pillText.text = help.Phase == HelpPhase.None ? "Appeler à l'aide" : help.Phase == HelpPhase.Searching ? "On cherche…" : help.Phase == HelpPhase.Coming ? $"{Worker} arrive"
                : help.Phase == HelpPhase.Here ? $"{Worker} est là" : "Donner une note";
            if (last != help.Phase)
            {
                last = help.Phase;
                // La note se demande une fois ; fermée, elle reste derrière la pastille. Jamais par-dessus une autre fiche.
                if (last == HelpPhase.Rating && isTopFree) Draw();
            }
            if (card != null && drawn != State) Draw();
        }

        string State => $"{client.MyHelp.Phase} {client.MyHelp.Kind} {client.MyHelp.WorkerName}" + (client.MyHelp.Phase == HelpPhase.None ? $" {string.Join(",", Reasons(DutyKind.Police))} {string.Join(",", Reasons(DutyKind.Health))}" : "");

        void Toggle()
        {
            if (card != null) closeCard();
            else Draw();
        }

        void Draw()
        {
            switch (client.MyHelp.Phase)
            {
                case HelpPhase.None:
                    if (drawn.StartsWith(HelpPhase.Rating.ToString(), StringComparison.Ordinal) && card != null) closeCard();
                    else DrawReasons();
                    break;
                case HelpPhase.Rating: DrawRating(); break;
                default: DrawStatus(); break;
            }
            drawn = State;
        }

        void Open(string title, float height)
        {
            card = openCard(new Vector2(Width, height));
            PaperCard.Shrink(Ui.Label(card, new Rect(26f, 14f, Width - 52f - Ui.Touch, 86f), title, Ui.Heading));
        }

        void DrawReasons()
        {
            const float note = 44f;
            List<HelpKind> police = Reasons(DutyKind.Police), health = Reasons(DutyKind.Health);
            Open("Appeler à l'aide", Header + 2f * Title + ((police.Count + 1) / 2 + (health.Count + 1) / 2) * Row + note + 4f);
            float y = Header, half = (Width - 2f * Pad - Gap) / 2f;
            void Group(string name, string icon, List<HelpKind> kinds)
            {
                Ui.Label(card, new Rect(26f, y, Width - 52f, Title - 4f), name, Ui.Small, Ui.Muted);
                y += Title;
                for (int i = 0; i < kinds.Count; i++)
                {
                    HelpKind kind = kinds[i];
                    Ui.Button(card, new Rect(Pad + i % 2 * (half + Gap), y + i / 2 * Row, half, Ui.Touch), NameOf(kind), Ui.Card, () => Call(kind), Ui.Small, icon);
                }
                y += (kinds.Count + 1) / 2 * Row;
            }
            Group("La police", "police", police);
            Group("Les soignants", "sante", health);
            Ui.Label(card, new Rect(26f, y - 6f, Width - 52f, note), $"Un soin sur place coûte {Ui.Money(Duty.CareFee)}.", Ui.Small, Ui.Muted);
        }

        void DrawStatus()
        {
            HelpPhase phase = client.MyHelp.Phase;
            Open(phase == HelpPhase.Searching ? "On cherche quelqu'un" : phase == HelpPhase.Coming ? $"{Worker} est en route" : $"{Worker} est là", Header + 96f + Row + 8f);
            string words = phase == HelpPhase.Searching ? $"{NameOf(client.MyHelp.Kind)}. {(IsPolice ? "Les policiers proches répondent d'abord." : "Les soignants proches répondent d'abord.")}"
                : phase == HelpPhase.Coming ? IsPolice ? "Reste où tu es, pour qu'on te trouve vite." : "Reste allongé : te lever annule l'appel." : "Laisse-toi aider. Tu donneras une note à la fin.";
            Ui.Label(card, new Rect(26f, Header, Width - 52f, 84f), words, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(card, new Rect(Pad, Header + 96f, Width - 2f * Pad, Ui.Touch), "Annuler l'appel", Ui.Card, () =>
            {
                client.Do(ActionKind.CancelHelp);
                closeCard();
            }, Ui.Body, "fermer");
        }

        void DrawRating()
        {
            const int stars = 5;
            Open($"Comment était {Worker} ?", Header + Ui.Touch + 60f);
            float each = (Width - 2f * Pad - (stars - 1) * 8f) / stars;
            for (int i = 0; i < stars; i++)
            {
                int note = i + 1;
                Image button = Ui.Button(card, new Rect(Pad + i * (each + 8f), Header, each, Ui.Touch), null, Ui.Card, () =>
                {
                    client.Do(ActionKind.RateHelp, "", note);
                    closeCard();
                });
                Ui.Icon(button.transform, new Rect((each - 44f) / 2f, 8f, 44f, 44f), "etoile", Daylight.Amber);
                Ui.Label(button.transform, new Rect(0f, 52f, each, 36f), note.ToString(), Ui.Small, null, TextAnchor.MiddleCenter);
            }
            Ui.Label(card, new Rect(26f, Header + Ui.Touch + 8f, Width - 52f, 40f), "1 : pas bien. 5 : très bien.", Ui.Small, Ui.Muted);
        }
    }
}
