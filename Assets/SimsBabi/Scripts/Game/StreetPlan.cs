using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le plan d'une rue vu de dessus, le nord en haut : les routes, l'eau, et des repères que l'on déplace.</summary>
    public sealed class StreetPlan
    {
        public static readonly Color Land = new Color(0.27f, 0.29f, 0.33f);
        static readonly Color Road = new Color(0.62f, 0.64f, 0.7f), Water = new Color(0.24f, 0.45f, 0.62f);
        const float Border = 12f;

        readonly StreetMap street;
        readonly RectTransform root;
        readonly float scale;

        public string CommuneId => street.CommuneId;

        /// <summary>Dessine le plan au milieu de l'espace donné.</summary>
        public StreetPlan(Transform parent, Vector2 size, StreetMap map)
        {
            street = map;
            scale = Mathf.Min((size.x - 2f * Border) / street.Width, (size.y - 2f * Border) / street.Depth);
            float width = street.Width * scale, height = street.Depth * scale;
            root = Ui.Place(Ui.Rect(parent, "Plan"), new Rect((size.x - width) / 2f, (size.y - height) / 2f, width, height));
            foreach (StreetZone zone in street.Zones)
            {
                bool isRoad = zone.Ground == Ground.Tarmac;
                if (!isRoad && !StreetMap.IsWet(zone.Ground)) continue;
                float minX = Mathf.Max(0f, zone.MinX), minY = Mathf.Max(0f, zone.MinY), maxX = Mathf.Min(street.Width, zone.MaxX), maxY = Mathf.Min(street.Depth, zone.MaxY);
                if (maxX <= minX || maxY <= minY) continue;
                Image area = Ui.Box(root, new Rect(minX * scale, (street.Depth - maxY) * scale, (maxX - minX) * scale, (maxY - minY) * scale), isRoad ? Road : Water);
                area.sprite = null;
                area.raycastTarget = false;
            }
        }

        public RectTransform AddDot(float size, Color color, string icon = null)
        {
            Image dot = Ui.Box(root, new Rect(0f, 0f, size, size), color, "_rond");
            dot.raycastTarget = false;
            if (icon != null) Ui.Icon(dot.transform, new Rect(4f, 4f, size - 8f, size - 8f), icon, Ui.On(color));
            return dot.rectTransform;
        }

        /// <summary>Pose un repère, son centre sur le point.</summary>
        public void Move(RectTransform dot, MapPoint place)
        {
            float half = dot.sizeDelta.x / 2f;
            dot.anchoredPosition = new Vector2(place.X * scale - half, -(street.Depth - place.Y) * scale + half);
        }
    }
}
