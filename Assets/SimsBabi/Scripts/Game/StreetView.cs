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

        /// <summary>
        /// La rue et ses alentours, en neuf morceaux : le plan au milieu, les quatre côtés et les quatre coins.
        /// Quand la commune voisine est dessinée, elle remplace le côté où elle commence.
        /// </summary>
        const int Regions = 9, Middle = 4;
        readonly Transform[] regions = new Transform[Regions];
        readonly MeshBuilder[] builders = new MeshBuilder[Regions];
        readonly Landmarks[] drawn = new Landmarks[Regions];
        int RegionAt(float x, float y) => levels.Length > 1 ? Middle : (x < 0f ? 0 : x > map.Width ? 2 : 1) + 3 * (y < 0f ? 0 : y > map.Depth ? 2 : 1);
        MeshBuilder BuilderAt(float x, float y) => levels.Length > 1 ? grounds[map.LevelOf(y)] : builders[RegionAt(x, y)];

        /// <summary>Dans un magasin seulement, sinon null.</summary>
        ShopCeiling ceiling;
        Transform ParentAt(float x, float y) => levels.Length > 1 ? levels[map.LevelOf(y)].transform : regions[RegionAt(x, y)];

        public string CommuneId => map.CommuneId;

        /// <summary>La hauteur du sol sous les pieds.</summary>
        public Footing Footing { get; private set; }
        public bool Shows(StreetMap street) => map == street;

        public void Initialize(StreetMap street, Shapes sharedShapes)
        {
            foreach (object _ in Steps(street, sharedShapes)) { }
        }

        /// <summary>Dessine la rue peu à peu : chaque étape est courte, pour préparer la commune voisine sans figer l'image.</summary>
        public IEnumerable<object> Steps(StreetMap street, Shapes sharedShapes)
        {
            map = street;
            shapes = sharedShapes;
            Footing = new Footing(map);
            foreach (StreetProp prop in map.Props) Footing.Add(prop);
            levels = new GameObject[map.Levels];
            grounds = new MeshBuilder[map.Levels];
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = new GameObject("Niveau " + i);
                levels[i].transform.SetParent(transform, false);
                grounds[i] = new MeshBuilder();
            }
            for (int i = 0; i < Regions; i++)
            {
                regions[i] = new GameObject("Partie " + i).transform;
                regions[i].SetParent(levels[0].transform, false);
                builders[i] = i == Middle ? grounds[0] : new MeshBuilder();
                drawn[i] = new Landmarks(new Sculptor(builders[i], shapes));
            }
            // Ce qui n'existe que dans la rue : ronds-points, lignes et alentours.
            BuildGround();
            BuildRounds(grounds[0]);
            yield return null;
            BuildEdges();
            BuildSkirt();
            yield return null;
            BuildRoadLines();
            foreach (StreetProp prop in map.Props)
            {
                Landmarks low = drawn[RegionAt(prop.X, prop.Y)];
                if (shapes.IsPremium && prop.Model == Crossing.Zebra) PaintZebra(prop);
                else if (map.LevelDepth == 0 && low.Knows(prop.Model) && (prop.Size.Height < LowHeight || IsFar(prop))) low.Draw(prop, true);
                else Add(prop);
                if (prop.Model == "ascenseur") MallLift.Add(ParentAt(prop.X, prop.Y), shapes, new Vector3(prop.X, 0f, prop.Y));
                yield return null;
            }
            // Dans un magasin, pas de ville autour des murs.
            if (!IsIndoors)
                foreach (object step in BuildHorizon()) yield return step;
            for (int i = 0; i < Regions; i++) drawn[i].PlaceRiders(shapes, regions[i]);
            for (int i = 1; i < levels.Length; i++) BuildBelow(i);
            for (int i = 1; i < levels.Length; i++) grounds[i].Build(levels[i].transform);
            for (int i = 0; i < Regions; i++)
                foreach (object step in builders[i].Pieces(regions[i])) yield return step;
            if (shapes.IsPremium) gameObject.AddComponent<NightView>().Initialize(map);
            if (Shop.InPlan(map.CommuneId) != null) ceiling = new ShopCeiling(map, shapes, levels);
        }

        /// <summary>Dans un magasin ou un lieu de travail.</summary>
        bool IsIndoors => StoreInteriors.IsStore(map.CommuneId) || map.IsWorkplace;

        /// <summary>Retire les alentours inventés de ce côté, parce qu'une vraie commune y est dessinée ; null les remet tous.</summary>
        public void OpenSide(Side? side)
        {
            for (int i = 0; i < Regions; i++)
            {
                int column = i % 3, row = i / 3;
                bool isOpen = side == Side.West && column == 0 || side == Side.East && column == 2 || side == Side.South && row == 0 || side == Side.North && row == 2;
                if (regions[i].gameObject.activeSelf == isOpen) regions[i].gameObject.SetActive(!isOpen);
            }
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
            GameObject item = Landmarks.Create(shapes, ParentAt(prop.X, prop.Y), prop);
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
                int start = 0;
                for (int column = 1; column < xs.Count; column++)
                {
                    Ground ground = map.GroundAt((xs[start] + xs[start + 1]) / 2f, middle, false);
                    if (column + 1 < xs.Count && map.GroundAt((xs[column] + xs[column + 1]) / 2f, middle, false) == ground
                        && RegionAt((xs[start] + xs[start + 1]) / 2f, middle) == RegionAt((xs[column] + xs[column + 1]) / 2f, middle)) continue;
                    if (ground != Ground.Atrium) BuilderAt((xs[start] + xs[start + 1]) / 2f, middle).Floor(MaterialOf(ground), xs[start], ys[row], xs[column], ys[row + 1], HeightOf(ground), ground == Ground.Water ? 0.1f : 0.25f);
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
                    Footing.Raise(zone.MinX, zone.MinY, zone.MaxX, zone.MaxY, height);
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
                var middle = new Vector2(x, y);
                Footing.RaiseRound(middle, 0f, radius, height);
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
                    float first = i * 360f / sides, last = (i + 1) * 360f / sides;
                    Footing.RaiseRound(middle, low - 0.1f, high + 0.1f, height + tall, at =>
                    {
                        float angle = Mathf.Repeat(Mathf.Atan2(at.x - x, at.y - y) * Mathf.Rad2Deg, 360f);
                        return angle >= first - 2f && angle <= last + 2f;
                    });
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

        /// <summary>La tranche du terrain, tout autour du plan : à la frontière, l'eau de la voisine peut commencer plus bas.</summary>
        void BuildSkirt()
        {
            if (!shapes.IsPremium) return;
            const float wide = 0.3f, inside = 0.5f, top = -0.03f, bottom = WaterLevel - 0.1f, y = (top + bottom) / 2f, tall = top - bottom;
            Material wall = MaterialOf(Ground.Paving);
            foreach (bool alongX in new[] { true, false })
            {
                List<float> cuts = Cuts(alongX);
                float depth = alongX ? map.Depth : map.Width, length = alongX ? map.Width : map.Depth;
                foreach (float line in new[] { 0f, depth })
                    for (int i = 0; i + 1 < cuts.Count; i++)
                    {
                        if (cuts[i] < 0f || cuts[i + 1] > length) continue;
                        float at = (cuts[i] + cuts[i + 1]) / 2f, within = line > 0f ? line - inside : inside, middle = line > 0f ? line - wide / 2f : wide / 2f;
                        if (HeightOf(alongX ? map.GroundAt(at, within, false) : map.GroundAt(within, at, false)) < 0f) continue;
                        grounds[0].Box(wall, alongX ? new Vector3(at, y, middle) : new Vector3(middle, y, at), alongX ? new Vector3(cuts[i + 1] - cuts[i], tall, wide) : new Vector3(wide, tall, cuts[i + 1] - cuts[i]));
                    }
            }
        }

        void Edge(Ground before, Ground after, float at, float from, float to, bool alongY)
        {
            if (before == after) return;
            // Sur la limite du plan, la bordure va avec les alentours : elle disparaît avec eux.
            float center = (from + to) / 2f, line = at <= 0f ? at - 0.01f : at >= (alongY ? map.Width : map.Depth) ? at + 0.01f : at;
            MeshBuilder builder = alongY ? BuilderAt(line, center) : BuilderAt(center, line);
            void Strip(Material material, float offset, float width, float bottom, float top)
            {
                float middle = (from + to) / 2f, length = to - from, y = (bottom + top) / 2f;
                builder.Box(material, alongY ? new Vector3(at + offset, y, middle) : new Vector3(middle, y, at + offset),
                    alongY ? new Vector3(width, top - bottom, length) : new Vector3(length, top - bottom, width));
            }

            void Curb(float offset, float width, float top)
            {
                float low = at + offset - width / 2f, high = low + width;
                if (alongY) Footing.Raise(low, from, high, to, top);
                else Footing.Raise(from, low, to, high, top);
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
                else
                {
                    float quay = land == Ground.Wood ? 0.02f : 0.12f;
                    Strip(MaterialOf(land == Ground.Wood ? Ground.Wood : Ground.Paving), side * 0.2f, 0.4f, WaterLevel - 0.1f, quay);
                    Curb(side * 0.2f, 0.4f, quay);
                }
            }
            else if (before == Ground.Tarmac || after == Ground.Tarmac)
            {
                float side = before == Ground.Tarmac ? 1f : -1f;
                Strip(shapes.IsPremium ? shapes.GetGround(new Color(0.71f, 0.69f, 0.65f), null, "bitume") : MaterialOf(Ground.Paving), side * 0.15f, 0.3f, 0f, hasRounds ? 0.2f : 0.1f);
                Curb(side * 0.15f, 0.3f, hasRounds ? 0.2f : 0.1f);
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

        void BuildRoadLines()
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
                    MeshBuilder builder = alongX ? BuilderAt(p + 1.1f, middle) : BuilderAt(middle, p + 1.1f);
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
        IEnumerable<object> BuildHorizon()
        {
            Decor decor = Decor.Of(map.CommuneId);
            const float step = 13.5f;
            // Style « Stylized Premium » : le fond lointain est à part, sans ombre.
            const int FirstQuietRing = 2;
            var quiet = new Landmarks[Regions];
            var backdrop = new MeshBuilder[Regions];
            if (shapes.IsPremium)
                for (int i = 0; i < Regions; i++) quiet[i] = new Landmarks(new Sculptor(backdrop[i] = new MeshBuilder(), shapes));
            for (int ring = 0; ring < 5; ring++)
            {
                float distance = 8f + ring * 14f;
                Landmarks[] far = shapes.IsPremium && ring >= FirstQuietRing ? quiet : drawn;
                for (float x = -12f - ring * 13f; x < map.Width + 14f + ring * 13f; x += step)
                {
                    AddFar(far[RegionAt(x, map.Depth + distance)], decor, x, map.Depth + distance, 0f, ring);
                    AddFar(far[RegionAt(x, -distance)], decor, x, -distance, 180f, ring);
                    yield return null;
                }
                for (float y = 4f - ring * 13f; y < map.Depth + ring * 13f; y += step)
                {
                    AddFar(far[RegionAt(-distance, y)], decor, -distance, y, -90f, ring);
                    AddFar(far[RegionAt(map.Width + distance, y)], decor, map.Width + distance, y, 90f, ring);
                    yield return null;
                }
            }
            for (int i = 0; i < Regions; i++)
            {
                if (quiet[i] == null) continue;
                quiet[i].PlaceRiders(shapes, regions[i]);
                foreach (object piece in backdrop[i].Pieces(regions[i], false)) yield return piece;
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

        /// <summary>Ce que font les gens arrêtés dans la rue ; le premier revient plus souvent.</summary>
        static readonly string[] Poses = { "Idle", "Talk", "Arms", "Phone", "Idle", "Talk" };

        /// <summary>Quelqu'un du décor : il ne se promène pas, mais on peut lui parler.</summary>
        internal sealed class Stander
        {
            public Neighbour Person;
            public GameObject Body;
            public ClipPlayer Player;
            public PlayerLook Look;
            public Quaternion Facing;
            public string Pose;
            public bool IsSeated;
        }

        internal readonly List<Stander> Standers = new List<Stander>();

        /// <summary>Celui à qui le joueur parle, ou null : la discussion l'anime, plus le décor.</summary>
        internal Stander Busy;

        bool AddPerson(StreetProp prop)
        {
            if (!StreetModels.IsPerson(prop.Model)) return false;
            int seed = Citizens.SeedAt(map.CommuneId, prop);
            var person = new GameObject(prop.Model);
            person.transform.SetParent(ParentAt(prop.X, prop.Y), false);
            // Assis, il suit sa chaise, posée au niveau zéro.
            person.transform.localPosition = new Vector3(prop.X, prop.Model.StartsWith("assis") ? 0f : Footing.HeightAt(prop.X, prop.Y), prop.Y);
            // Les personnages regardent vers +Z, les objets vers -Z.
            person.transform.localRotation = Quaternion.Euler(0f, prop.Yaw + 180f, 0f);
            PlayerLook look = Look.ForPasser(seed, StreetModels.IsWoman(prop.Model));
            ClipPlayer player = Look.Create(look, person.transform, shapes, false, PersonDistance);
            bool isSeated = prop.Model.StartsWith("assis"), isAtDesk = prop.Model.EndsWith("_poste");
            // La parité donne le sexe : la pose se tire à côté.
            string pose = prop.Model.StartsWith("danse") ? "Dance" : isAtDesk ? "Sit" : isSeated ? seed / 2 % 3 == 0 ? "SitTalk" : "SitIdle" : Poses[seed / 2 % Poses.Length];
            player.Play(pose);
            // À son bureau, il tape au clavier.
            if (isAtDesk) player.Do(Habit.Type);
            people.Add(player);
            Standers.Add(new Stander { Person = Citizens.Of(map.CommuneId, prop), Body = person, Player = player, Look = look, Facing = person.transform.localRotation, Pose = pose, IsSeated = isSeated });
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

        /// <summary>Les habitants du décor bougent, même dans la commune voisine. Ceux des autres étages, non : on ne les voit pas.</summary>
        public void Animate()
        {
            foreach (ClipPlayer person in people)
                if (person != Busy?.Player && person.Body.gameObject.activeInHierarchy) person.Tick(Time.deltaTime);
        }

        public void Tick(Vector3 cameraPosition, Vector3 target)
        {
            for (int i = 0; i < levels.Length && levels.Length > 1; i++)
                if (levels[i].activeSelf != (i == map.LevelOf(target.z))) levels[i].SetActive(!levels[i].activeSelf);
            ceiling?.Tick(cameraPosition);
            Animate();
            // Dehors, c'est la caméra qui se rapproche (voir FreeLength) : seuls les feuillages s'effacent. Entre les murs d'un magasin, elle n'a pas la place.
            foreach (Hideable item in hideables)
            {
                bool visible = !IsIndoors && !IsLeafy(item) || !Hides(item, cameraPosition, target);
                GameObject shown = item.House != null ? item.House : item.Object;
                if (shown.activeSelf != visible) shown.SetActive(visible);
            }
        }

        /// <summary>Un arbre, une plante : un tronc mince sous une grande couronne. On n'y cogne pas la caméra.</summary>
        static bool IsLeafy(Hideable item) => item.House == null && item.Prop.Deck == null && item.Size.BlockX > 0f && item.Size.BlockX < 0.45f * item.Size.X && item.Size.BlockY < 0.45f * item.Size.Y;

        /// <summary>Jusqu'où la caméra peut reculer depuis le personnage sans entrer dans un bâtiment ni passer au-dessus d'un toit.</summary>
        /// <param name="head">Ce que vise la caméra.</param>
        /// <param name="camera">Là où elle voudrait être.</param>
        public float FreeLength(Vector3 head, Vector3 camera)
        {
            const float skin = 0.25f, roof = 0.7f;
            float length = (camera - head).magnitude, free = length;
            if (IsIndoors) return length;
            foreach (Hideable item in hideables)
            {
                if (IsLeafy(item)) continue;
                PropSize size = item.House != null && item.HouseSize.HasValue ? item.HouseSize.Value : item.Size;
                bool isOpen = item.House == null && size.BlockX <= 0f;
                // Un toit sur poteaux : on tourne dessous, sans passer à travers.
                float floor = item.House == null ? item.Prop.Z : 0f, bottom = item.Prop.Deck != null ? item.Prop.Underside : floor + (isOpen ? size.Height * roof : -1f);
                MapPoint from = item.Prop.ToLocal(head.x, head.z), to = item.Prop.ToLocal(camera.x, camera.z);
                float near = 0f, far = 1f;
                if (!Clip(from.X, to.X, -size.X / 2f - skin, size.X / 2f + skin, ref near, ref far) || !Clip(from.Y, to.Y, -size.Y / 2f - skin, size.Y / 2f + skin, ref near, ref far)
                    || !Clip(head.y, camera.y, bottom - skin, floor + size.Height + skin, ref near, ref far)) continue;
                // Déjà dedans, contre un mur ou sous un auvent bas : rien à faire, la caméra garde sa place.
                if (near > 0f) free = Mathf.Min(free, near * length);
            }
            return free;
        }

        /// <summary>Vrai si l'objet coupe la ligne entre la caméra et le personnage.</summary>
        static bool Hides(Hideable item, Vector3 camera, Vector3 target)
        {
            const float margin = 0.6f;
            // La cabine non plus ne s'efface pas autour de celui qui la prend : il resterait ses portes, toutes seules.
            if (item.Prop.Model == "ascenseur") return false;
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
