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
    }

    /// <summary>Lit Resources/grandes_surfaces.txt, le même fichier pour le téléphone et le serveur.</summary>
    public static class StoreLooks
    {
        static readonly Dictionary<string, StoreLook> Brands = new Dictionary<string, StoreLook>(), Addresses = new Dictionary<string, StoreLook>();

        public static IEnumerable<StoreLook> All
        {
            get
            {
                foreach (StoreLook look in Brands.Values) yield return look;
                foreach (StoreLook look in Addresses.Values) yield return look;
            }
        }

        public static void Load(string text)
        {
            Brands.Clear();
            Addresses.Clear();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] part = line.Split(';');
                float Number(int i) => float.Parse(part[i], CultureInfo.InvariantCulture);
                var look = new StoreLook { Model = part[2], Name = part[3], Width = Number(4), Depth = Number(5), Height = Number(6), Parking = part[7] };
                switch (part[0])
                {
                    case "enseigne": Brands.Add(part[1], look); break;
                    case "adresse": Addresses.Add(part[1], look); break;
                    default: throw new FormatException("grandes_surfaces.txt : " + line);
                }
            }
        }

        /// <summary>L'allure d'un magasin du relevé, d'après son enseigne (champ k) et son nom exact (champ n) ; null s'il n'en a pas.</summary>
        public static StoreLook Of(string brand, string name)
        {
            if (name != null && Addresses.TryGetValue(name, out StoreLook look) || brand != null && Brands.TryGetValue(brand, out look)) return look;
            return null;
        }
    }
}
