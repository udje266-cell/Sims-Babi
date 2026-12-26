using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la maison : joueur et besoins, argent, souhaits, menus et catalogue.</summary>
    public sealed class HomeHud
    {
        static readonly string[] Categories = { "Tout", "Cuisine", "Chambre", "Salle d'eau", "Salon", "Bureau, déco" };

        // En dessous de cette largeur (tablette), les besoins se serrent pour laisser place aux menus.
        const float CompactWidth = 1650f;

        /// <summary>En dessous, la garde-robe quitte la barre et s'ouvre depuis le sac.</summary>
        const float NarrowWidth = 1450f;

        /// <summary>Carte du catalogue, dont le prix et le contour changent en direct.</summary>
        sealed class CatalogCard
        {
            public FurnitureDefinition Item;
            public Text Price;
            public GameObject Outline;
        }

        readonly OnlineClient client;
        readonly World world;
        readonly BuildMode builder;
        readonly RectTransform live, build, tabs, strip;
        readonly Text hint, buildMoney;
        readonly LifeCard life;
        readonly WishList wishes;
        readonly Purse purse;
        readonly WantedStars stars;
        readonly FriendsPanel friends;
        readonly BagPanel bag;
        readonly ChatBox chat;
        readonly Text visitors;
        readonly GameObject visitorPill, heard;
        readonly GameObject unread, placing, wallTool, sellTool;
        readonly List<CatalogCard> cards = new List<CatalogCard>();
        readonly bool isCompact = Ui.Width < CompactWidth, isNarrow = Ui.Width < NarrowWidth;
        readonly ClosetPanel closet;

        public GameObject Root { get; }

        /// <param name="face">Photo du visage, pour le portrait.</param>
        /// <param name="onPhone">Sort ou range le téléphone.</param>
        public HomeHud(RectTransform parent, OnlineClient client, Shapes shapes, BuildMode builder, Sheet sheet, Texture face, Action openAccount, Action onPhone)
        {
            this.client = client;
            world = client.World;
            this.builder = builder;
            RectTransform root = Ui.Fill(parent, "Maison");
            Root = root.gameObject;
            live = Ui.Fill(root, "Vie");
            build = Ui.Fill(root, "Aménagement");

            life = new LifeCard(live, Protocol.FirstName(world.Player.Name), face, isCompact, () => friends.Toggle(), () => client.Do(ActionKind.CancelOrders));
            purse = new Purse(live, sheet.ShowBudget);
            stars = new WantedStars(live, new Vector2(0.5f, 1f), new Vector2(0f, -16f));
            wishes = new WishList(live, world, id => client.Do(ActionKind.DropWish, id));

            RectTransform dock = Ui.Dock(live, 1f, -Ui.Margin, isNarrow ? 6 : 7);
            Ui.DockButton(dock, 0, "Travail", "travail", sheet.ShowJobs);
            unread = StreetHud.AddUnread(Ui.DockButton(dock, 1, "Mobile", "telephone", onPhone));
            Ui.DockButton(dock, 2, "Sorties", "sortie", sheet.ShowActivities);
            Ui.DockButton(dock, 3, "Meubler", "meuble", () => builder.SetActive(true));
            Ui.DockButton(dock, 4, "Sac", "courses", () => { closet.Close(); bag.Toggle(); });
            if (!isNarrow) Ui.DockButton(dock, 5, "Tenue", "garderobe", OpenCloset);
            Ui.DockButton(dock, isNarrow ? 5 : 6, "Rue", "carte", () => client.Do(ActionKind.GoOut));

            friends = new FriendsPanel(live, client, Vector2.zero, new Vector2(Ui.Margin, LifeCard.Height + 30f), null, openAccount);

            // Des amis sont là : la pastille ouvre la discussion.
            RectTransform company = Ui.Capsule(live, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 148f), new Vector2(300f, 72f), "Visites");
            visitorPill = company.gameObject;
            Ui.Icon(company, new Rect(22f, 16f, 40f, 40f), "groupe", Ui.GoldEdge);
            visitors = Ui.Label(company, new Rect(76f, 0f, 210f, 72f), "", Ui.Body);
            heard = Ui.Box(company, new Rect(48f, 6f, 24f, 24f), Ui.Red, "_rond").gameObject;
            heard.SetActive(false);
            chat = new ChatBox(live, client, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 234f), "Parle à tes amis…");
            chat.Root.SetActive(false);
            Ui.MakeClickable(Ui.Box(company, new Rect(0f, -10f, 300f, Ui.Touch), Color.clear), () =>
            {
                heard.SetActive(false);
                chat.Root.SetActive(!chat.Root.activeSelf);
            });
            client.HomeChatReceived += (author, text) =>
            {
                if (client.IsVisiting) return;
                chat.Add(author, text);
                heard.SetActive(!chat.Root.activeSelf);
            };

            bag = new BagPanel(live, client, isNarrow ? OpenCloset : (Action)null);
            closet = new ClosetPanel(live, client, shapes);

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
            advice.GetComponent<Graphic>().raycastTarget = false;
            hint = Ui.Label(advice, new Rect(16f, 0f, 728f, 64f), "", Ui.Small, null, TextAnchor.MiddleCenter);
            RectTransform actions = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 388f), new Vector2(444f, 124f), Ui.Panel);
            placing = actions.gameObject;
            Ui.Button(actions, new Rect(16f, 14f, 128f, Ui.Touch), null, Ui.Red, () => builder.SelectTool(BuildTool.None), Ui.Body, "fermer");
            Ui.Button(actions, new Rect(158f, 14f, 128f, Ui.Touch), null, Ui.Card, () => builder.Rotate(), Ui.Body, "tourner");
            Ui.Button(actions, new Rect(300f, 14f, 128f, Ui.Touch), null, Ui.Accent, () => builder.Confirm(), Ui.Body, "ok");
        }

        void OpenCloset()
        {
            bag.Close();
            closet.Toggle();
        }

        public void ShowFace(Texture face) => life.ShowFace(face);

        static float CatalogWidth => Ui.Width - 2f * Ui.Margin;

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
                buildMoney.text = Ui.Money(world.Funds);
                Show(placing, builder.Tool == BuildTool.Buy);
                Show(wallTool, builder.Tool == BuildTool.Wall);
                Show(sellTool, builder.Tool == BuildTool.Sell);
                foreach (CatalogCard card in cards)
                {
                    card.Price.color = card.Item.Price <= world.Funds ? Ui.Gain : Ui.Warning;
                    Show(card.Outline, card.Item == builder.Selected);
                }
            }

            purse.Tick(world, now);
            stars.Tick(world.Law);
            life.Tick(world.Player, friends.HasRequest);
            friends.Tick();
            bag.Tick();
            closet.Tick();
            wishes.Tick();
            Show(unread, client.Unread > 0);

            int company = world.VisitorCount;
            Show(visitorPill, company > 0);
            visitors.text = company > 1 ? $"{company} amis ici" : "1 ami ici";
            // Les souhaits se déplient au même endroit.
            if (chat.Root.activeSelf && (company == 0 || wishes.IsOpen)) chat.Root.SetActive(false);
        }

        static void Show(GameObject target, bool visible)
        {
            if (target.activeSelf != visible) target.SetActive(visible);
        }
    }
}
