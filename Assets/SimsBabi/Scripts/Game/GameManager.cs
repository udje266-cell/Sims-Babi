using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>
    /// Point d'entrée : création du personnage, choix du logement, puis la maison et la rue partagée.
    /// Le téléphone montre et demande ; c'est le serveur qui décide.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        const string TokenKey = "compte", TownKey = "ville";

        /// <summary>Temps minimum entre deux changements de ville : si deux serveurs se renvoyaient le joueur, le téléphone ne s'emballerait pas.</summary>
        const float MoveSeconds = 10f;
        const float TableHeight = 0.7f;

        [SerializeField] Material baseMaterial;
        [SerializeField] Camera gameCamera;
        [SerializeField] Light sun;
        [Tooltip("Adresse du serveur. Sur téléphone, mettre l'adresse locale de l'ordinateur, par exemple ws://192.168.1.20:8080/jeu")]
        /// <summary>Lue dans Resources/serveur.txt ; dans un navigateur, c'est celle de la page.</summary>
        string serverAddress;

        readonly Gestures gestures = new Gestures();
        GuideLine guide;
        HeadBars heads;
        ChoiceMenu visitChoices;
        readonly Dictionary<string, AvatarView> avatars = new Dictionary<string, AvatarView>();
        readonly Dictionary<string, CarView> cars = new Dictionary<string, CarView>();
        RoadDust dust;
        /// <summary>La voiture où le joueur est assis, ou null.</summary>
        CarView seated;
        readonly List<string> gone = new List<string>();
        Shapes shapes;
        CameraRig cameraRig;
        RectTransform screens, handheld, messages;
        /// <summary>La commune où l'on est, et la voisine que l'on voit au bout de la route, ou null.</summary>
        StreetStage stage, beside;
        readonly SideSteps steps = new SideSteps();
        StreetHud streetHud;
        HomeScene home, visit, tour;
        GameObject tourBar;
        World visited;
        HomeHud homeHud;
        FloorPicker floors;
        Texture face;
        int shownLook;
        Sheet sheet;
        PhoneScreen phone;
        HospitalScreen hospital;
        BirthScreen birth;
        MapScreen map;
        CreationScreen creation;
        Overlay overlay;
        LifeEvent shownEvent;
        /// <summary>La vue du menu principal.</summary>
        const string MenuStreet = "plateau";
        const float MenuHour = 17.4f, MenuSeconds = 90f, MenuYaw = 56f, MenuSwing = 38f, MenuPitch = 6f, MenuDistance = 14f;
        MainMenu menu;
        Sounds sounds;
        float menuSince;
        OnlineClient client;
        VoiceLine voice;
        ClipPlayer preview;
        byte previewSex, previewHeight = 170;
        bool isFaceShown;
        GameObject previewStage;
        bool isInStreet;
        float nextMove;

        public OnlineClient Client => client;

        void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            serverAddress = WebWire.Address;
            // Le navigateur rythme lui-même les images ; lui imposer un nombre les rend irrégulières.
            Application.targetFrameRate = -1;
#else
            serverAddress = Resources.Load<TextAsset>("serveur").text.Trim();
            Application.targetFrameRate = 60;
