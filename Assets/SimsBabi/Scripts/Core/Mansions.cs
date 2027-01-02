using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Niveaux et équipements d'une maison de luxe. Chacun s'achète avec la maison ou se construit après.</summary>
    [Flags]
    public enum HomeParts
    {
        None = 0, Storey = 1, SecondStorey = 2, Basement = 4, Lift = 8,
        /// <summary>Grande piscine du catalogue, puis celle que l'on fait creuser.</summary>
        Pool = 16, SmallPool = 32
    }

    /// <summary>Une maison de luxe à vendre dans une commune.</summary>
    public sealed class Mansion
    {
        public string CommuneId;
        public HousingType Type;

        /// <summary>Prix sans les meubles (voir Docs/PRIX_MAISONS.md).</summary>
        public int Price;
        public HomeParts Parts;
        int furniturePrice;

        /// <summary>Solde La Vague à atteindre une fois pour qu'elle s'ouvre : le quart du prix.</summary>
        public int UnlockAt => Price / Mansions.UnlockShare;

        public int FurniturePrice
        {
            get
            {
                if (furniturePrice == 0) furniturePrice = Estate.PriceOf(World.Plan(Type, Fitting.Furnished, Abidjan.City.Find(CommuneId), Parts));
                return furniturePrice;
            }
        }
    }

    /// <summary>Un agrandissement : son prix, sa durée et ce qu'il apporte.</summary>
    public sealed class ExtensionOffer
    {
        public HomeParts Part;
        public string Name, Description, Icon;
        public int Price, Days;
    }

    /// <summary>Villas basses, duplex et triplex d'UrImmobilier, et les travaux qui les agrandissent.</summary>
    public static class Mansions
    {
        public const int UnlockShare = 4;
        const int StoreyArea = 126, SecondStoreyArea = 72;
        const HomeParts One = HomeParts.Storey, Two = HomeParts.Storey | HomeParts.SecondStorey, Pool = HomeParts.Pool, Basement = HomeParts.Basement, Lift = HomeParts.Lift;

        /// <summary>De la moins chère à la plus chère. Aucune n'a tous les équipements.</summary>
        public static readonly IReadOnlyList<Mansion> All = InOrder(new[]
        {
            // Un plan à elles (HomePlan) : aucune ne ressemble à une autre.
            Drawn("bingerville", HousingType.VillaPavilions, 160000000),
            Drawn("marcory", HousingType.DuplexCorner, 240000000),
            Drawn("cocody", HousingType.VillaPatio, 320000000),
            Drawn("marcory", HousingType.TriplexTower, 380000000),
            Drawn("bingerville", HousingType.TriplexSteps, 420000000),
            Drawn("cocody", HousingType.DuplexStilts, 480000000),
            Drawn("bingerville", HousingType.TriplexBridge, 550000000),
            Drawn("cocody", HousingType.TriplexCourt, 650000000),
            Drawn("cocody", HousingType.TriplexShifted, 700000000),
            New("bingerville", HousingType.LowVilla, 50000000, HomeParts.None),
            New("yopougon", HousingType.LowVilla, 60000000, HomeParts.None),
            New("marcory", HousingType.LowVilla, 70000000, HomeParts.None),
            New("yopougon", HousingType.Duplex, 80000000, One),
            New("cocody", HousingType.LowVilla, 85000000, HomeParts.None),
            New("bingerville", HousingType.Duplex, 90000000, One),
            New("marcory", HousingType.Duplex, 90000000, One),
            New("cocody", HousingType.Duplex, 190000000, One | Basement),
            New("bingerville", HousingType.Triplex, 210000000, Two),
            New("cocody", HousingType.Triplex, 250000000, Two | Lift),
            New("bingerville", HousingType.DuplexPool, 270000000, One | Pool | Basement),
            New("cocody", HousingType.DuplexPool, 350000000, One | Pool | Lift),
            New("bingerville", HousingType.TriplexPool, 350000000, Two | Pool | Lift),
            New("cocody", HousingType.TriplexPool, 450000000, Two | Pool | Basement),
            New("marcory", HousingType.DuplexPool, 600000000, One | Pool | Basement | Lift),
            New("cocody", HousingType.LowVillaPool, 750000000, Pool | Basement),
        });

        public static readonly IReadOnlyList<ExtensionOffer> Extensions = new[]
        {
            new ExtensionOffer { Part = HomeParts.Storey, Name = "Un étage", Description = "3 chambres, salle d'eau", Icon = "etage", Price = 31500000, Days = 4 },
            new ExtensionOffer { Part = HomeParts.SecondStorey, Name = "Un deuxième étage", Description = "Salon et toit-terrasse", Icon = "etage", Price = 24000000, Days = 4 },
            new ExtensionOffer { Part = HomeParts.Basement, Name = "Un sous-sol", Description = "Jeux, cave et chambre", Icon = "sous_sol", Price = 38000000, Days = 5 },
            new ExtensionOffer { Part = HomeParts.SmallPool, Name = "Une piscine", Description = "3 m sur 4, au jardin", Icon = "piscine", Price = 12000000, Days = 2 },
            new ExtensionOffer { Part = HomeParts.Lift, Name = "Un ascenseur", Description = "En panne si délestage", Icon = "ascenseur", Price = 20000000, Days = 2 },
        };

        static Mansion Drawn(string commune, HousingType type, int price) => New(commune, type, price, HomePlan.Of(type).Parts);

        static Mansion[] InOrder(Mansion[] mansions)
        {
            // Le rang des maisons de même prix décide de leur style : il ne doit pas bouger.
            var sorted = new List<Mansion>();
            foreach (Mansion mansion in mansions)
            {
                int at = sorted.Count;
                while (at > 0 && sorted[at - 1].Price > mansion.Price) at--;
                sorted.Insert(at, mansion);
            }
            return sorted.ToArray();
        }

        static Mansion New(string commune, HousingType type, int price, HomeParts parts) => new Mansion { CommuneId = commune, Type = type, Price = price, Parts = parts };

        /// <summary>Vrai si une maison de luxe se vend dans cette commune.</summary>
        public static bool AreIn(string communeId)
        {
            foreach (Mansion mansion in All)
                if (mansion.CommuneId == communeId) return true;
            return false;
        }

        /// <summary>La photo de cette maison, dans Resources/Objets (faite par Editor/MansionPhotos).</summary>
        public static string PhotoOf(Mansion mansion) => $"maison_{mansion.CommuneId}_{(int)mansion.Type}";

        /// <summary>Style de la maison (contemporain, chic africain, nature, glamour, coloré), compté à partir de 1 ; 0 pour un logement ordinaire.</summary>
        public static byte LookOf(World world) => IsMansion(world.Housing) ? HomeStyle.NumberOf(world) : (byte)0;

        /// <summary>LookOf d'un plan dessiné : PlanLook et son rang, à partir de 1.</summary>
        public const byte PlanLook = 20;
        public static bool IsPlanLook(byte look) => look > PlanLook && look <= PlanLook + HomePlan.All.Count;

        /// <summary>Le style (à partir de 1) que cachent ces numéros, pour les façades et les jardins.</summary>
        public static int StyleOfLook(byte look) => IsPlanLook(look) ? HomePlan.All[look - PlanLook - 1].Style + 1 : look;

        /// <summary>Le coin du bassin dans le terrain, ou null à la place habituelle, à droite de la maison.</summary>
        public static Cell? PoolOfLook(byte look) => IsPlanLook(look) ? HomePlan.All[look - PlanLook - 1].Pool : (Cell?)null;

        /// <summary>« En U autour de sa piscine », ou null pour les maisons du plan commun.</summary>
        public static string Describe(HousingType type) => HomePlan.Of(type)?.Description;

        /// <summary>Vrai si le plan de cette maison a la place de ces travaux.</summary>
        public static bool Allows(HousingType type, HomeParts part) => !(HomePlan.Of(type) is HomePlan plan) || Has(plan.Options, part);

        public static bool IsMansion(HousingType type) => type > HousingType.Villa;

        /// <summary>Places du garage : aucune dans un logement ordinaire, deux dans les villas basses et les duplex simples, cinq dans toutes les autres maisons de luxe.</summary>
        public static int GarageOf(HousingType type) => !IsMansion(type) ? 0 : type == HousingType.LowVilla || type == HousingType.Duplex ? 2 : Garage.MaxCars;

        public static Mansion Find(Commune commune, HousingType type)
        {
            if (commune == null || !IsMansion(type)) return null;
            foreach (Mansion mansion in All)
                if (mansion.CommuneId == commune.Id && mansion.Type == type) return mansion;
            return null;
        }

        public static ExtensionOffer OfferOf(HomeParts part)
        {
            foreach (ExtensionOffer extension in Extensions)
                if (extension.Part == part) return extension;
            return null;
        }

        public static string IconOf(HomeParts part) => OfferOf(part == HomeParts.Pool ? HomeParts.SmallPool : part).Icon;

        /// <summary>Équipements de la maison du catalogue, ou de ce type en général si la commune n'en vend pas.</summary>
        public static HomeParts PartsOf(Commune commune, HousingType type)
        {
            Mansion sold = Find(commune, type);
            if (sold != null) return sold.Parts;
            if (HomePlan.Of(type) is HomePlan plan) return plan.Parts;
            switch (type)
            {
                case HousingType.LowVillaPool: return Pool;
                case HousingType.Duplex: return One;
                case HousingType.DuplexPool: return One | Pool;
                case HousingType.Triplex: return Two;
                case HousingType.TriplexPool: return Two | Pool;
                default: return HomeParts.None;
            }
        }

        public static bool Has(HomeParts parts, HomeParts part) => (parts & part) != 0;

        /// <summary>Une villa basse à qui l'on ajoute un étage devient un duplex.</summary>
        public static string Label(HousingType type, HomeParts parts)
        {
            if (!IsMansion(type) || HomePlan.Of(type) != null) return Housing.Label(type);
            return Has(parts, HomeParts.SecondStorey) ? "Triplex" : Has(parts, HomeParts.Storey) ? "Duplex" : "Villa basse";
        }

        /// <summary>« Piscine, ascenseur », ou une chaîne vide.</summary>
        public static string Equipment(HomeParts parts)
        {
            var names = new List<string>();
            if (Has(parts, HomeParts.Pool | HomeParts.SmallPool)) names.Add("piscine");
            if (Has(parts, HomeParts.Basement)) names.Add("sous-sol");
            if (Has(parts, HomeParts.Lift)) names.Add("ascenseur");
            string text = string.Join(", ", names);
            return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        public static int Area(HousingType type, HomeParts parts) => HomePlan.Of(type)?.Area(parts) ?? Area(parts);
        public static int Rooms(HousingType type, HomeParts parts) => HomePlan.Of(type)?.Rooms(parts) ?? Rooms(parts);

        static int Area(HomeParts parts) => StoreyArea * (1 + (Has(parts, HomeParts.Storey) ? 1 : 0) + (Has(parts, HomeParts.Basement) ? 1 : 0))
            + (Has(parts, HomeParts.SecondStorey) ? SecondStoreyArea : 0);

        /// <summary>Séjour, salle à manger et deux suites ; l'étage et le sous-sol ajoutent trois pièces chacun, le deuxième étage une.</summary>
        static int Rooms(HomeParts parts) => 4 + (Has(parts, HomeParts.Storey) ? 3 : 0) + (Has(parts, HomeParts.SecondStorey) ? 1 : 0) + (Has(parts, HomeParts.Basement) ? 3 : 0);

        /// <summary>Cases à laisser vides pour ces travaux : l'escalier, la gaine de l'ascenseur ou le bassin.</summary>
        public static ICollection<Cell> Footprint(HomeParts part, HomeParts existing, HousingType type = HousingType.Triplex)
        {
            var cells = new HashSet<Cell>();
            void Shaft(int level, bool isFoot)
            {
                foreach (Cell step in HomeTemplate.StairWell(type, level)) cells.Add(step);
                cells.Add(isFoot ? HomeTemplate.StairFoot(type, level) : HomeTemplate.StairHead(type, level));
            }
            if (part == HomeParts.Storey) Shaft(0, true);
            else if (part == HomeParts.SecondStorey) Shaft(1, true);
            else if (part == HomeParts.Basement) Shaft(0, false);
            else if (part == HomeParts.Lift)
                for (int level = HomeTemplate.LowestLevel(existing); level <= HomeTemplate.HighestLevel(existing); level++) cells.Add(HomeTemplate.LiftStop(type, level));
            else
            {
                Furniture pool = HomeTemplate.PoolOf(part);
                foreach (Cell cell in pool.Cells) cells.Add(cell);
            }
            return cells;
        }
    }

    public sealed partial class World
    {
        /// <summary>Travaux en cours dans la maison, ou None, et leur fin en minutes de jeu. Le joueur y habite pendant ce temps.</summary>
        public HomeParts Extension { get; private set; }
        public double ExtensionUntil { get; private set; }

        /// <summary>Une fois ouverte, une maison le reste, même si l'argent est dépensé.</summary>
        public bool IsUnlocked(Mansion mansion) => Wave.Best >= mansion.UnlockAt;

        /// <summary>La prochaine maison à ouvrir, ou null quand tout le catalogue est là.</summary>
        public Mansion NextMansion
        {
            get
            {
                foreach (Mansion mansion in Mansions.All)
                    if (!IsUnlocked(mansion)) return mansion;
                return null;
            }
        }

        /// <summary>Son garage contient toutes ses voitures : elles y sont rangées. Sinon, la dernière conduite attend devant la maison (demandé le 2 janvier 2027).</summary>
        public bool KeepsCarsInside => HasHome && Garage.Count > 0 && Mansions.GarageOf(Housing) >= Garage.Count;

        public HomeParts MainParts => IsStaying ? (HomeParts)main.parts : Parts;

        /// <summary>« Duplex », « 3 pièces »… pour le vrai logement, même pendant un séjour.</summary>
        public string MainLabel => Mansions.Label(MainHousing, MainParts);

        /// <summary>Le plus court trajet dans la maison. Sans courant, l'ascenseur ne compte pas.</summary>
        public List<Cell> Route(Cell start, ICollection<Cell> goals)
        {
            Grid.IsLiftOn = HasPower;
            List<Cell> path = Pathfinder.Find(Grid, start, goals);
            Grid.IsLiftOn = true;
            return path;
        }

        /// <summary>Renvoie null si les travaux peuvent commencer, sinon la raison.</summary>
        public string WhyCannotExtend(ExtensionOffer extension)
        {
            if (!IsOwner || !Mansions.IsMansion(MainHousing)) return "Il faut d'abord une maison de luxe à toi";
            if (LivesInProperty) return "Pas dans une maison de tes biens";
            if (Law.IsJailed) return "Pas depuis la prison";
            if (IsStaying) return "Termine d'abord ton séjour en résidence";
            if (Extension != HomeParts.None) return "Travaux déjà en cours";
            HomeParts part = extension.Part;
            if (Mansions.Has(Parts, part) || part == HomeParts.SmallPool && Mansions.Has(Parts, HomeParts.Pool)) return "Tu l'as déjà";
            if (!Mansions.Allows(MainHousing, part)) return "Le plan de cette maison ne le permet pas";
            if (part == HomeParts.SecondStorey && !Mansions.Has(Parts, HomeParts.Storey)) return "Il faut d'abord un étage";
            if (part == HomeParts.Lift && !Mansions.Has(Parts, HomeParts.Storey | HomeParts.Basement)) return "Il faut d'abord un étage ou un sous-sol";
            ICollection<Cell> footprint = Mansions.Footprint(part, Parts, MainHousing);
            foreach (Cell cell in footprint)
            {
                if (footprint.Contains(cell + new Cell(0, 1)) && Grid.HasWallBetween(cell, cell + new Cell(0, 1))) return "Un mur gêne, casse-le d'abord";
                Furniture item = FurnitureAt(cell);
                if (item != null) return $"Un meuble gêne : {item.Definition.Name.ToLowerInvariant()}";
            }
            return WhyCannotPayClean(extension.Price);
        }

        /// <summary>Paie et lance les travaux.</summary>
        public bool Extend(ExtensionOffer extension)
        {
            string problem = WhyCannotExtend(extension);
            if (problem != null)
            {
                Notify(problem + ".");
                return false;
            }
            PayClean(extension.Price, $"Travaux : {extension.Name.ToLowerInvariant()}");
            HomePrice += extension.Price;
            Extension = extension.Part;
            ExtensionUntil = Clock.TotalMinutes + extension.Days * GameClock.MinutesPerDay;
            HomeVersion++;
            Notify($"Les travaux commencent : {extension.Name.ToLowerInvariant()}.");
            return true;
        }

        /// <summary>Les travaux avancent aussi quand le joueur n'est pas là. Pendant un séjour, ils se terminent à son retour.</summary>
        void UpdateExtension()
        {
            if (Extension == HomeParts.None || IsStaying || Clock.TotalMinutes < ExtensionUntil) return;
            HomeParts part = Extension;
            string name = Mansions.OfferOf(part).Name;
            ForgetExtension();
            foreach (SimAgent sim in new List<SimAgent>(sims)) sim.CancelAll();

            // Tout ce qui est déjà là reste en place ; le plan n'apporte que la partie neuve.
            SaveData home = Save();
            HomeParts parts = Parts | part;
            home.homeParts = (int)parts;
            World before = Plan(Housing, Fitting.Empty, Commune, Parts), after = Plan(Housing, Fitting.Empty, Commune, parts);
            foreach (WallEdge wall in after.Grid.Walls)
                if (!before.Grid.HasWall(wall) && !Grid.HasWall(wall)) home.walls.Add(SavedWall(after.Grid, wall));
            foreach (Cell cell in after.Grid.Floors)
                if (!Grid.IsIndoor(cell)) home.floors.Add(new SaveData.Floor { x = cell.X, y = cell.Y, level = cell.Level, style = after.Grid.FloorOf(cell) });
            home.lowestLevel = after.Grid.LowestLevel;
            home.highestLevel = after.Grid.HighestLevel;
            foreach (Furniture item in after.Furniture)
                if (before.FurnitureAt(item.Origin) == null)
                    home.furniture.Add(new SaveData.Item { id = item.Definition.Id, x = item.Origin.X, y = item.Origin.Y, level = item.Origin.Level, rotation = item.Rotation, shade = item.Shade, included = true });
            ShowHome(home);
            ForgetEdits();
            HomeVersion++;
            Notify($"Travaux finis ! {name} de plus chez toi.");
        }

        void ForgetExtension()
        {
            Extension = HomeParts.None;
            ExtensionUntil = 0;
        }
    }
}
