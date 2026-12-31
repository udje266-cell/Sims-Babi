using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le coffre ouvert : à gauche ce que l'on a dans les mains, à droite ce qui est rangé. Un appui fait passer un article de l'autre côté.</summary>
    public sealed class TrunkPanel
    {
        const float Width = 1120f, Column = (Width - 54f) / 2f, Header = 108f, Title = 44f, Row = 100f, ListHeight = 3.6f * Row;

        readonly OnlineClient client;
        readonly RectTransform root;
        RectTransform panel;
        string drawn = "";
        public bool IsOpen => panel != null;

        public TrunkPanel(RectTransform parent, OnlineClient client)
        {
            root = parent;
            this.client = client;
        }

        bool IsTrunkOpen => client.IsInStreet && client.MyCar == null && client.Cars.TryGetValue(client.PlayerId, out RemoteCar car) && car.IsTrunkOpen;

        string State()
        {
            Bag bag = client.World.Bag;
            string state = client.IsWaitingFor(ActionKind.UseTrunk).ToString();
            foreach (BagItem item in bag.Items) state += " " + item.id;
            state += " |";
            foreach (BagItem item in bag.Trunk) state += " " + item.id;
            return state;
        }

        /// <summary>Le panneau vit avec le coffre : il s'ouvre et se ferme avec lui.</summary>
        public void Tick()
        {
            if (!IsTrunkOpen) Close();
            else if (panel == null || State() != drawn) Draw();
        }

        public void Close()
        {
            if (panel != null) Object.Destroy(panel.gameObject);
            panel = null;
        }

        void Draw()
        {
            Close();
            drawn = State();
            Bag bag = client.World.Bag;
            panel = Ui.Anchored(root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, Header + Title + ListHeight + Ui.Touch + 36f), Ui.Window, "Coffre");
            Ui.Icon(panel, new Rect(28f, 30f, 48f, 48f), "voiture", Ui.GoldEdge);
            Ui.Label(panel, new Rect(92f, 8f, 400f, 92f), "Mon coffre", Ui.Heading);
            Ui.CloseButton(panel, Width, () => client.Do(ActionKind.OpenTrunk, "", 0));
            Side(18f, "Dans tes mains", bag.Items, bag.Used, Bag.Capacity, true, "Tout ranger");
            Side(36f + Column, "Dans le coffre", bag.Trunk, bag.TrunkUsed, bag.TrunkCapacity, false, "Tout prendre");
        }

        void Side(float x, string title, IReadOnlyList<BagItem> items, int used, int capacity, bool isPutting, string all)
        {
            var goods = new List<Good>();
            var counts = new Dictionary<Good, int>();
            foreach (BagItem item in items)
            {
                Good good = item.Find();
                if (!counts.ContainsKey(good)) goods.Add(good);
                counts[good] = (counts.TryGetValue(good, out int count) ? count : 0) + 1;
            }
            bool isBusy = client.IsWaitingFor(ActionKind.UseTrunk);
            Ui.Label(panel, new Rect(x + 8f, Header, 280f, Title), title, Ui.Small);
            Ui.Label(panel, new Rect(x + Column - 240f, Header, 232f, Title), $"{used} sur {capacity}", Ui.Small, used >= capacity ? Ui.Warning : Ui.Muted, TextAnchor.MiddleRight);
            if (goods.Count == 0) Ui.Label(panel, new Rect(x + 8f, Header + Title, Column - 16f, Row), isPutting ? "Rien, tu as les mains libres." : "Le coffre est vide.", Ui.Small, Ui.Muted);
            RectTransform rows = Ui.Scroll(panel, new Rect(x, Header + Title, Column, ListHeight), new Vector2(Column, goods.Count * Row));
            for (int i = 0; i < goods.Count; i++)
            {
                Good good = goods[i];
                Image row = Ui.Box(rows, new Rect(0f, i * Row, Column, Row - 8f), Ui.Card);
                ShopMenu.Photo(row.transform, new Rect(8f, 6f, 80f, 80f), good);
                Ui.Fit(Ui.Label(row.transform, new Rect(102f, 0f, Column - 200f, Row - 8f), counts[good] > 1 ? $"{good.Name} × {counts[good]}" : good.Name, Ui.Small));
Ui.Icon(row.transform, new Rect(Column - 68f, 24f, 44f, 44f), isPutting ? "suivant" : "precedent", Ui.Accent);
                if (!isBusy) Ui.MakeClickable(row, () => client.Do(ActionKind.UseTrunk, good.Id, isPutting ? 1 : 0));
            }
            bool isReady = goods.Count > 0 && !isBusy;
            Ui.Button(panel, new Rect(x, Header + Title + ListHeight + 14f, Column, Ui.Touch), all, isReady ? Ui.Accent : Ui.Disabled, () =>
            {
                if (isReady) client.Do(ActionKind.UseTrunk, "", isPutting ? 1 : 0);
            });
        }
    }
}
