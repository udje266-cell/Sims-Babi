using System.Collections.Generic;
using System.Globalization;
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

        public const string HairSheet = "Personnage/poils_soin", AccessorySheet = "Personnage/accessoires";

        /// <summary>Accessoires portés pendant l'essai (lunettes, bijoux, montre). Vide dans le jeu : un joueur n'a pas encore de quoi les enregistrer.</summary>
        public static byte[] TrialAccessories = new byte[0];
        public static string SkinTexture(int sex) => "Personnage/peau_soin_" + (sex == 0 ? "f" : "h");

        /// <summary>Morceau refait pour ce style s'il existe (mains, afros), sinon celui du jeu. Le teint, les traits et la corpulence restent ceux du joueur.</summary>
        public static BodyPart Part(string name)
        {
            string refined = "soin/" + name;
            if (!Redone.TryGetValue(refined, out bool exists)) Redone.Add(refined, exists = Resources.Load<TextAsset>("Personnage/" + refined) != null);
            return BodyPart.Load(exists ? refined : name);
        }

        /// <summary>La coiffure vue de très loin : une enveloppe pleine. Faux pour les sourcils et les barbes, qui ne se voient plus.</summary>
        public static bool TryShell(ref BodyPart hair)
        {
            string shell = "soin/coque/" + hair.Name;
            if (!Redone.TryGetValue(shell, out bool exists)) Redone.Add(shell, exists = Resources.Load<TextAsset>("Personnage/" + shell) != null);
            if (exists) hair = BodyPart.Load(shell);
            // Une coiffure sans enveloppe garde sa version de loin : personne ne devient chauve.
            return exists || !(hair.Name.StartsWith("Eyebrows") || hair.Name.StartsWith("Beard") || hair.Name.StartsWith("Mustache"));
        }

        /// <summary>Un morceau d'une tenue composée : veste, chemise dessous, col, cravate.</summary>
        public struct Piece
        {
            public string Part, Texture;
            /// <summary>Vrai si le joueur choisit la couleur ; sinon <see cref="Color"/> est fixe.</summary>
            public bool IsPlayerColor;
            public Color Color;
        }

        static Dictionary<string, Piece[]> outfits;
        static readonly Dictionary<string, float> Sheens = new Dictionary<string, float>();

        /// <summary>
        /// Les tenues en plusieurs morceaux de ce style, lues dans Personnage/soin/tenues.txt (écrit par Outils/Uma/tailleur.py).
        /// Un numéro au-delà du catalogue est une variante nouvelle, que personne ne peut encore choisir dans le jeu.
        /// </summary>
        /// <param name="list">haut_f, haut_h, chaussures_f, coiffure, accessoire…</param>
        public static bool TryOutfit(string list, byte index, out Piece[] pieces)
        {
            if (outfits == null) ReadOutfits();
            return outfits.TryGetValue(list + index, out pieces);
        }

        static void ReadOutfits()
        {
            outfits = new Dictionary<string, Piece[]>();
            var file = Resources.Load<TextAsset>("Personnage/soin/tenues");
            if (file == null) return;
            foreach (string line in file.text.Split('\n'))
            {
                string[] f = line.Trim().Split('|');
                if (f[0] == "eclat") Sheens[f[1]] = float.Parse(f[2], CultureInfo.InvariantCulture);
                if (f[0] != "tenue") continue;
                var pieces = new Piece[f.Length - 4];
                for (int i = 0; i < pieces.Length; i++)
                {
                    string[] part = f[i + 4].Split(';');
                    pieces[i] = new Piece { Part = part[0], Texture = "Personnage/" + part[1], IsPlayerColor = part[2] == "*", Color = Color.white };
                    if (part[2].StartsWith("#")) ColorUtility.TryParseHtmlString(part[2], out pieces[i].Color);
                }
                outfits[f[1] + f[2]] = pieces;
            }
        }

        /// <summary>Le vêtement du jeu dont une veste retaillée reprend la place : il dit ce qui est caché dessous.</summary>
        public static string CoverNameOf(string part, bool isMan) => part.StartsWith("veste_") ? isMan ? "male_jacket_hive" : "jacket_hive.001" : part;

        /// <summary>Un boubou, une tunique ou une camisole tombe par-dessus le bas. Hauteur, au repos, à partir de laquelle ce bas ne se voit plus ; 0 si rien n'est caché.</summary>
        public static float HidesBottomAbove(string top, string part)
        {
            if (!part.Contains("pants") && !part.Contains("shorts") && !part.StartsWith("jupe") && !part.StartsWith("tights")) return 0f;
            return top == "boubou" ? 0.45f : top == "pan" ? 0.58f : top == "volants" ? 1.13f : 0f;
        }

        /// <summary>Vrai si ce vêtement a déjà sa version à vrais plis.</summary>
        public static bool Has(string cloth) => Resources.Load<Texture2D>("Textures/" + cloth + "_relief") != null;

        /// <summary>Une chemise, un polo ou un chemisier porte un vrai col, posé par-dessus.</summary>
        public static bool HasCollar(string cloth) => cloth == "Personnage/h_haut_8" || cloth == "Personnage/h_haut_9" || cloth == "Personnage/f_haut_9";

        /// <summary>Tête moins grosse, jambes un peu plus longues ; épaules un peu plus larges pour un homme, plus fines pour une femme.</summary>
        /// <returns>De combien descendre le corps une fois assis, pour que les pieds touchent encore le sol.</returns>
        public static float Pose(int sex, Dictionary<string, Transform> bones)
        {
            float shin = bones["LeftFoot"].localPosition.magnitude * bones["LeftLeg"].lossyScale.y / bones["Position"].parent.lossyScale.y;
            bones["Head"].localScale *= sex == 0 ? 0.935f : 0.925f;
            foreach (string side in new[] { "Left", "Right" })
            {
                bones[side + "Leg"].localPosition *= 1.045f;
                bones[side + "Foot"].localPosition *= 1.045f;
                bones[side + "Arm"].localPosition *= sex == 0 ? 0.97f : 1.06f;
            }
            // Jambes plus longues, tête plus petite : au total 1,2 % de trop. On garde la taille choisie par le joueur.
            bones["Position"].localScale *= 1f / 1.012f;
            return shin * 0.045f;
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
                // Chaque étoffe a son éclat : le satin brille, la laine et le molleton non.
                if (outfits == null) ReadOutfits();
                if (Sheens.TryGetValue(texture.Substring(texture.LastIndexOf('/') + 1), out float sheen)) material.SetFloat("_Sheen", sheen);
                // Une veste ouverte laisse voir l'envers du tissu.
                if (texture.Contains("_v_")) material.SetFloat("_Cull", 0f);
            }
            Materials[key] = material;
            return material;
        }
    }
}
