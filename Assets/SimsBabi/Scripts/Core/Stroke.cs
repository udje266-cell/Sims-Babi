using System;
using System.Globalization;

namespace SimsBabi.Core
{
    public enum EditTool : byte { Room, Wall, Break, Door, Window, Floor, Paint, Roof }

    /// <summary>
    /// Un geste de l'éditeur, du téléphone au serveur. Room, Floor et Paint parlent de cases ;
    /// Wall, Break, Door et Window vont d'un coin de case à un autre. Le coin (x, y) est en bas à gauche de la case (x, y). Un geste reste sur un niveau.
    /// </summary>
    public readonly struct Stroke
    {
        public readonly EditTool Tool;
        public readonly int Style;
        public readonly Cell From, To;

        public Stroke(EditTool tool, int style, Cell from, Cell to)
        {
            Tool = tool;
            Style = style;
            From = from;
            To = to;
        }

        public static Stroke At(EditTool tool, int style, Cell cell) => new Stroke(tool, style, cell, cell);

        /// <summary>Un geste sur un seul pan de mur.</summary>
        public static Stroke On(EditTool tool, int style, WallEdge edge)
        {
            var end = new Cell(edge.X + 1, edge.Y + 1, edge.Level);
            return new Stroke(tool, style, edge.Vertical ? new Cell(end.X, edge.Y, edge.Level) : new Cell(edge.X, end.Y, edge.Level), end);
        }

        public override string ToString() => $"{(int)Tool} {Style} {From.X} {From.Y} {To.X} {To.Y} {From.Level}";

        public static bool TryParse(string text, out Stroke stroke)
        {
            stroke = default;
            string[] parts = text.Split(' ');
            var numbers = new int[7];
            if (parts.Length != numbers.Length) return false;
            for (int i = 0; i < numbers.Length; i++)
                if (!int.TryParse(parts[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out numbers[i]) || Math.Abs(numbers[i]) > 99) return false;
            if (numbers[0] < 0 || numbers[0] > (int)EditTool.Roof || numbers[1] < 0) return false;
            stroke = new Stroke((EditTool)numbers[0], numbers[1], new Cell(numbers[2], numbers[3], numbers[6]), new Cell(numbers[4], numbers[5], numbers[6]));
            return true;
        }
    }

    /// <summary>Un choix du catalogue de construction : une porte, un sol, une peinture ou un toit.</summary>
    public sealed class Finish
    {
        public readonly string Name;

        /// <summary>Prix d'une porte, d'une fenêtre, d'une case de sol ou de toit, ou d'un pan de mur peint.</summary>
        public readonly int Price;

        Finish(string name, int price)
        {
            Name = name;
            Price = price;
        }

        public static readonly Finish[] Doors = { new Finish("Bois", 15000), new Finish("Métal", 20000), new Finish("Vitrée", 30000) };
        public static readonly Finish[] Windows = { new Finish("Antivol", 20000), new Finish("Simple", 15000), new Finish("Baie vitrée", 45000) };
        public static readonly Finish[] Floors =
        {
            new Finish("Carrelage", 3000), new Finish("Ciment", 1000), new Finish("Granito", 4000), new Finish("Carreaux bleus", 4500), new Finish("Terre cuite", 3500), new Finish("Parquet", 7000), new Finish("Terrasse", 5000), new Finish("Marbre", 25000)
        };

        /// <summary>Rang du sol de terrasse : on ne met pas de toit dessus.</summary>
        public const byte Deck = 6;
        public const byte Granito = 2, Parquet = 5, Marble = 7;

        /// <summary>La première peinture est celle de la commune.</summary>
        public static readonly Finish[] Paints =
        {
            new Finish("D'origine", 500), new Finish("Blanc", 500), new Finish("Sable", 500), new Finish("Jaune", 500), new Finish("Pêche", 500), new Finish("Terracotta", 500),
            new Finish("Rose", 500), new Finish("Vert d'eau", 500), new Finish("Vert", 500), new Finish("Bleu clair", 500), new Finish("Bleu nuit", 500), new Finish("Gris", 500)
        };
        public static readonly Finish[] Roofs = { new Finish("Tôle grise", 3000), new Finish("Tôle rouge", 3500), new Finish("Tuiles", 7000), new Finish("Dalle", 9000) };
        static readonly Finish[] None = { };

        /// <summary>Les choix d'un outil, vide s'il n'en a pas.</summary>
        public static Finish[] Of(EditTool tool)
        {
            switch (tool)
            {
                case EditTool.Room:
                case EditTool.Floor: return Floors;
                case EditTool.Door: return Doors;
                case EditTool.Window: return Windows;
                case EditTool.Paint: return Paints;
                case EditTool.Roof: return Roofs;
                default: return None;
            }
        }
    }
}
