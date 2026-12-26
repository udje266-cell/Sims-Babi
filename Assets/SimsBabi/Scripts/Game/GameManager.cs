using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>Point d'entrée : création, choix de la commune, puis vie quotidienne.</summary>
    public sealed class GameManager : MonoBehaviour
    {
        /// <summary>Minutes de jeu par seconde réelle, pour chaque vitesse (0 = pause).</summary>
        public static readonly float[] Speeds = { 0f, 1f, 6f, 30f };
        const float AutosaveSeconds = 60f;

        [SerializeField] Material baseMaterial;
        [SerializeField] Camera gameCamera;
        [SerializeField] Light sun;
        [Tooltip("0 = une partie différente à chaque lancement")]
        [SerializeField] int seed;

        readonly Gestures gestures = new Gestures();
        readonly List<SimView> simViews = new List<SimView>();
        Shapes shapes;
        CameraRig cameraRig;
        RectTransform ui;
        Hud hud;
        HouseView house;
        Neighbourhood neighbourhood;
        ClipPlayer preview;
        GameObject previewStage;
        Look look;
        bool choosingHome;
        float nextSave;

        public World World { get; private set; }
        public BuildMode Build { get; private set; }
        public int SpeedIndex { get; private set; } = 1;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;

            shapes = new Shapes(baseMaterial);
            cameraRig = gameCamera.gameObject.AddComponent<CameraRig>();
            cameraRig.Initialize(HomeTemplate.LotWidth, HomeTemplate.LotHeight);
            var canvas = new GameObject("Interface");
            canvas.transform.SetParent(transform, false);
            ui = Ui.CreateRoot(canvas);
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            SaveData save = SaveFile.Read();
            if (save != null)
            {
                look = Look.From(save);
                StartWorld(World.Load(Abidjan.City, save, NewSeed()));
            }
            else ShowCreation();
        }

        int NewSeed() => seed != 0 ? seed : System.Environment.TickCount;

        T CreateChild<T>(string childName) where T : Component
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }

        // ---------------------------------------------------------------- Écrans

        void ShowCreation()
        {
            // Le décor de la création est le premier quartier de la ville.
            neighbourhood = CreateChild<Neighbourhood>("Quartier");
            neighbourhood.Initialize(Abidjan.City.Find("cocody"), shapes);
            previewStage = new GameObject("Personnage");
            previewStage.transform.SetParent(transform, false);
            previewStage.transform.localPosition = new Vector3(5f, 0f, 4f);
            previewStage.transform.localRotation = Quaternion.Euler(0f, 200f, 0f);
            cameraRig.LookAt(new Vector3(6.1f, 0f, 4f), 12f, 4.6f);
            UpdateSun(9.5f);
            new CreationScreen(ui, ShowLook, (playerName, profile, chosen) =>
            {
                look = chosen;
                preview.Dispose();
                preview = null;
                Destroy(previewStage);
                StartWorld(new World(Abidjan.City, profile, playerName, NewSeed()));
            });
        }

        void ShowLook(Look newLook)
        {
            if (preview != null)
            {
                preview.Dispose();
                Destroy(preview.Body.gameObject);
            }
            preview = newLook.Create(previewStage.transform, shapes);
        }

        void StartWorld(World world)
        {
            World = world;
            World.HomeChanged += OnHomeChanged;
            World.SimsChanged += RefreshSims;
            Build = CreateChild<BuildMode>("Construction");
            Build.Initialize(World, shapes, cameraRig);
            hud = new Hud(ui, this, World, ShowMap);
            OnHomeChanged();
        }

        void ShowMap()
        {
            if (choosingHome) return;
            choosingHome = true;
            hud.Root.SetActive(false);
            new MapScreen(ui, World, () =>
            {
                choosingHome = false;
                hud.Root.SetActive(true);
            });
        }

        void OnHomeChanged()
        {
            Build.SetActive(false);
            if (!World.HasHome)
            {
                ShowMap();
                return;
            }

            if (house != null) Remove(house.gameObject);
            if (neighbourhood != null) Remove(neighbourhood.gameObject);
            neighbourhood = CreateChild<Neighbourhood>("Quartier");
            neighbourhood.Initialize(World.Commune, shapes);
            house = CreateChild<HouseView>("Maison");
            house.Initialize(World, shapes);
            RefreshSims();
            cameraRig.LookAt(new Vector3(6.5f, 0f, 5f), 28f, 15f);
            Save();
        }

        static void Remove(GameObject group)
        {
            group.SetActive(false);
            MeshBuilder.Clear(group);
        }

        void RefreshSims()
        {
            for (int i = simViews.Count - 1; i >= 0; i--)
            {
                bool present = false;
                foreach (SimAgent sim in World.Sims) present |= sim == simViews[i].Sim;
                if (present) continue;
                Destroy(simViews[i].gameObject);
                simViews.RemoveAt(i);
            }
            foreach (SimAgent sim in World.Sims)
            {
                if (simViews.Exists(view => view.Sim == sim)) continue;
                SimView added = CreateChild<SimView>(sim.Name);
                added.Initialize(sim, sim.IsGuest ? Look.ForNeighbour(sim.Name) : look, shapes);
                simViews.Add(added);
            }
        }

        // ---------------------------------------------------------------- Boucle

        void Update()
        {
            if (World == null)
            {
                preview.Tick(Time.deltaTime);
                neighbourhood.Reveal(gameCamera.transform.position, cameraRig.Target);
                return;
            }
            if (choosingHome) return;

            gestures.Tick();
            Vector3? point = gestures.Held || gestures.Tapped ? GroundPoint(gestures.Position) : null;
            if (Build.Active) Build.Tick(gestures, point);
            cameraRig.Tick(gestures, !Build.IsMovingPreview);
            if (!Build.Active && gestures.Tapped) Tap(gameCamera.ScreenPointToRay(gestures.Position), point);

            float speed = Build.Active || hud.Sheet.IsOpen ? 0f : Speeds[SpeedIndex];
            // Limité pour qu'un gros ralentissement ne fasse pas sauter des heures de jeu.
            World.Tick(speed * Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            // La journée a pu coûter le logement : la carte a pris la main.
            if (!World.HasHome) return;

            house.SetViewDirection(cameraRig.Forward);
            neighbourhood.Reveal(gameCamera.transform.position, cameraRig.Target);
            foreach (SimView view in simViews) view.Tick(speed);
            UpdateSun(World.Clock.HourOfDay);
            hud.Tick();
            if (Time.unscaledTime > nextSave) Save();
        }

        void Tap(Ray ray, Vector3? point)
        {
            Furniture furniture = house.Pick(ray, out float nearest);
            SimView guest = null;
            foreach (SimView view in simViews)
            {
                if (!view.IsHit(ray, out float distance) || distance >= nearest) continue;
                nearest = distance;
                furniture = null;
                guest = view;
            }

            if (guest != null)
            {
                if (guest.Sim != World.Player) Give(SimOrder.TalkTo(guest.Sim));
            }
            else if (furniture != null)
            {
                string problem = World.WhyCannotUse(furniture.Definition);
                if (problem != null) World.Notify(problem);
                else Give(SimOrder.Use(furniture));
            }
            else if (point != null && World.Grid.IsFree(Shapes.ToCell(point.Value))) Give(SimOrder.MoveTo(Shapes.ToCell(point.Value)));
        }

        void Give(SimOrder order)
        {
            if (World.Player.Command(order)) return;
            World.Notify(World.Player.State == SimState.Away
                ? $"{World.Player.Name} n'est pas à la maison."
                : $"{World.Player.Name} a déjà trop de choses à faire.");
        }

        Vector3? GroundPoint(Vector2 screen)
        {
            Ray ray = gameCamera.ScreenPointToRay(screen);
            var ground = new Plane(Vector3.up, Vector3.zero);
            return ground.Raycast(ray, out float distance) ? ray.GetPoint(distance) : (Vector3?)null;
        }

        public void SetSpeed(int index) => SpeedIndex = Mathf.Clamp(index, 0, Speeds.Length - 1);

        void UpdateSun(float hour)
        {
            // 0 la nuit, 1 en pleine journée, avec une transition à l'aube et au crépuscule.
            float daylight = Mathf.Clamp01(Mathf.Min((hour - 5f) / 1.5f, (19.5f - hour) / 1.5f));
            float progress = Mathf.InverseLerp(5f, 19.5f, hour);
            bool rain = World != null && World.Clock.IsRainySeason;

            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(32f, 56f, daylight), Mathf.Lerp(-75f, 65f, progress), 0f);
            sun.intensity = Mathf.Lerp(0.3f, rain ? 1f : 1.45f, daylight);
            sun.color = Color.Lerp(new Color(0.55f, 0.65f, 1f), new Color(1f, 0.94f, 0.82f), daylight);
            sun.shadows = LightShadows.Soft;

            Color night = new Color(0.05f, 0.08f, 0.18f);
            Color sky = Color.Lerp(night, rain ? new Color(0.68f, 0.74f, 0.78f) : new Color(0.58f, 0.8f, 0.94f), daylight);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.3f, 0.34f, 0.52f), new Color(0.72f, 0.78f, 0.86f), daylight);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.26f, 0.26f, 0.38f), new Color(0.62f, 0.6f, 0.58f), daylight);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.16f, 0.15f, 0.2f), new Color(0.42f, 0.36f, 0.3f), daylight);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 95f;
            RenderSettings.fogColor = sky;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = sky;
        }

        // ---------------------------------------------------------------- Sauvegarde

        void Save()
        {
            nextSave = Time.unscaledTime + AutosaveSeconds;
            SaveData data = World.Save();
            look.SaveTo(data);
            SaveFile.Write(data);
        }

        // Sur téléphone, l'application peut être fermée à tout moment après la mise en pause.
        void OnApplicationPause(bool paused)
        {
            if (paused && World != null) Save();
        }

        void OnApplicationQuit()
        {
            if (World != null) Save();
        }
    }
}
