using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    public enum Side : byte { West, East, South, North }

    /// <summary>Un panneau de direction au bord d'une route qui sort du plan.</summary>
    public sealed class Signpost
    {
        public string To;
        public MapPoint Place;

        /// <summary>Le sens de la route : le panneau regarde celui qui arrive.</summary>
        public float Yaw;
    }

    /// <summary>Une route qui sort du plan, vers la commune ou le quartier voisin.</summary>
    public sealed class RoadExit
    {
        public Side Side;

        /// <summary>Milieu de la chaussée, au bord du plan.</summary>
        public MapPoint Place;

        /// <summary>Largeur de la chaussée, au bord du plan.</summary>
        public float Width;

        /// <summary>Le cap de celui qui sort.</summary>
        public float Heading => Side == Side.West ? 270f : Side == Side.East ? 90f : Side == Side.South ? 180f : 0f;

        /// <summary>Commune où elle mène.</summary>
        public string To;

        /// <summary>Faux si un obstacle coupe la chaussée avant elle.</summary>
        public bool IsOnRoad { get; internal set; }
    }

    /// <summary>
    /// La frontière entre deux communes : la route qui sort de l'une est le début de celle qui entre dans l'autre.
    /// Un point du premier plan se lit dans le second en tournant puis en décalant.
    /// </summary>
    public sealed class Passage
    {
        public string From;
        public RoadExit Out, In;

        /// <summary>De combien un cap tourne en passant d'un plan à l'autre.</summary>
        public float Turn => Drive.Turn(In.Heading + 180f, -Out.Heading);

        /// <summary>Le même endroit, sur le plan où l'on arrive.</summary>
        public MapPoint Into(MapPoint place) => Move(place, Out, In);

        /// <summary>L'inverse : un point du plan d'arrivée, vu du plan de départ.</summary>
        public MapPoint Back(MapPoint place) => Move(place, In, Out);

        static MapPoint Move(MapPoint place, RoadExit from, RoadExit to)
        {
            MapPoint outward = CarState.Direction(from.Heading), inward = CarState.Direction(to.Heading + 180f);
            float x = place.X - from.Place.X, y = place.Y - from.Place.Y;
            float ahead = x * outward.X + y * outward.Y, right = x * outward.Y - y * outward.X;
            return new MapPoint(to.Place.X + inward.X * ahead + inward.Y * right, to.Place.Y + inward.Y * ahead - inward.X * right);
        }
    }

    /// <summary>Ce qu'une voiture peut faire d'une rue : où elle roule, où elle se gare, et par où elle en sort.</summary>
    public sealed class Roads
    {
        /// <summary>Place gardée autour d'une voiture à l'arrêt.</summary>
        const float ParkingHalfWidth = 1f, ParkingHalfLength = 2.3f;
        const int LengthPoints = 3;

        /// <summary>
        /// Où mènent les routes de chaque commune, dans l'ordre de Side ; vide si aucune route du jeu n'y mène. Les quartiers sont dans AreaRoads.
        /// « a|b » : la première route de ce côté mène à a, les suivantes à b.
        /// </summary>
        static readonly Dictionary<string, string[]> Neighbours = new Dictionary<string, string[]>
        {
            ["abobo"] = new[] { "abobo/anador", "cocody", "adjame", "yopougon" },
            ["adjame"] = new[] { "adjame/saint-michel", "cocody", "plateau", "abobo" },
            ["attecoube"] = new[] { "yopougon", "plateau", "attecoube/boribana", "" },
            ["bingerville"] = new[] { "cocody", "bingerville/feh-kesse", "", "bingerville/gbagba" },
            ["cocody"] = new[] { "plateau|adjame", "bingerville", "cocody/cocorico", "abobo|marcory" },
            ["koumassi"] = new[] { "marcory", "koumassi/allomaman|koumassi/divo", "port-bouet", "marcory" },
            ["marcory"] = new[] { "treichville", "koumassi", "marcory/primo", "cocody" },
            ["plateau"] = new[] { "adjame|attecoube", "cocody|plateau/commerce", "treichville", "" },
            ["port-bouet"] = new[] { "treichville", "koumassi", "port-bouet/vridi", "" },
            ["treichville"] = new[] { "plateau", "marcory", "treichville/biafra|treichville/biafra|port-bouet", "plateau" },
            ["yopougon"] = new[] { "yopougon/niangon", "attecoube", "", "abobo" },
        };

        static bool TryNeighbours(string id, out string[] neighbours) => (Area.IsArea(id) ? AreaRoads.Neighbours : Neighbours).TryGetValue(id, out neighbours);

        public string PlaceId => map.CommuneId;

        static readonly ConcurrentDictionary<string, Roads> Known = new ConcurrentDictionary<string, Roads>();

        readonly StreetMap map;
        readonly bool[] tarmac, open;
        readonly Ground[] grounds;
        readonly List<RoadExit> exits = new List<RoadExit>();

        /// <summary>Places où l'on peut poser une voiture, reliées entre elles, et l'axe de la route à chacune.</summary>
        readonly List<MapPoint> parkings = new List<MapPoint>();
        readonly List<float> parkingHeadings = new List<float>();

        /// <summary>Rang dans parkings de chaque case du plan, ou -1.</summary>
        int[] parkingAt;

        public IReadOnlyList<RoadExit> Exits => exits;

        public static Roads Of(string communeId) => Known.GetOrAdd(communeId, id => new Roads(StreetMap.Of(id)));

        Roads(StreetMap street)
        {
            map = street;
            tarmac = new bool[map.Width * map.Depth];
            open = new bool[map.Width * map.Depth];
            grounds = new Ground[map.Width * map.Depth];
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Depth; y++)
                {
                    var middle = new MapPoint(x + 0.5f, y + 0.5f);
                    Ground ground = map.GroundAt(middle.X, middle.Y);
                    int cell = x + y * map.Width;
                    grounds[cell] = ground;
                    tarmac[cell] = ground == Ground.Tarmac;
                    // Ni carrelage de galerie ni ponton : le reste se roule, au pas.
                    open[cell] = map.IsFree(middle) && ground != Ground.Tiles && ground != Ground.Wood;
                }
            if (TryNeighbours(map.CommuneId, out string[] neighbours))
                foreach (Side side in new[] { Side.West, Side.East, Side.South, Side.North })
                    if (neighbours[(int)side].Length > 0) FindExits(side, neighbours[(int)side].Split('|'));
            FindParkings();
            foreach (RoadExit exit in exits) exit.IsOnRoad = StreetMap.Distance(ParkNear(exit.Place).Place, exit.Place) < NearRoadMeters;
        }

        // ---------------------------------------------------------------- Sol

        public Ground GroundAt(float x, float y) 
        {
            TryCell(x, y, out int cell, out _);
            return grounds[cell];
        }

        public bool IsTarmac(float x, float y) => TryCell(x, y, out int cell, out _) && tarmac[cell];

        /// <summary>Vrai si une roue peut passer là. Au-delà du plan, seulement sur une route qui mène quelque part.</summary>
        public bool CanRoll(float x, float y)
        {
            if (TryCell(x, y, out int cell, out bool isOutside)) return open[cell];
            if (!isOutside) return false;
            if (!tarmac[cell]) return false;
            foreach (RoadExit exit in exits)
                // Une rue barrée, à côté d'une route ouverte, reste fermée.
                if (Beyond(exit.Side, x, y) > 0f && Math.Abs(exit.Side == Side.West || exit.Side == Side.East ? y - exit.Place.Y : x - exit.Place.X) <= exit.Width / 2f) return true;
            return false;
        }

        /// <summary>Case du point, ou la case du bord la plus proche s'il est hors du plan.</summary>
        bool TryCell(float x, float y, out int cell, out bool isOutside)
        {
            int column = (int)Math.Floor(x), row = (int)Math.Floor(y);
            isOutside = column < 0 || row < 0 || column >= map.Width || row >= map.Depth;
            column = Math.Max(0, Math.Min(map.Width - 1, column));
            row = Math.Max(0, Math.Min(map.Depth - 1, row));
            cell = column + row * map.Width;
            return !isOutside;
        }

        // ---------------------------------------------------------------- Sorties

        /// <summary>De combien un point dépasse un bord du plan ; négatif à l'intérieur.</summary>
        float Beyond(Side side, float x, float y)
        {
            switch (side)
            {
                case Side.West: return -x;
                case Side.East: return x - map.Width;
                case Side.South: return -y;
                default: return y - map.Depth;
            }
        }

        void FindExits(Side side, string[] to)
        {
            bool isUpright = side == Side.West || side == Side.East;
            int length = isUpright ? map.Depth : map.Width;
            int start = -1, found = 0;
            for (int i = 0; i <= length; i++)
            {
                int x = isUpright ? side == Side.West ? 0 : map.Width - 1 : i, y = isUpright ? i : side == Side.South ? 0 : map.Depth - 1;
                bool isRoad = i < length && tarmac[x + y * map.Width] && open[x + y * map.Width];
                if (isRoad && start < 0) start = i;
                if (isRoad || start < 0) continue;
                // Moins de quatre mètres : une ruelle, pas une sortie.
                string next = i - start >= 4 ? to[Math.Min(found++, to.Length - 1)] : "";
                if (i - start >= 4)
                {
                    float middle = (start + i) / 2f;
                    (next.Length > 0 ? exits : closed).Add(new RoadExit
                    {
                        Side = side, To = next, Width = i - start,
                        Place = isUpright ? new MapPoint(side == Side.West ? 0f : map.Width, middle) : new MapPoint(middle, side == Side.South ? 0f : map.Depth)
                    });
                }
                start = -1;
            }
        }

        readonly List<RoadExit> closed = new List<RoadExit>();

        /// <summary>Les rues barrées : elles s'arrêtent au bord du plan et ne mènent nulle part.</summary>
        public IReadOnlyList<RoadExit> Closed => closed;

        /// <summary>Les panneaux au bord des routes qui mènent à un quartier, ou qui en sortent : à droite, on les lit en arrivant.</summary>
        public List<Signpost> Signposts()
        {
            var posts = new List<Signpost>();
            foreach (RoadExit exit in exits)
            {
                if (!Area.IsArea(exit.To) && !Area.IsArea(map.CommuneId)) continue;
                MapPoint ahead = CarState.Direction(exit.Heading);
                Signpost post = null;
                foreach (int side in new[] { 1, -1 })
                    for (float back = 5f; back < 16f && post == null; back++)
                        for (float edge = 0.6f; edge < 2f && post == null; edge += 0.5f)
                        {
                            float across = side * (exit.Width / 2f + edge);
                            var place = new MapPoint(exit.Place.X - ahead.X * back + ahead.Y * across, exit.Place.Y - ahead.Y * back - ahead.X * across);
                            if (IsTarmac(place.X, place.Y) || !map.IsFree(place) || IsUnderProp(place) || posts.Exists(other => StreetMap.Distance(other.Place, place) < 6f)) continue;
                            post = new Signpost { To = exit.To, Place = place, Yaw = exit.Heading };
                        }
                if (post != null) posts.Add(post);
            }
            return posts;
        }

        /// <summary>La frontière que cette route traverse, ou null si aucune route n'en revient.</summary>
        public Passage PassageOf(RoadExit exit)
        {
            int rank = 0;
            foreach (RoadExit other in exits)
            {
                if (other == exit) break;
                if (other.To == exit.To) rank++;
            }
            RoadExit back = null;
            foreach (RoadExit way in Of(exit.To).Exits)
            {
                if (way.To != map.CommuneId) continue;
                back = way;
                if (rank-- == 0) break;
            }
            return back == null ? null : new Passage { From = map.CommuneId, Out = exit, In = back };
        }

        /// <summary>À moins de ça du bord, on a voulu sortir.</summary>
        const float EdgeMeters = 1f;

        /// <summary>La sortie que vise celui qui touche ce point, au bord du plan ou au-delà ; null s'il reste dans la rue.</summary>
        public RoadExit ExitToward(MapPoint goal)
        {
            RoadExit best = null;
            float nearest = float.MaxValue;
            foreach (RoadExit exit in exits)
            {
                float beyond = Beyond(exit.Side, goal.X, goal.Y), distance = StreetMap.Distance(exit.Place, goal);
                if (float.IsNaN(beyond) || float.IsNaN(distance)) return null;
                // Au bord mais encore dedans : seulement sur la chaussée qui sort.
                if (beyond <= 0f && (beyond < -EdgeMeters || distance > exit.Width / 2f + EdgeMeters)) continue;
                if (distance >= nearest) continue;
                nearest = distance;
                best = exit;
            }
            return best;
        }

        /// <summary>La sortie que passe celui qui marche tout droit vers ce point, ou null.</summary>
        public RoadExit StrollOut(MapPoint from, MapPoint goal)
        {
            RoadExit exit = ExitToward(goal);
            return exit != null && Beyond(exit.Side, goal.X, goal.Y) > -EdgeMeters && StreetMap.Distance(from, exit.Place) < exit.Width / 2f + StreetMap.Distance(from, goal) ? exit : null;
        }

        /// <summary>Le chemin à pied jusqu'à cette sortie, en visant le plus droit possible ; null si rien n'y mène.</summary>
        public MapPoint[] WalkOut(MapPoint from, MapPoint goal, RoadExit exit, IReadOnlyList<ParkedCar> cars)
        {
            const float edge = 0.5f;
            MapPoint outward = CarState.Direction(exit.Heading);
            float half = exit.Width / 2f - edge, wanted = (goal.X - exit.Place.X) * outward.Y - (goal.Y - exit.Place.Y) * outward.X;
            wanted = Math.Max(-half, Math.Min(half, wanted));
            foreach (float side in new[] { wanted, half, -half, 0f, half / 2f, -half / 2f })
            {
                var end = new MapPoint(exit.Place.X - outward.X * edge + outward.Y * side, exit.Place.Y - outward.Y * edge - outward.X * side);
                MapPoint[] path = map.FindPath(from, end, cars);
                if (path != null) return path;
            }
            return null;
        }

        /// <summary>Le trajet d'un piéton, de mètre en mètre, jusqu'à un lieu ou au-delà d'une sortie. Sans passage à pied, celui des voitures.</summary>
        public MapPoint[] Footpath(MapPoint from, MapPoint to, RoadExit exit)
        {
            MapPoint[] turns = exit != null ? WalkOut(from, exit.Place, exit, null) : map.FindPath(from, to);
            if (turns == null) return exit != null ? RouteOut(from, exit) : Route(from, to);
            var path = new List<MapPoint> { turns[0] };
            for (int i = 1; i < turns.Length; i++)
            {
                MapPoint a = turns[i - 1], b = turns[i];
                int steps = Math.Max(1, (int)Math.Ceiling(StreetMap.Distance(a, b)));
                for (int k = 1; k <= steps; k++) path.Add(new MapPoint(a.X + (b.X - a.X) * k / steps, a.Y + (b.Y - a.Y) * k / steps));
            }
            if (exit == null) return path.ToArray();
            MapPoint last = path[path.Count - 1], outward = CarState.Direction(exit.Heading);
            for (int i = 1; i <= BeyondExit; i++) path.Add(new MapPoint(last.X + outward.X * i, last.Y + outward.Y * i));
            return path.ToArray();
        }

        /// <summary>La sortie qu'une voiture vient de passer, ou null.</summary>
        public RoadExit ExitAt(float x, float y)
        {
            RoadExit best = null;
            float nearest = float.MaxValue;
            foreach (RoadExit exit in exits)
            {
                float distance = StreetMap.Distance(exit.Place, new MapPoint(x, y));
                if (Beyond(exit.Side, x, y) <= 0f || distance >= nearest) continue;
                best = exit;
                nearest = distance;
            }
            return best;
        }

        /// <summary>De l'autre côté de la frontière, au même endroit de la route et dans le même sens ; sinon là où il y a de la place.</summary>
        public static CarState Pass(Roads from, RoadExit exit, CarState car, CarModel model)
        {
            Roads into = Of(exit.To);
            Passage passage = from.PassageOf(exit);
            if (passage != null)
            {
                CarState next = car;
                next.Heading = Drive.Turn(car.Heading, passage.Turn);
                MapPoint place = passage.Into(car.Place), middle = passage.In.Place;
                bool isUpright = passage.In.Side == Side.West || passage.In.Side == Side.East;
                // Une route plus étroite en face : on se rapproche du milieu, juste ce qu'il faut.
                for (int step = 0; step <= SqueezeSteps; step++)
                {
                    float kept = 1f - (float)step / SqueezeSteps;
                    next.X = isUpright ? place.X : middle.X + (place.X - middle.X) * kept;
                    next.Y = isUpright ? middle.Y + (place.Y - middle.Y) * kept : place.Y;
                    if (into.IsClear(next, model.HalfWidth, model.HalfLength)) return next;
                }
            }
            return into.ArriveFrom(from.map.CommuneId, car.Speed);
        }

        /// <summary>Où l'on arrive en venant d'une autre commune : sur la route qui y retourne, sinon sur n'importe quelle route.</summary>
        public CarState ArriveFrom(string communeId, float speed)
        {
            foreach (bool isWayBack in new[] { true, false })
                foreach (RoadExit way in exits)
                {
                    if (way.To == communeId != isWayBack) continue;
                    float heading = way.Side == Side.West ? 90f : way.Side == Side.East ? 270f : way.Side == Side.South ? 0f : 180f;
                    MapPoint ahead = CarState.Direction(heading);
                    // À droite de la chaussée, dans le sens de la marche, et jamais derrière une file à l'arrêt.
                    for (float far = ParkingHalfLength + 0.2f; far < 12f; far += 0.5f)
                        foreach (float side in new[] { 1.5f, 0.5f, 2.5f, -0.5f, -1.5f, -2.5f })
                        {
                            var state = new CarState
                            {
                                X = way.Place.X + ahead.X * far + ahead.Y * side, Y = way.Place.Y + ahead.Y * far - ahead.X * side, Heading = heading, Speed = speed
                            };
                            if (IsClear(state, ParkingHalfWidth, ParkingHalfLength) && StreetMap.Distance(ParkNear(state.Place).Place, state.Place) < 1f) return state;
                        }
                }
            return ParkNear(map.Spawn);
        }

        // ---------------------------------------------------------------- Stationnement

        /// <summary>Vrai si tout le contour de la voiture est sur un sol où elle peut rouler.</summary>
        public bool IsClear(CarState state, float halfWidth, float halfLength)
        {
            MapPoint ahead = CarState.Direction(state.Heading);
            // Moins d'un mètre entre deux points, même pour un gbaka : un poteau ne passe pas au travers.
            int sides = halfWidth > 1f ? 3 : 2;
            for (int along = -LengthPoints; along <= LengthPoints; along++)
                for (int across = 0; across <= sides; across++)
                {
                    float forward = along * halfLength / LengthPoints, right = (across * 2f / sides - 1f) * halfWidth;
                    if (!CanRoll(state.X + ahead.X * forward + ahead.Y * right, state.Y + ahead.Y * forward - ahead.X * right)) return false;
                }
            return true;
        }

        void FindParkings()
        {
            var spots = new Dictionary<Cell, bool>();
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Depth; y++)
                    if (tarmac[x + y * map.Width]) spots[new Cell(x, y)] = Fits(x, y, 0f) || Fits(x, y, 90f);

            // La plus grande suite de places qui se touchent : jamais une voiture enfermée derrière une file à l'arrêt.
            var seen = new HashSet<Cell>();
            var best = new List<Cell>();
            foreach (KeyValuePair<Cell, bool> spot in spots)
            {
                if (!spot.Value || !seen.Add(spot.Key)) continue;
                var group = new List<Cell> { spot.Key };
                for (int i = 0; i < group.Count; i++)
                    foreach (Cell step in new[] { new Cell(1, 0), new Cell(-1, 0), new Cell(0, 1), new Cell(0, -1) })
                    {
                        var next = new Cell(group[i].X + step.X, group[i].Y + step.Y);
                        if (spots.TryGetValue(next, out bool isFree) && isFree && seen.Add(next)) group.Add(next);
                    }
                if (group.Count > best.Count) best = group;
            }
            parkingAt = new int[map.Width * map.Depth];
            for (int i = 0; i < parkingAt.Length; i++) parkingAt[i] = -1;
            foreach (Cell cell in best)
            {
                parkingAt[cell.X + cell.Y * map.Width] = parkings.Count;
                float heading = Fits(cell.X, cell.Y, 90f) && RoadLength(cell, true) >= RoadLength(cell, false) || !Fits(cell.X, cell.Y, 0f) ? 90f : 0f;
                parkings.Add(new MapPoint(cell.X + 0.5f, cell.Y + 0.5f));
                parkingHeadings.Add(heading);
            }
        }

        bool Fits(int x, int y, float heading) =>
            IsClear(new CarState { X = x + 0.5f, Y = y + 0.5f, Heading = heading }, ParkingHalfWidth, ParkingHalfLength);

        bool IsUnderProp(MapPoint place)
        {
            foreach (StreetProp prop in map.Props)
            {
                bool isTurned = Math.Abs(Math.Sin(prop.Yaw * Math.PI / 180)) > 0.7;
                if (Math.Abs(place.X - prop.X) < (isTurned ? prop.Size.Y : prop.Size.X) / 2f + 0.6f && Math.Abs(place.Y - prop.Y) < (isTurned ? prop.Size.X : prop.Size.Y) / 2f + 0.6f) return true;
            }
            return false;
        }

        /// <summary>Les bords de chaussée où un panneau tient debout, avec la place de la voiture qui passe devant.</summary>
        internal List<Turning> Kerbs()
        {
            var kerbs = new List<Turning>();
            for (int i = 0; i < parkings.Count; i++)
            {
                bool isAlongX = parkingHeadings[i] == 90f;
                foreach (int way in new[] { -1, 1 })
                {
                    float edge = 0f;
                    for (float far = 1.5f; far < 4f && edge == 0f; far += 0.5f)
                        if (!IsTarmac(parkings[i].X + (isAlongX ? 0f : way * far), parkings[i].Y + (isAlongX ? way * far : 0f))) edge = far + 0.5f;
                    if (edge == 0f) continue;
                    var post = new MapPoint(parkings[i].X + (isAlongX ? 0f : way * edge), parkings[i].Y + (isAlongX ? way * edge : 0f));
                    if (!map.IsFree(post) || IsUnderProp(post)) continue;
                    // On le lit en arrivant : la route est à sa gauche.
                    kerbs.Add(new Turning { Place = parkings[i], Post = post, Yaw = isAlongX ? way < 0 ? 90f : 270f : way < 0 ? 180f : 0f });
                    break;
                }
            }
            return kerbs;
        }

        /// <summary>Longueur de goudron de part et d'autre d'une case, pour se garer dans l'axe de la route.</summary>
        int RoadLength(Cell cell, bool alongX)
        {
            int length = 0;
            foreach (int way in new[] { -1, 1 })
                for (int i = 1; i < 20; i++)
                {
                    int x = cell.X + (alongX ? way * i : 0), y = cell.Y + (alongX ? 0 : way * i);
                    if (x < 0 || y < 0 || x >= map.Width || y >= map.Depth || !tarmac[x + y * map.Width]) break;
                    length++;
                }
            return length;
        }

        /// <summary>La place de stationnement la plus proche d'un point.</summary>
        /// <param name="isFree">Écarte les places où il y a déjà quelqu'un.</param>
        public CarState ParkNear(MapPoint point, CarModel model = null, Predicate<MapPoint> isFree = null)
        {
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < parkings.Count; i++)
            {
                float distance = StreetMap.Distance(point, parkings[i]);
                if (distance >= nearest || isFree != null && !isFree(parkings[i])) continue;
                // Un gbaka est plus long qu'une voiture.
                if (model != null && !IsClear(new CarState { X = parkings[i].X, Y = parkings[i].Y, Heading = parkingHeadings[i] }, model.HalfWidth, model.HalfLength)) continue;
                nearest = distance;
                best = i;
            }
            return best < 0 ? new CarState { X = point.X, Y = point.Y } : new CarState { X = parkings[best].X, Y = parkings[best].Y, Heading = parkingHeadings[best] };
        }

        /// <summary>Une place au hasard, à plus de tant de mètres d'un point si possible.</summary>
        public CarState AnySpot(Random random, MapPoint away, float meters)
        {
            int spot = 0;
            for (int attempt = 0; attempt < 20 && parkings.Count > 0; attempt++)
            {
                spot = random.Next(parkings.Count);
                if (StreetMap.Distance(parkings[spot], away) >= meters) break;
            }
            return parkings.Count == 0 ? new CarState { X = away.X, Y = away.Y } : new CarState { X = parkings[spot].X, Y = parkings[spot].Y, Heading = parkingHeadings[spot] };
        }

        // ---------------------------------------------------------------- Trajets

        /// <summary>Coûts entiers, pour que deux trajets égaux se départagent toujours pareil. Longer un bord coûte plus.</summary>
        const int StraightCost = 100, SlantCost = 141, EdgePercent = 40;

        /// <summary>
        /// Chemin d'une voiture entre deux points, de mètre en mètre, par les places reliées entre elles.
        /// Il finit à la place la plus proche de l'arrivée.
        /// </summary>
        public MapPoint[] Route(MapPoint from, MapPoint to)
        {
            if (parkings.Count == 0) return new[] { from, to };
            int start = CellOf(ParkNear(from).Place), end = CellOf(ParkNear(to).Place);
            var costs = new Dictionary<int, int> { [start] = 0 };
            var previous = new Dictionary<int, int>();
            // Le coût, puis la case, dans un seul nombre : le plus petit sort en premier.
            var open = new SortedSet<long> { start };
            while (open.Count > 0)
            {
                long first = open.Min;
                open.Remove(first);
                int cost = (int)(first >> 32), cell = (int)(first & int.MaxValue);
                if (cell == end) break;
                int x = cell % map.Width, y = cell / map.Width;
                for (int stepX = -1; stepX <= 1; stepX++)
                    for (int stepY = -1; stepY <= 1; stepY++)
                    {
                        if (stepX == 0 && stepY == 0 || !IsParking(x + stepX, y + stepY)) continue;
                        bool isSlant = stepX != 0 && stepY != 0;
                        if (isSlant && (!IsParking(x + stepX, y) || !IsParking(x, y + stepY))) continue;
                        int next = x + stepX + (y + stepY) * map.Width;
                        int total = cost + (isSlant ? SlantCost : StraightCost) * (100 + EdgePercent * EdgesOf(x + stepX, y + stepY)) / 100;
                        if (costs.TryGetValue(next, out int known))
                        {
                            if (known <= total) continue;
                            open.Remove((long)known << 32 | (uint)next);
                        }
                        costs[next] = total;
                        previous[next] = cell;
                        open.Add((long)total << 32 | (uint)next);
                    }
            }
            var path = new List<MapPoint>();
            for (int cell = end; ; cell = previous[cell])
            {
                path.Add(new MapPoint(cell % map.Width + 0.5f, cell / map.Width + 0.5f));
                if (cell == start || !previous.ContainsKey(cell)) break;
            }
            path.Reverse();
            return path.ToArray();
        }

        /// <summary>Le même chemin, dans la voie de droite partout où elle est libre. Le départ et l'arrivée ne bougent pas.</summary>
        /// <param name="isLeaving">Le chemin sort du plan : il garde sa droite jusqu'au bout.</param>
        public MapPoint[] KeepRight(MapPoint[] path, CarModel model, bool isLeaving)
        {
            int count = path.Length;
            float halfWidth = model.HalfWidth + LaneSpare;
            var free = new float[count];
            for (int i = 0; i < count; i++)
                foreach (float shift in LaneShifts)
                {
                    CarState there = Beside(path, i, shift);
                    if (!IsClear(there, halfWidth, model.HalfLength)) continue;
                    // Rester sur le goudron, le trottoir est aux piétons.
                    CarState edge = Beside(path, i, shift + halfWidth);
                    if (!IsTarmac(edge.X, edge.Y)) continue;
                    free[i] = shift;
                    break;
                }
            // Jamais plus à droite que là où c'est le plus étroit autour, puis une moyenne : la voiture ne zigzague pas.
            var tight = new float[count];
            for (int i = 0; i < count; i++)
            {
                tight[i] = free[i];
                for (int j = Math.Max(0, i - LaneSmooth); j <= Math.Min(count - 1, i + LaneSmooth); j++) tight[i] = Math.Min(tight[i], free[j]);
            }
            var lane = new MapPoint[count];
            for (int i = 0; i < count; i++)
            {
                float sum = 0f;
                int first = Math.Max(0, i - LaneSmooth), last = Math.Min(count - 1, i + LaneSmooth);
                for (int j = first; j <= last; j++) sum += tight[j];
                float shift = sum / (last - first + 1) * Math.Min(1f, i / 6f);
                if (!isLeaving) shift *= Math.Min(1f, (count - 1 - i) / 4f);
                lane[i] = Beside(path, i, shift).Place;
            }
            return lane;
        }

        /// <summary>Un point du chemin, décalé vers la droite, dans l'axe de la route.</summary>
        static CarState Beside(MapPoint[] path, int index, float shift)
        {
            MapPoint from = path[Math.Max(0, index - 2)], to = path[Math.Min(path.Length - 1, index + 2)];
            float heading = Pilot.Heading(from, to, 0f);
            MapPoint ahead = CarState.Direction(heading);
            return new CarState { X = path[index].X + ahead.Y * shift, Y = path[index].Y - ahead.X * shift, Heading = heading };
        }

        /// <summary>La sortie la plus proche vers une commune voisine, ou vers n'importe laquelle si aucune n'est donnée. Une sortie que la chaussée n'atteint pas passe en dernier.</summary>
        public RoadExit ExitTo(string communeId, MapPoint from)
        {
            RoadExit best = null;
            float nearest = float.MaxValue;
            foreach (RoadExit exit in exits)
            {
                if (communeId != null && exit.To != communeId) continue;
                float distance = StreetMap.Distance(exit.Place, from) + (exit.IsOnRoad ? 0f : OffRoadMeters);
                if (distance >= nearest) continue;
                nearest = distance;
                best = exit;
            }
            return best;
        }

        /// <summary>Mètres ajoutés au bout d'un chemin pour franchir la sortie.</summary>
        public const int BeyondExit = 8;
        const int LaneSmooth = 3, SqueezeSteps = 8;
        const float LaneSpare = 0.1f;
        static readonly float[] LaneShifts = { 2f, 1.5f, 1f, 0.5f };
        const float NearRoadMeters = 3f, OffRoadMeters = 1000f;

        /// <summary>Chemin jusqu'à une sortie, prolongé hors du plan pour la franchir.</summary>
        public MapPoint[] RouteOut(MapPoint from, RoadExit exit)
        {
            var path = new List<MapPoint>(Route(from, exit.Place));
            MapPoint last = path[path.Count - 1];
            float x = exit.Side == Side.West ? -1f : exit.Side == Side.East ? 1f : 0f, y = exit.Side == Side.South ? -1f : exit.Side == Side.North ? 1f : 0f;
            for (int i = 1; i <= BeyondExit; i++) path.Add(new MapPoint(last.X + x * i, last.Y + y * i));
            return path.ToArray();
        }

        int CellOf(MapPoint place) => (int)place.X + (int)place.Y * map.Width;
        bool IsParking(int x, int y) => x >= 0 && y >= 0 && x < map.Width && y < map.Depth && parkingAt[x + y * map.Width] >= 0;
        int EdgesOf(int x, int y) => (IsParking(x + 1, y) ? 0 : 1) + (IsParking(x - 1, y) ? 0 : 1) + (IsParking(x, y + 1) ? 0 : 1) + (IsParking(x, y - 1) ? 0 : 1);

        /// <summary>Prix du pont à péage, dans les deux sens (500 F, comme le vrai), ou 0 si le trajet ne le prend pas.</summary>
        public static int Toll(string from, string to)
        {
            string here = from;
            int price = 0;
            foreach (string next in Between(from, to))
            {
                if (here == "cocody" && next == "marcory" || here == "marcory" && next == "cocody") price += TollPrice;
                here = next;
            }
            return price;
        }

        public const int TollPrice = 500;

        /// <summary>Communes à traverser pour aller de l'une à l'autre, l'arrivée comprise ; vide si on y est déjà.</summary>
        public static IReadOnlyList<string> Between(string from, string to) 
        {
            string start = Area.ParentId(from);
            List<string> path = Find(start, to, false);
            // D'un quartier, on compte aussi le centre de sa commune.
            if (start != from && from != to && (path.Count > 0 || start == to)) path.Insert(0, start);
            return path;
        }

        static List<string> Find(string from, string to, bool withAreas)
        {
            var previous = new Dictionary<string, string> { [from] = null };
            var waiting = new Queue<string>();
            waiting.Enqueue(from);
            while (waiting.Count > 0 && !previous.ContainsKey(to))
            {
                string here = waiting.Dequeue();
                if (!TryNeighbours(here, out string[] sides)) continue;
                foreach (string side in sides)
                    foreach (string next in side.Split('|'))
                    {
                        if (next.Length == 0 || !withAreas && Area.IsArea(next) || previous.ContainsKey(next)) continue;
                        previous.Add(next, here);
                        waiting.Enqueue(next);
                    }
            }
            var path = new List<string>();
            if (!previous.ContainsKey(to)) return path;
            for (string step = to; step != from; step = previous[step]) path.Insert(0, step);
            return path;
        }

        static readonly ConcurrentDictionary<string, IReadOnlyList<string>> KnownWays = new ConcurrentDictionary<string, IReadOnlyList<string>>();

        /// <summary>Les rues à traverser au volant ou à pied, quartiers compris, jusqu'à l'arrivée comprise ; vide si l'on y est déjà. Les prix, eux, comptent les communes (Between).</summary>
        public static IReadOnlyList<string> Way(string from, string to) => KnownWays.GetOrAdd($"{from}>{to}", _ => Find(from, to, true));

        /// <summary>Un endroit libre à côté d'une voiture, pour y descendre.</summary>
        public MapPoint StepOut(CarState car, int seat)
        {
            MapPoint ahead = CarState.Direction(car.Heading);
            float first = seat % 2 == 0 ? -1f : 1f, along = seat < 2 ? 0.4f : -0.8f;
            for (float far = 1.5f; far < 6f; far += 0.5f)
                foreach (float side in new[] { first * far, -first * far })
                {
                    var spot = new MapPoint(car.X + ahead.X * along + ahead.Y * side, car.Y + ahead.Y * along - ahead.X * side);
                    if (map.IsFree(spot) && map.FindPath(spot, map.Spawn) != null) return spot;
                }
            return map.Spawn;
        }
    }
}
