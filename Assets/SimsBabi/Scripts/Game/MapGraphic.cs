using System;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Dessine la vraie carte de la ville et signale la commune touchée.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapGraphic : MaskableGraphic, IPointerClickHandler
    {
        public Color Border = new Color(1f, 1f, 1f, 0.95f);
        public Color Road = new Color(1f, 0.97f, 0.85f, 0.75f);

        /// <summary>Épaisseur des contours et des routes.</summary>
        public float BorderWidth = 2.2f, RoadWidth = 1.6f;

        /// <summary>Le trajet choisi, de commune en commune, ou null.</summary>
        public MapPoint[] Trail;
        public Color TrailColor;

        CityMap map;
        Func<string, Color> colorOf;
        Action<MapArea> clicked;
        Vector2 min, max;

        public void Initialize(CityMap newMap, Func<string, Color> newColorOf, Action<MapArea> onClick)
        {
            map = newMap;
            colorOf = newColorOf;
            clicked = onClick;
            min = Vector2.one * float.MaxValue;
            max = Vector2.one * float.MinValue;
            foreach (MapArea area in map.Areas)
                foreach (MapPolygon polygon in area.Polygons)
                    foreach (MapPoint p in polygon.Points)
                    {
                        min = Vector2.Min(min, new Vector2(p.X, p.Y));
                        max = Vector2.Max(max, new Vector2(p.X, p.Y));
                    }
            SetVerticesDirty();
        }

        float Scale => Mathf.Min(rectTransform.rect.width / (max.x - min.x), rectTransform.rect.height / (max.y - min.y));

        /// <summary>Kilomètres vers coordonnées locales de l'interface.</summary>
        public Vector2 ToLocal(float x, float y) => rectTransform.rect.center + (new Vector2(x, y) - (min + max) / 2f) * Scale;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (map == null) return;

            foreach (MapArea area in map.Areas)
            {
                Color fill = colorOf(area.CommuneId);
                foreach (MapPolygon polygon in area.Polygons)
                {
                    int first = mesh.currentVertCount;
                    foreach (MapPoint p in polygon.Points) AddVertex(mesh, ToLocal(p.X, p.Y), fill);
                    for (int i = 0; i < polygon.Triangles.Length; i += 3)
                        mesh.AddTriangle(first + polygon.Triangles[i], first + polygon.Triangles[i + 1], first + polygon.Triangles[i + 2]);
                }
            }
            foreach (MapPoint[] road in map.Roads) AddLine(mesh, road, road.Length, false, RoadWidth, Road);
            foreach (MapArea area in map.Areas)
                foreach (MapPolygon polygon in area.Polygons)
                    AddLine(mesh, polygon.Points, polygon.OutlineCount, true, BorderWidth, Border);
            if (Trail != null) AddLine(mesh, Trail, Trail.Length, false, 9f, TrailColor);
        }

        void AddLine(VertexHelper mesh, MapPoint[] points, int count, bool closed, float width, Color tint)
        {
            for (int i = 0; i < (closed ? count : count - 1); i++)
            {
                MapPoint p = points[i], q = points[(i + 1) % count];
                Vector2 a = ToLocal(p.X, p.Y), b = ToLocal(q.X, q.Y);
                Vector2 along = (b - a).normalized * width / 2f;
                var side = new Vector2(-along.y, along.x);
                int first = mesh.currentVertCount;
                // Prolongé d'une demi-largeur, pour fermer les angles.
                AddVertex(mesh, a - along - side, tint);
                AddVertex(mesh, a - along + side, tint);
                AddVertex(mesh, b + along + side, tint);
                AddVertex(mesh, b + along - side, tint);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }

        static void AddVertex(VertexHelper mesh, Vector2 position, Color tint) => mesh.AddVert(position, tint, Vector2.zero);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position,
                eventData.pressEventCamera, out Vector2 local)) return;
            Vector2 km = (local - rectTransform.rect.center) / Scale + (min + max) / 2f;
            MapArea area = map.AreaAt(new MapPoint(km.x, km.y));
            if (area != null) clicked(area);
        }
    }
}
