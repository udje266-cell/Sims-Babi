using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    public enum SimState { Idle, Walking, Using, Talking, Busy, Away }

    public enum OrderKind { Move, Use, Talk, Activity, Work }

    public sealed class SimOrder
    {
        public OrderKind Kind { get; private set; }
        public Cell Cell { get; private set; }
        public Furniture Furniture { get; private set; }
        public SimAgent Other { get; private set; }

        /// <summary>Le siège où il s'installe pour regarder la télé, ou null.</summary>
        public Furniture Seat { get; internal set; }

        /// <summary>Le meuble sur lequel ou devant lequel il se tient.</summary>
        public Furniture On => Seat ?? Furniture;

        /// <summary>Il prépare une recette, le temps du mini-jeu : rien à payer ni à gagner ici (voir Pastimes).</summary>
        internal bool IsRecipe { get; private set; }
        public Activity Activity { get; private set; }

        /// <summary>Voisin que l'on retrouve pendant la sortie, ou null.</summary>
        public Neighbour Company { get; private set; }

        /// <summary>Ce que l'on vient dire à un voisin, une fois devant lui ; null pour une simple discussion.</summary>
        internal Topic Topic { get; set; }

        /// <summary>Un mot ou un geste tendre à la place (voir Love).</summary>
        internal LoveAct Act { get; set; }

        /// <summary>S'occuper d'un enfant, une fois devant lui (voir Family).</summary>
        internal CareAct Care { get; private set; }
        internal Child Child { get; private set; }

        /// <summary>Vrai si l'habitant a décidé seul ; un ordre du joueur passe alors devant.</summary>
        public bool Autonomous { get; private set; }

        public static SimOrder MoveTo(Cell cell, bool autonomous = false) =>
            new SimOrder { Kind = OrderKind.Move, Cell = cell, Autonomous = autonomous };

        /// <summary>Ce qu'il fait une fois arrivé, les cases d'où il peut le faire, et vers où il se tourne ; null pour un simple pas.</summary>
        internal Activity Then { get; private set; }
        internal ICollection<Cell> Places { get; private set; }
        internal Cell Toward { get; private set; }

        internal static SimOrder GoAndDo(Activity activity, ICollection<Cell> places, Cell toward) =>
            new SimOrder { Kind = OrderKind.Move, Then = activity, Places = places, Toward = toward };

        /// <summary>Rang de ce que l'on en fait (voir FurnitureUse).</summary>
        public int UseRank { get; private set; }
        public FurnitureUse Way => FurnitureUse.At(Furniture.Definition, UseRank);

        public static SimOrder Use(Furniture furniture, bool autonomous = false, int use = 0) =>
            new SimOrder { Kind = OrderKind.Use, Furniture = furniture, Autonomous = autonomous, UseRank = use };

        internal static SimOrder Cook(Furniture stove) => new SimOrder { Kind = OrderKind.Use, Furniture = stove, IsRecipe = true };

        public static SimOrder TalkTo(SimAgent other, bool autonomous = false, Topic topic = null) =>
            new SimOrder { Kind = OrderKind.Talk, Other = other, Autonomous = autonomous, Topic = topic };

        public static SimOrder Do(Activity activity, bool autonomous = false, Neighbour company = null) =>
            new SimOrder { Kind = OrderKind.Activity, Activity = activity, Autonomous = autonomous, Company = company };

        internal static SimOrder Tend(SimAgent child, CareAct act) => new SimOrder { Kind = OrderKind.Talk, Other = child, Care = act, Child = child.Child };

        /// <summary>Arrivé devant l'enfant : l'ordre devient le geste lui-même.</summary>
        internal SimOrder Started() => new SimOrder { Kind = OrderKind.Activity, Activity = Care.Activity, Care = Care, Child = Child };

        internal static SimOrder Work() => new SimOrder { Kind = OrderKind.Work };

        /// <summary>Numéro dans la file, pour pouvoir retirer celui-là et pas un autre.</summary>
        internal int Ticket { get; set; }

        /// <summary>Ce qu'on lit dans la file d'attente.</summary>
        public string Title
        {
            get
            {
                switch (Kind)
                {
                    case OrderKind.Use: return IsRecipe ? "Cuisiner" : Way.Label;
                    case OrderKind.Talk: return Care != null ? Care.Activity.Name : $"Parler à {Protocol.FirstName(Other.Name)}";
                    case OrderKind.Activity: return Activity.Name;
                    case OrderKind.Work: return "Travailler";
                    default: return Then != null ? Then.Name : "Aller là-bas";
                }
            }
        }

        public string Icon
        {
            get
            {
                if (Kind == OrderKind.Use) return IsRecipe ? "cuisine" : Way.Icon;
                if (Kind == OrderKind.Talk) return Care != null ? "coeur" : "message";
                if (Kind == OrderKind.Work) return "travail";
                Activity act = Activity ?? Then;
                if (act == null) return "carte";
                if (act == Activity.TakeParcel || act == Activity.StoreParcel) return "colis";
                if (act == Activity.Dishes || act == Activity.WashPlate || act == Activity.TakePlate) return "menage";
                return act == Activity.ServePlate || act == Activity.PutPlate ? "repas" : act.Outside ? "sortie" : "humeur";
            }
        }
    }

    /// <summary>Une action qui attend son tour, telle que le téléphone la montre.</summary>
    public sealed class QueuedOrder
    {
        public int Ticket;
        public string Title, Icon;
    }

    /// <summary>Ce qu'un habitant est en train de faire, tel que le serveur l'envoie au téléphone.</summary>
    public sealed class SimPose
    {
        public string Name;
        public bool IsGuest;

        /// <summary>Le parent ou le voisin qui habite ici, ou null.</summary>
        public Neighbour Housemate;

        /// <summary>L'enfant de la maison, ou null.</summary>
        public Child Child;

        /// <summary>Joueur en visite et son apparence ; vide et null pour l'habitant et le voisin.</summary>
        public string Id = "";
        public PlayerLook Look;
        public SimState State;

        /// <summary>Niveau de la maison où il se tient.</summary>
        public int Level;

        /// <summary>Niveau au bout du trajet : un trajet s'arrête à la sortie de l'escalier ou de l'ascenseur, puis un autre reprend.</summary>
        public int NextLevel;

        /// <summary>Activité en cours ; vide pour le travail.</summary>
        public string Activity = "";

        /// <summary>Rang du meuble utilisé, ou -1.</summary>
        public int Furniture = -1;

        /// <summary>Rang du siège où il regarde la télé, ou -1.</summary>
        public int Seat = -1;

        /// <summary>Rang de ce qu'il en fait, puis début et fin prévus à l'heure du serveur ; 0 quand la fin n'est pas connue.</summary>
        public int Use;
        public long Since, Until;

        /// <summary>Rang de son interlocuteur dans la même liste, ou -1.</summary>
        public int Other = -1;

        /// <summary>Ce qu'il fera ensuite, dans l'ordre.</summary>
        public List<QueuedOrder> Queue = new List<QueuedOrder>();
        public Cell Facing;
        public Walk Walk;
    }

    /// <summary>Un habitant : besoins, file d'ordres et déplacement case par case.</summary>
    public sealed class SimAgent
    {
        public const int MaxQueue = 6;

        // La même allure que dans la rue : le téléphone rejoue les deux trajets de la même façon.
        const float CellsPerMinute = (float)(Walk.MetersPerSecond / SharedTime.GameMinutesPerSecond);
        const float TalkGainPerHour = 60f;
        const float FriendshipPerHour = 12f;
        const float DeskShiftMinutes = 240f;
        const float AwayDecay = 0.6f;
        const float AwayFloor = 20f;
        const float FanSleepBonus = 1.25f;
        const int LunchPrice = 500;
        const float FullEnough = 99f;
        const int MaxTalkChases = 6;
        const float FeltGain = 25f, GoodTalkMinutes = 20f, LaughFun = 15f;

        readonly World world;
        readonly Queue<SimOrder> queue = new Queue<SimOrder>();
        List<Cell> path = new List<Cell>();
        int pathIndex;
        int pathVersion;
        int talkChases;
        float idleMinutes;
        float activityMinutes;
        float unpaidIncome;
        float awayMinutes;
        float needGained;

        /// <summary>Durée prévue de ce qu'il fait sur un meuble, en minutes de jeu.</summary>
        float useMinutes;
        long shownSince, shownUntil;
        SimState state;
        Walk shownWalk;
        int shownNextLevel;
        List<QueuedOrder> shownQueue = new List<QueuedOrder>();
        int tickets;

        readonly string name;
        public string Name => Child != null ? Child.Name : name;
        public Needs Needs { get; }

        /// <summary>Joueur en visite ; vide pour l'habitant et le voisin de passage.</summary>
        public string Id { get; internal set; } = "";
        public PlayerLook Look { get; internal set; }
        public bool IsVisitor => Id.Length > 0;

        /// <summary>Le parent ou le voisin qui habite ici, géré par le jeu ; null pour les autres.</summary>
        public Neighbour Housemate { get; }
        public bool IsHousemate => Housemate != null;

        /// <summary>L'enfant de la maison, géré par le jeu ; null pour les autres.</summary>
        public Child Child { get; }
        public bool IsChild => Child != null;

        /// <summary>Vit ici, mais ce n'est pas un joueur : il ne paie rien et ne reçoit pas de message.</summary>
        bool IsOfTheHouse => IsHousemate || IsChild;

        /// <summary>Partie du visiteur, sur le serveur : c'est lui qui paie et qui reçoit les messages.</summary>
        internal World Own { get; }
        public Cell Cell { get; private set; }

        /// <summary>Position continue, en cases (le centre de la case (0,0) est à 0,0).</summary>
        public float X { get; private set; }
        public float Y { get; private set; }

        public Cell Facing { get; private set; } = new Cell(0, -1);
        public SimState State
        {
            get => state;
            private set
            {
                state = value;
                world.PoseVersion++;
            }
        }
        public SimOrder Current { get; private set; }
        /// <summary>Temps déjà passé dans l'ascenseur, en minutes de jeu.</summary>
        float liftMinutes;

        /// <summary>Sur le téléphone : hauteur dans l'escalier, en étages (négative en descendant), et vrai dans la cabine de l'ascenseur.</summary>
        public float Climb { get; private set; }
        public bool IsInLift { get; private set; }

        /// <summary>Vrai du premier au dernier pas entre deux étages, par l'escalier.</summary>
        public bool IsOnStairs { get; private set; }

        /// <summary>Vrai s'il va vers un étage plus haut.</summary>
        public bool IsClimbing => shownNextLevel > shownLevel;

        /// <summary>Les portes de la cabine sont ouvertes : au départ, puis à l'arrivée.</summary>
        public bool AreDoorsOpen { get; private set; }

        /// <summary>Allure dans l'escalier, par rapport à la marche, et durée réelle d'un trajet en ascenseur, portes comprises.</summary>
        public const float StairPace = 0.5f, LiftSeconds = 4.6f;

        // Dans la cabine, en secondes : les portes se ferment, elle bouge, elles se rouvrent.
        const float DoorsClose = 0.35f, LiftStarts = 1.1f, LiftStops = LiftSeconds - 0.7f;

        public int QueuedCount => shownWalk != null ? shownQueue.Count : queue.Count;

        /// <summary>La file d'attente : ce que le joueur a demandé et qui n'a pas commencé.</summary>
        public IReadOnlyList<QueuedOrder> Waiting
        {
            get
            {
                if (shownWalk != null) return shownQueue;
                var waiting = new List<QueuedOrder>();
                foreach (SimOrder order in queue) waiting.Add(new QueuedOrder { Ticket = order.Ticket, Title = order.Title, Icon = order.Icon });
                return waiting;
            }
        }

        /// <summary>Sur le téléphone seulement : vrai pendant qu'il marche à l'écran.</summary>
        public bool IsMoving { get; private set; }

        /// <summary>Présent dans la maison.</summary>
        public bool IsHome => State != SimState.Away && (IsGuest || IsVisitor || IsOfTheHouse || !world.IsOutside);

        /// <summary>Voisin de passage : il discute et se promène, mais ne se sert pas des meubles.</summary>
        public bool IsGuest { get; }

        internal int LastWorkDay { get; set; }

        /// <summary>Humeur de 0 à 100, déco de la maison et émotions de l'habitant comprises.</summary>
        public float Mood => Math.Max(0f, Math.Min(100f, Needs.Mood + world.DecorBonus + (IsResident ? world.Feelings.Points : 0f)));

        /// <summary>Le joueur, chez lui.</summary>
        bool IsResident => !IsGuest && !IsVisitor && !IsOfTheHouse;

        /// <summary>Les émotions de celui qui joue ce personnage ; null pour un voisin du jeu.</summary>
        Feelings Feelings => IsGuest || IsOfTheHouse ? null : (Own ?? world).Feelings;

        /// <summary>Case vers laquelle il fait un pas, ou sa case actuelle.</summary>
        public Cell NextCell => State == SimState.Walking && pathIndex < path.Count ? path[pathIndex] : Cell;

        public bool IsAsleep => State == SimState.Using && Current.Furniture.Definition.Pose == UsePose.Lie;

        internal SimAgent(World world, string name, Cell cell, bool isGuest, World own = null, Housemate housemate = null, Child child = null)
        {
            Child = child;
            Housemate = housemate?.Person;
            IsGuest = isGuest;
            Own = own;
            this.world = world;
            this.name = name;
            Needs = own != null ? own.Player.Needs : housemate != null ? housemate.Needs : child != null ? child.Needs : new Needs();
            Cell = cell;
            X = cell.X;
            Y = cell.Y;
        }

        public string ActivityLabel
        {
            get
            {
                switch (State)
                {
                    case SimState.Walking: return "Se déplace";
                    case SimState.Using: return Current.Way.Doing;
                    case SimState.Talking: return $"Discute avec {Current.Other.Name}";
                    case SimState.Busy: return Current.Activity.Name;
                    case SimState.Away: return Current.Kind == OrderKind.Work ? "Au travail" : Current.Activity.Name;
                    default: return !IsHome ? "Dans la rue" : "Ne fait rien";
                }
            }
        }

        /// <summary>Ajoute un ordre du joueur. Une action décidée seul est interrompue.</summary>
        public bool Command(SimOrder order)
        {
            if (queue.Count >= MaxQueue || State == SimState.Away) return false;
            order.Ticket = ++tickets;
            queue.Enqueue(order);
            world.PoseVersion++;
            if (Current != null && Current.Autonomous) StopCurrent();
            return true;
        }

        /// <summary>Retire une action de la file ; 0 : arrête seulement ce qu'il fait, et il passe à la suivante.</summary>
        public void Cancel(int ticket)
        {
            if (ticket != 0) RemoveOrders(order => order.Ticket == ticket);
            else if (State != SimState.Away) StopCurrent();
            world.PoseVersion++;
        }

        /// <summary>Il le fait, ou c'est déjà dans la file.</summary>
        internal bool IsBusyWith(Predicate<SimOrder> match)
        {
            if (Current != null && match(Current)) return true;
            foreach (SimOrder order in queue)
                if (match(order)) return true;
            return false;
        }

        /// <summary>Passe devant la file, qui reprendra après.</summary>
        internal void StartAtOnce(SimOrder order)
        {
            SimOrder[] after = queue.ToArray();
            queue.Clear();
            StopCurrent();
            order.Ticket = ++tickets;
            queue.Enqueue(order);
            foreach (SimOrder next in after) queue.Enqueue(next);
            idleMinutes = 0f;
            world.PoseVersion++;
        }

        /// <summary>Dit quelque chose à un voisin : tout de suite s'ils discutent déjà, sinon en arrivant devant lui.</summary>
        internal bool Tell(SimAgent guest, Topic topic, LoveAct act = null)
        {
            bool isWithHim = Current != null && Current.Kind == OrderKind.Talk && Current.Other == guest;
            if (!isWithHim)
            {
                SimOrder order = SimOrder.TalkTo(guest, false, topic);
                order.Act = act;
                return Command(order);
            }
            Current.Topic = topic;
            Current.Act = act;
            if (State == SimState.Talking) SayTopic();
            return true;
        }

        void SayTopic()
        {
            Topic topic = Current.Topic;
            Current.Topic = null;
            LoveAct act = Current.Act;
            Current.Act = null;
            Bond bond = topic != null || act != null ? world.Neighbours.Of(Current.Other) : null;
            if (topic != null) world.Neighbours.Settle(bond, topic);
            if (act != null) world.Love.Settle(act, bond.Neighbour);
        }

        public void CancelAll()
        {
            queue.Clear();
            world.PoseVersion++;
            // On ne rentre pas au milieu d'une journée de travail ou d'une sortie.
            if (State != SimState.Away) StopCurrent();
        }

        internal void Teleport(Cell cell)
        {
            queue.Clear();
            StopCurrent();
            Cell = cell;
            X = cell.X;
            Y = cell.Y;
        }

        internal void LeaveForWork(float minutes)
        {
            queue.Clear();
            StopCurrent();
            LastWorkDay = world.Clock.Day;
            Current = SimOrder.Work();
            State = SimState.Away;
            awayMinutes = minutes;
        }

        internal float AwayMinutesLeft => awayMinutes;

        /// <summary>Il pousse la porte d'entrée avant la fin de sa journée.</summary>
        internal void ComeBack()
        {
            StopCurrent();
            awayMinutes = 0f;
            Cell = HomeTemplate.Entrance;
            X = Cell.X;
            Y = Cell.Y;
        }

        internal void OnSimRemoved(SimAgent sim)
        {
            RemoveOrders(order => order.Other == sim);
            if (Current != null && Current.Other == sim) StopCurrent();
        }

        internal void OnFurnitureRemoved(Furniture furniture)
        {
            RemoveOrders(order => order.Furniture == furniture);
            if (Current != null && (Current.Furniture == furniture || Current.Seat == furniture)) StopCurrent();
        }

        internal void OnSwitchedOff(Furniture furniture)
        {
            if (State == SimState.Using && Current.Furniture == furniture) StopCurrent();
        }

        /// <summary>Le joueur lance une recette : il va devant ses fourneaux et y reste jusqu'à la fin.</summary>
        internal void StartRecipe(Furniture stove)
        {
            if (stove == null || State == SimState.Away) return;
            StartAtOnce(SimOrder.Cook(stove));
        }

        internal void EndRecipe()
        {
            RemoveOrders(order => order.IsRecipe);
            if (Current != null && Current.IsRecipe) StopCurrent();
        }

        void RemoveOrders(Predicate<SimOrder> match)
        {
            int count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                SimOrder order = queue.Dequeue();
                if (!match(order)) queue.Enqueue(order);
            }
        }

        internal void Tick(float minutes)
        {
            // Les besoins d'un visiteur baissent déjà dans sa propre partie.
            if (IsResident) Needs.Decay(minutes / 60f * (IsHome ? 1f : AwayDecay), world);
            else if (IsHousemate)
            {
                Needs.Decay(minutes / 60f * (IsHome ? 1f : AwayDecay));
                Household.KeepAlive(Needs);
                GoToWork();
            }
            else if (IsChild)
            {
                Needs.Decay(minutes / 60f * (IsHome ? 1f : AwayDecay));
                world.Family.KeepSafe(Child);
                if (State != SimState.Away && world.Family.GoesToSchool(Child)) LeaveForSchool();
            }

            switch (State)
            {
                case SimState.Walking: KeepWalking(minutes); break;
                case SimState.Using: UseFurniture(minutes); break;
                case SimState.Talking: Talk(minutes); break;
                case SimState.Busy:
                case SimState.Away: Wait(minutes); break;
                default: Idle(minutes); break;
            }
        }

        /// <summary>Celui qui habite ici part travailler à ses heures. Son salaire reste à lui : il n'en verse que sa part (voir Household).</summary>
        void GoToWork()
        {
            Trade trade = world.Household.TradeOf(Housemate);
            float hour = world.Clock.HourOfDay;
            if (State != SimState.Away && world.Clock.IsWorkDay && LastWorkDay != world.Clock.Day && trade.IsOpenAt(hour)) LeaveForWork((trade.Until - hour) * 60f);
        }

        void LeaveForSchool()
        {
            world.Family.OnSchoolStarts(Child);
            queue.Clear();
            StopCurrent();
            Current = SimOrder.Do(CareAct.School);
            State = SimState.Away;
            awayMinutes = world.Family.MinutesOfSchool;
        }

        /// <summary>Un adulte s'occupe de lui : il reste là, et joue ou écoute avec lui.</summary>
        void Join(Activity together)
        {
            if (together == null || Child.Stage == ChildStage.Baby) return;
            queue.Clear();
            StopCurrent();
            Begin(SimOrder.Do(together));
        }

        void Idle(float minutes)
        {
            if (!IsHome)
            {
                KeepGoingOutside();
                if (queue.Count > 0) Begin(queue.Dequeue());
                return;
            }

            // Interrompu entre deux cases : on finit d'abord le pas en cours.
            if (!MoveTowards(Cell, ref minutes)) return;

            if (queue.Count > 0)
            {
                // Les mains prises par une assiette : il la pose d'abord.
                SimOrder first = IsResident ? world.Meals.Before(queue.Peek()) : null;
                Begin(first ?? queue.Dequeue());
                return;
            }

            // Un colis dans les bras, il attend qu'on lui dise où aller, sauf besoin pressant.
            if (IsResident && world.Orders.IsInHands && Needs[Needs.Lowest] > 15f) return;
            if (IsResident && world.Meals.Held != null)
            {
                SimOrder step = world.Meals.NextStep(minutes);
                if (step != null) Begin(step);
                return;
            }
            idleMinutes -= minutes;
            if (idleMinutes > 0f) return;
            idleMinutes = 3f;
            SimOrder choice = AutonomyPlanner.Choose(world, this);
            if (choice != null) Begin(choice);
        }

        void Begin(SimOrder order)
        {
            Current = order;
            talkChases = 0;

            if (order.Kind == OrderKind.Activity)
            {
                // Celui qui habite ici paie ses sorties de sa poche.
                if (!IsOfTheHouse && !world.TrySpend(order.Activity.Cost))
                {
                    Fail("Pas assez d'argent.");
                    return;
                }
                awayMinutes = order.Activity.Minutes;
                State = order.Activity.Outside ? SimState.Away : SimState.Busy;
                return;
            }

            if (order.Kind == OrderKind.Use)
            {
                string problem = order.IsRecipe ? null : world.WhyCannotUse(order.Furniture, Visitor, order.Way);
                if (problem != null)
                {
                    Fail(problem);
                    return;
                }
                order.Seat = world.SeatFor(order.Furniture);
                if (order.Seat != null)
                {
                    order.Seat.Reserve(this);
                    if (PlanPath()) return;
                    order.Seat.Release(this);
                    order.Seat = null;
                }
                if (order.Furniture.IsFull)
                {
                    Fail($"{order.Furniture.Definition.Name} : déjà occupé.");
                    return;
                }
                order.Furniture.Reserve(this);
            }

            if (!PlanPath()) Fail($"{Name} ne peut pas y aller.");
        }

        bool PlanPath()
        {
            path = world.Route(Cell, Goals());
            pathIndex = 0;
            pathVersion = world.Grid.Version;
            if (path == null)
            {
                path = new List<Cell>();
                return false;
            }
            State = SimState.Walking;
            return true;
        }

        ICollection<Cell> Goals()
        {
            switch (Current.Kind)
            {
                case OrderKind.Use: return FreeCells(Current.On);
                case OrderKind.Talk: return TalkCells(Current.Other);
                default: return Current.Places ?? new[] { Current.Cell };
            }
        }

        SimAgent Visitor => IsVisitor || IsOfTheHouse ? this : null;

        /// <summary>Cases d'où se servir du meuble, sans celles des autres quand il en reste.</summary>
        List<Cell> FreeCells(Furniture furniture)
        {
            List<Cell> cells = world.CellsToUse(furniture), free = new List<Cell>(cells);
            foreach (SimAgent other in world.Sims)
                if (other != this && furniture.IsUsedBy(other)) free.Remove(other.path.Count > 0 ? other.path[other.path.Count - 1] : other.Cell);
            return free.Count > 0 ? free : cells;
        }

        /// <summary>Rang de sa place sur un meuble partagé, de gauche à droite.</summary>
        public int Seat
        {
            get
            {
                int seat = 0;
                foreach (SimAgent other in world.Sims)
                {
                    if (other == this) break;
                    if (other.State == SimState.Using && other.Current.On == Current?.On) seat++;
                }
                return seat;
            }
        }

        List<Cell> TalkCells(SimAgent other)
        {
            var cells = new List<Cell>();
            foreach (Cell direction in HouseGrid.Directions)
            {
                Cell c = other.Cell + direction;
                if (world.Grid.CanStep(other.Cell, c)) cells.Add(c);
            }
            return cells;
        }

        void KeepWalking(float minutes)
        {
            if (Current.Kind == OrderKind.Talk) Current.Other.HoldStill();

            while (pathIndex < path.Count)
            {
                Cell next = path[pathIndex];
                if (next.DistanceTo(Cell) > 0) Facing = new Cell(Math.Sign(next.X - Cell.X), Math.Sign(next.Y - Cell.Y));
                bool changesLevel = next.Level != Cell.Level, isLift = changesLevel && next.DistanceTo(Cell) == 0;
                if (isLift ? !RideLift(ref minutes) : !MoveTowards(next, ref minutes, changesLevel ? StairPace : 1f)) return;

                Cell = next;
                if (changesLevel) world.PoseVersion++;
                pathIndex++;
                if (pathVersion != world.Grid.Version && !PlanPath())
                {
                    Fail($"{Name} ne peut plus y aller.");
                    return;
                }
            }
            Arrive();
        }

        /// <summary>Le temps de l'ascenseur, le même quel que soit l'étage. Vrai quand il est arrivé.</summary>
        bool RideLift(ref float minutes)
        {
            const float ride = (float)(LiftSeconds * SharedTime.GameMinutesPerSecond);
            float left = ride - liftMinutes;
            if (left > minutes)
            {
                liftMinutes += minutes;
                minutes = 0f;
                return false;
            }
            minutes -= left;
            liftMinutes = 0f;
            return true;
        }

        /// <summary>Avance vers le centre d'une case et rend le temps restant. Vrai si on y est.</summary>
        bool MoveTowards(Cell target, ref float minutes, float pace = 1f)
        {
            float dx = target.X - X, dy = target.Y - Y;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float reach = CellsPerMinute * pace * minutes;
            if (distance > reach)
            {
                X += dx / distance * reach;
                Y += dy / distance * reach;
                minutes = 0f;
                return false;
            }
            X = target.X;
            Y = target.Y;
            minutes -= distance / (CellsPerMinute * pace);
            return true;
        }

        void Arrive()
        {
            activityMinutes = 0f;
            switch (Current.Kind)
            {
                case OrderKind.Use:
                    needGained = 0f;
                    Cell front = Current.On.Front;
                    if (Current.IsRecipe) useMinutes = 0f;
                    else
                    {
                        string problem = world.WhyCannotUse(Current.Furniture, Visitor, Current.Way);
                        if (problem != null)
                        {
                            Fail(problem);
                            return;
                        }
                        world.Consume(Current.Furniture.Definition, Visitor, Current.Way);
                        if (Current.Way.IsPlate) world.Meals.SitDown(Current.Furniture, Seat);
                        if (Current.Way.Craft.HasValue) (Own ?? world).Arts.Begin();
                        useMinutes = MinutesToUse();
                        if (Current.Furniture.HasSwitch) world.Switch(Current.Furniture, true);
                    }
                    Facing = new Cell(-front.X, -front.Y);
                    State = SimState.Using;
                    break;

                case OrderKind.Talk:
                    SimAgent other = Current.Other;
                    if (other.IsAsleep || !other.IsHome)
                    {
                        Fail($"{other.Name} n'est pas disponible.");
                    }
                    else if (TalkCells(other).Contains(Cell))
                    {
                        FaceTowards(other);
                        if (Current.Care != null)
                        {
                            BeginCare(other);
                            break;
                        }
                        State = SimState.Talking;
                        SayTopic();
                    }
                    else if (++talkChases > MaxTalkChases || !PlanPath())
                    {
                        Fail($"{Name} n'arrive pas à rejoindre {other.Name}.");
                    }
                    break;

                default:
                    SimOrder gone = Current;
                    StopCurrent();
                    if (gone.Then == null) break;
                    Facing = new Cell(Math.Sign(gone.Toward.X - Cell.X), Math.Sign(gone.Toward.Y - Cell.Y));
                    Begin(SimOrder.Do(gone.Then));
                    break;
            }
        }

        void BeginCare(SimAgent child)
        {
            Current = Current.Started();
            awayMinutes = Current.Activity.Minutes;
            State = SimState.Busy;
            child.Join(Current.Care.Together);
            child.FaceTowards(this);
        }

        /// <summary>Dehors, on trouve toujours des toilettes. Dans la rue, manger reste au joueur ; au travail et en sortie, on se dépanne.</summary>
        void KeepGoingOutside()
        {
            if (State == SimState.Away) Needs[NeedType.Hunger] = Math.Max(Needs[NeedType.Hunger], AwayFloor);
            Needs[NeedType.Bladder] = Math.Max(Needs[NeedType.Bladder], AwayFloor);
        }

        void Wait(float minutes)
        {
            awayMinutes -= minutes;
            if (State == SimState.Away) KeepGoingOutside();
            if (Current.Child != null) world.FindBody(Current.Child)?.HoldStill();
            if (awayMinutes > 0f) return;

            SimOrder done = Current;
            bool wasAway = State == SimState.Away;
            StopCurrent();
            if (wasAway)
            {
                // Retour par la porte d'entrée.
                Cell = HomeTemplate.Entrance;
                X = Cell.X;
                Y = Cell.Y;
            }
            if (IsChild)
            {
                if (done.Activity == CareAct.School) world.Family.OnSchoolDone(Child);
                else done.Activity.ApplyTo(Needs);
                if (done.Activity == CareAct.DoingHomework) world.Family.OnStudied(Child);
                return;
            }
            if (IsHousemate)
            {
                if (done.Kind == OrderKind.Work)
                {
                    Needs[NeedType.Hunger] += 45f;
                    Needs[NeedType.Bladder] += 50f;
                    Needs[NeedType.Social] += 20f;
                }
                else done.Activity.ApplyTo(Needs);
                if (done.Activity == Activity.Dishes) world.Household.OnWashed(this);
                return;
            }
            if (done.Kind == OrderKind.Work)
            {
                if (world.TrySpend(LunchPrice)) Needs[NeedType.Hunger] += 45f;
                Needs[NeedType.Bladder] += 50f;
                Needs[NeedType.Social] += 20f;
                world.OnWorkDayDone();
            }
            else if (done.Care != null)
            {
                done.Activity.ApplyTo(Needs);
                world.Family.OnCared(done.Care, done.Child);
            }
            else world.OnActivityDone(done.Activity, done.Company);
        }

        void UseFurniture(float minutes)
        {
            if (Current.IsRecipe)
            {
                if (world.Pastimes.Cooking == null) StopCurrent();
                return;
            }
            FurnitureDefinition definition = Current.Furniture.Definition;
            if (definition.NeedsPower && !world.HasPower)
            {
                StopCurrent();
                return;
            }
            activityMinutes += minutes;

            FurnitureUse way = Current.Way;
            if (way.Craft.HasValue)
            {
                // Chez un ami, c'est son propre livre qui avance. Trop fatigué, il s'arrête ; ce qui est écrit reste écrit.
                bool isFinished = (Own ?? world).Arts.Practice(way.Craft.Value, definition, minutes);
                if (!isFinished && Needs[Needs.Lowest] >= 12f) return;
                StopCurrent();
                if (isFinished) way.Finish(Needs);
                return;
            }
            if (way.IsPlate)
            {
                if (!world.Meals.Eat(minutes)) return;
                StopCurrent();
                Feelings?.OnUsed(definition);
                return;
            }
            if (!way.Need.HasValue) unpaidIncome += definition.IncomePerHour * minutes / 60f;
            int payable = (int)unpaidIncome;
            if (payable > 0)
            {
                if (!IsOfTheHouse) (Own ?? world).Earn(payable, CashOrigin.Work);
                unpaidIncome -= payable;
            }

            bool done;
            if (way.NeedOf(definition).HasValue)
            {
                NeedType need = way.NeedOf(definition).Value;
                float gain = way.RateOf(definition) * minutes / 60f;
                if (IsAsleep && world.HasPower && world.HasWorking("fan")) gain *= FanSleepBonus;
                Needs[need] += gain;
                needGained += gain;
                bool emergency = Needs[Needs.Lowest] < 8f && Needs[need] > 50f;
                done = emergency || activityMinutes >= way.Least && (Needs[need] >= FullEnough || needGained >= way.MostOf(definition));
            }
            else
            {
                done = activityMinutes >= DeskShiftMinutes || Needs[Needs.Lowest] < 20f;
            }
            if (!done) return;
            StopCurrent();
            way.Finish(Needs);
            if (needGained >= FeltGain) Feelings?.OnUsed(definition);
        }

        /// <summary>Pour la jauge au-dessus de sa tête : le temps qu'il faudra si rien ne l'interrompt.</summary>
        float MinutesToUse()
        {
            FurnitureDefinition definition = Current.Furniture.Definition;
            FurnitureUse way = Current.Way;
            if (way.Craft.HasValue) return (Own ?? world).Arts.MinutesLeft(way.Craft.Value);
            if (way.IsPlate) return world.Meals.MinutesLeft;
            NeedType? need = way.NeedOf(definition);
            if (!need.HasValue) return DeskShiftMinutes;
            float rate = way.RateOf(definition) * (need == NeedType.Energy && definition.Pose == UsePose.Lie && world.HasPower && world.HasWorking("fan") ? FanSleepBonus : 1f);
            return Math.Max(way.Least, Math.Min(FullEnough - Needs[need.Value], way.MostOf(definition)) / rate * 60f);
        }

        /// <summary>Où il en est de ce qu'il fait, de 0 à 1 ; -1 quand il n'y a rien à montrer.</summary>
        public float Progress(long now) => shownUntil <= shownSince || State != SimState.Using && State != SimState.Busy ? -1f : Math.Max(0f, Math.Min(1f, (now - shownSince) / (float)(shownUntil - shownSince)));

        /// <summary>Secondes réelles avant la fin prévue.</summary>
        public int SecondsLeft(long now) => (int)Math.Max(0, (shownUntil - now + 999) / 1000);

        void Talk(float minutes)
        {
            SimAgent other = Current.Other;
            if (other.IsAsleep || !other.IsHome || !TalkCells(other).Contains(Cell))
            {
                StopCurrent();
                return;
            }
            other.HoldStill();
            if (other.State == SimState.Idle) other.FaceTowards(this);

            bool wasShort = activityMinutes < GoodTalkMinutes;
            activityMinutes += minutes;
            if (wasShort && activityMinutes >= GoodTalkMinutes) EnjoyTalk(other);

            float gain = TalkGainPerHour * minutes / 60f;
            Needs[NeedType.Social] += gain;
            other.Needs[NeedType.Social] += gain;
            Bond bond = BondWith(other);
            if (bond != null) world.Neighbours.Chat(bond, FriendshipPerHour * minutes / 60f);
            if (Needs[NeedType.Social] >= FullEnough || Needs[Needs.Lowest] < 10f) StopCurrent();
        }

        /// <summary>La relation qui grandit quand l'habitant et son voisin discutent ; null entre joueurs, ou pour un ami en visite.</summary>
        Bond BondWith(SimAgent other) =>
            (IsGuest || IsHousemate) && other.IsResident ? world.Neighbours.Of(this) : (other.IsGuest || other.IsHousemate) && IsResident ? world.Neighbours.Of(other) : null;

        /// <summary>La discussion a duré : chacun en garde quelque chose, et on rit avec quelqu'un de drôle.</summary>
        void EnjoyTalk(SimAgent other)
        {
            Feelings?.Feel("entoure");
            other.Feelings?.Feel("entoure");
            Bond bond = BondWith(other);
            if (bond != null && Current.Autonomous) world.Neighbours.SayByNature(bond);
            if (!IsFunny && !other.IsFunny) return;
            Needs[NeedType.Fun] += LaughFun;
            other.Needs[NeedType.Fun] += LaughFun;
        }

        bool IsFunny => IsHousemate ? Housemate.Is("drole") : IsChild ? Child.Has("drole") : IsGuest ? world.Neighbours.Of(this).Neighbour.Is("drole") : (Own ?? world).Traits.Has("drole");

        void HoldStill()
        {
            // On attend son interlocuteur, sauf en cas de besoin pressant.
            if (Needs[Needs.Lowest] > 20f) idleMinutes = Math.Max(idleMinutes, 2f);
        }

        void FaceTowards(SimAgent other)
        {
            int dx = other.Cell.X - Cell.X, dy = other.Cell.Y - Cell.Y;
            if (dx != 0 || dy != 0) Facing = new Cell(Math.Sign(dx), Math.Sign(dy));
        }

        void Fail(string message)
        {
            bool tellPlayer = !Current.Autonomous && !IsOfTheHouse;
            StopCurrent();
            if (tellPlayer) (Own ?? world).Notify(message);
        }

        // ---------------------------------------------------------------- Copie sur le téléphone

        internal SimPose Pose(long now)
        {
            var points = new List<MapPoint> { new MapPoint(X, Y) };
            int nextLevel = Cell.Level;
            if (State == SimState.Walking)
                for (int i = pathIndex; i < path.Count; i++)
                {
                    points.Add(new MapPoint(path[i].X, path[i].Y));
                    nextLevel = path[i].Level;
                    if (nextLevel != Cell.Level) break;
                }
            else if (X != Cell.X || Y != Cell.Y) points.Add(new MapPoint(Cell.X, Cell.Y));

            var pose = new SimPose
            {
                Name = Name, IsGuest = IsGuest, Housemate = Housemate, Child = Child, Id = Id, Look = Look, State = State, Level = Cell.Level, NextLevel = nextLevel, Queue = new List<QueuedOrder>(Waiting), Facing = Facing, Walk = new Walk(points.ToArray(), now)
            };
            if (Current?.Activity != null) pose.Activity = Current.Activity.Id;
            if (Current?.Furniture != null) pose.Use = Current.UseRank;
            float past = State == SimState.Using ? activityMinutes : State == SimState.Busy ? Current.Activity.Minutes - awayMinutes : 0f;
            float whole = State == SimState.Using ? Math.Max(useMinutes, activityMinutes) : State == SimState.Busy ? Current.Activity.Minutes : 0f;
            if (whole > 0f)
            {
                pose.Since = now - (long)(past / SharedTime.GameMinutesPerSecond * 1000.0);
                pose.Until = pose.Since + (long)(whole / SharedTime.GameMinutesPerSecond * 1000.0);
            }
            // Déjà dans la cabine : le téléphone reprend le trajet où il en est.
            if (liftMinutes > 0f) pose.Since = now - (long)(liftMinutes / SharedTime.GameMinutesPerSecond * 1000.0);
            for (int i = 0; i < world.Furniture.Count; i++)
            {
                if (Current?.Furniture == world.Furniture[i]) pose.Furniture = i;
                if (Current?.Seat == world.Furniture[i]) pose.Seat = i;
            }
            for (int i = 0; i < world.Sims.Count; i++)
                if (Current?.Other == world.Sims[i]) pose.Other = i;
            return pose;
        }

        internal void Show(SimPose pose)
        {
            Activity activity = Activity.Find(pose.Activity);
            bool hasFurniture = pose.Furniture >= 0 && pose.Furniture < world.Furniture.Count;
            Current = hasFurniture ? SimOrder.Use(world.Furniture[pose.Furniture], false, pose.Use)
                : pose.State == SimState.Talking ? SimOrder.TalkTo(pose.Other >= 0 && pose.Other < world.Sims.Count ? world.Sims[pose.Other] : null)
                : activity != null ? SimOrder.Do(activity) : SimOrder.Work();
            if (hasFurniture && pose.Seat >= 0 && pose.Seat < world.Furniture.Count) Current.Seat = world.Furniture[pose.Seat];
            // Une occupation sans son meuble ou son interlocuteur ne peut pas être montrée.
            bool incomplete = (pose.State == SimState.Using && !hasFurniture) || (pose.State == SimState.Talking && Current.Other == null)
                || (pose.State == SimState.Busy && activity == null);
            State = incomplete ? SimState.Idle : pose.State;
            Facing = pose.Facing;
            Cell = Cell.At(pose.Level);
            shownWalk = pose.Walk;
            shownNextLevel = pose.NextLevel;
            shownQueue = pose.Queue;
            shownSince = pose.Since;
            shownUntil = pose.Until;
            shownLevel = pose.Level;
            if (shownNextLevel != shownLevel && !IsRide) shownWalk.LastPace = StairPace;
            // Le même trajet, renvoyé en chemin : on reste à l'étage où l'on est déjà à l'écran.
            Follow(shownWalk.StartedAt);
        }

        int shownLevel;

        /// <summary>Le trajet finit sur place, à un autre étage : c'est l'ascenseur.</summary>
        bool IsRide => shownNextLevel != shownLevel && shownWalk.Points.Length > 1 && StreetMap.Distance(shownWalk.Points[shownWalk.Points.Length - 2], shownWalk.End) < 0.001f;

        /// <summary>Place l'habitant là où il est à l'heure du serveur.</summary>
        public void Follow(long now)
        {
            if (shownWalk == null) return;
            IsMoving = shownWalk.At(now, out MapPoint position, out MapPoint direction);
            X = position.X;
            Y = position.Y;
            Cell = new Cell((int)Math.Round(X), (int)Math.Round(Y), Cell.Level);
            Climb = 0f;
            IsInLift = IsOnStairs = AreDoorsOpen = false;
            if (shownNextLevel == shownLevel)
            {
                FaceAhead(direction);
                return;
            }
            if (IsRide) FollowLift(now);
            else FollowStairs(now, position);
            if (!IsInLift) FaceAhead(direction);
        }

        void FaceAhead(MapPoint direction)
        {
            if (IsMoving) Facing = new Cell(Math.Sign(Math.Round(direction.X)), Math.Sign(Math.Round(direction.Y)));
        }

        /// <summary>À mi-chemin, on passe à l'étage d'arrivée : la vue le suit, et la cabine finit d'y monter.</summary>
        void FollowLift(long now)
        {
            float seconds = (now - (shownSince > 0 ? shownSince : shownWalk.EndsAt)) / 1000f;
            if (seconds < 0f) return;
            IsInLift = true;
            AreDoorsOpen = seconds < DoorsClose || seconds > LiftStops;
            // Il se retourne vers les portes.
            Facing = new Cell(0, -1);
            float way = Math.Max(0f, Math.Min(1f, (seconds - LiftStarts) / (LiftStops - LiftStarts)));
            way = way * way * (3f - 2f * way);
            bool isPast = way >= 0.5f;
            Cell = Cell.At(isPast ? shownNextLevel : shownLevel);
            Climb = (shownNextLevel - shownLevel) * (isPast ? way - 1f : way);
        }

        /// <summary>Une demi-case à plat, les marches, puis une demi-case à plat. On compte depuis le bout : un trajet renvoyé en chemin est plus court.</summary>
        void FollowStairs(long now, MapPoint position)
        {
            if (shownWalk.LastStep(now, out _) <= 0f && shownWalk.Points.Length > 2) return;
            var end = new Cell((int)Math.Round(shownWalk.End.X), (int)Math.Round(shownWalk.End.Y), shownNextLevel);
            if (!world.Grid.Links.TryGetValue(end, out Cell start)) return;
            float length = start.DistanceTo(end), done = length - StreetMap.Distance(position, shownWalk.End);
            if (done < 0f) return;
            IsOnStairs = true;
            Climb = (shownNextLevel - shownLevel) * Math.Max(0f, Math.Min(1f, (done - 0.5f) / Math.Max(1f, length - 1f)));
        }

        internal void SaveTo(SaveData data)
        {
            // Un pas ou un meuble en cours n'est pas repris : on repart de la case où l'on se tient.
            data.cellX = Cell.X;
            data.cellY = Cell.Y;
            data.cellLevel = Cell.Level;
            if (State != SimState.Away) return;
            data.away = Current.Kind == OrderKind.Work ? "travail" : Current.Activity.Id;
            data.awayMinutes = awayMinutes;
            data.awayWith = Current.Company != null ? Current.Company.Id : "";
        }

        internal void LoadFrom(SaveData data)
        {
            var saved = new Cell(data.cellX, data.cellY, data.cellLevel);
            Teleport(world.Grid.IsFree(saved) ? saved : HomeTemplate.Entrance);
            if (string.IsNullOrEmpty(data.away)) return;
            Activity activity = Activity.Find(data.away);
            Current = activity != null ? SimOrder.Do(activity, false, Neighbour.Find(data.awayWith)) : SimOrder.Work();
            State = SimState.Away;
            // On ne part plus en cours : celui qui y était rentre tout de suite, et ses réponses comptent.
            awayMinutes = activity != null && activity.IsLesson ? 0f : data.awayMinutes;
        }

        void StopCurrent()
        {
            liftMinutes = 0f;
            Current?.Furniture?.Release(this);
            Current?.Seat?.Release(this);

            // Le pas entamé est mené à son terme : la case d'arrivée devient la case courante.
            if (State == SimState.Walking && (X != Cell.X || Y != Cell.Y)) Cell = NextCell;

            Current = null;
            State = SimState.Idle;
            path = new List<Cell>();
            pathIndex = 0;
            idleMinutes = 1f;
        }
    }
}
