using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un métier qui se joue dans la rue. Le salaire du métier tombe toujours seul ; le service ajoute des primes.</summary>
    public enum DutyKind : byte { None, Police, Health, Repair, Law, Fire }

    /// <summary>Pourquoi on appelle. Les quatre premiers vont à la police, les trois suivants aux soignants, puis le mécanicien et l'avocat, et les trois derniers aux pompiers : début d'incendie, inondation, quelqu'un de coincé.</summary>
    public enum HelpKind : byte { Accident, Dispute, LostItem, Suspect, Faint, Fall, Hunger, Breakdown, Lawyer, Fire, Flood, Trapped }

    /// <summary>
    /// Où en est une intervention. Going : en route. Police : Talking, puis Done. Santé : Examining, Caring, puis Carrying
    /// jusqu'au brancard et Driving jusqu'à la sortie de la commune, si le malade doit être hospitalisé.
    /// Mécanicien : Examining (diagnostic), Caring (réparation), puis Driving avec la dépanneuse si la panne ne se répare pas sur place.
    /// Pompier : Examining (regarder), Caring (agir), Done.
    /// Avocat : Going jusqu'à l'accueil d'un commissariat, Talking (lire le dossier), Caring (plaider), Done.
    /// </summary>
    public enum HelpStep : byte { Offered, Going, Talking, Examining, Caring, Carrying, Driving, Done }

    /// <summary>La posture d'un personnage, en plus de son trajet.</summary>
    public enum BodyState : byte { Standing, Lying, OnStretcher, Cuffed }

    /// <summary>Motif d'une contravention. Le serveur garde ce que chacun a fait au volant et vérifie.</summary>
    public enum OffenceKind : byte { Speeding, RedLight, Shocks, NoPapers }

    public static class Duty
    {
        /// <summary>Temps réel pour accepter un appel, puis pour arriver, en secondes. Ensuite le jeu envoie quelqu'un.</summary>
        public const int OfferSeconds = 20, ArriveSeconds = 180;

        /// <summary>Prime d'une intervention terminée, à l'échelon 1 ; 10 % de plus par échelon. Elle demande une note de 3 au moins.</summary>
        public const int Bonus = 1500, MaxPaidPerDay = 5, MinStars = 3;

        /// <summary>Contravention, et soin payé par un joueur soigné sur place ; bien moins que l'hôpital.</summary>
        public const int FineAmount = 10000, CareFee = 5000;

        /// <summary>Une infraction se verbalise pendant deux minutes réelles. Trois contraventions sans motif dans un jour de jeu : suspension.</summary>
        public const int OffenceSeconds = 120, MaxWrongFines = 3, SuspendedDays = 2;

        /// <summary>Un joueur arrêté suit le policier au plus ce temps-là, en secondes ; ensuite une patrouille l'emmène.</summary>
        public const int EscortSeconds = 120;

        /// <summary>Dépannage par un joueur : prix par point d'usure, moins cher que le garage (1 200 F), et part du mécanicien ; le reste paie les pièces.</summary>
        public const int RepairPerWear = 1000, MechanicShare = 40;

        /// <summary>Bidon laissé en panne sèche, en litres ; puis peinture faite dans la rue, et part du mécanicien.</summary>
        public const int CanLitres = 10, PaintPrice = 22000, PainterShare = 5000;

        /// <summary>Honoraires de l'avocat, avec La Vague, dus seulement s'il obtient quelque chose ; puis baisse de la peine et de la caution, en pour cent.</summary>
        public const int LawyerFee = 15000, GameLawyerCut = 10, MinCut = 10, MaxCut = 30;

        /// <summary>Usure à partir de laquelle on peut appeler un mécanicien.</summary>
        public const float WornEnough = 40f;

        /// <summary>Distance pour agir sur quelqu'un.</summary>
        public const float ReachMeters = 3f;

        public static DutyKind Of(Job job) => job == null ? DutyKind.None : job.IsPolice ? DutyKind.Police : IsHealth(job.Id) ? DutyKind.Health
            : job.Id == "mecanicien" ? DutyKind.Repair : job.Id == "avocat" ? DutyKind.Law : job.Id == Job.FireId ? DutyKind.Fire : DutyKind.None;

        /// <summary>Le service que ce métier permet dans cette ville : sans crime, un avocat travaille au tribunal.</summary>
        public static DutyKind In(World world) => world == null || Of(world.Job) == DutyKind.Law && !world.Law.IsOpen ? DutyKind.None : Of(world.Job);

        /// <summary>La réponse à une question, avec son genre : dire oui à une peinture ne doit jamais accepter une réparation.</summary>
        public static int Reply(AskKind kind, bool isYes) => ((int)kind + 1) * 2 + (isYes ? 1 : 0);

        public static DutyKind Of(HelpKind help) => help >= HelpKind.Fire ? DutyKind.Fire : help < HelpKind.Faint ? DutyKind.Police : help == HelpKind.Breakdown ? DutyKind.Repair : help == HelpKind.Lawyer ? DutyKind.Law : DutyKind.Health;

        static bool IsHealth(string job) => job == "ambulancier" || job == "soignant" || job == "infirmier" || job == "medecin" || job == "sage_femme" || job == "urgentiste" || job == "chirurgien";

        /// <summary>Peut donner les soins lui-même ; sinon un collègue du jeu les donne, un peu plus lentement.</summary>
        public static bool CanCare(string job) => job == "infirmier" || job == "medecin" || job == "sage_femme" || job == "urgentiste" || job == "chirurgien";
    }

    /// <summary>Ce dont souffre un malade, une voiture en panne, ou ce que dit un dossier : trois choix proposés, un seul est le bon.</summary>
    public sealed class Case
    {
        public string Id, Signs, Finding;
        public string[] Cares;
        public int Right;

        /// <summary>L'hôpital pour un malade, la dépanneuse pour une voiture.</summary>
        public bool NeedsHospital;

        static Case Of(string id, string signs, string finding, bool needsHospital, int right, params string[] cares) =>
            new Case { Id = id, Signs = signs, Finding = finding, NeedsHospital = needsHospital, Right = right, Cares = cares };

        public static readonly IReadOnlyList<Case> All = new[]
        {
            Of("chaleur", "Tête qui tourne, peau très chaude", "Coup de chaleur", false, 0, "À l'ombre, avec de l'eau", "Une petite marche", "Une couverture"),
            Of("faim", "Jambes molles, mains qui tremblent", "Rien mangé depuis longtemps", false, 1, "Une petite course", "Lui donner à boire et à manger", "Lui bander la main"),
            Of("cheville", "Ne pose plus le pied par terre", "Cheville foulée", false, 2, "Lui faire faire des pas", "Masser fort", "Mettre du froid et un bandage"),
            Of("coupure", "Une main qui saigne un peu", "Petite coupure", false, 0, "Nettoyer et mettre un pansement", "Attendre que ça passe", "Mettre du froid"),
            Of("bras", "Un bras gonflé, impossible à bouger", "Bras sans doute cassé", true, 1, "Tirer sur le bras", "Immobiliser le bras", "Masser le bras"),
            Of("malaise", "Pâleur, réponses lentes", "Malaise à surveiller", true, 2, "Mettre debout", "Attendre un peu plus loin", "Allonger et surveiller la respiration"),
        };

        /// <summary>Les pannes. « seche » ne se choisit que réservoir vide.</summary>
        public static readonly IReadOnlyList<Case> Faults = new[]
        {
            Of("seche", "Le moteur tousse, puis plus rien", "Réservoir vide", false, 1, "Changer la batterie", "Verser un bidon", "Regonfler les pneus"),
            Of("batterie", "Elle ne démarre pas, les phares sont faibles", "Batterie à plat", false, 0, "Brancher les câbles", "Changer un pneu", "Remettre de l'huile"),
            Of("pneu", "Elle tire d'un côté", "Pneu crevé par un nid-de-poule", false, 2, "Régler les phares", "Vider le radiateur", "Mettre la roue de secours"),
            Of("radiateur", "De la vapeur sort du capot", "Durite percée", false, 1, "Ouvrir le bouchon tout de suite", "Laisser refroidir et changer la durite", "Rouler plus vite"),
            Of("freins", "Un cri aigu à chaque arrêt", "Plaquettes usées", false, 0, "Changer les plaquettes", "Graisser les disques", "Changer la courroie"),
            Of("moteur", "Un gros bruit, puis le silence", "Courroie cassée : rien à faire ici", true, 2, "Insister au démarreur", "Pousser jusqu'à la maison", "La charger sur la dépanneuse"),
        };

        /// <summary>Les appels des pompiers. Personne n'y est blessé.</summary>
        public static readonly IReadOnlyList<Case> Blazes = new[]
        {
            Of("friteuse", "De l'huile en feu chez une vendeuse d'alloco", "Feu d'huile", false, 1, "Verser de l'eau", "Couvrir avec un linge mouillé", "Souffler dessus"),
            Of("poubelle", "Un bac à ordures qui fume", "Un mégot mal éteint", false, 0, "Arroser puis remuer les cendres", "Mettre le couvercle et partir", "Ajouter du carton"),
            Of("compteur", "Des étincelles au compteur", "Court-circuit", false, 2, "Jeter un seau d'eau", "Toucher les fils", "Couper le courant puis éteindre à la poudre"),
            Of("caniveau", "L'eau monte devant la porte", "Caniveau bouché", false, 0, "Déboucher et pomper", "Construire une pirogue", "Fermer les yeux"),
            Of("ascenseur", "On frappe dans l'ascenseur arrêté", "Coincé entre deux étages", false, 1, "Sauter sur le toit", "Ramener la cabine à l'étage", "Attendre la fin du délestage"),
            Of("chat", "Un chat tout en haut du manguier", "Il sait monter, pas descendre", false, 2, "Secouer l'arbre", "Lui crier de sauter", "Monter à l'échelle avec du poisson"),
        };

        /// <summary>Pourquoi on a appelé les pompiers.</summary>
        public HelpKind BlazeKind => Id == "caniveau" ? HelpKind.Flood : Id == "ascenseur" || Id == "chat" ? HelpKind.Trapped : HelpKind.Fire;

        /// <summary>Les dossiers d'un avocat. Aucun ne rend la peine plus lourde.</summary>
        public static readonly IReadOnlyList<Case> Files = new[]
        {
            Of("premiere_fois", "Aucune arrestation avant celle-ci", "Le casier était vierge", false, 0, "Demander l'indulgence pour une première fois", "Accuser le policier", "Contester l'heure du rapport"),
            Of("reddition", "Il s'est rendu de lui-même", "La reddition est écrite au dossier", false, 1, "Dire qu'il n'était pas là", "Rappeler qu'il s'est rendu", "Demander un autre avocat"),
            Of("travail", "Un emploi régulier et un patron qui l'attend", "L'employeur a écrit une lettre", false, 2, "Parler de la météo", "Accuser un voisin", "Montrer la lettre de l'employeur"),
            Of("rapport", "Le rapport a deux heures différentes", "Une erreur dans le procès-verbal", false, 1, "Promettre de l'argent au juge", "Relever l'erreur du rapport", "Se taire"),
            Of("recidive", "Ce n'est pas la première fois", "Il a commencé à rembourser ses torts", false, 0, "Montrer ce qu'il a déjà réparé", "Dire que c'est un complot", "Crier plus fort que le juge"),
        };

        public static IReadOnlyList<Case> For(DutyKind duty) => duty == DutyKind.Repair ? Faults : duty == DutyKind.Law ? Files : duty == DutyKind.Fire ? Blazes : All;

        public static Case Find(string id)
        {
            foreach (IReadOnlyList<Case> list in new[] { All, Faults, Files, Blazes })
                foreach (Case known in list)
                    if (known.Id == id) return known;
            return null;
        }
    }

    /// <summary>Un appel, vu par celui qui y répond.</summary>
    public sealed class HelpCall
    {
        public string Id = "", ClientId = "", ClientName = "", CommuneId = "", CaseId = "";
        public HelpKind Kind;
        public HelpStep Step;
        public MapPoint Place;

        /// <summary>Heure du serveur où l'étape se termine ou expire, ou 0.</summary>
        public long Until;

        public void Write(PacketWriter packet) => packet.Add(Id).Add(ClientId).Add(ClientName).Add(CommuneId).Add(CaseId)
            .Add((byte)Kind).Add((byte)Step).Add(Place.X).Add(Place.Y).Add(Until);

        public static HelpCall Read(PacketReader packet) => new HelpCall
        {
            Id = packet.Text(), ClientId = packet.Text(), ClientName = packet.Text(), CommuneId = packet.Text(), CaseId = packet.Text(),
            Kind = (HelpKind)packet.Byte(), Step = (HelpStep)packet.Byte(), Place = new MapPoint(packet.Float(), packet.Float()), Until = packet.Long(),
        };
    }

    /// <summary>Le service d'un joueur : en cours ou non, appel proposé ou accepté, bilan du jour.</summary>
    public sealed class DutyState
    {
        public DutyKind Kind;
        public bool IsOn, HasCar;

        /// <summary>Jours de jeu de suspension restants.</summary>
        public byte SuspendedDays;

        /// <summary>Interventions et primes de la journée de jeu, puis contraventions sans motif.</summary>
        public byte Done, WrongFines;
        public int Earned;
        public HelpCall Call;

        /// <summary>Joueur menotté que l'on escorte, ou vide.</summary>
        public string EscortId = "";

        public void Write(PacketWriter packet)
        {
            packet.Add((byte)Kind).Add((byte)((IsOn ? 1 : 0) | (HasCar ? 2 : 0) | (Call != null ? 4 : 0))).Add(SuspendedDays).Add(Done).Add(WrongFines).Add(Earned).Add(EscortId);
            Call?.Write(packet);
        }

        public static DutyState Read(PacketReader packet)
        {
            var kind = (DutyKind)packet.Byte();
            byte flags = packet.Byte();
            return new DutyState
            {
                Kind = kind, IsOn = (flags & 1) != 0, HasCar = (flags & 2) != 0, SuspendedDays = packet.Byte(), Done = packet.Byte(), WrongFines = packet.Byte(),
                Earned = packet.Int(), EscortId = packet.Text(), Call = (flags & 4) != 0 ? HelpCall.Read(packet) : null,
            };
        }
    }

    public enum HelpPhase : byte { None, Searching, Coming, Here, Rating }

    /// <summary>Son propre appel, vu par celui qui a demandé de l'aide.</summary>
    public sealed class HelpStatus
    {
        public HelpPhase Phase;
        public HelpKind Kind;
        public string WorkerId = "", WorkerName = "";

        /// <summary>Accepté : on ne peut plus annuler.</summary>
        public bool IsAgreed;

        public void Write(PacketWriter packet) => packet.Add((byte)Phase).Add((byte)Kind).Add(WorkerId).Add(WorkerName).Add((byte)(IsAgreed ? 1 : 0));

        public static HelpStatus Read(PacketReader packet) =>
            new HelpStatus { Phase = (HelpPhase)packet.Byte(), Kind = (HelpKind)packet.Byte(), WorkerId = packet.Text(), WorkerName = packet.Text(), IsAgreed = packet.Byte() == 1 };
    }

    /// <summary>Une question posée par quelqu'un en service : montrer un papier, accepter un soin payant, une réparation, une peinture (Value = couleur) ou un avocat.</summary>
    public enum AskKind : byte { Paper, Care, Repair, Paint, Defence }

    public sealed class Asked
    {
        public AskKind Kind;
        public string FromId = "", FromName = "";

        /// <summary>Le papier (PaperKind), la couleur demandée, ou le prix.</summary>
        public int Value;
        public long Until;

        public void Write(PacketWriter packet) => packet.Add((byte)Kind).Add(FromId).Add(FromName).Add(Value).Add(Until);

        public static Asked Read(PacketReader packet) =>
            new Asked { Kind = (AskKind)packet.Byte(), FromId = packet.Text(), FromName = packet.Text(), Value = packet.Int(), Until = packet.Long() };
    }
}
