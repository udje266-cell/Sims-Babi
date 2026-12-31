using System;
using System.Threading.Tasks;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Au volant : direction à gauche, pédales à droite, vitesse et essence au milieu, ou la conduite automatique jusqu'à l'arrivée du GPS. Le passager n'a que la porte.</summary>
    public sealed class DriveHud
    {
        const float PadWidth = 440f, PadHeight = 172f, PedalWidth = 176f, PedalHeight = 208f, Bottom = 16f, Gap = 14f, ExitWidth = 210f;
        const float DialWidth = 372f, DialHeight = 128f, BarWidth = 160f, SwitchWidth = 212f;
        const float SignMeters = 32f, MovedMeters = 2f;
        static readonly Color Green = new Color(0.14f, 0.65f, 0.35f);
        const string HelpKey = "aide_conduite";

        readonly OnlineClient client;
        readonly GameObject driver, passenger, sign, light;
        readonly SteeringPad wheel;
        readonly Hold gas, brake;
        readonly Text speed, signText, help, autoText, lightText;
        readonly Image fuel, lightLamp;
        readonly Graphic autoButton;
        readonly Gps gps;

        /// <summary>La carte et le trajet, qui servent aussi à pied.</summary>
        public Gps Gps => gps;
        string prepared = "";
        CarModel shown;
        /// <summary>La conduite automatique, ou null sans trajet.</summary>
        Pilot auto;

        /// <summary>Le trajet du GPS que suit la conduite automatique.</summary>
        MapPoint[] followed;
        bool isAuto;
        bool isHelped = PlayerPrefs.GetInt(HelpKey, 1) == 1;

        const float TurnSignMeters = 24f, LowTank = 0.15f, TurnRetrySeconds = 2f;

        readonly PumpPanel pump;
        public bool IsPumping => pump.IsPumping;

        /// <summary>L'entrée de quartier annoncée, et celle où le joueur a dit de tourner.</summary>
        readonly GameObject turn;
        readonly Text turnText;
        readonly Graphic turnFace;
        Turning ahead;
        string turningTo = "";
        float nextTurn;
        bool isWarned;

        /// <summary>Le compte-tours et le rapport : pour l'œil et l'oreille, la conduite n'en dépend pas.</summary>
        readonly Gearbox gears = new Gearbox();
        readonly Text gearText;
        readonly Image revs;
        float shock;

        public float TakeShock()
        {
            float last = shock;
            shock = 0f;
            return last;
        }

        public DriveHud(RectTransform parent, OnlineClient client, AreaMenu areas, DutyGoal goal)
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
            float right = DialWidth - BarWidth - 22f;
            var turns = new Rect(right, 26f, BarWidth, 12f);
            Ui.Box(dial, turns, new Color(1f, 1f, 1f, 0.2f), "_rond");
            revs = Ui.Box(dial, turns, Color.white, "_rond");
            gearText = Ui.Label(dial, new Rect(right - 46f, 8f, 40f, 48f), "N", Ui.Body, Color.white, TextAnchor.MiddleCenter);
            Ui.Icon(dial, new Rect(right - 42f, 70f, 32f, 32f), "gaz", Ui.Muted);
            var bar = new Rect(right, 80f, BarWidth, 12f);
            Ui.Box(dial, bar, new Color(1f, 1f, 1f, 0.2f), "_rond");
            fuel = Ui.Box(dial, bar, Color.white, "_rond");

            // Toucher le compteur mène à la station la plus proche.
            Ui.MakeClickable(dial.GetComponent<Graphic>(), () =>
            {
                if (!gps.GoToPump()) client.World.Notify("Pas de station dans cette rue.");
            });
            pump = new PumpPanel(root, client);

            RectTransform lamp = Ui.Capsule(root, new Vector2(0.5f, 0f), new Vector2((PadWidth - 2f * PedalWidth - Gap) / 2f, Bottom + DialHeight + Gap), new Vector2(230f, 60f), "Feu");
            light = lamp.gameObject;
            lightLamp = Ui.Box(lamp, new Rect(20f, 15f, 30f, 30f), Color.white, "_rond");
            lightText = Ui.Label(lamp, new Rect(64f, 0f, 156f, 60f), "", Ui.Small);
            light.SetActive(false);

            Graphic Switch(float x, string name, out Text label, Action onClick)
            {
                RectTransform box = Ui.Anchored(root, Vector2.zero, new Vector2(Ui.Margin + x, Bottom + PadHeight + Gap), new Vector2(SwitchWidth, Ui.Touch), Ui.Panel, name);
                label = Ui.Label(box, new Rect(0f, 0f, SwitchWidth, Ui.Touch), "", Ui.Small, Color.white, TextAnchor.MiddleCenter);
                var button = box.GetComponent<Graphic>();
                Ui.MakeClickable(button, onClick);
                return button;
            }
            autoButton = Switch(SwitchWidth + Gap, "Auto", out autoText, () => SetAuto(!isAuto));
            Switch(2f * (SwitchWidth + Gap), "Vue", out Text sight, CameraRig.NextSight);
            sight.text = "Vue";
            Switch(0f, "Aide", out help, () =>
            {
                isHelped = !isHelped;
                PlayerPrefs.SetInt(HelpKey, isHelped ? 1 : 0);
                ShowHelp();
            });
            ShowHelp();

            RectTransform next = Ui.Capsule(root, new Vector2(0.5f, 1f), new Vector2(0f, Ui.Width < 1500f ? -228f : -16f), new Vector2(420f, 68f), "Sortie");
            sign = next.gameObject;
            Ui.Icon(next, new Rect(26f, 14f, 40f, 40f), "carte", Ui.GoldEdge);
            signText = Ui.Label(next, new Rect(80f, 0f, 324f, 68f), "", Ui.Body);

            RectTransform way = Ui.Anchored(root, new Vector2(0.5f, 1f), new Vector2(0f, (Ui.Width < 1500f ? -228f : -16f) - 82f), new Vector2(520f, Ui.Touch), Ui.Panel, "Tourner");
            turn = way.gameObject;
            turnFace = way.GetComponent<Graphic>();
            Ui.Icon(way, new Rect(26f, 26f, 40f, 40f), "maison", Ui.GoldEdge);
            turnText = Ui.Label(way, new Rect(80f, 0f, 424f, Ui.Touch), "", Ui.Small);
            Ui.MakeClickable(turnFace, () => turningTo = ahead == null || turningTo == ahead.Area.Id ? "" : ahead.Area.Id);
            turn.SetActive(false);

            RectTransform side = Ui.Fill(parent, "Passager");
            passenger = side.gameObject;
            AddExit(side, new Vector2(-Ui.Margin, 144f));
            AddSight(side, 144f + Ui.Touch + Gap);
            gps = new Gps(parent, client, areas, goal);
            SetAuto(false);
            driver.SetActive(false);
            passenger.SetActive(false);
        }

        void AddExit(RectTransform parent, Vector2 offset) =>
            Ui.Button(Ui.Anchored(parent, new Vector2(1f, 0f), offset, new Vector2(ExitWidth, Ui.Touch), Color.clear, "Porte"),
                new Rect(0f, 0f, ExitWidth, Ui.Touch), "Descendre", Ui.Panel, () => client.Do(ActionKind.LeaveCar), Ui.Small);

        /// <summary>Change de vue : derrière, tout près, ou depuis le siège.</summary>
        static void AddSight(RectTransform parent, float bottom) =>
            Ui.Button(Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, bottom), new Vector2(PedalWidth, Ui.Touch), Color.clear, "Vue"),
                new Rect(0f, 0f, PedalWidth, Ui.Touch), "Vue", Ui.Panel, CameraRig.NextSight, Ui.Small);

        void ShowHelp() => help.text = isHelped ? "Aide : oui" : "Aide : non";

        void SetAuto(bool isOn)
        {
            isAuto = isOn;
            followed = null;
            auto = null;
            autoButton.color = Daylight.Surface(autoButton.transform.parent, isOn ? Ui.Accent : Ui.Panel);
            autoText.color = Daylight.Writing(autoButton.transform, Color.white);
            autoText.text = isOn ? "Auto : oui" : "Auto : non";
            // Sans destination, elle ne sait pas où aller.
            if (isOn && !gps.HasGoal) gps.AskGoal();
        }

        /// <summary>Le geste de la conduite automatique, qui suit le trajet du GPS.</summary>
        CarInput Steer(CarState state, CarModel model, Roads roads, bool canRun)
        {
            MapPoint[] path = gps.Path;
            // Le GPS refait son trajet chaque seconde ; on n'en change que si l'arrivée a bougé.
            if (path == null || path.Length == 0)
            {
                followed = null;
                auto = null;
                return Pilot.Brake(state);
            }
            if (auto == null || StreetMap.Distance(path[path.Length - 1], followed[followed.Length - 1]) > MovedMeters)
            {
                followed = path;
                auto = new Pilot(roads.KeepRight(path, model, gps.IsLeaving));
            }
            return auto.Next(state, model, roads, client.Now, client.IsHeldUp || !canRun, client.RoomAhead(true));
        }

        /// <summary>Lit les gestes, fait avancer la voiture et met le compteur à jour.</summary>
        public void Tick()
        {
            RemoteCar car = client.MyCar;
            bool isDriver = client.IsDriving, isPassenger = car != null && !isDriver;
            if (driver.activeSelf != isDriver) driver.SetActive(isDriver);
            if (passenger.activeSelf != isPassenger) passenger.SetActive(isPassenger);
            gps.Tick();
            if (!isDriver)
            {
                if (isAuto) SetAuto(false);
                pump.Close();
                return;
            }

            // La jauge n'est connue que du propriétaire ; pour un ami, le serveur coupe le moteur.
            // Une voiture de service n'a rien à voir avec son garage.
            Garage garage = car.Id == client.PlayerId && !car.Model.IsPassing ? client.World.Garage : null;
            bool canRun = garage == null || garage.CanRun;
            if (shown != car.Model)
            {
                shown = car.Model;
                wheel.Show(shown.IsMoto ? "moto" : "voiture");
            }
            CarState state = car.At(client.Now);
            Roads roads = Roads.Of(client.StreetCommuneId);
            // Un doigt sur le volant ou une pédale, ou l'arrivée, et le joueur reprend la main.
            if (isAuto && (wheel.IsHeld || gas.IsHeld || brake.IsHeld || gps.IsArrived)) SetAuto(false);
            float turn = wheel.Value;
            CarInput input = isAuto ? Steer(state, car.Model, roads, canRun) : new CarInput
            {
                Pedals = (sbyte)(brake.IsHeld ? -100 : gas.IsHeld ? 100 : 0),
                // Au milieu du volant, le geste est plus fin qu'aux bouts.
                Wheel = isHelped && !wheel.IsHeld ? Drive.Help(state, car.Model, roads) : (sbyte)Mathf.RoundToInt(turn * (0.4f + 0.6f * Mathf.Abs(turn)) * 100f)
            };
            if (!isAuto) KeepDistance(ref input, state);
            pump.Tick(garage, state);
            if (pump.IsPumping) input = Pilot.Brake(state);
            shock = Mathf.Max(shock, client.DriveCar(input, canRun));
            gears.Tick(car.Model, state.Speed, Mathf.Max(0f, input.Pedals / 100f));
            gearText.text = gears.Label;
            revs.rectTransform.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(gears.Revs), 12f);
            revs.color = gears.Revs > 0.92f ? Daylight.Amber : Daylight.Blue;

            int kilometers = Mathf.RoundToInt(Mathf.Abs(state.Speed) * 3.6f);
            speed.text = kilometers.ToString();
            speed.color = Daylight.Writing(speed.transform.parent, kilometers > Garage.SpeedLimit ? Ui.Warning : Color.white);
            float left = garage == null ? 1f : Mathf.Clamp01(pump.ShownFuel / car.Model.Tank);
            if (left > LowTank) isWarned = false;
            else if (!isWarned)
            {
                isWarned = true;
                client.World.Notify("Tu roules sur la réserve. Touche le compteur : le GPS te mène à la station.");
            }
            fuel.color = Daylight.Level(left * 100f);
            fuel.rectTransform.sizeDelta = new Vector2(BarWidth * left, 12f);
            ShowSign(roads, state);
            ShowLight(state, car.Model);
            ShowTurning(state);
        }

        /// <summary>Le panneau d'un quartier approche : un geste, et la voiture y tourne en passant devant. Avec le GPS, elle tourne seule.</summary>
        (Turning Way, bool IsTurning) shownTurn;

        void ShowTurning(CarState state)
        {
            World world = client.World;
            string here = client.StreetCommuneId, goal = gps.ChosenArea;
            ahead = null;
            float nearest = TurnSignMeters;
            MapPoint front = CarState.Direction(state.Heading);
            if (client.Trip == null)
                foreach (Turning turning in Turnings.Of(world.City, here))
                {
                    float x = turning.Place.X - state.X, y = turning.Place.Y - state.Y, distance = Mathf.Sqrt(x * x + y * y);
                    // Celui où l'on va passe avant un autre plus proche ; derrière soi, il ne compte plus.
                    if (turning.Area.Id != goal && (distance >= nearest || x * front.X + y * front.Y < -2f) || turning.Area.Id == goal && distance >= TurnSignMeters) continue;
                    ahead = turning;
                    nearest = turning.Area.Id == goal ? 0f : distance;
                }
            if (turn.activeSelf != (ahead != null)) turn.SetActive(ahead != null);
            if (ahead == null)
            {
                turningTo = "";
                return;
            }
            string id = ahead.Area.Id;
            bool isTurning = id == goal || id == turningTo;
            if (shownTurn != (ahead, isTurning))
            {
                shownTurn = (ahead, isTurning);
                turnText.text = isTurning ? $"On tourne : {ahead.Area.Name}" : $"Tourner : {ahead.Area.Name}";
                turnFace.color = Daylight.Surface(turn.transform.parent, isTurning ? Ui.Accent : Ui.Panel);
                turnText.color = Daylight.Writing(turn.transform, Color.white);
            }
            if (!isTurning || Time.time < nextTurn || StreetMap.Distance(ahead.Place, state.Place) > Turnings.TurnMeters || Mathf.Abs(state.Speed) > Turnings.TurnSpeed) return;
            nextTurn = Time.time + TurnRetrySeconds;
            // Chez soi, on arrive dans sa tranche.
            Lot home = world.HomeLot;
            client.Do(ActionKind.TurnInto, id, id == goal ? gps.ChosenBlock : home != null && home.Area == ahead.Area ? home.Block : 1);
        }

        /// <summary>Derrière une voiture du jeu, la voiture freine seule : à lui de doubler ou d'attendre.</summary>
        void KeepDistance(ref CarInput input, CarState state)
        {
            float safe = Pilot.SafeSpeed(client.RoomAhead(false));
            if (state.Speed > safe + 0.3f) input.Pedals = -100;
            else if (safe < 0.5f && input.Pedals > 0) input.Pedals = 0;
        }

        /// <summary>Le prochain feu, écrit en clair : sur un petit écran, on le voit mal de loin.</summary>
        void ShowLight(CarState state, CarModel model)
        {
            bool isNear = Crossing.TryLightAhead(client.StreetCommuneId, state, model, client.Now, out LightColor color);
            if (light.activeSelf != isNear) light.SetActive(isNear);
            if (!isNear) return;
            lightText.text = color == LightColor.Green ? "Feu vert" : color == LightColor.Orange ? "Feu orange" : "Feu rouge";
            lightLamp.color = color == LightColor.Green ? Green : color == LightColor.Orange ? Daylight.Amber : Daylight.Red;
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
            if (WoroWoro.StaysHome(client.MyCar.Model))
            {
                signText.text = "Limite de ta commune";
                return;
            }
            signText.text = $"Vers {client.World.City.FindPlace(next.To).Name}";
            if (next.To == prepared) return;
            // Le plan de la commune suivante se calcule avant d'y arriver, sans gêner l'image.
            string coming = prepared = next.To;
            Background.Run(() => Roads.Of(coming));
        }
    }
}
