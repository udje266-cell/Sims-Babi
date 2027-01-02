using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le service d'un policier, d'un soignant, d'un mécanicien ou d'un avocat, dans la rue : le prendre et le rendre, l'appel en cours en haut de l'écran,
    /// le malade, la voiture ou le dossier à examiner, et un repère sur l'endroit où aller. Le serveur vérifie chaque étape.
    /// </summary>
    public sealed class DutyHud
    {
        const float Width = 760f, Height = 112f, ButtonWidth = 150f, WideButton = 190f, TopOffset = -96f, Pad = 20f, Gap = 10f;
        const float PinWidth = 176f, PinHeight = 60f, PinRise = 2.6f, EdgeX = 120f, TopEdge = 230f, BottomEdge = 260f;
        const int LongLabel = 9;
        const float CardWidth = 520f, StepOutMeters = 15f;

        /// <summary>Largeur des deux pastilles de droite, papiers compris, et hauteur de celle du service.</summary>
        public const float PillWidth = 392f, PillBottom = 248f;

        static readonly string[] Reasons =
        {
            "Accident de la route", "Dispute", "Objet perdu", "Personne suspecte", "Malaise", "Chute", "Malade de faim", "Voiture en panne", "Appel de la prison", "Début d'incendie", "Inondation", "Quelqu'un est coincé",
        };

        /// <summary>Ce que fait le policier sur place, dans l'ordre de HelpKind.</summary>
        static readonly string[] Talks = { "Tu fais le constat", "Tu calmes tout le monde", "Tu notes l'objet perdu", "Tu demandes ce qu'on a vu" };

        /// <summary>Les six ordres possibles de trois soins.</summary>
        internal static readonly int[][] Orders = { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };

        readonly OnlineClient client;
        readonly DutyGoal goal;
        readonly Func<Vector2, RectTransform> openCard;
        readonly Action closeCard;
        readonly RectTransform panel, pill, pin;
        readonly Text pillText, pinText;
        readonly Image pillIcon;
        RectTransform card;
        Text detail;
        string drawn = "", cardDrawn = "";

        /// <summary>L'appel où le soin a déjà commencé : avant, une attente veut dire que le malade répond pour le prix.</summary>
        string cared = "";

        /// <summary>L'appel est affiché en haut de l'écran.</summary>
        public bool IsShown => panel.gameObject.activeSelf;

        /// <summary>Les enquêtes d'un policier : leur bouton n'apparaît que s'il y en a.</summary>
        internal InquiryHud Inquiries { get; set; }
        int InquiryCount => Inquiries?.Count ?? 0;

        /// <param name="openCard">Ouvre une fiche à droite, à la place de celle qui y était.</param>
        public DutyHud(RectTransform parent, OnlineClient client, DutyGoal goal, Func<Vector2, RectTransform> openCard, Action closeCard)
        {
            this.client = client;
            this.goal = goal;
            this.openCard = openCard;
            this.closeCard = closeCard;
            pin = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PinWidth, PinHeight), "Repère de service");
            pin.pivot = Vector2.one * 0.5f;
            pin.GetComponent<Graphic>().raycastTarget = false;
            Ui.Icon(pin, new Rect(16f, 11f, 38f, 38f), "drapeau", Ui.Red);
            pinText = Ui.Label(pin, new Rect(64f, 0f, PinWidth - 76f, PinHeight), "", Ui.Small);
            pin.gameObject.SetActive(false);

            pill = Pill(parent, PillBottom, PillWidth, 0f, "travail", ToggleCard, out pillText, out pillIcon);
            panel = Ui.Anchored(parent, new Vector2(0.5f, 1f), new Vector2(0f, TopOffset), new Vector2(PanelWidth, Height), Ui.Panel, "Intervention");
            panel.gameObject.SetActive(false);
        }

        static float PanelWidth => Mathf.Min(Width, Ui.Width - 2f * Ui.Margin);

        /// <summary>Un bouton blanc posé à droite, au-dessus des menus.</summary>
        internal static RectTransform Pill(RectTransform parent, float bottom, float width, float fromRight, string icon, Action onClick, out Text label, out Image picture)
        {
            RectTransform pill = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin - fromRight, bottom), new Vector2(width, Ui.Touch), Ui.Panel, "Pastille");
            pill.gameObject.AddComponent<UnderPhone>();
            picture = Ui.Icon(pill, new Rect(22f, 25f, 42f, 42f), icon, Ui.Accent);
            label = PaperCard.Shrink(Ui.Label(pill, new Rect(78f, 0f, width - 94f, Ui.Touch), "", Ui.Small));
            Ui.MakeClickable(pill.GetComponent<Graphic>(), onClick);
            pill.gameObject.SetActive(false);
            Desk.Pin(pill);
            return pill;
        }

        DutyKind Kind => Duty.In(client.World);
        bool HasLicence => client.World.Garage.HasLicence;

        internal static string IconOf(DutyKind kind)
        {
            switch (kind)
            {
                case DutyKind.Police: return "police";
                case DutyKind.Repair: return "voiture";
                case DutyKind.Law: return "papier";
                case DutyKind.Fire: return "eau";
                default: return "sante";
            }
        }

        static bool HasServiceCar(DutyKind kind) => kind != DutyKind.Law && kind != DutyKind.Fire;
        static string CarName(DutyKind kind) => kind == DutyKind.Police ? "la voiture de police" : kind == DutyKind.Repair ? "la dépanneuse" : "l'ambulance";

        /// <summary>Seul un soin demande un diplôme : le mécanicien et l'avocat font tout eux-mêmes.</summary>
        bool CanTreat(DutyKind kind) => kind != DutyKind.Health || Duty.CanCare(client.World.Job?.Id ?? "");

        /// <summary>« 1 min 20 » ou « 14 s ».</summary>
        static string Left(long until, long now)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt((until - now) / 1000f));
            return seconds >= 60 ? $"{seconds / 60} min {seconds % 60:00}" : $"{seconds} s";
        }

        /// <param name="isFree">Faux en prison, en visite, ou pendant une activité qui prend tout l'écran.</param>
        /// <param name="isOnFoot">Dans la rue, à pied.</param>
        /// <param name="isLower">Une course ou une poursuite occupe déjà le haut de l'écran.</param>
        public void Tick(bool isFree, bool isOnFoot, bool isLower)
        {
            DutyState duty = client.MyDuty;
            bool hasPill = isOnFoot && (Kind != DutyKind.None || duty.IsOn);
            if (pill.gameObject.activeSelf != hasPill) pill.gameObject.SetActive(hasPill);
            if (hasPill)
            {
                pillText.text = duty.IsOn ? duty.Done == 0 ? "En service" : $"En service, {Count(duty.Done)}" : duty.SuspendedDays > 0 ? "Service suspendu" : "Prendre mon service";
                Sprite icon = Ui.Sprite(IconOf(duty.IsOn ? duty.Kind : Kind));
                if (icon != null && pillIcon.sprite != icon) pillIcon.sprite = icon;
            }
            if (card != null && cardDrawn != CardState) DrawCard();

            HelpCall call = duty.IsOn ? duty.Call : null;
            bool isShown = isFree && (call != null && call.Step != HelpStep.Done || duty.IsOn && duty.EscortId.Length > 0);
            if (panel.gameObject.activeSelf != isShown) panel.gameObject.SetActive(isShown);
            if (!isShown)
            {
                drawn = "";
                return;
            }
            panel.anchoredPosition = new Vector2(0f, TopOffset - (isLower ? Height + 12f : 0f));
            string state = call == null ? $"escorte {duty.EscortId}" : $"{call.Id} {call.Step} {CanAct(call)} {call.Until > 0} {duty.HasCar} {HasLicence} {client.World.Job?.Id}";
            if (state != drawn)
            {
                drawn = state;
                Draw(duty, call);
            }
            detail.text = call == null ? DescribeEscort() : Describe(call);
        }

        static string Count(int done) => done == 1 ? "1 intervention" : $"{done} interventions";

        // ---------------------------------------------------------------- L'appel en cours

        /// <summary>Assez près pour l'étape suivante.</summary>
        bool CanAct(HelpCall call)
        {
            switch (call.Step)
            {
                case HelpStep.Going: return IsBeside();
                // Un geste en cours a une heure de fin : on attend.
                case HelpStep.Caring: return call.Until == 0;
                case HelpStep.Carrying: return call.Until == 0 && IsBeside();
                default: return false;
            }
        }

        /// <summary>L'avocat commence à l'accueil d'un commissariat, pas devant sa porte.</summary>
        bool IsBeside() => client.MyCar == null && (Duty.Of(client.MyDuty.Call.Kind) != DutyKind.Law || StreetMap.IsStation(client.StreetCommuneId)) && goal.TryFind(out string communeId, out MapPoint place) && communeId == client.StreetCommuneId
            && StreetMap.Distance(goal.MyPlace, place) <= Duty.ReachMeters;

        void Draw(DutyState duty, HelpCall call)
        {
            Ui.Clear(panel);
            panel.sizeDelta = new Vector2(PanelWidth, Height);
            if (call == null)
            {
                string who = client.Players.TryGetValue(duty.EscortId, out RemotePlayer escorted) ? Protocol.FirstName(escorted.Name) : "la personne";
                Head("police", $"Emmène {who} au commissariat", null, null, null, null);
                return;
            }
            string name = Protocol.FirstName(call.ClientName);
            DutyKind kind = Duty.Of(call.Kind);
            string icon = IconOf(kind);
            bool canAct = CanAct(call);
            void TakeCar() => client.Do(ActionKind.TakeServiceCar, "", 1);
            void Next() => client.Do(ActionKind.NextStep, call.Id);
            void Leave() => client.Do(ActionKind.AnswerHelp, call.Id, 0);
            switch (call.Step)
            {
                case HelpStep.Offered:
                    Head(icon, Reasons[(int)call.Kind], "J'y vais", () => client.Do(ActionKind.AnswerHelp, call.Id, 1), "Laisser", Leave);
                    break;
                case HelpStep.Going:
                    if (kind == DutyKind.Law) Head(icon, canAct ? "Lis son dossier" : "Va à l'accueil d'un commissariat", canAct ? "Lire" : null, Next, "Laisser", Leave);
                    else Head(icon, kind == DutyKind.Police || kind == DutyKind.Fire ? $"Va voir {name}" : kind == DutyKind.Repair ? $"Va dépanner {name}" : $"Va aider {name}", canAct ? kind == DutyKind.Police ? "Parler" : "Examiner" : null, Next, "Laisser", Leave);
                    break;
                case HelpStep.Talking:
                    Head(icon, kind == DutyKind.Law ? $"Tu lis le dossier de {name}" : Talks[Mathf.Min((int)call.Kind, Talks.Length - 1)], null, null, null, null);
                    break;
                case HelpStep.Examining: Head(icon, kind == DutyKind.Fire ? "Tu regardes ce qui se passe" : kind == DutyKind.Repair ? "Tu examines sa voiture" : $"Tu examines {name}", null, null, null, null); break;
                case HelpStep.Caring: DrawCare(call, kind, name, canAct, Next, TakeCar); break;
                case HelpStep.Carrying:
                    // Sans permis, on ne propose pas un volant qu'il ne pourrait pas prendre : une ambulance du jeu vient.
                    string other = call.Until == 0 && !duty.HasCar && HasLicence ? kind == DutyKind.Repair ? "Dépanneuse" : "Ambulance" : null;
                    Head(icon, kind == DutyKind.Repair ? "Direction le garage" : $"{name} part à l'hôpital", canAct ? kind == DutyKind.Repair ? "Charger" : "Brancard" : null, Next, other, TakeCar);
                    break;
                default:
                    if (kind == DutyKind.Repair) Head(icon, "Emmène sa voiture au garage", null, null, !duty.HasCar && HasLicence ? "Dépanneuse" : null, TakeCar);
                    else Head(icon, $"Conduis {name} à l'hôpital", null, null, null, null);
                    break;
            }
        }

        /// <summary>Une ligne de titre, une de détail, et les boutons à droite.</summary>
        void Head(string icon, string title, string main, Action onMain, string other, Action onOther)
        {
            float right = PanelWidth - Gap;
            Ui.Icon(panel, new Rect(24f, 32f, 48f, 48f), icon, Ui.Accent);
            void Add(string label, Color color, Action onClick)
            {
                if (label == null) return;
                float wide = label.Length > LongLabel ? WideButton : ButtonWidth;
                right -= wide;
                Ui.Button(panel, new Rect(right, 10f, wide, Ui.Touch), label, color, onClick, Ui.Small);
                right -= Gap;
            }
            Add(main, Ui.Accent, onMain);
            Add(other, Ui.Card, onOther);
            PaperCard.Shrink(Ui.Label(panel, new Rect(90f, 12f, right - 96f, 46f), title, Ui.Body));
            detail = PaperCard.Shrink(Ui.Label(panel, new Rect(90f, 56f, right - 96f, 42f), "", Ui.Small, Ui.Muted));
        }

        string Describe(HelpCall call)
        {
            string left = call.Until > 0 ? Left(call.Until, client.Now) : "";
            DutyKind kind = Duty.Of(call.Kind);
            string And(string words) => left.Length > 0 ? $"{words}, {left}" : words;
            switch (call.Step)
            {
                case HelpStep.Offered: return kind == DutyKind.Law ? $"{Protocol.FirstName(call.ClientName)}, {left}" : $"{Where(call.CommuneId, call.Place)}, {left}";
                case HelpStep.Going:
                    bool isKnown = goal.TryFind(out string communeId, out MapPoint place);
                    if (isKnown && client.MyCar != null && communeId == client.StreetCommuneId && StreetMap.Distance(goal.MyPlace, place) < StepOutMeters) return "C'est ici : descends de voiture";
                    // Dans un autre bâtiment, aucun chemin à montrer.
                    if (kind == DutyKind.Law && !isKnown) return And("Sors d'abord dans la rue");
                    return And(isKnown ? Where(communeId, place) : Where(call.CommuneId, call.Place));
                case HelpStep.Talking: return And(kind == DutyKind.Law ? "Reste à l'accueil" : "Reste près de lui");
                case HelpStep.Examining: return And(kind == DutyKind.Fire ? "Reste sur place" : kind == DutyKind.Repair ? "Reste près de la voiture" : "Reste près de lui");
                case HelpStep.Caring:
                    if (call.Until > 0) return And(cared == call.Id || !client.Players.TryGetValue(call.ClientId, out RemotePlayer patient) || patient.IsNpc ? Working(kind) : Waiting(kind));
                    return !CanTreat(kind) ? "Un collègue peut donner le soin" : kind == DutyKind.Repair ? "Une seule réparation convient" : kind == DutyKind.Fire ? "Une seule façon de faire est la bonne" : kind == DutyKind.Law ? "Un seul de ces arguments est le bon" : "Un seul de ces soins est le bon";
                case HelpStep.Carrying:
                    if (call.Until > 0) return And(kind == DutyKind.Repair ? "On charge la voiture" : "On l'installe sur le brancard");
                    if (client.MyDuty.HasCar) return client.MyCar != null ? "Gare-toi tout près, puis descends" : kind == DutyKind.Repair ? "Ta dépanneuse doit être tout près" : "Ton ambulance doit être tout près";
                    return "Sinon, une autre viendra";
                case HelpStep.Driving:
                    if (client.MyCar == null) return And(kind == DutyKind.Repair ? client.MyDuty.HasCar ? "Prends le volant de la dépanneuse" : "Prends la dépanneuse" : "Prends le volant de l'ambulance");
                    return And(goal.WayOut is RoadExit exit ? $"Prends la route vers {client.World.City.FindPlace(exit.To)?.Name}" : "Sors de la commune");
                default: return "";
            }
        }

        static string Working(DutyKind kind) => kind == DutyKind.Fire ? "Tu t'en occupes" : kind == DutyKind.Repair ? "La réparation est en cours" : kind == DutyKind.Law ? "Le juge t'écoute" : "Le soin est en cours";
        static string Waiting(DutyKind kind) => kind == DutyKind.Repair ? "Il répond pour le prix" : kind == DutyKind.Law ? "Il répond pour tes honoraires" : "Il répond pour le prix du soin";

        string DescribeEscort() => goal.TryFind(out string street, out MapPoint door) ? $"{Where(street, door)}, à pied ou dans ta patrouille" : "Reste près de lui";

        /// <summary>« À 40 m », ou « À Cocody ».</summary>
        string Where(string communeId, MapPoint place) => "À" + Near(communeId, place).Substring(1);

        string Near(string communeId, MapPoint place) => communeId == client.StreetCommuneId
            ? $"à {Mathf.RoundToInt(StreetMap.Distance(goal.MyPlace, place))} m" : $"à {client.World.City.FindPlace(communeId)?.Name}";

        // ---------------------------------------------------------------- Le bon soin, la bonne réparation, le bon argument

        void DrawCare(HelpCall call, DutyKind kind, string name, bool canAct, Action onNext, Action onCar)
        {
            const float line = 56f;
            Case known = Case.Find(call.CaseId);
            bool canCare = CanTreat(kind), needsTruck = kind == DutyKind.Repair && known != null && known.NeedsHospital && !client.MyDuty.HasCar && HasLicence;
            Head(IconOf(kind), kind == DutyKind.Fire ? "Que fais-tu ?" : kind == DutyKind.Repair ? "Répare sa voiture" : kind == DutyKind.Law ? $"Plaide pour {name}" : $"Soigne {name}", canAct && !canCare ? "Collègue" : null, () =>
            {
                cared = call.Id;
                onNext();
            }, needsTruck ? "Dépanneuse" : null, onCar);
            float y = Height;
            AddFact(kind == DutyKind.Law ? "Tu lis" : "Tu vois", known?.Signs ?? "", y, line);
            AddFact(kind == DutyKind.Law ? "Preuve" : "C'est", known?.Finding ?? "", y += line, line);
            y += line + 8f;
            if (known != null && canAct && canCare)
                foreach (int rank in Orders[Hash(call.Id) % Orders.Length])
                {
                    int care = rank;
                    // Le serveur connaît les soins dans leur ordre d'origine.
                    Ui.Button(panel, new Rect(Pad, y, PanelWidth - 2f * Pad, Ui.Touch), known.Cares[care], Ui.Card, () =>
                    {
                        cared = call.Id;
                        client.Do(ActionKind.GiveCare, call.Id, care);
                    });
                    y += Ui.Touch + Gap;
                }
            panel.sizeDelta = new Vector2(PanelWidth, y + 10f);
        }

        void AddFact(string label, string words, float y, float height)
        {
            Ui.Label(panel, new Rect(Pad + 6f, y, 110f, height), label, Ui.Small, Ui.Muted);
            PaperCard.Shrink(Ui.Label(panel, new Rect(Pad + 120f, y, PanelWidth - 2f * Pad - 126f, height), words, Ui.Body));
        }

        /// <summary>Le même nombre sur tous les téléphones et à chaque retour : l'ordre des choix ne bouge pas pendant l'appel.</summary>
        static int Hash(string id)
        {
            uint hash = 2166136261;
            foreach (char letter in id) hash = (hash ^ letter) * 16777619;
            return (int)((hash >> 8) & 0xffff);
        }

        // ---------------------------------------------------------------- La fiche du service

        void ToggleCard()
        {
            DutyState duty = client.MyDuty;
            if (!duty.IsOn && duty.SuspendedDays == 0)
            {
                if (!client.IsWaitingFor(ActionKind.SetDuty)) client.Do(ActionKind.SetDuty, "", 1);
                return;
            }
            if (card != null) closeCard();
            else DrawCard();
        }

        string CardState
        {
            get
            {
                DutyState duty = client.MyDuty;
                return $"{duty.IsOn} {duty.Kind} {duty.HasCar} {duty.SuspendedDays} {duty.Done} {duty.WrongFines} {duty.Earned} {HasLicence} {InquiryCount}";
            }
        }

        void DrawCard()
        {
            const float line = 48f, inside = CardWidth - 52f, half = CardWidth - 36f;
            DutyState duty = client.MyDuty;
            cardDrawn = CardState;
            if (!duty.IsOn)
            {
                if (duty.SuspendedDays == 0)
                {
                    closeCard();
                    return;
                }
                card = openCard(new Vector2(CardWidth, 380f));
                Ui.Label(card, new Rect(26f, 14f, inside - Ui.Touch, 86f), "Service suspendu", Ui.Heading);
                Ui.Label(card, new Rect(26f, 116f, inside, 240f), $"Tu as mis {Duty.MaxWrongFines} contraventions sans motif dans la même journée.\n\nTu pourras reprendre dans {duty.SuspendedDays} jour{(duty.SuspendedDays > 1 ? "s" : "")} de jeu. Ton salaire continue.",
                    Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                return;
            }
            bool isPolice = duty.Kind == DutyKind.Police, hasServiceCar = HasServiceCar(duty.Kind), canDrive = HasLicence || duty.HasCar;
            float height = 116f + (isPolice ? 3f : 2f) * line + 90f + ((hasServiceCar ? 2f : 1f) + (InquiryCount > 0 ? 1f : 0f)) * (Ui.Touch + Gap) + 10f;
            card = openCard(new Vector2(CardWidth, height));
            Ui.Label(card, new Rect(26f, 14f, inside - Ui.Touch, 86f), "Mon service", Ui.Heading);
            float y = 116f;
            void Fact(string label, string value, Color? color = null)
            {
                Ui.Label(card, new Rect(26f, y, inside, line), label, Ui.Small, Ui.Muted);
                Ui.Label(card, new Rect(26f, y, inside, line), value, Ui.Small, color, TextAnchor.MiddleRight);
                y += line;
            }
            Fact("Interventions du jour", duty.Done.ToString());
            Fact("Primes du jour", Ui.Money(duty.Earned));
            if (isPolice) Fact("Contraventions sans motif", $"{duty.WrongFines} sur {Duty.MaxWrongFines}", duty.WrongFines > 0 ? Ui.Warning : (Color?)null);
            Ui.Label(card, new Rect(26f, y + 6f, inside, 76f), $"Une prime demande {Duty.MinStars} étoiles au moins. {Duty.MaxPaidPerDay} primes par jour au plus.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            y += 90f;
            if (InquiryCount > 0)
            {
                Ui.Button(card, new Rect(18f, y, half, Ui.Touch), $"Enquêtes, {InquiryCount}", Ui.Card, Inquiries.Open, Ui.Body, "loupe");
                y += Ui.Touch + Gap;
            }
            if (hasServiceCar && canDrive) Ui.Button(card, new Rect(18f, y, half, Ui.Touch), duty.HasCar ? $"Rendre {CarName(duty.Kind)}" : $"Sortir {CarName(duty.Kind)}", duty.HasCar ? Ui.Card : Ui.Accent, () =>
            {
                client.Do(ActionKind.TakeServiceCar, "", client.MyDuty.HasCar ? 0 : 1);
                closeCard();
            }, Ui.Body, "voiture");
            else if (hasServiceCar) Ui.Label(card, new Rect(26f, y, inside, Ui.Touch), $"Avec le permis, tu pourras conduire {CarName(duty.Kind)}.", Ui.Small, Ui.Muted);
            if (hasServiceCar) y += Ui.Touch + Gap;
            Ui.Button(card, new Rect(18f, y, half, Ui.Touch), "Finir mon service", Ui.Card, () =>
            {
                client.Do(ActionKind.SetDuty, "", 0);
                closeCard();
            }, Ui.Body, "sortie");
        }

        // ---------------------------------------------------------------- Le repère

        /// <summary>Le repère suit la personne ; hors de l'écran, il se range au bord, du bon côté.</summary>
        public void TickPin(Camera view, float labelScale)
        {
            bool isShown = panel.gameObject.activeSelf && goal.TryFind(out string communeId, out MapPoint place) && TryLocal(communeId, ref place);
            if (pin.gameObject.activeSelf != isShown) pin.gameObject.SetActive(isShown);
            if (!isShown) return;
            goal.TryFind(out string to, out MapPoint point);
            TryLocal(to, ref point);
            Vector3 screen = view.WorldToScreenPoint(new Vector3(point.X, PinRise, point.Y));
            float x = screen.x * labelScale, y = screen.y * labelScale;
            // Derrière la caméra, l'image est à l'envers.
            if (screen.z < 0f)
            {
                x = Ui.Width - x;
                y = 0f;
            }
            // En voiture, il reste à gauche du GPS.
            float right = Gps.IsShown ? Ui.Width - Gps.Width - 2f * Ui.Margin - PinWidth / 2f : Ui.Width - EdgeX;
            pin.anchoredPosition = new Vector2(Mathf.Clamp(x, EdgeX, right), Mathf.Clamp(y, BottomEdge, Ui.Height - TopEdge));
            pinText.text = $"{Mathf.RoundToInt(StreetMap.Distance(goal.MyPlace, point))} m";
        }

        /// <summary>Dans une autre commune, le repère montre la route qui y mène ; à pied, il n'y en a pas.</summary>
        bool TryLocal(string communeId, ref MapPoint place)
        {
            string here = client.StreetCommuneId;
            if (communeId == here) return true;
            if (client.MyCar == null) return false;
            var way = Roads.Way(here, communeId);
            RoadExit exit = way.Count > 0 ? Roads.Of(here).ExitTo(way[0], client.MyCar.At(client.Now).Place) : null;
            if (exit != null) place = exit.Place;
            return exit != null;
        }
    }
}
