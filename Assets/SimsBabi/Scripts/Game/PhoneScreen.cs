using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le téléphone du jeu, tenu à droite de l'écran, dans la maison comme dans la rue.
    /// L'appareil est dans PhoneBody.cs. Ce fichier : l'accueil, les messages et les appels. L'argent et le réseau sont dans PhoneMoney.cs, les contacts dans PhoneNeighbours.cs.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        const float Width = 470f, Height = 872f, Edge = 14f;
        /// <summary>Largeur utile de l'écran du téléphone.</summary>
        const float Inside = Width - 2f * Edge;
        const float StatusHeight = 44f, TitleHeight = 98f, Top = StatusHeight + TitleHeight, Pad = 14f, Column = Inside - 2f * Pad;
        const float PageHeight = Height - 2f * Edge - Top - 18f, Row = 104f;

        readonly OnlineClient client;
        readonly VoiceLine voice;
        readonly World world;
        readonly RectTransform frame;
        readonly FaceShelf faces;
        RectTransform page;
        Text time, network;
        readonly Image[] bars = new Image[Phone.MaxSignal];
        readonly CallAlert alert;
        readonly Action<World, string> onTour;
        readonly GameObject shop;
        /// <summary>UriMairie, sur le téléphone tourné : à sa place, le temps qu'elle est ouverte.</summary>
        readonly TownHallScreen townHall;

        /// <summary>UriStar, sur le téléphone tourné lui aussi.</summary>
        readonly StarScreen starApp;
        /// <summary>Pages traversées pour arriver ici ; la dernière est affichée.</summary>
        readonly List<Action> path = new List<Action>();
        RectTransform lines;
        InputField input;
        string drawn = "";
        CallState lastCall;

        public bool IsOpen => frame.gameObject.activeSelf;

        /// <summary>Le téléphone est à l'écran, sur la droite.</summary>
        internal static bool IsOut { get; private set; }
        Phone Phone => world.Phone;

        /// <param name="shapes">Pour photographier les voitures d'UriMotor.</param>
        /// <param name="onTour">Fait visiter un logement avant l'achat : son plan, puis son titre.</param>
        public PhoneScreen(RectTransform place, OnlineClient client, VoiceLine voice, Shapes shapes, Action<World, string> onTour)
        {
            cars = new CarPicture(shapes);
            faces = new FaceShelf(shapes);
            RectTransform parent = Ui.Fill(place, "Appareil");
            parent.gameObject.AddComponent<Daylight>();
            this.client = client;
            this.voice = voice;
            this.onTour = onTour;
            world = client.World;
            frame = Ui.Anchored(parent, new Vector2(1f, 0.5f), new Vector2(-Ui.Margin, 0f), new Vector2(Width, Height), new Color(0.05f, 0.05f, 0.07f), "Téléphone");
            frame.gameObject.SetActive(false);
            townHall = new TownHallScreen(parent, client, shapes);
            starApp = new StarScreen(parent, client, shapes);
            alert = new CallAlert(parent, client, ShowCall);
            shop = AddShop(parent);
            shop.SetActive(false);
        }

        /// <summary>Sans téléphone, le bouton explique où en acheter un.</summary>
        GameObject AddShop(RectTransform parent)
        {
            const float width = 620f;
            RectTransform panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 148f), new Vector2(width, 330f), Ui.Window, "Pas de téléphone");
            Ui.Picture(panel, new Rect(18f, 44f, 150f, 150f), "telephone_brique");
            Ui.Label(panel, new Rect(180f, 22f, width - 300f, 56f), "Pas de téléphone", Ui.Heading);
            Ui.Label(panel, new Rect(180f, 108f, width - 204f, 108f), $"Achète-le en liquide dans une agence, dans la rue. À partir de {Ui.Money(Handset.All[0].Price)}.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.CloseButton(panel, width, () => shop.SetActive(false));
            Ui.Button(panel, new Rect(18f, 220f, width - 36f, Ui.Touch), "Aller à l'agence", Ui.Accent, () =>
            {
                shop.SetActive(false);
                if (!client.IsInStreet) client.Do(ActionKind.GoOut);
                else if (client.Me != null)
                {
                    client.Me.Walk.At(client.Now, out MapPoint position, out _);
                    Kiosk agency = Kiosk.Near(StreetMap.Of(client.StreetCommuneId), position, float.MaxValue, kiosk => !kiosk.IsWaveAgent);
                    if (agency != null) client.MoveTo(agency.Counter);
                }
            }, Ui.Body, "carte");
            return panel.gameObject;
        }

        /// <summary>Ouvre ou range le téléphone.</summary>
        public void Toggle()
        {
            if (IsOpen || townHall.IsOpen || starApp.IsOpen) Close();
            else if (Phone.Handset == null) shop.SetActive(!shop.activeSelf);
            else Open(ShowHome);
        }

        /// <summary>« Écrire » sur la fiche d'un ami : sa conversation, ou ce qui manque encore pour lui écrire.</summary>
        public void Write(Friend friend)
        {
            if (Phone.Handset == null)
            {
                shop.SetActive(true);
                return;
            }
            Open(ShowHome);
            // Sans puce, l'accueil montre ce qui est verrouillé.
            if (!Phone.HasSim) return;
            chosenId = friend.Id;
            Go(friend.HasPhone ? ShowTalk : (Action)ShowContact);
        }

        /// <summary>L'application s'ouvre en grand, et l'appareil droit se range.</summary>
        void OpenTownHall()
        {
            Close();
            townHall.Open();
        }

        void OpenStars()
        {
            Close();
            starApp.Open();
        }

        void Open(Action first)
        {
            townHall.Close();
            starApp.Close();
            path.Clear();
            spots.Clear();
            held = null;
            Dress();
            client.Do(ActionKind.SeeFriends);
            client.Do(ActionKind.AskCompany);
            frame.gameObject.SetActive(true);
            frame.SetAsLastSibling();
            Go(first);
        }

        public void Close()
        {
            if (client.TalkId.Length > 0) client.OpenTalk("");
            path.Clear();
            if (page != null) Ui.Clear(page);
            frame.gameObject.SetActive(false);
            shop.SetActive(false);
            townHall.Close();
            starApp.Close();
        }

        /// <summary>Rend la mémoire des photos.</summary>
        public void Release()
        {
            IsOut = false;
            cars.Release();
            faces.Clear();
            townHall.Close();
            starApp.Close();
        }

        void Go(Action next)
        {
            path.Add(next);
            Draw();
        }

        void Back()
        {
            if (path.Count > 1) path.RemoveAt(path.Count - 1);
            Draw();
        }

        /// <summary>Revient à l'accueil d'une application, une fois l'action faite.</summary>
        void BackTo(Action place)
        {
            int index = path.IndexOf(place);
            if (index >= 0) path.RemoveRange(index + 1, path.Count - index - 1);
            Draw();
        }

        void Draw()
        {
            drawn = State;
            lines = null;
            myDot = carDot = null;
            rideWait = null;
            input = null;
            isChoosing = false;
            Action current = path[path.Count - 1];
            if (client.TalkId.Length > 0 && current != ShowTalk)
            {
                client.OpenTalk("");
                // Pour montrer le dernier message que l'on vient d'écrire.
                client.Do(ActionKind.SeeFriends);
            }
            Dress();
            HoldSpot();
            Ui.Clear(page);
            FitScreen(current == ShowHome);
            current();
        }

        /// <summary>Ce qui fait refaire la page. Une conversation ne refait que ses lignes, pour garder ce que l'on tape.</summary>
        string State => $"{Phone.Version} {client.FriendsVersion} {client.DetailsVersion} {world.Quarter.Unread} {client.CircleVersion} {world.Tontine.IsActive} {world.Tontine.RoundsDone} {world.Money} {world.DirtyMoney} {world.StayUntil} {world.Debt} {world.IsOwner} {world.Commune?.Id} "
            + $"{client.TripVersion} {client.StreetCommuneId} {client.IsDriving} {world.Garage.HasLicence} {world.Garage.HasMotor} {world.Garage.IsRented} {world.Garage.Color} {world.Garage.Car?.Id} {world.Garage.Rides} {world.Garage.Deliveries} {kitchens?.IsCompleted} "
            + $"{world.SiteCommune?.Id} {world.SiteStage} {world.WorksUntil} {world.Extension} {world.MainParts} {world.Wave.Best} {BusinessState} {NeighbourState} {client.SalesVersion} {RealtyState} {CompanyState} {GangState} {FestivalState} {StoreState} {client.TownHallVersion} {BillsState}";

        public void Tick(GameClock now)
        {
            if (client.Call != lastCall)
            {
                lastCall = client.Call;
                if (lastCall == CallState.Calling || lastCall == CallState.Talking) ShowCall();
                else if (IsOpen && path[path.Count - 1] == ShowCallPage) Open(ShowHome);
            }
            IsOut = IsOpen || townHall.IsOpen || starApp.IsOpen;
            alert.Tick();
            townHall.Tick();
            starApp.Tick();
            if (!IsOpen) return;
            time.text = now.TimeLabel;
            SimCard sim = Phone.Sim;
            network.text = sim != null ? sim.Operator.Name : "Sans puce";
            for (int i = 0; i < bars.Length; i++) bars[i].color = Daylight.Writing(screen, i < Phone.Signal ? Color.white : Ui.Disabled);
            faces.Tick();
            bool isHome = path[path.Count - 1] == ShowHome;
            // Sur l'accueil d'un vrai écran, l'heure est déjà en grand.
            if (isHome && homeTime != null) homeTime.text = now.TimeLabel;
            time.enabled = !isHome || IsBrick;
            if (lines != null) TickLines();
            else if (drawn != State) Draw();
            TickRide();
        }

        // ---------------------------------------------------------------- Briques des pages

        /// <summary>Titre de la page et retour.</summary>
        /// <param name="indent">Place gardée avant le titre, pour un visage.</param>
        void Head(string title, float indent = 0f, float right = 0f)
        {
            Ui.Icon(Ui.Button(page, new Rect(2f, 0f, 80f, TitleHeight - 6f), null, Color.clear, Back).transform, new Rect(24f, 30f, 32f, 32f), "precedent", Ui.Accent);
            Ui.Fit(Ui.Label(page, new Rect(74f + indent, 0f, Inside - 92f - indent - right, indent > 0f ? 58f : TitleHeight - 6f), title, 32));
        }

        /// <summary>Le visage d'un ami, ou son initiale sur La Brique et tant que le serveur n'a pas répondu.</summary>
        void AddFace(Transform parent, Rect area, Friend friend, bool hasDot)
        {
            PlayerLook look = IsBrick ? null : client.DetailOf(friend.Id)?.Look;
            if (look != null) faces.Show(parent, area, friend.Id, look, area.width > 90f ? 220 : 160, true);
            else AddInitial(parent, area, friend.Name, ColorOf(friend.OperatorId));
            if (!hasDot || IsBrick || !(SocialScreen.DotOf(friend.State) is Color dot)) return;
            float side = area.width * 0.3f;
            var place = new Rect(area.xMax - side + 3f, area.yMax - side + 3f, side, side);
            Ui.Box(parent, place, Color.white, "_rond");
            Ui.Box(parent, new Rect(place.x + 4f, place.y + 4f, side - 8f, side - 8f), dot, "_rond");
        }

        static void AddInitial(Transform parent, Rect area, string name, Color tint) =>
            Ui.Label(Ui.Box(parent, area, tint, "_rond").transform, new Rect(0f, 0f, area.width, area.height), name.Substring(0, 1).ToUpperInvariant(), area.width > 90f ? Ui.Title : 30, Color.white, TextAnchor.MiddleCenter);

        RectTransform List(float top, float contentHeight) =>
            Ui.Scroll(page, new Rect(0f, TitleHeight + top, Inside, PageHeight - top), new Vector2(Inside, contentHeight));

        /// <summary>Ligne à toucher : icône ou initiale, titre, détail, et une valeur à droite.</summary>
        static Image AddRow(Transform list, float y, string icon, Color tint, string title, string detail, Action onClick, string value = "", Color? valueColor = null)
        {
            Image row = Ui.Box(list, new Rect(0f, y, Inside, Row - 4f), Color.clear);
            if (onClick != null) Ui.MakeClickable(row, onClick);
            Line(row.transform);
            if (icon.Length == 1) AddInitial(row.transform, new Rect(14f, 18f, 60f, 60f), icon, tint);
            else Ui.Icon(Ui.Box(row.transform, new Rect(14f, 18f, 60f, 60f), tint, "_rond").transform, new Rect(14f, 14f, 32f, 32f), icon, Color.white);
            float right = value.Length > 0 ? 150f : 10f;
            Ui.Label(row.transform, new Rect(90f, 8f, Inside - 100f - right, 44f), title, Ui.Body);
            Ui.Label(row.transform, new Rect(90f, 48f, Inside - 100f - (value.Length > 0 && detail.Length > 14 ? 0f : right), 38f), detail, Ui.Small, Ui.Muted);
            if (value.Length > 0) Ui.Label(row.transform, new Rect(Inside - 164f, 8f, 150f, 44f), value, Ui.Small, valueColor, TextAnchor.MiddleRight);
            return row;
        }

        /// <summary>Trait fin sous une ligne.</summary>
        static void Line(Transform row) => Ui.Box(row, new Rect(90f, Row - 6f, Inside - 104f, 2f), new Color(1f, 1f, 1f, 0.15f), "_filet");

        /// <summary>Ligne d'un ami : visage, nom, détail, et ses messages non lus.</summary>
        void AddFriendRow(Transform list, float y, Friend friend, string detail, string value, Action onClick)
        {
            Image row = Ui.Box(list, new Rect(0f, y, Inside, Row - 4f), Color.clear);
            Ui.MakeClickable(row, onClick);
            Line(row.transform);
            AddFace(row.transform, new Rect(14f, 14f, 68f, 68f), friend, true);
            float right = value.Length > 0 ? 130f : friend.Unread > 0 ? 64f : 14f;
            Ui.Fit(Ui.Label(row.transform, new Rect(98f, 8f, Inside - 98f - right, 44f), friend.Name, Ui.Body));
            Shorten(Ui.Label(row.transform, new Rect(98f, 48f, Inside - 98f - (friend.Unread > 0 ? 64f : 14f), 38f), detail, Ui.Small, Ui.Muted));
            if (friend.Unread > 0) Ui.Badge(row.transform, new Rect(Inside - 58f, 30f, 40f, 40f), friend.Unread.ToString(), Ui.Red);
            else if (value.Length > 0) Ui.Label(row.transform, new Rect(Inside - 144f, 8f, 130f, 44f), value, Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
        }

        /// <summary>Garde une seule ligne, finie par des points de suspension si elle est trop longue.</summary>
        static void Shorten(Text line)
        {
            string all = line.text;
            float room = line.rectTransform.sizeDelta.x;
            int kept = all.Length;
            while (kept > 1 && line.preferredWidth > room) line.text = all.Substring(0, --kept).TrimEnd() + "…";
        }

        void Empty(string text) => Ui.Label(page, new Rect(30f, TitleHeight + 90f, Inside - 60f, 200f), text, Ui.Body, Ui.Muted, TextAnchor.UpperCenter);

        /// <summary>Couleurs du jeu pour ces enseignes, les mêmes que sur les kiosques.</summary>
        public static Color ColorOf(string sign)
        {
            switch (sign)
            {
                case "mandarine": return new Color(0.2f, 0.52f, 0.26f);
                case "atn": return new Color(0.48f, 0.29f, 0.61f);
                case "bouj": return new Color(0.1f, 0.5f, 0.51f);
                case "vague": return new Color(0.82f, 0.4f, 0.32f);
                default: return new Color(0.3f, 0.31f, 0.36f);
            }
        }

        // ---------------------------------------------------------------- Accueil

        Text homeTime;

        void ShowHome()
        {
            homeTime = null;
            if (IsBrick)
            {
                ShowBrickHome();
                return;
            }
            homeTime = Ui.Label(page, new Rect(0f, -6f, Inside, 66f), world.Clock.TimeLabel, 56, null, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(0f, 58f, Inside, 34f), world.Clock.DateLabel, Ui.Small, null, TextAnchor.MiddleCenter);
            bool hasSim = Phone.HasSim;
            AddNotice(new Rect(Pad, 102f, Column, 88f), hasSim);

            // Rien n'annonce UriMotor ni les commerces avant que le serveur les ouvre. Une entreprise ou une embauche ouvre aussi cette icône.
            bool hasFourRows = hasSim;
            float top = hasSim || hasFourRows ? 208f : 236f, step = hasFourRows ? 146f : 164f;
            // Au-delà de douze applications, l'accueil défile : une rangée dépasse, pour qu'on le voie.
            bool hasGangs = hasSim && GangWords.IsOpen(client);
            int all = 15 + (hasGangs ? 1 : 0) + (world.Garage.HasMotor ? 1 : 0), count = 0;
            RectTransform grid = page;
            if (hasSim && all > 12)
            {
                step = 134f;
                float room = Height - 2f * Edge - StatusHeight - top;
                grid = Ui.Scroll(page, new Rect(0f, top - 8f, Inside, room), new Vector2(Inside, 8f + (all + 2) / 3 * step + 20f));
                held = grid;
                heldKey = "accueil";
                top = 8f;
            }
            void App(string label, string icon, Color color, Action open, bool isSmart = false, int badge = 0, bool isPicture = false, bool isWide = false)
            {
                const float wide = Inside / 3f, side = 96f;
                Image area = Ui.Box(grid, new Rect(count % 3 * wide, top + count / 3 * step, wide, step), Color.clear);
                Image tile = Ui.Box(area.transform, new Rect((wide - side) / 2f, 4f, side, side), hasSim ? color : new Color(0.62f, 0.68f, 0.76f));
                Ui.Icon(tile.transform, isPicture && hasSim ? new Rect(0f, 0f, side, side) : new Rect(23f, 23f, 50f, 50f), hasSim ? icon : "cadenas", Color.white);
                Ui.Label(area.transform, new Rect(0f, 100f, wide, 36f), label, Ui.Small, null, TextAnchor.MiddleCenter);
                if (badge > 0) Ui.Badge(area.transform, new Rect(wide / 2f + 26f, -6f, 40f, 40f), badge.ToString(), Ui.Red);
                if (hasSim)
                {
                    Ui.MakeClickable(area, isWide ? open : () => Go(open));
                    area.GetComponent<Button>().targetGraphic = tile;
                }
                count++;
            }
            App("Messages", "message", new Color(0.145f, 0.388f, 0.922f), ShowTalks, false, client.Unread);
            App("Appels", "telephone", new Color(0.12f, 0.62f, 0.34f), ShowCallers);
            App("Contacts", "groupe", new Color(0.39f, 0.455f, 0.545f), ShowContacts);
            App("La Vague", "crabe", new Color(0.894f, 0.341f, 0.239f), ShowWave);
            App("UriGo", "voiture", new Color(0.06f, 0.463f, 0.43f), ShowRides, true, client.Trip != null && client.Trip.Service == Service.UriGo ? 1 : 0);
            App("UriDeliver", "colis", new Color(0.851f, 0.467f, 0.024f), ShowMeals, true, client.Trip != null && client.Trip.IsDelivery ? 1 : 0);
            App("Immo", "maison", new Color(0.486f, 0.227f, 0.929f), ShowEstate, true);
            App("Factures", "papier", BillsColor, ShowBills, true, BillsToPay);
            App("Réseau", "reseau", ColorOf(Phone.Sim?.operatorId), ShowNetwork);
            App("Quartier", "social", new Color(0.859f, 0.153f, 0.467f), ShowQuarter, false, world.Quarter.Unread);
            if (!hasSim) return;
            App("UriJob", "travail", JobsColor, ShowOffers, true);
            App("MyBusiness", "mybusiness", MyBusinessColor, ShowBusinesses, true, Troubled() + client.CompanyOffers.Count, true);
            App("UriEx", "courses", StoreColor, ShowStore, true, world.Orders.Boxes.Count);
            App("Sorties", "fete", FestivalColor, ShowFestivals, true);
            App("UriStar", "etoile", StarScreen.Rose, OpenStars, true);
            App("UriMairie", "urimairie", TownHallScreen.Violet, OpenTownHall, true, client.UnreadTownNotes, true, true);
            if (hasGangs) App("Le Cercle", "groupe", GangColor, ShowGang, true, GangWords.HasGang(client) ? 0 : client.GangInvites.Count);
            if (world.Garage.HasMotor) App("UriMotor", "voiture", MotorColor, ShowMotor, true);
            if (grid != page && spots.TryGetValue("accueil", out float spot)) grid.anchoredPosition = new Vector2(0f, spot);
        }

        /// <summary>Sous l'heure : la puce qui manque, ou l'ami qui attend une réponse.</summary>
        void AddNotice(Rect area, bool hasSim)
        {
            if (!hasSim)
            {
                area.height = 116f;
                Glass missing = Ui.Pane(page, area, Ui.Gold, 24f, Color.clear);
                Ui.Label(missing.transform, new Rect(20f, 6f, area.width - 40f, 104f), "Il te manque une puce. Va dans une agence, dans la rue, avec du liquide.", Ui.Small);
                return;
            }
            Friend friend = null;
            foreach (Friend one in Contacts())
                if (one.Unread > 0 && (friend == null || LastOf(one)?.At > LastOf(friend)?.At)) friend = one;
            if (friend == null) return;
            Image card = Ui.Box(page, area, Color.white);
            Ui.MakeClickable(card, () =>
            {
                chosenId = friend.Id;
                Go(ShowTalk);
            });
            AddFace(card.transform, new Rect(14f, 14f, 60f, 60f), friend, false);
            Ui.Fit(Ui.Label(card.transform, new Rect(88f, 6f, area.width - 156f, 40f), friend.Name, Ui.Body));
            Shorten(Ui.Label(card.transform, new Rect(88f, 44f, area.width - 156f, 34f), LastOf(friend)?.Text ?? "Nouveau message", Ui.Small, Ui.Muted));
            Ui.Badge(card.transform, new Rect(area.width - 56f, 24f, 40f, 40f), friend.Unread.ToString(), Ui.Red);
        }

        PrivateMessage LastOf(Friend friend) => client.DetailOf(friend.Id)?.Last;

        // ---------------------------------------------------------------- Contacts et appels

        string chosenId = "";
        Friend Chosen => client.FindFriend(chosenId);

        /// <summary>Amis confirmés : les seuls que l'on peut appeler, écrire ou payer.</summary>
        List<Friend> Contacts()
        {
            var contacts = new List<Friend>();
            foreach (Friend friend in client.Friends)
                if (friend.State != FriendState.AskedMe) contacts.Add(friend);
            return contacts;
        }

        void AddContacts(string title, string emptyText, Func<Friend, string> detail, Func<Friend, string> value, Action<Friend> onClick, bool isByDate = false, bool hasTownNotes = false)
        {
            Head(title);
            List<Friend> contacts = Contacts();
            // Le dernier message en haut ; ceux à qui l'on n'a jamais écrit, à la fin, par nom.
            if (isByDate) contacts.Sort((a, b) =>
            {
                int order = (LastOf(b)?.At ?? 0).CompareTo(LastOf(a)?.At ?? 0);
                return order != 0 ? order : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            int first = hasTownNotes ? 1 : 0;
            if (contacts.Count + first == 0) Empty(emptyText);
            RectTransform list = List(4f, (contacts.Count + first) * Row);
            if (hasTownNotes)
            {
                Image row = AddRow(list, 0f, "message", Ui.Accent, "", "", () => Go(ShowTownNotes));
                Ui.Label(row.transform, new Rect(90f, 8f, Inside - 160f, 44f), "Mairie", Ui.Body);
                Shorten(Ui.Label(row.transform, new Rect(90f, 48f, Inside - 160f, 38f), AfterTown(client.TownNotes[client.TownNotes.Count - 1].Text), Ui.Small, Ui.Muted));
                if (client.UnreadTownNotes > 0) Ui.Badge(row.transform, new Rect(Inside - 58f, 30f, 40f, 40f), client.UnreadTownNotes.ToString(), Ui.Red);
            }
            for (int i = 0; i < contacts.Count; i++)
            {
                Friend friend = contacts[i];
                AddFriendRow(list, (i + first) * Row, friend, detail(friend), value(friend), () => onClick(friend));
            }
        }

        static string NumberOf(Friend friend) => friend.HasPhone ? friend.Number : "Pas de puce";

        const string NoFriends = "Pas encore d'amis.\nDans la rue, touche un joueur pour le demander en ami.";

        void ShowContact()
        {
            Friend friend = Chosen;
            if (friend == null)
            {
                Back();
                return;
            }
            Head(friend.Name);
            string network = friend.HasPhone ? $"{Operator.Find(friend.OperatorId).Name}, {friend.Number}" : "Pas encore de puce";
            AddFace(page, new Rect((Inside - 110f) / 2f, TitleHeight - 4f, 110f, 110f), friend, true);
            Ui.Label(page, new Rect(30f, TitleHeight + 110f, Inside - 60f, 40f), network, Ui.Body, null, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(30f, TitleHeight + 146f, Inside - 60f, 36f), SocialScreen.StateLabel(friend.State), Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            if (friend.IsHomeOpen) Ui.Button(page, new Rect(Pad, TitleHeight + 586f, Inside - 2f * Pad, Ui.Touch), "Rendre visite", Ui.Card, () =>
            {
                client.Do(ActionKind.Visit, friend.Id);
                Close();
            }, Ui.Body, "maison");
            void Act(int row, string label, string icon, Color color, string cost, Action onClick)
            {
                float y = TitleHeight + 192f + row * 131f;
                Ui.Button(page, new Rect(Pad, y, Inside - 2f * Pad, Ui.Touch), label, friend.HasPhone ? color : Ui.Disabled, friend.HasPhone ? onClick : null, Ui.Body, icon);
                Ui.Label(page, new Rect(Pad, y + 94f, Inside - 2f * Pad, 38f), cost, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            }
            Act(0, "Appeler", "telephone", Ui.Accent, "Par minute : " + Phone.CostOf(Usage.Call, friend.OperatorId).Label(Usage.Call), () => client.Do(ActionKind.Call, friend.Id));
            Act(1, "Écrire", "message", Ui.Card, Phone.CostOf(Usage.Message, friend.OperatorId).Label(Usage.Message), () => Go(ShowTalk));
            Act(2, "Envoyer de l'argent", "crabe", Ui.Card, $"{Wave.FeePercent} % de frais", () => StartSend(false));
        }

        void ShowCallers() => AddContacts("Appels", NoFriends,
            friend => friend.HasPhone ? "Par minute : " + Phone.CostOf(Usage.Call, friend.OperatorId).Label(Usage.Call) : "Pas de puce", friend => friend.IsHere ? SocialScreen.StateLabel(friend.State) : "",
            friend =>
            {
                if (friend.HasPhone) client.Do(ActionKind.Call, friend.Id);
            });

        void ShowCall()
        {
            if (!IsOpen) Open(ShowHome);
            if (path[path.Count - 1] != ShowCallPage) Go(ShowCallPage);
        }

        void ShowCallPage()
        {
            // Avec la voix, une ligne de plus pour le micro.
            bool hasVoice = VivoxVoice.IsBuilt && client.MaySpeak && client.VoiceServer.Length > 0;
            float height = hasVoice ? 252f : 150f;
            Transform band = Ui.Box(page, new Rect(Pad, 0f, Column, height), new Color(0.09f, 0.42f, 0.24f)).transform;
            Ui.Fit(Ui.Label(band, new Rect(24f, 14f, Column - 150f, 60f), client.CallName, 38));
            callTime = Ui.Label(band, new Rect(24f, 76f, Inside - 150f, 50f), "", Ui.Body);
            Ui.Button(band, new Rect(Column - 116f, 27f, 96f, 96f), null, Ui.Red, () => client.Do(ActionKind.HangUp), Ui.Body, "fermer");
            callMic = null;
            if (hasVoice)
            {
                callMic = Ui.Button(band, new Rect(20f, 142f, 96f, 96f), null, Ui.Card, voice.TapMic);
                callMicIcon = Ui.Icon(callMic.transform, new Rect(24f, 24f, 48f, 48f), "micro_coupe");
                callVoice = Ui.Label(band, new Rect(134f, 142f, Column - 150f, 96f), "", Ui.Body);
            }
            AddLines(height + 6f, 0f, hasVoice ? "Ou écris…" : "Parle…", text => client.Do(ActionKind.SayInCall, text));
        }

        Text callTime, callVoice;
        Image callMic, callMicIcon;

        void TickCallVoice()
        {
            if (callMic == null) return;
            bool isOpen = voice.IsCall && voice.IsMicOpen;
            callMic.color = Daylight.Surface(callMic.transform.parent, isOpen ? Ui.Accent : Ui.Card);
            callMicIcon.sprite = Ui.Sprite(isOpen ? "Icones/micro" : "Icones/micro_coupe");
            callMicIcon.color = Daylight.Writing(callMic.transform, Color.white);
            callVoice.text = DescribeCall(isOpen);
        }

        string DescribeCall(bool isOpen)
        {
            if (client.Call != CallState.Talking) return "Vous parlerez dès qu'il y a une réponse";
            if (voice.State == VoiceState.NoMicrophone) return "Micro non autorisé, écris";
            if (voice.State == VoiceState.Failed) return $"Pas de voix {voice.FailedStep}, écris";
            if (voice.State == VoiceState.Asking) return "Autorise le micro";
            if (voice.State != VoiceState.On) return "Connexion de la voix…";
            if (voice.Speaker.Length > 0) return $"{client.CallName} parle";
            if (voice.Listeners == 0) return $"{client.CallName} se connecte…";
            return !isOpen ? "Micro coupé" : voice.IsHeard ? "On t'entend" : "Micro ouvert, parle";
        }

        // ---------------------------------------------------------------- Messages

        void ShowTalks()
        {
            // Les conversations avec du nouveau passent devant.
            AddContacts("Messages", NoFriends,
                friend => LastOf(friend) is { } last && friend.HasPhone ? (last.IsMine ? "Toi : " : "") + last.Text : friend.HasPhone ? Phone.CostOf(Usage.Message, friend.OperatorId).Label(Usage.Message) : "Pas de puce",
                _ => "", friend =>
                {
                    chosenId = friend.Id;
                    Go(ShowTalk);
                }, isByDate: true, hasTownNotes: IsBrick && client.TownNotes.Count > 0);
        }

        /// <summary>« Mairie de Cocody. On vote… » : la ligne dit déjà « Mairie », il reste la nouvelle.</summary>
        static string AfterTown(string text) => text.Substring(text.IndexOf(". ", StringComparison.Ordinal) is var cut && cut >= 0 ? cut + 2 : 0);

        /// <summary>La Brique n'a pas d'UriMairie : les annonces de la mairie y sont des SMS, que l'on lit sans pouvoir répondre.</summary>
        void ShowTownNotes()
        {
            Head("Mairie");
            if (client.UnreadTownNotes > 0 && !client.IsWaitingFor(ActionKind.ReadTownNotes)) client.Do(ActionKind.ReadTownNotes);
            RectTransform list = List(4f, 100f);
            float y = 0f;
            // Le plus récent en haut.
            for (int i = client.TownNotes.Count - 1; i >= 0; i--)
            {
                TownNote note = client.TownNotes[i];
                Ui.Label(list, new Rect(Pad + 6f, y, Column, 34f), Civic.DateOf(note.At), Ui.Small, Ui.Muted);
                Image bubble = Ui.Box(list, new Rect(Pad, y + 36f, Column, 100f), Ui.Card);
                Text said = Ui.Label(bubble.transform, new Rect(18f, 12f, Column - 36f, 76f), note.Text, Ui.Small, null, TextAnchor.UpperLeft);
                float tall = said.preferredHeight;
                said.rectTransform.sizeDelta = new Vector2(Column - 36f, tall);
                bubble.rectTransform.sizeDelta = new Vector2(Column, tall + 24f);
                y += tall + 74f;
            }
            list.sizeDelta = new Vector2(list.sizeDelta.x, y);
        }

        void ShowTalk()
        {
            Friend friend = Chosen;
            if (friend == null)
            {
                Back();
                return;
            }
            Head(friend.Name, 70f, 84f);
            if (client.TalkId != friend.Id) client.OpenTalk(friend.Id);
            AddFace(page, new Rect(72f, 14f, 60f, 60f), friend, false);
            string state = SocialScreen.StateLabel(friend.State);
            bool isOnline = friend.State == FriendState.Online;
            Ui.Label(page, new Rect(144f, 48f, 180f, 34f), state, Ui.Small, isOnline ? new Color(0.09f, 0.48f, 0.25f) : Ui.Muted);
            if (friend.HasPhone) Ui.Icon(Ui.Button(page, new Rect(Inside - 90f, 0f, 86f, TitleHeight - 6f), null, Color.clear, () => client.Do(ActionKind.Call, friend.Id)).transform, new Rect(25f, 28f, 36f, 36f), "telephone", new Color(0.12f, 0.62f, 0.34f));
            Ui.Box(page, new Rect(0f, TitleHeight - 6f, Inside, 2f), new Color(1f, 1f, 1f, 0.15f), "_filet");
            const float costHeight = 38f;
            cost = Ui.Label(page, new Rect(30f, Height - 2f * Edge - StatusHeight - Ui.Touch - 22f - costHeight, Inside - 60f, costHeight), "", Ui.Small, Ui.Muted);
            AddLines(TitleHeight, costHeight, "Ton message…", text => client.Do(ActionKind.SendText, $"{friend.Id} {text}"));
        }

        Text cost;

        // ---------------------------------------------------------------- Bulles, pour les messages comme pour les appels

        const float LetterWidth = 13.6f, LineHeight = 32f;
        const int LettersPerLine = 22;
        Action<string> say;
        float linesHeight;
        int drawnLines;

        void AddLines(float top, float gap, string hint, Action<string> onSay)
        {
            say = onSay;
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 20f;
            linesHeight = bottom - top - gap - 8f;
            lines = Ui.Place(Ui.Rect(page, "Bulles"), new Rect(0f, top, Inside, linesHeight));
            drawnLines = -1;
            isWritable = client.MayWrite;
            if (!isWritable)
            {
                Ui.Button(page, new Rect(16f, bottom, Inside - 32f, Ui.Touch), "Choisir une phrase", Ui.Accent, () =>
                {
                    isChoosing = !isChoosing;
                    drawnLines = -1;
                    SetPhrases.Explain();
                }, Ui.Body, "message");
                TickLines();
                return;
            }
            Image field = Ui.Box(page, new Rect(16f, bottom, Inside - 136f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(20f, 0f, Inside - 152f, Ui.Touch), "", Ui.Body);
            input.placeholder = Ui.Label(field.transform, new Rect(20f, 0f, Inside - 152f, Ui.Touch), hint, Ui.Body, Ui.Muted);
            input.characterLimit = Protocol.MaxChatLength;
            Ui.Button(page, new Rect(Inside - 110f, bottom, Ui.Touch, Ui.Touch), null, Ui.Accent, SendLine, Ui.Body, "suivant");
            drawnLines = -1;
            TickLines();
        }

        /// <summary>La page a un champ, ou des phrases toutes faites ; et leur liste est ouverte, à la place des bulles.</summary>
        bool isWritable = true, isChoosing;
        int phraseTopic;

        /// <summary>Un sujet à la fois, avec une flèche de chaque côté : cinq onglets ne tiennent pas sur un téléphone.</summary>
        void DrawPhrases()
        {
            const float head = Ui.Touch + 10f;
            void Turn(int by)
            {
                phraseTopic = (phraseTopic + by + Phrase.Topics.Length) % Phrase.Topics.Length;
                drawnLines = -1;
            }
            Ui.Button(lines, new Rect(Pad, 0f, Ui.Touch, Ui.Touch), null, Ui.Card, () => Turn(-1), Ui.Body, "precedent");
            Ui.Label(lines, new Rect(Pad + Ui.Touch, 0f, Column - 2f * Ui.Touch, Ui.Touch), Phrase.Topics[phraseTopic], Ui.Body, null, TextAnchor.MiddleCenter);
            Ui.Button(lines, new Rect(Pad + Column - Ui.Touch, 0f, Ui.Touch, Ui.Touch), null, Ui.Card, () => Turn(1), Ui.Body, "suivant");
            SetPhrases.List(lines, new Rect(Pad, head, Column, linesHeight - head), SetPhrases.Of(phraseTopic), Ui.Touch, text =>
            {
                isChoosing = false;
                drawnLines = -1;
                say(text);
            });
        }

        void SendLine()
        {
            string text = input.text.Trim();
            if (text.Length == 0) return;
            say(text);
            input.text = "";
        }

        void TickLines()
        {
            bool isCall = path[path.Count - 1] == ShowCallPage;
            if (isCall)
            {
                long seconds = Math.Max(0L, (client.Now - client.CallStartedAt) / 1000);
                callTime.text = client.Call == CallState.Talking ? $"{seconds / 60}:{seconds % 60:00}" : "Ça sonne…";
                TickCallVoice();
            }
            else
            {
                Friend friend = Chosen;
                cost.text = friend == null || !friend.HasPhone ? "Pas de puce" : "Envoi : " + Phone.CostOf(Usage.Message, friend.OperatorId).Label(Usage.Message).ToLowerInvariant();
            }
            // Le droit d'écrire a changé pendant la conversation : la page se refait.
            if (isWritable != client.MayWrite)
            {
                Draw();
                return;
            }
            int version = isCall ? client.CallVersion : client.TalkVersion;
            if (version == drawnLines) return;
            drawnLines = version;
            Ui.Clear(lines);
            if (isChoosing) DrawPhrases();
            else DrawBubbles(isCall ? client.CallLines : client.Talk);
        }

        void DrawBubbles(IReadOnlyList<PrivateMessage> messages)
        {
            var heights = new float[messages.Count];
            float total = 0f;
            for (int i = 0; i < messages.Count; i++)
            {
                heights[i] = CountLines(messages[i].Text) * LineHeight + 24f + (CanPay(messages[i]) ? Ui.Touch + 10f : 0f);
                total += heights[i] + 8f;
            }
            RectTransform content = Ui.Scroll(lines, new Rect(0f, 0f, Inside, linesHeight), new Vector2(Inside, Mathf.Max(total, linesHeight)));
            // Le dernier message se lit en bas, sans faire défiler.
            if (total > linesHeight) content.anchoredPosition = new Vector2(0f, total - linesHeight);
            float y = Mathf.Max(0f, linesHeight - total);
            for (int i = 0; i < messages.Count; i++)
            {
                PrivateMessage message = messages[i];
                bool canPay = CanPay(message);
                int longest = Mathf.Min(LettersPerLine, message.Text.Length);
                float width = canPay ? 360f : Mathf.Max(80f, longest * LetterWidth + 36f);
                Image bubble = Ui.Box(content, new Rect(message.IsMine ? Inside - width - 8f : 8f, y, width, heights[i]), message.IsMine ? Ui.Accent : Ui.Card);
                Text said = Ui.Label(bubble.transform, new Rect(18f, 12f, width - 30f, heights[i] - 24f), Wrap(message.Text), Ui.Small, null, TextAnchor.UpperLeft);
                if (!canPay)
                {
                    width = Mathf.Max(80f, said.preferredWidth + 36f);
                    Ui.Place(bubble.rectTransform, new Rect(message.IsMine ? Inside - width - 16f : 16f, y, width, heights[i]));
                }
                else
                {
                    int amount = message.Amount;
                    Ui.Button(bubble.transform, new Rect(12f, heights[i] - Ui.Touch - 10f, width - 24f, Ui.Touch), $"Envoyer {Ui.Money(amount)}", ColorOf("vague"), () =>
                    {
                        sendAmount = amount;
                        isAsking = false;
                        Go(ShowConfirm);
                    }, Ui.Small, "crabe");
                }
                y += heights[i] + 8f;
            }
        }

        bool CanPay(PrivateMessage message) => !IsBrick && message.Amount > 0 && !message.IsMine;
        static int CountLines(string text) => Wrap(text).Split('\n').Length;

        /// <summary>Coupe entre les mots : la hauteur d'une bulle se calcule avant de la dessiner.</summary>
        static string Wrap(string text)
        {
            string wrapped = "", line = "";
            foreach (string part in text.Split(' '))
            {
                string word = part;
                while (word.Length > LettersPerLine)
                {
                    if (line.Length > 0) wrapped += line + "\n";
                    line = "";
                    wrapped += word.Substring(0, LettersPerLine) + "\n";
                    word = word.Substring(LettersPerLine);
                }
                if (line.Length == 0) line = word;
                else if (line.Length + 1 + word.Length <= LettersPerLine) line += " " + word;
                else
                {
                    wrapped += line + "\n";
                    line = word;
                }
            }
            return wrapped + line;
        }
    }

    /// <summary>« Koffi t'appelle », par-dessus le jeu, même téléphone rangé.</summary>
    public sealed class CallAlert
    {
        readonly OnlineClient client;
        readonly GameObject root;
        readonly Text title;

        public CallAlert(RectTransform parent, OnlineClient client, Action onAnswer)
        {
            this.client = client;
            RectTransform panel = Ui.Anchored(parent, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(700f, 120f), Ui.Window, "Appel");
            root = panel.gameObject;
            Ui.Icon(panel, new Rect(26f, 34f, 52f, 52f), "telephone", Ui.Accent);
            title = Ui.Label(panel, new Rect(98f, 0f, 240f, 120f), "", Ui.Body);
            Ui.Button(panel, new Rect(344f, 14f, 206f, Ui.Touch), "Répondre", Ui.Accent, () =>
            {
                client.Do(ActionKind.AnswerCall);
                onAnswer();
            }, Ui.Body);
            Ui.Button(panel, new Rect(562f, 14f, 120f, Ui.Touch), null, Ui.Red, () => client.Do(ActionKind.HangUp), Ui.Body, "fermer");
            root.SetActive(false);
        }

        public void Tick()
        {
            bool isRinging = client.Call == CallState.Ringing;
            if (root.activeSelf != isRinging) root.SetActive(isRinging);
            if (isRinging) title.text = $"{client.CallName}\nt'appelle";
        }
    }
}
