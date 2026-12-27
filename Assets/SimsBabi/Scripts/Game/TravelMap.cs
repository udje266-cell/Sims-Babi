using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Voyage rapide : on touche une commune sur la vraie carte, on paie, et l'on y est tout de suite.</summary>
    public sealed class TravelMap
    {
        static readonly Color Here = new Color(0.8f, 0.58f, 0.16f);
        const float DetailWidth = 580f, DetailHeight = 820f, Pad = 36f, Inside = DetailWidth - 2f * Pad;

        readonly RectTransform parent;
        readonly OnlineClient client;
        RectTransform root, detail;
        MapGraphic graphic;
        Commune selected;
        string from;
        bool withWave;

        public bool IsOpen => root != null;

        public TravelMap(RectTransform parent, OnlineClient client)
        {
            this.parent = parent;
            this.client = client;
        }

        public void Open()
        {
            Close();
            selected = null;
            from = Area.ParentId(client.StreetCommuneId);
            root = MapScreen.Cover(parent, "Voyage rapide", out RectTransform content);
            graphic = MapScreen.AddMap(content, DetailWidth, client.World, ColorOf, Select);
            Ui.Label(content, new Rect(32f, 10f, 700f, 60f), "Où veux-tu aller ?", Ui.Title);
            detail = Ui.Anchored(content, new Vector2(1f, 0.5f), new Vector2(-Ui.Margin, 0f), new Vector2(DetailWidth, DetailHeight), Ui.Window);
            Draw();
        }

        public void Close()
        {
            if (root != null) Object.Destroy(root.gameObject);
            root = null;
        }

        /// <summary>La carte se ferme d'elle-même dès que l'on n'est plus à pied dans la même rue.</summary>
        public void Tick(bool canTravel)
        {
            if (IsOpen && (!canTravel || Area.ParentId(client.StreetCommuneId) != from)) Close();
        }

        int Ride(Commune to) => Fares.UriGo(Roads.Between(from, to.Id).Count, client.World.Clock.HourOfDay, false, Roads.Toll(from, to.Id));

        bool CanGo(Commune to) => client.World.CanPay(Fares.Fast(Ride(to)), true) || client.World.CanPay(Fares.Fast(Ride(to)), false);

        Color ColorOf(string communeId)
        {
            Commune commune = client.World.City.Find(communeId);
            return commune == null ? MapScreen.Outside : commune == selected ? MapScreen.Chosen : commune.Id == from ? Here : CanGo(commune) ? MapScreen.Affordable : MapScreen.TooExpensive;
        }

        void Select(string communeId)
        {
            selected = client.World.City.Find(communeId);
            // Ce qui suffit à payer est déjà choisi.
            if (selected != null && selected.Id != from) withWave = client.World.CanPay(Fares.Fast(Ride(selected)), true);
            graphic.SetVerticesDirty();
            Draw();
        }

        void Draw()
        {
            Ui.Clear(detail);
            Ui.CloseButton(detail, DetailWidth, Close);
            if (selected == null) DrawLegend();
            else DrawTrip();
        }

        void DrawLegend()
        {
            Ui.Label(detail, new Rect(Pad, 20f, 380f, 80f), "Voyage rapide", Ui.Title);
            Ui.Label(detail, new Rect(Pad, 116f, Inside, 130f), "Touche une commune : tu y es tout de suite, sans attendre ni conduire.", Ui.Body, null, TextAnchor.UpperLeft);
            MapScreen.Legend(detail, 268f, Here, "Tu es ici");
            MapScreen.Legend(detail, 328f, MapScreen.Affordable, "Tu peux y aller");
            MapScreen.Legend(detail, 388f, MapScreen.TooExpensive, "Trop cher pour l'instant");
            MapScreen.Legend(detail, 448f, MapScreen.Outside, "Bientôt");
            Ui.Label(detail, new Rect(Pad, 526f, Inside, 160f), "C'est deux fois le prix d'un VTC. Pour payer moins, commande un UriGo ou prends un gbaka.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
        }

        void DrawTrip()
        {
            World world = client.World;
            Ui.Label(detail, new Rect(Pad, 20f, 400f, 80f), selected.Name, Ui.Title);
            Ui.Label(detail, new Rect(Pad, 104f, Inside, 80f), selected.Description, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            if (selected.Id == from)
            {
                Ui.Label(detail, new Rect(Pad, 220f, Inside, 60f), "Tu es déjà ici.", Ui.Body);
                return;
            }

            int ride = Ride(selected), price = Fares.Fast(ride);
            Image card = Ui.Box(detail, new Rect(20f, 196f, DetailWidth - 40f, 128f), Ui.Card);
            Ui.Icon(card.transform, new Rect(24f, 40f, 48f, 48f), "carte", Ui.GoldEdge);
            Ui.Label(card.transform, new Rect(92f, 14f, 250f, 50f), "Tout de suite", Ui.Body);
            Ui.Label(card.transform, new Rect(92f, 62f, 420f, 44f), world.HasHome && selected == world.Commune ? "Tu arrives devant chez toi" : "Tu arrives au centre", Ui.Small, Ui.Muted);
            Ui.Label(card.transform, new Rect(DetailWidth - 40f - 224f, 14f, 200f, 50f), Ui.Money(price), Ui.Body, Ui.GoldEdge, TextAnchor.MiddleRight);

            float y = 342f;
            void Line(string label, string value)
            {
                Ui.Label(detail, new Rect(Pad, y, 270f, 48f), label, Ui.Small, Ui.Muted);
                Ui.Label(detail, new Rect(DetailWidth - Pad - 290f, y, 290f, 48f), value, Ui.Small, null, TextAnchor.MiddleRight);
                y += 50f;
            }
            Line("En VTC", Ui.Money(ride));
            string reason = Fares.Reason(world.Clock.HourOfDay);
            if (reason.Length > 0) Line("Compris dans le prix", reason);
            if (Roads.Toll(from, selected.Id) > 0) Line("Péage du pont", "compris");
            Line("J'ai", Ui.Money(withWave ? world.Wave.Balance : world.Money));

            float half = (DetailWidth - 50f) / 2f;
            Ui.Tab(detail, new Rect(20f, DetailHeight - 2f * Ui.Touch - 34f, half, Ui.Touch), "La Vague", withWave, () => Pay(true));
            Ui.Tab(detail, new Rect(30f + half, DetailHeight - 2f * Ui.Touch - 34f, half, Ui.Touch), "Liquide", !withWave, () => Pay(false));
            bool canPay = world.CanPay(price, withWave);
            Ui.Button(detail, new Rect(20f, DetailHeight - Ui.Touch - 20f, DetailWidth - 40f, Ui.Touch), canPay ? $"Y aller, {Ui.Money(price)}" : withWave ? "Solde insuffisant" : "Pas assez de liquide",
                canPay ? Ui.Accent : Ui.Disabled, () =>
                {
                    if (!canPay) return;
                    client.Do(ActionKind.FastTravel, selected.Id, withWave ? 1 : 0);
                    Close();
                }, Ui.Body);
        }

        void Pay(bool wave)
        {
            withWave = wave;
            Draw();
        }
    }
}
