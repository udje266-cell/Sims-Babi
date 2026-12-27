using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le corps d'un enfant et d'un adolescent. Le squelette et les animations sont ceux des adultes, mais pas les proportions :
    /// tête plus grande, membres et buste plus courts, épaules étroites, et un visage remodelé (menton court, joues rondes, grands yeux).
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

        float face, back, inside, hips, head, leg, arm;
        Vector3 neck;

        /// <summary>Curseurs du visage et du corps, de 0 à 1, dans l'ordre de Wardrobe.Sliders.</summary>
        float[] sliders;

        /// <summary>Corpulence, de 0 à 1.</summary>
        public float Fatness;

        static readonly ChildBody Small = new ChildBody
        {
            Height = 118f, ModelHeight = 182.9f, Eyes = 0.904f, SeatLift = 0.18f, Fatness = 0.12f,
            face = 1f, back = 0.86f, inside = 0.84f, hips = 0.92f, head = 1.62f, leg = 0.86f, arm = 0.84f, neck = new Vector3(0.8f, 0.75f, 0.8f),
            sliders = new[] { 0.8f, 0.5f, 0.5f, 0.25f, 0.18f, 0.5f, 0.95f, 0.6f, 0.5f, 0.66f, 0.12f, 0.35f, 0.12f, 0.55f, 0.38f, 0.5f, 0f, 0.15f, 0.2f }
        };

        static readonly ChildBody Tall = new ChildBody
        {
            Height = 158f, ModelHeight = 202.5f, Eyes = 0.915f, SeatLift = 0.04f, Fatness = 0.06f,
            face = 0.42f, back = 0.95f, inside = 0.9f, hips = 0.96f, head = 1.2f, leg = 0.98f, arm = 0.95f, neck = new Vector3(0.88f, 1f, 0.88f),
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
        /// Remodèle la tête, au repos : le bas du visage raccourcit, les joues et le crâne s'arrondissent, le nez recule, les yeux grandissent.
        /// La peau, les yeux, les sourcils et les cheveux suivent la même règle, donc rien ne se décolle.
        /// </summary>
        public Vector3[] Remodel(Vector3[] rest)
        {
            var points = new Vector3[rest.Length];
            for (int i = 0; i < rest.Length; i++) points[i] = rest[i].y > NeckLine ? Remodel(rest[i]) : rest[i];
            return points;
        }

        const float NeckLine = 1.6f, EyeLine = 1.852f, Jaw = 1.735f, NoseDepth = 0.085f;

        Vector3 Remodel(Vector3 p)
        {
            float low = Mathf.SmoothStep(0f, 1f, (p.y - NeckLine) / (Jaw - NeckLine)), front = Mathf.Clamp01((p.z + 0.03f) / 0.06f), side = Mathf.Abs(p.x);
            float x = p.x * (1f + face * low * (0.1f * Bump(p.y - 1.812f, 0.03f) - 0.05f * Bump(p.y - 1.755f, 0.028f)))
                * (1f + 0.05f * face * Mathf.Sin(Mathf.PI * Mathf.Clamp01((p.y - EyeLine) / 0.13f)));
            float y = p.y, z = p.z;
            if (p.y < EyeLine) y += Mathf.Min(EyeLine - p.y, 0.115f) * 0.24f * face * low;
            if (p.z > NoseDepth) z = NoseDepth + (p.z - NoseDepth) * (1f - 0.42f * face * Bump(p.x, 0.028f) * Bump(p.y - 1.818f, 0.028f));
            z += 0.01f * face * Bump(p.y - 1.905f, 0.035f) * Mathf.Clamp01((p.z + 0.02f) / 0.06f);
            // L'œil du même côté, puis le coin de la bouche, un peu relevé.
            float across = side - 0.0345f, up = p.y - 1.848f, near = face * Bump(across, 0.03f) * Bump(up, 0.024f) * Bump(p.z - 0.052f, 0.05f);
            x += Mathf.Sign(p.x) * across * near * 0.3f;
            y += up * near * 0.62f + 0.008f * face * front * Bump(side - 0.026f, 0.01f) * Bump(p.y - 1.792f, 0.012f);
            return new Vector3(x, y, z);
        }

        static float Bump(float distance, float width) => Mathf.Exp(-distance * distance / (width * width));
    }
}
