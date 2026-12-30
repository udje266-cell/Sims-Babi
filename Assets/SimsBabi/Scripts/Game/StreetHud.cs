using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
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
        readonly GameObject requestBadge, unread, freeDock, leaveDock, carDock;
        readonly LawHud law;
        readonly Text requestCount;
        /// <summary>Amis, demandes et messages.</summary>
        public SocialScreen Social { get; }
        readonly BagPanel bag;
        readonly PaperPanel papers;
        readonly PaperCard paperCard;
        readonly RectTransform paperButton;
        RectTransform card;
        string lastPlace = "";
        bool isWriting;

        public GameObject Root { get; }
        public MaquisMenu Maquis { get; }
        public PlaceMenu Places { get; }
        public StrollMenu Strollers { get; }
        public KioskMenu Kiosks { get; }
        public DoorMenu Doors { get; }
        public LotMenu Lots { get; }
        public CarMenu Cars { get; }
        public TripHud Trips { get; }
        readonly DriveHud driving;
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
        public StreetHud(RectTransform parent, OnlineClient client, Shapes shapes, VoiceLine voice, Action onPhone, Action openRides, Action<string> openBusiness, Texture face)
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
            bar = new StreetBar(root);
            life = new NeedCard(root, face, isNarrow);
            write = Ui.Anchored(root, Vector2.zero, Vector2.zero, new Vector2(WriteWidth, Ui.Touch), Ui.Panel, "Écrire");
            Ui.Button(write, new Rect(0f, 0f, Ui.Touch, Ui.Touch), null, Color.clear, () => isWriting = !isWriting, Ui.Body, "message");
            Ui.Button(write, new Rect(Ui.Touch + 8f, 0f, Ui.Touch, Ui.Touch), null, Color.clear, () => Play(), Ui.Body, "humeur");

            chat = new ChatBox(root, client, Vector2.zero, new Vector2(Ui.Margin, AboveCard), "Écris aux gens autour…");
            voicePill = new VoicePill(root, voice, Vector2.zero, new Vector2(Ui.Margin, AboveCard), () => isWriting = !isWriting);

            RectTransform dock = Ui.Dock(root, 1f, -Ui.Margin, 4);
            dock.gameObject.AddComponent<UnderPhone>();
            freeDock = dock.gameObject;
            Ui.DockButton(dock, 0, "Rentrer", "maison", () => client.Do(ActionKind.GoHome));
            Transform button = Ui.DockButton(dock, 1, "Social", "groupe", () =>
            {
                CloseCard();
                bag.Close();
                Social.Toggle();
            });
            Ui.DockButton(dock, 2, "Sac", "courses", () =>
            {
                CloseCard();
                Social.Close();
                Places.CloseShop();
                bag.Toggle();
            });
            unread = AddUnread(Ui.DockButton(dock, 3, "Mobile", "telephone", onPhone));
            requestBadge = Ui.Box(button, new Rect(74f, 4f, 36f, 36f), Ui.Red, "_rond").gameObject;
            requestCount = Ui.Label(requestBadge.transform, new Rect(0f, 0f, 36f, 36f), "", 22, null, TextAnchor.MiddleCenter);

            // En visite, un bouton de plus : sortir dans la rue de son ami.
            RectTransform leave = Ui.Dock(root, 1f, -Ui.Margin - Ui.DockWidth(4) - 12f, 1);
            leaveDock = leave.gameObject;
            Ui.DockButton(leave, 0, "Rue", "carte", () => client.Do(ActionKind.GoOut));

            RectTransform auto = Ui.Dock(root, 1f, -Ui.Margin - Ui.DockWidth(4) - 12f, 2);
            carDock = auto.gameObject;
            Ui.DockButton(auto, 0, "Carte", "carte", () =>
            {
                CloseCard();
                Social.Close();
                Cars.Close();
                travel.Close();
                areas.Close();
                map.Open();
            });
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

            law = new LawHud(root, client);
            outside = Ui.Fill(root, "Dehors");
            Maquis = new MaquisMenu(outside, client);
            Kiosks = new KioskMenu(outside, client);
            Doors = new DoorMenu(outside, client, openBusiness);
            Places = new PlaceMenu(outside, client, shapes);
            Strollers = new StrollMenu(outside, client);
            Lots = new LotMenu(outside, client);
            Cars = new CarMenu(outside, client);
            areas = new AreaMenu(outside, client);
            driving = new DriveHud(outside, client, areas);
            travel = new TravelMenu(outside, client, Cars, areas);
            Trips = new TripHud(outside, client, openRides);
            desk = new DeskScreen(outside, client);
            fishing = new FishScreen(outside, client);
            map = new TravelMap(outside, client);
            Social = new SocialScreen(root, client, shapes, friend => ShowPlayer(friend.Id, friend.Name), null);
            bag = new BagPanel(root, client);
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

        /// <summary>Point rouge sur le téléphone quand un message attend.</summary>
        internal static GameObject AddUnread(Transform button) => Ui.Box(button, new Rect(74f, 8f, 28f, 28f), Ui.Red, "_rond").gameObject;

        /// <param name="id">Joueur à qui les gestes s'adressent ; vide pour tout le monde autour.</param>
        void Play(string id = "", string name = "")
        {
            CloseCard();
            Social.Close();
            bag.Close();
            papers.Close();
            roleplay.Open(id, name);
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
        }

        /// <summary>Fiche ouverte en touchant un joueur.</summary>
        public void ShowPlayer(string id, string name)
        {
            // Un ami qui n'est pas dans cette rue n'a que son prénom.
            bool isHere = client.Players.TryGetValue(id, out RemotePlayer player);
            if (isHere && player.IsNpc) return;
            bool isWanted = isHere && player.Wanted > 0;
            // Dans une maison, on se parle ; dans la rue, la discussion suffit.
            int first = client.IsVisiting ? 1 : 0;
            bool canHear = voice.IsAvailable && voice.HearsAround, isNear = isHere || client.IsVisiting;
            Social.Close();
            bag.Close();
            // Un salut ou une danse, entre joueurs de la même rue.
            int gestures = isHere && !client.IsVisiting ? 1 : 0;
            RectTransform panel = OpenCard(new Vector2(480f, PlayerHeader + (first + gestures + (isWanted ? 3f : 2f) + (canHear || isNear ? 1f : 0f)) * RowHeight + 8f));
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
                papers.Close();
                paperCard.Close();
            }
            if (outside.gameObject.activeSelf == client.IsVisiting) outside.gameObject.SetActive(!client.IsVisiting);
            World world = client.World;
            bar.Tick(world, now);
            law.Tick(world);
            driving.Tick();
            areas.Tick();
            desk.Tick();
            fishing.Tick();
            // Au volant, ni téléphone ni clavier : les pédales prennent leur place. Au guichet et à la pêche non plus.
            bool isBusy = client.IsDriving || client.IsDeskOpen || fishing.IsBusy, isFree = world == null || !world.Law.IsJailed;
            if (freeDock.activeSelf != (isFree && !isBusy)) freeDock.SetActive(isFree && !isBusy);
            // Ni dans un magasin ni dans un commissariat : on y entre à pied.
            bool canTravel = isFree && client.IsInStreet && client.MyCar == null && !isBusy && Abidjan.City.FindPlace(client.StreetCommuneId) != null;
            if (carDock.activeSelf != canTravel) carDock.SetActive(canTravel);
            map.Tick(canTravel);
            // La discussion écrite s'ouvre avec son bouton, ou dès que quelqu'un parle.
            bool isChatShown = !isBusy && isWriting;
            if (chat.Root.activeSelf != isChatShown) chat.Root.SetActive(isChatShown);
            life.Show(!isBusy);
            if (write.gameObject.activeSelf == isBusy) write.gameObject.SetActive(!isBusy);
            // Sur une tablette, la carte se pose au-dessus des menus. Quand elle s'élargit, le bouton passe au-dessus d'elle.
            float side = Ui.Margin + life.Width + 12f, above = life.Bottom + NeedCard.Height + 12f;
            bool isBeside = isNarrow || side + WriteWidth < Ui.Width - Ui.DockWidth(4) - Ui.DockWidth(2) - Ui.Margin - 24f;
            write.anchoredPosition = isBeside ? new Vector2(side, life.Bottom) : new Vector2(Ui.Margin, above);
            if (!isBeside) above += Ui.Touch + 12f;
            chat.MoveTo(new Vector2(Ui.Margin, above));
            voicePill.MoveTo(new Vector2(Ui.Margin, client.IsDriving ? 334f : above + (isChatShown ? ChatBox.Height + 12f : 0f)));
            if (isBusy)
            {
                Social.Close();
                papers.Close();
                paperCard.Close();
            }
            if (paperButton.gameObject.activeSelf != (isFree && !isBusy)) paperButton.gameObject.SetActive(isFree && !isBusy);
            papers.Tick();
            if (!papers.IsOpen || paperCard.IsOpen) paperCard.Tick();
            voicePill.Tick(!client.IsDeskOpen && !fishing.IsBusy);
            if (leaveDock.activeSelf != client.IsVisiting) leaveDock.SetActive(client.IsVisiting);
            if (world != null)
            {
                needs.Tick(world, isBusy);
                life.Tick(world);
            }

            Social.Tick();
            bag.Tick();
            roleplay.Tick();
            if (isBusy) roleplay.Close();
            bool asked = Social.HasRequest;
            if (requestBadge.activeSelf != asked) requestBadge.SetActive(asked);
            if (asked) requestCount.text = Social.RequestCount > 0 ? Social.RequestCount.ToString() : "!";
            if (unread.activeSelf != client.Unread > 0) unread.SetActive(client.Unread > 0);
        }
    }
}
