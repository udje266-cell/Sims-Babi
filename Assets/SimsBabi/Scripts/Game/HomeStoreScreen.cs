using System;
using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La boutique : les pièces à gauche, les familles en haut, les articles au milieu. Toucher un article le met en main, à poser chez soi.</summary>
    public sealed class HomeStoreScreen
    {
        const float RailWidth = 326f, RowHeight = 84f, Header = 118f, Chips = 78f, Gap = 14f, Pad = 20f;
        const float CardMinWidth = 262f, CardHeight = 296f, Dot = 20f;

        static readonly string[] Icons = { "meuble", "lit", "cadeau", "cuisine", "repas", "douche", "menage", "bureau", "etoile", "lampe", "ventilo", "loisirs", "plante" };

        readonly World world;
        readonly RectTransform panel, rail, chips, grid;
        RectTransform railList, chipList;
        readonly Text title, money;
        readonly float width, height;
        readonly Action<FurnitureDefinition> onPick;
        readonly Action onBuild;
        readonly List<KeyValuePair<Text, int>> prices = new List<KeyValuePair<Text, int>>();

        public Department Department { get; private set; } = Department.Living;

        /// <summary>Famille montrée, ou null pour tout le rayon.</summary>
        public string Group { get; private set; }

        /// <summary>« Mes colis » : ce que UriEx a livré, à la place d'un rayon.</summary>
        bool areBoxes;

        public bool IsOpen => panel.gameObject.activeSelf;

        /// <param name="onPick">L'article à poser.</param>
        /// <param name="onBuild">Va aux sols, aux murs et aux escaliers.</param>
        public HomeStoreScreen(Transform parent, World world, Action<FurnitureDefinition> onPick, Action onBuild)
        {
            this.world = world;
            this.onPick = onPick;
            this.onBuild = onBuild;
            width = Ui.Width - 2f * Ui.Margin;
            height = Ui.Height - 2f * Ui.Margin;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height), Ui.Window, "Boutique");
            Ui.Icon(panel, new Rect(Pad + 12f, 36f, 46f, 46f), "courses", Ui.Accent);
            Ui.Label(panel, new Rect(Pad + 74f, 24f, 220f, 70f), "Boutique", Ui.Title);
            title = Ui.Label(panel, new Rect(RailWidth + Pad + 20f, 24f, 600f, 70f), "", Ui.Title);
            RectTransform purse = Ui.Capsule(panel, Vector2.one, new Vector2(-Ui.Touch - 40f, -20f), new Vector2(320f, 76f), "Argent");
            Ui.Icon(purse, new Rect(22f, 17f, 42f, 42f), "argent", Ui.Gain);
            money = Ui.Label(purse, new Rect(78f, 0f, 234f, 76f), "", Ui.Heading);
            Ui.CloseButton(panel, width, () => Show(false));
            rail = Ui.Fill(panel, "Rayons");
            chips = Ui.Fill(panel, "Familles");
            grid = Ui.Fill(panel, "Articles");
            Show(false);
        }

        public void Show(bool isShown)
        {
            panel.gameObject.SetActive(isShown);
            if (!isShown) return;
            if (areBoxes && world.Orders.Boxes.Count > 0) ShowBoxes();
            else Draw(Department, Group);
        }

        /// <summary>Les meubles livrés, déjà payés : en toucher un le met en main.</summary>
        public void ShowBoxes()
        {
            if (world.Orders.Boxes.Count == 0)
            {
                Show(true);
                return;
            }
            areBoxes = true;
            panel.gameObject.SetActive(true);
            title.text = "Mes colis";
            DrawRail();
            Ui.Clear(chips);
            DrawGrid();
        }

        /// <summary>Va à la famille d'un article, sans ouvrir la boutique.</summary>
        public void Remember(Department department, string group)
        {
            Department = department;
            Group = group;
        }

        void Draw(Department department, string group)
        {
            bool isSameDepartment = department == Department && !areBoxes;
            areBoxes = false;
            Remember(department, group);
            title.text = HomeStore.NameOf(department);
            DrawRail();
            DrawChips(isSameDepartment);
            DrawGrid();
        }

        /// <summary>Une liste redessinée reste là où le doigt l'avait laissée.</summary>
        static RectTransform KeepPlace(RectTransform before, RectTransform after)
        {
            if (before != null) after.anchoredPosition = before.anchoredPosition;
            return after;
        }

        void DrawRail()
        {
            List<Department> departments = HomeStore.Shown;
            int boxes = world.Orders.Boxes.Count, first = boxes > 0 ? 1 : 0;
            RectTransform before = railList;
            Ui.Clear(rail);
            RectTransform list = Ui.Scroll(rail, new Rect(Pad, Header, RailWidth - Pad, height - Header - Pad), new Vector2(RailWidth - Pad, (departments.Count + 1 + first) * RowHeight));
            railList = KeepPlace(before, list);
            if (boxes > 0) Ui.Tab(list, new Rect(0f, 0f, RailWidth - Pad, RowHeight - 8f), $"Mes colis ({boxes})", areBoxes, ShowBoxes, "colis");
            for (int i = 0; i < departments.Count; i++)
            {
                Department department = departments[i];
                Ui.Tab(list, new Rect(0f, (i + first) * RowHeight, RailWidth - Pad, RowHeight - 8f), HomeStore.NameOf(department), !areBoxes && department == Department, () => Draw(department, null), Icons[(int)department]);
            }
            Ui.Tab(list, new Rect(0f, (departments.Count + first) * RowHeight, RailWidth - Pad, RowHeight - 8f), "Sols, escaliers", false, () =>
            {
                Show(false);
                onBuild();
            }, "etage");
        }

        /// <param name="isSameDepartment">Garde les familles où elles étaient.</param>
        void DrawChips(bool isSameDepartment)
        {
            RectTransform before = isSameDepartment ? chipList : null;
            Ui.Clear(chips);
            List<string> groups = HomeStore.GroupsOf(Department);
            const float tab = 210f;
            float left = RailWidth + Pad, room = width - left - Pad;
            RectTransform list = Ui.Scroll(chips, new Rect(left, Header, room, Chips - 10f), new Vector2((groups.Count + 1) * tab, Chips - 10f), true);
            chipList = KeepPlace(before, list);
            Ui.Tab(list, new Rect(0f, 0f, tab - 10f, Chips - 10f), "Tout", Group == null, () => Draw(Department, null));
            for (int i = 0; i < groups.Count; i++)
            {
                string group = groups[i];
                Ui.Tab(list, new Rect((i + 1) * tab, 0f, tab - 10f, Chips - 10f), group, group == Group, () => Draw(Department, group));
            }
        }

        void DrawGrid()
        {
            Ui.Clear(grid);
            prices.Clear();
            List<FurnitureDefinition> items = HomeStore.In(Department);
            if (areBoxes)
            {
                items.Clear();
                foreach (FurnitureDefinition item in FurnitureCatalog.All)
                    if (world.Orders.HasBox(item)) items.Add(item);
            }
            else if (Group != null) items.RemoveAll(item => item.Group != Group);
            float left = RailWidth + Pad, top = Header + Chips, room = width - left - Pad;
            int columns = Mathf.Max(1, Mathf.FloorToInt((room + Gap) / (CardMinWidth + Gap))), rows = (items.Count + columns - 1) / columns;
            float card = (room - 8f - (columns - 1) * Gap) / columns;
            RectTransform list = Ui.Scroll(grid, new Rect(left, top, room, height - top - Pad), new Vector2(room, rows * (CardHeight + Gap) + 8f));
            for (int i = 0; i < items.Count; i++) DrawCard(list, items[i], new Rect(4f + i % columns * (card + Gap), 4f + i / columns * (CardHeight + Gap), card, CardHeight));
        }

        void DrawCard(Transform list, FurnitureDefinition item, Rect area)
        {
            Image box = Ui.Box(list, area, Ui.Card);
            Ui.MakeClickable(box, () =>
            {
                Show(false);
                onPick(item);
            });
            if (item.IsLuxury)
            {
                Ui.Outline(list, area, Ui.GoldEdge);
                Ui.Icon(box.transform, new Rect(area.width - 46f, 12f, 32f, 32f), "etoile", Ui.GoldEdge);
            }
            Ui.Picture(box.transform, new Rect((area.width - 180f) / 2f, 8f, 180f, 146f), item.Id);
            Ui.Label(box.transform, new Rect(6f, 178f, area.width - 12f, 38f), item.Name, Ui.Body, null, TextAnchor.MiddleCenter);
            Ui.Label(box.transform, new Rect(6f, 214f, area.width - 12f, 30f), item.Brand, 22, Ui.Muted, TextAnchor.MiddleCenter);
            // Livré par UriEx : il ne se paie pas une deuxième fois.
            bool isPaid = world.Orders.HasBox(item);
            Text price = Ui.Label(box.transform, new Rect(6f, 244f, area.width - 12f, 42f), isPaid ? "Déjà payé" : Ui.Money(item.Price), Ui.Body, Ui.Gain, TextAnchor.MiddleCenter);
            prices.Add(new KeyValuePair<Text, int>(price, isPaid ? 0 : item.Price));

            // Ses couleurs, en pastilles.
            int count = item.Shades.Count;
            for (int i = 0; i < count; i++)
                Ui.Box(box.transform, new Rect(area.width / 2f + (i - count / 2f) * (Dot + 4f) + 2f, 156f, Dot, Dot), Ui.ColorOf(item.Shades[i]), "_rond");
        }

        public void Tick()
        {
            if (!IsOpen) return;
            money.text = Ui.Money(world.Wealth);
            foreach (KeyValuePair<Text, int> price in prices) Daylight.Write(price.Key, price.Value <= world.Funds ? Ui.Gain : Ui.Warning);
        }
    }
}
