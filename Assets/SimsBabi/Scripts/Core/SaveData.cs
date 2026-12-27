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

        /// <summary>Compte La Vague (voir Wave).</summary>
        [Serializable]
        public sealed class WaveState
        {
            public bool isOpen, getsSalary, hasFront, hasDesk;
            public int deskServed, deskTrust = 50, deskEarned;
            /// <summary>Part du solde reçue d'autres joueurs.</summary>
            public int gifts;
            public int balance, best, nextId = 1, questionDay, smallDeposits, frontDay, frontAmount, middlemanDay;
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
        }

        /// <summary>À augmenter si le format change de façon incompatible.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string cityId;
        public string playerName;

        /// <summary>Apparence choisie, interprétée par l'affichage.</summary>
        public int outfit, skin, hair, shirt;

        public double totalMinutes;
        public int money, provisions;

        /// <summary>Part du liquide gagnée illégalement.</summary>
        public int dirtyMoney;

        /// <summary>Gagné, mais sans place pour le porter.</summary>
        public int waitingCash;
        /// <summary>Porte ouverte aux amis, puis lit et douche prêtés.</summary>
        public bool homeOpen = true, lendsBedAndShower;
        /// <summary>Logement acheté et son prix, puis fin du séjour en résidence ou 0 (voir Estate).</summary>
        public bool isOwner;
        public int homePrice;
        public double stayUntil;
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
        public List<BagItem> bag = new List<BagItem>();

        /// <summary>Vêtements possédés (voir Garment).</summary>
        public List<string> closet = new List<string>();
        public List<Receipt> receipts = new List<Receipt>();

        /// <summary>Niveau (Education) dans chaque filière, puis la filière en cours, ou -1.</summary>
        public int[] diplomas = new int[StudyField.All.Count];
        public int studyField = -1, lessonsDone;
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
        public double jailUntil;

        /// <summary>Temps passé la faim à zéro, puis dette, part payée et écran du réveil (voir Hospital).</summary>
        public float hungryMinutes;
        public int hospitalDebt, hospitalPaid;
        public bool isWakingUp;
        public Tontine tontine;
        public float friendship;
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

        /// <summary>Bac potager (voir Garden).</summary>
        public string cropId = "";
        public int cropDays, cropCare, wateredDay = -1;

        public int cellX, cellY, cellLevel;
        /// <summary>Absence en cours : "", "travail" ou l'identifiant d'une activité.</summary>
        public string away = "";
        public float awayMinutes;

        public List<Item> furniture = new List<Item>();
        public List<Wall> walls = new List<Wall>();
        public List<Floor> floors = new List<Floor>();

        /// <summary>Le toit, puis les travaux que l'on peut annuler ou refaire ; ces deux-là ne servent qu'au téléphone.</summary>
        public int roof, stairs, lift, undoCount, redoCount;

        /// <summary>Niveaux construits : 0 et 0 pour une maison de plain-pied, -1 et 1 avec un sous-sol et un étage.</summary>
        public int lowestLevel, highestLevel;
    }
}
