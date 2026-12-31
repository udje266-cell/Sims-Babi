using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Appeler à l'aide dans la rue, ou un avocat en prison : choisir pourquoi, suivre celui qui vient, puis lui donner une note.</summary>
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

        /// <summary>En prison, posé au-dessus de la peine (LawHud).</summary>
        const float DefenceWidth = 620f, DefenceBottom = 256f;
        readonly RectTransform defence;
        string defenceDrawn = "";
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

            defence = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, DefenceBottom), new Vector2(DefenceWidth, Ui.Touch), Ui.Panel, "Avocat");
            defence.gameObject.SetActive(false);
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
                case HelpKind.Breakdown: return "Appeler un mécanicien";
                case HelpKind.Lawyer: return "Demander un avocat";
                default: return "J'ai trop faim";
            }
        }

        /// <summary>Sa voiture est dans cette rue, arrêtée, usée ou à sec, et personne ne vient déjà. Le serveur vérifie.</summary>
        internal static bool CanCallMechanic(OnlineClient client)
        {
            if (client.World == null || !client.IsInStreet || client.MyCar != null || client.IsChased || client.MyHelp.Phase != HelpPhase.None) return false;
            if (client.MyDuty.IsOn && (client.MyDuty.Call != null || client.MyDuty.EscortId.Length > 0)) return false;
            Garage garage = client.World.Garage;
            return garage.Car != null && (garage.Wear >= Duty.WornEnough || garage.Fuel <= 0f) && client.Cars.TryGetValue(client.PlayerId, out RemoteCar mine)
                && !mine.Model.IsPassing && Mathf.Abs(mine.At(client.Now).Speed) < 0.5f;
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

        string Worker => client.MyHelp.WorkerName.Length > 0 ? Protocol.FirstName(client.MyHelp.WorkerName) : Someone;
        DutyKind Kind => Duty.Of(client.MyHelp.Kind);

        string Someone
        {
            get
            {
                switch (Kind)
                {
                    case DutyKind.Police: return "Un policier";
                    case DutyKind.Repair: return "Un mécanicien";
                    case DutyKind.Law: return "Un avocat";
                    default: return "Un soignant";
                }
            }
        }

        string Searching
        {
            get
            {
                switch (Kind)
                {
                    case DutyKind.Police: return "Les policiers proches répondent d'abord.";
                    case DutyKind.Repair: return "Les mécaniciens proches répondent d'abord.";
                    case DutyKind.Law: return "Les avocats en service répondent d'abord.";
                    default: return "Les soignants proches répondent d'abord.";
                }
            }
        }

        string Coming
        {
            get
            {
                switch (Kind)
                {
                    case DutyKind.Police: return "Reste où tu es, pour qu'on te trouve vite.";
                    case DutyKind.Repair: return "Reste à côté de ta voiture, sans la déplacer.";
                    case DutyKind.Law: return "Il va lire ton dossier au commissariat.";
                    default: return "Reste allongé : te lever annule l'appel.";
                }
            }
        }

        string Working
        {
            get
            {
                switch (Kind)
                {
                    case DutyKind.Repair: return "Il regarde ta voiture. Tu verras son prix avant qu'il répare.";
                    case DutyKind.Law: return "Il prépare ta défense.";
                    default: return "Laisse-toi aider. Tu donneras une note à la fin.";
                }
            }
        }

        void Call(HelpKind kind)
        {
            if (!client.IsWaitingFor(ActionKind.CallHelp)) client.Do(ActionKind.CallHelp, "", (int)kind);
        }

        /// <param name="isOnFoot">Dans la rue, à pied, les mains libres.</param>
        /// <param name="isMenuOpen">Sans aide en route, le bouton attend dans le menu.</param>
        /// <param name="isTopFree">Rien d'autre n'occupe le haut de l'écran.</param>
        public void Tick(bool isOnFoot, bool isTopFree, bool isMenuOpen)
        {
            HelpStatus help = client.MyHelp;
            TickDefence();
            bool isPillShown = isOnFoot && (isMenuOpen || help.Phase != HelpPhase.None || card != null);
            if (pill.gameObject.activeSelf != isPillShown) pill.gameObject.SetActive(isPillShown);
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

        string State => $"{client.MyHelp.Phase} {client.MyHelp.Kind} {client.MyHelp.WorkerName}" + (client.MyHelp.Phase == HelpPhase.None ? $" {string.Join(",", Reasons(DutyKind.Police))} {string.Join(",", Reasons(DutyKind.Health))} {CanCallMechanic(client)}" : "");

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
            List<HelpKind> police = Reasons(DutyKind.Police), health = Reasons(DutyKind.Health);
            bool hasBreakdown = CanCallMechanic(client);
            Open("Appeler à l'aide", Header + 2f * Title + ((police.Count + 1) / 2 + (health.Count + 1) / 2 + (hasBreakdown ? 1 : 0)) * Row + 8f);
            float y = Header, half = (Width - 2f * Pad - Gap) / 2f;
            if (hasBreakdown)
            {
                Ui.Button(card, new Rect(Pad, y, Width - 2f * Pad, Ui.Touch), NameOf(HelpKind.Breakdown), Ui.Accent, () => Call(HelpKind.Breakdown), Ui.Body, DutyHud.IconOf(DutyKind.Repair));
                y += Row;
            }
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
            Group($"Les soignants, {Ui.Money(Duty.CareFee)} sur place", "sante", health);
        }

        void DrawStatus()
        {
            HelpPhase phase = client.MyHelp.Phase;
            Open(phase == HelpPhase.Searching ? "On cherche quelqu'un" : phase == HelpPhase.Coming ? $"{Worker} est en route" : $"{Worker} est là", Header + 96f + Row + 8f);
            string words = phase == HelpPhase.Searching ? Kind == DutyKind.Repair || Kind == DutyKind.Law ? Searching : $"{NameOf(client.MyHelp.Kind)}. {Searching}"
                : phase == HelpPhase.Coming ? Coming : Working;
            Ui.Label(card, new Rect(26f, Header, Width - 52f, 84f), words, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(card, new Rect(Pad, Header + 96f, Width - 2f * Pad, Ui.Touch), "Annuler l'appel", Ui.Card, () =>
            {
                client.Do(ActionKind.CancelHelp);
                closeCard();
            }, Ui.Body, "fermer");
        }

        void DrawRating()
        {
            Open($"Comment était {Worker} ?", Header + Ui.Touch + 60f);
            AddStars(card, Header, Width);
            Ui.Label(card, new Rect(26f, Header + Ui.Touch + 8f, Width - 52f, 40f), "1 : pas bien. 5 : très bien.", Ui.Small, Ui.Muted);
        }

        void AddStars(Transform parent, float y, float width)
        {
            const int stars = 5;
            float each = (width - 2f * Pad - (stars - 1) * 8f) / stars;
            for (int i = 0; i < stars; i++)
            {
                int note = i + 1;
                Image button = Ui.Button(parent, new Rect(Pad + i * (each + 8f), y, each, Ui.Touch), null, Ui.Card, () =>
                {
                    client.Do(ActionKind.RateHelp, "", note);
                    closeCard();
                });
                Ui.Icon(button.transform, new Rect((each - 44f) / 2f, 8f, 44f, 44f), "etoile", Daylight.Amber);
                Ui.Label(button.transform, new Rect(0f, 52f, each, 36f), note.ToString(), Ui.Small, null, TextAnchor.MiddleCenter);
            }
        }

        // ---------------------------------------------------------------- En prison

        void TickDefence()
        {
            HelpStatus help = client.MyHelp;
            bool isShown = client.World != null && client.World.Law.IsJailed && client.IsInStreet && (help.Phase == HelpPhase.None ? !client.World.Law.WasDefended : Kind == DutyKind.Law);
            if (defence.gameObject.activeSelf != isShown) defence.gameObject.SetActive(isShown);
            if (!isShown) return;
            string state = $"{help.Phase} {help.WorkerName} {help.IsAgreed}";
            if (state == defenceDrawn) return;
            defenceDrawn = state;
            DrawDefence(help.Phase);
        }

        /// <summary>Rien d'autre ne s'ouvre en prison : tout tient sur ce panneau.</summary>
        void DrawDefence(HelpPhase phase)
        {
            const float inside = DefenceWidth - 2f * Pad, cancel = 150f;
            Ui.Clear(defence);
            float height;
            if (phase == HelpPhase.None)
            {
                height = Ui.Touch + 94f;
                Ui.Button(defence, new Rect(Pad, 14f, inside, Ui.Touch), NameOf(HelpKind.Lawyer), Ui.Accent, () => Call(HelpKind.Lawyer), Ui.Body, DutyHud.IconOf(DutyKind.Law));
                Ui.Label(defence, new Rect(Pad + 8f, Ui.Touch + 18f, inside - 16f, 70f), $"Ses honoraires, {Ui.Money(Duty.LawyerFee)}, ne sont dus que s'il obtient quelque chose.", Ui.Small, Ui.Muted);
            }
            else if (phase == HelpPhase.Rating)
            {
                height = Ui.Touch + 72f;
                PaperCard.Shrink(Ui.Label(defence, new Rect(Pad + 8f, 6f, inside - 16f, 48f), $"Comment était {Worker} ?", Ui.Body));
                AddStars(defence, 58f, DefenceWidth);
            }
            else
            {
                height = Ui.Touch + 32f;
                float wide = inside - cancel - Gap - 8f;
                PaperCard.Shrink(Ui.Label(defence, new Rect(Pad + 8f, 8f, wide, 44f), phase == HelpPhase.Searching ? "On cherche un avocat" : phase == HelpPhase.Coming ? $"{Worker} te défend" : $"{Worker} plaide", Ui.Body));
                Ui.Label(defence, new Rect(Pad + 8f, 50f, wide, 68f), phase == HelpPhase.Searching ? Searching : phase == HelpPhase.Coming ? Coming : Working, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                if (!client.MyHelp.IsAgreed) Ui.Button(defence, new Rect(DefenceWidth - Pad - cancel, 16f, cancel, Ui.Touch), "Annuler", Ui.Card, () => client.Do(ActionKind.CancelHelp), Ui.Small);
            }
            defence.sizeDelta = new Vector2(DefenceWidth, height);
        }
    }
}
