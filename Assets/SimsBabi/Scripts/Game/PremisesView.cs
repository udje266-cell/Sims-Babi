using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>
    /// Dessine le bâtiment d'une entreprise à partir des morceaux calculés par Core/Online/Premises.cs : les pièces modelées dans Blender (Kit.cs),
    /// et quelques boîtes et tubes. Tout tient dans un seul maillage et une seule matière, quelles que soient ses couleurs.
    /// </summary>
    public static class PremisesView
    {
        static readonly List<Vector3> places = new List<Vector3>(), normals = new List<Vector3>();
        static readonly List<Vector2> uvs = new List<Vector2>();
        static readonly List<int> triangles = new List<int>();

        static Vector3 At(P3 point) => new Vector3(point.X, point.Y, point.Z);

        /// <summary>0xRRVVBB vers une couleur.</summary>
        public static Color ColorOf(int color) => new Color((color >> 16 & 255) / 255f, (color >> 8 & 255) / 255f, (color & 255) / 255f);

        /// <summary>Au-delà, la version légère suffit. Plus haut que TowerBase, les pièces sont déjà légères : on ne les voit que de loin.</summary>
        const float FarDistance = 42f, TowerBase = 19f;

        /// <param name="isPhoto">Pour une photo, le détail seul.</param>
        public static void Build(Shapes shapes, Transform parent, Premises premises, bool isPhoto = false)
        {
            if (isPhoto)
            {
                Draw(shapes, parent, premises, 0f, float.MaxValue, false);
                return;
            }
            var root = new GameObject("Bâtiment");
            root.transform.SetParent(parent, false);
            GameObject near = Draw(shapes, root.transform, premises, 0f, TowerBase, false), far = Draw(shapes, root.transform, premises, 0f, TowerBase, true);
            Shapes.SetDistant(root, near, far, FarDistance);
            if (premises.Top > TowerBase + 4f) Draw(shapes, parent, premises, TowerBase, float.MaxValue, false);
        }

        /// <summary>Un maillage avec les morceaux posés entre ces deux hauteurs.</summary>
        static GameObject Draw(Shapes shapes, Transform parent, Premises premises, float bottom, float top, bool isFar)
        {
            places.Clear();
            normals.Clear();
            uvs.Clear();
            triangles.Clear();
            PaintChart chart = shapes.Chart;
            var columns = new float[Kit.Roles.Count];
            int lastColor = -1;
            bool wasLit = false;
            // Un bâtiment ordinaire tient dans sa base, toit compris.
            bool isWhole = premises.Top <= TowerBase + 4f;
            foreach (Piece piece in premises.Pieces)
            {
                float height = piece.Kind == Piece.Shape.Box ? piece.A.Y - piece.B.Y / 2f : piece.A.Y;
                if (!isWhole && (height < bottom || height >= top)) continue;
                if (piece.Kind == Piece.Shape.Model)
                {
                    string name = piece.Name;
                    float stretch = 1f;
                    if (isFar)
                    {
                        if (name.StartsWith("coin", System.StringComparison.Ordinal))
                        {
                            Box(new Vector3(piece.A.X, piece.A.Y + piece.C.Y / 2f, piece.A.Z + (piece.Yaw == 0 ? 0.17f : -0.17f)), new Vector3(0.38f, piece.C.Y, 0.38f), new Vector2(chart.ColumnOf(piece.Color, Color.black), PaintChart.FullLight));
                            continue;
                        }
                        // Une plante, une table : rien à cette distance.
                        if (piece.C.X * piece.C.Y < 2.6f && !name.StartsWith("store", System.StringComparison.Ordinal)) continue;
                        if (name.Length == 2)
                        {
                            if (name[0] == 'g' || name[0] == 'd') stretch = CompanyStages.GroundHeight / CompanyStages.FloorHeight;
                            name = "v" + name[1];
                        }
                    }
                    if (!Kit.Modules.TryGetValue(name, out Kit.Module module)) continue;
                    if (piece.Color != lastColor || piece.IsLit != wasLit)
                    {
                        lastColor = piece.Color;
                        wasLit = piece.IsLit;
                        for (int i = 0; i < columns.Length; i++) columns[i] = chart.ColumnOf(PaintOf(premises, piece, i), i == Kit.Glass && piece.IsLit ? new Color(0.5f, 0f, 0.55f) : Kit.Roles[i].Matter);
                    }
                    Add(module, piece, stretch, columns);
                    continue;
                }
                var uv = new Vector2(chart.ColumnOf(piece.Color, Color.black), PaintChart.FullLight);
                if (piece.Kind == Piece.Shape.Box) Box(At(piece.A), At(piece.B), uv);
                else if (piece.Kind == Piece.Shape.Tube) Tube(At(piece.A), At(piece.B), piece.Radius, piece.End, piece.Sides, uv);
                else
                {
                    Vector3 a = At(piece.A), b = At(piece.B), c = At(piece.C), d = At(piece.D);
                    Face(a, b, c, d, uv);
                    Face(d, c, b, a, uv);
                }
            }
            chart.Refresh();

            var mesh = new Mesh { name = MeshBuilder.MeshName, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(places);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            // Le téléphone garde le maillage dans sa carte graphique : le double en mémoire ne sert plus.
            mesh.UploadMeshData(true);
            var child = new GameObject(isFar ? "De loin" : "De près");
            child.transform.SetParent(parent, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = shapes.IsPremium ? chart.GetPremium() : chart.Plain;
            return child;
        }

        /// <summary>La couleur d'un rôle dans ce bâtiment.</summary>
        static int PaintOf(Premises premises, Piece piece, int role)
        {
            switch (role)
            {
                case Kit.Main: return piece.Color;
                case Kit.Deep: return Premises.Mix(piece.Color, 0x000000, 0.18f);
                case Kit.Pale: return Premises.Mix(piece.Color, 0xFFFFFF, 0.45f);
                case Kit.Trim: return premises.Trim;
                case Kit.Accent: return premises.Accent;
                case Kit.AccentDeep: return Premises.Mix(premises.Accent, 0x000000, 0.25f);
                case Kit.AccentPale: return Premises.Mix(premises.Accent, 0xFFFFFF, 0.5f);
                case Kit.Glass when piece.IsLit: return 0xF6DE9A;
                default: return Kit.Roles[role].Color;
            }
        }

        static void Add(Kit.Module module, Piece piece, float taller, float[] columns)
        {
            int first = places.Count;
            Vector3 place = At(piece.A), stretch = new Vector3(piece.B.X, piece.B.Y * taller, piece.B.Z);
            float angle = piece.Yaw * Mathf.Deg2Rad, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            for (int i = 0; i < module.Places.Length; i++)
            {
                Vector3 p = module.Places[i], n = module.Normals[i];
                float x = p.x * stretch.x, z = p.z * stretch.z, nx = n.x / stretch.x, ny = n.y / stretch.y, nz = n.z / stretch.z;
                places.Add(new Vector3(place.x + x * cos + z * sin, place.y + p.y * stretch.y, place.z - x * sin + z * cos));
                float length = Mathf.Sqrt(nx * nx + ny * ny + nz * nz) + 0.0001f;
                normals.Add(new Vector3((nx * cos + nz * sin) / length, ny / length, (nz * cos - nx * sin) / length));
                uvs.Add(new Vector2(columns[module.Roles[i]], PaintChart.RowOf(module.Shades[i])));
            }
            foreach (int index in module.Triangles) triangles.Add(first + index);
        }

        /// <summary>Face à quatre coins, dans le sens des aiguilles d'une montre vue de l'extérieur.</summary>
        static void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv)
        {
            Vector3 normal = Vector3.Cross(c - a, d - b).normalized;
            int first = places.Count;
            places.Add(a);
            places.Add(b);
            places.Add(c);
            places.Add(d);
            for (int i = 0; i < 4; i++)
            {
                normals.Add(normal);
                uvs.Add(uv);
            }
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }

        static void Box(Vector3 center, Vector3 size, Vector2 uv)
        {
            Vector3 x = Vector3.right * size.x / 2f, y = Vector3.up * size.y / 2f, z = Vector3.forward * size.z / 2f;
            void Side(Vector3 middle, Vector3 right, Vector3 up) => Face(middle - right - up, middle - right + up, middle + right + up, middle + right - up, uv);
            Side(center - z, x, y);
            Side(center + z, -x, y);
            Side(center + x, z, y);
            Side(center - x, -z, y);
            Side(center + y, x, z);
            if (center.y - size.y / 2f > 0.3f) Side(center - y, -x, z);
        }

        static void Tube(Vector3 from, Vector3 to, float radius, float end, int sides, Vector2 uv)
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
                Face(a, d, c, b, uv);
                if (end > 0.04f) Face(d, to, to, c, uv);
            }
        }
    }
}
