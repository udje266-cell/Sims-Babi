using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Modèles, textures et matériaux partagés par tout l'affichage.</summary>
    public sealed class Shapes
    {
        // En mètres. La seconde valeur est la tangente du demi-angle de la caméra (42°).
        const float DetailDistance = 24f, HalfFieldOfView = 0.384f;

        readonly Material baseMaterial;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();
        readonly Dictionary<string, Material> dyes = new Dictionary<string, Material>();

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
            if (source != null)
            {
                Material skin = SkinOf(model);
                GameObject distant = skin == null ? null : Resources.Load<GameObject>("Modeles/" + model + "_loin");
                instance = distant == null ? Object.Instantiate(source, parent, false) : AddWithDistantVersion(source, distant, parent);
                if (skin != null)
                    foreach (Renderer part in instance.GetComponentsInChildren<Renderer>()) part.sharedMaterial = skin;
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

        /// <summary>Un meuble dans la couleur choisie.</summary>
        /// <param name="look">Modèle à montrer, qui peut changer avec l'état du meuble.</param>
        public GameObject AddFurniture(Transform parent, Furniture item, string look, Vector3 position)
        {
            GameObject instance = AddModel(parent, look, position, item.Rotation * 90f);
            if (item.Shade == 0) return instance;
            Shade shade = item.Definition.Shades[item.Shade];
            foreach (Renderer part in instance.GetComponentsInChildren<Renderer>())
            {
                Material[] coats = part.sharedMaterials;
                for (int i = 0; i < coats.Length; i++)
                    if (coats[i] != null && coats[i].name == item.Definition.Dye) coats[i] = Dyed(coats[i], shade);
                part.sharedMaterials = coats;
            }
            return instance;
        }

        /// <summary>La même matière dans une autre couleur, partagée par tous les meubles qui la portent.</summary>
        Material Dyed(Material source, Shade shade)
        {
            string key = $"{source.name} {shade.Id}";
            if (dyes.TryGetValue(key, out Material dyed)) return dyed;
            dyed = new Material(source);
            if (dyed.HasProperty("baseColorFactor")) dyed.SetColor("baseColorFactor", Ui.ColorOf(shade));
            else dyed.color = Ui.ColorOf(shade);
            dyes.Add(key, dyed);
            return dyed;
        }

        /// <summary>Affiche le modèle détaillé de près et sa version allégée au-delà de DetailDistance.</summary>
        static GameObject AddWithDistantVersion(GameObject detailed, GameObject distant, Transform parent)
        {
            var root = new GameObject(detailed.name);
            root.transform.SetParent(parent, false);
            GameObject near = Object.Instantiate(detailed, root.transform, false), far = Object.Instantiate(distant, root.transform, false);
            var group = root.AddComponent<LODGroup>();
            SetLevels(group, DetailDistance, new LOD(0.5f, near.GetComponentsInChildren<Renderer>()), new LOD(0f, far.GetComponentsInChildren<Renderer>()));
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
            group.SetLODs(levels);
        }

        /// <summary>Texture des modèles faits dans Blender, compressée par Unity à part du .glb. Null pour les autres modèles.</summary>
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

        /// <summary>D'un sol au suivant, dalle comprise.</summary>
        public const float StoreyHeight = 2.7f;

        public static Cell ToCell(Vector3 point) => new Cell(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.z));

        public static Quaternion ToRotation(int quarterTurns) => Quaternion.Euler(0f, quarterTurns * 90f, 0f);

        public static Vector3 CenterOf(Furniture item) => new Vector3(
            item.Origin.X + (item.SizeX - 1) * 0.5f, 0f,
            item.Origin.Y + (item.SizeY - 1) * 0.5f);
    }
}
