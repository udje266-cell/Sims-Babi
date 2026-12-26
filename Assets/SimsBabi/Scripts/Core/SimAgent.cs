using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum SimState { Idle, Walking, Using, Talking }

    public enum OrderKind { Move, Use, Talk }

    public sealed class SimOrder
    {
        public OrderKind Kind { get; private set; }
        public Cell Cell { get; private set; }
        public Furniture Furniture { get; private set; }
        public SimAgent Other { get; private set; }

        /// <summary>Vrai si l'habitant a décidé seul ; un ordre du joueur passe alors devant.</summary>
        public bool Autonomous { get; private set; }

        public static SimOrder MoveTo(Cell cell, bool autonomous = false) =>
            new SimOrder { Kind = OrderKind.Move, Cell = cell, Autonomous = autonomous };

        public static SimOrder Use(Furniture furniture, bool autonomous = false) =>
            new SimOrder { Kind = OrderKind.Use, Furniture = furniture, Autonomous = autonomous };

        public static SimOrder TalkTo(SimAgent other, bool autonomous = false) =>
            new SimOrder { Kind = OrderKind.Talk, Other = other, Autonomous = autonomous };
    }

    /// <summary>Un habitant : besoins, file d'ordres et déplacement case par case.</summary>
    public sealed class SimAgent
    {
        public const int MaxQueue = 6;

        const float CellsPerMinute = 2f;
        const float TalkGainPerHour = 60f;
        const float WorkShiftMinutes = 240f;
        const float FullEnough = 99f;
        const int MaxTalkChases = 6;

        readonly World world;
        readonly Queue<SimOrder> queue = new Queue<SimOrder>();
        List<Cell> path = new List<Cell>();
        int pathIndex;
        int pathVersion;
        int talkChases;
        float idleMinutes;
        float activityMinutes;
        float unpaidIncome;

        public string Name { get; }
        public Needs Needs { get; }
        public Cell Cell { get; private set; }

        /// <summary>Position continue, en cases (le centre de la case (0,0) est à 0,0).</summary>
        public float X { get; private set; }
        public float Y { get; private set; }

        public Cell Facing { get; private set; } = new Cell(0, -1);
        public SimState State { get; private set; }
        public SimOrder Current { get; private set; }
        public int QueuedCount => queue.Count;

        /// <summary>Case vers laquelle il fait un pas, ou sa case actuelle.</summary>
        public Cell NextCell => State == SimState.Walking && pathIndex < path.Count ? path[pathIndex] : Cell;

        public bool IsAsleep => State == SimState.Using && Current.Furniture.Definition.Pose == UsePose.Lie;

        internal SimAgent(World world, string name, Cell cell)
        {
            this.world = world;
            Name = name;
            Needs = new Needs();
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
                    case SimState.Using: return Current.Furniture.Definition.ActionLabel;
                    case SimState.Talking: return $"Discute avec {Current.Other.Name}";
                    default: return "Ne fait rien";
                }
            }
        }

        /// <summary>Ajoute un ordre du joueur. Une action décidée seul est interrompue.</summary>
        public bool Command(SimOrder order)
        {
            if (queue.Count >= MaxQueue) return false;
            queue.Enqueue(order);
            if (Current != null && Current.Autonomous) StopCurrent();
            return true;
        }

        public void CancelAll()
        {
            queue.Clear();
            StopCurrent();
        }

        internal void OnFurnitureRemoved(Furniture furniture)
        {
            int count = queue.Count;
            for (int i = 0; i < count; i++)
            {
                SimOrder order = queue.Dequeue();
                if (order.Furniture != furniture) queue.Enqueue(order);
            }
            if (Current != null && Current.Furniture == furniture) StopCurrent();
        }

        internal void Tick(float minutes)
        {
            Needs.Decay(minutes / 60f);

            switch (State)
            {
                case SimState.Walking: Walk(minutes); break;
                case SimState.Using: UseFurniture(minutes); break;
                case SimState.Talking: Talk(minutes); break;
                default: Idle(minutes); break;
            }
        }

        void Idle(float minutes)
        {
            // Interrompu entre deux cases : on finit d'abord le pas en cours.
            if (!MoveTowards(Cell, ref minutes)) return;

            if (queue.Count > 0)
            {
                Begin(queue.Dequeue());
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

            if (order.Kind == OrderKind.Use)
            {
                if (order.Furniture.User != null)
                {
                    Fail($"{order.Furniture.Definition.Name} : déjà occupé.");
                    return;
                }
                order.Furniture.User = this;
            }

            if (!PlanPath()) Fail($"{Name} ne peut pas y aller.");
        }

        bool PlanPath()
        {
            path = Pathfinder.Find(world.Grid, Cell, Goals());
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
                case OrderKind.Use: return Current.Furniture.AccessCells(world.Grid);
                case OrderKind.Talk: return TalkCells(Current.Other);
                default: return new[] { Current.Cell };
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

        void Walk(float minutes)
        {
            if (Current.Kind == OrderKind.Talk) Current.Other.HoldStill();

            while (pathIndex < path.Count)
            {
                Cell next = path[pathIndex];
                if (next != Cell) Facing = new Cell(next.X - Cell.X, next.Y - Cell.Y);
                if (!MoveTowards(next, ref minutes)) return;

                Cell = next;
                pathIndex++;
                if (pathVersion != world.Grid.Version && !PlanPath())
                {
                    Fail($"{Name} ne peut plus y aller.");
                    return;
                }
            }
            Arrive();
        }

        /// <summary>Avance vers le centre d'une case et rend le temps restant. Vrai si on y est.</summary>
        bool MoveTowards(Cell target, ref float minutes)
        {
            float dx = target.X - X, dy = target.Y - Y;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float reach = CellsPerMinute * minutes;
            if (distance > reach)
            {
                X += dx / distance * reach;
                Y += dy / distance * reach;
                minutes = 0f;
                return false;
            }
            X = target.X;
            Y = target.Y;
            minutes -= distance / CellsPerMinute;
            return true;
        }

        void Arrive()
        {
            activityMinutes = 0f;
            switch (Current.Kind)
            {
                case OrderKind.Use:
                    FurnitureDefinition definition = Current.Furniture.Definition;
                    if (!world.TrySpend(definition.CostPerUse))
                    {
                        Fail("Pas assez d'argent.");
                        return;
                    }
                    Cell front = Current.Furniture.Front;
                    Facing = new Cell(-front.X, -front.Y);
                    State = SimState.Using;
                    break;

                case OrderKind.Talk:
                    SimAgent other = Current.Other;
                    if (other.IsAsleep)
                    {
                        Fail($"{other.Name} dort.");
                    }
                    else if (TalkCells(other).Contains(Cell))
                    {
                        FaceTowards(other);
                        State = SimState.Talking;
                    }
                    else if (++talkChases > MaxTalkChases || !PlanPath())
                    {
                        Fail($"{Name} n'arrive pas à rejoindre {other.Name}.");
                    }
                    break;

                default:
                    StopCurrent();
                    break;
            }
        }

        void UseFurniture(float minutes)
        {
            FurnitureDefinition definition = Current.Furniture.Definition;
            activityMinutes += minutes;

            unpaidIncome += definition.IncomePerHour * minutes / 60f;
            int payable = (int)unpaidIncome;
            if (payable > 0)
            {
                world.Earn(payable);
                unpaidIncome -= payable;
            }

            bool done;
            if (definition.Need.HasValue)
            {
                NeedType need = definition.Need.Value;
                Needs[need] += definition.GainPerHour * minutes / 60f;
                bool emergency = Needs[Needs.Lowest] < 8f && Needs[need] > 50f;
                done = Needs[need] >= FullEnough || emergency;
            }
            else
            {
                done = activityMinutes >= WorkShiftMinutes || Needs[Needs.Lowest] < 20f;
            }
            if (done) StopCurrent();
        }

        void Talk(float minutes)
        {
            SimAgent other = Current.Other;
            if (other.IsAsleep || !TalkCells(other).Contains(Cell))
            {
                StopCurrent();
                return;
            }
            other.HoldStill();
            if (other.State == SimState.Idle) other.FaceTowards(this);

            float gain = TalkGainPerHour * minutes / 60f;
            Needs[NeedType.Social] += gain;
            other.Needs[NeedType.Social] += gain;
            if (Needs[NeedType.Social] >= FullEnough || Needs[Needs.Lowest] < 10f) StopCurrent();
        }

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
            bool tellPlayer = !Current.Autonomous;
            StopCurrent();
            if (tellPlayer) world.Notify(message);
        }

        void StopCurrent()
        {
            if (Current?.Furniture != null && Current.Furniture.User == this) Current.Furniture.User = null;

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
