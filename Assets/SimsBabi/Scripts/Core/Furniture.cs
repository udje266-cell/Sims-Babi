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

        /// <summary>Besoin comblé, ou null pour un meuble de travail ou de décor.</summary>
        public NeedType? Need;
        public float GainPerHour;

        /// <summary>Gain maximal par utilisation.</summary>
        public float MaxGain = Needs.Max;
        public int IncomePerHour;

        public bool UsesProvision;
        public bool UsesGas;
        public bool NeedsPower;

        /// <summary>Entretien par mois, ajouté aux factures.</summary>
        public int Upkeep;

        /// <summary>Points d'ambiance ajoutés à la maison.</summary>
        public int Decor;

        /// <summary>Nombre de personnes qui s'en servent en même temps.</summary>
        public int Seats = 1;

        /// <summary>Lit et douche : un ami demande avant de s'en servir.</summary>
        public bool IsPrivate => Need == NeedType.Energy || Need == NeedType.Hygiene;

        public bool IsPool => Upkeep > 0;

        public bool IsUsable => Need.HasValue || IncomePerHour > 0;

        public int ResaleValue => Price * 7 / 10;
    }

    public static class FurnitureCatalog
    {
        public static readonly IReadOnlyList<FurnitureDefinition> All = new[]
        {
            new FurnitureDefinition { Id = "bed", Name = "Lit simple", ActionLabel = "Dort", Price = 60000,
                Depth = 2, Pose = UsePose.Lie, Need = NeedType.Energy, GainPerHour = 16f },
            new FurnitureDefinition { Id = "bigbed", Name = "Grand lit", ActionLabel = "Dort", Price = 180000,
                Width = 2, Depth = 2, Pose = UsePose.Lie, Need = NeedType.Energy, GainPerHour = 22f, Decor = 1 },
            new FurnitureDefinition { Id = "stove", Name = "Cuisinière à gaz", ActionLabel = "Cuisine et mange", Price = 45000,
                Need = NeedType.Hunger, GainPerHour = 90f, UsesProvision = true, UsesGas = true },
            new FurnitureDefinition { Id = "fridge", Name = "Frigo", ActionLabel = "Grignote", Price = 130000,
                Need = NeedType.Hunger, GainPerHour = 150f, MaxGain = 35f, UsesProvision = true, NeedsPower = true },
            new FurnitureDefinition { Id = "toilet", Name = "WC", ActionLabel = "Est aux toilettes", Price = 30000,
                Pose = UsePose.Sit, Need = NeedType.Bladder, GainPerHour = 500f },
            new FurnitureDefinition { Id = "shower", Name = "Douche", ActionLabel = "Se douche", Price = 45000,
                Need = NeedType.Hygiene, GainPerHour = 220f },
            new FurnitureDefinition { Id = "sofa", Name = "Canapé", ActionLabel = "Se détend", Price = 90000,
                Width = 2, Seats = 2, Pose = UsePose.Sit, Need = NeedType.Fun, GainPerHour = 25f, Decor = 1 },
            new FurnitureDefinition { Id = "tv", Name = "Télé", ActionLabel = "Regarde la télé", Price = 95000,
                Width = 2, Seats = 2, Need = NeedType.Fun, GainPerHour = 45f, NeedsPower = true },
            new FurnitureDefinition { Id = "radio", Name = "Radio", ActionLabel = "Danse le coupé-décalé", Price = 20000,
                Need = NeedType.Fun, GainPerHour = 35f, NeedsPower = true },
            new FurnitureDefinition { Id = "desk", Name = "Bureau et ordi", ActionLabel = "Travaille en ligne", Price = 220000,
                Width = 2, Pose = UsePose.Sit, IncomePerHour = 1000, NeedsPower = true },
            new FurnitureDefinition { Id = "fan", Name = "Ventilateur", Price = 25000, NeedsPower = true, Decor = 1 },
            new FurnitureDefinition { Id = "table", Name = "Table et chaises", Price = 40000, Width = 2, Decor = 2 },
            new FurnitureDefinition { Id = "plant", Name = "Plante", Price = 8000, Decor = 1 },
            new FurnitureDefinition { Id = "lamp", Name = "Lampadaire", Price = 15000, NeedsPower = true, Decor = 1 },
        };

        /// <summary>Construit avec la maison : ne s'achète pas au catalogue et ne se déplace pas.</summary>
        public static readonly IReadOnlyList<FurnitureDefinition> Fixtures = new[]
        {
            new FurnitureDefinition { Id = "pool", Name = "Grande piscine", ActionLabel = "Se baigne", Width = 4, Depth = 6, Seats = 4,
                Need = NeedType.Fun, GainPerHour = 80f, Upkeep = 60000, Decor = 5 },
            new FurnitureDefinition { Id = "small_pool", Name = "Piscine", ActionLabel = "Se baigne", Width = 3, Depth = 4, Seats = 3,
                Need = NeedType.Fun, GainPerHour = 65f, Upkeep = 40000, Decor = 3 },
        };

        public static FurnitureDefinition Get(string id)
        {
            foreach (FurnitureDefinition d in All)
                if (d.Id == id) return d;
            foreach (FurnitureDefinition d in Fixtures)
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
        readonly List<SimAgent> users = new List<SimAgent>();

        /// <summary>Vrai si toutes les places sont prises, ou réservées par quelqu'un qui arrive.</summary>
        public bool IsFull => users.Count >= Definition.Seats;
        public bool IsUsedBy(SimAgent sim) => users.Contains(sim);

        /// <summary>Fourni avec le logement : ne peut pas être vendu.</summary>
        public bool Included { get; }

        public Furniture(FurnitureDefinition definition, Cell origin, int rotation, bool included = false)
        {
            Included = included;
            Definition = definition;
            Origin = origin;
            Rotation = ((rotation % 4) + 4) % 4;
        }

        internal void Reserve(SimAgent sim) => users.Add(sim);
        internal void Release(SimAgent sim) => users.Remove(sim);

        public Cell Front => Fronts[Rotation];
        public int SizeX => Rotation % 2 == 0 ? Definition.Width : Definition.Depth;
        public int SizeY => Rotation % 2 == 0 ? Definition.Depth : Definition.Width;

        public IEnumerable<Cell> Cells
        {
            get
            {
                for (int x = 0; x < SizeX; x++)
                    for (int y = 0; y < SizeY; y++)
                        yield return new Cell(Origin.X + x, Origin.Y + y, Origin.Level);
            }
        }

        public bool Covers(Cell c) =>
            c.Level == Origin.Level && c.X >= Origin.X && c.Y >= Origin.Y && c.X < Origin.X + SizeX && c.Y < Origin.Y + SizeY;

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
