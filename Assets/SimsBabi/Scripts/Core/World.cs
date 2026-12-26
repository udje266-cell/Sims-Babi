using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>État complet de la partie. Aucune dépendance à Unity.</summary>
    public sealed class World
    {
        public const int WallPrice = 2000;
        const float MaxStepMinutes = 0.25f;

        readonly List<Furniture> furniture = new List<Furniture>();
        readonly List<SimAgent> sims = new List<SimAgent>();

        public HouseGrid Grid { get; }
        public GameClock Clock { get; } = new GameClock();
        public Random Random { get; }
        public int Money { get; private set; }
        public IReadOnlyList<Furniture> Furniture => furniture;
        public IReadOnlyList<SimAgent> Sims => sims;

        public event Action<Furniture> FurnitureAdded;
        public event Action<Furniture> FurnitureRemoved;
        public event Action WallsChanged;
        public event Action<string> Message;

        public World(int width, int height, int money, int seed)
        {
            Grid = new HouseGrid(width, height);
            Money = money;
            Random = new Random(seed);
        }

        public void Tick(float minutes)
        {
            // Petits pas fixes : le résultat reste stable en vitesse rapide.
            while (minutes > 0f)
            {
                float step = Math.Min(minutes, MaxStepMinutes);
                Clock.Advance(step);
                foreach (SimAgent sim in sims) sim.Tick(step);
                minutes -= step;
            }
        }

        public SimAgent AddSim(string name, Cell cell)
        {
            if (!Grid.IsFree(cell)) throw new ArgumentException($"Case indisponible : {cell}");
            var sim = new SimAgent(this, name, cell);
            sims.Add(sim);
            return sim;
        }

        /// <summary>Renvoie null si la pose est possible, sinon la raison du refus.</summary>
        public string WhyCannotPlace(FurnitureDefinition definition, Cell origin, int rotation)
        {
            var candidate = new Furniture(definition, origin, rotation);
            foreach (Cell c in candidate.Cells)
            {
                if (!Grid.Contains(c)) return "Hors du terrain.";
                if (!Grid.IsFree(c)) return "Emplacement occupé.";
                foreach (SimAgent sim in sims)
                    if (sim.Cell == c || sim.NextCell == c) return $"{sim.Name} est là.";
                foreach (Cell direction in HouseGrid.Directions)
                    if (candidate.Covers(c + direction) && Grid.HasWallBetween(c, c + direction))
                        return "Un mur gêne.";
            }
            return candidate.AccessCells(Grid).Count == 0 ? "L'avant du meuble est bloqué." : null;
        }

        /// <summary>Pose un meuble gratuitement (décor de départ).</summary>
        public Furniture Place(FurnitureDefinition definition, Cell origin, int rotation)
        {
            string problem = WhyCannotPlace(definition, origin, rotation);
            if (problem != null) throw new InvalidOperationException($"{definition.Name} {origin} : {problem}");
            var item = new Furniture(definition, origin, rotation);
            foreach (Cell c in item.Cells) Grid.SetBlocked(c, true);
            furniture.Add(item);
            FurnitureAdded?.Invoke(item);
            return item;
        }

        public bool TryBuy(FurnitureDefinition definition, Cell origin, int rotation)
        {
            string problem = WhyCannotPlace(definition, origin, rotation);
            if (problem == null && !TrySpend(definition.Price)) problem = "Pas assez d'argent.";
            if (problem != null)
            {
                Notify(problem);
                return false;
            }
            Place(definition, origin, rotation);
            return true;
        }

        public void Sell(Furniture item)
        {
            if (!furniture.Remove(item)) return;
            foreach (SimAgent sim in sims) sim.OnFurnitureRemoved(item);
            foreach (Cell c in item.Cells) Grid.SetBlocked(c, false);
            Earn(item.Definition.ResaleValue);
            FurnitureRemoved?.Invoke(item);
        }

        public Furniture FurnitureAt(Cell cell)
        {
            foreach (Furniture item in furniture)
                if (item.Covers(cell)) return item;
            return null;
        }

        /// <summary>Construit le mur s'il n'existe pas, le démolit sinon.</summary>
        public bool TryToggleWall(WallEdge edge)
        {
            if (!Grid.Contains(edge)) return false;
            if (Grid.HasWall(edge))
            {
                Grid.SetWall(edge, false);
                WallsChanged?.Invoke();
                return true;
            }

            Furniture item = FurnitureAt(edge.SideA);
            if (item != null && item.Covers(edge.SideB))
            {
                Notify("Un meuble gêne.");
                return false;
            }
            foreach (SimAgent sim in sims)
            {
                // Position réelle, pas la case : un pas interrompu peut encore franchir ce bord.
                float edgeX = edge.Vertical ? edge.X + 0.5f : edge.X;
                float edgeY = edge.Vertical ? edge.Y : edge.Y + 0.5f;
                bool centered = sim.X == sim.Cell.X && sim.Y == sim.Cell.Y;
                if (!centered && Math.Abs(sim.X - edgeX) <= 0.5f && Math.Abs(sim.Y - edgeY) <= 0.5f)
                {
                    Notify($"{sim.Name} passe par là.");
                    return false;
                }
            }
            if (!TrySpend(WallPrice))
            {
                Notify("Pas assez d'argent.");
                return false;
            }
            Grid.SetWall(edge, true);
            WallsChanged?.Invoke();
            return true;
        }

        public bool TrySpend(int amount)
        {
            if (amount > Money) return false;
            Money -= amount;
            return true;
        }

        public void Earn(int amount) => Money += amount;

        public void Notify(string message) => Message?.Invoke(message);
    }
}
