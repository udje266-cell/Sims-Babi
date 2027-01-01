using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un objet posé dans la rue. X et Y donnent son centre ; à 0° sa façade regarde le bas du plan.</summary>
    public sealed class StreetProp
    {
        public string Model;
        public float X, Y, Yaw;

        /// <summary>Enseigne à afficher (voir Resources/Textures/enseignes.txt), ou null.</summary>
        public string Sign;

        /// <summary>Hauteur de pose : négative au fond d'une tranchée.</summary>
        public float Z;

        /// <summary>Forme du tronçon si l'objet est un pont, sinon null.</summary>
        public StreetDeck Deck;

        public PropSize Size => Deck != null ? Deck.Size : StreetModels.SizeOf(Model);

        /// <summary>Hauteur sous laquelle l'objet est vide.</summary>
        public float Underside => Deck == null || Deck.IsSolid ? 0f : Deck.LowestZ - StreetDeck.Thickness;

        /// <summary>Position d'un point du plan, vue depuis l'objet.</summary>
        public MapPoint ToLocal(float x, float y)
        {
            double angle = Yaw * Math.PI / 180;
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            x -= X;
            y -= Y;
            return new MapPoint(x * cos - y * sin, x * sin + y * cos);
        }

        /// <summary>L'inverse de ToLocal, sans ajouter la position de l'objet.</summary>
        public MapPoint ToWorld(MapPoint local)
        {
            double angle = Yaw * Math.PI / 180;
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            return new MapPoint(local.X * cos + local.Y * sin, local.Y * cos - local.X * sin);
        }
    }

    public enum Ground : byte { Laterite, Tarmac, Paving, Grass, Sand, Water, Tiles, Wood, Pool, Trench,
        /// <summary>Le vide au milieu d'un étage : on voit le niveau du dessous, on n'y marche pas.</summary>
        Atrium }

    /// <summary>Rectangle ou disque de sol. Un rectangle qui touche le bord du plan est prolongé au loin par le décor.</summary>
    public sealed class StreetZone
    {
        public Ground Ground;
        public float MinX, MinY, MaxX, MaxY;

        /// <summary>Chaussée avec une ligne médiane pointillée. Pour un vide (Atrium) : ouvert du côté de MaxX, où arrive l'escalator.</summary>
        public bool HasLine;

        /// <summary>Un disque : MinX à MaxX est son diamètre. Une chaussée qui le traverse est déclarée après lui.</summary>
        public bool IsRound;

        public bool Contains(float x, float y)
        {
            if (x < MinX || x >= MaxX || y < MinY || y >= MaxY) return false;
            if (!IsRound) return true;
            float radius = (MaxX - MinX) / 2f, dx = x - MinX - radius, dy = y - MinY - radius;
            return dx * dx + dy * dy < radius * radius;
        }
    }

    /// <summary>Ce que l'on peut faire à un lieu, une fois devant.</summary>
    public enum PlaceUse : byte { None, EnterStation, LeaveStation, Complain, VisitPrison, PrisonActivity, EnterShop, LeaveShop, Shelf, Checkout, Closed,
        /// <summary>Le pied d'un escalator ou la porte d'un ascenseur : on ressort à StreetPlace.Target.</summary>
        Lift,
        /// <summary>La porte d'un lieu de travail, dans la rue puis de l'intérieur ; l'endroit où l'on prend son poste ; et celui d'une tâche.</summary>
        EnterWork, LeaveWork, Post, WorkTask,
        /// <summary>L'accueil d'une mairie : élections, budget et travaux de la commune.</summary>
        CivicDesk }

    /// <summary>Les façons de changer de niveau.</summary>
    public enum LiftKind : byte { EscalatorUp, EscalatorDown, Elevator, StairsUp, StairsDown }

    /// <summary>Un lieu connu de la commune, et l'endroit où l'on se tient pour y être.</summary>
    public sealed class StreetPlace
    {
        public string Name;
        public MapPoint Entrance;
        public PlaceUse Use;

        /// <summary>Occupation proposée en prison, sinon null, et ce que l'on regarde en la faisant.</summary>
        public PrisonActivity Activity;
        public MapPoint Facing;

        /// <summary>Rayon d'un magasin (Aisle.Id), sinon null.</summary>
        public string AisleId;

        /// <summary>Où mène l'escalator ou l'ascenseur (PlaceUse.Lift). Les niveaux d'un centre sont côte à côte sur le même plan.</summary>
        public MapPoint Target;
        public LiftKind Lift;

        /// <summary>Le lieu de travail derrière cette porte, ou la tâche à faire ici ; sinon null.</summary>
        public Workplace Work;
        public WorkTask Task;
    }

    /// <summary>Une chaise libre à une table de maquis.</summary>
    public sealed class StreetSeat
    {
        /// <summary>Rang de la table dans StreetMap.Tables.</summary>
        public int Table;
        public MapPoint Place;

        /// <summary>Sens du regard : vers la table.</summary>
        public MapPoint Facing;

        /// <summary>Endroit libre d'où l'on s'assoit, et où l'on se relève.</summary>
        public MapPoint Access;
    }

    /// <summary>
    /// Le plan d'une commune. Le serveur et le téléphone le partagent : l'un vérifie les trajets,
    /// l'autre dessine le décor. Coordonnées en mètres. Les plans eux-mêmes sont dans StreetPlans.
    /// </summary>
    public sealed class StreetMap
    {
        /// <summary>On se tient à cette distance des obstacles.</summary>
        const float Margin = 0.3f, ThinnestWall = 0.5f, Building = 3f;

        /// <summary>Un marcheur reste à cette distance des cases fermées : la moitié d'une carrure, et ce qu'un objet peut dépasser de sa case.</summary>
        internal const float Shoulder = 0.45f;

        public const float TrenchDepth = 5f;

        /// <summary>Plan de la prison, demandé comme celui d'une commune.</summary>
        public const string PrisonId = "prison";

        /// <summary>Tous les commissariats ont le même intérieur ; chaque commune a le sien : « commissariat-yopougon ».</summary>
        public const string StationId = "commissariat";
        const string StationPrefix = StationId + "-";
        public static string StationOf(string communeId) => StationPrefix + communeId;
        public static bool IsStation(string id) => id.StartsWith(StationPrefix, StringComparison.Ordinal);
        public static string CommuneOfStation(string id) => id.Substring(StationPrefix.Length);

        public static string StationName(string commune) =>
            "Commissariat " + (commune == "Plateau" ? "du " : commune[0] == 'A' ? "d'" : "de ") + commune;

        /// <summary>Le lieu le plus proche où l'on peut faire quelque chose, ou null.</summary>
        public StreetPlace NearestUse(MapPoint point, float reach, Predicate<StreetPlace> match = null)
        {
            StreetPlace best = null;
            foreach (StreetPlace place in Places)
            {
                float distance = Distance(point, place.Entrance);
                if (place.Use == PlaceUse.None || distance >= reach || match != null && !match(place)) continue;
                best = place;
                reach = distance;
            }
            return best;
        }

        public readonly string CommuneId;

        /// <summary>L'intérieur d'un lieu de travail, commun à toutes les communes. Le commissariat n'en est pas : il a ses propres règles.</summary>
        public bool IsWorkplace => CommuneId != StationId && Workplace.Find(CommuneId) != null;
        public readonly int Width, Depth;
        public readonly MapPoint Spawn;
        public readonly Ground BaseGround;
        public readonly IReadOnlyList<StreetZone> Zones;
        public readonly IReadOnlyList<StreetProp> Props;
        public readonly IReadOnlyList<StreetPlace> Places;

        /// <summary>La hauteur que montent les escalators.</summary>
        public const float LevelHeight = 5f;

        /// <summary>Écart entre deux niveaux d'un centre commercial, posés l'un derrière l'autre ; 0 quand tout est de plain-pied.</summary>
        public int LevelDepth { get; internal set; }
        public int Levels => LevelDepth == 0 ? 1 : (Depth + LevelDepth - 1) / LevelDepth;
        public int LevelOf(float y) => LevelDepth == 0 ? 0 : Math.Max(0, Math.Min(Levels - 1, (int)(y / LevelDepth)));

        /// <summary>Tables où il reste une chaise, et ces chaises. Le numéro d'une chaise est son rang ici.</summary>
        public IReadOnlyList<StreetProp> Tables
        {
            get
            {
                if (seats == null) FindSeats();
                return tables;
            }
        }

        public IReadOnlyList<StreetSeat> Seats
        {
            get
            {
                if (seats == null) FindSeats();
                return seats;
            }
        }

        // Cherchées au premier besoin : c'est trop long pour les onze communes au lancement.
        List<StreetProp> tables;
        // Publiée en dernier : les deux villes lisent la même rue, chacune sur son fil.
        volatile List<StreetSeat> seats;
        readonly object seatsLock = new object();

        readonly HouseGrid grid;
        // Le même contenu que grid, en tableau : la recherche de ligne droite l'interroge des milliers de fois.
        readonly bool[] blocked;

        internal StreetMap(string communeId, int width, int depth, MapPoint spawn, Ground baseGround,
            IReadOnlyList<StreetZone> zones, IReadOnlyList<StreetProp> props, IReadOnlyList<StreetPlace> places, IReadOnlyList<Plot> lots = null)
        {
            CommuneId = communeId;
            Width = width;
            Depth = depth;
            Spawn = spawn;
            BaseGround = baseGround;
            Zones = zones;
            Props = props;
            Places = places;
            grid = new HouseGrid(width, depth);
            blocked = new bool[width * depth];
            for (int x = 0; x < width; x++)
                for (int y = 0; y < depth; y++)
                    if (IsSunken(GroundAt(x + 0.5f, y + 0.5f))) Block(x, y);
            foreach (StreetProp prop in props)
            {
                // Pas de pile sur une chaussée ni au fond d'une tranchée.
                if (prop.Deck != null && !prop.Deck.IsSolid)
                {
                    Ground below = GroundAt(prop.X, prop.Y);
                    prop.Deck.HasPier = below != Ground.Tarmac && below != Ground.Trench;
                }
                Block(prop);
            }
            // La porte d'un magasin est ouverte, mais on ne sort que par « Sortie » : le seuil est fermé sur toute la largeur.
            foreach (StreetPlace place in places)
                if (place.Use == PlaceUse.LeaveShop)
                    for (int x = 0; x < width; x++)
                        for (int back = 2; back <= 3; back++)
                            if ((int)place.Entrance.Y - back >= 0) Block(x, (int)place.Entrance.Y - back);
            // Les parcelles d'une cité sont clôturées, bâties ou non.
            if (lots != null)
                foreach (Plot lot in lots)
                    if (lot.Width > 0f) Block(new StreetProp { X = lot.X, Y = lot.Y, Yaw = lot.Yaw }, lot.Width, lot.Depth);
        }

        // Position des trois chaises du modèle « tablee », vues depuis la table.
        static readonly MapPoint[] Chairs = { new MapPoint(-0.85f, 0f), new MapPoint(0.85f, 0f), new MapPoint(0f, 0.85f) };

        void FindSeats()
        {
            lock (seatsLock)
                if (seats == null) SearchSeats();
        }

        void SearchSeats()
        {
            var foundSeats = new List<StreetSeat>();
            var foundTables = new List<StreetProp>();
            foreach (StreetProp table in Props)
            {
                if (table.Model != "tablee") continue;
                bool isUsed = false;
                foreach (MapPoint chair in Chairs)
                {
                    MapPoint way = table.ToWorld(chair);
                    var place = new MapPoint(table.X + way.X, table.Y + way.Y);
                    if (IsTaken(place) || !FindAccess(place, way, out MapPoint access)) continue;
                    foundSeats.Add(new StreetSeat { Table = foundTables.Count, Place = place, Facing = new MapPoint(-way.X, -way.Y), Access = access });
                    isUsed = true;
                }
                if (isUsed) foundTables.Add(table);
            }
            tables = foundTables;
            seats = foundSeats;
        }

        /// <summary>Un client du décor occupe déjà la chaise.</summary>
        bool IsTaken(MapPoint place)
        {
            foreach (StreetProp prop in Props)
                if ((prop.Model == "assis" || prop.Model == "assise") && Distance(place, new MapPoint(prop.X, prop.Y)) < 0.5f) return true;
            return false;
        }

        /// <summary>Cherche derrière la chaise, puis un peu de chaque côté, un point relié au reste de la rue.</summary>
        bool FindAccess(MapPoint place, MapPoint way, out MapPoint access)
        {
            float length = Distance(way, new MapPoint(0f, 0f));
            float x = way.X / length, y = way.Y / length;
            for (float back = 0.4f; back <= 2f; back += 0.4f)
                foreach (float side in new[] { 0f, 0.8f, -0.8f, 1.6f, -1.6f })
                {
                    access = new MapPoint(place.X + x * back - y * side, place.Y + y * back + x * side);
                    if (IsFree(access) && FindPath(access, Spawn) != null) return true;
                }
            access = place;
            return false;
        }

        /// <summary>La chaise d'une table la plus proche d'un point, parmi celles que « isFree » accepte ; -1 s'il n'y en a pas.</summary>
        public int NearestSeat(MapPoint point, float reach, Func<int, bool> isFree)
        {
            int best = -1;
            for (int i = 0; i < Seats.Count; i++)
            {
                float distance = Distance(point, Seats[i].Place);
                if (distance >= reach || !isFree(i)) continue;
                best = i;
                reach = distance;
            }
            return best;
        }

        /// <summary>Les endroits où l'on échappe aux regards si l'on ne bouge plus.</summary>
        static readonly HashSet<string> Shelters = new HashSet<string>
        {
            "maquis", "cour", "concession", "concession_0", "concession_1", "concession_2", "concession_3", "halle", "garbadrome", "etals_vivres", "etals_pagnes", "etals_telephones", "buisson", "bambou"
        };

        public bool IsShelter(MapPoint point)
        {
            const float reach = 1.5f;
            foreach (StreetProp prop in Props)
            {
                if (!Shelters.Contains(prop.Model)) continue;
                MapPoint local = prop.ToLocal(point.X, point.Y);
                if (Math.Abs(local.X) < prop.Size.X / 2f + reach && Math.Abs(local.Y) < prop.Size.Y / 2f + reach) return true;
            }
            return false;
        }

        public static bool IsWet(Ground ground) => ground == Ground.Water || ground == Ground.Pool;

        /// <summary>Plus bas que la rue : on n'y marche pas.</summary>
        public static bool IsSunken(Ground ground) => IsWet(ground) || ground == Ground.Trench || ground == Ground.Atrium;

        /// <summary>Le plan d'une commune, d'un quartier ou d'une cité.</summary>
        public static StreetMap Of(string communeId) => Area.IsArea(communeId) ? AreaPlans.Of(communeId) : StoreInteriors.IsStore(communeId) ? StoreInteriors.Of(communeId) : Workplace.Inside(communeId) is { IsHotel: true } hotel ? HotelPlans.Of(hotel.Id, hotel.OwnerOf(communeId)) : StreetPlans.Of(Workplace.Inside(communeId)?.Id ?? communeId);

        void Block(StreetProp prop)
        {
            PropSize size = prop.Size;
            if (size.BlockX > 0f) Block(prop, size.BlockX, size.BlockY);
            foreach (PropPart part in StreetModels.PartsOf(prop.Model))
            {
                MapPoint way = prop.ToWorld(new MapPoint(part.X, part.Y));
                Block(new StreetProp { X = prop.X + way.X, Y = prop.Y + way.Y, Yaw = prop.Yaw }, part.Width, part.Depth);
            }
        }

        void Block(StreetProp prop, float width, float depth)
        {
            foreach (Cell cell in CellsUnder(prop, width, depth)) Block(cell.X, cell.Y);
        }

        /// <summary>Les cases que couvre un objet. Un muret plus fin compte pour ThinnestWall : posé entre deux cases, il ne fermerait ni l'une ni l'autre.</summary>
        IEnumerable<Cell> CellsUnder(StreetProp prop, float width, float depth)
        {
            // De biais, le coin d'une case s'enfonce plus loin dans une façade que son côté.
            double angle = prop.Yaw * Math.PI / 180;
            float margin = Math.Min(width, depth) < Building ? Margin : Margin + (float)(Math.Abs(Math.Cos(angle)) + Math.Abs(Math.Sin(angle)) - 1) / 2f;
            float halfWidth = Math.Max(width, ThinnestWall) / 2f + margin, halfDepth = Math.Max(depth, ThinnestWall) / 2f + margin;
            int reach = (int)Math.Ceiling(halfWidth + halfDepth + 1f);
            for (int x = Math.Max(0, (int)prop.X - reach); x < Math.Min(Width, prop.X + reach); x++)
                for (int y = Math.Max(0, (int)prop.Y - reach); y < Math.Min(Depth, prop.Y + reach); y++)
                {
                    MapPoint local = prop.ToLocal(x + 0.5f, y + 0.5f);
                    // Un tronc planté au coin de quatre cases ferme au moins la sienne. Un habitant du décor, non : il se tient parfois devant une porte.
                    bool isUnder = !StreetModels.IsPerson(prop.Model) && x == (int)Math.Floor(prop.X) && y == (int)Math.Floor(prop.Y);
                    if (isUnder || Math.Abs(local.X) < halfWidth && Math.Abs(local.Y) < halfDepth) yield return new Cell(x, y);
                }
        }

        void Block(int x, int y)
        {
            grid.SetBlocked(new Cell(x, y), true);
            blocked[x + y * Width] = true;
        }

        /// <summary>Le sol en un point, y compris hors du plan. La dernière zone posée l'emporte.</summary>
        public Ground GroundAt(float x, float y) => GroundAt(x, y, true);

        /// <param name="withRounds">Faux pour le sol qui se trouve sous les disques.</param>
        public Ground GroundAt(float x, float y, bool withRounds)
        {
            x = Math.Max(0f, Math.Min(Width - 0.001f, x));
            y = Math.Max(0f, Math.Min(Depth - 0.001f, y));
            for (int i = Zones.Count - 1; i >= 0; i--)
                if ((withRounds || !Zones[i].IsRound) && Zones[i].Contains(x, y)) return Zones[i].Ground;
            return BaseGround;
        }

        public bool IsFree(MapPoint p)
        {
            int x = (int)Math.Floor(p.X), y = (int)Math.Floor(p.Y);
            return x >= 0 && y >= 0 && x < Width && y < Depth && !blocked[x + y * Width];
        }

        /// <summary>L'endroit libre le plus proche, à moins de huit mètres ; le même point si tout est fermé.</summary>
        public MapPoint FreeNear(MapPoint place)
        {
            for (float reach = 0f; reach <= 8f; reach += 0.5f)
                for (int i = 0; i < 16; i++)
                {
                    double angle = Math.PI * i / 8.0;
                    var point = new MapPoint(place.X + reach * (float)Math.Cos(angle), place.Y + reach * (float)Math.Sin(angle));
                    if (IsFree(point)) return point;
                }
            return place;
        }

        /// <summary>Une place libre près de l'arrivée, pour ne pas empiler les joueurs.</summary>
        public MapPoint FreeSpot(int seed)
        {
            for (int i = 0; i < 20; i++, seed = (seed * 31 + 7) & int.MaxValue)
            {
                var point = new MapPoint(Spawn.X + seed % 60 / 10f - 3f, Spawn.Y + seed / 60 % 30 / 10f - 1.5f);
                if (IsFree(point) && FindPath(point, Spawn) != null) return point;
            }
            return Spawn;
        }

        static Cell CellOf(MapPoint p) => new Cell((int)Math.Floor(p.X), (int)Math.Floor(p.Y));
        static MapPoint CenterOf(Cell c) => new MapPoint(c.X + 0.5f, c.Y + 0.5f);

        public static float Distance(MapPoint a, MapPoint b)
        {
            float x = a.X - b.X, y = a.Y - b.Y;
            return (float)Math.Sqrt(x * x + y * y);
        }

        /// <summary>Trajet qui contourne les obstacles, ou null si la destination est inaccessible.</summary>
        /// <param name="cars">Voitures à l'arrêt, à contourner aussi quand c'est possible.</param>
        public MapPoint[] FindPath(MapPoint from, MapPoint to, IReadOnlyList<ParkedCar> cars = null)
        {
            if (float.IsNaN(to.X) || float.IsNaN(to.Y) || !IsFree(to)) return null;
            if (cars != null && cars.Count > 0)
            {
                HashSet<Cell> closed = CellsUnder(cars);
                // Une voiture mal garée ne doit enfermer personne : sans détour possible, on fait comme si elle n'était pas là.
                MapPoint[] around = closed.Contains(CellOf(to)) ? null : FindPath(from, to, closed);
                if (around != null) return around;
            }
            return FindPath(from, to, (HashSet<Cell>)null);
        }

        MapPoint[] FindPath(MapPoint from, MapPoint to, HashSet<Cell> closed)
        {
            Predicate<MapPoint> isOpen = OpenBut(closed);
            bool IsOpen(MapPoint p) => isOpen(p);
            to = AwayFromWalls(to, IsOpen);
            if (HasRoom(IsOpen, from, to)) return new[] { from, to };
            List<Cell> cells = Pathfinder.Find(grid, CellOf(from), new[] { CellOf(to) }, closed);
            if (cells == null) return null;
            List<MapPoint> points = Straighten(IsOpen, from, cells);
            points.Add(to);
            return points.ToArray();
        }

        HashSet<Cell> CellsUnder(IReadOnlyList<ParkedCar> cars)
        {
            var closed = new HashSet<Cell>();
            foreach (ParkedCar car in cars) closed.UnionWith(CellsUnder(new StreetProp { X = car.Place.X, Y = car.Place.Y, Yaw = car.Heading }, car.Width, car.Length));
            return closed;
        }

        Predicate<MapPoint> OpenBut(HashSet<Cell> closed) => p => IsFree(p) && (closed == null || !closed.Contains(CellOf(p)));

        /// <summary>Au joystick : tout droit jusqu'à l'obstacle, ou en glissant le long de lui. Le téléphone et le serveur font le même calcul.</summary>
        /// <param name="heading">Le cap, en degrés : 0 vers le nord du plan.</param>
        /// <returns>Le bout de la ligne droite, ou null si l'on est contre un mur.</returns>
        public MapPoint? Stroll(MapPoint from, float heading, float meters, IReadOnlyList<ParkedCar> cars)
        {
            const float step = 0.25f;
            HashSet<Cell> closed = cars == null || cars.Count == 0 ? null : CellsUnder(cars);
            // Une voiture arrêtée sur nous ne nous retient pas.
            if (closed != null && closed.Contains(CellOf(from))) closed = null;
            Predicate<MapPoint> isOpen = OpenBut(closed);
            List<Touch> touches = TouchesAt(from, isOpen);
            foreach (float aside in new[] { 0f, 25f, -25f, 50f, -50f, 72f, -72f })
            {
                MapPoint way = CarState.Direction(heading + aside);
                float wanted = meters * (float)Math.Cos(aside * Math.PI / 180.0), reach = 0f;
                for (float next = step; next <= wanted + 0.001f; next += step)
                {
                    if (!HasRoom(isOpen, new MapPoint(from.X + way.X * reach, from.Y + way.Y * reach), new MapPoint(from.X + way.X * next, from.Y + way.Y * next), touches)) break;
                    reach = next;
                }
                if (reach >= step * 2f) return new MapPoint(from.X + way.X * reach, from.Y + way.Y * reach);
            }
            return null;
        }

        /// <summary>Une case fermée que l'épaule touche déjà au départ, et à quelle distance elle est.</summary>
        struct Touch
        {
            public Cell Cell;
            public float Meters;
        }

        /// <summary>
        /// En descendant de voiture ou en quittant une table, on peut avoir une épaule dans un mur : ce mur-là ne doit pas retenir le joueur,
        /// tant qu'il ne s'en approche pas davantage. Sans cela, il reste coincé sur place.
        /// </summary>
        static List<Touch> TouchesAt(MapPoint from, Predicate<MapPoint> isOpen)
        {
            var touches = new List<Touch>();
            for (int x = (int)Math.Floor(from.X - Shoulder); x <= (int)Math.Floor(from.X + Shoulder); x++)
                for (int y = (int)Math.Floor(from.Y - Shoulder); y <= (int)Math.Floor(from.Y + Shoulder); y++)
                {
                    var cell = new Cell(x, y);
                    if (!isOpen(CenterOf(cell))) touches.Add(new Touch { Cell = cell, Meters = Gap(from, cell) });
                }
            return touches;
        }

        static float Gap(MapPoint p, Cell cell) => Distance(p, new MapPoint(Math.Max(cell.X, Math.Min(cell.X + 1f, p.X)), Math.Max(cell.Y, Math.Min(cell.Y + 1f, p.Y))));

        /// <summary>L'endroit libre le plus proche d'où l'on peut encore aller partout.</summary>
        public MapPoint WayOut(MapPoint place)
        {
            MapPoint near = FreeNear(place);
            return IsFree(near) && FindPath(near, Spawn) != null ? near : Spawn;
        }

        /// <summary>Vrai si aucun mur ne sépare ces deux points. Les épaules ne comptent pas : au ras d'un coin, un centimètre d'écart ne doit pas renvoyer le joueur en arrière.</summary>
        public bool CanStep(MapPoint from, MapPoint to)
        {
            int steps = Math.Max(1, (int)(Distance(from, to) / 0.05f));
            for (int i = 1; i <= steps; i++)
                if (!IsFree(new MapPoint(from.X + (to.X - from.X) * i / steps, from.Y + (to.Y - from.Y) * i / steps))) return false;
            return true;
        }

        /// <summary>On coupe au plus droit, sans raser les obstacles : seuls les vrais virages restent.</summary>
        /// <returns>Le départ et les virages, sans l'arrivée, qui est dans la dernière case.</returns>
        internal static List<MapPoint> Straighten(Predicate<MapPoint> isOpen, MapPoint from, List<Cell> cells)
        {
            var points = new List<MapPoint> { from };
            MapPoint previous = from;
            foreach (Cell cell in cells)
            {
                MapPoint next = CenterOf(cell), last = points[points.Count - 1];
                if (!HasRoom(isOpen, last, next) && Distance(last, previous) > 0f) points.Add(previous);
                previous = next;
            }
            if (Distance(points[points.Count - 1], previous) > 0f) points.Add(previous);
            return points;
        }

        /// <summary>Un point touché contre un mur : on s'arrête à une épaule de lui.</summary>
        static MapPoint AwayFromWalls(MapPoint p, Predicate<MapPoint> isOpen)
        {
            float left = (float)Math.Floor(p.X), low = (float)Math.Floor(p.Y), x = p.X, y = p.Y;
            if (!isOpen(new MapPoint(left - 0.5f, low + 0.5f))) x = Math.Max(x, left + Shoulder);
            if (!isOpen(new MapPoint(left + 1.5f, low + 0.5f))) x = Math.Min(x, left + 1f - Shoulder);
            if (!isOpen(new MapPoint(left + 0.5f, low - 0.5f))) y = Math.Max(y, low + Shoulder);
            if (!isOpen(new MapPoint(left + 0.5f, low + 1.5f))) y = Math.Min(y, low + 1f - Shoulder);
            return new MapPoint(x, y);
        }

        /// <summary>Vrai si l'on passe tout droit, épaules comprises.</summary>
        internal static bool HasRoom(Predicate<MapPoint> isOpen, MapPoint a, MapPoint b) => HasRoom(isOpen, a, b, null);

        static bool HasRoom(Predicate<MapPoint> isOpen, MapPoint a, MapPoint b, List<Touch> touches)
        {
            float length = Distance(a, b);
            if (length < 0.001f) return isOpen(b);
            float sideX = (b.Y - a.Y) / length * Shoulder, sideY = (a.X - b.X) / length * Shoulder;
            int steps = Math.Max(1, (int)(length / 0.05f));
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, x = a.X + (b.X - a.X) * t, y = a.Y + (b.Y - a.Y) * t;
                var middle = new MapPoint(x, y);
                if (!isOpen(middle) || !HasShoulder(new MapPoint(x + sideX, y + sideY)) || !HasShoulder(new MapPoint(x - sideX, y - sideY))) return false;

                bool HasShoulder(MapPoint shoulder)
                {
                    if (isOpen(shoulder)) return true;
                    if (touches == null) return false;
                    Cell cell = CellOf(shoulder);
                    foreach (Touch touch in touches)
                        if (touch.Cell.Equals(cell)) return Gap(middle, cell) >= touch.Meters - 0.005f;
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>Une voiture à l'arrêt, que les marcheurs contournent.</summary>
    public struct ParkedCar
    {
        public MapPoint Place;
        public float Heading, Width, Length;
    }
}
