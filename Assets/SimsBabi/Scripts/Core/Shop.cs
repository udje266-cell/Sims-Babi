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

        /// <summary>Friperie : pièces uniques renouvelées chaque jour, prix à discuter, ni repris ni échangé.</summary>
        public bool IsSecondHand;

        /// <summary>Jours où l'on ouvre les balles (0 = lundi) : beaucoup plus de choix.</summary>
        public readonly List<int> BaleDays = new List<int>();
        public readonly List<Aisle> Aisles = new List<Aisle>();

        static readonly List<Shop> Shops = new List<Shop>();
        static readonly Dictionary<string, Good> Goods = new Dictionary<string, Good>();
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
                        Open(part, aisles);
                        break;
                    case "rayon":
                        // « - » : un rayon que seules les enseignes proposent.
                        Shop owner = Shops.Find(shop => shop.Id == part[3]);
                        var aisle = new Aisle { Id = part[1], Name = part[2], IsSecondHand = owner?.IsSecondHand == true, Icon = part[4] };
                        owner?.Aisles.Add(aisle);
                        aisles.Add(aisle.Id, aisle);
                        break;
                    case "article":
                        float Number(int i) => float.Parse(part[i], CultureInfo.InvariantCulture);
                        var good = new Good
                        {
                            Id = part[1], Aisle = aisles[part[2]], Name = part[3], Price = int.Parse(part[4]), Stock = int.Parse(part[5]), Size = int.Parse(part[6]), Uses = int.Parse(part[7]),
                            IsForHome = part[8] == "1", Meals = int.Parse(part[9]), Hunger = Number(10), Energy = Number(11), Hygiene = Number(12), Fun = Number(13), Social = Number(14), Description = part[15]
                        };
                        good.Aisle.Goods.Add(good);
                        Goods.Add(good.Id, good);
                        break;
                    default: throw new FormatException("commerces.txt : " + line);
                }
            }
        }

        /// <summary>« enseigne ; clé ; taille ; ouverture ; fermeture ; prix en % ; rayons » : un magasin par quartier où son bâtiment est posé.</summary>
        static void Open(string[] part, Dictionary<string, Aisle> aisles)
        {
            foreach (string areaId in AreaFile.WithStore(part[1]))
            {
                var shop = new Shop
                {
                    Id = part[1] + "@" + areaId, Name = StoreLooks.Of(part[1]).Name, CommuneId = areaId, PlaceName = StoreLooks.Of(part[1]).Name, PlanId = StoreInteriors.PlanOf(part[1], areaId),
                    Opens = int.Parse(part[3]), Closes = int.Parse(part[4]), PricePercent = int.Parse(part[5]), Brand = part[1], Size = (StoreSize)Enum.Parse(typeof(StoreSize), part[2])
                };
                foreach (string aisle in part[6].Split(' ')) shop.Aisles.Add(aisles[aisle]);
                Shops.Add(shop);
            }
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
