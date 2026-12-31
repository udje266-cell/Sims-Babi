using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Rayons de la boutique, pièce par pièce.</summary>
    public enum Department : byte { Living, Bedroom, Kids, Kitchen, Dining, Bathroom, Laundry, Office, Decor, Light, Climate, Leisure, Garden }

    /// <summary>Une couleur de meuble. L'identifiant est aussi le nom de la matière dans les modèles.</summary>
    public sealed class Shade
    {
        public readonly string Id, Name;

        /// <summary>« #RRVVBB ».</summary>
        public readonly string Hex;

        Shade(string id, string name, string hex)
        {
            Id = id;
            Name = name;
            Hex = hex;
        }

        static readonly Shade
            Jean = new Shade("jean", "Bleu jean", "#4A6B96"), Emerald = new Shade("emeraude", "Émeraude", "#1F6E59"), Orange = new Shade("orange", "Orange", "#EB7A2E"),
            Yellow = new Shade("jaune", "Moutarde", "#F0B93A"), Grey = new Shade("gris", "Gris", "#8C929B"), Linen = new Shade("lin", "Lin", "#D9CDBB"), Black = new Shade("noir", "Noir", "#1C1E24"),
            Pink = new Shade("rose", "Rose", "#E58FA8"), Burgundy = new Shade("rubis", "Bordeaux", "#8E2F3A"), Purple = new Shade("violet", "Violet", "#7B4BD0"), White = new Shade("blanc", "Blanc", "#FAFAF7"),
            Night = new Shade("nuit", "Bleu nuit", "#2B3D5E"), Brick = new Shade("brique", "Terracotta", "#A5533A"), Earth = new Shade("terre", "Terre", "#4A3324"), Blue = new Shade("ciel", "Bleu", "#2F6FB3"),
            Red = new Shade("rouge", "Rouge", "#C8372F"), Green = new Shade("feuille", "Vert", "#5FA852"), Neon = new Shade("neon", "Turquoise", "#39D5F2"), Lagoon = new Shade("lagune", "Lagune", "#1F4E86"),
            Cream = new Shade("cuir", "Cuir crème", "#EADFCF"), Cognac = new Shade("cognac", "Cognac", "#A9683E"), Brown = new Shade("marron", "Marron", "#7A4A2C"),
            Oak = new Shade("chene", "Chêne", "#BD8F5F"), Walnut = new Shade("noyer", "Noyer", "#64402A"), Mahogany = new Shade("acajou", "Acajou", "#7C3B22"), Wicker = new Shade("osier", "Osier", "#C9985A"),
            Steel = new Shade("inox", "Inox", "#BFC6CC"), Graphite = new Shade("graphite", "Graphite", "#3A3E47"), Brass = new Shade("laiton", "Doré", "#D6AC50"), Marble = new Shade("marbre", "Marbre blanc", "#F3F1ED"),
            Carpet = new Shade("carpet", "Orange", "#ED8034"), Wood = new Shade("wood", "Bois clair", "#AC7B51");

        static readonly Shade[] Every =
        {
            Jean, Emerald, Orange, Yellow, Grey, Linen, Black, Pink, Burgundy, Purple, White, Night, Brick, Earth, Blue, Red, Green, Neon, Lagoon, Cream, Cognac, Brown,
            Oak, Walnut, Mahogany, Wicker, Steel, Graphite, Brass, Marble, Carpet, Wood
        };

        public static readonly Shade[] Fabrics = { Linen, Grey, Jean, Emerald, Brick, Yellow, Pink, Burgundy, Black };
        public static readonly Shade[] Leathers = { Cream, Cognac, Brown, Burgundy, Emerald, Black };
        public static readonly Shade[] Woods = { Oak, Walnut, Mahogany, White, Black };
        public static readonly Shade[] Metals = { White, Steel, Graphite, Red, Night };
        public static readonly Shade[] Colors = { White, Black, Orange, Blue, Emerald, Red, Purple, Brass };
        public static readonly Shade[] Stones = { Marble, Black, Emerald, Burgundy, Night };

        public static Shade Of(string id)
        {
            foreach (Shade shade in Every)
                if (shade.Id == id) return shade;
            throw new KeyNotFoundException($"Couleur inconnue : {id}");
        }
    }

    public static class HomeStore
    {
        static readonly string[] Names = { "Salon", "Chambre", "Enfants", "Cuisine", "Salle à manger", "Salle de bain", "Buanderie", "Bureau", "Décoration", "Éclairage", "Fraîcheur", "Loisirs", "Jardin" };

        public const int DepartmentCount = 13;

        /// <summary>Les rayons montrés au joueur. Celui des enfants attend leur retour (voir Family.IsShown).</summary>
        public static List<Department> Shown
        {
            get
            {
                var list = new List<Department>();
                for (int i = 0; i < DepartmentCount; i++)
                    if (Family.IsShown || i != (int)Department.Kids) list.Add((Department)i);
                return list;
            }
        }

        public static string NameOf(Department department) => Names[(int)department];

        /// <summary>Les articles d'un rayon, famille après famille, du moins cher au plus cher.</summary>
        public static List<FurnitureDefinition> In(Department department)
        {
            List<string> groups = GroupsOf(department);
            var items = new List<FurnitureDefinition>();
            foreach (FurnitureDefinition item in FurnitureCatalog.All)
                if (item.Department == department) items.Add(item);
            items.Sort((a, b) => a.Group == b.Group ? a.Price.CompareTo(b.Price) : groups.IndexOf(a.Group).CompareTo(groups.IndexOf(b.Group)));
            return items;
        }

        public static List<string> GroupsOf(Department department)
        {
            var groups = new List<string>();
            foreach (FurnitureDefinition item in HomeStoreCatalog.All)
                if (item.Department == department && !groups.Contains(item.Group)) groups.Add(item.Group);
            foreach (FurnitureDefinition item in FurnitureCatalog.All)
                if (item.Department == department && !groups.Contains(item.Group)) groups.Add(item.Group);
            return groups;
        }
    }
}
