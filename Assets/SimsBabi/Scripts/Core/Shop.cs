using System;
using System.Collections.Generic;
using System.Globalization;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    /// <summary>Un article en rayon, et ce qu'il apporte à chaque usage.</summary>
    public sealed class Good
    {
        public string Id, Name, Description;
        public Aisle Aisle;
        public int Price;

        /// <summary>Quantité en rayon à l'ouverture.</summary>
        public int Stock;

        /// <summary>Places prises dans le sac.</summary>
        public int Size;
        public int Uses;

        /// <summary>Repas ajoutés aux provisions quand on range l'article.</summary>
        public int Meals;

        /// <summary>Ne sert que chez soi.</summary>
        public bool IsForHome;

        /// <summary>Se consomme sur place : une séance, une partie, une coupe.</summary>
        public bool IsOnSpot;
        public float Hunger, Energy, Hygiene, Fun, Social;

        /// <summary>Pour un vêtement : la coupe (0 = femme, 1 = homme) et ce qu'il devient dans la garde-robe.</summary>
        public bool IsGarment;
        public byte Sex;
        public Garment Garment;

        public void ApplyTo(Needs needs)
        {
            needs[NeedType.Hunger] += Hunger;
            needs[NeedType.Energy] += Energy;
            needs[NeedType.Hygiene] += Hygiene;
            needs[NeedType.Fun] += Fun;
            needs[NeedType.Social] += Social;
        }
    }

    public sealed class Aisle
    {
        public string Id, Name, Icon;

        /// <summary>Rayon de friperie : pièces uniques, à laver avant de les porter.</summary>
        public bool IsSecondHand;

        /// <summary>Un étal de marché : le prix se discute.</summary>
        public bool IsMarket;
        public readonly List<Good> Goods = new List<Good>();
    }

    /// <summary>
    /// Un magasin où l'on entre. Tout vient de Resources/commerces.txt, chargé au démarrage par le jeu et par le serveur,
    /// après les rues (AreaFile) et l'allure des magasins (StoreLooks) : une enseigne ouvre partout où son bâtiment est posé.
    /// Plusieurs magasins peuvent vendre le même rayon, chacun à son prix.
    /// </summary>
    public sealed class Shop
    {
        /// <summary>Après la fermeture, on a encore ce temps (minutes de jeu) pour passer en caisse.</summary>
        public const int GraceMinutes = 30;

        /// <summary>Un article intact se rend pendant une journée de jeu.</summary>
        public const double ReturnMinutes = GameClock.MinutesPerDay;

        /// <summary>Au plus autant d'exemplaires d'un article dans un panier.</summary>
        public const int MaxCount = 12;

        public string Id, Name, CommuneId;

        /// <summary>Le lieu de la rue par lequel on entre, et le plan de l'intérieur.</summary>
        public string PlaceName, PlanId;
        public int Opens, Closes;

        /// <summary>Le niveau de prix de l'enseigne : 100 = le prix écrit dans le rayon.</summary>
        public int PricePercent = 100;

        /// <summary>L'enseigne (clé de StoreLooks) et la taille de l'intérieur ; null pour un magasin au plan fait à la main.</summary>
        public string Brand;
        public StoreSize Size;

        /// <summary>Le centre commercial dont ce magasin est la galerie et ses comptoirs, ou null.</summary>
        public Mall Mall;

        /// <summary>Le magasin de vêtements d'origine, pour ses copies dans les autres centres ; sinon null.</summary>
        public string Boutique;

        /// <summary>Friperie : pièces uniques renouvelées chaque jour, prix à discuter, ni repris ni échangé.</summary>
        public bool IsSecondHand;

        /// <summary>Le prix de cet article se discute ici : la friperie, et tous les étals d'un marché.</summary>
        public bool CanHaggle(Good good) => IsSecondHand || good.Aisle.IsMarket;

        /// <summary>Jours où l'on ouvre les balles (0 = lundi) : beaucoup plus de choix.</summary>
        public readonly List<int> BaleDays = new List<int>();
        public readonly List<Aisle> Aisles = new List<Aisle>();

        static readonly List<Shop> Shops = new List<Shop>();
        static readonly Dictionary<string, Good> Goods = new Dictionary<string, Good>();
        static readonly Dictionary<string, Counter> Counters = new Dictionary<string, Counter>();

        /// <summary>Les clés des boutiques de vêtements qui peuvent ouvrir dans plusieurs centres.</summary>
        static readonly string[] Boutiques = { "kiabien", "hugo", "friperie_adj" };
        internal static bool IsBoutique(string id) => Array.IndexOf(Boutiques, id) >= 0;
        internal static string BoutiqueName(string id) => Shops.Find(shop => shop.Id == id).Name;
        internal static Counter FindCounter(string id) => Counters.TryGetValue(id, out Counter counter) ? counter : null;
        public static IReadOnlyList<Shop> All => Shops;

        public static Good FindGood(string id) => Goods.TryGetValue(id, out Good good) ? good : null;
        public static Shop InPlan(string planId) => Shops.Find(shop => shop.PlanId == planId);
        public static Shop At(string communeId, string placeName) => Shops.Find(shop => shop.CommuneId == communeId && shop.PlaceName == placeName);
        public Aisle FindAisle(string id) => Aisles.Find(aisle => aisle.Id == id);
        public bool Sells(Good good) => Aisles.Contains(good.Aisle);

        /// <summary>Le prix de l'enseigne, arrondi à 50 F.</summary>
        public int PriceOf(Good good) => PricePercent == 100 ? good.Price : Math.Max(50, (good.Price * PricePercent / 100 + 25) / 50 * 50);

        public bool IsOpen(float hour) => hour >= Opens && hour < Closes;

        /// <summary>Les caisses finissent de servir ceux qui sont déjà là.</summary>
        public bool ServesAt(float hour) => hour >= Opens && hour < Closes + GraceMinutes / 60f;
        public string Hours => $"{Opens} h à {Closes} h";

        static byte SexOf(string text) => (byte)(text == "f" ? 0 : 1);
        static GarmentSlot SlotOf(string text) => text == "haut" ? GarmentSlot.Top : text == "bas" ? GarmentSlot.Bottom : GarmentSlot.Shoes;

        public static void Load(string text)
        {
            Shops.Clear();
            Goods.Clear();
            Counters.Clear();
            Mall mall = null;
            var malls = new List<(Mall Mall, string[] Line)>();
            var brands = new Dictionary<string, string[]>();
            StoreInteriors.Forget();
            var aisles = new Dictionary<string, Aisle>();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] part = line.Split(';');
                switch (part[0])
                {
                    case "magasin":
                        Shops.Add(new Shop { Id = part[1], Name = part[2], CommuneId = part[3], PlaceName = part[4], PlanId = part[5], Opens = int.Parse(part[6]), Closes = int.Parse(part[7]) });
                        if (part.Length == 8) break;
                        Shop thrift = Shops[Shops.Count - 1];
                        thrift.IsSecondHand = true;
                        foreach (string day in part[8].Split(' ')) thrift.BaleDays.Add(int.Parse(day));
                        break;
                    case "depart":
                        Closet.SetStart(SexOf(part[1]), SlotOf(part[2]), byte.Parse(part[3]));
                        break;
                    case "habit":
                        foreach (string color in part[9].Split(' '))
                        {
                            byte sex = SexOf(part[3]);
                            var garment = new Garment(SlotOf(part[4]), byte.Parse(part[5]), byte.Parse(color));
                            var piece = new Good
                            {
                                Id = $"{part[1]}.{color}", Aisle = aisles[part[2]], Name = part[6], Price = int.Parse(part[7]), Stock = int.Parse(part[8]), Size = 1, Uses = 1,
                                IsGarment = true, Sex = sex, Garment = garment, Fun = float.Parse(part[10], CultureInfo.InvariantCulture), Social = float.Parse(part[11], CultureInfo.InvariantCulture), Description = part[12]
                            };
                            piece.Aisle.Goods.Add(piece);
                            Goods.Add(piece.Id, piece);
                        }
                        break;
                    case "enseigne":
                        brands.Add(part[1], part);
                        foreach (string areaId in AreaFile.WithStore(part[1])) Open(part, areaId, aisles);
                        break;
                    case "comptoir":
                        Counters.Add(part[1], new Counter { Aisle = part[1], Name = part[2], Model = "facade_" + part[3] });
                        break;
                    // Les comptoirs d'un magasin dont le plan est dessiné à la main.
                    case "galerie":
                        Shop host = Shops.Find(shop => shop.Id == part[1]);
                        foreach (string counter in part[2].Split(' ')) host.Aisles.Add(aisles[counter]);
                        break;
                    case "centre":
                        mall = new Mall { Key = part[1], Width = int.Parse(part[2]), HasEscalators = part[3].Contains("E"), HasStairs = part[3].Contains("S"), IsMarket = part[3].Contains("M"), HasElevator = part[3].Contains("A"), Centerpiece = part[4] == "-" ? null : part[4] };
                        malls.Add((mall, part));
                        break;
                    case "niveau":
                        mall.Levels.Add(part[1].Split(' '));
                        break;
                    case "rayon":
                        // « - » : un rayon que seules les enseignes proposent.
                        Shop owner = Shops.Find(shop => shop.Id == part[3]);
                        var aisle = new Aisle { Id = part[1], Name = part[2], IsSecondHand = owner?.IsSecondHand == true, IsMarket = FindCounter(part[1])?.Model.StartsWith("facade_marche_", StringComparison.Ordinal) == true, Icon = part[4] };
                        owner?.Aisles.Add(aisle);
                        aisles.Add(aisle.Id, aisle);
                        break;
                    case "article":
                        float Number(int i) => float.Parse(part[i], CultureInfo.InvariantCulture);
                        var good = new Good
                        {
                            Id = part[1], Aisle = aisles[part[2]], Name = part[3], Price = int.Parse(part[4]), Stock = int.Parse(part[5]), Size = int.Parse(part[6]), Uses = int.Parse(part[7]),
                            IsForHome = part[8] == "1", IsOnSpot = part[8] == "2", Meals = int.Parse(part[9]), Hunger = Number(10), Energy = Number(11), Hygiene = Number(12), Fun = Number(13), Social = Number(14), Description = part[15]
                        };
                        good.Aisle.Goods.Add(good);
                        Goods.Add(good.Id, good);
                        break;
                    default: throw new FormatException("commerces.txt : " + line);
                }
            }
            foreach ((Mall built, string[] words) in malls)
            {
                foreach (string areaId in AreaFile.WithStore(built.Key)) Open(built, words, areaId, aisles, brands);
                // Le même centre se voit aussi dans la rue de sa commune.
                if (words.Length > 7) Open(built, words, words[7], aisles, brands);
            }
        }

        /// <summary>« centre ; clé ; longueur ; E escalators, S escaliers, A ascenseur, M marché ; milieu ; ouverture ; fermeture ; commune » : la galerie, puis chaque magasin où l'on entre.</summary>
        static void Open(Mall mall, string[] part, string areaId, Dictionary<string, Aisle> aisles, Dictionary<string, string[]> brands)
        {
            string name = StoreLooks.Of(mall.Key).Name;
            var gallery = new Shop
            {
                Id = mall.Key + "@" + areaId, Name = name, PlaceName = name, CommuneId = areaId, PlanId = StoreInteriors.PlanOf(mall.Key, areaId), Opens = int.Parse(part[5]), Closes = int.Parse(part[6]), Mall = mall
            };
            Shops.Add(gallery);
            foreach (string[] level in mall.Levels)
                foreach (string item in level)
                {
                    if (Counters.ContainsKey(item)) gallery.Aisles.Add(aisles[item]);
                    else if (item.StartsWith("grand:", StringComparison.Ordinal)) Open(brands[item.Substring(6)], gallery.PlanId, aisles);
                    else if (IsBoutique(item))
                    {
                        Shop first = Shops.Find(shop => shop.Id == item);
                        // Celui d'origine est déjà dans cette galerie.
                        if (first.CommuneId == gallery.PlanId) continue;
                        var copy = new Shop
                        {
                            Id = item + "@" + gallery.PlanId, Name = first.Name, PlaceName = first.Name, CommuneId = gallery.PlanId, PlanId = StoreInteriors.PlanOf(item, gallery.PlanId),
                            Opens = gallery.Opens, Closes = gallery.Closes, Boutique = item, IsSecondHand = first.IsSecondHand
                        };
                        copy.BaleDays.AddRange(first.BaleDays);
                        copy.Aisles.AddRange(first.Aisles);
                        Shops.Add(copy);
                    }
                }
        }

        /// <summary>« enseigne ; clé ; taille ; ouverture ; fermeture ; prix en % ; rayons ». Elle ouvre dans un quartier, ou au bout d'une galerie.</summary>
        static void Open(string[] part, string areaId, Dictionary<string, Aisle> aisles)
        {
            string name = StoreLooks.Of(part[1]).Name;
            var shop = new Shop
            {
                Id = part[1] + "@" + areaId, Name = name, CommuneId = areaId, PlaceName = name, PlanId = StoreInteriors.PlanOf(part[1], areaId),
                Opens = int.Parse(part[3]), Closes = int.Parse(part[4]), PricePercent = int.Parse(part[5]), Brand = part[1], Size = (StoreSize)Enum.Parse(typeof(StoreSize), part[2])
            };
            foreach (string aisle in part[6].Split(' ')) shop.Aisles.Add(aisles[aisle]);
            Shops.Add(shop);
        }
    }

    /// <summary>Ce que le client veut payer. Le total est celui qu'il a vu : si le prix a changé, rien n'est débité.</summary>
    public sealed class Basket
    {
        /// <summary>Numéro tiré par le téléphone : un même panier ne se paie qu'une fois.</summary>
        public int Ticket;
        public int Total;
        public readonly Dictionary<Good, int> Lines = new Dictionary<Good, int>();

        public int Size
        {
            get
            {
                int size = 0;
                foreach (KeyValuePair<Good, int> line in Lines) size += line.Key.Size * line.Value;
                return size;
            }
        }

        public int Cost(Func<Good, int> price)
        {
            int cost = 0;
            foreach (KeyValuePair<Good, int> line in Lines) cost += price(line.Key) * line.Value;
            return cost;
        }

        /// <summary>« ticket total article:nombre ... »</summary>
        public string Write()
        {
            string text = $"{Ticket} {Total}";
            foreach (KeyValuePair<Good, int> line in Lines) text += $" {line.Key.Id}:{line.Value}";
            return text;
        }

        /// <summary>Renvoie null si le texte n'est pas un panier valable.</summary>
        public static Basket Read(string text)
        {
            string[] parts = text.Split(' ');
            var basket = new Basket();
            if (parts.Length < 3 || !int.TryParse(parts[0], out basket.Ticket) || basket.Ticket <= 0 || !int.TryParse(parts[1], out basket.Total)) return null;
            for (int i = 2; i < parts.Length; i++)
            {
                string[] line = parts[i].Split(':');
                Good good = Shop.FindGood(line[0]);
                if (line.Length != 2 || good == null || basket.Lines.ContainsKey(good)) return null;
                if (!int.TryParse(line[1], out int count) || count < 1 || count > Shop.MaxCount) return null;
                basket.Lines.Add(good, count);
            }
            return basket;
        }
    }
}
