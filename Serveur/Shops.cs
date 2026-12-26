using System;
using System.Collections.Generic;
using System.IO;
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

        static GameServer() => Shop.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "commerces.txt")));

        /// <summary>Ce qui reste en rayon aujourd'hui.</summary>
        sealed class Shelves
        {
            public int Day = -1;
            public string Announced = "";
            public readonly Dictionary<Good, int> Left = new Dictionary<Good, int>();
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
            foreach (Aisle aisle in shop.Aisles)
                foreach (Good good in aisle.Goods) found.Left[good] = good.Stock;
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

        PacketWriter ShelvesPacket(Shop shop)
        {
            Shelves now = ShelvesOf(shop);
            var packet = new PacketWriter(ServerMessage.Shelves).Add((byte)now.Left.Count);
            foreach (KeyValuePair<Good, int> left in now.Left) packet.Add(left.Key.Id).Add(left.Key.Price).Add(left.Value);
            return packet;
        }

        void ShowShelves(Shop shop)
        {
            PacketWriter packet = ShelvesPacket(shop);
            foreach (Instance instance in DistrictOf(shop.PlanId).Instances) SendAll(instance, packet);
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
            string problem = WhyCannotBuy(shop, basket) ?? bag.Buy(shop, basket, good => good.Price, withWave);
            if (problem != null)
            {
                player.Notify($"{problem}.");
                player.Send(ShelvesPacket(shop));
                return;
            }
            Shelves now = ShelvesOf(shop);
            foreach (KeyValuePair<Good, int> line in basket.Lines) now.Left[line.Key] -= line.Value;
            ShowShelves(shop);
            player.Notify($"Payé : {Francs.Of(basket.Total)}. Merci et à bientôt !");
        }

        string WhyCannotBuy(Shop shop, Basket basket)
        {
            if (!shop.ServesAt(GameTime.HourOfDay)) return "Les caisses sont fermées";
            Shelves now = ShelvesOf(shop);
            foreach (KeyValuePair<Good, int> line in basket.Lines)
            {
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
            now.Left[good]++;
            ShowShelves(shop);
            player.Notify($"{good.Name} : repris et remboursé" + (receipt.withWave ? " sur La Vague." : " en liquide."));
        }

        void UseGood(Player player, string id)
        {
            Good good = Shop.FindGood(id);
            string problem = player.Account.World.Bag.Use(good);
            player.Notify(problem != null ? $"{problem}." : good.Meals > 0 ? $"Rangé : {good.Meals} repas de plus en réserve." : $"{good.Name} : ça fait du bien.");
        }

        void UnpackBag(Player player)
        {
            int meals = player.Account.World.Bag.Unpack();
            player.Notify(meals > 0 ? $"Courses rangées : {meals} repas de plus en réserve." : "Rien à ranger ici.");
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
            foreach (StreetPlace till in plan.Places.Where(place => place.Use == PlaceUse.Checkout))
                Hire(new MapPoint(till.Entrance.X + 1.75f, till.Entrance.Y), new MapPoint(till.Entrance.X + 1.6f, till.Entrance.Y));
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
                        Shoes = 0, ShoesColor = 1, Height = (byte)(isMan ? 176 : 165), Weight = (byte)(isMan ? 72 : 60)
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
