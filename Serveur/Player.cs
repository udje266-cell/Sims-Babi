using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Lien vers un téléphone. Les tests en fournissent une version sans réseau.</summary>
    public interface IConnection
    {
        void Send(byte[] packet);
        void Close();
    }

    public sealed class Deal
    {
        public int Day, Price, Tries;

        /// <summary>Le prix ne vaut que dans le magasin où on l'a obtenu.</summary>
        public Shop Shop;
    }

    /// <summary>Joueur présent dans un quartier. Il y reste un moment après une coupure, le temps de revenir.</summary>
    public sealed class Player
    {
        public Account Account;

        /// <summary>Prochain enregistrement de sa partie.</summary>
        public long NextSave;
        public IConnection Connection;

        /// <summary>Rue où il se trouve, ou null s'il est chez lui.</summary>
        public Instance Instance;
        public District District;

        /// <summary>Rue où sa maison est montrée, sa commune, la parcelle, et ce que les voisins en ont reçu. Voir Facades.cs.</summary>
        public Instance Street;
        public Commune StreetCommune;
        public int Plot, HouseVersion = -1;
        public byte[] ShownHouse;

        /// <summary>Ami chez qui il est en visite, et la commune de cette maison ; null sinon.</summary>
        public Player Host;
        public Commune HostCommune;
        public int HostBlock = 1;

        /// <summary>La porte par où il ressortira de chez un habitant du jeu ; null chez un joueur.</summary>
        public MapPoint? HostDoor;
        public Walk Walk;

        /// <summary>La sortie vers laquelle il marche, ou null, et le point qu'il a touché au-delà (voir Borders.cs).</summary>
        public RoadExit Leaving;
        public MapPoint LeavingTo;

        /// <summary>Il se déplace au joystick, poussé à fond ou non, et l'avance que son téléphone peut encore prendre.</summary>
        public bool IsStrolling, IsRunning;
        public float Lead = 1.5f;
        public long LeadAt;

        /// <summary>Le quartier choisi au GPS, et sa tranche (voir Lots.cs).</summary>
        public string HeadedTo = "";
        public int HeadedBlock = 1;

        /// <summary>Chaise de maquis (rang dans StreetMap.Seats), ou RemotePlayer.NoSeat.</summary>
        public byte Seat = RemotePlayer.NoSeat;
        /// <summary>Plat posé devant lui : rang dans Dish.All plus un, ou 0.</summary>
        public byte Dish;
        public long EatsUntil;

        /// <summary>Sa voiture, si elle est dans une rue ; puis celle où il est assis, et celle vers laquelle il marche.</summary>
        public Car OwnCar, Car, Boarding;
        /// <summary>Il est déjà reparti une fois vers la voiture où il monte.</summary>
        public bool HasTriedAgain;

        /// <summary>Il marche vers l'arrière de sa voiture pour en ouvrir le coffre.</summary>
        public bool OpeningTrunk;

        /// <summary>Les sacs que les autres lui voient dans les mains.</summary>
        public byte ShownCarry;
        public bool WantsToDrive;

        /// <summary>Chauffeur UriGo en ligne, la course qu'on lui propose, et l'heure du prochain client du jeu.</summary>
        public bool IsWorking;

        public Trip Offered;
        public long NextGuest;

        /// <summary>Gbaka, woro-woro ou taxi attendu, sa destination, et l'heure du départ ou 0.</summary>
        public Service Transport;
        public string TransportTo = "";
        public long LeavesAt;
        public long LostAt;
        public long NextLife, NextFullLife;

        /// <summary>Dernières versions envoyées au téléphone ; -1 pour tout renvoyer.</summary>
        public int SentHome = -1, SentPoses = -1, SentPhone = -1, SentBag = -1, SentOrders = -1, SentNeighbours = -1, SentLove = -1, SentArts = -1;
        public readonly Queue<long> RecentMessages = new Queue<long>();

        /// <summary>Son jeu montre la discussion générale (les versions d'avant la 0.7.3 ne la connaissent pas) ; puis sa dernière phrase là-bas, et son heure.</summary>
        public bool FollowsTown;

        /// <summary>Son jeu connaît les missions de chaque échelon (0.7.3).</summary>
        public bool KnowsGrades;
        public string TownText = "";
        public long TownAt;
        public readonly Queue<string> HeardMessages = new Queue<string>();

        /// <summary>Prix discutés en friperie, valables pour la journée.</summary>
        public readonly Dictionary<Good, Deal> Deals = new Dictionary<Good, Deal>();

        /// <summary>Joueurs déjà signalés depuis la connexion : un seul signalement chacun.</summary>
        public readonly HashSet<string> Reported = new HashSet<string>();

        /// <summary>Un policier l'a vu : la poursuite dure jusqu'à cette heure, repoussée tant qu'il reste en vue. 0 sinon.</summary>
        public long ChasedUntil;
        public bool IsChased => ChasedUntil > 0;

        /// <summary>Au volant : quand une patrouille le rejoint, et la commune d'où il vient.</summary>
        public long PatrolAt;
        public string CameFrom = "";

        /// <summary>Sa prestation en cours, ou null (voir Stages.cs).</summary>
        public StageRun Stage;

        /// <summary>Niveau de recherche connu des autres téléphones.</summary>
        public byte ShownWanted;
        public long NextSearch, NextCall, NextVisit;

        /// <summary>Quand il pourra reprendre un escalator ou un ascenseur.</summary>
        public long NextLift;

        /// <summary>Son service en cours.</summary>
        public DutyKind OnDuty;

        /// <summary>La porte de l'hôtel où il est entré : c'est par là qu'il ressort.</summary>
        public MapPoint? HotelDoor;

        /// <summary>À son poste, dans son lieu de travail (voir Workplaces.cs) ; la tâche demandée, et la fin de celle qu'il fait, ou 0.</summary>
        public bool HasPost, WearsUniform, IsAsked;
        public WorkTask Task;
        public long TaskEnds;
        public Uniform ShownUniform;
        public byte[] SentShift;
        public BodyState Body;

        /// <summary>Travaux de la commune déjà montrés à son téléphone (CivicWork.Bit), ou -1.</summary>
        public int SentWorks = -1;

        /// <summary>La voiture de service sortie à son nom, et l'heure où elle s'est vidée.</summary>
        public Car ServiceCar;
        public long CarEmptyAt;

        /// <summary>L'intervention dont il s'occupe, celle qu'on lui propose, puis son propre appel à l'aide.</summary>
        public Rescue Rescue, Proposed, Help;

        /// <summary>Heure du prochain appel du jeu, tant qu'il est en service.</summary>
        public long NextRescue;

        /// <summary>Ce qu'on lui demande, le policier qui l'a menotté, celui qu'il escorte lui-même et jusqu'à quand.</summary>
        public Question Question;

        /// <summary>La question d'amour à laquelle il n'a pas encore répondu.</summary>
        public CourtAsked Courted;
        public Player Escort, Held;
        public long EscortUntil;

        /// <summary>Ses infractions récentes.</summary>
        public readonly List<Offence> Offences = new List<Offence>();

        /// <summary>Derniers états envoyés à son téléphone, ou null pour tout renvoyer.</summary>
        public byte[] SentDuty, SentHelp;

        /// <summary>Occupation en prison (PrisonActivity.Number), jusqu'à cette heure.</summary>
        public byte Doing;
        public long DoingUntil;

        /// <summary>Kiosque La Vague qu'il tient, ou null ; le client devant lui ; puis l'heure où ce client part, ou celle du prochain.</summary>
        public Kiosk Desk;
        public DeskCustomer Customer;
        public long CustomerAt;

        /// <summary>Son service dans son entreprise, ou null ; puis ce que son téléphone sait d'elle, ou null pour tout renvoyer.</summary>
        public FirmShift Shift;

        /// <summary>Le distributeur qu'il force, l'heure où il saura, puis l'état des distributeurs que son téléphone connaît.</summary>
        public Kiosk Robbing;
        public long RobbingUntil;
        public byte[] SentAtms;
        public byte[] SentFirm, SentFirmOffers;

        /// <summary>Ce que son téléphone sait de son groupe, de ses invitations, du coup et des enquêtes ; et la connexion à qui on l'a dit.</summary>
        public byte[] SentGang, SentGangInvites, SentHeist, SentInquiries;
        public IConnection GangConnection;

        /// <summary>Départ du mini-jeu en cours, ou heure où le poisson mord.</summary>
        public long PastimeAt;

        /// <summary>Dernier jour où un agent a touché une commission sur lui.</summary>
        public int AgentPaidDay;

        /// <summary>Appel en cours ou qui sonne, ou null.</summary>
        public Call Call;

        /// <summary>Salon annoncé à son téléphone, ou null juste après la connexion.</summary>
        public string VoiceRoom;

        /// <summary>Le cercle de voix de la rue où il se tient, et cette rue.</summary>
        public string Circle;
        public Instance CircleStreet;

        /// <summary>Combien de fois ce téléphone a dit si la voix marche, depuis son arrivée.</summary>
        public int VoiceReports;

        /// <summary>Dernier geste fait vers un joueur (ou vide), son heure, et celle où un geste partagé compte de nouveau.</summary>
        public Gesture Gesture;
        public string GestureTo = "";
        public long GestureAt, NextShared;

        /// <summary>Quand un geste sans réponse attendue pourra de nouveau prévenir quelqu'un.</summary>
        public long NextGestureNotice;

        /// <summary>Dernier geste du joueur, et s'il est annoncé « absent » à ses amis.</summary>
        public long ActiveAt;
        public bool IsShownAway;

        public bool IsConnected => Connection != null;

        public void Send(PacketWriter packet) => Connection?.Send(packet.ToArray());
        public void Notify(string text) => Send(new PacketWriter(ServerMessage.Notice).Add(text));
    }
}
