using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les pièces des bâtiments d'entreprise, modelées dans Blender (Outils/blender/kit.py) et rangées dans un seul fichier, Resources/Kit/batiments.bytes.</summary>
    public static class Kit
    {
        /// <summary>Une matière : sa couleur, et ce qu'elle a de verre, de métal et de lumière la nuit.</summary>
        public readonly struct Role
        {
            public readonly int Color;
            public readonly Color Matter;
            public Role(int color, Color matter) { Color = color; Matter = matter; }
        }

        /// <summary>Une pièce. Chaque point porte son rôle (une matière) et son ombre, calculée dans Blender : 0 au fond d'un creux, 1 en plein jour.</summary>
        public sealed class Module
        {
            public Vector3[] Places, Normals;
            public byte[] Roles, Shades;
            public int[] Triangles;
        }

        /// <summary>Les premiers rôles prennent les couleurs du bâtiment.</summary>
        public const int Main = 0, Deep = 1, Pale = 2, Trim = 3, Accent = 4, AccentDeep = 5, AccentPale = 6, Glass = 7;

        static readonly Dictionary<string, Module> modules = new Dictionary<string, Module>();
        static Role[] roles;

        public static IReadOnlyList<Role> Roles { get { Read(); return roles; } }
        public static IReadOnlyDictionary<string, Module> Modules { get { Read(); return modules; } }

        static void Read()
        {
            if (roles != null) return;
            TextAsset file = Resources.Load<TextAsset>("Kit/batiments");
            byte[] data = file.bytes;
            Resources.UnloadAsset(file);
            int at = 4;
            int Short() { int value = data[at] | data[at + 1] << 8; at += 2; return value; }
            float Signed() => (short)Short() * 0.001f;

            var found = new Role[Short()];
            for (int i = 0; i < found.Length; i++, at += 6)
                found[i] = new Role(data[at] << 16 | data[at + 1] << 8 | data[at + 2], new Color(data[at + 3] / 255f, data[at + 4] / 255f, data[at + 5] / 255f));
            for (int left = Short(); left > 0; left--)
            {
                int length = data[at];
                string name = Encoding.ASCII.GetString(data, at + 1, length);
                at += 1 + length + 12;
                int points = Short(), triangles = BitConverter.ToInt32(data, at);
                at += 4;
                var module = new Module { Places = new Vector3[points], Normals = new Vector3[points], Roles = new byte[points], Shades = new byte[points], Triangles = new int[3 * triangles] };
                for (int i = 0; i < points; i++) module.Places[i] = new Vector3(Signed(), Signed(), Signed());
                for (int i = 0; i < points; i++, at += 3) module.Normals[i] = new Vector3((sbyte)data[at] / 127f, (sbyte)data[at + 1] / 127f, (sbyte)data[at + 2] / 127f);
                Array.Copy(data, at, module.Roles, 0, points);
                Array.Copy(data, at + points, module.Shades, 0, points);
                at += 2 * points;
                for (int i = 0; i < module.Triangles.Length; i++) module.Triangles[i] = Short();
                modules[name] = module;
            }
            roles = found;
        }
    }

    /// <summary>
    /// Toutes les couleurs des bâtiments dans une seule image : une colonne par couleur, de l'ombre en bas à la pleine lumière en haut.
    /// Un bâtiment entier, quelles que soient ses couleurs, se dessine ainsi en un seul appel.
    /// </summary>
    public sealed class PaintChart
    {
        const int Columns = 512, Rows = 8;
        readonly Dictionary<(int, Color), int> known = new Dictionary<(int, Color), int>();
        readonly Color[] colors = new Color[Columns * Rows], matters = new Color[Columns];
        readonly Texture2D colorChart = new Texture2D(Columns, Rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        readonly Texture2D matterChart = new Texture2D(Columns, 1, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        bool isStale;

        public Material Plain { get; }
        public Material Premium { get; private set; }

        public PaintChart(Material plain)
        {
            Plain = new Material(plain) { color = Color.white, mainTexture = colorChart };
        }

        /// <summary>La matière riche des beaux quartiers : les vitres y reflètent le ciel et s'allument la nuit.</summary>
        public Material GetPremium()
        {
            if (Premium == null)
            {
                Premium = new Material(Resources.Load<Material>("Materiaux/Facade")) { color = Color.white, mainTexture = colorChart };
                Premium.SetTexture("_Matter", matterChart);
            }
            return Premium;
        }

        /// <summary>Où lire cette couleur, dans la largeur de l'image.</summary>
        public float ColumnOf(int color, Color matter)
        {
            if (!known.TryGetValue((color, matter), out int column))
            {
                column = known.Count;
                if (column >= Columns)
                {
                    // Plus de place : la plus proche fera l'affaire.
                    int best = int.MaxValue;
                    foreach (KeyValuePair<(int Paint, Color), int> pair in known)
                    {
                        int gap = System.Math.Abs((pair.Key.Paint >> 16 & 255) - (color >> 16 & 255)) + System.Math.Abs((pair.Key.Paint >> 8 & 255) - (color >> 8 & 255)) + System.Math.Abs((pair.Key.Paint & 255) - (color & 255));
                        if (gap >= best) continue;
                        best = gap;
                        column = pair.Value;
                    }
                    return (column + 0.5f) / Columns;
                }
                known.Add((color, matter), column);
                Color full = PremisesView.ColorOf(color);
                for (int row = 0; row < Rows; row++)
                {
                    // L'ombre est un peu chaude : la lumière y arrive après avoir touché le sol.
                    float shade = row / (Rows - 1f);
                    colors[row * Columns + column] = new Color(full.r * Mathf.Min(1f, shade * 1.03f), full.g * shade, full.b * shade * (0.94f + 0.06f * shade));
                }
                matters[column] = matter;
                isStale = true;
            }
            return (column + 0.5f) / Columns;
        }

        public static float RowOf(byte shade) => (shade / 255f * (Rows - 1) + 0.5f) / Rows;
        public const float FullLight = (Rows - 0.5f) / Rows;

        /// <summary>Après avoir demandé de nouvelles couleurs.</summary>
        public void Refresh()
        {
            if (!isStale) return;
            isStale = false;
            colorChart.SetPixels(colors);
            colorChart.Apply(false);
            matterChart.SetPixels(matters);
            matterChart.Apply(false);
        }
    }
}
