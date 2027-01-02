using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Dessine sols, murs, portes, fenêtres et toit d'un plan, chez soi comme en façade dans la rue. Un niveau est toujours posé sur y = 0.</summary>
    public sealed class HouseShell
    {
        public const float FullHeight = 2.5f, LowHeight = 0.3f;
        const float Thickness = 0.12f, DoorWidth = 0.86f, DoorHeight = 2.08f, Eave = 0.35f, Parapet = 0.35f;

        static readonly string[] FloorTextures = { "carrelage", "crepi", "granito", "carreaux_bleus", "terre_cuite", "parquet", "parquet", "marbre",
            "vinyle", "moquette", "grands_carreaux", "damier", "beton_cire", "chevrons", "marbre_noir" };

        /// <summary>Couleurs de Finish.Paints, à partir du rang 1 : le rang 0 est la couleur d'origine.</summary>
        public static readonly Color[] Paints =
        {
            Color.white, new Color(0.97f, 0.96f, 0.93f), new Color(0.9f, 0.81f, 0.66f), new Color(0.98f, 0.82f, 0.42f), new Color(0.98f, 0.75f, 0.6f), new Color(0.8f, 0.44f, 0.31f),
            new Color(0.93f, 0.66f, 0.7f), new Color(0.62f, 0.83f, 0.77f), new Color(0.55f, 0.7f, 0.46f), new Color(0.6f, 0.77f, 0.9f), new Color(0.24f, 0.35f, 0.52f), new Color(0.62f, 0.64f, 0.67f)
        };

        static readonly Color[] CommunePaints =
            { new Color(0.98f, 0.84f, 0.62f), new Color(0.72f, 0.86f, 0.84f), new Color(0.96f, 0.76f, 0.66f), new Color(0.82f, 0.86f, 0.68f) };

        static readonly Color Facade = new Color(0.95f, 0.9f, 0.82f), Trim = new Color(0.99f, 0.97f, 0.93f), Frame = new Color(0.98f, 0.98f, 0.96f), Pane = new Color(0.55f, 0.8f, 0.92f),
            Bars = new Color(0.22f, 0.24f, 0.28f), Skirting = new Color(0.45f, 0.3f, 0.2f), DoorWood = new Color(0.52f, 0.33f, 0.2f), DoorMetal = new Color(0.27f, 0.36f, 0.38f);

        readonly MeshBuilder builder;
        readonly Shapes shapes;
        readonly HouseGrid grid;
        readonly Color inside;

        /// <summary>Murs en parpaings et ouvertures vides, sur un chantier.</summary>
        public bool IsBare;

        /// <summary>Couleur des murs extérieurs que personne n'a repeints.</summary>
        public Color Outside = Facade;

        /// <summary>Couleur des montants de fenêtre.</summary>
        public Color Joinery = Frame;

        /// <summary>Dans une rue : les vitres s'allument la nuit.</summary>
        public bool IsLitAtNight;

        /// <summary>Portes fermées, pour la rue ; chez soi elles restent entrouvertes.</summary>
        public bool IsClosed;

        /// <summary>La couleur des pièces tant que personne ne les a peintes : elle change d'une commune à l'autre.</summary>
        public static Color OriginalPaint(string communeId)
        {
            IReadOnlyList<Commune> communes = Abidjan.City.Communes;
            for (int i = 0; i < communes.Count; i++)
                if (communes[i].Id == communeId) return CommunePaints[i % CommunePaints.Length];
            return CommunePaints[0];
        }

        /// <param name="original">La peinture d'origine des pièces : OriginalPaint.</param>
        public HouseShell(MeshBuilder newBuilder, Shapes newShapes, HouseGrid newGrid, Color original)
        {
            builder = newBuilder;
            shapes = newShapes;
            grid = newGrid;
            inside = original;
        }

        // ---------------------------------------------------------------- Sols

        public void AddFloors(int level)
        {
            bool hasOpening = MansionParts.HasOpening(grid, level);
            foreach (Cell cell in grid.Floors)
            {
                if (cell.Level != level || hasOpening && grid.IsWell(cell)) continue;
                byte style = grid.FloorOf(cell);
                // Le ciment reprend la texture du crépi, en gris ; la terrasse, celle du parquet, plus foncée.
                Material tiles = shapes.GetMaterial(style == 1 ? new Color(0.68f, 0.67f, 0.65f) : style == Finish.Deck ? new Color(0.72f, 0.62f, 0.54f) : Color.white, FloorTextures[style]);
                builder.Floor(tiles, cell.X - 0.5f, cell.Y - 0.5f, cell.X + 0.5f, cell.Y + 0.5f, 0.01f, 1f);
            }
        }

        // ---------------------------------------------------------------- Murs

        /// <summary>Un pan de mur en cours : ses deux axes et la peinture de ses faces.</summary>
        struct Panel
        {
            public Vector3 Base, Along, Across;
            public Material SideA, SideB, Edge;
        }

        /// <param name="isLow">Coupé bas, pour ne pas cacher la pièce derrière.</param>
        public void AddWall(WallEdge edge, bool isLow)
        {
            WallLook look = grid.LookOf(edge);
            if (look.Kind == WallKind.Rail)
            {
                MansionParts.AddRail(builder, shapes, new Vector3(edge.X + (edge.Vertical ? 0.5f : 0f), 0f, edge.Y + (edge.Vertical ? 0f : 0.5f)), edge.Vertical);
                return;
            }
            var panel = new Panel { Along = edge.Vertical ? Vector3.forward : Vector3.right, Across = edge.Vertical ? Vector3.right : Vector3.forward };
            panel.Base = new Vector3(edge.X, 0f, edge.Y) + panel.Across * 0.5f;
            panel.SideA = PaintOf(look.PaintA, grid.IsRoom(edge.SideA));
            panel.SideB = PaintOf(look.PaintB, grid.IsRoom(edge.SideB));
            panel.Edge = IsBare ? panel.SideA : shapes.GetMaterial(Trim);

            const float end = 0.5f + Thickness / 2f;
            float height = isLow ? LowHeight : FullHeight;
            if (look.Kind == WallKind.Door)
            {
                Add(panel, -end, -DoorWidth / 2f, 0f, height);
                Add(panel, DoorWidth / 2f, end, 0f, height);
                if (!isLow) Add(panel, -DoorWidth / 2f, DoorWidth / 2f, DoorHeight, height);
                if (!IsBare) AddDoor(panel, edge, look.Style, isLow);
                return;
            }
            if (look.Kind != WallKind.Window || isLow)
            {
                Add(panel, -end, end, 0f, height);
                if (!isLow && !IsBare) AddSkirting(panel, edge);
                return;
            }

            bool isBay = look.Style == 2;
            float half = isBay ? 0.47f : 0.4f, sill = isBay ? 0.12f : 1.05f, top = isBay ? 2.2f : 2.05f;
            Add(panel, -end, -half, 0f, height);
            Add(panel, half, end, 0f, height);
            Add(panel, -half, half, 0f, sill);
            Add(panel, -half, half, top, height);
            if (IsBare) return;
            AddWindow(panel, look.Style, half, sill, top);
            AddSkirting(panel, edge);
        }

        Material PaintOf(byte paint, bool isIndoor)
        {
            if (IsBare) return shapes.GetMaterial(Worksite.Block, "crepi");
            return shapes.GetMaterial(paint > 0 && paint < Paints.Length ? Paints[paint] : isIndoor ? inside : Outside, "crepi");
        }

        /// <summary>Un morceau de mur, de from à to le long du bord et de bottom à top en hauteur.</summary>
        void Add(Panel panel, float from, float to, float bottom, float top)
        {
            Vector3 center = panel.Base + panel.Along * ((from + to) / 2f) + Vector3.up * ((bottom + top) / 2f);
            Vector3 length = panel.Along * ((to - from) / 2f), height = Vector3.up * ((top - bottom) / 2f), depth = panel.Across * (Thickness / 2f);
            // Le sens de « droite » dépend du côté d'où l'on regarde la face.
            bool isFlat = panel.Along.x > 0.5f;
            Vector3 right = isFlat ? length : -length, depthRight = isFlat ? -depth : depth;
            builder.Quad(panel.SideA, center - depth, right, height);
            builder.Quad(panel.SideB, center + depth, -right, height);
            builder.Quad(panel.Edge, center - length, depthRight, height);
            builder.Quad(panel.Edge, center + length, -depthRight, height);
            builder.Quad(panel.Edge, center + height, isFlat ? length : depth, isFlat ? depth : length);
        }

        void AddSkirting(Panel panel, WallEdge edge)
        {
            bool isIndoorA = grid.IsRoom(edge.SideA);
            if (isIndoorA == grid.IsRoom(edge.SideB)) return;
            Vector3 inner = panel.Across * ((isIndoorA ? -1f : 1f) * (Thickness / 2f + 0.01f));
            Bar(shapes.GetMaterial(Skirting), panel, inner + Vector3.up * 0.06f, 1f, 0.12f, 0.03f);
        }

        /// <summary>Une barre posée le long du mur, à cet écart de son pied.</summary>
        void Bar(Material material, Panel panel, Vector3 offset, float length, float height, float depth) =>
            builder.Box(material, panel.Base + offset, panel.Along.x > 0.5f ? new Vector3(length, height, depth) : new Vector3(depth, height, length));

        void AddWindow(Panel panel, byte style, float half, float sill, float top)
        {
            Material frame = shapes.GetMaterial(Joinery), glass = IsLitAtNight ? shapes.GetPane(Pane) : shapes.GetMaterial(Pane), bars = shapes.GetMaterial(Bars);
            Vector3 middle = Vector3.up * ((sill + top) / 2f);
            float width = half * 2f, height = top - sill;
            Bar(glass, panel, middle, width, height, 0.03f);
            foreach (float y in new[] { sill + 0.03f, top - 0.03f }) Bar(frame, panel, Vector3.up * y, width, 0.06f, Thickness + 0.04f);
            foreach (float x in new[] { -half + 0.03f, 0f, half - 0.03f }) Bar(frame, panel, middle + panel.Along * x, 0.05f, height, Thickness + 0.04f);
            if (style != 0) return;
            // L'antivol, comme partout à Abidjan : du côté du dehors, mais on le voit des deux.
            for (int i = -2; i <= 2; i++) Bar(bars, panel, middle + panel.Along * (i * 0.16f), 0.025f, height, Thickness + 0.09f);
            foreach (float y in new[] { sill + height * 0.3f, sill + height * 0.7f }) Bar(bars, panel, Vector3.up * y, width, 0.025f, Thickness + 0.09f);
        }

        void AddDoor(Panel panel, WallEdge edge, byte style, bool isLow)
        {
            const float half = DoorWidth / 2f;
            Material frame = shapes.GetMaterial(style == 0 ? DoorWood : style == 1 ? DoorMetal : Frame);
            Bar(shapes.GetMaterial(Skirting), panel, Vector3.up * 0.012f, DoorWidth, 0.024f, Thickness);
            float height = isLow ? LowHeight + 0.02f : DoorHeight;
            foreach (float x in new[] { -half + 0.02f, half - 0.02f }) Bar(frame, panel, panel.Along * x + Vector3.up * height / 2f, 0.06f, height, Thickness + 0.05f);
            if (isLow) return;
            Bar(frame, panel, Vector3.up * (DoorHeight - 0.02f), DoorWidth, 0.06f, Thickness + 0.05f);

            // Le battant tourne vers l'intérieur.
            float angle = IsClosed ? 0f : 72f * Mathf.Deg2Rad, inward = grid.IsIndoor(edge.SideB) ? 1f : -1f;
            Vector3 leaf = panel.Along * Mathf.Cos(angle) + panel.Across * (inward * Mathf.Sin(angle));
            Vector3 hinge = panel.Base - panel.Along * (half - 0.05f), up = Vector3.up * (DoorHeight / 2f - 0.03f);
            Vector3 right = leaf * (half - 0.05f), center = hinge + right + up + Vector3.up * 0.01f;
            Vector3 normal = Vector3.Cross(right, up).normalized;
            Slab(frame, center, right, up, normal * 0.025f);
            if (style == 2) Slab(IsLitAtNight ? shapes.GetPane(Pane) : shapes.GetMaterial(Pane), center, right * 0.78f, up * 0.88f, normal * 0.03f);
            else
                foreach (float y in new[] { -0.46f, 0.46f }) Slab(shapes.GetMaterial(style == 0 ? new Color(0.62f, 0.41f, 0.26f) : new Color(0.36f, 0.46f, 0.48f)), center + up * y, right * 0.7f, up * 0.36f, normal * 0.032f);
            Slab(shapes.GetMaterial(new Color(0.85f, 0.72f, 0.4f)), center + right * 0.82f, leaf * 0.03f, Vector3.up * 0.06f, normal * 0.055f);
        }

        /// <summary>Une boîte tournée ; right, up et depth sont ses demi-côtés, avec depth du côté de Cross(right, up).</summary>
        void Slab(Material material, Vector3 center, Vector3 right, Vector3 up, Vector3 depth)
        {
            builder.Quad(material, center - depth, right, up);
            builder.Quad(material, center + depth, -right, up);
            builder.Quad(material, center + right, depth, up);
            builder.Quad(material, center - right, -depth, up);
            builder.Quad(material, center + up, right, depth);
        }

        // ---------------------------------------------------------------- Toit

        /// <summary>Le toit des pièces de ce niveau qui n'ont rien au-dessus d'elles.</summary>
        public void AddRoof(int level)
        {
            var covered = new HashSet<Cell>();
            foreach (Cell cell in grid.Floors)
                if (cell.Level == level && grid.IsRoom(cell) && !grid.IsIndoor(cell.At(level + 1))) covered.Add(cell);
            if (grid.Roof == 3) AddSlabRoof(covered, level);
            else AddPitchedRoof(covered, level);
        }

        void AddSlabRoof(HashSet<Cell> covered, int level)
        {
            Material slab = shapes.GetMaterial(new Color(0.76f, 0.74f, 0.7f), "crepi"), wall = PaintOf(FacadePaint(level), false);
            foreach (Cell cell in covered)
            {
                builder.Floor(slab, cell.X - 0.5f, cell.Y - 0.5f, cell.X + 0.5f, cell.Y + 0.5f, FullHeight + 0.1f);
                foreach (Cell direction in HouseGrid.Directions)
                {
                    if (covered.Contains(cell + direction)) continue;
                    var center = new Vector3(cell.X + direction.X * 0.5f, FullHeight + Parapet / 2f, cell.Y + direction.Y * 0.5f);
                    builder.Box(wall, center, direction.X != 0 ? new Vector3(0.16f, Parapet, 1.16f) : new Vector3(1.16f, Parapet, 0.16f));
                }
            }
        }

        /// <summary>L'acrotère prend la couleur de la façade.</summary>
        byte FacadePaint(int level)
        {
            foreach (WallEdge edge in grid.Walls)
            {
                if (edge.Level != level) continue;
                WallLook look = grid.LookOf(edge);
                if (!grid.IsIndoor(edge.SideA)) return look.PaintA;
                if (!grid.IsIndoor(edge.SideB)) return look.PaintB;
            }
            return 0;
        }

        /// <summary>
        /// Un toit en pente sur n'importe quelle forme : chaque coin monte avec sa distance au bord, ce qui dessine seul le faîte, les arêtes et les noues.
        /// </summary>
        void AddPitchedRoof(HashSet<Cell> covered, int level)
        {
            bool isTiled = grid.Roof == 2;
            float slope = isTiled ? 0.5f : 0.36f;
            Color color = isTiled ? new Color(0.86f, 0.5f, 0.36f) : grid.Roof == 1 ? new Color(0.74f, 0.3f, 0.25f) : new Color(0.74f, 0.77f, 0.8f);
            Material material = shapes.GetMaterial(color, isTiled ? "tuiles" : "tole"), board = shapes.GetMaterial(Trim);
            var corners = new Dictionary<Cell, Vector3>();
            foreach (Cell cell in covered)
                for (int i = 0; i < 4; i++)
                {
                    var corner = new Cell(cell.X + i % 2, cell.Y + i / 2, level);
                    if (!corners.ContainsKey(corner)) corners.Add(corner, RoofCorner(covered, corner, slope));
                }

            foreach (Cell cell in covered)
            {
                Vector3 a = corners[cell], b = corners[cell + new Cell(0, 1)], c = corners[cell + new Cell(1, 1)], d = corners[cell + new Cell(1, 0)];
                // On coupe le carré par le coin qui n'est pas à la hauteur des autres.
                if (Mathf.Abs(b.y - d.y) < 0.01f)
                {
                    AddSlope(material, a, b, c);
                    AddSlope(material, a, c, d);
                }
                else
                {
                    AddSlope(material, b, c, d);
                    AddSlope(material, b, d, a);
                }
                foreach (Cell direction in HouseGrid.Directions)
                    if (!covered.Contains(cell + direction))
                    {
                        Vector3 left = direction.X > 0 ? d : direction.X < 0 ? b : direction.Y > 0 ? c : a, right = direction.X > 0 ? c : direction.X < 0 ? a : direction.Y > 0 ? b : d;
                        Vector3 drop = Vector3.up * -0.14f;
                        builder.Face(board, left + drop, left, right, right + drop, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                    }
            }
        }

        static Vector3 RoofCorner(HashSet<Cell> covered, Cell corner, float slope)
        {
            int distance = 0, pushX = 0, pushY = 0;
            while (IsCoveredAround(covered, corner, distance + 1)) distance++;
            var point = new Vector3(corner.X - 0.5f, FullHeight + 0.06f + distance * slope, corner.Y - 0.5f);
            if (distance > 0) return point;
            // Au bord, le toit déborde du mur et descend un peu.
            for (int x = -1; x <= 0; x++)
                for (int y = -1; y <= 0; y++)
                {
                    if (!covered.Contains(corner + new Cell(x, y))) continue;
                    pushX += x < 0 ? 1 : -1;
                    pushY += y < 0 ? 1 : -1;
                }
            float outX = pushX > 0 ? Eave : pushX < 0 ? -Eave : 0f, outY = pushY > 0 ? Eave : pushY < 0 ? -Eave : 0f;
            return point + new Vector3(outX, outX == 0f && outY == 0f ? 0f : -Eave * slope, outY);
        }

        /// <summary>Vrai si toutes les cases à moins de cette distance du coin sont sous le toit.</summary>
        static bool IsCoveredAround(HashSet<Cell> covered, Cell corner, int distance)
        {
            for (int x = -distance; x < distance; x++)
                for (int y = -distance; y < distance; y++)
                    if (!covered.Contains(corner + new Cell(x, y))) return false;
            return true;
        }

        /// <summary>Un triangle de toit : les rangs de tôle ou de tuiles suivent la pente.</summary>
        void AddSlope(Material material, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            var down = new Vector2(normal.x, normal.z);
            down = down.magnitude < 0.01f ? new Vector2(1f, 0f) : down.normalized;
            Vector2 Uv(Vector3 p) => new Vector2(p.z * down.x - p.x * down.y, p.x * down.x + p.z * down.y);
            builder.Face(material, a, b, c, c, Uv(a), Uv(b), Uv(c), Uv(c));
        }
    }
}
