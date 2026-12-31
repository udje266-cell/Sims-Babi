using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

using Spot = SimsBabi.Core.Online.Spot;

namespace SimsBabi.Game
{
    /// <summary>La carte entière d'une commune, en plein écran : on la glisse, on la grossit, et l'on touche un lieu pour y aller.</summary>
    sealed class GpsMap
    {
        static readonly Color Back = Color.white;
        static readonly float[] Zooms = { 1f, 1.7f, 2.6f };
        const float Side = 420f, Header = 104f, Footer = 60f, Border = 64f, Row = 100f, CarSize = 46f, GoalSize = 46f, ReachUnits = 46f;

        readonly RectTransform parent;
        readonly OnlineClient client;
        readonly Gps gps;
        readonly AreaMenu areas;
        RectTransform root, frame, content, side, car, goal;
        StreetPlan plan;
        Spot home;
        MapPoint[] shownPath;
        MapPoint lastCar;
        Vector2 view;
        string commune = "", shownText = "";
        int zoom;
        bool isElsewhere, wasOnFoot;

        public GpsMap(RectTransform parent, OnlineClient client, Gps gps, AreaMenu areas)
        {
            this.parent = parent;
            this.client = client;
            this.gps = gps;
            this.areas = areas;
        }

        public bool IsOpen => root != null;
        bool IsOnFoot => client.MyCar == null;

        bool CanChoose => client.Trip == null;

        /// <summary>Un woro-woro ne sort pas de sa commune.</summary>
        bool IsLocal => !IsOnFoot && WoroWoro.StaysHome(client.MyCar.Model);

        /// <param name="homeSpot">Ma porte si j'habite ici, sinon null.</param>
        public void Open(Spot homeSpot)
        {
            Close();
            home = homeSpot;
            wasOnFoot = IsOnFoot;
            commune = client.StreetCommuneId;
            lastCar = gps.Where().Place;
            isElsewhere = gps.Chosen.Length > 0 && gps.Chosen != commune;
            zoom = 0;
            root = MapScreen.Cover(parent, "Carte", out RectTransform page);
            root.GetComponent<Image>().color = Back;
            Ui.Label(page, new Rect(32f, 6f, 420f, Ui.Touch), client.World.City.FindPlace(commune).Name, Ui.Title);
            view = new Vector2(Ui.Width - Side - 72f, Ui.Height - Header - Footer);
            frame = Ui.Place(Ui.Rect(page, "Cadre"), new Rect(24f, Header, view.x, view.y));
            Legend(page);
            Ui.Button(page, new Rect(24f + view.x - 2f * Ui.Touch - 12f, 6f, Ui.Touch, Ui.Touch), "−", Ui.Card, () => Zoom(-1), Ui.Heading);
            Ui.Button(page, new Rect(24f + view.x - Ui.Touch, 6f, Ui.Touch, Ui.Touch), "+", Ui.Card, () => Zoom(1), Ui.Heading);
            // Marcher jusqu'à l'autre bout de la ville prend du temps : on peut toujours payer pour y être tout de suite.
            if (IsOnFoot)
                Ui.Button(page, new Rect(24f + view.x - 2f * Ui.Touch - 36f - 330f, 6f, 330f, Ui.Touch), "Voyage rapide", Ui.Card, () =>
                {
                    Close();
                    gps.OnTravel?.Invoke();
                }, Ui.Body, "rapide");
            side = Ui.Place(Ui.Rect(page, "Où aller"), new Rect(Ui.Width - Side - 24f, 0f, Side, Ui.Height));
            DrawMap();
            DrawSide();
        }

        public void Close()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            if (root != null) areas.Close();
            root = null;
        }

        /// <summary>Les couleurs des bâtiments.</summary>
        void Legend(RectTransform page)
        {
            float x = 32f;
            void Add(string name, Color tint)
            {
                Ui.Box(page, new Rect(x, Ui.Height - Footer + 19f, 24f, 24f), tint).pixelsPerUnitMultiplier = 6f;
                Ui.Label(page, new Rect(x + 34f, Ui.Height - Footer + 8f, 210f, 46f), name, Ui.Small, Ui.Muted);
                x += 34f + name.Length * 14.5f + 26f;
            }
            Add("Maisons", PlanGraphic.Homes);
            Add("Immeubles", PlanGraphic.Blocks);
            Add("Maquis", PlanGraphic.Food);
            Add("Commerces", PlanGraphic.Shops);
            Add("Lieux connus", PlanGraphic.Landmark);
        }

