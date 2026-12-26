using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Apparence d'un habitant : quatre indices dans les listes ci-dessous.</summary>
    public struct Look
    {
        public int Outfit, Skin, Hair, Shirt;

        public static readonly string[] Outfits =
            { "femme_robe", "femme_jean", "femme_debardeur", "homme_tshirt", "homme_chemise", "homme_manches" };
        public static readonly string[] OutfitNames =
            { "Robe", "Jean et tee-shirt", "Débardeur", "Tee-shirt et short", "Chemise ouverte", "Manches longues" };

        public static readonly Color[] Skins =
        {
            new Color(0.36f, 0.22f, 0.15f), new Color(0.27f, 0.16f, 0.11f), new Color(0.46f, 0.3f, 0.2f),
            new Color(0.57f, 0.38f, 0.26f), new Color(0.7f, 0.5f, 0.36f),
        };
        public static readonly Color[] Hairs =
        {
            new Color(0.07f, 0.055f, 0.05f), new Color(0.2f, 0.12f, 0.08f), new Color(0.42f, 0.17f, 0.1f), new Color(0.55f, 0.53f, 0.52f),
        };
        public static readonly Color[] Shirts =
        {
            new Color(0.93f, 0.47f, 0.1f), new Color(0.1f, 0.5f, 0.38f), new Color(0.95f, 0.93f, 0.88f), new Color(0.15f, 0.35f, 0.7f),
            new Color(0.8f, 0.17f, 0.25f), new Color(0.95f, 0.77f, 0.2f), new Color(0.5f, 0.24f, 0.55f),
        };

        /// <summary>Apparence stable pour un voisin, d'après son prénom.</summary>
        public static Look ForNeighbour(string name)
        {
            bool woman = name == "Aya" || name == "Adjoua" || name == "Fatou";
            int seed = 0;
            foreach (char c in name) seed += c;
            return new Look { Outfit = (woman ? 0 : 3) + seed % 3, Skin = seed % 4, Hair = 0, Shirt = seed % Shirts.Length };
        }

        public PlayerLook ToNetwork() =>
            new PlayerLook { Outfit = (byte)Outfit, Skin = (byte)Skin, Hair = (byte)Hair, Shirt = (byte)Shirt };

        /// <summary>Les valeurs viennent d'un autre joueur : on les ramène dans les listes connues.</summary>
        public static Look From(PlayerLook look) => new Look
        {
            Outfit = look.Outfit % Outfits.Length, Skin = look.Skin % Skins.Length,
            Hair = look.Hair % Hairs.Length, Shirt = look.Shirt % Shirts.Length
        };

        /// <summary>Crée le personnage, l'habille et le renvoie avec son lecteur d'animations.</summary>
        public ClipPlayer Create(Transform parent, Shapes shapes)
        {
            string model = Outfits[Outfit];
            GameObject body = shapes.AddModel(parent, model, Vector3.zero);
            foreach (Renderer part in body.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Color? color = ColorOf(materials[i].name);
                    if (color.HasValue) materials[i] = new Material(materials[i]) { color = color.Value };
                }
                part.sharedMaterials = materials;
            }
            return new ClipPlayer(body, "Modeles/" + model);
        }

        Color? ColorOf(string material)
        {
            switch (material)
            {
                case "Skin": return Skins[Skin];
                case "Hair":
                case "Hair2":
                case "HairBase":
                case "Eyebrows": return Hairs[Hair];
                case "Shirt":
                case "Dress": return Shirts[Shirt];
                case "Shirt2": return new Color(0.94f, 0.93f, 0.9f);
                case "Pants": return new Color(0.2f, 0.26f, 0.4f);
                default: return null;
            }
        }
    }
}
