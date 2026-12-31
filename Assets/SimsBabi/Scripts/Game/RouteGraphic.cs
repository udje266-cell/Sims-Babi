using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le trajet du GPS : un ruban orange, comme le logo et le trait au sol, bordé de blanc, d'un seul trait.</summary>
    public sealed class RouteGraphic : FlatGraphic
    {
        static readonly Color Orange = GuideLine.Orange, White = new Color(1f, 1f, 1f, 0.95f);
        const float Edge = 2.5f, Shortest = 1f;

        readonly List<Vector2> points = new List<Vector2>();
        float width;

        /// <summary>Les points du trajet, dans les coordonnées de ce rectangle.</summary>
        public void Show(IReadOnlyList<Vector2> path, float newWidth)
        {
            points.Clear();
            width = newWidth;
            foreach (Vector2 point in path)
                if (points.Count == 0 || (point - points[points.Count - 1]).magnitude > Shortest) points.Add(point);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (points.Count < 2) return;
            AddRibbon(mesh, width / 2f + Edge, White);
            AddRibbon(mesh, width / 2f, Orange);
        }

        void AddRibbon(VertexHelper mesh, float half, Color tint)
        {
            int first = mesh.currentVertCount, last = points.Count - 1;
            var clear = new Color(tint.r, tint.g, tint.b, 0f);
            for (int i = 0; i <= last; i++)
            {
                Vector2 before = Normal(points[Mathf.Max(0, i - 1)], points[Mathf.Max(1, i)]), after = Normal(points[Mathf.Min(last - 1, i)], points[Mathf.Min(last, i + 1)]);
                Vector2 side = (before + after).normalized;
                // Dans un virage, le ruban garde sa largeur.
                float stretch = 1f / Mathf.Max(0.5f, Vector2.Dot(side, after));
                mesh.AddVert(points[i] - side * (half * stretch + Soft), clear, Vector2.zero);
                mesh.AddVert(points[i] - side * half * stretch, tint, Vector2.zero);
                mesh.AddVert(points[i] + side * half * stretch, tint, Vector2.zero);
                mesh.AddVert(points[i] + side * (half * stretch + Soft), clear, Vector2.zero);
            }
            for (int i = 0; i < last; i++)
                for (int k = 0; k < 3; k++)
                {
                    int a = first + 4 * i + k, b = a + 4;
                    mesh.AddTriangle(a, a + 1, b + 1);
                    mesh.AddTriangle(a, b + 1, b);
                }
        }
    }
}
