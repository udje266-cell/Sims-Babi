// Dessine des écrans précis sans serveur ni partie à créer : une joueuse toute prête, et son téléphone.
// Usage : dotnet run -- <dossier Resources> ecrans <largeur> <dossier de sortie>. Chaque image est un fichier .json (voir Save dans Program.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using SimsBabi.Game;
using UnityEngine;
using UnityEngine.UI;

static class Ecrans
{
    const string Traits = "sociable,drole,melomane";
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    /// <summary>Les bâtiments vus sur les écrans : « genre|niveau|peinture|logo|entreprise|nom ».</summary>
    public static readonly HashSet<string> Photos = new();

    /// <summary>Écrit les morceaux de chaque bâtiment vu, et d'un échantillon de styles, pour les dessiner en dehors de Unity.</summary>
    static void Buildings(string folder)
    {
        for (int style = 0; style < Premises.Styles.Length; style++)
        {
            byte paint = Premises.Encode(style, (style * 3 + 1) % Premises.Walls.Length), logo = (byte)(style * 5 % Company.LogoColors);
            foreach (int level in new[] { 1, 3, 6, 10 }) Photos.Add($"hotel|{level}|{paint}|{logo}|e{style * 7 + level}|");
            CompanyKind kind = CompanyKind.All[style % 9];
            foreach (int level in new[] { 1, 3, 5 }) Photos.Add($"{kind.Id}|{level}|{paint}|{logo}|e{style * 11 + level}|");
        }
        // L'informatique : chaque genre du premier au dernier niveau, en Techno, puis dans une autre architecture.
        int tech = 0;
        foreach (CompanyKind one in CompanyKind.All)
            if (one.IsTech)
            {
                for (int level = 1; level <= 5; level++) Photos.Add($"{one.Id}|{level}|{Premises.Encode(Premises.Techno, (tech * 3 + 8) % Premises.Walls.Length)}|{tech * 3 % Company.LogoColors}|t{tech * 5 + level}|");
                Photos.Add($"{one.Id}|4|{Premises.Encode(tech, tech)}|{tech}|u{tech}|");
                tech++;
            }
        // Le même choix chez quatre patrons : les détails changent quand même.
        for (int i = 0; i < 4; i++) Photos.Add($"hotel|4|{Premises.Encode(0, 1)}|0|patron{i}|");
        // Le même hôtel, de l'auberge à la tour palace.
        for (int level = 1; level <= 10; level++) Photos.Add($"hotel|{level}|{Premises.Encode(1, 1)}|1|aya|");
        using (var file = new StreamWriter(Path.Combine(folder, "batiments.txt")))
            foreach (string photo in Photos)
            {
                string[] parts = photo.Split('|');
                WritePieces(file, photo, new Premises(CompanyKind.Find(parts[0]), int.Parse(parts[1]), byte.Parse(parts[2]), byte.Parse(parts[3]), parts[4]));
            }
        // Les commerces tout faits : trois patrons par métier, de plus en plus grands.
        using var shops = new StreamWriter(Path.Combine(folder, "commerces.txt"));
        foreach (BusinessKind kind in BusinessKind.All)
            for (int i = 1; i <= 3; i++)
            {
                var one = new Premises("patron" + i, kind.Id, i);
                WritePieces(shops, $"{kind.Id}|{i}|{one.Tint:x6}|{one.Logo}|{N(one.SignX)}|Chez {new[] { "Aya", "Koffi", "Awa" }[i - 1]}", one);
            }
    }

    static string N(float value) => value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    static string P(P3 p) => $"{N(p.X)} {N(p.Y)} {N(p.Z)}";

    static void WritePieces(StreamWriter file, string name, Premises one)
    {
        file.WriteLine($"# {name}");
        file.WriteLine($"C {one.Accent:x6} {one.Trim:x6}");
        file.WriteLine($"S {N(one.Sign.Bottom)} {N(one.Sign.Z)} {N(one.Sign.Width)} {N(one.Sign.Height)}");
        foreach (Piece piece in one.Pieces)
            file.WriteLine(piece.Kind == Piece.Shape.Model ? $"M {piece.Name} {piece.Color:x6} {P(piece.A)} {P(piece.B)} {piece.Yaw} {(piece.IsLit ? 1 : 0)}" : piece.Kind == Piece.Shape.Box ? $"B {piece.Color:x6} {P(piece.A)} {P(piece.B)}" : piece.Kind == Piece.Shape.Tube ? $"T {piece.Color:x6} {P(piece.A)} {P(piece.B)} {N(piece.Radius)} {N(piece.End)} {piece.Sides}"
                : $"F {piece.Color:x6} {P(piece.A)} {P(piece.B)} {P(piece.C)} {P(piece.D)}");
    }

