using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        /// <summary>Étage : 0 au sol, 1 et plus au-dessus, -1 au sous-sol.</summary>
        public readonly int Level;

        public Cell(int x, int y, int level = 0) { X = x; Y = y; Level = level; }

        public Cell At(int level) => new Cell(X, Y, level);
        public int DistanceTo(Cell o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y);
        public bool Equals(Cell o) => X == o.X && Y == o.Y && Level == o.Level;
        public override bool Equals(object obj) => obj is Cell c && Equals(c);
        public override int GetHashCode() => (X * 397) ^ Y ^ (Level << 20);
        public override string ToString() => Level == 0 ? $"({X}, {Y})" : $"({X}, {Y}, niveau {Level})";
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y, a.Level + b.Level);
    }

    /// <summary>
    /// Mur posé sur le bord d'une case : bord droit (x+1) si Vertical, bord haut (y+1) sinon.
    /// X ou Y peut valoir -1 pour les murs du bord du terrain.
    /// </summary>
    public readonly struct WallEdge : IEquatable<WallEdge>
    {
        public readonly int X;
        public readonly int Y;
        public readonly bool Vertical;
        public readonly int Level;

        public WallEdge(int x, int y, bool vertical, int level = 0) { X = x; Y = y; Vertical = vertical; Level = level; }

        public Cell SideA => new Cell(X, Y, Level);
        public Cell SideB => Vertical ? new Cell(X + 1, Y, Level) : new Cell(X, Y + 1, Level);

        /// <summary>Bord séparant deux cases voisines.</summary>
        public static WallEdge Between(Cell a, Cell b)
        {
            if (a.DistanceTo(b) != 1 || a.Level != b.Level) throw new ArgumentException("Les cases doivent être voisines.");
            return new WallEdge(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), a.Y == b.Y, a.Level);
        }

        public bool Equals(WallEdge o) => X == o.X && Y == o.Y && Vertical == o.Vertical && Level == o.Level;
        public override bool Equals(object obj) => obj is WallEdge w && Equals(w);
        public override int GetHashCode() => (((X * 397) ^ Y) * 397) ^ (Vertical ? 1 : 0) ^ (Level << 20);
    }

    /// <summary>Rail : le garde-corps d'une terrasse, à l'étage.</summary>
    public enum WallKind : byte { Plain, Door, Window, Rail }

    /// <summary>L'aspect d'un mur : ouverture, modèle de cette ouverture, et peinture de chaque côté (0 = celle d'origine).</summary>
    public readonly struct WallLook : IEquatable<WallLook>
    {
        public readonly WallKind Kind;
        public readonly byte Style, PaintA, PaintB;

        public WallLook(WallKind kind, byte style, byte paintA, byte paintB)
        {
            Kind = kind;
            Style = style;
            PaintA = paintA;
            PaintB = paintB;
        }

        public WallLook With(WallKind kind, byte style) => new WallLook(kind, style, PaintA, PaintB);
        public bool Equals(WallLook o) => Kind == o.Kind && Style == o.Style && PaintA == o.PaintA && PaintB == o.PaintB;
        public override bool Equals(object obj) => obj is WallLook look && Equals(look);
        public override int GetHashCode() => (int)Kind | Style << 4 | PaintA << 8 | PaintB << 16;
    }

    /// <summary>
    /// Terrain quadrillé : cases occupées par les meubles et murs entre les cases. Tous les niveaux sont dans la même grille ;
    /// les escaliers et les ascenseurs relient une case à celle d'un autre niveau.
    /// </summary>
    public sealed class HouseGrid
    {
        public const int DeepestLevel = -1, TopLevel = 2;

        public static readonly Cell[] Directions =
            { new Cell(1, 0), new Cell(-1, 0), new Cell(0, 1), new Cell(0, -1) };

        readonly HashSet<Cell> blocked = new HashSet<Cell>();
        readonly Dictionary<WallEdge, WallLook> walls = new Dictionary<WallEdge, WallLook>();

        /// <summary>Le sol de chaque case couverte. Une case qui a un sol fait partie de la maison.</summary>
        readonly Dictionary<Cell, byte> floors = new Dictionary<Cell, byte>();

        /// <summary>Passages d'un niveau à l'autre, dans les deux sens. Ils ne s'enregistrent pas : le meuble qui les ouvre les remet.</summary>
        readonly Dictionary<Cell, Cell> links = new Dictionary<Cell, Cell>();

        /// <summary>Marches ou trémie de l'escalier, et arrêts de l'ascenseur. Eux non plus ne s'enregistrent pas : HomeTemplate.AddPassages les remet.</summary>
        readonly HashSet<Cell> wells = new HashSet<Cell>();
        readonly List<Cell> lift = new List<Cell>();

        /// <summary>Niveaux construits, du sous-sol au dernier étage.</summary>
        public int LowestLevel { get; set; }
        public int HighestLevel { get; set; }

        /// <summary>Copie des cases prises par un meuble.</summary>
        public IReadOnlyCollection<Cell> Blocked => new List<Cell>(blocked);

        public int Width { get; }
        public int Height { get; }

        /// <summary>Augmente à chaque changement, pour savoir quand recalculer un trajet.</summary>
        public int Version { get; private set; }

        public IReadOnlyCollection<WallEdge> Walls => walls.Keys;
        public IReadOnlyCollection<Cell> Floors => floors.Keys;

        /// <summary>Rang du toit dans Finish.Roofs.</summary>
        public byte Roof { get; set; }

        /// <summary>Rangs dans Finish.Stairs et Finish.Lifts : les mêmes pour toute la maison.</summary>
        public byte StairStyle { get; set; }
        public byte LiftStyle { get; set; }

        public HouseGrid(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Taille de terrain invalide.");
            Width = width;
            Height = height;
        }

        public bool Contains(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height && c.Level >= DeepestLevel && c.Level <= TopLevel;
        public bool Contains(WallEdge w) => Contains(w.SideA) || Contains(w.SideB);
        public bool HasLevel(int level) => level >= LowestLevel && level <= HighestLevel;

        /// <summary>Une case où l'on peut marcher. Aux autres niveaux, il n'y a rien autour des pièces.</summary>
        public bool IsFree(Cell c) => IsOpen(c) && !blocked.Contains(c);

        /// <summary>Une case du plan, meublée ou non, sans la trémie de l'escalier.</summary>
        public bool IsOpen(Cell c) => Contains(c) && !wells.Contains(c) && (c.Level == 0 || IsIndoor(c));
        public bool IsIndoor(Cell c) => floors.ContainsKey(c);
        public byte FloorOf(Cell c) => floors.TryGetValue(c, out byte style) ? style : (byte)0;

        public void SetFloor(Cell c, byte style)
        {
            if (!Contains(c)) throw new ArgumentOutOfRangeException(nameof(c));
            floors[c] = style;
        }

        public void RemoveFloor(Cell c) => floors.Remove(c);
        public WallLook LookOf(WallEdge w) => walls.TryGetValue(w, out WallLook look) ? look : default;
        public bool IsDoor(WallEdge w) => LookOf(w).Kind == WallKind.Door;
        public bool HasWall(WallEdge w) => walls.ContainsKey(w);
        public bool HasWallBetween(Cell a, Cell b) => HasWall(WallEdge.Between(a, b));

        /// <summary>On passe par les portes, pas à travers les murs.</summary>
        public bool CanStep(Cell from, Cell to) => IsFree(to) && (!HasWallBetween(from, to) || IsDoor(WallEdge.Between(from, to)));

        /// <summary>Les cases où l'on arrive en un pas, escaliers et ascenseurs compris.</summary>
        public IEnumerable<Cell> StepsFrom(Cell from)
        {
            foreach (Cell direction in Directions)
                if (CanStep(from, from + direction)) yield return from + direction;
            foreach (Cell other in LevelsFrom(from)) yield return other;
        }

        /// <summary>Les cases des autres niveaux où mène celle-ci, par l'escalier puis par l'ascenseur.</summary>
        public IEnumerable<Cell> LevelsFrom(Cell from)
        {
            if (links.TryGetValue(from, out Cell other)) yield return other;
            if (IsLiftOn && lift.Contains(from))
                foreach (Cell stop in lift)
                    if (stop != from) yield return stop;
        }

        /// <summary>Le courant fait marcher l'ascenseur ; sans lui, il reste l'escalier.</summary>
        public bool IsLiftOn { get; set; } = true;
        public IReadOnlyDictionary<Cell, Cell> Links => links;
        public IReadOnlyList<Cell> Lift => lift;
        public void AddLift(Cell stop) => lift.Add(stop);

        /// <summary>Case d'où l'on change de niveau : rien ne doit la boucher.</summary>
        public bool IsPassage(Cell c) => links.ContainsKey(c) || lift.Contains(c);

        /// <summary>On n'y pose rien et on ne marche pas dessus.</summary>
        public bool IsWell(Cell c) => wells.Contains(c);
        public void SetWell(Cell c) => wells.Add(c);

        /// <summary>Un toit-terrasse a un sol, mais ni toit ni façade.</summary>
        public bool IsRoom(Cell c) => IsIndoor(c) && FloorOf(c) != Finish.Deck;

        public void Link(Cell a, Cell b)
        {
            links[a] = b;
            links[b] = a;
            Version++;
        }

        public void Unlink(Cell a)
        {
            if (!links.TryGetValue(a, out Cell b)) return;
            links.Remove(a);
            links.Remove(b);
            Version++;
        }

        public void SetBlocked(Cell c, bool value)
        {
            if (value ? blocked.Add(c) : blocked.Remove(c)) Version++;
        }

        public void SetWall(WallEdge w, bool present)
        {
            if (!Contains(w)) throw new ArgumentOutOfRangeException(nameof(w));
            if (!present)
            {
                if (walls.Remove(w)) Version++;
            }
            else if (!walls.ContainsKey(w)) SetWall(w, default(WallLook));
        }

        public void SetWall(WallEdge w, WallLook look)
        {
            if (!Contains(w)) throw new ArgumentOutOfRangeException(nameof(w));
            walls[w] = look;
            Version++;
        }

        /// <summary>Un autre plan prend la place de celui-ci : les trajets en cours sont à recalculer.</summary>
        internal void MarkChangedSince(HouseGrid before) => Version = before.Version + 1;

        /// <summary>Une copie où essayer un changement avant de le faire.</summary>
        public HouseGrid Clone()
        {
            var copy = new HouseGrid(Width, Height) { Roof = Roof, StairStyle = StairStyle, LiftStyle = LiftStyle, LowestLevel = LowestLevel, HighestLevel = HighestLevel };
            foreach (Cell c in blocked) copy.blocked.Add(c);
            foreach (KeyValuePair<WallEdge, WallLook> wall in walls) copy.walls.Add(wall.Key, wall.Value);
            foreach (KeyValuePair<Cell, byte> floor in floors) copy.floors.Add(floor.Key, floor.Value);
            foreach (KeyValuePair<Cell, Cell> link in links) copy.links.Add(link.Key, link.Value);
            foreach (Cell c in wells) copy.wells.Add(c);
            copy.lift.AddRange(lift);
            copy.IsLiftOn = IsLiftOn;
            return copy;
        }
    }
}
