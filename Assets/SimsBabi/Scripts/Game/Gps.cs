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
    /// sinon, on touche la carte pour en choisir une.
    /// </summary>
    public sealed class Gps
    {
        public const float Width = 336f;
        const float Height = 288f, Caption = 52f, Top = -218f;
        const float ListWidth = 420f, ListHeight = 470f, Row = 98f;
        const float CarSize = 34f, GoalSize = 26f, StepSize = 8f, RefreshSeconds = 1f;
        const int MetersPerStep = 3, MaxSteps = 90;

        readonly OnlineClient client;
        readonly RectTransform panel, ground, list;
        readonly Text caption;
        readonly List<RectTransform> steps = new List<RectTransform>();
        StreetPlan plan;
        RectTransform car, arrow, goal;
        Task<MapPoint[]> search;
        float nextSearch;

        /// <summary>Commune choisie sur la carte, ou vide.</summary>
        string chosen = "";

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
            // Pendant une course, c'est le client qui a choisi.
            if (client.Trip != null) return;
            bool isOpening = !list.gameObject.activeSelf;
            list.gameObject.SetActive(isOpening);
            if (!isOpening) return;
            list.SetAsLastSibling();
            Ui.Clear(list);
            Ui.Label(list, new Rect(24f, 10f, ListWidth - 130f, 86f), "Aller à", Ui.Heading);
            Ui.CloseButton(list, ListWidth, () => list.gameObject.SetActive(false));
            var places = new List<Commune>();
            foreach (Commune commune in client.World.City.Communes)
                if (commune.Id != client.StreetCommuneId) places.Add(commune);
            int Steps(Commune commune) => Roads.Between(client.StreetCommuneId, commune.Id).Count;
            places.Sort((a, b) => Steps(a) != Steps(b) ? Steps(a).CompareTo(Steps(b)) : string.CompareOrdinal(a.Name, b.Name));
            RectTransform rows = Ui.Scroll(list, new Rect(14f, 106f, ListWidth - 28f, ListHeight - 120f), new Vector2(ListWidth - 28f, (places.Count + 1) * Row));
            void Add(int index, string label, string icon, string id)
            {
                Image row = Ui.Box(rows, new Rect(0f, index * Row, ListWidth - 28f, Ui.Touch), id == chosen ? Ui.Selected : Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    chosen = id;
                    nextSearch = 0f;
                    list.gameObject.SetActive(false);
                });
                Color ink = id == chosen ? Ui.Ink : Color.white;
                Ui.Icon(row.transform, new Rect(22f, 28f, 36f, 36f), icon, ink);
                Ui.Label(row.transform, new Rect(78f, 0f, ListWidth - 120f, Ui.Touch), label, Ui.Small, ink);
            }
            Add(0, "Sans destination", "fermer", "");
            for (int i = 0; i < places.Count; i++)
                Add(i + 1, places[i] == client.World.Commune ? $"{places[i].Name}, chez moi" : places[i].Name, places[i] == client.World.Commune ? "maison" : "carte", places[i].Id);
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
            if (chosen == here) chosen = "";
            CarState state = mine.At(client.Now);
            plan.Move(car, state.Place);
            // L'icône regarde vers la droite, le cap 90 aussi.
            arrow.localRotation = Quaternion.Euler(0f, 0f, 90f - state.Heading);

            string to = FindGoal(here, out MapPoint place);
            bool hasGoal = to.Length > 0;
            if (goal.gameObject.activeSelf != hasGoal) goal.gameObject.SetActive(hasGoal);
            if (hasGoal) plan.Move(goal, place);
            if (search != null && search.IsCompleted)
            {
                ShowPath(search.Result, hasGoal);
                search = null;
            }
            if (!hasGoal)
            {
                HideSteps(0);
                caption.text = client.Trip == null ? "Touche pour choisir" : client.World.City.Find(here).Name;
                return;
            }
            // Le chemin se calcule à côté, pour ne jamais retenir l'image.
            if (search == null && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + RefreshSeconds;
                MapPoint from = state.Place;
                search = Task.Run(() => Roads.Of(here).Route(from, place));
            }
        }

        void DrawPlan(string communeId)
        {
            Ui.Clear(ground);
            steps.Clear();
            search = null;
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
        string FindGoal(string here, out MapPoint place)
        {
            RemoteTrip trip = client.Trip;
            bool isRide = trip != null && trip.TargetCommuneId.Length > 0 && (trip.Phase == TripPhase.Coming || trip.Phase == TripPhase.Waiting || trip.Phase == TripPhase.Riding);
            place = isRide ? trip.Target : default;
            string to = isRide ? trip.TargetCommuneId : trip == null ? chosen : "";
            if (to.Length == 0 || to == here) return to;
            IReadOnlyList<string> way = Roads.Between(here, to);
            if (way.Count == 0) return "";
            float nearest = float.MaxValue;
            MapPoint from = client.MyCar.At(client.Now).Place;
            foreach (RoadExit exit in Roads.Of(here).Exits)
            {
                float distance = StreetMap.Distance(from, exit.Place);
                if (exit.To != way[0] || distance >= nearest) continue;
                nearest = distance;
                place = exit.Place;
            }
            return nearest < float.MaxValue ? to : "";
        }

        void ShowPath(MapPoint[] path, bool hasGoal)
        {
            if (!hasGoal) return;
            int count = Mathf.Min(MaxSteps, (path.Length + MetersPerStep - 1) / MetersPerStep);
            for (int i = 0; i < count; i++)
            {
                if (!steps[i].gameObject.activeSelf) steps[i].gameObject.SetActive(true);
                plan.Move(steps[i], path[i * MetersPerStep]);
            }
            HideSteps(count);
            string here = client.StreetCommuneId, to = client.Trip != null ? client.Trip.TargetCommuneId : chosen;
            IReadOnlyList<string> way = to.Length > 0 && to != here ? Roads.Between(here, to) : null;
            // On annonce la prochaine commune, comme un panneau, puis la distance jusque-là.
            caption.text = $"{(way != null && way.Count > 0 ? $"Vers {client.World.City.Find(way[0]).Name}" : "Arrivée")}, {path.Length} m";
        }

        void HideSteps(int from)
        {
            for (int i = from; i < steps.Count; i++)
                if (steps[i].gameObject.activeSelf) steps[i].gameObject.SetActive(false);
        }
    }
}
