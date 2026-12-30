using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Panneau arrondi, plus clair en haut, avec un liseré. Dessiné par des triangles :
    /// le liseré garde la même épaisseur à toutes les tailles, ce qu'une image étirée ne sait pas faire.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Glass : MaskableGraphic
    {
        const int CornerSteps = 9;
        /// <summary>Largeur du fondu au bord, pour lisser les courbes.</summary>
        const float Soft = 0.9f;
        const float LightTop = 1.32f, DarkBottom = 0.68f;

        float radius = 40f, line = 2.5f;
        Color edge = Color.clear;
        /// <summary>Style « Clair » : une seule couleur, sans reflet, avec une ombre dessous.</summary>
        bool isFlat, hasShadow;
        const float ShadowSize = 16f, ShadowDrop = 6f;

        public void ShapeFlat(float newRadius, Color newEdge, bool isRaised)
        {
            isFlat = true;
            hasShadow = isRaised;
            Shape(newRadius, line, newEdge);
        }

        Color sheen;
        bool isMetal;

        /// <summary>Coque de téléphone : claire sur deux coins, sombre sur les deux autres.</summary>
        public void ShapeMetal(float newRadius, Color light, Color dark)
        {
            isMetal = true;
            color = light;
            sheen = dark;
            ShapeFlat(newRadius, light, true);
        }

        /// <param name="newRadius">Arrondi des coins, réduit s'il dépasse la moitié du panneau.</param>
        public void Shape(float newRadius, float newLine, Color newEdge)
        {
            radius = newRadius;
            line = newLine;
            edge = newEdge;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = rectTransform.rect;
            float corner = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) / 2f);
            if (hasShadow) AddShadow(helper, rect, corner);
            // Du bord vers l'intérieur : fondu, liseré, puis le fond.
            var rings = new List<int>();
            var outside = new Color(edge.r, edge.g, edge.b, 0f);
            rings.Add(AddRing(helper, rect, corner, 0f, outside, false));
            rings.Add(AddRing(helper, rect, corner, Soft, edge, isMetal));
            rings.Add(AddRing(helper, rect, corner, line, edge, isMetal));
            rings.Add(AddRing(helper, rect, corner, line + Soft, color, true));
            int count = 4 * (CornerSteps + 1);
            for (int r = 1; r < rings.Count; r++)
                for (int i = 0; i < count; i++)
                {
                    int next = (i + 1) % count, a = rings[r - 1], b = rings[r];
                    helper.AddTriangle(a + i, a + next, b + next);
                    helper.AddTriangle(a + i, b + next, b + i);
                }

            int center = helper.currentVertCount;
            helper.AddVert(rect.center, Shade(rect, rect.center), Vector2.zero);
            int inside = rings[rings.Count - 1];
            for (int i = 0; i < count; i++) helper.AddTriangle(center, inside + i, inside + (i + 1) % count);
        }

        int AddRing(VertexHelper helper, Rect rect, float corner, float inset, Color tint, bool isShaded)
        {
            int first = helper.currentVertCount;
            float r = Mathf.Max(0.1f, corner - inset);
            for (int side = 0; side < 4; side++)
            {
                bool isRight = side == 0 || side == 3, isTop = side < 2;
                var middle = new Vector2(isRight ? rect.xMax - inset - r : rect.xMin + inset + r, isTop ? rect.yMax - inset - r : rect.yMin + inset + r);
                for (int i = 0; i <= CornerSteps; i++)
                {
                    float angle = (side + i / (float)CornerSteps) * Mathf.PI / 2f;
                    Vector2 point = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                    helper.AddVert(point, isShaded ? Shade(rect, point) : tint, Vector2.zero);
                }
            }
            return first;
        }

        void AddShadow(VertexHelper helper, Rect rect, float corner)
        {
            rect.y -= ShadowDrop;
            Color dark = Daylight.Shadow, none = dark;
            none.a = 0f;
            dark.a *= color.a;
            int outer = AddRing(helper, rect, corner, -ShadowSize, none, false), inner = AddRing(helper, rect, corner, ShadowDrop, dark, false), count = 4 * (CornerSteps + 1);
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                helper.AddTriangle(outer + i, outer + next, inner + next);
                helper.AddTriangle(outer + i, inner + next, inner + i);
            }
        }

        Color Shade(Rect rect, Vector2 point)
        {
            if (isMetal)
            {
                float across = (point.x - rect.xMin) / rect.width, up = (point.y - rect.yMin) / rect.height;
                return Color.Lerp(sheen, color, Mathf.Abs(across + up - 1f));
            }
            if (isFlat) return color;
            float light = Mathf.Lerp(DarkBottom, LightTop, (point.y - rect.yMin) / rect.height);
            return new Color(Mathf.Clamp01(color.r * light), Mathf.Clamp01(color.g * light), Mathf.Clamp01(color.b * light), color.a);
        }
    }
}
