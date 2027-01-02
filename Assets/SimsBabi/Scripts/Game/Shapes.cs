using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>Modèles, textures et matériaux partagés par tout l'affichage.</summary>
    public sealed class Shapes
    {
        // En mètres. La seconde valeur est la tangente du demi-angle de la caméra (42°).
        const float DetailDistance = 24f, CabinDistance = 9f, BodyDistance = 15f, HalfFieldOfView = 0.384f;

        readonly Material baseMaterial;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<string, Material> skins = new Dictionary<string, Material>();
        readonly Dictionary<string, Material> dyes = new Dictionary<string, Material>();

        /// <summary>Façades et sols du style « Stylized Premium » : vitres qui reflètent le ciel, métal, grain ; sols de granit et de bitume. Ne vaut que pour ce qui est créé ensuite.</summary>
        public bool IsPremium { get; set; }

        /// <summary>Le mobilier de pierre et de bronze, dans les beaux quartiers seulement : un maquis garde ses chaises en plastique, et la rue ses bancs de bois.</summary>
        public bool IsChic { get; set; }

        /// <summary>Véhicules allégés : une silhouette d'un seul tenant au loin, et pour leur ombre. Reste vrai tant qu'on est dans une rue de ce style, pour la circulation qui arrive ensuite.</summary>
        public bool IsLight { get; set; }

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

        PaintChart chart;

        /// <summary>Les couleurs des bâtiments d'entreprise, toutes dans une image.</summary>
        public PaintChart Chart => chart ??= new PaintChart(baseMaterial);

        Texture2D allLit, allGlass, paletteMatter;

        /// <summary>Une planche d'enseignes qui s'allume la nuit, dans le style « Stylized Premium » ; une matière simple ailleurs.</summary>
        public Material GetSign(string board)
        {
            if (!IsPremium) return GetMaterial(Color.white, board);
            string key = "enseigne " + board;
            if (!materials.TryGetValue(key, out Material material))
            {
                if (allLit == null)
                {
                    allLit = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
                    allLit.SetPixel(0, 0, Color.blue);
                    allLit.Apply(false, true);
                }
                material = new Material(Resources.Load<Material>("Materiaux/Facade")) { color = Color.white, mainTexture = Resources.Load<Texture2D>("Textures/" + board) };
                material.SetTexture("_Matter", allLit);
                materials.Add(key, material);
            }
            return material;
        }

        /// <summary>Une vitre de maison vue de la rue : elle reflète le ciel le jour, et s'allume la nuit comme celles des immeubles (Shaders/Facade.shader).</summary>
        public Material GetPane(Color color)
        {
            string key = $"vitre{color}";
            if (!materials.TryGetValue(key, out Material material))
            {
                if (allGlass == null)
                {
                    allGlass = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
                    allGlass.SetPixel(0, 0, Color.red);
                    allGlass.Apply(false, true);
                }
                material = new Material(Resources.Load<Material>("Materiaux/Facade")) { color = color, mainTexture = Texture2D.whiteTexture };
                material.SetTexture("_Matter", allGlass);
                materials.Add(key, material);
            }
            return material;
        }

        /// <summary>La palette du décor dessiné. Dans le style « Stylized Premium », ses vitres reflètent le ciel et s'allument aussi : ce sont les tours du fond.</summary>
        public Material GetPalette(int columns)
        {
            if (!IsPremium) return GetMaterial(Color.white, "palette");
            const string key = "palette riche";
            if (!materials.TryGetValue(key, out Material material))
            {
                paletteMatter = new Texture2D(columns, columns, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point };
                var matter = new Color[columns * columns];
                foreach (Game.Paint paint in new[] { Game.Paint.Glass, Game.Paint.LightGlass, Game.Paint.DarkGrey, Game.Paint.Tin, Game.Paint.Copper, Game.Paint.Bronze })
                    matter[(columns - 1 - (int)paint / columns) * columns + (int)paint % columns] = paint == Game.Paint.Glass || paint == Game.Paint.LightGlass ? Color.red : new Color(0f, 0.4f, 0f);
                paletteMatter.SetPixels(matter);
                paletteMatter.Apply(false, true);
                material = new Material(Resources.Load<Material>("Materiaux/Facade")) { color = Color.white, mainTexture = Resources.Load<Texture2D>("Textures/palette") };
                material.SetTexture("_Matter", paletteMatter);
                materials.Add(key, material);
            }
            return material;
        }

        /// <summary>Un sol du style « Stylized Premium » : une image et un relief de Resources/Textures/Sols. Sans image, une couleur unie en relief.</summary>
        public Material GetGround(Color color, string texture, string relief)
        {
            string key = $"sol {texture} {relief}{color}";
            if (!materials.TryGetValue(key, out Material material))
            {
                material = new Material(Resources.Load<Material>("Materiaux/Sol")) { color = color };
                if (texture != null) material.mainTexture = Resources.Load<Texture2D>("Textures/Sols/" + texture);
                material.SetTexture("_Relief", Resources.Load<Texture2D>($"Textures/Sols/{relief}_relief"));
                materials.Add(key, material);
            }
            return material;
        }

        /// <summary>La lagune, la mer ou une piscine : une eau qui bouge et reflète le ciel du moment.</summary>
        /// <param name="swell">Hauteur des rides : 1 pour la lagune.</param>
        public Material GetWater(Color color, float swell)
        {
            string key = $"eau vive {swell}{color}";
            if (!materials.TryGetValue(key, out Material material))
            {
                material = new Material(Resources.Load<Material>("Materiaux/Eau")) { color = color };
                material.SetFloat("_Swell", swell);
                materials.Add(key, material);
            }
            return material;
        }

        /// <summary>Pose un modèle, ou un cube s'il n'existe pas. Dans le navigateur, il peut arriver un peu plus tard.</summary>
        /// <param name="placed">Appelé une fois le modèle là, tout de suite ou après son téléchargement.</param>
        public GameObject AddModel(Transform parent, string model, Vector3 position, float yaw = 0f, System.Action<GameObject> placed = null)
        {
            Color? paint = Fleet.Resolve(ref model, position);
            bool isReady = ModelStore.IsReady(model);
            GameObject item = isReady ? Create(model, parent, paint) : new GameObject(model);
            if (!isReady) item.transform.SetParent(parent, false);
            item.transform.localPosition += position;
            item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * item.transform.localRotation;
            if (isReady) placed?.Invoke(item);
            else ModelStore.Want(model, () =>
            {
                // L'objet a pu être retiré entre-temps.
                if (item == null) return;
                Create(model, item.transform, paint);
                placed?.Invoke(item);
            });
            return item;
        }

        GameObject Create(string model, Transform parent, Color? paint)
        {
            GameObject source = ModelStore.Model(model), instance;
            if (source != null)
            {
                Material skin = SkinOf(model);
                GameObject distant = ModelStore.Model(model + "_loin"), outline = IsLight ? ModelStore.Model(model + "_silhouette") : null;
                instance = outline != null ? AddWithOutline(source, ModelStore.Model(model + "_moyen"), distant, outline, parent)
                    : distant == null ? Object.Instantiate(source, parent, false)
                    : AddWithDistantVersion(source, ModelStore.Model(model + "_moyen"), distant, parent);
                if (skin != null)
                    foreach (Renderer part in instance.GetComponentsInChildren<Renderer>()) part.sharedMaterial = skin;
                if (paint.HasValue) Paint(instance, paint.Value);
            }
            else
            {
                // Mieux vaut un objet absent qu'un gros cube gris au milieu de la pièce.
                Debug.LogWarning("Modèle introuvable : " + model);
                instance = new GameObject(model);
                instance.transform.SetParent(parent, false);
            }
            instance.name = model;
            instance.transform.localPosition = Vector3.zero;
            // Les meubles de départ sont retournés à leur racine : sans cela, ils tournent le dos à la pièce.
            instance.transform.localRotation = source != null ? source.transform.localRotation : Quaternion.identity;
            return instance;
        }

        /// <summary>Un meuble dans la couleur choisie.</summary>
        /// <param name="look">Modèle à montrer, qui peut changer avec l'état du meuble.</param>
        public GameObject AddFurniture(Transform parent, Furniture item, string look, Vector3 position)
        {
            if (item.Shade == 0) return AddModel(parent, look, position, item.Rotation * 90f);
            Shade shade = item.Definition.Shades[item.Shade];
            // Dans le navigateur, le modèle arrive plus tard : on le teint quand il est là.
            return AddModel(parent, look, position, item.Rotation * 90f, model => Dye(model, item.Definition.Dye, shade));
        }

        void Dye(GameObject model, string dye, Shade shade)
        {
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                Material[] coats = part.sharedMaterials;
                for (int i = 0; i < coats.Length; i++)
                    if (coats[i] != null && coats[i].name == dye) coats[i] = Dyed(coats[i], shade);
                part.sharedMaterials = coats;
            }
        }

        /// <summary>Teint une matière d'un modèle, d'après son nom.</summary>
        public void Tint(GameObject model, string coat, Color color)
        {
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] coats = part.sharedMaterials;
                for (int i = 0; i < coats.Length; i++)
                {
                    if (coats[i] == null || coats[i].name != coat) continue;
                    string key = $"{coat} {color}";
                    if (!dyes.TryGetValue(key, out Material dyed))
                    {
                        dyed = new Material(coats[i]);
                        if (dyed.HasProperty("baseColorFactor")) dyed.SetColor("baseColorFactor", color);
                        else dyed.color = color;
                        dyes.Add(key, dyed);
                    }
                    coats[i] = dyed;
                }
                part.sharedMaterials = coats;
            }
        }

        readonly System.Collections.Generic.Dictionary<(Material, Color), Material> tints = new System.Collections.Generic.Dictionary<(Material, Color), Material>();

        /// <summary>Teint tout un bâtiment, quelle que soit sa matière.</summary>
        public void TintAll(GameObject model, Color color)
        {
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
            {
                Material source = part.sharedMaterial;
                if (source == null) continue;
                if (!tints.TryGetValue((source, color), out Material dyed))
                {
                    dyed = new Material(source);
                    if (dyed.HasProperty("baseColorFactor")) dyed.SetColor("baseColorFactor", color);
                    else dyed.color = color;
                    tints.Add((source, color), dyed);
                }
                part.sharedMaterial = dyed;
            }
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

        /// <summary>
        /// Un véhicule allégé : habitacle, caisse, caisse simple, puis silhouette. À toutes les distances, c'est la silhouette qui fait l'ombre :
        /// un appel de dessin au lieu de neuf.
        /// </summary>
        GameObject AddWithOutline(GameObject detailed, GameObject medium, GameObject distant, GameObject outline, Transform parent)
        {
            var root = new GameObject(detailed.name);
            root.transform.SetParent(parent, false);
            GameObject shadow = Object.Instantiate(outline, root.transform, false), far = Object.Instantiate(outline, root.transform, false);
            Renderer shade = shadow.GetComponentInChildren<Renderer>(), last = far.GetComponentInChildren<Renderer>();
            shade.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            shade.sharedMaterial = last.sharedMaterial = OutlineOf(detailed);
            // Les véhicules sans habitacle passent du détail à leur caisse simple, puis à la silhouette.
            GameObject[] bodies = medium != null ? new[] { detailed, medium, distant } : distant != null ? new[] { detailed, distant } : new[] { detailed };
            float[] limits = medium != null ? new[] { CabinDistance, BodyDistance, DetailDistance } : new[] { BodyDistance, DetailDistance };
            var levels = new LOD[bodies.Length + 1];
            for (int i = 0; i < bodies.Length; i++)
            {
                var parts = new List<Renderer>(Object.Instantiate(bodies[i], root.transform, false).GetComponentsInChildren<Renderer>());
                foreach (Renderer part in parts) part.shadowCastingMode = ShadowCastingMode.Off;
                parts.Add(shade);
                levels[i] = new LOD(0.9f - i * 0.2f, parts.ToArray());
            }
            levels[bodies.Length] = new LOD(0f, new[] { last });
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(levels);
            group.RecalculateBounds();
            for (int i = 0; i < bodies.Length; i++) levels[i].screenRelativeTransitionHeight = Mathf.Clamp(group.size / (2f * limits[i] * HalfFieldOfView), 0.02f, 0.95f - i * 0.05f);
            group.SetLODs(levels);
            return root;
        }

        /// <summary>La matière d'une silhouette, dans la peinture d'origine du véhicule.</summary>
        Material OutlineOf(GameObject vehicle)
        {
            Color color = Color.white;
            foreach (Renderer part in vehicle.GetComponentsInChildren<Renderer>())
                foreach (Material coat in part.sharedMaterials)
                    if (coat != null && coat.name.StartsWith("Peinture")) color = coat.HasProperty("baseColorFactor") ? coat.GetColor("baseColorFactor") : coat.color;
            return OutlineIn(color);
        }

        Material OutlineIn(Color color)
        {
            string key = "silhouette " + color;
            if (!materials.TryGetValue(key, out Material material))
                materials.Add(key, material = new Material(Resources.Load<Material>("Materiaux/Silhouette")) { name = OutlineName, color = color });
            return material;
        }

        /// <summary>Le nom de la matière d'une silhouette : elle se repeint comme une carrosserie, mais garde sa matière à elle.</summary>
        public const string OutlineName = "Silhouette";

        /// <summary>N'affiche plus un personnage trop loin pour être reconnu.</summary>
        public static void HideBeyond(GameObject item, float distance) =>
            SetLevels(item.AddComponent<LODGroup>(), distance, new LOD(0.5f, item.GetComponentsInChildren<Renderer>()));

        /// <summary>Une version détaillée de près, une légère au-delà de cette distance.</summary>
        public static void SetDistant(GameObject root, GameObject near, GameObject far, float distance) =>
            SetLevels(root.AddComponent<LODGroup>(), distance, new LOD(0.5f, near.GetComponentsInChildren<Renderer>()), new LOD(0f, far.GetComponentsInChildren<Renderer>()));

        /// <summary>Unity raisonne en part de la hauteur d'écran : on la déduit de la taille du modèle et de la distance voulue.</summary>
        static void SetLevels(LODGroup group, float distance, params LOD[] levels)
        {
            group.SetLODs(levels);
            group.RecalculateBounds();
            levels[0].screenRelativeTransitionHeight = Mathf.Clamp(group.size / (2f * distance * HalfFieldOfView), 0.02f, 0.95f);
            if (levels.Length > 2) levels[1].screenRelativeTransitionHeight = levels[0].screenRelativeTransitionHeight * distance / DetailDistance;
            group.SetLODs(levels);
        }

        /// <summary>Le nom à l'arrière : clair sur une teinte foncée, foncé sur une teinte claire.</summary>
        public static Color LetteringOn(Color paint) =>
            paint.r * 0.30f + paint.g * 0.59f + paint.b * 0.11f < 0.4f ? new Color(0.84f, 0.85f, 0.87f) : new Color(0.05f, 0.05f, 0.06f);

        /// <summary>
        /// Repeint la carrosserie. Un seul matériau par couleur, partagé entre tous les véhicules.
        /// Le nom à l'arrière suit : clair sur une teinte foncée, foncé sur une teinte claire.
        /// </summary>
        public void Paint(GameObject vehicle, Color color)
        {
            Color lettering = LetteringOn(color);
            foreach (Renderer part in vehicle.GetComponentsInChildren<Renderer>(true))
            {
                Material[] coats = part.sharedMaterials;
                for (int i = 0; i < coats.Length; i++)
                {
                    if (coats[i].name == OutlineName)
                    {
                        coats[i] = OutlineIn(color);
                        continue;
                    }
                    bool letters = coats[i].name.StartsWith("Lettrage");
                    if (!letters && !coats[i].name.StartsWith("Peinture")) continue;
                    Color tint = letters ? lettering : color;
                    string key = (letters ? "lettrage" : "peinture") + tint;
                    if (!materials.TryGetValue(key, out Material coat))
                    {
                        coat = new Material(coats[i]);
                        if (coat.HasProperty("baseColorFactor")) coat.SetColor("baseColorFactor", tint);
                        else coat.color = tint;
                        materials.Add(key, coat);
                    }
                    coats[i] = coat;
                }
                part.sharedMaterials = coats;
            }
        }

        /// <summary>Le début du nom des plantes de Outils/vegetation.py : elles partagent une seule planche de feuilles.</summary>
        public const string Greenery = "verdure_";

        Material SkinOf(string model)
        {
            if (model.StartsWith(Greenery, System.StringComparison.Ordinal)) return Resources.Load<Material>("Materiaux/Feuillage");
            string key = IsPremium ? model + " riche" : model;
            if (!skins.TryGetValue(key, out Material skin))
            {
                var texture = ModelStore.Skin(model);
                var matter = IsPremium ? Resources.Load<Texture2D>("Textures/Matieres/" + model) : null;
                if (texture != null)
                {
                    skin = new Material(matter != null ? Resources.Load<Material>("Materiaux/Facade") : baseMaterial) { color = Color.white, mainTexture = texture };
                    if (matter != null) skin.SetTexture("_Matter", matter);
                    // Les palmiers gardent leur dessin, et prennent le soleil et les lampadaires comme les autres plantes.
                    if (IsPremium && model.StartsWith("palmier", System.StringComparison.Ordinal))
                    {
                        skin = new Material(Resources.Load<Material>("Materiaux/Feuillage")) { mainTexture = texture };
                        skin.SetFloat("_Sway", 0f);
                    }
                }
                skins.Add(key, skin);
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
