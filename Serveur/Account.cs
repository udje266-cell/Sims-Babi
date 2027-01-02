using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Compte enregistré. Il vaut pour la vie du personnage comme pour ses relations.</summary>
    public sealed class Account
    {
        public string Id { get; set; }
        public string Name { get; set; }

        /// <summary>Code public, sans le « BABI- » : le seul que l'on donne pour être retrouvé.</summary>
        public string Code { get; set; } = "";

        /// <summary>Son choix d'être trouvé par son nom ; null tant qu'il n'a rien choisi. Sans choix, seul un adulte l'est.</summary>
        public bool? IsFindable { get; set; }
        internal bool CanBeFoundByName => IsFindable ?? IsAdult;

        /// <summary>Qui voit où il est, qui voit s'il est en ligne, qui peut le demander en ami. Null tant qu'il n'a rien choisi.</summary>
        public Audience? PlaceFor { get; set; }
        public Audience? StateFor { get; set; }
        public Audience? RequestsFrom { get; set; }
        public Audience? StoryFor { get; set; }

        /// <summary>Histoire de son personnage, déjà filtrée.</summary>
        public string Story { get; set; } = "";

        /// <summary>Sans choix, seul un adulte montre à ses amis où il est.</summary>
        internal Audience ShowsPlaceTo => PlaceFor ?? (IsAdult ? Audience.Known : Audience.Nobody);
        internal Audience ShowsStateTo => StateFor ?? Audience.Known;
        internal Audience TakesRequestsFrom => RequestsFrom ?? Audience.Everyone;
        internal Audience ShowsStoryTo => StoryFor ?? Audience.Known;

        /// <summary>Numéro écrit sur ses papiers, tiré une seule fois ; vide tant qu'il n'en a montré aucun.</summary>
        public string PaperNumber { get; set; } = "";

        /// <summary>Factures que ce compte doit payer, et contrats dont il paie les échéances. Rangés avec son argent : les deux s'écrivent d'un seul coup.</summary>
        public List<AskedBill> Bills { get; set; } = new List<AskedBill>();
        public List<SignedDeal> Deals { get; set; } = new List<SignedDeal>();

        /// <summary>Argent déjà pris à ce compte et pas encore remis à l'autre, puis versements reçus dont l'autre compte garde peut-être la trace.</summary>
        public List<DueMoney> Owed { get; set; } = new List<DueMoney>();
        public HashSet<string> Collected { get; set; } = new HashSet<string>();

        /// <summary>Contrats finis ou échéances manquées pendant son absence, à dire à son retour.</summary>
        public List<string> PaperNews { get; set; } = new List<string>();

        /// <summary>Derniers joueurs croisés dans une rue ou un magasin, du plus ancien au plus récent.</summary>
        public List<string> Met { get; set; } = new List<string>();

        /// <summary>Demandes d'amitié envoyées ce jour-là (jour réel).</summary>
        public DateTime AskedOn { get; set; }
        public int AskedCount { get; set; }

        /// <summary>Demandes envoyées, par joueur ; puis demandes refusées, avec le jour du refus.</summary>
        public Dictionary<string, SentRequest> AskedTo { get; set; } = new Dictionary<string, SentRequest>();
        public Dictionary<string, DateTime> Refused { get; set; } = new Dictionary<string, DateTime>();
        /// <summary>Rendez-vous que ce compte a proposés, et combien ce jour-là (jour réel).</summary>
        public List<PlannedMeetup> Meetups { get; set; } = new List<PlannedMeetup>();
        public DateTime PlannedOn { get; set; }
        public int PlannedCount { get; set; }
        public List<SocialNews> News { get; set; } = new List<SocialNews>();

        /// <summary>Empreinte du secret gardé par le téléphone ; le secret lui-même n'est jamais écrit.</summary>
        public string TokenHash { get; set; }

        /// <summary>Identifiant Google qui permet de retrouver le compte ; ni adresse ni nom ne sont gardés.</summary>
        public string GoogleId { get; set; }
        public DateTime CreatedAt { get; set; }
        public PlayerLook Look { get; set; }
        public int LastAction { get; set; }
        public HashSet<string> Friends { get; set; } = new HashSet<string>();
        public HashSet<string> FriendRequests { get; set; } = new HashSet<string>();
        public HashSet<string> Blocked { get; set; } = new HashSet<string>();
        /// <summary>Messages privés, par ami, et nombre de messages pas encore lus.</summary>
        public Dictionary<string, List<PrivateMessage>> Talks { get; set; } = new Dictionary<string, List<PrivateMessage>>();
        public Dictionary<string, int> Unread { get; set; } = new Dictionary<string, int>();

        /// <summary>Tontine que ce compte organise, ou null ; organisateur de celle dont il est membre, et de celle où on l'invite.</summary>
        public Circle Circle { get; set; }
        public string CircleId { get; set; } = "";
        public string CircleInvite { get; set; } = "";

        /// <summary>L'ami qui habite chez ce compte, ou null ; puis celui chez qui ce compte habite, et l'invitation reçue avec sa part du loyer.</summary>
        public Flat Flat { get; set; }
        public string FlatId { get; set; } = "";
        public string FlatInvite { get; set; } = "";
        public int FlatInviteShare { get; set; }

        /// <summary>Histoires avec d'autres joueurs, par identifiant. Chacune n'est rangée qu'une fois, chez celui des deux qui vient en premier dans l'ordre des identifiants.</summary>
        public Dictionary<string, Romance> Romances { get; set; } = new Dictionary<string, Romance>();

        /// <summary>Joueurs dont ce compte ne veut plus de questions d'amour.</summary>
        public HashSet<string> ClosedTo { get; set; } = new HashSet<string>();

        /// <summary>Adulte d'après sa date de naissance, demandée une seule fois. La date elle-même n'est jamais gardée. Sans réponse : pas adulte.</summary>
        public bool IsAdult { get; set; }
        public bool HasToldBirth { get; set; }

        /// <summary>L'âge vérifié, et par qui (« google », « service », « essai »). Jamais la date ni la pièce.</summary>
        public AgeState Age { get; set; }
        public string AgeSource { get; set; } = "";

        /// <summary>L'autre ville, pendant le passage et après ; où en est ce passage ; puis combien il y en a eu (voir Towns.cs).</summary>
        public Town? Heading { get; set; }
        public MoveStep Step { get; set; }
        public int Moves { get; set; }

        /// <summary>Tontines déjà soldées avec un membre qui s'en va, pour ne pas payer deux fois après une panne.</summary>
        public HashSet<string> Squared { get; set; } = new HashSet<string>();
        public SaveData Life { get; set; }

        /// <summary>Le cadeau du créateur déjà reçu (voir Gifts.cs).</summary>
        public string Gift { get; set; } = "";

        /// <summary>Son service dans la rue : bilan du jour, contraventions annulées, suspension.</summary>
        public DutyRecord Duty { get; set; } = new DutyRecord();

        /// <summary>Sa recette du jour avec les clients du jeu.</summary>
        public GuestTakings Guests { get; set; } = new GuestTakings();

        /// <summary>Commune où il habite, et depuis quand : pour voter et se présenter. Null pour un compte d'avant les mairies, qui compte depuis sa création.</summary>
        public string HomeCommune { get; set; }
        public DateTime HomeSince { get; set; }

        /// <summary>Annonces de mairie déjà dites, de la plus ancienne à la plus récente (voir TownNotes.cs).</summary>
        public List<TownNote> TownNotes { get; set; } = new List<TownNote>();

        /// <summary>Caution payée pour l'élection en cours, ou null. Rangée avec son argent : les deux s'écrivent d'un seul coup.</summary>
        public Stake Stake { get; set; }

        /// <summary>Taxes de ses commerces que la mairie n'a pas encore écrites, et numéro de la dernière (voir GameServer.CollectTaxes).</summary>
        public List<TaxDue> Taxes { get; set; } = new List<TaxDue>();
        public int TaxNumber { get; set; }

        /// <summary>Ce qu'il a payé et que le registre des biens n'a pas encore écrit ; puis le dernier ordre donné et le dernier versement reçu (voir PropertyState).</summary>
        public List<PropertyOrder> Orders { get; set; } = new List<PropertyOrder>();
        public long LastOrder { get; set; }
        public long PaidOut { get; set; }

        /// <summary>Même chose pour les entreprises jouées (voir FirmState).</summary>
        public List<FirmPayment> FirmPayments { get; set; } = new List<FirmPayment>();
        public long LastFirmPayment { get; set; }
        public long FirmPaidOut { get; set; }

        /// <summary>Événements organisés et billets qu'il a payés, tant que leur registre s'en sert ; puis le dernier versement reçu (voir FestivalState).</summary>
        public HashSet<string> FestivalsPaid { get; set; } = new HashSet<string>();
        public long FestivalPaidOut { get; set; }

        /// <summary>Même chose pour la caisse des groupes illégaux (voir GangState), puis l'arrestation pour laquelle il a déjà parlé (Law.Arrests).</summary>
        public List<GangPayment> GangPayments { get; set; } = new List<GangPayment>();
        public long LastGangPayment { get; set; }
        public long GangPaidOut { get; set; }
        public int TalkedAtArrest { get; set; }

        /// <summary>Contrats dont les honoraires d'avocat sont payés, tant que le contrat ne le sait pas encore.</summary>
        public HashSet<string> FeesPaid { get; set; } = new HashSet<string>();

        /// <summary>L'hôtel d'un joueur qu'il vient de quitter et peut encore noter, ou vide.</summary>
        public string ToRate { get; set; } = "";

        /// <summary>Partie en mémoire pendant que le joueur est connecté.</summary>
        internal World World;
    }

    /// <summary>Settling : il règle ses affaires ici. Ready : prêt à partir, plus rien ne le change. Gone : il vit dans l'autre ville, il ne reste ici qu'une trace.</summary>
    public enum MoveStep : byte { None, Settling, Ready, Gone }

    public sealed class Report
    {
        public DateTime At { get; set; }
        public string Reporter { get; set; }
        public string Reported { get; set; }
        public int Reason { get; set; }

        /// <summary>Derniers messages reçus par celui qui signale, tels que tapés, pour le modérateur.</summary>
        public List<string> Messages { get; set; }
    }

    /// <summary>Stockage. Des fichiers suffisent pour l'essai ; à remplacer par PostgreSQL avant l'ouverture au public.</summary>
    public interface IStore
    {
        /// <summary>Même en passage vers l'autre ville, ou parti : à l'appelant de regarder Account.Step.</summary>
        Account FindByToken(string tokenHash);

        /// <summary>Null pour un compte prêt à partir ou parti.</summary>
        Account Find(string id);
        Account FindByGoogle(string googleId);

        /// <summary>Au démarrage : montre chaque compte une fois, traces comprises, sans tous les garder en mémoire.</summary>
        void Load(Action<Account> visit);

        /// <summary>Appelé souvent : libère un peu de la mémoire prise par les comptes dont personne ne se sert.</summary>
        void Rest();
        void Save(Account account);
        void Add(Report report);

        /// <summary>Efface un compte, et sa copie. Qui tiendrait encore l'ancien objet ne le ramène pas.</summary>
        void Erase(string id) { }

        /// <summary>L'état des mairies de cette ville, en JSON, ou null la première fois.</summary>
        string LoadCivic() => null;
        void SaveCivic(string json) { }

        /// <summary>Le registre des biens de cette ville, en JSON, ou null la première fois.</summary>
        string LoadProperties() => null;
        void SaveProperties(string json) { }

        /// <summary>Le registre des entreprises jouées de cette ville, en JSON, ou null la première fois.</summary>
        string LoadFirms() => null;
        void SaveFirms(string json) { }

        /// <summary>Le registre des groupes illégaux, puis celui des événements.</summary>
        string LoadGangs() => null;
        void SaveGangs(string json) { }
        string LoadFestivals() => null;
        void SaveFestivals(string json) { }
    }
}
