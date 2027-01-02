using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// La planque, dans la rue : une pastille sur sa porte, que seuls les membres voient, et sa carte quand on est devant.
    /// On y verse, on y retire, et le chef y choisit un coup. Rien ne la montre aux autres joueurs.
    /// </summary>
    public sealed class HideoutHud
    {
        const float CardWidth = 640f, Head = 112f, Pad = 18f, Gap = 10f, Inside = CardWidth - 2f * Pad, Line = 44f, Step = Ui.Touch + Gap;
        const float PinWidth = 230f, PinHeight = 72f, PinRise = 2.4f, SightMeters = 30f;
        static readonly int[] Amounts = { 5000, 10000, 25000, 50000, 100000, 200000 };

        enum Page { Home, In, Out, Jobs, Job }

        readonly OnlineClient client;
        readonly DutyGoal goal;
        readonly Func<Vector2, RectTransform> openCard;
        readonly Action closeCard;
        readonly RectTransform pin;
        readonly Text pinText;
        RectTransform card;
        Page page;
        GangJob job;
        string drawn = "";
        bool isFree;

        /// <param name="openCard">Ouvre une fiche à droite, à la place de celle qui y était.</param>
        public HideoutHud(RectTransform parent, OnlineClient client, DutyGoal goal, Func<Vector2, RectTransform> openCard, Action closeCard)
        {
            this.client = client;
            this.goal = goal;
            this.openCard = openCard;
            this.closeCard = closeCard;
            pin = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PinWidth, PinHeight), "Planque");
            pin.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pin, new Rect(22f, 17f, 38f, 38f), "cadenas", Daylight.Ink);
            pinText = Ui.Label(pin, new Rect(72f, 0f, PinWidth - 84f, PinHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pin, new Rect(0f, -10f, PinWidth, Ui.Touch), Color.clear), Open);
            pin.gameObject.SetActive(false);
            Desk.Pin(pin);
        }

        bool IsOnJob => client.MyHeist.Step != HeistStep.None;
        bool IsHere => GangWords.HasHideout(client) && client.MyGang.CommuneId == client.StreetCommuneId;

        /// <summary>À pied, devant la porte, sans coup en cours : pendant un coup, la bande du haut suffit.</summary>
        public bool IsAtDoor => IsHere && !IsOnJob && client.MyCar == null && client.Me != null && StreetMap.Distance(goal.MyPlace, client.MyGang.Door) <= GangWords.NearMeters;

        /// <param name="isOnFoot">Dans la rue, à pied, les mains libres.</param>
        public void Tick(bool isOnFoot)
        {
            isFree = isOnFoot;
            if (card == null) return;
            if (!isOnFoot || !IsAtDoor) Shut();
            else if (drawn != State) Draw();
        }

        /// <summary>De loin, la distance ; devant la porte, un bouton.</summary>
        public void TickPin(Camera view, float labelScale)
        {
            float away = isFree && IsHere && card == null ? StreetMap.Distance(goal.MyPlace, client.MyGang.Door) : float.MaxValue;
            bool isShown = away <= SightMeters && (!IsOnJob || away > GangWords.NearMeters);
            if (isShown)
            {
                MapPoint door = client.MyGang.Door;
                Vector3 screen = view.WorldToScreenPoint(new Vector3(door.X, PinRise, door.Y));
                // Hors de vue, elle ne vient pas se coller au bord : le GPS sert à la retrouver.
                isShown = away <= GangWords.NearMeters || screen.z > 0f && screen.x >= 0f && screen.x <= Screen.width;
                pin.anchoredPosition = Ui.Float(screen, labelScale, PinWidth);
                pinText.text = away <= GangWords.NearMeters ? "Planque" : $"{Mathf.RoundToInt(away)} m";
            }
            if (pin.gameObject.activeSelf != isShown) pin.gameObject.SetActive(isShown);
        }

        /// <summary>Ouvre la carte de la planque ; rien si l'on n'est pas devant.</summary>
        public void Open()
        {
            if (!IsAtDoor) return;
            client.Do(ActionKind.AskGang);
            Show(Page.Home);
        }

        /// <summary>Unity ne détruit la carte qu'en fin d'image : on l'oublie tout de suite, sinon elle se rouvrirait.</summary>
        void Shut()
        {
            card = null;
            closeCard();
        }

        void Show(Page next)
        {
            page = next;
            Draw();
        }

        string State => $"{page} {job?.Id} {client.GangVersion} {client.World.Money} {GangWords.IsBusy(client)} {client.Now / 60000}";

        void Draw()
        {
            drawn = State;
            switch (page)
            {
                case Page.In: DrawAmounts(true); break;
                case Page.Out: DrawAmounts(false); break;
                case Page.Jobs: DrawJobs(); break;
                case Page.Job: DrawJob(); break;
                default: DrawHome(); break;
            }
        }

        void Start(string title, float height)
        {
            card = openCard(new Vector2(CardWidth, height));
            PaperCard.Shrink(Ui.Label(card, new Rect(26f, 14f, CardWidth - 52f - Ui.Touch, 84f), title, Ui.Heading));
        }

        void Fact(ref float y, string label, string value, Color? color = null)
        {
            Ui.Label(card, new Rect(26f, y, CardWidth - 52f, Line), label, Ui.Small, Ui.Muted);
            Ui.Label(card, new Rect(26f, y, CardWidth - 52f, Line), value, Ui.Small, color, TextAnchor.MiddleRight);
            y += Line;
        }

        void Button(Rect area, string label, Color color, Action onClick, string icon = null)
        {
            bool isOn = onClick != null && !GangWords.IsBusy(client);
            Ui.Button(card, area, label, isOn ? color : Ui.Disabled, isOn ? onClick : null, Ui.Small, icon);
        }

        // ---------------------------------------------------------------- La carte

        void DrawHome()
        {
            Gang gang = client.MyGang;
            bool isChief = GangWords.IsChief(client);
            Start("Planque", Head + 4f * Line + 14f + Step + (isChief ? Step : Line) + 8f);
            float y = Head, half = (Inside - Gap) / 2f;
            Fact(ref y, "Caisse", Ui.Money(gang.Till));
            Fact(ref y, "Loyer payé, encore", RealTime.Left(gang.RentUntil, client.Now));
            Fact(ref y, "Membres prêts", $"{GangWords.ReadyCount(gang)} sur {gang.Members.Count}");
            Ui.Label(card, new Rect(26f, y, CardWidth - 52f, Line), GangWords.HeatText(gang), Ui.Small, GangWords.HeatColor(gang));
            y += Line + 14f;
            Button(new Rect(Pad, y, half, Ui.Touch), "Verser", Ui.Card, () => Show(Page.In), "argent");
            Button(new Rect(Pad + half + Gap, y, half, Ui.Touch), "Retirer", Ui.Card, gang.Till > 0 ? () => Show(Page.Out) : (Action)null, "argent");
            y += Step;
            if (isChief) Button(new Rect(Pad, y, Inside, Ui.Touch), "Choisir un coup", Ui.Accent, () => Show(Page.Jobs), "carte");
            else Ui.Label(card, new Rect(26f, y, CardWidth - 52f, Line), "Le chef choisit les coups, ici.", Ui.Small, Ui.Muted);
        }

        void DrawAmounts(bool isIn)
        {
            Gang gang = client.MyGang;
            Start(isIn ? "Verser dans la caisse" : "Retirer de la caisse", Head + Line + 2f * Step + 78f + Step + 8f);
            float y = Head, each = (Inside - 2f * Gap) / 3f;
            // On montre ce qui est possible ; le serveur refait le compte.
            int most = isIn ? Math.Min(client.World.Money, Gang.MaxTill - gang.Till) : gang.Till;
            Fact(ref y, isIn ? "J'ai en liquide" : "En caisse", Ui.Money(isIn ? client.World.Money : gang.Till));
            for (int i = 0; i < Amounts.Length; i++)
            {
                int amount = Amounts[i];
                bool isAllowed = amount <= most && (isIn || GangWords.IsChief(client) || amount <= Gang.MemberLimit);
                Button(new Rect(Pad + i % 3 * (each + Gap), y + i / 3 * Step, each, Ui.Touch), Ui.Money(amount), Ui.Card, isAllowed ? () => Move(isIn ? amount : -amount) : (Action)null);
            }
            y += 2f * Step;
            string note = isIn ? $"La caisse garde {Ui.Money(Gang.MaxTill)} au plus. Ce que tu verses est au groupe." : GangWords.IsChief(client) ? "Les membres voient la caisse baisser." : $"{Ui.Money(Gang.MemberLimit)} au plus par jour réel.";
            Ui.Label(card, new Rect(26f, y, CardWidth - 52f, 74f), note, Ui.Small, Ui.Muted);
            y += 78f;
            Button(new Rect(Pad, y, Inside, Ui.Touch), "Revenir", Ui.Card, () => Show(Page.Home));
        }

        void Move(int amount)
        {
            GangWords.Do(client, ActionKind.MoveGangCash, "", amount);
            Show(Page.Home);
        }

        // ---------------------------------------------------------------- Choisir un coup

        void DrawJobs()
        {
            const float row = 100f, right = 176f, tall = 540f;
            Start("Choisir un coup", Head + tall + 8f);
            // Une rangée dépasse : la liste défile, et la carte laisse voir l'heure.
            RectTransform list = Ui.Scroll(card, new Rect(Pad, Head, Inside, tall), new Vector2(Inside, GangJob.All.Count * row));
            for (int i = 0; i < GangJob.All.Count; i++)
            {
                GangJob one = GangJob.All[i];
                Image line = Ui.Box(list, new Rect(0f, i * row, Inside, Ui.Touch), Ui.Card);
                Ui.MakeClickable(line, () =>
                {
                    job = one;
                    Show(Page.Job);
                });
                Ui.Icon(line.transform, new Rect(18f, 24f, 44f, 44f), GangWords.IconOf(one), Ui.Accent);
                PaperCard.Shrink(Ui.Label(line.transform, new Rect(78f, 6f, Inside - 84f - right, 44f), one.Name, Ui.Body));
                PaperCard.Shrink(Ui.Label(line.transform, new Rect(78f, 48f, Inside - 84f - right, 38f), $"{one.Roles.Length} rôles, {GangWords.PlaceOf(client, one)}", Ui.Small, Ui.Muted));
                Ui.Label(line.transform, new Rect(Inside - right, 6f, right - 18f, 44f), Ui.Money(one.Gain), Ui.Small, Ui.Gain, TextAnchor.MiddleRight);
                Ui.Label(line.transform, new Rect(Inside - right, 48f, right - 18f, 38f), "chacun", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            }
        }

        void DrawJob()
        {
            if (job == null)
            {
                page = Page.Home;
                Draw();
                return;
            }
            var names = new List<string>();
            foreach (GangRole role in job.Roles) names.Add(role.Name);
            int ready = GangWords.ReadyCount(client.MyGang);
            Start(job.Name, Head + 3f * Line + 196f + 2f * Step + 8f);
            float y = Head;
            Fact(ref y, "Si tout réussit, chacun", Ui.Money(job.Gain), Ui.Gain);
            Fact(ref y, "Où", GangWords.PlaceOf(client, job));
            Fact(ref y, "Quand", job.IsNight ? "La nuit, magasins fermés" : "À toute heure");
            Ui.Label(card, new Rect(26f, y + 4f, CardWidth - 52f, 74f), "Rôles : " + string.Join(", ", names), Ui.Small);
            Ui.Label(card, new Rect(26f, y + 80f, CardWidth - 52f, 110f), $"Chacun a un seul coup par jour réel. L'équipe a {Gang.GatherSeconds / 60} minutes pour se présenter ici. Même réussi, un coup laisse des indices.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            y += 196f;
            var place = new Rect(Pad, y, Inside, Ui.Touch);
            if (ready < Gang.MinCrew) Ui.Label(card, place, $"Il faut {Gang.MinCrew} membres en ligne et libres. Vous êtes {ready}.", Ui.Small, PhoneScreen.AmberText, TextAnchor.MiddleCenter);
            else Button(place, "Lancer le coup", Ui.Accent, () =>
            {
                GangWords.Do(client, ActionKind.StartHeist, job.Id);
                Shut();
            });
            Button(new Rect(Pad, y + Step, Inside, Ui.Touch), "Revenir", Ui.Card, () => Show(Page.Jobs));
        }
    }
}
