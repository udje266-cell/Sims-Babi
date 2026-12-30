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
    /// Ce fichier : le cadre, l'accueil, les messages et les appels. L'argent et le réseau sont dans PhoneMoney.cs, les contacts dans PhoneNeighbours.cs.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        const float Width = 470f, Height = 872f, Edge = 14f;
        /// <summary>Largeur utile de l'écran du téléphone.</summary>
        const float Inside = Width - 2f * Edge;
        const float StatusHeight = 44f, TitleHeight = 98f, Top = StatusHeight + TitleHeight, Pad = 14f, Column = Inside - 2f * Pad;
        const float PageHeight = Height - 2f * Edge - Top - 10f, Row = 104f;

        readonly OnlineClient client;
        readonly VoiceLine voice;
        readonly World world;
        readonly RectTransform frame, page;
        readonly Text time, network;
        readonly Image[] bars = new Image[Phone.MaxSignal];
        readonly CallAlert alert;
        readonly Action<World, string> onTour;
        readonly GameObject shop;
        /// <summary>Pages traversées pour arriver ici ; la dernière est affichée.</summary>
        readonly List<Action> path = new List<Action>();
        RectTransform lines;
        InputField input;
        string drawn = "";
        CallState lastCall;

        public bool IsOpen => frame.gameObject.activeSelf;
        Phone Phone => world.Phone;

        /// <param name="shapes">Pour photographier les voitures d'UriMotor.</param>
        /// <param name="onTour">Fait visiter un logement avant l'achat : son plan, puis son titre.</param>
        public PhoneScreen(RectTransform parent, OnlineClient client, VoiceLine voice, Shapes shapes, Action<World, string> onTour)
        {
            cars = new CarPicture(shapes);
            this.client = client;
            this.voice = voice;
            this.onTour = onTour;
            world = client.World;
            frame = Ui.Anchored(parent, new Vector2(1f, 0.5f), new Vector2(-Ui.Margin, 0f), new Vector2(Width, Height), new Color(0.05f, 0.05f, 0.07f), "Téléphone");
            frame.GetComponent<Glass>().Shape(58f, 4f, new Color(0.55f, 0.56f, 0.62f));
            RectTransform screen = Ui.Place(Ui.Rect(frame, "Écran"), new Rect(Edge, Edge, Inside, Height - 2f * Edge));
            time = Ui.Label(screen, new Rect(26f, 0f, 110f, StatusHeight), "", Ui.Small);
            network = Ui.Label(screen, new Rect(150f, 0f, Inside - 236f, StatusHeight), "", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            for (int i = 0; i < bars.Length; i++) bars[i] = Ui.Box(screen, new Rect(Inside - 74f + i * 15f, 26f - i * 7f, 10f, 9f + i * 7f), Color.white);
            page = Ui.Place(Ui.Rect(screen, "Page"), new Rect(0f, StatusHeight, Inside, Height - 2f * Edge - StatusHeight));
            foreach (Image bar in bars) bar.pixelsPerUnitMultiplier = 8f;
            // À côté du téléphone, qui couvre le menu d'où on l'a sorti.
            Ui.Button(frame, new Rect(-Ui.Touch - 12f, 0f, Ui.Touch, Ui.Touch), null, Ui.Window, Close, Ui.Body, "fermer");
            frame.gameObject.SetActive(false);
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
            Ui.Label(panel, new Rect(180f, 84f, width - 204f, 120f), $"Achète-le en liquide dans une agence, dans la rue. À partir de {Ui.Money(Handset.All[0].Price)}.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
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
            if (IsOpen) Close();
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

        void Open(Action first)
        {
            path.Clear();
            frame.gameObject.SetActive(true);
            frame.SetAsLastSibling();
            Go(first);
        }

        public void Close()
        {
            if (client.TalkId.Length > 0) client.OpenTalk("");
            path.Clear();
            Ui.Clear(page);
            frame.gameObject.SetActive(false);
            shop.SetActive(false);
        }

        /// <summary>Rend la mémoire des photos.</summary>
        public void Release() => cars.Release();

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
            Action current = path[path.Count - 1];
            if (client.TalkId.Length > 0 && current != ShowTalk) client.OpenTalk("");
            Ui.Clear(page);
            current();
        }

        /// <summary>Ce qui fait refaire la page. Une conversation ne refait que ses lignes, pour garder ce que l'on tape.</summary>
        string State => $"{Phone.Version} {client.FriendsVersion} {client.CircleVersion} {world.Tontine.IsActive} {world.Tontine.RoundsDone} {world.Money} {world.DirtyMoney} {world.StayUntil} {world.Debt} {world.IsOwner} {world.Commune?.Id} "
            + $"{client.TripVersion} {client.StreetCommuneId} {client.IsDriving} {world.Garage.HasLicence} {world.Garage.HasMotor} {world.Garage.IsRented} {world.Garage.Color} {world.Garage.Car?.Id} {world.Garage.Rides} {world.Garage.Deliveries} {kitchens?.IsCompleted} "
            + $"{world.SiteCommune?.Id} {world.SiteStage} {world.WorksUntil} {world.Extension} {world.MainParts} {world.Wave.Best} {BusinessState} {NeighbourState} {client.SalesVersion}";

        public void Tick(GameClock now)
        {
            if (client.Call != lastCall)
            {
                lastCall = client.Call;
                if (lastCall == CallState.Calling || lastCall == CallState.Talking) ShowCall();
                else if (IsOpen && path[path.Count - 1] == ShowCallPage) Open(ShowHome);
            }
            alert.Tick();
            if (!IsOpen) return;
            time.text = now.TimeLabel;
            SimCard sim = Phone.Sim;
            network.text = sim != null ? sim.Operator.Name : "Pas de puce";
            for (int i = 0; i < bars.Length; i++) bars[i].color = i < Phone.Signal ? Color.white : Ui.Disabled;
            if (lines != null) TickLines();
            else if (drawn != State) Draw();
            TickRide();
        }

        // ---------------------------------------------------------------- Briques des pages

        /// <summary>Titre de la page et retour ; une bande de couleur rappelle l'application.</summary>
        void Head(string title, Color color)
        {
            Ui.Box(page, new Rect(0f, 0f, Inside, TitleHeight - 6f), color);
            Ui.Button(page, new Rect(4f, 0f, Ui.Touch, TitleHeight - 6f), null, Color.clear, Back, Ui.Body, "precedent");
            Ui.Label(page, new Rect(98f, 0f, Inside - 110f, TitleHeight - 6f), title, 32);
        }

        RectTransform List(float top, float contentHeight) =>
            Ui.Scroll(page, new Rect(0f, TitleHeight + top, Inside, PageHeight - top), new Vector2(Inside, contentHeight));

        /// <summary>Ligne à toucher : icône ou initiale, titre, détail, et une valeur à droite.</summary>
        static Image AddRow(Transform list, float y, string icon, Color tint, string title, string detail, Action onClick, string value = "", Color? valueColor = null)
        {
            Image row = Ui.Box(list, new Rect(0f, y, Inside, Row - 8f), Ui.Card);
            if (onClick != null) Ui.MakeClickable(row, onClick);
            Ui.Box(row.transform, new Rect(14f, 18f, 60f, 60f), tint, "_rond");
            if (icon.Length == 1) Ui.Label(row.transform, new Rect(14f, 18f, 60f, 60f), icon, 30, Color.white, TextAnchor.MiddleCenter);
            else Ui.Icon(row.transform, new Rect(28f, 32f, 32f, 32f), icon);
            float right = value.Length > 0 ? 150f : 10f;
            Ui.Label(row.transform, new Rect(90f, 8f, Inside - 100f - right, 44f), title, Ui.Body);
            Ui.Label(row.transform, new Rect(90f, 48f, Inside - 100f - (value.Length > 0 && detail.Length > 14 ? 0f : right), 38f), detail, Ui.Small, Ui.Muted);
            if (value.Length > 0) Ui.Label(row.transform, new Rect(Inside - 164f, 8f, 150f, 44f), value, Ui.Small, valueColor, TextAnchor.MiddleRight);
            return row;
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

        void ShowHome()
        {
            Ui.Label(page, new Rect(0f, 4f, Inside, 70f), world.Clock.DateLabel, Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            bool hasSim = Phone.HasSim;
            if (!hasSim)
            {
                Glass notice = Ui.Pane(page, new Rect(Pad, 78f, Inside - 2f * Pad, 150f), Ui.Gold, 28f, Ui.GoldEdge);
                Ui.Label(notice.transform, new Rect(20f, 8f, Inside - 68f, 134f),
                    "Il te manque une puce. Va dans une agence, dans la rue, avec du liquide.", Ui.Small);
            }
            float top = hasSim ? 84f : 246f;
            int count = 0;
            void App(string label, string icon, Color color, Action open, bool isSmart = false, int badge = 0)
            {
                bool isLocked = !hasSim || isSmart && !Phone.IsSmart;
                const float step = Inside / 3f, side = 100f;
                Image area = Ui.Box(page, new Rect(count % 3 * step, top + count / 3 * 176f, step, 170f), Color.clear);
                Image tile = Ui.Box(area.transform, new Rect((step - side) / 2f, 4f, side, side), isLocked ? new Color(color.r, color.g, color.b, 0.3f) : color);
                Ui.Icon(tile.transform, new Rect(24f, 24f, 52f, 52f), icon, isLocked ? Ui.Muted : Color.white);
                if (isLocked) Ui.Icon(tile.transform, new Rect(66f, 66f, 30f, 30f), "cadenas", Color.white);
                Ui.Label(area.transform, new Rect(0f, 108f, step, 40f), label, Ui.Small, isLocked ? Ui.Muted : Color.white, TextAnchor.MiddleCenter);
                if (badge > 0) Ui.Badge(area.transform, new Rect(step / 2f + 26f, 0f, 44f, 38f), badge.ToString(), Ui.Red);
                if (!isLocked)
                {
                    Ui.MakeClickable(area, () => Go(open));
                    area.GetComponent<Button>().targetGraphic = tile;
                }
                count++;
            }
            App("Contacts", "groupe", ContactColor, ShowContacts);
            App("Quartier", "social", QuarterColor, ShowQuarter, false, world.Quarter.Unread);
            App("Téléphone", "telephone", new Color(0.24f, 0.6f, 0.3f), ShowCallers);
            App("Messages", "message", new Color(0.23f, 0.43f, 0.72f), ShowTalks, false, client.Unread);
            App("La Vague", "crabe", ColorOf("vague"), ShowWave);
            App("Réseau", "reseau", ColorOf(Phone.Sim?.operatorId), ShowNetwork);
            if (!hasSim) return;
            App("UriGo", "voiture", RideColor, ShowRides, true, client.Trip != null && client.Trip.Service == Service.UriGo ? 1 : 0);
            App("UriDeliver", "colis", MealColor, ShowMeals, true, client.Trip != null && client.Trip.IsDelivery ? 1 : 0);
            App("Immo", "maison", EstateColor, ShowEstate, true);
            // Rien n'annonce UriMotor avant que le serveur l'ouvre.
            if (world.Garage.HasMotor) App("UriMotor", "voiture", MotorColor, ShowMotor, true);
            if (Trades.IsOpen) App("Business", "travail", BusinessColor, ShowBusinesses, true, Troubled());
        }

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

        void AddContacts(string title, Color color, string emptyText, Func<Friend, string> detail, Func<Friend, string> value, Action<Friend> onClick)
        {
            Head(title, color);
            List<Friend> contacts = Contacts();
            if (contacts.Count == 0) Empty(emptyText);
            RectTransform list = List(4f, contacts.Count * Row);
            for (int i = 0; i < contacts.Count; i++)
            {
                Friend friend = contacts[i];
                AddRow(list, i * Row, friend.Name.Substring(0, 1).ToUpperInvariant(), ColorOf(friend.OperatorId), friend.Name, detail(friend),
                    () => onClick(friend), value(friend), friend.Unread > 0 ? Ui.GoldEdge : Ui.Muted);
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
            Head(friend.Name, ColorOf(friend.OperatorId));
            string network = friend.HasPhone ? $"{Operator.Find(friend.OperatorId).Name}, {friend.Number}" : "Pas encore de puce";
            Ui.Label(page, new Rect(30f, TitleHeight + 20f, Inside - 60f, 44f), network, Ui.Body, null, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(30f, TitleHeight + 64f, Inside - 60f, 40f), SocialScreen.StateLabel(friend.State), Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            if (friend.IsHomeOpen) Ui.Button(page, new Rect(Pad, TitleHeight + 562f, Inside - 2f * Pad, Ui.Touch), "Rendre visite", Ui.Card, () =>
            {
                client.Do(ActionKind.Visit, friend.Id);
                Close();
            }, Ui.Body, "maison");
            void Act(int row, string label, string icon, Color color, string cost, Action onClick)
            {
                float y = TitleHeight + 124f + row * 146f;
                Ui.Button(page, new Rect(Pad, y, Inside - 2f * Pad, Ui.Touch), label, friend.HasPhone ? color : Ui.Disabled, friend.HasPhone ? onClick : null, Ui.Body, icon);
                Ui.Label(page, new Rect(Pad, y + 94f, Inside - 2f * Pad, 38f), cost, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            }
            Act(0, "Appeler", "telephone", Ui.Accent, "Par minute : " + Phone.CostOf(Usage.Call, friend.OperatorId).Label(Usage.Call), () => client.Do(ActionKind.Call, friend.Id));
            Act(1, "Écrire", "message", Ui.Card, Phone.CostOf(Usage.Message, friend.OperatorId).Label(Usage.Message), () => Go(ShowTalk));
            Act(2, "Envoyer de l'argent", "crabe", Ui.Card, $"{Wave.FeePercent} % de frais", () => StartSend(false));
        }

        void ShowCallers() => AddContacts("Téléphone", new Color(0.24f, 0.6f, 0.3f), NoFriends,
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
            bool hasVoice = VivoxVoice.IsBuilt && client.VoiceServer.Length > 0;
            float height = hasVoice ? 252f : 150f;
            Ui.Box(page, new Rect(0f, 0f, Inside, height), new Color(0.24f, 0.6f, 0.3f));
            Ui.Label(page, new Rect(24f, 14f, Inside - 150f, 60f), client.CallName, 38);
            callTime = Ui.Label(page, new Rect(24f, 76f, Inside - 150f, 50f), "", Ui.Body);
            Ui.Button(page, new Rect(Inside - 116f, 27f, 96f, 96f), null, Ui.Red, () => client.Do(ActionKind.HangUp), Ui.Body, "fermer");
            callMic = null;
            if (hasVoice)
            {
                callMic = Ui.Button(page, new Rect(20f, 142f, 96f, 96f), null, Ui.Window, voice.TapMic);
                callMicIcon = Ui.Icon(callMic.transform, new Rect(24f, 24f, 48f, 48f), "micro_coupe");
                callVoice = Ui.Label(page, new Rect(134f, 142f, Inside - 150f, 96f), "", Ui.Body);
            }
            AddLines(height + 6f, hasVoice ? "Ou écris…" : "Parle…", text => client.Do(ActionKind.SayInCall, text));
        }

        Text callTime, callVoice;
        Image callMic, callMicIcon;

        void TickCallVoice()
        {
            if (callMic == null) return;
            bool isOpen = voice.IsCall && voice.IsMicOpen;
            callMic.color = isOpen ? Color.white : Ui.Window;
            callMicIcon.sprite = Ui.Sprite(isOpen ? "Icones/micro" : "Icones/micro_coupe");
            callMicIcon.color = isOpen ? Ui.Ink : Color.white;
            callVoice.text = DescribeCall(isOpen);
        }

        string DescribeCall(bool isOpen)
        {
            if (client.Call != CallState.Talking) return "Vous parlerez dès qu'il y a une réponse";
            if (voice.State == VoiceState.NoMicrophone) return "Micro non autorisé, écris";
            if (voice.State == VoiceState.Failed) return "Pas de voix ici, écris";
            if (voice.State != VoiceState.On) return "Connexion de la voix…";
            if (voice.Speaker.Length > 0) return $"{client.CallName} parle";
            return isOpen ? "Micro ouvert, parle" : "Micro coupé";
        }

        // ---------------------------------------------------------------- Messages

        void ShowTalks()
        {
            // Les conversations avec du nouveau passent devant.
            AddContacts("Messages", new Color(0.23f, 0.43f, 0.72f), NoFriends,
                friend => friend.Unread > 0 ? $"{friend.Unread} nouveau{(friend.Unread > 1 ? "x" : "")}" : friend.HasPhone ? Phone.CostOf(Usage.Message, friend.OperatorId).Label(Usage.Message) : "Pas de puce",
                friend => friend.Unread > 0 ? "À lire" : "", friend =>
                {
                    chosenId = friend.Id;
                    Go(ShowTalk);
                });
        }

        void ShowTalk()
        {
            Friend friend = Chosen;
            if (friend == null)
            {
                Back();
                return;
            }
            Head(friend.Name, new Color(0.23f, 0.43f, 0.72f));
            if (client.TalkId != friend.Id) client.OpenTalk(friend.Id);
            cost = Ui.Label(page, new Rect(0f, TitleHeight - 4f, Inside, 38f), "", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            AddLines(TitleHeight + 34f, "Ton message…", text => client.Do(ActionKind.SendText, $"{friend.Id} {text}"));
        }

        Text cost;

        // ---------------------------------------------------------------- Bulles, pour les messages comme pour les appels

        const float LetterWidth = 13.6f, LineHeight = 32f;
        const int LettersPerLine = 22;
        Action<string> say;
        float linesHeight;
        int drawnLines;

        void AddLines(float top, string hint, Action<string> onSay)
        {
            say = onSay;
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 12f;
            linesHeight = bottom - top - 8f;
            lines = Ui.Place(Ui.Rect(page, "Bulles"), new Rect(0f, top, Inside, linesHeight));
            Image field = Ui.Box(page, new Rect(6f, bottom, Inside - 112f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(20f, 0f, Inside - 152f, Ui.Touch), "", Ui.Body);
            input.placeholder = Ui.Label(field.transform, new Rect(20f, 0f, Inside - 152f, Ui.Touch), hint, Ui.Body, Ui.Muted);
            input.characterLimit = Protocol.MaxChatLength;
            Ui.Button(page, new Rect(Inside - 100f, bottom, 94f, Ui.Touch), null, Ui.Accent, SendLine, Ui.Body, "suivant");
            drawnLines = -1;
            TickLines();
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
            int version = isCall ? client.CallVersion : client.TalkVersion;
            if (version == drawnLines) return;
            drawnLines = version;
            Ui.Clear(lines);
            DrawBubbles(isCall ? client.CallLines : client.Talk);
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
                Image bubble = Ui.Box(content, new Rect(message.IsMine ? Inside - width - 8f : 8f, y, width, heights[i]), message.IsMine ? new Color(0.22f, 0.45f, 0.2f) : new Color(0.27f, 0.28f, 0.34f));
                Ui.Label(bubble.transform, new Rect(18f, 12f, width - 30f, heights[i] - 24f), Wrap(message.Text), Ui.Small, null, TextAnchor.UpperLeft);
                if (canPay)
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

        static bool CanPay(PrivateMessage message) => message.Amount > 0 && !message.IsMine;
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
