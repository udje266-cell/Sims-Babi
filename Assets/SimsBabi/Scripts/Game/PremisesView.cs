using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Dessine le bâtiment d'une entreprise à partir des morceaux calculés par Core/Online/Premises.cs.</summary>
    public static class PremisesView
    {
        static Vector3 At(P3 point) => new Vector3(point.X, point.Y, point.Z);

        /// <summary>0xRRVVBB vers une couleur.</summary>
        public static Color ColorOf(int color) => new Color((color >> 16 & 255) / 255f, (color >> 8 & 255) / 255f, (color & 255) / 255f);

        public static void Build(Shapes shapes, Transform parent, Premises premises)
        {
            var builder = new MeshBuilder();
            foreach (Piece piece in premises.Pieces)
            {
                Material material = shapes.GetMaterial(ColorOf(piece.Color));
                if (piece.Kind == Piece.Shape.Box) builder.Box(material, At(piece.A), At(piece.B));
                else if (piece.Kind == Piece.Shape.Tube) AddTube(builder, material, At(piece.A), At(piece.B), piece.Radius, piece.End, piece.Sides);
                else
                {
                    Vector3 a = At(piece.A), b = At(piece.B), c = At(piece.C), d = At(piece.D);
                    builder.Face(material, a, b, c, d, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                    builder.Face(material, d, c, b, a, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                }
            }
            builder.Build(parent);
        }

        static void AddTube(MeshBuilder builder, Material material, Vector3 from, Vector3 to, float radius, float end, int sides)
        {
            Vector3 way = (to - from).normalized, side = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(way, side);
            Vector3 Edge(Vector3 center, float size, int index)
            {
                float angle = index * 2f * Mathf.PI / sides;
                return center + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * size;
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Edge(from, radius, i), b = Edge(from, radius, i + 1), c = Edge(to, end, i + 1), d = Edge(to, end, i);
                builder.Face(material, a, d, c, b, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                if (end > 0.04f) builder.Face(material, d, to, to, c, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            }
        }
    }
}
