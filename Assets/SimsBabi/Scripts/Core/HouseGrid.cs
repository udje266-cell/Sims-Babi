using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y) { X = x; Y = y; }

        public int DistanceTo(Cell o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y);
        public bool Equals(Cell o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is Cell c && Equals(c);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X}, {Y})";
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);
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

        public WallEdge(int x, int y, bool vertical) { X = x; Y = y; Vertical = vertical; }

        public Cell SideA => new Cell(X, Y);
        public Cell SideB => Vertical ? new Cell(X + 1, Y) : new Cell(X, Y + 1);

        /// <summary>Bord séparant deux cases voisines.</summary>
        public static WallEdge Between(Cell a, Cell b)
        {
            if (a.DistanceTo(b) != 1) throw new ArgumentException("Les cases doivent être voisines.");
            return new WallEdge(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), a.Y == b.Y);
        }

        public bool Equals(WallEdge o) => X == o.X && Y == o.Y && Vertical == o.Vertical;
        public override bool Equals(object obj) => obj is WallEdge w && Equals(w);
        public override int GetHashCode() => (((X * 397) ^ Y) * 397) ^ (Vertical ? 1 : 0);
    }

    /// <summary>Terrain quadrillé : cases occupées par les meubles et murs entre les cases.</summary>
    public sealed class HouseGrid
    {
        public static readonly Cell[] Directions =
            { new Cell(1, 0), new Cell(-1, 0), new Cell(0, 1), new Cell(0, -1) };

        readonly HashSet<Cell> blocked = new HashSet<Cell>();
        readonly HashSet<WallEdge> walls = new HashSet<WallEdge>();
        readonly HashSet<Cell> indoor = new HashSet<Cell>();

        public int Width { get; }
        public int Height { get; }

        /// <summary>Augmente à chaque changement, pour savoir quand recalculer un trajet.</summary>
        public int Version { get; private set; }

        public IReadOnlyCollection<WallEdge> Walls => walls;

        public HouseGrid(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Taille de terrain invalide.");
            Width = width;
            Height = height;
        }

        public bool Contains(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;
        public bool Contains(WallEdge w) => Contains(w.SideA) || Contains(w.SideB);
        public bool IsFree(Cell c) => Contains(c) && !blocked.Contains(c);
        public bool IsIndoor(Cell c) => indoor.Contains(c);
        public void SetIndoor(Cell c) => indoor.Add(c);
        public bool HasWall(WallEdge w) => walls.Contains(w);
        public bool HasWallBetween(Cell a, Cell b) => walls.Contains(WallEdge.Between(a, b));
        public bool CanStep(Cell from, Cell to) => IsFree(to) && !HasWallBetween(from, to);

        public void SetBlocked(Cell c, bool value)
        {
            if (value ? blocked.Add(c) : blocked.Remove(c)) Version++;
        }

        public void SetWall(WallEdge w, bool present)
        {
            if (!Contains(w)) throw new ArgumentOutOfRangeException(nameof(w));
            if (present ? walls.Add(w) : walls.Remove(w)) Version++;
        }
    }
}