#endif
            Application.runInBackground = true;
            // Un ordinateur peut tout montrer ; PremiumLight allège de lui-même s'il peine.
            int best = Array.IndexOf(QualitySettings.names, "PC");
            if (Desk.IsOn && best >= 0) QualitySettings.SetQualityLevel(best, true);
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;

            // Dans cet ordre : une enseigne ouvre là où son bâtiment est posé.
            AreaFile.Load(Resources.Load<TextAsset>("quartiers").text);
            StoreLooks.Load(Resources.Load<TextAsset>("grandes_surfaces").text);
            Shop.Load(Resources.Load<TextAsset>("commerces").text);
            shapes = new Shapes(baseMaterial);
            gameCamera.fieldOfView = 42f;
            cameraRig = gameCamera.gameObject.AddComponent<CameraRig>();
            var canvas = new GameObject("Interface");
            canvas.transform.SetParent(transform, false);
            RectTransform ui = Ui.CreateRoot(canvas);
            screens = Ui.Fill(ui, "Écrans");
            handheld = Ui.Fill(ui, "Téléphone");
            messages = Ui.Fill(ui, "Par-dessus");
            // Le style Clair partout : la maison, la création, la boutique et les messages compris.
            screens.gameObject.AddComponent<Daylight>();
            messages.gameObject.AddComponent<Daylight>();
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            sounds = CreateChild<Sounds>("Sons");
            ShowMenu();
        }

        T CreateChild<T>(string childName) where T : Component
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }

        void ShowStreet(string communeId)
        {
            if (stage != null)
            {
                if (stage.CommuneId == communeId)
                {
                    stage.Join(client);
                    return;
                }
                if (beside != null && beside.CommuneId == communeId)
                {
                    PassInto(communeId);
                    return;
                }
                DropBeside();
                Drop(stage);
            }
            PremiumLight.Turn = 0f;
            stage = CreateChild<StreetStage>("Commune");
            stage.Initialize(communeId, shapes, client);
            stage.Build(!Desk.IsWeb, DrawMilliseconds);
            Settle(communeId);
        }

        /// <summary>
        /// Temps donné par image à la rue où l'on arrive, dans un navigateur : sa mémoire ne se vide qu'entre deux images.
        /// Tout dessiner d'un coup y garderait tous les brouillons, et un téléphone s'arrêterait.
        /// </summary>
        const double DrawMilliseconds = 24;

        /// <summary>Ce qui suit le joueur d'une commune à l'autre.</summary>
        void Settle(string communeId)
        {
            shapes.IsLight = PremiumLight.Covers(communeId);
            shapes.IsChic = PremiumLight.IsChic(communeId);
            if (guide == null) guide = CreateChild<GuideLine>("Trajet au sol");
            guide.Tick(null, default, false);
            if (dust == null) dust = CreateChild<RoadDust>("Poussière");
            else dust.Clean();
            steps.Initialize(StreetMap.Of(communeId));
        }

        void ShowStages(bool isShown)
        {
            if (stage != null) stage.gameObject.SetActive(isShown);
            if (beside != null) beside.gameObject.SetActive(isShown && beside.IsReady);
            cameraRig.Room = isShown ? RoomFor : (Func<Vector3, Vector3, float>)null;
        }

        static void Drop(StreetStage old)
        {
            if (old == null) return;
            old.gameObject.SetActive(false);
            MeshBuilder.Clear(old.gameObject);
        }

        void DropBeside()
        {
            Drop(beside);
            beside = null;
            if (stage != null) stage.Street.OpenSide(null);
        }

        /// <summary>
        /// La commune voisine, déjà dessinée au bout de la route, devient celle où l'on est. Rien ne bouge à l'écran :
        /// c'est le monde entier qui tourne et glisse, le joueur, la caméra et le soleil avec lui.
        /// </summary>
        void PassInto(string communeId)
        {
            // Le joueur arrive dans le même envoi que sa rue, ou juste après.
            if (client.Me == null) return;
            StreetStage before = stage;
            Passage passage = beside.Passage;
            bool isWalkedInto = isInStreet && IsNearEntry(passage);
            beside.Build(true);
            stage = beside;
            beside = null;
            stage.Enter();
            Settle(communeId);
            if (!isWalkedInto)
            {
                Drop(before);
                PremiumLight.Turn = 0f;
                return;
            }
            Quaternion turn = Quaternion.Inverse(StreetStage.TurnOf(passage));
            Vector3 shift = -(turn * StreetStage.PlaceOf(passage));
            cameraRig.Rebase(turn, shift, passage.Turn);
            PremiumLight.Turn += passage.Turn;
            foreach (AvatarView avatar in avatars.Values) Rebase(avatar.transform, turn, shift);
            foreach (CarView car in cars.Values)
            {
                Rebase(car.transform, turn, shift);
                car.Turn(passage.Turn);
            }
            beside = before;
            Passage back = new Passage { From = communeId, Out = passage.In, In = passage.Out };
            beside.PlaceBeside(back);
            stage.Street.OpenSide(back.Out.Side);
        }

        static void Rebase(Transform item, Quaternion turn, Vector3 shift)
        {
            item.localPosition = turn * item.localPosition + shift;
            item.localRotation = turn * item.localRotation;
        }

        /// <summary>Vrai si le serveur nous a posés là où la route entre, et non ailleurs dans la commune.</summary>
        bool IsNearEntry(Passage passage)
        {
            const float reach = 14f;
            RemotePlayer me = client?.Me;
            if (me == null) return false;
            me.Walk.At(client.Now, out MapPoint place, out _);
            if (me.IsInCar && client.Cars.TryGetValue(me.CarId, out RemoteCar car)) place = car.At(client.Now).Place;
            return StreetMap.Distance(place, passage.In.Place) < reach;
        }

        /// <summary>Prépare la commune où mène la route la plus proche, et range celle dont on s'éloigne.</summary>
        void SyncBeside()
        {
            // Deux communes à la fois, c'est trop pour ce navigateur : on passe de l'une à l'autre par un court chargement.
            if (Desk.IsSpare) return;
            // On prépare de loin, on ne change d'avis que pour une sortie nettement plus proche.
            const float better = 12f, aheadSeconds = 2f;
            var here = new MapPoint(cameraRig.Target.x, cameraRig.Target.z);
            bool isRolling = client.MyCar != null;
            // En voiture, on vise là où l'on sera dans deux secondes : la rue suivante est prête avant d'y être.
            float near = isRolling ? 60f : 46f, far = near + 29f;
            if (isRolling)
            {
                CarState state = client.MyCar.At(client.Now);
                MapPoint way = CarState.Direction(state.Heading);
                here = new MapPoint(state.X + way.X * state.Speed * aheadSeconds, state.Y + way.Y * state.Speed * aheadSeconds);
            }
            RoadExit best = null;
            float nearest = near;
            Roads roads = PremiumLight.Covers(stage.CommuneId) ? Roads.Of(stage.CommuneId) : null;
            if (roads != null)
                foreach (RoadExit exit in roads.Exits)
                {
                    float distance = StreetMap.Distance(exit.Place, here);
                    if (distance >= nearest || roads.PassageOf(exit) == null) continue;
                    nearest = distance;
                    best = exit;
                }
            if (beside != null)
            {
                float distance = roads == null ? far : StreetMap.Distance(beside.Passage.Out.Place, here);
                if (distance >= far || best != null && best != beside.Passage.Out && nearest < distance - better) DropBeside();
            }
            if (beside == null && best != null)
            {
                beside = CreateChild<StreetStage>("Commune voisine");
                beside.Initialize(best.To, shapes, client);
                beside.PlaceBeside(roads.PassageOf(best));
            }
            if (beside == null || beside.IsReady) return;
            beside.Build(false);
            if (beside.IsReady) stage.Street.OpenSide(beside.Passage.Out.Side);
        }

        /// <summary>Jusqu'où la caméra peut reculer, dans la commune et dans celle d'à côté.</summary>
        float RoomFor(Vector3 head, Vector3 camera)
        {
            if (stage == null) return (camera - head).magnitude;
            float free = stage.Street.FreeLength(head, camera);
            if (beside == null || !beside.IsReady) return free;
            Transform other = beside.transform;
            return Mathf.Min(free, beside.Street.FreeLength(other.InverseTransformPoint(head), other.InverseTransformPoint(camera)));
        }

        // ---------------------------------------------------------------- Écrans

        /// <summary>Le menu principal, devant le Plateau en fin de journée : les passants y marchent comme en vrai.</summary>
        /// <param name="canContinue">Faux quand le serveur vient de refuser le compte de ce téléphone : son secret reste gardé, au cas où.</param>
        void ShowMenu(bool canContinue = true)
        {
            ShowStreet(MenuStreet);
            ShowStages(true);
            PremiumLight.Use(true);
            PremiumLight.Set(sun, gameCamera, MenuHour);
            menuSince = Time.time;
            string token = canContinue ? PlayerPrefs.GetString(TokenKey, "") : "";
            menu = new MainMenu(screens, token.Length > 0, () =>
            {
                EndMenu();
                if (token.Length > 0) Connect(token, "", new PlayerLook());
                else ShowCreation();
            }, () => new AccountScreen(screens, serverAddress, "", false, Recovered, null, token.Length > 0));
            // Le jeu se rouvre en revenant de chez Google.
            if (!isResumed) AccountScreen.Resume(screens, serverAddress, token, Recovered, () =>
            {
                EndMenu();
                Connect(token, "", new PlayerLook());
            });
            isResumed = true;

            void Recovered(string found)
            {
                EndMenu();
                // L'ancien personnage d'ici vivait peut-être dans l'autre ville, qui ne connaît pas celui-ci ; la principale sait où il habite.
                SaveTown(Town.Main);
                SaveToken(found);
                Connect(found, "", new PlayerLook());
            }
        }

        /// <summary>On ne regarde qu'une fois, au premier menu, si l'on revient de chez Google.</summary>
        bool isResumed;

        void EndMenu()
        {
            menu.Dispose();
            menu = null;
        }

        void TickMenu()
        {
            StreetMap plan = StreetMap.Of(MenuStreet);
            var middle = new Vector3(plan.Spawn.X, 0f, plan.Spawn.Y);
            // Un lent aller-retour sur le carrefour.
            float turn = -Mathf.Cos((Time.time - menuSince) / MenuSeconds * 2f * Mathf.PI) * MenuSwing;
            cameraRig.LookAt(middle, MenuYaw + turn, MenuPitch, MenuDistance);
            if (stage.Lights != null) stage.Lights.Tick(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            steps.Clean();
            Footing.Current = stage.Street.Footing;
            if (stage.Crowd != null) stage.Crowd.Tick(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), MenuHour, null, middle, steps);
        }

        void ShowCreation()
        {
            // Un compte neuf ou retrouvé : on commence par la ville principale, le serveur dira s'il habite l'autre.
            SaveTown(Town.Main);
            ShowStreet("yopougon");
            MapPoint spawn = StreetMap.Of("yopougon").Spawn;
            var place = new Vector3(spawn.X, 0f, spawn.Y);
            previewStage = new GameObject("Personnage");
            previewStage.transform.SetParent(transform, false);
            previewStage.transform.localPosition = place;
            previewStage.transform.localRotation = Quaternion.Euler(0f, 195f, 0f);
            ShowFace(false);
            PremiumLight.Use(true);
            PremiumLight.Set(sun, gameCamera, 10f);
            previewZoom = 1f;
            creation = new CreationScreen(screens, ShowLook, ShowFace, TurnPreview, (playerName, look, persona, traits) =>
            {
                EndCreation();
                Connect("", playerName, look, persona.Id);
                client.Do(ActionKind.ChooseTraits, traits);
            }, () => new AccountScreen(screens, serverAddress, "", false, token =>
            {
                creation.Dispose();
                EndCreation();
                SaveToken(token);
                Connect(token, "", new PlayerLook());
            }));
        }

        void EndCreation()
        {
            preview.Dispose();
            preview = null;
            Destroy(previewStage);
        }

        void ShowLook(PlayerLook look)
        {
            if (previewHeight != look.Height)
            {
                previewHeight = look.Height;
                if (isFaceShown) ShowFace(true);
            }
            // Le même squelette est rhabillé tant que le sexe ne change pas : l'animation ne saute pas.
            if (preview != null && previewSex == look.Sex)
            {
                preview.Body.GetComponent<Person>().Show(look);
                return;
            }
            if (preview != null)
            {
                preview.Dispose();
                Destroy(preview.Body.gameObject);
            }
            previewSex = look.Sex;
            preview = Look.Create(look, previewStage.transform, shapes, true);
        }

        /// <summary>Cadre le visage ou le corps entier, à gauche du panneau de création.</summary>
        void ShowFace(bool isFace)
        {
            // Le visage se règle de face.
            if (isFace != isFaceShown)
            {
                previewZoom = 1f;
                previewStage.transform.localRotation = Quaternion.Euler(0f, 195f, 0f);
            }
            isFaceShown = isFace;
            Vector3 place = previewStage.transform.localPosition;
            // Le milieu du visage est à 91 % de la taille ; la caméra vise 1,20 m au-dessus du point donné.
            float away = (isFace ? 1.15f : 4.7f) / previewZoom;
            // Le milieu de la place libre, à gauche du panneau : le même décalage à l'écran quelle que soit sa largeur.
            float aside = CreationScreen.PanelRoom / Ui.Height * away * Mathf.Tan(gameCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 right = Quaternion.Euler(0f, PreviewYaw, 0f) * Vector3.right * aside;
            previewWidth = Ui.Width;
            // De près, on remonte vers le visage au lieu de couper la tête.
            float rise = isFace ? previewHeight * 0.0091f - 1.2f : Mathf.Lerp(-0.12f, previewHeight * 0.008f - 1.2f, previewZoom - 1f);
            cameraRig.LookAt(place + right + Vector3.up * rise, PreviewYaw, isFace ? 3f : 7f, away, true);
        }

        const float PreviewYaw = 6f, PreviewDegrees = 400f, MostPreviewZoom = 2f;
        float previewZoom = 1f, previewWidth;

        /// <summary>Un doigt qui glisse à côté du panneau fait tourner le personnage ; deux doigts l'approchent.</summary>
        void TurnPreview()
        {
            if (preview == null || previewStage == null) return;
            gestures.Tick();
            if (gestures.Dragging) TurnPreview(-gestures.Drag.x / Screen.height * PreviewDegrees);
            float zoom = Mathf.Clamp(previewZoom * gestures.Pinch, 1f, MostPreviewZoom);
            // Un téléphone qui se déplie change la place libre.
            if (zoom == previewZoom && previewWidth == Ui.Width) return;
            previewZoom = zoom;
            ShowFace(isFaceShown);
        }

        void TurnPreview(float degrees)
        {
            if (previewStage != null) previewStage.transform.localRotation = Quaternion.Euler(0f, degrees, 0f) * previewStage.transform.localRotation;
        }

        /// <param name="waiting">Ce que l'on lit en attendant le serveur ; null pour les mots habituels.</param>
        void Connect(string token, string playerName, PlayerLook look, string personaId = "", string waiting = null)
        {
            var town = (Town)PlayerPrefs.GetInt(TownKey, 0);
            client = new OnlineClient(Towns.AddressOf(new Uri(serverAddress), town).ToString(), token, playerName, look, personaId);
            client.TokenReceived += SaveToken;
            overlay = new Overlay(messages, client, Restart, waiting);
            voice = new VoiceLine(client, overlay.Say);
            client.GestureReceived += (id, gesture, targetId) =>
            {
                if (!avatars.TryGetValue(id, out AvatarView performer)) return;
                // Un geste tendre se fait à deux.
                if (gesture == Gesture.HoldHand || gesture == Gesture.Hug || gesture == Gesture.CheekKiss || gesture == Gesture.Kiss)
                {
                    if (!avatars.TryGetValue(targetId, out AvatarView other)) return;
                    performer.Embrace(gesture, other, true);
                    other.Embrace(gesture, performer, false);
                    return;
                }
                // Sans personne en face, il reste tourné comme il est.
                Transform body = performer.transform;
                performer.Perform(gesture, avatars.TryGetValue(targetId, out AvatarView target) ? target.transform.localPosition : body.localPosition + body.localRotation * Vector3.forward);
            };
            client.TenderShown += (neighbour, gesture) =>
            {
                World house = client.HostHome ?? client.World;
                HomeScene scene = client.HostHome != null ? visit : home;
                if (neighbour == null || scene == null) return;
                scene.Perform(house.Player, gesture);
                scene.Perform(house.FindBody(neighbour) ?? house.Guest, gesture);
            };
            client.HonkReceived += car =>
            {
                if (cars.TryGetValue(car.Id, out CarView shown)) shown.Honk();
            };
            client.ChatReceived += (author, text) =>
            {
                if (avatars.TryGetValue(author.Id, out AvatarView avatar)) avatar.Say(text);
            };
            client.ActReceived += (id, name, text) =>
            {
                if (avatars.TryGetValue(id, out AvatarView avatar)) avatar.Say($"{Protocol.FirstName(name)} {text}", true);
            };
        }

        static void SaveToken(string token)
        {
            PlayerPrefs.SetString(TokenKey, token);
            PlayerPrefs.Save();
        }

        static void SaveTown(Town town)
        {
            PlayerPrefs.SetInt(TownKey, (int)town);
            PlayerPrefs.Save();
        }

        /// <summary>Le compte habite l'autre ville : même secret, autre adresse. On ne dit jamais pourquoi.</summary>
        void MoveTo(Town town)
        {
            nextMove = Time.unscaledTime + MoveSeconds;
            string token = client.Token;
            SaveTown(town);
            CloseLife();
            ShowStages(true);
            Connect(token, "", new PlayerLook(), "", "On t'installe dans ta ville…");
        }

        /// <summary>Le compte ne s'ouvre plus ici : retour au menu, d'où l'on peut le récupérer ou en créer un autre.</summary>
        void Restart()
        {
            CloseLife();
            ShowMenu(false);
        }

        /// <summary>Le compte est supprimé : ce téléphone oublie son secret, et l'on peut recommencer de zéro.</summary>
        void ForgetAccount()
        {
            PlayerPrefs.DeleteKey(TokenKey);
            SaveTown(Town.Main);
            CloseLife();
            ShowMenu();
        }

        /// <summary>Le joueur quitte la partie ; sa vie continue sur le serveur, et « Continuer » l'y ramène.</summary>
        void LeaveToMenu()
        {
            CloseLife();
            ShowMenu();
        }

        /// <summary>Coupe la connexion et range tout ce qui en dépendait ; la rue dessinée reste.</summary>
        void CloseLife()
        {
            // Fermés avant d'être effacés : ils disent au reste du jeu s'ils sont à l'écran.
            homeHud?.Social.Close();
            streetHud?.Social.Close();
            phone?.Close();
            streetHud = null;
            voice.Dispose();
            voice = null;
            sounds.Forget();
            client.Dispose();
            client = null;
            Ui.Clear(screens);
            Ui.Clear(handheld);
            phone?.Release();
            phone = null;
            Ui.Clear(messages);
            if (home != null)
            {
                home.gameObject.SetActive(false);
                MeshBuilder.Clear(home.gameObject);
            }
            LeaveVisit();
            LeaveTour();
            foreach (AvatarView avatar in avatars.Values) Destroy(avatar.gameObject);
            avatars.Clear();
            foreach (CarView car in cars.Values) Destroy(car.gameObject);
            cars.Clear();
            foreach ((CarView car, float _) in leavingCars) Destroy(car.gameObject);
            leavingCars.Clear();
            home = null;
            homeHud = null;
            floors = null;
            Destroy(face);
            map = null;
            shownEvent = null;
            isInStreet = false;
        }

        /// <summary>Le serveur vient d'envoyer la vie du joueur : on peut construire les écrans.</summary>
        void StartLife()
        {
            phone = new PhoneScreen(handheld, client, voice, shapes, StartTour);
            face = FacePicture.Take(client.Look, shapes);
            streetHud = new StreetHud(screens, client, shapes, voice, phone.Toggle, phone.OpenRides, phone.OpenBusiness, phone.OpenBuilding, phone.OpenCompany, face);
            streetHud.Root.SetActive(false);
            home = CreateChild<HomeScene>("Maison");
            home.Initialize(client, client.World, shapes, cameraRig, gameCamera);
            sheet = new Sheet(screens, client, ShowMap);
            shownLook = client.LookVersion;
            void LinkAccount() => new AccountScreen(messages, serverAddress, client.Token, client.IsLinked, _ =>
            {
                client.IsLinked = true;
                overlay.Say("Ton compte est lié à Google.");
            }, other =>
            {
                CloseLife();
                ShowStages(true);
                SaveTown(Town.Main);
                SaveToken(other);
                Connect(other, "", new PlayerLook());
            });
            SettingsButton.Open = () => new SettingsPanel(messages, LeaveToMenu, LinkAccount, client.IsLinked, () => new ErasePanel(messages, client.Erase));
            homeHud = new HomeHud(screens, client, shapes, home.Build, voice, sheet, face, LinkAccount, SettingsButton.Open, phone.Toggle, home.Perform);
            phone.OnUnbox = homeHud.OpenBoxes;
            homeHud.OnBills = streetHud.OnBills = phone.OpenBills;
            homeHud.Social.OnOpen = streetHud.Social.OnOpen = phone.Close;
            homeHud.Social.OnWrite = streetHud.Social.OnWrite = phone.Write;
            floors = new FloorPicker(screens, () =>
            {
                if ((visit != null ? visit : home).FindMe()) return;
                // Au travail : on le rejoint sur place, dans sa mission.
                if (client.World.IsAtWork && Workplace.Of(client.World.Job) != null)
                {
                    client.Do(ActionKind.GoToWork);
                    return;
                }
                overlay.Say(client.World.Player.State == SimState.Away ? $"Tu n'es pas à la maison : {client.World.Player.ActivityLabel}." : "Ton personnage n'est pas ici.");
            });
            if (heads == null) heads = HeadBars.Add(screens);
            home.FurnitureTapped = item =>
            {
                homeHud.Open(item, home.LastTouch);
                return true;
            };
            home.SelfTapped = () => homeHud.OpenSelf(home.LastTouch);
            homeHud.OnCook = () => home.FindMe();
            homeHud.OnGesture = gesture => home.Perform(home.Me, gesture);
            hospital = new HospitalScreen(messages, client);
            birth = new BirthScreen(messages, client);
            home.GuestTapped = homeHud.ShowNeighbour;
            client.World.HomeChanged += CloseMap;
            isInStreet = false;
            home.Show(true);
            ShowStages(false);
        }

        void ShowMap()
        {
            if (map == null) map = new MapScreen(screens, client, () => map = null);
        }

        void CloseMap()
        {
            map?.Dispose();
            map = null;
        }

        /// <summary>Passe de la maison à la rue ou chez un ami, et retour, quand le serveur l'a décidé.</summary>
        void SyncPlace()
        {
            if (client.IsInStreet) ShowStreet(client.StreetCommuneId);
            else if (Desk.IsSpare && stage != null)
            {
                // Chez soi, un petit navigateur ne garde pas la rue en plus de la maison.
                DropBeside();
                Drop(stage);
                stage = null;
            }
            if (client.IsInStreet == isInStreet && client.HostHome == visited) return;
            isInStreet = client.IsInStreet;
            // Passé d'un coup du volant à l'hôpital ou chez soi : la caméra ne garde pas la vue du conducteur.
            if (!isInStreet) cameraRig.LeaveCar();
            if (client.HostHome != visited)
            {
                LeaveVisit();
                visited = client.HostHome;
                if (visited != null)
                {
                    visit = CreateChild<HomeScene>("Chez un ami");
                    visit.Initialize(client, visited, shapes, cameraRig, gameCamera, ShowPerson);
                    visitChoices = visitChoices ?? new ChoiceMenu(messages);
                    HomeScene there = visit;
                    visit.FurnitureTapped = item =>
                    {
                        List<ChoiceMenu.Choice> list = HomeHud.ChoicesFor(client, there.World, item);
                        if (list.Count > 0) visitChoices.Open(item.Definition.Name, list, there.LastTouch);
                        return true;
                    };
                }
            }
            LeaveTour();
            sheet.Close();
            phone.Close();
            ShowPlace();
            if (isInStreet && client.PlayerId != null && client.Players.TryGetValue(client.PlayerId, out RemotePlayer me))
            {
                me.Walk.At(client.Now, out MapPoint start, out _);
                cameraRig.LookAt(new Vector3(start.X, 0f, start.Y), 8f, 20f, 8.5f);
            }
        }

        void ShowPlace()
        {
            ShowStages(isInStreet);
            home.Show(!isInStreet && visit == null);
            if (visit != null) visit.Show(true);
            streetHud.Root.SetActive(isInStreet || visit != null);
        }

        /// <summary>Fait visiter un logement d'UrImmobilier. Rien ne part au serveur : c'est un plan, pas une maison habitée.</summary>
        void StartTour(World plan, string title)
        {
            LeaveTour();
            tour = CreateChild<HomeScene>("Visite avant achat");
            tour.Initialize(client, plan, shapes, cameraRig, gameCamera);
            tour.IsTour = true;
            ShowStages(false);
            home.Show(false);
            if (visit != null) visit.Show(false);
            streetHud.Root.SetActive(false);
            homeHud.Hide();
            tour.Show(true);

            RectTransform bar = Ui.Anchored(screens, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(760f, 120f), Ui.Panel, "Visite");
            tourBar = bar.gameObject;
            Ui.Icon(bar, new Rect(28f, 38f, 44f, 44f), "maison", Ui.GoldEdge);
            Ui.Label(bar, new Rect(92f, 14f, 400f, 50f), title, Ui.Body);
            Ui.Label(bar, new Rect(92f, 60f, 400f, 42f), plan.Stage == BuildStage.Finished ? "Visite avant achat" : "Ton chantier", Ui.Small, Ui.Muted);
            Ui.Button(bar, new Rect(520f, 14f, 226f, Ui.Touch), "Revenir", Ui.Accent, () =>
            {
                LeaveTour();
                ShowPlace();
                phone.Resume();
            }, Ui.Body);
        }

        void LeaveTour()
        {
            if (tour == null) return;
            tour.gameObject.SetActive(false);
            MeshBuilder.Clear(tour.gameObject);
            Destroy(tourBar);
            tour = null;
        }

        void LeaveVisit()
        {
            visitChoices?.Close();
            if (visit != null)
            {
                visit.gameObject.SetActive(false);
                MeshBuilder.Clear(visit.gameObject);
            }
            visit = null;
            visited = null;
        }

        /// <summary>Fiche d'un joueur touché chez un ami ; l'habitant, lui, n'a pas d'identifiant dans sa propre maison.</summary>
        void ShowPerson(SimAgent person)
        {
            if (!person.IsVisitor && Citizens.Is(client.HostId)) streetHud.Strollers.Host();
            else streetHud.ShowPlayer(person.IsVisitor ? person.Id : client.HostId, person.Name);
        }

        // ---------------------------------------------------------------- Boucle

        void OnDestroy()
        {
            voice?.Dispose();
            client?.Dispose();
        }

        /// <summary>Le jeu passe derrière une autre application : le micro se coupe.</summary>
        void OnApplicationPause(bool isPaused)
        {
            if (isPaused) voice?.CloseMic();
        }

        void Update()
        {
            if (client == null)
            {
                stage.Build(false, DrawMilliseconds);
                stage.Street.Tick(gameCamera.transform.position, cameraRig.Target);
                sounds.TickMenu();
                if (menu != null) TickMenu();
                else
                {
                    TurnPreview();
                    preview.Tick(Time.deltaTime);
                }
                return;
            }

            client.Poll();
            if (client.IsErased)
            {
                ForgetAccount();
                return;
            }
            client.BeginFrame(Time.unscaledDeltaTime);
            overlay.IsArriving = isInStreet && stage != null && !stage.IsReady;
            overlay.Tick();
            if (client.MovedTo is Town town && Time.unscaledTime >= nextMove)
            {
                MoveTo(town);
                return;
            }
            gestures.Tick();
            var clock = new GameClock(SharedTime.At(ServerTime));
            // Un magasin est éclairé, même la nuit.
            bool isStreetShown = client.IsInStreet && isInStreet;
            PremiumLight.Use(isStreetShown && PremiumLight.Covers(client.StreetCommuneId));
            if (client.IsInStreet && Shop.InPlan(client.StreetCommuneId) != null) LightShop();
            else if (PremiumLight.IsOn)
            {
                PremiumLight.Set(sun, gameCamera, clock.HourOfDay);
                PremiumLight.Watch(Time.unscaledDeltaTime);
            }
            else if (isStreetShown && Workplace.Inside(client.StreetCommuneId) != null) LightRoom(clock.HourOfDay, true);
            else if (!isStreetShown && client.World != null) LightRoom(clock.HourOfDay, client.World.HasPower && !client.World.Player.IsAsleep);
            else SetDaylight(clock.HourOfDay);
            if (client.World == null)
            {
                sounds.TickMenu();
                return;
            }
            if (home == null) StartLife();
            HearLife(clock.HourOfDay);
            ShowOutfit();
            SyncPlace();
            hospital.Tick();
            birth.Tick();
            SyncAvatars();
            SyncCars();
            ShowEvents();
            phone.Tick(clock);
            // Un appel arrive : le téléphone prend la place de l'écran social.
            if (phone.IsOpen)
            {
                homeHud.Social.Close();
                streetHud.Social.Close();
            }
            TickVoice();
            TickKeys();
            if (tour != null) tour.Tick(gestures);
            else if (isInStreet && !stage.IsReady)
            {
                homeHud.Hide();
                stage.Build(false, DrawMilliseconds);
            }
            else if (isInStreet) TickStreet(clock);
            else if (visit != null) TickVisit(clock);
            else TickHome(clock);
            floors.Tick(tour != null ? tour : isInStreet || map != null ? null : visit != null ? visit : home);
        }

        const string KeysShownKey = "touches_vues";

        /// <summary>Le clavier, sur un ordinateur : d'abord ce qui marche partout.</summary>
        void TickKeys()
        {
            if (!Desk.IsOn) return;
            Desk.Tick();
            if (PlayerPrefs.GetInt(KeysShownKey, 0) == 0 && client.IsInStreet && isInStreet)
            {
                PlayerPrefs.SetInt(KeysShownKey, 1);
                KeysPanel.Open(messages);
            }
            if (Desk.Pressed(Key.F1)) KeysPanel.Toggle(messages);
            if (Desk.Pressed(Key.Escape))
            {
                if (KeysPanel.IsOpen) KeysPanel.Close();
                else if (phone.IsOpen || PhoneScreen.IsOut) phone.Close();
                else if (!SettingsPanel.TryClose() && !(isInStreet && streetHud.Back())) SettingsButton.Open?.Invoke();
            }
            if (KeysPanel.IsOpen || tour != null || map != null) return;
            bool isAtHome = !isInStreet && visit == null;
            if (Desk.Pressed(Key.P) && (isAtHome ? !home.Build.Active : !client.IsDriving && !client.IsDeskOpen)) phone.Toggle();
            if (isInStreet) streetHud.TickKeys();
            else if (isAtHome) homeHud.TickKeys();
        }

        /// <summary>Le joueur s'est changé : sa photo et son personnage à la maison suivent.</summary>
        void ShowOutfit()
        {
            if (shownLook == client.LookVersion) return;
            shownLook = client.LookVersion;
            if (Outfit.IsSame(client.Look, home.PlayerLook)) return;
            home.Dress(client.Look);
            Texture old = face;
            face = FacePicture.Take(client.Look, shapes);
            homeHud.ShowFace(face);
            streetHud.ShowFace(face);
            Destroy(old);
        }

        void HearLife(float hour)
        {
            Vector3? ear = null;
            if (isInStreet) ear = avatars.TryGetValue(client.PlayerId, out AvatarView me) ? me.transform.position : cameraRig.Target;
            sounds.TickLife(client, hour, ear, client.MyCar != null);
        }

        /// <summary>On entend depuis la tête de son personnage, tourné comme la caméra.</summary>
        void TickVoice()
        {
            voice.Tick();
            foreach (KeyValuePair<string, AvatarView> avatar in avatars) avatar.Value.ShowVoice(voice.IsTalking(avatar.Key));
        }

        void ShowEvents()
        {
            LifeEvent current = client.World.PendingEvent;
            // Trop tard pour répondre : le serveur a tranché.
            if (sheet.Event != null && sheet.Event != current) sheet.Close();
            if (current == shownEvent || sheet.IsOpen || home.Build.Active || map != null || client.World.Hospital.IsWakingUp || birth.IsOpen || homeHud.Root.activeSelf && homeHud.IsAsking) return;
            shownEvent = current;
            if (current != null) sheet.ShowEvent(current);
        }

        void TickHome(GameClock clock)
        {
            if (guide != null) guide.Tick(null, default, false);
            if (!client.World.HasHome) ShowMap();
            if (homeHud.Root.activeSelf != (map == null)) homeHud.Root.SetActive(map == null);
            if (map != null)
            {
                heads.Tick(null, gameCamera, 0);
                map.Tick();
                return;
            }
            homeHud.Tick(clock);
            home.Cook(homeHud.CookGesture);
            home.Tick(gestures);
            heads.Tick(home.Build.Active || homeHud.IsChoosing ? null : home, gameCamera, client.Now);
        }

        void TickVisit(GameClock clock)
        {
            if (guide != null) guide.Tick(null, default, false);
            homeHud.Hide();
            CloseMap();
            streetHud.Tick(clock);
            streetHud.Strollers.TickHome();
            visit.Tick(gestures);
            heads.Tick(visit, gameCamera, client.Now);
        }

        void TickStreet(GameClock clock)
        {
            homeHud.Hide();
            SyncBeside();
            stage.Street.Tick(gameCamera.transform.position, cameraRig.Target);
            stage.Lights.Tick(client.Now);
            if (beside != null && beside.IsReady)
            {
                beside.Street.Animate();
                beside.Lights.Tick(client.Now);
            }
            stage.Houses.Tick(client);
            steps.Clean();
            Footing.Current = stage.Street.Footing;
            stage.Crowd.Tick(client.Now, clock.HourOfDay, streetHud.Strollers.Talking, cameraRig.Target, steps);
            stage.Strollers.Tick(streetHud.Strollers.Talking, cameraRig.Target, steps);
            streetHud.Tick(clock);
            Roads roads = Roads.Of(client.StreetCommuneId);
            foreach (CarView car in cars.Values) car.HasDriver = false;
            foreach (AvatarView avatar in avatars.Values)
                if (avatar.Player.CarSeat == 0 && CarOf(avatar) is CarView driven && driven != null) driven.HasDriver = true;
            foreach (CarView car in cars.Values)
            {
                car.Tick(client.Exact, IsDark(clock.HourOfDay), roads, cameraRig.IsInside, gameCamera.transform.position);
                dust.Follow(car, car.Under, car.TyreLoad);
            }
            Vector3 follow = avatars.TryGetValue(client.PlayerId, out AvatarView me) ? me.transform.position : cameraRig.Target;
            CarView mine = me != null ? CarOf(me) : null;
            if (mine != seated)
            {
                // Une portière qui s'ouvre claque d'elle-même ; un gbaka ou une moto n'en ont pas.
                CarView used = mine != null ? mine : seated;
                if (used != null && !used.HasDoors) used.Slam();
                seated = mine;
            }
            if (mine != null)
            {
                float shock = streetHud.TakeShock();
                mine.Hit(shock);
                mine.Pump(streetHud.IsPumping);
                cameraRig.Shake(shock);
                StreetProp station = Mathf.Abs(mine.State.Speed) < 3f ? Stations.Near(client.StreetCommuneId, mine.State.Place) : null;
                cameraRig.FollowCar(mine, mine.SeatOf(me.Player.CarSeat), gestures, station);
            }
            else
            {
                cameraRig.LeaveCar();
                Joystick stick = streetHud.Stick;
                cameraRig.Follow(follow, gestures, stick.Pace > 0 ? stick.Value.x : 0f);
                Stroll(stick);
            }
            MapPoint[] toTask = streetHud.Shift.Line(out MapPoint here);
            if (toTask != null) guide.Tick(toTask, here, false);
            else guide.Tick(streetHud.Route.Line, streetHud.Route.Where().Place, client.MyCar != null);
            if (gestures.Tapped) Tap(gameCamera.ScreenPointToRay(gestures.Position));

            float labelScale = Ui.Height / Screen.height;
            StreetMap plan = StreetMap.Of(client.StreetCommuneId);
            if (me != null) me.IsChatting = streetHud.Strollers.Talking != null;
            foreach (AvatarView avatar in avatars.Values) avatar.Tick(client.Now, plan, gameCamera, labelScale, CarOf(avatar), plan.LevelOf(cameraRig.Target.z), steps, avatar == me && cameraRig.IsInside);
            streetHud.Maquis.Tick(gameCamera, labelScale);
            streetHud.Shift.Tick(streetHud.IsStrolling, streetHud.IsMenuOpen, gameCamera, labelScale);
            streetHud.Places.Tick(gameCamera, labelScale);
            streetHud.Strollers.Tick(stage.Strollers, stage.Crowd, streetHud.IsStrolling, gameCamera, labelScale);
            streetHud.Kiosks.Tick(gameCamera, labelScale);
            streetHud.Doors.Tick(gameCamera, labelScale);
            streetHud.Lots.Tick(gameCamera, labelScale);
            streetHud.Vacant.Tick(gameCamera, labelScale);
            streetHud.Mailbox.Tick(gameCamera, labelScale);
            streetHud.Fans.Tick(stage.Crowd, streetHud.IsStrolling, gameCamera, labelScale);
            streetHud.Cars.Tick(gameCamera, labelScale);
            streetHud.Trips.Tick(gameCamera, labelScale);
            streetHud.Duty.TickPin(gameCamera, labelScale);
            streetHud.Hideout.TickPin(gameCamera, labelScale);
            streetHud.Inquiries.TickPin(gameCamera, labelScale);
            if (me != null && streetHud.Heist.TryGauge(out string doing, out float done, out int left)) heads.TickStreet(doing, done, left, me.transform.position, gameCamera);
            else heads.Tick(null, gameCamera, 0);
        }

        /// <summary>Le joystick pousse le personnage dans le sens où l'on regarde.</summary>
        void Stroll(Joystick stick)
        {
            if (stick.Pace > 0)
            {
                streetHud.Route.StopWalking();
                streetHud.Strollers.Forget();
            }
            Vector3 way = Quaternion.LookRotation(cameraRig.Forward) * new Vector3(stick.Value.x, 0f, stick.Value.y);
            client.Stroll(Mathf.Repeat(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 360f), stick.Pace);
        }

        static bool IsDark(float hour) => hour < 6.2f || hour > 18.6f;

        CarView CarOf(AvatarView avatar) => avatar.Player.IsInCar && cars.TryGetValue(avatar.Player.CarId, out CarView car) ? car : null;

        void SyncCars()
        {
            foreach (KeyValuePair<string, RemoteCar> entry in client.Cars)
            {
                if (cars.TryGetValue(entry.Key, out CarView shown))
                {
                    shown.Refresh(entry.Value, client.StreetCommuneId);
                    continue;
                }
                CarView car = CreateChild<CarView>("Voiture");
                car.Initialize(entry.Value, client.StreetCommuneId, shapes);
                cars.Add(entry.Key, car);
            }
            gone.Clear();
            foreach (string id in cars.Keys)
                if (!client.Cars.ContainsKey(id)) gone.Add(id);
            bool isSameStreet = carStreet == client.StreetCommuneId;
            carStreet = client.StreetCommuneId;
            foreach (string id in gone)
            {
                CarView car = cars[id];
                cars.Remove(id);
                if (isSameStreet && IsLeaving(car)) leavingCars.Add((car, Time.time + LeavingSeconds));
                else Destroy(car.gameObject);
            }
            for (int i = leavingCars.Count - 1; i >= 0; i--)
            {
                (CarView car, float until) = leavingCars[i];
                if (isSameStreet && Time.time < until)
                {
                    car.transform.localPosition += car.transform.localRotation * Vector3.forward * (car.State.Speed * Time.deltaTime);
                    continue;
                }
                Destroy(car.gameObject);
                leavingCars.RemoveAt(i);
            }
        }

        /// <summary>Les voitures parties vers une autre rue : elles roulent encore un peu au-delà du bord, au lieu de disparaître sous les yeux.</summary>
        readonly List<(CarView Car, float Until)> leavingCars = new List<(CarView, float)>();
        string carStreet = "";
        const float LeavingSeconds = 2f, LeavingMeters = 14f;

        bool IsLeaving(CarView car)
        {
            if (car.State.Speed < 1.5f) return false;
            foreach (RoadExit exit in Roads.Of(client.StreetCommuneId).Exits)
                if (StreetMap.Distance(exit.Place, car.State.Place) < LeavingMeters) return true;
            return false;
        }

        DateTime ServerTime => client.PlayerId != null ? DateTimeOffset.FromUnixTimeMilliseconds(client.Now).UtcDateTime : DateTime.UtcNow;

        void SyncAvatars()
        {
            foreach (KeyValuePair<string, RemotePlayer> entry in client.Players)
            {
                if (!avatars.TryGetValue(entry.Key, out AvatarView avatar))
                {
                    avatar = CreateChild<AvatarView>(entry.Value.Name);
                    avatar.Initialize(entry.Value, entry.Key == client.PlayerId, shapes, streetHud.Labels);
                    entry.Value.Walk.At(client.Now, out MapPoint start, out _);
                    avatar.transform.localPosition = new Vector3(start.X, 0f, start.Y);
                    avatars.Add(entry.Key, avatar);
                }
                avatar.Refresh(entry.Value);
            }

            // Pendant une coupure, la liste est gardée : personne ne disparaît de l'écran.
            gone.Clear();
            foreach (string id in avatars.Keys)
                if (!client.Players.ContainsKey(id)) gone.Add(id);
            foreach (string id in gone)
            {
                Destroy(avatars[id].gameObject);
                avatars.Remove(id);
            }
        }

        void Tap(Ray ray)
        {
            AvatarView touched = null;
            float nearest = float.MaxValue;
            foreach (AvatarView avatar in avatars.Values)
            {
                if (avatar.Player.Id == client.PlayerId || avatar.Player.IsInCar || !avatar.IsHit(ray, out float distance) || distance >= nearest) continue;
                nearest = distance;
                touched = avatar;
            }
            if (touched != null)
            {
                streetHud.ShowPlayer(touched.Player.Id, touched.Player.Name);
                return;
            }
            // Assis en voiture, toucher le sol ne fait pas marcher.
            if (client.MyCar != null) return;
            Neighbour someone = stage.Crowd.Hit(ray, ref nearest);
            someone = stage.Strollers.Hit(ray, ref nearest) ?? someone;
            if (someone != null && streetHud.IsStrolling)
            {
                streetHud.Strollers.Approach(someone);
                return;
            }
            streetHud.Strollers.Forget();
            foreach (CarView car in cars.Values)
                if (car.IsHit(ray, out _))
                {
                    streetHud.Cars.OpenDoor(car.Car);
                    return;
                }
            // On vise le plateau d'une table, pas le sol derrière elle.
            if (new Plane(Vector3.up, Vector3.up * TableHeight).Raycast(ray, out float top))
            {
                Vector3 table = ray.GetPoint(top);
                if (streetHud.Maquis.TrySit(new MapPoint(table.x, table.z))) return;
            }
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float ground))
            {
                Vector3 point = ray.GetPoint(ground);
                streetHud.Route.StopWalking();
                client.MoveTo(new MapPoint(point.x, point.z));
            }
        }

        /// <summary>Des néons au plafond : une lumière claire et sans longues ombres, et des murs pâles à la place du ciel.</summary>
        void LightShop()
        {
            SetDaylight(13f);
            sun.transform.rotation = Quaternion.Euler(72f, 20f, 0f);
            sun.intensity = 0.85f;
            sun.color = new Color(1f, 0.98f, 0.94f);
            RenderSettings.ambientSkyColor = new Color(0.86f, 0.86f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.77f, 0.75f);
            // Le plafond regarde vers le bas : c'est le sol clair qui l'éclaire.
            RenderSettings.ambientGroundColor = new Color(0.8f, 0.79f, 0.76f);
            var pale = new Color(0.9f, 0.89f, 0.86f);
            RenderSettings.fogColor = pale;
            gameCamera.backgroundColor = pale;
        }

        static readonly int NightLamps = Shader.PropertyToID("_NightLamps");

        /// <summary>0 lampes éteintes, 1 allumées ; entre les deux, le temps que la pièce s'éclaire.</summary>
        float lampsOn = 1f;

        /// <summary>0 la nuit, 1 en pleine journée, avec une transition à l'aube et au crépuscule.</summary>
        static float DaylightAt(float hour) => Mathf.Clamp01(Mathf.Min((hour - 5f) / 1.5f, (19.5f - hour) / 1.5f));

        /// <summary>
        /// Chez soi et au travail, la nuit : les lampes sont allumées, chaudes, et dehors reste dans le noir (demandé par le créateur le 2 janvier 2027).
        /// Elles s'éteignent quand on dort, et pendant une coupure de courant.
        /// </summary>
        void LightRoom(float hour, bool isLit)
        {
            SetDaylight(hour);
            lampsOn = Mathf.MoveTowards(lampsOn, isLit ? 1f : 0f, Time.deltaTime / 0.8f);
            float glow = Mathf.SmoothStep(0f, 1f, lampsOn) * (1f - DaylightAt(hour));
            Shader.SetGlobalFloat(NightLamps, glow);
            if (glow <= 0f) return;
            sun.transform.rotation = Quaternion.Slerp(sun.transform.rotation, Quaternion.Euler(68f, 20f, 0f), glow);
            sun.intensity = Mathf.Lerp(sun.intensity, 0.95f, glow);
            sun.color = Color.Lerp(sun.color, new Color(1f, 0.88f, 0.7f), glow);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.9f, 0.8f, 0.67f), glow);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(0.8f, 0.7f, 0.58f), glow);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(0.68f, 0.58f, 0.48f), glow);
        }

        void SetDaylight(float hour)
        {
            float daylight = DaylightAt(hour);
            float progress = Mathf.InverseLerp(5f, 19.5f, hour);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(32f, 52f, daylight), Mathf.Lerp(-75f, 65f, progress), 0f);
            sun.intensity = Mathf.Lerp(0.6f, 1.45f, daylight);
            sun.color = Color.Lerp(new Color(0.55f, 0.65f, 1f), new Color(1f, 0.94f, 0.82f), daylight);
            sun.shadows = LightShadows.Soft;

            Color sky = Color.Lerp(new Color(0.1f, 0.14f, 0.3f), new Color(0.58f, 0.8f, 0.94f), daylight);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.5f, 0.55f, 0.8f), new Color(0.72f, 0.78f, 0.86f), daylight);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.44f, 0.44f, 0.6f), new Color(0.62f, 0.6f, 0.58f), daylight);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.3f, 0.28f, 0.36f), new Color(0.42f, 0.36f, 0.3f), daylight);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // Dans la rue, on doit voir de loin les tours et les ponts.
            RenderSettings.fogStartDistance = isInStreet || client == null ? 50f : 30f;
            RenderSettings.fogEndDistance = isInStreet || client == null ? 150f : 85f;
            RenderSettings.fogColor = sky;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = sky;
        }
    }
}
