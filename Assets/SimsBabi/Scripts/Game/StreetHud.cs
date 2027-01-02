using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la rue et des maisons où l'on est en visite : besoins du joueur, discussion, amis et fiche d'un joueur.</summary>
    public sealed class StreetHud
    {
        internal static readonly string[] ReportReasons = { "Insultes", "Arnaque", "Harcèlement", "Autre" };
        const float RowHeight = 104f, HeaderHeight = 116f, PlayerHeader = 156f, AboveCard = 16f + NeedCard.Height + 12f;

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly ChatBox chat;
        readonly RoleplayPanel roleplay;
        const float WriteWidth = 2f * Ui.Touch + 8f;
        readonly RectTransform outside;
        readonly NeedChips needs;
        readonly StreetBar bar;
        readonly NeedCard life;
        readonly RectTransform write;
        readonly bool isNarrow = Ui.Width < 1500f;
        /// <summary>Le joystick, à pied.</summary>
        public Joystick Stick { get; }
        readonly RectTransform leaveSpot;
        readonly GameObject mainDock, menuBadge;
        readonly Image menuIcon;
        bool isMenuOpen;

        public bool IsMenuOpen => isMenuOpen;

        /// <summary>Montre ou range tout ce qui ne sert pas en marchant.</summary>
        public void ShowMenu(bool isOpen)
        {
            isMenuOpen = isOpen;
            menuIcon.sprite = Ui.Sprite("Icones/" + (isOpen ? "fermer" : "etage"));
        }

        readonly GameObject requestBadge, unread, freeDock, leaveDock, carDock;
        readonly LawHud law;
        readonly Text requestCount;
        /// <summary>Amis, demandes et messages.</summary>
        public SocialScreen Social { get; }
        readonly BagPanel bag;
        readonly TrunkPanel trunk;
        readonly PaperPanel papers;
        readonly PaperCard paperCard;
        readonly RectTransform paperButton;
        RectTransform card;
        string lastPlace = "";
        bool isWriting;

        public GameObject Root { get; }
        public MaquisMenu Maquis { get; }
        public PlaceMenu Places { get; }
        public ShiftHud Shift { get; }

        /// <summary>À pied dans la rue ou dans un bâtiment, sans rien qui couvre l'écran.</summary>
        public bool IsStrolling { get; private set; }
        public StrollMenu Strollers { get; }
        public VacantMenu Vacant { get; }
        public KioskMenu Kiosks { get; }
        public DoorMenu Doors { get; }
        public LotMenu Lots { get; }

        /// <summary>Devant chez soi : poster un manuscrit, lire les réponses.</summary>
        public MailboxMenu Mailbox { get; }
        public FanBubble Fans { get; }

        /// <summary>Ouvre l'appli Factures, d'un appui sur la pastille rouge.</summary>
        public Action OnBills;
        public CarMenu Cars { get; }
        public TripHud Trips { get; }

        /// <summary>Le service d'un policier ou d'un soignant.</summary>
        public DutyHud Duty { get; }

        /// <summary>Le service dans une entreprise jouée.</summary>
        readonly CompanyHud company;
        readonly HelpHud help;

        /// <summary>Le groupe illégal : la porte de sa planque, le coup en cours, et ce que la police en cherche.</summary>
        public HideoutHud Hideout { get; }
        public HeistHud Heist { get; }
        public InquiryHud Inquiries { get; }
        public GangCard Gang { get; }
        readonly TalkCard talk;
        readonly FestivalPill festival;
        readonly AskedCard question;
        readonly CourtCard courted;
        readonly TogetherPanel together;

        /// <summary>Joueur que l'on contrôle : sa fiche se ferme s'il s'en va.</summary>
        string controlled = "";
        readonly DriveHud driving;

        /// <summary>Le dernier choc de la voiture que l'on conduit, une seule fois.</summary>
        public float TakeShock() => driving.TakeShock();

        /// <summary>Le pompiste fait couler le carburant.</summary>
        public bool IsPumping => driving.IsPumping;
        readonly TravelMenu travel;
        readonly AreaMenu areas;
        readonly TravelMap map;
        readonly DeskScreen desk;
        readonly FishScreen fishing;
        readonly VoiceLine voice;
        readonly VoicePill voicePill;

        /// <summary>Prénoms et bulles, sous le reste de l'interface.</summary>
        public RectTransform Labels { get; }

        /// <param name="onPhone">Sort ou range le téléphone.</param>
        /// <param name="openRides">Ouvre UriGo sur le téléphone.</param>
        /// <param name="openBusiness">Ouvre un de ses commerces sur le téléphone.</param>
        /// <param name="openBuilding">Ouvre les annonces de l'immeuble d'un joueur : sa commune, puis sa façade.</param>
        /// <param name="openCompany">Ouvre « Mon entreprise » sur le téléphone.</param>
        /// <summary>Sa prestation en cours (voir ShowHud).</summary>
        readonly ShowHud show;

        public StreetHud(RectTransform parent, OnlineClient client, Shapes shapes, VoiceLine voice, Action onPhone, Action openRides, Action<string> openBusiness, Action<string, Facade> openBuilding, Action openCompany, Texture face)
        {
            this.client = client;
            this.voice = voice;
            root = Ui.Fill(parent, "Rue");
            Root = root.gameObject;
            Root.AddComponent<Daylight>();
            Labels = Ui.Fill(root, "Prénoms");

            needs = new NeedChips(root, 160f, isNarrow ? 2 : 3, () =>
            {
                CloseCard();
                Social.Close();
                bag.Toggle();
            });
            bar = new StreetBar(root, () => OnBills?.Invoke());
            life = new NeedCard(root, face, isNarrow);
            write = Ui.Anchored(root, Vector2.zero, Vector2.zero, new Vector2(WriteWidth, Ui.Touch), Ui.Panel, "Écrire");
            Ui.Button(write, new Rect(0f, 0f, Ui.Touch, Ui.Touch), null, Color.clear, () => isWriting = !isWriting, Ui.Body, "message");
            Ui.Button(write, new Rect(Ui.Touch + 8f, 0f, Ui.Touch, Ui.Touch), null, Color.clear, () => Play(), Ui.Body, "humeur");

            chat = new ChatBox(root, client, Vector2.zero, new Vector2(Ui.Margin, AboveCard), "Écris aux gens autour…", PickPhrase);
            voicePill = new VoicePill(root, voice, Vector2.zero, new Vector2(Ui.Margin, AboveCard), () => isWriting = !isWriting);

            Stick = Joystick.Add(root);
            // Toujours là : le menu et le téléphone. Le reste ne se montre que menu ouvert.
            RectTransform main = Ui.Dock(root, 1f, -Ui.Margin, 2);
            main.gameObject.AddComponent<UnderPhone>();
            mainDock = main.gameObject;
            Transform opener = Ui.DockButton(main, 0, "Menu", "etage", () => ShowMenu(!isMenuOpen), "Tab");
            menuIcon = opener.GetChild(0).GetComponent<Image>();
            menuBadge = Ui.Box(opener, new Rect(74f, 8f, 28f, 28f), Ui.Red, "_rond").gameObject;
            unread = AddUnread(Ui.DockButton(main, 1, "Mobile", "telephone", onPhone, "P"));

            RectTransform dock = Ui.Dock(root, 1f, -Ui.Margin - Ui.DockWidth(2) - 12f, 3);
            dock.gameObject.AddComponent<UnderPhone>();
            freeDock = dock.gameObject;
            Ui.DockButton(dock, 0, "Rentrer", "maison", () => client.Do(ActionKind.GoHome));
            Transform button = Ui.DockButton(dock, 1, "Social", "groupe", () =>
            {
                CloseCard();
                bag.Close();
                Social.Toggle();
            }, "O");
            Ui.DockButton(dock, 2, "Sac", "courses", () =>
            {
                CloseCard();
                Social.Close();
                Places.CloseShop();
                bag.Toggle();
            }, "I");
            requestBadge = Ui.Box(button, new Rect(74f, 4f, 36f, 36f), Ui.Red, "_rond").gameObject;
            requestCount = Ui.Label(requestBadge.transform, new Rect(0f, 0f, 36f, 36f), "", 22, null, TextAnchor.MiddleCenter);

            // En visite, un bouton de plus : sortir dans la rue de son ami.
            RectTransform leave = Ui.Dock(root, 1f, 0f, 1);
            leaveSpot = leave;
            leaveDock = leave.gameObject;
            Ui.DockButton(leave, 0, "Rue", "carte", () => client.Do(ActionKind.GoOut));

            RectTransform auto = Ui.Dock(root, 1f, -Ui.Margin - Ui.DockWidth(2) - Ui.DockWidth(3) - 24f, 2);
            carDock = auto.gameObject;
            Ui.DockButton(auto, 0, "Carte", "carte", () =>
            {
                CloseCard();
                Social.Close();
                Cars.Close();
                travel.Close();
                areas.Close();
                driving.Gps.Open();
            }, "G");
            Ui.DockButton(auto, 1, "Trajet", "voiture", () =>
            {
                CloseCard();
                Social.Close();
                travel.Toggle();
            });

            paperCard = new PaperCard(root, client, shapes);
            papers = new PaperPanel(root, client, shapes, paperCard);
            papers.OnOpen = () =>
            {
                CloseCard();
                bag.Close();
                roleplay.Close();
                Social.Close();
                Social.OnOpen?.Invoke();
            };
            // Avant « Dehors » : les menus de la rue se posent par-dessus.
            paperButton = papers.AddButton(root, new Vector2(-Ui.Margin, 144f));

            var goal = new DutyGoal(client);
            Duty = new DutyHud(root, client, goal, OpenSide, CloseCard);
            help = new HelpHud(root, client, OpenSide, CloseCard);
            Hideout = new HideoutHud(root, client, goal, OpenSide, CloseCard);
            Heist = new HeistHud(root, client, goal);
            Inquiries = new InquiryHud(root, client, goal, OpenSide, CloseCard);
            Duty.Inquiries = Inquiries;
            Gang = new GangCard(root, client, OpenSide, CloseCard);
            talk = new TalkCard(root, client);
            festival = new FestivalPill(root, client);
            if (GangWords.IsOpen(client)) client.Do(ActionKind.AskGang);

            law = new LawHud(root, client);
            outside = Ui.Fill(root, "Dehors");
            Maquis = new MaquisMenu(outside, client);
            Kiosks = new KioskMenu(outside, client);
            Doors = new DoorMenu(outside, client, openBusiness, openBuilding, openCompany);
            Shift = new ShiftHud(outside, client);
            company = new CompanyHud(outside, client);
            // La porte de son entreprise doit savoir tout de suite que l'on y travaille.
            client.Do(ActionKind.AskCompany);
            Places = new PlaceMenu(outside, client, shapes);
            show = new ShowHud(root, client);
            Strollers = new StrollMenu(root, client);
            Doors.OnKnock = Strollers.Knock;
            Vacant = new VacantMenu(outside, client);
            Lots = new LotMenu(outside, client);
            Mailbox = new MailboxMenu(outside, client);
            Fans = new FanBubble(Labels, client);
            Cars = new CarMenu(outside, client, ShowControl);
            areas = new AreaMenu(outside, client);
            driving = new DriveHud(outside, client, areas, goal);
            travel = new TravelMenu(outside, client, Cars, areas);
            Trips = new TripHud(outside, client, openRides);
            desk = new DeskScreen(outside, client);
            fishing = new FishScreen(outside, client);
            map = new TravelMap(outside, client);
            driving.Gps.OnTravel = map.Open;
            Social = new SocialScreen(root, client, shapes, friend => ShowPlayer(friend.Id, friend.Name), null);
            bag = new BagPanel(root, client);
            trunk = new TrunkPanel(outside, client);
            // Un ami attend : son chemin se trace sur la carte et au sol.
            if (Overlay.Current != null) Overlay.Current.Outing.Route = driving.Gps;
            question = new AskedCard(root, client);
            courted = new CourtCard(root, client);
            together = new TogetherPanel(root, client);
            Social.OnTogether = OpenTogether;
            roleplay = new RoleplayPanel(root, client);
            client.ChatReceived += (author, text) =>
            {
                chat.Add(Protocol.FirstName(author.Name), text);
                isWriting = true;
            };
            client.ActReceived += (id, name, text) =>
            {
                if (!client.IsInStreet && !client.IsVisiting) return;
                chat.AddAct(name, text);
                isWriting = true;
            };
            client.HomeChatReceived += (author, text) =>
            {
                if (!client.IsVisiting) return;
                chat.Add(author, text);
                isWriting = true;
            };
        }

        /// <summary>Le clavier, sur un ordinateur. Les mêmes actions que les boutons, aux mêmes moments.</summary>
        public void TickKeys()
        {
            driving.TickKeys();
            if (Desk.Pressed(Key.V) && voice.IsAvailable) voice.TapMic();
            if (Desk.Pressed(Key.G) && (client.IsDriving || driving.Gps.CanWalk || driving.Gps.IsMapOpen)) driving.Gps.Toggle();
            if (!mainDock.activeSelf || PhoneScreen.IsOut) return;
            if (Desk.Pressed(Key.Tab)) ShowMenu(!isMenuOpen);
            if (Desk.Pressed(Key.E)) Desk.Act();
            if (Desk.Pressed(Key.F) && client.MyCar == null) Cars.OpenNearest();
            if (Desk.Pressed(Key.R)) Play();
            if (Desk.Pressed(Key.I))
            {
                CloseCard();
                Social.Close();
                Places.CloseShop();
                bag.Toggle();
            }
            if (Desk.Pressed(Key.O))
            {
                CloseCard();
                bag.Close();
                Social.Toggle();
            }
            if (!Desk.Pressed(Key.T)) return;
            isWriting = true;
            chat.Root.SetActive(true);
            chat.Focus();
        }

        /// <summary>Échap : referme ce qui est ouvert. Faux s'il n'y avait rien.</summary>
        public bool Back()
        {
            bool isAny = HasPanel || isMenuOpen || isWriting || Cars.IsOpen || Kiosks.IsOpen || map.IsOpen;
            CloseCard();
            ShowMenu(false);
            Social.Close();
            bag.Close();
            papers.Close();
            paperCard.Close();
            roleplay.Close();
            together.Close();
            Cars.Close();
            travel.Close();
            areas.Close();
            Kiosks.Close();
            map.Close();
            if (driving.Gps.IsMapOpen) driving.Gps.Toggle();
            isWriting = false;
            return isAny;
        }

        /// <summary>Point rouge sur le téléphone quand un message attend.</summary>
        internal static GameObject AddUnread(Transform button) => Ui.Box(button, new Rect(74f, 8f, 28f, 28f), Ui.Red, "_rond").gameObject;

        void OpenTogether(string id, string name)
        {
            CloseCard();
            Social.Close();
            bag.Close();
            papers.Close();
            roleplay.Close();
            together.Open(id, name);
        }

        /// <param name="id">Joueur à qui les gestes s'adressent ; vide pour tout le monde autour.</param>
        void Play(string id = "", string name = "")
        {
            CloseCard();
            Social.Close();
            bag.Close();
            papers.Close();
            roleplay.Open(id, name);
        }

        /// <summary>Sans clavier, la discussion mène aux phrases toutes faites.</summary>
        void PickPhrase()
        {
            CloseCard();
            Social.Close();
            bag.Close();
            papers.Close();
            roleplay.OpenPhrases();
        }

        /// <summary>Une fiche ouverte depuis un bouton de la rue : les menus rangés au même endroit se ferment.</summary>
        RectTransform OpenSide(Vector2 size)
        {
            Social.Close();
            bag.Close();
            papers.Close();
            roleplay.Close();
            Cars.Close();
            travel.Close();
            areas.Close();
            Places.CloseShop();
            return OpenCard(size);
        }

        RectTransform OpenCard(Vector2 size)
        {
            CloseCard();
            card = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), size, Ui.Window, "Fiche");
            Ui.CloseButton(card, size.x, CloseCard);
            return card;
        }

        void CloseCard()
        {
            if (card != null) UnityEngine.Object.Destroy(card.gameObject);
            card = null;
            controlled = "";
        }

        /// <summary>En service, un policier contrôle ; ailleurs, ces gestes n'existent pas.</summary>
        bool IsPolicing => client.MyDuty.IsOn && client.MyDuty.Kind == DutyKind.Police && client.IsInStreet;

        /// <summary>Les gestes d'un policier en service envers un joueur proche, ou au volant de la voiture qu'il a touchée.</summary>
        void ShowControl(string id, string name)
        {
            if (!IsPolicing || !client.Players.TryGetValue(id, out RemotePlayer player)) return;
            const float width = 560f, pad = 18f, gap = 10f, title = 42f, step = Ui.Touch + gap, note = 84f;
            // La fouille et l'escorte ne concernent qu'une personne recherchée ou déjà arrêtée, et n'existent pas dans l'autre ville.
            bool isCuffed = player.Body == BodyState.Cuffed, isWanted = client.Town != Town.Youth && player.Wanted > 0, canFrisk = isWanted || client.Town != Town.Youth && isCuffed, canEscort = isWanted && !isCuffed && client.MyDuty.EscortId.Length == 0;
            RectTransform panel = OpenSide(new Vector2(width, HeaderHeight + 2f * title + 3f * step + note + (canFrisk ? step : 0f) + 8f));
            controlled = id;
            float y = HeaderHeight;
            PaperCard.Shrink(Ui.Label(panel, new Rect(26f, 14f, width - 52f - Ui.Touch, 86f), $"Contrôler {Protocol.FirstName(name)}", Ui.Heading));
            void Section(string label)
            {
                Ui.Label(panel, new Rect(26f, y, width - 52f, title - 4f), label, Ui.Small, Ui.Muted);
                y += title;
            }
            void Line(params (string Label, Color Color, ActionKind Kind, int Number)[] buttons)
            {
                float each = (width - 2f * pad - (buttons.Length - 1) * gap) / buttons.Length;
                for (int i = 0; i < buttons.Length; i++)
                {
                    (string label, Color color, ActionKind kind, int number) = buttons[i];
                    Ui.Button(panel, new Rect(pad + i * (each + gap), y, each, Ui.Touch), label, color, () =>
                    {
                        client.Do(kind, id, number);
                        CloseCard();
                    }, Ui.Small);
                }
                y += step;
            }
            Section("Demander ses papiers");
            Line(("Identité", Ui.Card, ActionKind.AskPaper, (int)PaperKind.Identity), ("Permis", Ui.Card, ActionKind.AskPaper, (int)PaperKind.Licence), ("Carte grise", Ui.Card, ActionKind.AskPaper, (int)PaperKind.CarPapers));
            Section($"Contravention, {Ui.Money(Core.Online.Duty.FineAmount)}");
            Line(("Trop vite", Ui.Card, ActionKind.GiveFine, (int)OffenceKind.Speeding), ("Feu grillé", Ui.Card, ActionKind.GiveFine, (int)OffenceKind.RedLight));
            Line(("Chocs", Ui.Card, ActionKind.GiveFine, (int)OffenceKind.Shocks), ("Sans papiers", Ui.Card, ActionKind.GiveFine, (int)OffenceKind.NoPapers));
            Ui.Label(panel, new Rect(26f, y, width - 52f, note), $"Sans vrai motif, elle est annulée et compte contre toi : {client.MyDuty.WrongFines} sur {Core.Online.Duty.MaxWrongFines}.", Ui.Small, client.MyDuty.WrongFines > 0 ? Ui.Warning : Ui.Muted, TextAnchor.UpperLeft);
            y += note;
            if (canFrisk && canEscort) Line(("Fouiller", Ui.Card, ActionKind.FriskPlayer, 0), ("Emmener", Ui.Accent, ActionKind.EscortPlayer, 0));
            else if (canFrisk) Line(("Fouiller", Ui.Card, ActionKind.FriskPlayer, 0));
        }

        /// <summary>Fiche ouverte en touchant un joueur.</summary>
        public void ShowPlayer(string id, string name)
        {
            // Un ami qui n'est pas dans cette rue n'a que son prénom.
            bool isHere = client.Players.TryGetValue(id, out RemotePlayer player);
            if (isHere && player.IsNpc) return;
            bool isWanted = isHere && player.Wanted > 0 && client.Town != Town.Youth, isControlled = isHere && IsPolicing;
            // Dans une maison, on se parle ; dans la rue, la discussion suffit.
            int first = client.IsVisiting ? 1 : 0;
            bool canHear = voice.IsAvailable && voice.HearsAround, isNear = isHere || client.IsVisiting;
            Social.Close();
            bag.Close();
            // Un salut ou une danse, entre joueurs de la même rue.
            int gestures = isHere && !client.IsVisiting ? 1 : 0;
            RectTransform panel = OpenCard(new Vector2(480f, PlayerHeader + (first + gestures + (isWanted ? 3f : 2f) + (canHear || isNear ? 1f : 0f) + (isControlled && !isWanted ? 1f : 0f)) * RowHeight + 8f));
            Job job = isHere ? Job.Find(player.JobId) : null;
            Ui.Fit(Ui.Label(panel, new Rect(26f, 14f, 340f, isHere ? 50f : 86f), name, Ui.Heading));
            if (isHere) Ui.Label(panel, new Rect(26f, 62f, 340f, 40f), Persona.Find(player.PersonaId).Name, Ui.Small, Ui.Muted);
            if (isWanted) Ui.Label(panel, new Rect(26f, 102f, 428f, 40f), $"Recherché, {player.Wanted} étoile{(player.Wanted > 1 ? "s" : "")}", Ui.Small, Ui.Warning);
            // Un métier illégal ne se lit pas sur la fiche.
            else if (job != null && !job.IsIllegal) Ui.Label(panel, new Rect(26f, 102f, 428f, 40f), job.Name, Ui.Small, Ui.Muted);
            Friend friend = null;
            foreach (Friend f in client.Friends)
                if (f.Id == id) friend = f;

            void Act(int row, string label, Color color, string icon, ActionKind kind) =>
                AddRow(panel, row, label, color, () => { client.Do(kind, id); CloseCard(); }, icon, PlayerHeader);

            void Pair(int row, int side, string label, string icon, Color color, Action onClick) =>
                Ui.Button(panel, new Rect(18f + side * 226f, PlayerHeader + row * RowHeight, 218f, Ui.Touch), label, color, onClick, Ui.Small, icon);

            if (client.IsVisiting) Act(0, "Discuter", Ui.Accent, "message", ActionKind.TalkTo);
            if (friend == null && client.HasAsked(id)) Act(first, "Annuler ma demande", Ui.Card, "fermer", ActionKind.CancelRequest);
            else if (friend == null) Act(first, "Demander en ami", Ui.Accent, "coeur", ActionKind.AskFriend);
            else if (friend.State == FriendState.AskedMe) Act(first, "Accepter la demande", Ui.Accent, "ok", ActionKind.AcceptFriend);
            else if (client.MayCourt(id))
            {
                Pair(first, 0, "À deux", "coeur", Ui.Card, () => OpenTogether(id, name));
                Pair(first, 1, "Retirer", "fermer", Ui.Card, () => { client.Do(ActionKind.RemoveFriend, id); CloseCard(); });
            }
            else Act(first, "Retirer de mes amis", Ui.Card, "fermer", ActionKind.RemoveFriend);
            if (gestures > 0)
            {
                Pair(1, 0, "Saluer", "humeur", Ui.Card, () => client.Do(ActionKind.MakeGesture, id, (int)Gesture.Wave));
                Pair(1, 1, "Gestes", "fete", Ui.Card, () => Play(id, name));
            }
            int last = first + gestures + 1;
            Pair(last, 0, "Bloquer", "alerte", Ui.Card, () => { client.Do(ActionKind.Block, id); CloseCard(); });
            Pair(last, 1, "Signaler", "drapeau", Ui.Red, () => ShowReport(id, name));
            int extra = last + (isWanted ? 2 : 1);
            void OpenPapers() => papers.Open(id, name);
            void Mute()
            {
                voice.Toggle(id);
                CloseCard();
            }
            // Une seule ligne pour les deux : avec une étoile de recherche, la fiche dépasserait l'écran.
            if (canHear && isNear)
            {
                Pair(extra, 0, "Papiers", "papier", Ui.Card, OpenPapers);
                Pair(extra, 1, voice.IsMuted(id) ? "Réentendre" : "Couper sa voix", null, Ui.Card, Mute);
            }
            else if (canHear) AddRow(panel, extra, voice.IsMuted(id) ? "Réentendre sa voix" : "Couper sa voix", Ui.Card, Mute, voice.IsMuted(id) ? "micro" : "micro_coupe", PlayerHeader);
            else if (isNear) AddRow(panel, extra, "Papiers et contrats", Ui.Card, OpenPapers, "papier", PlayerHeader);
            // Recherché, les deux boutons tiennent sur une ligne : une de plus dépasserait l'écran.
            if (isControlled && isWanted)
            {
                Pair(last + 1, 0, "Arrêter", "police", Ui.Accent, () => { client.Do(ActionKind.Arrest, id); CloseCard(); });
                Pair(last + 1, 1, "Contrôler", "papier", Ui.Card, () => ShowControl(id, name));
                return;
            }
            if (isControlled) AddRow(panel, extra + (isNear || canHear ? 1 : 0), "Contrôler", Ui.Accent, () => ShowControl(id, name), "police", PlayerHeader);
            if (!isWanted) return;
            Job mine = client.World.Job;
            if (mine != null && mine.IsPolice) Act(last + 1, "Arrêter", Ui.Accent, "police", ActionKind.Arrest);
            else Act(last + 1, "Appeler la police", Ui.Card, "police", ActionKind.CallPolice);
        }

        static void AddRow(RectTransform panel, int row, string label, Color color, Action onClick, string icon = null, float header = HeaderHeight) =>
            Ui.Button(panel, new Rect(18f, header + row * RowHeight, 444f, Ui.Touch), label, color, onClick, Ui.Body, icon);

        void ShowReport(string id, string name)
        {
            RectTransform panel = OpenCard(new Vector2(480f, HeaderHeight + ReportReasons.Length * RowHeight + 8f));
            Ui.Label(panel, new Rect(26f, 14f, 330f, 86f), $"Signaler {name}", 30);
            for (int i = 0; i < ReportReasons.Length; i++)
            {
                int reason = i;
                AddRow(panel, i, ReportReasons[i], Ui.Card, () =>
                {
                    client.Do(ActionKind.Report, id, reason);
                    CloseCard();
                });
            }
        }

        /// <summary>Un panneau ouvert prend la place des petites cartes du haut. Sur un écran étroit, les menus de droite aussi.</summary>
        bool IsCovered => trunk.IsOpen || Social.IsOpen || papers.IsOpen || paperCard.IsOpen || roleplay.IsOpen || together.IsOpen || Places.IsCivicOpen || map.IsOpen || driving.Gps.IsMapOpen || client.IsDeskOpen || fishing.IsBusy || PhoneScreen.IsOut
            || Ui.Width < 1500f && (bag.IsOpen || Cars.IsOpen || travel.IsOpen || areas.IsOpen || Kiosks.IsOpen);

        bool HasPanel => card != null || trunk.IsOpen || Social.IsOpen || papers.IsOpen || roleplay.IsOpen || together.IsOpen || bag.IsOpen || travel.IsOpen || areas.IsOpen || driving.Gps.IsMapOpen;

        /// <summary>Le trajet choisi sur la carte.</summary>
        public Gps Route => driving.Gps;

        /// <summary>Le joueur a changé de tête ou de tenue.</summary>
        public void ShowFace(Texture face) => life.ShowFace(face);

        public void Tick(GameClock now)
        {
            string here = client.IsVisiting ? $"Chez {Protocol.FirstName(client.HostHome.Player.Name)}" : client.InstanceName;
            if (lastPlace != here)
            {
                lastPlace = here;
                bar.ShowPlace(here);
                chat.Clear();
                isWriting = false;
                CloseCard();
                Cars.Close();
                travel.Close();
                areas.Close();
                Social.Close();
                bag.Close();
                roleplay.Close();
                together.Close();
                papers.Close();
                paperCard.Close();
                Places.CloseCivic();
            }
            if (outside.gameObject.activeSelf == client.IsVisiting) outside.gameObject.SetActive(!client.IsVisiting);
            World world = client.World;
            bar.Tick(world, now, isMenuOpen || client.IsVisiting, client.MyCar != null);
            law.Tick(world);
            driving.Tick();
            areas.Tick();
            desk.Tick();
            fishing.Tick();
            // Au volant, ni téléphone ni clavier : les pédales prennent leur place. Au guichet et à la pêche non plus.
            bool isBusy = client.IsDriving || client.IsDeskOpen || fishing.IsBusy, isFree = world == null || !world.Law.IsJailed;
            // Un panneau ouvert, un volant ou un joystick poussé rangent le menu.
            if (isMenuOpen && (isBusy || !isFree || client.MyCar != null || Stick.Pace > 0 || HasPanel || PhoneScreen.IsOut)) ShowMenu(false);
            void Set(GameObject item, bool isShown)
            {
                if (item.activeSelf != isShown) item.SetActive(isShown);
            }
            Set(mainDock, isFree && !isBusy);
            Set(freeDock, isFree && !isBusy && isMenuOpen);
            Set(Stick.gameObject, isFree && !isBusy && client.IsInStreet && !client.IsVisiting && client.MyCar == null && !isMenuOpen && !IsCovered);
            // Ni dans un magasin ni dans un commissariat : on y entre à pied.
            bool canTravel = isFree && client.IsInStreet && client.MyCar == null && !isBusy && Abidjan.City.FindPlace(client.StreetCommuneId) != null;
            // Derrière son comptoir, les autres boutons de la rue laissent la place à la commande.
            bool isServing = company.IsOn && isFree && client.IsInStreet && !client.IsVisiting && !isBusy;
            IsStrolling = !isServing && isFree && client.IsInStreet && client.MyCar == null && !isBusy && !client.IsVisiting && !IsCovered && client.MyDuty.Call == null;
            canTravel = canTravel && !isServing;
            Set(carDock, canTravel && isMenuOpen);
            driving.Gps.CanWalk = canTravel && client.Trip == null;
            driving.Gps.IsHidden = trunk.IsOpen || Social.IsOpen || papers.IsOpen || paperCard.IsOpen || roleplay.IsOpen || together.IsOpen || Places.IsCivicOpen || map.IsOpen || PhoneScreen.IsOut || bag.IsOpen || Cars.IsOpen || travel.IsOpen || areas.IsOpen
                || Kiosks.IsOpen || Strollers.Talking != null || card != null
                // Un coup montre déjà la distance dans sa bande : sur une tablette, la petite carte n'aurait plus de place.
                || Heist.IsShown && isNarrow;
            map.Tick(canTravel);
            // La discussion écrite s'ouvre avec son bouton, ou dès que quelqu'un parle.
            bool isChatShown = !isBusy && isWriting;
            if (chat.Root.activeSelf != isChatShown) chat.Root.SetActive(isChatShown);
            // Sur un écran étroit, le service prend la place des besoins.
            life.Show(isMenuOpen && !isServing);
            company.Tick(isServing, isNarrow ? 144f : life.Bottom + NeedCard.Height + 12f);
            Set(write.gameObject, isMenuOpen);
            // Sur une tablette, la carte se pose au-dessus des menus. Quand elle s'élargit, le bouton passe au-dessus d'elle.
            float side = Ui.Margin + life.Width + 12f, above = life.Bottom + NeedCard.Height + 12f;
            bool isBeside = isNarrow || side + WriteWidth < Ui.Width - Ui.DockWidth(4) - Ui.DockWidth(2) - Ui.Margin - 24f;
            write.anchoredPosition = isServing && isNarrow ? new Vector2(Ui.Margin, life.Bottom) : isBeside ? new Vector2(side, life.Bottom) : new Vector2(Ui.Margin, above);
            if (!isBeside) above += Ui.Touch + 12f;
            if (!Desk.IsOn && Stick.gameObject.activeSelf) above = Mathf.Max(above, Joystick.Size + 36f);
            if (isServing) above = Mathf.Max(above, company.Top + 12f);
            chat.MoveTo(new Vector2(Ui.Margin, above));
            chat.Tick();
            voicePill.MoveTo(new Vector2(Ui.Margin, client.IsDriving ? Desk.IsOn ? 128f : 334f : above + (isChatShown ? ChatBox.Height + 12f : 0f)));
            if (isBusy)
            {
                Social.Close();
                papers.Close();
                paperCard.Close();
            }
            Set(paperButton.gameObject, isMenuOpen);
            papers.Tick();
            if (!papers.IsOpen || paperCard.IsOpen) paperCard.Tick();
            if (controlled.Length > 0 && (!IsPolicing || !client.Players.ContainsKey(controlled))) CloseCard();
            bool isTopTaken = client.Trip != null || client.Offer != null || client.IsChased;
            // Un appel déjà accepté reste à l'écran.
            Duty.Tick(isFree && client.IsInStreet && !client.IsVisiting && !client.IsDeskOpen && !fishing.IsBusy && (!isServing || client.MyDuty.IsOn), canTravel, isTopTaken);
            Heist.Tick(isFree && client.IsInStreet && !client.IsVisiting && !client.IsDeskOpen && !fishing.IsBusy && !isServing && !IsCovered, isTopTaken || Duty.IsShown);
            bool isBandShown = Duty.IsShown || Heist.IsShown;
            Hideout.Tick(canTravel && !IsCovered);
            Inquiries.Tick(canTravel && !IsCovered);
            Gang.Tick(canTravel && isMenuOpen);
            talk.Tick();
            festival.Tick(canTravel && !isMenuOpen && !IsCovered && card == null);
            help.Tick(canTravel && !Duty.IsShown, card == null && !isTopTaken && !isBandShown && !IsCovered, isMenuOpen);
            question.Tick(IsCovered, isTopTaken || isBandShown);
            courted.Tick(IsCovered, isTopTaken || isBandShown || question.IsShown);
            voicePill.Tick(!client.IsDeskOpen && !fishing.IsBusy);
            Set(leaveDock, client.IsVisiting);
            leaveSpot.anchoredPosition = new Vector2(-Ui.Margin - Ui.DockWidth(2) - 12f - (isMenuOpen ? Ui.DockWidth(3) + 12f : 0f), leaveSpot.anchoredPosition.y);
            if (world != null)
            {
                needs.Tick(world, !isMenuOpen);
                life.Tick(world);
            }

            Social.Tick();
            bag.Tick();
            show.Tick();
            trunk.Tick();
            roleplay.Tick();
            together.Tick();
            if (isBusy) roleplay.Close();
            if (isBusy) together.Close();
            bool asked = Social.HasRequest;
            if (requestBadge.activeSelf != asked) requestBadge.SetActive(asked);
            Set(menuBadge, !isMenuOpen && (asked || papers.IsWaiting));
            if (asked) requestCount.text = Social.RequestCount > 0 ? Social.RequestCount.ToString() : "!";
            bool hasNews = client.Unread + client.UnreadTownNotes > 0;
            if (unread.activeSelf != hasNews) unread.SetActive(hasNews);
        }
    }
}
