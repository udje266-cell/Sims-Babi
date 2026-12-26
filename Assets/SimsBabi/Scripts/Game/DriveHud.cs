using System.Threading.Tasks;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Au volant : direction à gauche, pédales à droite, vitesse et essence au milieu. Le passager n'a que la porte.</summary>
    public sealed class DriveHud
    {
        const float PadWidth = 440f, PadHeight = 172f, PedalWidth = 176f, PedalHeight = 208f, Bottom = 16f, Gap = 14f, ExitWidth = 210f;
        const float DialWidth = 340f, DialHeight = 128f, BarWidth = 160f;
        const float SignMeters = 32f;
        const string HelpKey = "aide_conduite";

        readonly OnlineClient client;
        readonly GameObject driver, passenger, sign;
        readonly SteeringPad wheel;
        readonly Hold gas, brake;
        readonly Text speed, signText, help;
        readonly Image fuel;
        readonly Gps gps;
        string prepared = "";
        bool isHelped = PlayerPrefs.GetInt(HelpKey, 1) == 1;

        public DriveHud(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            RectTransform root = Ui.Fill(parent, "Au volant");
            driver = root.gameObject;

            wheel = SteeringPad.Add(Ui.Anchored(root, Vector2.zero, new Vector2(Ui.Margin, Bottom), new Vector2(PadWidth, PadHeight), Ui.Panel, "Volant"));
            var corner = new Vector2(1f, 0f);
            Hold Pedal(float x, float height, string label, string icon, Color color)
            {
                RectTransform pedal = Ui.Anchored(root, corner, new Vector2(-Ui.Margin - x, Bottom), new Vector2(PedalWidth, height), color, label);
                Ui.Icon(pedal, new Rect(PedalWidth / 2f - 32f, height / 2f - 58f, 64f, 64f), icon, Ui.On(color));
                Ui.Label(pedal, new Rect(0f, height / 2f + 12f, PedalWidth, 44f), label, Ui.Small, Ui.On(color), TextAnchor.MiddleCenter);
                return Hold.Add(pedal.GetComponent<Graphic>());
            }
            gas = Pedal(0f, PedalHeight, "Accélérer", "rapide", Ui.Accent);
            brake = Pedal(PedalWidth + Gap, PedalHeight * 0.8f, "Freiner", "pause", Ui.Red);

            float above = Bottom + PedalHeight + Gap;
            Ui.Button(Ui.Anchored(root, corner, new Vector2(-Ui.Margin, above), new Vector2(PedalWidth, Ui.Touch), Color.clear, "Klaxon"),
                new Rect(0f, 0f, PedalWidth, Ui.Touch), "Klaxon", Ui.Panel, () => client.Do(ActionKind.Honk), Ui.Small);
            AddExit(root, new Vector2(-Ui.Margin - PedalWidth - Gap, above));

            // Au milieu de l'espace entre le volant et les pédales.
            RectTransform dial = Ui.Anchored(root, new Vector2(0.5f, 0f), new Vector2((PadWidth - 2f * PedalWidth - Gap) / 2f, Bottom), new Vector2(DialWidth, DialHeight), Ui.Panel, "Compteur");
            speed = Ui.Label(dial, new Rect(18f, 8f, 130f, 70f), "0", 58, Color.white, TextAnchor.MiddleCenter);
            Ui.Label(dial, new Rect(18f, 74f, 130f, 40f), "km/h", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Label(dial, new Rect(DialWidth - BarWidth - 22f, 18f, BarWidth, 40f), "Essence", Ui.Small, Ui.Muted);
            var bar = new Rect(DialWidth - BarWidth - 22f, 72f, BarWidth, 12f);
            Ui.Box(dial, bar, new Color(1f, 1f, 1f, 0.2f), "_rond");
            fuel = Ui.Box(dial, bar, Color.white, "_rond");

            RectTransform aid = Ui.Anchored(root, Vector2.zero, new Vector2(Ui.Margin, Bottom + PadHeight + Gap), new Vector2(260f, Ui.Touch), Ui.Panel, "Aide");
            help = Ui.Label(aid, new Rect(0f, 0f, 260f, Ui.Touch), "", Ui.Small, Color.white, TextAnchor.MiddleCenter);
            Ui.MakeClickable(aid.GetComponent<Graphic>(), () =>
            {
                isHelped = !isHelped;
                PlayerPrefs.SetInt(HelpKey, isHelped ? 1 : 0);
                ShowHelp();
            });
            ShowHelp();

            RectTransform next = Ui.Capsule(root, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(420f, 68f), "Sortie");
            sign = next.gameObject;
            Ui.Icon(next, new Rect(26f, 14f, 40f, 40f), "carte", Ui.GoldEdge);
            signText = Ui.Label(next, new Rect(80f, 0f, 324f, 68f), "", Ui.Body);

            RectTransform side = Ui.Fill(parent, "Passager");
            passenger = side.gameObject;
            AddExit(side, new Vector2(-Ui.Margin, 144f));
            gps = new Gps(parent, client);
            driver.SetActive(false);
            passenger.SetActive(false);
        }

        void AddExit(RectTransform parent, Vector2 offset) =>
            Ui.Button(Ui.Anchored(parent, new Vector2(1f, 0f), offset, new Vector2(ExitWidth, Ui.Touch), Color.clear, "Porte"),
                new Rect(0f, 0f, ExitWidth, Ui.Touch), "Descendre", Ui.Panel, () => client.Do(ActionKind.LeaveCar), Ui.Small);

        void ShowHelp() => help.text = isHelped ? "Aide : oui" : "Aide : non";

        /// <summary>Lit les gestes, fait avancer la voiture et met le compteur à jour.</summary>
        public void Tick()
        {
            RemoteCar car = client.MyCar;
            bool isDriver = client.IsDriving, isPassenger = car != null && !isDriver;
            if (driver.activeSelf != isDriver) driver.SetActive(isDriver);
            if (passenger.activeSelf != isPassenger) passenger.SetActive(isPassenger);
            gps.Tick();
            if (!isDriver) return;

            // La jauge n'est connue que du propriétaire ; pour un ami, le serveur coupe le moteur.
            Garage garage = car.Id == client.PlayerId ? client.World.Garage : null;
            bool canRun = garage == null || garage.CanRun;
            CarState state = car.At(client.Now);
            Roads roads = Roads.Of(client.StreetCommuneId);
            float turn = wheel.Value;
            var input = new CarInput
            {
                Pedals = (sbyte)(brake.IsHeld ? -100 : gas.IsHeld ? 100 : 0),
                // Au milieu du volant, le geste est plus fin qu'aux bouts.
                Wheel = isHelped && !wheel.IsHeld ? Drive.Help(state, car.Model, roads) : (sbyte)Mathf.RoundToInt(turn * (0.4f + 0.6f * Mathf.Abs(turn)) * 100f)
            };
            client.DriveCar(input, canRun);

            int kilometers = Mathf.RoundToInt(Mathf.Abs(state.Speed) * 3.6f);
            speed.text = kilometers.ToString();
            speed.color = kilometers > Garage.SpeedLimit ? Ui.Warning : Color.white;
            float left = garage == null ? 1f : Mathf.Clamp01(garage.Fuel / car.Model.Tank);
            fuel.color = Ui.Level(left * 100f);
            fuel.rectTransform.sizeDelta = new Vector2(BarWidth * left, 12f);
            ShowSign(roads, state);
        }

        /// <summary>Annonce la commune où mène la route, assez tôt pour freiner ou tourner.</summary>
        void ShowSign(Roads roads, CarState state)
        {
            RoadExit next = null;
            float nearest = SignMeters;
            MapPoint ahead = CarState.Direction(state.Heading);
            foreach (RoadExit exit in roads.Exits)
            {
                float x = exit.Place.X - state.X, y = exit.Place.Y - state.Y, distance = Mathf.Sqrt(x * x + y * y);
                if (distance >= nearest || x * ahead.X + y * ahead.Y < distance * 0.7f) continue;
                nearest = distance;
                next = exit;
            }
            // Pendant une course, le bandeau du haut dit déjà où aller.
            bool isShown = next != null && client.Trip == null && client.Offer == null;
            if (sign.activeSelf != isShown) sign.SetActive(isShown);
            if (next == null) return;
            signText.text = $"Vers {client.World.City.Find(next.To).Name}";
            if (next.To == prepared) return;
            // Le plan de la commune suivante se calcule avant d'y arriver, sans gêner l'image.
            string coming = prepared = next.To;
            Task.Run(() => Roads.Of(coming));
        }
    }
}
