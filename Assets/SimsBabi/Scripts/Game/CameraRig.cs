using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Dans la rue, un doigt tourne autour du personnage. À la maison, un doigt déplace la vue et deux la tournent.
    /// Deux doigts zooment partout.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        const float MinDistance = 3f, MaxDistance = 18f;
        // En dessous de zéro, on lève les yeux vers les tours : la caméra reste au ras du sol.
        const float MinPitch = -25f, MaxPitch = 60f;
        const float LowestCamera = 0.5f;
        const float CarDistance = 4.6f, CarPitch = 13f, CatchSeconds = 0.6f, JumpMeters = 15f;
        const float DegreesPerScreen = 180f;
        const float HomeMinDistance = 4.5f, HomeMaxDistance = 27f;
        // Plus on s'approche, plus on descend à hauteur d'habitant.
        const float HomeMinPitch = 24f, HomeMaxPitch = 52f;

        const float WideAngle = 42f, InsideAngle = 62f, SpeedAngle = 12f, FastSpeed = 17f, NearDistance = 2.2f, NearPitch = 9f, ShelteredPitch = 5f, PumpPitch = 7f, PumpYaw = 28f, EyeHeight = 0.66f, EyeAhead = 0.12f, InsideClip = 0.08f;
        const float SideLook = 100f, ShakeSeconds = 0.45f;
        const string SightKey = "vue_voiture";

        /// <summary>D'où l'on regarde quand on est en voiture.</summary>
        public enum CarSight { Behind, Near, Inside }

        static CarSight? sight;
        public static CarSight Sight
        {
            get => sight ?? (sight = (CarSight)PlayerPrefs.GetInt(SightKey, 0)).Value;
            private set => PlayerPrefs.SetInt(SightKey, (int)(sight = value));
        }

        public static void NextSight() => Sight = (CarSight)(((int)Sight + 1) % 3);

        /// <summary>Vrai quand la caméra est à la place du joueur : son propre corps ne se dessine pas.</summary>
        public bool IsInside { get; private set; }

        Camera lens;

        /// <summary>Le moment où l'on est monté en voiture, ou 0 à pied.</summary>
        float boardedAt;
        float clip, look, shake, shakeEnd, lookedAt = -LookSeconds;
        /// <summary>À la souris, la vue reste un moment là où on l'a tournée avant de revenir derrière la voiture.</summary>
        const float LookSeconds = 1.2f;
        const float AsideDegrees = 48f;
        float yaw = 12f, pitch = 22f, distance = 8.5f;
        Vector3 target;

        /// <summary>Dans la rue : jusqu'où l'on peut reculer depuis la tête du personnage sans entrer dans un mur (voir StreetView.FreeLength). Null ailleurs.</summary>
        public System.Func<Vector3, Vector3, float> Room { get; set; }

        /// <summary>Le recul vraiment pris : court d'un coup devant un mur, puis long peu à peu.</summary>
        float reach = MaxDistance;
        const float WallGap = 0.3f, ClosestReach = 0.9f, ReachSpeed = 2.5f;

        public Vector3 Target => target;
        public Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        void Awake()
        {
            lens = GetComponent<Camera>();
            clip = lens.nearClipPlane;
        }

        /// <summary>Hors de la voiture, la caméra retrouve son objectif.</summary>
        public void LeaveCar()
        {
            boardedAt = 0f;
            if (!IsInside && Mathf.Approximately(lens.fieldOfView, WideAngle)) return;
            IsInside = false;
            look = 0f;
            lens.fieldOfView = WideAngle;
            lens.nearClipPlane = clip;
        }

        /// <summary>Un choc secoue l'image, d'autant plus qu'il est fort.</summary>
        public void Shake(float shock)
        {
            if (shock < 1.2f) return;
            shake = Mathf.Clamp(shock * 0.03f, 0.04f, 0.28f);
            shakeEnd = Time.time + ShakeSeconds;
        }

        /// <summary>Le tremblement du moment : un choc, ou une piste en terre.</summary>
        Vector3 Trembling(float speed, bool isRough)
        {
            float left = Mathf.Max(0f, shakeEnd - Time.time) / ShakeSeconds, amount = shake * left * left + (isRough ? Mathf.Clamp01(Mathf.Abs(speed) / 6f) * 0.018f : 0f);
            if (amount <= 0f) return Vector3.zero;
            float beat = Time.time * 17f;
            return new Vector3(Mathf.PerlinNoise(beat, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, beat) - 0.5f, 0f) * 2f * amount;
        }

        /// <summary>Depuis le siège : on voit le volant, le tableau de bord et la route. Un doigt tourne la tête.</summary>
        void Sit(Transform seat, CarView car, Gestures gestures, bool isRough)
        {
            IsInside = true;
            look = gestures.Dragging || gestures.Look.sqrMagnitude > 0f ? Mathf.Clamp(look + (gestures.Drag.x + gestures.Look.x) / Screen.height * DegreesPerScreen, -SideLook, SideLook)
                : gestures.Held && gestures.Started ? look : Mathf.Lerp(look, 0f, 1f - Mathf.Exp(-5f * Time.deltaTime));
            Quaternion facing = car.Frame;
            // On regarde un peu dans le virage, comme un vrai conducteur.
            Quaternion head = facing * Quaternion.Euler(4f, look + car.State.Wheel * 0.07f, 0f);
            Vector3 eye = seat.position + facing * new Vector3(0f, EyeHeight, EyeAhead);
            transform.SetPositionAndRotation(eye + head * Trembling(car.State.Speed, isRough) * 0.5f, head);
            target = car.transform.position;
            yaw = car.State.Heading;
            pitch = CarPitch;
        }

        /// <param name="isCut">On change de plan : le recul est pris tout de suite. Sinon, devant un mur, il se reprend peu à peu, d'image en image.</param>
        public void LookAt(Vector3 newTarget, float newYaw, float newPitch, float newDistance, bool isCut = false)
        {
            if (isCut) reach = float.MaxValue;
            target = newTarget;
            yaw = newYaw;
            pitch = newPitch;
            distance = newDistance;
            Apply();
        }

        /// <summary>Glisse vers un point de la maison, sans changer ni l'angle ni le recul.</summary>
        public void GlideTo(Vector3 place) => target = Vector3.Lerp(target, place, 1f - Mathf.Exp(-6f * Time.deltaTime));

        /// <param name="aside">De -1 à 1, le joystick poussé sur le côté : la vue tourne doucement avec le personnage.</param>
        public void Follow(Vector3 newTarget, Gestures gestures, float aside = 0f)
        {
            if (!gestures.Dragging) yaw += aside * AsideDegrees * Time.deltaTime;
            // Un autre étage : on y est d'un coup, sans traverser le vide entre les deux.
            target = (newTarget - target).magnitude > JumpMeters ? newTarget : Vector3.Lerp(target, newTarget, 1f - Mathf.Exp(-8f * Time.deltaTime));
            Vector2 drag = gestures.Drag + gestures.Look;
            yaw += drag.x / Screen.height * DegreesPerScreen + gestures.Twist;
            pitch = Mathf.Clamp(pitch - drag.y / Screen.height * DegreesPerScreen * 0.5f, MinPitch, MaxPitch);
            distance = Mathf.Clamp(distance / gestures.Pinch, MinDistance, MaxDistance);
            Apply();
        }

        /// <summary>Derrière la voiture. Un doigt regarde ailleurs ; la caméra revient quand on le lève.</summary>
        /// <param name="seat">Le siège du joueur, ou null si le modèle n'en a pas.</param>
        /// <param name="station">La station dont on est tout près, à l'allure du pas, ou null. Son toit cache tout : on reste bas, et à l'arrêt on regarde depuis la route.</param>
        public void FollowCar(CarView car, Transform seat, Gestures gestures, StreetProp station)
        {
            Vector3 newTarget = car.transform.position;
            // En dérapage, on regarde vers où l'on va, pas vers où pointe le capot.
            float heading = car.State.Heading + car.State.Slide * 0.6f, speed = car.State.Speed, halfLength = car.Car.Model.HalfLength;
            bool isRough = car.Under != Ground.Tarmac && car.Under != Ground.Paving, isSeated = Sight == CarSight.Inside && seat != null;
            // Le champ s'ouvre avec la vitesse : c'est lui qui donne la sensation d'aller vite.
            float angle = (isSeated ? InsideAngle : WideAngle) + SpeedAngle * Mathf.Clamp01(Mathf.Abs(speed) / FastSpeed);
            lens.fieldOfView = isSeated != IsInside ? angle : Mathf.Lerp(lens.fieldOfView, angle, 1f - Mathf.Exp(-3f * Time.deltaTime));
            lens.nearClipPlane = isSeated ? InsideClip : clip;
            if (isSeated)
            {
                Sit(seat, car, gestures, isRough);
                return;
            }
            IsInside = false;
            bool isSheltered = station != null, isServed = isSheltered && Mathf.Abs(speed) <= Stations.StoppedSpeed;
            bool isNear = Sight == CarSight.Near || isSheltered;
            if (isServed) heading = station.Yaw + PumpYaw;
            float rest = isServed ? PumpPitch : isSheltered ? ShelteredPitch : isNear ? NearPitch : CarPitch;
            // Plus vite, on recule un peu : la route se voit de plus loin.
            float wanted = (isNear ? NearDistance : CarDistance) + halfLength * 1.05f + Mathf.Abs(speed) * 0.16f;
            // Une autre commune : on y est d'un coup, sans traverser le décor.
            // Ensuite elle est tenue à la voiture : un suivi élastique la faisait trembler à l'écran.
            if (boardedAt == 0f) boardedAt = Time.time;
            bool isCaught = Time.time > boardedAt + CatchSeconds || (newTarget - target).magnitude > JumpMeters;
            target = isCaught ? newTarget : Vector3.Lerp(target, newTarget, 1f - Mathf.Exp(-14f * Time.deltaTime));
            if (gestures.Look.sqrMagnitude > 0f) lookedAt = Time.time;
            if (gestures.Dragging || gestures.Look.sqrMagnitude > 0f)
            {
                Vector2 drag = gestures.Drag + gestures.Look;
                yaw += drag.x / Screen.height * DegreesPerScreen;
                pitch = Mathf.Clamp(pitch - drag.y / Screen.height * DegreesPerScreen * 0.5f, MinPitch, MaxPitch);
            }
            else if ((!gestures.Held || !gestures.Started) && Time.time > lookedAt + LookSeconds)
            {
                float ease = 1f - Mathf.Exp(-5.5f * Time.deltaTime);
                yaw = Mathf.LerpAngle(yaw, heading, ease);
                pitch = Mathf.Lerp(pitch, rest, ease);
            }
            distance = Mathf.Lerp(distance, wanted, 1f - Mathf.Exp(-3f * Time.deltaTime));
            Apply();
            transform.position += transform.rotation * Trembling(speed, isRough);
        }

        /// <param name="limits">Coin opposé du terrain ; l'autre est à l'origine.</param>
        /// <param name="canPan">Faux pendant qu'on déplace un meuble au doigt.</param>
        public void Pan(Gestures gestures, Vector2 limits, bool canPan, float left = 0f)
        {
            if (canPan)
            {
                // Le sol suit le doigt : largeur visible à cette distance, rapportée aux pixels.
                float metersPerPixel = 2f * distance * Mathf.Tan(lens.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
                var move = new Vector3(-gestures.Drag.x, 0f, -gestures.Drag.y / Mathf.Sin(pitch * Mathf.Deg2Rad));
                target += Quaternion.Euler(0f, yaw, 0f) * move * metersPerPixel;
                // Au clavier, la vue glisse, plus vite de loin.
                Vector2 keys = Desk.Way;
                target += Quaternion.Euler(0f, yaw, 0f) * new Vector3(keys.x, 0f, keys.y) * (distance * 0.9f * Time.deltaTime);
            }
            target = new Vector3(Mathf.Clamp(target.x, -1f - left, limits.x + 1f), 0f, Mathf.Clamp(target.z, -3f, limits.y + 1f));
            yaw += gestures.Twist - gestures.Look.x * 0.25f;
            distance = Mathf.Clamp(distance / gestures.Pinch, HomeMinDistance, HomeMaxDistance);
            pitch = Mathf.Lerp(HomeMinPitch, HomeMaxPitch, Mathf.InverseLerp(HomeMinDistance, HomeMaxDistance * 0.8f, distance));
            Apply();
        }

        void Apply()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 position = target + Vector3.up * 1.2f - rotation * Vector3.forward * distance;
            position.y = Mathf.Max(position.y, LowestCamera);
            if (Room != null)
            {
                Vector3 head = target + Vector3.up * 1.2f, back = position - head;
                float wanted = back.magnitude, free = Mathf.Max(Mathf.Min(ClosestReach, wanted), Room(head, position) - WallGap);
                reach = free < reach ? free : Mathf.Lerp(reach, free, 1f - Mathf.Exp(-ReachSpeed * Time.deltaTime));
                if (reach < wanted && wanted > 0.01f) position = head + back * (reach / wanted);
            }
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Le monde a tourné et glissé sous la caméra, en passant d'une commune à l'autre : elle garde la même vue.</summary>
        public void Rebase(Quaternion turn, Vector3 shift, float degrees)
        {
            target = turn * target + shift;
            yaw += degrees;
            transform.SetPositionAndRotation(turn * transform.position + shift, turn * transform.rotation);
        }
    }
}
