using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UriDeliver : choisir un maquis et ses plats, suivre le livreur, ou livrer à moto. Le suivi et la note sont ceux d'UriGo.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color MealColor = new Color(0.62f, 0.42f, 0.16f);

        string kitchenId = "";
        readonly List<Dish> basket = new List<Dish>();

        /// <summary>Les maquis d'une commune se cherchent à côté : son plan des routes prend un instant.</summary>
        Task<IReadOnlyList<Kitchen>> kitchens;
        string kitchensOf = "";

        void ShowMeals()
        {
            app = Service.UriDeliver;
            Head("UriDeliver");
            float y = ShowTripTabs("Livrer");
            if (isDriverTab) ShowDriving(y);
            else if (Ride != null) ShowMyTrip(y);
            else ShowKitchens(y);
        }

        /// <summary>Où manger : dans la rue où je suis, ou chez moi. Faux en visite.</summary>
        bool FindTable(out string communeId, out MapPoint place)
        {
            communeId = "";
            place = default;
            if (client.IsInStreet && client.Me != null)
            {
                communeId = client.StreetCommuneId;
                client.Me.Walk.At(client.Now, out place, out _);
                return true;
            }
            if (client.IsInStreet || client.IsVisiting || !world.HasHome) return false;
            communeId = world.StreetId;
            place = Doors.HomeOf(world, client.PlayerId);
            return true;
        }

        /// <summary>Les maquis d'ici, ou null le temps de les chercher.</summary>
        IReadOnlyList<Kitchen> KitchensOf(string communeId)
        {
            if (kitchens == null || kitchensOf != communeId)
            {
                kitchensOf = communeId;
                kitchens = Background.Run(() => Kitchen.Of(communeId));
            }
            return kitchens.IsCompleted ? kitchens.Result : null;
        }

        int FoodPrice(int price) => client.IsInStreet ? CivicWork.DishPrice(price, client.StreetWorks) : price;

        int DeliveryPrice(Kitchen kitchen, MapPoint place) => Fares.Delivery(StreetMap.Distance(kitchen.Stop, place), world.Clock.HourOfDay);

        void ShowKitchens(float y)
        {
            if (!FindTable(out string commune, out MapPoint place))
            {
                Ui.Label(page, new Rect(30f, y + 70f, Inside - 60f, 140f), "Commande depuis chez toi ou dans la rue.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            string reason = Fares.Reason(world.Clock.HourOfDay);
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 40f), reason.Length > 0 ? reason : client.IsInStreet ? "Livré là où tu es" : "Livré à ta porte", Ui.Small, reason.Length > 0 ? Ui.GoldEdge : Ui.Muted);
            y += 44f;
            IReadOnlyList<Kitchen> found = KitchensOf(commune);
            if (found == null)
            {
                Ui.Label(page, new Rect(30f, y + 70f, Inside - 60f, 60f), "On cherche les maquis...", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            var near = new List<Kitchen>(found);
            near.Sort((a, b) => StreetMap.Distance(a.Stop, place).CompareTo(StreetMap.Distance(b.Stop, place)));
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, Height - 2f * Edge - StatusHeight - y - 18f), new Vector2(Inside, near.Count * Row));
            for (int i = 0; i < near.Count; i++)
            {
                Kitchen kitchen = near[i];
                AddRow(list, i * Row, "repas", MealColor, kitchen.Name, $"À {Mathf.RoundToInt(StreetMap.Distance(kitchen.Stop, place))} m, livré pour {Ui.Money(DeliveryPrice(kitchen, place))}", () =>
                {
                    if (kitchenId != kitchen.Id) basket.Clear();
                    kitchenId = kitchen.Id;
                    ridesWithWave = world.Wave.IsOpen && Wave.Balance > 0;
                    Go(ShowMenu);
                });
            }
        }

        void ShowMenu()
        {
            Kitchen kitchen = FindTable(out string commune, out MapPoint place) ? Find(KitchensOf(commune), kitchenId) : null;
            // La commande est partie, ou l'on a changé de commune.
            if (Ride != null || kitchen == null)
            {
                Back();
                return;
            }
            Head(kitchen.Name);
            const float cell = 98f, side = (Column - 10f) / 2f;
            int index = 0;
            foreach (Dish each in kitchen.Menu)
            {
                Dish dish = each;
                bool isChosen = basket.Contains(dish);
                Image box = Ui.Box(page, new Rect(Pad + index % 2 * (side + 10f), TitleHeight + 4f + index / 2 * (cell + 8f), side, cell), isChosen ? Ui.Selected : Ui.Card);
                Ui.MakeClickable(box, () =>
                {
                    if (!basket.Remove(dish) && basket.Count < Kitchen.MaxDishes) basket.Add(dish);
                    Draw();
                });
                Color ink = Color.white;
                Ui.Label(box.transform, new Rect(16f, 8f, side - 24f, 44f), dish.Name, Ui.Small, ink);
                Ui.Label(box.transform, new Rect(16f, 50f, side - 24f, 40f), Ui.Money(FoodPrice(dish.Price)), Ui.Small, isChosen ? Ui.Ink : Ui.GoldEdge);
                index++;
            }
            float y = TitleHeight + 4f + 3f * (cell + 8f) + 6f;
            Ui.Tab(page, new Rect(Pad, y, side, Ui.Touch), "La Vague", ridesWithWave, () => { ridesWithWave = true; Draw(); });
            Ui.Tab(page, new Rect(Pad + side + 10f, y, side, Ui.Touch), "Liquide", !ridesWithWave, () => { ridesWithWave = false; Draw(); });
            y += Ui.Touch + 10f;
            int food = FoodPrice(Kitchen.PriceOf(basket)), delivery = DeliveryPrice(kitchen, place), total = food + delivery;
            PriceLine(ref y, "Livraison", Ui.Money(delivery));
            PriceLine(ref y, "J'ai", Ui.Money(ridesWithWave ? Wave.Total : world.Money));
            bool canPay = world.CanPay(total, ridesWithWave), canOrder = basket.Count > 0 && canPay;
            Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), basket.Count == 0 ? $"Choisis {Kitchen.MaxDishes} plats au plus" : !canPay ? ridesWithWave ? "Solde insuffisant" : "Pas assez de liquide" : $"Commander, {Ui.Money(total)}",
                canOrder ? Ui.Accent : Ui.Disabled, () =>
                {
                    if (canOrder) client.Do(ActionKind.OrderMeal, $"{kitchen.Id}|{Kitchen.Write(basket)}", ridesWithWave ? 1 : 0);
                }, Ui.Body);
        }

        static Kitchen Find(IReadOnlyList<Kitchen> among, string id)
        {
            if (among != null)
                foreach (Kitchen kitchen in among)
                    if (kitchen.Id == id) return kitchen;
            return null;
        }

        public static string MealText(string meal)
        {
            var names = new List<string>();
            foreach (Dish dish in Kitchen.DishesOf(meal)) names.Add(dish.Name);
            return string.Join(", ", names);
        }
    }
}
