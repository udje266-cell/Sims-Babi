using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Modèles, textures et matériaux partagés par tout l'affichage.</summary>
    public sealed class Shapes
    {
        // En mètres. La seconde valeur est la tangente du demi-angle de la caméra (42°).
        const float DetailDistance = 24f, CabinDistance = 9f, HalfFieldOfView = 0.384f;

        readonly Material baseMaterial;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();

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
            Color? paint = Fleet.Resolve(ref model, position);
            GameObject source = Resources.Load<GameObject>("Modeles/" + model);
            GameObject instance;
            if (source != null)
            {
                Material skin = SkinOf(model);
                GameObject distant = Resources.Load<GameObject>("Modeles/" + model + "_loin");
                instance = distant == null ? Object.Instantiate(source, parent, false) : AddWithDistantVersion(source, Resources.Load<GameObject>("Modeles/" + model + "_moyen"), distant, parent);
                if (skin != null)
                    foreach (Renderer part in instance.GetComponentsInChildren<Renderer>()) part.sharedMaterial = skin;
                if (paint.HasValue) Paint(instance, paint.Value);
            }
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

        /// <summary>Affiche le modèle détaillé de près et sa version allégée au-delà de DetailDistance.
        /// Avec une version moyenne (véhicules à habitacle), le détail complet s'arrête à CabinDistance.</summary>
        static GameObject AddWithDistantVersion(GameObject detailed, GameObject medium, GameObject distant, Transform parent)
        {
            var root = new GameObject(detailed.name);
            root.transform.SetParent(parent, false);
            GameObject near = Object.Instantiate(detailed, root.transform, false), far = Object.Instantiate(distant, root.transform, false);
            var group = root.AddComponent<LODGroup>();
            var last = new LOD(0f, far.GetComponentsInChildren<Renderer>());
            if (medium == null) SetLevels(group, DetailDistance, new LOD(0.5f, near.GetComponentsInChildren<Renderer>()), last);
            else
            {
                GameObject middle = Object.Instantiate(medium, root.transform, false);
                SetLevels(group, CabinDistance, new LOD(0.6f, near.GetComponentsInChildren<Renderer>()), new LOD(0.3f, middle.GetComponentsInChildren<Renderer>()), last);
            }
            return root;
        }

        /// <summary>N'affiche plus un personnage trop loin pour être reconnu.</summary>
        public static void HideBeyond(GameObject item, float distance) =>
            SetLevels(item.AddComponent<LODGroup>(), distance, new LOD(0.5f, item.GetComponentsInChildren<Renderer>()));

        /// <summary>Unity raisonne en part de la hauteur d'écran : on la déduit de la taille du modèle et de la distance voulue.</summary>
        static void SetLevels(LODGroup group, float distance, params LOD[] levels)
        {
            group.SetLODs(levels);
            group.RecalculateBounds();
            levels[0].screenRelativeTransitionHeight = Mathf.Clamp(group.size / (2f * distance * HalfFieldOfView), 0.02f, 0.95f);
            if (levels.Length > 2) levels[1].screenRelativeTransitionHeight = levels[0].screenRelativeTransitionHeight * distance / DetailDistance;
            group.SetLODs(levels);
        }

        /// <summary>Texture des modèles faits dans Blender, compressée par Unity à part du .glb. Null pour les autres modèles.</summary>
        /// <summary>Repeint la carrosserie. Un seul matériau par couleur, partagé entre tous les véhicules.</summary>
        public void Paint(GameObject vehicle, Color color)
        {
            foreach (Renderer part in vehicle.GetComponentsInChildren<Renderer>(true))
            {
                Material[] coats = part.sharedMaterials;
                for (int i = 0; i < coats.Length; i++)
                {
                    if (!coats[i].name.StartsWith("Peinture")) continue;
                    string key = "peinture" + color;
                    if (!materials.TryGetValue(key, out Material coat))
                    {
                        coat = new Material(coats[i]);
                        if (coat.HasProperty("baseColorFactor")) coat.SetColor("baseColorFactor", color);
                        else coat.color = color;
                        materials.Add(key, coat);
                    }
                    coats[i] = coat;
                }
                part.sharedMaterials = coats;
            }
        }

        Material SkinOf(string model)
        {
            if (!skins.TryGetValue(model, out Material skin))
            {
                var texture = Resources.Load<Texture2D>("Textures/Modeles/" + model);
                if (texture != null) skin = new Material(baseMaterial) { color = Color.white, mainTexture = texture };
                skins.Add(model, skin);
            }
            return skin;
        }

        public static Cell ToCell(Vector3 point) => new Cell(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.z));

        public static Quaternion ToRotation(int quarterTurns) => Quaternion.Euler(0f, quarterTurns * 90f, 0f);

        public static Vector3 CenterOf(Furniture item) => new Vector3(
            item.Origin.X + (item.SizeX - 1) * 0.5f, 0f,
            item.Origin.Y + (item.SizeY - 1) * 0.5f);
    }
}
