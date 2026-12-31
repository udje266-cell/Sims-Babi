using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

using Spot = SimsBabi.Core.Online.Spot;

namespace SimsBabi.Game
{
    /// <summary>
    /// La carte d'une commune : son vrai plan, les lieux, les sorties, le trajet et des repères que l'on déplace.
    /// Entière, le nord en haut ; ou de près, la voiture au milieu et la route devant elle vers le haut.
    /// </summary>
    public sealed class StreetPlan
    {
        public static readonly Color Land = new Color(0.87f, 0.77f, 0.65f);
        static readonly Color Pill = new Color(0.1f, 0.11f, 0.15f, 0.92f), ExitPill = new Color(0.08f, 0.35f, 0.24f, 0.96f);
        /// <summary>Points du trait entre la voiture et l'endroit où il la rejoint.</summary>
        const int JoinPoints = 3;
        const float RouteWidth = 9f, LabelHeight = 32f, LetterWidth = 13.6f, LabelPad = 11f;

        /// <summary>Place laissée au drapeau d'arrivée, au bout de la route.</summary>
        const float BesideGoal = 24f;

        /// <summary>De près, la voiture est un peu sous le milieu : on voit plus loin devant.</summary>
        const float LookAhead = 0.17f;

        readonly StreetMap street;
        readonly Vector2 view;
        readonly RectTransform turn, root;
        readonly RouteGraphic route;
        readonly float scale;
        readonly bool isClose;

        /// <summary>Ce qui reste droit quand la carte tourne.</summary>
        readonly List<RectTransform> upright = new List<RectTransform>();
        readonly List<Rect> taken = new List<Rect>();
        MapPoint[] path;
        int passed = -1;
        MapPoint middle;
        float heading;

        public string CommuneId => street.CommuneId;

        /// <summary>Le plan entier, au milieu de l'espace donné.</summary>
        /// <param name="border">Place laissée autour, pour les noms des sorties.</param>
        public StreetPlan(Transform parent, Vector2 size, StreetMap map, float border = 12f, Action<MapPoint> onClick = null)
            : this(parent, size, map, Mathf.Min((size.x - 2f * border) / map.Width, (size.y - 2f * border) / map.Depth), false, onClick) =>
            Center(new MapPoint(map.Width / 2f, map.Depth / 2f), Vector2.zero);

        /// <summary>La rue de près ; appeler Follow à chaque image.</summary>
        /// <param name="metersAcross">Mètres visibles sur la largeur.</param>
        public static StreetPlan Close(Transform parent, Vector2 size, StreetMap map, float metersAcross) => new StreetPlan(parent, size, map, size.x / metersAcross, true, null);

        StreetPlan(Transform parent, Vector2 size, StreetMap map, float newScale, bool isFollowing, Action<MapPoint> onClick)
        {
            street = map;
            view = size;
            scale = newScale;
            isClose = isFollowing;
            turn = Ui.Rect(parent, "Carte");
            turn.anchorMin = turn.anchorMax = turn.pivot = Vector2.one * 0.5f;
            turn.sizeDelta = Vector2.zero;
            root = Ui.Rect(turn, "Plan");
            root.anchorMin = root.anchorMax = Vector2.one * 0.5f;
            root.pivot = Vector2.zero;
            root.sizeDelta = new Vector2(street.Width + 2f * PlanGraphic.Beyond, street.Depth + 2f * PlanGraphic.Beyond) * scale;
            root.gameObject.AddComponent<PlanGraphic>().Initialize(street, scale, onClick);
            RectTransform ribbon = Ui.Fill(root, "Trajet");
            ribbon.pivot = Vector2.zero;
            ribbon.offsetMin = ribbon.offsetMax = Vector2.zero;
            route = ribbon.gameObject.AddComponent<RouteGraphic>();
            route.raycastTarget = false;
        }

        /// <summary>Du plan vers le coin bas gauche du dessin.</summary>
        Vector2 At(MapPoint place) => new Vector2(place.X + PlanGraphic.Beyond, place.Y + PlanGraphic.Beyond) * scale;

        /// <summary>Position d'un lieu depuis le coin haut gauche de l'espace, pour le plan entier.</summary>
        public Vector2 FromTop(MapPoint place, Vector2 size) => new Vector2(size.x / 2f + (place.X - street.Width / 2f) * scale, size.y / 2f - (place.Y - street.Depth / 2f) * scale);

        public float ToMeters(float units) => units / scale;

        void Center(MapPoint place, Vector2 offset)
        {
            turn.anchoredPosition = offset;
            root.anchoredPosition = -At(place);
        }

        /// <summary>Garde la voiture au même endroit de l'écran, et la route devant elle vers le haut.</summary>
        public void Follow(CarState car)
        {
            middle = car.Place;
            Center(middle, new Vector2(0f, -view.y * LookAhead));
            if (Mathf.Abs(Mathf.DeltaAngle(heading, car.Heading)) < 0.2f) return;
            heading = car.Heading;
            turn.localRotation = Quaternion.Euler(0f, 0f, heading);
            foreach (RectTransform item in upright) KeepUpright(item);
        }

