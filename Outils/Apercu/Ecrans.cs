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
                hud.Tick(true, null, 1f);
                Shot($"travail_{step + 1}_mission");
            }
            Set(client, "MyShift", new ShiftState { IsOn = true, WearsUniform = true, Mission = mission, Done = 3, Task = mission.Steps[3].Task, IsAsked = true });
            hud.Tick(true, null, 1f);
            Shot("travail_3_question");
            Set(client, "MyShift", new ShiftState());
            Set(client, "StreetCommuneId", "");
            UnityEngine.Object.Destroy(layer.gameObject);
            foreach (GameObject one in shown) one.SetActive(true);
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
            mine.Team.Add(new CompanyMember { Id = "koffi", Name = "Koffi", Role = CompanyRole.Seller, Pay = 8000, Worked = 22, Served = 14, Missed = 1 });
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
            Open("ShowTrades");
            Shot("biz_14_reprendre");
            Set(client, "MyCompany", new Company());
        });
        Try("batiments", () => Buildings(folder));
    }
}
