using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Partie enregistrée. Champs publics simples, lisibles par JsonUtility.</summary>
    [Serializable]
    public sealed class SaveData
    {
        [Serializable]
        public sealed class Item
        {
            public string id;
            public int x, y, level, rotation;
            public bool included, broken;

            /// <summary>Écran allumé.</summary>
            public bool on;

            /// <summary>Couleur choisie (Furniture.Shade).</summary>
            public int shade;
            public Cell At() => new Cell(x, y, level);
        }

        [Serializable]
        public sealed class Wall
        {
            public int x, y, level;
            public bool vertical;

            /// <summary>WallKind, puis rangs dans Finish : l'ouverture et la peinture de chaque côté.</summary>
            public int kind, style, paintA, paintB;
        }

        [Serializable]
        public sealed class Floor
        {
            public int x, y, level, style;
        }

        /// <summary>Le vrai logement, mis de côté pendant un séjour en résidence.</summary>
        [Serializable]
        public sealed class Place
        {
            public string communeId = "";
            public int housing, bill, parts;
            public List<Item> furniture = new List<Item>();
            public List<Wall> walls = new List<Wall>();
            public List<Floor> floors = new List<Floor>();
            public int roof, stairs, lift, lowestLevel, highestLevel;
        }

        [Serializable]
        public sealed class WishState
        {
            public string id;
            public int done;
        }

        [Serializable]
        public sealed class FeelingState
        {
            public string id;

            /// <summary>Minutes de jeu qui restent.</summary>
            public float minutes;
        }

        /// <summary>Relation avec un voisin (voir Bond). Un souvenir = rang du sujet fois deux, plus 1 s'il est bon.</summary>
        [Serializable]
        public sealed class BondState
        {
            public string id;
            public float friendship;
            public int known, calmDay, invitedDay = -1, saidDay = -1, said;
            public bool hasMet;
            public List<int> memories = new List<int>();
        }

        /// <summary>La vie du quartier (voir Quarter). Les voisins, les métiers et les causes de dispute y sont par leur rang.</summary>
        [Serializable]
        public sealed class QuarterState
        {
            public int[] trades = { }, tradeDays = { }, spouses = { }, ties = { };
            public List<FeudState> feuds = new List<FeudState>();
            public List<NewsState> news = new List<NewsState>();
            public int groom = -1, bride = -1, weddingDay, lastWeddingDay, away, unread, crossedDay = -1, askA = -1, askB = -1, askReason, askDay;
        }

        [Serializable]
        public sealed class FeudState
        {
            public int a, b, reason;
        }

        [Serializable]
        public sealed class NewsState
        {
            public int day, kind, a, b, detail;
        }

        /// <summary>Ceux qui habitent avec le joueur (voir Household). « who » : rang d'un voisin, ou 100 et plus pour un parent.</summary>
        [Serializable]
        public sealed class HouseholdState
        {
            public List<HousemateState> mates = new List<HousemateState>();
            public int dishes, asker = -1, askDay, refused = -1, refusedDay = -1;
            public string flatmateId = "", flatmateName = "";
        }

        /// <summary>L'histoire d'amour (voir Love). Le droit d'y jouer n'est pas ici : il est dans le compte.</summary>
        [Serializable]
        public sealed class LoveState
        {
            /// <summary>Un nombre par voisin.</summary>
            public float[] hearts = new float[0];
            public int[] outings = new int[0], askedDay = new int[0], actDay = new int[0], acts = new int[0];
            public int partner = -1, stage, since, careDay, weddingDay, former = -1, coolUntil, dateWith = -1, sceneWith = -1, datePlace, quarrel = -1;
            public bool isSceneDone;
        }

        [Serializable]
        public sealed class HousemateState
        {
            public int who, since, leaves = -1, missed, choreDay = -1;
            public bool ownChoice;
            public float spirit;
            public float[] needs = new float[Needs.Count];
        }

        /// <summary>Les enfants, celui que l'on attend, et ce qu'il reste à raconter (voir Family).</summary>
        [Serializable]
        public sealed class FamilyState
        {
            public List<ChildState> children = new List<ChildState>();
            public bool isExpecting, hasNanny;
            public int expectedOrigin, expectedStage, told = -1, cousin = -1, cousinDay = -6, askedDay = -1, fussDay = -3, nannyDay = -1;
            public double expectedMinutes;
            public List<int> stories = new List<int>();
        }

        [Serializable]
        public sealed class ChildState
        {
            public int slot, stage, origin, homework, schoolDay = -1, schoolDays, praiseDay = -1, scoldDay = -1, due;
            public byte look;
            public string name = "", traits = "";
            public bool isGirl, isNamed, isPrivate;
            public double minutes;
            public float closeness = 50f, grade = 12f;
            public int[] cares = new int[5];
            public float[] needs = new float[Needs.Count];
        }

        /// <summary>Compte La Vague (voir Wave).</summary>
        [Serializable]
        public sealed class WaveState
        {
            public bool isOpen, getsSalary, hasFront, hasDesk;
            public int deskServed, deskTrust = 50, deskEarned;
            public long balance;
            public int best, nextId = 1, questionDay, smallDeposits, frontDay, frontAmount, middlemanDay;

            /// <summary>Dépôts honnêtes du jour, et la somme dont l'agent attend l'explication ; 0 sans question.</summary>
            public int cleanDay, cleanDeposits, askedAmount;
            public bool isAskedOfIllegal;
            public double openedAt, blockedUntil;
            public List<WaveEntry> history = new List<WaveEntry>();
        }

        /// <summary>Permis et voiture (voir Garage).</summary>
        [Serializable]
        public sealed class GarageState
        {
            public bool hasLicence, isLent, hasMotor;
            public int examStep, mistakes, examSeed, color;
            public string car = "";

            /// <summary>La commune d'un woro-woro, ou vide.</summary>
            public string lineCommuneId = "";
            public float fuel, wear, kilometers;

            /// <summary>Achetée d'occasion, puis le crédit : reste dû, mensualité, mois restants et mois impayés.</summary>
            public bool isUsed;
            public int loanLeft, loanPayment, loanMonths, loanMissed;

            /// <summary>Fin de la location, en minutes de jeu, ou 0 pour une voiture à soi.</summary>
            public double rentedUntil;

            /// <summary>Courses et livraisons faites, somme des étoiles et nombre de notes.</summary>
            public int rides, deliveries, stars, rated;

            /// <summary>Ses autres véhicules. Celui du dessus est le dernier conduit.</summary>
            public List<CarState> others = new List<CarState>();
        }

        /// <summary>Un véhicule qui n'est pas celui que l'on conduit en ce moment (voir GarageState).</summary>
        [Serializable]
        public sealed class CarState
        {
            public string car = "", lineCommuneId = "";
            public int color, loanLeft, loanPayment, loanMonths, loanMissed;
            public float fuel, wear, kilometers;
            public bool isUsed, isLent;
            public double rentedUntil;
        }

        /// <summary>À augmenter si le format change de façon incompatible.</summary>
        public const int CurrentVersion = 2;

        /// <summary>1 : le mois durait sept jours de jeu. À partir de 2, GameClock.DaysPerMonth.</summary>
        public int version = CurrentVersion;
        public string cityId;
        public string playerName;

        /// <summary>Apparence choisie, interprétée par l'affichage.</summary>
        public int outfit, skin, hair, shirt;

        public double totalMinutes;
        public int money, provisions;

        /// <summary>Part du liquide gagnée illégalement.</summary>
        public int dirtyMoney;

        /// <summary>D'où vient le liquide honnête, dans l'ordre de CashOrigin. Le téléphone ne le reçoit pas.</summary>
        public int[] cashOrigins = new int[4];

        /// <summary>Les trois traits, séparés par des virgules, ou vide tant qu'ils ne sont pas choisis (voir Traits).</summary>
        public string traits = "";
        /// <summary>Le personnage ne fait rien de lui-même, sauf en cas de besoin pressant.</summary>
        public bool isPassive;
        public List<FeelingState> feelings = new List<FeelingState>();
        public int workBonus;

        /// <summary>Tâches faites en personne au travail, dans la journée en cours.</summary>
        public int tasksDone;

        /// <summary>Missions réussies à cet échelon, vers la prochaine promotion (voir Promotion).</summary>
        public int merits;

        /// <summary>Le rêve en cours ou vide, où en sont ses trois pas, ceux déjà vécus, puis le bonheur et ses avantages (voir Dreams).</summary>
        public string dream = "";
        public int[] dreamSteps = new int[Dream.StepCount];
        public List<string> dreamsLived = new List<string>(), perks = new List<string>();
        public int joy, treatDay = -1;

        /// <summary>Reste d'une vente, sans place pour le porter ni compte La Vague.</summary>
        public int waitingCash;
        /// <summary>Porte ouverte aux amis, puis lit et douche prêtés.</summary>
        public bool homeOpen = true, lendsBedAndShower;
        /// <summary>Logement acheté et son prix, puis fin du séjour en résidence ou 0 (voir Estate).</summary>
        public bool isOwner;
        public int homePrice;

        /// <summary>Adresse du logement et du terrain dans une cité ou un quartier (Lot.Id), ou vide.</summary>
        public string homeLot = "", siteLot = "";

        /// <summary>Parcelle choisie dans la rue, plus un ; 0 si aucune.</summary>
        public int homePlot;
        public double stayUntil;

        /// <summary>Le bien d'un joueur où l'on habite (Property.Id), comme locataire ou comme propriétaire ; puis l'hôtel d'un joueur où l'on dort. Vides sinon.</summary>
        public string homeProperty = "", stayProperty = "";
        /// <summary>Terrain et chantier (voir Land).</summary>
        public string siteCommuneId = "";
        public int siteHousing, siteStage;
        public double worksUntil;
        /// <summary>Niveaux et équipements de la maison, puis l'agrandissement en cours et sa fin (voir Mansions).</summary>
        public int homeParts, extension;
        public double extensionUntil;
        public Place main = new Place();
        public string handsetId = "";
        public List<SimCard> sims = new List<SimCard>();
        public int activeSim, freeDay;
        public int[] freeUsed = new int[3];
        public WaveState wave = new WaveState();
        public GarageState garage = new GarageState();

        /// <summary>Les commerces du joueur, et s'il a le droit d'en acheter (voir Businesses).</summary>
        public bool hasBusinesses;
        public List<Business> businesses = new List<Business>();

        /// <summary>Courses pas encore rangées et derniers reçus (voir Bag).</summary>
        public List<BagItem> bag = new List<BagItem>(), trunk = new List<BagItem>(), shelf = new List<BagItem>();

        /// <summary>Vêtements possédés (voir Garment).</summary>
        public List<string> closet = new List<string>();
        public List<Receipt> receipts = new List<Receipt>();

        /// <summary>Commandes UriEx en route, meubles livrés pas encore posés, et numéro de la dernière commande payée (voir OnlineOrders).</summary>
        public List<OnlineOrder> orders = new List<OnlineOrder>();
        public List<string> boxes = new List<string>();
        public int lastOrder;

        /// <summary>Colis arrivés, encore devant la porte ; et vrai si le premier est dans ses bras.</summary>
        public List<OnlineOrder> parcels = new List<OnlineOrder>();
        public bool holdsParcel;

        /// <summary>Ses assiettes, pleines ou sales (voir Meals).</summary>
        public List<Plate> plates = new List<Plate>();

        /// <summary>Niveau (Education) dans chaque filière, puis la filière en cours, ou -1.</summary>
        public int[] diplomas = new int[StudyField.All.Count];
        public int studyField = -1, lessonsDone;
        /// <summary>Les questions du cours (voir LessonQuiz).</summary>
        public int lessonState, lessonMistakes, lessonSeed;
        public bool lessonAttended;
        public float gas;
        public string communeId;
        public int housing, rent, deposit, debt, unpaidMonths, monthsPaid;
        public string jobId;
        public int jobLevel, daysWorked, unpaidPay, lastWorkDay, lastGuestDay;

        /// <summary>Recherche et prison (voir Law) ; lastExamDay = dernier concours passé.</summary>
        public int wanted, arrests, recordUntilDay, lastCrimeDay, lastExamDay = -1;
        public float clues;

        /// <summary>Vol subi, et plainte en cours (voir Law).</summary>
        public int stolen, complaintDay, complaintAmount, lastAccusationDay = -1;
        /// <summary>Jour où il pourra de nouveau s'en prendre à un distributeur.</summary>
        public int nextRobberyDay;
        public double jailUntil;

        /// <summary>Un avocat a déjà plaidé pour cette peine, et la baisse obtenue sur la caution, en pour cent.</summary>
        public bool wasDefended;
        public int bailCut;

        /// <summary>Temps passé la faim à zéro, puis dette, part payée et écran du réveil (voir Hospital).</summary>
        public float hungryMinutes;
        public int hospitalDebt, hospitalPaid;
        public bool isWakingUp;
        public Tontine tontine;

        /// <summary>L'unique jauge du quartier, avant les huit voisins ; elle ne sert plus qu'à reprendre une ancienne partie.</summary>
        public float friendship;
        public List<BondState> bonds = new List<BondState>();
        public QuarterState quarter = new QuarterState();
        public HouseholdState household = new HouseholdState();
        public LoveState love = new LoveState();
        public FamilyState family = new FamilyState();
        public string persona;
        public List<WishState> wishes = new List<WishState>();
        public string lastEventId, pendingEventId;
        public double nextEventAt, eventExpiresAt;

        /// <summary>Dernier jour où un délestage a été annoncé.</summary>
        public int blackoutDay = -1;
        public float[] needs = new float[Needs.Count];

        /// <summary>Points de chaque compétence (voir Skills), et la canne à pêche.</summary>
        public int[] skills = new int[Skills.Count];
        public bool hasRod;

        /// <summary>Ses œuvres et sa notoriété (voir Arts).</summary>
        public ArtsState arts = new ArtsState();

        /// <summary>Loyer, électricité et eau des derniers mois.</summary>
        public List<HomeBill> bills = new List<HomeBill>();

        /// <summary>Bac potager (voir Garden).</summary>
        public string cropId = "";
        public int cropDays, cropCare, wateredDay = -1;

        public int cellX, cellY, cellLevel;
        /// <summary>Absence en cours : "", "travail" ou l'identifiant d'une activité.</summary>
        public string away = "";
        public float awayMinutes;
        /// <summary>Voisin retrouvé au maquis, ou vide.</summary>
        public string awayWith = "";

        public List<Item> furniture = new List<Item>();
        public List<Wall> walls = new List<Wall>();
        public List<Floor> floors = new List<Floor>();

        /// <summary>Le toit, puis les travaux que l'on peut annuler ou refaire ; ces deux-là ne servent qu'au téléphone.</summary>
        public int roof, stairs, lift, undoCount, redoCount;

        /// <summary>Niveaux construits : 0 et 0 pour une maison de plain-pied, -1 et 1 avec un sous-sol et un étage.</summary>
        public int lowestLevel, highestLevel;
    }
}
