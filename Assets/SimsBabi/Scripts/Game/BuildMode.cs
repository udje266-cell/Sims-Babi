using SimsBabi.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SimsBabi.Game
{
    public enum BuildTool { None, Buy, Wall, Sell }

    /// <summary>Mode construction : achat, murs et revente, avec aperçu sous la souris.</summary>
    public sealed class BuildMode : MonoBehaviour
    {
        static readonly Color Valid = new Color(0.3f, 0.85f, 0.4f);
        static readonly Color Invalid = new Color(0.9f, 0.25f, 0.2f);

        World world;
        Shapes shapes;
        GameObject preview;
        FurnitureDefinition selected;
        int rotation;

        public bool Active { get; private set; }
        public BuildTool Tool { get; private set; }

        public string Hint
        {
            get
            {
                switch (Tool)
                {
                    case BuildTool.Buy: return $"{selected.Name} : clic pour poser, R pour tourner";
                    case BuildTool.Wall: return $"Mur ({World.WallPrice} F) : clic sur un bord de case pour construire ou démolir";
                    case BuildTool.Sell: return "Vendre : clic sur un meuble";
                    default: return "Choisis un meuble ou un outil";
                }
            }
        }

        public void Initialize(World newWorld, Shapes newShapes)
        {
            world = newWorld;
            shapes = newShapes;
        }

        public void SetActive(bool active)
        {
            Active = active;
            SelectTool(BuildTool.None);
        }

        public void SelectTool(BuildTool tool)
        {
            Tool = tool;
            selected = null;
            ClearPreview();
        }

        public void SelectFurniture(FurnitureDefinition definition)
        {
            SelectTool(BuildTool.Buy);
            selected = definition;
            preview = new GameObject("Aperçu");
            shapes.BuildFurniture(preview.transform, definition, false);
        }

        /// <param name="point">Point du sol visé, ou null si la souris est ailleurs.</param>
        public void Tick(Vector3? point, bool clicked)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) rotation = (rotation + 1) % 4;

            if (point == null)
            {
                if (preview != null) preview.SetActive(false);
                return;
            }

            switch (Tool)
            {
                case BuildTool.Buy: TickBuy(point.Value, clicked); break;
                case BuildTool.Wall: TickWall(point.Value, clicked); break;
                case BuildTool.Sell:
                    if (clicked)
                    {
                        Furniture item = world.FurnitureAt(Shapes.ToCell(point.Value));
                        if (item != null) world.Sell(item);
                    }
                    break;
            }
        }

        void TickBuy(Vector3 point, bool clicked)
        {
            Cell cell = Shapes.ToCell(point);
            var candidate = new Furniture(selected, cell, rotation);
            bool valid = world.Money >= selected.Price && world.WhyCannotPlace(selected, cell, rotation) == null;

            preview.SetActive(true);
            preview.transform.SetPositionAndRotation(
                Shapes.CenterOf(candidate) + Vector3.up * 0.02f, Shapes.ToRotation(rotation));
            Tint(valid ? Valid : Invalid);

            if (clicked) world.TryBuy(selected, cell, rotation);
        }

        void TickWall(Vector3 point, bool clicked)
        {
            WallEdge edge = NearestEdge(point);
            ClearPreview();
            if (!world.Grid.Contains(edge)) return;

            if (clicked) world.TryToggleWall(edge);
            preview = new GameObject("Aperçu");
            HouseView.AddWall(preview.transform, shapes, edge, world.Grid.HasWall(edge) ? Invalid : Valid);
            // Un peu plus grand que le mur existant, pour rester visible par-dessus.
            preview.transform.localPosition = Vector3.up * 0.03f;
        }

        static WallEdge NearestEdge(Vector3 point)
        {
            Cell cell = Shapes.ToCell(point);
            float dx = point.x - cell.X, dy = point.z - cell.Y;
            return Mathf.Abs(dx) > Mathf.Abs(dy)
                ? new WallEdge(dx > 0f ? cell.X : cell.X - 1, cell.Y, true)
                : new WallEdge(cell.X, dy > 0f ? cell.Y : cell.Y - 1, false);
        }

        void Tint(Color color)
        {
            Material material = shapes.GetMaterial(color);
            foreach (Renderer part in preview.GetComponentsInChildren<Renderer>()) part.sharedMaterial = material;
        }

        void ClearPreview()
        {
            if (preview != null) Destroy(preview);
            preview = null;
        }
    }
}
