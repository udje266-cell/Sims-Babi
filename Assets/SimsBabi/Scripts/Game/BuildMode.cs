using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    public enum BuildTool { None, Buy, Sell, Draw }

    /// <summary>Aménagement au doigt : on pose les meubles, on dessine les pièces, on touche un mur pour l'ouvrir ou le peindre.</summary>
    public sealed class BuildMode : MonoBehaviour
    {
        static readonly Color Valid = new Color(0.45f, 1f, 0.55f);
        static readonly Color Invalid = new Color(1f, 0.35f, 0.3f);

        OnlineClient client;
        World world;
        Shapes shapes;
        CameraRig cameraRig;
        GameObject preview, marker;
        Cell cell;
        int rotation;
        bool moving;

        // Le trait en cours, et ce qu'il donnerait.
        Cell strokeStart, strokeEnd;
        HomeDraft draft;
        string refusal;

        public bool Active { get; private set; }
        public BuildTool Tool { get; private set; }
        public FurnitureDefinition Selected { get; private set; }
        public EditTool Edit { get; private set; }

        /// <summary>Rang du modèle choisi dans Finish.Of(Edit).</summary>
        public int Style { get; private set; }

        /// <summary>Le niveau de la maison que l'on regarde et que l'on change.</summary>
        public int Level { get; private set; }

        /// <summary>Murs coupés bas partout pendant qu'on dessine au sol, pour voir derrière.</summary>
        public WallView Walls => IsRoofShown ? WallView.Full : Active && Tool == BuildTool.Draw && IsDragTool ? WallView.Low : WallView.Cut;
        public bool IsRoofShown => Active && Tool == BuildTool.Draw && Edit == EditTool.Roof;

        /// <summary>Vrai pendant qu'un doigt déplace l'aperçu : la caméra ne doit pas bouger.</summary>
        public bool IsMovingPreview => moving;

        public string Problem => world.Funds < Selected.Price ? "Pas assez d'argent." : world.WhyCannotPlace(Selected, cell, rotation);

        public string Hint
        {
            get
            {
                if (world.IsStaying) return "Dans une résidence, on ne change rien.";
                switch (Tool)
                {
                    case BuildTool.Buy: return Problem ?? "Glisse le meuble, puis valide.";
                    case BuildTool.Draw: return DrawHint;
                    case BuildTool.Sell: return "Touche un meuble pour le revendre à 70 %.";
                    default: return "Choisis un meuble ou un outil.";
                }
            }
        }

        string DrawHint
        {
            get
            {
                if (draft != null) return draft.Problem ?? $"{Measure}{Francs.Of(draft.Price)}. Lâche pour construire.";
                if (refusal != null) return refusal;
                switch (Edit)
                {
                    case EditTool.Room: return "Glisse le doigt pour dessiner une pièce.";
                    case EditTool.Wall: return "Glisse le doigt pour tirer un mur.";
                    case EditTool.Break: return "Touche un mur, ou glisse le long, pour le casser.";
                    case EditTool.Door: return "Touche un mur pour y mettre une porte.";
                    case EditTool.Window: return "Touche un mur pour y mettre une fenêtre.";
                    case EditTool.Floor: return "Glisse le doigt sur les cases à couvrir.";
                    case EditTool.Paint: return "Touche une pièce, ou le dehors pour la façade.";
                    default: return "Choisis un toit : il se pose aussitôt.";
                }
            }
        }

        /// <summary>La taille du trait, en mètres.</summary>
        string Measure
        {
            get
            {
                int wide = Mathf.Abs(strokeEnd.X - strokeStart.X), tall = Mathf.Abs(strokeEnd.Y - strokeStart.Y);
                return OnCells ? $"{wide + 1} m sur {tall + 1} m : " : $"{Mathf.Max(wide, tall)} m : ";
            }
        }

        bool OnCells => Edit == EditTool.Room || Edit == EditTool.Floor;
        bool IsDragTool => OnCells || Edit == EditTool.Wall || Edit == EditTool.Break;

        public void Initialize(OnlineClient newClient, Shapes newShapes, CameraRig rig)
        {
            client = newClient;
            world = client.World;
            shapes = newShapes;
            cameraRig = rig;
        }

        public void SetActive(bool active)
        {
            Active = active;
            SelectTool(BuildTool.None);
        }

        public void SelectTool(BuildTool tool)
        {
            Tool = tool;
            Selected = null;
            refusal = null;
            CancelStroke();
        }

        public void SelectEdit(EditTool edit, int style)
        {
            SelectTool(BuildTool.Draw);
            Edit = edit;
            Style = style;
        }

        /// <summary>Un toit se choisit sur sa carte, sans rien toucher dans la maison.</summary>
        public void SelectRoof(int style)
        {
            SelectEdit(EditTool.Roof, style);
            Send(new Stroke(EditTool.Roof, style, new Cell(0, 0, Level), new Cell(0, 0, Level)));
        }

        public void SelectLevel(int level)
        {
            Level = level;
            SelectTool(Tool == BuildTool.Buy ? BuildTool.None : Tool);
        }

        void CancelStroke()
        {
            moving = false;
            draft = null;
            ClearPreview();
        }

        public void SelectFurniture(FurnitureDefinition definition)
        {
            SelectTool(BuildTool.Buy);
            Selected = definition;
            cell = NearestValidCell(Shapes.ToCell(cameraRig.Target).At(Level));
            RefreshPreview();
        }

        Cell NearestValidCell(Cell center)
        {
            Cell best = center;
            int bestDistance = int.MaxValue;
            for (int x = 0; x < world.Grid.Width; x++)
                for (int y = 0; y < world.Grid.Height; y++)
                {
                    var candidate = new Cell(x, y, Level);
                    int distance = candidate.DistanceTo(center);
                    if (distance >= bestDistance || !world.Grid.IsIndoor(candidate)) continue;
                    if (world.WhyCannotPlace(Selected, candidate, rotation) != null) continue;
                    best = candidate;
                    bestDistance = distance;
                }
            return best;
        }

        public void Rotate()
        {
            rotation = (rotation + 1) % 4;
            RefreshPreview();
        }

        public void Confirm()
        {
            if (Problem != null) return;
            client.Do(ActionKind.BuyFurniture, Selected.Id, Protocol.Encode(cell, rotation));
            SelectTool(BuildTool.None);
        }

        /// <param name="ray">Du doigt vers la maison.</param>
        /// <param name="point">Le point du sol sous le doigt.</param>
        public void Tick(Gestures gestures, Ray ray, Vector3? point, HouseView house)
        {
            if (Tool == BuildTool.Draw)
            {
                Draw(gestures, ray, point, house);
                return;
            }
            if (!gestures.Held) moving = false;
            if (point == null) return;
            switch (Tool)
            {
                case BuildTool.Buy:
                    if (gestures.Started)
                        moving = (point.Value - PreviewCenter).magnitude < 1.6f;
                    if (gestures.Tapped || (gestures.Dragging && moving))
                    {
                        Cell next = Shapes.ToCell(point.Value).At(Level);
                        if (world.Grid.Contains(next) && next != cell)
                        {
                            cell = next;
                            RefreshPreview();
                        }
                    }
                    break;

                case BuildTool.Sell:
                    Cell touched = Shapes.ToCell(point.Value).At(Level);
                    if (gestures.Tapped && world.FurnitureAt(touched) != null)
                        client.Do(ActionKind.SellFurniture, "", Protocol.Encode(touched));
                    break;
            }
        }

        // ---------------------------------------------------------------- Dessiner

        void Draw(Gestures gestures, Ray ray, Vector3? point, HouseView house)
        {
            // Un deuxième doigt sert à zoomer : le trait est oublié.
            if (gestures.HasTwoFingers) CancelStroke();
            if (gestures.Tapped)
            {
                CancelStroke();
                Tap(ray, point, house);
                return;
            }
            if (!IsDragTool) return;
            if (moving && !gestures.Held)
            {
                Stroke done = CurrentStroke;
                bool isReady = draft != null;
                CancelStroke();
                if (isReady) Send(done);
                return;
            }
            if (point == null) return;
            if (gestures.Started && !gestures.HasTwoFingers)
            {
                strokeStart = strokeEnd = SpotOf(point.Value);
                refusal = null;
                moving = true;
            }
            if (!moving || !gestures.Dragging) return;
            Cell end = SpotOf(point.Value);
            if (draft != null && end == strokeEnd) return;
            strokeEnd = end;
            draft = world.Prepare(CurrentStroke);
            RefreshDraft();
        }

        Stroke CurrentStroke => new Stroke(Edit, Style, strokeStart, strokeEnd);

        /// <summary>La case, ou le coin de case le plus proche, sans sortir du terrain.</summary>
        Cell SpotOf(Vector3 point)
        {
            HouseGrid grid = world.Grid;
            return OnCells
                ? new Cell(Mathf.Clamp(Mathf.RoundToInt(point.x), 0, grid.Width - 1), Mathf.Clamp(Mathf.RoundToInt(point.z), 0, grid.Height - 1), Level)
                : new Cell(Mathf.Clamp(Mathf.RoundToInt(point.x + 0.5f), 0, grid.Width), Mathf.Clamp(Mathf.RoundToInt(point.z + 0.5f), 0, grid.Height), Level);
        }

        void Tap(Ray ray, Vector3? point, HouseView house)
        {
            WallEdge? touched = house.PickWall(ray, out float wallDistance);
            // Le sol devant un mur se touche avant lui.
            if (touched != null && point != null && (point.Value - ray.origin).magnitude < wallDistance) touched = null;
            switch (Edit)
            {
                case EditTool.Paint:
                    if (touched != null) Send(Stroke.At(Edit, Style, FacingSide(touched.Value, ray)));
                    else if (point != null) Send(Stroke.At(Edit, Style, Shapes.ToCell(point.Value).At(Level)));
                    break;
                case EditTool.Floor:
                    if (point != null) Send(Stroke.At(Edit, Style, Shapes.ToCell(point.Value).At(Level)));
                    break;
                case EditTool.Wall:
                    if (point != null) Send(Stroke.On(Edit, Style, NearestEdge(point.Value)));
                    break;
                case EditTool.Break:
                case EditTool.Door:
                case EditTool.Window:
                    if (touched != null) Send(Stroke.On(Edit, Style, touched.Value));
                    else if (point != null) Send(Stroke.On(Edit, Style, NearestEdge(point.Value)));
                    break;
            }
        }

        /// <summary>Le côté du mur que l'on voit.</summary>
        static Cell FacingSide(WallEdge edge, Ray ray) => (edge.Vertical ? ray.direction.x : ray.direction.z) > 0f ? edge.SideA : edge.SideB;

        void Send(Stroke stroke)
        {
            refusal = world.Prepare(stroke).Problem;
            if (refusal == null) client.Do(ActionKind.EditHome, stroke.ToString());
        }

        /// <summary>Montre les cases et les murs qui changeraient, en vert, ou en rouge si c'est refusé.</summary>
        void RefreshDraft()
        {
            ClearPreview();
            marker = new GameObject("Trait");
            marker.transform.SetParent(transform, false);
            var builder = new MeshBuilder();
            Material tint = shapes.GetMaterial(draft.Problem == null && Edit != EditTool.Break ? Valid : Invalid);
            if (OnCells)
            {
                float minX = Mathf.Min(strokeStart.X, strokeEnd.X) - 0.5f, maxX = Mathf.Max(strokeStart.X, strokeEnd.X) + 0.5f;
                float minY = Mathf.Min(strokeStart.Y, strokeEnd.Y) - 0.5f, maxY = Mathf.Max(strokeStart.Y, strokeEnd.Y) + 0.5f;
                builder.Floor(tint, minX, minY, maxX, maxY, 0.03f);
            }
            foreach (WallEdge edge in draft.Grid.Walls)
                if (!world.Grid.HasWall(edge)) AddGhost(builder, tint, edge, 1.1f, 0.12f);
            foreach (WallEdge edge in world.Grid.Walls)
                if (!draft.Grid.HasWall(edge)) AddGhost(builder, tint, edge, HouseShell.FullHeight + 0.04f, 0.18f);
            builder.Build(marker.transform);
        }

        static void AddGhost(MeshBuilder builder, Material tint, WallEdge edge, float height, float depth) =>
            builder.Box(tint, new Vector3(edge.X + (edge.Vertical ? 0.5f : 0f), height / 2f, edge.Y + (edge.Vertical ? 0f : 0.5f)),
                edge.Vertical ? new Vector3(depth, height, 1f + depth) : new Vector3(1f + depth, height, depth));

        // ---------------------------------------------------------------- Meubles

        Vector3 PreviewCenter => Shapes.CenterOf(new Furniture(Selected, cell, rotation));

        void RefreshPreview()
        {
            ClearPreview();
            preview = shapes.AddModel(transform, Selected.Id, PreviewCenter + Vector3.up * 0.05f, rotation * 90f);
            var item = new Furniture(Selected, cell, rotation);
            marker = new GameObject("Emplacement");
            marker.transform.SetParent(transform, false);
            var builder = new MeshBuilder();
            builder.Box(shapes.GetMaterial(Problem == null ? Valid : Invalid), PreviewCenter + Vector3.up * 0.02f, new Vector3(item.SizeX, 0.03f, item.SizeY));
            builder.Build(marker.transform);
        }

        WallEdge NearestEdge(Vector3 point)
        {
            Cell near = Shapes.ToCell(point);
            float dx = point.x - near.X, dy = point.z - near.Y;
            return Mathf.Abs(dx) > Mathf.Abs(dy)
                ? new WallEdge(dx > 0f ? near.X : near.X - 1, near.Y, true, Level)
                : new WallEdge(near.X, dy > 0f ? near.Y : near.Y - 1, false, Level);
        }

        void ClearPreview()
        {
            if (preview != null) Destroy(preview);
            MeshBuilder.Clear(marker);
            preview = marker = null;
        }
    }
}
