using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Une voiture de la rue, à la couleur de son propriétaire. Elle s'incline dans les virages et au freinage.</summary>
    public sealed class CarView : MonoBehaviour
    {
        const float MotoLeanDegrees = 22f, LeanDegrees = 2.2f, PitchDegrees = 1.6f, Softness = 7f, HornSeconds = 0.5f;
        const float WheelBase = 2.5f, MaxSteer = 32f, WheelTurns = 5f, BrakingRate = -2.5f;
        const float LampRange = 22f, LampAngle = 62f;

        /// <summary>Places du modèle, dans l'ordre de RemotePlayer.CarSeat.</summary>
        static readonly string[] SeatNames = { "place_conducteur", "place_avant", "place_arriere_gauche", "place_arriere_droite" };
        const int MiddleSeat = 4;

        /// <summary>La portière de chaque place ; au milieu, on passe par la gauche. Deux portes seulement : l'arrière passe par l'avant.</summary>
        static readonly string[] DoorNames = { "porte_avant_gauche", "porte_avant_droite", "porte_arriere_gauche", "porte_arriere_droite", "porte_arriere_gauche" };
        const float DoorDegrees = 62f, DoorSeconds = 0.28f, DoorStays = 0.8f, TrunkDegrees = 76f, TailgateDegrees = 84f, TrunkSeconds = 0.6f, BesideMeters = 0.45f, ElbowRoom = 0.05f;

        sealed class Door
        {
            public Transform Hinge;
            public float Side, Open, Until = -1f;
        }

        readonly Dictionary<string, Door> doors = new Dictionary<string, Door>();
        Transform trunk;
        bool isTailgate;
        float trunkOpen;
        const string PillionName = "place_arriere", HandlebarName = "guidon";
        static readonly Color TailOff = new Color(0.35f, 0.02f, 0.02f), TailOn = new Color(1f, 0.12f, 0.08f);

        readonly List<Material> paints = new List<Material>();
        readonly List<Transform> wheels = new List<Transform>(), steering = new List<Transform>();
        readonly Transform[] seats = new Transform[SeatNames.Length + 1];
        Material tail;
        Shapes shapes;
        Transform body;
        Light lamp;
        AudioSource horn;
        /// <summary>Rampe et sirène, ou null si ce n'est ni la police ni une ambulance.</summary>
        SirenView siren;
        string shownModel = "";
        int shownColor = -1;
        float lean, pitch, lastHeading, lastSpeed, rolled, steer;
        bool isBraking;
        /// <summary>Le moteur, les roues et les pneus, à l'oreille.</summary>
        CarSound sound;
        bool wasOn;
        /// <summary>Effort demandé au moteur, de 0 à 1, deviné d'après la vitesse.</summary>
        float effort;
        public Gearbox Gears { get; } = new Gearbox();

        /// <summary>Ce que l'on demande aux pneus dans ce virage : ils glissent à partir de 1.</summary>
        public float TyreLoad { get; private set; }
        public Ground Under { get; private set; }

        /// <summary>Quelqu'un tient le volant.</summary>
        public bool HasDriver { get; set; }
        bool HasSiren => Car.Model.IsPolice || Car.Model == CarModel.Ambulance;

        public RemoteCar Car { get; private set; }
        public CarState State { get; private set; }

        public void Initialize(RemoteCar car, string communeId, Shapes sharedShapes)
        {
            shapes = sharedShapes;
            var lights = new GameObject("Phares");
            lights.transform.SetParent(transform, false);
            lights.transform.localPosition = new Vector3(0f, 0.8f, car.Model.HalfLength);
            lights.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            lamp = lights.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.range = LampRange;
            lamp.spotAngle = LampAngle;
            lamp.intensity = 3f;
            lamp.color = new Color(1f, 0.95f, 0.8f);
            lamp.enabled = false;
            sound = gameObject.AddComponent<CarSound>();
            Refresh(car, communeId);
            State = car.At(0);
            lastHeading = State.Heading;
        }

        /// <summary>Le serveur renvoie un nouvel objet à chaque reconnexion : la voiture dessinée, elle, reste.</summary>
        public void Refresh(RemoteCar car, string communeId)
        {
            Car = car;
            string file = WoroWoro.Repaint(communeId, car.Model.File);
            if (file != shownModel)
            {
                if (body != null) Destroy(body.gameObject);
                // Les objets du jeu regardent vers -Z, la voiture avance vers +Z.
                body = null;
                shownModel = file;
                wheels.Clear();
                steering.Clear();
                doors.Clear();
                trunk = null;
                trunkOpen = 0f;
                System.Array.Clear(seats, 0, seats.Length);
                tail = null;
                siren = null;
                body = shapes.AddModel(transform, file, Vector3.zero, 180f, model =>
                {
                    body = model.transform;
                    shownColor = -1;
                    FindParts(body);
                    AddMiddle();
                    siren = HasSiren ? new GameObject("Sirène").AddComponent<SirenView>() : null;
                    if (siren != null) siren.Initialize(body, shapes, Car.Model == CarModel.Ambulance);
                    ShowColor();
                }).transform;
                return;
            }
            ShowColor();
        }

        void ShowColor()
        {
            if (Car.Color == shownColor) return;
            // La couleur d'une voiture de police ou d'une ambulance ne dit que l'état de sa sirène.
            bool isPainted = shownColor >= 0 && HasSiren;
            shownColor = Car.Color;
            if (isPainted) return;
            // Un taxi, un gbaka, un woro-woro et une ambulance gardent la livrée de leur modèle.
            Paint(Car.Model.IsPolice ? Color.white : Car.Model.IsPassing || Car.Model.IsWork ? (Color?)null : CarMenu.PaintOf(Car.Model, Car.Color));
        }

        /// <summary>Repeint la carrosserie, et garde les feux à part pour les allumer au freinage.</summary>
        void Paint(Color? color)
        {
            Material coat = null, doors = null, letters = null, outline = null;
            tail = null;
            ClearPaint();
            foreach (Renderer part in body.gameObject.GetComponentsInChildren<Renderer>())
            {
                Material[] skins = part.sharedMaterials;
                for (int i = 0; i < skins.Length; i++)
                {
                    if (skins[i] == null) continue;
                    if (skins[i].name == Shapes.OutlineName)
                    {
                        if (color.HasValue) skins[i] = outline = outline != null ? outline : Copy(skins[i], color.Value);
                    }
                    else if (Car.Model.IsPolice && part.name.StartsWith("porte_") && skins[i].name.StartsWith("Peinture")) skins[i] = doors = doors != null ? doors : Copy(skins[i], SirenView.Doors);
                    else if (color.HasValue && skins[i].name.StartsWith("Peinture")) skins[i] = coat = coat != null ? coat : Copy(skins[i], color.Value);
                    else if (color.HasValue && skins[i].name.StartsWith("Lettrage")) skins[i] = letters = letters != null ? letters : Copy(skins[i], Shapes.LetteringOn(color.Value));
                    else if (skins[i].name.StartsWith("Feu")) skins[i] = tail = tail != null ? tail : Copy(skins[i], TailOff);
                }
                part.sharedMaterials = skins;
            }
        }

        /// <summary>Repeint la carrosserie d'une voiture à l'arrêt, hors de la rue. Les matières créées s'ajoutent à « paints », à détruire avec elle.</summary>
        public static void PaintBody(GameObject model, Color color, List<Material> paints)
        {
            var copies = new Dictionary<Material, Material>();
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                Material[] skins = part.sharedMaterials;
                for (int i = 0; i < skins.Length; i++)
                {
                    if (skins[i] == null) continue;
                    bool isLettering = skins[i].name.StartsWith("Lettrage");
                    if (!isLettering && skins[i].name != Shapes.OutlineName && !skins[i].name.StartsWith("Peinture")) continue;
                    if (!copies.TryGetValue(skins[i], out Material copy))
                    {
                        copies.Add(skins[i], copy = new Material(skins[i]));
                        Tint(copy, isLettering ? Shapes.LetteringOn(color) : color);
                        paints.Add(copy);
                    }
                    skins[i] = copy;
                }
                part.sharedMaterials = skins;
            }
        }

        /// <summary>Une copie propre à cette voiture : les autres gardent leur couleur.</summary>
        Material Copy(Material source, Color color)
        {
            var copy = new Material(source);
            Tint(copy, color);
            paints.Add(copy);
            return copy;
        }

        /// <summary>Les matériaux des fichiers glTF ont leur propre nom de couleur.</summary>
        static void Tint(Material material, Color color)
        {
            if (material.HasProperty("baseColorFactor")) material.SetColor("baseColorFactor", color);
            else material.color = color;
        }

        void ClearPaint()
        {
            foreach (Material paint in paints) Destroy(paint);
            paints.Clear();
        }

        /// <summary>Retrouve les roues, le volant et les places, dans chaque version du modèle.</summary>
        void FindParts(Transform parent)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform part = parent.GetChild(i);
                string partName = part.name;
                if (partName.StartsWith("roue_")) wheels.Add(part);
                else if (partName == "volant" || partName == HandlebarName) steering.Add(part);
                else if (partName.StartsWith("porte_") && !doors.ContainsKey(partName)) doors.Add(partName, new Door { Hinge = part, Side = Mathf.Sign(part.localPosition.x) });
                else if (partName.StartsWith("coffre") && trunk == null)
                {
                    trunk = part;
                    isTailgate = partName == "coffre_bas";
                }
                int seat = partName == PillionName ? 1 : System.Array.IndexOf(SeatNames, partName);
                if (seat >= 0 && seats[seat] == null) seats[seat] = part;
                FindParts(part);
            }
        }

        /// <summary>Le sens de la carrosserie, penchée comme elle : l'avant est devant.</summary>
        public Quaternion Frame => body.rotation * Quaternion.Euler(0f, 180f, 0f);

        /// <summary>Le décor a tourné autour d'elle en changeant de commune : elle ne s'est pas penchée pour autant.</summary>
        public void Turn(float degrees) => lastHeading = Drive.Turn(lastHeading, degrees);

        /// <summary>Cinq places : une de plus au milieu de la banquette, et les deux autres se serrent un peu vers les portières.</summary>
        void AddMiddle()
        {
            Transform left = seats[2], right = seats[3];
            if (Car.Model.Seats <= MiddleSeat || left == null || right == null) return;
            var middle = new GameObject("place_arriere_milieu").transform;
            middle.SetParent(left.parent, false);
            middle.localPosition = (left.localPosition + right.localPosition) / 2f;
            middle.localRotation = left.localRotation;
            seats[MiddleSeat] = middle;
            left.localPosition += Vector3.right * (Mathf.Sign(left.localPosition.x) * ElbowRoom);
            right.localPosition += Vector3.right * (Mathf.Sign(right.localPosition.x) * ElbowRoom);
        }

        public bool HasDoors => doors.Count > 0;

        Door DoorOf(int seat) => seat < DoorNames.Length && (doors.TryGetValue(DoorNames[seat], out Door door) || doors.TryGetValue(DoorNames[seat % 2], out door)) ? door : null;

        /// <summary>Ouvre la portière de cette place ; elle se referme toute seule. Faux si le véhicule n'en a pas.</summary>
        public bool Swing(int seat)
        {
            Door door = DoorOf(seat);
            if (door == null) return false;
            door.Until = Time.time + DoorStays;
            return true;
        }

        /// <summary>Là où l'on se tient, au sol, devant la portière ouverte.</summary>
        public Vector3 BesideOf(int seat)
        {
            Transform cushion = SeatOf(seat);
            if (cushion == null) return transform.position;
            Vector3 place = transform.InverseTransformPoint(cushion.position);
            float side = seat == 1 || seat == 3 ? 1f : -1f;
            return transform.TransformPoint(new Vector3(side * (Car.Model.HalfWidth + BesideMeters), 0f, place.z));
        }

        void MoveDoors(float seconds)
        {
            foreach (Door door in doors.Values)
            {
                bool isWanted = Time.time < door.Until;
                float before = door.Open;
                door.Open = Mathf.MoveTowards(before, isWanted ? 1f : 0f, seconds / DoorSeconds);
                if (door.Open == before) continue;
                door.Hinge.localRotation = Quaternion.Euler(0f, door.Side * DoorDegrees * Mathf.SmoothStep(0f, 1f, door.Open), 0f);
                if (door.Open == 0f) Slam();
            }
            if (trunk == null) return;
            float was = trunkOpen;
            trunkOpen = Mathf.MoveTowards(was, Car.IsTrunkOpen ? 1f : 0f, seconds / TrunkSeconds);
            if (trunkOpen == was) return;
            trunk.localRotation = Quaternion.Euler(Mathf.SmoothStep(0f, 1f, trunkOpen) * (isTailgate ? TailgateDegrees : -TrunkDegrees), 0f, 0f);
            if (trunkOpen == 0f) Slam();
        }

        /// <summary>Le coussin d'une place, ou null si le modèle ne l'a pas.</summary>
        public Transform SeatOf(int seat) => seat < seats.Length ? seats[seat] : null;

        void OnDestroy() => ClearPaint();

        /// <param name="isInside">On la voit depuis le siège : tout s'entend plus étouffé.</param>
        /// <param name="ear">Là où l'on écoute.</param>
        public void Tick(double now, bool isDark, Roads roads, bool isInside, Vector3 ear)
        {
            State = Car.At(now);
            transform.localPosition = new Vector3(State.X, Footing.Step(transform.localPosition.y, State.X, State.Y), State.Y);
            transform.localRotation = Quaternion.Euler(0f, State.Heading, 0f);

            float seconds = Mathf.Max(Time.deltaTime, 0.001f), ease = 1f - Mathf.Exp(-Softness * seconds);
            float turning = Drive.Between(lastHeading, State.Heading) / seconds, pushing = (State.Speed - lastSpeed) / seconds;
            lean = Mathf.Lerp(lean, Mathf.Clamp(turning * State.Speed / 300f, -1f, 1f), ease);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(-pushing / 8f, -1f, 1f), ease);
            lastHeading = State.Heading;
            lastSpeed = State.Speed;
            // Une voiture penche vers l'extérieur du virage, une moto vers l'intérieur.
            float roll = Car.Model.IsMoto ? -lean * MotoLeanDegrees : lean * LeanDegrees;
            body.localRotation = Quaternion.Euler(pitch * PitchDegrees, 0f, roll) * Quaternion.Euler(0f, 180f, 0f);

            TurnWheels(turning, seconds, ease);
            MoveDoors(Time.deltaTime);
            Under = roads.GroundAt(State.X, State.Y);
            TyreLoad = Drive.TyreLoad(State, Car.Model, roads, Car.IsMine);
            effort = Mathf.Lerp(effort, Mathf.Clamp01(pushing / 2.5f), ease);
            Gears.Tick(Car.Model, State.Speed, effort);
            bool isOn = HasDriver || Mathf.Abs(State.Speed) > 0.3f;
            if (isOn && !wasOn && Car.IsMine) sound.Ignite();
            wasOn = isOn;
            sound.Tick(Car.Model, Gears, State, isOn, effort, TyreLoad, Under, isInside, ear);
            if (siren != null) siren.Tick(Car.Color == RemoteCar.SirenOn);
            bool brakes = pushing < BrakingRate || isBraking && pushing < 0f;
            if (brakes != isBraking && tail != null) Tint(tail, brakes ? TailOn : TailOff);
            isBraking = brakes;

            // Une voiture garée n'éclaire pas : un téléphone ne dessine que quelques lampes à la fois.
            bool isLit = isDark && (Car.IsMine || Mathf.Abs(State.Speed) > 0.5f);
            if (lamp.enabled != isLit) lamp.enabled = isLit;
        }

        /// <summary>Les roues suivent la route ; celles de devant et le volant montrent le virage.</summary>
        void TurnWheels(float turning, float seconds, float ease)
        {
            float wanted = Mathf.Abs(State.Speed) < 0.5f ? 0f : Mathf.Atan2(turning * Mathf.Deg2Rad * WheelBase, State.Speed) * Mathf.Rad2Deg;
            // En marche arrière, l'angle se lit à l'envers.
            if (State.Speed < 0f) wanted = wanted > 0f ? wanted - 180f : wanted + 180f;
            steer = Mathf.Lerp(steer, Mathf.Clamp(wanted, -MaxSteer, MaxSteer), ease);
            rolled += State.Speed * seconds;
            foreach (Transform wheel in wheels)
            {
                float radius = Mathf.Max(0.2f, wheel.localPosition.y), angle = -rolled / radius * Mathf.Rad2Deg % 360f;
                wheel.localRotation = Quaternion.Euler(0f, wheel.name.StartsWith("roue_avant") ? steer : 0f, 0f) * Quaternion.Euler(angle, 0f, 0f);
            }
            foreach (Transform rim in steering)
                rim.localRotation = Car.Model.IsMoto ? Quaternion.Euler(0f, steer, 0f) : Quaternion.AngleAxis(steer * WheelTurns, new Vector3(0f, 0.42f, 0.91f));
        }

        public void Hit(float shock) => sound.Hit(shock);

        public void Pump(bool isOn) => sound.Pump(isOn);

        /// <summary>Une portière qui claque.</summary>
        public void Slam() => sound.Play("portiere", 0.8f);

        /// <summary>Un klaxon à deux notes, fabriqué une fois.</summary>
        public void Honk()
        {
            if (horn == null)
            {
                horn = gameObject.AddComponent<AudioSource>();
                horn.spatialBlend = 1f;
                horn.maxDistance = 60f;
                horn.clip = MakeHorn();
            }
            horn.Play();
        }

        static AudioClip shared;

        static AudioClip MakeHorn()
        {
            if (shared != null) return shared;
            const int rate = 22050;
            var samples = new float[(int)(rate * HornSeconds)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate, edge = Mathf.Min(1f, Mathf.Min(time, HornSeconds - time) * 40f);
                float Note(float pitchHz) => Mathf.Sin(time * pitchHz * 2f * Mathf.PI) + 0.4f * Mathf.Sin(time * pitchHz * 4f * Mathf.PI);
                samples[i] = (Note(420f) + Note(528f)) * 0.18f * edge;
            }
            shared = AudioClip.Create("Klaxon", samples.Length, 1, rate, false);
            shared.SetData(samples, 0);
            return shared;
        }

        public bool IsHit(Ray ray, out float distance)
        {
            var bounds = new Bounds(transform.position + Vector3.up * 0.8f, new Vector3(3f, 1.6f, 3f));
            return bounds.IntersectRay(ray, out distance);
        }
    }
}
