using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Modèles, textures et matériaux partagés par tout l'affichage.</summary>
    public sealed class Shapes
    {
        readonly Material baseMaterial;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        public Shapes(Material baseMaterial)
        {
            this.baseMaterial = baseMaterial;
        }

        /// <param name="texture">Nom dans Resources/Textures, ou null pour une couleur unie.</param>
        public Material GetMaterial(Color color, string texture = null)
        {
            string key = $"{texture}{color}";
            if (!materials.TryGetValue(key, out Material material))
            {
                material = new Material(baseMaterial) { color = color };
                if (texture != null) material.mainTexture = Resources.Load<Texture2D>("Textures/" + texture);
                materials.Add(key, material);
            }
            return material;
        }

        /// <summary>Instancie un modèle de Resources/Modeles, ou un cube s'il n'est pas importé.</summary>
        public GameObject AddModel(Transform parent, string model, Vector3 position, float yaw = 0f)
        {
            GameObject source = Resources.Load<GameObject>("Modeles/" + model);
            GameObject instance;
            if (source != null) instance = Object.Instantiate(source, parent, false);
            else
            {
                instance = GameObject.CreatePrimitive(PrimitiveType.Cube);
                instance.transform.SetParent(parent, false);
                instance.GetComponent<Renderer>().sharedMaterial = GetMaterial(Color.gray);
                position.y += 0.5f;
            }
            instance.name = model;
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return instance;
        }

        public static Vector3 ToWorld(Cell cell) => new Vector3(cell.X, 0f, cell.Y);

        public static Cell ToCell(Vector3 point) => new Cell(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.z));

        public static Quaternion ToRotation(int quarterTurns) => Quaternion.Euler(0f, quarterTurns * 90f, 0f);

        public static Vector3 CenterOf(Furniture item) => new Vector3(
            item.Origin.X + (item.SizeX - 1) * 0.5f, 0f,
            item.Origin.Y + (item.SizeY - 1) * 0.5f);
    }
}
