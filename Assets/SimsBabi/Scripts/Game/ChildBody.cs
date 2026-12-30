using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le corps d'un enfant et d'un adolescent. Le squelette et les animations sont ceux des adultes, mais pas les proportions :
    /// tête plus grande, membres et buste plus courts, épaules étroites, et un visage remodelé (front haut, joues rondes, grands yeux, léger sourire).
    /// Filles et garçons ont le même corps, sans formes d'adulte ; le bébé, lui, a son propre modèle (Outils/blender/bebe.py).
    /// Mêmes valeurs dans Outils/Uma/enfants.py, qui en fait des images.
    /// </summary>
    public sealed class ChildBody
    {
        /// <summary>Taille en centimètres, et celle du modèle une fois ses os réglés.</summary>
        public float Height, ModelHeight;

        /// <summary>Hauteur des yeux, en part de la taille : pour la photo.</summary>
        public float Eyes;

        /// <summary>De combien le relever sur un siège fait pour un adulte, en mètres.</summary>
        public float SeatLift;

        float face, smile, back, inside, hips, head, leg, arm;
        Vector3 neck;

        /// <summary>Curseurs du visage et du corps, de 0 à 1, dans l'ordre de Wardrobe.Sliders.</summary>
        float[] sliders;

        /// <summary>Corpulence, de 0 à 1.</summary>
        public float Fatness;

        static readonly ChildBody Small = new ChildBody
        {
            Height = 118f, ModelHeight = 185.4f, Eyes = 0.896f, SeatLift = 0.18f, Fatness = 0.12f,
            face = 1f, smile = 1f, back = 0.86f, inside = 0.84f, hips = 0.92f, head = 1.62f, leg = 0.86f, arm = 0.84f, neck = new Vector3(0.8f, 0.75f, 0.8f),
            sliders = new[] { 0.8f, 0.5f, 0.5f, 0.25f, 0.18f, 0.5f, 0.95f, 0.6f, 0.5f, 0.66f, 0.12f, 0.35f, 0.12f, 0.55f, 0.38f, 0.5f, 0f, 0.15f, 0.2f }
        };

        static readonly ChildBody Tall = new ChildBody
        {
            Height = 158f, ModelHeight = 204.3f, Eyes = 0.912f, SeatLift = 0.04f, Fatness = 0.06f,
            face = 0.62f, smile = 0.85f, back = 0.95f, inside = 0.9f, hips = 0.96f, head = 1.2f, leg = 0.98f, arm = 0.95f, neck = new Vector3(0.88f, 1f, 0.88f),
            sliders = new[] { 0.62f, 0.5f, 0.5f, 0.36f, 0.34f, 0.5f, 0.76f, 0.5f, 0.5f, 0.58f, 0.32f, 0.42f, 0.3f, 0.5f, 0.46f, 0.5f, 0.15f, 0.3f, 0.3f }
        };

        public static ChildBody Of(Child child) => child.Stage == ChildStage.Teen ? Tall : Small;

        const int Boy = 1;
        static readonly int[] GirlHairs = { 12, 8, 7, 2, 5, 12, 11 }, BoyHairs = { 1, 2, 1, 8, 1, 2 };

        /// <summary>Son visage, toujours le même. Né dans la famille, il a le teint du joueur, à une nuance près.</summary>
        /// <param name="parent">Le joueur de la maison ; peut manquer.</param>
        public static PlayerLook LookOf(Child child, PlayerLook parent)
        {
            var random = new System.Random(child.LookSeed * 7 + child.Slot + (child.IsGirl ? 1000 : 0));
            int skin = random.Next(5);
            if (child.Origin == ChildOrigin.Birth && parent != null) skin = Mathf.Clamp(parent.Skin % Wardrobe.Skins.Count + random.Next(3) - 1, 0, Wardrobe.Skins.Count - 1);
            int[] hairs = child.IsGirl ? GirlHairs : BoyHairs;
            var look = new PlayerLook { Sex = Boy, Skin = (byte)skin, Eyes = (byte)random.Next(2), Brows = 3, Hair = (byte)hairs[random.Next(hairs.Length)], HairColor = 0, Beard = 0 };
            float[] wanted = child.Stage == ChildStage.Baby ? Small.sliders : Of(child).sliders;
            // Un peu de hasard autour du visage type : deux enfants ne se ressemblent pas trait pour trait. Le corps, lui, ne varie pas.
            for (int i = 0; i < look.Shape.Length; i++)
                look.Shape[i] = (byte)(255f * Mathf.Clamp01((i < wanted.Length ? wanted[i] : 0.5f) + (i < FirstBodySlider ? 0.2f * ((float)random.NextDouble() - 0.5f) : 0f)));
            look.Height = (byte)(child.Stage == ChildStage.Baby ? 64f : Of(child).Height);
            return look;
        }

        const int FirstBodySlider = 15;

        // ---------------------------------------------------------------- Tenues

        public struct Cloth
        {
            public string Part, Texture;
            public Color Color;
        }

        static readonly Color Khaki = new Color(0.62f, 0.52f, 0.34f), Navy = new Color(0.13f, 0.18f, 0.36f), Dark = new Color(0.16f, 0.17f, 0.19f);

        /// <summary>L'uniforme : kaki pour les garçons, chemisier blanc et jupe bleue pour les filles. Sinon, tee-shirt et short, ou jupe.</summary>
        public static Cloth[] OutfitOf(Child child, bool isInUniform)
        {
            var random = new System.Random(child.LookSeed * 13 + child.Slot);
            Color top = Wardrobe.Fabrics[3 + random.Next(9)], bottom = Wardrobe.Fabrics[random.Next(2) == 0 ? 9 : 1 + random.Next(2)];
            bool isTeen = child.Stage == ChildStage.Teen;
            Cloth shoes = isTeen || isInUniform ? Wear("h/male_shoe_low_white.001", "h_chaussures_2", isInUniform ? Dark : Color.white) : Wear("h/claquettes", "h_chaussures_1", bottom);
            if (isInUniform)
            {
                if (child.IsGirl) return new[] { Wear("h/male_tshirt_white", "h_haut_8", Color.white), Wear("f/jupe", "f_bas_8", Navy), shoes };
                return new[] { Wear("h/male_tshirt_white", "h_haut_8", Khaki), isTeen ? Wear("h/male_sportpants_grey", "h_bas_6", Khaki) : Wear("h/male_shorts_black_cotton", "h_bas_4", Khaki), shoes };
            }
            Cloth shirt = random.Next(3) == 0 ? Wear("h/male_tshirt_white", random.Next(2) == 0 ? "h_haut_1" : "h_haut_3", Color.white) : Wear("h/male_tshirt_white", "h_haut_0", top);
            Cloth low = child.IsGirl && random.Next(2) == 0 ? Wear("f/jupe", "f_bas_2", bottom)
                : isTeen ? Wear("h/male_sportpants_grey", "h_bas_0", Color.white) : Wear("h/male_shorts_black_cotton", "h_bas_4", bottom);
            return new[] { shirt, low, shoes };
        }

        /// <summary>
        /// L'uniforme du style soigné. Primaire : robe à carreaux bleus et blancs, ou chemise et short kaki. Collège et lycée : chemisier rentré et jupe bleue longue,
        /// ou chemise et pantalon kaki. D'un élève à l'autre, seuls le col et les chaussures changent.
        /// </summary>
        public static List<Cloth> UniformOf(Child child)
        {
            var random = new System.Random(child.LookSeed * 17 + child.Slot);
            bool isTeen = child.Stage == ChildStage.Teen;
            var outfit = new List<Cloth>();
            if (child.IsGirl && isTeen)
            {
                outfit.Add(Wear("h/chemisier", "h_haut_8", Color.white));
                outfit.Add(Wear("h/jupe_ecole", "e_v_jupe_marine", Color.white));
            }
            else if (child.IsGirl)
            {
                outfit.Add(Wear("h/robe_haut", "e_v_tee_vichy", Color.white));
                outfit.Add(Wear("h/robe_bas", "e_v_robe_vichy", Color.white));
            }
            else
            {
                outfit.Add(Wear("h/male_tshirt_white", "h_haut_8", Khaki));
                outfit.Add(isTeen ? Wear("h/male_sportpants_grey", "h_bas_6", Khaki) : Wear("h/male_shorts_black_cotton", "h_bas_4", Khaki));
            }
            // Un col blanc sur certaines robes, selon l'école.
            if (!child.IsGirl || isTeen || random.Next(2) == 0) outfit.Add(Wear("h/col", "h_haut_8", child.IsGirl ? Color.white : Khaki));
            AddShoes(outfit, child.IsGirl, child.IsGirl ? isTeen ? BigGirlShoes : GirlShoes : isTeen ? BigBoyShoes : BoyShoes, random);
            return outfit;
        }

        static void AddShoes(List<Cloth> outfit, bool isGirl, Shoe[] shoes, System.Random random)
        {
            Shoe shoe = shoes[random.Next(shoes.Length)];
            string folder = isGirl ? "f" : "h";
            if (Refinement.TryOutfit("chaussures_" + folder, shoe.Number, out Refinement.Piece[] pieces))
                foreach (Refinement.Piece piece in pieces)
                    outfit.Add(new Cloth { Part = folder + "/" + piece.Part, Texture = piece.Texture, Color = piece.IsPlayerColor ? shoe.Color : piece.Color });
        }

        /// <summary>
        /// Les tenues de tous les jours du style soigné. Un enfant garde la sienne, tirée de sa graine : robe en pagne ou à pois, tee-shirt rayé, maillot de quartier,
        /// marques parodiées, short, jean, jupe en pagne. Rien de moulant ni d'adulte.
        /// </summary>
        public static List<Cloth> EverydayOf(Child child)
        {
            var random = new System.Random(child.LookSeed * 19 + child.Slot);
            bool isTeen = child.Stage == ChildStage.Teen;
            var outfit = new List<Cloth>();
            Color bright = Brights[random.Next(Brights.Length)];
            int cut = random.Next(10);
            if (child.IsGirl && !isTeen && cut < 5)
            {
                string cloth = new[] { "palmes", "soleils", "pois" }[random.Next(3)];
                outfit.Add(Wear("h/robe_haut", "e_v_tee_" + cloth, Color.white));
                outfit.Add(Wear("h/robe_bas", "e_v_robe_" + cloth, Color.white));
                AddShoes(outfit, true, DressShoes, random);
                return outfit;
            }
            bool isInSkirt = child.IsGirl && cut < 7;
            // Avec une jupe imprimée, un haut uni ; sinon, tout est permis.
            Cloth top = isInSkirt ? Wear("h/chemisier", "h_haut_0", bright) : TopOf(random.Next(isTeen ? 7 : 8), bright);
            outfit.Add(top);
            if (isInSkirt) outfit.Add(Wear("h/jupe_jour", new[] { "e_v_jupe_baoule", "e_v_jupe_jean", "e_v_jupe_soleils" }[random.Next(3)], Color.white));
            else if (isTeen) outfit.Add(random.Next(3) == 0 ? Wear("h/male_sportpants_grey", "h_bas_6", Sober[random.Next(Sober.Length)]) : Wear("h/male_sportpants_grey", random.Next(2) == 0 ? "h_bas_0" : "h_bas_7", Color.white));
            else
            {
                int low = random.Next(4);
                outfit.Add(low == 0 ? Wear("h/male_shorts_black_cotton", "e_v_short_jean", Color.white) : low == 1 ? Wear("h/male_shorts_black_cotton", "e_v_short_sport", Color.white)
                    : low == 2 ? Wear("h/male_shorts_black_cotton", "h_bas_4", Sober[random.Next(Sober.Length)]) : Wear("h/male_sportpants_grey", "h_bas_0", Color.white));
            }
            AddShoes(outfit, child.IsGirl, isInSkirt ? DressShoes : isTeen ? BigPlayShoes : PlayShoes, random);
            return outfit;
        }

        static Cloth TopOf(int number, Color bright)
        {
            const string shirt = "h/male_tshirt_white";
            switch (number)
            {
                case 0: return Wear(shirt, "e_v_tee_rayures", Color.white);
                case 1: return Wear(shirt, "e_v_tee_maillot", Color.white);
                case 2: return Wear(shirt, "e_v_tee_raglan", Color.white);
                case 3: return Wear(shirt, "e_v_tee_niake", Color.white);
                case 4: return Wear(shirt, "e_v_tee_balance", Color.white);
                case 5: return Wear(shirt, "h_haut_0", bright);
                case 6: return Wear(shirt, "e_v_tee_adidou", Color.white);
                default: return Wear(shirt, "e_v_tee_etoile", Color.white);
            }
        }

        static readonly Color[] Brights =
            {
                new Color(0.93f, 0.91f, 0.86f), new Color(0.93f, 0.68f, 0.20f), new Color(0.78f, 0.28f, 0.22f), new Color(0.18f, 0.52f, 0.50f), new Color(0.36f, 0.58f, 0.78f), new Color(0.32f, 0.55f, 0.34f)
            },
            Sober = { new Color(0.16f, 0.20f, 0.33f), new Color(0.24f, 0.25f, 0.27f), new Color(0.55f, 0.47f, 0.33f), new Color(0.30f, 0.36f, 0.26f) };

        struct Shoe
        {
            /// <summary>Numéro dans la garde-robe du style soigné.</summary>
            public byte Number;
            public Color Color;

            public Shoe(byte number, Color color)
            {
                Number = number;
                Color = color;
            }
        }

        // 5 Niaké Vitesse, 6 Adidou Lagune, 7 Air Gourdon, 14 Balance Gars (garçon), 15 et 16 claquettes de marque, 17 tongs, 20 brides en tissu.
        static readonly Shoe[] PlayShoes = { new Shoe(19, Color.white), new Shoe(17, Color.white), new Shoe(5, Color.white), new Shoe(8, Color.white), new Shoe(16, Color.white), new Shoe(3, Color.white) },
            BigPlayShoes = { new Shoe(5, Color.white), new Shoe(6, Color.white), new Shoe(7, Color.white), new Shoe(8, Color.white), new Shoe(15, Color.white), new Shoe(2, Color.white) },
            DressShoes = { new Shoe(18, Color.white), new Shoe(20, Color.white), new Shoe(17, Color.white), new Shoe(10, Color.white), new Shoe(8, Color.white) };

        // 2 baskets, 4 chaussures de ville, 8 toile, 10 ballerines, 18 sandales en cuir, 19 lêkê.
        static readonly Shoe[] GirlShoes = { new Shoe(18, Color.white), new Shoe(10, Dark), new Shoe(19, Color.white), new Shoe(2, Color.white) },
            BoyShoes = { new Shoe(18, Color.white), new Shoe(19, Color.white), new Shoe(2, Color.white), new Shoe(2, Dark) },
            BigGirlShoes = { new Shoe(10, Dark), new Shoe(10, Color.white), new Shoe(18, Color.white), new Shoe(2, Color.white) },
            BigBoyShoes = { new Shoe(4, Dark), new Shoe(2, Color.white), new Shoe(8, Color.white), new Shoe(18, Color.white) };

        static Cloth Wear(string part, string texture, Color color) => new Cloth { Part = part, Texture = "Personnage/" + texture, Color = color };

        /// <summary>La grenouillère du bébé : des couleurs douces, pour les filles comme pour les garçons.</summary>
        public static Color OnesieOf(Child child) => Onesies[child.LookSeed % Onesies.Length];

        static readonly Color[] Onesies =
        {
            new Color(0.61f, 0.80f, 0.88f), new Color(0.97f, 0.85f, 0.55f), new Color(0.71f, 0.87f, 0.72f), new Color(0.95f, 0.74f, 0.71f), new Color(0.80f, 0.75f, 0.92f)
        };

        // Teinte moyenne de la texture de peau : le modèle du bébé n'a pas de texture.
        static readonly Color SkinTone = new Color(0.83f, 0.49f, 0.36f);

        public static Color PlainSkin(PlayerLook look) => Wardrobe.Skins[look.Skin % Wardrobe.Skins.Count] * SkinTone;

        // ---------------------------------------------------------------- Os et visage

        /// <summary>Après les curseurs, avant de reposer les pieds au sol.</summary>
        public void Apply(Dictionary<string, Transform> bones)
        {
            Scale(bones["Head"], Vector3.one * head);
            Scale(bones["Neck"], neck);
            foreach (string side in new[] { "Left", "Right" })
            {
                Transform upperArm = bones[side + "Arm"], thigh = bones[side + "UpLeg"];
                Scale(upperArm, Vector3.one * arm);
                upperArm.localPosition *= inside;
                Scale(thigh, Vector3.one * leg);
                thigh.localPosition = Vector3.Scale(thigh.localPosition, new Vector3(hips, 1f, 1f));
            }
            foreach (string bone in new[] { "Spine", "Spine1", "Neck" }) bones[bone].localPosition = Vector3.Scale(bones[bone].localPosition, new Vector3(1f, back, 1f));
            foreach (string bone in new[] { "LowerBackAdjust", "SpineAdjust", "Spine1Adjust" }) Scale(bones[bone], new Vector3(1f, 1f, 0.88f));
        }

        static void Scale(Transform bone, Vector3 by) => bone.localScale = Vector3.Scale(bone.localScale, by);

        /// <summary>
        /// Remodèle la tête, au repos : front plus haut, joues pleines, mâchoire douce, nez court, grands yeux, sourcils relevés et léger sourire.
        /// La peau, les sourcils, les cheveux et le col suivent la même règle, donc rien ne se décolle.
        /// </summary>
        /// <param name="isEye">L'œil lui-même : il grandit moins que les paupières ne s'ouvrent, ce qui arrondit le regard.</param>
        /// <param name="isRefined">Style soigné : sourcils posés au lieu d'être inquiets, visage d'adolescent plus rond, et poitrine plate.</param>
        public Vector3[] Remodel(Vector3[] rest, bool isEye, bool isRefined = false)
        {
            var points = new Vector3[rest.Length];
            for (int i = 0; i < rest.Length; i++) points[i] = rest[i].y > NeckLine ? Remodel(rest[i], isEye, isRefined) : isRefined ? Flatten(rest[i]) : rest[i];
            return points;
        }

        // Hauteurs du modèle au repos : bouche 1,778, nez 1,808, yeux 1,853, sourcils 1,871.
        const float NeckLine = 1.6f, EyeLine = 1.852f, Jaw = 1.735f, NoseDepth = 0.085f;

        /// <summary>Le modèle a la poitrine d'un homme : la peau et les vêtements s'aplatissent ensemble, donc rien ne se traverse.</summary>
        Vector3 Flatten(Vector3 p)
        {
            float side = Mathf.Abs(p.x);
            if (p.z > 0f && side < 0.24f && p.y > 1.1f)
                p.z -= Mathf.Lerp(0.5f, 1f, this.face) * Mathf.Clamp01(p.z / 0.05f) * 0.024f * Bump(p.y - 1.45f, 0.075f) * Bump(side - 0.085f, 0.075f);
            return p;
        }

        /// <summary>
        /// Lumière d'une peau d'enfant : front, joues et menton s'éclairent comme des formes rondes, sans creux ni plis d'adulte.
        /// Le nez, la bouche et le tour des yeux gardent leur dessin.
        /// </summary>
        public static Vector3[] Soften(Vector3[] points, Vector3[] normals)
        {
            var result = (Vector3[])normals.Clone();
            for (int i = 0; i < result.Length; i++)
            {
                Vector3 p = points[i];
                if (p.y < 1.70f || p.z < 0f) continue;
                Vector3 round = p - new Vector3(0f, 1.84f, -0.01f);
                round.y *= 0.7f;
                float side = Mathf.Abs(p.x);
                float kept = Mathf.Max(0.75f * Bump(side, 0.02f) * Bump(p.y - 1.825f, 0.028f), 0.6f * Bump(side - 0.035f, 0.022f) * Bump(p.y - 1.853f, 0.014f));
                result[i] = Vector3.Slerp(result[i], round.normalized, 0.8f * Mathf.Clamp01(p.z / 0.03f) * Mathf.Clamp01((p.y - 1.70f) / 0.03f) * (1f - kept)).normalized;
            }
            return result;
        }

        /// <summary>Le cou d'un enfant est plus fin : le col se resserre d'autant, là où il ne suit pas déjà le cou.</summary>
        public Vector3[] FitCollar(BodyPart part, Vector3[] points)
        {
            var result = (Vector3[])points.Clone();
            int count = part.BoneIndices.Length / result.Length;
            for (int i = 0; i < result.Length; i++)
            {
                Vector3 p = result[i];
                if (p.y < 1.5f) continue;
                float carried = 0f;
                for (int k = i * count; k < (i + 1) * count; k++)
                {
                    string bone = part.Bones[part.BoneIndices[k]];
                    if (bone.StartsWith("Neck") || bone.StartsWith("Head")) carried += part.BoneWeights[k] / 255f;
                }
                float away = new Vector2(p.x, p.z - NeckDepth).magnitude;
                float by = 1f - CollarShare * (1f - neck.x) * (1f - Mathf.Clamp01(carried)) * Smooth(1.5f, 1.6f, p.y) * (1f - Smooth(0.09f, 0.16f, away));
                result[i] = new Vector3(p.x * by, p.y, NeckDepth + (p.z - NeckDepth) * by);
            }
            return result;
        }

        const float NeckDepth = -0.045f, CollarShare = 0.7f;

        Vector3 Remodel(Vector3 p, bool isEye, bool isRefined)
        {
            float face = isRefined ? Mathf.Max(this.face, 0.86f) : this.face;
            float low = Smooth(NeckLine, Jaw, p.y), front = Mathf.Clamp01((p.z + 0.03f) / 0.06f), side = Mathf.Abs(p.x), outward = p.x < 0f ? -1f : p.x > 0f ? 1f : 0f;
            // Largeur : joues pleines, mâchoire douce, tempes et crâne ronds.
            float x = p.x * (1f + face * low * (0.12f * Bump(p.y - 1.815f, 0.032f) - 0.11f * Bump(p.y - 1.752f, 0.03f))
                + 0.06f * face * Mathf.Sin(Mathf.PI * Mathf.Clamp01((p.y - EyeLine) / 0.13f)));
            // Hauteur : bas du visage plus court, front plus haut.
            float y = p.y + 0.016f * face * Smooth(1.875f, 1.945f, p.y), z = p.z;
            if (p.y < EyeLine) y += Mathf.Min(EyeLine - p.y, 0.115f) * 0.24f * face * low;
            // Profondeur : front bombé, nez court et peu saillant, pommettes d'un visage qui sourit.
            if (p.z > NoseDepth) z = NoseDepth + (p.z - NoseDepth) * (1f - 0.5f * face * Bump(p.x, 0.026f) * Bump(p.y - 1.818f, 0.026f));
            z += face * front * (0.011f * Bump(p.y - 1.91f, 0.035f) + 0.007f * Bump(side - 0.043f, 0.02f) * Bump(p.y - 1.808f, 0.02f));
            y += 0.005f * face * front * Bump(p.x, 0.024f) * Bump(p.y - 1.808f, 0.014f);
            // Yeux plus grands et un peu plus écartés.
            float across = side - 0.0345f, up = p.y - 1.853f, near = face * Bump(across, 0.03f) * Bump(up, 0.02f) * Bump(p.z - 0.06f, 0.05f);
            x += outward * near * (across * 0.3f + 0.0022f);
            y += up * near * (isEye ? 0.45f : 1.05f);
            // Sourcils relevés, en arc.
            y += smile * front * Bump(p.y - 1.874f, 0.012f) * (isRefined ? 0.0068f * Bump(side, 0.026f) + 0.0085f * Bump(side - 0.042f, 0.022f) : 0.0085f * Bump(side, 0.03f) + 0.0075f * Bump(side - 0.043f, 0.02f));
            // Léger sourire : les coins de la bouche montent et s'écartent.
            float corner = smile * front * Bump(side - 0.027f, 0.013f) * Bump(p.y - 1.779f, 0.011f);
            return new Vector3(x + outward * 0.004f * corner, y + 0.0095f * corner, z);
        }

        static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, (value - from) / (to - from));

        static float Bump(float distance, float width) => Mathf.Exp(-distance * distance / (width * width));
    }
}
