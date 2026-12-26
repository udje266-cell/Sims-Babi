using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Point d'entrée : crée la partie et tout son affichage au lancement de la scène,
    /// puis relie les clics du joueur au monde.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        /// <summary>Minutes de jeu par seconde réelle, pour chaque vitesse (0 = pause).</summary>
        public static readonly float[] Speeds = { 0f, 1f, 5f, 20f };

        static readonly Color[] ClothesColors =
        {
            new Color(0.95f, 0.5f, 0.15f), new Color(0.15f, 0.45f, 0.75f),
            new Color(0.6f, 0.25f, 0.6f), new Color(0.2f, 0.6f, 0.35f),
        };

        [SerializeField] Material baseMaterial;
        [SerializeField] Camera gameCamera;
        [SerializeField] Light sun;
        [Tooltip("0 = une partie différente à chaque lancement")]
        [SerializeField] int seed;

        readonly List<SimView> simViews = new List<SimView>();
        CameraRig cameraRig;
        Hud hud;

        public World World { get; private set; }
        public BuildMode Build { get; private set; }
        public SimAgent Selected { get; private set; }
        public int SpeedIndex { get; private set; } = 1;

        void Awake()
        {
            var shapes = new Shapes(baseMaterial);
            World = StarterHouse.Create(seed != 0 ? seed : System.Environment.TickCount);

            CreateChild<HouseView>("Maison").Initialize(World, shapes);
            for (int i = 0; i < World.Sims.Count; i++)
            {
                SimView view = CreateChild<SimView>(World.Sims[i].Name);
                view.Initialize(World.Sims[i], shapes, ClothesColors[i % ClothesColors.Length]);
                simViews.Add(view);
            }

            Build = CreateChild<BuildMode>("Construction");
            Build.Initialize(World, shapes);

            cameraRig = gameCamera.gameObject.AddComponent<CameraRig>();
            cameraRig.Initialize(World.Grid.Width, World.Grid.Height);

            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem));
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            Select(World.Sims[0]);
            hud = CreateChild<Hud>("Interface");
            hud.Initialize(this);
        }

        T CreateChild<T>(string childName) where T : Component
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }

        void Update()
        {
            HandleKeyboard();

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            cameraRig.Tick(!overUi);
            HandleMouse(overUi);

            if (!Build.Active)
            {
                // Limité pour qu'un gros ralentissement ne fasse pas sauter des heures de jeu.
                World.Tick(Speeds[SpeedIndex] * Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            }
            UpdateSun();
        }

        void HandleKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.spaceKey.wasPressedThisFrame) SetSpeed(SpeedIndex == 0 ? 1 : 0);
            if (keyboard.digit1Key.wasPressedThisFrame) SetSpeed(1);
            if (keyboard.digit2Key.wasPressedThisFrame) SetSpeed(2);
            if (keyboard.digit3Key.wasPressedThisFrame) SetSpeed(3);
            if (keyboard.bKey.wasPressedThisFrame) ToggleBuild();
            if (keyboard.tabKey.wasPressedThisFrame) SelectNext();
            if (keyboard.escapeKey.wasPressedThisFrame && Build.Active)
            {
                if (Build.Tool != BuildTool.None) Build.SelectTool(BuildTool.None);
                else Build.SetActive(false);
            }
        }

        void HandleMouse(bool overUi)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Ray ray = gameCamera.ScreenPointToRay(mouse.position.ReadValue());

            if (Build.Active)
            {
                Build.Tick(overUi ? null : GroundPoint(ray), mouse.leftButton.wasPressedThisFrame);
                return;
            }

            if (overUi) return;
            if (mouse.leftButton.wasPressedThisFrame) LeftClick(ray);
            else if (mouse.rightButton.wasPressedThisFrame) RightClick(ray);
        }

        void LeftClick(Ray ray)
        {
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                SimView view = hit.collider.GetComponentInParent<SimView>();
                if (view != null)
                {
                    Select(view.Sim);
                    return;
                }
                FurnitureView furniture = hit.collider.GetComponentInParent<FurnitureView>();
                if (furniture != null)
                {
                    Give(SimOrder.Use(furniture.Item));
                    return;
                }
            }

            Vector3? point = GroundPoint(ray);
            if (point == null) return;
            Cell cell = Shapes.ToCell(point.Value);
            if (World.Grid.IsFree(cell)) Give(SimOrder.MoveTo(cell));
        }

        void RightClick(Ray ray)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit)) return;
            SimView view = hit.collider.GetComponentInParent<SimView>();
            if (view != null && view.Sim != Selected) Give(SimOrder.TalkTo(view.Sim));
        }

        void Give(SimOrder order)
        {
            if (!Selected.Command(order)) World.Notify($"{Selected.Name} a déjà trop de choses à faire.");
        }

        static Vector3? GroundPoint(Ray ray)
        {
            var ground = new Plane(Vector3.up, Vector3.zero);
            return ground.Raycast(ray, out float distance) ? ray.GetPoint(distance) : (Vector3?)null;
        }

        public void Select(SimAgent sim)
        {
            Selected = sim;
            foreach (SimView view in simViews) view.SetSelected(view.Sim == sim);
        }

        void SelectNext()
        {
            int index = simViews.FindIndex(view => view.Sim == Selected);
            Select(simViews[(index + 1) % simViews.Count].Sim);
        }

        public void SetSpeed(int index) => SpeedIndex = Mathf.Clamp(index, 0, Speeds.Length - 1);

        public void ToggleBuild() => Build.SetActive(!Build.Active);

        void UpdateSun()
        {
            float hour = World.Clock.HourOfDay;
            // 0 la nuit, 1 en pleine journée, avec une transition à l'aube (6h) et au crépuscule (19h).
            float daylight = Mathf.Clamp01(Mathf.Min((hour - 5f) / 2f, (20f - hour) / 2f));
            float progress = Mathf.InverseLerp(5f, 20f, hour);

            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(35f, 60f, daylight), Mathf.Lerp(-80f, 80f, progress), 0f);
            sun.intensity = Mathf.Lerp(0.25f, 1.3f, daylight);
            sun.color = Color.Lerp(new Color(0.55f, 0.65f, 1f), new Color(1f, 0.95f, 0.85f), daylight);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.2f, 0.23f, 0.36f), new Color(0.55f, 0.56f, 0.6f), daylight);
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = Color.Lerp(new Color(0.05f, 0.07f, 0.16f), new Color(0.55f, 0.78f, 0.92f), daylight);
        }
    }
}
