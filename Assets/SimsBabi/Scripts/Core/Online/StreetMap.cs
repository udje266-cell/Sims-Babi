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
        Lift }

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
        const float Margin = 0.3f;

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
        List<StreetSeat> seats;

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
            seats = new List<StreetSeat>();
            tables = new List<StreetProp>();
            foreach (StreetProp table in Props)
            {
                if (table.Model != "tablee") continue;
                bool isUsed = false;
                foreach (MapPoint chair in Chairs)
                {
                    MapPoint way = table.ToWorld(chair);
                    var place = new MapPoint(table.X + way.X, table.Y + way.Y);
                    if (IsTaken(place) || !FindAccess(place, way, out MapPoint access)) continue;
                    seats.Add(new StreetSeat { Table = tables.Count, Place = place, Facing = new MapPoint(-way.X, -way.Y), Access = access });
                    isUsed = true;
                }
                if (isUsed) tables.Add(table);
            }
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
        public static StreetMap Of(string communeId) => Area.IsArea(communeId) ? AreaPlans.Of(communeId) : StoreInteriors.IsStore(communeId) ? StoreInteriors.Of(communeId) : StreetPlans.Of(IsStation(communeId) ? StationId : communeId);

        void Block(StreetProp prop)
        {
            PropSize size = prop.Size;
            if (size.BlockX > 0f) Block(prop, size.BlockX, size.BlockY);
        }

        void Block(StreetProp prop, float width, float depth)
        {
            int reach = (int)Math.Ceiling(width + depth + 1f);
            for (int x = Math.Max(0, (int)prop.X - reach); x < Math.Min(Width, prop.X + reach); x++)
                for (int y = Math.Max(0, (int)prop.Y - reach); y < Math.Min(Depth, prop.Y + reach); y++)
                {
                    MapPoint local = prop.ToLocal(x + 0.5f, y + 0.5f);
                    if (Math.Abs(local.X) < width / 2f + Margin && Math.Abs(local.Y) < depth / 2f + Margin) Block(x, y);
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
        public MapPoint[] FindPath(MapPoint from, MapPoint to)
        {
            if (float.IsNaN(to.X) || float.IsNaN(to.Y) || !IsFree(to)) return null;
            if (IsClear(from, to)) return new[] { from, to };
            List<Cell> cells = Pathfinder.Find(grid, CellOf(from), new[] { CellOf(to) });
            if (cells == null) return null;

            // On coupe au plus droit : seuls les vrais virages restent.
            var points = new List<MapPoint> { from };
            MapPoint previous = from;
            foreach (Cell cell in cells)
            {
                MapPoint next = CenterOf(cell);
                if (!IsClear(points[points.Count - 1], next)) points.Add(previous);
                previous = next;
            }
            if (!IsClear(points[points.Count - 1], to)) points.Add(previous);
            points.Add(to);
            return points.ToArray();
        }

        bool IsClear(MapPoint a, MapPoint b)
        {
            int steps = Math.Max(1, (int)(Distance(a, b) / 0.05f));
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (!IsFree(new MapPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t))) return false;
            }
            return true;
        }
    }
}
