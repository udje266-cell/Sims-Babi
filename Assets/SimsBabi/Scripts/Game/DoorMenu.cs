using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Devant une porte de la rue : qui habite là, et ce qu'on peut faire. Un ami fait entrer, un inconnu se demande en ami.
    /// Devant le commerce d'un joueur : son nom, et la gestion si c'est le sien. Devant une entreprise jouée, voir CompanyMenu.
    /// </summary>
    public sealed class DoorMenu
    {
        const float Width = 640f, Row = 104f, Header = 112f, PillWidth = 300f, ShopPillWidth = 400f, PillHeight = 72f, SignHeight = 2.9f, ShopSignHeight = 3.8f;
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

            /// <summary>Un habitant du jeu (voir Citizens), ou null.</summary>
            public Neighbour Person;
        }

        readonly OnlineClient client;
        readonly RectTransform pill, shopPill, panel;
        readonly Text pillText, shopText;
        readonly System.Action<string> openBusiness;
        readonly System.Action<string, Facade> openBuilding;
        readonly Image shopIcon;
        readonly CompanyMenu company;

        /// <summary>On frappe chez un habitant du jeu : sa discussion s'ouvre.</summary>
        public System.Action<Neighbour> OnKnock;

        /// <summary>Les annonces de la commune se redemandent de temps en temps, devant un immeuble seulement.</summary>
        const long MarketRefresh = 30000;
        long marketAt;

        /// <summary>Le commerce ou l'immeuble devant lequel on se tient, ou null.</summary>
        Facade shop;
        readonly List<Resident> residents = new List<Resident>();
        string drawn = "";

        /// <param name="openBusiness">Ouvre son commerce sur le téléphone.</param>
        /// <param name="openBuilding">Ouvre sur le téléphone les annonces d'un immeuble : sa commune, puis sa façade.</param>
        /// <param name="openCompany">Ouvre « Mon entreprise » sur le téléphone.</param>
        public DoorMenu(Transform parent, OnlineClient client, System.Action<string> openBusiness, System.Action<string, Facade> openBuilding, System.Action openCompany)
        {
            this.openBuilding = openBuilding;
            this.client = client;
            this.openBusiness = openBusiness;
            shopPill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(ShopPillWidth, PillHeight), "Commerce");
            shopPill.pivot = new Vector2(0.5f, 0f);
            shopIcon = Ui.Icon(shopPill, new Rect(22f, 16f, 40f, 40f), "travail", Ui.GoldEdge);
            shopText = Ui.Label(shopPill, new Rect(74f, 0f, ShopPillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(shopPill, new Rect(0f, -10f, ShopPillWidth, Ui.Touch), Color.clear), OpenShop);
            shopPill.gameObject.SetActive(false);
            pill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PillWidth, PillHeight), "Porte");
            pill.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "maison", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), Open);
            pill.gameObject.SetActive(false);
            Desk.Pin(pill);
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header + Row), Ui.Window, "Porte ouverte");
            panel.gameObject.SetActive(false);
            company = new CompanyMenu(parent, client, openCompany);
        }

        public void Close()
        {
            panel.gameObject.SetActive(false);
            company.Close();
        }

        void Open()
        {
            panel.gameObject.SetActive(true);
            Draw();
        }

        public void Tick(Camera view, float labelScale)
        {
            residents.Clear();
            shop = null;
            MapPoint door = default;
            if (client.Me != null && !client.World.Law.IsJailed) door = FindResidents();
            company.Tick(shop != null && shop.IsCompany ? shop : null);
            bool isOpen = panel.gameObject.activeSelf;
            if (residents.Count == 0 && isOpen) panel.gameObject.SetActive(false);
            else if (isOpen && drawn != State) Draw();
            bool isShown = residents.Count > 0 && !panel.gameObject.activeSelf;
            if (pill.gameObject.activeSelf != isShown) pill.gameObject.SetActive(isShown);
            // En service, le panneau du bas remplace la pastille.
            bool hasShop = shop != null && !(shop.IsCompany && (company.IsOpen || client.CompanyShift.IsOnShift));
            if (shopPill.gameObject.activeSelf != hasShop) shopPill.gameObject.SetActive(hasShop);
            if (hasShop)
            {
                bool isMine = shop.Id == client.PlayerId;
                shopIcon.sprite = Ui.Sprite("Icones/" + (shop.IsCompany ? CompanyLogo.IconOf(shop.Look) : shop.IsBuilding ? "maison" : "travail"));
                shopText.text = shop.IsCompany ? shop.Name : shop.IsBuilding ? DescribeBuilding(isMine) : isMine ? "Mon commerce" : $"{BusinessKind.Find(shop.BusinessId)?.Trade}, à {Protocol.FirstName(shop.Name)}";
                Follow(shopPill, ShopPillWidth, door, view, labelScale, ShopSignHeight);
            }
            if (!isShown) return;

            pillText.text = residents.Count > 1 ? $"{residents.Count} voisins ici" : NameOf(residents[0]);
            Follow(pill, PillWidth, door, view, labelScale);
        }

        static void Follow(RectTransform sign, float width, MapPoint door, Camera view, float labelScale, float height = SignHeight)
        {
            Vector3 screen = view.WorldToScreenPoint(new Vector3(door.X, height, door.Y));
            float x = Mathf.Clamp(screen.x * labelScale, width / 2f + Ui.Margin, Ui.Width - width / 2f - Ui.Margin);
            float y = Mathf.Clamp(screen.y * labelScale, 340f, Ui.Height - 215f);
            sign.anchoredPosition = new Vector2(x, y);
        }

        void OpenShop()
        {
            if (shop == null) return;
            if (shop.IsCompany) company.Open(shop);
            else if (!shop.IsBuilding)
            {
                if (shop.Id == client.PlayerId) openBusiness(shop.BusinessId);
            }
            else if (shop.Id == client.PlayerId || PhoneScreen.ListingOf(client, BuildingCommune, shop) != null) openBuilding(BuildingCommune, shop);
        }

        string BuildingCommune => Area.ParentId(client.StreetCommuneId);

        /// <summary>« Immeuble de Koffi », et ce qui s'y trouve de libre d'après les annonces.</summary>
        string DescribeBuilding(bool isMine)
        {
            bool isHotel = BuildingKind.Find(shop.BuildingId)?.IsHotel == true, isSite = shop.Stage != BuildStage.Finished;
            if (isMine) return isSite ? "Mon chantier" : isHotel ? "Mon hôtel" : "Mon immeuble";
            string what = isSite ? "Chantier" : isHotel ? "Hôtel" : "Immeuble";
            if (shop.Id == Facade.Someone) return what;
            // Le téléphone ouvert sur une autre commune garde ses annonces.
            if (client.Now >= marketAt && !PhoneScreen.IsOut)
            {
                marketAt = client.Now + MarketRefresh;
                client.Do(ActionKind.AskMarket, BuildingCommune);
            }
            Listing free = PhoneScreen.ListingOf(client, BuildingCommune, shop);
            string offer = free == null ? "" : free.Kind == ListingKind.Sale ? "\nÀ vendre" : isHotel ? "\nChambres libres" : $"\n{free.Free} logement{(free.Free > 1 ? "s" : "")} à louer";
            return $"{what} {PhoneScreen.OfName(shop.Name)}{offer}";
        }

        static string NameOf(Resident resident) => resident.IsSite ? resident.IsMe ? "Ton chantier" : $"Chantier de {resident.Name}" : resident.IsMe ? "Chez toi" : $"Chez {resident.Name}";

        static bool IsHome(Facade house) => !house.IsBusiness && !house.IsBuilding;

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
            foreach (Facade house in client.Facades.Values)
            {
                if (!house.IsBusiness && !house.IsBuilding || StreetMap.Distance(Plots.Of(street)[house.Plot].Door, nearest) > 0.6f) continue;
                shop = house;
                return nearest;
            }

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
                    if (IsHome(house) && house.Id != Facade.Someone) AddAt(Plots.Of(street)[house.Plot].Door, house.Id, house.Name, client.FindFriend(house.Id), house.Id == client.PlayerId, house.Stage != BuildStage.Finished);
                AddCitizens(street.CommuneId, nearest);
                return nearest;
            }
            if (client.World.StreetId == street.CommuneId) Add(client.PlayerId, client.Me.Name, null, true);
            foreach (Facade house in client.Facades.Values)
                if (IsHome(house)) Add(house.Id, house.Name, client.FindFriend(house.Id), false);
            foreach (Friend friend in client.Friends)
                if (friend.HomeId == street.CommuneId) Add(friend.Id, friend.Name, friend, false);
            foreach (RemotePlayer player in client.Players.Values)
                if (!player.IsNpc && player.HomeId == street.CommuneId) Add(player.Id, player.Name, client.FindFriend(player.Id), false);
            AddCitizens(street.CommuneId, nearest);
            return nearest;
        }

        /// <summary>Les habitants du jeu ; un joueur dont la maison est montrée ici prend leur place.</summary>
        void AddCitizens(string streetId, MapPoint door)
        {
            foreach (Facade house in client.Facades.Values)
                if (StreetMap.Distance(Plots.Of(StreetMap.Of(streetId))[house.Plot].Door, door) < 0.6f) return;
            foreach (Dwelling dwelling in Citizens.Of(streetId))
            {
                if (StreetMap.Distance(dwelling.Door, door) > 0.6f) continue;
                foreach (Citizen citizen in dwelling.People)
                    if (residents.Count < MaxRows) residents.Add(new Resident { Id = citizen.Person.Id, Name = citizen.Person.Name, Person = citizen.Person });
            }
        }

        float Hour => client.World.Clock.HourOfDay;
        bool IsLate => Hour < Citizens.OpensAt || Hour >= Citizens.ClosesAt;

        void DrawCitizen(Neighbour person, float y)
        {
            Image row = Ui.Box(panel, new Rect(18f, y, Width - 36f, Row - 10f), Ui.Card);
            Bond bond = client.World.Neighbours.Meeting(person);
            bool isFriend = bond.Level >= BondLevel.Friend && !client.World.Neighbours.IsUpset(bond);
            Ui.Fit(Ui.Label(row.transform, new Rect(22f, 4f, 370f, 48f), person.FullName, Ui.Body));
            Ui.Fit(Ui.Label(row.transform, new Rect(22f, 48f, 380f, 38f), IsLate ? "Dort à cette heure-ci" : isFriend ? "Sa porte t'est ouverte" : bond.HasMet ? $"{bond.LevelLabel}, {person.Trade}" : $"{person.Trade.Substring(0, 1).ToUpperInvariant()}{person.Trade.Substring(1)}", Ui.Small, Ui.Muted));
            if (IsLate) return;
            Ui.Button(row.transform, new Rect(Width - 36f - 196f, 1f, 194f, Ui.Touch), isFriend ? "Entrer" : "Frapper", isFriend ? Ui.Accent : Ui.Card, () =>
            {
                Close();
                if (isFriend) client.Do(ActionKind.VisitCitizen, person.Id);
                else OnKnock?.Invoke(person);
            });
        }

        /// <summary>Devant sa maison si elle est montrée, sinon devant sa parcelle préférée.</summary>
        MapPoint DoorOf(StreetMap street, string id)
        {
            foreach (Facade house in client.Facades.Values)
                if (house.Id == id && IsHome(house)) return Plots.Of(street)[house.Plot].Door;
            return Doors.Of(street, id);
        }

        string State
        {
            get
            {
                string state = "";
                foreach (Resident resident in residents) state += $"{resident.Id} {resident.IsSite} {resident.Friend?.State} {resident.Friend?.IsHomeOpen};";
                state += $"{IsLate} {client.World.Neighbours.Version}";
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
            for (int i = 0; i < residents.Count; i++)
                if (residents[i].Person != null) DrawCitizen(residents[i].Person, Header + i * Row);
                else DrawRow(residents[i], Header + i * Row);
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
            else if (friend == null && client.HasAsked(resident.Id)) Act("Annuler", Ui.Card, ActionKind.CancelRequest);
            else if (friend == null) Act("Ami ?", Ui.Card, ActionKind.AskFriend);
            else if (!isFriend) Act("Accepter", Ui.Accent, ActionKind.AcceptFriend);
            else if (friend.IsHomeOpen) Act("Entrer", Ui.Accent, ActionKind.Visit);
        }
    }
}
