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
            Call(account, "AskCode");
            Shot("compte_2_google");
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
    }
}