        void Zoom(int step)
        {
            int next = Mathf.Clamp(zoom + step, 0, Zooms.Length - 1);
            if (next == zoom) return;
            zoom = next;
            DrawMap();
        }

        void DrawMap()
        {
            Ui.Clear(frame);
            Vector2 size = view * Zooms[zoom];
            Ui.Box(frame, new Rect(Vector2.zero, view), StreetPlan.Land);
            content = Ui.Scroll(frame, new Rect(Vector2.zero, view), size);
            var scroll = content.parent.GetComponent<ScrollRect>();
            scroll.horizontal = scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            plan = new StreetPlan(content, size, StreetMap.Of(commune), Border, Touch);
            float spot = zoom == 0 ? 32f : 40f;
            plan.AddExits(Roads.Of(commune).Exits, id => client.World.City.FindPlace(id).Name);
            // Ma maison d'abord : son nom a toujours la place.
            if (home != null) plan.AddSpots(new[] { home }, spot + 8f, true);
            plan.AddSpots(Spots.Of(commune), spot, true);
            goal = plan.AddDot(GoalSize, Ui.GoldEdge, "drapeau");
            goal.gameObject.SetActive(false);
            car = plan.AddCar(CarSize);
            shownPath = null;
            if (zoom == 0) return;
            // Grossie, la carte s'ouvre sur la voiture.
            Vector2 at = plan.FromTop(lastCar, size);
            content.anchoredPosition = new Vector2(-Mathf.Clamp(at.x - view.x / 2f, 0f, size.x - view.x), Mathf.Clamp(at.y - view.y / 2f, 0f, size.y - view.y));
        }

        /// <summary>À chaque image : la voiture avance, le trajet suit.</summary>
        public void Tick(CarState state, bool hasGoal, MapPoint place, MapPoint[] path)
        {
            if (root == null) return;
            if (client.StreetCommuneId != commune || IsOnFoot != wasOnFoot)
            {
                Close();
                return;
            }
            lastCar = state.Place;
            plan.MoveCar(car, state);
            if (goal.gameObject.activeSelf != hasGoal) goal.gameObject.SetActive(hasGoal);
            if (hasGoal) plan.Move(goal, place);
            if (path != shownPath) plan.ShowPath(shownPath = path);
            plan.TrimPath(state.Place);
            if (TextNow() != shownText) DrawSide();
        }

        /// <summary>Ce que dit le haut de la fiche, sans les mètres : elle ne se redessine pas à chaque seconde.</summary>
        string TextNow() => client.Trip != null ? TripHud.Headline(client.Trip, client.World)
            : gps.ChosenSpot != null ? gps.ChosenSpot.Name : gps.Chosen.Length > 0 ? client.World.City.FindPlace(gps.Chosen).Name : "Où veux-tu aller ?";

