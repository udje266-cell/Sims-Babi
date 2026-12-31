using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le sac : ce qu'il contient, s'en servir, et ranger ses courses en rentrant.</summary>
    public sealed class BagPanel
    {
        const float Width = 760f, Header = 108f, Row = 112f;
        const int Shown = 5;

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly Action openCloset;
        RectTransform panel;
        public bool IsOpen => panel != null;
        string drawn = "";

        /// <param name="onCloset">Ouvre la garde-robe, quand elle n'a pas de place dans la barre de menus. Peut être null.</param>
        public BagPanel(RectTransform parent, OnlineClient client, Action onCloset = null)
        {
            openCloset = onCloset;
            root = parent;
            this.client = client;
        }

        public void Toggle()
        {
            if (panel != null) Close();
            else Draw();
        }

        public void Close()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            panel = null;
        }

        bool IsHome => client.World.HasHome && !client.World.IsOutside;

        /// <summary>Ce qu'il a sous la main : chez lui, ses étagères aussi.</summary>
        IEnumerable<BagItem> Reach(Bag bag)
        {
            foreach (BagItem item in bag.Items) yield return item;
            if (!IsHome) yield break;
            foreach (BagItem item in bag.Shelf) yield return item;
        }

        string State()
        {
            Bag bag = client.World.Bag;
            string state = $"{client.World.IsOutside} {client.IsVisiting} {client.IsWaitingFor(ActionKind.UseGood)} {client.IsWaitingFor(ActionKind.UnpackBag)}";
            foreach (BagItem item in Reach(bag)) state += $" {item.id}:{item.uses}";
            state += $" {bag.Used} {bag.TrunkUsed}";
            return state;
        }

        public void Tick()
        {
            if (panel != null && State() != drawn) Draw();
        }

        void Draw()
        {
            Close();
            drawn = State();
            Bag bag = client.World.Bag;
            var goods = new List<Good>();
            foreach (BagItem item in Reach(bag))
            {
                Good good = item.Find();
                if (!goods.Contains(good)) goods.Add(good);
            }
            bool isBusy = client.IsWaitingFor(ActionKind.UseGood) || client.IsWaitingFor(ActionKind.UnpackBag);
            bool canUnpack = bag.Items.Count > 0 && IsHome;
            float list = Mathf.Clamp(goods.Count, 1, canUnpack ? Shown - 1 : Shown) * Row;
            panel = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header + list + (canUnpack ? 112f : 8f)), Ui.Window, "Sac");
            Ui.Icon(panel, new Rect(28f, 30f, 48f, 48f), "courses", Ui.GoldEdge);
            Ui.Label(panel, new Rect(92f, 8f, 180f, 92f), "Mon sac", Ui.Heading);
            Ui.Label(panel, new Rect(270f, 8f, 360f, 92f), $"{bag.Used} sur {Bag.Capacity} en main" + (bag.TrunkUsed > 0 ? $", {bag.TrunkUsed} au coffre" : ""), Ui.Small, bag.Free == 0 ? Ui.Warning : Ui.Muted);
            Ui.CloseButton(panel, Width, Close);
            if (openCloset != null) Ui.Button(panel, new Rect(Width - 2f * Ui.Touch - 28f, 14f, Ui.Touch, Ui.Touch - 4f), null, Ui.Card, openCloset, Ui.Body, "garderobe");
            if (goods.Count == 0)
            {
                Ui.Label(panel, new Rect(28f, Header, Width - 56f, Row), "Il est vide. Les magasins sont à Galaxie Yop, à Yopougon.", Ui.Small, Ui.Muted);
                return;
            }
            RectTransform rows = Ui.Scroll(panel, new Rect(18f, Header, Width - 36f, list), new Vector2(Width - 36f, goods.Count * Row));
            for (int i = 0; i < goods.Count; i++) DrawGood(rows, i, goods[i], isBusy);
            if (canUnpack)
                Ui.Button(panel, new Rect(18f, Header + list + 6f, Width - 36f, Ui.Touch), "Ranger mes achats", isBusy ? Ui.Disabled : Ui.Accent, () => client.Do(ActionKind.UnpackBag), Ui.Body, "frigo").GetComponent<Button>().interactable = !isBusy;
        }

        void DrawGood(RectTransform rows, int index, Good good, bool isBusy)
        {
            Bag bag = client.World.Bag;
            int uses = 0;
            foreach (BagItem item in Reach(bag))
                if (item.id == good.Id) uses += item.uses;
            Transform row = Ui.Box(rows, new Rect(0f, index * Row, Width - 36f, Row - 8f), Ui.Card).transform;
            ShopMenu.Photo(row, new Rect(10f, 8f, 88f, 88f), good);
            int count = bag.Count(good);
            Ui.Fit(Ui.Label(row, new Rect(112f, 8f, 370f, 44f), count > 1 ? $"{good.Name} × {count}" : good.Name, Ui.Small));
            string effect = ShopMenu.EffectOf(good);
            Ui.Label(row, new Rect(112f, 50f, 370f, 42f), good.Meals > 0 || good.IsGarment ? effect : $"{effect} · {uses} fois", Ui.Small, Ui.Muted);
            string problem = bag.WhyCannotUse(good);
            if (problem != null)
            {
                Ui.Label(row, new Rect(490f, 0f, 220f, Row - 8f), good.IsGarment ? "À laver chez toi" : good.IsForHome ? "Chez toi" : problem, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                return;
            }
            string label = good.IsGarment ? "Mettre" : good.Meals > 0 ? "Ranger" : good.Hunger > 0f || good.Energy > 0f ? "Consommer" : "Utiliser";
            Ui.Button(row, new Rect(490f, 6f, 220f, Ui.Touch), label, isBusy ? Ui.Disabled : Ui.Accent, () => client.Do(ActionKind.UseGood, good.Id)).GetComponent<Button>().interactable = !isBusy;
        }
    }
}
