using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum UsePose { Stand, Sit, Lie }

    /// <summary>Modèle de meuble du catalogue.</summary>
    public sealed class FurnitureDefinition
    {
        public string Id;
        string kind;

        /// <summary>Le meuble de base qu'il remplace : un piano de cuisson compte comme une cuisinière.</summary>
        public string Kind { get => kind ?? Id; set => kind = value; }

        /// <summary>Gamme de luxe, à part dans le catalogue. Elle équipe les maisons de luxe meublées.</summary>
        public bool IsLuxury;

        /// <summary>Un tapis : on marche dessus et on pose des meubles dessus.</summary>
        public bool IsFlat;

        /// <summary>Accroché à un mur, dans son dos, ou au plafond : la case reste libre dessous.</summary>
        public bool OnWall, OnCeiling;
        public bool IsHung => OnWall || OnCeiling;

        /// <summary>Tapis, tableau ou lustre : il ne prend pas la place d'un meuble.</summary>
        public bool IsLoose => IsFlat || IsHung;

        /// <summary>Rangement dans la boutique, et marque inventée.</summary>
        public Department Department;
        public string Group, Brand;

        /// <summary>Matière du modèle qui change de couleur, ou null, et ses couleurs en plus de celle d'origine.</summary>
        public string Dye;
        public Shade[] Palette;
        List<Shade> shades;

        /// <summary>Couleurs au choix, celle du modèle en premier. Vide s'il n'y en a qu'une.</summary>
        public IReadOnlyList<Shade> Shades
        {
            get
            {
                if (shades != null) return shades;
                shades = new List<Shade>();
                if (Dye == null) return shades;
                Shade original = Shade.Of(Dye);
                shades.Add(original);
                foreach (Shade shade in Palette)
                    if (shade != original) shades.Add(shade);
                return shades;
            }
        }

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

        /// <summary>Il comble un besoin ou rapporte à lui seul. Les autres ont aussi leurs usages (voir FurnitureUse), mais personne n'y va de lui-même.</summary>
        public bool IsUsable => Need.HasValue || IncomePerHour > 0;

        public int ResaleValue => Price * 7 / 10;
    }

    public static class FurnitureCatalog
    {
        static readonly FurnitureDefinition[] Classics =
        {
            new FurnitureDefinition { Id = "bed", Name = "Lit simple", ActionLabel = "Dort", Price = 60000,
                Depth = 2, Pose = UsePose.Lie, Need = NeedType.Energy, GainPerHour = 16f,
                Department = Department.Bedroom, Group = "Lits", Brand = "Dodo Royal", Dye = "carpet", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "bigbed", Name = "Grand lit", ActionLabel = "Dort", Price = 180000,
                Width = 2, Depth = 2, Pose = UsePose.Lie, Need = NeedType.Energy, GainPerHour = 22f, Decor = 1,
                Department = Department.Bedroom, Group = "Lits", Brand = "Dodo Royal", Dye = "carpet", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "stove", Name = "Cuisinière à gaz", ActionLabel = "Cuisine et mange", Price = 45000,
                Need = NeedType.Hunger, GainPerHour = 90f, UsesProvision = true, UsesGas = true,
                Department = Department.Kitchen, Group = "Cuisson", Brand = "Tantie Électro" },
            new FurnitureDefinition { Id = "fridge", Name = "Frigo", ActionLabel = "Grignote", Price = 130000,
                Need = NeedType.Hunger, GainPerHour = 150f, MaxGain = 35f, UsesProvision = true, NeedsPower = true,
                Department = Department.Kitchen, Group = "Froid", Brand = "Tantie Électro" },
            new FurnitureDefinition { Id = "toilet", Name = "WC", ActionLabel = "Est aux toilettes", Price = 30000,
                Pose = UsePose.Sit, Need = NeedType.Bladder, GainPerHour = 500f,
                Department = Department.Bathroom, Group = "WC", Brand = "Comoé Bain" },
            new FurnitureDefinition { Id = "shower", Name = "Douche", ActionLabel = "Se douche", Price = 45000,
                Need = NeedType.Hygiene, GainPerHour = 220f,
                Department = Department.Bathroom, Group = "Bains et douches", Brand = "Comoé Bain" },
            new FurnitureDefinition { Id = "sofa", Name = "Canapé", ActionLabel = "Se détend", Price = 90000,
                Width = 2, Seats = 2, Pose = UsePose.Sit, Need = NeedType.Fun, GainPerHour = 25f, Decor = 1,
                Department = Department.Living, Group = "Canapés", Brand = "Bandama", Dye = "carpet", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "tv", Name = "Télé 43 pouces", ActionLabel = "Regarde la télé", Price = 95000,
                Width = 2, Seats = 2, Need = NeedType.Fun, GainPerHour = 45f, NeedsPower = true,
                Department = Department.Living, Group = "Télés", Brand = "Ébrivision" },
            new FurnitureDefinition { Id = "radio", Name = "Radio", ActionLabel = "Danse le coupé-décalé", Price = 20000,
                Need = NeedType.Fun, GainPerHour = 35f, NeedsPower = true,
                Department = Department.Living, Group = "Son et jeux", Brand = "Ébrivision" },
            new FurnitureDefinition { Id = "desk", Name = "Bureau et ordi", ActionLabel = "Travaille en ligne", Price = 220000,
                Width = 2, Pose = UsePose.Sit, IncomePerHour = 1000, NeedsPower = true,
                Department = Department.Office, Group = "Ordinateurs", Brand = "Kpakpato", Dye = "carpet", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "fan", Name = "Ventilateur", Price = 25000, NeedsPower = true, Decor = 1,
                Department = Department.Climate, Group = "Ventilateurs", Brand = "Vent d'Assinie" },
            new FurnitureDefinition { Id = "table", Seats = 2, Name = "Table et chaises", Price = 40000, Width = 2, Decor = 2,
                Department = Department.Dining, Group = "Tables", Brand = "Bois de Taï", Dye = "wood", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "plant", Name = "Plante", Price = 8000, Decor = 1,
                Department = Department.Decor, Group = "Plantes", Brand = "La Grande Cour" },
            new FurnitureDefinition { Id = Garden.FurnitureId, Name = "Bac potager", Price = 30000, Width = 2, Decor = 1,
                Department = Department.Garden, Group = "Potager", Brand = "La Grande Cour" },
            new FurnitureDefinition { Id = "lamp", Name = "Lampadaire", Price = 15000, NeedsPower = true, Decor = 1,
                Department = Department.Light, Group = "Lampes", Brand = "Soleil de Babi" },

            // La gamme de luxe. Prix relevés ou estimés : Docs/PRIX_MAISONS.md.
            new FurnitureDefinition { Id = "giant_tv", Name = "Télé 98 pouces", ActionLabel = "Regarde un film", Price = 1400000,
                IsLuxury = true, Width = 3, Kind = "tv", Seats = 3, Need = NeedType.Fun, GainPerHour = 60f, NeedsPower = true, Decor = 3,
                Department = Department.Living, Group = "Télés", Brand = "Ébrivision" },
            new FurnitureDefinition { Id = "leather_sofa", Name = "Grand canapé", ActionLabel = "Se détend", Price = 3500000,
                IsLuxury = true, Width = 3, Depth = 2, Kind = "sofa", Seats = 3, Pose = UsePose.Sit, Need = NeedType.Fun, GainPerHour = 32f, Decor = 4,
                Department = Department.Living, Group = "Canapés", Brand = "Or Lagune", Dye = "cuir", Palette = Shade.Leathers },
            new FurnitureDefinition { Id = "lounge_chair", Name = "Fauteuil design", ActionLabel = "Se détend", Price = 400000,
                IsLuxury = true, Pose = UsePose.Sit, Need = NeedType.Fun, GainPerHour = 28f, Decor = 2,
                Department = Department.Living, Group = "Fauteuils", Brand = "Or Lagune", Dye = "emeraude", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "hifi", Name = "Chaîne hi-fi", ActionLabel = "Danse le coupé-décalé", Price = 900000,
                IsLuxury = true, Width = 2, Kind = "radio", Seats = 2, Need = NeedType.Fun, GainPerHour = 50f, NeedsPower = true, Decor = 2,
                Department = Department.Living, Group = "Son et jeux", Brand = "Or Lagune", Dye = "noyer", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "grand_piano", Name = "Piano à queue", ActionLabel = "Joue du piano", Price = 6000000,
                IsLuxury = true, Width = 2, Depth = 2, Pose = UsePose.Sit, Need = NeedType.Fun, GainPerHour = 55f, Decor = 5,
                Department = Department.Leisure, Group = "Musique", Brand = "Or Lagune", Dye = "noir", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "library", Name = "Bibliothèque", ActionLabel = "Lit un livre", Price = 700000,
                IsLuxury = true, Width = 2, Need = NeedType.Fun, GainPerHour = 30f, Decor = 3,
                Department = Department.Living, Group = "Rangements", Brand = "Or Lagune", Dye = "noyer", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "pro_range", Name = "Cuisinière pro", ActionLabel = "Cuisine et mange", Price = 1400000,
                IsLuxury = true, Kind = "stove", Need = NeedType.Hunger, GainPerHour = 130f, UsesProvision = true, UsesGas = true, Decor = 1,
                Department = Department.Kitchen, Group = "Cuisson", Brand = "Or Lagune", Dye = "inox", Palette = Shade.Metals },
            new FurnitureDefinition { Id = "smart_fridge", Name = "Frigo américain", ActionLabel = "Grignote", Price = 1575000,
                IsLuxury = true, Kind = "fridge", Need = NeedType.Hunger, GainPerHour = 170f, MaxGain = 45f, UsesProvision = true, NeedsPower = true, Decor = 1,
                Department = Department.Kitchen, Group = "Froid", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "summer_kitchen", Name = "Cuisine d'été", ActionLabel = "Fait un barbecue", Price = 1300000,
                IsLuxury = true, Width = 2, Kind = "stove", Need = NeedType.Hunger, GainPerHour = 110f, UsesProvision = true, UsesGas = true, Decor = 3,
                Department = Department.Garden, Group = "Cuisine dehors", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "king_bed", Name = "Suite king size", ActionLabel = "Dort", Price = 2400000,
                IsLuxury = true, Width = 3, Depth = 2, Kind = "bigbed", Pose = UsePose.Lie, Need = NeedType.Energy, GainPerHour = 27f, Decor = 5,
                Department = Department.Bedroom, Group = "Lits", Brand = "Or Lagune", Dye = "nuit", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "rain_shower", Name = "Douche à l'italienne", ActionLabel = "Se douche", Price = 900000,
                IsLuxury = true, Kind = "shower", Need = NeedType.Hygiene, GainPerHour = 300f, Decor = 1,
                Department = Department.Bathroom, Group = "Bains et douches", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "island_bath", Name = "Baignoire îlot", ActionLabel = "Prend un bain", Price = 1500000,
                IsLuxury = true, Width = 2, Pose = UsePose.Sit, Need = NeedType.Hygiene, GainPerHour = 170f, Decor = 3,
                Department = Department.Bathroom, Group = "Bains et douches", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "smart_toilet", Name = "WC japonais", ActionLabel = "Est aux toilettes", Price = 650000,
                IsLuxury = true, Kind = "toilet", Pose = UsePose.Sit, Need = NeedType.Bladder, GainPerHour = 600f, Decor = 1,
                Department = Department.Bathroom, Group = "WC", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "double_basin", Name = "Double vasque", ActionLabel = "Se lave les mains", Price = 750000,
                IsLuxury = true, Width = 2, Seats = 2, Need = NeedType.Hygiene, GainPerHour = 180f, MaxGain = 25f, Decor = 2,
                Department = Department.Bathroom, Group = "Lavabos", Brand = "Or Lagune", Dye = "noyer", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "jacuzzi", Name = "Jacuzzi", ActionLabel = "Se baigne", Price = 3500000,
                IsLuxury = true, Width = 2, Depth = 2, Seats = 2, Need = NeedType.Fun, GainPerHour = 75f, NeedsPower = true, Decor = 4,
                Department = Department.Garden, Group = "Détente", Brand = "Or Lagune", Dye = "noyer", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "treadmill", Name = "Tapis de course", ActionLabel = "Court", Price = 1180000,
                IsLuxury = true, Depth = 2, Need = NeedType.Fun, GainPerHour = 35f, NeedsPower = true,
                Department = Department.Leisure, Group = "Sport", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "home_gym", Name = "Salle de musculation", ActionLabel = "Fait du sport", Price = 2200000,
                IsLuxury = true, Width = 2, Need = NeedType.Fun, GainPerHour = 35f, Decor = 1,
                Department = Department.Leisure, Group = "Sport", Brand = "Or Lagune", Dye = "cognac", Palette = Shade.Leathers },
            new FurnitureDefinition { Id = "pool_table", Name = "Billard", ActionLabel = "Joue au billard", Price = 2500000,
                IsLuxury = true, Width = 3, Depth = 2, Seats = 2, Need = NeedType.Fun, GainPerHour = 60f, Decor = 3,
                Department = Department.Leisure, Group = "Jeux", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "pro_desk", Name = "Bureau de direction", ActionLabel = "Travaille en ligne", Price = 2800000,
                IsLuxury = true, Width = 2, Kind = "desk", Pose = UsePose.Sit, IncomePerHour = 1000, NeedsPower = true, Decor = 3,
                Department = Department.Office, Group = "Ordinateurs", Brand = "Or Lagune", Dye = "noyer", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "sun_lounger", Name = "Bain de soleil", ActionLabel = "Bronze", Price = 250000,
                IsLuxury = true, Depth = 2, Pose = UsePose.Lie, Need = NeedType.Fun, GainPerHour = 35f, Decor = 1,
                Department = Department.Garden, Group = "Détente", Brand = "Or Lagune", Dye = "emeraude", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "garden_lounge", Name = "Salon de jardin", ActionLabel = "Se détend", Price = 1100000,
                IsLuxury = true, Width = 3, Depth = 2, Kind = "sofa", Seats = 3, Pose = UsePose.Sit, Need = NeedType.Fun, GainPerHour = 30f, Decor = 3,
                Department = Department.Garden, Group = "Détente", Brand = "Or Lagune", Dye = "orange", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "fitted_kitchen", Name = "Cuisine équipée", Price = 2800000,
                IsLuxury = true, Width = 3, Decor = 4,
                Department = Department.Kitchen, Group = "Meubles", Brand = "Or Lagune", Dye = "nuit", Palette = Shade.Metals },
            new FurnitureDefinition { Id = "kitchen_island", Seats = 3, Name = "Îlot en marbre", Price = 2200000,
                IsLuxury = true, Width = 3, Depth = 2, Decor = 4,
                Department = Department.Kitchen, Group = "Meubles", Brand = "Or Lagune", Dye = "noyer", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "dining_table", Seats = 8, Name = "Table de 8 en marbre", Price = 2500000,
                IsLuxury = true, Width = 3, Depth = 2, Decor = 5,
                Department = Department.Dining, Group = "Tables", Brand = "Or Lagune", Dye = "marbre", Palette = Shade.Stones },
            new FurnitureDefinition { Id = "marble_table", Seats = 3, Name = "Tables basses", Price = 650000,
                IsLuxury = true, Width = 2, Decor = 3,
                Department = Department.Living, Group = "Tables basses", Brand = "Or Lagune", Dye = "marbre", Palette = Shade.Stones },
            new FurnitureDefinition { Id = "dressing", Name = "Dressing", Price = 1800000,
                IsLuxury = true, Width = 3, Decor = 3,
                Department = Department.Bedroom, Group = "Armoires", Brand = "Or Lagune", Dye = "noyer", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "vanity", Name = "Coiffeuse", Price = 350000,
                IsLuxury = true, Decor = 2,
                Department = Department.Bedroom, Group = "Commodes", Brand = "Or Lagune", Dye = "blanc", Palette = Shade.Woods },
            new FurnitureDefinition { Id = "aquarium", Seats = 3, Name = "Aquarium", Price = 1200000,
                IsLuxury = true, Width = 2, NeedsPower = true, Decor = 4,
                Department = Department.Decor, Group = "Vases et objets", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "tower_ac", Name = "Climatiseur armoire", Price = 1220000,
                IsLuxury = true, NeedsPower = true, Decor = 3,
                Department = Department.Climate, Group = "Climatiseurs", Brand = "Or Lagune", Dye = "blanc", Palette = Shade.Metals },
            new FurnitureDefinition { Id = "arc_lamp", Name = "Lampe arc", Price = 300000,
                IsLuxury = true, NeedsPower = true, Decor = 2,
                Department = Department.Light, Group = "Lampes", Brand = "Or Lagune" },
            new FurnitureDefinition { Id = "sculpture", Name = "Sculpture", Price = 800000,
                IsLuxury = true, Decor = 4,
                Department = Department.Decor, Group = "Statues", Brand = "Or Lagune", Dye = "marbre", Palette = Shade.Stones },
            new FurnitureDefinition { Id = "big_plant", Name = "Palmier d'intérieur", Price = 120000,
                IsLuxury = true, Decor = 2,
                Department = Department.Decor, Group = "Plantes", Brand = "Or Lagune", Dye = "blanc", Palette = Shade.Colors },
            new FurnitureDefinition { Id = "soft_rug", Name = "Tapis moelleux", Price = 380000,
                IsLuxury = true, Width = 3, Depth = 2, IsFlat = true, Decor = 2,
                Department = Department.Decor, Group = "Tapis", Brand = "Or Lagune", Dye = "blanc", Palette = Shade.Fabrics },
            new FurnitureDefinition { Id = "big_rug", Name = "Grand tapis", Price = 450000,
                IsLuxury = true, Width = 3, Depth = 2, IsFlat = true, Decor = 2,
                Department = Department.Decor, Group = "Tapis", Brand = "Or Lagune", Dye = "nuit", Palette = Shade.Fabrics },
        };

        /// <summary>Tout ce qui s'achète.</summary>
        public static readonly IReadOnlyList<FurnitureDefinition> All = Join(Classics, HomeStoreCatalog.All);

        static List<FurnitureDefinition> Join(FurnitureDefinition[] first, FurnitureDefinition[] second)
        {
            var all = new List<FurnitureDefinition>(first);
            all.AddRange(second);
            return all;
        }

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

        /// <summary>En panne : inutilisable jusqu'à la réparation (voir Repairs).</summary>
        public bool IsBroken { get; internal set; }

        /// <summary>Un écran : il s'allume quand on s'en sert et le reste jusqu'à ce qu'on l'éteigne.</summary>
        public bool HasSwitch => Definition.Kind == "tv" || Definition.Kind == "desk";
        public bool IsOn { get; internal set; }

        /// <summary>Rang dans Definition.Shades.</summary>
        public int Shade { get; }

        public Furniture(FurnitureDefinition definition, Cell origin, int rotation, bool included = false, int shade = 0)
        {
            Included = included;
            Shade = shade >= 0 && shade < definition.Shades.Count ? shade : 0;
            Definition = definition;
            Origin = origin;
            Rotation = ((rotation % 4) + 4) % 4;
        }

        internal void Reserve(SimAgent sim) => users.Add(sim);
        internal void Release(SimAgent sim) => users.Remove(sim);

        public Cell Front => Fronts[Rotation];
        public Cell Back => Fronts[(Rotation + 2) % 4];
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
