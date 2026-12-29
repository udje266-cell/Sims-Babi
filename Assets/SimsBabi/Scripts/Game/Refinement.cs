using System.Collections.Generic;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Personnages « Stylized Premium », encore à l'essai : proportions naturelles, visage un peu stylisé, peau peinte et vrais plis.
    /// Tant que <see cref="IsOn"/> est faux, rien ne change dans le jeu. Images et reliefs : Outils/Uma/soin.py.
    /// </summary>
    public static class Refinement
    {
        public static bool IsOn;

        enum Kind { Cloth, Skin, Eye, Hair }

        // Teints adoucis : des bruns chauds, sans le rouge brique que donnait la photo.
        static readonly Color[] Skins =
        {
            new Color(0.35f, 0.315f, 0.305f), new Color(0.45f, 0.405f, 0.385f), new Color(0.57f, 0.52f, 0.49f), new Color(0.7f, 0.655f, 0.615f),
            new Color(0.84f, 0.8f, 0.76f), new Color(0.98f, 0.97f, 0.94f), new Color(1.1f, 1.17f, 1.2f)
        };

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        public static Color SkinTone(int skin) => Skins[skin % Skins.Length];
        public static string SkinTexture(int sex) => "Personnage/peau_soin_" + (sex == 0 ? "f" : "h");

        /// <summary>Vrai si ce vêtement a déjà sa version à vrais plis.</summary>
        public static bool Has(string cloth) => Resources.Load<Texture2D>("Textures/" + cloth + "_relief") != null;

        /// <summary>Une chemise porte un vrai col, posé par-dessus.</summary>
        public static bool HasCollar(string cloth) => cloth == "Personnage/h_haut_8";

        /// <summary>Tête moins grosse, jambes un peu plus longues ; épaules plus larges pour un homme, plus fines pour une femme.</summary>
        public static void Pose(int sex, Dictionary<string, Transform> bones)
        {
            bones["Head"].localScale *= sex == 0 ? 0.935f : 0.925f;
            foreach (string side in new[] { "Left", "Right" })
            {
                bones[side + "Leg"].localPosition *= 1.045f;
                bones[side + "Foot"].localPosition *= 1.045f;
                bones[side + "Arm"].localPosition *= sex == 0 ? 0.97f : 1.09f;
            }
        }

        /// <summary>Le corps de base est un peu épais au milieu : taille marquée, hanches d'homme plus étroites.</summary>
        public static void Shape(int sex, Dictionary<int, float> strengths)
        {
            // Numéros des formes : FORMES dans Outils/Uma/fabrique.py.
            const int fullLips = 5, belly = 7, muscles = 8, hips = 9;
            Add(strengths, belly, sex == 0 ? -0.16f : -0.2f);
            Add(strengths, muscles, sex == 0 ? -0.12f : 0.3f);
            Add(strengths, hips, sex == 0 ? 0.3f : -0.75f);
            // Le nez et les traits choisis par le joueur ne changent pas.
            Add(strengths, fullLips, 0.15f);
        }

        static void Add(Dictionary<int, float> strengths, int shape, float amount)
        {
            strengths.TryGetValue(shape, out float before);
            strengths[shape] = before + amount;
        }

        /// <summary>Un visage détendu : le coin des lèvres et les pommettes montent à peine. Hauteurs du modèle au repos.</summary>
        public static Vector3[] Smile(Vector3[] positions)
        {
            var result = (Vector3[])positions.Clone();
            for (int i = 0; i < result.Length; i++)
            {
                Vector3 p = result[i];
                if (p.y < 1.7f || p.z < 0.02f) continue;
                float side = Mathf.Abs(p.x);
                float corner = Bell(side - 0.027f, 0.011f) * Bell(p.y - 1.778f, 0.012f), cheek = Bell(side - 0.04f, 0.016f) * Bell(p.y - 1.812f, 0.018f);
                result[i] = p + new Vector3(Mathf.Sign(p.x) * 0.0022f * corner, 0.0042f * corner + 0.0022f * cheek, 0.0018f * cheek - 0.001f * corner);
            }
            return result;
        }

        static float Bell(float distance, float width) => Mathf.Exp(-distance * distance / (width * width));

        public static Material Skin(Color color, string texture) => Of(Kind.Skin, color, texture);
        public static Material Eye(string texture) => Of(Kind.Eye, Color.white, texture);

        public static Material Hair(Color color, string texture, float cutoff)
        {
            Material material = Of(Kind.Hair, color, texture);
            material.SetFloat("_Cutoff", cutoff);
            material.SetFloat("_Cull", 0f);
            return material;
        }

        public static Material Cloth(Color color, string texture) => Of(Kind.Cloth, color, texture);

        static Material Of(Kind kind, Color color, string texture)
        {
            string key = $"{kind}{color}{texture}";
            if (Materials.TryGetValue(key, out Material material) && material != null) return material;
            bool isFolded = kind == Kind.Cloth && Has(texture);
            material = new Material(Shader.Find("SimsBabi/Personnage")) { color = color, mainTexture = Resources.Load<Texture2D>("Textures/" + texture + (isFolded ? "_soin" : "")) };
            material.SetFloat("_Kind", (int)kind);
            if (isFolded)
            {
                material.SetTexture("_Relief", Resources.Load<Texture2D>("Textures/" + texture + "_relief"));
                material.SetFloat("_Fold", 1f);
            }
            Materials[key] = material;
            return material;
        }
    }
}