        void KeepUpright(RectTransform item) => item.localRotation = Quaternion.Euler(0f, 0f, -heading);

        // ---------------------------------------------------------------- Le trajet

        /// <summary>Trace le trajet, ou l'efface s'il est vide.</summary>
        public void ShowPath(MapPoint[] newPath)
        {
            path = newPath;
            passed = -1;
            if (path == null) route.Show(Array.Empty<Vector2>(), 0f);
        }

        /// <summary>Le trajet part toujours de la voiture : ce qui est derrière elle s'efface.</summary>
        public void TrimPath(MapPoint car)
        {
            if (path == null || path.Length == 0) return;
            const int near = 30;
            int first = Mathf.Max(0, passed), best = first;
            for (int i = first; i < Mathf.Min(path.Length, first + near); i++)
                if (StreetMap.Distance(path[i], car) < StreetMap.Distance(path[best], car)) best = i;
            if (best == passed) return;
            passed = best;
            var points = new List<Vector2> { At(car) };
            // La voiture n'est pas toujours au milieu de sa voie : le trait la rejoint quelques mètres plus loin.
            for (int i = Mathf.Min(best + JoinPoints, path.Length - 1); i < path.Length; i++) points.Add(At(path[i]));
            route.Show(points, isClose ? RouteWidth : RouteWidth - 2f);
        }

        // ---------------------------------------------------------------- Les repères

        /// <summary>Un rond, son centre sur le point donné à Move.</summary>
        public RectTransform AddDot(float size, Color color, string icon = null) => AddDot(size, color, icon, 4f);

        RectTransform AddDot(float size, Color color, string icon, float pad)
        {
            Image dot = Ui.Box(root, new Rect(0f, 0f, size, size), color, "_rond");
            RectTransform rect = dot.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.one * 0.5f;
            if (icon != null) Ui.Icon(rect, new Rect(pad, pad, size - 2f * pad, size - 2f * pad), icon, Ui.On(color));
            upright.Add(rect);
            KeepUpright(rect);
            return rect;
        }

        public RectTransform AddCar(float size)
        {
            RectTransform dot = AddDot(size, Color.white);
            RectTransform arrow = Ui.Rect(dot, "Flèche");
            arrow.anchorMin = arrow.anchorMax = arrow.pivot = Vector2.one * 0.5f;
            arrow.sizeDelta = Vector2.one * (size * 0.68f);
            var shape = arrow.gameObject.AddComponent<ArrowGraphic>();
            shape.color = new Color(0.08f, 0.36f, 0.86f);
            shape.raycastTarget = false;
            return dot;
        }

        /// <summary>Pose un repère, son centre sur le point.</summary>
        public void Move(RectTransform dot, MapPoint place) => dot.anchoredPosition = At(place);

        public void MoveCar(RectTransform dot, CarState car)
        {
            Move(dot, car.Place);
            // De près, c'est la carte qui tourne et la flèche reste vers le haut.
            if (!isClose) dot.GetChild(0).localRotation = Quaternion.Euler(0f, 0f, -car.Heading);
        }

        /// <summary>De près : où poser, par rapport au milieu de l'espace, un repère qui reste au bord quand le lieu est trop loin.</summary>
        /// <param name="isInside">Vrai si le lieu lui-même est visible.</param>
        public Vector2 Edge(MapPoint place, float inset, out bool isInside)
        {
            float angle = heading * Mathf.Deg2Rad, x = (place.X - middle.X) * scale, y = (place.Y - middle.Y) * scale;
            var car = new Vector2(0f, -view.y * LookAhead);
            var way = new Vector2(x * Mathf.Cos(angle) - y * Mathf.Sin(angle), x * Mathf.Sin(angle) + y * Mathf.Cos(angle));
            float reach = 1f, right = view.x / 2f - inset, top = (way.y > 0f ? view.y / 2f - car.y : view.y / 2f + car.y) - inset;
            if (Mathf.Abs(way.x) > right) reach = right / Mathf.Abs(way.x);
            if (Mathf.Abs(way.y) * reach > top) reach = top / Mathf.Abs(way.y);
            isInside = reach >= 1f;
            return car + way * reach;
        }

        /// <summary>Les lieux de la commune ; avec leur nom là où il y a la place.</summary>
        public void AddSpots(IReadOnlyList<Spot> spots, float size, bool withNames)
        {
            foreach (Spot spot in spots) AddSpot(spot, size);
            if (!withNames) return;
            foreach (Spot spot in spots) AddName(spot, size);
        }

        public void AddSpot(Spot spot, float size)
        {
            Move(AddDot(size, ColorOf(spot.Kind), IconOf(spot.Kind), size * 0.2f), spot.Mark);
            taken.Add(Around(At(spot.Mark), size, size));
        }

        static Rect Around(Vector2 center, float width, float height) => new Rect(center.x - width / 2f, center.y - height / 2f, width, height);

        /// <summary>Mètres entre les deux chaussées d'un même boulevard.</summary>
        const float SameRoad = 16f;

