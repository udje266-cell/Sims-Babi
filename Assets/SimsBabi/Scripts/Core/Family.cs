using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Les enfants du joueur : un bébé, une adoption, ou un petit cousin que la famille lui confie. Trois au plus.
    /// Un enfant ne grandit, n'a faim et ne coûte que quand le joueur est connecté. Il n'est jamais en danger : sans personne à la maison,
    /// une nounou ou un parent le garde, et ce que le joueur ne peut pas payer, la famille le prend en charge.
    /// Bébé et adoption ne viennent qu'à un joueur adulte (Love.IsOpen, décidé par le serveur) ; le petit cousin vient chez tout le monde.
    /// </summary>
    public sealed class Family
    {
        public const int MaxChildren = 3;

        /// <summary>
        /// Les enfants et les bébés sont masqués (demandé par le créateur le 31 décembre 2026) : ils viendront plus tard.
        /// Rien n'est supprimé. Une famille déjà enregistrée est gardée telle quelle, sans bouger ni rien coûter ; mettre vrai la fait revenir.
        /// </summary>
        public static bool IsShown = false;

        static readonly List<Child> Nobody = new List<Child>();

        // Prix par mois de jeu ou par fois, proposés : sources dans Docs/SUITE_VIE.md.
        public const int DiaperCost = 20000, PublicSchoolCost = 3000, PrivateSchoolCost = 25000, CanteenCost = 5000,
            AdoptionCost = 75000, SuppliesCost = 30000, NannyCost = 2000;

        // Jours de jeu passés avec le joueur connecté.
        public const int BabyDays = 5, ChildDays = 14, TeenTraitDays = 7, BirthDays = 3, AdoptionDays = 4;
        const int CousinStartDays = 3;

        public const float SchoolFrom = 7.5f, SchoolUntil = 16f;
        const float HomeworkUntil = 20.5f;
        const float NeedsFloor = 25f, NannyFloor = 55f, Neglected = 35f, Full = 92f;
        const float NannyAfter = 60f;
        const int FirstHoliday = 7, LastHoliday = 8, SchoolStart = 9;
        const int MinSchoolDays = 3, FussEvery = 3, CousinEvery = 6, SickOfWaiting = 2;
        const double FussChance = 0.16, CousinChance = 0.12, YesChance = 0.45, MarriedBonus = 0.2;
        const float LowestGrade = 5f, HighestGrade = 20f, ProudFrom = 14f;

        enum Event { Arrival, Birthday, Supplies, Report, Mischief, Quarrel }

        internal const string Prefix = "enfant_";
        internal const string CousinEvent = Prefix + "cousin";
        static readonly string[] EventIds = { Prefix + "arrivee", Prefix + "anniversaire", Prefix + "rentree", Prefix + "bulletin", Prefix + "betise", Prefix + "dispute" };
        internal static bool IsFamily(LifeEvent lifeEvent) => lifeEvent.Id.StartsWith(Prefix, StringComparison.Ordinal);

        static readonly string[] Girls = { "Grâce", "Maïmouna", "Esther", "Inès", "Naya", "Aminata", "Prisca", "Leïla" };
        static readonly string[] Boys = { "Ismaël", "Kader", "Noé", "Ange", "Samuel", "Bakary", "Loïc", "Élie" };

        /// <summary>Les petits cousins que la famille peut confier. Le rang sert dans les sauvegardes : on ajoute à la fin.</summary>
        static readonly KeyValuePair<string, bool>[] Cousins =
        {
            new KeyValuePair<string, bool>("Junior", false), new KeyValuePair<string, bool>("Naomi", true), new KeyValuePair<string, bool>("Cédric", false), new KeyValuePair<string, bool>("Rokia", true)
        };

        /// <summary>Ce que chaque sorte de soin peut donner.</summary>
        static readonly string[][] TraitsBy =
        {
            new[] { "sociable", "optimiste", "zen" }, new[] { "drole", "sportif", "aventurier" }, new[] { "travailleur", "zen", "bricoleur" },
            new[] { "leve_tot", "maniaque", "travailleur" }, new[] { "solitaire", "tetu", "nerveux" }
        };

        readonly World world;
        readonly Random dice;
        readonly List<Child> children = new List<Child>();

        /// <summary>Événements à raconter, l'un après l'autre : genre et place de l'enfant.</summary>
        readonly List<int> stories = new List<int>();

        /// <summary>L'enfant dont parle l'événement ouvert, ou -1.</summary>
        int told = -1;

        /// <summary>Le petit cousin que la famille propose (rang dans Cousins), ou -1, et le jour de la demande.</summary>
        int cousin = -1, cousinDay = -CousinEvery;
        int askedDay = -1, fussDay = -FussEvery, nannyDay = -1;
        float aloneMinutes;
        int placedVersion = -1;

        internal Family(World world, int seed)
        {
            this.world = world;
            // Des dés à part, comme pour la maisonnée.
            dice = new Random(seed * 19 + 7);
        }

        public IReadOnlyList<Child> All => IsShown ? children : Nobody;

        int Today => world.Clock.Day;

        public Child At(int slot) => !IsShown ? null : Saved(slot);

        Child Saved(int slot) => children.Find(child => child.Slot == slot);

        /// <summary>« enfant0 » ; null s'il est inconnu.</summary>
        public Child Find(string id) => !IsShown ? null : children.Find(child => child.Id == id);

        internal bool HasLittleOnes => IsShown && children.Exists(child => child.Stage != ChildStage.Teen);
        internal bool HasPupils => IsShown && children.Exists(child => child.Stage != ChildStage.Baby);

        // ---------------------------------------------------------------- L'attente

        /// <summary>Un enfant est attendu : d'où il vient, son âge à l'arrivée, et le temps qui reste (joueur connecté).</summary>
        public bool IsExpecting { get; private set; }
        public ChildOrigin ExpectedOrigin { get; private set; }
        public ChildStage ExpectedStage { get; private set; }
        public double ExpectedMinutes { get; private set; }

        public string ExpectingLabel
        {
            get
            {
                int days = Math.Max(1, (int)Math.Ceiling(ExpectedMinutes / GameClock.MinutesPerDay));
                return $"{(ExpectedOrigin == ChildOrigin.Birth ? "Un bébé arrive" : "Votre dossier avance, réponse")} dans {days} jour{(days > 1 ? "s" : "")}";
            }
        }

        /// <summary>Le compagnon du jeu qui habite ici, ou null.</summary>
        Neighbour PartnerHere => world.Love.IsOpen && world.Household.Has(world.Love.Partner) ? world.Love.Partner : null;

        /// <summary>Le joueur a droit à un bébé et à une adoption : son compte est adulte.</summary>
        public bool CanFound => IsShown && world.Love.IsOpen;

        /// <summary>Lits pris par les enfants. Un bébé a le sien, à barreaux.</summary>
        public int BedsNeeded => !IsShown ? 0 : children.FindAll(child => child.Stage != ChildStage.Baby).Count + (IsExpecting && ExpectedStage != ChildStage.Baby ? 1 : 0);

        int Cribs
        {
            get
            {
                int count = 0;
                foreach (Furniture item in world.Furniture)
                    if (item.Definition.Kind == CribId) count++;
                return count;
            }
        }

        public const string CribId = "baby_crib";

        string WhyNoPlace(ChildStage stage)
        {
            string problem = world.Household.WhyIsNoHome() ?? (world.IsStaying ? "Pas dans une résidence" : null);
            if (problem != null) return problem;
            if (children.Count + (IsExpecting ? 1 : 0) >= MaxChildren) return "Déjà trois enfants";
            if (stage != ChildStage.Baby) return world.Household.FreeBeds <= 0 ? "Il faut un lit libre" : null;
            return Cribs <= children.FindAll(child => child.Stage == ChildStage.Baby).Count ? "Il faut un lit bébé" : null;
        }

        /// <summary>Null si le couple peut en parler maintenant.</summary>
        public string WhyCannotHaveBaby() =>
            !CanFound ? "Pas possible" : PartnerHere == null ? "Il faut vivre en couple" : IsExpecting ? "Un enfant est déjà attendu" : WhyNoPlace(ChildStage.Baby) ?? (askedDay == Today ? "Reparlez-en demain" : null);

        public string WhyCannotAdopt(ChildStage stage)
        {
            if (!CanFound || stage == ChildStage.Teen) return "Pas possible";
            if (IsExpecting) return "Un enfant est déjà attendu";
            string problem = WhyNoPlace(stage);
            if (problem != null) return problem;
            if (PartnerHere != null && askedDay == Today) return "Reparlez-en demain";
            return world.Funds < AdoptionCost ? $"Il faut {Francs.Of(AdoptionCost)}" : null;
        }

        /// <summary>L'autre est-il d'accord ? On ne lui demande qu'une fois par jour.</summary>
        bool PartnerAgrees()
        {
            Neighbour partner = PartnerHere;
            if (partner == null) return true;
            askedDay = Today;
            double chance = YesChance + (world.Love.HeartOf(partner) - Love.HomeFrom) / 100.0 + (world.Love.Stage == LoveStage.Married ? MarriedBonus : 0);
            if (dice.NextDouble() < chance) return true;
            world.Notify($"{partner.Name} préfère attendre encore un peu. Vous en reparlerez.");
            return false;
        }

        /// <summary>Le couple décide d'avoir un enfant, si les deux le veulent.</summary>
        public bool PlanBaby()
        {
            if (WhyCannotHaveBaby() != null || !PartnerAgrees()) return false;
            Expect(ChildOrigin.Birth, ChildStage.Baby, BirthDays);
            world.Notify($"{world.Love.Partner.Name} est d'accord : votre famille va s'agrandir ! Le bébé arrive dans {BirthDays} jours.");
            return true;
        }

        /// <summary>Un dossier, seul ou à deux. Il ne se paie que si l'autre est d'accord.</summary>
        public bool Adopt(ChildStage stage)
        {
            if (WhyCannotAdopt(stage) != null || !PartnerAgrees() || !world.TryPay(AdoptionCost, "Dossier d'adoption")) return false;
            Expect(ChildOrigin.Adoption, stage, AdoptionDays);
            world.Notify($"Dossier d'adoption déposé. Réponse dans {AdoptionDays} jours.");
            return true;
        }

        void Expect(ChildOrigin origin, ChildStage stage, int days)
        {
            IsExpecting = true;
            ExpectedOrigin = origin;
            ExpectedStage = stage;
            ExpectedMinutes = days * GameClock.MinutesPerDay;
        }

        /// <summary>Null si la famille peut confier un petit cousin au joueur.</summary>
        public string WhyCannotHostCousin() =>
            !IsShown ? "Pas possible" : children.Exists(child => child.Origin == ChildOrigin.Cousin) ? "Déjà là" : cousin >= 0 ? "La famille va t'appeler" : Today - cousinDay < CousinEvery ? "Pas avant quelques jours" : WhyNoPlace(ChildStage.Child);

        /// <summary>Le joueur propose son aide à la famille ; elle rappelle avec un prénom.</summary>
        public bool OfferCousin()
        {
            if (WhyCannotHostCousin() != null) return false;
            CallAboutCousin();
            world.Notify("Ta tante est ravie. Elle te rappelle tout de suite.");
            return true;
        }

        void CallAboutCousin()
        {
            cousin = dice.Next(Cousins.Length);
            cousinDay = Today;
        }

        internal void AcceptCousin()
        {
            if (cousin < 0) return;
            if (WhyNoPlace(ChildStage.Child) is string problem) world.Notify($"Pas possible pour l'instant : {char.ToLowerInvariant(problem[0])}{problem.Substring(1)}.");
            else
            {
                Child child = Welcome(ChildOrigin.Cousin, ChildStage.Child, Cousins[cousin].Value, Cousins[cousin].Key);
                child.IsNamed = true;
                child.Minutes = CousinStartDays * GameClock.MinutesPerDay;
                world.Notify($"{child.Name} pose son sac chez toi. Bienvenue !");
            }
            cousin = -1;
        }

        internal void DeclineCousin()
        {
            cousin = -1;
        }

        /// <summary>Le petit cousin retourne chez ses parents. Les enfants du joueur, eux, restent.</summary>
        public bool TakeCousinHome(Child child)
        {
            if (child == null || child.Origin != ChildOrigin.Cousin || !children.Contains(child)) return false;
            if (child.Due > 0) world.Notify(world.TryPay(child.Due, "Enfants : école et cantine") ? $"École et cantine de {child.Name} : {Francs.Of(child.Due)}." : "Ta famille a payé l'école et la cantine.");
            // Sa famille le garde un moment : sans ce délai, l'accueillir en boucle donnerait du bonheur sans fin.
            cousinDay = Today;
            world.RemoveBody(child);
            children.Remove(child);
            Forget(child.Slot);
            world.Notify($"{child.Name} est rentré{(child.IsGirl ? "e" : "")} chez ses parents, avec plein d'histoires à raconter.");
            return true;
        }

        void Forget(int slot)
        {
            stories.RemoveAll(story => story % MaxChildren == slot);
            if (told != slot) return;
            told = -1;
            world.CloseEvent(id => Array.IndexOf(EventIds, id) >= 0);
        }

        Child Welcome(ChildOrigin origin, ChildStage stage, bool isGirl, string name)
        {
            int slot = 0;
            while (At(slot) != null) slot++;
            var child = new Child { Slot = slot, Origin = origin, Stage = stage, IsGirl = isGirl, Name = name, LookSeed = (byte)dice.Next(256) };
            children.Add(child);
            children.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            if (stage != ChildStage.Baby) GiveTrait(child);
            world.Feelings.Feel("parent");
            world.Inspire("histoire");
            return child;
        }

        void Arrive()
        {
            bool isGirl = dice.Next(2) == 0;
            string[] names = isGirl ? Girls : Boys;
            string name = names[dice.Next(names.Length)];
            while (children.Exists(child => child.Name == name)) name = names[dice.Next(names.Length)];
            IsExpecting = false;
            Child arrived = Welcome(ExpectedOrigin, ExpectedStage, isGirl, name);
            Tell(Event.Arrival, arrived);
            if (PartnerHere != null) world.Quarter.TellAbout(NewsKind.NewChild, PartnerHere);
            if (arrived.Stage != ChildStage.Baby) Tell(Event.Supplies, arrived);
        }

        /// <summary>Le serveur a déjà passé le prénom au filtre. Une seule fois par enfant.</summary>
        public bool Name(Child child, string name)
        {
            if (child == null || child.IsNamed || string.IsNullOrWhiteSpace(name)) return false;
            child.Name = name.Trim();
            child.IsNamed = true;
            // Son personnage reprend sa place avec le nouveau prénom.
            world.PoseVersion++;
            return true;
        }

        // ---------------------------------------------------------------- Le temps qui passe

        /// <summary>Les enfants sont là quand le joueur est connecté et chez lui. Sinon ils sont chez leur grand-mère, et rien ne bouge.</summary>
        bool AreHome => world.IsPlaying && world.HasHome && !world.IsWithFamily && !world.IsStaying;

        /// <summary>Le téléphone montre où sont les enfants quand ils ne sont pas ici.</summary>
        public bool AreAtGrandma => !world.HasHome || world.IsWithFamily || world.IsStaying;

        internal void Tick(float minutes)
        {
            if (!IsShown)
            {
                foreach (Child child in children) world.RemoveBody(child);
                world.CloseEvent(id => id.StartsWith(Prefix, StringComparison.Ordinal));
                return;
            }
            bool areHome = AreHome;
            if (IsExpecting && areHome)
            {
                ExpectedMinutes -= minutes;
                if (ExpectedMinutes <= 0) Arrive();
            }
            if (children.Count == 0) return;
            foreach (Child child in children)
            {
                bool isHere = world.FindBody(child) != null;
                if (areHome && !isHere) world.AddBody(child);
                else if (!areHome && isHere) world.RemoveBody(child);
            }
            if (!areHome) return;
            Watch(minutes);
            foreach (Child child in children)
            {
                child.Minutes += minutes;
                Grow(child);
            }
            if (placedVersion != world.HomeVersion)
            {
                placedVersion = world.HomeVersion;
                foreach (Child child in children)
                    if (child.Stage == ChildStage.Baby) world.FindBody(child)?.Teleport(PlaceOf(child));
            }
        }

        /// <summary>Le bébé reste à côté de son lit ; les autres entrent par la porte.</summary>
        internal Cell PlaceOf(Child child)
        {
            if (child.Stage != ChildStage.Baby) return HomeTemplate.Entrance;
            Furniture crib = CribOf(child);
            if (crib != null)
                foreach (Cell cell in crib.AccessCells(world.Grid))
                    if (world.Grid.IsFree(cell)) return cell;
            // Sans lit, le couffin se pose à l'intérieur, au plus près de la porte : l'entrée, elle, est dehors.
            Cell best = HomeTemplate.Entrance;
            for (int far = 1; far < 12; far++)
                for (int x = -far; x <= far; x++)
                    for (int y = 1; y <= far; y++)
                    {
                        var cell = new Cell(best.X + x, best.Y + y + 1);
                        if (world.Grid.IsFree(cell) && world.Grid.IsIndoor(cell)) return cell;
                    }
            return best;
        }

        /// <summary>Son lit à barreaux, ou null : il dort alors dans un couffin.</summary>
        public Furniture CribOf(Child child)
        {
            int rank = 0;
            foreach (Child other in children)
                if (other.Stage == ChildStage.Baby && other.Slot < child.Slot) rank++;
            foreach (Furniture item in world.Furniture)
                if (item.Definition.Kind == CribId && rank-- == 0) return item;
            return null;
        }

        /// <summary>Un adulte est à la maison : le joueur, ou quelqu'un qui habite ici.</summary>
        bool IsWatched
        {
            get
            {
                if (world.Player.IsHome) return true;
                foreach (Housemate mate in world.Household.All)
                    if (world.FindBody(mate.Person) is SimAgent body && body.IsHome) return true;
                return false;
            }
        }

        /// <summary>Vrai quand la nounou, ou la famille si l'argent manque, garde les enfants.</summary>
        public bool HasNanny { get; private set; }

        void Watch(float minutes)
        {
            bool isAlone = !IsWatched && children.Exists(child => world.FindBody(child) is SimAgent body && body.IsHome);
            if (isAlone != HasNanny)
            {
                HasNanny = isAlone;
            }
            if (!isAlone) return;
            aloneMinutes += minutes;
            if (aloneMinutes < NannyAfter || nannyDay == Today) return;
            // Une fois par jour au plus. En prison ou sans argent, une voisine s'en charge pour rien.
            nannyDay = Today;
            aloneMinutes = 0f;
            bool isPaid = !world.Law.IsJailed && world.TryPay(NannyCost, "Nounou");
            world.Notify(isPaid ? $"La nounou garde les enfants : {Francs.Of(NannyCost)} pour la journée." : "Une voisine garde les enfants jusqu'à ton retour.");
        }

        /// <summary>Il n'a jamais vraiment faim ni sommeil : au pire, il réclame.</summary>
        internal void KeepSafe(Child child)
        {
            float floor = HasNanny ? NannyFloor : NeedsFloor;
            for (int i = 0; i < Needs.Count; i++) child.Needs[(NeedType)i] = Math.Max(child.Needs[(NeedType)i], floor);
            child.Needs[NeedType.Bladder] = Needs.Max;
            // Un adolescent se lave tout seul.
            if (child.Stage == ChildStage.Teen) child.Needs[NeedType.Hygiene] = Math.Max(child.Needs[NeedType.Hygiene], 70f);
        }

        void Grow(Child child)
        {
            int days = child.Stage == ChildStage.Baby ? BabyDays : child.Stage == ChildStage.Child ? ChildDays : TeenTraitDays;
            if (child.Minutes < days * GameClock.MinutesPerDay) return;
            if (child.Stage == ChildStage.Teen)
            {
                // Il reste adolescent ; son caractère finit de se former.
                if (child.OwnTraits.Count >= Trait.PerPerson) return;
                GiveTrait(child);
                child.Minutes = 0;
                return;
            }
            bool wasBaby = child.Stage == ChildStage.Baby;
            child.Stage++;
            child.Minutes = 0;
            child.Homework = HomeworkState.None;
            GiveTrait(child);
            world.RemoveBody(child);
            Tell(Event.Birthday, child);
            if (wasBaby)
            {
                Tell(Event.Supplies, child);
                if (world.Household.FreeBeds < 0) world.Notify($"{child.Name} est trop grand{(child.IsGirl ? "e" : "")} pour le lit bébé. En attendant un vrai lit, ce sera une natte.");
            }
        }

        /// <summary>Jours restants avant l'âge suivant ; -1 pour un adolescent.</summary>
        public int DaysToGrow(Child child) =>
            child.Stage == ChildStage.Teen ? -1 : Math.Max(1, (int)Math.Ceiling((child.Stage == ChildStage.Baby ? BabyDays : ChildDays) - child.Minutes / GameClock.MinutesPerDay));

        /// <summary>Un trait né de ce qu'il a le plus reçu depuis le dernier.</summary>
        void GiveTrait(Child child)
        {
            if (child.OwnTraits.Count >= Trait.PerPerson) return;
            int kind = 0;
            for (int i = 1; i < child.Cares.Length; i++)
                if (child.Cares[i] > child.Cares[kind]) kind = i;
            // Rien de particulier : le hasard choisit, sans donner un trait de solitude.
            if (child.Cares[kind] == 0) kind = dice.Next((int)CareKind.Alone);
            Array.Clear(child.Cares, 0, child.Cares.Length);
            var possible = new List<Trait>();
            foreach (string id in TraitsBy[kind])
            {
                Trait trait = Trait.Find(id);
                if (!child.OwnTraits.Exists(own => own == trait || own.IsOpposite(trait))) possible.Add(trait);
            }
            if (possible.Count == 0)
                foreach (string[] ids in TraitsBy)
                    foreach (string id in ids)
                        if (!child.OwnTraits.Exists(own => own.Id == id || own.IsOpposite(Trait.Find(id)))) possible.Add(Trait.Find(id));
            child.OwnTraits.Add(possible[dice.Next(possible.Count)]);
        }

        internal void NewDay(bool isPlaying)
        {
            aloneMinutes = 0f;
            if (!IsShown || !isPlaying || !AreHome) return;
            foreach (Child child in children)
            {
                child.Due += MonthlyCostOf(child) / GameClock.DaysPerMonth;
                bool isLow = child.Needs[child.Needs.Lowest] < Neglected;
                if (isLow) child.Cares[(int)CareKind.Alone]++;
                Grow(child, isLow ? -4f : 1f);
            }
            if (world.Clock.DayOfMonth == 0 && world.Clock.Month == SchoolStart)
                foreach (Child child in children)
                    if (child.Stage != ChildStage.Baby) Tell(Event.Supplies, child);
            Fuss();
            if (Today - cousinDay >= CousinEvery && WhyCannotHostCousin() == null && dice.NextDouble() < CousinChance) CallAboutCousin();
        }

        /// <summary>De temps en temps, une bêtise d'enfant ou une dispute d'adolescent.</summary>
        void Fuss()
        {
            if (Today - fussDay < FussEvery || stories.Count > 0) return;
            foreach (Child child in children)
            {
                if (child.Stage == ChildStage.Baby || dice.NextDouble() >= FussChance + (child.Closeness < 40f ? 0.12 : 0)) continue;
                fussDay = Today;
                Tell(child.Stage == ChildStage.Teen ? Event.Quarrel : Event.Mischief, child);
                return;
            }
        }

        static void Grow(Child child, float closeness) => child.Closeness = Math.Max(0f, Math.Min(100f, child.Closeness + closeness));

        // ---------------------------------------------------------------- L'école

        /// <summary>Du lundi au vendredi, sauf pendant les grandes vacances de juillet et d'août.</summary>
        public bool IsSchoolDay => world.Clock.IsWorkDay && (world.Clock.Month < FirstHoliday || world.Clock.Month > LastHoliday);

        internal bool GoesToSchool(Child child) =>
            child.Stage != ChildStage.Baby && IsSchoolDay && child.LastSchoolDay != Today && world.Clock.HourOfDay >= SchoolFrom && world.Clock.HourOfDay < SchoolUntil;

        internal float MinutesOfSchool => (SchoolUntil - world.Clock.HourOfDay) * 60f;

        /// <summary>L'uniforme se porte le matin d'un jour d'école, et au retour jusqu'à la fin de l'après-midi.</summary>
        public bool WearsUniform(Child child) =>
            child.Stage != ChildStage.Baby && IsSchoolDay && world.Clock.HourOfDay >= SchoolFrom - 1f && world.Clock.HourOfDay < SchoolUntil + 1.5f;

        /// <summary>Il part en classe : le maître ramasse les devoirs de la veille.</summary>
        internal void OnSchoolStarts(Child child)
        {
            if (child.Homework == HomeworkState.None) return;
            float target = child.Homework == HomeworkState.DoneTogether ? 16f : child.Homework == HomeworkState.DoneAlone ? 13f : 8f;
            if (child.IsPrivateSchool) target += 1f;
            if (child.Has("travailleur")) target += 2f;
            if (child.Closeness >= 75f) target += 1f;
            child.Grade += (target - child.Grade) * 0.2f;
            Clamp(child);
            child.Homework = HomeworkState.None;
        }

        static void Clamp(Child child) => child.Grade = Math.Max(LowestGrade, Math.Min(HighestGrade, child.Grade));

        internal void OnSchoolDone(Child child)
        {
            child.LastSchoolDay = Today;
            child.SchoolDays++;
            child.Homework = HomeworkState.ToDo;
            // La cantine, puis les copains de la cour.
            child.Needs[NeedType.Hunger] += 40f;
            child.Needs[NeedType.Social] += 25f;
            child.Needs[NeedType.Fun] += 10f;
        }

        /// <summary>De lui-même, il ouvre ses cahiers, plus ou moins vite selon son caractère.</summary>
        internal bool WantsToStudy(Child child)
        {
            if (child.Homework != HomeworkState.ToDo || world.Clock.HourOfDay < SchoolUntil || world.Clock.HourOfDay > HomeworkUntil) return false;
            return dice.NextDouble() < (child.Has("travailleur") ? 0.04 : child.Closeness >= 45f ? 0.012 : 0.006);
        }

        internal void OnStudied(Child child)
        {
            if (child.Homework != HomeworkState.ToDo) return;
            child.Homework = HomeworkState.DoneAlone;
        }

        public bool ChooseSchool(Child child, bool isPrivate)
        {
            if (child == null || child.Stage == ChildStage.Baby || child.IsPrivateSchool == isPrivate) return false;
            child.IsPrivateSchool = isPrivate;
            world.Notify($"{child.Name} est inscrit{(child.IsGirl ? "e" : "")} à l'école {(isPrivate ? "privée" : "publique")}.");
            return true;
        }

        /// <summary>Meubles dont un enfant se sert seul : son lit, un goûter au frigo, la télé, les jouets. Ni gaz, ni eau.</summary>
        internal bool MayUse(FurnitureDefinition item)
        {
            switch (item.Need)
            {
                case NeedType.Energy: return item.Pose == UsePose.Lie && (item.Kind == "bed" || !world.Owns("bed"));
                case NeedType.Hunger: return item.Kind == "fridge";
                case NeedType.Fun: return item.Department == Department.Kids || item.Kind == "sofa" || item.Kind == "tv" || item.Kind == "radio";
                default: return false;
            }
        }

        // ---------------------------------------------------------------- L'argent

        /// <summary>Ce que coûte un mois de jeu, joueur connecté tous les jours.</summary>
        public int MonthlyCostOf(Child child) => child.Stage == ChildStage.Baby ? DiaperCost : CanteenCost + (child.IsPrivateSchool ? PrivateSchoolCost : PublicSchoolCost);

        /// <summary>Ce qui sera demandé à la fin de ce mois.</summary>
        public int DueNow
        {
            get
            {
                int total = 0;
                foreach (Child child in All) total += child.Due;
                return total;
            }
        }

        /// <summary>Fin de mois : couches, école et cantine. Sans argent, la famille paie, sans dette ni reproche. Rien en l'absence du joueur.</summary>
        internal void CloseMonth(bool isPlaying)
        {
            if (!IsShown || !isPlaying || children.Count == 0) return;
            int due = DueNow;
            foreach (Child child in children)
            {
                child.Due = 0;
                if (child.SchoolDays < MinSchoolDays) continue;
                child.SchoolDays = 0;
                Tell(Event.Report, child);
            }
            if (due == 0) return;
            world.Notify(world.TryPay(due, "Enfants : école et couches") ? $"Couches, école et cantine : {Francs.Of(due)}." : "Ce mois-ci, ta famille a payé l'école et les couches. Tu la remercieras.");
        }

        // ---------------------------------------------------------------- S'en occuper

        public List<CareAct> ActsFor(Child child)
        {
            var acts = new List<CareAct>();
            foreach (CareAct act in CareAct.All)
                if (act.Fits(child.Stage) && (act.Id != CareAct.Homework || child.Homework == HomeworkState.ToDo)) acts.Add(act);
            return acts;
        }

        /// <summary>Null si le joueur peut le faire maintenant, sinon la raison, assez courte pour un bouton.</summary>
        public string WhyCannot(CareAct act, Child child)
        {
            if (act == null || child == null || !act.Fits(child.Stage)) return "Pas à son âge";
            SimAgent body = world.FindBody(child);
            if (body == null) return "N'est pas à la maison";
            if (!world.Player.IsHome) return "Rentre d'abord chez toi";
            if (!body.IsHome) return "À l'école";
            if (body.IsAsleep) return "Dort en ce moment";
            if (act.Id == CareAct.Homework && child.Homework != HomeworkState.ToDo) return "Pas de devoirs à faire";
            if (act.Id == CareAct.Praise && child.PraiseDay == Today) return "Déjà fait aujourd'hui";
            if (act.Id == CareAct.Scold && child.ScoldDay == Today) return "Déjà dit aujourd'hui";
            if (act.Id == CareAct.Meal && world.Provisions == 0) return "Plus de provisions";
            return act.Need.HasValue && child.Needs[act.Need.Value] > Full ? "Pas besoin maintenant" : null;
        }

        /// <summary>Le joueur va vers l'enfant, puis s'en occupe. Le bien se fait à la fin.</summary>
        public bool Care(CareAct act, Child child)
        {
            string problem = WhyCannot(act, child);
            if (problem == null) return world.Player.Command(SimOrder.Tend(world.FindBody(child), act));
            if (act != null && child != null) world.Notify($"{child.Name} : {char.ToLowerInvariant(problem[0])}{problem.Substring(1)}.");
            return false;
        }

        internal void OnCared(CareAct act, Child child)
        {
            // Deux ordres de suite ne comptent pas deux fois ; et il a pu partir entre-temps.
            if (!children.Contains(child) || WhyCannotFinish(act, child)) return;
            if (act.Id == CareAct.Meal) world.AddProvisions(-1);
            Needs needs = child.Needs;
            needs[NeedType.Hunger] += act.Hunger;
            needs[NeedType.Energy] += act.Energy;
            needs[NeedType.Hygiene] += act.Hygiene;
            needs[NeedType.Fun] += act.Fun;
            needs[NeedType.Social] += act.Social;
            child.Cares[(int)act.Kind]++;
            Grow(child, act.Closeness);
            if (act.Id == CareAct.Praise) child.PraiseDay = Today;
            if (act.Id == CareAct.Scold) child.ScoldDay = Today;
            if (act.Id == CareAct.Homework) child.Homework = HomeworkState.DoneTogether;
            string[] forms = act.Done.Split('|');
            world.Notify(forms[child.IsGirl && forms.Length > 1 ? 1 : 0].Replace("{enfant}", child.Name));
            world.Feelings.Feel("famille");
            world.Report(act.Activity.Id);
        }

        bool WhyCannotFinish(CareAct act, Child child) =>
            !act.Fits(child.Stage) || act.Id == CareAct.Praise && child.PraiseDay == Today || act.Id == CareAct.Scold && child.ScoldDay == Today
            || act.Id == CareAct.Meal && world.Provisions == 0
            || act.Id == CareAct.Homework && child.Homework != HomeworkState.ToDo && child.Homework != HomeworkState.DoneAlone;

        // ---------------------------------------------------------------- Les événements

        void Tell(Event kind, Child child)
        {
            int story = (int)kind * MaxChildren + child.Slot;
            if (!stories.Contains(story)) stories.Add(story);
        }

        internal LifeEvent Pending()
        {
            if (!IsShown || !AreHome || world.IsOutside) return null;
            float hour = world.Clock.HourOfDay;
            if (stories.Count > 0)
            {
                int story = stories[0];
                // Une nouvelle arrivée se fête à toute heure ; le reste attend le jour.
                if (story / MaxChildren != (int)Event.Arrival && (hour < 7f || hour > 21f)) return null;
                stories.RemoveAt(0);
                told = story % MaxChildren;
                return At(told) == null ? null : LifeEvents.Find(EventIds[story / MaxChildren]);
            }
            if (cousin < 0) return null;
            if (Today - cousinDay > SickOfWaiting || WhyNoPlace(ChildStage.Child) != null)
            {
                DeclineCousin();
                return null;
            }
            return hour >= 8f && hour < 21f ? LifeEvents.Find(CousinEvent) : null;
        }

        /// <summary>{enfant}, {accueil}, {age}, {note} et {avis}.</summary>
        internal string Fill(string text)
        {
            if (world.PendingEvent != null && world.PendingEvent.Id == CousinEvent)
                return cousin < 0 ? text : text.Replace("{enfant}", Cousins[cousin].Key).Replace("{lien}", Cousins[cousin].Value ? "petite cousine" : "petit cousin");
            Child child = At(told);
            if (child == null) return text;
            string e = child.IsGirl ? "e" : "";
            string welcome = child.Origin == ChildOrigin.Birth ? "Votre bébé est arrivé, en pleine forme, dans une couverture bien trop grande."
                : $"Dossier accepté ! {child.Name} découvre la maison, pièce par pièce.";
            string grade = child.Grade >= 16f ? "Excellent travail." : child.Grade >= ProudFrom ? "Très bien, continue." : child.Grade >= 10f ? "Peut mieux faire, et le sait." : "Des efforts à faire, avec un peu d'aide.";
            return text.Replace("{enfant}", child.Name).Replace("{accueil}", welcome).Replace("{note}", Math.Round(child.Grade).ToString()).Replace("{avis}", grade)
                .Replace("{age}", child.Stage == ChildStage.Teen ? $"adolescent{e}" : $"grand{e}").Replace("{pronom}", child.Pronoun).Replace("{e}", e);
        }

        /// <summary>Ce qu'un choix change pour l'enfant de l'événement.</summary>
        internal void React(CareKind kind, float closeness, float fun = 0f, float grade = 0f)
        {
            Child child = At(told);
            if (child == null) return;
            child.Cares[(int)kind] += 2;
            Grow(child, closeness);
            child.Needs[NeedType.Fun] += fun;
            child.Grade += grade;
            Clamp(child);
        }

        internal void OnReport()
        {
            Child child = At(told);
            if (child == null) return;
            if (child.Grade >= ProudFrom) world.Feelings.Feel("fier");
            else world.Inspire("devoirs");
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            SaveData.FamilyState state = data.family;
            foreach (Child child in children)
            {
                var saved = new SaveData.ChildState
                {
                    slot = child.Slot, name = child.Name, isGirl = child.IsGirl, stage = (int)child.Stage, origin = (int)child.Origin, look = child.LookSeed, isNamed = child.IsNamed,
                    minutes = child.Minutes, closeness = child.Closeness, grade = child.Grade, isPrivate = child.IsPrivateSchool, homework = (int)child.Homework, schoolDay = child.LastSchoolDay,
                    schoolDays = child.SchoolDays, praiseDay = child.PraiseDay, scoldDay = child.ScoldDay, due = child.Due, traits = string.Join(",", child.OwnTraits.ConvertAll(trait => trait.Id)), cares = (int[])child.Cares.Clone()
                };
                for (int i = 0; i < Needs.Count; i++) saved.needs[i] = child.Needs[(NeedType)i];
                state.children.Add(saved);
            }
            state.isExpecting = IsExpecting;
            state.expectedOrigin = (int)ExpectedOrigin;
            state.expectedStage = (int)ExpectedStage;
            state.expectedMinutes = ExpectedMinutes;
            state.stories = new List<int>(stories);
            state.told = told;
            state.cousin = cousin;
            state.cousinDay = cousinDay;
            state.askedDay = askedDay;
            state.fussDay = fussDay;
            state.nannyDay = nannyDay;
            state.hasNanny = HasNanny;
        }

        internal void LoadFrom(SaveData data)
        {
            SaveData.FamilyState state = data.family;
            // Une partie d'avant cette étape.
            if (state == null) return;
            var before = new List<Child>(children);
            children.Clear();
            foreach (SaveData.ChildState saved in state.children ?? new List<SaveData.ChildState>())
            {
                if (saved.slot < 0 || saved.slot >= MaxChildren || Saved(saved.slot) != null) continue;
                // Le téléphone relit la vie plusieurs fois par seconde : chacun garde son objet.
                Child child = before.Find(each => each.Slot == saved.slot) ?? new Child { Slot = saved.slot };
                child.Name = saved.name ?? "";
                child.IsGirl = saved.isGirl;
                child.Stage = (ChildStage)Math.Max(0, Math.Min((int)ChildStage.Teen, saved.stage));
                child.Origin = (ChildOrigin)saved.origin;
                child.LookSeed = saved.look;
                child.IsNamed = saved.isNamed;
                child.Minutes = saved.minutes;
                child.Closeness = saved.closeness;
                child.Grade = saved.grade;
                child.IsPrivateSchool = saved.isPrivate;
                child.Homework = (HomeworkState)saved.homework;
                child.LastSchoolDay = saved.schoolDay;
                child.SchoolDays = saved.schoolDays;
                child.PraiseDay = saved.praiseDay;
                child.ScoldDay = saved.scoldDay;
                child.Due = saved.due;
                child.OwnTraits.Clear();
                foreach (string id in (saved.traits ?? "").Split(','))
                    if (Trait.Find(id) is Trait trait) child.OwnTraits.Add(trait);
                for (int i = 0; saved.cares != null && i < child.Cares.Length && i < saved.cares.Length; i++) child.Cares[i] = saved.cares[i];
                for (int i = 0; saved.needs != null && i < Needs.Count && i < saved.needs.Length; i++) child.Needs[(NeedType)i] = saved.needs[i];
                children.Add(child);
            }
            IsExpecting = state.isExpecting;
            ExpectedOrigin = (ChildOrigin)state.expectedOrigin;
            ExpectedStage = (ChildStage)state.expectedStage;
            ExpectedMinutes = state.expectedMinutes;
            stories.Clear();
            if (state.stories != null) stories.AddRange(state.stories.FindAll(story => story >= 0 && story < EventIds.Length * MaxChildren));
            told = state.told;
            cousin = state.cousin < Cousins.Length ? state.cousin : -1;
            cousinDay = state.cousinDay;
            askedDay = state.askedDay;
            fussDay = state.fussDay;
            nannyDay = state.nannyDay;
            HasNanny = state.hasNanny;
        }
    }
}
