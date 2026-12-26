using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    public enum BuildTool { None, Buy, Wall, Sell }

    /// <summary>Aménagement au doigt : on déplace l'aperçu, on tourne, on valide.</summary>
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

        public bool Active { get; private set; }
        public BuildTool Tool { get; private set; }
        public FurnitureDefinition Selected { get; private set; }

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
                    case BuildTool.Wall: return $"Touche le bord d'une case : mur à {World.WallPrice} F, ou démolition.";
                    case BuildTool.Sell: return "Touche un meuble pour le revendre à 70 %.";
                    default: return "Choisis un meuble ou un outil.";
                }
            }
        }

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
            moving = false;
            ClearPreview();
        }

        public void SelectFurniture(FurnitureDefinition definition)
        {
            SelectTool(BuildTool.Buy);
            Selected = definition;
            cell = NearestValidCell(Shapes.ToCell(cameraRig.Target));
            RefreshPreview();
        }

        Cell NearestValidCell(Cell center)
        {
            Cell best = center;
            int bestDistance = int.MaxValue;
            for (int x = 0; x < world.Grid.Width; x++)
                for (int y = 0; y < world.Grid.Height; y++)
                {
                    var candidate = new Cell(x, y);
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

        public void Tick(Gestures gestures, Vector3? point)
        {
            if (!gestures.Held) moving = false;
            if (point == null) return;
            switch (Tool)
            {
                case BuildTool.Buy:
                    if (gestures.Started)
                        moving = (point.Value - PreviewCenter).magnitude < 1.6f;
                    if (gestures.Tapped || (gestures.Dragging && moving))
                    {
                        Cell next = Shapes.ToCell(point.Value);
                        if (world.Grid.Contains(next) && next != cell)
                        {
                            cell = next;
                            RefreshPreview();
                        }
                    }
                    break;

                case BuildTool.Wall:
                    if (gestures.Tapped) ToggleWall(NearestEdge(point.Value));
                    break;

                case BuildTool.Sell:
                    Cell touched = Shapes.ToCell(point.Value);
                    if (gestures.Tapped && world.FurnitureAt(touched) != null)
                        client.Do(ActionKind.SellFurniture, "", Protocol.Encode(touched));
                    break;
            }
        }

        void ToggleWall(WallEdge edge)
        {
            if (world.Grid.Contains(edge)) client.Do(ActionKind.ToggleWall, "", Protocol.Encode(new Cell(edge.X, edge.Y), edge.Vertical ? 1 : 0));
        }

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

        static WallEdge NearestEdge(Vector3 point)
        {
            Cell near = Shapes.ToCell(point);
            float dx = point.x - near.X, dy = point.z - near.Y;
            return Mathf.Abs(dx) > Mathf.Abs(dy)
                ? new WallEdge(dx > 0f ? near.X : near.X - 1, near.Y, true)
                : new WallEdge(near.X, dy > 0f ? near.Y : near.Y - 1, false);
        }

        void ClearPreview()
        {
            if (preview != null) Destroy(preview);
            MeshBuilder.Clear(marker);
            preview = marker = null;
        }
    }
}