        static float WidthOf(string name) => name.Length * LetterWidth + 2f * LabelPad;

        public void AddName(Spot spot, float size)
        {
            float width = WidthOf(spot.Name), side = (size + width) / 2f + 2f, above = (size + LabelHeight) / 2f + 1f;
            Vector2 center = At(spot.Mark), middleOfPlan = At(new MapPoint(street.Width / 2f, street.Depth / 2f)), low = middleOfPlan - view / 2f, high = middleOfPlan + view / 2f;
            foreach (Vector2 way in new[] { new Vector2(side, 0f), new Vector2(-side, 0f), new Vector2(0f, above), new Vector2(0f, -above), new Vector2(side - size, above), new Vector2(size - side, above), new Vector2(side - size, -above), new Vector2(size - side, -above),
                new Vector2(0f, 2f * above), new Vector2(0f, -2f * above) })
            {
                Rect area = Around(center + way, width, LabelHeight);
                if (area.xMin < low.x || area.xMax > high.x || area.yMin < low.y || area.yMax > high.y || taken.Exists(other => other.Overlaps(area))) continue;
                AddPill(center + way, width, spot.Name, Pill, Color.white);
                taken.Add(area);
                return;
            }
        }

        RectTransform AddPill(Vector2 center, float width, string text, Color color, Color ink)
        {
            RectTransform rect = Ui.Rect(root, text);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = new Vector2(width, LabelHeight);
            rect.anchoredPosition = center;
            Ui.Pane(rect, new Rect(0f, 0f, width, LabelHeight), color, LabelHeight / 2f, color);
            // La pastille est à côté du texte, pas derrière : le style Clair croirait le fond blanc.
            Ui.Label(rect, new Rect(0f, 0f, width, LabelHeight), text, SmallText, ink, TextAnchor.MiddleCenter).color = ink;
            upright.Add(rect);
            KeepUpright(rect);
            return rect;
        }

        /// <summary>La plus petite taille lisible sur un téléphone.</summary>
        const int SmallText = 24;

        /// <summary>Le nom de la commune voisine, au bout de chaque route.</summary>
        public void AddExits(IReadOnlyList<RoadExit> exits, Func<string, string> nameOf)
        {
            for (int i = 0; i < exits.Count; i++)
            {
                RoadExit exit = exits[i];
                // On n'annonce pas une route coupée.
                if (!exit.IsOnRoad) continue;
                // Les deux chaussées d'un boulevard : un seul nom, comme sur un panneau.
                if (i > 0 && exits[i - 1].To == exit.To && exits[i - 1].Side == exit.Side && StreetMap.Distance(exits[i - 1].Place, exit.Place) < SameRoad) continue;
                string name = "Vers " + nameOf(exit.To);
                float width = WidthOf(name);
                bool isAlongX = exit.Side == Side.West || exit.Side == Side.East;
                float sign = exit.Side == Side.West || exit.Side == Side.South ? -1f : 1f;
                Vector2 center = At(exit.Place);
                // Le plan entier garde le nom dans le cadre ; de près, il est posé sur la route.
                if (!isClose)
                {
                    float room = isAlongX ? (view.x - street.Width * scale) / 2f - width / 2f - 6f : (view.y - street.Depth * scale) / 2f - LabelHeight / 2f - 6f;
                    float beyond = Mathf.Min(room, (isAlongX ? width : LabelHeight) / 2f + BesideGoal);
                    center += isAlongX ? new Vector2(sign * beyond, 0f) : new Vector2(0f, sign * beyond);
                }
                Rect area = Around(center, width, LabelHeight);
                // Au coin d'un plan, deux noms peuvent se gêner : le premier reste.
                if (taken.Exists(other => other.Overlaps(area))) continue;
                AddPill(center, width, name, ExitPill, Color.white);
                taken.Add(area);
            }
        }

        public static string IconOf(SpotKind kind)
        {
            switch (kind)
            {
                case SpotKind.Home: return "maison";
                case SpotKind.Food: return "repas";
                case SpotKind.Agency: return "telephone";
                case SpotKind.Station: return "gaz";
                case SpotKind.Wave:
                case SpotKind.Cash:
                case SpotKind.Toll: return "argent";
                default: return "etoile";
            }
        }

        public static Color ColorOf(SpotKind kind)
        {
            switch (kind)
            {
                case SpotKind.Home: return Ui.GoldEdge;
                case SpotKind.Food: return new Color(0.86f, 0.4f, 0.08f);
                case SpotKind.Agency: return new Color(0.15f, 0.42f, 0.72f);
                case SpotKind.Wave: return new Color(0.08f, 0.55f, 0.62f);
                case SpotKind.Cash: return PhoneScreen.ColorOf("vague");
                case SpotKind.Station: return new Color(0.75f, 0.2f, 0.22f);
                case SpotKind.Toll: return new Color(0.35f, 0.36f, 0.42f);
                default: return new Color(0.45f, 0.3f, 0.66f);
            }
        }
    }
}
