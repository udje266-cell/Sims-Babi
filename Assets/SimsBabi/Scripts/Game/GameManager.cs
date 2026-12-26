using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>
    /// Point d'entrée : création du personnage, puis la rue partagée.
    /// Le téléphone montre et demande ; c'est le serveur qui décide.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        const string TokenKey = "compte";

        [SerializeField] Material baseMaterial;
        [SerializeField] Camera gameCamera;
        [SerializeField] Light sun;
        [Tooltip("Adresse du serveur. Sur téléphone, mettre l'adresse locale de l'ordinateur, par exemple ws://192.168.1.20:8080/jeu")]
        [SerializeField] string serverAddress = "ws://127.0.0.1:8080/jeu";

        readonly Gestures gestures = new Gestures();
        readonly Dictionary<string, AvatarView> avatars = new Dictionary<string, AvatarView>();
        readonly List<string> gone = new List<string>();
        Shapes shapes;
        CameraRig cameraRig;
        RectTransform ui;
        StreetView street;
        StreetHud hud;
        OnlineClient client;
        ClipPlayer preview;
        GameObject previewStage;

        public OnlineClient Client => client;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;

            shapes = new Shapes(baseMaterial);
            gameCamera.fieldOfView = 42f;
            cameraRig = gameCamera.gameObject.AddComponent<CameraRig>();
            var canvas = new GameObject("Interface");
            canvas.transform.SetParent(transform, false);
            ui = Ui.CreateRoot(canvas);
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            street = CreateChild<StreetView>("Rue");
            street.Initialize(StreetMap.Yopougon, shapes);

            string token = PlayerPrefs.GetString(TokenKey, "");
            if (token.Length > 0) Connect(token, "", "", new Look());
            else ShowCreation();
        }

        T CreateChild<T>(string childName) where T : Component
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }

        void ShowCreation()
        {
            var place = new Vector3(StreetMap.Spawn.X, 0f, StreetMap.Spawn.Y);
            previewStage = new GameObject("Personnage");
            previewStage.transform.SetParent(transform, false);
            previewStage.transform.localPosition = place;
            previewStage.transform.localRotation = Quaternion.Euler(0f, 195f, 0f);
            cameraRig.LookAt(place + new Vector3(1.05f, -0.3f, 0f), 6f, 7f, 3.9f);
            SetDaylight(10f);
            new CreationScreen(ui, ShowLook, (playerName, profile, look) =>
            {
                preview.Dispose();
                preview = null;
                Destroy(previewStage);
                Connect("", playerName, profile.Id, look);
            });
        }

        void ShowLook(Look look)
        {
            if (preview != null)
            {
                preview.Dispose();
                Destroy(preview.Body.gameObject);
            }
            preview = look.Create(previewStage.transform, shapes);
        }

        void Connect(string token, string playerName, string profileId, Look look)
        {
            client = new OnlineClient(serverAddress, token, playerName, profileId, look.ToNetwork());
            client.TokenReceived += received =>
            {
                PlayerPrefs.SetString(TokenKey, received);
                PlayerPrefs.Save();
            };
            hud = new StreetHud(ui, client);
            client.ChatReceived += (author, text) =>
            {
                if (avatars.TryGetValue(author.Id, out AvatarView avatar)) avatar.Say(text);
            };
            cameraRig.LookAt(new Vector3(StreetMap.Spawn.X, 0f, StreetMap.Spawn.Y), 8f, 20f, 8.5f);
        }

        void OnDestroy() => client?.Dispose();

        void Update()
        {
            street.Reveal(gameCamera.transform.position, cameraRig.Target);
            if (client == null)
            {
                preview.Tick(Time.deltaTime);
                return;
            }

            client.Poll();
            var clock = new GameClock(SharedTime.At(ServerTime));
            SetDaylight(clock.HourOfDay);
            hud.Tick(clock);
            SyncAvatars();

            gestures.Tick();
            Vector3 follow = client.PlayerId != null && avatars.TryGetValue(client.PlayerId, out AvatarView me)
                ? me.transform.position : cameraRig.Target;
            cameraRig.Follow(follow, gestures);
            if (gestures.Tapped) Tap(gameCamera.ScreenPointToRay(gestures.Position));

            float labelScale = Ui.Height / Screen.height;
            foreach (AvatarView avatar in avatars.Values) avatar.Tick(client.Now, gameCamera, labelScale);
        }

        DateTime ServerTime => client.PlayerId != null ? DateTimeOffset.FromUnixTimeMilliseconds(client.Now).UtcDateTime : DateTime.UtcNow;

        void SyncAvatars()
        {
            foreach (KeyValuePair<string, RemotePlayer> entry in client.Players)
            {
                if (!avatars.TryGetValue(entry.Key, out AvatarView avatar))
                {
                    avatar = CreateChild<AvatarView>(entry.Value.Name);
                    avatar.Initialize(entry.Value, entry.Key == client.PlayerId, shapes, hud.Labels);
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
                if (avatar.Player.Id == client.PlayerId || !avatar.IsHit(ray, out float distance) || distance >= nearest) continue;
                nearest = distance;
                touched = avatar;
            }
            if (touched != null)
            {
                hud.ShowPlayer(touched.Player.Id, touched.Player.Name);
                return;
            }
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float ground))
            {
                Vector3 point = ray.GetPoint(ground);
                client.MoveTo(new MapPoint(point.x, point.z));
            }
        }

        void SetDaylight(float hour)
        {
            // 0 la nuit, 1 en pleine journée, avec une transition à l'aube et au crépuscule.
            float daylight = Mathf.Clamp01(Mathf.Min((hour - 5f) / 1.5f, (19.5f - hour) / 1.5f));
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
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 85f;
            RenderSettings.fogColor = sky;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = sky;
        }
    }
}
