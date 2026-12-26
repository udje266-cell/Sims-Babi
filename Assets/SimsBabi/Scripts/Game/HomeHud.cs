using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la maison : portrait, besoins à surveiller, argent, menus et catalogue.</summary>
    public sealed class HomeHud
    {
        static readonly string[] Categories = { "Tout", "Cuisine", "Chambre", "Salle d'eau", "Salon", "Bureau, déco" };

        // En dessous de cette largeur (tablette), l'objectif passe sous la première ligne.
        const float CompactWidth = 1500f;

        /// <summary>Carte du catalogue, dont le prix et le contour changent en direct.</summary>
        sealed class CatalogCard
        {
            public FurnitureDefinition Item;
            public Text Price;
            public GameObject Outline;
        }

        readonly World world;
        readonly BuildMode builder;
        readonly RectTransform live, build, tabs, strip;
        readonly Text activity, goal, hint, buildMoney;
        readonly Image mood;
        readonly NeedChips needs;
        readonly Purse purse;
        readonly GameObject placing, cancel, goalPanel, wallTool, sellTool;
        readonly List<CatalogCard> cards = new List<CatalogCard>();
        readonly bool isCompact = Ui.Width < CompactWidth;

        public GameObject Root { get; }

        public HomeHud(RectTransform parent, OnlineClient client, BuildMode builder, Sheet sheet, Action openAccount)
        {
            world = client.World;
            this.builder = builder;
            RectTransform root = Ui.Fill(parent, "Maison");
            Root = root.gameObject;
            live = Ui.Fill(root, "Vie");
            build = Ui.Fill(root, "Aménagement");

            // Portrait : le toucher montre ou cache tous les besoins.
            RectTransform portrait = Ui.Capsule(live, new Vector2(0f, 1f), new Vector2(Ui.Margin, -16f), new Vector2(424f, 96f), "Portrait");
            Ui.MakeClickable(portrait.GetComponent<Image>(), () => needs.Toggle());
            mood = Ui.Ring(portrait, new Rect(8f, 8f, 80f, 80f), "humeur");
            Ui.Label(portrait, new Rect(104f, 8f, 210f, 46f), world.Player.Name, Ui.Heading);
            activity = Ui.Label(portrait, new Rect(104f, 50f, 300f, 36f), "", Ui.Small, Ui.Muted);
            cancel = Ui.Button(portrait, new Rect(328f, 4f, 88f, 88f), null, Ui.Card, () => client.Do(ActionKind.CancelOrders), Ui.Body, "fermer").gameObject;
            cancel.GetComponent<Image>().pixelsPerUnitMultiplier = 96f / 88f;
            needs = new NeedChips(live, 122f, isCompact ? 2 : 3);

            RectTransform goalRect = Ui.Capsule(live, new Vector2(0.5f, 1f), isCompact ? new Vector2(60f, -122f) : new Vector2(-56f, -32f), new Vector2(GoalWidth, 64f), "Objectif");
            goalRect.GetComponent<Image>().raycastTarget = false;
            goalPanel = goalRect.gameObject;
            Ui.Icon(goalRect, new Rect(24f, 16f, 32f, 32f), "drapeau", Ui.Accent);
            goal = Ui.Label(goalRect, new Rect(68f, 0f, GoalWidth - 84f, 64f), "", Ui.Small);

            purse = new Purse(live);
            RectTransform account = Ui.Capsule(live, Vector2.one, new Vector2(-Ui.Margin, -122f), new Vector2(210f, Ui.Touch), "Compte");
            Ui.MakeClickable(account.GetComponent<Image>(), openAccount);
            Ui.Icon(account, new Rect(28f, 28f, 36f, 36f), "cadenas");
            Ui.Label(account, new Rect(78f, 0f, 124f, Ui.Touch), "Compte", Ui.Small);

            RectTransform dock = Ui.Dock(live, 0.5f, 0f, 5);
            Ui.DockButton(dock, 0, "Sorties", "sortie", sheet.ShowActivities);
            Ui.DockButton(dock, 1, "Travail", "travail", sheet.ShowJobs);
            Ui.DockButton(dock, 2, "Budget", "maison", sheet.ShowBudget);
            Ui.DockButton(dock, 3, "Meubles", "meuble", () => builder.SetActive(true));
            Ui.DockButton(dock, 4, "Rue", "groupe", () => client.Do(ActionKind.GoOut));

            // Aménagement : outils en haut, catalogue en bas, le terrain reste libre au milieu.
            RectTransform tools = Ui.Anchored(build, new Vector2(0f, 1f), new Vector2(Ui.Margin, -16f), new Vector2(660f, 124f), Ui.Panel);
            Ui.Button(tools, new Rect(16f, 14f, 180f, Ui.Touch), "Fini", Ui.Accent, () => builder.SetActive(false), Ui.Body, "ok");
            wallTool = AddTool(tools, new Rect(212f, 14f, 204f, Ui.Touch), "Murs", "mur", BuildTool.Wall);
            sellTool = AddTool(tools, new Rect(432f, 14f, 212f, Ui.Touch), "Vendre", "vendre", BuildTool.Sell);

            RectTransform buildPurse = Ui.Anchored(build, Vector2.one, new Vector2(-Ui.Margin, -16f), new Vector2(330f, 84f), Ui.Panel, "Argent");
            Ui.Icon(buildPurse, new Rect(22f, 19f, 46f, 46f), "argent", Ui.Gain);
            buildMoney = Ui.Label(buildPurse, new Rect(84f, 0f, 240f, 84f), "", 36);

            RectTransform catalog = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(CatalogWidth, 288f), Ui.Panel);
            tabs = Ui.Fill(catalog, "Rayons");
            strip = Ui.Fill(catalog, "Meubles");
            ShowCategory(0);

            RectTransform advice = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 312f), new Vector2(760f, 64f), Ui.Panel);
            advice.GetComponent<Image>().raycastTarget = false;
            hint = Ui.Label(advice, new Rect(16f, 0f, 728f, 64f), "", Ui.Small, null, TextAnchor.MiddleCenter);
            RectTransform actions = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 388f), new Vector2(444f, 124f), Ui.Panel);
            placing = actions.gameObject;
            Ui.Button(actions, new Rect(16f, 14f, 128f, Ui.Touch), null, Ui.Red, () => builder.SelectTool(BuildTool.None), Ui.Body, "fermer");
            Ui.Button(actions, new Rect(158f, 14f, 128f, Ui.Touch), null, Ui.Card, () => builder.Rotate(), Ui.Body, "tourner");
            Ui.Button(actions, new Rect(300f, 14f, 128f, Ui.Touch), null, Ui.Accent, () => builder.Confirm(), Ui.Body, "ok");
        }

        static float CatalogWidth => Ui.Width - 2f * Ui.Margin;

        const float GoalWidth = 520f;

        /// <summary>Outil d'aménagement ; renvoie son contour, montré quand il est en main.</summary>
        GameObject AddTool(RectTransform parent, Rect area, string label, string icon, BuildTool tool)
        {
            Ui.Button(parent, area, label, Ui.Card, () => builder.SelectTool(builder.Tool == tool ? BuildTool.None : tool), Ui.Body, icon);
            return Ui.Outline(parent, area, Color.white).gameObject;
        }

        static int CategoryOf(FurnitureDefinition item)
        {
            switch (item.Need)
            {
                case NeedType.Hunger: return 1;
                case NeedType.Energy: return 2;
                case NeedType.Hygiene:
                case NeedType.Bladder: return 3;
                case NeedType.Fun: return 4;
                default: return 5;
            }
        }

        void ShowCategory(int category)
        {
            Ui.Clear(tabs);
            float tabWidth = (CatalogWidth - 32f) / Categories.Length;
            for (int i = 0; i < Categories.Length; i++)
            {
                int index = i;
                Ui.Tab(tabs, new Rect(16f + i * tabWidth, 12f, tabWidth - 10f, 88f), Categories[i], i == category, () => ShowCategory(index));
            }

            Ui.Clear(strip);
            cards.Clear();
            var items = new List<FurnitureDefinition>();
            foreach (FurnitureDefinition definition in FurnitureCatalog.All)
                if (category == 0 || CategoryOf(definition) == category) items.Add(definition);

            const float cardWidth = 214f;
            // Un peu de marge en haut et à gauche, pour ne pas couper le contour du meuble choisi.
            RectTransform list = Ui.Scroll(strip, new Rect(12f, 106f, CatalogWidth - 24f, 178f), new Vector2(items.Count * cardWidth + 8f, 178f), true);
            for (int i = 0; i < items.Count; i++)
            {
                FurnitureDefinition definition = items[i];
                var area = new Rect(4f + i * cardWidth, 6f, cardWidth - 12f, 162f);
                Image card = Ui.Box(list, area, Ui.Card);
                Ui.MakeClickable(card, () => builder.SelectFurniture(definition));
                Ui.Picture(card.transform, new Rect(56f, 6f, 90f, 78f), definition.Id);
                Ui.Label(card.transform, new Rect(4f, 84f, area.width - 8f, 36f), definition.Name, Ui.Small, null, TextAnchor.MiddleCenter);
                Text price = Ui.Label(card.transform, new Rect(4f, 118f, area.width - 8f, 36f), Ui.Money(definition.Price), Ui.Small, Ui.Gain, TextAnchor.MiddleCenter);
                GameObject outline = Ui.Outline(list, area, Color.white).gameObject;
                cards.Add(new CatalogCard { Item = definition, Price = price, Outline = outline });
            }
        }

        public void Tick(GameClock now)
        {
            Show(live.gameObject, !builder.Active);
            Show(build.gameObject, builder.Active);
            if (builder.Active)
            {
                hint.text = builder.Hint;
                buildMoney.text = Ui.Money(world.Money);
                Show(placing, builder.Tool == BuildTool.Buy);
                Show(wallTool, builder.Tool == BuildTool.Wall);
                Show(sellTool, builder.Tool == BuildTool.Sell);
                foreach (CatalogCard card in cards)
                {
                    card.Price.color = card.Item.Price <= world.Money ? Ui.Gain : Ui.Warning;
                    Show(card.Outline, card.Item == builder.Selected);
                }
            }

            SimAgent player = world.Player;
            purse.Tick(world, now);
            needs.Tick(player.Needs);
            activity.text = player.QueuedCount > 0 ? $"{player.ActivityLabel} (+{player.QueuedCount})" : player.ActivityLabel;
            mood.color = Ui.Level(player.Mood);
            mood.fillAmount = player.Mood / Needs.Max;
            bool canCancel = player.State != SimState.Idle && player.State != SimState.Away;
            Show(cancel, canCancel);
            activity.rectTransform.sizeDelta = new Vector2(canCancel ? 216f : 300f, 36f);
            Show(goalPanel, world.CurrentGoal != null);
            if (world.CurrentGoal != null) goal.text = world.CurrentGoal.Text;
        }

        static void Show(GameObject target, bool visible)
        {
            if (target.activeSelf != visible) target.SetActive(visible);
        }
    }
}
