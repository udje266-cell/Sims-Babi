using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>
    /// Habille un squelette animé : assemble en un seul maillage le corps, les cheveux et les vêtements choisis,
    /// sans la peau cachée sous le tissu. Une version allégée prend le relais de loin.
    /// </summary>
    public sealed class Person : MonoBehaviour
    {
        public const int Portrait = 0, Near = 1, Far = 2, VeryFar = 3;

        // En mètres.
        const float Height = 1.9f;
        const float NearDistance = 9f, FarDistance = 22f;
        const float SkinPush = 0.006f, ClothPush = 0.012f;
        // De loin, les manches n'ont plus que quelques triangles : la peau rentre davantage.
        const float FarSkinPush = 0.018f;
        const float FarHairCutoff = 0.2f;
        const string HairSheet = "Personnage/poils";
        static readonly Color BrowColor = new Color(0.1f, 0.08f, 0.075f);

        static readonly Dictionary<string, Material> OwnMaterials = new Dictionary<string, Material>();

        /// <summary>Morceau porté, et la matière qui le couvre.</summary>
        struct Worn
        {
            public BodyPart Part;
            public Color Color;
            public string Texture;
            public bool IsHair;
        }

        struct Rest
        {
            public Vector3 Position, Scale;
            public Quaternion Rotation;
        }

        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Dictionary<string, Matrix4x4> bindPoses = new Dictionary<string, Matrix4x4>();
        readonly Dictionary<Transform, Rest> rest = new Dictionary<Transform, Rest>();
        readonly List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
        Shapes shapes;
        // Jusqu'à 1,50 m, on touche le siège ; au-delà, on descend de 1,8 mm par centimètre.
        const float LowSeated = 150f, TallDrop = 0.0018f;
        static readonly string[] Sides = { "Left", "Right" };
        readonly Dictionary<string, Quaternion> flatFeet = new Dictionary<string, Quaternion>();
        float restFoot, seatDrop, height, standingFoot, planted;
        Vector3 standing;
        Child child;
        bool isInUniform;

        /// <summary>Un enfant du jeu : ses proportions, et sa tenue du moment.</summary>
        public void SetChild(Child newChild, bool wearsUniform)
        {
            child = newChild;
            isInUniform = wearsUniform;
        }

        /// <summary>La tenue de travail portée à la place des habits du joueur ; None : ses habits.</summary>
        public void SetUniform(Uniform uniform) => work = uniform;

        public void Wear(Uniform uniform, PlayerLook look)
        {
            work = uniform;
            Show(look);
        }

        Uniform work;

        /// <summary>À appeler une fois, juste après la création : le squelette est encore au repos.</summary>
        /// <param name="isPortrait">Vrai pour l'écran de création : tous les détails, sans version allégée.</param>
        /// <param name="hideBeyond">Distance où le personnage disparaît ; 0 = jamais.</param>
        public void Initialize(PlayerLook look, Shapes newShapes, bool isPortrait, float hideBeyond)
        {
            shapes = newShapes;
            foreach (Transform bone in GetComponentsInChildren<Transform>(true))
            {
                if (bone == transform) continue;
                bones[bone.name] = bone;
                bindPoses[bone.name] = bone.worldToLocalMatrix * transform.localToWorldMatrix;
                rest[bone] = new Rest { Position = bone.localPosition, Rotation = bone.localRotation, Scale = bone.localScale };
            }
            restFoot = FootHeight();

            if (isPortrait) AddRenderer("Portrait", true);
            else
            {
                SkinnedMeshRenderer near = AddRenderer("Près", true), far = AddRenderer("Loin", false);
                var group = gameObject.AddComponent<LODGroup>();
                float last = hideBeyond > 0f ? ScreenShare(hideBeyond) : 0f;
                var levels = new List<LOD> { new LOD(ScreenShare(NearDistance), new Renderer[] { near }) };
                if (IsRefined && last < ScreenShare(FarDistance))
                {
                    levels.Add(new LOD(ScreenShare(FarDistance), new Renderer[] { far }));
                    levels.Add(new LOD(last, new Renderer[] { AddRenderer("Très loin", false) }));
                }
                else levels.Add(new LOD(last, new Renderer[] { far }));
                group.SetLODs(levels.ToArray());
                group.size = Height;
            }
            Show(look);
        }

        /// <summary>Change l'apparence sans arrêter l'animation. Le sexe, lui, demande un autre squelette.</summary>
        public void Show(PlayerLook look)
        {
            transform.localScale = Vector3.one * (look.Height / (child == null ? BodyMeasures.ModelHeight : ChildBody.Of(child).ModelHeight));
            List<Worn> outfit = OutfitOf(look);
            Pose(look, outfit);
            Dictionary<int, float> strengths = BodyTuning.ShapesOf(look.Shape, FatnessOf(look), look.Sex % 2);
            for (int i = 0; i < renderers.Count; i++)
            {
                Destroy(renderers[i].sharedMesh);
                Dress(renderers[i], outfit, strengths, renderers.Count == 1 ? Portrait : Near + i);
            }
        }

        void OnDestroy()
        {
            foreach (SkinnedMeshRenderer part in renderers) Destroy(part.sharedMesh);
        }

        // Part de la hauteur d'écran occupée par une personne à cette distance, avec la caméra du jeu (42°).
        static float ScreenShare(float distance) => Height / (2f * distance * Mathf.Tan(21f * Mathf.Deg2Rad));

        SkinnedMeshRenderer AddRenderer(string childName, bool castsShadow)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var part = child.AddComponent<SkinnedMeshRenderer>();
            part.shadowCastingMode = castsShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            // Assez large pour tous les gestes, afin de ne pas le recalculer à chaque image.
            part.localBounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(2.4f, 2.6f, 2.4f));
            renderers.Add(part);
            return part;
        }

        float FootHeight() => Mathf.Min(transform.InverseTransformPoint(bones["LeftFoot"].position).y, transform.InverseTransformPoint(bones["RightFoot"].position).y);

        /// <summary>Règle les os, puis repose les semelles au sol.</summary>
        void Pose(PlayerLook look, List<Worn> outfit)
        {
            foreach (KeyValuePair<Transform, Rest> bone in rest)
            {
                bone.Key.localPosition = bone.Value.Position;
                bone.Key.localRotation = bone.Value.Rotation;
                bone.Key.localScale = bone.Value.Scale;
            }
            BodyTuning.Apply(look.Shape, FatnessOf(look), look.Sex % 2, bones);
            seatDrop = IsRefined && child == null ? Refinement.Pose(look.Sex % 2, bones) : 0f;
            if (child != null) ChildBody.Of(child).Apply(bones);
            float sole = float.MaxValue;
            foreach (Worn worn in outfit) sole = Mathf.Min(sole, worn.Part.Bottom);
            Transform root = bones["Position"];
            root.localPosition += Vector3.up * ((restFoot - sole) * root.localScale.y - FootHeight());
            standing = root.localPosition;
            height = look.Height;
            standingFoot = FootHeight();
            foreach (string side in Sides) flatFeet[side] = Quaternion.Inverse(transform.rotation) * bones[side + "Foot"].rotation;
        }

        /// <summary>Assis, les jambes ne portent plus le corps : sans cela, des jambes plus longues le feraient flotter au-dessus du siège.</summary>
        /// <summary>Les sièges sont tous à la même hauteur : une grande personne s'y enfonce, au lieu de rester au-dessus. En voiture, le corps est déjà réduit.</summary>
        /// <param name="seat">Part assise sur un siège, de 0 à 1.</param>
        /// <param name="saddle">Part assise sur une moto, de 0 à 1.</param>
        public void Sit(float seat, float saddle)
        {
            if (seatDrop <= 0f) return;
            float scale = transform.lossyScale.y;
            float tall = Mathf.Max(0f, height * scale - LowSeated) * TallDrop / scale;
            bones["Position"].localPosition = standing + Vector3.down * (seatDrop * (seat + saddle) + tall * seat);
            planted = HasFloor ? seat : 0f;
        }

        /// <summary>Faux en voiture : le plancher n'est pas à la hauteur du sol.</summary>
        public bool HasFloor { get; set; } = true;

        /// <summary>Après l'animation : assis, les deux semelles se posent à plat, quelle que soit la taille.</summary>
        void LateUpdate()
        {
            if (stairs != null) ClimbSteps();
            else if (planted > 0f && IsRefined) PlantFeet(planted);
        }

        void PlantFeet(float share)
        {
            Vector3 up = transform.up;
            foreach (string side in Sides)
            {
                Transform foot = bones[side + "Foot"], toes = bones[side + "ToeBase"];
                Vector3 ankle = foot.position;
                float level = Vector3.Dot(ankle - transform.position, up);
                Vector3 goal = ankle + up * ((standingFoot * transform.lossyScale.y - level) * share);
                Quaternion flat = transform.rotation * flatFeet[side];
                Quaternion turned = Quaternion.Slerp(foot.rotation, flat, share);

                Reach(side, goal);
                foot.rotation = turned;
                toes.localRotation = Quaternion.Slerp(toes.localRotation, rest[toes].Rotation, share);
            }
        }

        /// <summary>Plie une jambe pour mener la cheville à ce point.</summary>
        void Reach(string side, Vector3 goal)
        {
            Transform thigh = bones[side + "UpLeg"], shin = bones[side + "Leg"], foot = bones[side + "Foot"];
            Vector3 hip = thigh.position, knee = shin.position, ankle = foot.position, way = goal - hip;
            float upper = (knee - hip).magnitude, lower = (ankle - knee).magnitude, far = Mathf.Min(way.magnitude, (upper + lower) * 0.995f);
            way.Normalize();
            float along = (upper * upper - lower * lower + far * far) / (2f * far);
            Vector3 bend = Vector3.ProjectOnPlane(knee - hip, way).normalized * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            thigh.rotation = Quaternion.FromToRotation(knee - hip, way * along + bend) * thigh.rotation;
            shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, hip + way * far - shin.position) * shin.rotation;
        }

        StairFeet stairs;

        /// <summary>Dans un escalier, chaque pied se pose sur sa marche ; null ailleurs.</summary>
        public void StepOn(StairFeet feet) => stairs = feet;

        void ClimbSteps()
        {
            foreach (string side in Sides)
            {
                Transform foot = bones[side + "Foot"], toes = bones[side + "ToeBase"];
                float share = stairs.Of(side == "Left", out Vector3 sole, out Quaternion heading, out float tilt);
                if (share <= 0f) continue;
                Quaternion turned = Quaternion.Slerp(foot.rotation, heading * Quaternion.Euler(tilt, 0f, 0f) * flatFeet[side], share);
                Reach(side, Vector3.Lerp(foot.position, sole + Vector3.up * (standingFoot * transform.lossyScale.y), share));
                foot.rotation = turned;
                toes.localRotation = Quaternion.Slerp(toes.localRotation, rest[toes].Rotation, share);
            }
        }

        /// <summary>Le nouveau style, à l'essai : les enfants gardent l'ancien.</summary>
        bool IsRefined => Refinement.IsOn;

        float FatnessOf(PlayerLook look) => child == null ? BodyMeasures.FatnessOf(look) : ChildBody.Of(child).Fatness;

        List<Worn> OutfitOf(PlayerLook look)
        {
            int sex = look.Sex % 2;
            string folder = sex == 0 ? "f/" : "h/";
            var outfit = new List<Worn>
            {
                new Worn { Part = BodyPart.Load(folder + "corps"), Color = Pick(Wardrobe.Skins, look.Skin), Texture = child == null ? "Personnage/peau" : "Personnage/peau_jeune" },
                new Worn { Part = BodyPart.Load(folder + "yeux"), Color = Color.white, Texture = Pick(Wardrobe.Eyes, look.Eyes).Texture }
            };
            if (child != null && IsRefined)
                foreach (ChildBody.Cloth cloth in isInUniform ? ChildBody.UniformOf(child) : ChildBody.EverydayOf(child)) outfit.Add(new Worn { Part = Refinement.Part(cloth.Part), Color = cloth.Color, Texture = cloth.Texture });
            else if (child != null)
                foreach (ChildBody.Cloth cloth in ChildBody.OutfitOf(child, isInUniform)) outfit.Add(new Worn { Part = BodyPart.Load(cloth.Part), Color = cloth.Color, Texture = cloth.Texture });
            else if (Uniforms.Of(work, sex) is { } pieces)
                foreach (Uniforms.Piece piece in pieces) outfit.Add(new Worn { Part = BodyPart.Load(piece.Part), Color = piece.Color, Texture = piece.Texture });
            else
            {
                Wardrobe.Item top = Pick(Wardrobe.Tops(sex), look.Top);
                bool isComposed = AddOutfit(outfit, sex, "haut_", look.Top, look.TopColor);
                if (!isComposed) AddCloth(outfit, folder, top, look.TopColor);
                if ((isComposed || !top.CoversLegs) && !AddOutfit(outfit, sex, "bas_", look.Bottom, look.BottomColor)) AddCloth(outfit, folder, Pick(Wardrobe.Bottoms(sex), look.Bottom), look.BottomColor);
                if (!AddOutfit(outfit, sex, "chaussures_", look.Shoes, look.ShoesColor)) AddCloth(outfit, folder, Pick(Wardrobe.Shoes(sex), look.Shoes), look.ShoesColor);
            }
            if (IsRefined)
            {
                Worn skin = outfit[0];
                skin.Texture = child == null ? Refinement.SkinTexture(sex) : "Personnage/peau_jeune_soin";
                outfit[0] = skin;
                Wardrobe.Item shirt = Pick(Wardrobe.Tops(sex), look.Top);
                if (child == null && work == Uniform.None && Refinement.HasCollar(shirt.Texture) && !Refinement.TryOutfit(sex == 0 ? "haut_f" : "haut_h", look.Top, out _)) outfit.Add(new Worn { Part = BodyPart.Load("soin/" + folder + "col"), Color = Pick(Wardrobe.Fabrics, look.TopColor), Texture = shirt.Texture });
            }
            Color hair = Pick(Wardrobe.HairColors, look.HairColor);
            if (!AddOnHead(outfit, folder, "coiffure", look.Hair, hair)) AddHair(outfit, Pick(Wardrobe.Hairs, look.Hair), hair);
            AddHair(outfit, Pick(Wardrobe.Beards, look.Beard), hair);
            AddHair(outfit, Pick(Wardrobe.Brows, look.Brows), BrowColor);
            foreach (byte accessory in Refinement.TrialAccessories) AddOnHead(outfit, folder, "accessoire", accessory, hair);
            if (IsRefined)
                for (int i = 0; i < outfit.Count; i++)
                {
                    Worn worn = outfit[i];
                    if (worn.Texture == Refinement.AccessorySheet) continue;
                    // Un enfant garde ses propres vêtements ; seuls la peau, les yeux et la tête changent.
                    if (child != null && i > 1 && !worn.IsHair) continue;
                    if (worn.IsHair) worn.Part = Refinement.Part("tete/" + worn.Part.Name);
                    else if (worn.Part.Name != "col" && worn.Part.Name != "yeux" && (!worn.Texture.Contains("_chaussures_") || worn.Texture.EndsWith("_4"))) worn.Part = Refinement.Part(folder + worn.Part.Name);
                    outfit[i] = worn;
                }
            return outfit;
        }

        /// <summary>Dans le nouveau style, une veste ou un costume se compose de plusieurs morceaux. Faux si cette tenue n'en a pas.</summary>
        bool AddOutfit(List<Worn> outfit, int sex, string list, byte index, byte color)
        {
            if (!IsRefined || !Refinement.TryOutfit(list + (sex == 0 ? "f" : "h"), index, out Refinement.Piece[] pieces)) return false;
            foreach (Refinement.Piece piece in pieces)
                outfit.Add(new Worn { Part = Refinement.Part((sex == 0 ? "f/" : "h/") + piece.Part), Color = piece.IsPlayerColor ? Pick(Wardrobe.Fabrics, color) : piece.Color, Texture = piece.Texture });
            return true;
        }

        /// <summary>Une coiffure ou un accessoire du nouveau style : des cheveux de la couleur du joueur, des perles, un foulard. Faux s'il n'existe pas.</summary>
        bool AddOnHead(List<Worn> outfit, string folder, string list, byte index, Color hair)
        {
            if (!IsRefined || !Refinement.TryOutfit(list, index, out Refinement.Piece[] pieces)) return false;
            foreach (Refinement.Piece piece in pieces)
                outfit.Add(new Worn
                {
                    Part = Refinement.Part(piece.Part.StartsWith("tete/") ? piece.Part : folder + piece.Part), Color = piece.IsPlayerColor ? hair : piece.Color,
                    Texture = piece.Texture, IsHair = piece.Texture == Refinement.HairSheet
                });
            return true;
        }

        /// <summary>Le numéro vient d'un autre joueur : on le ramène dans la liste.</summary>
        static T Pick<T>(List<T> list, byte index) => list[index % list.Count];

        static void AddCloth(List<Worn> outfit, string folder, Wardrobe.Item item, byte color)
        {
            foreach (string part in item.Parts)
                outfit.Add(new Worn
                {
                    Part = BodyPart.Load(folder + part), Color = item.CanTint ? Pick(Wardrobe.Fabrics, color) : Color.white, Texture = item.Texture
                });
        }

        static void AddHair(List<Worn> outfit, Wardrobe.Item item, Color color)
        {
            foreach (string part in item.Parts) outfit.Add(new Worn { Part = BodyPart.Load("tete/" + part), Color = color, Texture = HairSheet, IsHair = true });
        }

        void Dress(SkinnedMeshRenderer target, List<Worn> outfit, Dictionary<int, float> strengths, int level)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var usedBones = new List<string>();
            var materials = new List<Material>();
            var triangles = new List<List<int>>();

            foreach (Worn worn in outfit)
            {
                BodyPart part = worn.Part;
                if (level == VeryFar && worn.IsHair && !Refinement.TryShell(ref part)) continue;
                bool isSkin = part.Name == "corps";
                byte[] covered = CoveredBy(part, outfit, isSkin);
                Vector3[] positions = part.Vertices, partNormals = part.Normals;
                if (part.Shapes.Count > 0) positions = Deform(part, strengths);
                if (IsRefined && isSkin && child == null) positions = Refinement.Smile(positions);
                if (child != null) positions = ChildBody.Of(child).Remodel(positions, part.Name == "yeux", IsRefined);
                if (child != null && IsRefined && !isSkin && !worn.IsHair && part.Name != "yeux") positions = ChildBody.Of(child).FitCollar(part, positions);
                if (positions != part.Vertices && !worn.IsHair) partNormals = part.NormalsFor(positions);
                if (child != null && IsRefined && isSkin) partNormals = ChildBody.Soften(positions, partNormals);

                Material material = IsRefined ? RefinedMaterial(worn, isSkin, level >= Far) : worn.IsHair ? HairMaterial(worn.Color, level == Far) : part.Name == "yeux" ? EyeMaterial(worn.Texture) : shapes.GetMaterial(worn.Color, worn.Texture);
                int slot = materials.IndexOf(material);
                if (slot < 0)
                {
                    slot = materials.Count;
                    materials.Add(material);
                    triangles.Add(new List<int>());
                }

                var boneOf = new int[part.Bones.Length];
                for (int i = 0; i < boneOf.Length; i++)
                {
                    boneOf[i] = usedBones.IndexOf(part.Bones[i]);
                    if (boneOf[i] >= 0) continue;
                    boneOf[i] = usedBones.Count;
                    usedBones.Add(part.Bones[i]);
                }

                // Numéro du sommet dans le maillage final, plus un ; 0 = pas encore copié.
                var copied = new int[part.Vertices.Length];
                int[] source = part.Triangles[Mathf.Min(level, Far)];
                for (int i = 0; i < source.Length; i += 3)
                {
                    if (IsCovered(covered, source[i]) && IsCovered(covered, source[i + 1]) && IsCovered(covered, source[i + 2])) continue;
                    for (int corner = i; corner < i + 3; corner++)
                    {
                        int v = source[corner];
                        if (copied[v] == 0)
                        {
                            // Au bord du tissu, la peau rentre un peu pour ne pas le traverser.
                            float push = IsCovered(covered, v) ? !isSkin ? ClothPush : IsRefined && level >= Far ? FarSkinPush : SkinPush : 0f;
                            vertices.Add(positions[v] - partNormals[v] * push);
                            normals.Add(partNormals[v]);
                            uvs.Add(part.Uvs[v]);
                            weights.Add(WeightOf(part, v, boneOf));
                            copied[v] = vertices.Count;
                        }
                        triangles[slot].Add(copied[v] - 1);
                    }
                }
            }

            var mesh = new Mesh { name = "Personnage", indexFormat = IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.boneWeights = weights.ToArray();
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++) mesh.SetTriangles(triangles[i], i);

            var skeleton = new Transform[usedBones.Count];
            var poses = new Matrix4x4[usedBones.Count];
            for (int i = 0; i < skeleton.Length; i++)
            {
                skeleton[i] = bones[usedBones[i]];
                poses[i] = bindPoses[usedBones[i]];
            }
            mesh.bindposes = poses;
            mesh.RecalculateBounds();
            target.bones = skeleton;
            target.sharedMesh = mesh;
            target.sharedMaterials = materials.ToArray();
        }

        byte[] CoveredBy(BodyPart part, List<Worn> outfit, bool isSkin)
        {
            byte[] all = null;
            foreach (Worn other in outfit)
            {
                byte[] some;
                if (other.Part.Name == "corps") continue;
                float hem = isSkin || !IsRefined && other.Part.Name != "boubou" ? 0f : Refinement.HidesBottomAbove(other.Part.Name, part.Name);
                if (hem > 0f)
                {
                    if (all == null) all = new byte[(part.Vertices.Length + 7) / 8];
                    for (int i = 0; i < part.Vertices.Length; i++)
                        if (part.Vertices[i].y > hem) all[i >> 3] |= (byte)(1 << (i & 7));
                    continue;
                }
                // L'ourlet retombe sur la chaussure : on ne le découpe plus.
                if (IsRefined && !isSkin && other.Texture.Contains("_chaussures_")) continue;
                if (isSkin ? !other.Part.Covered.TryGetValue("corps", out some) : !part.Covered.TryGetValue(Refinement.CoverNameOf(other.Part.Name, part.Name.StartsWith("male_")), out some)) continue;
                if (other.Part.Name.StartsWith("veste_") && !isSkin) some = WithoutFront(some, part);
                if (all == null) all = (byte[])some.Clone();
                else
                    for (int i = 0; i < all.Length && i < some.Length; i++) all[i] |= some[i];
            }
            return all;
        }

        /// <summary>Une veste s'ouvre vers le bas : on garde le devant du pantalon.</summary>
        static byte[] WithoutFront(byte[] covered, BodyPart part)
        {
            var result = (byte[])covered.Clone();
            for (int i = 0; i < part.Vertices.Length; i++)
                if (part.Vertices[i].z > 0f && Mathf.Abs(part.Vertices[i].x) < 0.09f) result[i >> 3] &= (byte)~(1 << (i & 7));
            return result;
        }

        static bool IsCovered(byte[] covered, int vertex) => covered != null && (covered[vertex >> 3] & (1 << (vertex & 7))) != 0;

        static Vector3[] Deform(BodyPart part, Dictionary<int, float> strengths)
        {
            var positions = (Vector3[])part.Vertices.Clone();
            foreach (KeyValuePair<int, BodyPart.Shape> entry in part.Shapes)
            {
                if (!strengths.TryGetValue(entry.Key, out float strength)) continue;
                BodyPart.Shape shape = entry.Value;
                for (int i = 0; i < shape.Vertices.Length; i++) positions[shape.Vertices[i]] += shape.Offsets[i] * strength;
            }
            return positions;
        }

        static BoneWeight WeightOf(BodyPart part, int vertex, int[] boneOf)
        {
            int i = vertex * 4;
            byte[] bones = part.BoneIndices, weights = part.BoneWeights;
            return new BoneWeight
            {
                boneIndex0 = boneOf[bones[i]], boneIndex1 = boneOf[bones[i + 1]], boneIndex2 = boneOf[bones[i + 2]], boneIndex3 = boneOf[bones[i + 3]],
                weight0 = weights[i] / 255f, weight1 = weights[i + 1] / 255f, weight2 = weights[i + 2] / 255f, weight3 = weights[i + 3] / 255f
            };
        }

        /// <summary>Sur un œil sombre, le reflet du ciel suffit à griser l'iris : ici le reflet prend la couleur de l'œil.</summary>
        Material EyeMaterial(string texture)
        {
            string key = "yeux" + texture;
            if (!OwnMaterials.TryGetValue(key, out Material material))
            {
                material = new Material(shapes.GetMaterial(Color.white, texture));
                material.SetFloat("_Metallic", 0.6f);
                OwnMaterials.Add(key, material);
            }
            return material;
        }

        static Material RefinedMaterial(Worn worn, bool isSkin, bool isFar) =>
            worn.IsHair ? Refinement.Hair(worn.Color, Refinement.HairSheet, isFar ? FarHairCutoff : 0.45f) : isSkin ? Refinement.Skin(worn.Color, worn.Texture)
            : worn.Part.Name == "yeux" ? Refinement.Eye(worn.Texture) : Refinement.Cloth(worn.Color, worn.Texture);

        /// <summary>De loin, la texture réduite devient floue : le seuil baisse pour que les cheveux ne disparaissent pas.</summary>
        static Material HairMaterial(Color color, bool isFar)
        {
            string key = $"{color}{isFar}";
            if (!OwnMaterials.TryGetValue(key, out Material material))
            {
                material = new Material(Resources.Load<Material>("Materiaux/Cheveux")) { color = color, mainTexture = Resources.Load<Texture2D>("Textures/" + HairSheet) };
                if (isFar) material.SetFloat("_Cutoff", FarHairCutoff);
                OwnMaterials.Add(key, material);
            }
            return material;
        }
    }
}
