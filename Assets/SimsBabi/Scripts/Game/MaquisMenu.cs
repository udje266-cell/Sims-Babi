using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Au maquis : une pastille « S'asseoir » près d'une table libre, puis la carte une fois assis.
    /// Le serveur garde les places, encaisse et sert.
    /// </summary>
    public sealed class MaquisMenu
    {
        const float NearMeters = 4.5f, TapMeters = 1.6f;
        const float Width = 700f, Header = 88f, CardWidth = 326f, CardHeight = 140f, Gap = 12f;

        readonly OnlineClient client;
        readonly RectTransform hint, panel;
        readonly Text treat;
        readonly GameObject treatButton;
        readonly Image[] cards = new Image[Dish.All.Count];
        readonly Text[] prices = new Text[Dish.All.Count];
        readonly Dish drink;
        readonly RectTransform payment;
        /// <summary>Paiement par QR code avec La Vague, sinon en liquide.</summary>
        bool withWave;

        public MaquisMenu(Transform parent, OnlineClient client)
        {
            this.client = client;
            foreach (Dish dish in Dish.All)
                if (dish.IsDrink && drink == null) drink = dish;

            hint = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(230f, 72f), "S'asseoir");
            hint.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(hint, new Rect(24f, 16f, 40f, 40f), "table", Ui.GoldEdge);
            Ui.Label(hint, new Rect(76f, 0f, 146f, 72f), "S'asseoir", Ui.Small);
            Ui.MakeClickable(Ui.Box(hint, new Rect(0f, -10f, 230f, Ui.Touch), Color.clear), () => SitNear(client.Me));

            int rows = (Dish.All.Count + 1) / 2;
            float bottom = Header + rows * (CardHeight + Gap) + 4f;
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, bottom + Ui.Touch + 18f), Ui.Window, "Carte du maquis");
            Ui.Label(panel, new Rect(28f, 4f, 230f, 80f), "La carte", Ui.Title);
            payment = Ui.Place(Ui.Rect(panel, "Paiement"), new Rect(Width - 408f, 0f, 390f, Header));
            for (int i = 0; i < Dish.All.Count; i++) AddDish(i);
            Ui.Button(panel, new Rect(18f, bottom, 220f, Ui.Touch), "Se lever", Ui.Card, () => client.Do(ActionKind.StandUp), Ui.Body);
            Image offer = Ui.Button(panel, new Rect(250f, bottom, Width - 268f, Ui.Touch), null, Ui.Accent, () => client.Do(ActionKind.TreatTable, drink.Id, withWave ? 1 : 0));
            Ui.Icon(offer.transform, new Rect(24f, 24f, 44f, 44f), "cadeau", Ui.Ink);
            treat = Ui.Label(offer.transform, new Rect(80f, 0f, Width - 356f, Ui.Touch), "", Ui.Small, Ui.Ink);
            treatButton = offer.gameObject;
            panel.gameObject.SetActive(false);
        }

        void AddDish(int index)
        {
            Dish dish = Dish.All[index];
            var area = new Rect(18f + index % 2 * (CardWidth + Gap), Header + index / 2 * (CardHeight + Gap), CardWidth, CardHeight);
            Image card = Ui.Box(panel, area, Ui.Card);
            Ui.MakeClickable(card, () => client.Do(ActionKind.OrderDish, dish.Id, withWave ? 1 : 0));
            Ui.Picture(card.transform, new Rect(8f, 12f, 112f, 112f), PictureOf(dish));
            Ui.Label(card.transform, new Rect(126f, 6f, 196f, 42f), dish.Name, Ui.Small);
            Ui.Label(card.transform, new Rect(126f, 46f, 196f, 42f), EffectOf(dish), Ui.Small, Ui.Muted);
            prices[index] = Ui.Label(card.transform, new Rect(126f, 90f, 190f, 44f), Ui.Money(dish.Price), Ui.Body, Ui.Gain);
            cards[index] = card;
        }

        /// <summary>Image du plat, dans Resources/Objets.</summary>
        public static string PictureOf(Dish dish) => "plat_" + dish.Id;

        static string EffectOf(Dish dish)
        {
            if (!dish.IsDrink) return $"Faim +{dish.Hunger:0}";
            return dish.Energy > 0f ? $"Sommeil +{dish.Energy:0}" : $"Moral +{dish.Fun:0}";
        }

        StreetMap Street => StreetMap.Of(client.StreetCommuneId);

        /// <summary>Numéro d'une chaise libre près d'un point, ou -1.</summary>
        int FreeSeat(MapPoint point, float reach) => Street.NearestSeat(point, reach, seat =>
        {
            foreach (RemotePlayer other in client.Players.Values)
                if (other.Seat == seat) return false;
            return true;
        });

        void SitNear(RemotePlayer me)
        {
            if (me == null) return;
            me.Walk.At(client.Now, out MapPoint position, out _);
            int seat = FreeSeat(position, NearMeters);
            if (seat >= 0) client.Do(ActionKind.Sit, "", seat);
        }

        /// <summary>Touche dans la rue : vrai si c'était une table avec une chaise libre.</summary>
        public bool TrySit(MapPoint touched)
        {
            int seat = FreeSeat(touched, TapMeters);
            if (seat < 0) return false;
            client.Do(ActionKind.Sit, "", seat);
            return true;
        }

        public void Tick(Camera view, float labelScale)
        {
            RemotePlayer me = client.Me;
            bool isWalking = false, isSeated = false;
            var position = new MapPoint(0f, 0f);
            if (me != null)
            {
                isWalking = me.Walk.At(client.Now, out position, out _);
                isSeated = me.Seat != RemotePlayer.NoSeat && !isWalking;
            }
            Show(panel.gameObject, isSeated);
            if (isSeated) RefreshMenu(me);

            int near = me == null || me.Seat != RemotePlayer.NoSeat || isWalking ? -1 : FreeSeat(position, NearMeters);
            Show(hint.gameObject, near >= 0);
            if (near < 0) return;
            StreetProp table = Street.Tables[Street.Seats[near].Table];
            Vector3 screen = view.WorldToScreenPoint(new Vector3(table.X, 1.25f, table.Y));
            hint.anchoredPosition = new Vector2(screen.x, screen.y) * labelScale;
        }

        int drawnPayment = -1;

        /// <summary>Liquide ou La Vague ; le second choix n'existe qu'avec un compte.</summary>
        void RefreshPayment()
        {
            Wave wave = client.World.Wave;
            if (!wave.IsOpen) withWave = false;
            int state = (wave.IsOpen ? 1 : 0) + (withWave ? 2 : 0);
            if (state == drawnPayment) return;
            drawnPayment = state;
            Ui.Clear(payment);
            if (!wave.IsOpen) return;
            Ui.Tab(payment, new Rect(0f, -2f, 170f, Ui.Touch), "Liquide", !withWave, () => withWave = false);
            Ui.Tab(payment, new Rect(176f, -2f, 214f, Ui.Touch), "La Vague", withWave, () => withWave = true, "qr");
        }

        /// <summary>La mairie peut avoir baissé les prix de la commune.</summary>
        int PriceOf(Dish dish) => CivicWork.DishPrice(dish.Price, client.StreetWorks);

        void RefreshMenu(RemotePlayer me)
        {
            RefreshPayment();
            long money = withWave ? client.World.Wave.Total : client.World.Money;
            for (int i = 0; i < cards.Length; i++)
            {
                int price = PriceOf(Dish.All[i]);
                string amount = Ui.Money(price);
                if (prices[i].text != amount) prices[i].text = amount;
                prices[i].color = Daylight.Writing(cards[i].transform, price <= money ? Ui.Gain : Ui.Warning);
                cards[i].color = Daylight.Surface(panel, me.Dish == i + 1 ? new Color(1f, 1f, 1f, 0.24f) : Ui.Card);
            }
            int guests = 0;
            foreach (RemotePlayer other in client.Players.Values)
                if (other != me && other.Seat != RemotePlayer.NoSeat && Street.Seats[other.Seat].Table == Street.Seats[me.Seat].Table) guests++;
            Show(treatButton, guests > 0);
            if (guests > 0) treat.text = $"Offrir à boire · {Ui.Money(guests * PriceOf(drink))}";
        }

        static void Show(GameObject target, bool isVisible)
        {
            if (target.activeSelf != isVisible) target.SetActive(isVisible);
        }
    }
}
