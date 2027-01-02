using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>État complet de la partie. Aucune dépendance à Unity.</summary>
    public sealed partial class World
    {
        public const int WallPrice = 5000;
        public const int GasPrice = 5200;
        public const int MaxUnpaidMonths = 2;

        const float MaxStepMinutes = 0.25f;
        const double EventMinutes = 6 * 60;
        const float MealsPerGasBottle = 20f;
        const int GasLowPercent = 1;
        const int WaterBill = 4000;
        const int PowerBaseBill = 4000;
        const int PowerBillPerDevice = 2500;
        internal const int WorkDaysPerRaise = 70;
        const float GuestArrives = 18f, GuestLeaves = 20.5f;
        const double InvitedMinutes = 150;
        const float TableSocialPerHour = 60f, TableFunPerHour = 25f, SharedGestureSocial = 8f;

        readonly List<Furniture> furniture = new List<Furniture>();
        readonly List<SimAgent> sims = new List<SimAgent>();
        readonly List<ActiveWish> wishes = new List<ActiveWish>();
        /// <summary>Diplôme obtenu dans chaque filière, dans l'ordre de StudyField.All.</summary>
        readonly Education[] levels = new Education[StudyField.All.Count];
        string lastEventId;
        double nextEventAt;
        double eventExpiresAt;
        bool isOnline = true;
        int blackoutDay = -1;
        float gas = 1f;
        int unpaidPay;
        int lastDay;
        int lastGuestDay;
        double guestLeavesAt;
        int lastExamDay = -1;
        int money;

        public City City { get; }
        public GameClock Clock { get; private set; } = new GameClock();
        public Random Random { get; }
        public HouseGrid Grid { get; private set; }
        public SimAgent Player { get; private set; }
        public SimAgent Guest { get; private set; }

        /// <summary>Argent liquide. L'argent illégal est dépensé en premier : on évite de le garder sur soi.</summary>
        public int Money
        {
            get => money;
            private set
            {
                if (value < money) DirtyMoney = Math.Max(0, DirtyMoney - (money - value));
                money = value;
            }
        }

        /// <summary>Part du liquide que l'on ne peut pas justifier.</summary>
        public int DirtyMoney { get; private set; }

        /// <summary>Tout ce que le joueur peut dépenser là où La Vague est acceptée.</summary>
        /// <summary>Tout ce qu'il a, à afficher ; Funds s'arrête à ce qu'un prix peut atteindre.</summary>
        public long Wealth => Money + (Wave.IsBlocked ? 0L : Wave.Total);

        public int Funds => Francs.Sum(Money, Wave.IsBlocked ? 0 : Wave.Balance);
        public int Provisions { get; private set; }

        /// <summary>Ce que le joueur porte sur lui.</summary>
        public Bag Bag { get; }
        public Closet Closet { get; } = new Closet();

        /// <summary>Ce qu'il a commandé sur UriEx.</summary>
        public OnlineOrders Orders { get; }

        /// <summary>Ses livres, ses toiles et sa notoriété.</summary>
        public Arts Arts { get; }
        public int GasPercent => (int)Math.Ceiling(gas * 100f);

        /// <summary>Le plus haut diplôme, toutes filières confondues.</summary>
        public Education Education
        {
            get
            {
                Education best = Education.Bac;
                foreach (Education level in levels)
                    if (level > best) best = level;
                return best;
            }
        }

        public Education LevelIn(StudyField field) => levels[field.Index];

        /// <summary>Diplôme en préparation, ou null si le joueur n'est pas inscrit à l'université.</summary>
        public Degree Study { get; private set; }
        public StudyField StudyField { get; private set; }

        /// <summary>Cours déjà suivis pour ce diplôme.</summary>
        public int LessonsDone { get; private set; }

        /// <summary>Les questions du cours, posées dès qu'il part à l'université.</summary>
        public LessonQuiz Quiz { get; }
        public Commune Commune { get; private set; }
        public HousingType Housing { get; private set; }

        /// <summary>Niveaux et équipements du logement actuel ; rien de tout ça avant la villa basse.</summary>
        public HomeParts Parts { get; private set; }

        /// <summary>Loyer mensuel ; 0 quand on est hébergé par la famille.</summary>
        public int Rent { get; private set; }
        public int Deposit { get; private set; }
        public int UnpaidMonths { get; private set; }
        public int Debt { get; private set; }
        public int MonthsPaid { get; private set; }

        public Job Job { get; private set; }
        public int JobLevel { get; private set; } = 1;
        /// <summary>Missions réussies à cet échelon, vers le suivant (voir Promotion).</summary>
        public int Merits { get; private set; }
        /// <summary>Sanction d'un policier : un échelon de moins, salaire compris, et tout à refaire pour remonter.</summary>
        public void LoseGrade()
        {
            JobLevel = Math.Max(1, JobLevel - 1);
            Merits = 0;
        }
        public int DaysWorked { get; private set; }
        /// <summary>Recherche, prison et casier.</summary>
        public Law Law { get; }
        /// <summary>La faim qui dure, l'hôpital et ce qu'on lui doit.</summary>
        public Hospital Hospital { get; }
        public Garage Garage { get; }
        public Businesses Businesses { get; }
        public Skills Skills { get; }
        public Pastimes Pastimes { get; }

        /// <summary>Le plat cuisiné, les assiettes sur la table et la vaisselle.</summary>
        public Meals Meals { get; }
        public Repairs Repairs { get; }
        public Garden Garden { get; }
        public Phone Phone { get; }

        /// <summary>Compte de paiement, ouvert avec la première puce.</summary>
        public Wave Wave { get; }
        public Tontine Tontine { get; private set; } = new Tontine();

        /// <summary>Les huit voisins et l'histoire du joueur avec chacun.</summary>
        public Neighbours Neighbours { get; }

        /// <summary>Ce que les voisins vivent entre eux : leurs journées, leurs métiers, leurs disputes et leurs mariages.</summary>
        public Quarter Quarter { get; }

        /// <summary>Ceux qui habitent avec le joueur.</summary>
        public Household Household { get; }

        /// <summary>L'amour ; fermé tant que le serveur ne l'ouvre pas (voir Love).</summary>
        public Love Love { get; }

        /// <summary>Les enfants du joueur.</summary>
        public Family Family { get; }

        /// <summary>Quelqu'un d'autre est dans la maison en ce moment.</summary>
        internal bool HasCompany => sims.Exists(sim => sim != Player && sim.IsHome);

        /// <summary>Caractère choisi à la création.</summary>
        public Persona Persona { get; private set; }

        /// <summary>Trois traits choisis une fois pour toutes, et ce que le personnage ressent.</summary>
        public Traits Traits { get; } = new Traits();
        public Feelings Feelings { get; }

        /// <summary>Son rêve de vie, son bonheur et les avantages qu'il en a tirés.</summary>
        public Dreams Dreams { get; }

        /// <summary>Vrai s'il suit ses goûts quand le joueur ne demande rien. Sinon, il ne s'occupe que des besoins pressants.</summary>
        public bool IsFree { get; private set; } = true;

        /// <summary>Vrai tant que le joueur est connecté.</summary>
        internal bool IsPlaying => isOnline;

        /// <summary>Prime de bonne humeur de la journée de travail en cours, en pour cent.</summary>
        int workBonus;

        /// <summary>Souhaits en cours, quatre au plus.</summary>
        public IReadOnlyList<ActiveWish> Wishes => wishes;

        /// <summary>Événement qui attend une réponse ; sans réponse, le choix gratuit s'applique.</summary>
        public LifeEvent PendingEvent { get; private set; }

        /// <summary>Vrai quand le joueur est dans la rue : son habitant n'agit plus dans la maison.</summary>
        public bool IsOutside { get; private set; }

        /// <summary>Augmente quand le logement, un meuble ou un mur change.</summary>
        public int HomeVersion { get; private set; }

        /// <summary>Augmente quand un habitant change d'occupation ou de trajet.</summary>
        public int PoseVersion { get; internal set; }

        public bool HasHome => Commune != null;
        public bool HasPower => !IsPowerCutForDebt && !IsBlackout;

        /// <summary>Délestage dans toute la commune.</summary>
        public bool IsBlackout => HasHome && PowerGrid.IsCut(Commune, Clock.TotalMinutes);

        /// <summary>On n'expulse pas un propriétaire : on lui coupe le courant jusqu'au paiement.</summary>
        public bool IsPowerCutForDebt => !IsStaying && (IsOwner && UnpaidMonths >= MaxUnpaidMonths || LateMonths(BillKind.Power) >= MaxUnpaidMonths);
        public IReadOnlyList<Furniture> Furniture => furniture;
        public IReadOnlyList<SimAgent> Sims => sims;

        public event Action<Furniture> FurnitureAdded;
        public event Action<Furniture> FurnitureRemoved;
        public event Action WallsChanged;
        public event Action SimsChanged;
        public event Action HomeChanged;
        public event Action<string> Message;

        /// <param name="now">Heure commune du jeu, en minutes (voir SharedTime).</param>
        /// <param name="start">Autre point de départ, pour les tests.</param>
        public World(City city, string playerName, int seed, double now = 9 * 60, string personaId = "", StartPoint start = null)
        {
            start = start ?? StartPoint.Default;
            Persona = Persona.Find(personaId);
            City = city;
            Clock = new GameClock(now);
            Random = new Random(seed);
            Feelings = new Feelings(this);
            Dreams = new Dreams(this);
            Neighbours = new Neighbours(this);
            Quarter = new Quarter(this, seed);
            Household = new Household(this, seed);
            Love = new Love(this, seed);
            Family = new Family(this, seed);
            Phone = new Phone(this);
            Wave = new Wave(this);
            Bag = new Bag(this);
            Orders = new OnlineOrders(this);
            Arts = new Arts(this);
            Money = start.Money;
            for (int i = 0; i < levels.Length; i++) levels[i] = start.Education;
            Grid = new HouseGrid(HomeTemplate.LotWidth, HomeTemplate.LotHeight);
            Player = new SimAgent(this, playerName, HomeTemplate.Entrance, false);
            Law = new Law(this);
            Hospital = new Hospital(this);
            Quiz = new LessonQuiz(this);
            Garage = new Garage(this);
            Businesses = new Businesses(this);
            Skills = new Skills(this);
            Pastimes = new Pastimes(this);
            Meals = new Meals(this);
            Repairs = new Repairs(this);
            Garden = new Garden(this);
            sims.Add(Player);
            lastDay = Clock.Day;
            ScheduleNextEvent();
        }

        // ---------------------------------------------------------------- Temps

        /// <summary>
        /// Rattrape l'heure commune. Hors ligne, la vie continue (sommeil, repas, travail, loyers),
        /// mais aucun événement ne tombe et personne n'est expulsé en son absence.
        /// </summary>
        public void AdvanceTo(double now, bool online)
        {
            isOnline = online;
            Tick((float)Math.Max(0.0, now - Clock.TotalMinutes));
        }

        public void Tick(float minutes)
        {
            // Petits pas fixes : le résultat ne dépend pas de la fréquence d'appel.
            while (minutes > 0f)
            {
                float step = Math.Min(minutes, MaxStepMinutes);
                minutes -= step;
                double before = Clock.TotalMinutes;
                Clock.Advance(step);
                Law.Tick(before);
                Feelings.Tick(step);
                UpdateWorks();
                UpdateExtension();
                Garage.CheckMotor();
                Businesses.Tick(isOnline);
                if (HasHome) Live(step);
                else
                {
                    lastDay = Clock.Day;
                    Household.Tick();
                    Family.Tick(step);
                }
                Hospital.Tick(step, isOnline);
                Orders.Tick();
                Meals.Tick();
                Arts.Tick();
            }
        }

        void Live(float step)
        {
            for (int i = sims.Count - 1; i >= 0; i--) sims[i].Tick(step);
            UpdateStay();
            Household.Tick();
            Family.Tick(step);
            // Fin d'un séjour sans logement où rentrer.
            if (!HasHome) return;
            UpdateWork();
            UpdateGuest();
            UpdateWishes();
            if (Clock.Day != lastDay)
            {
                lastDay = Clock.Day;
                Law.NewDay(isOnline);
                Wave.NewDay();
                if (isOnline && !IsStaying) Repairs.NewDay(blackoutDay == Clock.Day - 1);
                Neighbours.NewDay();
                Quarter.NewDay(isOnline);
                Household.NewDay(isOnline);
                Love.NewDay(isOnline);
                Family.NewDay(isOnline);
                Arts.NewDay();
                if (Garden.Crop != null && !Owns(Garden.FurnitureId)) Garden.Clear();
                // Le salaire d'abord : il aide à payer le loyer du même jour.
                if (Clock.IsPayday) ReceiveSalary();
                if (Clock.DayOfMonth == 0) CloseMonth();
                UpdateBills();
                if (UnpaidMonths > 0) Inspire("factures");
            }
            if (isOnline) Quarter.TellAbsence();
            if (PendingEvent != null)
            {
                // Le temps n'attend pas : sans réponse, le choix gratuit s'applique.
                if (Clock.TotalMinutes >= eventExpiresAt)
                    Answer(Array.Find(PendingEvent.Choices, choice => choice.Cost == 0));
            }
            else if (isOnline && !Law.IsJailed && IsBlackout && blackoutDay != Clock.Day) TellBlackout();
            else if (isOnline && !Law.IsJailed && IsAvailable && (Quarter.Pending() ?? Household.Pending() ?? Family.Pending()) is LifeEvent quarterEvent) StartEvent(quarterEvent);
            else if (isOnline && !Law.IsJailed && Love.Pending() is LifeEvent loveEvent) StartEvent(loveEvent);
            else if (isOnline && !Law.IsJailed && Clock.TotalMinutes >= nextEventAt) TryStartEvent();
        }

        // ---------------------------------------------------------------- Souhaits

        void UpdateWishes()
        {
            string gone = null;
            for (int i = wishes.Count - 1; i >= 0; i--)
            {
                ActiveWish active = wishes[i];
                Wish wish = active.Wish;
                if (wish.Measure != null) active.Done = Math.Min(wish.Target, wish.Measure(this));
                bool isOver = wish.IsBorn && wish.CanCome != null && !wish.CanCome(this);
                if (active.Done < wish.Target && !isOver) continue;
                wishes.RemoveAt(i);
                gone = wish.Id;
                // L'affaire s'est réglée sans lui : le souhait s'en va, sans récompense.
                if (active.Done < wish.Target) continue;
                if (wish.Reward > 0) Earn(wish.Reward);
                Dreams.Gain(wish.Joy);
                Player.Needs[NeedType.Fun] += Wish.MoralGain;
                Feelings.Feel("reve");
                Notify($"Souhait réalisé : {wish.Text}. +{wish.Joy} bonheur{(wish.Reward > 0 ? $" et {wish.Reward} F" : "")}.");
            }
            FillWishes(gone);
            Dreams.Update();
        }

        /// <summary>Un événement fait naître un souhait : il passe devant, à la place du souhait ordinaire le moins avancé.</summary>
        internal void Inspire(string id)
        {
            Wish wish = Wish.Find(id);
            if (!isOnline || wish.CanCome != null && !wish.CanCome(this)) return;
            if (wishes.Exists(active => active.Wish == wish) || wishes.FindAll(active => active.Wish.IsBorn).Count >= Wish.MaxBorn) return;
            if (wishes.Count >= Wish.MaxActive)
            {
                ActiveWish least = null;
                foreach (ActiveWish active in wishes)
                    if (!active.Wish.IsBorn && !active.Wish.ComesFirst && (least == null || active.Share < least.Share)) least = active;
                if (least == null) return;
                wishes.Remove(least);
            }
            wishes.Insert(0, new ActiveWish { Wish = wish });
        }

        /// <summary>Un appareil ne marche plus à la maison.</summary>
        internal bool HasBreakdown => furniture.Exists(item => item.IsBroken);

        void FillWishes(string avoid)
        {
            while (wishes.Count < Wish.MaxActive)
            {
                Wish next = Wish.Pick(this, avoid);
                if (next == null) return;
                wishes.Add(new ActiveWish { Wish = next });
            }
        }

        /// <summary>Annonce une action qui peut faire avancer un souhait ou donner une émotion.</summary>
        public void Report(string deed, int amount = 1)
        {
            foreach (ActiveWish active in wishes)
                if (active.Wish.Deed == deed) active.Done = Math.Min(active.Wish.Target, active.Done + amount);
            Dreams.OnDeed(deed, amount);
            // En dernier : une émotion peut faire naître un souhait, que cette action-ci ne doit pas faire avancer.
            Feelings.OnDeed(deed);
        }

        /// <summary>Abandonne un souhait ; un autre prend sa place. « Trouver un travail » reste tant qu'il n'y a pas de travail.</summary>
        public void DropWish(string id)
        {
            int index = wishes.FindIndex(active => active.Wish.Id == id && !active.Wish.ComesFirst);
            if (index < 0) return;
            wishes.RemoveAt(index);
            FillWishes(id);
        }

        // ---------------------------------------------------------------- Caractère

        /// <summary>Choisit les trois traits, une seule fois. Faux si la liste ne va pas ou s'ils sont déjà choisis.</summary>
        /// <param name="ids">Identifiants séparés par des virgules.</param>
        public bool ChooseTraits(string ids)
        {
            List<Trait> traits = Traits.AreChosen ? null : Traits.Parse(ids);
            if (traits == null) return false;
            Traits.Set(traits);
            return true;
        }

        public void SetFree(bool isFree) => IsFree = isFree;

        void ScheduleNextEvent() =>
            nextEventAt = Clock.TotalMinutes + GameClock.MinutesPerDay * (0.8 + Random.NextDouble());

        internal bool IsAvailable => Player.State != SimState.Away && !Player.IsAsleep;

        void TryStartEvent()
        {
            float hour = Clock.HourOfDay;
            if (hour < 8f || hour > 21f || !IsAvailable) return;
            StartEvent(LifeEvents.Pick(this, lastEventId));
        }

        /// <summary>Une fois par coupure, à ceux qui sont chez eux et réveillés.</summary>
        void TellBlackout()
        {
            if (Player.State == SimState.Away || Player.IsAsleep || IsOutside) return;
            blackoutDay = Clock.Day;
            StartEvent(LifeEvents.Find("delestage"));
        }

        internal void StartEvent(LifeEvent lifeEvent)
        {
            PendingEvent = lifeEvent;
            eventExpiresAt = Clock.TotalMinutes + EventMinutes;
            lastEventId = lifeEvent.Id;
            lifeEvent.OnStart?.Invoke(this);
        }

        /// <summary>Applique un choix. Renvoie faux si l'argent manque.</summary>
        public bool Answer(EventChoice choice)
        {
            if (PendingEvent == null || !TrySpend(choice.Cost)) return false;
            Needs needs = Player.Needs;
            needs[NeedType.Hunger] += choice.Hunger;
            needs[NeedType.Energy] += choice.Energy;
            needs[NeedType.Hygiene] += choice.Hygiene;
            needs[NeedType.Fun] += choice.Fun;
            needs[NeedType.Social] += choice.Social;
            Provisions += choice.Provisions;
            // Avant l'effet : une fois mariés ou réconciliés, il ne saurait plus de qui l'on parle.
            string result = Quarter.Fill(choice.Result);
            choice.Effect?.Invoke(this);
            PendingEvent = null;
            ScheduleNextEvent();
            if (result.Length > 0) Notify(result);
            return true;
        }

        /// <summary>L'événement ouvert n'a plus de sens : il se ferme sans réponse.</summary>
        internal void CloseEvent(Predicate<string> match)
        {
            if (PendingEvent == null || !match(PendingEvent.Id)) return;
            PendingEvent = null;
            ScheduleNextEvent();
        }

        public void SetOutside(bool outside)
        {
            if (IsOutside == outside) return;
            IsOutside = outside;
            PoseVersion++;
            if (outside) RemoveGuest();
            if (Player.State == SimState.Away) return;
            Player.Teleport(HomeTemplate.Entrance);
        }


        // ---------------------------------------------------------------- Logement

        /// <summary>Argent disponible pour emménager, caution actuelle comprise.</summary>
        public int MovingBudget => Francs.Sum(Funds, Math.Max(0, Deposit - Debt));

        public bool CanAfford(Commune commune, HousingType type) =>
            !Law.IsJailed && WhyCannotMove == null && commune.Offers(type) && EntryCost(commune, type) <= MovingBudget;

        /// <summary>Raison qui empêche de louer ailleurs, ou null.</summary>
        public string WhyCannotMove => IsStaying ? "Termine d'abord ton séjour en résidence."
            : IsOwner && !LivesInProperty ? "Ton logement est à toi. Vends-le d'abord dans UrImmobilier." : null;

        /// <summary>Ce qu'il faut verser à l'entrée ; un propriétaire demande un mois de plus à qui a un casier.</summary>
        public int EntryCost(Commune commune, HousingType type) => commune.EntryCost(type) + (Law.RecordDaysLeft > 0 ? commune.Rent(type) : 0);

        public bool LivesIn(Commune commune, HousingType type) => MainCommune == commune && MainHousing == type && (Rent > 0 || IsOwner) && HomeProperty.Length == 0;

        public bool MoveTo(Commune commune, HousingType type)
        {
            if (!CanAfford(commune, type) || LivesIn(commune, type)) return false;
            bool isBigger = HasHome && type > Housing;
            int cost = EntryCost(commune, type);
            isInDeal = true;
            LeaveHome();
            TryPay(cost, $"Entrée à {commune.Name}");
            EndDeal();
            Enter(commune, type, commune.Rent(type), commune.Rent(type) * Core.Housing.DepositMonths + cost - commune.EntryCost(type));
            if (isBigger) Report(Wish.Deeds.MovedUp);
            Notify($"Bienvenue à {commune.Name} !");
            return true;
        }

        /// <summary>La famille n'héberge que ceux qui n'ont plus rien à leur portée.</summary>
        public bool CanStayWithFamily
        {
            get
            {
                if (HasHome) return false;
                foreach (Commune commune in City.Communes)
                    for (int i = 0; i < Core.Housing.Count; i++)
                        if (CanAfford(commune, (HousingType)i)) return false;
                return true;
            }
        }

        /// <summary>Solution de repli gratuite : une chambre chez un parent.</summary>
        public void StayWithFamily()
        {
            LeaveHome();
            Enter(City.Communes[0], HousingType.Studio, 0, 0);
            Notify("Un parent t'héberge le temps de te relancer.");
        }

        /// <param name="isMovingIn">Vrai si un logement à lui l'attend : ce qu'on lui rend va alors sur La Vague, comme pour un achat ou une location.</param>
        void LeaveHome(bool isMovingIn = false)
        {
            if (!HasHome) return;
            bool wasInDeal = isInDeal;
            isInDeal = true;
            ForgetProperty();
            int back = Math.Max(0, Deposit - Debt) + HomeResale;
            if (IsStaying) back += LoseMainHome();
            else
            {
                EmptyRooms();
                foreach (Furniture item in furniture)
                    if (!item.Included) back += item.Definition.ResaleValue;
                Commune = null;
                HomeVersion++;
            }
            // Sur La Vague si elle marche : acheter avec elle ne doit pas remplir les poches de liquide.
            if ((wasInDeal || isMovingIn) && Wave.CanPay(0) && back > 0) Wave.ReceivePot(back, "Ancien logement");
            else Earn(back);
            Debt = Deposit = UnpaidMonths = Rent = HomePrice = 0;
            ForgetBills();
            IsOwner = false;
            ForgetExtension();
            HomeLot = null;
            HomePlot = -1;
            if (!wasInDeal) EndDeal();
        }

        /// <summary>
        /// Le joueur change de ville, ses biens restent : tout lui est rendu au prix payé. Un logement ordinaire lui reste loué, meubles compris ;
        /// une maison de luxe ne se loue pas, il est alors remboursé des meubles aussi.
        /// </summary>
        internal void LeaveTown()
        {
            long back = 0;
            StayProperty = "";
            if (IsTenant)
            {
                // Son bail se ferme. L'agence prend la suite là où elle loue ; ailleurs, un parent l'héberge.
                if (!MainCommune.Offers(MainHousing)) EndLease("Ton bail est fini.");
                else
                {
                    int owed = Math.Min(Math.Min(Deposit, Debt), OwedRent);
                    ForgetProperty();
                    Deposit -= owed;
                    Debt -= owed;
                    UnpaidMonths = 0;
                    Rent = MainCommune.Rent(MainHousing);
                }
            }
            if (HasSite)
            {
                back += Works.Spent(SiteCommune, SiteHousing, IsBuilding ? NextStage : SiteStage);
                ForgetSite();
            }
            if (IsOwner)
            {
                Commune commune = MainCommune;
                HousingType type = MainHousing;
                back += HomePrice;
                // Construire coûte moins cher qu'acheter.
                if (HomeLot != null && HomeLot.IsLand) back -= Estate.Price(commune, type, false) - Works.Spent(commune, type, BuildStage.Finished);
                int settled = (int)Math.Min(back, Debt);
                back -= settled;
                Debt -= settled;
                if (Debt == 0) UnpaidMonths = 0;
                ForgetProperty();
                IsOwner = false;
                HomePrice = Deposit = 0;
                HomeLot = null;
                Rent = commune.Rent(type);
                if (Rent == 0)
                {
                    EndStay();
                    foreach (Furniture item in furniture)
                        if (!item.Included) back += item.Definition.Price;
                    furniture.RemoveAll(item => !item.Included);
                    LeaveHome();
                }
                HomeVersion++;
            }
            if (back > 0) EarnSale((int)Math.Min(back, int.MaxValue), "Biens remboursés");
        }

        /// <summary>Le crime n'existe pas dans cette ville : l'argent marqué redevient ordinaire et le métier illégal est quitté.</summary>
        internal void LeaveCrime()
        {
            DirtyMoney = 0;
            if (Job != null && Job.IsIllegal) QuitJob();
            Wave.EndLaundering();
        }

        /// <summary>Tout le monde s'arrête et les invités partent, avant de changer de logement.</summary>
        void EmptyRooms()
        {
            Player.CancelAll();
            RemoveGuest();
            SeeEveryoneOff();
            // Ceux qui habitent ici suivent : ils reviennent une fois les meubles posés.
            foreach (Housemate mate in Household.All) RemoveBody(mate.Person);
            foreach (Child child in Family.All) RemoveBody(child);
        }

        void Enter(Commune commune, HousingType type, int rent, int deposit, Fitting fitting = Fitting.Rental)
        {
            Rent = rent;
            Deposit = deposit;
            Settle(commune, type, fitting);
        }

        /// <summary>S'installe dans un logement tout prêt, sans toucher au contrat.</summary>
        void Settle(Commune commune, HousingType type, Fitting fitting)
        {
            Commune = commune;
            Housing = type;
            // D'abord devant la porte : personne ne doit se trouver là où un meuble va être posé.
            Player.Teleport(HomeTemplate.Entrance);
            Parts = Mansions.PartsOf(commune, type);
            BuildLot(type, fitting);
            HomeVersion++;
            HomeChanged?.Invoke();
        }

        void BuildLot(HousingType type, Fitting fitting = Fitting.Rental)
        {
            furniture.Clear();
            ForgetEdits();
            Grid = HomeTemplate.EmptyLot(type);
            HomeTemplate.Build(this, type, fitting);
        }

        // ---------------------------------------------------------------- Fin de mois

        /// <summary>Total estimé des charges de fin de mois, hors dettes.</summary>
        public int MonthlyCharges => Rent + UtilityBill - PaidEarly - Household.Contribution + Family.DueNow + Garage.LoanPayment + Hospital.Instalment + (Tontine.IsActive ? Tontine.Contribution : 0);

        /// <summary>Salaire d'un mois plein ; 0 sans travail déclaré.</summary>
        public int Salary => Job == null || Job.IsIllegal ? 0 : PayFor(Job, JobLevel);

        public int UtilityBill
        {
            get
            {
                if (IsStaying) return main.bill;
                if (IsWithFamily || !HasHome) return 0;
                int devices = 0, upkeep = 0;
                foreach (Furniture item in furniture)
                {
                    if (item.Definition.NeedsPower) devices++;
                    upkeep += item.Definition.Upkeep;
                }
                return WaterBill + PowerBaseBill + PowerBillPerDevice * devices + upkeep + Household.ExtraBill;
            }
        }

        void ReceiveSalary()
        {
            if (unpaidPay == 0) return;
            int pay = unpaidPay;
            unpaidPay = 0;
            ReceivePay(pay);
            Notify($"Salaire reçu : {pay} F");
        }

        void CloseMonth()
        {
            int month = MonthIndex - 1;
            IssueBills(month);
            // En l'absence du joueur, la dette s'arrête à la limite : la suite attend son retour.
            if (!isOnline && UnpaidMonths >= MaxUnpaidMonths) bills.RemoveAll(bill => bill.state == BillState.Open);
            List<HomeBill> open = bills.FindAll(bill => bill.state == BillState.Open);
            // Un bail a pu changer de prix depuis le courrier.
            foreach (HomeBill bill in open)
                if (bill.kind == BillKind.Rent) bill.amount = Rent;
            int help = open.Count > 0 ? Household.Collect(isOnline) : 0;
            if (!IsTenant) PayMonth(open, help);
            else CloseLease(open, Sum(BillState.Open) + Debt - help);

            if (IsTenant) OnLeaseChanged?.Invoke();

            Garage.CloseMonth(isOnline);
            UpdateTontine();
            Family.CloseMonth(isOnline);
            // En dernier : l'hôpital ne doit faire manquer ni le loyer ni la tontine.
            Hospital.CloseMonth();

            // Même en son absence : un joueur attend ce loyer. Il garde un toit.
            if (IsTenant && UnpaidMonths >= MaxUnpaidMonths) EndLease("Deux mois impayés : ton bail est fini.");
            else if (isOnline && !IsTenant && !IsOwner && LateMonths(BillKind.Rent) >= MaxUnpaidMonths)
            {
                LeaveHome();
                Notify(IsStaying ? "Le propriétaire a repris ton logement. Tu gardes ta résidence jusqu'à la fin du séjour." : "Le propriétaire a repris le logement. Il faut en trouver un autre.");
                if (!IsStaying) HomeChanged?.Invoke();
            }
        }

        /// <summary>Le mois d'un locataire chez un joueur : le propriétaire touche un loyer entier, ou rien.</summary>
        void CloseLease(List<HomeBill> open, int due)
        {
            // Ce que reçoit le joueur qui loue ce logement, retards compris.
            int owed = OwedRent + Rent;
            due = Math.Max(0, due);
            if (TryPayLease(due, Math.Min(owed, due)))
            {
                OnRentPaid?.Invoke(HomeProperty, owed);
                if (Rent > 0) OnOwnRentPaid();
                Debt = UnpaidMonths = 0;
                foreach (HomeBill bill in open) bill.state = BillState.Paid;
                SettleLate();
                if (due > 0) Notify($"Loyer et factures payés : {Francs.Of(due)}");
                return;
            }
            // La caution paie d'abord : le mois qu'elle couvre n'est pas un impayé pour le propriétaire.
            // Un loyer entier ou rien : le propriétaire ne doit jamais toucher deux fois le même bout de loyer.
            int covered = Math.Min(due, Rent);
            if (covered > Deposit) covered = 0;
            // Les colocataires ont payé le reste : le propriétaire reçoit tout.
            int received = covered == due ? owed : covered;
            Deposit -= covered;
            Debt = due - covered;
            foreach (HomeBill bill in open) bill.state = Debt == 0 || bill.kind == BillKind.Rent && covered > 0 ? BillState.Paid : BillState.Late;
            if (covered > 0) OnRentPaid?.Invoke(HomeProperty, received);
            if (Debt == 0) UnpaidMonths = 0;
            else if (covered == 0 || received < Rent) UnpaidMonths = Math.Min(UnpaidMonths + 1, MaxUnpaidMonths);
            Notify(covered > 0 ? $"Loyer impayé : {Francs.Of(covered)} pris sur ta caution. Il t'en reste {Francs.Of(Deposit)}." : due <= Funds ? "Ton propriétaire refuse l'argent sans origine connue : loyer impayé." : $"Impayé : {Francs.Of(due)}. Le propriétaire s'impatiente.");
        }

        /// <summary>La tontine du quartier : cinq voisins gérés par le jeu, payée avec La Vague quand le solde le permet.</summary>
        public void JoinTontine()
        {
            if (Tontine.IsActive) return;
            Tontine = new Tontine { IsActive = true, MyRound = Random.Next(1, Tontine.Members + 1) };
        }

        void ReceiveTontine(int amount)
        {
            if (Wave.IsOpen) Wave.ReceivePot(amount, "Tontine du quartier");
            else Earn(amount);
        }

        void UpdateTontine()
        {
            if (!Tontine.IsActive) return;
            if (!TryPay(Tontine.Contribution, "Tontine du quartier"))
            {
                // Exclu avec remboursement s'il n'a pas encore reçu le pot ; sinon il doit toujours les tours restants.
                bool received = Tontine.RoundsDone >= Tontine.MyRound;
                int remaining = (Tontine.Members - Tontine.RoundsDone) * Tontine.Contribution;
                if (received) Debt += remaining;
                else if (Tontine.RoundsDone > 0) ReceiveTontine(Tontine.RoundsDone * Tontine.Contribution);
                Tontine = new Tontine();
                Player.Needs[NeedType.Social] -= 30f;
                Notify("Tu n'as pas pu cotiser : tu quittes la tontine.");
                return;
            }

            Tontine.RoundsDone++;
            if (Tontine.RoundsDone == Tontine.MyRound)
            {
                ReceiveTontine(Tontine.Pot);
                Notify($"C'est ton tour : la tontine te verse {Tontine.Pot} F !");
            }
            if (Tontine.RoundsDone >= Tontine.Members) Tontine = new Tontine();
        }

        // ---------------------------------------------------------------- Travail et études

        /// <summary>Renvoie null si le poste est accessible, sinon la raison du refus.</summary>
        public string WhyCannotTake(Job job)
        {
            if (Law.IsJailed) return "Tu es en prison";
            if (job.IsIllegal && !Law.IsOpen) return "Ce métier n'existe pas ici";
            if (job.NeedsLicence && !Garage.HasLicence) return "Demande le permis de conduire";
            if (job.NeedsCleanRecord && Law.RecordDaysLeft > 0) return $"Casier judiciaire : encore {Law.RecordDaysLeft} jours";
            if (job.ExamFee > 0 && lastExamDay == Clock.Day) return "Le concours reprend demain";
            if (Funds < job.ExamFee) return $"Le concours coûte {job.ExamFee} F";
            if (job.Field != null && LevelIn(job.Field) < job.Required) return $"Demande : {Degree.Of(job.Required).Name}, {job.Field.Name}";
            if (job.Field == null && job.Required > Education.Bac && !HasLevel(job.Required)) return $"Demande : {Degree.Of(job.Required).Name}, toutes filières";
            if (job.Craft != null && Skills.Level(job.Craft.Value) < job.CraftLevel) return $"Demande : {Skills.NameOf(job.Craft.Value)}, niveau {job.CraftLevel}";
            if (Funds < job.Investment) return $"Il faut {job.Investment} F pour se lancer";
            return null;
        }

        /// <summary>Un diplôme de ce niveau, dans n'importe quelle filière.</summary>
        public bool HasLevel(Education level)
        {
            foreach (StudyField field in StudyField.All)
                if (LevelIn(field) >= level) return true;
            return false;
        }

        public bool TakeJob(Job job)
        {
            if (WhyCannotTake(job) != null) return false;
            if (job.ExamFee > 0 && !PassExam(job)) return false;
            QuitJob();
            TryPay(job.Investment, job.Name);
            Job = job;
            Notify($"Nouveau travail : {job.Name}. « Travail » te dit quoi faire.");
            return true;
        }

        /// <summary>Un concours payant par jour ; chaque diplôme augmente les chances.</summary>
        bool PassExam(Job job)
        {
            TryPay(job.ExamFee, "Concours");
            lastExamDay = Clock.Day;
            if (Random.NextDouble() < ExamChance) return true;
            Feelings.Fail("concours");
            Notify("Concours raté. Retente demain ; un diplôme plus élevé aide.");
            return false;
        }

        public double ExamChance => 0.4 + 0.12 * (int)Education;

        public void QuitJob()
        {
            // Les jours déjà faits restent dus et seront versés en fin de mois.
            Job = null;
            JobLevel = 1;
            DaysWorked = Merits = 0;
            // La prime du jour est celle de l'ancien métier. TasksDone reste : on ne refait pas sa part.
            workBonus = 0;
        }

        /// <summary>Salaire mensuel d'un métier : l'échelon, puis le plus haut diplôme du joueur, ou celui que le métier demande.</summary>
        public int PayFor(Job job, int level)
        {
            Education diploma = Education > job.Required ? Education : job.Required;
            return job.PayAtLevel(level) / 100 * (100 + Degree.Of(diploma).Bonus);
        }

        /// <summary>Renvoie null si l'on peut s'inscrire au diplôme suivant de cette filière, sinon la raison du refus.</summary>
        public string WhyCannotEnroll(StudyField field)
        {
            Degree next = Degree.After(LevelIn(field));
            if (next == null) return "Tu as déjà le doctorat";
            if (Study != null) return $"Termine d'abord : {Study.Name}, {StudyField.Name}";
            if (Funds < next.Price) return $"Il te manque {next.Price - Funds} F";
            return null;
        }

        /// <summary>Quitte la formation en cours. L'inscription n'est pas remboursée, et les cours suivis ne comptent plus ; les diplômes obtenus restent.</summary>
        public bool QuitStudy()
        {
            if (Study == null) return false;
            string left = $"{Study.Name}, {StudyField.Name}";
            Study = null;
            LessonsDone = 0;
            Quiz.Clear();
            Notify($"Tu as quitté ta formation : {left}. L'inscription n'est pas remboursée.");
            return true;
        }

        /// <summary>Paie l'inscription au diplôme suivant et ouvre les cours.</summary>
        public bool Enroll(StudyField field)
        {
            string problem = WhyCannotEnroll(field);
            if (problem != null)
            {
                Notify(problem);
                return false;
            }
            Study = Degree.After(LevelIn(field));
            StudyField = field;
            LessonsDone = 0;
            Quiz.Clear();
            TryPay(Study.Price, $"{Study.Name}, {field.Name}");
            Report(Wish.Deeds.Enrolled);
            Notify($"Inscription faite : {Study.Name}, {field.Name}. {Study.Lessons} cours à suivre, avec des questions à chaque fois.");
            return true;
        }

        public float CommuteMinutes => City.CommuteMinutes(Commune.Id, Job.CommuneId);
        // Un mois de jeu compte trois fois plus de journées de travail qu'un vrai : l'aller-retour coûte trois fois moins, pour que le mois revienne au même.
        public int CommuteCost => (2 * City.Fare(Commune.Id, Job.CommuneId) / 3 + 49) / 50 * 50;

        const int SkillPerWorkDay = 25;

        /// <summary>Parti au travail : la journée est commencée et pas encore payée.</summary>
        public bool IsAtWork => Job != null && Player.State == SimState.Away && Player.Current != null && Player.Current.Kind == OrderKind.Work;

        /// <summary>Tâches faites en personne aujourd'hui (voir Workplace).</summary>
        public int TasksDone { get; private set; }

        /// <summary>Renvoie null si l'on peut prendre son poste ici, sinon la raison du refus.</summary>
        public string WhyCannotWorkAt(Workplace place)
        {
            if (place == null || Workplace.Of(Job) != place) return "Ton métier ne se fait pas ici";
            if (Law.Wanted > 0) return "La police te cherche : pas de travail aujourd'hui";
            if (IsAtWork) return null;
            if (Player.LastWorkDay == Clock.Day) return "Ta journée de travail est finie";
            return !Clock.IsWorkDay ? "Pas de travail aujourd'hui" : $"Ta journée commence à {Job.StartHour} h";
        }

        /// <summary>Une tâche finie sur place : une petite prime de plus sur la journée. Faux s'il n'y a plus rien à gagner.</summary>
        public bool OnTaskDone()
        {
            if (!IsAtWork || TasksDone >= Workplace.TasksPerDay) return false;
            TasksDone++;
            workBonus += Workplace.BonusPerTask;
            return true;
        }

        /// <summary>Une mission finie par le joueur lui-même, question comprise : elle compte pour sa promotion. Vrai s'il vient de monter.</summary>
        public bool OnMissionDone()
        {
            if (Job == null || !Promotion.IsEarned(Job) || JobLevel >= Job.MaxLevel || ++Merits < Promotion.MissionsFor(JobLevel)) return false;
            Promote();
            return true;
        }

        void Promote()
        {
            JobLevel++;
            Merits = 0;
            Report(Wish.Deeds.GotRaise);
            Notify($"Promotion ! {Promotion.TitleOf(Job, JobLevel)} : {Francs.Of(PayFor(Job, JobLevel))} par mois. {Promotion.DutyAt(JobLevel)}");
        }

        void UpdateWork()
        {
            if (Job == null || !HasHome || Law.IsJailed || !Clock.IsWorkDay || Player.LastWorkDay == Clock.Day) return;
            float departure = Job.StartHour - CommuteMinutes / 60f;
            float hour = Clock.HourOfDay;
            if (hour < departure || hour >= Job.StartHour + 1) return;

            if (Player.Needs[NeedType.Energy] < 10f || !TrySpend(Math.Min(CommuteCost, Money)))
            {
                Player.LastWorkDay = Clock.Day;
                Notify("Trop de fatigue pour aller travailler aujourd'hui.");
                return;
            }
            workBonus = Job.IsIllegal ? 0 : Feelings.WorkBonus;
            TasksDone = 0;
            Player.LeaveForWork((Job.EndHour - hour) * 60f + CommuteMinutes);
            Workplace place = Workplace.Of(Job);
            if (place != null) Notify($"C'est l'heure du travail. Touche « Me voir » pour aller {place.At} et gagner plus. Sinon, ton salaire tombe quand même.");
        }

        /// <summary>Le joueur tient lui-même son poste : sa journée se paie entière, et dès qu'elle finit.</summary>
        public bool IsAtPost { get; set; }

        /// <summary>
        /// Il finit sa journée, même avant l'heure. S'il quitte son poste, elle est payée entière, avec la prime de ses missions ;
        /// sinon, pour les heures faites. Faux s'il n'est pas au travail.
        /// </summary>
        public bool StopWorkEarly(bool isAtPost = false)
        {
            IsAtPost = isAtPost;
            if (!IsAtWork) return IsAtPost = false;
            float whole = (Job.EndHour - Job.StartHour) * 60f + 2f * CommuteMinutes;
            int percent = Math.Max(0, Math.Min(100, (int)Math.Round(100f * (1f - Player.AwayMinutesLeft / whole))));
            Player.ComeBack();
            if (!isAtPost) Notify($"Tu rentres avant l'heure : {percent} % de ta journée est payée.");
            OnWorkDayDone(percent, true);
            return true;
        }

        /// <param name="percent">Part de la journée vraiment faite. Sous la moitié, elle ne compte ni pour l'augmentation ni pour le savoir-faire.</param>
        /// <param name="isPaidNow">Vrai si le joueur a fini lui-même sa journée : la paie n'attend pas celle du mois.</param>
        internal void OnWorkDayDone(int percent = 100, bool isPaidNow = false)
        {
            bool isWhole = IsAtPost;
            IsAtPost = false;
            if (Job == null) return;
            isPaidNow |= isWhole || Job.PaidDaily;
            int paid = isWhole ? 100 : percent;
            int pay = (int)((long)PayFor(Job, JobLevel) * GameClock.DaysPerWeek * paid / (GameClock.DaysPerMonth * Job.WorkDaysPerWeek * 100)), bonus = pay * workBonus / 100;
            workBonus = 0;
            pay += bonus;
            if (Job.IsIllegal) EarnDirty(pay);
            else if (isPaidNow) ReceivePay(pay);
            else unpaidPay += pay;

            if (pay > 0) Report(Wish.Deeds.Earned, pay);
            if (isPaidNow && pay > 0) Notify($"Journée finie : +{Francs.Of(pay)}" + (bonus > 0 ? $", dont {Francs.Of(bonus)} parce que tu as bien travaillé." : "."));
            if (percent < 50) return;
            Report(Wish.Deeds.DayWorked);
            DaysWorked++;
            if (Job.Craft != null) Skills.Gain(Job.Craft.Value, SkillPerWorkDay);
            if (!Promotion.IsEarned(Job) && DaysWorked % WorkDaysPerRaise == 0 && JobLevel < Job.MaxLevel) Promote();
            else if (bonus > 0 && !isPaidNow) Notify($"Tu as bien travaillé : +{bonus} F sur ton salaire.");

            if (Job.IsIllegal) Law.Commit(Job);
            Law.CheckAtWork(isOnline);
        }

        // ---------------------------------------------------------------- Sorties

        /// <summary>Renvoie null si l'activité est possible, sinon la raison du refus.</summary>
        public string WhyCannotDo(Activity activity)
        {
            if (Law.IsJailed) return "Tu es en prison";
            if (Player.State == SimState.Away) return $"{Player.Name} n'est pas à la maison";
            if (Money < activity.Cost) return "Pas assez d'argent";
            if (activity.IsLesson && Study == null) return "Inscris-toi d'abord à l'université";
            if (activity.IsLesson && Quiz.IsAttended) return "Réponds d'abord aux questions du dernier cours";
            return null;
        }

        public bool Do(Activity activity)
        {
            string problem = WhyCannotDo(activity);
            if (problem != null)
            {
                Notify(problem);
                return false;
            }
            if (activity.IsLesson) return TakeLesson(activity);
            return Player.Command(SimOrder.Do(activity));
        }

        /// <summary>Un cours se passe en répondant à ses questions : le personnage reste où il est, libre de ses gestes.</summary>
        bool TakeLesson(Activity lesson)
        {
            if (!TrySpend(lesson.Cost)) return false;
            Quiz.Begin();
            OnActivityDone(lesson);
            return true;
        }

        /// <param name="company">Voisin retrouvé sur place, ou null.</param>
        internal void OnActivityDone(Activity activity, Neighbour company = null)
        {
            activity.ApplyTo(Player.Needs);
            if (activity == Activity.Dishes) Household.OnWashed(Player);
            if (activity == Activity.TakeParcel) Orders.OnTaken();
            if (activity == Activity.StoreParcel) Orders.OnStored();
            Meals.OnDone(activity);
            if (company != null && !Love.OnOuting(activity, company)) Neighbours.OnOuting(company);
            if (activity.Id == "marche") Quarter.Cross(Spot.Market);
            if (activity.Id == Topic.Outing) Quarter.Cross(Spot.Maquis, company);
            if (activity.IsHabit) Feelings.Feel("habitude");
            Report(activity.Id);
            Provisions += activity.Provisions;
            if (activity.IsLesson && Study != null) Quiz.OnAttended();
        }

        /// <summary>Un cours suivi, et ses questions réussies.</summary>
        internal void OnLessonPassed()
        {
            if (++LessonsDone < Study.Lessons)
            {
                Notify($"Cours réussi : {LessonsDone} sur {Study.Lessons}. Le prochain sera un peu plus dur.");
                return;
            }
            string diploma = $"{Study.Name}, {StudyField.Name}";
            levels[StudyField.Index] = Study.Level;
            Study = null;
            LessonsDone = 0;
            Report(Wish.Deeds.Graduated);
            Notify($"Diplôme obtenu : {diploma} !" + (Job != null ? $" Ton salaire passe à {PayFor(Job, JobLevel)} F." : ""));
        }

        /// <summary>Paie et mange à table, dans un maquis. Faux si l'argent manque.</summary>
        /// <param name="withWave">Payer par QR code avec La Vague.</param>
        public bool Eat(Dish dish, bool withWave = false, int? price = null)
        {
            if (withWave ? !Wave.TryPay(price ?? dish.Price, $"{dish.Name}, au maquis") : !TrySpend(price ?? dish.Price)) return false;
            dish.ApplyTo(Player.Needs);
            Report(dish.Id);
            if (!dish.IsDrink) Report("maquis");
            Quarter.Cross(Spot.Maquis);
            return true;
        }

        /// <summary>Mange un plat acheté dans l'entreprise d'un joueur. Déjà payé.</summary>
        internal void EatAt(Online.CompanyItem item)
        {
            Player.Needs[NeedType.Hunger] += item.Hunger;
            Player.Needs[NeedType.Energy] += item.Energy;
            Player.Needs[NeedType.Hygiene] += item.Hygiene;
            Player.Needs[NeedType.Fun] += item.Fun;
            // Une coupe de cheveux ou un pagne n'est pas un repas au maquis.
            if (item.Hunger <= 0) return;
            Report("maquis");
            Quarter.Cross(Spot.Maquis);
        }

        /// <summary>Le temps passé à la même table que quelqu'un.</summary>
        public void ShareTable(float minutes)
        {
            Player.Needs[NeedType.Social] += TableSocialPerHour * minutes / 60f;
            Player.Needs[NeedType.Fun] += TableFunPerHour * minutes / 60f;
        }

        /// <summary>Un salut ou une danse, rendus par un autre joueur.</summary>
        public void ShareGesture()
        {
            Player.Needs[NeedType.Social] += SharedGestureSocial;
            Feelings.Feel("ensemble");
        }

        public bool BuyGas()
        {
            if (!TryPay(GasPrice, "Bouteille de gaz")) return false;
            gas = 1f;
            Report(Wish.Deeds.GasBought);
            Notify("Nouvelle bouteille de gaz installée.");
            return true;
        }

        /// <summary>Renvoie null si le meuble fonctionne, sinon la raison.</summary>
        /// <param name="visitor">L'ami en visite ou celui qui habite aussi ici ; null pour le joueur chez lui.</param>
        /// <param name="way">Ce que l'on veut en faire, quand on le sait.</param>
        public string WhyCannotUse(Furniture item, SimAgent visitor = null, FurnitureUse way = null) =>
            item.IsBroken ? $"{item.Definition.Name} : en panne." : way != null && way.IsPlate ? Meals.WhyCannotEat(item, visitor) : WhyCannotUse(item.Definition, visitor, way);

        public string WhyCannotUse(FurnitureDefinition definition, SimAgent visitor = null, FurnitureUse way = null)
        {
            bool usesProvision = definition.UsesProvision || way != null && way.UsesProvision;
            if (FurnitureUse.Of(definition).Count == 0) return $"{definition.Name} : c'est pour l'ambiance.";
            bool isHousemate = visitor != null && (visitor.IsHousemate || visitor.IsChild);
            if (visitor != null && !isHousemate && definition.IsPrivate && !LendsBedAndShower && visitor.Id != Household.FlatmateId) return $"{Player.Name} n'a pas prêté son lit ni sa douche.";
            if (IsWaterCut && definition.Need == NeedType.Hygiene) return "L'eau est coupée : paie ta facture d'eau.";
            if (definition.NeedsPower && !HasPower) return IsBlackout ? $"Délestage : le courant revient vers {new GameClock(PowerGrid.EndOfCut(Commune, Clock.TotalMinutes)).TimeLabel}." : "Pas de courant.";
            // Ceux qui habitent ici mangent ce qu'ils achètent eux-mêmes.
            if (usesProvision && visitor != null && !isHousemate && visitor.Own.Funds < IngredientPrice) return $"Il faut {Francs.Of(IngredientPrice)} pour les ingrédients.";
            if (way != null && way.Craft.HasValue) return visitor != null && visitor.Own == null ? "Ce n'est pas son métier." : (visitor?.Own ?? this).Arts.WhyCannotPractice(way.Craft.Value);
            if (usesProvision && visitor == null && Provisions == 0) return "Plus de provisions : direction le marché.";
            if (definition.UsesGas && GasPercent < GasLowPercent) return "La bouteille de gaz est vide.";
            return null;
        }

        public void Consume(FurnitureDefinition definition, SimAgent visitor, FurnitureUse way = null)
        {
            bool usesProvision = definition.UsesProvision || way != null && way.UsesProvision;
            // Un goûter d'enfant est compté avec la cantine.
            if (visitor != null && visitor.IsChild) return;
            if (visitor != null && visitor.IsHousemate)
            {
                if (definition.UsesGas) gas = Math.Max(0f, gas - 1f / MealsPerGasBottle);
                if (usesProvision) Household.OnMeal(visitor.Housemate);
                return;
            }
            if (usesProvision && visitor != null) visitor.Own.TryPay(IngredientPrice, $"Ingrédients, chez {Player.Name}");
            else if (usesProvision) Provisions--;
            if (definition.UsesGas) BurnGas(visitor != null ? visitor.Own : this);
        }

        void BurnGas(World cook)
        {
            gas = Math.Max(0f, gas - 1f / MealsPerGasBottle);
            cook.Report(Wish.Deeds.Cooked);
        }

        internal void TakeIngredients(int provisions)
        {
            Provisions -= provisions;
            BurnGas(this);
        }

        /// <summary>Un appareil tombe en panne, ou le potager pousse : son modèle change.</summary>
        public event Action LooksChanged;
        internal void ChangeLooks() => LooksChanged?.Invoke();

        internal void AddProvisions(int meals) => Provisions += meals;

        // ---------------------------------------------------------------- Voisins

        void UpdateGuest()
        {
            float hour = Clock.HourOfDay;
            if (Guest != null)
            {
                if (Clock.TotalMinutes >= guestLeavesAt || !Player.IsHome) RemoveGuest();
                return;
            }
            if (lastGuestDay == Clock.Day || hour < GuestArrives || hour >= GuestLeaves - 1f) return;
            if (!Player.IsHome || Player.IsAsleep) return;
            lastGuestDay = Clock.Day;
            if (Random.NextDouble() < 0.4) return;

            Bond visitor = Neighbours.Visitor();
            if (visitor != null) Receive(visitor, false);
        }

        /// <summary>Un voisin entre. Faux si l'entrée est prise.</summary>
        internal bool Receive(Bond bond, bool isInvited)
        {
            if (!Grid.IsFree(HomeTemplate.Entrance)) return false;
            Guest = new SimAgent(this, bond.Neighbour.Name, HomeTemplate.Entrance, true);
            guestLeavesAt = Clock.TotalMinutes + (isInvited ? InvitedMinutes : (GuestLeaves - Clock.HourOfDay) * 60);
            sims.Add(Guest);
            PoseVersion++;
            SimsChanged?.Invoke();
            Neighbours.Greet(bond, isInvited);
            return true;
        }

        void RemoveGuest()
        {
            if (Guest == null) return;
            Player.OnSimRemoved(Guest);
            Guest.CancelAll();
            sims.Remove(Guest);
            PoseVersion++;
            Guest = null;
            SimsChanged?.Invoke();
        }

        // ---------------------------------------------------------------- Ceux qui habitent ici

        /// <summary>Le personnage de quelqu'un qui habite ici ; null s'il n'est pas dans cette maison en ce moment.</summary>
        public SimAgent FindBody(Neighbour person) => sims.Find(sim => sim.Housemate == person && person != null);

        internal void AddBody(Housemate mate)
        {
            sims.Add(new SimAgent(this, mate.Person.Name, HomeTemplate.Entrance, false, null, mate));
            PoseVersion++;
            SimsChanged?.Invoke();
        }

        internal void RemoveBody(Neighbour person)
        {
            RemoveBody(FindBody(person));
        }

        public SimAgent FindBody(Child child) => sims.Find(sim => child != null && sim.Child != null && sim.Child.Slot == child.Slot);

        internal void AddBody(Child child)
        {
            sims.Add(new SimAgent(this, child.Name, Family.PlaceOf(child), false, null, null, child));
            PoseVersion++;
            SimsChanged?.Invoke();
        }

        internal void RemoveBody(Child child) => RemoveBody(FindBody(child));

        void RemoveBody(SimAgent body)
        {
            if (body == null) return;
            foreach (SimAgent sim in sims) sim.OnSimRemoved(body);
            body.Teleport(HomeTemplate.Entrance);
            sims.Remove(body);
            PoseVersion++;
            SimsChanged?.Invoke();
        }

        /// <summary>Le voisin de passage s'installe : il n'est plus en visite.</summary>
        internal void SeeGuestOff(Neighbour person)
        {
            if (Guest != null && Guest.Name == person.Name) RemoveGuest();
        }

        // ---------------------------------------------------------------- Construction

        const string StayProblem = "Dans une résidence, on ne change rien.";

        /// <summary>Renvoie null si la pose est possible, sinon la raison du refus.</summary>
        public string WhyCannotPlace(FurnitureDefinition definition, Cell origin, int rotation)
        {
            if (IsStaying) return StayProblem;
            if (definition.Id == Garden.FurnitureId && Owns(Garden.FurnitureId)) return "Un seul bac potager par logement.";
            var candidate = new Furniture(definition, origin, rotation);
            foreach (Cell c in candidate.Cells)
            {
                if (!Grid.Contains(c)) return "Hors du terrain.";
                if (definition.IsLoose ? !Grid.IsOpen(c) || LooseAt(c, definition) != null : !Grid.IsFree(c)) return "Emplacement occupé.";
                if (definition.OnWall && !Grid.HasWallBetween(c, c + candidate.Back)) return "Il faut un mur derrière.";
                if (definition.OnCeiling && !Grid.IsRoom(c)) return "Il faut un plafond.";
                if (c == HomeTemplate.Entrance) return "Ça bloquerait l'entrée.";
                if (!definition.OnCeiling && Grid.IsPassage(c)) return "Il faut laisser passer ici.";
                if (Extension != HomeParts.None && Mansions.Footprint(Extension, Parts, Housing).Contains(c)) return "C'est réservé aux travaux.";
                foreach (SimAgent sim in sims)
                    if (!definition.IsLoose && sim.IsHome && (sim.Cell == c || sim.NextCell == c)) return $"{sim.Name} est là.";
                foreach (Cell direction in HouseGrid.Directions)
                    if (candidate.Covers(c + direction) && Grid.HasWallBetween(c, c + direction))
                        return "Un mur gêne.";
            }
            // Une chaise se pousse contre un bureau ou une table : on s'y glisse par le côté.
            bool isReached = definition.IsLoose || (candidate.HasSwitch || FurnitureUse.IsSeat(definition) ? CellsToUse(candidate) : candidate.AccessCells(Grid)).Count > 0;
            return !isReached ? "L'avant du meuble est bloqué." : null;
        }

        /// <summary>Pose un meuble gratuitement.</summary>
        internal Furniture Place(FurnitureDefinition definition, Cell origin, int rotation, bool included = false, int shade = 0)
        {
            string problem = WhyCannotPlace(definition, origin, rotation);
            if (problem != null) throw new InvalidOperationException($"{definition.Name} {origin} : {problem}");
            var item = new Furniture(definition, origin, rotation, included, shade);
            Block(item, true);
            furniture.Add(item);
            HomeVersion++;
            FurnitureAdded?.Invoke(item);
            return item;
        }

        /// <param name="shade">Rang dans definition.Shades.</param>
        public bool TryBuy(FurnitureDefinition definition, Cell origin, int rotation, int shade = 0)
        {
            string problem = WhyCannotPlace(definition, origin, rotation);
            // Livré par UriEx : il est déjà payé.
            bool isBox = Orders.HasBox(definition);
            if (problem == null && !isBox && Funds < definition.Price) problem = "Pas assez d'argent.";
            if (problem != null)
            {
                Notify(problem);
                return false;
            }
            var edit = new Edit { IsBox = isBox };
            if (isBox) Orders.TakeBox(definition);
            else Pay(edit, definition.Price, definition.Name);
            edit.Item = Place(definition, origin, rotation, false, shade);
            Remember(edit);
            Report(Wish.Deeds.FurnitureBought);
            return true;
        }

        /// <summary>Renvoie null si ce meuble peut aller là, sinon la raison. Sa propre place compte comme libre.</summary>
        public string WhyCannotShift(Furniture item, Cell origin, int rotation)
        {
            int rank = furniture.IndexOf(item);
            if (rank < 0) return "Ce meuble n'est plus là.";
            furniture.RemoveAt(rank);
            Block(item, false);
            string problem = WhyCannotPlace(item.Definition, origin, rotation);
            Block(item, true);
            furniture.Insert(rank, item);
            return problem;
        }

        /// <summary>Change un meuble de place, gratuitement. Ceux du propriétaire bougent aussi, mais restent à lui.</summary>
        public bool Move(Furniture item, Cell origin, int rotation)
        {
            string problem = WhyCannotShift(item, origin, rotation);
            if (problem != null)
            {
                Notify(problem);
                return false;
            }
            if (item.Origin == origin && item.Rotation == rotation) return true;
            Remember(new Edit { From = item, Item = Shift(item, origin, rotation) });
            return true;
        }

        Furniture Shift(Furniture item, Cell origin, int rotation)
        {
            TakeAway(item);
            Furniture moved = Place(item.Definition, origin, rotation, item.Included, item.Shade);
            moved.IsBroken = item.IsBroken;
            moved.IsOn = item.IsOn;
            return moved;
        }

        public bool Sell(Furniture item)
        {
            if (item.Included)
            {
                Notify(IsStaying ? StayProblem : IsOwner ? "Ça fait partie du logement." : "Ça appartient au propriétaire.");
                return false;
            }
            if (!furniture.Contains(item)) return false;
            TakeAway(item);
            EarnSale(item.Definition.ResaleValue, item.Definition.Name);
            Remember(new Edit { Item = item, IsSale = true });
            return true;
        }

        void TakeAway(Furniture item)
        {
            furniture.Remove(item);
            foreach (SimAgent sim in sims) sim.OnFurnitureRemoved(item);
            Block(item, false);
            HomeVersion++;
            FurnitureRemoved?.Invoke(item);
        }

        /// <summary>Un tapis ou un tableau ne bouche pas le passage.</summary>
        void Block(Furniture item, bool value)
        {
            if (item.Definition.IsLoose) return;
            foreach (Cell c in item.Cells) Grid.SetBlocked(c, value);
        }

        /// <summary>Il en a un, et il n'est pas en panne.</summary>
        public bool HasWorking(string kind)
        {
            foreach (Furniture item in furniture)
                if (item.Definition.Kind == kind && !item.IsBroken) return true;
            return false;
        }

        /// <summary>Le meuble où faire ce geste : celui-ci s'il convient, sinon un autre de la maison, de préférence un qui marche. Null s'il n'y en a pas.</summary>
        public Furniture ToolFor(Craft craft, Furniture near = null)
        {
            Furniture found = null;
            foreach (Furniture item in furniture)
            {
                if (FurnitureUse.RankOf(item.Definition, craft) < 0) continue;
                if (found == null || Worth(item) > Worth(found)) found = item;
            }
            return found;
            int Worth(Furniture item) => (WhyCannotUse(item) == null ? 2 : 0) + (item == near ? 1 : 0);
        }

        /// <summary>Allume ou éteint un écran. L'éteindre fait lever ceux qui le regardaient.</summary>
        /// <returns>Pourquoi c'est impossible, ou null.</returns>
        public string Switch(Furniture item, bool isOn)
        {
            if (item == null || !item.HasSwitch) return "Rien à allumer ici.";
            if (isOn && item.IsBroken) return $"{item.Definition.Name} : en panne.";
            if (isOn && !HasPower) return "Pas de courant.";
            if (item.IsOn == isOn) return null;
            item.IsOn = isOn;
            HomeVersion++;
            if (!isOn)
                foreach (SimAgent sim in sims) sim.OnSwitchedOff(item);
            return null;
        }

        const int FarthestSeat = 8;

        /// <summary>Le meilleur siège libre pour regarder cette télé : devant elle, sans mur entre les deux, et pas tourné de dos. Null s'il n'y en a pas.</summary>
        internal Furniture SeatFor(Furniture screen)
        {
            if (screen.Definition.Kind != "tv") return null;
            Furniture best = null;
            float least = float.MaxValue;
            foreach (Furniture seat in furniture)
            {
                if (seat.Origin.Level != screen.Origin.Level || seat.IsFull || !FurnitureUse.IsSeat(seat.Definition)) continue;
                float x = Middle(seat.Origin.X, seat.SizeX) - Middle(screen.Origin.X, screen.SizeX), y = Middle(seat.Origin.Y, seat.SizeY) - Middle(screen.Origin.Y, screen.SizeY);
                float ahead = x * screen.Front.X + y * screen.Front.Y, aside = Math.Abs(x * screen.Front.Y) + Math.Abs(y * screen.Front.X);
                // De côté, il ne verrait que la tranche de l'écran ; de dos, rien.
                if (ahead < 0.9f || ahead > FarthestSeat || aside > ahead + 1.5f || x * seat.Front.X + y * seat.Front.Y > 0.6f) continue;
                float turned = x * seat.Front.X + y * seat.Front.Y > -0.6f ? 4f : 0f, score = ahead + 1.5f * aside + turned;
                if (score >= least || IsWallBetween(screen, x, y)) continue;
                least = score;
                best = seat;
            }
            return best;
        }

        static float Middle(int origin, int size) => origin + (size - 1) / 2f;

        bool IsWallBetween(Furniture screen, float x, float y)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(2f * (Math.Abs(x) + Math.Abs(y))));
            float fromX = Middle(screen.Origin.X, screen.SizeX), fromY = Middle(screen.Origin.Y, screen.SizeY);
            Cell last = At(0f);
            for (int i = 1; i <= steps; i++)
            {
                Cell next = At(i / (float)steps);
                if (next.X != last.X && Grid.HasWallBetween(last, new Cell(next.X, last.Y, last.Level))) return true;
                if (next.Y != last.Y && Grid.HasWallBetween(new Cell(next.X, last.Y, last.Level), next)) return true;
                last = next;
            }
            return false;

            Cell At(float share) => new Cell((int)Math.Floor(fromX + x * share + 0.5f), (int)Math.Floor(fromY + y * share + 0.5f), screen.Origin.Level);
        }

        /// <summary>D'où se servir d'un meuble. Quand l'avant est pris, par une chaise poussée contre le bureau par exemple, on se glisse par le côté.</summary>
        internal List<Cell> CellsToUse(Furniture item)
        {
            List<Cell> cells = item.AccessCells(Grid);
            if (cells.Count > 0) return cells;
            Around(item);
            foreach (Cell cell in item.Cells)
            {
                Cell front = cell + item.Front;
                Furniture chair = item.Covers(front) || Grid.HasWallBetween(cell, front) ? null : FurnitureAt(front);
                if (chair != null && FurnitureUse.IsSeat(chair.Definition)) Around(chair);
            }
            return cells;

            void Around(Furniture one)
            {
                foreach (Cell cell in one.Cells)
                    foreach (Cell direction in HouseGrid.Directions)
                    {
                        Cell next = cell + direction;
                        if (!item.Covers(next) && Grid.CanStep(cell, next) && !cells.Contains(next)) cells.Add(next);
                    }
            }
        }

        /// <summary>La cuisinière où il se tient pour préparer une recette : celle qu'il a touchée, sinon la première libre.</summary>
        internal Furniture StoveFor(Furniture touched)
        {
            if (touched != null && touched.Definition.Kind == "stove" && !touched.IsBroken && !touched.IsFull) return touched;
            return furniture.Find(item => item.Definition.Kind == "stove" && !item.IsBroken && !item.IsFull);
        }

        /// <summary>« stove » vaut pour toutes les cuisinières.</summary>
        public bool Owns(string kind)
        {
            foreach (Furniture item in furniture)
                if (item.Definition.Kind == kind) return true;
            return false;
        }

        /// <summary>Le meuble posé là, sinon ce qui est accroché au-dessus, sinon le tapis.</summary>
        public Furniture FurnitureAt(Cell cell)
        {
            foreach (Furniture item in furniture)
                if (!item.Definition.IsLoose && item.Covers(cell)) return item;
            foreach (Furniture item in furniture)
                if (item.Definition.IsHung && item.Covers(cell)) return item;
            foreach (Furniture item in furniture)
                if (item.Covers(cell)) return item;
            return null;
        }

        /// <summary>L'appareil en panne qui couvre cette case, ou null.</summary>
        public Furniture BrokenAt(Cell cell)
        {
            foreach (Furniture item in furniture)
                if (item.IsBroken && item.Covers(cell)) return item;
            return null;
        }

        /// <summary>Un climatiseur et une télé partagent une case. Le serveur n'envoie que la case : rotation vaut alors 1 pour ce qui est accroché.</summary>
        static bool IsSame(SaveData.Item saved, Furniture item) =>
            string.IsNullOrEmpty(saved.id) ? saved.rotation == (item.Definition.IsHung ? 1 : 0) : saved.id == item.Definition.Id;

        /// <summary>Un tapis, un tableau et un lustre tiennent sur la même case, mais pas deux tapis.</summary>
        Furniture LooseAt(Cell cell, FurnitureDefinition like)
        {
            foreach (Furniture item in furniture)
                if (item.Definition.IsLoose && item.Definition.IsFlat == like.IsFlat && item.Definition.OnWall == like.OnWall && item.Covers(cell)) return item;
            return null;
        }

        /// <summary>Bonus d'humeur apporté par la déco, plafonné.</summary>
        public int DecorBonus
        {
            get
            {
                int total = 0;
                foreach (Furniture item in furniture) total += item.Definition.Decor;
                return Math.Min(total, 10);
            }
        }

        // ---------------------------------------------------------------- Divers

        public bool TrySpend(int amount)
        {
            if (amount > Money) return false;
            Money -= amount;
            ClaimWaiting();
            return true;
        }

        /// <summary>Paie avec La Vague, puis complète en liquide. Faux, et rien n'est pris, si le total ne suffit pas.</summary>
        public bool TryPay(int amount, string label)
        {
            if (amount > Funds) return false;
            int fromWave = Wave.CanPay(1) ? Math.Min(amount, Wave.Balance) : 0;
            Wave.TryPay(fromWave, label);
            return TrySpend(amount - fromWave);
        }

        /// <summary>Le plus que l'on porte en espèces sur soi ; le surplus est perdu. La Vague, elle, n'a pas de limite.</summary>
        public const int CashLimit = 10000000;
        public int CashRoom => Math.Max(0, (isInDeal ? int.MaxValue : CashLimit) - Money);

        /// <summary>Le temps d'un déménagement : la caution rendue sert à payer l'entrée, même au-delà de la limite.</summary>
        bool isInDeal;

        /// <summary>Le prix d'une vente, sans place pour le porter ni compte La Vague : il attend l'un ou l'autre.</summary>
        int waitingCash;

        /// <summary>Espèces perdues que le joueur ne sait pas encore, et l'heure où on peut le redire.</summary>
        int lostCash;
        double nextLossNotice;
        const double LossNoticeMinutes = 60;

        /// <summary>Des espèces honnêtes. Ce qui dépasse la limite est perdu : il faut déposer avant, dans une agence La Vague.</summary>
        /// <param name="origin">Sans elle, l'agent La Vague croira le joueur sur parole.</param>
        public void Earn(int amount, CashOrigin? origin = null)
        {
            int kept = Math.Min(amount, CashRoom);
            Note(kept, origin);
            Money += kept;
            if (kept == amount) return;
            lostCash += amount - kept;
            if (Clock.TotalMinutes < nextLossNotice) return;
            Notify($"Tu portes déjà {Francs.Of(CashLimit)} : {Francs.Of(lostCash)} perdus. Dépose tes espèces dans une agence ou un distributeur La Vague.");
            lostCash = 0;
            nextLossNotice = Clock.TotalMinutes + LossNoticeMinutes;
        }

        /// <summary>Une vente ou un remboursement : en espèces si elles tiennent sur soi, sinon payé en entier sur La Vague.</summary>
        public void EarnSale(int amount, string label)
        {
            if (amount <= CashRoom) Earn(amount, CashOrigin.Sale);
            else if (Wave.IsOpen) Wave.ReceivePot(amount, label);
            else Hold(amount);
        }

        void Hold(int amount)
        {
            int kept = Math.Min(amount, CashRoom);
            Note(kept, CashOrigin.Sale);
            Money += kept;
            if (waitingCash == 0) Notify($"Tu portes déjà {Francs.Of(CashLimit)}. Le reste de la vente t'attend : ouvre un compte La Vague.");
            waitingCash += amount - kept;
        }

        /// <summary>Le logement est rendu ou vendu : ce qui dépasse la limite est payé sur La Vague.</summary>
        void EndDeal()
        {
            isInDeal = false;
            int over = Money - CashLimit;
            if (over <= 0) return;
            TakeCash(over, 0);
            EarnSale(over, "Ancien logement");
        }

        /// <summary>De l'argent illégal. Ce qu'on ne peut pas porter est perdu : aucun compte ne le prendrait.</summary>
        internal void EarnDirty(int amount)
        {
            int kept = Math.Min(amount, CashRoom);
            Money += kept;
            DirtyMoney += kept;
            if (kept < amount) Notify($"Tu ne peux pas porter plus de {Francs.Of(CashLimit)} : {Francs.Of(amount - kept)} restent sur place.");
        }

        /// <summary>Liquide dont on connaît l'origine : le seul qu'une facture accepte.</summary>
        public int CleanMoney => Money - DirtyMoney;

        /// <summary>Ce que l'on sait du liquide honnête, par CashOrigin. Le reste est d'origine inconnue.</summary>
        int[] cashOrigins = new int[(int)CashOrigin.Illegal];

        /// <summary>À appeler avant que l'argent n'arrive. Ce qui a été dépensé depuis l'est à parts égales.</summary>
        void Note(int amount, CashOrigin? origin)
        {
            TrimOrigins();
            if (origin.HasValue && amount > 0) cashOrigins[(int)origin.Value] += amount;
        }

        void TrimOrigins()
        {
            long known = 0;
            foreach (int one in cashOrigins) known += one;
            if (known == 0 || known <= CleanMoney) return;
            for (int i = 0; i < cashOrigins.Length; i++) cashOrigins[i] = (int)(cashOrigins[i] * (long)Math.Max(0, CleanMoney) / known);
        }

        /// <summary>Vrai si une part d'au moins un sur trueShare du liquide honnête vient de là, ou si l'on ignore d'où vient plus d'un sur unknownShare.</summary>
        internal bool ComesFrom(CashOrigin origin, int trueShare, int unknownShare)
        {
            TrimOrigins();
            long known = 0;
            foreach (int one in cashOrigins) known += one;
            return (CleanMoney - known) * unknownShare >= CleanMoney || (long)cashOrigins[(int)origin] * trueShare >= CleanMoney;
        }

        /// <summary>Reprend l'argent en attente dès qu'il y a de la place ou un compte.</summary>
        internal void ClaimWaiting()
        {
            if (waitingCash == 0 || CashRoom == 0 && !Wave.IsOpen) return;
            int amount = Wave.IsOpen ? waitingCash : Math.Min(waitingCash, CashRoom);
            waitingCash -= amount;
            EarnSale(amount, "Vente en attente");
        }

        internal void Store(int meals) => Provisions += meals;

        /// <summary>Liquide rendu par un commerçant ; la part illégale le reste.</summary>
        internal void TakeBack(int amount, int dirty)
        {
            if (!Law.IsOpen) dirty = 0;
            EarnDirty(dirty);
            EarnSale(amount - dirty, "Remboursement");
        }

        /// <summary>Le salaire arrive là où le joueur l'a choisi.</summary>
        void ReceivePay(int amount)
        {
            if (Wave.GetsSalary) Wave.PaySalary(amount);
            else Earn(amount, CashOrigin.Work);
        }

        /// <summary>Retire du liquide, dont une part illégale connue.</summary>
        internal void TakeCash(int amount, int dirty)
        {
            int left = DirtyMoney - dirty;
            Money -= amount;
            DirtyMoney = left;
        }

        /// <summary>L'arrestation : tout le liquide part, l'amende s'ajoute aux dettes et le travail est perdu.</summary>
        internal int SeizeAll(int fine)
        {
            int seized = Money;
            Money = 0;
            if (HasHome) Debt += fine;
            QuitJob();
            RemoveGuest();
            Player.Teleport(HomeTemplate.Entrance);
            return seized;
        }

        /// <summary>Vrai si le joueur a de quoi payer de cette façon.</summary>
        public bool CanPay(int amount, bool withWave) => withWave ? Wave.CanPay(amount) : amount <= Money;

        /// <summary>Règle une course déjà faite ; ce qui manque s'ajoute aux factures.</summary>
        public void PayRide(int amount, bool withWave, string label)
        {
            if (withWave ? Wave.TryPay(amount, label) : TrySpend(amount)) return;
            if (!TryPay(amount, label) && HasHome) Debt += amount;
        }

        /// <summary>Le repas est livré : on paie, puis on mange.</summary>
        public void EatDelivered(IEnumerable<Dish> dishes, int total, bool withWave)
        {
            PayRide(total, withWave, "UriDeliver");
            foreach (Dish dish in dishes)
            {
                dish.ApplyTo(Player.Needs);
                Report(dish.Id);
            }
        }

        /// <summary>Recette d'une course, là où le client a payé.</summary>
        public void EarnRide(int amount, bool withWave, string label)
        {
            if (withWave && Wave.CanPay(0)) Wave.EarnRide(amount, label);
            else Earn(amount, CashOrigin.Work);
        }

        /// <summary>Une amende : payée si possible, sinon ajoutée aux factures en retard.</summary>
        internal void PayFine(int amount)
        {
            if (!TryPay(amount, "Amende") && HasHome) Debt += amount;
        }

        public void Notify(string message) => Message?.Invoke(message);

        // ---------------------------------------------------------------- Sauvegarde

        static SaveData.Wall SavedWall(HouseGrid grid, WallEdge wall)
        {
            WallLook look = grid.LookOf(wall);
            return new SaveData.Wall
            {
                x = wall.X, y = wall.Y, level = wall.Level, vertical = wall.Vertical, kind = (int)look.Kind, style = look.Style, paintA = look.PaintA, paintB = look.PaintB
            };
        }

        public SaveData Save()
        {
            var data = new SaveData
            {
                cityId = City.Id, playerName = Player.Name, totalMinutes = Clock.TotalMinutes,
                money = Money, provisions = Provisions, gas = gas, studyField = Study != null ? StudyField.Index : -1, lessonsDone = LessonsDone,
                communeId = HasHome ? Commune.Id : "", housing = (int)Housing, homeParts = (int)Parts, rent = Rent, deposit = Deposit,
                debt = Debt, unpaidMonths = UnpaidMonths, monthsPaid = MonthsPaid, bills = new List<HomeBill>(bills),
                jobId = Job != null ? Job.Id : "", jobLevel = JobLevel, daysWorked = DaysWorked, unpaidPay = unpaidPay,
                tontine = Tontine, persona = Persona.Id,
                lastEventId = lastEventId ?? "", nextEventAt = nextEventAt, blackoutDay = blackoutDay,
                pendingEventId = PendingEvent != null ? PendingEvent.Id : "",
                lastWorkDay = Player.LastWorkDay, lastGuestDay = lastGuestDay, eventExpiresAt = eventExpiresAt
            };
            for (int i = 0; i < levels.Length; i++) data.diplomas[i] = (int)levels[i];
            Player.SaveTo(data);
            Law.SaveTo(data);
            Hospital.SaveTo(data);
            Phone.SaveTo(data);
            Wave.SaveTo(data);
            Bag.SaveTo(data);
            Orders.SaveTo(data);
            Meals.SaveTo(data);
            Arts.SaveTo(data);
            Closet.SaveTo(data);
            Quiz.SaveTo(data);
            Garage.SaveTo(data);
            Businesses.SaveTo(data);
            Skills.SaveTo(data);
            Pastimes.SaveTo(data);
            Garden.SaveTo(data);
            Feelings.SaveTo(data);
            Dreams.SaveTo(data);
            Neighbours.SaveTo(data);
            Quarter.SaveTo(data);
            Household.SaveTo(data);
            Love.SaveTo(data);
            Family.SaveTo(data);
            data.traits = Traits.Ids;
            data.isPassive = !IsFree;
            data.workBonus = workBonus;
            data.tasksDone = TasksDone;
            data.merits = Merits;
            data.dirtyMoney = DirtyMoney;
            TrimOrigins();
            data.cashOrigins = (int[])cashOrigins.Clone();
            data.waitingCash = waitingCash;
            data.homeOpen = IsHomeOpen;
            data.lendsBedAndShower = LendsBedAndShower;
            data.isOwner = IsOwner;
            data.homePrice = HomePrice;
            data.homeLot = HomeLot?.Id ?? "";
            data.homePlot = HomePlot + 1;
            data.stayUntil = StayUntil;
            data.homeProperty = HomeProperty;
            data.stayProperty = StayProperty;
            data.main = main;
            SaveSite(data);
            data.extension = (int)Extension;
            data.extensionUntil = ExtensionUntil;
            data.lastExamDay = lastExamDay;
            foreach (ActiveWish active in wishes) data.wishes.Add(new SaveData.WishState { id = active.Wish.Id, done = active.Done });
            for (int i = 0; i < Needs.Count; i++) data.needs[i] = Player.Needs[(NeedType)i];
            foreach (Furniture item in furniture)
                data.furniture.Add(new SaveData.Item
                {
                    id = item.Definition.Id, x = item.Origin.X, y = item.Origin.Y, level = item.Origin.Level,
                    rotation = item.Rotation, included = item.Included, broken = item.IsBroken, on = item.IsOn, shade = item.Shade
                });
            foreach (WallEdge wall in Grid.Walls) data.walls.Add(SavedWall(Grid, wall));
            foreach (Cell cell in Grid.Floors) data.floors.Add(new SaveData.Floor { x = cell.X, y = cell.Y, level = cell.Level, style = Grid.FloorOf(cell) });
            data.roof = Grid.Roof;
            data.stairs = Grid.StairStyle;
            data.lift = Grid.LiftStyle;
            data.lowestLevel = Grid.LowestLevel;
            data.highestLevel = Grid.HighestLevel;
            data.undoCount = UndoCount;
            data.redoCount = RedoCount;
            return data;
        }

        public static World Load(City city, SaveData data, int seed)
        {
            var world = new World(city, data.playerName, seed)
            {
                MonthsPaid = data.monthsPaid, unpaidPay = data.unpaidPay,
                DaysWorked = data.daysWorked, lastEventId = data.lastEventId, nextEventAt = data.nextEventAt,
                eventExpiresAt = data.eventExpiresAt, lastGuestDay = data.lastGuestDay, lastExamDay = data.lastExamDay
            };
            world.ShowLife(data);
            world.ShowPhone(data);
            world.ShowNeighbours(data);
            world.ShowLove(data);
            world.waitingCash = data.waitingCash;
            world.workBonus = data.workBonus;
            world.TasksDone = data.tasksDone;
            world.ShowBag(data);
            world.ShowOrders(data);
            world.ShowArts(data);
            world.ShowHome(data);
            world.Meals.LoadFrom(data);
            world.ForgetEdits();
            world.lastDay = world.Clock.Day;
            world.Player.LastWorkDay = data.lastWorkDay;
            world.Player.LoadFrom(data);
            return world;
        }

        // ---------------------------------------------------------------- Copie sur le téléphone

        /// <summary>Reprend l'argent, les besoins et la situation envoyés par le serveur.</summary>
        public void ShowLife(SaveData data)
        {
            Clock = new GameClock(data.totalMinutes);
            Money = data.money;
            DirtyMoney = data.dirtyMoney;
            // Une partie d'avant la question de l'agent n'en sait rien.
            for (int i = 0; i < cashOrigins.Length; i++) cashOrigins[i] = data.cashOrigins != null && i < data.cashOrigins.Length ? data.cashOrigins[i] : 0;
            SetAccess(data.homeOpen, data.lendsBedAndShower);
            IsOwner = data.isOwner;
            HomePrice = data.homePrice;
            HomeLot = Lot.Parse(City, data.homeLot);
            HomePlot = data.homePlot - 1;
            StayUntil = data.stayUntil;
            HomeProperty = data.homeProperty ?? "";
            StayProperty = data.stayProperty ?? "";
            main = data.main;
            ShowSite(data);
            Extension = (HomeParts)data.extension;
            ExtensionUntil = data.extensionUntil;
            Provisions = data.provisions;
            gas = data.gas;
            // Une partie d'avant peut compter moins de filières.
            for (int i = 0; i < levels.Length; i++) levels[i] = i < data.diplomas.Length ? (Education)data.diplomas[i] : Education.Bac;
            StudyField = data.studyField >= 0 ? StudyField.All[data.studyField] : null;
            Study = StudyField != null ? Degree.After(LevelIn(StudyField)) : null;
            LessonsDone = data.lessonsDone;
            Quiz.Load(data);
            Rent = data.rent;
            Deposit = data.deposit;
            Debt = data.debt;
            UnpaidMonths = data.unpaidMonths;
            bills.Clear();
            if (data.bills != null) bills.AddRange(data.bills);
            Job = Job.Find(data.jobId);
            JobLevel = Math.Max(1, Math.Min(Job.MaxLevel, data.jobLevel));
            Merits = data.merits;
            Tontine = data.tontine ?? new Tontine();
            Persona = Persona.Find(data.persona);
            Traits.Set(Traits.Parse(data.traits));
            IsFree = !data.isPassive;
            Feelings.LoadFrom(data);
            Dreams.LoadFrom(data);
            Law.LoadFrom(data);
            Hospital.LoadFrom(data);
            Garage.LoadFrom(data);
            Businesses.LoadFrom(data);
            Skills.LoadFrom(data);
            Pastimes.LoadFrom(data);
            Garden.LoadFrom(data);
            Household.LoadFrom(data);
            Family.LoadFrom(data);
            foreach (Furniture item in furniture) item.IsBroken = data.furniture.Exists(saved => saved.broken && saved.At() == item.Origin && IsSame(saved, item));
            ChangeLooks();
            wishes.Clear();
            foreach (SaveData.WishState saved in data.wishes)
            {
                Wish wish = Wish.Find(saved.id);
                if (wish != null) wishes.Add(new ActiveWish { Wish = wish, Done = saved.done });
            }
            blackoutDay = data.blackoutDay;
            PendingEvent = LifeEvents.Find(data.pendingEventId);
            for (int i = 0; i < Needs.Count; i++) Player.Needs[(NeedType)i] = data.needs[i];
        }

        /// <summary>Reprend les puces, les forfaits et le compte La Vague.</summary>
        public void ShowPhone(SaveData data)
        {
            Phone.LoadFrom(data);
            Wave.LoadFrom(data);
        }

        /// <summary>Reprend les relations avec les voisins, et la vie du quartier.</summary>
        public void ShowNeighbours(SaveData data)
        {
            Quarter.LoadFrom(data);
            Neighbours.LoadFrom(data);
        }

        /// <summary>Reprend l'histoire d'amour. Elle ne l'ouvre pas : seul Love.Open le fait.</summary>
        public void ShowLove(SaveData data) => Love.LoadFrom(data);

        /// <summary>Reprend les commandes UriEx et les cartons.</summary>
        public void ShowOrders(SaveData data) => Orders.LoadFrom(data);

        /// <summary>Reprend ses œuvres et sa notoriété envoyées par le serveur.</summary>
        public void ShowArts(SaveData data) => Arts.LoadFrom(data);

        /// <summary>Reprend le sac, les reçus et la garde-robe.</summary>
        public void ShowBag(SaveData data)
        {
            Bag.LoadFrom(data);
            Closet.LoadFrom(data);
        }

        /// <summary>
        /// Reprend le logement, les murs, les sols et les meubles. Seul ce qui a changé est annoncé :
        /// l'affichage n'est refait en entier qu'à un déménagement.
        /// </summary>
        public void ShowHome(SaveData data)
        {
            Commune commune = City.Find(data.communeId);
            var type = (HousingType)data.housing;
            var parts = (HomeParts)data.homeParts;
            bool moved = commune != Commune || type != Housing || parts != Parts;
            Commune = commune;
            Housing = type;
            Parts = parts;

            var before = new List<Furniture>(furniture);
            var added = new List<Furniture>();
            furniture.Clear();
            Grid = HomeTemplate.EmptyLot(type);
            foreach (SaveData.Floor floor in data.floors) Grid.SetFloor(new Cell(floor.x, floor.y, floor.level), (byte)floor.style);
            foreach (SaveData.Wall wall in data.walls)
                Grid.SetWall(new WallEdge(wall.x, wall.y, wall.vertical, wall.level), new WallLook((WallKind)wall.kind, (byte)wall.style, (byte)wall.paintA, (byte)wall.paintB));
            Grid.Roof = (byte)data.roof;
            Grid.StairStyle = (byte)data.stairs;
            Grid.LiftStyle = (byte)data.lift;
            Grid.LowestLevel = data.lowestLevel;
            Grid.HighestLevel = data.highestLevel;
            HomeTemplate.AddPassages(Grid, parts, type);
            UndoCount = data.undoCount;
            RedoCount = data.redoCount;
            foreach (SaveData.Item saved in data.furniture)
            {
                var origin = new Cell(saved.x, saved.y, saved.level);
                Furniture item = before.Find(f => f.Definition.Id == saved.id && f.Origin == origin
                    && f.Rotation == saved.rotation && f.Included == saved.included && f.Shade == saved.shade);
                if (item != null) before.Remove(item);
                else added.Add(item = new Furniture(FurnitureCatalog.Get(saved.id), origin, saved.rotation, saved.included, saved.shade));
                Block(item, true);
                item.IsBroken = saved.broken;
                item.IsOn = saved.on;
                furniture.Add(item);
            }

            if (moved)
            {
                HomeChanged?.Invoke();
                return;
            }
            foreach (Furniture item in before) FurnitureRemoved?.Invoke(item);
            foreach (Furniture item in added) FurnitureAdded?.Invoke(item);
            ChangeLooks();
            WallsChanged?.Invoke();
        }
    }
}
