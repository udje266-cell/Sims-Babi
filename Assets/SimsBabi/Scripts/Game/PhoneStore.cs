using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// UriEx : tout ce que le jeu a de vêtements, d'électroménager, de cuisine et de meubles, avec une recherche, livré à la maison.
    /// Le catalogue et les règles sont dans Core/OnlineStore.cs ; le serveur refait les prix et encaisse.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color StoreColor = new Color(0.02f, 0.47f, 0.52f);
        const float ProductHeight = 330f;

        readonly OnlineBasket cart = new OnlineBasket();
        OnlineSection section;
        OnlineItem product;
        string storeGroup, searched = "";

        /// <summary>Chez soi, ouvre les cartons dans « Meubler ».</summary>
        public Action OnUnbox;

        OnlineOrders Orders => world.Orders;
        bool IsOrdering => client.IsWaitingFor(ActionKind.OrderOnline);

        /// <summary>L'attente se relit chaque minute, là où elle se voit.</summary>
        string StoreState => $"{Orders.Version} {IsOrdering} {(IsOnPage(ShowStore, ShowParcels) ? client.Now / 60000 : 0)}";

        static string ArrivalOf(OnlineOrder order, GameClock clock) =>
            $"Arrive dans {Mathf.Max(1, Mathf.CeilToInt((float)((order.arrivesAt - clock.TotalMinutes) / SharedTime.GameMinutesPerSecond / 60.0)))} min";

        void Photo(Transform parent, Rect area, OnlineItem item)
        {
            if (item.Furniture != null) Ui.Picture(parent, area, item.Furniture.Id);
            else ShopMenu.Photo(parent, area, item.Good);
        }

        /// <summary>Le titre, et le panier en haut à droite.</summary>
        void StoreHead(string title)
        {
            // Payée : le panier se vide, et la demande suivante aura un autre numéro.
            if (cart.Ticket != 0 && Orders.HasPaid(cart.Ticket))
            {
                cart.Lines.Clear();
                cart.Ticket = 0;
            }
            Head(title, 0f, 96f);
            Image button = Ui.Button(page, new Rect(Inside - 92f, 2f, 80f, 86f), null, Color.clear, () => Go(ShowCart));
            Ui.Icon(button.transform, new Rect(20f, 24f, 40f, 40f), "courses", Ui.Accent);
            if (cart.Lines.Count > 0) Ui.Badge(button.transform, new Rect(44f, 4f, 36f, 36f), cart.Lines.Count.ToString(), Ui.Red);
        }

        void ShowStore()
        {
            StoreHead("UriEx");
            StartSheet("uriex");
            NameField(sheet, new Rect(Pad, at, Column - Ui.Touch - 10f, Ui.Touch), "Chercher un article", 24, searched, text => searched = text);
            Ui.Button(sheet, new Rect(Pad + Column - Ui.Touch, at, Ui.Touch, Ui.Touch), null, Ui.Accent, () =>
            {
                if (searched.Trim().Length > 0) Go(ShowSearch);
            }, Ui.Body, "loupe");
            at += Ui.Touch + 10f;
            if (!Orders.IsEmpty)
                SheetLink("Mes colis", Orders.Door.Count > 0 ? "Devant ta porte" : Orders.Waiting.Count > 0 ? ArrivalOf(Orders.Waiting[0], world.Clock) : Orders.Boxes.Count == 1 ? "Un meuble à poser" : $"{Orders.Boxes.Count} meubles à poser", () => Go(ShowParcels));

            const float side = (Column - 10f) / 2f, tall = 176f;
            int index = 0;
            foreach (OnlineSection each in OnlineStore.Sections)
            {
                OnlineSection one = each;
                int count = 0;
                foreach (KeyValuePair<string, List<OnlineItem>> group in OnlineStore.In(one, client.Look.Sex)) count += group.Value.Count;
                var area = new Rect(Pad + index % 2 * (side + 10f), at + index / 2 * (tall + 10f), side, tall);
                Image card = Ui.Box(sheet, area, Ui.Card);
                Ui.MakeClickable(card, () =>
                {
                    section = one;
                    storeGroup = null;
                    spots.Remove("rayon");
                    Go(ShowSection);
                });
                Ui.Picture(card.transform, new Rect((side - 110f) / 2f, 6f, 110f, 92f), one.Picture == "h_haut_8" && client.Look.Sex % 2 == 0 ? "f_haut_4" : one.Picture);
                Ui.Fit(Ui.Label(card.transform, new Rect(8f, 98f, side - 16f, 38f), one.Name, 26, null, TextAnchor.MiddleCenter));
                Ui.Label(card.transform, new Rect(8f, 134f, side - 16f, 34f), $"{count} articles", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                index++;
            }
            at += (index + 1) / 2 * (tall + 10f);
            SheetNote($"Mêmes prix qu'en boutique. Livraison : {Ui.Money(OnlineOrders.Fee)}, devant ta porte en {Mathf.RoundToInt((float)(OnlineOrders.DeliveryMinutes / SharedTime.GameMinutesPerSecond / 60.0))} minutes.");
            EndSheet();
        }

        void ShowSection()
        {
            StoreHead(section.Name);
            List<KeyValuePair<string, List<OnlineItem>>> groups = OnlineStore.In(section, client.Look.Sex);
            const float tab = 214f, tall = 72f;
            RectTransform chips = Ui.Scroll(page, new Rect(Pad, TitleHeight, Column, tall), new Vector2((groups.Count + 1) * tab, tall), true);
            int current = groups.FindIndex(group => group.Key == storeGroup) + 1;
            chips.anchoredPosition = new Vector2(-Mathf.Clamp((current - 0.5f) * tab, 0f, Mathf.Max(0f, (groups.Count + 1) * tab - Column)), 0f);
            void Chip(int place, string label, string group) => Ui.Tab(chips, new Rect(place * tab, 0f, tab - 8f, tall), label, storeGroup == group, () =>
            {
                storeGroup = group;
                spots.Remove("rayon");
                held = null;
                Draw();
            });
            Chip(0, "Tout", null);
            for (int i = 0; i < groups.Count; i++) Chip(i + 1, groups[i].Key, groups[i].Key);
            var items = new List<OnlineItem>();
            foreach (KeyValuePair<string, List<OnlineItem>> group in groups)
                if (storeGroup == null || group.Key == storeGroup) items.AddRange(group.Value);
            // Les ingrédients servent à cuisiner : on rappelle où il en est.
            bool isFood = items.Exists(item => item.Good != null && item.Good.Meals > 0);
            if (isFood) Ui.Fit(Ui.Label(page, new Rect(Pad + 6f, TitleHeight + tall + 4f, Column - 12f, 40f), $"Chez toi : {world.Provisions} repas à cuisiner", Ui.Small, Ui.Muted));
            DrawProducts("rayon", TitleHeight + tall + (isFood ? 48f : 10f), items);
        }

        void ShowSearch()
        {
            StoreHead($"« {searched.Trim()} »");
            List<OnlineItem> found = OnlineStore.Search(searched, client.Look.Sex);
            if (found.Count == 0) Empty("Rien à ce nom. Essaie un mot plus court, comme « frigo », « lit » ou « robe ».");
            else DrawProducts("recherche " + searched, TitleHeight, found);
        }

        /// <summary>Deux articles par ligne : photo, nom, prix.</summary>
        void DrawProducts(string key, float top, List<OnlineItem> items)
        {
            const float side = (Column - 10f) / 2f;
            StartSheet(key, top);
            bool isCartFull = cart.Lines.Count >= OnlineBasket.MaxLines;
            for (int i = 0; i < items.Count; i++)
            {
                OnlineItem item = items[i];
                var area = new Rect(Pad + i % 2 * (side + 10f), at + i / 2 * (ProductHeight + 10f), side, ProductHeight);
                Image card = Ui.Box(sheet, area, Ui.Card);
                Ui.MakeClickable(card, () =>
                {
                    product = item;
                    Go(ShowProduct);
                });
                Photo(card.transform, new Rect((side - 140f) / 2f, 8f, 140f, 120f), item);
                // Sur deux lignes : coupés, « Lampe en papier » et « Lampe en pagne » se confondraient.
                Ui.Fit(Ui.Label(card.transform, new Rect(10f, 130f, side - 20f, 66f), item.Name, Ui.Small, null, TextAnchor.UpperLeft));
                Ui.Label(card.transform, new Rect(10f, 194f, side - 60f, 38f), Ui.Money(item.Price), Ui.Small, Ui.Gain);
                if (item.Good != null && item.Good.Meals > 0) Ui.Label(card.transform, new Rect(10f, 4f, side - 20f, 34f), $"{item.Good.Meals} repas", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
                // Un vêtement se prend une fois, dans sa couleur ; le reste s'ajoute d'ici, autant qu'on veut.
                if (item.Good != null && item.Good.IsGarment)
                {
                    if (IsInCart(item)) Ui.Icon(card.transform, new Rect(side - 46f, 208f, 32f, 32f), "ok", Ui.Gain);
                    continue;
                }
                int count = cart.CountOf(item.Key);
                float low = ProductHeight - Ui.Touch;
                if (count > 0) Stepper(card.transform, 0f, low, side, item, count, count.ToString());
                else if (!isCartFull) Ui.Button(card.transform, new Rect(0f, low, side, Ui.Touch), "Ajouter", Ui.Accent, () => SetCart(item, 1), Ui.Small);
            }
            at += (items.Count + 1) / 2 * (ProductHeight + 10f);
            EndSheet();
        }

        bool IsInCart(OnlineItem item) => item.Good != null && item.Good.IsGarment ? OnlineStore.ColorsOf(item.Good).Exists(color => cart.CountOf("g" + color.Id) > 0) : cart.CountOf(item.Key) > 0;

        void ShowProduct()
        {
            StoreHead(product.Name);
            FurnitureDefinition furniture = product.Furniture;
            Good good = product.Good;
            const float foot = 2f * (Ui.Touch + 10f);
            StartSheet("article " + (good != null && good.IsGarment ? OnlineStore.ColorsOf(good)[0].Id : product.Key), TitleHeight, foot);
            Photo(Ui.Box(sheet, new Rect(Pad, at, Column, 236f), Ui.Card).transform, new Rect((Column - 250f) / 2f, 10f, 250f, 216f), product);
            at += 246f;
            SheetLine(furniture != null ? furniture.Brand : good.IsGarment ? good.Aisle.Name : "", Ui.Money(product.Price), Ui.Gain, Ui.Body);
            if (good != null)
            {
                SheetNote(good.Description);
                if (good.IsGarment) DrawColors(good);
                else if (good.Meals > 0)
                {
                    SheetLine("Donne", $"{good.Meals} repas à cuisiner");
                    SheetLine("Tu as déjà", $"{world.Provisions} repas");
                }
                else SheetLine("Effet", ShopMenu.EffectOf(good));
            }
            else
            {
                if (furniture.Need.HasValue && furniture.GainPerHour > 0f && !string.IsNullOrEmpty(furniture.ActionLabel)) SheetLine("Action", furniture.ActionLabel);
                SheetLine("Taille", $"{furniture.Width} m sur {furniture.Depth} m");
                if (furniture.NeedsPower) SheetLine("Courant", "nécessaire");
                if (furniture.Shades.Count > 1)
                {
                    SheetNote($"{furniture.Shades.Count} couleurs, à choisir quand tu le poses.");
                    const float dot = 40f;
                    for (int i = 0; i < furniture.Shades.Count; i++) Ui.Box(sheet, new Rect(Pad + 6f + i * (dot + 6f), at, dot, dot), Ui.ColorOf(furniture.Shades[i]), "_rond");
                    at += dot + 12f;
                }
            }
            EndSheet();

            int count = cart.CountOf(product.Key);
            bool isGarment = good != null && good.IsGarment, isMine = isGarment && Orders.IsOwned(good), isFull = count == 0 && cart.Lines.Count >= OnlineBasket.MaxLines;
            float y = Bottom - Ui.Touch - 10f;
            if (isMine || isFull) Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), isMine ? "Tu l'as déjà dans cette couleur" : "Ton panier est plein", Ui.Disabled, null, Ui.Small);
            else if (count == 0) Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), "Ajouter au panier", Ui.Accent, () => SetCart(product, 1), Ui.Body);
            else if (isGarment) Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), "Retirer du panier", Ui.Card, () => SetCart(product, 0), Ui.Body);
            else CartStep(page, y, product, count);
            Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), cart.Lines.Count == 0 ? "Ton panier est vide" : $"Voir le panier, {Ui.Money((int)Math.Min(int.MaxValue, cart.Cost))}", cart.Lines.Count == 0 ? Ui.Disabled : Ui.Card,
                cart.Lines.Count == 0 ? (Action)null : () => Go(ShowCart), Ui.Body);
        }

        /// <summary>Les couleurs du vêtement ; en toucher une change l'article montré.</summary>
        void DrawColors(Good good)
        {
            Wardrobe.Item worn = Outfit.ItemOf(good.Sex, good.Garment);
            List<Good> colors = OnlineStore.ColorsOf(good);
            if (worn == null || !worn.CanTint || colors.Count < 2) return;
            const float step = 76f;
            int columns = Mathf.FloorToInt(Column / step);
            for (int i = 0; i < colors.Count; i++)
            {
                Good color = colors[i];
                float x = Pad + i % columns * step, y = at + i / columns * step;
                if (color == good) Ui.Box(sheet, new Rect(x, y, step, step), Ui.Accent, "_rond");
                Ui.Box(sheet, new Rect(x + 7f, y + 7f, step - 14f, step - 14f), Outfit.TintOf(worn, color.Garment.Color), "_rond");
                Ui.MakeClickable(Ui.Box(sheet, new Rect(x, y, step, step), Color.clear), () =>
                {
                    product = new OnlineItem { Good = color };
                    Draw();
                });
            }
            at += (colors.Count + columns - 1) / columns * step + 8f;
        }

        void SetCart(OnlineItem item, int count)
        {
            if (IsOrdering) return;
            cart.Set(item, count);
            // Un autre panier est une autre commande.
            cart.Ticket = 0;
            Draw();
        }

        void CartStep(Transform parent, float y, OnlineItem item, int count) => Stepper(parent, Pad, y, Column, item, count, $"{count} dans le panier");

        /// <summary>Moins, combien, plus. À un seul, « moins » retire l'article.</summary>
        void Stepper(Transform parent, float x, float y, float width, OnlineItem item, int count, string label)
        {
            float side = Mathf.Min(Ui.Touch, width * 0.38f);
            Ui.Button(parent, new Rect(x, y, side, Ui.Touch), "−", Ui.Card, () => SetCart(item, count - 1), Ui.Title);
            Ui.Label(parent, new Rect(x + side, y, width - 2f * side, Ui.Touch), label, Ui.Body, null, TextAnchor.MiddleCenter);
            bool canAdd = count < OnlineBasket.MaxCount;
            Ui.Button(parent, new Rect(x + width - side, y, side, Ui.Touch), "+", canAdd ? Ui.Accent : Ui.Disabled, canAdd ? () => SetCart(item, count + 1) : (Action)null, Ui.Title);
        }

        void ShowCart()
        {
            StoreHead("Mon panier");
            if (cart.Lines.Count == 0)
            {
                Empty(Orders.Waiting.Count > 0 ? "Commande partie. Ton panier est vide." : "Ton panier est vide.");
                if (Orders.Waiting.Count > 0) Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Suivre mes colis", Ui.Accent, () => Go(ShowParcels), Ui.Body);
                return;
            }
            const float line = 112f, step = 236f, foot = 2f * (Ui.Touch + 10f) + 88f;
            StartSheet("panier", TitleHeight, foot);
            foreach (KeyValuePair<OnlineItem, int> each in new List<KeyValuePair<OnlineItem, int>>(cart.Lines))
            {
                OnlineItem item = each.Key;
                // Un vêtement est unique : on ne peut que le retirer. Le reste s'ajoute ou s'enlève un par un.
                bool isSingle = item.Good != null && item.Good.IsGarment;
                float tall = isSingle ? line : line + Ui.Touch;
                Transform card = Ui.Box(sheet, new Rect(Pad, at, Column, tall - 8f), Ui.Card).transform;
                Photo(card, new Rect(8f, 8f, 88f, 88f), item);
                Shorten(Ui.Label(card, new Rect(104f, 8f, Column - 104f - 90f, 42f), item.Name, Ui.Small));
                Ui.Label(card, new Rect(104f, 50f, Column - 104f - 90f, 42f), each.Value > 1 ? $"{each.Value} × {Ui.Money(item.Price)}" : Ui.Money(item.Price), Ui.Small, Ui.Gain);
                Ui.Icon(Ui.Button(card, new Rect(Column - 88f, 10f, 80f, 84f), null, Color.clear, () => SetCart(item, 0)).transform, new Rect(24f, 26f, 32f, 32f), "fermer", Ui.Muted);
                if (!isSingle) Stepper(card, Column - step - 8f, line - 12f, step, item, each.Value, each.Value.ToString());
                at += tall;
            }
            EndSheet();

            int total = (int)Math.Min(int.MaxValue, cart.Cost);
            float y = Bottom - foot + Ui.Touch + 4f;
            PriceLine(ref y, "Livraison", Ui.Money(OnlineOrders.Fee));
            PriceLine(ref y, "Total", Ui.Money(total), Ui.GoldEdge, Ui.Body);
            const float half = (Column - 10f) / 2f;
            y = Bottom - Ui.Touch - 10f;
            Ui.Tab(page, new Rect(Pad, y, half, Ui.Touch), "La Vague", ridesWithWave, () => { ridesWithWave = true; Draw(); });
            Ui.Tab(page, new Rect(Pad + half + 10f, y, half, Ui.Touch), "Liquide", !ridesWithWave, () => { ridesWithWave = false; Draw(); });
            if (cart.Ticket == 0) cart.Total = total;
            string problem = Orders.WhyCannotOrder(cart, client.Look.Sex);
            bool canPay = world.CanPay(total, ridesWithWave);
            if (problem == null && !canPay) problem = ridesWithWave ? "Solde insuffisant" : "Pas assez de liquide";
            Text label = Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), IsOrdering ? "Commande en cours…" : problem ?? $"Commander, {Ui.Money(total)}", problem == null && !IsOrdering ? Ui.Accent : Ui.Disabled, problem != null || IsOrdering ? (Action)null : () =>
            {
                if (cart.Ticket == 0) cart.Ticket = UnityEngine.Random.Range(1, int.MaxValue);
                client.Do(ActionKind.OrderOnline, cart.Write(), ridesWithWave ? 1 : 0);
                Draw();
            }, Ui.Small).GetComponentInChildren<Text>();
            if (label != null) Ui.Fit(label);
        }

        void ShowParcels()
        {
            StoreHead("Mes colis");
            if (Orders.IsEmpty)
            {
                Empty("Aucun colis en route.");
                return;
            }
            bool isHome = !client.IsInStreet && !client.IsVisiting && OnUnbox != null, hasBoxes = Orders.Boxes.Count > 0;
            StartSheet("colis", TitleHeight, hasBoxes && isHome ? Ui.Touch + 10f : 0f);
            for (int i = 0; i < Orders.Door.Count; i++)
            {
                SheetTitle(i == 0 && Orders.IsInHands ? "Dans tes bras" : "Devant ta porte");
                DrawContents(Orders.Door[i].items);
            }
            if (Orders.Door.Count > 0) SheetNote(isHome ? Orders.IsInHands ? "Touche « Ranger le colis » sur l'écran de la maison." : "Touche le carton devant ta porte pour le ramasser." : "Rentre chez toi pour le ramasser.");
            foreach (OnlineOrder order in Orders.Waiting)
            {
                SheetTitle(ArrivalOf(order, world.Clock));
                DrawContents(order.items);
            }
            if (hasBoxes)
            {
                SheetTitle("Chez toi, à poser");
                var keys = new List<string>();
                foreach (string box in Orders.Boxes) keys.Add("f" + box);
                DrawContents(keys);
                if (!isHome) SheetNote("Rentre chez toi pour leur choisir une place.");
            }
            EndSheet();
            if (hasBoxes && isHome) Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Poser mes meubles", Ui.Accent, () =>
            {
                Close();
                OnUnbox();
            }, Ui.Body);
        }

        /// <summary>Le contenu d'un colis : une vignette par article, et combien il y en a.</summary>
        void DrawContents(List<string> keys)
        {
            const float side = (Column - 3f * 8f) / 4f;
            var counts = new List<KeyValuePair<string, int>>();
            foreach (string key in keys)
            {
                int known = counts.FindIndex(one => one.Key == key);
                if (known < 0) counts.Add(new KeyValuePair<string, int>(key, 1));
                else counts[known] = new KeyValuePair<string, int>(key, counts[known].Value + 1);
            }
            int index = 0;
            foreach (KeyValuePair<string, int> one in counts)
            {
                OnlineItem item = OnlineItem.Find(one.Key);
                if (item == null) continue;
                Transform card = Ui.Box(sheet, new Rect(Pad + index % 4 * (side + 8f), at + index / 4 * (side + 8f), side, side), Ui.Card).transform;
                Photo(card, new Rect(8f, 8f, side - 16f, side - 16f), item);
                if (one.Value > 1) Ui.Badge(card, new Rect(side - 40f, 4f, 36f, 36f), one.Value.ToString(), Ui.Accent);
                index++;
            }
            at += (index + 3) / 4 * (side + 8f) + 8f;
        }
    }
}
