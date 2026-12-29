using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Faire ses courses : un rayon et ses articles, puis la caisse et les retours. Le panier reste dans le téléphone jusqu'au paiement ;
    /// le serveur vérifie prix, stock, place et solde.
    /// </summary>
    public sealed class ShopMenu
    {
        enum View { None, Shelf, Till, Returns }

        const float Width = 900f, Header = 108f, CardWidth = 426f, CardHeight = 136f, Gap = 12f, Line = 104f;

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly Basket basket = new Basket();
        RectTransform panel;
        View view;
        Shop shop;
        Aisle aisle;
        bool withWave;
        readonly FittingRoom fitting;
        Good chosen;
        string drawn = "";

        public bool IsOpen => view != View.None;

        public ShopMenu(RectTransform parent, OnlineClient client, Shapes shapes)
        {
            fitting = new FittingRoom(parent, shapes);
            root = parent;
            this.client = client;
        }

        public void ShowShelf(Shop where, string aisleId)
        {
            Enter(where);
            aisle = shop.FindAisle(aisleId);
            chosen = null;
            view = View.Shelf;
        }

        public void ShowTill(Shop where)
        {
            Enter(where);
            view = View.Till;
        }

        void Enter(Shop where)
        {
            if (shop != where) Forget();
            shop = where;
        }

        /// <summary>On laisse son panier en quittant le magasin.</summary>
        public void Forget()
        {
            Close();
            basket.Lines.Clear();
            basket.Ticket = 0;
        }

        public void Close()
        {
            view = View.None;
            drawn = "";
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            panel = null;
            fitting.Hide();
        }

        int Price(Good good) => client.ShelfOf(good).Price;
        int Count(Good good) => basket.Lines.TryGetValue(good, out int count) ? count : 0;
        bool IsPaying => client.IsWaitingFor(ActionKind.BuyBasket);

        /// <summary>Pourquoi on ne peut pas en prendre un de plus, ou null.</summary>
        string WhyNotOneMore(Good good)
        {
            int count = Count(good), stock = client.ShelfOf(good).Stock;
            if (stock == 0) return "Épuisé";
            if (good.IsGarment)
            {
                if (client.World.Closet.Has(good.Garment) || client.World.Bag.Holds(good.Garment)) return "Déjà à toi";
                if (count > 0 || IsInBasket(good.Garment)) return "Au panier";
            }
            if (count >= stock) return "C'est le dernier";
            if (count >= Shop.MaxCount) return $"{Shop.MaxCount} au plus";
            return basket.Size + good.Size > client.World.Bag.Free ? "Sac plein" : null;
        }

        bool IsInBasket(Garment garment)
        {
            foreach (Good good in basket.Lines.Keys)
                if (good.IsGarment && good.Garment.Equals(garment)) return true;
            return false;
        }

        void Change(Good good, int by)
        {
            if (IsPaying || by > 0 && WhyNotOneMore(good) != null) return;
            int count = Count(good) + by;
            if (count > 0) basket.Lines[good] = count;
            else basket.Lines.Remove(good);
        }

        public void Tick()
        {
            World world = client.World;
            if (world == null) return;
            // Le reçu est arrivé : ce panier est réglé, même si la réponse s'était perdue.
            if (basket.Ticket != 0 && world.Bag.FindReceipt(basket.Ticket) != null) Forget();
            if (view == View.None) return;
            fitting.Tick();
            string now = $"{view} {aisle?.Id} {chosen?.Id} {world.Closet.Garments.Count} {client.IsWaitingFor(ActionKind.Haggle)} {basket.Write()} {client.ShelvesVersion} {world.Bag.Used} {world.Bag.Receipts.Count} {world.Money} {world.Wave.Balance} {world.Wave.IsOpen} {withWave} {IsPaying} {client.IsWaitingFor(ActionKind.ReturnGood)}";
            if (now == drawn) return;
            drawn = now;
            Draw();
        }

        void Draw()
        {
            float scrolled = panel != null && panel.GetComponentInChildren<ScrollRect>() is ScrollRect old ? old.content.anchoredPosition.y : 0f;
            string before = panel != null ? panel.name : "";
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            bool isClothes = view == View.Shelf && aisle.Goods[0].IsGarment;
            float height = isClothes ? ClothesHeight : view == View.Shelf ? Header + (aisle.Goods.Count + 1) / 2 * (CardHeight + Gap) + 116f + (aisle.IsMarket ? TalkHeight : 0f) : 668f;
            panel = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, height), Ui.Window, view.ToString());
            Ui.CloseButton(panel, Width, Close);
            if (!isClothes) fitting.Hide();
            if (isClothes) DrawClothes();
            else if (view == View.Shelf) DrawShelf(height);
            else if (view == View.Till) DrawTill();
            else DrawReturns();
            var scroll = panel.GetComponentInChildren<ScrollRect>();
            if (scroll != null && before == panel.name) scroll.content.anchoredPosition = new Vector2(0f, scrolled);
        }

        // ---------------------------------------------------------------- Rayon

        void DrawShelf(float height)
        {
            Ui.Icon(panel, new Rect(28f, 30f, 48f, 48f), aisle.Icon, Ui.GoldEdge);
            Ui.Label(panel, new Rect(92f, 8f, 600f, 92f), aisle.Name, Ui.Title);
            for (int i = 0; i < aisle.Goods.Count; i++) DrawGood(aisle.Goods[i], new Rect(18f + i % 2 * (CardWidth + Gap), Header + i / 2 * (CardHeight + Gap), CardWidth, CardHeight));
            if (aisle.IsMarket) DrawTalk(height - 108f - TalkHeight);
            DrawBasket(height - 108f);
        }

        const float TalkHeight = 104f;

        /// <summary>Au marché, on touche un article puis on propose son prix.</summary>
        void DrawTalk(float y)
        {
            if (chosen == null || chosen.Aisle != aisle) chosen = aisle.Goods[0];
            Transform row = Ui.Box(panel, new Rect(18f, y, Width - 36f, Ui.Touch + 8f), Ui.Card).transform;
            Ui.Fit(Ui.Label(row, new Rect(16f, 4f, 300f, Ui.Touch), "Discuter : " + chosen.Name, Ui.Small));
            if (client.ShelfOf(chosen).Stock > 0) Offers(row, chosen);
        }

        /// <summary>Trois prix à proposer au vendeur.</summary>
        void Offers(Transform card, Good good)
        {
            bool isTalking = client.IsWaitingFor(ActionKind.Haggle);
            for (int i = 0; i < Discounts.Length; i++)
            {
                int offer = Mathf.Max(50, Price(good) * (100 - Discounts[i]) / 100 / 50 * 50);
                Ui.Button(card, new Rect(330f + i * 178f, 4f, 170f, Ui.Touch), Ui.Money(offer) + " ?", isTalking ? Ui.Disabled : Ui.Card, () => client.Do(ActionKind.Haggle, good.Id, offer), Ui.Small)
                    .GetComponent<Button>().interactable = !isTalking;
            }
        }

        void DrawBasket(float y)
        {
            int count = 0;
            foreach (int line in basket.Lines.Values) count += line;
            Ui.Icon(panel, new Rect(28f, y + 24f, 44f, 44f), "courses", Ui.Accent);
            Ui.Label(panel, new Rect(86f, y, 420f, Ui.Touch), count == 0 ? "Panier vide" : $"{count} article{(count > 1 ? "s" : "")} · {Ui.Money(basket.Cost(Price))}", Ui.Body);
            BagRoom(new Rect(500f, y, 372f, Ui.Touch));
        }

        // ---------------------------------------------------------------- Vêtements

        const float ClothesHeight = 732f, DetailTop = 420f;
        static readonly int[] Discounts = { 20, 35, 50 };

        /// <summary>Un modèle par carte, dans la coupe du joueur ; en bas, les couleurs et le prix du modèle choisi.</summary>
        void DrawClothes()
        {
            Ui.Icon(panel, new Rect(28f, 30f, 48f, 48f), aisle.Icon, Ui.GoldEdge);
            Ui.Label(panel, new Rect(92f, 8f, 600f, 92f), aisle.Name, Ui.Title);
            DrawBasket(ClothesHeight - 108f);

            PlayerLook look = client.Look;
            var models = new List<List<Good>>();
            foreach (Good good in aisle.Goods)
            {
                // À la friperie, on ne voit que ce qui est sorti aujourd'hui.
                if (good.Sex != look.Sex % 2 || shop.IsSecondHand && client.ShelfOf(good).Stock == 0 && Count(good) == 0) continue;
                List<Good> model = models.Find(m => m[0].Garment.Model == good.Garment.Model);
                if (model == null) models.Add(model = new List<Good>());
                model.Add(good);
            }
            if (models.Count == 0)
            {
                Ui.Label(panel, new Rect(60f, 200f, Width - 120f, 200f), "Rien à ta taille aujourd'hui.\nLe choix change chaque jour.", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
                fitting.Hide();
                return;
            }
            List<Good> current = models.Find(m => m.Contains(chosen));
            if (current == null)
            {
                current = models[0];
                chosen = current.Find(good => client.ShelfOf(good).Stock > 0) ?? current[0];
            }

            const float cell = (Width - 36f) / 4f, cellHeight = 208f, listHeight = 300f;
            RectTransform list = Ui.Scroll(panel, new Rect(18f, Header, Width - 36f, listHeight), new Vector2(Width - 36f, Mathf.Max(listHeight, (models.Count + 3) / 4 * cellHeight)));
            for (int i = 0; i < models.Count; i++)
            {
                Good shown = models[i] == current ? chosen : models[i].Find(good => client.ShelfOf(good).Stock > 0) ?? models[i][0];
                var area = new Rect(i % 4 * cell + 4f, i / 4 * cellHeight + 4f, cell - 8f, cellHeight - 8f);
                Image card = Ui.Box(list, area, Ui.Card);
                Ui.MakeClickable(card, () => chosen = shown);
                Outfit.Picture(card.transform, new Rect(8f, 4f, area.width - 16f, 108f), look.Sex, shown.Garment, client.ShelfOf(shown).Stock == 0);
                Ui.Fit(Ui.Label(card.transform, new Rect(6f, 112f, area.width - 12f, 50f), shown.Name, Ui.Small, null, TextAnchor.MiddleCenter));
                Ui.Label(card.transform, new Rect(6f, 162f, area.width - 12f, 34f), Ui.Money(Price(shown)), Ui.Small, Ui.Gain, TextAnchor.MiddleCenter);
                if (models[i] == current) Ui.Outline(list, area, Ui.Accent);
            }
            DrawChosen(current);

            PlayerLook tried = Outfit.Copy(look);
            foreach (Good good in basket.Lines.Keys)
                if (good.IsGarment) good.Garment.PutOn(tried);
            chosen.Garment.PutOn(tried);
            fitting.Show(tried, Width, "Essayage");
        }

        void DrawChosen(List<Good> colors)
        {
            const float inside = Width - 36f;
            Good good = chosen;
            Transform card = Ui.Box(panel, new Rect(18f, DetailTop, inside, 196f), Ui.Card).transform;
            int count = Count(good);
            string problem = WhyNotOneMore(good);
            Ui.Fit(Ui.Label(card, new Rect(22f, 6f, 300f, 46f), good.Name, Ui.Body));
            Ui.Label(card, new Rect(22f, 50f, 300f, 44f), Ui.Money(Price(good)), Ui.Body, Ui.Gain);
            if (shop.IsSecondHand && problem == null) Offers(card, good);
            else Ui.Label(card, new Rect(330f, 4f, 516f, Ui.Touch), problem ?? good.Description, Ui.Small, problem != null && count == 0 ? Ui.Warning : Ui.Muted, TextAnchor.MiddleRight);

            Wardrobe.Item item = Outfit.ItemOf(client.Look.Sex, good.Garment);
            if (item == null || !item.CanTint) Ui.Label(card, new Rect(22f, 100f, 500f, 88f), "Une seule couleur.", Ui.Small, Ui.Muted);
            else
            {
                const float step = 84f;
                RectTransform row = Ui.Scroll(card, new Rect(14f, 100f, 510f, step), new Vector2(Mathf.Max(510f, colors.Count * step), step), true);
                row.anchoredPosition = new Vector2(-Mathf.Clamp((colors.IndexOf(good) - 3) * step, 0f, row.sizeDelta.x - 510f), 0f);
                for (int i = 0; i < colors.Count; i++)
                {
                    Good color = colors[i];
                    if (color == good) Ui.Box(row, new Rect(i * step, 0f, step, step), Color.white, "_rond");
                    Color shade = Outfit.TintOf(item, color.Garment.Color);
                    if (client.ShelfOf(color).Stock == 0) shade.a = 0.25f;
                    Ui.Box(row, new Rect(i * step + 7f, 7f, step - 14f, step - 14f), shade, "_rond");
                    Ui.MakeClickable(Ui.Box(row, new Rect(i * step, 0f, step, step), Color.clear), () => chosen = color);
                }
            }
            bool canTake = !IsPaying && (count > 0 || problem == null);
            Ui.Button(card, new Rect(540f, 98f, 306f, Ui.Touch), count > 0 ? "Reposer" : "Prendre", !canTake ? Ui.Disabled : count > 0 ? Ui.Card : Ui.Accent, () => Change(good, count > 0 ? -1 : 1), Ui.Body, count > 0 ? null : "courses")
                .GetComponent<Button>().interactable = canTake;
        }

        void BagRoom(Rect area)
        {
            int used = client.World.Bag.Used + basket.Size;
            Ui.Label(panel, area, $"Sac : {used} place{(used > 1 ? "s" : "")} sur {Bag.Capacity}", Ui.Small, used >= Bag.Capacity ? Ui.Warning : Ui.Muted, TextAnchor.MiddleRight);
        }

        void DrawGood(Good good, Rect area)
        {
            int count = Count(good);
            string problem = WhyNotOneMore(good);
            Transform card = !aisle.IsMarket ? Ui.Box(panel, area, Ui.Card).transform
                : Ui.Button(panel, area, "", chosen == good ? Ui.Accent : Ui.Card, () => chosen = good, Ui.Small).transform;
            Photo(card, new Rect(8f, 14f, 108f, 108f), good, client.ShelfOf(good).Stock == 0);
            Ui.Fit(Ui.Label(card, new Rect(124f, 2f, 294f, 40f), good.Name, Ui.Small));
            // Sur la carte choisie, verte, un prix vert ne se lirait pas.
            Color? price = aisle.IsMarket && chosen == good ? (Color?)null : Ui.Gain;
            Ui.Label(card, new Rect(124f, 40f, 108f, 46f), Ui.Money(Price(good)), Ui.Small, price);
            Ui.Fit(Ui.Label(card, new Rect(124f, 84f, 108f, 46f), problem != null && count == 0 ? problem : EffectOf(good), Ui.Small, problem != null ? Ui.Warning : Ui.Muted));
            Stepper(card, 236f, 42f, good, count, problem);
        }

        /// <summary>Moins, nombre, plus.</summary>
        void Stepper(Transform parent, float x, float y, Good good, int count, string problem)
        {
            const float size = 68f, half = (Ui.Touch - size) / 2f;
            void Key(float at, string sign, bool isOn, int by)
            {
                Image key = Ui.Button(parent, new Rect(at, y + half, size, size), sign, isOn ? by > 0 ? Ui.Accent : Ui.Card : Ui.Disabled, () => Change(good, by), Ui.Title);
                key.GetComponent<Button>().interactable = isOn;
                // Le doigt a droit à une zone plus grande que le dessin.
                key.raycastPadding = new Vector4(-6f, -half, -6f, -half);
            }
            if (count > 0) Key(x, "−", !IsPaying, -1);
            if (count > 0) Ui.Label(parent, new Rect(x + size, y, 40f, Ui.Touch), count.ToString(), Ui.Body, null, TextAnchor.MiddleCenter);
            Key(x + size + 40f, "+", problem == null && !IsPaying, 1);
        }

        /// <summary>Photo de l'article, dans Resources/Objets.</summary>
        public static void Photo(Transform parent, Rect area, Good good, bool isLocked = false)
        {
            if (good.IsGarment) Outfit.Picture(parent, area, good.Sex, good.Garment, isLocked);
            else Ui.Picture(parent, area, "article_" + good.Id, isLocked);
        }

        /// <summary>Le principal effet d'un usage.</summary>
        public static string EffectOf(Good good)
        {
            if (good.Meals > 0) return $"{good.Meals} repas";
            (string Name, float Value)[] effects = { ("Faim", good.Hunger), ("Sommeil", good.Energy), ("Hygiène", good.Hygiene), ("Moral", good.Fun), ("Social", good.Social) };
            (string Name, float Value) best = effects[0];
            foreach ((string Name, float Value) effect in effects)
                if (effect.Value > best.Value) best = effect;
            return $"{best.Name} +{best.Value:0}";
        }

        // ---------------------------------------------------------------- Caisse

        void DrawTabs()
        {
            Ui.Tab(panel, new Rect(18f, 14f, 300f, Ui.Touch - 4f), "Panier", view == View.Till, () => view = View.Till, "courses");
            Ui.Tab(panel, new Rect(328f, 14f, 300f, Ui.Touch - 4f), "Retours", view == View.Returns, () => view = View.Returns, "colis");
        }

        void DrawTill()
        {
            DrawTabs();
            var goods = new List<Good>(basket.Lines.Keys);
            if (goods.Count == 0)
            {
                Ui.Label(panel, new Rect(60f, 260f, Width - 120f, 160f), "Ton panier est vide.\nPrends des articles dans les rayons.", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
                return;
            }
            RectTransform list = Ui.Scroll(panel, new Rect(18f, Header + 4f, Width - 36f, 332f), new Vector2(Width - 36f, goods.Count * Line));
            for (int i = 0; i < goods.Count; i++)
            {
                Good good = goods[i];
                Transform row = Ui.Box(list, new Rect(0f, i * Line, Width - 36f, Line - 8f), Ui.Card).transform;
                Photo(row, new Rect(10f, 6f, 84f, 84f), good);
                Ui.Fit(Ui.Label(row, new Rect(108f, 6f, 350f, 44f), good.Name, Ui.Small));
                Ui.Label(row, new Rect(108f, 48f, 350f, 40f), $"{Ui.Money(Price(good))} pièce", Ui.Small, Ui.Muted);
                Ui.Label(row, new Rect(470f, 0f, 170f, Line - 8f), Ui.Money(Price(good) * Count(good)), Ui.Body, null, TextAnchor.MiddleRight);
                Stepper(row, 672f, 2f, good, Count(good), WhyNotOneMore(good));
            }

            int total = basket.Cost(Price);
            Wave wave = client.World.Wave;
            if (!wave.IsOpen) withWave = false;
            const float payment = 456f, pay = 560f;
            if (wave.IsOpen)
            {
                Ui.Tab(panel, new Rect(18f, payment, 190f, Ui.Touch), "Liquide", !withWave, () => withWave = false);
                Ui.Tab(panel, new Rect(216f, payment, 230f, Ui.Touch), "La Vague", withWave, () => withWave = true, "qr");
            }
            long balance = withWave ? wave.Total : client.World.Money;
            bool isEnough = balance >= total;
            Ui.Label(panel, new Rect(460f, payment, 412f, 48f), $"{(withWave ? "Solde" : "En poche")} : {Ui.Money(balance)}", Ui.Small, isEnough ? Ui.Muted : Ui.Warning, TextAnchor.MiddleRight);
            BagRoom(new Rect(460f, payment + 46f, 412f, 44f));
            bool canPay = isEnough && !IsPaying;
            string label = IsPaying ? "Paiement en cours…" : isEnough ? $"Payer {Ui.Money(total)}" : $"Il manque {Ui.Money(total - balance)}";
            Ui.Button(panel, new Rect(18f, pay, Width - 36f, Ui.Touch), label, canPay ? Ui.Accent : Ui.Disabled, Pay, Ui.Heading).GetComponent<Button>().interactable = canPay;
        }

        void Pay()
        {
            if (IsPaying) return;
            // Le même numéro sert jusqu'au reçu : renvoyer ce panier ne le fait pas payer deux fois.
            if (basket.Ticket == 0) basket.Ticket = UnityEngine.Random.Range(1, int.MaxValue);
            basket.Total = basket.Cost(Price);
            client.Do(ActionKind.BuyBasket, basket.Write(), withWave ? 1 : 0);
        }

        // ---------------------------------------------------------------- Retours

        void DrawReturns()
        {
            DrawTabs();
            Bag bag = client.World.Bag;
            var lines = new List<(Receipt Receipt, ReceiptLine Line)>();
            foreach (Receipt receipt in bag.Receipts)
                foreach (ReceiptLine line in receipt.lines)
                    if (receipt.shopId == shop.Id && bag.WhyCannotReturn(receipt.ticket, line.id) == null) lines.Add((receipt, line));
            if (lines.Count == 0)
            {
                Ui.Label(panel, new Rect(60f, 260f, Width - 120f, 160f), shop.IsSecondHand ? "Ni repris ni échangé.\nÀ la friperie, on regarde bien avant de payer." : "Rien à rendre.\nUn article intact se rend pendant une journée.", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
                return;
            }
            bool isWaiting = client.IsWaitingFor(ActionKind.ReturnGood);
            RectTransform list = Ui.Scroll(panel, new Rect(18f, Header + 4f, Width - 36f, 540f), new Vector2(Width - 36f, lines.Count * Line));
            for (int i = 0; i < lines.Count; i++)
            {
                (Receipt receipt, ReceiptLine line) = lines[i];
                Good good = Shop.FindGood(line.id);
                Transform row = Ui.Box(list, new Rect(0f, i * Line, Width - 36f, Line - 8f), Ui.Card).transform;
                Photo(row, new Rect(10f, 6f, 84f, 84f), good);
                Ui.Fit(Ui.Label(row, new Rect(108f, 6f, 470f, 44f), good.Name, Ui.Small));
                Ui.Label(row, new Rect(108f, 48f, 470f, 40f), $"{Ui.Money(line.price)}, {(receipt.withWave ? "sur La Vague" : "en liquide")}", Ui.Small, Ui.Muted);
                Ui.Button(row, new Rect(Width - 256f, 2f, 212f, Ui.Touch), "Rendre", isWaiting ? Ui.Disabled : Ui.Card, () => client.Do(ActionKind.ReturnGood, good.Id, receipt.ticket)).GetComponent<Button>().interactable = !isWaiting;
            }
        }
    }
}
