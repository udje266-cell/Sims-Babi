using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Un passant géré par le jeu : il va et vient entre deux endroits de la rue et s'arrête un moment à chaque bout.
    /// Sa place ne dépend que de l'heure du serveur : tous les téléphones voient la même foule, sans rien s'envoyer.
    /// </summary>
    public sealed class Passer
    {
        public const float MetersPerSecond = 1.25f;

        public int Seed;

        /// <summary>De 0 à 1 : les premiers restent dehors le plus tard.</summary>
        public float Rank;
        readonly long shift, wait;
        readonly Walk walk;
        readonly long leg;

        public Passer(MapPoint[] path, long shift, long wait)
        {
            walk = new Walk(path, 0, MetersPerSecond);
            float length = 0f;
            for (int i = 1; i < path.Length; i++) length += StreetMap.Distance(path[i - 1], path[i]);
            leg = (long)(length / MetersPerSecond * 1000f);
            this.shift = shift;
            this.wait = wait;
        }

        public MapPoint[] Path => walk.Points;

        /// <summary>Un aller, une pause, le retour, une pause. En pause, il se tourne déjà vers son prochain trajet.</summary>
        /// <returns>Vrai s'il marche.</returns>
        public bool At(long now, out MapPoint position, out MapPoint direction)
        {
            long half = leg + wait, moment = (now + shift) % (2 * half);
            bool isBack = moment >= half;
            if (isBack) moment -= half;
            bool isWalking = moment < leg;
            // Le retour est l'aller lu à l'envers.
            walk.At(isBack ? leg - Math.Min(moment, leg) : moment, out position, out direction);
            if (isBack == isWalking) direction = new MapPoint(-direction.X, -direction.Y);
            return isWalking;
        }
    }

    public static class Passers
    {
        const float ShortestPath = 9f, LongestPath = 60f;
        const int Attempts = 30;
        static readonly ConcurrentDictionary<string, List<Passer>> Known = new ConcurrentDictionary<string, List<Passer>>();

        public static IReadOnlyList<Passer> Of(Commune commune) => Known.GetOrAdd(commune.Id, _ => Find(commune, StreetMap.Of(commune.Id)));

        /// <summary>Part des passants dehors à cette heure.</summary>
        public static float ShareAt(Commune commune, float hour)
        {
            if (hour < 5f) return 0.1f * commune.NightLife;
            if (hour < 7f) return 0.4f;
            if (hour < 19f) return 1f;
            return hour < 21f ? Math.Max(0.6f, commune.NightLife) : commune.NightLife;
        }

        static List<Passer> Find(Commune commune, StreetMap street)
        {
            // Les passants ne marchent pas sur la route : les voitures ne les attendent pas.
            var ground = new HouseGrid(street.Width, street.Depth);
            for (int x = 0; x < street.Width; x++)
                for (int y = 0; y < street.Depth; y++)
                    if (!street.IsFree(new MapPoint(x + 0.5f, y + 0.5f)) || street.GroundAt(x + 0.5f, y + 0.5f) == Ground.Tarmac) ground.SetBlocked(new Cell(x, y), true);

            var stops = new List<MapPoint>(Doors.Of(street));
            foreach (StreetPlace place in street.Places) stops.Add(place.Entrance);
            stops.RemoveAll(stop => !ground.IsFree(CellOf(stop)));

            var passers = new List<Passer>();
            if (stops.Count < 2) return passers;
            var dice = new Random(commune.Id.Length * 7919 + street.Width * 31 + street.Depth);
            for (int i = 0; i < commune.Crowd; i++)
                for (int attempt = 0; attempt < Attempts; attempt++)
                {
                    MapPoint from = stops[dice.Next(stops.Count)], to = stops[dice.Next(stops.Count)];
                    float distance = StreetMap.Distance(from, to);
                    if (distance < ShortestPath || distance > LongestPath) continue;
                    List<Cell> cells = Pathfinder.Find(ground, CellOf(from), new[] { CellOf(to) });
                    if (cells == null || cells.Count < ShortestPath || cells.Count > LongestPath) continue;
                    passers.Add(new Passer(Straighten(ground, CellOf(from), cells), dice.Next(200000), 4000 + dice.Next(14000)) { Seed = dice.Next(), Rank = i / (float)commune.Crowd });
                    break;
                }
            return passers;
        }

        static Cell CellOf(MapPoint p) => new Cell((int)Math.Floor(p.X), (int)Math.Floor(p.Y));

        /// <summary>Ne garde que les vrais virages.</summary>
        static MapPoint[] Straighten(HouseGrid ground, Cell start, List<Cell> cells)
        {
            var points = new List<MapPoint> { CenterOf(start) };
            Cell previous = start;
            foreach (Cell cell in cells)
            {
                if (!IsClear(ground, points[points.Count - 1], CenterOf(cell))) points.Add(CenterOf(previous));
                previous = cell;
            }
            points.Add(CenterOf(previous));
            return points.ToArray();
        }

        static MapPoint CenterOf(Cell cell) => new MapPoint(cell.X + 0.5f, cell.Y + 0.5f);

        static bool IsClear(HouseGrid ground, MapPoint a, MapPoint b)
        {
            int steps = Math.Max(1, (int)(StreetMap.Distance(a, b) / 0.05f));
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (!ground.IsFree(CellOf(new MapPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t)))) return false;
            }
            return true;
        }
    }
}
