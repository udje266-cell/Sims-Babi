using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SimsBabi.Core
{
    /// <summary>Un article d'UriEx : un meuble de la boutique, ou un article d'un magasin.</summary>
    public sealed class OnlineItem
    {
        public FurnitureDefinition Furniture;
        public Good Good;

        /// <summary>« f » pour un meuble, « g » pour un article, puis son identifiant.</summary>
        public string Key => Furniture != null ? "f" + Furniture.Id : "g" + Good.Id;
        public string Name => Furniture != null ? Furniture.Name : Good.Name;

        /// <summary>Le même prix qu'en boutique : on paie la livraison, pas l'application.</summary>
        public int Price => Furniture != null ? Furniture.Price : Good.Price;

        public static OnlineItem Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string id = key.Substring(1);
            if (key[0] == 'f')
            {
                FurnitureDefinition found = null;
                foreach (FurnitureDefinition one in FurnitureCatalog.All)
                    if (one.Id == id) found = one;
                return found != null && (Family.IsShown || found.Department != Department.Kids) ? new OnlineItem { Furniture = found } : null;
            }
            Good good = key[0] == 'g' ? Shop.FindGood(id) : null;
            return good != null && OnlineStore.Sells(good) ? new OnlineItem { Good = good } : null;
        }
    }

    /// <summary>Un rayon d'UriEx. Un même meuble peut être dans deux rayons : un frigo est en cuisine et en électroménager.</summary>
    public sealed class OnlineSection
    {
        public readonly string Name, Icon, Picture;

        /// <summary>« Rayon » ou « Rayon/Famille » de la boutique de meubles.</summary>
        internal readonly string[] Furniture;
        /// <summary>Rayons des magasins (commerces.txt).</summary>
        internal readonly string[] Aisles;

        internal OnlineSection(string name, string icon, string picture, string[] furniture, params string[] aisles)
        {
            Name = name;
            Icon = icon;
            Picture = picture;
            Furniture = furniture;
            Aisles = aisles;
        }
    }

    /// <summary>
    /// UriEx, la boutique en ligne : tout ce qui est modélisé, au même endroit, avec une recherche. Rien n'y est inventé : les meubles viennent de la boutique
    /// (HomeStoreCatalog), les vêtements et les articles des magasins (commerces.txt). Les ingrédients y sont aussi : livrés, ils vont droit dans les provisions. Ce qui se sert sur place ou vient des friperies reste en magasin.
    /// </summary>
    public static class OnlineStore
    {
        static readonly string[] None = { };

        public static readonly IReadOnlyList<OnlineSection> Sections = new[]
        {
            new OnlineSection("Vêtements", "vetement", "h_haut_8", None, "k_hauts", "h_hauts", "k_bas", "h_bas", "k_chaussures", "h_chaussures"),
            new OnlineSection("Électroménager", "frigo", "fridge", new[] { "Kitchen/Froid", "Kitchen/Cuisson", "Laundry/Lave-linge", "Climate", "Living/Télés", "Living/Son et jeux", "Office/Ordinateurs" }),
            new OnlineSection("Cuisine", "courses", "article_tomate_fraiche", None, "m_vivres", "m_viande", "m_poisson", "frais", "epicerie", "m_epices", "boulangerie", "boissons"),
            new OnlineSection("Coin cuisine", "cuisine", "stove", new[] { "Kitchen", "Dining" }, "m_ustensiles"),
            new OnlineSection("Meubles", "meuble", "sofa", new[] { "Living", "Bedroom", "Kids", "Bathroom", "Laundry", "Office" }),
            new OnlineSection("Décoration", "etoile", "art_portrait", new[] { "Decor", "Light", "Garden" }, "maison", "m_masques", "m_pagnes"),
            new OnlineSection("Loisirs", "loisirs", "radio", new[] { "Leisure" }, "livres", "jouets", "sport", "accessoires"),
            new OnlineSection("Beauté, hygiène", "hygiene", "article_parfum", None, "parfums", "m_beaute", "bijoux", "m_perles", "lunettes", "hygiene", "menage"),
        };

        /// <summary>Ce qui se commande : rangé dans un rayon d'UriEx, et ni service sur place ni friperie.</summary>
        public static bool Sells(Good good)
        {
            if (good.IsOnSpot || good.Aisle.IsSecondHand) return false;
            foreach (OnlineSection section in Sections)
                if (Array.IndexOf(section.Aisles, good.Aisle.Id) >= 0) return true;
            return false;
        }

        /// <summary>Le titre d'une famille : celle du meuble, ou « Hauts et robes », ou le comptoir du magasin.</summary>
        static string GroupOf(Good good) => good.IsGarment ? good.Aisle.Name : good.Aisle.Id == "hygiene" || good.Aisle.Id == "menage" ? "Hygiène, ménage"
            : good.Aisle.Id == "parfums" || good.Aisle.Id == "m_beaute" ? "Parfums, soins" : good.Aisle.Id == "bijoux" || good.Aisle.Id == "m_perles" || good.Aisle.Id == "lunettes" ? "Bijoux, lunettes"
            : good.Aisle.Id == "livres" ? "Livres, son" : good.Aisle.Id == "jouets" ? "Jouets" : good.Aisle.Id == "sport" ? "Sport" : good.Aisle.Id == "accessoires" ? "Téléphone"
            : good.Aisle.Id == "m_vivres" ? "Légumes, fruits" : good.Aisle.Id == "m_viande" ? "Viandes" : good.Aisle.Id == "m_poisson" ? "Poissons" : good.Aisle.Id == "frais" ? "Produits frais"
            : good.Aisle.Id == "epicerie" ? "Épicerie" : good.Aisle.Id == "m_epices" ? "Épices, sauces" : good.Aisle.Id == "boulangerie" ? "Pain, gâteaux" : good.Aisle.Id == "boissons" ? "Boissons"
            : good.Aisle.Id == "m_ustensiles" ? "Ustensiles" : "Petits objets";

        /// <param name="sex">La coupe du joueur : 0 = femme, 1 = homme.</param>
        /// <returns>Chaque famille et ses articles. Un vêtement n'y est qu'une fois, dans sa première couleur (voir ColorsOf).</returns>
        public static List<KeyValuePair<string, List<OnlineItem>>> In(OnlineSection section, int sex)
        {
            var groups = new List<KeyValuePair<string, List<OnlineItem>>>();
            void Add(string group, OnlineItem item)
            {
                int index = groups.FindIndex(one => one.Key == group);
                if (index < 0)
                {
                    index = groups.Count;
                    groups.Add(new KeyValuePair<string, List<OnlineItem>>(group, new List<OnlineItem>()));
                }
                groups[index].Value.Add(item);
            }
            foreach (string part in section.Furniture)
            {
                string[] words = part.Split('/');
                var department = (Department)Enum.Parse(typeof(Department), words[0]);
                if (department == Department.Kids && !Family.IsShown) continue;
                foreach (FurnitureDefinition item in HomeStore.In(department))
                    if (words.Length == 1 || item.Group == words[1]) Add(words.Length == 1 || item.Group == words[1] ? item.Group : words[1], new OnlineItem { Furniture = item });
            }
            foreach (string id in section.Aisles)
                foreach (Good good in GoodsIn(id))
                    if (Sells(good) && (!good.IsGarment || good.Sex == sex % 2 && ColorsOf(good)[0] == good)) Add(GroupOf(good), new OnlineItem { Good = good });
            return groups;
        }

        static IReadOnlyList<Good> GoodsIn(string aisleId)
        {
            foreach (Shop shop in Shop.All)
                if (shop.FindAisle(aisleId) is Aisle aisle) return aisle.Goods;
            return new Good[0];
        }

        /// <summary>Le même vêtement dans toutes ses couleurs, dans l'ordre du magasin.</summary>
        public static List<Good> ColorsOf(Good good)
        {
            string model = good.Id.Substring(0, good.Id.LastIndexOf('.') + 1);
            return good.IsGarment ? good.Aisle.Goods.FindAll(one => one.Id.StartsWith(model, StringComparison.Ordinal) && one.Id.Length > model.Length && one.Id.IndexOf('.', model.Length) < 0) : new List<Good> { good };
        }

        /// <summary>Les articles dont le nom, la famille, la marque ou le rayon contient chaque mot cherché, sans tenir compte des accents.</summary>
        public static List<OnlineItem> Search(string text, int sex)
        {
            string[] words = Plain(text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var found = new List<OnlineItem>();
            if (words.Length == 0) return found;
            var seen = new HashSet<string>();
            foreach (OnlineSection section in Sections)
                foreach (KeyValuePair<string, List<OnlineItem>> group in In(section, sex))
                    foreach (OnlineItem item in group.Value)
                    {
                        if (seen.Contains(item.Key)) continue;
                        string where = Plain($"{item.Name} {group.Key} {section.Name} {item.Furniture?.Brand}");
                        if (!Array.TrueForAll(words, word => where.Contains(Singular(word)))) continue;
                        seen.Add(item.Key);
                        found.Add(item);
                    }
            return found;
        }

        static string Singular(string word) => word.Length > 3 && (word.EndsWith("s", StringComparison.Ordinal) || word.EndsWith("x", StringComparison.Ordinal)) ? word.Substring(0, word.Length - 1) : word;

        static string Plain(string text)
        {
            var plain = new StringBuilder();
            foreach (char letter in text.ToLowerInvariant().Replace("œ", "oe").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark) plain.Append(char.IsLetterOrDigit(letter) ? letter : ' ');
            return plain.ToString();
        }
    }

    /// <summary>Ce que le client commande. Le total est celui qu'il a vu, livraison comprise : si un prix a changé, rien n'est débité.</summary>
    public sealed class OnlineBasket
    {
        public const int MaxLines = 10, MaxCount = 20;

        /// <summary>Numéro tiré par le téléphone : une même commande ne se paie qu'une fois.</summary>
        public int Ticket;
        public int Total;
        public readonly List<KeyValuePair<OnlineItem, int>> Lines = new List<KeyValuePair<OnlineItem, int>>();

        public int CountOf(string key) => Lines.Find(line => line.Key?.Key == key).Value;

        /// <summary>Change le nombre d'exemplaires ; zéro retire l'article. Un vêtement ne se prend qu'une fois.</summary>
        public void Set(OnlineItem item, int count)
        {
            count = Math.Max(0, Math.Min(item.Good != null && item.Good.IsGarment ? 1 : MaxCount, count));
            int index = Lines.FindIndex(line => line.Key.Key == item.Key);
            if (index < 0 && (count == 0 || Lines.Count >= MaxLines)) return;
            if (index < 0) Lines.Add(new KeyValuePair<OnlineItem, int>(item, count));
            else if (count == 0) Lines.RemoveAt(index);
            else Lines[index] = new KeyValuePair<OnlineItem, int>(item, count);
        }

        public long Cost
        {
            get
            {
                long cost = OnlineOrders.Fee;
                foreach (KeyValuePair<OnlineItem, int> line in Lines) cost += (long)line.Key.Price * line.Value;
                return cost;
            }
        }

        /// <summary>« ticket total article:nombre ... »</summary>
        public string Write()
        {
            string text = $"{Ticket} {Total}";
            foreach (KeyValuePair<OnlineItem, int> line in Lines) text += $" {line.Key.Key}:{line.Value}";
            return text;
        }

        /// <summary>Renvoie null si le texte n'est pas une commande valable.</summary>
        public static OnlineBasket Read(string text)
        {
            string[] parts = text.Split(' ');
            var basket = new OnlineBasket();
            if (parts.Length < 3 || parts.Length > 2 + MaxLines || !int.TryParse(parts[0], out basket.Ticket) || basket.Ticket <= 0 || !int.TryParse(parts[1], out basket.Total)) return null;
            for (int i = 2; i < parts.Length; i++)
            {
                string[] line = parts[i].Split(':');
                OnlineItem item = OnlineItem.Find(line[0]);
                if (line.Length != 2 || item == null || basket.CountOf(item.Key) > 0 || !int.TryParse(line[1], out int count) || count < 1) return null;
                basket.Set(item, count);
                if (basket.CountOf(item.Key) != count) return null;
            }
            return basket;
        }
    }

    [Serializable]
    public sealed class OnlineOrder
    {
        public int ticket, total;

        /// <summary>Heure du jeu où le colis arrive (GameClock.TotalMinutes).</summary>
        public double arrivesAt;

        /// <summary>Clés d'article (OnlineItem.Key), une par exemplaire.</summary>
        public List<string> items = new List<string>();
    }

    /// <summary>
    /// Les commandes UriEx du joueur. Un colis arrive devant sa porte, même s'il est sorti ou a quitté le jeu. Il le ramasse, puis le range : un vêtement va dans
    /// la garde-robe, un petit article sur les étagères, et un meuble attend dans son carton, déjà payé, qu'on lui choisisse une place (voir World.TryBuy).
    /// Oublié dehors un jour entier, le gardien le rentre : rien ne se perd, et personne ne meurt de faim à côté de ses courses.
    /// </summary>
    public sealed class OnlineOrders
    {
        /// <summary>Livraison : un prix par commande, et deux heures de jeu, soit deux minutes et demie pour de vrai.</summary>
        public const int Fee = 1500, DeliveryMinutes = 120;
        /// <summary>MaxItems : tout ce qui est payé et pas rangé tient dans un seul message au téléphone.</summary>
        public const int MaxOrders = 5, MaxBoxes = 60, MaxItems = 300, DoorMinutes = (int)GameClock.MinutesPerDay;

        readonly World world;
        readonly List<OnlineOrder> waiting = new List<OnlineOrder>();
        readonly List<OnlineOrder> door = new List<OnlineOrder>();
        readonly List<string> boxes = new List<string>();

        /// <summary>Le dernier numéro payé : la même demande, renvoyée après une coupure, ne se paie pas deux fois.</summary>
        int lastTicket;

        /// <summary>Augmente à chaque changement, pour ne l'envoyer qu'alors.</summary>
        public int Version { get; private set; }

        /// <summary>En route, de la plus proche à la plus lointaine.</summary>
        public IReadOnlyList<OnlineOrder> Waiting => waiting;

        /// <summary>Arrivés, devant la porte ; le premier est celui que l'on ramasse.</summary>
        public IReadOnlyList<OnlineOrder> Door => door;

        /// <summary>Le premier colis est dans les bras du joueur.</summary>
        public bool IsInHands { get; private set; }

        /// <summary>Un jeu d'avant ne sait pas ramasser un colis : pour lui, tout arrive directement rangé.</summary>
        public bool GoesInside { get; set; }

        /// <summary>Identifiants des meubles livrés, pas encore posés.</summary>
        public IReadOnlyList<string> Boxes => boxes;
        public bool IsEmpty => waiting.Count + door.Count + boxes.Count == 0;

        internal OnlineOrders(World world) => this.world = world;

        public bool HasBox(FurnitureDefinition item) => item != null && boxes.Contains(item.Id);

        internal void TakeBox(FurnitureDefinition item)
        {
            if (boxes.Remove(item.Id)) Version++;
        }

        internal void PutBox(FurnitureDefinition item)
        {
            boxes.Add(item.Id);
            Version++;
        }

        /// <summary>La dernière commande passée est bien celle-ci.</summary>
        public bool HasPaid(int ticket) => ticket != 0 && ticket == lastTicket;

        /// <summary>Ce vêtement est déjà à lui, dans son sac ou en route.</summary>
        public bool IsOwned(Good good) => good.IsGarment && (world.Closet.Has(good.Garment) || world.Bag.Holds(good.Garment) || Pending.Exists(order => order.items.Exists(key => OnlineItem.Find(key)?.Good is Good other && other.IsGarment && other.Garment.Equals(good.Garment))));

        /// <param name="sex">La coupe de celui qui commande.</param>
        public string WhyCannotOrder(OnlineBasket basket, int sex)
        {
            if (world.Law.IsJailed) return "Pas de colis en prison";
            if (!world.HasHome || world.IsStaying) return "Il te faut un logement à toi pour recevoir un colis";
            if (basket.Lines.Count == 0) return "Ton panier est vide";
            if (basket.Cost != basket.Total) return "Un prix a changé. Regarde ton panier avant de payer";
            if (waiting.Count >= MaxOrders) return $"Déjà {MaxOrders} colis en route : attends-en un";
            if (waiting.Count + door.Count >= 2 * MaxOrders) return "Trop de colis devant ta porte : range-les d'abord";
            int clothes = 0, room = 0, furniture = 0, all = 0;
            foreach (KeyValuePair<OnlineItem, int> line in basket.Lines)
            {
                Good good = line.Key.Good;
                all += line.Value;
                if (good == null) furniture += line.Value;
                else if (good.Meals > 0) continue;
                else if (!good.IsGarment) room += good.Size * line.Value;
                else
                {
                    if (good.Sex != sex % 2) return $"{good.Name} : ce n'est pas ta coupe";
                    if (IsOwned(good)) return $"{good.Name} : tu l'as déjà dans cette couleur";
                    clothes++;
                }
            }
            foreach (OnlineOrder order in Pending)
                foreach (string key in order.items)
                {
                    OnlineItem item = OnlineItem.Find(key);
                    all++;
                    if (item == null) continue;
                    if (item.Furniture != null) furniture++;
                    else if (item.Good.IsGarment) clothes++;
                    else if (item.Good.Meals == 0) room += item.Good.Size;
                }
            if (all > MaxItems) return "Trop d'articles en attente : range d'abord tes colis";
            if (clothes > 0 && world.Closet.Garments.Count + clothes > Closet.Capacity) return "Ta garde-robe est pleine";
            if (room > 0 && world.Bag.ShelfUsed + room > Bag.ShelfCapacity) return "Tes étagères sont pleines";
            return boxes.Count + furniture > MaxBoxes ? "Trop de cartons chez toi : pose d'abord tes meubles" : null;
        }

        /// <summary>Paie et fait partir le colis, ou ne change rien et dit pourquoi.</summary>
        public string Order(OnlineBasket basket, int sex, bool withWave)
        {
            if (basket.Ticket == lastTicket) return "";
            string problem = WhyCannotOrder(basket, sex);
            if (problem != null) return problem;
            if (withWave && world.Wave.IsBlocked) return "Compte La Vague bloqué pour vérification";
            if (withWave ? !world.Wave.TryPay(basket.Total, "UriEx") : !world.TrySpend(basket.Total)) return withWave ? "Solde La Vague insuffisant" : "Pas assez de liquide";
            lastTicket = basket.Ticket;
            var order = new OnlineOrder { ticket = basket.Ticket, total = basket.Total, arrivesAt = world.Clock.TotalMinutes + DeliveryMinutes };
            foreach (KeyValuePair<OnlineItem, int> line in basket.Lines)
                for (int i = 0; i < line.Value; i++) order.items.Add(line.Key.Key);
            waiting.Add(order);
            Version++;
            return null;
        }

        /// <summary>Payés et pas encore rangés : en route, ou devant la porte.</summary>
        List<OnlineOrder> Pending
        {
            get
            {
                var all = new List<OnlineOrder>(waiting);
                all.AddRange(door);
                return all;
            }
        }

        internal void Tick()
        {
            // Sans logement à soi, le colis attend au dépôt : rien ne se perd.
            if (!world.HasHome || world.IsStaying) return;
            while (waiting.Count > 0 && world.Clock.TotalMinutes >= waiting[0].arrivesAt)
            {
                door.Add(waiting[0]);
                waiting.RemoveAt(0);
                Version++;
                if (!GoesInside) world.Notify("UriEx : ton colis est devant ta porte. Va le ramasser, puis range-le.");
            }
            // Parti avec son colis dans les bras : il l'a reposé devant la porte.
            if (IsInHands && IsOut)
            {
                IsInHands = false;
                Version++;
            }
            while (door.Count > 0 && (GoesInside || world.Clock.TotalMinutes >= door[0].arrivesAt + DoorMinutes)) PutAway(!GoesInside);
        }

        bool IsOut => world.IsOutside || world.Player.State == SimState.Away;

        /// <summary>Le contenu du premier colis trouve sa place.</summary>
        /// <param name="isLate">Personne ne l'a ramassé : c'est le gardien qui le rentre.</param>
        void PutAway(bool isLate)
        {
            OnlineOrder order = door[0];
            door.RemoveAt(0);
            IsInHands = false;
            int furniture = 0, meals = 0;
            foreach (string key in order.items)
            {
                OnlineItem item = OnlineItem.Find(key);
                if (item?.Furniture != null)
                {
                    boxes.Add(item.Furniture.Id);
                    furniture++;
                }
                else if (item != null && item.Good.Meals > 0)
                {
                    world.Store(item.Good.Meals);
                    meals += item.Good.Meals;
                }
                else if (item != null) world.Bag.Deliver(item.Good, order.ticket);
            }
            Version++;
            string told = furniture > 0 ? "Pose tes meubles : « Meubler », puis « Mes colis »." : meals > 0 ? $"{meals} repas de plus à cuisiner." : "Tout est rangé.";
            world.Notify((isLate ? "UriEx : ton colis traînait dehors, le gardien l'a rentré. " : GoesInside ? "UriEx : ton colis est chez toi. " : "") + told);
        }

        /// <summary>Renvoie null s'il peut ramasser le colis, ou ranger celui qu'il porte ; sinon la raison.</summary>
        public string WhyCannotHandle() => door.Count == 0 ? "Aucun colis devant ta porte" : IsOut ? "Rentre d'abord chez toi" : null;

        /// <summary>Où un colis est posé, devant la porte : le premier à gauche, le suivant à droite.</summary>
        public static Cell SpotOf(int rank) => HomeTemplate.Entrance + new Cell(rank % 2 == 0 ? -1 : 1, 0);

        /// <summary>Il va devant la porte et ramasse le premier colis.</summary>
        public bool Take()
        {
            SimAgent player = world.Player;
            if (WhyCannotHandle() != null || IsInHands || player.Current?.Then == Activity.TakeParcel || player.Current?.Activity == Activity.TakeParcel) return false;
            return player.Command(SimOrder.GoAndDo(Activity.TakeParcel, new[] { HomeTemplate.Entrance }, SpotOf(0)));
        }

        /// <summary>Il porte le colis là où va l'essentiel : au frigo, à l'armoire, ou juste derrière la porte.</summary>
        public bool Store()
        {
            SimAgent player = world.Player;
            if (WhyCannotHandle() != null || !IsInHands || player.Current?.Then == Activity.StoreParcel || player.Current?.Activity == Activity.StoreParcel) return false;
            Furniture place = PlaceFor(door[0]);
            Cell inside = HomeTemplate.Entrance + new Cell(0, 1);
            return player.Command(place != null ? SimOrder.GoAndDo(Activity.StoreParcel, world.CellsToUse(place), place.Origin)
                : SimOrder.GoAndDo(Activity.StoreParcel, new[] { world.Grid.IsFree(inside) ? inside : HomeTemplate.Entrance }, inside + new Cell(0, 1)));
        }

        Furniture PlaceFor(OnlineOrder order)
        {
            bool isFood = order.items.Exists(key => OnlineItem.Find(key)?.Good?.Meals > 0), isDress = order.items.Exists(key => OnlineItem.Find(key)?.Good?.IsGarment == true);
            if (!isFood && !isDress) return null;
            foreach (Furniture item in world.Furniture)
            {
                bool fits = isFood ? item.Definition.Kind == "fridge" : item.Definition.Group == "Armoires";
                if (fits && world.Route(world.Player.Cell, world.CellsToUse(item)) != null) return item;
            }
            return null;
        }

        internal void OnTaken()
        {
            if (door.Count == 0 || IsInHands) return;
            IsInHands = true;
            Version++;
        }

        internal void OnStored()
        {
            if (door.Count > 0 && IsInHands) PutAway(false);
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            data.orders = new List<OnlineOrder>(waiting);
            data.boxes = new List<string>(boxes);
            data.lastOrder = lastTicket;
            data.parcels = new List<OnlineOrder>(door);
            data.holdsParcel = IsInHands;
        }

        internal void LoadFrom(SaveData data)
        {
            waiting.Clear();
            boxes.Clear();
            door.Clear();
            if (data.parcels != null) door.AddRange(data.parcels);
            IsInHands = data.holdsParcel && door.Count > 0;
            if (data.orders != null) waiting.AddRange(data.orders);
            // Un meuble retiré du catalogue disparaît des cartons sans gêner la partie.
            if (data.boxes != null) boxes.AddRange(data.boxes.FindAll(id => OnlineItem.Find("f" + id) != null));
            lastTicket = data.lastOrder;
            Version++;
        }
    }
}
