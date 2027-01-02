using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la maison : joueur et besoins, argent, souhaits, menus, catalogue de meubles et outils de construction.</summary>
    public sealed class HomeHud
    {

        /// <summary>Outils de construction, dans l'ordre de EditTool.</summary>
        static readonly string[] Tools = { "Pièce", "Mur", "Casser", "Porte", "Fenêtre", "Sol", "Peinture", "Toit", "Escalier", "Ascenseur" };

        // En dessous de cette largeur (tablette), les besoins se serrent pour laisser place aux menus.
        const float CompactWidth = 1650f;

        /// <summary>En dessous, la garde-robe quitte la barre et s'ouvre depuis le sac.</summary>
        const float NarrowWidth = 1450f;

        /// <summary>Carte du catalogue, dont le prix et le contour changent en direct.</summary>
        sealed class CatalogCard
        {
            public FurnitureDefinition Item;

            /// <summary>Sans meuble : rang dans Finish.</summary>
            public int Style;
            public int Cost;
            public Text Price;
            public GameObject Outline;
        }

        readonly OnlineClient client;
        readonly World world;
        readonly BuildMode builder;
        readonly RectTransform live, build, dock, tabs, strip, pages, rooms;
        RectTransform roomList;
        readonly Text hint, buildMoney;
        readonly LifeCard life;
        readonly HungerPill hunger;
        readonly CharacterPanel character;
        readonly DreamPanel dream;
        readonly NeighbourPanel neighbour;
        readonly HouseholdPanel household;
        readonly Sheet sheet;
        readonly WishList wishes;
        readonly Purse purse;
        readonly WantedStars stars;
        readonly DoorPanel door;

        /// <summary>Amis, demandes et messages.</summary>
        public SocialScreen Social { get; }
        readonly BagPanel bag;
        readonly PaperPanel papers;
        readonly PaperCard paperCard;
        readonly RectTransform paperButton;
        readonly ChatBox chat;
        readonly RoleplayPanel roleplay;
        readonly CourtCard courted;
        readonly TogetherPanel together;
        readonly VoicePill voicePill;
        readonly CookScreen cooking;
        readonly LessonScreen lesson;

        /// <summary>Une recette commence.</summary>
        public Action OnCook;
        public Habit CookGesture => cooking.Gesture;
        readonly RepairScreen repair;
        readonly GardenScreen garden;
        readonly ArtScreen arts;
        readonly Text visitors;
        readonly GameObject visitorPill, heard, parcelPill;
        readonly Text parcelText;
        readonly RectTransform mealPill;
        readonly Text mealText;
        readonly GameObject unread, placing;
        readonly Image confirm;
        readonly Image undo, redo;
        readonly HomeStoreScreen shop;
        readonly RectTransform shades;
        FurnitureDefinition shownShades;
        int shownShade;
        readonly List<CatalogCard> cards = new List<CatalogCard>();
        readonly bool isCompact = Ui.Width < CompactWidth, isNarrow = Ui.Width < NarrowWidth;
        readonly ClosetPanel closet;
        readonly ChoiceMenu choices;
        public bool IsChoosing => choices.IsOpen;

        /// <summary>Le personnage du joueur fait un geste, tout de suite.</summary>
        public Action<Gesture> OnGesture;

        public GameObject Root { get; }

        /// <summary>Ouvre l'appli Factures, d'un appui sur la pastille rouge.</summary>
        public Action OnBills;

        /// <param name="face">Photo du visage, pour le portrait.</param>
        /// <param name="onPhone">Sort ou range le téléphone.</param>
        /// <param name="onReaction">Montre la réaction d'un voisin.</param>
        public HomeHud(RectTransform parent, OnlineClient client, Shapes shapes, BuildMode builder, VoiceLine voice, Sheet sheet, Texture face, Action openAccount, Action openSettings, Action onPhone, Action<SimAgent, Gesture> onReaction)
        {
            this.client = client;
            world = client.World;
            this.builder = builder;
            this.sheet = sheet;
            RectTransform root = Ui.Fill(parent, "Maison");
            Root = root.gameObject;
            live = Ui.Fill(root, "Vie");
            build = Ui.Fill(root, "Aménagement");

            life = new LifeCard(live, Protocol.FirstName(world.Player.Name), face, isCompact, () =>
            {
                CloseAll();
                Social.Toggle();
            }, ShowCharacter, Stop, ticket => client.Do(ActionKind.CancelOrder, "", ticket));
            // Au-dessus de l'occupation, de la vessie et de l'émotion ; la première sortie de la liste est un garba.
            hunger = new HungerPill(live, Vector2.zero, new Vector2(Ui.Margin, life.FreeRow), sheet.ShowActivities);
            purse = new Purse(live, sheet.ShowBudget, () => OnBills?.Invoke());
            stars = new WantedStars(live, new Vector2(0.5f, 1f), new Vector2(0f, -16f));
            wishes = new WishList(live, world, id => client.Do(ActionKind.DropWish, id), ShowDream);

            dock = Ui.Dock(live, 1f, -Ui.Margin, isNarrow ? 6 : 7);
            dock.gameObject.AddComponent<UnderPhone>();
            Ui.DockButton(dock, 0, "Travail", "travail", sheet.ShowJobs);
            unread = StreetHud.AddUnread(Ui.DockButton(dock, 1, "Mobile", "telephone", onPhone, "P"));
            Ui.DockButton(dock, 2, "Sorties", "sortie", sheet.ShowActivities);
            Ui.DockButton(dock, 3, "Meubler", "meuble", () => builder.SetActive(true));
            Ui.DockButton(dock, 4, "Sac", "courses", () => { closet.Close(); character.Close(); dream.Close(); neighbour.Close(); household.Close(); bag.Toggle(); }, "I");
            if (!isNarrow) Ui.DockButton(dock, 5, "Tenue", "garderobe", OpenCloset);
            Ui.DockButton(dock, isNarrow ? 5 : 6, "Rue", "carte", GoOut, "F");

            door = new DoorPanel(live, client, new Vector2(Ui.Margin, LifeCard.Height + 30f), () => ShowHousehold(null), openAccount, openSettings);
            Social = new SocialScreen(live, client, shapes, null, door.Open);

            // Des amis sont là : la pastille ouvre la discussion.
            RectTransform company = Ui.Capsule(live, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 148f), new Vector2(300f, 72f), "Visites");
            visitorPill = company.gameObject;
            Ui.Icon(company, new Rect(22f, 16f, 40f, 40f), "groupe", Ui.GoldEdge);
            visitors = Ui.Label(company, new Rect(76f, 0f, 210f, 72f), "", Ui.Body);
            heard = Ui.Box(company, new Rect(48f, 6f, 24f, 24f), Ui.Red, "_rond").gameObject;
            heard.SetActive(false);
            chat = new ChatBox(live, client, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 312f), "Écris à tes amis…", () => roleplay.OpenPhrases(), () => roleplay.Open());
            chat.Root.SetActive(false);
            voicePill = new VoicePill(live, voice, new Vector2(1f, 0f), new Vector2(-Ui.Margin - 312f, 148f));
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
            client.ActReceived += (id, name, text) =>
            {
                if (client.IsVisiting || client.IsInStreet) return;
                chat.AddAct(name, text);
                heard.SetActive(!chat.Root.activeSelf);
            };

            // Un colis attend devant la porte, ou dans ses bras : le même bouton le ramasse, puis le range.
            RectTransform arrived = Ui.Capsule(live, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(390f, 76f), "Colis");
            parcelPill = arrived.gameObject;
            Ui.Icon(arrived, new Rect(24f, 18f, 40f, 40f), "colis", Ui.GoldEdge);
            parcelText = Ui.Label(arrived, new Rect(80f, 0f, 296f, 76f), "", Ui.Body);
            Ui.MakeClickable(Ui.Box(arrived, new Rect(0f, -8f, 390f, Ui.Touch), Color.clear), () => client.Do(world.Orders.IsInHands ? ActionKind.StoreParcel : ActionKind.TakeParcel));

            // Son plat, puis son assiette sale : le même bouton le mène à table, débarrasse, puis lave.
            mealPill = Ui.Capsule(live, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(390f, 76f), "Repas");
            Ui.Icon(mealPill, new Rect(24f, 18f, 40f, 40f), "repas", Ui.GoldEdge);
            mealText = Ui.Label(mealPill, new Rect(80f, 0f, 296f, 76f), "", Ui.Body);
            Ui.MakeClickable(Ui.Box(mealPill, new Rect(0f, -8f, 390f, Ui.Touch), Color.clear), () => client.Do(world.Meals.HoldsDirty ? ActionKind.WashPlate : world.Meals.HoldsMeal || HasMealOut ? ActionKind.EatPlate : ActionKind.ClearTable));

            paperCard = new PaperCard(live, client, shapes);
            papers = new PaperPanel(live, client, shapes, paperCard);
            papers.OnOpen = () =>
            {
                CloseAll();
                Social.OnOpen?.Invoke();
            };
            paperButton = papers.AddButton(live, new Vector2(-Ui.Margin, 144f));

            bag = new BagPanel(live, client, isNarrow ? OpenCloset : (Action)null);
            closet = new ClosetPanel(live, client, shapes);
            cooking = new CookScreen(live, client) { OnBegin = () => OnCook?.Invoke() };
            lesson = new LessonScreen(live, client);
            sheet.OnLesson = lesson.Open;
            repair = new RepairScreen(live, client);
            garden = new GardenScreen(live, client);
            arts = new ArtScreen(live, client);
            character = new CharacterPanel(live, client);
            dream = new DreamPanel(live, client);
            neighbour = new NeighbourPanel(live, client, shapes, onReaction);
            household = new HouseholdPanel(live, client, shapes, OpenTalk);
            roleplay = new RoleplayPanel(live, client);
            courted = new CourtCard(live, client);
            together = new TogetherPanel(live, client);
            Social.OnTogether = (id, name) =>
            {
                CloseAll();
                together.Open(id, name);
            };

            // Aménagement : outils en haut, catalogue en bas, couleurs et validation à gauche : le meuble en main reste visible au milieu.
            RectTransform tools = Ui.Anchored(build, new Vector2(0f, 1f), new Vector2(Ui.Margin, -16f), new Vector2(780f, 124f), Ui.Panel);
            Ui.Button(tools, new Rect(16f, 14f, 180f, Ui.Touch), "Fini", Ui.Accent, () => builder.SetActive(false), Ui.Body, "ok");
            pages = Ui.Fill(tools, "Pages");
            undo = AddHistory(tools, 560f, "annuler", ActionKind.UndoEdit);
            redo = AddHistory(tools, 668f, "refaire", ActionKind.RedoEdit);

            RectTransform buildPurse = Ui.Anchored(build, Vector2.one, new Vector2(-Ui.Margin, -16f), new Vector2(330f, 84f), Ui.Panel, "Argent");
            Ui.Icon(buildPurse, new Rect(22f, 19f, 46f, 46f), "argent", Ui.Gain);
            buildMoney = Ui.Label(buildPurse, new Rect(84f, 0f, 240f, 84f), "", 36);

            RectTransform catalog = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(CatalogWidth, 288f), Ui.Panel);
            tabs = Ui.Fill(catalog, "Rayons");
            strip = Ui.Fill(catalog, "Meubles");
            rooms = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 308f), new Vector2(CatalogWidth, RoomsHeight), Ui.Panel, "Pièces");
            RectTransform advice = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 408f), new Vector2(760f, 64f), Ui.Panel);
            advice.GetComponent<Graphic>().raycastTarget = false;
            hint = Ui.Label(advice, new Rect(16f, 0f, 728f, 64f), "", Ui.Small, null, TextAnchor.MiddleCenter);
            RectTransform actions = Ui.Anchored(build, new Vector2(0f, 1f), new Vector2(Ui.Margin, -156f), new Vector2(160f, 340f), Ui.Panel);
            placing = actions.gameObject;
            Ui.Button(actions, new Rect(16f, 230f, 128f, Ui.Touch), null, Ui.Red, () => builder.SelectTool(BuildTool.None), Ui.Body, "fermer");
            Ui.Button(actions, new Rect(16f, 122f, 128f, Ui.Touch), null, Ui.Card, () => builder.Rotate(), Ui.Body, "tourner");
            confirm = Ui.Button(actions, new Rect(16f, 14f, 128f, Ui.Touch), null, Ui.Accent, () => builder.Confirm(), Ui.Body, "ok");
            shades = Ui.Anchored(build, new Vector2(0f, 1f), new Vector2(Ui.Margin + 172f, -156f), new Vector2(ShadesWidth, ShadeRows * ShadeStep + 22f), Ui.Panel, "Couleurs");

            choices = new ChoiceMenu(live);
            shop = new HomeStoreScreen(build, world, item =>
            {
                ShowPage(false, item);
                builder.SelectFurniture(item);
            }, () => ShowPage(true, null, EditTool.Floor));
            ShowPage(false);
        }

        /// <summary>Avec une voiture, il choisit : à pied, ou au volant, garée devant la porte.</summary>
        void GoOut()
        {
            Garage garage = world.Garage;
            if (garage.Car == null)
            {
                client.Do(ActionKind.GoOut);
                return;
            }
            var ways = new List<ChoiceMenu.Choice>
            {
                new ChoiceMenu.Choice { Label = "À pied", Icon = "sortie", Do = () => client.Do(ActionKind.GoOut) },
                new ChoiceMenu.Choice
                {
                    Label = garage.Others.Count > 0 ? garage.Car.Name : garage.Car.IsMoto ? "Avec ma moto" : "Avec ma voiture", Icon = garage.Car.IsMoto ? "moto" : "voiture", Do = () => client.Do(ActionKind.TakeCar)
                }
            };
            // Ses autres voitures, l'une sous l'autre : il prend celle qu'il veut.
            for (int i = 0; i < garage.Others.Count; i++)
            {
                int pick = i;
                CarModel model = CarModel.Find(garage.Others[i].car);
                ways.Add(new ChoiceMenu.Choice { Label = model.Name, Icon = model.IsMoto ? "moto" : "voiture", Problem = garage.WhyCannotUse(i) == null ? null : "Vide d'abord ton coffre", Do = () => client.Do(ActionKind.UseCar, "", pick) });
            }
            choices.Open("Sortir", ways, new Vector2(Screen.width, 300f * Screen.height / Ui.Height));
        }

        /// <summary>Arrête ce qu'il fait ; au travail, demande d'abord, car la journée sera payée en partie.</summary>
        void Stop()
        {
            if (!world.IsAtWork)
            {
                // La suite de la file garde sa place.
                client.Do(ActionKind.CancelOrder);
                return;
            }
            choices.Open("Payé pour les heures faites", new List<ChoiceMenu.Choice>
            {
                new ChoiceMenu.Choice { Label = "Rentrer maintenant", Icon = "maison", Do = () => client.Do(ActionKind.EndWorkDay) },
                new ChoiceMenu.Choice { Label = "Finir la journée", Icon = "travail", Do = () => { } }
            }, new Vector2(0f, 300f * Screen.height / Ui.Height));
        }

        const float ShadeStep = 78f, ShadeSize = 66f, ShadesWidth = ShadeColumns * ShadeStep + 22f;
        const int ShadeRows = 4, ShadeColumns = 3;

        /// <summary>Les couleurs du meuble en main ; toucher une pastille le repeint aussitôt.</summary>
        void DrawShades()
        {
            FurnitureDefinition item = builder.Tool == BuildTool.Buy ? builder.Selected : null;
            Show(shades.gameObject, item != null && item.Shades.Count > 0);
            if (item == null || item == shownShades && builder.Shade == shownShade) return;
            shownShades = item;
            shownShade = builder.Shade;
            Ui.Clear(shades);
            shades.sizeDelta = new Vector2(ShadesWidth, (item.Shades.Count + ShadeColumns - 1) / ShadeColumns * ShadeStep + 22f);
            for (int i = 0; i < item.Shades.Count; i++)
            {
                int shade = i;
                var area = new Rect(17f + i % ShadeColumns * ShadeStep, 17f + i / ShadeColumns * ShadeStep, ShadeSize, ShadeSize);
                if (i == shownShade) Ui.Box(shades, new Rect(area.x - 5f, area.y - 5f, ShadeSize + 10f, ShadeSize + 10f), Ui.Accent, "_rond");
                Ui.MakeClickable(Ui.Box(shades, area, Ui.ColorOf(item.Shades[i]), "_rond"), () => builder.SelectShade(shade));
            }
        }

        /// <summary>« Mon caractère » prend la place du sac et de la garde-robe.</summary>
        void ShowCharacter()
        {
            bag.Close();
            closet.Close();
            chat.Root.SetActive(false);
            neighbour.Close();
            household.Close();
            dream.Close();
            character.Toggle();
        }

        /// <summary>Un choix important est à l'écran : un événement attend son tour.</summary>
        public bool IsAsking => dream.IsOpen || character.IsOpen && !world.Traits.AreChosen;

        void ShowDream()
        {
            bag.Close();
            closet.Close();
            chat.Root.SetActive(false);
            neighbour.Close();
            household.Close();
            character.Close();
            dream.Toggle();
        }

        /// <summary>Le joueur touche le voisin de passage : sa fiche, et ce qu'on peut lui dire. Celui qui habite ici a la sienne.</summary>
        public void ShowNeighbour(SimAgent guest)
        {
            if (guest.IsHousemate) ShowHousehold(guest.Housemate);
            else if (guest.IsChild)
            {
                ShowHousehold(null);
                household.Open(guest.Child);
            }
            else OpenTalk(guest);
        }

        /// <summary>L'écran social prend toute la place.</summary>
        void CloseAll()
        {
            bag.Close();
            closet.Close();
            character.Close();
            dream.Close();
            neighbour.Close();
            household.Close();
            door.Close();
            together.Close();
            choices.Close();
            arts.Close();
            chat.Root.SetActive(false);
        }

        /// <param name="person">Celui dont on ouvre la fiche ; null pour toute la maisonnée.</param>
        void ShowHousehold(Neighbour person)
        {
            bag.Close();
            closet.Close();
            character.Close();
            dream.Close();
            neighbour.Close();
            door.Close();
            chat.Root.SetActive(false);
            household.Open(person);
        }

        void OpenTalk(SimAgent guest)
        {
            household.Close();
            bag.Close();
            closet.Close();
            character.Close();
            dream.Close();
            chat.Root.SetActive(false);
            neighbour.Open(guest);
        }

        void OpenCloset()
        {
            character.Close();
            dream.Close();
            neighbour.Close();
            household.Close();
            bag.Close();
            closet.Toggle();
        }

        public void ShowFace(Texture face) => life.ShowFace(face);

        static float CatalogWidth => Ui.Width - 2f * Ui.Margin;

        static readonly Color Faded = new Color(1f, 1f, 1f, 0.28f), Asleep = new Color(0.62f, 0.68f, 0.76f);

        /// <summary>Annuler ou refaire ; renvoie l'icône, pâle quand il n'y a rien à reprendre.</summary>
        Image AddHistory(RectTransform parent, float x, string icon, ActionKind action)
        {
            Image button = Ui.Button(parent, new Rect(x, 14f, 96f, Ui.Touch), null, Ui.Card, () => client.Do(action));
            return Ui.Icon(button.transform, new Rect(24f, 22f, 48f, 48f), icon);
        }

        /// <summary>Les meubles livrés par UriEx, à poser.</summary>
        public void OpenBoxes()
        {
            builder.SetActive(true);
            ShowPage(false);
            shop.ShowBoxes();
        }

        /// <param name="item">Article dont on montre la famille.</param>
        void ShowPage(bool isBuilding, FurnitureDefinition item = null, EditTool tool = EditTool.Room)
        {
            if (item != null) shop.Remember(item.Department, item.Group);
            builder.SelectTool(BuildTool.None);
            Ui.Clear(pages);
            Ui.Tab(pages, new Rect(212f, 14f, 162f, Ui.Touch), "Boutique", !isBuilding, () =>
            {
                ShowPage(false);
                shop.Show(true);
            });
            Ui.Tab(pages, new Rect(382f, 14f, 162f, Ui.Touch), "Construire", isBuilding, () => ShowPage(true));
            if (isBuilding) ShowTool(tool);
            else ShowGroup(shop.Department, shop.Group ?? HomeStore.GroupsOf(shop.Department)[0]);
        }

        /// <summary>Le joueur touche un meuble : tout ce que l'on peut en faire, à côté du doigt.</summary>
        /// <param name="house">Sa maison, ou celle de l'ami chez qui il est : là, rien ne se déplace ni ne se vend.</param>
        internal static List<ChoiceMenu.Choice> ChoicesFor(OnlineClient client, World house, Furniture item)
        {
            var list = new List<ChoiceMenu.Choice>();
            IReadOnlyList<FurnitureUse> uses = FurnitureUse.Of(item.Definition);
            if (item.IsBroken) return list;
            SimAgent visitor = null;
            if (house != client.World)
                foreach (SimAgent sim in house.Sims)
                    if (sim.Id == client.PlayerId) visitor = sim;
            // Chez un ami, le serveur sait ce que j'ai en poche : lui seul dira non.
            string problem = house == client.World ? house.WhyCannotUse(item) : item.Definition.IsPrivate && visitor != null && !house.LendsBedAndShower ? "Pas prêté" : null;
            if (problem == null && item.IsFull) problem = "Déjà occupé";
            for (int i = 0; i < uses.Count; i++)
            {
                // Chez soi, son livre et sa toile ont leur propre fenêtre (voir ArtScreen).
                if (uses[i].Craft.HasValue && house == client.World) continue;
                if (uses[i].IsPlate && (house != client.World || !house.Meals.CanEatAt(item))) continue;
                // Un plat l'attend : il le mange, sans toucher aux provisions.
                if (uses[i].UsesProvision && house == client.World && house.Meals.CanEatAt(item)) continue;
                string rank = i.ToString();
                string why = problem ?? (house == client.World && uses[i].UsesProvision && house.Provisions == 0 ? "Plus de provisions" : house == client.World ? house.WhyCannotUse(item, null, uses[i]) : null);
                list.Add(new ChoiceMenu.Choice
                {
                    Label = uses[i].Label, Icon = uses[i].Icon, Problem = why, Do = () => client.Do(ActionKind.UseFurniture, rank, Protocol.Encode(item.Origin))
                });
                // Son plat attend : c'est la première chose à faire de cette table.
                if (uses[i].IsPlate && list.Count > 1)
                {
                    list.Insert(0, list[list.Count - 1]);
                    list.RemoveAt(list.Count - 1);
                }
            }
            if (house == client.World && house.Meals.DirtyOn(item) > 0)
                list.Insert(0, new ChoiceMenu.Choice { Label = house.Meals.DirtyOn(item) > 1 ? "Prendre les assiettes" : "Prendre l'assiette sale", Icon = "menage", Do = () => client.Do(ActionKind.ClearTable, "", Protocol.Encode(item.Origin)) });
            if (item.HasSwitch)
                list.Add(new ChoiceMenu.Choice
                {
                    Label = item.IsOn ? "Éteindre" : "Allumer", Icon = item.IsOn ? "lune" : "tele", Problem = item.IsOn || house.HasPower ? null : "Pas de courant",
                    Do = () => client.Do(ActionKind.SwitchScreen, item.IsOn ? "" : "1", Protocol.Encode(item.Origin))
                });
            return list;
        }

        static string CreateWord(Art art)
        {
            switch (art)
            {
                case Art.Book: return "Écrire un livre";
                case Art.Painting: return "Peindre une toile";
                case Art.Song: return "Faire une chanson";
                case Art.Beat: return "Composer une instru";
                case Art.Film: return "Écrire un film";
                case Art.Skit: return "Écrire un sketch";
                default: return "Filmer une vidéo";
            }
        }

        /// <param name="finger">Où il l'a touché, en pixels.</param>
        public void Open(Furniture item, Vector2 finger)
        {
            List<ChoiceMenu.Choice> list = ChoicesFor(client, world, item);
            if (item.IsBroken) list.Add(new ChoiceMenu.Choice { Label = "Réparer", Icon = "bureau", Do = () => repair.Open(item) });
            else if (item.Definition.UsesGas)
            {
                list.Clear();
                list.Add(new ChoiceMenu.Choice { Label = "Cuisiner", Icon = "cuisine", Do = () => cooking.Open(Protocol.Encode(item.Origin)) });
            }
            if (world.Meals.HoldsDirty && Meals.IsWashPlace(item.Definition)) list.Insert(0, new ChoiceMenu.Choice { Label = world.Meals.HeldCount > 1 ? "Laver les assiettes" : "Laver l'assiette", Icon = "menage", Do = () => client.Do(ActionKind.WashPlate) });
            if (item.Definition.Id == Garden.FurnitureId) list.Add(new ChoiceMenu.Choice { Label = "Jardiner", Icon = "plante", Do = garden.Open });
            if (!item.IsBroken)
            {
                // Ce que l'on peut y créer : un seul art se propose tout de suite, plusieurs s'ouvrent à côté.
                var making = new List<ChoiceMenu.Choice>();
                foreach (FurnitureUse use in FurnitureUse.Of(item.Definition))
                    if (use.Craft.HasValue && use.Craft != Craft.Print && Arts.IsMaking(use.Craft.Value)) making.Add(Make(Arts.ArtOf(use.Craft.Value)));
                // Une chanson s'écrit aussi sur l'ordinateur ; elle s'enregistre au studio.
                if (making.Count > 1 && making.TrueForAll(one => one.Label != CreateWord(Art.Song))) making.Add(Make(Art.Song));
                if (making.Count == 1) list.Insert(0, making[0]);
                else if (making.Count > 1) list.Insert(Mathf.Min(1, list.Count), new ChoiceMenu.Choice { Label = "Créer", Icon = "crayon", Do = () => choices.Open("Créer", making, finger) });
            }
            ChoiceMenu.Choice Make(Art art) => new ChoiceMenu.Choice { Label = CreateWord(art), Icon = ArtKind.Of(art).Icon, Do = () => arts.Open(art, item) };
            // Déplacer, pivoter et vendre : seulement dans « Meubler ».
            if (list.Count == 0) return;
            CloseAll();
            choices.Open(item.Definition.Name, list, finger);
        }

        /// <summary>Le joueur touche son propre personnage.</summary>
        public void OpenSelf(Vector2 finger)
        {
            void Play(Gesture gesture)
            {
                OnGesture?.Invoke(gesture);
                if (world.VisitorCount > 0) client.Do(ActionKind.MakeGesture, "", (int)gesture);
            }
            CloseAll();
            var list = new List<ChoiceMenu.Choice>
            {
                new ChoiceMenu.Choice { Label = "S'habiller", Icon = "vetement", Do = OpenCloset },
                new ChoiceMenu.Choice { Label = "Danser", Icon = "fete", Do = () => Play(Gesture.Dance) },
                new ChoiceMenu.Choice { Label = "Rire", Icon = "humeur", Do = () => Play(Gesture.Laugh) },
                new ChoiceMenu.Choice { Label = "S'énerver", Icon = "alerte", Do = () => Play(Gesture.Anger) },
                new ChoiceMenu.Choice { Label = "Mon caractère", Icon = "etoile", Do = ShowCharacter }
            };
            if (world.Player.State != SimState.Idle) list.Insert(0, new ChoiceMenu.Choice { Label = "Arrêter", Icon = "fermer", Do = () => client.Do(ActionKind.CancelOrders) });
            choices.Open(Protocol.FirstName(world.Player.Name), list, finger);
        }

        const float RoomsHeight = 92f, Letter = 13.5f;

        /// <summary>Toutes les pièces au-dessus du bandeau, sans avoir à ouvrir la boutique. Sur un petit écran, la rangée défile.</summary>
        void DrawRooms(Department current)
        {
            List<Department> departments = HomeStore.Shown;
            Vector2 place = roomList != null ? roomList.anchoredPosition : Vector2.zero;
            Ui.Clear(rooms);
            float room = CatalogWidth - 20f, letters = 0f;
            foreach (Department each in departments) letters += HomeStore.NameOf(each).Length * Letter;
            float space = Mathf.Max(34f, (room - letters) / departments.Count), x = 0f;
            roomList = Ui.Scroll(rooms, new Rect(10f, 6f, room, RoomsHeight - 12f), new Vector2(letters + space * departments.Count, RoomsHeight - 12f), true);
            roomList.anchoredPosition = place;
            foreach (Department department in departments)
            {
                string name = HomeStore.NameOf(department);
                float width = name.Length * Letter + space;
                Ui.Tab(roomList, new Rect(x + 2f, 0f, width - 4f, RoomsHeight - 12f), name, department == current, () =>
                {
                    builder.SelectTool(BuildTool.None);
                    ShowGroup(department, HomeStore.GroupsOf(department)[0]);
                });
                x += width;
            }
        }

        void DrawTabs(string[] names, int current, Action<int> onTap)
        {
            Ui.Clear(tabs);
            float width = (CatalogWidth - 32f) / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Ui.Tab(tabs, new Rect(16f + i * width, 12f, width - 10f, 88f), names[i], i == current, () => onTap(index));
            }
            Ui.Clear(strip);
            cards.Clear();
        }

        /// <summary>Un mot dans le bandeau du bas, pour un outil qui n'a rien à choisir.</summary>
        void Explain(string text) => Ui.Label(strip, new Rect(24f, 106f, CatalogWidth - 48f, 170f), text, Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);

        void ShowTool(EditTool tool)
        {
            rooms.gameObject.SetActive(false);
            DrawTabs(Tools, (int)tool, index => ShowTool((EditTool)index));
            Finish[] styles = Finish.Of(tool);
            builder.SelectEdit(tool, 0);
            if (tool == EditTool.Wall) Explain($"{Ui.Money(World.WallPrice)} le mètre. Une porte ou une fenêtre se pose ensuite dessus.");
            else if (tool == EditTool.Break) Explain("Casser un mur est gratuit. Garde toujours une porte pour entrer.");
            if (styles.Length == 0) return;

            RectTransform list = Ui.Scroll(strip, new Rect(12f, 106f, CatalogWidth - 24f, 178f), new Vector2(styles.Length * CardWidth + 8f, 178f), true);
            for (int i = 0; i < styles.Length; i++)
            {
                int style = i;
                RectTransform card = AddCard(list, i, styles[i].Name, styles[i].Price * CountOf(tool), Units[(int)tool], () =>
                {
                    if (BuildMode.IsWhole(tool)) builder.SelectWhole(tool, style);
                    else builder.SelectEdit(tool, style);
                });
                cards[i].Style = style;
                if (tool == EditTool.Paint) Ui.Box(card, new Rect(85f, 10f, 70f, 70f), style == 0 ? HouseShell.OriginalPaint(world.Commune?.Id) : HouseShell.Paints[style], "_rond");
                else Ui.Picture(card, new Rect(75f, 6f, 90f, 78f), $"{Pictures[(int)tool]}_{style}");
            }
        }

        /// <summary>Un toit couvre toute la maison, et un escalier monte tous les étages.</summary>
        int CountOf(EditTool tool) => tool == EditTool.Roof ? world.Grid.Floors.Count : tool == EditTool.Stairs ? Mathf.Max(1, world.Flights) : 1;

        /// <summary>Ce que couvre le prix d'une carte ; vide pour un prix entier.</summary>
        static readonly string[] Units = { "/m²", "", "", "", "", "/m²", "/m", "", "", "" };
        static readonly string[] Pictures = { "sol", "", "", "porte", "fenetre", "sol", "", "toit", "escalier", "ascenseur" };

        const float CardWidth = 252f;

        /// <summary>Carte du bandeau, sans son image ; son prix et son contour changent en direct.</summary>
        RectTransform AddCard(RectTransform list, int index, string label, int price, string unit, Action onTap)
        {
            var area = new Rect(4f + index * CardWidth, 6f, CardWidth - 12f, 162f);
            Image card = Ui.Box(list, area, Ui.Card);
            Ui.MakeClickable(card, onTap);
            Ui.Label(card.transform, new Rect(4f, 84f, area.width - 8f, 36f), label, Ui.Small, null, TextAnchor.MiddleCenter);
            Text cost = Ui.Label(card.transform, new Rect(4f, 118f, area.width - 8f, 36f), Ui.Money(price) + unit, Ui.Small, Ui.Gain, TextAnchor.MiddleCenter);
            cards.Add(new CatalogCard { Cost = price, Price = cost, Outline = Ui.Outline(list, area, Ui.Accent).gameObject });
            return card.rectTransform;
        }

        /// <summary>Une famille de la boutique dans le bandeau, avec les autres du même rayon ; à droite, la vente. Null pour vendre.</summary>
        void ShowGroup(Department department, string group)
        {
            shop.Remember(department, group);
            rooms.gameObject.SetActive(true);
            DrawRooms(department);
            List<string> names = HomeStore.GroupsOf(department);
            names.Add("Vendre");
            int current = group == null ? names.Count - 1 : names.IndexOf(group);
            DrawTabs(names.ToArray(), current, index =>
            {
                bool isSelling = index == names.Count - 1;
                builder.SelectTool(isSelling ? BuildTool.Sell : BuildTool.None);
                ShowGroup(department, isSelling ? null : names[index]);
            });
            if (group == null)
            {
                Explain("Touche un meuble de la maison : il se revend à 70 % de son prix. Ceux du propriétaire restent.");
                return;
            }
            List<FurnitureDefinition> items = HomeStore.In(department);
            items.RemoveAll(item => item.Group != group);

            // Un peu de marge en haut et à gauche, pour ne pas couper le contour du meuble choisi.
            RectTransform list = Ui.Scroll(strip, new Rect(12f, 106f, CatalogWidth - 24f, 178f), new Vector2(items.Count * CardWidth + 8f, 178f), true);
            for (int i = 0; i < items.Count; i++)
            {
                FurnitureDefinition definition = items[i];
                RectTransform card = AddCard(list, i, definition.Name, definition.Price, "", () => builder.SelectFurniture(definition));
                cards[i].Item = definition;
                if (world.Orders.HasBox(definition))
                {
                    cards[i].Cost = 0;
                    cards[i].Price.text = "Déjà payé";
                }
                Ui.Picture(card, new Rect(75f, 6f, 90f, 78f), definition.Id);
            }
        }

        public void Tick(GameClock now)
        {
            Show(live.gameObject, !builder.Active);
            Show(build.gameObject, builder.Active);
            if (builder.Active)
            {
                hint.text = builder.Hint;
                buildMoney.text = Ui.Money(world.Wealth);
                Show(placing, builder.Tool == BuildTool.Buy || builder.Tool == BuildTool.Move);
                if (builder.Tool == BuildTool.Buy || builder.Tool == BuildTool.Move) confirm.color = builder.Problem == null ? Daylight.Blue : Asleep;
                DrawShades();
                shop.Tick();
                Daylight.Write(undo, world.UndoCount > 0 ? Color.white : Faded);
                Daylight.Write(redo, world.RedoCount > 0 ? Color.white : Faded);
                foreach (CatalogCard card in cards)
                {
                    Daylight.Write(card.Price, card.Cost <= world.Funds ? Ui.Gain : Ui.Warning);
                    Show(card.Outline, card.Item != null ? card.Item == builder.Selected : card.Style == builder.CurrentStyle);
                }
            }

            purse.Tick(world, now);
            stars.Tick(world.Law);
            life.Tick(world.Player, Social.HasRequest);
            life.ShowFeeling(world, client.Look.Sex == 0);
            hunger.MoveTo(life.FreeRow);
            hunger.Tick(world.Hospital);
            bool isFree = !builder.Active && !sheet.IsOpen && world.PendingEvent == null;
            character.Tick(isFree);
            dream.Tick(isFree && !character.IsOpen && !neighbour.IsOpen && !household.IsOpen);
            neighbour.Tick();
            household.Tick();
            // Sa fiche prend la place des boutons du bas.
            dock.gameObject.SetActive(!neighbour.IsOpen && !household.IsOpen);
            door.Tick();
            Social.Tick();
            together.Tick();
            courted.Tick(builder.Active || PhoneScreen.IsOut || Social.IsOpen || papers.IsOpen || paperCard.IsOpen || together.IsOpen || roleplay.IsOpen, true);
            papers.Tick();
            if (!papers.IsOpen || paperCard.IsOpen) paperCard.Tick();
            bag.Tick();
            closet.Tick();
            wishes.Tick();
            cooking.Tick();
            lesson.Tick(isFree && !cooking.IsOpen && !Social.IsOpen && !PhoneScreen.IsOut);
            repair.Tick();
            garden.Tick();
            arts.Tick();
            Show(unread, client.Unread + client.UnreadTownNotes > 0);

            Show(parcelPill, isFree && !dream.IsOpen && !character.IsOpen && !neighbour.IsOpen && !household.IsOpen && world.Orders.WhyCannotHandle() == null && !PhoneScreen.IsOut && !Social.IsOpen);
            bool hasMeal = world.Meals.Plates.Count > 0 && world.Player.State != SimState.Away && !world.IsOutside && !IsAtMeal;
            Show(mealPill.gameObject, hasMeal && isFree && !dream.IsOpen && !character.IsOpen && !neighbour.IsOpen && !household.IsOpen && !cooking.IsOpen && !PhoneScreen.IsOut && !Social.IsOpen);
            if (hasMeal)
            {
                mealPill.anchoredPosition = new Vector2(0f, parcelPill.activeSelf ? -198f : -112f);
                int dirty = world.Meals.DirtyOn();
                mealText.text = world.Meals.HoldsDirty ? world.Meals.HeldCount > 1 ? "Laver les assiettes" : "Laver l'assiette" : world.Meals.HoldsMeal ? "Manger à table"
                    : HasMealOut ? "Finir mon plat" : dirty > 1 ? "Prendre les assiettes" : "Prendre l'assiette";
            }
            if (parcelPill.activeSelf) parcelText.text = IsHandling ? "Il s'en occupe…" : world.Orders.IsInHands ? "Ranger le colis" : "Ramasser le colis";

            int company = world.VisitorCount;
            Show(visitorPill, company > 0);
            // Au-dessus de la pastille des amis ; la discussion et les fiches prennent sa place.
            paperButton.anchoredPosition = new Vector2(-Ui.Margin, company > 0 ? 232f : 144f);
            Show(paperButton.gameObject, !chat.Root.activeSelf && !neighbour.IsOpen && !household.IsOpen);
            visitors.text = company > 1 ? $"{company} amis ici" : "1 ami ici";
            // Les souhaits se déplient au même endroit.
            chat.Tick();
            if (chat.Root.activeSelf && (company == 0 || wishes.IsOpen)) chat.Root.SetActive(false);
            // Sans personne pour lire ou entendre, il n'y a rien à jouer.
            if (roleplay.IsOpen && company == 0) roleplay.Close();
            roleplay.Tick();
            voicePill.Tick(company > 0 && !builder.Active);
        }

        /// <summary>Le clavier, sur un ordinateur.</summary>
        public void TickKeys()
        {
            if (builder.Active || !dock.gameObject.activeInHierarchy || sheet.IsOpen || PhoneScreen.IsOut) return;
            if (Desk.Pressed(Key.I))
            {
                closet.Close();
                character.Close();
                dream.Close();
                neighbour.Close();
                household.Close();
                bag.Toggle();
            }
            if (Desk.Pressed(Key.O))
            {
                CloseAll();
                Social.Toggle();
            }
            if (Desk.Pressed(Key.F)) GoOut();
        }

        /// <summary>Il y va, ou il a les mains dedans.</summary>
        bool IsHandling => world.Player.State == SimState.Busy && (world.Player.Current?.Activity?.Id == Activity.TakeParcel.Id || world.Player.Current?.Activity?.Id == Activity.StoreParcel.Id);

        /// <summary>Un plat attend sur une table, entier ou entamé.</summary>
        bool HasMealOut
        {
            get
            {
                foreach (Plate plate in world.Meals.Plates)
                    if (!plate.isHeld && !plate.isDirty) return true;
                return false;
            }
        }

        /// <summary>Il mange, sert ou lave déjà : rien à lui demander.</summary>
        bool IsAtMeal
        {
            get
            {
                SimOrder order = world.Player.Current;
                if (world.Player.State == SimState.Using) return order?.Furniture != null && order.Way.IsPlate;
                return world.Player.State == SimState.Busy && order?.Activity?.Id.StartsWith("plat_") == true;
            }
        }

        /// <summary>L'écran de la maison disparaît : le micro se coupe avec lui.</summary>
        public void Hide()
        {
            if (!Root.activeSelf) return;
            voicePill.Tick(false);
            Social.Close();
            roleplay.Close();
            together.Close();
            papers.Close();
            paperCard.Close();
            Root.SetActive(false);
        }

        static void Show(GameObject target, bool visible)
        {
            if (target.activeSelf != visible) target.SetActive(visible);
        }
    }
}
