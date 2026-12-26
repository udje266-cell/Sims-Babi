using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum UsePose { Stand, Sit, Lie }

    /// <summary>Modèle de meuble du catalogue.</summary>
    public sealed class FurnitureDefinition
    {
        public string Id;
        public string Name;
        public string ActionLabel;
        public int Price;
        public int Width = 1;
        public int Depth = 1;
        public UsePose Pose = UsePose.Stand;

        /// <summary>Besoin comblé, ou null pour un meuble de travail.</summary>
        public NeedType? Need;
        public float GainPerHour;
        public int CostPerUse;
        public int IncomePerHour;

        public int ResaleValue => Price * 7 / 10;
    }

    public static class FurnitureCatalog
    {
        public static readonly IReadOnlyList<FurnitureDefinition> All = new[]
        {
            new FurnitureDefinition { Id = "bed", Name = "Lit", ActionLabel = "Dort", Price = 60000,
                Width = 1, Depth = 2, Pose = UsePose.Lie, Need = NeedType.Energy, GainPerHour = 18f },
            new FurnitureDefinition { Id = "fridge", Name = "Frigo", ActionLabel = "Mange", Price = 90000,
                Need = NeedType.Hunger, GainPerHour = 130f, CostPerUse = 1000 },
            new FurnitureDefinition { Id = "toilet", Name = "WC", ActionLabel = "Est aux toilettes", Price = 30000,
                Pose = UsePose.Sit, Need = NeedType.Bladder, GainPerHour = 500f },
            new FurnitureDefinition { Id = "shower", Name = "Douche", ActionLabel = "Se douche", Price = 45000,
                Need = NeedType.Hygiene, GainPerHour = 220f },
            new FurnitureDefinition { Id = "sofa", Name = "Canapé", ActionLabel = "Se détend", Price = 80000,
                Width = 2, Pose = UsePose.Sit, Need = NeedType.Fun, GainPerHour = 45f },
            new FurnitureDefinition { Id = "phone", Name = "Téléphone", ActionLabel = "Téléphone", Price = 15000,
                Need = NeedType.Social, GainPerHour = 60f },
            new FurnitureDefinition { Id = "desk", Name = "Bureau", ActionLabel = "Travaille", Price = 70000,
                Width = 2, IncomePerHour = 2500 },
        };

        public static FurnitureDefinition Get(string id)
        {
            foreach (FurnitureDefinition d in All)
                if (d.Id == id) return d;
            throw new KeyNotFoundException($"Meuble inconnu : {id}");
        }
    }

    /// <summary>Meuble posé. Rotation en quarts de tour horaires ; à 0, l'avant regarde vers -Y.</summary>
    public sealed class Furniture
    {
        static readonly Cell[] Fronts =
            { new Cell(0, -1), new Cell(-1, 0), new Cell(0, 1), new Cell(1, 0) };

        public FurnitureDefinition Definition { get; }
        public Cell Origin { get; }
        public int Rotation { get; }
        public SimAgent User { get; internal set; }

        public Furniture(FurnitureDefinition definition, Cell origin, int rotation)
        {
            Definition = definition;
            Origin = origin;
            Rotation = ((rotation % 4) + 4) % 4;
        }

        public Cell Front => Fronts[Rotation];
        public int SizeX => Rotation % 2 == 0 ? Definition.Width : Definition.Depth;
        public int SizeY => Rotation % 2 == 0 ? Definition.Depth : Definition.Width;

        public IEnumerable<Cell> Cells
        {
            get
            {
                for (int x = 0; x < SizeX; x++)
                    for (int y = 0; y < SizeY; y++)
                        yield return new Cell(Origin.X + x, Origin.Y + y);
            }
        }

        public bool Covers(Cell c) =>
            c.X >= Origin.X && c.Y >= Origin.Y && c.X < Origin.X + SizeX && c.Y < Origin.Y + SizeY;

        /// <summary>Cases libres devant le meuble, d'où un habitant peut l'utiliser.</summary>
        public List<Cell> AccessCells(HouseGrid grid)
        {
            var result = new List<Cell>();
            foreach (Cell c in Cells)
            {
                Cell access = c + Front;
                if (!Covers(access) && grid.CanStep(c, access)) result.Add(access);
            }
            return result;
        }
    }
}
