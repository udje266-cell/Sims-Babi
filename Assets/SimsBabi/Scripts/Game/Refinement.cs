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

        static readonly Dictionary<string, bool> Redone = new Dictionary<string, bool>();
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        public const string HairSheet = "Personnage/poils_soin";
        public static string SkinTexture(int sex) => "Personnage/peau_soin_" + (sex == 0 ? "f" : "h");

        /// <summary>Morceau refait pour ce style s'il existe (mains, afros), sinon celui du jeu. Le teint, les traits et la corpulence restent ceux du joueur.</summary>
        public static BodyPart Part(string name)
        {
            string refined = "soin/" + name;
            if (!Redone.TryGetValue(refined, out bool exists)) Redone.Add(refined, exists = Resources.Load<TextAsset>("Personnage/" + refined) != null);
            return BodyPart.Load(exists ? refined : name);
        }

        /// <summary>Vrai si ce vêtement a déjà sa version à vrais plis.</summary>
        public static bool Has(string cloth) => Resources.Load<Texture2D>("Textures/" + cloth + "_relief") != null;

        /// <summary>Une chemise porte un vrai col, posé par-dessus.</summary>
        public static bool HasCollar(string cloth) => cloth == "Personnage/h_haut_8";

        /// <summary>Tête moins grosse, jambes un peu plus longues ; épaules un peu plus larges pour un homme, plus fines pour une femme.</summary>
        public static void Pose(int sex, Dictionary<string, Transform> bones)
        {
            bones["Head"].localScale *= sex == 0 ? 0.935f : 0.925f;
            foreach (string side in new[] { "Left", "Right" })
            {
                bones[side + "Leg"].localPosition *= 1.045f;
                bones[side + "Foot"].localPosition *= 1.045f;
                bones[side + "Arm"].localPosition *= sex == 0 ? 0.97f : 1.06f;
            }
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
                result[i] = p + new Vector3(Mathf.Sign(p.x) * 0.001f * corner, 0.0018f * corner + 0.0012f * cheek, 0.001f * cheek - 0.0005f * corner);
            }
            return result;
        }

        static float Bell(float distance, float width) => Mathf.Exp(-distance * distance / (width * width));

        public static Material Skin(Color color, string texture)
        {
            Material material = Of(Kind.Skin, color, texture);
            // La tête et le cou ne se touchent pas partout au point près : par la fente, on voit la peau d'en face et non le ciel.
            material.SetFloat("_Cull", 0f);
            return material;
        }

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
