using System;
using System.Collections.Generic;
using System.Globalization;

namespace SimsBabi.Core.Online
{
    /// <summary>L'allure d'un vrai supermarché ou centre dans le jeu : son modèle, son nom inventé, sa taille en mètres.</summary>
    public sealed class StoreLook
    {
        public string Model, Name;
        public float Width, Depth, Height;

        /// <summary>Le modèle de parking à poser devant la façade ; vide pour une supérette.</summary>
        public string Parking;

        /// <summary>Décalage de la porte par rapport au milieu de la façade.</summary>
        public float Door;
    }

    /// <summary>Lit Resources/grandes_surfaces.txt, le même fichier pour le téléphone et le serveur.</summary>
    public static class StoreLooks
    {
        static readonly Dictionary<string, StoreLook> Known = new Dictionary<string, StoreLook>();

        public static IEnumerable<StoreLook> All => Known.Values;

        public static void Load(string text)
        {
            Known.Clear();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] part = line.Split(';');
                float Number(int i) => float.Parse(part[i], CultureInfo.InvariantCulture);
                Known.Add(part[0], new StoreLook { Model = part[1], Name = part[2], Width = Number(3), Depth = Number(4), Height = Number(5), Parking = part[6], Door = part.Length > 7 ? Number(7) : 0f });
            }
        }

        /// <summary>L'allure d'un magasin d'après sa clé, ou null. Les vrais noms restent dans Outils/grandes_surfaces.txt.</summary>
        public static StoreLook Of(string key) => key != null && Known.TryGetValue(key, out StoreLook look) ? look : null;
    }
}
