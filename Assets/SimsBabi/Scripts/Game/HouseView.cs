using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Cut : seuls les murs qui cachent une pièce sont coupés bas. Low : tous. Full : aucun, avec le toit posé.</summary>
    public enum WallView { Cut, Low, Full }

    /// <summary>
    /// Affiche un niveau de la maison : sols, murs et meubles. Les murs qui cachent une pièce
    /// à la caméra sont coupés bas, les autres gardent leur vraie hauteur.
    /// Le niveau montré est toujours à la hauteur zéro ; sa façade et le jardin sont dessinés dessous.
    /// </summary>
    public sealed class HouseView : MonoBehaviour
    {
        readonly Dictionary<Furniture, GameObject> items = new Dictionary<Furniture, GameObject>();
        readonly Dictionary<Furniture, string> looks = new Dictionary<Furniture, string>();
        World world;
        Shapes shapes;
        GameObject shell;
        int viewQuadrant = -1;
        WallView wallView;

        /// <summary>Le niveau montré : on n'en voit qu'un à la fois.</summary>
        public int Level { get; private set; }

        public void Initialize(World newWorld, Shapes newShapes)
        {
            world = newWorld;
            shapes = newShapes;
            if (world.Stage != BuildStage.Finished)
            {
                var site = new MeshBuilder();
                Worksite.Build(site, world.Grid, world.Stage, shapes);
                site.Build(transform);
            }
            foreach (Furniture item in world.Furniture) AddFurniture(item);
            world.WallsChanged += Rebuild;
            world.FurnitureAdded += AddFurniture;
            world.FurnitureRemoved += RemoveFurniture;
            world.LooksChanged += RefreshLooks;
        }

        void OnDestroy()
        {
            if (world == null) return;
            world.WallsChanged -= Rebuild;
            world.FurnitureAdded -= AddFurniture;
            world.FurnitureRemoved -= RemoveFurniture;
            world.LooksChanged -= RefreshLooks;
        }

        /// <summary>À appeler quand la caméra tourne : ne reconstruit que si les murs à couper changent.</summary>
        public void SetViewDirection(Vector3 forward)
        {
            int quadrant = (forward.x > 0f ? 1 : 0) + (forward.z > 0f ? 2 : 0);
            if (quadrant == viewQuadrant) return;
            viewQuadrant = quadrant;
            Rebuild();
        }

        public void Show(int level, WallView walls)
        {
            if (level == Level && walls == wallView) return;
            Level = level;
            wallView = walls;
            Rebuild();
        }

        void Rebuild()
        {
            foreach (KeyValuePair<Furniture, GameObject> item in items) Place(item.Key, item.Value);
            MeshBuilder.Clear(shell);
            shell = new GameObject("Murs et sols");
            shell.transform.SetParent(transform, false);
            var builder = new MeshBuilder();
            bool isBare = world.Stage != BuildStage.Finished;
            var house = new HouseShell(builder, shapes, world.Grid, HouseShell.OriginalPaint(world.Commune.Id)) { IsBare = isBare, IsClosed = wallView == WallView.Full };
            if (!isBare)
            {
                house.AddFloors(Level);
                if (Level == 0)
                {
                    // Petite terrasse devant la porte.
                    Cell door = HomeTemplate.Entrance;
                    builder.Floor(shapes.GetMaterial(Color.white, "trottoir"), door.X - 1.5f, -0.5f, door.X + 1.5f, door.Y + 0.5f, 0.006f);
                }
                if (wallView == WallView.Full) house.AddRoof(Level);
            }
            // Sur un chantier, les murs montent après les fondations.
            if (world.Stage >= BuildStage.Walls)
                foreach (WallEdge edge in world.Grid.Walls)
                    if (edge.Level == Level) house.AddWall(edge, IsLow(edge));
            if (!isBare) MansionParts.AddPassages(builder, shapes, world.Grid, Level, false);
            if (!isBare && Level == 0) AddCellarSteps(builder);
            // Autour du sous-sol, la terre.
            if (Level < 0) builder.Floor(shapes.GetMaterial(new Color(0.9f, 0.86f, 0.82f), "laterite"), -60f, -60f, 80f, 80f, -0.02f, 0.25f);
            if (world.Extension != HomeParts.None && Level == 0) Worksite.AddSupplies(builder, shapes, new Vector3(17f, 0f, 1.6f));
            builder.Build(shell.transform);
            lifts.Clear();
            if (!isBare)
                foreach (Cell stop in world.Grid.Lift)
                    if (stop.Level == Level) lifts.Add(HomeLift.Create(shell.transform, shapes, stop, world.Grid.LiftStyle));
            for (int below = 0; below < Level; below++) AddStoreyBelow(below);
        }

        /// <summary>L'escalier du sous-sol, vu d'en haut : ses marches s'assombrissent, au lieu de laisser voir l'herbe.</summary>
        void AddCellarSteps(MeshBuilder builder)
        {
            const int perCell = 3;
            float top = HomeTemplate.StairHead(world.Housing, 0).Y - 0.5f, length = top - HomeTemplate.StairFoot(world.Housing, 0).Y - 0.5f;
            foreach (Cell cell in world.Grid.Floors)
            {
                if (cell.Level != 0 || !world.Grid.IsWell(cell)) continue;
                for (int i = 0; i < perCell; i++)
                {
                    float low = cell.Y - 0.5f + (float)i / perCell, high = low + 1f / perCell;
                    float light = Mathf.Lerp(0.62f, 0.08f, (top - high) / length);
                    builder.Floor(shapes.GetMaterial(new Color(light, light * 0.97f, light * 0.93f)), cell.X - 0.5f, low, cell.X + 0.5f, high, 0.012f);
                }
            }
        }

        /// <summary>Un étage du dessous, fermé : on n'en voit que la façade, et l'escalier par sa trémie.</summary>
        void AddStoreyBelow(int level)
        {
            var root = new GameObject("Étage du dessous");
            root.transform.SetParent(shell.transform, false);
            root.transform.localPosition = Vector3.up * HeightOf(level);
            var builder = new MeshBuilder();
            var house = new HouseShell(builder, shapes, world.Grid, HouseShell.OriginalPaint(world.Commune.Id)) { IsClosed = true };
            foreach (WallEdge edge in world.Grid.Walls)
            {
                if (edge.Level != level || world.Grid.IsRoom(edge.SideA) == world.Grid.IsRoom(edge.SideB) && world.Grid.LookOf(edge).Kind != WallKind.Rail) continue;
                house.AddWall(edge, false);
                if (world.Grid.LookOf(edge).Kind != WallKind.Rail) MansionParts.AddSlab(builder, shapes, edge);
            }
            house.AddRoof(level);
            if (level == Level - 1)
            {
                house.AddFloors(level);
                MansionParts.AddPassages(builder, shapes, world.Grid, level);
            }
            builder.Build(root.transform);
        }

        /// <summary>La cabine porte celui qui la prend ; ses portes s'ouvrent devant celui qui approche.</summary>
        public void TickLifts()
        {
            const float near = 2.1f;
            foreach (HomeLift lift in lifts)
            {
                if (lift == null) continue;
                float height = 0f;
                bool isOpen = false, isRidden = false;
                foreach (SimAgent sim in world.Sims)
                {
                    if (!sim.IsHome) continue;
                    if (sim.IsInLift && sim.Cell.X == lift.Stop.X && sim.Cell.Y == lift.Stop.Y)
                    {
                        height = HeightOf(sim.Cell.Level) + sim.Climb * Shapes.StoreyHeight;
                        isOpen = sim.AreDoorsOpen && Mathf.Abs(height) < 0.1f;
                        isRidden = true;
                        break;
                    }
                    if (sim.Cell.Level != Level || !sim.IsMoving) continue;
                    // Un simple passant ne l'ouvre pas : il faut venir vers elle, ou en sortir.
                    float x = sim.X - lift.Stop.X, y = sim.Y - lift.Stop.Y;
                    if (Mathf.Abs(x) < 0.6f && y < 0.6f && y > -near) isOpen = true;
                }
                lift.Tick(height, isOpen, isRidden);
            }
        }

        readonly List<HomeLift> lifts = new List<HomeLift>();

        public HousingType Housing => world.Housing;
        public bool HasSpiral => world.Grid.StairStyle == Finish.Spiral;

        /// <summary>Hauteur d'un niveau par rapport à celui que l'on regarde.</summary>
        public float HeightOf(int level) => (level - Level) * Shapes.StoreyHeight;

        /// <summary>On voit le niveau choisi, et le jardin depuis tous les étages.</summary>
        public bool IsShown(Cell cell) => cell.Level == Level || cell.Level == 0 && Level > 0 && !world.Grid.IsIndoor(cell);

        Vector3 CenterOf(Furniture item) => Shapes.CenterOf(item) + Vector3.up * HeightOf(item.Origin.Level);

        /// <summary>Le meuble que l'on déplace : l'aperçu prend sa place.</summary>
        Furniture carried;

        public void Carry(Furniture item)
        {
            if (item == carried) return;
            Furniture before = carried;
            carried = item;
            if (before != null && items.TryGetValue(before, out GameObject old)) Place(before, old);
            if (item != null && items.TryGetValue(item, out GameObject model)) Place(item, model);
        }

        void Place(Furniture item, GameObject model)
        {
            model.SetActive(IsShown(item.Origin) && !IsHidden(item));
            model.transform.localPosition = CenterOf(item);
        }

        /// <summary>Quelqu'un nourrit les poissons de cet aquarium.</summary>
        public void FeedFish(Furniture tank)
        {
            if (items.TryGetValue(tank, out GameObject model) && model.TryGetComponent(out FishTank fish)) fish.Feed();
        }

        /// <summary>Un tableau disparaît avec le mur coupé bas qui le porte ; un lustre, quand on dessine au sol.</summary>
        bool IsHidden(Furniture item)
        {
            if (item == carried) return true;
            if (!item.Definition.IsHung || item.Origin.Level != Level) return false;
            return item.Definition.OnWall ? IsLow(WallEdge.Between(item.Origin, item.Origin + item.Back)) : wallView != WallView.Cut;
        }

        /// <summary>Coupé bas s'il cache une pièce à la caméra.</summary>
        bool IsLow(WallEdge edge)
        {
            if (wallView != WallView.Cut) return wallView == WallView.Low;
            bool isLookingPositive = edge.Vertical ? (viewQuadrant & 1) != 0 : (viewQuadrant & 2) != 0;
            return world.Grid.IsIndoor(isLookingPositive ? edge.SideB : edge.SideA);
        }

        void AddFurniture(Furniture item)
        {
            string look = LookOf(item);
            GameObject model = item.Definition.IsPool ? MansionParts.CreatePool(transform, shapes, item.SizeX, item.SizeY, HomeTemplate.PoolCorner(world.Housing) != null)
                : shapes.AddFurniture(transform, item, look, Shapes.CenterOf(item));
            string screen = ScreenOf(item);
            if (screen != null) shapes.AddModel(model.transform, screen, Vector3.zero);
            if (item.Definition.Id == "aquarium") FishTank.Add(model, shapes);
            if (item.IsBroken) shapes.AddModel(model.transform, "panne", Vector3.up * SignHeight);
            else if (LampHeights.TryGetValue(item.Definition.Id, out float bulb)) NightView.AddLamp(model.transform, Vector3.up * bulb, 0.75f, 0.13f);
            Place(item, model);
            items.Add(item, model);
            looks.Add(item, StateOf(item));
        }

        const float SignHeight = 1.75f;

        /// <summary>La hauteur de l'ampoule de chaque lampe : la nuit, elle brille.</summary>
        static readonly Dictionary<string, float> LampHeights = new Dictionary<string, float>
        {
            ["lamp"] = 1.45f, ["arc_lamp"] = 1.75f, ["paper_lamp"] = 0.8f, ["tripod_lamp"] = 1.38f, ["ceiling_light"] = 2.36f, ["wicker_pendant"] = 1.93f, ["chandelier"] = 2.15f
        };

        string StateOf(Furniture item) => $"{LookOf(item)}{item.IsBroken}{ScreenOf(item)}";

        /// <summary>Une vitre sombre devant l'image d'un écran éteint, ou null. Sur le petit bureau, gris au départ, c'est l'image que l'on ajoute.</summary>
        string ScreenOf(Furniture item)
        {
            if (!item.HasSwitch) return null;
            bool isLit = item.IsOn && !item.IsBroken && world.HasPower;
            string id = item.Definition.Id;
            return id == "desk" ? isLit ? "allume_desk" : null : isLit ? null : "eteint_" + id;
        }

        /// <summary>Le potager change de modèle en poussant ; la terre nue est celui du catalogue.</summary>
        string LookOf(Furniture item)
        {
            Garden garden = world.Garden;
            if (item.Definition.Id != Garden.FurnitureId || garden.Crop == null) return item.Definition.Id;
            return garden.IsRipe ? $"{Garden.FurnitureId}_{garden.Stage}_{garden.Crop.Id}" : $"{Garden.FurnitureId}_{garden.Stage}";
        }

        /// <summary>Remplace les meubles qui viennent de tomber en panne, d'être réparés ou de pousser.</summary>
        void RefreshLooks()
        {
            foreach (Furniture item in new List<Furniture>(items.Keys))
            {
                if (looks[item] == StateOf(item)) continue;
                RemoveFurniture(item);
                AddFurniture(item);
            }
        }

        void RemoveFurniture(Furniture item)
        {
            looks.Remove(item);
            if (items.Remove(item, out GameObject root)) MeshBuilder.Clear(root);
        }

        /// <summary>Meuble touché par un rayon, le plus proche d'abord.</summary>
        public Furniture Pick(Ray ray, out float distance, bool withRugs = false)
        {
            Furniture best = null;
            distance = float.MaxValue;
            foreach (Furniture item in world.Furniture)
            {
                if (!IsShown(item.Origin)) continue;
                if (item.Definition.IsFlat && !withRugs || IsHidden(item)) continue;
                // Ce qui est accroché se touche là-haut.
                float height = item.Definition.OnCeiling ? 2.2f : item.Definition.OnWall ? 1.7f : item.Definition.IsFlat ? 0f : 0.5f;
                var bounds = new Bounds(CenterOf(item) + Vector3.up * height, new Vector3(item.SizeX * 0.9f, item.Definition.IsFlat ? 0.05f : item.Definition.IsHung ? 0.7f : 1f, item.SizeY * 0.9f));
                if (!bounds.IntersectRay(ray, out float d) || d >= distance) continue;
                distance = d;
                best = item;
            }
            return best;
        }

        /// <summary>Mur touché par un rayon, le plus proche d'abord.</summary>
        public WallEdge? PickWall(Ray ray, out float distance)
        {
            WallEdge? best = null;
            distance = float.MaxValue;
            foreach (WallEdge edge in world.Grid.Walls)
            {
                if (edge.Level != Level) continue;
                float height = IsLow(edge) ? HouseShell.LowHeight : HouseShell.FullHeight;
                var center = new Vector3(edge.X + (edge.Vertical ? 0.5f : 0f), height / 2f, edge.Y + (edge.Vertical ? 0f : 0.5f));
                var bounds = new Bounds(center, edge.Vertical ? new Vector3(0.24f, height, 1f) : new Vector3(1f, height, 0.24f));
                if (!bounds.IntersectRay(ray, out float d) || d >= distance) continue;
                distance = d;
                best = edge;
            }
            return best;
        }
    }
}
