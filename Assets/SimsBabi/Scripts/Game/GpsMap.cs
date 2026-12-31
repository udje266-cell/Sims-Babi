using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using Spot = SimsBabi.Core.Online.Spot;

namespace SimsBabi.Game
{
    /// <summary>
    /// La carte en plein écran. Elle s'ouvre sur toute la ville ; en grossissant, on voit une commune, ses rues et ses lieux.
    /// On la glisse, et l'on touche un lieu pour y aller.
    /// </summary>
    sealed class GpsMap
    {
        static readonly Color Back = Color.white;
        static readonly float[] Zooms = { 1f, 1.7f, 2.6f };
        static readonly Color Lagoon = new Color(0.6f, 0.79f, 0.9f), Coast = new Color(0.98f, 0.97f, 0.94f), Highway = new Color(0.95f, 0.72f, 0.3f), Ink = new Color(0.12f, 0.15f, 0.2f);
        static readonly Color Around = new Color(0.8f, 0.83f, 0.8f), Mine = new Color(0.62f, 0.8f, 0.98f), Goal = new Color(1f, 0.83f, 0.55f), Trail = new Color(0.98f, 0.45f, 0.1f, 0.95f);

        /// <summary>Des verts et des sables proches : deux communes voisines se distinguent sans bariolage.</summary>
        static readonly Color[] Lands = { new Color(0.86f, 0.9f, 0.78f), new Color(0.92f, 0.88f, 0.76f), new Color(0.8f, 0.88f, 0.8f), new Color(0.94f, 0.91f, 0.84f) };

        /// <summary>Le niveau de toute la ville, avant ceux d'une commune.</summary>
        const int WholeCity = -1;

        /// <summary>Écart des doigts qui fait passer au niveau suivant.</summary>
        const float PinchStep = 1.3f;
        const float Side = 420f, Header = 104f, Footer = 60f, Border = 64f, Row = 100f, CarSize = 46f, GoalSize = 46f, ReachUnits = 46f;

        readonly RectTransform parent;
        readonly OnlineClient client;
        readonly Gps gps;
        readonly AreaMenu areas;
        RectTransform root, frame, content, side, car, goal, legend;
        StreetPlan plan;
        CityMap cityMap;
        Text title;
        Spot home;
        MapPoint[] shownPath;
        MapPoint lastCar;
        Vector2 view;
        string commune = "", shown = "", shownText = "";
        int zoom;
        float pinch;
        bool isElsewhere, wasOnFoot;

        public GpsMap(RectTransform parent, OnlineClient client, Gps gps, AreaMenu areas)
        {
            this.parent = parent;
            this.client = client;
            this.gps = gps;
            this.areas = areas;
        }

        public bool IsOpen => root != null;

        /// <summary>Vrai quand la rue montrée est celle où l'on est.</summary>
        bool IsHere => shown == commune;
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
            shown = commune = client.StreetCommuneId;
            lastCar = gps.Where().Place;
            isElsewhere = gps.Chosen.Length > 0 && gps.Chosen != commune;
            zoom = WholeCity;
            pinch = 0f;
            root = MapScreen.Cover(parent, "Carte", out RectTransform page);
            root.GetComponent<Image>().color = Back;
            title = Ui.Label(page, new Rect(32f, 6f, 470f, Ui.Touch), "", Ui.Title);
            view = new Vector2(Ui.Width - Side - 72f, Ui.Height - Header - Footer);
            frame = Ui.Place(Ui.Rect(page, "Cadre"), new Rect(24f, Header, view.x, view.y));
            legend = Ui.Rect(page, "Légende");
            Ui.Place(legend, new Rect(0f, Ui.Height - Footer, view.x + 40f, Footer));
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
        void Legend()
        {
            Ui.Clear(legend);
            float x = 32f;
            void Add(string name, Color tint)
            {
                Ui.Box(legend, new Rect(x, 19f, 24f, 24f), tint).pixelsPerUnitMultiplier = 6f;
                Ui.Label(legend, new Rect(x + 34f, 8f, 210f, 46f), name, Ui.Small, Ui.Muted);
                x += 34f + name.Length * 14.5f + 26f;
            }
            if (zoom == WholeCity)
            {
                Ui.Label(legend, new Rect(32f, 8f, 1400f, 46f), "Touche une commune pour voir ses rues. Carte © les contributeurs d'OpenStreetMap", Ui.Small, Ui.Muted);
                return;
            }
            Add("Maisons", PlanGraphic.Homes);
            Add("Immeubles", PlanGraphic.Blocks);
            Add("Maquis", PlanGraphic.Food);
            Add("Commerces", PlanGraphic.Shops);
            Add("Lieux connus", PlanGraphic.Landmark);
        }

