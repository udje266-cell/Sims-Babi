using System;
using System.Collections.Generic;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>La gamme de véhicules et leurs couleurs, lues dans Resources/vehicules.txt.</summary>
    public static class Fleet
    {
        public sealed class Finish
        {
            public string Name;
            public Color Color;
        }

        public sealed class Vehicle
        {
            public string Id, Brand, Name, Kind;
            public Finish[] Colors;
        }

        static readonly Dictionary<string, Vehicle> vehicles = new Dictionary<string, Vehicle>();
        // Nom de rue (« voiture », « taxi »…) -> modèles possibles.
        static readonly Dictionary<string, List<string>> street = new Dictionary<string, List<string>>();

        public static IReadOnlyDictionary<string, Vehicle> Vehicles
        {
            get
            {
                if (vehicles.Count == 0) Read(Resources.Load<TextAsset>("vehicules").text);
                return vehicles;
            }
        }

        /// <summary>Remplace un nom de rue par un vrai modèle et sa peinture. Tirés de l'emplacement : variés, mais
        /// les mêmes sur tous les téléphones. Rend null si ce n'est pas un véhicule de la gamme.</summary>
        public static Color? Resolve(ref string model, Vector3 position)
        {
            int pick = Mathf.RoundToInt(position.x * 7f + position.z * 13f) & 0xffff;
            if (Vehicles.Count > 0 && street.TryGetValue(model, out List<string> choices)) model = choices[pick % choices.Count];
            if (!Vehicles.TryGetValue(model, out Vehicle vehicle)) return null;
            // Les taxis partagent un modèle : seule leur livrée change.
            if (vehicle.Kind == "taxi") model = vehicle.Brand;
            return vehicle.Colors[pick / 5 % vehicle.Colors.Length].Color;
        }

        static void Read(string text)
        {
            foreach (string line in text.Split('\n'))
            {
                string[] cells = line.Trim().Split(';');
                if (cells.Length < 6 || line[0] == '#') continue;
                var vehicle = new Vehicle { Id = cells[0], Brand = cells[1], Name = cells[2], Kind = cells[3], Colors = Array.ConvertAll(cells[5].Split(','), ReadFinish) };
                vehicles.Add(vehicle.Id, vehicle);
                foreach (string name in cells[4].Split(','))
                {
                    if (name == "") continue;
                    if (!street.TryGetValue(name, out List<string> models)) street.Add(name, models = new List<string>());
                    models.Add(vehicle.Id);
                }
            }
        }

        static Finish ReadFinish(string cell)
        {
            string[] parts = cell.Split('=');
            int code = Convert.ToInt32(parts[1], 16);
            return new Finish { Name = parts[0], Color = new Color((code >> 16) / 255f, (code >> 8 & 255) / 255f, (code & 255) / 255f) };
        }
    }
}
