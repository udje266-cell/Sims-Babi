using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public static class Pathfinder
    {
        /// <summary>
        /// Plus court trajet vers la plus proche des cases d'arrivée (parcours en largeur).
        /// Le résultat exclut la case de départ ; il est vide si on y est déjà, null si c'est inaccessible.
        /// </summary>
        /// <param name="closed">Cases fermées pour ce trajet seulement, comme sous une voiture garée ; null s'il n'y en a pas.</param>
        public static List<Cell> Find(HouseGrid grid, Cell start, ICollection<Cell> goals, HashSet<Cell> closed = null)
        {
            if (goals.Contains(start)) return new List<Cell>();

            var cameFrom = new Dictionary<Cell, Cell> { [start] = start };
            var frontier = new Queue<Cell>();
            frontier.Enqueue(start);

            // Vrai quand la case est une arrivée.
            bool Reach(Cell from, Cell next)
            {
                if (cameFrom.ContainsKey(next)) return false;
                cameFrom[next] = from;
                frontier.Enqueue(next);
                return goals.Contains(next);
            }

            while (frontier.Count > 0)
            {
                Cell current = frontier.Dequeue();
                // Écrit sans itérateur : la rue compte des milliers de cases, et presque aucune ne change de niveau.
                foreach (Cell direction in HouseGrid.Directions)
                {
                    Cell next = current + direction;
                    if (!cameFrom.ContainsKey(next) && (closed == null || !closed.Contains(next)) && grid.CanStep(current, next) && Reach(current, next)) return Rebuild(cameFrom, start, next);
                }
                if (!grid.IsPassage(current)) continue;
                foreach (Cell other in grid.LevelsFrom(current))
                    if (Reach(current, other)) return Rebuild(cameFrom, start, other);
            }
            return null;
        }

        static List<Cell> Rebuild(Dictionary<Cell, Cell> cameFrom, Cell start, Cell end)
        {
            var path = new List<Cell>();
            for (Cell c = end; c != start; c = cameFrom[c]) path.Add(c);
            path.Reverse();
            return path;
        }
    }
}
