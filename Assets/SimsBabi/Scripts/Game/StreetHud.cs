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
        const float RowHeight = 104f, HeaderHeight = 116f, PlayerHeader = 156f, AboveChat = ChatBox.Height + 28f;

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly Text place;
        readonly ChatBox chat;
        readonly RectTransform outside;
        readonly NeedChips needs;
        readonly Purse purse;
        readonly GameObject requestBadge, unread, freeDock, leaveDock, carDock;
        readonly LawHud law;
        readonly FriendsPanel friends;
        readonly BagPanel bag;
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
        public StreetHud(RectTransform parent, OnlineClient client, Shapes shapes, VoiceLine voice, Action onPhone, Action openRides, Action<string> openBusiness)
        {
            this.client = client;
            this.voice = voice;
            root = Ui.Fill(parent, "Rue");
            Root = root.gameObject;
            Labels = Ui.Fill(root, "Prénoms");

            // Le lieu ; le toucher montre ou cache tous les besoins.
            RectTransform where = Ui.Capsule(root, new Vector2(0f, 1f), new Vector2(Ui.Margin + Purse.Width + 12f, -16f), new Vector2(400f, Purse.Height), "Lieu");
            Ui.Icon(where, new Rect(22f, 13f, 38f, 38f), "carte", Ui.GoldEdge);
            place = Ui.Label(where, new Rect(72f, 0f, 316f, Purse.Height), "", Ui.Body);
            // Zone à toucher plus haute que la pastille.
            Ui.MakeClickable(Ui.Box(where, new Rect(0f, -14f, 400f, Ui.Touch), Color.clear), () => needs.Toggle());
            needs = new NeedChips(root, 152f, Ui.Width < 1500f ? 2 : 3, () =>
            {
                CloseCard();
                friends.Close();
                bag.Toggle();
            });
            purse = new Purse(root);

            chat = new ChatBox(root, client, Vector2.zero, new Vector2(Ui.Margin, 16f), "Écris aux gens autour…");
            voicePill = new VoicePill(root, voice, Vector2.zero, new Vector2(Ui.Margin, AboveChat), () => isWriting = !isWriting);

            RectTransform dock = Ui.Dock(root, 1f, -Ui.Margin, 4);
            freeDock = dock.gameObject;
            Ui.DockButton(dock, 0, "Rentrer", "maison", () => client.Do(ActionKind.GoHome));
            Transform button = Ui.DockButton(dock, 1, "Amis", "groupe", () =>
            {
                CloseCard();
                bag.Close();
                friends.Toggle();
            });
            Ui.DockButton(dock, 2, "Sac", "courses", () =>
            {
                CloseCard();
                friends.Close();
                Places.CloseShop();
                bag.Toggle();
            });
            unread = AddUnread(Ui.DockButton(dock, 3, "Mobile", "telephone", onPhone));
            requestBadge = Ui.Box(button, new Rect(82f, 8f, 28f, 28f), Ui.Accent, "_rond").gameObject;

            // En visite, un bouton de plus : sortir dans la rue de son ami.
            RectTransform leave = Ui.Dock(root, 1f, -Ui.Margin - Ui.DockWidth(4) - 12f, 1);
            leaveDock = leave.gameObject;
            Ui.DockButton(leave, 0, "Rue", "carte", () => client.Do(ActionKind.GoOut));

            RectTransform auto = Ui.Dock(root, 1f, -Ui.Margin - Ui.DockWidth(4) - 12f, 2);
            carDock = auto.gameObject;
            Ui.DockButton(auto, 0, "Carte", "carte", () =>
            {
                CloseCard();
                friends.Close();
                Cars.Close();
                travel.Close();
                areas.Close();
                map.Open();
            });
            Ui.DockButton(auto, 1, "Trajet", "voiture", () =>
            {
                CloseCard();
                friends.Close();
                travel.Toggle();
            });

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
            friends = new FriendsPanel(root, client, shapes, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), friend => ShowPlayer(friend.Id, friend.Name), null);
            bag = new BagPanel(root, client);
            client.ChatReceived += (author, text) =>
            {
                chat.Add(Protocol.FirstName(author.Name), text);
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
            bool canHear = voice.IsAvailable && voice.HearsAround;
            friends.Close();
            bag.Close();
            // Un salut ou une danse, entre joueurs de la même rue.
            int gestures = isHere && !client.IsVisiting ? 1 : 0;
            RectTransform panel = OpenCard(new Vector2(480f, PlayerHeader + (first + gestures + (isWanted ? 3f : 2f) + (canHear ? 1f : 0f)) * RowHeight + 8f));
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
                Pair(1, 1, "Danser", "radio", Ui.Card, () => client.Do(ActionKind.MakeGesture, id, (int)Gesture.Dance));
            }
            int last = first + gestures + 1;
            Pair(last, 0, "Bloquer", "alerte", Ui.Card, () => { client.Do(ActionKind.Block, id); CloseCard(); });
            Pair(last, 1, "Signaler", "drapeau", Ui.Red, () => ShowReport(id, name));
            if (canHear)
                AddRow(panel, last + (isWanted ? 2 : 1), voice.IsMuted(id) ? "Réentendre sa voix" : "Couper sa voix", Ui.Card, () =>
                {
                    voice.Toggle(id);
                    CloseCard();
                }, voice.IsMuted(id) ? "micro" : "micro_coupe", PlayerHeader);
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

        public void Tick(GameClock now)
        {
            string here = client.IsVisiting ? $"Chez {Protocol.FirstName(client.HostHome.Player.Name)}" : client.InstanceName;
            if (lastPlace != here)
            {
                lastPlace = here;
                place.text = here;
                chat.Clear();
                isWriting = false;
                CloseCard();
                Cars.Close();
                travel.Close();
                areas.Close();
                friends.Close();
                bag.Close();
            }
            if (outside.gameObject.activeSelf == client.IsVisiting) outside.gameObject.SetActive(!client.IsVisiting);
            World life = client.World;
            purse.Tick(life, now);
            law.Tick(life);
            driving.Tick();
            areas.Tick();
            desk.Tick();
            fishing.Tick();
            // Au volant, ni téléphone ni clavier : les pédales prennent leur place. Au guichet et à la pêche non plus.
            bool isBusy = client.IsDriving || client.IsDeskOpen || fishing.IsBusy, isFree = life == null || !life.Law.IsJailed;
            if (freeDock.activeSelf != (isFree && !isBusy)) freeDock.SetActive(isFree && !isBusy);
            // Ni dans un magasin ni dans un commissariat : on y entre à pied.
            bool canTravel = isFree && client.IsInStreet && client.MyCar == null && !isBusy && Abidjan.City.FindPlace(client.StreetCommuneId) != null;
            if (carDock.activeSelf != canTravel) carDock.SetActive(canTravel);
            map.Tick(canTravel);
            // Quand on se parle de vive voix, la discussion écrite se range derrière son bouton.
            bool isChatShown = !isBusy && (isWriting || !voice.IsAvailable || !voice.HearsAround);
            if (chat.Root.activeSelf != isChatShown) chat.Root.SetActive(isChatShown);
            voicePill.MoveTo(new Vector2(Ui.Margin, isChatShown || client.IsDriving ? AboveChat : 16f));
            if (isBusy) friends.Close();
            voicePill.Tick(!client.IsDeskOpen && !fishing.IsBusy);
            if (leaveDock.activeSelf != client.IsVisiting) leaveDock.SetActive(client.IsVisiting);
            if (life != null) needs.Tick(life);

            friends.Tick();
            bag.Tick();
            bool asked = friends.HasRequest;
            if (requestBadge.activeSelf != asked) requestBadge.SetActive(asked);
            if (unread.activeSelf != client.Unread > 0) unread.SetActive(client.Unread > 0);
        }
    }
}
