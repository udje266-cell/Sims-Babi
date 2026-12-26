using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la maison : portrait, besoins, argent, menus et catalogue.</summary>
    public sealed class HomeHud
    {
        static readonly string[] NeedIcons = { "faim", "energie", "hygiene", "vessie", "loisirs", "social" };
        static readonly Dictionary<string, string> FurnitureIcons = new Dictionary<string, string>
        {
            { "bed", "lit" }, { "bigbed", "lit" }, { "stove", "cuisine" }, { "fridge", "frigo" }, { "toilet", "vessie" }, { "shower", "douche" },
            { "sofa", "meuble" }, { "tv", "tele" }, { "radio", "radio" }, { "desk", "bureau" }, { "fan", "ventilo" }, { "table", "table" },
            { "plant", "plante" }, { "lamp", "lampe" },
        };

        static readonly string[] Categories = { "Tout", "Cuisine", "Chambre", "Salle d'eau", "Salon", "Bureau, déco" };

        // En dessous de cette largeur (tablette), les menus passent sur deux rangées.
        const float CompactWidth = 1500f;
        const float UrgentNeed = 25f;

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
        readonly Text clock, money, charges, activity, goal, hint, buildMoney;
        readonly Image mood;
        readonly Image[] needRings = new Image[Needs.Count];
        readonly Text[] needLabels = new Text[Needs.Count];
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

            // Portrait et activité.
            RectTransform portrait = Ui.Anchored(live, new Vector2(0f, 1f), new Vector2(Ui.Margin, -16f), new Vector2(500f, 116f), Ui.Panel);
            mood = Ui.Box(portrait, new Rect(12f, 12f, 92f, 92f), Ui.Green, "_rond");
            Ui.Icon(mood.transform, new Rect(18f, 18f, 56f, 56f), "humeur");
            Ui.Label(portrait, new Rect(120f, 10f, 272f, 50f), world.Player.Name, Ui.Heading);
            activity = Ui.Label(portrait, new Rect(120f, 58f, 272f, 46f), "", Ui.Small, Ui.Muted);
            cancel = Ui.Button(portrait, new Rect(396f, 12f, Ui.Touch, 86f), null, Ui.Card, () => client.Do(ActionKind.CancelOrders), Ui.Body, "fermer").gameObject;

            RectTransform goalRect = Ui.Anchored(live, new Vector2(0f, 1f), new Vector2(Ui.Margin, -148f), new Vector2(500f, 64f), Ui.Accent);
            goalPanel = goalRect.gameObject;
            Ui.Icon(goalRect, new Rect(20f, 15f, 34f, 34f), "drapeau");
            goal = Ui.Label(goalRect, new Rect(70f, 0f, 420f, 64f), "", Ui.Small);

            // Heure commune à tous les joueurs. Sur tablette : deux lignes, entre le portrait et l'argent.
            RectTransform time = Ui.Anchored(live, new Vector2(0.5f, 1f), new Vector2(isCompact ? 80f : 0f, -16f),
                isCompact ? new Vector2(260f, 116f) : new Vector2(400f, 76f), Ui.Panel);
            clock = Ui.Label(time, new Rect(0f, 0f, time.sizeDelta.x, time.sizeDelta.y), "", Ui.Body, null, TextAnchor.MiddleCenter);

            // Argent.
            RectTransform purse = Ui.Anchored(live, Vector2.one, new Vector2(-Ui.Margin, -16f), new Vector2(340f, 116f), Ui.Panel);
            Ui.Icon(purse, new Rect(22f, 14f, 46f, 46f), "argent", Ui.Gain);
            money = Ui.Label(purse, new Rect(84f, 10f, 250f, 54f), "", 36);
            charges = Ui.Label(purse, new Rect(24f, 62f, 312f, 42f), "", Ui.Small, Ui.Muted);
            RectTransform account = Ui.Anchored(live, Vector2.one, new Vector2(-Ui.Margin, -148f), new Vector2(212f, Ui.Touch), Ui.Panel);
            Ui.MakeClickable(account.GetComponent<Image>(), openAccount);
            Ui.Icon(account, new Rect(24f, 27f, 38f, 38f), "cadenas");
            Ui.Label(account, new Rect(78f, 0f, 130f, Ui.Touch), "Compte", Ui.Body);

            // Besoins.
            const float needWidth = 113f;
            RectTransform needs = Ui.Anchored(live, Vector2.zero, new Vector2(Ui.Margin, 16f), new Vector2(Needs.Count * needWidth + 20f, 148f), Ui.Panel);
            for (int i = 0; i < Needs.Count; i++)
            {
                float x = 10f + i * needWidth;
                needRings[i] = Ui.Ring(needs, new Rect(x + 12f, 12f, 88f, 88f), NeedIcons[i]);
                needLabels[i] = Ui.Label(needs, new Rect(x, 102f, needWidth, 40f), Needs.Label((NeedType)i), Ui.Small, null, TextAnchor.MiddleCenter);
            }

            AddMenu(0, "Rue", "groupe", () => client.Do(ActionKind.GoOut), Ui.Green);
            AddMenu(1, "Meubles", "meuble", () => builder.SetActive(true), Ui.Accent);
            AddMenu(2, "Budget", "maison", sheet.ShowBudget, Ui.Accent);
            AddMenu(3, "Travail", "travail", sheet.ShowJobs, Ui.Accent);
            AddMenu(4, "Sorties", "sortie", sheet.ShowActivities, Ui.Accent);

            // Aménagement : outils en haut, catalogue en bas, le terrain reste libre au milieu.
            RectTransform tools = Ui.Anchored(build, new Vector2(0f, 1f), new Vector2(Ui.Margin, -16f), new Vector2(660f, 124f), Ui.Panel);
            Ui.Button(tools, new Rect(16f, 14f, 180f, Ui.Touch), "Fini", Ui.Green, () => builder.SetActive(false), Ui.Body, "ok");
            wallTool = AddTool(tools, new Rect(212f, 14f, 204f, Ui.Touch), "Murs", "mur", BuildTool.Wall);
            sellTool = AddTool(tools, new Rect(432f, 14f, 212f, Ui.Touch), "Vendre", "vendre", BuildTool.Sell);

            RectTransform buildPurse = Ui.Anchored(build, Vector2.one, new Vector2(-Ui.Margin, -16f), new Vector2(330f, 84f), Ui.Panel);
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
            Ui.Button(actions, new Rect(300f, 14f, 128f, Ui.Touch), null, Ui.Green, () => builder.Confirm(), Ui.Body, "ok");
        }

        static float CatalogWidth => Ui.Width - 2f * Ui.Margin;

        void AddMenu(int index, string label, string icon, Action onClick, Color color)
        {
            int perRow = isCompact ? 3 : 5;
            Ui.MenuButton(live, index % perRow, index / perRow, label, icon, color, onClick);
        }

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
                Image tab = Ui.Box(tabs, new Rect(16f + i * tabWidth, 12f, tabWidth - 10f, 88f), i == category ? Ui.Accent : Ui.Card);
                Ui.MakeClickable(tab, () => ShowCategory(index));
                Ui.Label(tab.transform, new Rect(0f, 0f, tabWidth - 10f, 88f), Categories[i], Ui.Small, i == category ? Color.white : Ui.Muted, TextAnchor.MiddleCenter);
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
                Ui.Icon(card.transform, new Rect(71f, 12f, 60f, 60f), FurnitureIcons[definition.Id]);
                Ui.Label(card.transform, new Rect(4f, 76f, area.width - 8f, 40f), definition.Name, Ui.Small, null, TextAnchor.MiddleCenter);
                Text price = Ui.Label(card.transform, new Rect(4f, 114f, area.width - 8f, 40f), Ui.Money(definition.Price), Ui.Small, Ui.Gain, TextAnchor.MiddleCenter);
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
            clock.text = now.DateLabel + (isCompact ? "\n" : "   ") + now.TimeLabel;
            money.text = Ui.Money(world.Money);
            charges.text = $"Fin du mois : {Ui.Money(world.MonthlyCharges + world.Debt)}";
            activity.text = player.QueuedCount > 0 ? $"{player.ActivityLabel} (+{player.QueuedCount})" : player.ActivityLabel;
            mood.color = Ui.Level(player.Mood);
            bool canCancel = player.State != SimState.Idle && player.State != SimState.Away;
            Show(cancel, canCancel);
            for (int i = 0; i < needRings.Length; i++)
            {
                float value = player.Needs[(NeedType)i];
                needRings[i].fillAmount = value / Needs.Max;
                needRings[i].color = Ui.Level(value);
                needLabels[i].color = value < UrgentNeed ? Ui.Warning : Color.white;
            }
            Show(goalPanel, world.CurrentGoal != null);
            if (world.CurrentGoal != null) goal.text = world.CurrentGoal.Text;
        }

        static void Show(GameObject target, bool visible)
        {
            if (target.activeSelf != visible) target.SetActive(visible);
        }
    }
}
