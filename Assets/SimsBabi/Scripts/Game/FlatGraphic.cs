using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Base des dessins de la carte : des formes pleines aux bords adoucis, sans aucune image.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public abstract class FlatGraphic : MaskableGraphic
    {
        /// <summary>Largeur du fondu au bord. L'écran ne lisse pas les triangles : sans lui, une carte tournée aurait des marches d'escalier.</summary>
        protected const float Soft = 1f;

        /// <summary>Une forme sans creux ; ses points font le tour dans un sens ou dans l'autre.</summary>
        protected static void AddShape(VertexHelper mesh, Vector2[] points, Color tint)
        {
            int count = points.Length, first = mesh.currentVertCount;
            float area = 0f;
            for (int i = 0; i < count; i++) area += Cross(points[i], points[(i + 1) % count]);
            float side = area > 0f ? 1f : -1f;
            var clear = new Color(tint.r, tint.g, tint.b, 0f);
            for (int i = 0; i < count; i++)
            {
                Vector2 before = Normal(points[(i + count - 1) % count], points[i]), after = Normal(points[i], points[(i + 1) % count]);
                mesh.AddVert(points[i], tint, Vector2.zero);
                mesh.AddVert(points[i] + (before + after).normalized * side * Soft, clear, Vector2.zero);
            }
            for (int i = 1; i + 1 < count; i++) mesh.AddTriangle(first, first + 2 * i, first + 2 * (i + 1));
            for (int i = 0; i < count; i++)
            {
                int a = first + 2 * i, b = first + 2 * ((i + 1) % count);
                mesh.AddTriangle(a, a + 1, b + 1);
                mesh.AddTriangle(a, b + 1, b);
            }
        }

        protected static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>Perpendiculaire à droite de la marche.</summary>
        protected static Vector2 Normal(Vector2 from, Vector2 to)
        {
            Vector2 along = (to - from).normalized;
            return new Vector2(along.y, -along.x);
        }
    }
}
