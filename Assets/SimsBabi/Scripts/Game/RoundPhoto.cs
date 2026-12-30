using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Photo découpée en rond, aux bords lissés. Sans masque : un masque laisse des bords en escalier et coûte des appels de dessin.</summary>
    public sealed class RoundPhoto : RawImage
    {
        const int Sides = 48;
        /// <summary>Largeur du fondu au bord.</summary>
        const float Soft = 1.2f;

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) / 2f;
            if (radius <= Soft) return;
            Add(helper, rect, Vector2.zero, color);
            var clear = new Color(color.r, color.g, color.b, 0f);
            for (int i = 0; i < Sides; i++)
            {
                float angle = i * 2f * Mathf.PI / Sides;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Add(helper, rect, way * (radius - Soft), color);
                Add(helper, rect, way * radius, clear);
            }
            for (int i = 0; i < Sides; i++)
            {
                int a = 1 + i * 2, b = 1 + (i + 1) % Sides * 2;
                helper.AddTriangle(0, b, a);
                helper.AddTriangle(a, b, b + 1);
                helper.AddTriangle(a, b + 1, a + 1);
            }
        }

        void Add(VertexHelper helper, Rect rect, Vector2 offset, Color tint)
        {
            var uv = new Vector2(uvRect.x + uvRect.width * (0.5f + offset.x / rect.width), uvRect.y + uvRect.height * (0.5f + offset.y / rect.height));
            helper.AddVert(rect.center + offset, tint, uv);
        }
    }
}