        void Zoom(int step)
        {
            // D'un quartier, on recule d'abord sur sa commune, puis sur la ville.
            if (step < 0 && zoom == 0 && Area.IsArea(shown))
            {
                Show(Area.ParentId(shown));
                return;
            }
            int next = Mathf.Clamp(zoom + step, WholeCity, Zooms.Length - 1);
            if (next == zoom) return;
            // De la ville, on grossit sur l'endroit où l'on est.
            if (zoom == WholeCity) shown = commune;
            zoom = next;
            DrawMap();
            DrawSide();
        }

        /// <summary>Les rues d'une commune, même si l'on n'y est pas.</summary>
        void Show(string communeId)
        {
            shown = communeId;
            zoom = 0;
            isElsewhere = false;
            DrawMap();
            DrawSide();
        }

        /// <summary>Deux doigts qui s'écartent ou se rapprochent : un niveau à la fois.</summary>
        void Pinch()
        {
            Touchscreen screen = Touchscreen.current;
            Vector2 first = default;
            int count = 0;
            float spread = 0f;
            if (screen != null)
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed) continue;
                    Vector2 at = touch.position.ReadValue();
                    if (count++ == 0) first = at;
                    else if (count == 2) spread = (at - first).magnitude;
                }
            if (count != 2 || spread < 1f)
            {
                pinch = 0f;
                return;
            }
            if (pinch == 0f) pinch = spread;
            else if (spread > pinch * PinchStep || spread < pinch / PinchStep)
            {
                int step = spread > pinch ? 1 : -1;
                pinch = spread;
                Zoom(step);
            }
        }

        /// <summary>Toute la ville : la lagune, les communes, les grands axes, et où l'on est.</summary>
        void DrawCity()
        {
            title.text = client.World.City.Name;
            Ui.Box(frame, new Rect(Vector2.zero, view), Lagoon);
            cityMap ??= CityMap.Parse(Resources.Load<TextAsset>(client.World.City.Id + "_carte").text);
            RectTransform area = Ui.Place(Ui.Rect(frame, "Ville"), new Rect(24f, 16f, view.x - 48f, view.y - 32f));
            MapGraphic graphic = area.gameObject.AddComponent<MapGraphic>();
            graphic.Border = Coast;
            graphic.Road = Highway;
            graphic.BorderWidth = 4f;
            graphic.RoadWidth = 5f;
            string here = Area.ParentId(commune), to = gps.Chosen.Length > 0 ? Area.ParentId(gps.Chosen) : "";
            graphic.Initialize(cityMap, id => client.World.City.Find(id) == null ? Around : id == here ? Mine : id == to ? Goal : Lands[Mathf.Abs(IndexOf(id)) % Lands.Length], touched =>
            {
                if (client.World.City.Find(touched.CommuneId) != null) Show(touched.CommuneId);
            });
            if (to.Length > 0 && to != here)
            {
                var stops = new List<MapPoint> { CenterOf(here) };
                foreach (string stop in Roads.Between(here, to)) stops.Add(CenterOf(stop));
                graphic.Trail = stops.ToArray();
                graphic.TrailColor = Trail;
            }
            string mine = client.World.HasHome && client.World.Commune != null ? Area.ParentId(client.World.Commune.Id) : "";
            var placed = new List<Rect>();
            foreach (Commune each in client.World.City.Communes)
            {
                Vector2 center = graphic.ToLocal(each.X, each.Y) - graphic.rectTransform.rect.center;
                // Les signes d'abord, juste au-dessus du nom.
                float pin = -((each.Id == here ? 1 : 0) + (each.Id == mine ? 1 : 0) + (each.Id == to ? 1 : 0) - 1) * 27f;
                void Pin(string icon, Color tint)
                {
                    Vector2 at = center + new Vector2(pin, 42f);
                    pin += 54f;
                    Image dot = Centered(area, at, new Vector2(50f, 50f), tint, "_rond");
                    dot.raycastTarget = false;
                    Ui.Icon(dot.transform, new Rect(10f, 10f, 30f, 30f), icon, Ui.On(tint));
                    placed.Add(new Rect(at.x - 25f, at.y - 25f, 50f, 50f));
                }
                if (each.Id == here) Pin(IsOnFoot ? "humeur" : "voiture", Ui.Accent);
                if (each.Id == mine) Pin("maison", Ui.GoldEdge);
                if (each.Id == to) Pin("drapeau", Ui.Red);
            }
            foreach (Commune each in client.World.City.Communes)
            {
                Vector2? spot = MapScreen.FreeSpot(graphic.ToLocal(each.X, each.Y) - graphic.rectTransform.rect.center, each.Name.Length * 15f, placed);
                if (spot == null) continue;
                Image label = Centered(area, spot.Value, new Vector2(240f, 40f), Color.clear, null);
                label.raycastTarget = false;
                Text name = Ui.Label(label.transform, new Rect(0f, 0f, 240f, 40f), each.Name, Ui.Small, Ink, TextAnchor.MiddleCenter);
                name.raycastTarget = false;
                var halo = name.gameObject.AddComponent<Outline>();
                halo.effectColor = new Color(1f, 1f, 1f, 0.9f);
                halo.effectDistance = new Vector2(2f, -2f);
            }
        }

        static Image Centered(RectTransform area, Vector2 at, Vector2 size, Color tint, string sprite)
        {
            RectTransform rect = Ui.Rect(area, "Repère");
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = size;
            rect.anchoredPosition = at;
            return sprite == null ? Ui.Box(rect, new Rect(Vector2.zero, size), tint) : Ui.Box(rect, new Rect(Vector2.zero, size), tint, sprite);
        }

        int IndexOf(string communeId)
        {
            IReadOnlyList<Commune> all = client.World.City.Communes;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Id == communeId) return i;
            return 0;
        }

        MapPoint CenterOf(string communeId)
        {
            Commune place = client.World.City.Find(communeId);
            return new MapPoint(place.X, place.Y);
        }

        void DrawMap()
        {
            Ui.Clear(frame);
            Legend();
            plan = null;
            car = goal = null;
            shownPath = null;
            if (zoom == WholeCity)
            {
                DrawCity();
                return;
            }
            title.text = client.World.City.FindPlace(shown).Name;
            Vector2 size = view * Zooms[zoom];
            Ui.Box(frame, new Rect(Vector2.zero, view), StreetPlan.Land);
            content = Ui.Scroll(frame, new Rect(Vector2.zero, view), size);
            var scroll = content.parent.GetComponent<ScrollRect>();
            scroll.horizontal = scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            plan = new StreetPlan(content, size, StreetMap.Of(shown), Border, Touch);
            float spot = zoom == 0 ? 32f : 40f;
            plan.AddExits(Roads.Of(shown).Exits, id => client.World.City.FindPlace(id).Name);
            // Ma maison d'abord : son nom a toujours la place.
            if (home != null && IsHere) plan.AddSpots(new[] { home }, spot + 8f, true);
            plan.AddSpots(Spots.Of(shown), spot, true);
            goal = plan.AddDot(GoalSize, Ui.GoldEdge, "drapeau");
            goal.gameObject.SetActive(false);
            car = plan.AddCar(CarSize);
            car.gameObject.SetActive(IsHere);
            if (zoom == 0) return;
            // Grossie, la carte s'ouvre sur la voiture.
            Vector2 at = IsHere ? plan.FromTop(lastCar, size) : size / 2f;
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
            if (TextNow() != shownText) DrawSide();
            Pinch();
            if (plan == null || !IsHere) return;
            plan.MoveCar(car, state);
            if (goal.gameObject.activeSelf != hasGoal) goal.gameObject.SetActive(hasGoal);
            if (hasGoal) plan.Move(goal, place);
            if (path != shownPath) plan.ShowPath(shownPath = path);
            plan.TrimPath(state.Place);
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
                Ui.Tab(side, new Rect(0f, y, half, Ui.Touch), IsHere ? "Ici" : "Lieux", !isElsewhere, () => Turn(false));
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
                if (home != null && IsHere) spots.Add(home);
                spots.AddRange(Spots.Of(shown));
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
                Add(spot.Name, IsHere ? $"{Mathf.RoundToInt(StreetMap.Distance(lastCar, spot.Front))} m" : "", StreetPlan.IconOf(spot.Kind), StreetPlan.ColorOf(spot.Kind), IsChosen(spot), () => Choose(shown, spot));
            foreach (Commune other in communes)
            {
                bool isMine = other == client.World.Commune;
                Add(isMine ? $"{other.Name}, chez moi" : other.Name, "", isMine ? "maison" : "carte", isMine ? Ui.GoldEdge : PlanGraphic.Landmark, gps.Chosen == other.Id, () => Choose(other.Id, null));
            }
        }

        /// <summary>Ma maison est recréée à chaque ouverture : on compare aussi le nom et la place.</summary>
        bool IsChosen(Spot spot) => gps.ChosenSpot != null && gps.Chosen == shown && gps.ChosenSpot.Name == spot.Name && StreetMap.Distance(gps.ChosenSpot.Mark, spot.Mark) < 0.1f;

        void Choose(string communeId, Spot spot)
        {
            gps.Choose(communeId, spot);
            // Le drapeau et le chemin changent aussi sur la ville.
            if (zoom == WholeCity) DrawMap();
            DrawSide();
        }

        const string PointName = "Point choisi";

        /// <summary>Le lieu ou la sortie la plus proche du doigt, sinon l'endroit même.</summary>
        void Touch(MapPoint point)
        {
            if (!CanChoose || IsLocal && !IsHere) return;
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
            if (home != null && IsHere) Try(home);
            foreach (Spot spot in Spots.Of(shown)) Try(spot);
            if (!IsLocal)
                foreach (RoadExit exit in Roads.Of(shown).Exits)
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
                Choose(shown, new Spot { Kind = SpotKind.Home, Name = PointName, Mark = point, Front = point });
            }
            else if (way != null)
            {
                isElsewhere = true;
                Choose(way.To, null);
            }
            else if (found != null)
            {
                isElsewhere = false;
                Choose(shown, found);
            }
        }
    }
}
