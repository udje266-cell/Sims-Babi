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
            public int x, y, rotation;
            public bool included;
        }

        [Serializable]
        public sealed class Wall
        {
            public int x, y;
            public bool vertical;
        }

        /// <summary>Le vrai logement, mis de côté pendant un séjour en résidence.</summary>
        [Serializable]
        public sealed class Place
        {
            public string communeId = "";
            public int housing, bill;
            public List<Item> furniture = new List<Item>();
            public List<Wall> walls = new List<Wall>();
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
            public bool isOpen, getsSalary, hasFront;
            public int balance, nextId = 1, questionDay, smallDeposits, frontDay, frontAmount, middlemanDay;
            public double openedAt, blockedUntil;
            public List<WaveEntry> history = new List<WaveEntry>();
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
        public Place main = new Place();
        public string handsetId = "";
        public List<SimCard> sims = new List<SimCard>();
        public int activeSim, freeDay;
        public int[] freeUsed = new int[3];
        public WaveState wave = new WaveState();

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
        public Tontine tontine;
        public float friendship;
        public string persona;
        public List<WishState> wishes = new List<WishState>();
        public string lastEventId, pendingEventId;
        public double nextEventAt, powerBackAt, eventExpiresAt;
        public float[] needs = new float[Needs.Count];

        public int cellX, cellY;
        /// <summary>Absence en cours : "", "travail" ou l'identifiant d'une activité.</summary>
        public string away = "";
        public float awayMinutes;

        public List<Item> furniture = new List<Item>();
        public List<Wall> walls = new List<Wall>();
    }
}
