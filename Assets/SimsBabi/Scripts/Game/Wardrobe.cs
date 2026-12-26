using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Ce qu'on peut choisir pour un personnage, lu dans Personnage/catalogue.txt (écrit par Outils/Uma).</summary>
    public static class Wardrobe
    {
        /// <summary>Coiffure, barbe, sourcils, vêtement ou chaussures.</summary>
        public sealed class Item
        {
            public string Name;
            /// <summary>Morceaux à charger dans Resources/Personnage ; aucun pour « rasé » ou « pieds nus ».</summary>
            public string[] Parts;
            public string Texture;
            /// <summary>Faux pour un tissu à motifs, dont la couleur est fixe.</summary>
            public bool CanTint;
            /// <summary>Vrai pour une robe : elle remplace aussi le bas.</summary>
            public bool CoversLegs;
            /// <summary>Image du choix, dans Resources/Objets.</summary>
            public string Picture;
        }

        /// <summary>Curseur du visage ou du corps.</summary>
        public sealed class Slider
        {
            public string Group, Name;
        }

        public static readonly List<Color> Skins = new List<Color>(), HairColors = new List<Color>(), Fabrics = new List<Color>();
        public static readonly List<Item> Hairs = new List<Item>(), Beards = new List<Item>(), Brows = new List<Item>(), Eyes = new List<Item>();
        public static readonly List<Slider> Sliders = new List<Slider>();
        static readonly List<Item>[] tops = { new List<Item>(), new List<Item>() }, bottoms = { new List<Item>(), new List<Item>() },
            shoes = { new List<Item>(), new List<Item>() };

        /// <param name="sex">0 = femme, 1 = homme, comme dans PlayerLook.</param>
        public static List<Item> Tops(int sex) => tops[sex];
        public static List<Item> Bottoms(int sex) => bottoms[sex];
        public static List<Item> Shoes(int sex) => shoes[sex];

        static Wardrobe()
        {
            foreach (string line in Resources.Load<TextAsset>("Personnage/catalogue").text.Split('\n'))
            {
                string[] f = line.Trim().Split('|');
                switch (f[0])
                {
                    case "teint": Skins.Add(ReadColor(f[1])); break;
                    case "poil": HairColors.Add(ReadColor(f[1])); break;
                    case "tissu": Fabrics.Add(ReadColor(f[1])); break;
                    case "curseur": Sliders.Add(new Slider { Group = f[1], Name = f[2] }); break;
                    case "yeux": Eyes.Add(ReadItem(f)); break;
                    case "coiffure": Hairs.Add(ReadItem(f)); break;
                    case "barbe": Beards.Add(ReadItem(f)); break;
                    case "sourcils": Brows.Add(ReadItem(f)); break;
                    case "haut_f": tops[0].Add(ReadItem(f)); break;
                    case "haut_h": tops[1].Add(ReadItem(f)); break;
                    case "bas_f": bottoms[0].Add(ReadItem(f)); break;
                    case "bas_h": bottoms[1].Add(ReadItem(f)); break;
                    case "chaussures_f": shoes[0].Add(ReadItem(f)); break;
                    case "chaussures_h": shoes[1].Add(ReadItem(f)); break;
                }
            }
        }

        // Colonnes : liste | nom | morceaux | texture | teintable | robe | image
        static Item ReadItem(string[] f) => new Item
        {
            Name = f[1], Parts = f[2].Length == 0 ? new string[0] : f[2].Split(','), Texture = f[3],
            CanTint = f[4] == "1", CoversLegs = f[5] == "1", Picture = f[6]
        };

        static Color ReadColor(string text)
        {
            string[] c = text.Split(' ');
            return new Color(Number(c[0]), Number(c[1]), Number(c[2]));
        }

        static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    }
}
