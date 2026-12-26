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
        public static List<Cell> Find(HouseGrid grid, Cell start, ICollection<Cell> goals)
        {
            if (goals.Contains(start)) return new List<Cell>();

            var cameFrom = new Dictionary<Cell, Cell> { [start] = start };
            var frontier = new Queue<Cell>();
            frontier.Enqueue(start);

            while (frontier.Count > 0)
            {
                Cell current = frontier.Dequeue();
                foreach (Cell direction in HouseGrid.Directions)
                {
                    Cell next = current + direction;
                    if (cameFrom.ContainsKey(next) || !grid.CanStep(current, next)) continue;
                    cameFrom[next] = current;
                    if (goals.Contains(next)) return Rebuild(cameFrom, start, next);
                    frontier.Enqueue(next);
                }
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