    static void Set(object target, string name, object value)
    {
        for (Type type = target.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetField(name, Any) is { } field) { field.SetValue(target, value); return; }
            if (type.GetProperty(name, Any) is { } property && property.GetSetMethod(true) != null) { property.SetValue(target, value); return; }
        }
        throw new Exception($"Introuvable : {name}");
    }

    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Any).GetValue(target);

    static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethods(Any).First(method => method.Name == name && method.GetParameters().Length == args.Length).Invoke(target, args);

    public static void Draw(GameManager manager, GameObject host, string folder, Func<Transform, IEnumerable<GameObject>> ordered, Action<string> save)
    {
        Directory.CreateDirectory(folder);
        // Pas de connexion : rien ne part, rien n'arrive.
        OnlineClient.NewWire = _ => throw new InvalidOperationException();
        Ui.Clear(Get<RectTransform>(manager, "screens"));
        Ui.Clear(Get<RectTransform>(manager, "messages"));
        var look = new PlayerLook { Sex = 0, Skin = 1, Hair = 6, Top = 3, Bottom = 1, BottomColor = 1, Shoes = 2, ShoesColor = 0 };
        var client = new OnlineClient("ws://localhost:1", "", "Aya", look);
        Set(manager, "client", client);
        Set(client, "PlayerId", "moi");
        var world = new World(Abidjan.City, "Aya", 4, 15 * 60 + 20);
        Set(client, "World", world);
        world.Earn(600000);
        Console.WriteLine("logement : " + world.MoveTo(Abidjan.City.Find("yopougon"), HousingType.TwoRooms));
        world.Earn(400000);
        Console.WriteLine("traits : " + world.ChooseTraits(Ecrans.Traits));
        world.Phone.BuyHandset(Handset.Find("occasion"));
        world.Phone.BuySim(Operator.Find("mandarine"));
        world.Wave.Deposit(200000);
        world.Bag.KeepWorn(look);
        foreach (NeedType need in Enum.GetValues(typeof(NeedType))) world.Player.Needs[need] = 78f;
        var overlay = new Overlay(Get<RectTransform>(manager, "messages"), client, () => { }, null);
        Set(manager, "overlay", overlay);
        Set(manager, "voice", new VoiceLine(client, _ => { }));
        Call(manager, "StartLife");
        Ui.Clear(Get<RectTransform>(manager, "messages"));
        var phone = Get<PhoneScreen>(manager, "phone");
        var home = Get<HomeHud>(manager, "homeHud");

        void Tick()
        {
            phone.Tick(world.Clock);
            home.Tick(world.Clock);
        }
        void Tap(string label)
        {
            GameObject text = ordered(host.transform).LastOrDefault(go => go.GetComponent<Text>()?.text is { } said && (said == label || label.EndsWith("*", StringComparison.Ordinal) && said.StartsWith(label.TrimEnd('*'), StringComparison.Ordinal)))
                ?? throw new Exception($"Bouton introuvable : {label}");
            for (Transform t = text.transform; t is not null; t = t.parent)
                if (t.GetComponent<Button>() is { } button)
                {
                    button.onClick.Handlers();
                    Tick();
                    return;
                }
            throw new Exception($"Rien à toucher : {label}");
        }
        void Shot(string name)
        {
            Tick();
            save(Path.Combine(folder, name + ".json"));
            Console.WriteLine("image " + name);
        }
        void Try(string name, Action steps)
        {
            try { steps(); }
            catch (Exception error) { Console.WriteLine($"ÉCHEC {name} : {(error is TargetInvocationException ? error.InnerException : error)}"); }
        }
        void Restart()
        {
            phone.Close();
            phone.Toggle();
            Tick();
        }

        // ---------------------------------------------------------------- UriEx

        // ---------------------------------------------------------------- Sur un ordinateur
        if (Desk.IsOn)
        {
            var screens = Get<RectTransform>(manager, "screens");
            var messages = Get<RectTransform>(manager, "messages");
            Try("pc", () =>
            {
                Shot("pc_1_maison");
                KeysPanel.Open(messages);
                Shot("pc_2_touches");
                KeysPanel.Close();
                new SettingsPanel(messages, () => { }, () => { }, true);
                Shot("pc_3_reglages");
                SettingsPanel.TryClose();
                phone.Toggle();
                Shot("pc_4_telephone");
                phone.Close();
            });
            Try("pc rue", () =>
            {
                home.Root.SetActive(false);
                Set(client, "InstanceName", "Yopougon 1");
                Set(client, "StreetCommuneId", "yopougon");
                var street = Get<StreetHud>(manager, "streetHud");
                street.Root.SetActive(true);
                var now = world.Clock;
                street.Tick(now);
                Shot("pc_5_rue");
                street.ShowMenu(true);
                street.Tick(now);
                Shot("pc_6_menu");
                street.Root.SetActive(false);
            });
            Try("pc volant", () =>
            {
                RectTransform layer = Ui.Fill(screens, "Essai");
                var hud = new DriveHud(layer, client, new AreaMenu(layer, client), new DutyGoal(client));
                Get<GameObject>(hud, "driver").SetActive(true);
                Get<GameObject>(hud, "door").SetActive(false);
                Get<Text>(hud, "speed").text = "46";
                Shot("pc_7_volant");
                Call(hud, "ShowMenu", true);
                Shot("pc_8_volant_menu");
            });
            return;
        }

        Try("uriex", () =>
        {
            Restart();
            Shot("uriex_1_accueil_telephone");
            Call(phone, "Go", Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowStore", Any)));
            Shot("uriex_2_rayons");
            Tap("Vêtements");
            Shot("uriex_3_vetements");
            Tap("Robe");
            Shot("uriex_4_robe");
            Tap("Ajouter au panier");
            Call(phone, "Back");
            Call(phone, "Back");
            Tap("Électroménager");
            Shot("uriex_5_electromenager");
            Tap("Mini-frigo");
            Tap("Ajouter au panier");
            Shot("uriex_6_frigo");
            Call(phone, "Back");
            Call(phone, "Back");
            Tap("Cuisine");
            Shot("uriex_7_cuisine");
            for (int i = 0; i < 4; i++) Call(phone, "SetCart", OnlineItem.Find("gigname"), i + 1);
            Call(phone, "SetCart", OnlineItem.Find("gananas"), 2);
            Shot("uriex_7b_quantite");
            Call(phone, "Back");
            Set(phone, "searched", "lampe");
            Call(phone, "Go", Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowSearch", Any)));
            Shot("uriex_8_recherche");
            Call(phone, "Go", Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowCart", Any)));
            Set(phone, "ridesWithWave", true);
            Call(phone, "Draw");
            Shot("uriex_9_panier");
        });
        Try("colis", () =>
        {
            var basket = new OnlineBasket { Ticket = 9 };
            foreach (string key in new[] { "fmini_fridge", "farmchair", "farmchair", "gparfum" }) basket.Set(OnlineItem.Find(key), basket.CountOf(key) + 1);
            basket.Total = (int)basket.Cost;
            Console.WriteLine("commande : " + (world.Orders.Order(basket, 0, false) ?? "payée"));
            world.AdvanceTo(world.Clock.TotalMinutes + OnlineOrders.DeliveryMinutes + 1, true);
            var next = new OnlineBasket { Ticket = 10 };
            next.Set(OnlineItem.Find("ftv"), 1);
            next.Total = (int)next.Cost;
            Console.WriteLine("commande : " + (world.Orders.Order(next, 0, false) ?? "payée"));
            Restart();
            Call(phone, "Go", Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowParcels", Any)));
            Shot("colis_1_suivi");
            phone.Close();
            Get<DreamPanel>(home, "dream").Close();
            Shot("colis_1b_maison");
            while (world.Orders.Door.Count > 0) Call(world.Orders, "PutAway", false);
            home.OpenBoxes();
            Shot("colis_2_a_poser");
            Get<BuildMode>(home, "builder").SetActive(false);
            Get<HomeStoreScreen>(home, "shop").Show(false);
        });

        // ---------------------------------------------------------------- Discussion générale, prénoms dans la rue

        Try("discussion", () =>
        {
            phone.Close();
            var said = new (string Id, string Name, string Text, int Ago)[]
            {
                ("k", "Koffi Yao", "Bonsoir Babi ! Qui est à Cocody ?", 14), ("a", "Awa Koné", "Moi, devant le maquis.", 13), ("a", "Awa Koné", "On dit quoi ?", 13),
                ("moi", "Aya Kouassi", "Je rentre du travail, j'arrive dans cinq minutes si personne ne prend ma place.", 9),
                ("y", "Yao Bamba", "Mon salon de coiffure embauche à Yopougon, 15 000 F la journée, passez me voir.", 4), ("k", "Koffi Yao", "Je passe demain.", 1),
            };
            var lines = Get<List<TownLine>>(client, "townLines");
            foreach ((string id, string name, string text, int ago) in said) lines.Add(new TownLine { Id = id, Name = name, Text = text, At = 1798916400000L - ago * 60000L });
            Set(client, "OnlineCount", 12);
            Set(client, "TownTalkVersion", 1);
            Set(client, "MayWrite", true);
            home.Social.Toggle();
            Shot("discussion_1");
            foreach ((string id, string name, string text, int ago) in new (string, string, string, int)[]
            {
                ("k", "Koffi Yao", "Babi c'est doux 😂😂😂🔥", 1), ("a", "Awa Koné", "🇨🇮❤️ On est ensemble 🤝🏾", 1), ("moi", "Aya Kouassi", "J'arrive 🏃🏾‍♀️ gardez-moi un jus 🥤 et du poulet 🍗🍗, j'ai trop faim 😭", 0),
                ("y", "Yao Bamba", "👍🏾", 0)
            }) lines.Add(new TownLine { Id = id, Name = name, Text = text, At = 1798916400000L - ago * 60000L });
            Set(client, "TownTalkVersion", 3);
            Shot("emojis_1_messages");
            GameObject smile = GameObject.All.First(one => one != null && one.activeInHierarchy && one.GetComponent<RawImage>()?.texture?.name == "emojis_planche");
            smile.transform.parent.GetComponent<Button>().onClick.Invoke();
            Shot("emojis_2_clavier");
            typeof(EmojiPicker).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            lines.Clear();
            Set(client, "TownTalkVersion", 2);
            Set(client, "MayWrite", false);
            Shot("discussion_2_vide_phrases");
            Set(client, "MayWrite", true);
            home.Social.Close();
        });
        Try("supprimer", () =>
        {
            var messages = Get<RectTransform>(manager, "messages");
            new SettingsPanel(messages, () => { }, () => { }, true, () => { });
            Shot("supprimer_1_reglages");
            SettingsPanel.TryClose();
            new ErasePanel(messages, () => { });
            Shot("supprimer_2_confirmer");
            Ui.Clear(messages);
        });
        Try("prenoms", () =>
        {
            RectTransform layer = Ui.Fill(Get<RectTransform>(manager, "screens"), "Essai");
            void Plate(float y, string name, bool isMe, bool isNpc) =>
                ((RectTransform)typeof(AvatarView).GetMethod("AddPlate", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { layer, name, isMe, isNpc })).anchoredPosition = new Vector2(0f, y);
            Plate(150f, "Aya", true, false);
            Plate(50f, "Koffi", false, false);
            Plate(-50f, "Ibrahim", false, true);
            Shot("prenoms");
            UnityEngine.Object.Destroy(layer.gameObject);
        });

        // ---------------------------------------------------------------- Le Cercle

        Try("cercle", () =>
        {
            var gang = new Gang { Id = "g", Name = "Les Lagunaires", Till = 45000, Clues = 12 };
            gang.Members.Add(new GangMember { Id = "moi", Name = "Aya", Rank = GangRank.Chief, IsOnline = true });
            gang.Members.Add(new GangMember { Id = "a", Name = "Koffi", IsOnline = true });
            gang.Members.Add(new GangMember { Id = "b", Name = "Moussa" });
            Set(client, "MyGang", gang);
            phone.Close();
            phone.Toggle();
            phone.OpenGang();
            Shot("cercle_1_sans_planque");
            Tap("Louer une planque, *");
            Shot("cercle_2_communes");
            Tap("Cocody");
            Shot("cercle_3_loyer");
            gang.CommuneId = "cocody";
            gang.Door = new MapPoint(20f, 20f);
            gang.RentUntil = client.Now + 3 * 86400000L + 7200000L;
            phone.OpenGang();
            Shot("cercle_4_planque");
            Tap("M'y déposer, *");
            Shot("cercle_5_trajet");
        });

        // ---------------------------------------------------------------- La maison, le compte

        Try("meubles", () =>
        {
            phone.Close();
            foreach (string id in new[] { "aquarium", "dining_table", "plant" })
            {
                var item = new Furniture(FurnitureCatalog.Get(id), new Cell(3, 3), 0);
                home.Open(item, new Vector2(Screen.width * 0.45f, Screen.height * 0.5f));
                Shot("meuble_" + id);
            }
        });

        Try("compte", () =>
        {
            var screens = Get<RectTransform>(manager, "screens");
            RectTransform layer = Ui.Fill(screens, "Essai");
            var menu = new MainMenu(layer, false, () => { }, () => { });
            Shot("compte_1_menu");
            menu.Dispose();
            var account = new AccountScreen(layer, "ws://localhost:1", "", false, _ => { });
            Call(account, "AskCode", "");
            Shot("compte_2_google");
            UnityEngine.Object.Destroy(layer.gameObject);

            // Un autre personnage vit déjà sur cet appareil.
            layer = Ui.Fill(screens, "Essai");
            menu = new MainMenu(layer, true, () => { }, () => { });
            Shot("compte_3_menu_deja");
            menu.Dispose();
            account = new AccountScreen(layer, "ws://localhost:1", "", false, _ => { }, null, true);
            Shot("compte_4_changer");
            UnityEngine.Object.Destroy(layer.gameObject);

            // Le serveur répond que ce compte Google garde un autre personnage.
            layer = Ui.Fill(screens, "Essai");
            AccountLink.Post = (_, _) => System.Threading.Tasks.Task.FromResult((false, AccountLink.TakenWords));
            account = new AccountScreen(layer, "ws://localhost:1", "secret", false, _ => { }, _ => { });
            Call(account, "Run", (Func<System.Threading.Tasks.Task>)(() => (System.Threading.Tasks.Task)Call(account, "Finish", "123456")));
            Shot("compte_5_autre");
            UnityEngine.Object.Destroy(layer.gameObject);

            // Dans un navigateur, la page se recharge : la demande et le code attendent hors du jeu.
            var kept = new Dictionary<string, string>();
            (Action<string, string> keep, Func<string, string> read) = (AccountScreen.Keep, AccountScreen.Kept);
            AccountScreen.Keep = (key, text) => kept[key] = text;
            AccountScreen.Kept = key => kept.GetValueOrDefault(key, "");
            string gone = "", sent = "", found = "";
            AccountScreen.Leave = address => gone = address;
            void Expect(bool isTrue, string what) { if (!isTrue) throw new InvalidOperationException("Compte web : " + what); }
            AccountLink.Post = (address, body) =>
            {
                sent = body;
                return System.Threading.Tasks.Task.FromResult((true, address.AbsolutePath == AccountLink.StartPath ? "demande\nhttps://essai/aller" : "secret retrouvé"));
            };
            layer = Ui.Fill(screens, "Essai");
            account = new AccountScreen(layer, "ws://localhost:1", "", false, _ => { });
            Expect(gone == "https://essai/aller" && sent == "\n" + AccountLink.FromPage, "la page part chez Google");
            Expect(kept["compte_demande"].StartsWith("demande retrouver "), "la demande attend");
            kept["compte_code"] = "123456";
            AccountLink.Post = (_, _) => System.Threading.Tasks.Task.FromResult((false, AccountLink.NoNetworkWords));
            Expect(AccountScreen.Resume(layer, "ws://localhost:1", "", token => found = token, () => { }) && found == "" && kept["compte_code"] == "123456", "sans réseau, rien n'est perdu");
            AccountLink.Post = (_, body) => System.Threading.Tasks.Task.FromResult((body == "demande\n123456", "secret retrouvé"));
            Expect(AccountScreen.Resume(layer, "ws://localhost:1", "", token => found = token, () => { }) && found == "secret retrouvé", "le personnage revient seul");
            Expect(kept["compte_demande"] == "" && kept["compte_code"] == "", "rien ne traîne");
            Expect(!AccountScreen.Resume(layer, "ws://localhost:1", "", _ => { }, () => { }), "rien en cours");
            UnityEngine.Object.Destroy(layer.gameObject);
            layer = Ui.Fill(screens, "Essai");
            kept["compte_code"] = "123456";
            Expect(AccountScreen.Resume(layer, "ws://localhost:1", "", _ => { }, () => { }), "un code seul se dit");
            Shot("compte_6_pas_finie");
            (AccountScreen.Keep, AccountScreen.Kept, AccountScreen.Leave) = (keep, read, null);
            AccountLink.Post = null;
            UnityEngine.Object.Destroy(layer.gameObject);
        });

        // ---------------------------------------------------------------- Le travail

        Try("travail", () =>
        {
            var screens = Get<RectTransform>(manager, "screens");
            var shown = new List<GameObject>();
            foreach (Transform child in screens) if (child.gameObject.activeSelf) { shown.Add(child.gameObject); child.gameObject.SetActive(false); }
            RectTransform layer = Ui.Fill(screens, "Essai");
            var hud = new ShiftHud(layer, client);
            Set(client, "StreetCommuneId", "hopital-cocody");
            WorkMission mission = WorkMission.ForJob(Job.Find("medecin"))[0];
            for (int step = 0; step < 2; step++)
            {
                Set(client, "MyShift", new ShiftState { IsOn = true, WearsUniform = true, Mission = mission, Done = (byte)step, Task = mission.Steps[step].Task });
                hud.Tick(true, false, null, 1f);
                Shot($"travail_{step + 1}_mission");
                Set(hud, "openUntil", 0f);
                hud.Tick(true, false, null, 1f);
                Shot($"travail_{step + 1}b_range");
            }
            Set(client, "MyShift", new ShiftState { IsOn = true, WearsUniform = true, Mission = mission, Done = 3, Task = mission.Steps[3].Task, IsAsked = true });
            hud.Tick(true, false, null, 1f);
            Shot("travail_3_question");
            (Job Job, int Level, int Merits) was = (world.Job, world.JobLevel, world.Merits);
            Set(world, "Job", Job.Find("infirmier"));
            Set(world, "JobLevel", 4);
            WorkMission lead = WorkMission.Now(world.Job, 1, 0, 4);
            Set(client, "MyShift", new ShiftState { IsOn = true, WearsUniform = true, Mission = lead, Done = 0, Task = lead.Steps[0].Task });
            hud.Tick(true, false, null, 1f);
            Shot("travail_4_chef");
            Set(client, "MyShift", new ShiftState());
            hud.Tick(false, false, null, 1f);
            Call(hud, "Celebrate", world);
            Shot("travail_5_promotion");
            Set(world, "Job", was.Job);
            Set(world, "JobLevel", was.Level);
            Set(client, "MyShift", new ShiftState());
            Set(client, "StreetCommuneId", "");
            UnityEngine.Object.Destroy(layer.gameObject);
            foreach (GameObject one in shown) one.SetActive(true);
        });

        // ---------------------------------------------------------------- Ses voitures

        Try("voitures", () =>
        {
            SaveData.GarageState garage = world.Save().garage;
            SaveData.CarState Car(string id, int color, float fuel, int loan = 0) => new SaveData.CarState { car = id, color = color, fuel = fuel, wear = 20f, loanLeft = loan * 90000, loanMonths = loan, loanPayment = loan > 0 ? 90000 : 0 };
            world.Garage.ShowTo(new List<SaveData.CarState> { Car("karite", 3, 31f), Car("expresso", 0, 12f), Car("desire", 4, 20f, 24), Car("cryptonne", 1, 3f) });
            Set(world.Garage, "HasLicence", true);
            RectTransform layer = Ui.Fill(Get<RectTransform>(manager, "screens"), "Essai des voitures");
            var shown = new List<GameObject>();
            foreach (Transform other in layer.parent)
                if (other != layer && other.gameObject.activeSelf) { shown.Add(other.gameObject); other.gameObject.SetActive(false); }
            var menu = new CarMenu(layer, client, (id, name) => { });
            menu.Toggle();
            Shot("voitures_1_la_sienne");
            Call(menu, "Open", Enum.Parse(typeof(CarMenu).GetNestedType("Page", Any), "Cars"));
            Shot("voitures_2_toutes");
            UnityEngine.Object.Destroy(layer.gameObject);
            foreach (GameObject one in shown) one.SetActive(true);
            world.Garage.ShowTo(new List<SaveData.CarState>());
            Set(world.Garage, "HasLicence", garage.hasLicence);
        });

        // ---------------------------------------------------------------- Le cours

        Try("cours", () =>
        {
            phone.Close();
            world.Earn(400000);
            Console.WriteLine("inscription : " + world.Enroll(StudyField.Finance));
            var sheet = Get<Sheet>(manager, "sheet");
            sheet.ShowStudies();
            Shot("cours_1_etudes");
            Tap("Se désinscrire");
            Shot("cours_1b_desinscrire");
            Tap("Rester inscrit");
            sheet.Close();
            Console.WriteLine("cours : " + world.Do(Activity.Find(Activity.Course)) + ", " + world.Player.State);
            Shot("cours_2_questions");
            var lesson = Get<LessonScreen>(home, "lesson");
            while (world.Quiz.IsOpen)
            {
                int right = LessonQuestion.RightChoice(world.Quiz.Shuffle);
                Call(lesson, "Choose", right);
                world.Quiz.Answer(world.Quiz.Step, right);
                Time.deltaTime = 5f;
                lesson.Tick(true);
            }
            Shot("cours_3_reussi");
            Console.WriteLine($"cours réussis : {world.LessonsDone}, {world.Player.State}");
        });

        // ---------------------------------------------------------------- Les échelons d'un métier

        Try("echelons", () =>
        {
            Action Page(string name) => (Action)Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod(name, Any));
            (Job Job, int Level, int Merits) was = (world.Job, world.JobLevel, world.Merits);
            Set(world, "Job", Job.Find("infirmier"));
            Set(world, "JobLevel", 2);
            Set(world, "Merits", 5);
            Set(phone, "posting", world.Job);
            Restart();
            Call(phone, "Go", Page("ShowOffers"));
            Call(phone, "Go", Page("ShowPosting"));
            Shot("echelons_1_poste");
            Call(phone, "Go", Page("ShowCareer"));
            Shot("echelons_2_parcours");
            Call(phone, "Back");
            Call(phone, "Go", Page("ShowDuties"));
            Shot("echelons_3_a_faire");
            Set(world, "Job", was.Job);
            Set(world, "JobLevel", was.Level);
            Set(world, "Merits", was.Merits);
            Restart();
        });

        // ---------------------------------------------------------------- MyBusiness

        Try("biz", () =>
        {
            Action Page(string name) => (Action)Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod(name, Any));
            void Open(string name, params string[] before)
            {
                Restart();
                Call(phone, "Go", Page("ShowBusinesses"));
                foreach (string page in before) Call(phone, "Go", Page(page));
                Call(phone, "Go", Page(name));
            }
            world.Wave.Deposit(0);
            world.Earn(950000);
            world.Wave.Deposit(900000);
            Restart();
            Shot("biz_01_telephone");
            Call(phone, "Go", Page("ShowBusinesses"));
            Shot("biz_02_accueil");
            Tap("Créer mon business");
            Shot("biz_03_genres");
            // L'informatique est plus bas : on fait défiler.
            var list = (RectTransform)typeof(PhoneScreen).GetField("sheet", Any).GetValue(phone);
            list.anchoredPosition += new Vector2(0f, 1310f);
            Shot("biz_03b_informatique");
            Tap("Jeux vidéo");
            Shot("biz_03c_jeux");
            Tap("Choisir ce business");
            Shot("biz_03d_batiment");
            Open("ShowKinds");
            Tap("Hôtel");
            Shot("biz_04_hotel");
            Tap("Choisir ce business");
            Shot("biz_05_batiment");
            Tap("Voir ce qu'il deviendra");
            Shot("biz_06_plus_tard");
            Tap("Choisir ce bâtiment");
            Shot("biz_07_terrain");
            Tap("Choisir ce terrain");
            Shot("biz_08_enseigne");
            var mine = new Company { Id = "e1", Name = "Glaces Aya", KindId = "glacier", CommuneId = "yopougon", Logo = 9, Paint = Premises.Encode(5, 5), Level = 2, ServedHere = 31, SoldHere = 96000, HelperCount = 2, Till = 212500, Stock = 400000, SoldToday = 18000 };
            mine.Team.Add(new CompanyMember { Id = "moi", Name = "Aya", Role = CompanyRole.Boss, Shares = 100 });
            mine.Team.Add(new CompanyMember { Id = "koffi", Name = "Koffi", Role = CompanyRole.Seller, Pay = 4000, Quota = 10, Served = 6, Missed = 1 });
            mine.Team.Add(new CompanyMember { Id = "awa", Name = "Awa", Role = CompanyRole.Seller, Pay = 3000, Quota = 8, Served = 9, IsPaid = true });
            Set(client, "MyCompany", mine);
            Open("ShowBusinesses");
            Call(phone, "Back");
            Shot("biz_09_mon_business");
            Open("ShowCompany");
            Shot("biz_10_gerer");
            Open("ShowGrowth");
            Shot("biz_11_objectifs");
            Open("ShowHelpers");
            Shot("biz_12_pnj");
            Open("ShowTeam");
            Shot("biz_13_equipe");
            (string Name, object Value)[] draft = { ("memberId", "yao"), ("memberName", "Yao"), ("memberRole", CompanyRole.Seller), ("memberQuota", mine.DefaultQuota), ("memberPay", mine.PayFor(mine.DefaultQuota)) };
            foreach ((string name, object value) in draft) Set(phone, name, value);
            Open("ShowJobTerms");
            Shot("biz_15_embaucher");
            Set(phone, "memberId", "koffi");
            Open("ShowMember");
            Shot("biz_16_employe");
            Set(client, "CompanyOffers", new List<CompanyOffer> { new CompanyOffer { Id = "o", Kind = CompanyOfferKind.Job, CompanyName = "Garba Koffi", KindId = "garba", FromName = "Koffi Yao", Role = CompanyRole.Seller, Amount = 3000, Quota = 10 } });
            Set(phone, "offerId", "o");
            Set(client, "MyCompany", new Company());
            Open("ShowCompanyOffer");
            Shot("biz_17_proposition");
            Set(client, "CompanyOffers", new List<CompanyOffer>());
            Set(client, "MyCompany", mine);
            Open("ShowTrades");
            Shot("biz_14_reprendre");
            Set(client, "MyCompany", new Company());
        });
        // ---------------------------------------------------------------- UriMairie

        Try("mairie", () =>
        {
            static long At(int month, int day, int hour) => new DateTimeOffset(2027, month, day, hour, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
            void Date(int month, int day, int hour) => Set(client, "clockOffset", Get<long>(client, "clockOffset") + At(month, day, hour) - client.Now);
            PlayerLook Face(byte sex, byte hair, byte top) => new PlayerLook { Sex = sex, Skin = 2, Hair = hair, Top = top, TopColor = top };
            Candidate Runner(string id, string name, byte sex, int votes, params string[] promises) => new Candidate { Id = id, Name = name, Look = Face(sex, (byte)(sex + 2), (byte)(sex + 1)), Promises = promises, Votes = votes };
            var results = new List<Candidate> { Runner("awa", "Awa Koné", 0, 14, "lampes", "arbres", "budget"), Runner("seri", "Séri Gbagbi", 1, 8, "fetes", "proprete", "ecoute") };
            TownView View(RacePhase phase, long ends, bool mayRun, string run, bool mayVote, string vote) => new TownView
            {
                CommuneId = "yopougon", MayorId = "awa", MayorName = "Awa Koné", MayorLook = Face(0, 2, 1), Phase = phase, PhaseEnds = ends, TermEnds = At(2, 1, 0), Tax = 5, Budget = 2450000,
                WorksEnd = new[] { ends + 86400000L, 0L, 0L, ends + 3 * 86400000L }, MayRun = mayRun, RunAnswer = run, MayVote = mayVote, VoteAnswer = vote,
                Festivals = new List<Festival> { new Festival { Id = "f1", KindId = "quartier", Title = "Fête de quartier", CommuneId = "yopougon", StartsAt = ends + 3600000L * 18, EndsAt = ends + 3600000L * 19 }, new Festival { Id = "f2", KindId = "concert", Title = "Soirée coupé-décalé", CommuneId = "yopougon", StartsAt = ends + 3600000L * 44, EndsAt = ends + 3600000L * 45 } }
            };
            void Show(TownView view, string name, params TownNote[] notes)
            {
                Set(client, "TownHall", view);
                Set(client, "TownNotes", new List<TownNote>(notes));
                Set(client, "TownHallVersion", client.TownHallVersion + 1);
                phone.Close();
                phone.Toggle();
                Call(phone, "OpenTownHall");
                Shot(name);
            }
            var open = new TownNote { Kind = TownNoteKind.Entries, CommuneId = "yopougon", At = At(1, 23, 0), Text = "Mairie de Yopougon. Les candidatures sont ouvertes, jusqu'au 27 janvier." };
            var voting = new TownNote { Kind = TownNoteKind.Vote, CommuneId = "yopougon", At = At(1, 31, 0), Text = "Mairie de Yopougon. On vote aujourd'hui, à l'accueil de la mairie, jusqu'à minuit." };
            var elected = new TownNote { Kind = TownNoteKind.Mayor, CommuneId = "yopougon", At = At(1, 1, 0), Text = "Mairie de Yopougon. Voici votre nouveau maire : Awa Koné." };
            Date(1, 23, 10);
            Set(client, "TownNotes", new List<TownNote> { open });
            Set(client, "TownHallVersion", client.TownHallVersion + 1);
            Restart();
            Shot("mairie_1_telephone");
            TownView view = View(RacePhase.Entries, At(1, 28, 0), false, "Encore 3 jours à habiter ici", true, "Oui, le 31 janvier");
            view.Candidates.Add(Runner("koffi", "Koffi Brou", 1, -1, "proprete", "marche", "fetes"));
            view.Candidates.Add(Runner("mariam", "Mariam Diabaté", 0, -1, "lampes", "taxe_basse", "budget"));
            view.Results = results;
            Show(view, "mairie_2_candidatures", open);
            Date(1, 31, 9);
            view = View(RacePhase.Voting, At(2, 1, 0), false, "Trop tard ce mois-ci. Prochain dépôt le 20 février", true, "Oui, aujourd'hui, à l'accueil de la mairie");
            view.Candidates.Add(Runner("koffi", "Koffi Brou", 1, -1, "proprete", "marche", "fetes"));
            view.Candidates.Add(Runner("mariam", "Mariam Diabaté", 0, -1, "lampes", "taxe_basse", "budget"));
            Show(view, "mairie_3_vote", open, voting);
            Date(1, 2, 12);
            view = View(RacePhase.Closed, At(1, 23, 0), false, "Il te manque 1 800 000 F de caution sur La Vague", true, "Oui, le 31 janvier");
            view.WorksEnd = new long[4];
            view.Festivals.Clear();
            view.MayorId = "";
            view.MayorName = "Adjoua Gnamien-Bosson";
            Show(view, "mairie_4_aujourdhui");
            view = View(RacePhase.Closed, At(1, 23, 0), true, "Oui, dès le 23 janvier", true, "Oui, le 31 janvier");
            view.Results = results;
            view.WorksEnd = new[] { At(1, 6, 15), 0L, 0L, At(1, 8, 15) };
            Show(view, "mairie_5_resultats", elected);
            Call(Get<object>(phone, "townHall"), "Close");
            // La Brique : pas d'application, des SMS.
            world.Earn(50000);
            world.Phone.BuyHandset(Handset.Find("brique"));
            Date(1, 31, 9);
            Set(client, "TownNotes", new List<TownNote> { new TownNote { Kind = open.Kind, At = open.At, Text = open.Text, IsRead = true }, voting });
            Set(client, "TownHallVersion", client.TownHallVersion + 1);
            Restart();
            Shot("mairie_6_brique");
            Call(phone, "Go", Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowTalks", Any)));
            Shot("mairie_7_brique_messages");
            Call(phone, "Go", Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowTownNotes", Any)));
            Shot("mairie_8_brique_sms");
        });
        // ---------------------------------------------------------------- Messages

        Try("messages", () =>
        {
            phone.Close();
            world.Phone.BuyHandset(Handset.Find("occasion"));
            Set(client, "Friends", new List<Friend> { new Friend { Id = "maria", Name = "Maria José", State = FriendState.Online, OperatorId = "mandarine", Number = "0700000000" } });
            client.OpenTalk("maria");
            Set(phone, "chosenId", "maria");
            var talk = Get<List<PrivateMessage>>(client, "talk");
            void Write(string text, bool isMine, int amount = 0) => talk.Add(new PrivateMessage { Text = text, IsMine = isMine, Amount = amount });
            Write("Coucou", true);
            Call(phone, "Open", (Action)Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowTalk", Any)));
            Shot("messages_0_coucou");
            talk.Clear();
            Write("Coucou", true);
            Write("MMMMMM", false);
            Write("Ok", true);
            Write("On se retrouve au maquis de Yopougon ce soir à 20 h ?", false);
            Write("COMMENT TU VAS MON AMI", true);
            Write("Mouaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaah", false);
            Write("Tu peux m'envoyer ma part du repas ?", false, 2500);
            Call(phone, "Draw");
            Shot("messages_1_longs");
            phone.Close();
        });
        // ---------------------------------------------------------------- Factures

        Try("bills", () =>
        {
            phone.Close();
            world.Phone.BuyHandset(Handset.Find("occasion"));
            SaveData rented = world.Save();
            int month = (world.Clock.Day - 1) / GameClock.DaysPerMonth;
            (int rent, int debt) = (rented.rent, rented.debt);
            rented.rent = 45000;
            void Write(int when, BillState state) => rented.bills.AddRange(new[] { (BillKind.Power, 24000), (BillKind.Water, 5000), (BillKind.Rent, 45000) }.Select(one => new HomeBill { kind = one.Item1, amount = one.Item2, month = when, state = state }));
            rented.bills = new List<HomeBill>();
            Write(month - 1, BillState.Paid);
            Write(month, BillState.Open);
            rented.bills[4].state = BillState.Paid;
            world.ShowLife(rented);
            Call(phone, "Open", (Action)Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowHome", Any)));
            Shot("bills_0_telephone");
            Call(phone, "Go", (Action)Delegate.CreateDelegate(typeof(Action), phone, typeof(PhoneScreen).GetMethod("ShowBills", Any)));
            Shot("bills_1_arrivees");
            rented.bills = new List<HomeBill>();
            Write(month - 2, BillState.Paid);
            Write(month - 1, BillState.Late);
            rented.bills[5].state = BillState.Paid;
            rented.bills[3].interest = 960;
            rented.bills[4].interest = 200;
            rented.debt = 30160;
            world.ShowLife(rented);
            Call(phone, "Draw");
            Shot("bills_2_retard");
            rented.bills = new List<HomeBill>();
            rented.debt = 0;
            world.ShowLife(rented);
            Call(phone, "Draw");
            Shot("bills_3_prevues");
            (rented.rent, rented.debt) = (rent, debt);
            world.ShowLife(rented);
            phone.Close();
        });

        // ---------------------------------------------------------------- Écrivain, peintre et UriStar

        Try("art", () =>
        {
            phone.Close();
            double clock = world.Clock.TotalMinutes;
            SaveData life = world.Save();
            life.arts = new ArtsState { lastId = 5, fame = 31f, image = 22f, best = 31f };
            life.arts.works.Add(new Work { id = 1, art = Art.Book, style = 1, size = 1, title = "Le rond-point", about = "Un chauffeur d'Adjamé transporte un client qui n'existe pas.", stage = WorkStage.Done, quality = 0.5f, isReread = true, outlet = "cahiers", outAt = clock - 30000, sold = 412, price = 3500, earned = 173040, isKnown = true, reception = Reception.Good, day = 10 });
            life.arts.works.Add(new Work { id = 2, art = Art.Book, style = 6, size = 1, title = "Une cour à Yopougon", about = "Sept familles, un seul robinet, et un secret que tout le monde connaît.", stage = WorkStage.Out, quality = 0.66f, isReread = true, outlet = "ebrie", outAt = clock - 8000, sold = 1284, price = 3500, earned = 449400, isKnown = true, reception = Reception.Hit, day = 6, word = "Nous avons aimé votre texte. Il part à l'imprimerie." });
            life.arts.works.Add(new Work { id = 3, art = Art.Book, style = 3, size = 0, title = "Le lièvre et le maire", about = "Un conte pour les petits et les grands.", stage = WorkStage.Printed, quality = 0.45f, word = "Belle plume, mais ce n'est pas pour nous.", outlet = "fromager", refusedBy = new List<string> { "fromager" } });
            life.arts.works.Add(new Work { id = 4, art = Art.Book, style = 2, size = 1, title = "Deux bancs à Bassam", about = "Ils se croisent tous les dimanches sans jamais se parler.", stage = WorkStage.Making, done = 74f });
            life.arts.works.Add(new Work { id = 5, art = Art.Painting, style = 2, size = 1, title = "Soir de lagune", about = "La dernière pirogue rentre.", stage = WorkStage.Ready, quality = 0.5f });
            life.arts.notes.Add(new FameNote { at = clock - 9000, text = "« Le taxi de minuit », un bon accueil", change = 3.2f });
            life.arts.notes.Add(new FameNote { at = clock - 800, text = "« Une cour à Yopougon », un succès", change = 11f });
            world.ShowArts(life);
            var screens = Get<RectTransform>(manager, "screens");
            var shown = new List<GameObject>();
            foreach (Transform child in screens) if (child.gameObject.activeSelf) { shown.Add(child.gameObject); child.gameObject.SetActive(false); }
            RectTransform layer = Ui.Fill(screens, "Essai");
            var art = new ArtScreen(layer, client);
            Call(art, "Show", Art.Book);
            Shot("art_1_livres");
            Set(art, "chosen", 2);
            Call(art, "Draw");
            Shot("art_2_ventes");
            Call(art, "Go", Enum.ToObject(typeof(ArtScreen).GetNestedType("Page", Any), 1));
            Shot("art_3_nouveau");
            art.OpenMailbox();
            Shot("art_4_boite");
            Set(art, "chosen", 3);
            Call(art, "Go", Enum.ToObject(typeof(ArtScreen).GetNestedType("Page", Any), 2));
            Shot("art_5_editeurs");
            UnityEngine.Object.Destroy(layer.gameObject);
            foreach (GameObject one in shown) one.SetActive(true);

            var view = new StarsView { News = new List<StarWork>(StarCast.Since(clock, 72)), Soon = new List<StarWork>(StarCast.Soon(clock, 30)), Ranking = new List<StarRow>(StarCast.Rows(clock)), MyRank = 11 };
            view.News.Sort((a, b) => b.At.CompareTo(a.At));
            view.News.Insert(1, new StarWork { StarId = client.PlayerId, StarName = client.PlayerName, Kind = "Livre", Style = "Vie de quartier", Title = "Une cour à Yopougon", Count = "1284 exemplaires", At = clock - 8000, Reception = Reception.Hit });
            view.Soon.Sort((a, b) => a.At.CompareTo(b.At));
            view.Ranking.Add(new StarRow { Id = client.PlayerId, Name = client.PlayerName, Trade = "Écriture", Look = client.Look, Fame = 31f, Image = 22f, IsPlayer = true });
            view.Ranking.Sort((a, b) => b.Fame.CompareTo(a.Fame));
            Set(client, "Stars", view);
            Set(client, "Star", StarCast.CardOf(view.Ranking[0].Id, clock));
            Set(client, "StarsVersion", client.StarsVersion + 1);
            phone.Toggle();
            Shot("art_6_telephone");
            Call(phone, "OpenStars");
            var stars = Get<StarScreen>(phone, "starApp");
            Shot("art_7_une");
            Set(stars, "tab", 1);
            stars.Tick();
            Shot("art_8_classement");
            Set(stars, "tab", 2);
            stars.Tick();
            Shot("art_9_bientot");
            stars.Close();
        });
        // ---------------------------------------------------------------- Musique, cinéma, humour : les écrans de la scène

        Try("scene", () =>
        {
            phone.Close();
            double clock = world.Clock.TotalMinutes;
            SaveData life = world.Save();
            life.arts = new ArtsState { lastId = 6, fame = 31f, image = 22f, best = 31f, trade = "Musique" };
            life.arts.works.Add(new Work { id = 1, art = Art.Song, style = 0, size = 0, title = "Babi ne dort pas", about = "Deux heures du matin, et la ville chante encore.", stage = WorkStage.Out, quality = 0.66f, isReread = true, outlet = "lagune", outAt = clock - 8000, sold = 46300, paidFor = 46300, earned = 61000, isKnown = true, reception = Reception.Good, target = 60000, groove = Groove.Of(0), beat = "Maquis 23 h" });
            life.arts.works.Add(new Work { id = 2, art = Art.Beat, style = 3, size = 0, title = "Maquis 23 h", stage = WorkStage.Ready, quality = 0.58f, isReread = true, groove = Groove.Of(3) });
            life.arts.works.Add(new Work { id = 3, art = Art.Film, style = 1, size = 0, title = "Le dernier gbaka", about = "Un apprenti trouve un sac sous la banquette.", stage = WorkStage.Ready, quality = 0.52f });
            life.arts.works.Add(new Work { id = 4, art = Art.Skit, style = 1, size = 0, title = "Ma tante et le wifi", stage = WorkStage.Ready, quality = 0.5f, isReread = true, plays = 1 });
            world.ShowArts(life);
            var screens = Get<RectTransform>(manager, "screens");
            var shown = new List<GameObject>();
            foreach (Transform child in screens) if (child.gameObject.activeSelf) { shown.Add(child.gameObject); child.gameObject.SetActive(false); }
            RectTransform layer = Ui.Fill(screens, "Essai");
            var art = new ArtScreen(layer, client);
            object fresh = Enum.ToObject(typeof(ArtScreen).GetNestedType("Page", Any), 1);
            Call(art, "Show", Art.Song);
            Shot("scene_1_chansons");
            Call(art, "Go", fresh);
            Shot("scene_2_nouvelle_chanson");
            Call(art, "Show", Art.Beat);
            Set(art, "groove", Groove.Of(0));
            Call(art, "Go", fresh);
            Shot("scene_3_instru");
            Call(art, "Show", Art.Film);
            Shot("scene_4_film");
            UnityEngine.Object.Destroy(layer.gameObject);

            layer = Ui.Fill(screens, "Essai");
            var show = new ShowHud(layer, client);
            ShowKind maquis = ShowKind.Find("maquis");
            var run = new ShowRun(maquis, new System.Random(3));
            run.Play(0);
            Set(client, "Show", new ShowState { KindId = "maquis", Title = "Babi ne dort pas", Text = run.Text, Answers = new[] { run.AnswerAt(0), run.AnswerAt(1), run.AnswerAt(2) }, Step = 1, Count = ShowRun.Moments, Seconds = ShowRun.Seconds, Mood = 72, Last = 2 });
            Set(client, "ShowVersion", client.ShowVersion + 1);
            show.Tick();
            Shot("scene_5_concert");
            Set(client, "Show", new ShowState { KindId = "maquis", Title = "Babi ne dort pas", Result = "Un triomphe devant 74 personnes : 37 000 F pour toi.", Step = 5, Count = 5, Mood = 90, Last = 2 });
            Set(client, "ShowVersion", client.ShowVersion + 1);
            show.Tick();
            Shot("scene_6_resultat");
            Set(client, "Show", null);
            UnityEngine.Object.Destroy(layer.gameObject);
            foreach (GameObject one in shown) one.SetActive(true);

            var view = client.Stars;
            view.Live.Add(new LiveShow { StarId = "x", StarName = "Koffi", Show = "Concert au maquis", Title = "Zouglou du lundi" });
            view.Live.Add(new LiveShow { StarId = "z", StarName = "Binta", Show = "Tourner mon film", Title = "La cour commune", CanJoin = true });
            view.Beats.Add(new BeatOffer { MakerId = "y", MakerName = "DJ Lago", Id = 4, Title = "Pont numéro trois", Style = "Afro", Words = "très bon", Price = 25000, Groove = Groove.Of(3), Tempo = 3 });
            view.Films.Add(new StarWork { StarId = "z", StarName = "Binta", Kind = "Film", Style = "Comédie", Title = "Mariage à Bingerville", At = clock - 900 });
            Set(client, "StarsVersion", client.StarsVersion + 1);
            phone.Toggle();
            Call(phone, "OpenStars");
            var stars = Get<StarScreen>(phone, "starApp");
            Set(stars, "tab", 3);
            stars.Tick();
            Shot("scene_7_uristar");
            stars.Close();
            phone.Close();
        });

        // ---------------------------------------------------------------- La file d'attente et le repas

        Try("repas", () =>
        {
            phone.Close();
            Get<LessonScreen>(home, "lesson").Close();
            Furniture Of(string kind) => world.Furniture.FirstOrDefault(one => one.Definition.Kind == kind) ?? throw new Exception($"{kind} absent : {string.Join(", ", world.Furniture.Select(one => one.Definition.Id))}");
            void Wait(Func<bool> isDone)
            {
                for (int i = 0; i < 800 && !isDone(); i++) world.Tick(0.25f);
            }
            world.Earn(200000);
            for (int i = 0; i < 400 && !world.Furniture.Any(one => Meals.RankOf(one.Definition) >= 0); i++) world.TryBuy(FurnitureCatalog.Get("table"), new Cell(i % 20, i / 20), 0);
            world.Player.CancelAll();
            world.Player.Command(SimOrder.Use(Of("shower")));
            Wait(() => world.Player.State == SimState.Using);
            world.Player.Command(SimOrder.Use(Of("toilet")));
            world.Player.Command(SimOrder.Use(world.Furniture.First(one => Meals.RankOf(one.Definition) >= 0), false, 2));
            Shot("repas_1_file");
            world.Player.Command(SimOrder.Use(world.Furniture.First(one => one.Definition.Need == NeedType.Energy)));
            world.Player.Command(SimOrder.Do(Activity.Find("garba")));
            Shot("repas_2_file_longue");
            world.Player.CancelAll();
            world.AddProvisions(4);
            Wait(() => world.Player.State == SimState.Idle);
            Console.WriteLine("cuisine : " + world.Pastimes.StartCooking(Recipe.Find("omelette")));
            world.Pastimes.FinishCooking(90);
            Wait(() => world.Player.State == SimState.Idle);
            Shot("repas_3_plat_en_main");
            Furniture table = world.Furniture.First(one => Meals.RankOf(one.Definition) >= 0);
            home.Open(table, new Vector2(900f, 500f));
            Shot("repas_4_menu_table");
            Call(home, "CloseAll");
        });
        // ---------------------------------------------------------------- La question de l'agent La Vague

        Try("agent", () =>
        {
            phone.Close();
            var screens = Get<RectTransform>(manager, "screens");
            var shown = new List<GameObject>();
            foreach (Transform child in screens) if (child.gameObject.activeSelf) { shown.Add(child.gameObject); child.gameObject.SetActive(false); }
            RectTransform layer = Ui.Fill(screens, "Essai");
            var menu = new KioskMenu(layer, client);
            Kiosk agent = null;
            foreach (Kiosk kiosk in Kiosk.Of(StreetMap.Of("yopougon")))
                if (kiosk.IsWaveAgent && !kiosk.IsAtm) agent = agent ?? kiosk;
            Set(menu, "open", agent);
            Get<RectTransform>(menu, "panel").gameObject.SetActive(true);
            SaveData life = world.Save();
            life.money = 900000;
            life.dirtyMoney = 0;
            world.ShowLife(life);
            Call(menu, "Draw");
            Shot("agent_1_depot");
            life.dirtyMoney = 650000;
            world.ShowLife(life);
            Call(menu, "Draw");
            Shot("agent_1b_illegal");
            life.wave.askedAmount = 700000;
            life.wave.blockedUntil = life.totalMinutes + 2880;
            world.ShowPhone(life);
            Call(menu, "Draw");
            Shot("agent_2_question");
            UnityEngine.Object.Destroy(layer.gameObject);
            foreach (GameObject one in shown) one.SetActive(true);
        });
        // ---------------------------------------------------------------- Au volant, puis à pied

        Try("conduite", () =>
        {
            phone.Close();
            var screens = Get<RectTransform>(manager, "screens");
            var shown = new List<GameObject>();
            foreach (Transform child in screens) if (child.gameObject.activeSelf) { shown.Add(child.gameObject); child.gameObject.SetActive(false); }
            RectTransform layer = Ui.Fill(screens, "Essai");
            var hud = new DriveHud(layer, client, new AreaMenu(layer, client), new DutyGoal(client));
            Get<GameObject>(hud, "driver").SetActive(true);
            Get<GameObject>(hud, "door").SetActive(false);
            Get<Text>(hud, "speed").text = "46";
            Shot("conduite_1_volant");
            Get<GameObject>(hud, "driver").SetActive(false);
            Joystick.Add(layer);
            Shot("conduite_2_joystick");
            UnityEngine.Object.Destroy(layer.gameObject);
            foreach (GameObject one in shown) one.SetActive(true);
        });
        Try("batiments", () => Buildings(folder));
    }
}
