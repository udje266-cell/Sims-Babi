using System;
using System.Collections.Generic;
using System.Globalization;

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
        public Shop Shop;
        public readonly List<Good> Goods = new List<Good>();
    }

    /// <summary>Un magasin où l'on entre. Tout vient de Resources/commerces.txt, chargé au démarrage par le jeu et par le serveur.</summary>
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
        public readonly List<Aisle> Aisles = new List<Aisle>();

        static readonly List<Shop> Shops = new List<Shop>();
        static readonly Dictionary<string, Good> Goods = new Dictionary<string, Good>();
        public static IReadOnlyList<Shop> All => Shops;

        public static Good FindGood(string id) => Goods.TryGetValue(id, out Good good) ? good : null;
        public static Shop InPlan(string planId) => Shops.Find(shop => shop.PlanId == planId);
        public static Shop At(string communeId, string placeName) => Shops.Find(shop => shop.CommuneId == communeId && shop.PlaceName == placeName);
        public Aisle FindAisle(string id) => Aisles.Find(aisle => aisle.Id == id);

        public bool IsOpen(float hour) => hour >= Opens && hour < Closes;

        /// <summary>Les caisses finissent de servir ceux qui sont déjà là.</summary>
        public bool ServesAt(float hour) => hour >= Opens && hour < Closes + GraceMinutes / 60f;
        public string Hours => $"{Opens} h à {Closes} h";

        public static void Load(string text)
        {
            Shops.Clear();
            Goods.Clear();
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
                        break;
                    case "rayon":
                        var aisle = new Aisle { Id = part[1], Name = part[2], Shop = Shops.Find(shop => shop.Id == part[3]), Icon = part[4] };
                        aisle.Shop.Aisles.Add(aisle);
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
