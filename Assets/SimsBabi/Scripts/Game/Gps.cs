using System.Collections.Generic;
using System.Threading.Tasks;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le GPS de la voiture : la rue vue de dessus et le trajet tracé jusqu'à l'arrivée. Pendant une course, il connaît la destination ;
    /// sinon, on touche la carte pour en choisir une. La conduite automatique suit le même trajet.
    /// </summary>
    public sealed class Gps
    {
        public const float Width = 336f;
        const float Height = 288f, Caption = 52f, Top = -218f;
        const float ListWidth = 420f, ListHeight = 470f, Row = 98f;
        const float CarSize = 34f, GoalSize = 26f, StepSize = 8f, RefreshSeconds = 1f, ArriveMeters = 9f;
        const int MetersPerStep = 3, MaxSteps = 90;

        readonly OnlineClient client;
        readonly RectTransform panel, ground, list;
        readonly Text caption;
        readonly List<RectTransform> steps = new List<RectTransform>();
        StreetPlan plan;
        RectTransform car, arrow, goal;
        Task<MapPoint[]> search;
        Task<MapPoint> arrival;
        float nextSearch;

        /// <summary>Commune choisie sur la carte, ou lieu de la commune pour un woro-woro, ou vide.</summary>
        string chosen = "";

        /// <summary>Le trajet tracé, prolongé jusque dans la commune suivante s'il le faut ; null sans destination.</summary>
        public MapPoint[] Path { get; private set; }
        public bool HasGoal { get; private set; }

        /// <summary>Le trajet sort de la commune.</summary>
        public bool IsLeaving { get; private set; }

        /// <summary>Vrai une fois arrivé, jusqu'au prochain choix de destination.</summary>
        public bool IsArrived { get; private set; }

        public Gps(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            panel = Ui.Anchored(parent, Vector2.one, new Vector2(-Ui.Margin, Top), new Vector2(Width, Height), Ui.Panel, "GPS");
            Image area = Ui.Box(panel, new Rect(8f, 8f, Width - 16f, Height - Caption - 8f), StreetPlan.Land);
            area.gameObject.AddComponent<RectMask2D>();
            ground = area.rectTransform;
            Ui.MakeClickable(area, ToggleList);
            caption = Ui.Label(panel, new Rect(20f, Height - Caption, Width - 40f, Caption), "", Ui.Small);
            list = Ui.Anchored(parent, Vector2.one, new Vector2(-Ui.Margin, Top), new Vector2(ListWidth, ListHeight), Ui.Window, "Destination");
            panel.gameObject.SetActive(false);
            list.gameObject.SetActive(false);
        }

        void ToggleList()
        {
            if (list.gameObject.activeSelf) list.gameObject.SetActive(false);
            else Open();
        }

        /// <summary>Demande où aller.</summary>
        public void Open()
        {
            IsArrived = false;
            // Pendant une course, c'est le client qui a choisi.
            if (client.Trip != null) return;
            list.gameObject.SetActive(true);
            list.SetAsLastSibling();
            Ui.Clear(list);
            Ui.Label(list, new Rect(24f, 10f, ListWidth - 130f, 86f), "Aller à", Ui.Heading);
            Ui.CloseButton(list, ListWidth, () => list.gameObject.SetActive(false));
            bool isLocal = WoroWoro.StaysHome(client.MyCar.Model);
            var places = new List<Commune>();
            var stops = new List<StreetPlace>();
            // Un woro-woro ne sort pas de sa commune : on lui propose ses lieux.
            if (isLocal) stops.AddRange(StreetMap.Of(client.StreetCommuneId).Places);
            else foreach (Commune commune in client.World.City.Communes)
                if (commune.Id != client.StreetCommuneId || commune == client.World.Commune) places.Add(commune);
            int Steps(Commune commune) => Roads.Between(client.StreetCommuneId, commune.Id).Count;
            places.Sort((a, b) => Steps(a) != Steps(b) ? Steps(a).CompareTo(Steps(b)) : string.CompareOrdinal(a.Name, b.Name));
            RectTransform rows = Ui.Scroll(list, new Rect(14f, 106f, ListWidth - 28f, ListHeight - 120f), new Vector2(ListWidth - 28f, (places.Count + stops.Count + 1) * Row));
            void Add(int index, string label, string icon, string id)
            {
                Image row = Ui.Box(rows, new Rect(0f, index * Row, ListWidth - 28f, Ui.Touch), id == chosen ? Ui.Selected : Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    chosen = id;
                    arrival = null;
                    nextSearch = 0f;
                    Path = null;
                    list.gameObject.SetActive(false);
                });
                Color ink = id == chosen ? Ui.Ink : Color.white;
                Ui.Icon(row.transform, new Rect(22f, 28f, 36f, 36f), icon, ink);
                Ui.Label(row.transform, new Rect(78f, 0f, ListWidth - 120f, Ui.Touch), label, Ui.Small, ink);
            }
            Add(0, "Sans destination", "fermer", "");
            for (int i = 0; i < places.Count; i++)
                Add(i + 1, places[i] == client.World.Commune ? $"{places[i].Name}, chez moi" : places[i].Name, places[i] == client.World.Commune ? "maison" : "carte", places[i].Id);
            for (int i = 0; i < stops.Count; i++) Add(i + 1, stops[i].Name, "carte", stops[i].Name);
        }

        public void Tick()
        {
            RemoteCar mine = client.MyCar;
            bool isShown = mine != null && client.IsInStreet;
            if (panel.gameObject.activeSelf != isShown) panel.gameObject.SetActive(isShown);
            if (!isShown || client.Trip != null)
                if (list.gameObject.activeSelf) list.gameObject.SetActive(false);
            if (!isShown) return;

            string here = client.StreetCommuneId;
            if (plan == null || plan.CommuneId != here) DrawPlan(here);
            CarState state = mine.At(client.Now);
            plan.Move(car, state.Place);
            // L'icône regarde vers la droite, le cap 90 aussi.
            arrow.localRotation = Quaternion.Euler(0f, 0f, 90f - state.Heading);

            string to = FindGoal(here, out MapPoint place, out RoadExit exit);
            if (client.Trip == null && to == here && StreetMap.Distance(state.Place, place) < ArriveMeters && Mathf.Abs(state.Speed) < 1.2f)
            {
                chosen = to = "";
                IsArrived = true;
                client.World.Notify("Tu es à destination.");
            }
            bool hasGoal = HasGoal = to.Length > 0;
            if (hasGoal) IsArrived = false;
            if (goal.gameObject.activeSelf != hasGoal) goal.gameObject.SetActive(hasGoal);
            if (hasGoal) plan.Move(goal, place);
            if (search != null && search.IsCompleted)
            {
                if (hasGoal) ShowPath(search.Result, exit);
                search = null;
            }
            if (!hasGoal)
            {
                Path = null;
                HideSteps(0);
                caption.text = client.Trip == null ? "Touche pour choisir" : client.World.City.Find(here).Name;
                return;
            }
            // Le chemin se calcule à côté, pour ne jamais retenir l'image.
            if (search == null && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + RefreshSeconds;
                MapPoint from = state.Place;
                search = Background.Run(() => exit != null ? Roads.Of(here).RouteOut(from, exit) : Roads.Of(here).Route(from, place));
            }
        }

        void DrawPlan(string communeId)
        {
            Ui.Clear(ground);
            steps.Clear();
            search = null;
            arrival = null;
            Path = null;
            nextSearch = 0f;
            plan = new StreetPlan(ground, ground.sizeDelta, StreetMap.Of(communeId));
            for (int i = 0; i < MaxSteps; i++)
            {
                RectTransform step = plan.AddDot(StepSize, Ui.Accent);
                step.gameObject.SetActive(false);
                steps.Add(step);
            }
            goal = plan.AddDot(GoalSize, Ui.GoldEdge);
            car = plan.AddDot(CarSize, Color.white);
            arrow = Ui.Icon(car, new Rect(5f, 5f, CarSize - 10f, CarSize - 10f), "suivant", Ui.Ink).rectTransform;
            arrow.pivot = Vector2.one * 0.5f;
            arrow.anchoredPosition = new Vector2(CarSize / 2f, -CarSize / 2f);
        }

        /// <summary>Le point à rejoindre dans cette rue : l'arrivée, ou la route qui y mène. Renvoie la commune visée, ou un texte vide.</summary>
        string FindGoal(string here, out MapPoint place, out RoadExit way)
        {
            way = null;
            RemoteTrip trip = client.Trip;
            bool isRide = trip != null && trip.TargetCommuneId.Length > 0 && (trip.Phase == TripPhase.Coming || trip.Phase == TripPhase.Waiting || trip.Phase == TripPhase.Riding);
            place = isRide ? trip.Target : default;
            string to = isRide ? trip.TargetCommuneId : trip == null ? chosen : "";
            StreetPlace stop = isRide || to.Length == 0 ? null : WoroWoro.Find(here, to);
            if (stop != null) to = here;
            else if (!isRide && (client.World.City.Find(to) == null || to != here && WoroWoro.StaysHome(client.MyCar.Model))) to = "";
            if (to == here && !isRide)
            {
                // La première recherche des portes d'une commune est longue : elle se fait à côté.
                bool isHome = client.World.Commune?.Id == here;
                string me = client.PlayerId;
                if (arrival == null) arrival = Background.Run(() => Roads.Of(here).ParkNear(stop != null ? stop.Entrance : isHome ? Doors.Of(StreetMap.Of(here), me) : StreetMap.Of(here).Spawn).Place);
                if (!arrival.IsCompleted) return "";
                place = arrival.Result;
            }
            if (to.Length == 0 || to == here) return to;
            IReadOnlyList<string> communes = Roads.Between(here, to);
            if (communes.Count == 0) return "";
            way = Roads.Of(here).ExitTo(communes[0], client.MyCar.At(client.Now).Place);
            if (way == null) return "";
            place = way.Place;
            return to;
        }

        void ShowPath(MapPoint[] path, RoadExit exit)
        {
            Path = path;
            IsLeaving = exit != null;
            int length = exit != null ? path.Length - Roads.BeyondExit : path.Length;
            int count = Mathf.Min(MaxSteps, (length + MetersPerStep - 1) / MetersPerStep);
            for (int i = 0; i < count; i++)
            {
                if (!steps[i].gameObject.activeSelf) steps[i].gameObject.SetActive(true);
                plan.Move(steps[i], path[i * MetersPerStep]);
            }
            HideSteps(count);
            // On annonce la prochaine commune, comme un panneau, puis la distance jusque-là.
            caption.text = $"{(exit != null ? $"Vers {client.World.City.Find(exit.To).Name}" : "Arrivée")}, {length} m";
        }

        void HideSteps(int from)
        {
            for (int i = from; i < steps.Count; i++)
                if (steps[i].gameObject.activeSelf) steps[i].gameObject.SetActive(false);
        }
    }
}
