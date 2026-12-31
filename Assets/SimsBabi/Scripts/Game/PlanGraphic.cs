using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// La vraie carte d'une commune, dessinée d'après le plan qui sert aussi à construire la rue : sols, routes, passages, ponts et bâtiments,
    /// chacun à sa place, et les alentours que l'on voit au loin.
    /// </summary>
    public sealed class PlanGraphic : FlatGraphic, IPointerClickHandler
    {
        /// <summary>Mètres dessinés autour du plan, là où la rue continue.</summary>
        public const float Beyond = 56f;

        public static readonly Color Homes = new Color(0.82f, 0.56f, 0.43f), Blocks = new Color(0.62f, 0.62f, 0.68f), Food = new Color(0.96f, 0.6f, 0.2f),
            Shops = new Color(0.33f, 0.62f, 0.86f), Landmark = new Color(0.62f, 0.47f, 0.8f);
        static readonly Color Line = new Color(1f, 0.98f, 0.9f), Tree = new Color(0.4f, 0.62f, 0.36f, 0.85f), Boat = new Color(0.55f, 0.38f, 0.26f), Deck = new Color(0.46f, 0.48f, 0.54f, 0.72f),
            DeckEdge = new Color(0.93f, 0.93f, 0.95f, 0.8f), Rail = new Color(0.5f, 0.42f, 0.38f, 0.8f), Lamp = new Color(0.13f, 0.14f, 0.18f);

        // Les mêmes mesures que le décor de la rue (StreetView).
        const float DashStep = 5f, DashLength = 2.2f, DashStart = 1.5f, DashWidth = 0.34f;
        const float RingStart = 8f, RingStep = 14f, RingSpacing = 13.5f, RingSpread = 13f;
        const int Rings = 4;

        StreetMap street;
        float scale;
        Action<MapPoint> clicked;

        public static Color ColorOf(Ground ground)
        {
            switch (ground)
            {
                case Ground.Tarmac: return new Color(0.4f, 0.42f, 0.48f);
                case Ground.Trench: return new Color(0.3f, 0.32f, 0.38f);
                case Ground.Paving: return new Color(0.86f, 0.84f, 0.8f);
                case Ground.Tiles: return new Color(0.9f, 0.86f, 0.8f);
                case Ground.Grass: return new Color(0.67f, 0.81f, 0.56f);
                case Ground.Sand: return new Color(0.96f, 0.89f, 0.68f);
                case Ground.Water: return new Color(0.45f, 0.7f, 0.86f);
                case Ground.Pool: return new Color(0.45f, 0.82f, 0.9f);
                case Ground.Wood: return new Color(0.73f, 0.58f, 0.42f);
                default: return new Color(0.87f, 0.77f, 0.65f);
            }
        }

        /// <param name="onClick">Reçoit le point touché, en mètres ; null si la carte ne se touche pas.</param>
        public void Initialize(StreetMap newStreet, float newScale, Action<MapPoint> onClick)
        {
            street = newStreet;
            scale = newScale;
            clicked = onClick;
            raycastTarget = onClick != null;
            SetVerticesDirty();
        }

        Vector2 At(float x, float y) => rectTransform.rect.min + new Vector2(x + Beyond, y + Beyond) * scale;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (street == null) return;
            AddBox(mesh, -Beyond, -Beyond, street.Width + Beyond, street.Depth + Beyond, ColorOf(street.BaseGround));
            foreach (StreetZone zone in street.Zones)
            {
                if (zone.IsRound)
                {
                    float radius = (zone.MaxX - zone.MinX) / 2f;
                    var circle = new Vector2[40];
                    for (int i = 0; i < circle.Length; i++)
                    {
                        float angle = i * 2f * Mathf.PI / circle.Length;
                        circle[i] = At(zone.MinX + radius + radius * Mathf.Cos(angle), zone.MinY + radius + radius * Mathf.Sin(angle));
                    }
                    AddShape(mesh, circle, ColorOf(zone.Ground));
                    continue;
                }
                Spread(zone, out float minX, out float minY, out float maxX, out float maxY);
                AddBox(mesh, minX, minY, maxX, maxY, ColorOf(zone.Ground));
            }
            foreach (StreetZone zone in street.Zones)
                if (zone.HasLine || zone.Ground == Ground.Trench) AddDashes(mesh, zone);
            foreach (StreetProp prop in street.Props)
                if (prop.Model == "passage_pieton") AddCrossing(mesh, prop);
            AddSurroundings(mesh);
            foreach (StreetProp prop in street.Props) AddProp(mesh, prop);
            foreach (Crossing crossing in Crossing.Of(street.CommuneId)) AddLights(mesh, crossing);
            foreach (StreetProp prop in street.Props)
                if (prop.Deck != null) AddDeck(mesh, prop);
        }

        // ---------------------------------------------------------------- Le sol

        void AddBox(VertexHelper mesh, float minX, float minY, float maxX, float maxY, Color tint) =>
            AddShape(mesh, new[] { At(minX, minY), At(maxX, minY), At(maxX, maxY), At(minX, maxY) }, tint);

        /// <summary>Ce qui touche le bord du plan continue au-delà, comme dans la rue.</summary>
        void Spread(StreetZone zone, out float minX, out float minY, out float maxX, out float maxY)
        {
            minX = zone.MinX <= 0f ? -Beyond : zone.MinX;
            minY = zone.MinY <= 0f ? -Beyond : zone.MinY;
            maxX = zone.MaxX >= street.Width ? street.Width + Beyond : zone.MaxX;
            maxY = zone.MaxY >= street.Depth ? street.Depth + Beyond : zone.MaxY;
        }

        /// <summary>La ligne du milieu, coupée aux carrefours.</summary>
        void AddDashes(VertexHelper mesh, StreetZone road)
        {
            Spread(road, out float minX, out float minY, out float maxX, out float maxY);
            bool alongX = maxX - minX > maxY - minY;
            float middle = alongX ? (road.MinY + road.MaxY) / 2f : (road.MinX + road.MaxX) / 2f, high = alongX ? maxX : maxY;
            for (float p = (alongX ? minX : minY) + DashStart; p + DashLength < high; p += DashStep)
            {
                float q = p + DashLength;
                if (IsCovered(road, alongX ? p : middle, alongX ? middle : p) || IsCovered(road, alongX ? q : middle, alongX ? middle : q)) continue;
                if (alongX) AddBox(mesh, p, middle - DashWidth / 2f, q, middle + DashWidth / 2f, Line);
                else AddBox(mesh, middle - DashWidth / 2f, p, middle + DashWidth / 2f, q, Line);
            }
        }

        /// <summary>Vrai si une autre route passe ici, ou si un sol posé après la cache.</summary>
        bool IsCovered(StreetZone road, float x, float y)
        {
            x = Mathf.Clamp(x, 0f, street.Width - 0.01f);
            y = Mathf.Clamp(y, 0f, street.Depth - 0.01f);
            bool isAfter = false;
            foreach (StreetZone other in street.Zones)
            {
                if (other == road) isAfter = true;
                else if (other.Contains(x, y) && (isAfter || other.Ground == Ground.Tarmac)) return true;
            }
            return false;
        }

        void AddCrossing(VertexHelper mesh, StreetProp prop)
        {
            const float stripe = 0.55f, step = 1.1f;
            PropSize size = prop.Size;
            for (float y = -size.Y / 2f + step / 2f; y < size.Y / 2f; y += step)
                AddPart(mesh, prop, 0f, y, size.X, stripe, Line);
        }

        // ---------------------------------------------------------------- Ce qui est posé dessus

        /// <summary>Un rectangle vu depuis l'objet, tourné comme lui.</summary>
        void AddPart(VertexHelper mesh, StreetProp prop, float x, float y, float width, float depth, Color tint)
        {
            var corners = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                MapPoint way = prop.ToWorld(new MapPoint(x + (i == 0 || i == 3 ? -width : width) / 2f, y + (i < 2 ? -depth : depth) / 2f));
                corners[i] = At(prop.X + way.X, prop.Y + way.Y);
            }
            AddShape(mesh, corners, tint);
        }

        void AddRound(VertexHelper mesh, float x, float y, float radius, Color tint)
        {
            const int sides = 12;
            var points = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                points[i] = At(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius);
            }
            AddShape(mesh, points, tint);
        }

        void AddProp(VertexHelper mesh, StreetProp prop)
        {
            if (prop.Deck != null) return;
            PropSize size = prop.Size;
            if (IsPlant(prop.Model))
            {
                AddRound(mesh, prop.X, prop.Y, Mathf.Max(size.X, 2f) * 0.42f, Tree);
                return;
            }
            if (prop.Model == "rond_point" || prop.Model == "monument")
            {
                AddRound(mesh, prop.X, prop.Y, size.X / 2f, Line);
                AddRound(mesh, prop.X, prop.Y, size.X / 2f - 0.6f, ColorOf(Ground.Grass));
                AddRound(mesh, prop.X, prop.Y, size.X / 6f, Landmark);
                return;
            }
            if (TryColor(prop.Model, out Color tint)) AddBuilding(mesh, prop, tint);
        }

        void AddBuilding(VertexHelper mesh, StreetProp prop, Color tint)
        {
            const float wall = 0.35f;
            PropSize size = prop.Size;
            if (tint.a >= 1f) AddPart(mesh, prop, 0f, 0f, size.X, size.Y, new Color(tint.r * 0.62f, tint.g * 0.62f, tint.b * 0.62f));
            if (size.X > 4f * wall && size.Y > 4f * wall) AddPart(mesh, prop, 0f, 0f, size.X - 2f * wall, size.Y - 2f * wall, tint);
        }

        static bool IsPlant(string model) => model.StartsWith("arbre", StringComparison.Ordinal) || model.StartsWith("palmier", StringComparison.Ordinal)
            || model == "loin_arbre" || model == "bambou" || model == "fromager" || model == "buisson" || model == "haie" || model == "jardiniere" || model == "vasque";

        /// <summary>La couleur d'un bâtiment ; faux pour ce qu'une carte ne montre pas, comme un banc, un passant ou une voiture garée.</summary>
        static bool TryColor(string model, out Color tint)
        {
            bool Is(string start) => model.StartsWith(start, StringComparison.Ordinal);
            tint = Color.clear;
            if (Is("cour") || Is("concession") || Is("villa_close") || Is("bande_rouge") || Is("baraque") || Is("pente_") || Is("maison_") || model == "loin_cour" || model == "loin_villa") tint = Homes;
            else if (Is("immeuble_") || Is("residence") || Is("bureaux") || model == "grand_bloc" || model == "entrepot" || Is("tour_") || model == "loin_immeuble" || model == "loin_tour") tint = Blocks;
            else if (model == "maquis" || model == "garbadrome" || model == "gril" || model == "comptoir") tint = Food;
            else if (Is("etals_") || model == "kiosque" || model == "distributeur" || model == "halle" || model == "centre_commercial" || Is("station") || Is("quai_gare") || model == "gare_lagunaire") tint = Shops;
            else if (Is("mosquee") || model == "mairie" || model == "cathedrale" || model == "chapelle" || model == "pyramide" || model == "universite" || model == "palais" || model == "hotel"
                || model == "phare" || model == "scene") tint = Landmark;
            // On roule sous le péage : la route se voit au travers.
            else if (model == "peage") tint = new Color(Landmark.r, Landmark.g, Landmark.b, 0.6f);
            else if (model == "pirogue" || model == "bateau_bus") tint = Boat;
            return tint.a > 0f;
        }

        void AddDeck(VertexHelper mesh, StreetProp prop)
        {
            StreetDeck deck = prop.Deck;
            // La trémie est déjà creusée dans le sol, et un pont lointain ne se voit pas d'ici.
            if (deck.Kind == DeckKind.Trench || !IsNear(prop.X, prop.Y)) return;
            const float edge = 0.4f;
            AddPart(mesh, prop, 0f, 0f, deck.Length, deck.Width, deck.Kind == DeckKind.Rail ? Rail : Deck);
            foreach (float side in new[] { -1f, 1f }) AddPart(mesh, prop, 0f, side * (deck.Width - edge) / 2f, deck.Length, edge, DeckEdge);
        }

        bool IsNear(float x, float y) => x > -Beyond && y > -Beyond && x < street.Width + Beyond && y < street.Depth + Beyond;

        /// <summary>Un petit feu à deux coins du carrefour.</summary>
        void AddLights(VertexHelper mesh, Crossing crossing)
        {
            const float width = 0.9f, height = 2.3f, lamp = 0.3f;
            foreach (bool isFirst in new[] { true, false })
            {
                float x = isFirst ? crossing.MinX - width : crossing.MaxX + width, y = isFirst ? crossing.MaxY + height / 2f + 0.2f : crossing.MinY - height / 2f - 0.2f;
                AddBox(mesh, x - width / 2f, y - height / 2f, x + width / 2f, y + height / 2f, Lamp);
                AddRound(mesh, x, y + 0.7f, lamp, Ui.Red);
                AddRound(mesh, x, y, lamp, new Color(1f, 0.72f, 0.2f));
                AddRound(mesh, x, y - 0.7f, lamp, Ui.Accent);
            }
        }

        /// <summary>Les premiers rangs de bâtiments autour du plan, choisis et posés comme dans StreetView.BuildHorizon.</summary>
        void AddSurroundings(VertexHelper mesh)
        {
            Decor decor = Decor.Of(street.CommuneId);
            for (int ring = 0; ring < Rings; ring++)
            {
                float distance = RingStart + ring * RingStep, spread = ring * RingSpread;
                for (float x = -12f - spread; x < street.Width + 14f + spread; x += RingSpacing)
                {
                    AddFar(mesh, decor, x, street.Depth + distance, 0f, ring);
                    AddFar(mesh, decor, x, -distance, 180f, ring);
                }
                for (float y = 4f - spread; y < street.Depth + spread; y += RingSpacing)
                {
                    AddFar(mesh, decor, -distance, y, -90f, ring);
                    AddFar(mesh, decor, street.Width + distance, y, 90f, ring);
                }
            }
        }

        void AddFar(VertexHelper mesh, Decor decor, float x, float y, float yaw, int ring)
        {
            if (!Plots.HasRoom(street, x, y)) return;
            string[] models = ring > 0 ? decor.Skyline : decor.Buildings;
            AddProp(mesh, new StreetProp { Model = models[Mathf.RoundToInt(Mathf.Abs(x * 3f + y * 7f)) % models.Length], X = x, Y = y, Yaw = yaw });
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (clicked == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
            Vector2 meters = (local - rectTransform.rect.min) / scale - Vector2.one * Beyond;
            clicked(new MapPoint(meters.x, meters.y));
        }
    }
}
