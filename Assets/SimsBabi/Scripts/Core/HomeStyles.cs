using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Le style d'une maison de luxe : ses sols, son escalier, ses meubles et ce qu'elle a aux murs.
    /// Les plans parlent d'une gamme de base ; un style remplace un meuble par un autre de même taille.
    /// </summary>
    sealed class HomeStyle
    {
        public byte Main = Finish.Marble, Bedroom = Finish.Parquet, Wet = Finish.Granito, Stairs, Lift;

        /// <summary>Dehors : le rang de la peinture dans Finish.Paints et celui du toit dans Finish.Roofs (2 : tuiles, 3 : terrasse).</summary>
        public byte Outside = 1, Roof = 3;

        /// <summary>Meuble de base, puis « remplaçant couleur couleur… ». Les couleurs tournent d'une maison et d'un étage à l'autre.</summary>
        public Dictionary<string, string> Swaps = new Dictionary<string, string>();
        public string[] LivingArt, BedroomArt, LandingArt;

        /// <summary>La deuxième chambre ne ressemble pas à la première.</summary>
        public string[] GuestArt => new[] { BedroomArt[1], BedroomArt[0] };

        public string Ceiling;

        /// <summary>Le salon est tourné vers le mur de gauche, au lieu du fond.</summary>
        public bool IsSideways;

        static readonly HomeStyle[] All =
        {
            // Contemporain : marbre, cuir clair et art abstrait.
            new HomeStyle
            {
                Stairs = 6, Ceiling = "chandelier",
                Swaps = new Dictionary<string, string>
                {
                    { "leather_sofa", "leather_sofa cuir cognac noir" }, { "big_rug", "big_rug nuit gris emeraude" }, { "king_bed", "king_bed nuit gris lin" },
                    { "lounge_chair", "lounge_chair emeraude lin brique" }, { "marble_table", "marble_table marbre noir" }, { "soft_rug", "soft_rug blanc gris" }
                },
                LivingArt = new[] { "art_abstract", "wall_mirror", "art_triptych" }, BedroomArt = new[] { "art_lagoon", "art_abstract" }, LandingArt = new[] { "art_portrait" }
            },
            // Chic africain : bois sculpté, pagne, bogolan et masques.
            new HomeStyle
            {
                Outside = 2, Main = Finish.Herringbone, Stairs = 3, Lift = 2, Ceiling = "wicker_pendant",
                Swaps = new Dictionary<string, string>
                {
                    { "leather_sofa", "wax_sofa orange emeraude rubis" }, { "big_rug", "bogolan_rug terre brique" }, { "soft_rug", "bogolan_rug terre rubis" }, { "king_bed", "carved_bed acajou noyer" },
                    { "lounge_chair", "rattan_chair blanc jaune brique" }, { "marble_table", "carved_table acajou noyer" }, { "dining_table", "farm_table noyer acajou" }, { "sculpture", "elephant_statue graphite laiton" },
                    { "arc_lamp", "tripod_lamp acajou noyer" }, { "big_plant", "banana_plant osier brique" }, { "library", "library acajou" }, { "dressing", "dressing acajou" }
                },
                LivingArt = new[] { "mask_trio", "art_portrait", "basket_wall" }, BedroomArt = new[] { "wall_mask", "basket_wall" }, LandingArt = new[] { "art_wax" }
            },
            // Nature : laine bouclée, lin, bois clair et plantes.
            new HomeStyle
            {
                IsSideways = true, Main = Finish.Concrete, Bedroom = Finish.Herringbone, Stairs = 0, Lift = 3, Ceiling = "wicker_pendant",
                Swaps = new Dictionary<string, string>
                {
                    { "leather_sofa", "round_sofa blanc lin emeraude" }, { "big_rug", "soft_rug blanc lin" }, { "soft_rug", "soft_rug lin blanc" }, { "king_bed", "canopy_bed emeraude lin rose" },
                    { "lounge_chair", "egg_chair lin gris" }, { "marble_table", "round_tables chene blanc" }, { "dining_table", "farm_table chene blanc" }, { "sculpture", "tall_vase blanc noir" },
                    { "arc_lamp", "tripod_lamp chene noir" }, { "big_plant", "monstera blanc laiton" }, { "library", "library chene blanc" }, { "dressing", "dressing chene blanc" }
                },
                LivingArt = new[] { "art_lagoon", "wall_shelf", "hanging_plant" }, BedroomArt = new[] { "wall_mirror", "art_wax" }, LandingArt = new[] { "wall_shelf" }
            },
            // Glamour : velours capitonné, marbre noir et doré.
            new HomeStyle
            {
                Outside = 4, Roof = 2, Main = Finish.BlackMarble, Wet = Finish.Checkered, Stairs = 5, Lift = 4, Ceiling = "chandelier",
                Swaps = new Dictionary<string, string>
                {
                    { "leather_sofa", "chesterfield emeraude rubis noir" }, { "big_rug", "big_rug noir rubis emeraude" }, { "soft_rug", "soft_rug gris blanc" }, { "king_bed", "king_bed rubis noir emeraude" },
                    { "lounge_chair", "wing_chair rubis noir emeraude" }, { "marble_table", "marble_table noir" }, { "dining_table", "dining_table noir emeraude" }, { "sculpture", "bust laiton noir" },
                    { "library", "library noir" }, { "dressing", "dressing noir" }
                },
                LivingArt = new[] { "art_portrait", "wall_mirror", "wood_panel" }, BedroomArt = new[] { "art_abstract", "wall_mirror" }, LandingArt = new[] { "art_triptych" }
            },
            // Coloré : grands carreaux clairs, couleurs franches et maillot au mur.
            new HomeStyle
            {
                IsSideways = true, Outside = 3, Roof = 2, Main = Finish.LargeTiles, Stairs = 4, Ceiling = "wicker_pendant",
                Swaps = new Dictionary<string, string>
                {
                    { "leather_sofa", "corner_sofa jean jaune emeraude" }, { "big_rug", "big_rug jaune jean brique" }, { "soft_rug", "soft_rug jaune rose" }, { "king_bed", "king_bed jaune jean rose" },
                    { "lounge_chair", "lounge_chair jaune brique jean" }, { "marble_table", "round_tables blanc noir" }, { "dining_table", "dining_table marbre nuit" }, { "sculpture", "giraffe_statue cognac" },
                    { "arc_lamp", "paper_lamp" }, { "library", "library blanc" }, { "dressing", "dressing blanc" }, { "big_plant", "monstera orange ciel" }
                },
                LivingArt = new[] { "framed_jersey", "neon_sign", "art_wax" }, BedroomArt = new[] { "art_lagoon", "wall_shelf" }, LandingArt = new[] { "basket_wall" }
            }
        };

        /// <summary>Rang de la maison dans le catalogue ; 0 pour un plan sans commune.</summary>
        static int RankOf(World world)
        {
            for (int i = 0; world.Commune != null && i < Mansions.All.Count; i++)
                if (Mansions.All[i].Type == world.Housing && Mansions.All[i].CommuneId == world.Commune.Id) return i;
            return 0;
        }

        public static byte NumberOf(World world) => (byte)(RankOf(world) % All.Length + 1);
        public static HomeStyle Of(World world) => All[RankOf(world) % All.Length];

        /// <summary>Le meuble de ce style et sa couleur.</summary>
        public FurnitureDefinition Pick(World world, string id, int level, out int shade)
        {
            shade = 0;
            if (!Swaps.TryGetValue(id, out string choice)) return FurnitureCatalog.Get(id);
            string[] words = choice.Split(' ');
            FurnitureDefinition definition = FurnitureCatalog.Get(words[0]);
            if (words.Length == 1) return definition;
            string color = words[1 + (RankOf(world) / All.Length + level + 1) % (words.Length - 1)];
            for (int i = 0; i < definition.Shades.Count; i++)
                if (definition.Shades[i].Id == color) shade = i;
            return definition;
        }
    }

    public static partial class HomeTemplate
    {
        static readonly int[] WallTurns = { 0, 1, 3 };

        /// <summary>Accroche ces objets aux murs pleins de la pièce, espacés, loin des fenêtres et des meubles.</summary>
        static void Hang(World world, int level, int minX, int minY, int maxX, int maxY, bool isIncluded, params string[] ids)
        {
            var taken = new List<Cell>();
            // La place d'un futur escalier ou d'un ascenseur reste libre, pour agrandir sans rien décrocher.
            var works = new HashSet<Cell>();
            foreach (HomeParts part in new[] { HomeParts.Storey, HomeParts.SecondStorey, HomeParts.Basement, HomeParts.Lift }) works.UnionWith(Mansions.Footprint(part, HomeParts.Storey));
            foreach (string id in ids)
            {
                FurnitureDefinition definition = FurnitureCatalog.Get(id);
                bool isDone = false;
                foreach (int rotation in WallTurns)
                    for (int x = minX; x <= maxX && !isDone; x++)
                        for (int y = minY; y <= maxY && !isDone; y++)
                        {
                            var spot = new Cell(x, y, level);
                            var item = new Furniture(definition, spot, rotation);
                            if (taken.Exists(cell => cell.DistanceTo(spot) < 2) || works.Overlaps(item.Cells) || !HasPlainWall(world, item) || world.WhyCannotPlace(definition, spot, rotation) != null) continue;
                            world.Place(definition, spot, rotation, isIncluded);
                            taken.Add(spot);
                            isDone = true;
                        }
            }
        }

        static bool HasPlainWall(World world, Furniture item)
        {
            foreach (Cell cell in item.Cells)
            {
                if (!world.Grid.IsFree(cell)) return false;
                if (!item.Definition.OnWall) continue;
                WallEdge wall = WallEdge.Between(cell, cell + item.Back);
                if (!world.Grid.HasWall(wall) || world.Grid.LookOf(wall).Kind != WallKind.Plain) return false;
            }
            return true;
        }
    }
}
