using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le dehors d'une maison de luxe : mur de clôture, portail, allée, jardin et piscine. Chaque style (Mansions.LookOf) a ses matières et ses plantes.
    /// Dans son repère, la rue est du côté -Z.
    /// </summary>
    public sealed class EstateGarden
    {
        /// <summary>Place gardée devant la maison, et à sa gauche.</summary>
        public const float Front = 3.9f, Side = 0.9f;
        const float GateWidth = 4.4f, WallThickness = 0.24f, SideHeight = 2.2f, BaseHeight = 0.75f, RailTop = 1.95f, PillarHeight = 2.3f;

        // Relevé sur de vraies villas de Cocody et de Bingerville (sources dans Docs/PRIX_MAISONS.md), sans en copier aucune.
        enum Cladding { None, Slate, Wood, Column }
        enum Railing { Glass, Iron, Baluster }

        /// <summary>Ce qui change d'un style à l'autre.</summary>
        sealed class Look
        {
            public Color House, Wall, Cap, Metal, Gate, Path;
            public Color Joinery = new Color(0.17f, 0.18f, 0.2f);
            public string WallTexture = "crepi", PathTexture = "grands_carreaux", GateTexture;
            public string[] Trees;
            public bool HasSlats, HasGlobes, HasFrets;

            /// <summary>Entre les baies : ardoise, lames de bois, colonnes ou rien.</summary>
            public Cladding Cladding;
            public Railing Railing;
        }

        static readonly Look[] Looks =
        {
            // Contemporain : blanc et gris foncé, lames horizontales.
            new Look
            {
                House = new Color(0.97f, 0.97f, 0.95f), Wall = new Color(0.93f, 0.93f, 0.91f), Cap = new Color(0.3f, 0.32f, 0.36f), Metal = new Color(0.25f, 0.27f, 0.31f), Gate = new Color(0.25f, 0.27f, 0.31f),
                Path = new Color(0.86f, 0.87f, 0.88f), Trees = new[] { "palmier_a", "palmier_b", "arbre_1" }, HasSlats = true, Cladding = Cladding.Slate
            },
            // Chic africain : terre, bois et claustras.
            new Look
            {
                House = new Color(0.91f, 0.74f, 0.54f), Wall = new Color(0.8f, 0.5f, 0.35f), Cap = new Color(0.95f, 0.86f, 0.72f), Metal = new Color(0.95f, 0.86f, 0.72f), Gate = new Color(0.78f, 0.55f, 0.36f), GateTexture = "parquet",
                Path = Color.white, PathTexture = "terre_cuite", Trees = new[] { "palmier_b", "arbre_0", "bambou" }, HasFrets = true, Cladding = Cladding.Wood, Railing = Railing.Iron
            },
            // Nature : pierre claire, bois et beaucoup de vert.
            new Look
            {
                House = new Color(0.86f, 0.84f, 0.75f), Wall = new Color(0.72f, 0.69f, 0.6f), WallTexture = "granito", Cap = new Color(0.55f, 0.4f, 0.27f), Metal = new Color(0.6f, 0.44f, 0.3f), Gate = new Color(0.8f, 0.62f, 0.44f), GateTexture = "parquet",
                Path = new Color(0.8f, 0.78f, 0.72f), PathTexture = "beton_cire", Trees = new[] { "bambou", "arbre_1", "palmier_a", "bambou" }, HasSlats = true, Cladding = Cladding.Wood
            },
            // Glamour : marbre, blanc et doré.
            new Look
            {
                House = new Color(0.99f, 0.96f, 0.91f), Wall = Color.white, WallTexture = "marbre", Cap = new Color(0.84f, 0.67f, 0.31f), Metal = new Color(0.84f, 0.67f, 0.31f), Gate = new Color(0.84f, 0.67f, 0.31f),
                Path = Color.white, PathTexture = "marbre", Trees = new[] { "palmier_a", "palmier_a", "palmier_b" }, HasGlobes = true, Cladding = Cladding.Column, Railing = Railing.Baluster, Joinery = Color.white
            },
            // Coloré : corail et turquoise.
            new Look
            {
                House = new Color(0.99f, 0.72f, 0.56f), Wall = new Color(0.42f, 0.76f, 0.74f), Cap = new Color(1f, 0.98f, 0.93f), Metal = new Color(1f, 0.98f, 0.93f), Gate = new Color(0.98f, 0.8f, 0.36f),
                Path = Color.white, PathTexture = "carreaux_bleus", Trees = new[] { "arbre_0", "palmier_b", "palmier_a" }, HasGlobes = true, Railing = Railing.Iron, Joinery = Color.white
            },
            // Tropical : enduit crème, lames et portail en bois sombre.
            new Look
            {
                House = new Color(0.97f, 0.92f, 0.8f), Wall = new Color(0.95f, 0.9f, 0.78f), Cap = new Color(0.38f, 0.25f, 0.17f), Metal = new Color(0.38f, 0.25f, 0.17f), Gate = new Color(0.55f, 0.36f, 0.24f), GateTexture = "parquet",
                Path = new Color(0.9f, 0.85f, 0.74f), PathTexture = "beton_cire", Trees = new[] { "palmier_a", "bambou", "palmier_b", "bambou" }, HasSlats = true, Cladding = Cladding.Wood, Joinery = new Color(0.36f, 0.24f, 0.17f)
            },
            // Terre : pisé rouge, tuiles et claustras.
            new Look
            {
                House = new Color(0.78f, 0.46f, 0.32f), Wall = new Color(0.86f, 0.6f, 0.42f), Cap = new Color(0.55f, 0.3f, 0.2f), Metal = new Color(0.55f, 0.3f, 0.2f), Gate = new Color(0.6f, 0.4f, 0.27f), GateTexture = "parquet",
                Path = new Color(0.93f, 0.8f, 0.66f), PathTexture = "terre_cuite", Trees = new[] { "arbre_0", "bambou", "arbre_1" }, HasFrets = true, Railing = Railing.Iron, Joinery = new Color(0.42f, 0.27f, 0.18f)
            },
            // Atelier : brique brune et métal noir.
            new Look
            {
                House = new Color(0.62f, 0.4f, 0.33f), Wall = new Color(0.33f, 0.33f, 0.35f), Cap = new Color(0.14f, 0.14f, 0.16f), Metal = new Color(0.14f, 0.14f, 0.16f), Gate = new Color(0.14f, 0.14f, 0.16f),
                Path = new Color(0.62f, 0.62f, 0.63f), PathTexture = "beton_cire", Trees = new[] { "arbre_1", "palmier_b", "arbre_0" }, Railing = Railing.Iron, Joinery = new Color(0.1f, 0.1f, 0.12f)
            },
            // Béton brut, bois clair et grandes vitres.
            new Look
            {
                House = new Color(0.74f, 0.74f, 0.72f), Wall = new Color(0.66f, 0.66f, 0.65f), WallTexture = "beton_cire", Cap = new Color(0.9f, 0.9f, 0.88f), Metal = new Color(0.72f, 0.55f, 0.38f), Gate = new Color(0.86f, 0.68f, 0.48f), GateTexture = "parquet",
                Path = new Color(0.8f, 0.8f, 0.79f), Trees = new[] { "bambou", "palmier_a", "arbre_1" }, HasSlats = true, Cladding = Cladding.Wood
            }
        };

        static readonly float[] Sides = { -1f, 1f };

        readonly Shapes shapes;
        readonly Transform parent;
        readonly Look look;
        readonly float halfX, halfZ;
        readonly MeshBuilder builder = new MeshBuilder();
        HouseGrid grid;
        Vector3 corner;
        bool hasPlan;

        /// <summary>La couleur des murs que personne n'a repeints.</summary>
        public static Color PaintOf(byte look) => Of(look).House;

        public static Color JoineryOf(byte look) => Of(look).Joinery;

        /// <summary>Le nez des dalles entre deux étages.</summary>
        public static Color TrimOf(byte look) => Of(look).HasGlobes ? new Color(0.99f, 0.97f, 0.93f) : Of(look).Cap;

        static Look Of(byte look) => Looks[Mathf.Clamp(Mansions.StyleOfLook(look) - 1, 0, Looks.Length - 1)];

        public EstateGarden(Transform parent, Shapes shapes, byte look, float width, float depth)
        {
            this.parent = parent;
            this.shapes = shapes;
            this.look = Of(look);
            halfX = width / 2f;
            halfZ = depth / 2f;
        }

        /// <param name="houseRight">Bord droit de la maison : le jardin et la piscine commencent là.</param>
        /// <param name="doorX">La porte d'entrée, où mène l'allée.</param>
        /// <param name="planPool">Le coin du bassin d'un plan dessiné, ou null.</param>
        public void Build(HouseGrid grid, Vector3 corner, float houseRight, float houseFront, float doorX, HomeParts pool, Cell? planPool)
        {
            this.grid = grid;
            this.corner = corner;
            hasPlan = planPool != null;
            bool hasPorch = grid.HighestLevel == 0 || hasPlan;
            AddGround(houseFront, doorX);
            AddWalls();
            AddGate();
            if (hasPorch) AddPorch(doorX, houseFront);
            AddPlants(houseRight, houseFront, doorX);
            builder.Build(parent);
            if (hasPlan)
            {
                if (pool != HomeParts.None) PlacePool(planPool.Value, pool);
            }
            else AddPool(houseRight, pool);
        }

        void PlacePool(Cell at, HomeParts pool)
        {
            int width = pool == HomeParts.Pool ? 5 : 3, depth = pool == HomeParts.Pool ? 7 : 4;
            GameObject basin = MansionParts.CreatePool(parent, shapes, width, depth, true);
            basin.transform.localPosition = corner + new Vector3(at.X + (width - 1) / 2f, 0.045f, at.Y + (depth - 1) / 2f);
        }

        /// <summary>Vrai si ce point du jardin est loin de tous les murs.</summary>
        bool IsClear(Vector3 spot, float radius)
        {
            foreach (Cell cell in grid.Floors)
                if (cell.Level <= 1 && Mathf.Abs(corner.x + cell.X - spot.x) < radius + 0.5f && Mathf.Abs(corner.z + cell.Y - spot.z) < radius + 0.5f) return false;
            return true;
        }

        void AddGround(float houseFront, float doorX)
        {
            Material grass = shapes.GetMaterial(Color.white, "herbe"), path = shapes.GetMaterial(look.Path, look.PathTexture);
            builder.Floor(grass, -halfX, -halfZ, halfX, halfZ, 0.03f, 0.25f);
            const float half = GateWidth / 2f;
            if (hasPlan)
            {
                // Le bassin peut être en face du portail : l'allée le contourne par devant.
                float turn = -halfZ + 1.95f;
                builder.Floor(path, -half, -halfZ - 1.6f, half, turn, 0.05f, 0.5f);
                builder.Floor(path, Mathf.Min(doorX - 0.9f, 0f), turn - 1.1f, Mathf.Max(doorX + 0.9f, 0f), turn, 0.055f, 0.5f);
                builder.Floor(path, doorX - 0.9f, turn, doorX + 0.9f, houseFront, 0.05f, 0.5f);
                return;
            }
            // Du portail jusqu'à la rue, puis jusqu'à la porte.
            builder.Floor(path, -half, -halfZ - 1.6f, half, houseFront, 0.05f, 0.5f);
            if (Mathf.Abs(doorX) > half - 0.8f) builder.Floor(path, Mathf.Min(doorX - 0.9f, 0f), houseFront - 1.7f, Mathf.Max(doorX + 0.9f, 0f), houseFront, 0.055f, 0.5f);
        }

        // ---------------------------------------------------------------- Clôture

        void AddWalls()
        {
            Material wall = shapes.GetMaterial(look.Wall, look.WallTexture), cap = shapes.GetMaterial(look.Cap);
            foreach (float side in Sides)
            {
                builder.Box(wall, new Vector3(side * (halfX - WallThickness / 2f), SideHeight / 2f, 0f), new Vector3(WallThickness, SideHeight, halfZ * 2f));
                builder.Box(cap, new Vector3(side * (halfX - WallThickness / 2f), SideHeight + 0.04f, 0f), new Vector3(WallThickness + 0.12f, 0.08f, halfZ * 2f));
                AddFront(side, wall, cap);
            }
            builder.Box(wall, new Vector3(0f, SideHeight / 2f, halfZ - WallThickness / 2f), new Vector3(halfX * 2f, SideHeight, WallThickness));
            builder.Box(cap, new Vector3(0f, SideHeight + 0.04f, halfZ - WallThickness / 2f), new Vector3(halfX * 2f, 0.08f, WallThickness + 0.12f));
        }

        /// <summary>Devant, un muret et une grille : on voit la maison depuis la rue.</summary>
        void AddFront(float side, Material wall, Material cap)
        {
            const int bays = 3;
            const float pillar = 0.42f;
            float start = GateWidth / 2f + pillar / 2f, length = (halfX - pillar / 2f - start) / bays, z = -halfZ + pillar / 2f;
            Material metal = shapes.GetMaterial(look.Metal);
            for (int i = 0; i <= bays; i++)
            {
                float x = side * (start + i * length);
                builder.Box(wall, new Vector3(x, PillarHeight / 2f, z), new Vector3(pillar, PillarHeight, pillar));
                builder.Box(cap, new Vector3(x, PillarHeight + 0.05f, z), new Vector3(pillar + 0.14f, 0.1f, pillar + 0.14f));
                AddLamp(new Vector3(x, PillarHeight + 0.1f, z));
                if (i == bays) continue;
                float middle = x + side * length / 2f, room = length - pillar;
                builder.Box(wall, new Vector3(middle, BaseHeight / 2f, z), new Vector3(room, BaseHeight, WallThickness));
                builder.Box(cap, new Vector3(middle, BaseHeight + 0.03f, z), new Vector3(room, 0.06f, WallThickness + 0.1f));
                AddGrille(metal, middle, z, room);
            }
        }

        void AddLamp(Vector3 foot)
        {
            Material light = shapes.GetMaterial(new Color(1f, 0.94f, 0.76f));
            if (look.HasGlobes)
            {
                // Un globe, en trois tranches.
                foreach (float y in new[] { 0.06f, 0.17f, 0.28f }) builder.Box(light, foot + Vector3.up * y, new Vector3(y == 0.17f ? 0.3f : 0.2f, 0.11f, y == 0.17f ? 0.3f : 0.2f));
                return;
            }
            builder.Box(light, foot + Vector3.up * 0.1f, new Vector3(0.2f, 0.2f, 0.2f));
            builder.Box(shapes.GetMaterial(look.Metal), foot + Vector3.up * 0.23f, new Vector3(0.28f, 0.05f, 0.28f));
        }

        void AddGrille(Material metal, float x, float z, float length)
        {
            const float bottom = BaseHeight + 0.06f;
            float height = RailTop - bottom;
            if (look.HasSlats)
            {
                for (float y = bottom + 0.12f; y < RailTop; y += 0.2f) builder.Box(metal, new Vector3(x, y, z), new Vector3(length, 0.11f, 0.05f));
                return;
            }
            if (look.HasFrets)
            {
                // Des claustras : une trame de losanges faite de carreaux ajourés.
                const float tile = 0.38f;
                int columns = Mathf.Max(1, Mathf.RoundToInt(length / tile)), rows = Mathf.Max(1, Mathf.RoundToInt(height / tile));
                float w = length / columns, h = height / rows;
                for (int i = 0; i <= columns; i++) builder.Box(metal, new Vector3(x - length / 2f + i * w, bottom + height / 2f, z), new Vector3(0.07f, height, 0.12f));
                for (int j = 0; j <= rows; j++) builder.Box(metal, new Vector3(x, bottom + j * h, z), new Vector3(length, 0.07f, 0.12f));
                for (int i = 0; i < columns; i++)
                    for (int j = 0; j < rows; j++)
                        if ((i + j) % 2 == 0) builder.Box(metal, new Vector3(x - length / 2f + (i + 0.5f) * w, bottom + (j + 0.5f) * h, z), new Vector3(w * 0.5f, h * 0.5f, 0.1f));
                return;
            }
            foreach (float y in new[] { bottom + 0.1f, RailTop - 0.12f }) builder.Box(metal, new Vector3(x, y, z), new Vector3(length, 0.05f, 0.06f));
            int bars = Mathf.RoundToInt(length / 0.17f);
            for (int i = 0; i <= bars; i++) builder.Box(metal, new Vector3(x - length / 2f + i * length / bars, bottom + height / 2f, z), new Vector3(0.035f, height, 0.035f));
        }

        void AddGate()
        {
            const float bottom = 0.08f, height = 2f, half = GateWidth / 2f - 0.05f;
            float z = -halfZ + 0.21f;
            Material frame = shapes.GetMaterial(look.Metal), fill = shapes.GetMaterial(look.Gate, look.GateTexture);
            foreach (float side in Sides)
            {
                float middle = side * half / 2f, width = half - 0.04f;
                foreach (float x in new[] { middle - width / 2f + 0.05f, middle + width / 2f - 0.05f }) builder.Box(frame, new Vector3(x, bottom + height / 2f, z), new Vector3(0.1f, height, 0.1f));
                foreach (float y in new[] { bottom + 0.05f, bottom + 1f, bottom + height - 0.05f }) builder.Box(frame, new Vector3(middle, y, z), new Vector3(width, 0.1f, 0.1f));
                // Plein en bas ; ajouré en haut, sauf pour les portails à lames.
                if (look.HasSlats)
                    for (float y = bottom + 0.2f; y < bottom + height - 0.1f; y += 0.16f) builder.Box(fill, new Vector3(middle, y, z), new Vector3(width - 0.1f, 0.12f, 0.05f));
                else
                {
                    builder.Box(fill, new Vector3(middle, bottom + 0.52f, z), new Vector3(width - 0.1f, 0.9f, 0.05f));
                    int bars = 9;
                    for (int i = 1; i < bars; i++) builder.Box(fill, new Vector3(middle - width / 2f + i * width / bars, bottom + 1.48f, z), new Vector3(0.05f, 0.95f, 0.05f));
                }
                builder.Box(shapes.GetMaterial(new Color(0.84f, 0.67f, 0.31f)), new Vector3(side * 0.16f, bottom + 1.1f, z - 0.09f), new Vector3(0.05f, 0.34f, 0.06f));
            }
        }

        // ---------------------------------------------------------------- Maison et jardin

        /// <summary>Le relief de la façade sur la rue : bardage ou colonnes entre les baies, balcon des étages et ses poteaux. Dans le repère du niveau.</summary>
        public static void Dress(MeshBuilder builder, Shapes shapes, byte number, HouseGrid grid, int level, float doorX)
        {
            Look look = Of(number);
            bool hasPlan = Mansions.IsPlanLook(number);
            int front = int.MaxValue;
            foreach (WallEdge edge in grid.Walls)
                if (edge.Level == 0 && IsFront(grid, edge)) front = Mathf.Min(front, edge.Y);
            float from = float.MaxValue, to = float.MinValue;
            const float face = 0.5f - 0.06f;
            foreach (WallEdge edge in grid.Walls)
            {
                // Un plan dessiné a plusieurs façades sur la rue : chaque aile, chaque retrait.
                if (edge.Level != level || edge.Y != front && !hasPlan || !IsFront(grid, edge)) continue;
                from = Mathf.Min(from, edge.X - 0.5f);
                to = Mathf.Max(to, edge.X + 0.5f);
                if (grid.LookOf(edge).Kind == WallKind.Plain) AddCladding(builder, shapes, look, new Vector3(edge.X, 0f, edge.Y + face));
            }
            if (level > 0 && from < to && !hasPlan) AddBalcony(builder, shapes, look, from, to, front + face, level, doorX);
        }

        /// <summary>Sous un étage qui dépasse : une dalle, et des poteaux aux coins et tous les quatre mètres. Dans le repère du niveau.</summary>
        public static void AddOverhangs(MeshBuilder builder, Shapes shapes, byte number, HouseGrid grid, int level)
        {
            const float thickness = 0.24f, post = 0.3f, height = Shapes.StoreyHeight - thickness;
            Look look = Of(number);
            Material slab = shapes.GetMaterial(TrimOf(number)), body = shapes.GetMaterial(look.HasGlobes ? look.House : look.Cap, "crepi");
            bool IsBuilt(int x, int y, int at) => grid.IsIndoor(new Cell(x, y, at));
            foreach (Cell cell in grid.Floors)
            {
                if (cell.Level != level || IsBuilt(cell.X, cell.Y, level - 1)) continue;
                builder.Box(slab, new Vector3(cell.X, -thickness / 2f, cell.Y), new Vector3(1f, thickness, 1f));
                foreach (float side in Sides)
                    foreach (float face in Sides)
                    {
                        bool isEdgeX = !IsBuilt(cell.X + (int)side, cell.Y, level), isEdgeY = !IsBuilt(cell.X, cell.Y + (int)face, level);
                        if (!isEdgeX || !isEdgeY) continue;
                        builder.Box(body, new Vector3(cell.X + side * (0.5f - post / 2f), -thickness - height / 2f, cell.Y + face * (0.5f - post / 2f)), new Vector3(post, height, post));
                    }
                bool isAlong = !IsBuilt(cell.X, cell.Y - 1, level) && IsBuilt(cell.X - 1, cell.Y, level) && IsBuilt(cell.X + 1, cell.Y, level);
                if (isAlong && cell.X % 4 == 0) builder.Box(body, new Vector3(cell.X, -thickness - height / 2f, cell.Y - 0.5f + post / 2f), new Vector3(post, height, post));
            }
        }

        static bool IsFront(HouseGrid grid, WallEdge edge) => !edge.Vertical && grid.IsRoom(edge.SideB) && !grid.IsRoom(edge.SideA) && grid.LookOf(edge).Kind != WallKind.Rail;

        static void AddCladding(MeshBuilder builder, Shapes shapes, Look look, Vector3 foot)
        {
            const float height = Shapes.StoreyHeight - 0.24f;
            Vector3 middle = foot + Vector3.up * height / 2f;
            switch (look.Cladding)
            {
                case Cladding.Slate:
                    // Des rangs de pierre, un sur deux en léger retrait.
                    Material slate = shapes.GetMaterial(new Color(0.36f, 0.38f, 0.42f), "granito");
                    const int rows = 9;
                    for (int i = 0; i < rows; i++) builder.Box(slate, foot + new Vector3(0f, (i + 0.5f) * height / rows, -0.03f), new Vector3(1f, height / rows - 0.02f, i % 2 == 0 ? 0.09f : 0.05f));
                    break;
                case Cladding.Wood:
                    Material wood = shapes.GetMaterial(new Color(0.82f, 0.6f, 0.4f), "parquet");
                    for (int i = -2; i <= 2; i++) builder.Box(wood, middle + new Vector3(i * 0.2f, 0f, -0.05f), new Vector3(0.1f, height, 0.1f));
                    break;
                case Cladding.Column:
                    Material white = shapes.GetMaterial(new Color(1f, 0.99f, 0.96f));
                    builder.Box(white, middle + Vector3.back * 0.06f, new Vector3(0.34f, height, 0.14f));
                    foreach (float y in new[] { 0.12f, height - 0.1f }) builder.Box(white, foot + new Vector3(0f, y, -0.08f), new Vector3(0.48f, 0.2f, 0.2f));
                    break;
            }
        }

        static void AddBalcony(MeshBuilder builder, Shapes shapes, Look look, float from, float to, float face, int level, float doorX)
        {
            const float depth = 1.5f, thickness = 0.24f;
            float middle = (from + to) / 2f, width = to - from, edge = face - depth;
            bool isClassic = look.Railing == Railing.Baluster;
            Material slab = shapes.GetMaterial(isClassic || look.HasGlobes ? new Color(0.99f, 0.97f, 0.93f) : look.Cap), tiles = shapes.GetMaterial(look.Path, look.PathTexture);
            builder.Box(slab, new Vector3(middle, -thickness / 2f, face - depth / 2f), new Vector3(width, thickness, depth));
            builder.Floor(tiles, from, edge, to, face, 0.01f, 0.5f);
            AddRailing(builder, shapes, look, new Vector3(from, 0f, edge + 0.06f), new Vector3(to, 0f, edge + 0.06f));
            foreach (float x in new[] { from + 0.05f, to - 0.05f }) AddRailing(builder, shapes, look, new Vector3(x, 0f, edge + 0.06f), new Vector3(x, 0f, face));

            // Les poteaux descendent jusqu'au balcon ou au sol du dessous, sans barrer l'entrée.
            float post = isClassic ? 0.36f : 0.42f, height = Shapes.StoreyHeight - thickness;
            Material body = isClassic ? shapes.GetMaterial(new Color(1f, 0.99f, 0.96f)) : look.HasGlobes ? shapes.GetMaterial(look.House, "crepi") : shapes.GetMaterial(new Color(0.96f, 0.95f, 0.92f), "crepi");
            int spans = Mathf.Max(2, Mathf.RoundToInt(width / 4.4f));
            for (int i = 0; i <= spans; i++)
            {
                float x = from + post / 2f + i * (width - post) / spans;
                if (level == 1 && Mathf.Abs(x - doorX) < 1f) x = doorX + (x < doorX ? -1.1f : 1.1f);
                var foot = new Vector3(x, -Shapes.StoreyHeight, edge + post / 2f);
                builder.Box(body, foot + Vector3.up * height / 2f, new Vector3(post, height, post));
                if (!isClassic) continue;
                foreach (float y in new[] { 0.14f, height - 0.12f }) builder.Box(body, foot + Vector3.up * y, new Vector3(post + 0.16f, 0.24f, post + 0.16f));
            }
        }

        static void AddRailing(MeshBuilder builder, Shapes shapes, Look look, Vector3 start, Vector3 end)
        {
            const float height = 0.98f;
            Vector3 along = end - start, center = (start + end) / 2f;
            float length = along.magnitude;
            along /= length;
            bool isDeep = Mathf.Abs(along.z) > 0.5f;
            Vector3 Size(float l, float tall, float thick) => isDeep ? new Vector3(thick, tall, l) : new Vector3(l, tall, thick);
            Material metal = shapes.GetMaterial(look.Railing == Railing.Baluster ? new Color(1f, 0.99f, 0.96f) : new Color(0.17f, 0.18f, 0.2f));
            float top = look.Railing == Railing.Baluster ? 0.14f : 0.06f;
            builder.Box(metal, center + Vector3.up * height, Size(length + 0.05f, top, top));
            if (look.Railing == Railing.Glass)
            {
                builder.Box(shapes.GetMaterial(new Color(0.62f, 0.85f, 0.86f)), center + Vector3.up * 0.48f, Size(length, 0.8f, 0.025f));
                for (int i = 0, posts = Mathf.Max(1, Mathf.RoundToInt(length / 1.6f)); i <= posts; i++) builder.Box(metal, start + along * (length * i / posts) + Vector3.up * height / 2f, Size(0.05f, height, 0.06f));
                return;
            }
            if (look.Railing == Railing.Iron)
            {
                foreach (float y in new[] { 0.25f, 0.5f, 0.75f }) builder.Box(metal, center + Vector3.up * y, Size(length, 0.035f, 0.035f));
                for (int i = 0, posts = Mathf.Max(1, Mathf.RoundToInt(length / 1.4f)); i <= posts; i++) builder.Box(metal, start + along * (length * i / posts) + Vector3.up * height / 2f, Size(0.07f, height, 0.07f));
                return;
            }
            builder.Box(metal, center + Vector3.up * 0.07f, Size(length, 0.14f, 0.16f));
            for (int i = 0, count = Mathf.Max(1, Mathf.RoundToInt(length / 0.3f)); i <= count; i++) builder.Box(metal, start + along * (length * i / count) + Vector3.up * height / 2f, Size(0.11f, height, 0.11f));
        }

        /// <summary>L'auvent de l'entrée et ses deux poteaux.</summary>
        void AddPorch(float doorX, float houseFront)
        {
            const float width = 3f, depth = 1.5f, top = 2.42f;
            float post = look.HasGlobes ? 0.3f : 0.16f;
            builder.Box(shapes.GetMaterial(look.Cap), new Vector3(doorX, top + 0.1f, houseFront - depth / 2f), new Vector3(width, 0.2f, depth));
            Material wall = look.HasSlats ? shapes.GetMaterial(look.Metal) : shapes.GetMaterial(look.Wall, look.WallTexture);
            foreach (float side in Sides) builder.Box(wall, new Vector3(doorX + side * (width / 2f - 0.22f), top / 2f, houseFront - depth + 0.22f), new Vector3(post, top, post));
            builder.Box(shapes.GetMaterial(look.Path, look.PathTexture), new Vector3(doorX, 0.05f, houseFront - depth / 2f), new Vector3(width, 0.1f, depth));
        }

        void AddPlants(float houseRight, float houseFront, float doorX)
        {
            Material hedge = shapes.GetMaterial(new Color(0.36f, 0.58f, 0.27f), "herbe"), bloom = shapes.GetMaterial(new Color(0.93f, 0.33f, 0.5f)), sun = shapes.GetMaterial(new Color(1f, 0.8f, 0.3f));
            // Une haie fleurie derrière la grille, des deux côtés du portail.
            foreach (float side in Sides)
            {
                float from = GateWidth / 2f + 0.6f, to = halfX - 0.5f;
                builder.Box(hedge, new Vector3(side * (from + to) / 2f, 0.32f, -halfZ + 0.75f), new Vector3(to - from, 0.6f, 0.5f));
                for (float x = from + 0.35f; x < to; x += 0.62f) builder.Box(Mathf.RoundToInt(x * 10f) % 3 == 0 ? sun : bloom, new Vector3(side * x, 0.66f, -halfZ + 0.62f + 0.22f * Mathf.Abs(Mathf.Sin(x * 9f))), new Vector3(0.13f, 0.1f, 0.13f));
            }
            foreach (float side in Sides) shapes.AddModel(parent, "bac_plante", new Vector3(doorX + side * 1.9f, 0.05f, houseFront - 0.7f));
            // Les arbres restent loin du bâtiment et de l'allée.
            string[] trees = look.Trees;
            var spots = new[] { new Vector3(-halfX + 1.5f, 0f, -halfZ + 1.9f), new Vector3(halfX - 1.3f, 0f, -halfZ + 1.9f), new Vector3(halfX - 1.2f, 0f, halfZ - 1.2f), new Vector3(houseRight + 1.3f, 0f, halfZ - 1.1f) };
            for (int i = 0; i < spots.Length; i++)
                if (!hasPlan || IsClear(spots[i], 1f)) shapes.AddModel(parent, trees[i % trees.Length], spots[i], i * 77f);
        }

        void AddPool(float houseRight, HomeParts pool)
        {
            float from = houseRight + 0.5f, to = halfX - WallThickness;
            if (pool == HomeParts.None)
            {
                // Sans piscine, un salon de jardin.
                var set = new Vector3((from + to) / 2f, 0.03f, 0.4f);
                shapes.AddModel(parent, "parasol", set);
                var terrace = new MeshBuilder();
                Material path = shapes.GetMaterial(look.Path, look.PathTexture), seat = shapes.GetMaterial(look.Metal), cloth = shapes.GetMaterial(new Color(1f, 0.99f, 0.96f));
                terrace.Floor(path, set.x - 2.6f, set.z - 2.3f, set.x + 2.6f, set.z + 2.3f, 0.05f, 0.5f);
                foreach (float side in Sides)
                {
                    terrace.Box(seat, set + new Vector3(side * 1.5f, 0.2f, 0f), new Vector3(0.8f, 0.3f, 2f));
                    terrace.Box(cloth, set + new Vector3(side * 1.5f, 0.42f, 0f), new Vector3(0.72f, 0.14f, 1.9f));
                    terrace.Box(seat, set + new Vector3(side * 1.87f, 0.55f, 0f), new Vector3(0.12f, 0.6f, 2f));
                }
                terrace.Build(parent);
                return;
            }
            int width = pool == HomeParts.Pool ? 5 : 3, depth = pool == HomeParts.Pool ? 7 : 4;
            GameObject basin = MansionParts.CreatePool(parent, shapes, width, depth);
            // Sa plage déborde de 1,4 m à gauche et de 2 m à droite.
            basin.transform.localPosition = new Vector3((from + to) / 2f - 0.3f, 0.045f, 0.3f);
        }
    }
}
