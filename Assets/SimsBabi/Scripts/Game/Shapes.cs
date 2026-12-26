using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Fabrique les formes simples qui tiennent lieu de modèles 3D pour l'instant.</summary>
    public sealed class Shapes
    {
        readonly Material baseMaterial;
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        public Shapes(Material baseMaterial)
        {
            this.baseMaterial = baseMaterial;
        }

        public Material GetMaterial(Color color)
        {
            if (!materials.TryGetValue(color, out Material material))
            {
                material = new Material(baseMaterial) { color = color };
                materials.Add(color, material);
            }
            return material;
        }

        public GameObject Add(Transform parent, PrimitiveType type, Vector3 position, Vector3 size,
            Color color, bool clickable = false)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            if (!clickable)
            {
                Collider collider = shape.GetComponent<Collider>();
                collider.enabled = false;
                Object.Destroy(collider);
            }
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = size;
            shape.GetComponent<Renderer>().sharedMaterial = GetMaterial(color);
            return shape;
        }

        public static Vector3 ToWorld(Cell cell) => new Vector3(cell.X, 0f, cell.Y);

        public static Cell ToCell(Vector3 point) =>
            new Cell(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.z));

        public static Quaternion ToRotation(int quarterTurns) => Quaternion.Euler(0f, quarterTurns * 90f, 0f);

        public static Vector3 CenterOf(Furniture item) => new Vector3(
            item.Origin.X + (item.SizeX - 1) * 0.5f, 0f,
            item.Origin.Y + (item.SizeY - 1) * 0.5f);

        /// <summary>
        /// Construit l'apparence d'un meuble, avant tourné vers -Z.
        /// Pour utiliser un vrai modèle 3D, instancier ici un prefab selon definition.Id.
        /// </summary>
        public void BuildFurniture(Transform parent, FurnitureDefinition definition, bool clickable)
        {
            void Box(float x, float y, float z, float w, float h, float d, Color color) =>
                Add(parent, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(w, h, d), color, clickable);

            Color wood = new Color(0.55f, 0.36f, 0.2f);
            Color white = new Color(0.93f, 0.93f, 0.95f);
            Color dark = new Color(0.15f, 0.16f, 0.2f);

            switch (definition.Id)
            {
                case "bed":
                    Box(0f, 0.2f, 0f, 0.9f, 0.4f, 1.9f, wood);
                    Box(0f, 0.45f, -0.15f, 0.84f, 0.12f, 1.55f, new Color(0.9f, 0.5f, 0.2f));
                    Box(0f, 0.48f, 0.7f, 0.7f, 0.14f, 0.35f, white);
                    Box(0f, 0.5f, 0.93f, 0.9f, 1f, 0.08f, wood);
                    break;
                case "fridge":
                    Box(0f, 0.9f, 0.05f, 0.8f, 1.8f, 0.75f, white);
                    Box(0.28f, 1f, -0.35f, 0.05f, 0.6f, 0.05f, dark);
                    break;
                case "toilet":
                    Box(0f, 0.2f, -0.05f, 0.45f, 0.4f, 0.55f, white);
                    Box(0f, 0.5f, 0.32f, 0.5f, 0.6f, 0.2f, white);
                    break;
                case "shower":
                    Box(0f, 0.06f, 0f, 0.9f, 0.12f, 0.9f, white);
                    Box(0f, 1f, 0.42f, 0.9f, 1.9f, 0.05f, new Color(0.55f, 0.78f, 0.88f));
                    Box(0f, 1.8f, 0.25f, 0.2f, 0.05f, 0.3f, dark);
                    break;
                case "sofa":
                    Color fabric = new Color(0.16f, 0.5f, 0.45f);
                    Box(0f, 0.22f, 0f, 1.8f, 0.44f, 0.8f, fabric);
                    Box(0f, 0.6f, 0.36f, 1.8f, 0.6f, 0.2f, fabric);
                    Box(-0.85f, 0.4f, 0f, 0.15f, 0.5f, 0.8f, fabric);
                    Box(0.85f, 0.4f, 0f, 0.15f, 0.5f, 0.8f, fabric);
                    break;
                case "phone":
                    Box(0f, 0.4f, 0.1f, 0.5f, 0.8f, 0.5f, wood);
                    Box(0f, 0.86f, 0.1f, 0.3f, 0.12f, 0.2f, new Color(0.8f, 0.15f, 0.15f));
                    break;
                case "desk":
                    Box(0f, 0.75f, 0.05f, 1.8f, 0.08f, 0.8f, wood);
                    Box(-0.82f, 0.36f, 0.05f, 0.08f, 0.72f, 0.7f, wood);
                    Box(0.82f, 0.36f, 0.05f, 0.08f, 0.72f, 0.7f, wood);
                    Box(0f, 1.1f, 0.2f, 0.7f, 0.45f, 0.05f, dark);
                    break;
                default:
                    Box(0f, 0.4f, 0f, definition.Width * 0.9f, 0.8f, definition.Depth * 0.9f, Color.magenta);
                    break;
            }
        }
    }
}
