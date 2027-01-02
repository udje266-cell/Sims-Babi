using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Connexion au serveur, sans dépendance à Unity. Se reconnecte seule et renvoie les actions non confirmées.
    /// Le réseau tourne en arrière-plan ; Poll() applique les messages reçus sur le fil du jeu.
    /// </summary>
    public sealed class OnlineClient : IDisposable
    {
        const int FirstRetryMilliseconds = 500, MaxRetryMilliseconds = 8000, ConnectMilliseconds = 8000;

        readonly Uri address;
        readonly string personaId;
        readonly CancellationTokenSource stopping = new CancellationTokenSource();
        readonly ConcurrentQueue<byte[]> received = new ConcurrentQueue<byte[]>();
        readonly Stopwatch watch = Stopwatch.StartNew();
        readonly List<ClientAction> unconfirmed = new List<ClientAction>();
        readonly Dictionary<string, RemotePlayer> players = new Dictionary<string, RemotePlayer>();
        readonly Dictionary<int, Facade> facades = new Dictionary<int, Facade>();
        readonly Dictionary<string, RemoteCar> cars = new Dictionary<string, RemoteCar>();
        readonly List<MapPoint> walkers = new List<MapPoint>();
        readonly List<PrivateMessage> talk = new List<PrivateMessage>(), callLines = new List<PrivateMessage>();

        /// <summary>Dans un navigateur : ouvre une liaison vers cette adresse. Null partout ailleurs.</summary>
        public static Func<string, IWire> NewWire;

        IWire wire;
        bool isGreeted;
        int wireRetry = FirstRetryMilliseconds;
        long nextWire, heardAt;

        volatile Outbox outbox;
        volatile bool lost;
        long clockOffset;
        long bestRoundTrip = long.MaxValue;
        long nextPing;
        int lastAction;
        bool isNumbered, wasInStreet;

        /// <summary>File d'envoi d'une connexion. WebSocket n'accepte qu'un envoi à la fois.</summary>
        sealed class Outbox
        {
            readonly ConcurrentQueue<byte[]> packets = new ConcurrentQueue<byte[]>();
            readonly SemaphoreSlim waiting = new SemaphoreSlim(0);
            public readonly CancellationTokenSource Closing;

            public Outbox(CancellationTokenSource closing) => Closing = closing;

            public void Add(byte[] packet)
            {
                packets.Enqueue(packet);
                waiting.Release();
            }

            public async Task<byte[]> TakeAsync()
            {
                await waiting.WaitAsync(Closing.Token);
                packets.TryDequeue(out byte[] packet);
                return packet;
            }
        }

        /// <summary>Secret du compte, reçu à la première connexion et à conserver sur l'appareil.</summary>
        public string Token { get; private set; }

        /// <summary>Vrai si le compte peut être retrouvé depuis un autre téléphone.</summary>
        public bool IsLinked { get; set; }
        public string PlayerId { get; private set; }
        public string PlayerName { get; private set; }
        public PlayerLook Look { get; private set; }

        /// <summary>Augmente quand la tenue a pu changer.</summary>
        public int LookVersion { get; private set; }

        /// <summary>Nom de la rue où l'on est ; vide à la maison.</summary>
        public string InstanceName { get; private set; } = "";
        public string StreetCommuneId { get; private set; } = "";

        /// <summary>La tranche, dans une cité ou un quartier.</summary>
        public int StreetBlock { get; private set; } = 1;
        public bool IsInStreet => InstanceName.Length > 0;

        /// <summary>Ami chez qui l'on est en visite, sa maison (à lire seulement) et son apparence ; vide et null sinon.</summary>
        public string HostId { get; private set; } = "";
        public World HostHome { get; private set; }
        public PlayerLook HostLook { get; private set; }
        public bool IsVisiting => HostHome != null;
        public bool IsConnected { get; private set; }

        /// <summary>Refus définitif (version trop ancienne, compte inconnu) : inutile de réessayer.</summary>
        public string Refusal { get; private set; }

        /// <summary>Vrai si créer ou retrouver un compte permet de sortir de ce refus.</summary>
        public bool CanRestart { get; private set; }

        /// <summary>Le joueur a demandé à supprimer son compte ; puis c'est fait, et le secret gardé ici n'ouvre plus rien.</summary>
        public bool IsErasing { get; private set; }
        public bool IsErased => IsErasing && CanRestart;

        public void Erase()
        {
            IsErasing = true;
            Do(ActionKind.EraseAccount, Protocol.EraseWord);
        }

        /// <summary>Vrai tant que le serveur n'a pas répondu à toutes les actions.</summary>
        public bool IsWaiting => unconfirmed.Count > 0;

        /// <summary>
        /// Copie de la vie du joueur, à lire seulement : tout changement passe par Do().
        /// Nulle avant la première réponse du serveur, puis toujours le même objet.
        /// </summary>
        public World World { get; private set; }
        public IReadOnlyDictionary<string, RemotePlayer> Players => players;

        /// <summary>Maisons des voisins, par parcelle (Plots.Of), et un nombre qui augmente quand l'une change.</summary>
        public IReadOnlyDictionary<int, Facade> Facades => facades;
        public int FacadesVersion { get; private set; }

        /// <summary>Ce qui se vend dans les quartiers et les cités de la dernière commune demandée (ActionKind.AskLots), et un nombre qui augmente quand la réponse arrive.</summary>
        public IReadOnlyList<AreaSales> Sales { get; private set; } = Array.Empty<AreaSales>();
        public int SalesVersion { get; private set; }

        /// <summary>Null tant que le serveur n'a pas répondu pour ce quartier.</summary>
        public AreaSales SalesOf(string areaId)
        {
            foreach (AreaSales sale in Sales)
                if (sale.AreaId == areaId) return sale;
            return null;
        }

        /// <summary>Voitures de la rue, par propriétaire.</summary>
        public IReadOnlyDictionary<string, RemoteCar> Cars => cars;

        /// <summary>La voiture où le joueur est assis, ou null ; et s'il la conduit.</summary>
        public RemoteCar MyCar => Me != null && Me.IsInCar && cars.TryGetValue(Me.CarId, out RemoteCar car) ? car : null;
        public bool IsDriving => MyCar != null && Me.CarSeat == 0;

        /// <summary>Course en cours, comme client ou chauffeur, et course proposée ; null sinon.</summary>
        public RemoteTrip Trip { get; private set; }
        public RemoteOffer Offer { get; private set; }

        /// <summary>Chauffeur UriGo en ligne.</summary>
        public bool IsWorking { get; private set; }

        /// <summary>Augmente quand l'un des trois change.</summary>
        public int TripVersion { get; private set; }

        /// <summary>Sa tontine entre amis, ou null ; et celle où un ami l'invite : son nom, ou vide, et la cotisation.</summary>
        public Circle Circle { get; private set; }
        public string CircleHost { get; private set; } = "";
        public int CircleOffer { get; private set; }
        public int CircleVersion { get; private set; }

        /// <summary>L'autre joueur avec qui l'on habite : son identifiant, ou vide ; chez soi ou chez lui ; la part du loyer et les mois impayés.</summary>
        public string FlatmateId { get; private set; } = "";
        public string FlatmateName { get; private set; } = "";
        public bool IsFlatHost { get; private set; }
        public int FlatShare { get; private set; }
        public int FlatMissed { get; private set; }

        /// <summary>Celui qui propose d'habiter ensemble, ou vide, et la part demandée.</summary>
        public string FlatAsker { get; private set; } = "";
        public int FlatOffer { get; private set; }
        public int FlatVersion { get; private set; }

        /// <summary>Mini-jeu en cours : la recette ou le poisson, et l'heure du départ ou de la touche.</summary>
        public PastimeKind Pastime { get; private set; }
        public string PastimeId { get; private set; } = "";
        public long PastimeAt { get; private set; }
        public int PastimeVersion { get; private set; }

        /// <summary>Son guichet La Vague est ouvert ; le client devant lui, ou null ; et l'heure où ce client s'en ira.</summary>
        public bool IsDeskOpen { get; private set; }
        public DeskCustomer Customer { get; private set; }
        public long CustomerLeavesAt { get; private set; }
        public int DeskVersion { get; private set; }

        /// <summary>Amis et demandes reçues.</summary>
        public IReadOnlyList<Friend> Friends { get; private set; } = Array.Empty<Friend>();
        public IReadOnlyList<Friend> BlockedPlayers { get; private set; } = Array.Empty<Friend>();

        /// <summary>Derniers joueurs croisés, du plus récent au plus ancien : on peut porter plainte contre eux.</summary>
        public IReadOnlyList<RemotePlayer> Met => met;
        readonly List<RemotePlayer> met = new List<RemotePlayer>();
        const int MaxMet = 8;

        /// <summary>Augmente quand l'une de ces deux listes change.</summary>
        public int FriendsVersion { get; private set; }

        /// <summary>Son code public, à donner à un ami, et si l'on peut être trouvé par son nom.</summary>
        public string MyCode { get; private set; } = "";
        public bool IsFindable { get; private set; }

        /// <summary>Ses réglages de confidentialité, dans l'ordre de PrivacySetting.</summary>
        public Audience[] Privacy { get; private set; } = { Audience.Nobody, Audience.Known, Audience.Everyone, Audience.Known };

        /// <summary>Histoire de son personnage, telle que le serveur la garde.</summary>
        public string MyStory { get; private set; } = "";

        /// <summary>Demandes d'amitié reçues, envoyées, et celles que d'autres ont acceptées. Changent FriendsVersion.</summary>
        public IReadOnlyList<PlayerNote> Received { get; private set; } = Array.Empty<PlayerNote>();
        public IReadOnlyList<PlayerNote> Sent { get; private set; } = Array.Empty<PlayerNote>();
        public IReadOnlyList<PlayerNote> Accepted { get; private set; } = Array.Empty<PlayerNote>();

        /// <summary>Amis qui attendent ce joueur maintenant, et rendez-vous à venir, du plus proche au plus lointain. Changent OutingsVersion.</summary>
        public IReadOnlyList<Invite> Invites { get; private set; } = Array.Empty<Invite>();
        public IReadOnlyList<Meetup> Meetups { get; private set; } = Array.Empty<Meetup>();
        public int OutingsVersion { get; private set; }

        /// <summary>Factures en attente, reçues et envoyées, puis contrats proposés ou en cours. Changent PapersVersion.</summary>
        public IReadOnlyList<Bill> Bills { get; private set; } = Array.Empty<Bill>();
        public IReadOnlyList<Deal> Deals { get; private set; } = Array.Empty<Deal>();
        public int PapersVersion { get; private set; }

        public bool HasAsked(string id)
        {
            foreach (PlayerNote note in Sent)
                if (note.Id == id) return true;
            return false;
        }

        static List<PlayerNote> ReadNotes(PacketReader packet)
        {
            var notes = new List<PlayerNote>();
            for (int count = packet.Int(); count > 0; count--)
                notes.Add(new PlayerNote { Id = packet.Text(), Name = packet.Text(), Code = packet.Text(), Look = packet.Look(), Days = packet.Byte(), Flag = packet.Byte() == 1 });
            return notes;
        }

        /// <summary>Dernière fiche reçue ; change FoundVersion.</summary>
        public PlayerCard Profile { get; private set; } = new PlayerCard();

        /// <summary>Réponse à la dernière recherche de joueurs.</summary>
        public IReadOnlyList<FoundPlayer> Found { get; private set; } = Array.Empty<FoundPlayer>();
        public SearchState FoundState { get; private set; }

        /// <summary>Change avec Found, MyCode et IsFindable.</summary>
        public int FoundVersion { get; private set; }

        /// <summary>Le joueur lui-même, tel que les autres le voient dans la rue ; null à la maison.</summary>
        public RemotePlayer Me => PlayerId != null && players.TryGetValue(PlayerId, out RemotePlayer me) ? me : null;

        /// <summary>Vrai quand un policier a vu le joueur et le poursuit.</summary>
        public bool IsChased { get; private set; }

        /// <summary>Conversation privée ouverte, et ses messages, du plus ancien au plus récent.</summary>
        public string TalkId { get; private set; } = "";
        public IReadOnlyList<PrivateMessage> Talk => talk;

        /// <summary>Augmente quand la conversation ouverte change.</summary>
        public int TalkVersion { get; private set; }

        /// <summary>Appel en cours : l'ami, l'heure du décroché et ce qui s'est dit.</summary>
        public CallState Call { get; private set; }
        public string CallId { get; private set; } = "";
        public string CallName { get; private set; } = "";
        public long CallStartedAt { get; private set; }
        public IReadOnlyList<PrivateMessage> CallLines => callLines;
        public int CallVersion { get; private set; }

        /// <summary>Prix et stock d'un article, tels que le serveur les donne dans le magasin.</summary>
        public sealed class Shelf
        {
            public int Price, Stock;
        }

        static readonly Shelf Empty = new Shelf();
        readonly Dictionary<string, Shelf> shelves = new Dictionary<string, Shelf>();
        public Shelf ShelfOf(Good good) => shelves.TryGetValue(good.Id, out Shelf shelf) ? shelf : Empty;
        public int ShelvesVersion { get; private set; }

        /// <summary>Vrai tant que le serveur n'a pas confirmé une action de ce genre.</summary>
        public bool IsWaitingFor(ActionKind kind) => unconfirmed.Exists(action => action.Kind == kind);

        /// <summary>Compte Vivox du jeu, le salon où l'on peut parler, et jusqu'où la voix y porte (0 pendant un appel). Sans salon, on ne fait qu'écrire.</summary>
        public string VoiceServer { get; private set; } = "";
        public string VoiceDomain { get; private set; } = "";
        public string VoiceIssuer { get; private set; } = "";
        public string VoiceRoom { get; private set; } = "";
        public int VoiceMeters { get; private set; }

        /// <summary>Laissez-passer reçu : son ticket, puis le texte, vide en cas de refus.</summary>
        public event Action<int, string> VoicePassReceived;

        /// <summary>Messages privés pas encore lus, tous amis confondus.</summary>
        public int Unread
        {
            get
            {
                int count = 0;
                foreach (Friend friend in Friends) count += friend.Unread;
                return count;
            }
        }

        Dictionary<string, FriendDetail> friendDetails = new Dictionary<string, FriendDetail>();

        /// <summary>Augmente quand le serveur répond à SeeFriends.</summary>
        public int DetailsVersion { get; private set; }

        /// <summary>Visage et lieu d'un ami ; null tant que le serveur n'a pas répondu.</summary>
        public FriendDetail DetailOf(string id) => friendDetails.TryGetValue(id, out FriendDetail detail) ? detail : null;

        public Friend FindFriend(string id)
        {
            foreach (Friend friend in Friends)
                if (friend.Id == id) return friend;
            return null;
        }

        /// <summary>Ouvre une conversation ; vide pour la refermer.</summary>
        public void OpenTalk(string friendId)
        {
            TalkId = friendId;
            talk.Clear();
            TalkVersion++;
            if (friendId.Length > 0) Do(ActionKind.OpenTalk, friendId);
        }

        public event Action<string> TokenReceived;
        public event Action<RemotePlayer, string> ChatReceived;
        public event Action<string> NoticeReceived;

        /// <summary>Un joueur de la rue fait un geste vers un autre : le premier, le geste, puis le second, vide si le geste est pour tous.</summary>
        public event Action<string, Gesture, string> GestureReceived;

        /// <summary>Action écrite d'un joueur proche, dans la rue ou à la maison : son identifiant, son nom, puis la suite.</summary>
        public event Action<string, string, string> ActReceived;

        /// <summary>Quelqu'un montre un papier.</summary>
        public event Action<Paper> PaperShown;

        /// <summary>Ses histoires avec d'autres joueurs ; vide pour un joueur qui n'est pas adulte.</summary>
        public IReadOnlyList<RomanceView> Romances { get; private set; } = Array.Empty<RomanceView>();
        public int RomancesVersion { get; private set; }

        /// <summary>La question d'amour qui attend sa réponse, ou null.</summary>
        public CourtAsked Courted { get; private set; }

        public void AnswerCourt(int answer)
        {
            if (Courted == null) return;
            Do(ActionKind.AnswerCourt, Courted.FromId, (int)Courted.Kind * 4 + answer);
            Courted = null;
        }

        /// <summary>L'histoire avec ce joueur ; vide si rien n'est commencé.</summary>
        public RomanceView RomanceWith(string id)
        {
            foreach (RomanceView romance in Romances)
                if (romance.OtherId == id) return romance;
            return new RomanceView { OtherId = id };
        }

        /// <summary>Vrai si le jeu propose de se rapprocher de ce joueur : un ami, entre adultes.</summary>
        public bool MayCourt(string id) => World != null && World.Love.IsOpen && FindFriend(id) is Friend friend && friend.State != FriendState.AskedMe && friend.State != FriendState.Blocked;

        /// <summary>Quelqu'un en service demande un papier, ou propose un soin payant.</summary>
        public event Action<Asked> AskedReceived;

        /// <summary>La ville où l'on joue. Un compte à l'âge non vérifié n'écrit que des textes tout faits (SetTexts), et ne parle pas.</summary>
        public Town Town { get; private set; }
        public bool MayWrite { get; private set; } = true;
        public bool MaySpeak { get; private set; } = true;

        /// <summary>Le compte vient de changer de ville : ce client est fini, il en faut un autre à l'adresse de celle-ci.</summary>
        public Town? MovedTo { get; private set; }

        /// <summary>Son service, et son propre appel à l'aide. Jamais null.</summary>
        public DutyState MyDuty { get; private set; } = new DutyState();

        /// <summary>Mon poste, quand je travaille sur place.</summary>
        public ShiftState MyShift { get; private set; } = new ShiftState();

        /// <summary>Dernier état reçu d'une mairie, ou null ; il change à chaque numéro. Puis les travaux visibles dans cette rue (CivicWork.Bit).</summary>
        public CivicView Civic { get; private set; }
        public int CivicVersion { get; private set; }

        /// <summary>Sa commune dans UriMairie, ou null avant la première réponse ; puis les annonces de sa mairie, la plus récente à la fin. TownHallVersion change à chaque envoi.</summary>
        public TownView TownHall { get; private set; }
        public IReadOnlyList<TownNote> TownNotes { get; private set; } = new List<TownNote>();
        public int TownHallVersion { get; private set; }

        /// <summary>Annonces pas encore lues.</summary>
        public int UnreadTownNotes
        {
            get
            {
                int count = 0;
                foreach (TownNote note in TownNotes)
                    if (!note.IsRead) count++;
                return count;
            }
        }

        /// <summary>UriStar : la une et le classement, puis la dernière fiche demandée ; null avant la première réponse. StarsVersion change à chaque envoi.</summary>
        public StarsView Stars { get; private set; }
        public StarCard Star { get; private set; }
        public int StarsVersion { get; private set; }

        /// <summary>Sa prestation en cours ou son résultat, ou null. ShowVersion change à chaque moment.</summary>
        public ShowState Show { get; private set; }
        public int ShowVersion { get; private set; }
        public void CloseShow() => Show = null;
        public byte StreetWorks { get; private set; }

        /// <summary>Distributeurs hors service dans la rue où l'on est, et son propre braquage.</summary>
        public AtmState StreetAtms { get; private set; } = new AtmState();

        /// <summary>Mon groupe (Id vide sans groupe), les invitations reçues et le coup en cours ; GangVersion change à chaque fois.</summary>
        public Gang MyGang { get; private set; } = new Gang();
        public IReadOnlyList<GangInvite> GangInvites { get; private set; } = new List<GangInvite>();
        public HeistView MyHeist { get; private set; } = new HeistView();
        public IReadOnlyList<InquiryView> Inquiries { get; private set; } = new List<InquiryView>();
        public int GangVersion { get; private set; }

        /// <summary>Les événements de la ville ; FestivalVersion change à chaque envoi.</summary>
        public IReadOnlyList<Festival> Festivals { get; private set; } = new List<Festival>();
        public int FestivalVersion { get; private set; }
        public HelpStatus MyHelp { get; private set; } = new HelpStatus();

        /// <summary>Mon entreprise (Id vide si je n'en ai pas), les propositions reçues, puis mon service ; CompanyVersion change à chaque fois.</summary>
        public Company MyCompany { get; private set; } = new Company();
        public List<CompanyOffer> CompanyOffers { get; private set; } = new List<CompanyOffer>();
        public CompanyOrder CompanyShift { get; private set; } = new CompanyOrder();
        public int CompanyVersion { get; private set; }

        /// <summary>Mes biens et mon bail, puis les dernières annonces reçues et leur commune ; RealtyVersion change à chaque fois.</summary>
        public PropertyBook MyProperties { get; private set; } = new PropertyBook();
        public List<Listing> Market { get; private set; } = new List<Listing>();
        public string MarketCommuneId { get; private set; } = "";
        public int RealtyVersion { get; private set; }

        /// <summary>Un geste tendre dans la maison où l'on se trouve, entre son habitant et ce voisin.</summary>
        public event Action<Neighbour, Gesture> TenderShown;

        /// <summary>Le serveur attend encore la date de naissance.</summary>
        public bool AsksBirth { get; private set; }

        /// <summary>Une voiture klaxonne.</summary>
        public event Action<RemoteCar> HonkReceived;

        /// <summary>Paroles entendues dans une maison : le prénom, puis le texte.</summary>
        public event Action<string, string> HomeChatReceived;

        readonly List<TownLine> townLines = new List<TownLine>();

        /// <summary>La discussion générale, de la plus ancienne phrase à la plus récente ; change TownTalkVersion.</summary>
        public IReadOnlyList<TownLine> TownLines => townLines;
        public int TownTalkVersion { get; private set; }

        /// <summary>Joueurs en ligne, d'après le dernier envoi de la discussion générale.</summary>
        public int OnlineCount { get; private set; }

        /// <summary>L'heure de la dernière phrase déjà lue : la pastille ne compte que les suivantes.</summary>
        public long TownReadAt { get; set; }

        public int UnreadTownLines
        {
            get
            {
                int count = 0;
                foreach (TownLine line in townLines)
                    if (line.At > TownReadAt && line.Id != PlayerId) count++;
                return count;
            }
        }

        public OnlineClient(string address, string token, string playerName, PlayerLook look, string personaId = "")
        {
            this.address = new Uri(address);
            this.personaId = personaId;
            Look = look;
            Token = token ?? "";
            PlayerName = playerName;
            if (NewWire == null) Task.Run(RunAsync);
        }

        /// <summary>Heure du serveur, en millisecondes.</summary>
        public long Now => (long)Exact;

        /// <summary>La même, sans l'arrondi : à 60 km/h, une milliseconde vaut deux centimètres.</summary>
        public double Exact => frameAt >= 0.0 ? frameAt : Real;
        double Real => watch.Elapsed.TotalMilliseconds + clockOffset;
        double frameAt = -1.0;

        /// <summary>
        /// À appeler au début de chaque image. L'heure ne bouge plus jusqu'à la suivante : une voiture avancée puis dessinée quelques millisecondes
        /// plus tard tremblait à chaque image. Elle suit le rythme de l'écran et rattrape en douceur la mesure du serveur.
        /// </summary>
        /// <param name="seconds">Durée de l'image précédente.</param>
        public void BeginFrame(float seconds)
        {
            double real = Real, next = frameAt + seconds * 1000.0;
            frameAt = frameAt < 0.0 || Math.Abs(real - next) > 150.0 ? real : next + (real - next) * 0.08;
        }

        const long StrollMilliseconds = 250, TurnMilliseconds = 100;
        const float StrollTurn = 6f;
        long strolledAt;
        float strollHeading;
        byte strollPace;

        /// <summary>
        /// Le joystick, à chaque image. Mon personnage part tout de suite ; le serveur refait le même calcul, le montre aux autres,
        /// et ne me corrige que s'il n'est pas d'accord.
        /// </summary>
        /// <param name="pace">0 arrêté, 1 marche, 2 course.</param>
        public void Stroll(float heading, byte pace)
        {
            RemotePlayer me = Me;
            if (me == null || !IsInStreet || me.IsInCar)
            {
                strollPace = 0;
                return;
            }
            if (pace == 0 && strollPace == 0) return;
            long now = Now, since = now - strolledAt;
            bool isTurning = Math.Abs(Drive.Between(strollHeading, heading)) > StrollTurn;
            if (pace == strollPace && since < (isTurning ? TurnMilliseconds : StrollMilliseconds)) return;
            strolledAt = now;
            strollHeading = heading;
            strollPace = pace;
            me.Walk.At(now, out MapPoint here, out _);
            Send(new PacketWriter(ClientMessage.Stroll).Add(here.X).Add(here.Y).Add((short)heading).Add(pace));
            // Assis ou occupé, il se lève d'abord : c'est le serveur qui le dit.
            if (me.Seat != RemotePlayer.NoSeat || me.Doing != 0 || me.Body != BodyState.Standing) return;
            StreetMap street = StreetMap.Of(StreetCommuneId);
            bool canRun = World.Player.Needs[NeedType.Energy] > Walk.TiredEnergy;
            float speed = (pace == 2 || IsChased) && canRun ? Walk.RunSpeed : Walk.MetersPerSecond, meters = speed * Walk.StrollSeconds;
            if (pace == 0)
            {
                me.Walk = Walk.Standing(here, now);
                return;
            }
            MapPoint ahead = CarState.Direction((short)heading);
            if (Abidjan.City.FindPlace(StreetCommuneId) != null && Roads.Of(StreetCommuneId).StrollOut(here, new MapPoint(here.X + ahead.X * meters, here.Y + ahead.Y * meters)) != null) return;
            var parked = new List<ParkedCar>();
            foreach (RemoteCar car in cars.Values)
            {
                CarState state = car.At(now);
                if (!car.Id.StartsWith(RemotePlayer.NpcPrefix, StringComparison.Ordinal) && Math.Abs(state.Speed) < 0.5f)
                    parked.Add(new ParkedCar { Place = state.Place, Heading = state.Heading, Width = car.Model.HalfWidth * 2f, Length = car.Model.HalfLength * 2f });
            }
            MapPoint? end = street.Stroll(here, (short)heading, meters, parked);
            me.Walk = end == null ? Walk.Standing(here, now) : new Walk(new[] { here, end.Value }, now, speed);
        }

        public void MoveTo(MapPoint point) => Send(new PacketWriter(ClientMessage.Move).Add(point.X).Add(point.Y));

        /// <summary>Vrai si quelqu'un est juste devant la voiture que l'on conduit, ou si la rue suivante s'ouvre.</summary>
        public bool IsHeldUp { get; private set; }

        /// <summary>
        /// Mètres libres devant la voiture que l'on conduit. Les voitures du jeu ne se traversent pas ; celles des joueurs, si.
        /// </summary>
        /// <param name="isAuto">La conduite automatique s'arrête aussi aux feux, et derrière tout le monde.</param>
        public float RoomAhead(bool isAuto)
        {
            CarState state = MyCar.At(Now);
            float room = isAuto ? Crossing.RoomBefore(StreetCommuneId, state, MyCar.Model, Now) : float.PositiveInfinity;
            foreach (RemoteCar car in cars.Values)
                if (car != MyCar && (isAuto || car.Id.StartsWith(RemotePlayer.NpcPrefix, StringComparison.Ordinal)))
                    room = Math.Min(room, Math.Min(Drive.RoomBehind(state, MyCar.Model, car.At(Now), car.Model), Drive.RoomFacing(state, MyCar.Model, car.At(Now), car.Model)));
            return room;
        }

        /// <summary>Conduit pendant une image. Renvoie la vitesse d'un choc, ou 0.</summary>
        /// <param name="canRun">Faux en panne ou sans essence.</param>
        public float DriveCar(CarInput input, bool canRun)
        {
            if (!IsDriving) return 0f;
            walkers.Clear();
            foreach (RemotePlayer player in players.Values)
            {
                if (player.IsInCar) continue;
                player.Walk.At(Now, out MapPoint place, out _);
                walkers.Add(place);
            }
            CarState state = MyCar.At(Now);
            IsHeldUp = Drive.IsBlockedBy(state, MyCar.Model, walkers);
            driven = MyCar;
            PacketWriter packet = MyCar.Tick(Now, input, canRun, StreetCommuneId, walkers, out float shock);
            if (packet != null) Send(packet);
            return shock;
        }

        /// <summary>La voiture que l'on conduisait à l'instant : elle passe d'une rue à l'autre sans s'arrêter.</summary>
        RemoteCar driven;

        /// <summary>Une seule voiture suit le doigt : celle dont le joueur tient le volant.</summary>
        void SyncDriver()
        {
            foreach (RemoteCar car in cars.Values) car.SetDriver(IsDriving && car == MyCar);
        }

        public void Do(ActionKind kind, string text = "", int value = 0)
        {
            var action = new ClientAction { Number = ++lastAction, Kind = kind, Text = text, Value = value };
            unconfirmed.Add(action);
            if (IsConnected) Send(action);
        }

        static List<T> ListOf<T>(PacketReader packet, Func<PacketReader, T> read)
        {
            var list = new List<T>();
            for (int left = packet.Byte(); left > 0; left--) list.Add(read(packet));
            return list;
        }

        void Send(ClientAction action) =>
            Send(new PacketWriter(ClientMessage.Action).Add(action.Number).Add((short)action.Kind).Add(action.Text).Add(action.Value));

        void Send(PacketWriter packet)
        {
            if (wire == null) outbox?.Add(packet.ToArray());
            else if (isGreeted) wire.Send(packet.ToArray());
        }

        byte[] Greeting => new PacketWriter(ClientMessage.Hello).Add(Protocol.Version).Add(Token).Add(PlayerName).Add(Look).Add(personaId).Add(Protocol.Edition).ToArray();

        /// <summary>La même suite que RunAsync, une étape par image : ouvrir, saluer, écouter, réessayer.</summary>
        void PollWire()
        {
            long now = watch.ElapsedMilliseconds;
            if (wire == null)
            {
                if (now < nextWire || stopping.IsCancellationRequested) return;
                wire = NewWire(address.ToString());
                isGreeted = false;
                heardAt = now;
            }
            if (!isGreeted && wire.IsOpen)
            {
                wire.Send(Greeting);
                isGreeted = true;
                heardAt = now;
            }
            for (byte[] packet = wire.Take(); packet != null; packet = wire.Take())
            {
                received.Enqueue(packet);
                heardAt = now;
                wireRetry = FirstRetryMilliseconds;
            }
            if (!wire.IsClosed && now - heardAt < (isGreeted ? Protocol.SilenceMilliseconds : ConnectMilliseconds)) return;
            CloseWire();
            lost = true;
            nextWire = now + wireRetry + new Random().Next(wireRetry / 2);
            wireRetry = Math.Min(wireRetry * 2, MaxRetryMilliseconds);
        }

        void CloseWire()
        {
            wire?.Dispose();
            wire = null;
        }

        /// <summary>À appeler à chaque image, depuis le fil du jeu.</summary>
        public void Poll()
        {
            if (NewWire != null) PollWire();
            while (received.TryDequeue(out byte[] packet)) Apply(new PacketReader(packet, packet.Length));
            if (lost)
            {
                lost = false;
                IsConnected = false;
            }
            if (IsConnected && watch.ElapsedMilliseconds >= nextPing)
            {
                nextPing = watch.ElapsedMilliseconds + Protocol.PingMilliseconds;
                Send(new PacketWriter(ClientMessage.Ping).Add(watch.ElapsedMilliseconds));
            }
        }

        void Apply(PacketReader packet)
        {
            switch ((ServerMessage)packet.Byte())
            {
                case ServerMessage.Welcome:
                    PlayerId = packet.Text();
                    PlayerName = packet.Text();
                    string token = packet.Text();
                    Look = packet.Look();
                    SetClock(packet.Long() - watch.ElapsedMilliseconds, long.MaxValue - 1);
                    int confirmed = packet.Int();
                    IsLinked = packet.Byte() == 1;
                    wasInStreet = IsInStreet;
                    // Une coupure met fin à l'appel, côté serveur aussi.
                    Call = CallState.None;
                    CallVersion++;
                    VoiceRoom = "";
                    IsConnected = true;
                    nextPing = 0;
                    if (token.Length > 0)
                    {
                        Token = token;
                        TokenReceived?.Invoke(token);
                    }
                    if (!isNumbered)
                    {
                        // Premier accueil depuis le lancement : on reprend la numérotation du compte.
                        isNumbered = true;
                        lastAction = confirmed;
                        foreach (ClientAction action in unconfirmed) action.Number = ++lastAction;
                    }
                    unconfirmed.RemoveAll(action => action.Number <= confirmed);
                    foreach (ClientAction action in unconfirmed) Send(action);
                    // À chaque connexion : le serveur a pu redémarrer entre-temps.
                    Do(ActionKind.AskTownTalk);
                    break;
                case ServerMessage.Refused:
                    Refusal = packet.Text();
                    CanRestart = packet.Byte() == 1;
                    stopping.Cancel();
                    break;
                case ServerMessage.Pong:
                    long sent = packet.Long(), serverTime = packet.Long(), roundTrip = watch.ElapsedMilliseconds - sent;
                    // La mesure la plus rapide est la plus juste.
                    if (roundTrip <= bestRoundTrip) SetClock(serverTime + roundTrip / 2 - watch.ElapsedMilliseconds, roundTrip);
                    break;
                case ServerMessage.PlayerHere:
                    RemotePlayer player = packet.Player();
                    players[player.Id] = player;
                    if (player.Id == PlayerId) SyncDriver();
                    if (player.Id == PlayerId || player.IsNpc) break;
                    met.RemoveAll(other => other.Id == player.Id);
                    met.Insert(0, player);
                    if (met.Count > MaxMet) met.RemoveAt(MaxMet);
                    break;
                case ServerMessage.PlayerGone:
                    players.Remove(packet.Text());
                    break;
                case ServerMessage.Pastime:
                    Pastime = (PastimeKind)packet.Byte();
                    PastimeId = packet.Text();
                    PastimeAt = packet.Long();
                    PastimeVersion++;
                    break;
                case ServerMessage.Desk:
                    IsDeskOpen = packet.Byte() == 1;
                    CustomerLeavesAt = packet.Long();
                    Customer = packet.Customer();
                    DeskVersion++;
                    break;
                case ServerMessage.Circle:
                    CircleHost = packet.Text();
                    CircleOffer = packet.Int();
                    Circle = packet.Circle();
                    CircleVersion++;
                    break;
                case ServerMessage.Flat:
                    FlatAsker = packet.Text();
                    FlatOffer = packet.Int();
                    FlatmateId = packet.Text();
                    bool isShared = FlatmateId.Length > 0;
                    FlatmateName = isShared ? packet.Text() : "";
                    IsFlatHost = isShared && packet.Byte() == 1;
                    FlatShare = isShared ? packet.Int() : 0;
                    FlatMissed = isShared ? packet.Byte() : 0;
                    FlatVersion++;
                    break;
                case ServerMessage.Facade:
                    Facade facade = packet.Facade();
                    if (facade.Id.Length > 0) facades[facade.Plot] = facade;
                    else facades.Remove(facade.Plot);
                    FacadesVersion++;
                    break;
                case ServerMessage.Lots:
                    packet.Text();
                    Sales = packet.Sales(Abidjan.City);
                    SalesVersion++;
                    break;
                case ServerMessage.CarHere:
                    string owner = packet.Text();
                    bool isKnown = cars.TryGetValue(owner, out RemoteCar shown);
                    if (!isKnown) cars.Add(owner, shown = new RemoteCar { Id = owner });
                    shown.OwnerName = packet.Text();
                    shown.Model = CarModel.Find(packet.Text()) ?? CarModel.All[0];
                    shown.Color = packet.Byte();
                    int doors = packet.Byte();
                    shown.IsLent = (doors & 1) != 0;
                    shown.IsTrunkOpen = (doors & 2) != 0;
                    int step = packet.Int();
                    // Une couleur ou un prêt changés en route ne doivent pas arrêter celui qui conduit.
                    shown.Show(step, packet.Long(), packet.Car(), StreetMap.Of(StreetCommuneId), !isKnown || step == 0, Now);
                    if (!isKnown && step > 0 && driven != null && driven != shown && driven.Id == owner && driven.Model == shown.Model && IsDriving && shown == MyCar) shown.Follow(driven, step, StreetMap.Of(StreetCommuneId));
                    SyncDriver();
                    break;
                case ServerMessage.CarGone:
                    cars.Remove(packet.Text());
                    break;
                case ServerMessage.CarMoves:
                    if (cars.TryGetValue(packet.Text(), out RemoteCar rolling))
                        rolling.Show(packet.Int(), packet.Long(), packet.Car(), StreetMap.Of(StreetCommuneId), false, Now);
                    break;
                case ServerMessage.Trip:
                    IsWorking = packet.Byte() == 1;
                    Trip = packet.Trip();
                    TripVersion++;
                    break;
                case ServerMessage.Offer:
                    Offer = packet.Offer();
                    TripVersion++;
                    break;
                case ServerMessage.Honk:
                    if (cars.TryGetValue(packet.Text(), out RemoteCar honking)) HonkReceived?.Invoke(honking);
                    break;
                case ServerMessage.PlayerWalks:
                    string walker = packet.Text();
                    Walk walk = packet.Walk();
                    if (players.TryGetValue(walker, out RemotePlayer moving)) moving.Walk = walk;
                    break;
                case ServerMessage.Chat:
                    string speaker = packet.Text(), message = packet.Text();
                    if (players.TryGetValue(speaker, out RemotePlayer author)) ChatReceived?.Invoke(author, message);
                    break;
                case ServerMessage.HomeChat:
                    string housemate = packet.Text(), said = packet.Text();
                    HomeChatReceived?.Invoke(housemate, said);
                    break;
                case ServerMessage.Life:
                    if (World == null) World = new World(Abidjan.City, PlayerName, 0);
                    World.ShowLife(packet.Life());
                    break;
                case ServerMessage.Home:
                    SaveData shownHome = packet.Home();
                    if (HostHome != null) HostHome.Garage.ShowTo(shownHome.garage.others);
                    (HostHome ?? World).ShowHome(shownHome);
                    break;
                case ServerMessage.Sims:
                    bool outside = packet.Byte() == 1;
                    (HostHome ?? World).ShowPoses(outside, packet.Poses());
                    (HostHome ?? World).Meals.Show(packet.Plates());
                    break;
                case ServerMessage.Place:
                    InstanceName = packet.Text();
                    StreetCommuneId = packet.Text();
                    StreetBlock = packet.Short();
                    HostId = packet.Text();
                    // Toujours une copie neuve : le serveur renvoie toute la maison à l'entrée.
                    HostHome = HostId.Length > 0 ? new World(Abidjan.City, packet.Text(), 0) : null;
                    HostLook = IsVisiting ? packet.Look() : null;
                    players.Clear();
                    cars.Clear();
                    facades.Clear();
                    FacadesVersion++;
                    IsChased = false;
                    // Coupure trop longue, ou serveur relancé : on nous a ramenés à la maison, on ressort.
                    if (wasInStreet && !IsInStreet && !IsVisiting) Do(ActionKind.GoOut);
                    wasInStreet = false;
                    break;
                case ServerMessage.Friends:
                    var friends = new List<Friend>();
                    var blocked = new List<Friend>();
                    for (int count = packet.Int(); count > 0; count--)
                    {
                        var friend = new Friend
                        {
                            Id = packet.Text(), Name = packet.Text(), State = (FriendState)packet.Byte(), OperatorId = packet.Text(), Number = packet.Text(), Unread = packet.Byte(),
                            HomeId = packet.Text(), IsHomeOpen = packet.Byte() == 1, SharesPlace = packet.Byte() == 1
                        };
                        (friend.State == FriendState.Blocked ? blocked : friends).Add(friend);
                    }
                    Friends = friends;
                    BlockedPlayers = blocked;
                    FriendsVersion++;
                    break;
                case ServerMessage.FriendDetails:
                    var details = new Dictionary<string, FriendDetail>();
                    for (int count = packet.Int(); count > 0; count--)
                    {
                        string who = packet.Text();
                        var detail = new FriendDetail { Look = packet.Look(), Place = packet.Text() };
                        if (packet.Byte() == 1) detail.Last = packet.Message();
                        details[who] = detail;
                    }
                    friendDetails = details;
                    DetailsVersion++;
                    break;
                case ServerMessage.Requests:
                    Received = ReadNotes(packet);
                    Sent = ReadNotes(packet);
                    Accepted = ReadNotes(packet);
                    // Le serveur a le dernier mot sur ce que l'écran affichait déjà.
                    foreach (FoundPlayer one in Found) one.IsAsked = HasAsked(one.Id);
                    Profile.IsAsked = HasAsked(Profile.Id);
                    FriendsVersion++;
                    break;
                case ServerMessage.Outings:
                    var invites = new List<Invite>();
                    for (int count = packet.Byte(); count > 0; count--) invites.Add(Invite.Read(packet));
                    var meetups = new List<Meetup>();
                    for (int count = packet.Byte(); count > 0; count--) meetups.Add(Meetup.Read(packet));
                    Invites = invites;
                    Meetups = meetups;
                    OutingsVersion++;
                    break;
                case ServerMessage.Act:
                    string actor = packet.Text(), actorName = packet.Text();
                    ActReceived?.Invoke(actor, actorName, packet.Text());
                    break;
                case ServerMessage.Paper:
                    PaperShown?.Invoke(Paper.Read(packet));
                    break;
                case ServerMessage.Town:
                    Town = (Town)packet.Byte();
                    MayWrite = packet.Byte() == 1;
                    MaySpeak = packet.Byte() == 1;
                    if (Town == Town.Youth) World?.Law.Close();
                    break;
                case ServerMessage.MoveTown:
                    // L'écran du jeu se reconnecte à l'autre adresse, avec le même secret.
                    MovedTo = (Town)packet.Byte();
                    stopping.Cancel();
                    break;
                case ServerMessage.Duty:
                    MyDuty = DutyState.Read(packet);
                    break;
                case ServerMessage.Shift:
                    MyShift = ShiftState.Read(packet);
                    break;
                case ServerMessage.Civic:
                    Civic = CivicView.Read(packet);
                    CivicVersion++;
                    break;
                case ServerMessage.TownHall:
                    TownHall = TownView.Read(packet);
                    TownHallVersion++;
                    break;
                case ServerMessage.TownNotes:
                    TownNotes = ListOf(packet, TownNote.Read);
                    TownHallVersion++;
                    break;
                case ServerMessage.Arts:
                    World.ShowArts(packet.Arts());
                    break;
                case ServerMessage.Stars:
                    Stars = StarsView.Read(packet);
                    StarsVersion++;
                    break;
                case ServerMessage.TownTalk:
                    if (packet.Byte() == 1) townLines.Clear();
                    OnlineCount = packet.Int();
                    for (int left = packet.Int(); left > 0; left--) townLines.Add(TownLine.Read(packet));
                    if (townLines.Count > TownLine.Kept) townLines.RemoveRange(0, townLines.Count - TownLine.Kept);
                    TownTalkVersion++;
                    break;
                case ServerMessage.Show:
                    Show = ShowState.Read(packet);
                    ShowVersion++;
                    break;
                case ServerMessage.StarCard:
                    Star = StarCard.Read(packet);
                    StarsVersion++;
                    break;
                case ServerMessage.Works:
                    StreetWorks = packet.Byte();
                    break;
                case ServerMessage.Atms:
                    StreetAtms = AtmState.Read(packet);
                    break;
                case ServerMessage.Gang:
                    MyGang = Gang.Read(packet);
                    GangVersion++;
                    break;
                case ServerMessage.GangInvites:
                    GangInvites = ListOf(packet, GangInvite.Read);
                    GangVersion++;
                    break;
                case ServerMessage.Heist:
                    MyHeist = HeistView.Read(packet);
                    GangVersion++;
                    break;
                case ServerMessage.Inquiries:
                    Inquiries = ListOf(packet, InquiryView.Read);
                    GangVersion++;
                    break;
                case ServerMessage.Festivals:
                    Festivals = ListOf(packet, Festival.Read);
                    FestivalVersion++;
                    break;
                case ServerMessage.Properties:
                    MyProperties = PropertyBook.Read(packet);
                    RealtyVersion++;
                    break;
                case ServerMessage.Market:
                    MarketCommuneId = packet.Text();
                    var listings = new List<Listing>();
                    for (int left = packet.Byte(); left > 0; left--) listings.Add(Listing.Read(packet));
                    Market = listings;
                    RealtyVersion++;
                    break;
                case ServerMessage.Company:
                    MyCompany = Company.Read(packet);
                    CompanyVersion++;
                    break;
                case ServerMessage.CompanyOffers:
                    var offers = new List<CompanyOffer>();
                    for (int left = packet.Byte(); left > 0; left--) offers.Add(CompanyOffer.Read(packet));
                    foreach (CompanyOffer offer in offers)
                        if (!packet.IsAtEnd) offer.Quota = packet.Byte();
                    CompanyOffers = offers;
                    CompanyVersion++;
                    break;
                case ServerMessage.CompanyOrder:
                    CompanyShift = CompanyOrder.Read(packet);
                    CompanyVersion++;
                    break;
                case ServerMessage.Help:
                    MyHelp = HelpStatus.Read(packet);
                    break;
                case ServerMessage.Asked:
                    AskedReceived?.Invoke(Asked.Read(packet));
                    break;
                case ServerMessage.Courted:
                    // Une question sans temps restant annule la précédente.
                    Courted = CourtAsked.Read(packet);
                    break;
                case ServerMessage.Romances:
                    var romances = new List<RomanceView>();
                    for (int count = packet.Byte(); count > 0; count--) romances.Add(RomanceView.Read(packet));
                    Romances = romances;
                    RomancesVersion++;
                    World?.Love.SetTaken(romances.Exists(one => one.IsCouple));
                    break;
                case ServerMessage.Papers:
                    var bills = new List<Bill>();
                    for (int count = packet.Byte(); count > 0; count--) bills.Add(Bill.Read(packet));
                    var deals = new List<Deal>();
                    for (int count = packet.Byte(); count > 0; count--) deals.Add(Deal.Read(packet));
                    Bills = bills;
                    Deals = deals;
                    PapersVersion++;
                    break;
                case ServerMessage.Card:
                    MyCode = packet.Text();
                    IsFindable = packet.Byte() == 1;
                    Privacy = new[] { (Audience)packet.Byte(), (Audience)packet.Byte(), (Audience)packet.Byte(), (Audience)packet.Byte() };
                    MyStory = packet.Text();
                    FoundVersion++;
                    break;
                case ServerMessage.Found:
                    FoundState = (SearchState)packet.Byte();
                    var found = new List<FoundPlayer>();
                    for (int count = packet.Byte(); count > 0; count--)
                        found.Add(new FoundPlayer { Id = packet.Text(), Name = packet.Text(), Code = packet.Text(), IsAsked = packet.Byte() == 1, State = (FriendState)packet.Byte(), Look = packet.Look() });
                    Found = found;
                    FoundVersion++;
                    break;
                case ServerMessage.Profile:
                    var card = new PlayerCard { Id = packet.Text(), Status = (ProfileState)packet.Byte() };
                    if (card.Status == ProfileState.Shown)
                    {
                        card.Name = packet.Text();
                        card.Code = packet.Text();
                        card.Look = packet.Look();
                        card.State = (FriendState)packet.Byte();
                        card.Place = packet.Text();
                        card.PersonaId = packet.Text();
                        card.JobId = packet.Text();
                        int flags = packet.Byte();
                        card.IsFriend = (flags & 1) != 0;
                        card.IsAsked = (flags & 2) != 0;
                        card.TakesRequests = (flags & 4) != 0;
                        card.Story = packet.Text();
                    }
                    Profile = card;
                    FoundVersion++;
                    break;
                case ServerMessage.Chase:
                    IsChased = packet.Byte() == 1;
                    break;
                case ServerMessage.Phone:
                    World.ShowPhone(packet.Phone());
                    break;
                case ServerMessage.Bag:
                    World.ShowBag(packet.Bag());
                    Look = packet.Look();
                    LookVersion++;
                    break;
                case ServerMessage.Orders:
                    World.ShowOrders(packet.Orders());
                    break;
                case ServerMessage.Neighbours:
                    World.ShowNeighbours(packet.Neighbours());
                    break;
                case ServerMessage.Gesture:
                    string performer = packet.Text();
                    var gesture = (Gesture)packet.Byte();
                    GestureReceived?.Invoke(performer, gesture, packet.Text());
                    break;
                case ServerMessage.AskBirth:
                    AsksBirth = packet.Byte() == 1;
                    break;
                case ServerMessage.Love:
                    // Ce paquet n'arrive qu'à un joueur adulte.
                    World.Love.Open();
                    World.ShowLove(packet.Love());
                    break;
                case ServerMessage.Tender:
                    Neighbour lover = Household.Person(packet.Text());
                    TenderShown?.Invoke(lover, (Gesture)packet.Byte());
                    break;
                case ServerMessage.Shelves:
                    shelves.Clear();
                    for (int count = packet.Byte(); count > 0; count--) shelves[packet.Text()] = new Shelf { Price = packet.Int(), Stock = packet.Int() };
                    ShelvesVersion++;
                    break;
                case ServerMessage.Talk:
                    string talker = packet.Text();
                    var messages = new List<PrivateMessage>();
                    for (int count = packet.Byte(); count > 0; count--) messages.Add(packet.Message());
                    if (talker != TalkId) break;
                    talk.Clear();
                    talk.AddRange(messages);
                    TalkVersion++;
                    break;
                case ServerMessage.Text:
                    string from = packet.Text();
                    PrivateMessage received = packet.Message();
                    if (DetailOf(from) is { } known)
                    {
                        known.Last = received;
                        DetailsVersion++;
                    }
                    if (from == TalkId)
                    {
                        talk.Add(received);
                        TalkVersion++;
                        // Lu tout de suite : le serveur ne doit pas le compter comme nouveau.
                        if (!received.IsMine) Do(ActionKind.OpenTalk, from);
                    }
                    else if (!received.IsMine)
                    {
                        Friend sender = FindFriend(from);
                        if (sender == null) break;
                        sender.Unread++;
                        FriendsVersion++;
                        NoticeReceived?.Invoke($"Message de {sender.Name} : {received.Text}");
                    }
                    break;
                case ServerMessage.Call:
                    Call = (CallState)packet.Byte();
                    CallId = packet.Text();
                    CallName = packet.Text();
                    CallStartedAt = packet.Long();
                    if (Call != CallState.Talking) callLines.Clear();
                    CallVersion++;
                    break;
                case ServerMessage.CallText:
                    callLines.Add(new PrivateMessage { IsMine = packet.Byte() == 1, Text = packet.Text(), At = Now });
                    CallVersion++;
                    break;
                case ServerMessage.Voice:
                    VoiceServer = packet.Text();
                    VoiceDomain = packet.Text();
                    VoiceIssuer = packet.Text();
                    VoiceRoom = packet.Text();
                    VoiceMeters = packet.Byte();
                    break;
                case ServerMessage.VoicePass:
                    int ticket = packet.Int();
                    VoicePassReceived?.Invoke(ticket, packet.Text());
                    break;
                case ServerMessage.Notice:
                    NoticeReceived?.Invoke(packet.Text());
                    break;
                case ServerMessage.ActionDone:
                    int done = packet.Int();
                    unconfirmed.RemoveAll(action => action.Number <= done);
                    break;
            }
        }

        void SetClock(long offset, long roundTrip)
        {
            clockOffset = offset;
            bestRoundTrip = roundTrip;
        }

        async Task RunAsync()
        {
            int retry = FirstRetryMilliseconds;
            var random = new Random();
            while (!stopping.IsCancellationRequested)
            {
                bool wasConnected = false;
                try { wasConnected = await ConnectOnceAsync(); }
                catch (Exception) { /* Réseau coupé : on réessaie plus bas. */ }
                outbox = null;
                lost = true;
                if (wasConnected) retry = FirstRetryMilliseconds;
                // Un peu de hasard, pour que tous les joueurs ne reviennent pas à la même seconde après une panne.
                try { await Task.Delay(retry + random.Next(retry / 2), stopping.Token); }
                catch (OperationCanceledException) { return; }
                retry = Math.Min(retry * 2, MaxRetryMilliseconds);
            }
        }

        async Task<bool> ConnectOnceAsync()
        {
            using (var socket = new ClientWebSocket())
            using (var closing = CancellationTokenSource.CreateLinkedTokenSource(stopping.Token))
            {
                closing.CancelAfter(ConnectMilliseconds);
                await socket.ConnectAsync(address, closing.Token);

                var box = new Outbox(closing);
                box.Add(Greeting);
                outbox = box;
                Task sending = SendAsync(socket, box);
                bool heard = false;
                try
                {
                    var buffer = new byte[Protocol.MaxPacketBytes];
                    while (true)
                    {
                        closing.CancelAfter(Protocol.SilenceMilliseconds);
                        int length = 0;
                        WebSocketReceiveResult part;
                        do
                        {
                            // Deux cents amis ne tiennent pas dans la place de départ.
                            if (length == buffer.Length) Array.Resize(ref buffer, buffer.Length * 2);
                            part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, length, buffer.Length - length), closing.Token);
                            length += part.Count;
                        } while (!part.EndOfMessage);
                        if (part.MessageType == WebSocketMessageType.Close) return heard;
                        var packet = new byte[length];
                        Array.Copy(buffer, packet, length);
                        received.Enqueue(packet);
                        heard = true;
                    }
                }
                catch (Exception) { return heard; }
                finally
                {
                    closing.Cancel();
                    await sending;
                }
            }
        }

        static async Task SendAsync(ClientWebSocket socket, Outbox box)
        {
            try
            {
                while (true)
                    await socket.SendAsync(new ArraySegment<byte>(await box.TakeAsync()), WebSocketMessageType.Binary, true, box.Closing.Token);
            }
            catch (Exception) { box.Closing.Cancel(); }
        }

        /// <summary>Coupe la connexion en cours, comme une perte de réseau. Sert aux tests.</summary>
        public void DropConnection()
        {
            try { outbox?.Closing.Cancel(); }
            catch (ObjectDisposedException) { /* Déjà coupée. */ }
        }

        public void Dispose()
        {
            stopping.Cancel();
            CloseWire();
        }
    }
}
