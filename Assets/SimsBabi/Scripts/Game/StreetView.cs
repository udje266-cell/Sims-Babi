using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Dessine une commune d'après le plan partagé avec le serveur. X et Z sont le X et le Y du plan.</summary>
    public sealed class StreetView : MonoBehaviour
    {
        /// <summary>Le décor continue à cette distance hors du plan.</summary>
        const float Beyond = 150f;
        const float WaterLevel = -0.45f;
        /// <summary>En dessous, un objet ne cache jamais le personnage : on le fond dans un maillage commun.</summary>
        const float LowHeight = 1.7f;

        sealed class Hideable
        {
            public GameObject Object;

            /// <summary>Maison d'un joueur montrée à sa place, ou null.</summary>
            public GameObject House;

            /// <summary>Place que prend l'immeuble d'un joueur : plus haut et plus large que le bâtiment remplacé.</summary>
            public PropSize? HouseSize;
            public StreetProp Prop;
            public PropSize Size;
        }

        readonly List<Hideable> hideables = new List<Hideable>();
        readonly List<ClipPlayer> people = new List<ClipPlayer>();
        Shapes shapes;
        StreetMap map;

        /// <summary>Un parent par niveau d'un centre commercial ; un seul partout ailleurs. On ne montre que celui du joueur.</summary>
        GameObject[] levels;
        MeshBuilder[] grounds;

        /// <summary>Dans un magasin seulement, sinon null.</summary>
        ShopCeiling ceiling;
        Transform LevelAt(float y) => levels[map.LevelOf(y)].transform;

        public string CommuneId => map.CommuneId;
        public bool Shows(StreetMap street) => map == street;

        public void Initialize(StreetMap street, Shapes sharedShapes)
        {
            map = street;
            shapes = sharedShapes;
            levels = new GameObject[map.Levels];
            grounds = new MeshBuilder[map.Levels];
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = new GameObject("Niveau " + i);
                levels[i].transform.SetParent(transform, false);
                grounds[i] = new MeshBuilder();
            }
            // Ce qui n'existe que dans la rue : ronds-points, lignes et alentours.
            MeshBuilder builder = grounds[0];
            BuildGround();
            BuildRounds(builder);
            BuildEdges();
            BuildRoadLines(builder);
            var lowProps = new Landmarks(new Sculptor(builder, shapes));
            foreach (StreetProp prop in map.Props)
                if (shapes.IsPremium && prop.Model == Crossing.Zebra) PaintZebra(prop);
                else if (map.LevelDepth == 0 && lowProps.Knows(prop.Model) && (prop.Size.Height < LowHeight || IsFar(prop))) lowProps.Draw(prop, true);
                else Add(prop);
            // Dans un magasin, pas de ville autour des murs.
            if (!StoreInteriors.IsStore(map.CommuneId) && !map.IsWorkplace) BuildHorizon(lowProps);
            lowProps.PlaceRiders(shapes, transform);
            for (int i = 1; i < levels.Length; i++) BuildBelow(i);
            for (int i = 0; i < levels.Length; i++) grounds[i].Build(levels[i].transform);
            if (shapes.IsPremium) gameObject.AddComponent<NightView>().Initialize(map);
            if (Shop.InPlan(map.CommuneId) != null) ceiling = new ShopCeiling(map, shapes, levels);
        }

        /// <summary>Hors de portée de la caméra du joueur : ne cachera jamais personne.</summary>
        bool IsFar(StreetProp prop)
        {
            const float reach = 28f;
            return prop.X < -reach || prop.Y < -reach || prop.X > map.Width + reach || prop.Y > map.Depth + reach;
        }

        void Add(StreetProp prop)
        {
            if (AddPerson(prop)) return;
            GameObject item = Landmarks.Create(shapes, LevelAt(prop.Y), prop);
            if (prop.Size.Height >= LowHeight) hideables.Add(new Hideable { Object = item, Prop = prop, Size = prop.Size });
        }

        // ---------------------------------------------------------------- Sol

        /// <summary>Découpe le sol le long des bords de zones : une seule couche, donc aucun scintillement.</summary>
        void BuildGround()
        {
            List<float> xs = Cuts(true), ys = Cuts(false);
            for (int row = 0; row + 1 < ys.Count; row++)
            {
                float middle = (ys[row] + ys[row + 1]) / 2f;
                MeshBuilder builder = grounds[map.LevelOf(middle)];
                int start = 0;
                for (int column = 1; column < xs.Count; column++)
                {
                    Ground ground = map.GroundAt((xs[start] + xs[start + 1]) / 2f, middle, false);
                    if (column + 1 < xs.Count && map.GroundAt((xs[column] + xs[column + 1]) / 2f, middle, false) == ground) continue;
                    if (ground != Ground.Atrium) builder.Floor(MaterialOf(ground), xs[start], ys[row], xs[column], ys[row + 1], HeightOf(ground), ground == Ground.Water ? 0.1f : 0.25f);
                    start = column;
                }
            }
        }

        /// <summary>L'étage du dessous, vu par le vide : de biais, le regard va jusqu'à ses murs.</summary>
        void BuildBelow(int level)
        {
            if (!ShopCeiling.FindRoom(map, level, out Rect room)) return;
            const float floor = -StreetMap.LevelHeight, middle = floor / 2f;
            grounds[level].Floor(MaterialOf(Ground.Atrium), room.xMin, room.yMin, room.xMax, room.yMax, floor, 0.25f);
            Material wall = shapes.GetMaterial(new Color(0.95f, 0.94f, 0.9f), "crepi");
            Vector3 up = Vector3.down * middle, along = Vector3.right * room.width / 2f, across = Vector3.forward * room.height / 2f;
            grounds[level].Quad(wall, new Vector3(room.center.x, middle, room.yMax), along, up);
            grounds[level].Quad(wall, new Vector3(room.center.x, middle, room.yMin), -along, up);
            grounds[level].Quad(wall, new Vector3(room.xMax, middle, room.center.y), -across, up);
            grounds[level].Quad(wall, new Vector3(room.xMin, middle, room.center.y), across, up);
        }

        /// <summary>Les ronds-points : des disques lisses l'un sur l'autre, avec une bordure arrondie là où le trottoir ou l'herbe touche la chaussée.</summary>
        void BuildRounds(MeshBuilder builder)
        {
            const int sides = 64;
            const float layer = 0.02f, tiles = 0.25f;
            float height = 0f;
            foreach (StreetZone zone in map.Zones)
            {
                if (!zone.IsRound)
                {
                    // Une chaussée déclarée après un disque passe par-dessus lui.
                    if (height <= 0f) continue;
                    height += layer;
                    builder.Floor(MaterialOf(zone.Ground), zone.MinX, zone.MinY, zone.MaxX, zone.MaxY, height, 0.25f);
                    continue;
                }
                height += layer;
                float radius = (zone.MaxX - zone.MinX) / 2f, x = zone.MinX + radius, y = zone.MinY + radius;
                Vector3 On(float r, int side, float up)
                {
                    float angle = side * 2f * Mathf.PI / sides;
                    return new Vector3(x + r * Mathf.Sin(angle), up, y + r * Mathf.Cos(angle));
                }
                Vector2 Uv(Vector3 p) => new Vector2(p.x, p.z) * tiles;
                Material material = MaterialOf(zone.Ground);
                var center = new Vector3(x, height, y);
                for (int i = 0; i < sides; i += 2)
                {
                    Vector3 a = On(radius, i, height), b = On(radius, i + 1, height), c = On(radius, i + 2, height);
                    builder.Face(material, center, a, b, c, Uv(center), Uv(a), Uv(b), Uv(c));
                }
                for (int i = 0; i < sides; i++)
                {
                    Vector3 outside = On(radius + 0.05f, i, 0f) / 2f + On(radius + 0.05f, i + 1, 0f) / 2f, inside = On(radius - 0.1f, i, 0f) / 2f + On(radius - 0.1f, i + 1, 0f) / 2f;
                    Ground around = map.GroundAt(outside.x, outside.z), within = map.GroundAt(inside.x, inside.z);
                    if (around == within || around != Ground.Tarmac && within != Ground.Tarmac) continue;
                    // Le dessus de la bordure, puis ses deux côtés.
                    const float wide = 0.3f, tall = 0.12f;
                    float low = within == Ground.Tarmac ? radius : radius - wide, high = low + wide;
                    Material curb = MaterialOf(Ground.Paving);
                    Vector3 a = On(low, i, height + tall), b = On(high, i, height + tall), c = On(high, i + 1, height + tall), d = On(low, i + 1, height + tall);
                    builder.Face(curb, a, b, c, d, Uv(a), Uv(b), Uv(c), Uv(d));
                    Vector3 down = Vector3.down * (tall + layer);
                    builder.Face(curb, b + down, c + down, c, b, Uv(b), Uv(c), Uv(c), Uv(b));
                    builder.Face(curb, d + down, a + down, a, d, Uv(d), Uv(a), Uv(a), Uv(d));
                }
            }
        }

        bool hasRounds;

        List<float> Cuts(bool alongX, bool withRounds = false)
        {
            var roundCuts = new List<float>();
            float size = alongX ? map.Width : map.Depth;
            var cuts = new SortedSet<float> { -Beyond, 0f, size, size + Beyond };
            foreach (StreetZone zone in map.Zones)
            {
                if (zone.IsRound)
                {
                    // Des bords coupés fin, pour qu'aucune bordure droite ne dépasse sous un disque.
                    for (float at = alongX ? zone.MinX : zone.MinY; at < (alongX ? zone.MaxX : zone.MaxY); at += 0.8f) roundCuts.Add(at);
                    continue;
                }
                cuts.Add(alongX ? zone.MinX : zone.MinY);
                cuts.Add(alongX ? zone.MaxX : zone.MaxY);
            }
            if (withRounds) cuts.UnionWith(roundCuts);
            return new List<float>(cuts);
        }

        static float HeightOf(Ground ground) => ground == Ground.Water ? WaterLevel : ground == Ground.Pool ? -0.12f : ground == Ground.Trench ? -StreetMap.TrenchDepth : ground == Ground.Atrium ? -StreetMap.LevelHeight : 0f;

        Material MaterialOf(Ground ground)
        {
            if (shapes.IsPremium)
                switch (ground)
                {
                    case Ground.Trench:
                    case Ground.Tarmac: return shapes.GetGround(Color.white, "bitume", "bitume");
                    case Ground.Paving: return shapes.GetGround(Color.white, "dalles", "dalles");
                    case Ground.Tiles: return shapes.GetGround(Color.white, "parvis", "parvis");
                    case Ground.Grass: return shapes.GetGround(Color.white, "gazon", "gazon");
                    case Ground.Sand: return shapes.GetGround(Color.white, "sable", "sable");
                    case Ground.Wood: return shapes.GetGround(Color.white, "planches", "planches");
                    case Ground.Laterite: return shapes.GetGround(Color.white, "laterite", "laterite");
                    case Ground.Water: return shapes.GetWater(new Color(0.06f, 0.36f, 0.38f), 1f);
                    case Ground.Pool: return shapes.GetWater(new Color(0.16f, 0.86f, 0.92f), 0.25f);
                }
            switch (ground)
            {
                case Ground.Trench:
                case Ground.Tarmac: return shapes.GetMaterial(Color.white, "bitume");
                case Ground.Paving: return shapes.GetMaterial(Color.white, "trottoir");
                case Ground.Grass: return shapes.GetMaterial(Color.white, "herbe");
                case Ground.Sand: return shapes.GetMaterial(new Color(1f, 0.91f, 0.72f), "crepi");
                case Ground.Water: return shapes.GetMaterial(Color.white, "eau");
                case Ground.Pool: return shapes.GetMaterial(new Color(0.3f, 0.8f, 0.84f), "crepi");
                case Ground.Atrium:
                case Ground.Tiles: return shapes.GetMaterial(Color.white, "carrelage");
                case Ground.Wood: return shapes.GetMaterial(new Color(0.62f, 0.44f, 0.28f), "trottoir");
                default: return shapes.GetMaterial(Color.white, "laterite");
            }
        }

        /// <summary>Bordures de trottoir, quais et écume, là où deux sols se touchent.</summary>
        void BuildEdges()
        {
            // Les disques empilés montent un peu : la bordure les dépasse.
            foreach (StreetZone zone in map.Zones) hasRounds |= zone.IsRound;
            List<float> xs = Cuts(true), ys = Cuts(false), fineX = Cuts(true, true), fineY = Cuts(false, true);
            foreach (float x in xs)
                for (int i = 0; i + 1 < fineY.Count; i++)
                    Edge(map.GroundAt(x - 0.01f, (fineY[i] + fineY[i + 1]) / 2f), map.GroundAt(x + 0.01f, (fineY[i] + fineY[i + 1]) / 2f), x, fineY[i], fineY[i + 1], true);
            foreach (float y in ys)
                for (int i = 0; i + 1 < fineX.Count; i++)
                    Edge(map.GroundAt((fineX[i] + fineX[i + 1]) / 2f, y - 0.01f), map.GroundAt((fineX[i] + fineX[i + 1]) / 2f, y + 0.01f), y, fineX[i], fineX[i + 1], false);
        }

        void Edge(Ground before, Ground after, float at, float from, float to, bool alongY)
        {
            if (before == after) return;
            MeshBuilder builder = grounds[map.LevelOf(alongY ? (from + to) / 2f : at)];
            void Strip(Material material, float offset, float width, float bottom, float top)
            {
                float middle = (from + to) / 2f, length = to - from, y = (bottom + top) / 2f;
                builder.Box(material, alongY ? new Vector3(at + offset, y, middle) : new Vector3(middle, y, at + offset),
                    alongY ? new Vector3(width, top - bottom, length) : new Vector3(length, top - bottom, width));
            }

            if (before == Ground.Atrium || after == Ground.Atrium)
            {
                // La tranche du plancher, puis une vitre et sa main courante, sauf là où l'escalator arrive.
                float side = before == Ground.Atrium ? 0.1f : -0.1f;
                Strip(shapes.GetMaterial(new Color(0.93f, 0.92f, 0.88f), "crepi"), side, 0.2f, -0.6f, 0.01f);
                if (alongY && before == Ground.Atrium && IsLanding(at, (from + to) / 2f)) return;
                Strip(shapes.GetMaterial(new Color(0.62f, 0.82f, 0.86f)), side, 0.05f, 0.08f, 0.95f);
                Strip(shapes.GetMaterial(new Color(0.75f, 0.76f, 0.78f)), side, 0.1f, 0.95f, 1.03f);
                return;
            }

            if (before == Ground.Trench || after == Ground.Trench)
            {
                BuildTrenchWall(builder, before == Ground.Trench ? 1f : -1f, at, from, to, alongY);
                return;
            }

            bool wetBefore = StreetMap.IsWet(before);
            if (wetBefore || StreetMap.IsWet(after))
            {
                // side : du bord vers la terre ferme.
                float side = wetBefore ? 1f : -1f;
                Ground land = wetBefore ? after : before;
                if (StreetMap.IsWet(land)) return;
                if (land == Ground.Sand)
                {
                    Strip(MaterialOf(Ground.Sand), side * 0.1f, 0.2f, WaterLevel - 0.1f, 0f);
                    Strip(shapes.GetMaterial(new Color(0.97f, 0.99f, 1f), "crepi"), -side * 0.7f, 1.4f, WaterLevel - 0.1f, -0.2f);
                    Strip(shapes.GetMaterial(new Color(0.8f, 0.93f, 0.95f), "crepi"), -side * 3.6f, 0.7f, WaterLevel - 0.1f, WaterLevel + 0.12f);
                }
                else Strip(MaterialOf(land == Ground.Wood ? Ground.Wood : Ground.Paving), side * 0.2f, 0.4f, WaterLevel - 0.1f, land == Ground.Wood ? 0.02f : 0.12f);
            }
            else if (before == Ground.Tarmac || after == Ground.Tarmac)
            {
                float side = before == Ground.Tarmac ? 1f : -1f;
                Strip(shapes.IsPremium ? shapes.GetGround(new Color(0.71f, 0.69f, 0.65f), null, "bitume") : MaterialOf(Ground.Paving), side * 0.15f, 0.3f, 0f, hasRounds ? 0.2f : 0.1f);
                // Le caniveau, au pied de la bordure.
                if (shapes.IsPremium) Strip(shapes.GetGround(new Color(0.4f, 0.4f, 0.41f), null, "bitume"), side * -0.12f, 0.24f, 0f, 0.006f);
            }
        }

        /// <summary>Le bout d'un escalator, au bord du vide.</summary>
        bool IsLanding(float x, float y)
        {
            foreach (StreetZone zone in map.Zones)
                if (zone.Ground == Ground.Atrium && zone.HasLine && Mathf.Abs(zone.MaxX - x) < 0.01f && y > zone.MinY && y < zone.MaxY) return true;
            return false;
        }

        /// <summary>Mur de tranchée et son parapet. Au bout, la route disparaît sous un portail sombre.</summary>
        void BuildTrenchWall(MeshBuilder builder, float side, float at, float from, float to, bool isPortal)
        {
            const float lintel = 1.2f;
            Material concrete = shapes.GetMaterial(new Color(0.8f, 0.79f, 0.75f), "crepi"), dark = shapes.GetMaterial(new Color(0.06f, 0.06f, 0.08f));
            void Wall(Material material, float bottom, float top, float width)
            {
                float middle = (from + to) / 2f, y = (bottom + top) / 2f, offset = side * width / 2f;
                builder.Box(material, isPortal ? new Vector3(at + offset, y, middle) : new Vector3(middle, y, at + offset),
                    isPortal ? new Vector3(width, top - bottom, to - from) : new Vector3(to - from, top - bottom, width));
            }
            if (isPortal) Wall(dark, -StreetMap.TrenchDepth, -lintel, 0.3f);
            Wall(concrete, isPortal ? -lintel : -StreetMap.TrenchDepth, 0.8f, 0.35f);
        }

        void BuildRoadLines(MeshBuilder builder)
        {
            Material line = shapes.IsPremium ? PaintOf(shapes) : shapes.GetMaterial(new Color(0.95f, 0.93f, 0.85f));
            foreach (StreetZone road in map.Zones)
            {
                if (!road.HasLine || road.Ground == Ground.Atrium) continue;
                bool alongX = road.MaxX - road.MinX > road.MaxY - road.MinY;
                float middle = alongX ? (road.MinY + road.MaxY) / 2f : (road.MinX + road.MaxX) / 2f;
                float low = alongX ? road.MinX : road.MinY, high = alongX ? road.MaxX : road.MaxY;
                if (low <= 0f) low -= Beyond;
                if (high >= (alongX ? map.Width : map.Depth)) high += Beyond;
                for (float p = low + 1.5f; p + 2.2f < high; p += 5f)
                {
                    if (IsCrossed(road, alongX ? p : middle, alongX ? middle : p) || IsCrossed(road, alongX ? p + 2.2f : middle, alongX ? middle : p + 2.2f)) continue;
                    if (shapes.IsPremium && IsOnZebra(alongX ? p + 1.1f : middle, alongX ? middle : p + 1.1f)) continue;
                    float height = HeightOf(road.Ground) + 0.012f;
                    if (alongX) builder.Floor(line, p, middle - 0.08f, p + 2.2f, middle + 0.08f, height, 0.25f);
                    else builder.Floor(line, middle - 0.08f, p, middle + 0.08f, p + 2.2f, height, 0.25f);
                }
            }
        }

        /// <summary>La peinture des marquages du style « Stylized Premium » : le grain du bitume se voit dessous.</summary>
        public static Material PaintOf(Shapes shapes) => shapes.GetGround(new Color(0.86f, 0.85f, 0.81f), null, "bitume");

        /// <summary>Vrai si un tiret posé là toucherait un passage piéton.</summary>
        bool IsOnZebra(float x, float y)
        {
            const float dash = 1.1f, gap = 0.3f;
            foreach (StreetProp prop in map.Props)
            {
                if (prop.Model != Crossing.Zebra) continue;
                MapPoint local = prop.ToLocal(x, y);
                if (Mathf.Abs(local.X) < prop.Size.X / 2f + dash + gap && Mathf.Abs(local.Y) < prop.Size.Y / 2f) return true;
            }
            return false;
        }

        /// <summary>Un passage piéton : des bandes d'un bord à l'autre de la chaussée, jamais sur le trottoir.</summary>
        void PaintZebra(StreetProp prop)
        {
            const float length = 2.8f, band = 0.5f, reach = 6f;
            bool isAlongX = Mathf.RoundToInt(prop.Yaw / 90f) % 2 == 0;
            for (float at = -reach; at <= reach; at += 2f * band)
            {
                float x = isAlongX ? prop.X : prop.X + at, y = isAlongX ? prop.Y + at : prop.Y, halfX = (isAlongX ? length : band) / 2f, halfY = (isAlongX ? band : length) / 2f;
                if (map.GroundAt(x - halfX, y - halfY) != Ground.Tarmac || map.GroundAt(x + halfX, y + halfY) != Ground.Tarmac) continue;
                grounds[0].Floor(PaintOf(shapes), x - halfX, y - halfY, x + halfX, y + halfY, 0.015f, 0.25f);
            }
        }

        /// <summary>Vrai dans un carrefour, ou si une autre zone recouvre la route.</summary>
        bool IsCrossed(StreetZone road, float x, float y)
        {
            foreach (StreetZone zone in map.Zones)
                if (zone != road && zone.Contains(x, y)
                    && (zone.Ground == Ground.Tarmac || map.GroundAt(x, y) != road.Ground)) return true;
            return false;
        }

        // ---------------------------------------------------------------- Alentours

        /// <summary>
        /// Des rangs de bâtiments autour du plan, sauf sur les routes, la plage et l'eau.
        /// Seul le premier est détaillé ; les autres sont fondus dans le maillage commun.
        /// </summary>
        void BuildHorizon(Landmarks far)
        {
            Decor decor = Decor.Of(map.CommuneId);
            const float step = 13.5f;
            // Style « Stylized Premium » : le fond est coupé en quatre côtés, pour ne dessiner que ceux que l'on regarde, et sans ombre.
            const int FirstQuietRing = 2;
            var quiet = new Landmarks[4];
            var backdrop = new MeshBuilder[4];
            for (int ring = 0; ring < 5; ring++)
            {
                float distance = 8f + ring * 14f;
                if (shapes.IsPremium && ring == FirstQuietRing)
                    for (int side = 0; side < quiet.Length; side++) quiet[side] = new Landmarks(new Sculptor(backdrop[side] = new MeshBuilder(), shapes));
                for (float x = -12f - ring * 13f; x < map.Width + 14f + ring * 13f; x += step)
                {
                    AddFar(quiet[0] ?? far, decor, x, map.Depth + distance, 0f, ring);
                    AddFar(quiet[1] ?? far, decor, x, -distance, 180f, ring);
                }
                for (float y = 4f - ring * 13f; y < map.Depth + ring * 13f; y += step)
                {
                    AddFar(quiet[2] ?? far, decor, -distance, y, -90f, ring);
                    AddFar(quiet[3] ?? far, decor, map.Width + distance, y, 90f, ring);
                }
            }
            for (int side = 0; side < quiet.Length; side++)
            {
                if (quiet[side] == null) continue;
                quiet[side].PlaceRiders(shapes, transform);
                backdrop[side].Build(levels[0].transform, false);
            }
        }

        void AddFar(Landmarks far, Decor decor, float x, float y, float yaw, int ring)
        {
            const float room = 7f;
            for (float dx = -room; dx <= room; dx += room)
                for (float dy = -room; dy <= room; dy += room)
                {
                    Ground ground = map.GroundAt(x + dx, y + dy);
                    if (ground == Ground.Tarmac || StreetMap.IsSunken(ground) || ground == Ground.Sand) return;
                }
            foreach (StreetProp prop in map.Props)
            {
                MapPoint local = prop.ToLocal(x, y);
                if (Mathf.Abs(local.X) < prop.Size.X / 2f + room && Mathf.Abs(local.Y) < prop.Size.Y / 2f + room && prop.Size.Height > LowHeight) return;
            }
            string[] models = ring > 0 ? decor.Skyline : decor.Buildings;
            int pick = Mathf.RoundToInt(Mathf.Abs(x * 3f + y * 7f)) % models.Length;
            var building = new StreetProp { Model = models[pick], X = x, Y = y, Yaw = yaw };
            if (ring > 0) far.Draw(building, true);
            else Add(building);
        }

        // ---------------------------------------------------------------- Habitants

        /// <summary>Distance où un habitant disparaît : plus courte dans les quartiers pleins de monde, où la foule pèse plus que les immeubles.</summary>
        float PersonDistance
        {
            get
            {
                if (personDistance == 0f)
                {
                    int count = 0;
                    foreach (StreetProp prop in map.Props)
                        if (prop.Model.StartsWith("passant") || prop.Model.StartsWith("vendeu") || prop.Model.StartsWith("assis")) count++;
                    personDistance = count > 70 ? 28f : count > 40 ? 34f : 45f;
                }
                return personDistance;
            }
        }
        float personDistance;

        bool AddPerson(StreetProp prop)
        {
            bool isWoman = prop.Model == "passante" || prop.Model == "vendeuse" || prop.Model == "assise" || prop.Model == "danseuse";
            if (!isWoman && prop.Model != "passant" && prop.Model != "vendeur" && prop.Model != "assis" && prop.Model != "danseur") return false;

            int seed = Mathf.RoundToInt(prop.X * 7f + prop.Y * 3f);
            var person = new GameObject(prop.Model);
            person.transform.SetParent(LevelAt(prop.Y), false);
            person.transform.localPosition = new Vector3(prop.X, 0f, prop.Y);
            // Les personnages regardent vers +Z, les objets vers -Z.
            person.transform.localRotation = Quaternion.Euler(0f, prop.Yaw + 180f, 0f);
            ClipPlayer player = Look.Create(Look.ForPasser(seed, isWoman), person.transform, shapes, false, PersonDistance);
            player.Play(prop.Model.StartsWith("assis") ? "Sit" : prop.Model.StartsWith("danse") ? "Clap" : "Idle");
            people.Add(player);
            return true;
        }

        /// <summary>Met la maison d'un joueur à la place du bâtiment du décor, ou le rend si house est null.</summary>
        /// <param name="height">Hauteur d'un immeuble ou d'un chantier ; 0 pour une maison.</param>
        public void ShowHouse(Plot plot, GameObject house, float height = 0f)
        {
            Hideable place = hideables.Find(item => item.Prop.X == plot.X && item.Prop.Y == plot.Y);
            if (place != null && place.Object != null)
            {
                place.Object.SetActive(house == null);
                place.House = house;
                place.HouseSize = house != null && height > 0f ? new PropSize(plot.Width, plot.Depth, height, 0f, 0f) : (PropSize?)null;
                return;
            }
            // Dans une cité, rien n'attend sur la parcelle.
            if (place != null) hideables.Remove(place);
            if (house != null) hideables.Add(new Hideable { House = house, Prop = new StreetProp { X = plot.X, Y = plot.Y, Yaw = plot.Yaw }, Size = new PropSize(plot.Width, plot.Depth, height > 0f ? height : 4f, 0f, 0f) });
        }

        /// <summary>Les travaux de la mairie changent : la carte des lumières se refait avec ou sans les lampes des poteaux.</summary>
        public void LightPoles(bool isLit)
        {
            NightView night = GetComponent<NightView>();
            if (night == null) return;
            Destroy(night);
            gameObject.AddComponent<NightView>().Initialize(map, isLit);
        }

        public void Tick(Vector3 cameraPosition, Vector3 target)
        {
            for (int i = 0; i < levels.Length && levels.Length > 1; i++)
                if (levels[i].activeSelf != (i == map.LevelOf(target.z))) levels[i].SetActive(!levels[i].activeSelf);
            ceiling?.Tick(cameraPosition);
            // Ceux des autres étages ne bougent pas : on ne les voit pas.
            foreach (ClipPlayer person in people)
                if (person.Body.gameObject.activeInHierarchy) person.Tick(Time.deltaTime);
            foreach (Hideable item in hideables)
            {
                bool visible = !Hides(item, cameraPosition, target);
                GameObject shown = item.House != null ? item.House : item.Object;
                if (shown.activeSelf != visible) shown.SetActive(visible);
            }
        }

        /// <summary>Vrai si l'objet coupe la ligne entre la caméra et le personnage.</summary>
        static bool Hides(Hideable item, Vector3 camera, Vector3 target)
        {
            const float margin = 0.6f;
            PropSize size = item.House != null && item.HouseSize.HasValue ? item.HouseSize.Value : item.Size;
            // L'escalator reste sous les pieds de celui qui le prend.
            if (target.y > 0.05f && (item.Prop.Model == "escalator" || item.Prop.Model == "escalier_marche")) return false;
            MapPoint from = item.Prop.ToLocal(target.x, target.z), to = item.Prop.ToLocal(camera.x, camera.z);
            float near = 0f, far = 1f;
            // La pile d'un viaduc cache aussi celui qui est derrière, sous le tablier.
            if (item.Prop.Deck != null && item.Prop.Deck.HasPier
                && Clip(from.X, to.X, -item.Size.BlockX / 2f - margin, item.Size.BlockX / 2f + margin, ref near, ref far)
                && Clip(from.Y, to.Y, -item.Size.BlockY / 2f - margin, item.Size.BlockY / 2f + margin, ref near, ref far)) return true;
            near = 0f;
            far = 1f;
            return Clip(from.X, to.X, -size.X / 2f - margin, size.X / 2f + margin, ref near, ref far)
                && Clip(from.Y, to.Y, -size.Y / 2f - margin, size.Y / 2f + margin, ref near, ref far)
                && Clip(target.y + 1.2f, camera.y, item.Prop.Underside - 1f, size.Height, ref near, ref far);
        }

        /// <summary>Réduit [near, far] à la partie du segment comprise entre deux plans ; faux s'il n'en reste rien.</summary>
        static bool Clip(float from, float to, float min, float max, ref float near, ref float far)
        {
            float length = to - from;
            if (Mathf.Abs(length) < 0.0001f) return from > min && from < max;
            float a = (min - from) / length, b = (max - from) / length;
            near = Mathf.Max(near, Mathf.Min(a, b));
            far = Mathf.Min(far, Mathf.Max(a, b));
            return near < far;
        }

        void OnDestroy()
        {
            foreach (ClipPlayer person in people) person.Dispose();
        }
    }
}
