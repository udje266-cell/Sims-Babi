using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

using Spot = SimsBabi.Core.Online.Spot;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le GPS, à pied comme en voiture : la rue autour du joueur, tournée comme lui, et le trajet jusqu'à l'arrivée, peint aussi au sol (GuideLine).
    /// Le toucher ouvre la carte entière de la commune,
    /// où l'on choisit un lieu ou une autre commune. Pendant une course, il connaît déjà la destination. La conduite automatique suit le même trajet.
    /// </summary>
    public sealed class Gps
    {
        public const float Width = 400f;
        public const float DrivingWidth = Width * DrivingScale;
        const float Height = 336f, Caption = 52f, Top = -104f, DrivingTop = -16f, DrivingScale = 0.74f, MetersAcross = 58f;
        const float CarSize = 44f, GoalSize = 40f, SpotSize = 34f, RefreshSeconds = 1f, ArriveMeters = 9f, ArriveOnFoot = 2f, StepSeconds = 1.2f, WalkHeight = 88f;

        readonly OnlineClient client;
        readonly RectTransform panel, ground, goal;
        readonly Text caption;
        readonly GpsMap map;
        readonly DutyGoal duty;

        /// <summary>Le service indique où aller, et le chemin mène à la chaussée la plus proche.</summary>
        bool isDuty;
        MapPoint dutyPlace;
        Task<MapPoint> dutyPark;
        StreetPlan plan;
        RectTransform car;
        /// <summary>Le chemin le plus court, et son trait dans la voie de droite : c'est lui que la carte montre.</summary>
        Task<MapPoint[][]> search;

        /// <summary>Le chemin seul, première étape de la recherche ; puis ce qui en tire le trait. Un navigateur n'a qu'un fil : une étape par image.</summary>
        Task<MapPoint[]> route;
        Func<MapPoint[], MapPoint[][]> draw;
        MapPoint[] line;
        Task<MapPoint> arrival, home;
        float nextSearch;

        /// <summary>Commune choisie, ou vide ; et le lieu choisi dans cette commune, ou null.</summary>
        string chosen = "";
        Spot chosenSpot;

        /// <summary>Le trajet tracé, prolongé jusque dans la commune suivante s'il le faut ; null sans destination.</summary>
        public MapPoint[] Path { get; private set; }
        public bool HasGoal { get; private set; }

        /// <summary>Le trajet sort de la commune.</summary>
        public bool IsLeaving { get; private set; }

        /// <summary>Vrai une fois arrivé, jusqu'au prochain choix de destination.</summary>
        public bool IsArrived { get; private set; }

        /// <summary>La tranche de la cité où l'on va.</summary>
        public int ChosenBlock { get; private set; } = 1;

        /// <summary>Le quartier où l'on va, ou un texte vide.</summary>
        public string ChosenArea => client.Trip == null && chosenSpot == null && Area.IsArea(chosen) ? chosen : "";

        /// <summary>Mène à la station-service la plus proche de cette commune ; faux s'il n'y en a pas.</summary>
        public bool GoToPump()
        {
            Spot best = null;
            MapPoint here = Where().Place;
            foreach (Spot spot in Spots.Of(client.StreetCommuneId))
                if (spot.Kind == SpotKind.Station && (best == null || StreetMap.Distance(here, spot.Front) < StreetMap.Distance(here, best.Front))) best = spot;
            if (best == null || client.Trip != null) return false;
            Choose(client.StreetCommuneId, best);
            return true;
        }

        /// <summary>Le trajet à peindre au sol, ou null.</summary>
        public MapPoint[] Line => HasGoal && client.IsInStreet && !client.IsVisiting ? line : null;

        /// <summary>À pied et libre de ses gestes : la carte peut s'ouvrir.</summary>
        public bool CanWalk;

        /// <summary>Un panneau couvre le coin de la carte.</summary>
        public bool IsHidden;
        /// <summary>Ouvre le voyage rapide.</summary>
        public Action OnTravel;
        public bool IsMapOpen => map.IsOpen;

        /// <summary>La petite carte est à l'écran, en haut à droite.</summary>
        public static bool IsShown { get; private set; }

        /// <summary>Le personnage suit le trajet tout seul.</summary>
        bool isWalking;
        float nextStep, heading;
        bool wasDriving;
        readonly Image walkButton;
        readonly Text walkText;

        /// <summary>Le joueur choisit lui-même où poser le pied : il reprend la main.</summary>
        public void StopWalking() => SetWalking(false);

        void SetWalking(bool isOn)
        {
            isWalking = isOn;
            nextStep = 0f;
            walkText.text = isOn ? "S'arrêter" : "Y aller à pied";
        }

        /// <summary>Le joueur, ou sa voiture.</summary>
        internal CarState Where()
        {
            if (client.MyCar != null) return client.MyCar.At(client.Now);
            if (client.Me == null) return default;
            client.Me.Walk.At(client.Now, out MapPoint place, out MapPoint way);
            if (way.X != 0f || way.Y != 0f) heading = Mathf.Atan2(way.X, way.Y) * Mathf.Rad2Deg;
            return new CarState { X = place.X, Y = place.Y, Heading = heading };
        }

        internal string Chosen => chosen;
        internal Spot ChosenSpot => chosenSpot;

        public Gps(RectTransform parent, OnlineClient client, AreaMenu areas, DutyGoal duty)
        {
            this.client = client;
            this.duty = duty;
            panel = Ui.Anchored(parent, Vector2.one, new Vector2(-Ui.Margin, Top), new Vector2(Width, Height), Ui.Panel, "GPS");
            Image area = Ui.Box(panel, new Rect(8f, 8f, Width - 16f, Height - Caption - 8f), StreetPlan.Land);
            // Coins arrondis comme ceux du panneau.
            area.gameObject.AddComponent<Mask>();
            ground = area.rectTransform;
            Ui.MakeClickable(area, Open);
            Ui.Pane(panel, new Rect(8f, 8f, Width - 16f, Height - Caption - 8f), new Color(0f, 0f, 0f, 0f), 32f, new Color(1f, 1f, 1f, 0.55f));
            // L'arrivée reste visible au bord de la carte, même loin.
            goal = Ui.Box(panel, new Rect(0f, 0f, GoalSize, GoalSize), Ui.GoldEdge, "_rond").rectTransform;
            goal.pivot = Vector2.one * 0.5f;
            Ui.Icon(goal, new Rect(9f, 9f, GoalSize - 18f, GoalSize - 18f), "drapeau", Ui.Ink);
            caption = Ui.Label(panel, new Rect(20f, Height - Caption, Width - 40f, Caption), "", Ui.Small);
            panel.gameObject.SetActive(false);
            walkButton = Ui.Button(panel, new Rect(0f, Height + 10f, Width, WalkHeight), "Y aller à pied", Ui.Accent, () =>
            {
                SetWalking(!isWalking);
                if (!isWalking) client.MoveTo(Where().Place);
            }, Ui.Body);
            walkText = walkButton.GetComponentInChildren<Text>();
            map = new GpsMap(parent, client, this, areas);
            areas.Drive = (id, block) =>
            {
                Choose(id, null);
                ChosenBlock = block;
                client.Do(ActionKind.HeadTo, id, block);
            };
        }

        /// <summary>Ouvre la carte entière, pour voir la commune ou choisir où aller.</summary>
        public void Open()
        {
            IsArrived = false;
            map.Open(HomeSpot());
        }

        /// <summary>La touche G : ouvre ou referme la carte.</summary>
        public void Toggle()
        {
            if (IsMapOpen) map.Close();
            else Open();
        }

        /// <summary>Demande où aller ; pendant une course, c'est le client qui a choisi.</summary>
        public void AskGoal()
        {
            if (client.Trip == null) Open();
            else IsArrived = false;
        }

        internal void Choose(string communeId, Spot spot)
        {
            chosen = communeId;
            SetWalking(false);
            chosenSpot = spot;
            if (ChosenBlock != 1) client.Do(ActionKind.HeadTo);
            ChosenBlock = 1;
            arrival = null;
            nextSearch = 0f;
            search = null;
            route = null;
            ShowPath(null, null);
        }

        /// <summary>Ma porte, dans la rue de ma commune ; null ailleurs, ou tant qu'on la cherche.</summary>
        Spot HomeSpot() => home == null || !home.IsCompleted ? null : new Spot { Kind = SpotKind.Home, Name = "Chez moi", Mark = home.Result, Front = home.Result };

        public void Tick()
        {
            RemoteCar mine = client.MyCar;
            bool isDriving = mine != null, isOnFoot = !isDriving && CanWalk && client.Me != null;
            if (isDriving != wasDriving)
            {
                // À pied ou en voiture, le chemin et l'arrivée ne sont plus les mêmes.
                wasDriving = isDriving;
                SetWalking(false);
                arrival = null;
                search = null;
                route = null;
                nextSearch = 0f;
                ShowPath(null, null);
            }
            bool isActive = client.IsInStreet && (isDriving || isOnFoot);
            bool isShown = IsShown = isActive && (isDriving || !IsHidden && chosen.Length > 0);
            if (panel.gameObject.activeSelf != isShown) panel.gameObject.SetActive(isShown);
            if (isShown)
            {
                // Au volant, une petite carte dans le coin ; sans destination, elle n'a rien à écrire.
                panel.localScale = Vector3.one * (isDriving ? DrivingScale : 1f);
                panel.anchoredPosition = new Vector2(-Ui.Margin, isDriving ? DrivingTop : Top);
                panel.sizeDelta = new Vector2(Width, HasGoal || !isDriving ? Height : Height - Caption + 8f);
                if (caption.gameObject.activeSelf != (HasGoal || !isDriving)) caption.gameObject.SetActive(HasGoal || !isDriving);
            }
            if (walkButton.gameObject.activeSelf != isOnFoot) walkButton.gameObject.SetActive(isOnFoot);
            if (!isActive)
            {
                HasGoal = false;
                map.Close();
                return;
            }

            string here = client.StreetCommuneId;
            if (plan == null || plan.CommuneId != here) DrawPlan(here);
            if (home != null && home.IsCompleted && !isHomeShown)
            {
                isHomeShown = true;
                plan.AddSpot(HomeSpot(), SpotSize);
                car.SetAsLastSibling();
            }
            CarState state = Where();
            plan.Follow(state);
            plan.MoveCar(car, state);
            plan.TrimPath(state.Place);

            if (ChosenArea == here)
            {
                Choose("", null);
                IsArrived = true;
            }
            string to = FindGoal(here, out MapPoint place, out RoadExit exit);
            if (client.Trip == null && !isDuty && to == here && StreetMap.Distance(state.Place, place) < (isDriving ? ArriveMeters : ArriveOnFoot) && Mathf.Abs(state.Speed) < 1.2f)
            {
                Choose("", null);
                to = "";
                IsArrived = true;
                SetWalking(false);
                client.World.Notify("Tu es à destination.");
            }
            bool hasGoal = HasGoal = to.Length > 0;
            if (hasGoal) IsArrived = false;
            bool isFlagged = false;
            if (hasGoal)
            {
                Vector2 at = plan.Edge(place, GoalSize / 2f + 4f, out bool isInside);
                // Au bout de la route, le nom de la commune voisine se lit déjà.
                isFlagged = !isInside || exit == null;
                goal.anchoredPosition = new Vector2(Width / 2f + at.x, at.y - 8f - (Height - Caption - 8f) / 2f);
            }
            if (goal.gameObject.activeSelf != isFlagged) goal.gameObject.SetActive(isFlagged);
            if (search != null && search.IsCompleted)
            {
                if (hasGoal)
                {
                    IsLeaving = exit != null;
                    ShowPath(search.Result[0], search.Result[1]);
                }
                search = null;
            }
            if (!hasGoal)
            {
                route = null;
                if (Path != null) ShowPath(null, null);
                caption.text = client.Trip == null && !isDuty ? "Touche pour choisir" : client.World.City.FindPlace(here).Name;
            }
            // Le chemin se calcule à côté, pour ne jamais retenir l'image.
            else if (route != null)
            {
                if (route.IsCompleted)
                {
                    MapPoint[] found = route.Result;
                    Func<MapPoint[], MapPoint[][]> finish = draw;
                    search = Background.Run(() => finish(found));
                    route = null;
                }
            }
            else if (search == null && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + RefreshSeconds;
                MapPoint from = state.Place, goalPlace = place;
                CarModel model = mine?.Model;
                route = Background.Run(() => !isDriving ? Roads.Of(here).Footpath(from, goalPlace, exit) : exit != null ? Roads.Of(here).RouteOut(from, exit) : Roads.Of(here).Route(from, goalPlace));
                draw = path =>
                {
                    if (!isDriving) return new[] { path, path };
                    Roads roads = Roads.Of(here);
                    return new[] { path, RouteLine.Of(StreetMap.Of(here), roads, path, roads.KeepRight(path, model, exit != null)) };
                };
            }
            if (hasGoal && Path != null)
            {
                // On annonce la prochaine commune, comme un panneau, puis la distance jusque-là.
                int length = IsLeaving ? Path.Length - Roads.BeyondExit : Path.Length;
                caption.text = $"{(exit != null ? $"Vers {client.World.City.FindPlace(exit.To).Name}" : chosenSpot != null && client.Trip == null && !isDuty ? chosenSpot.Name : ChosenArea.Length > 0 && !isDuty ? client.World.City.FindPlace(chosen).Name : "Arrivée")}, {length} m";
            }
            if (isWalking && isOnFoot && hasGoal && Path != null && Time.unscaledTime >= nextStep)
            {
                nextStep = Time.unscaledTime + StepSeconds;
                // Arrêté par une voiture ou une nouvelle rue, il repart.
                if (!client.Me.Walk.At(client.Now, out _, out _)) client.MoveTo(Path[Path.Length - 1]);
            }
            // Au bout de la route, c'est le nom de la commune voisine qui sert d'arrivée.
            map.Tick(state, hasGoal && exit == null, place, line);
        }

        bool isHomeShown;

        void DrawPlan(string communeId)
        {
            Ui.Clear(ground);
            search = null;
            route = null;
            arrival = home = dutyPark = null;
            isHomeShown = false;
            Path = line = null;
            nextSearch = 0f;
            StreetMap street = StreetMap.Of(communeId);
            plan = StreetPlan.Close(ground, ground.sizeDelta, street, MetersAcross);
            plan.AddSpots(Spots.Of(communeId), SpotSize, false);
            plan.AddExits(Roads.Of(communeId).Exits, id => client.World.City.FindPlace(id).Name);
            car = plan.AddCar(CarSize);
            // La première recherche des portes d'une commune est longue : elle se fait à côté.
            string me = client.PlayerId;
            World world = client.World;
            if (world.StreetId == communeId && world.StreetBlock == client.StreetBlock) home = Background.Run(() => Doors.HomeOf(world, me));
        }

        /// <summary>Le point à rejoindre dans cette rue : l'arrivée, ou la route qui y mène. Renvoie la commune visée, ou un texte vide.</summary>
        string FindGoal(string here, out MapPoint place, out RoadExit way)
        {
            way = null;
            RemoteTrip trip = client.Trip;
            bool isRide = trip != null && trip.TargetCommuneId.Length > 0 && (trip.Phase == TripPhase.Coming || trip.Phase == TripPhase.Waiting || trip.Phase == TripPhase.Riding);
            place = isRide ? trip.Target : default;
            string to = isRide ? trip.TargetCommuneId : trip == null ? chosen : "";
            // Un choix du joueur passe avant l'appel ; une course aussi.
            isDuty = false;
            bool isDriving = client.MyCar != null;
            if (isDriving && trip == null && chosen.Length == 0 && duty.WayOut is RoadExit hospital)
            {
                isDuty = true;
                way = hospital;
                place = hospital.Place;
                return hospital.To;
            }
            if (isDriving && trip == null && chosen.Length == 0 && duty.TryFind(out string called, out MapPoint spot))
            {
                if (called == here)
                {
                    // Une personne bouge un peu : on ne refait la recherche que si elle s'est vraiment déplacée.
                    if (dutyPark == null || StreetMap.Distance(spot, dutyPlace) > ArriveMeters)
                    {
                        dutyPlace = spot;
                        dutyPark = Background.Run(() => Roads.Of(here).ParkNear(spot).Place);
                    }
                    if (!dutyPark.IsCompleted) return "";
                    isDuty = true;
                    place = dutyPark.Result;
                    return here;
                }
                isDuty = true;
                to = called;
            }
            if (!isRide && to != here && isDriving && WoroWoro.StaysHome(client.MyCar.Model) && Area.ParentId(to) != Area.ParentId(here)) to = "";
            if (to == here && !isRide)
            {
                if (arrival == null)
                {
                    if (chosenSpot == null && home != null && !home.IsCompleted) return "";
                    MapPoint front = chosenSpot != null ? chosenSpot.Front : home != null ? home.Result : StreetMap.Of(here).Spawn;
                    arrival = Background.Run(() => isDriving ? Roads.Of(here).ParkNear(front).Place : StreetMap.Of(here).FreeNear(front));
                }
                if (!arrival.IsCompleted) return "";
                place = arrival.Result;
            }
            if (to.Length == 0 || to == here) return to;
            IReadOnlyList<string> communes = Roads.Way(here, to);
            if (communes.Count == 0) return "";
            way = Roads.Of(here).ExitTo(communes[0], Where().Place);
            if (way == null) return "";
            place = way.Place;
            return to;
        }

        void ShowPath(MapPoint[] path, MapPoint[] newLine)
        {
            Path = path;
            line = newLine;
            plan?.ShowPath(line);
        }
    }
}
