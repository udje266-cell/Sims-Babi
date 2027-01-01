using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les magasins où l'on entre. Le serveur tient les rayons, communs à tous les exemplaires du magasin, et encaisse :
    /// place dans le sac, stock, prix et solde sont vérifiés avant de prendre quoi que ce soit.
    /// </summary>
    public sealed partial class GameServer
    {
        const int WarningMinutes = 30;

        /// <summary>Friperie : part des articles sortis un jour ordinaire et un jour de balle, offres possibles, et prix le plus bas accepté.</summary>
        const double DailyChoice = .22, BaleDayChoice = .5;
        const int MaxOffers = 3;
        const double LowestShare = .5, LowestSpread = .25;

        /// <summary>Ce qui reste en rayon aujourd'hui.</summary>
        sealed class Shelves
        {
            public int Day = -1;
            public string Announced = "";
            public readonly Dictionary<Good, int> Left = new Dictionary<Good, int>(), Prices = new Dictionary<Good, int>();
        }

        readonly Dictionary<Shop, Shelves> shelves = new Dictionary<Shop, Shelves>();

        static Commune MallOf(Shop shop) => new Commune { Id = shop.PlanId, Name = shop.PlaceName, Rents = new int[Housing.Count] };
        static Shop ShopOf(Player player) => player.Instance != null ? Shop.InPlan(player.District.Commune.Id) : null;
        GameClock GameTime => new GameClock(SharedTime.At(utcNow()));

        Shelves ShelvesOf(Shop shop)
        {
            if (!shelves.TryGetValue(shop, out Shelves found)) shelves.Add(shop, found = new Shelves());
            int day = GameTime.Day;
            if (found.Day == day) return found;
            found.Day = day;
            found.Left.Clear();
            found.Prices.Clear();
            // Le tirage ne dépend que du jour et du magasin : un redémarrage du serveur garde les mêmes pièces.
            var luck = new Random(day * 397 + shop.Aisles.Count + shop.Id.Sum(letter => letter * 31));
            bool isBaleDay = IsBaleDay(shop);
            foreach (Aisle aisle in shop.Aisles)
                foreach (Good good in aisle.Goods)
                {
                    int price = shop.PriceOf(good);
                    if (shop.IsSecondHand)
                    {
                        bool isThere = luck.NextDouble() < (isBaleDay ? BaleDayChoice : DailyChoice);
                        // L'étiquette laisse de la marge pour discuter ; un jour de balle, le premier choix coûte un peu plus.
                        price = Math.Max(100, (int)Math.Round(price * (.9 + luck.NextDouble() * .8) * (isBaleDay ? 1.15 : 1) / 50) * 50);
                        if (!isThere) continue;
                    }
                    // Au marché, l'étiquette aussi laisse de la marge pour discuter.
                    else if (shop.CanHaggle(good)) price = (int)Math.Round(price * (1.2 + luck.NextDouble() * .3) / 50) * 50;
                    found.Left[good] = good.Stock;
                    found.Prices[good] = price;
                }
            return found;
        }

        // ---------------------------------------------------------------- Entrer et sortir

        void EnterShop(Player player)
        {
            StreetPlace door = PlaceOf(player, place => place.Use == PlaceUse.EnterShop);
            Shop shop = door != null ? Shop.At(player.District.Commune.Id, door.Name) : null;
            if (shop == null) return;
            if (player.IsChased) player.Notify("Le vigile te refuse l'entrée : la police te suit.");
            else if (!shop.IsOpen(GameTime.HourOfDay)) player.Notify($"{shop.PlaceName} est fermé. Ouvert de {shop.Hours}.");
            else
            {
                GoTo(player, shop.PlanId, null);
                if ((shop.Closes - GameTime.HourOfDay) * 60f <= WarningMinutes) player.Notify($"{shop.Name} ferme bientôt. Termine tes courses.");
                else if (IsBaleDay(shop)) player.Notify("Cassé balle aujourd'hui ! Les nouveautés viennent de sortir.");
            }
        }

        void LeaveShop(Player player)
        {
            if (!IsAt(player, PlaceUse.LeaveShop)) return;
            if (player.IsChased) player.Notify("La sortie est gardée : la police t'a reconnu.");
            else PutOnPavement(player, ShopOf(player));
        }

        void PutOnPavement(Player player, Shop shop) => GoTo(player, shop.CommuneId,
            StreetMap.Of(shop.CommuneId).Places.First(place => place.Use == PlaceUse.EnterShop && place.Name == shop.PlaceName).Entrance);

        bool IsBaleDay(Shop shop) => shop.BaleDays.Contains(GameTime.DayOfWeek);

        /// <summary>Le prix du jour, ou celui que ce joueur a obtenu en discutant.</summary>
        int PriceFor(Player player, Shop shop, Good good)
        {
            if (player.Deals.TryGetValue(good, out Deal deal) && deal.Day == GameTime.Day && deal.Shop == shop) return deal.Price;
            return ShelvesOf(shop).Prices.TryGetValue(good, out int price) ? price : shop.PriceOf(good);
        }

        PacketWriter ShelvesPacket(Player player, Shop shop)
        {
            Shelves now = ShelvesOf(shop);
            var packet = new PacketWriter(ServerMessage.Shelves).Add((byte)now.Left.Count);
            foreach (KeyValuePair<Good, int> left in now.Left) packet.Add(left.Key.Id).Add(PriceFor(player, shop, left.Key)).Add(left.Value);
            return packet;
        }

        void ShowShelves(Shop shop)
        {
            foreach (Instance instance in DistrictOf(shop.PlanId).Instances)
                foreach (Player player in instance.Players) player.Send(ShelvesPacket(player, shop));
        }

        /// <summary>Un trajet à la fois : il dure 5,5 secondes à l'écran.</summary>
        const long LiftPauseMilliseconds = 3000;

        /// <summary>Escalator ou ascenseur. Pour l'ascenseur, level est le niveau demandé.</summary>
        void TakeLift(Player player, int level)
        {
            StreetPlace foot = PlaceOf(player, place => place.Use == PlaceUse.Lift);
            if (foot == null || Now < player.NextLift) return;
            if (player.IsChased)
            {
                player.Notify("Le vigile bloque le passage : la police te suit.");
                return;
            }
            StreetMap plan = StreetMap.Of(player.District.Commune.Id);
            MapPoint target = foot.Target;
            if (foot.Lift == LiftKind.Elevator)
            {
                if (level < 0 || level >= plan.Levels || level == plan.LevelOf(foot.Entrance.Y)) return;
                target = new MapPoint(foot.Entrance.X, foot.Entrance.Y + (level - plan.LevelOf(foot.Entrance.Y)) * plan.LevelDepth);
            }
            player.NextLift = Now + LiftPauseMilliseconds;
            player.Walk = Walk.Standing(target, Now);
            Broadcast(player, Here(player));
            player.Send(Here(player));
        }

        // ---------------------------------------------------------------- Caisse

        void BuyBasket(Player player, string text, bool withWave)
        {
            Shop shop = ShopOf(player);
            Basket basket = Basket.Read(text);
            if (shop == null || basket == null || !IsAt(player, PlaceUse.Checkout)) return;
            Bag bag = player.Account.World.Bag;
            // Double appui, ou réponse perdue pendant une coupure : ce panier est déjà réglé.
            if (bag.FindReceipt(basket.Ticket) != null) return;
            string problem = WhyCannotBuy(player, shop, basket) ?? bag.Buy(shop, basket, good => PriceFor(player, shop, good), withWave);
            if (problem != null)
            {
                player.Notify($"{problem}.");
                player.Send(ShelvesPacket(player, shop));
                return;
            }
            Shelves now = ShelvesOf(shop);
            foreach (KeyValuePair<Good, int> line in basket.Lines) now.Left[line.Key] -= line.Value;
            ShowShelves(shop);
            player.Notify($"Payé : {Francs.Of(basket.Total)}. Merci et à bientôt !");
        }

        /// <summary>UriEx : le même catalogue et les mêmes prix que les magasins, livré chez soi. Aucun rayon ne se vide.</summary>
        void OrderOnline(Player player, string text, bool withWave)
        {
            OnlineBasket basket = OnlineBasket.Read(text);
            if (basket == null) return;
            World world = player.Account.World;
            string problem = !world.Phone.HasSim || !world.Phone.IsSmart ? "Il te faut un téléphone à écran tactile et une puce" : world.Orders.Order(basket, player.Account.Look.Sex, withWave);
            if (problem == null) player.Notify($"Commande payée : {Francs.Of(basket.Total)}. Le colis arrive chez toi dans {OnlineOrders.DeliveryMinutes / 60} heures de jeu.");
            else if (problem.Length > 0) player.Notify($"{problem}.");
        }

        string WhyCannotBuy(Player player, Shop shop, Basket basket)
        {
            if (!shop.ServesAt(GameTime.HourOfDay)) return "Les caisses sont fermées";
            Shelves now = ShelvesOf(shop);
            foreach (KeyValuePair<Good, int> line in basket.Lines)
            {
                if (line.Key.IsGarment && line.Key.Sex != player.Account.Look.Sex % 2) return $"{line.Key.Name} : ce n'est pas ta coupe";
                if (!now.Left.TryGetValue(line.Key, out int left)) return $"{line.Key.Name} ne se vend pas ici";
                if (left < line.Value) return left == 0 ? $"{line.Key.Name} : quelqu'un vient de prendre le dernier" : $"{line.Key.Name} : il n'en reste que {left}";
            }
            return null;
        }

        void ReturnGood(Player player, string id, int ticket)
        {
            Shop shop = ShopOf(player);
            Receipt receipt = player.Account.World.Bag.FindReceipt(ticket);
            if (shop == null || receipt == null || receipt.shopId != shop.Id || !IsAt(player, PlaceUse.Checkout)) return;
            string problem = shop.ServesAt(GameTime.HourOfDay) ? player.Account.World.Bag.Return(ticket, id) : "Les caisses sont fermées";
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }
            Good good = Shop.FindGood(id);
            Shelves now = ShelvesOf(shop);
            now.Left[good] = now.Left.GetValueOrDefault(good) + 1;
            ShowShelves(shop);
            player.Notify($"{good.Name} : repris et remboursé" + (receipt.withWave ? " sur La Vague." : " en liquide."));
        }

        void UseGood(Player player, string id)
        {
            Good good = Shop.FindGood(id);
            string problem = good?.IsOnSpot == true && ShopOf(player)?.Sells(good) != true ? "À utiliser sur place, dans un centre qui le propose" : player.Account.World.Bag.Use(good);
            if (problem == null && good.IsGarment)
            {
                Dress(player, good.Garment);
                player.Notify($"{good.Name} : ça te va bien !");
                return;
            }
            player.Notify(problem != null ? $"{problem}." : good.Meals > 0 ? $"Rangé : {good.Meals} repas de plus en réserve." : $"{good.Name} : ça fait du bien.");
        }

        void UnpackBag(Player player)
        {
            (int meals, int clothes, int others) = player.Account.World.Bag.Unpack();
            string wardrobe = clothes > 0 ? $" {clothes} vêtement{(clothes > 1 ? "s" : "")} lavé{(clothes > 1 ? "s" : "")}, dans ta garde-robe." : "";
            player.Notify(meals > 0 ? $"Courses rangées : {meals} repas de plus en réserve.{wardrobe}" : clothes > 0 ? wardrobe.Trim() : others > 0 ? "Tout est sur tes étagères." : "Rien à ranger ici.");
        }

        // ---------------------------------------------------------------- S'habiller

        /// <summary>On se change chez soi. Un achat neuf, lui, se met tout de suite (voir UseGood).</summary>
        void Wear(Player player, string text)
        {
            World world = player.Account.World;
            if (!Garment.TryParse(text, out Garment garment)) return;
            if (world.IsOutside || !world.HasHome) player.Notify("Tu te changes chez toi.");
            else Dress(player, garment);
        }

        void Dress(Player player, Garment garment)
        {
            string problem = player.Account.World.Bag.Wear(player.Account.Look, garment);
            if (problem != null) player.Notify($"{problem}.");
            else if (player.Instance != null)
            {
                player.Send(Here(player));
                Broadcast(player, Here(player));
            }
        }

        // ---------------------------------------------------------------- Discuter le prix

        /// <summary>
        /// Le vendeur a un prix plancher, qu'il ne dit pas. Au-dessus, il accepte ; en dessous, il descend un peu.
        /// Après trois offres, c'est son dernier prix jusqu'au lendemain.
        /// </summary>
        void Haggle(Player player, Good good, int offer)
        {
            Shop shop = ShopOf(player);
            if (good == null || shop == null || !shop.CanHaggle(good) || !shop.Sells(good) || offer <= 0) return;
            if (PlaceOf(player, place => place.Use == PlaceUse.Shelf) == null) return;
            Shelves now = ShelvesOf(shop);
            if (now.Left.GetValueOrDefault(good) == 0)
            {
                player.Notify("Quelqu'un vient de la prendre.");
                player.Send(ShelvesPacket(player, shop));
                return;
            }
            int day = GameTime.Day, label = now.Prices[good];
            if (!player.Deals.TryGetValue(good, out Deal deal) || deal.Day != day || deal.Shop != shop) player.Deals[good] = deal = new Deal { Day = day, Price = label, Shop = shop };
            if (offer >= deal.Price) return;
            if (deal.Tries >= MaxOffers)
            {
                player.Notify("« C'est mon dernier prix. »");
                return;
            }
            deal.Tries++;
            int floor = (int)(label * (LowestShare + LowestSpread * new Random(day * 31 + good.Id.Sum(letter => letter * 17)).NextDouble()));
            if (offer >= floor)
            {
                deal.Price = offer;
                deal.Tries = MaxOffers;
                player.Notify($"« D'accord, prends à {Francs.Of(offer)}. »");
            }
            else
            {
                int price = Math.Max(floor, deal.Price - (deal.Price - floor) * 2 / 5);
                deal.Price = Math.Min(deal.Price, (price + 49) / 50 * 50);
                player.Notify(deal.Tries == MaxOffers ? $"« {Francs.Of(deal.Price)}, dernier prix. »" : $"« Tu veux me tuer ? Donne {Francs.Of(deal.Price)}. »");
            }
            player.Send(ShelvesPacket(player, shop));
        }

        // ---------------------------------------------------------------- Horaires et vendeurs

        void TickShops(long now)
        {
            GameClock clock = GameTime;
            foreach (Shop shop in Shop.All)
            {
                if (!districts.TryGetValue(shop.PlanId, out District district)) continue;
                float left = (shop.Closes - clock.HourOfDay) * 60f;
                bool isClosed = !shop.ServesAt(clock.HourOfDay);
                string message = isClosed ? null
                    : left <= 0f ? $"{shop.Name} ferme : passe vite en caisse."
                    : left <= WarningMinutes ? $"{shop.Name} ferme bientôt. Termine tes courses." : null;
                Shelves state = ShelvesOf(shop);
                bool isNews = message != null && state.Announced != clock.Day + message;
                if (isNews) state.Announced = clock.Day + message;
                foreach (Instance instance in district.Instances.ToArray())
                {
                    foreach (Player player in instance.Players.ToArray())
                    {
                        if (isClosed)
                        {
                            PutOnPavement(player, shop);
                            player.Notify($"{shop.PlaceName} est fermé. À demain, dès {shop.Opens} h !");
                        }
                        else if (isNews) player.Notify(message);
                    }
                    if (!isClosed) WalkClerk(instance, now);
                }
            }
        }

        static PacketWriter Here(RemotePlayer clerk) => new PacketWriter(ServerMessage.PlayerHere).Add(clerk);

        /// <summary>Un vendeur derrière chaque caisse ouverte, et un dernier qui remplit les rayons.</summary>
        void HireClerks(Instance instance, StreetMap plan)
        {
            // Les comptoirs d'une galerie ont leurs vendeuses dans le décor.
            if (Shop.InPlan(plan.CommuneId)?.Mall != null) return;
            // Une caisse de supermarché a son siège au milieu ; les autres vendeurs se tiennent derrière leur comptoir.
            float behind = plan.Props.Any(prop => prop.Model == "caisse") ? 1.6f : 3f;
            foreach (StreetPlace till in plan.Places.Where(place => place.Use == PlaceUse.Checkout && place.Name == "Caisse"))
                Hire(new MapPoint(till.Entrance.X + behind + .15f, till.Entrance.Y), new MapPoint(till.Entrance.X + behind, till.Entrance.Y));
            StreetPlace shelf = plan.Places.First(place => place.Use == PlaceUse.Shelf);
            Hire(shelf.Entrance, shelf.Entrance);

            void Hire(MapPoint from, MapPoint to)
            {
                int number = instance.Clerks.Count + 1;
                bool isMan = number % 2 == 0;
                instance.Clerks.Add(new RemotePlayer
                {
                    Id = RemotePlayer.ClerkPrefix + number, Name = isMan ? "Vendeur" : "Vendeuse", Walk = new Walk(new[] { from, to }, Now),
                    Look = new PlayerLook
                    {
                        Sex = (byte)(isMan ? 1 : 0), Skin = (byte)(1 + number % 3), Hair = (byte)(1 + number), Top = (byte)(isMan ? 0 : 1), TopColor = 3, Bottom = 1, BottomColor = 1,
                        Shoes = 1, ShoesColor = 1, Height = (byte)(isMan ? 176 : 165), Weight = (byte)(isMan ? 72 : 60)
                    }
                });
            }
        }

        void WalkClerk(Instance instance, long now)
        {
            if (now < instance.NextClerk || instance.Clerks.Count == 0 || instance.Players.Count == 0) return;
            instance.NextClerk = now + 9000 + dice.Next(9000);
            RemotePlayer clerk = instance.Clerks[instance.Clerks.Count - 1];
            StreetMap plan = StreetMap.Of(instance.Players[0].District.Commune.Id);
            StreetPlace[] goals = plan.Places.Where(place => place.Use == PlaceUse.Shelf).ToArray();
            clerk.Walk.At(now, out MapPoint position, out _);
            MapPoint[] path = plan.FindPath(position, goals[dice.Next(goals.Length)].Entrance);
            if (path == null || path.Length > byte.MaxValue) return;
            clerk.Walk = new Walk(path, now);
            SendAll(instance, new PacketWriter(ServerMessage.PlayerWalks).Add(clerk.Id).Add(clerk.Walk));
        }
    }
}
