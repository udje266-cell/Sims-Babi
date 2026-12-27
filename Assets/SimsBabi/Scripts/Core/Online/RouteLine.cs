using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Le trait du GPS : le trajet tel qu'on le lit sur une carte, droit au milieu de la voie de droite, avec des virages nets.
    /// La voiture, elle, contourne ce qui est garé ; ces écarts n'ont rien à faire sur la carte.
    /// </summary>
    public static class RouteLine
    {
        /// <summary>De quoi lire la direction du trajet : tant de points avant et après, et à peu près dans l'axe de la route.</summary>
        const int Around = 4;
        const float Straight = 0.85f;
        /// <summary>Un passage plus court ne compte pas comme une route suivie, sauf au départ et à l'arrivée.</summary>
        const int ShortestRun = 6;
        const float MaxLaneShift = 2f, SameLaneMeters = 4f, TurnRadius = 1.5f;
        /// <summary>Un virage trop loin du trajet, comme à travers un rond-point, n'en est pas un.</summary>
        const float CornerStretch = 1.5f, CornerSpare = 10f;
        const int JoinPoints = 8, LooseStep = 3;

        /// <summary>Un bout du trajet qui suit une même route, dans un même sens.</summary>
        sealed class Run
        {
            public int First, Last;
            public StreetZone Road;
            /// <summary>La route va de gauche à droite du plan, sinon du bas vers le haut ; et vers les grandes valeurs ou non.</summary>
            public bool IsAcross, IsForward;
            /// <summary>Le milieu de la voie de droite.</summary>
            public float Lane;

            public bool IsSame(Run other) => other != null && Road == other.Road && IsAcross == other.IsAcross && IsForward == other.IsForward;
            public float Along(MapPoint point) => IsAcross ? point.X : point.Y;
            public float Beside(MapPoint point) => IsAcross ? point.Y : point.X;
            public MapPoint At(float along) => IsAcross ? new MapPoint(along, Lane) : new MapPoint(Lane, along);
        }

        /// <summary>Le trait, de mètre en mètre.</summary>
        /// <param name="path">Le trajet donné par Roads.</param>
        /// <param name="lane">Le même, dans la voie de droite (Roads.KeepRight).</param>
        public static MapPoint[] Of(StreetMap street, Roads roads, MapPoint[] path, MapPoint[] lane)
        {
            List<Run> runs = RunsOf(street, path);
            if (runs.Count == 0) return lane;
            foreach (Run run in runs) run.Lane = LaneOf(run, lane);

            var line = new List<MapPoint>();
            Loose(line, lane, 0, runs[0].First - 1);
            line.Add(runs[0].At(runs[0].Along(path[runs[0].First])));
            for (int i = 1; i < runs.Count; i++) Join(line, runs[i - 1], runs[i], roads, path, lane);
            Run last = runs[runs.Count - 1];
            line.Add(last.At(last.Along(path[last.Last])));
            Loose(line, lane, last.Last + 1, path.Length - 1);
            // Un lieu de la commune : le trait va jusqu'à lui.
            MapPoint end = path[path.Length - 1];
            if (end.X >= 0f && end.Y >= 0f && end.X < street.Width && end.Y < street.Depth) line.Add(end);
            return EveryMeter(Round(line));
        }

        // ---------------------------------------------------------------- Les routes suivies

        static List<Run> RunsOf(StreetMap street, MapPoint[] path)
        {
            var runs = new List<Run>();
            int count = path.Length;
            for (int first = 0; first < count;)
            {
                Run run = RoadAt(street, path, first);
                int next = first + 1;
                while (next < count && (run == null ? RoadAt(street, path, next) == null : run.IsSame(RoadAt(street, path, next)))) next++;
                if (run != null && (next - first >= ShortestRun || first == 0 || next == count))
                {
                    run.First = first;
                    run.Last = next - 1;
                    Run before = runs.Count == 0 ? null : runs[runs.Count - 1];
                    if (run.IsSame(before) && StaysClose(path, before, run)) before.Last = run.Last;
                    else runs.Add(run);
                }
                first = next;
            }
            return runs;
        }

        /// <summary>Entre deux bouts de la même route, un écart court est une voiture garée ; un long, un rond-point.</summary>
        static bool StaysClose(MapPoint[] path, Run before, Run run)
        {
            for (int i = before.Last; i <= run.First; i++)
                if (Math.Abs(run.Beside(path[i]) - run.Beside(path[run.First])) >= SameLaneMeters) return false;
            return true;
        }

        /// <summary>La route suivie à cet endroit du trajet, ou null dans un virage et hors des routes.</summary>
        static Run RoadAt(StreetMap street, MapPoint[] path, int index)
        {
            MapPoint from = path[Math.Max(0, index - Around)], to = path[Math.Min(path.Length - 1, index + Around)], here = path[index];
            float x = to.X - from.X, y = to.Y - from.Y, length = StreetMap.Distance(from, to);
            if (length <= 0f || Math.Max(Math.Abs(x), Math.Abs(y)) < Straight * length) return null;
            bool isAcross = Math.Abs(x) > Math.Abs(y);
            // Autour d'un rond-point, on suit le trajet tel quel.
            foreach (StreetZone zone in street.Zones)
                if (zone.IsRound && zone.Contains(here.X, here.Y)) return null;
            StreetZone best = null;
            foreach (StreetZone zone in street.Zones)
            {
                if (zone.Ground != Ground.Tarmac || !Reaches(street, zone, here)) continue;
                if (zone.MaxX - zone.MinX > zone.MaxY - zone.MinY != isAcross) continue;
                // Une vraie route avant une place, puis la plus étroite.
                if (best == null || (zone.HasLine == best.HasLine ? WidthOf(zone) < WidthOf(best) : zone.HasLine)) best = zone;
            }
            return best == null ? null : new Run { Road = best, IsAcross = isAcross, IsForward = isAcross ? x > 0f : y > 0f };
        }

        static float WidthOf(StreetZone zone) => Math.Min(zone.MaxX - zone.MinX, zone.MaxY - zone.MinY);

        /// <summary>Comme le décor, une route qui touche le bord du plan continue au-delà.</summary>
        static bool Reaches(StreetMap street, StreetZone zone, MapPoint point) =>
            (point.X >= zone.MinX || zone.MinX <= 0f) && (point.X < zone.MaxX || zone.MaxX >= street.Width)
            && (point.Y >= zone.MinY || zone.MinY <= 0f) && (point.Y < zone.MaxY || zone.MaxY >= street.Depth);

        static float LaneOf(Run run, MapPoint[] lane)
        {
            StreetZone road = run.Road;
            if (road.HasLine)
            {
                float middle = run.IsAcross ? (road.MinY + road.MaxY) / 2f : (road.MinX + road.MaxX) / 2f;
                float shift = Math.Min(WidthOf(road) / 4f, MaxLaneShift);
                return run.IsAcross == run.IsForward ? middle - shift : middle + shift;
            }
            // Sur une place, il n'y a pas de voie : on prend le milieu de ce que la voiture suit.
            var sides = new List<float>();
            for (int i = run.First; i <= run.Last; i++) sides.Add(run.Beside(lane[i]));
            sides.Sort();
            return sides[sides.Count / 2];
        }

        // ---------------------------------------------------------------- Le trait

        /// <summary>Passe d'une route à la suivante.</summary>
        static void Join(List<MapPoint> line, Run before, Run after, Roads roads, MapPoint[] path, MapPoint[] lane)
        {
            int gap = after.First - before.Last;
            MapPoint from = before.At(before.Along(path[before.Last])), to = after.At(after.Along(path[after.First]));
            if (before.IsAcross != after.IsAcross)
            {
                MapPoint corner = before.IsAcross ? new MapPoint(after.Lane, before.Lane) : new MapPoint(before.Lane, after.Lane);
                if (StreetMap.Distance(from, corner) + StreetMap.Distance(corner, to) <= gap * CornerStretch + CornerSpare && roads.CanRoll(corner.X, corner.Y))
                {
                    line.Add(corner);
                    return;
                }
            }
            else if (before.IsForward != after.IsForward)
            {
                // Demi-tour : tout droit jusqu'au bout, puis en face.
                float end = before.Along(path[before.Last]);
                for (int i = before.Last; i <= after.First; i++)
                    end = before.IsForward ? Math.Max(end, before.Along(path[i])) : Math.Min(end, before.Along(path[i]));
                line.Add(before.At(end));
                line.Add(after.At(end));
                return;
            }
            line.Add(from);
            if (gap > JoinPoints) Loose(line, lane, before.Last + LooseStep, after.First - LooseStep);
            line.Add(to);
        }

        /// <summary>Hors des routes, le trait suit la voiture.</summary>
        static void Loose(List<MapPoint> line, MapPoint[] lane, int first, int last)
        {
            for (int i = first; i <= last; i += LooseStep) line.Add(lane[i]);
        }

        /// <summary>Arrondit un peu chaque virage.</summary>
        static List<MapPoint> Round(List<MapPoint> line)
        {
            var points = new List<MapPoint>();
            foreach (MapPoint point in line)
                if (points.Count == 0 || StreetMap.Distance(point, points[points.Count - 1]) > 0.3f) points.Add(point);
            var round = new List<MapPoint> { points[0] };
            for (int i = 1; i < points.Count - 1; i++)
            {
                MapPoint corner = points[i];
                float before = StreetMap.Distance(corner, points[i - 1]), after = StreetMap.Distance(corner, points[i + 1]);
                float radius = Math.Min(TurnRadius, Math.Min(before, after) / 2f);
                MapPoint start = Toward(corner, points[i - 1], radius / before), end = Toward(corner, points[i + 1], radius / after);
                for (int step = 0; step <= 4; step++) round.Add(Toward(Toward(start, corner, step / 4f), Toward(corner, end, step / 4f), step / 4f));
            }
            if (points.Count > 1) round.Add(points[points.Count - 1]);
            return round;
        }

        static MapPoint[] EveryMeter(List<MapPoint> line)
        {
            var points = new List<MapPoint> { line[0] };
            for (int i = 1; i < line.Count; i++)
            {
                int steps = Math.Max(1, (int)StreetMap.Distance(line[i - 1], line[i]));
                for (int step = 1; step <= steps; step++) points.Add(Toward(line[i - 1], line[i], (float)step / steps));
            }
            return points.ToArray();
        }

        static MapPoint Toward(MapPoint from, MapPoint to, float share) => new MapPoint(from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share);
    }
}