        void DrawSide()
        {
            shownText = TextNow();
            Ui.Clear(side);
            Ui.CloseButton(side, Side, Close);
            Ui.Label(side, new Rect(0f, 6f, Side - 110f, 84f), shownText, Ui.Body);
            float bottom = Ui.Height - Ui.Touch - 20f;
            if (!CanChoose)
            {
                Ui.Label(side, new Rect(0f, 116f, Side, 160f), "Le trajet de ta course est tracé sur la carte. Tu choisiras une autre destination une fois la course finie.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                AddButton(bottom, true);
                return;
            }

            float y = 104f;
            if (!IsLocal)
            {
                float half = (Side - 10f) / 2f;
                Ui.Tab(side, new Rect(0f, y, half, Ui.Touch), "Ici", !isElsewhere, () => Turn(false));
                Ui.Tab(side, new Rect(half + 10f, y, half, Ui.Touch), "Ailleurs", isElsewhere, () => Turn(true));
                y += Ui.Touch + 12f;
            }
            DrawRows(new Rect(0f, y, Side, bottom - 14f - y));
            AddButton(bottom, gps.Chosen.Length > 0);
        }

        void AddButton(float y, bool hasGoal) =>
            Ui.Button(side, new Rect(0f, y, Side, Ui.Touch), !CanChoose ? "Revenir à la route" : hasGoal ? "C'est parti" : "Touche la carte", hasGoal ? Ui.Accent : Ui.Disabled, hasGoal ? Close : (Action)null, Ui.Body);

        void Turn(bool toElsewhere)
        {
            isElsewhere = toElsewhere;
            DrawSide();
        }

        void DrawRows(Rect area)
        {
            var spots = new List<Spot>();
            var communes = new List<Commune>();
            if (isElsewhere)
            {
                foreach (Commune other in client.World.City.Communes)
                    if (other.Id != Area.ParentId(commune)) communes.Add(other);
                int Steps(Commune other) => Roads.Between(commune, other.Id).Count;
                communes.Sort((a, b) => Steps(a) != Steps(b) ? Steps(a).CompareTo(Steps(b)) : string.CompareOrdinal(a.Name, b.Name));
            }
            else
            {
                if (home != null) spots.Add(home);
                spots.AddRange(Spots.Of(commune));
            }
            bool hasChoice = gps.Chosen.Length > 0;
            int count = spots.Count + communes.Count + (hasChoice ? 1 : 0) + (client.IsDriving ? 1 : 0), index = 0;
            RectTransform rows = Ui.Scroll(side, area, new Vector2(area.width, count * Row));
            void Add(string label, string note, string icon, Color tint, bool isChosen, Action onClick)
            {
                Image row = Ui.Box(rows, new Rect(0f, index++ * Row, area.width, Row - 8f), isChosen ? Ui.Accent : Ui.Card);
                Ui.MakeClickable(row, onClick);
                Color ink = isChosen ? Ui.Ink : Color.white;
                Image dot = Ui.Box(row.transform, new Rect(16f, 24f, 44f, 44f), tint, "_rond");
                Ui.Icon(dot.transform, new Rect(9f, 9f, 26f, 26f), icon, Ui.On(tint));
                Ui.Label(row.transform, new Rect(74f, 0f, area.width - (note.Length > 0 ? 160f : 90f), Row - 8f), label, Ui.Small, ink);
                if (note.Length > 0) Ui.Label(row.transform, new Rect(area.width - 100f, 0f, 84f, Row - 8f), note, Ui.Small, isChosen ? Ui.Ink : Ui.Muted, TextAnchor.MiddleRight);
            }
            if (hasChoice) Add("Sans destination", "", "fermer", Ui.Red, false, () => Choose("", null));
            // Le GPS mène au panneau du quartier, et l'on y tourne sans s'arrêter.
            if (client.IsDriving) Add("Quartiers et cités", "", "maison", Ui.GoldEdge, false, areas.Open);
            foreach (Spot spot in spots)
                Add(spot.Name, $"{Mathf.RoundToInt(StreetMap.Distance(lastCar, spot.Front))} m", StreetPlan.IconOf(spot.Kind), StreetPlan.ColorOf(spot.Kind), IsChosen(spot), () => Choose(commune, spot));
            foreach (Commune other in communes)
            {
                bool isMine = other == client.World.Commune;
                Add(isMine ? $"{other.Name}, chez moi" : other.Name, "", isMine ? "maison" : "carte", isMine ? Ui.GoldEdge : PlanGraphic.Landmark, gps.Chosen == other.Id, () => Choose(other.Id, null));
            }
        }

        /// <summary>Ma maison est recréée à chaque ouverture : on compare aussi le nom et la place.</summary>
        bool IsChosen(Spot spot) => gps.ChosenSpot != null && gps.Chosen == commune && gps.ChosenSpot.Name == spot.Name && StreetMap.Distance(gps.ChosenSpot.Mark, spot.Mark) < 0.1f;

        void Choose(string communeId, Spot spot)
        {
            gps.Choose(communeId, spot);
            DrawSide();
        }

        const string PointName = "Point choisi";

        /// <summary>Le lieu ou la sortie la plus proche du doigt, sinon l'endroit même.</summary>
        void Touch(MapPoint point)
        {
            if (!CanChoose) return;
            float nearest = plan.ToMeters(ReachUnits);
            Spot found = null;
            RoadExit way = null;
            void Try(Spot spot)
            {
                float distance = StreetMap.Distance(spot.Mark, point);
                if (distance >= nearest) return;
                nearest = distance;
                found = spot;
            }
            if (home != null) Try(home);
            foreach (Spot spot in Spots.Of(commune)) Try(spot);
            if (!IsLocal)
                foreach (RoadExit exit in Roads.Of(commune).Exits)
                {
                    float distance = StreetMap.Distance(exit.Place, point);
                    if (distance >= nearest) continue;
                    nearest = distance;
                    way = exit;
                }
            // Une sortie choisie, un lieu connu, ou n'importe quel point de la rue.
            if (way == null && found == null)
            {
                isElsewhere = false;
                Choose(commune, new Spot { Kind = SpotKind.Home, Name = PointName, Mark = point, Front = point });
            }
            else if (way != null)
            {
                isElsewhere = true;
                Choose(way.To, null);
            }
            else if (found != null)
            {
                isElsewhere = false;
                Choose(commune, found);
            }
        }
    }
}
