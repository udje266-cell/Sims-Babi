using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Devant une porte de la rue : qui habite là, et ce qu'on peut faire. Un ami fait entrer, un inconnu se demande en ami.
    /// </summary>
    public sealed class DoorMenu
    {
        const float Width = 640f, Row = 104f, Header = 112f, PillWidth = 300f, PillHeight = 72f, SignHeight = 2.4f;
        const float ReachMeters = 3f;
        const int MaxRows = 4;

        /// <summary>Un habitant. Friend est null pour un inconnu.</summary>
        struct Resident
        {
            public string Id, Name;
            public Friend Friend;
            public bool IsMe;

            /// <summary>Un terrain ou un chantier : personne n'y habite encore.</summary>
            public bool IsSite;
        }

        readonly OnlineClient client;
        readonly RectTransform pill, panel;
        readonly Text pillText;
        readonly List<Resident> residents = new List<Resident>();
        string drawn = "";

        public DoorMenu(Transform parent, OnlineClient client)
        {
            this.client = client;
            pill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PillWidth, PillHeight), "Porte");
            pill.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "maison", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), Open);
            pill.gameObject.SetActive(false);
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header + Row), Ui.Window, "Porte ouverte");
            panel.gameObject.SetActive(false);
        }

        public void Close() => panel.gameObject.SetActive(false);

        void Open()
        {
            panel.gameObject.SetActive(true);
            Draw();
        }

        public void Tick(Camera view, float labelScale)
        {
            residents.Clear();
            MapPoint door = default;
            if (client.Me != null && !client.World.Law.IsJailed) door = FindResidents();
            bool isOpen = panel.gameObject.activeSelf;
            if (residents.Count == 0 && isOpen) Close();
            else if (isOpen && drawn != State) Draw();
            bool isShown = residents.Count > 0 && !panel.gameObject.activeSelf;
            if (pill.gameObject.activeSelf != isShown) pill.gameObject.SetActive(isShown);
            if (!isShown) return;

            pillText.text = residents.Count > 1 ? $"{residents.Count} voisins ici" : NameOf(residents[0]);
            Vector3 screen = view.WorldToScreenPoint(new Vector3(door.X, SignHeight, door.Y));
            float x = Mathf.Clamp(screen.x * labelScale, PillWidth / 2f + Ui.Margin, Ui.Width - PillWidth / 2f - Ui.Margin);
            float y = Mathf.Clamp(screen.y * labelScale, 340f, Ui.Height - 350f);
            pill.anchoredPosition = new Vector2(x, y);
        }

        static string NameOf(Resident resident) => resident.IsSite ? resident.IsMe ? "Ton chantier" : $"Chantier de {resident.Name}" : resident.IsMe ? "Chez toi" : $"Chez {resident.Name}";

        /// <summary>Les habitants de la porte la plus proche, s'il y en a une à portée.</summary>
        MapPoint FindResidents()
        {
            StreetMap street = StreetMap.Of(client.StreetCommuneId);
            client.Me.Walk.At(client.Now, out MapPoint position, out _);
            MapPoint nearest = default;
            float reach = ReachMeters;
            foreach (MapPoint door in Doors.Of(street))
            {
                float distance = StreetMap.Distance(position, door);
                if (distance >= reach) continue;
                reach = distance;
                nearest = door;
            }
            if (reach >= ReachMeters) return nearest;

            void AddAt(MapPoint door, string id, string name, Friend friend, bool isMe, bool isSite)
            {
                if (residents.Count == MaxRows || residents.Exists(known => known.Id == id)) return;
                if (StreetMap.Distance(door, nearest) > 0.6f) return;
                residents.Add(new Resident { Id = id, Name = name, Friend = friend, IsMe = isMe, IsSite = isSite });
            }
            void Add(string id, string name, Friend friend, bool isMe) => AddAt(DoorOf(street, id), id, name, friend, isMe, false);
            // Dans une cité, chaque adresse a son propriétaire, présent ou non : ses façades suffisent.
            if (Area.IsArea(street.CommuneId))
            {
                foreach (Facade house in client.Facades.Values)
                    if (house.Id != Facade.Someone) AddAt(Plots.Of(street)[house.Plot].Door, house.Id, house.Name, client.FindFriend(house.Id), house.Id == client.PlayerId, house.Stage != BuildStage.Finished);
                return nearest;
            }
            if (client.World.StreetId == street.CommuneId) Add(client.PlayerId, client.Me.Name, null, true);
            foreach (Facade house in client.Facades.Values) Add(house.Id, house.Name, client.FindFriend(house.Id), false);
            foreach (Friend friend in client.Friends)
                if (friend.HomeId == street.CommuneId) Add(friend.Id, friend.Name, friend, false);
            foreach (RemotePlayer player in client.Players.Values)
                if (!player.IsNpc && player.HomeId == street.CommuneId) Add(player.Id, player.Name, client.FindFriend(player.Id), false);
            return nearest;
        }

        /// <summary>Devant sa maison si elle est montrée, sinon devant sa parcelle préférée.</summary>
        MapPoint DoorOf(StreetMap street, string id)
        {
            foreach (Facade house in client.Facades.Values)
                if (house.Id == id) return Plots.Of(street)[house.Plot].Door;
            return Doors.Of(street, id);
        }

        string State
        {
            get
            {
                string state = "";
                foreach (Resident resident in residents) state += $"{resident.Id} {resident.IsSite} {resident.Friend?.State} {resident.Friend?.IsHomeOpen};";
                return state;
            }
        }

        void Draw()
        {
            drawn = State;
            Ui.Clear(panel);
            panel.sizeDelta = new Vector2(Width, Header + residents.Count * Row + 6f);
            Ui.Label(panel, new Rect(26f, 14f, Width - 140f, 86f), "Ils habitent ici", Ui.Heading);
            Ui.CloseButton(panel, Width, Close);
            for (int i = 0; i < residents.Count; i++) DrawRow(residents[i], Header + i * Row);
        }

        void DrawRow(Resident resident, float y)
        {
            Image row = Ui.Box(panel, new Rect(18f, y, Width - 36f, Row - 10f), Ui.Card);
            Friend friend = resident.Friend;
            bool isFriend = friend != null && friend.State != FriendState.AskedMe;
            string detail = resident.IsSite ? resident.IsMe ? "Suis-le dans UrImmobilier" : "Pas encore habité" : resident.IsMe ? "Ta porte" : !isFriend ? "Seuls ses amis peuvent entrer" : friend.IsHomeOpen ? "Sa porte est ouverte" : "Sa porte est fermée";
            Ui.Label(row.transform, new Rect(22f, 4f, 370f, 48f), resident.IsSite || resident.IsMe ? NameOf(resident) : resident.Name, Ui.Body);
            Ui.Label(row.transform, new Rect(22f, 48f, 380f, 38f), detail, Ui.Small, Ui.Muted);
            var area = new Rect(Width - 36f - 196f, 1f, 194f, Ui.Touch);
            void Act(string label, Color color, ActionKind kind) => Ui.Button(row.transform, area, label, color, () =>
            {
                client.Do(kind, resident.IsMe ? "" : resident.Id);
                Close();
            });
            if (resident.IsSite && (resident.IsMe || isFriend)) return;
            if (resident.IsMe) Act("Rentrer", Ui.Accent, ActionKind.GoHome);
            else if (friend == null) Act("Ami ?", Ui.Card, ActionKind.AskFriend);
            else if (!isFriend) Act("Accepter", Ui.Accent, ActionKind.AcceptFriend);
            else if (friend.IsHomeOpen) Act("Entrer", Ui.Accent, ActionKind.Visit);
        }
    }
}
