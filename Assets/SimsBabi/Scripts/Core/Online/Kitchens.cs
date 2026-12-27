using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un maquis ou un garbadrome d'une rue, où l'on commande avec UriDeliver.</summary>
    public sealed class Kitchen
    {
        public const int MaxDishes = 3;
        const char Separator = ',';

        static readonly string[] Everything = { "garba", "alloco", "poulet", "poisson", "bissap", "gingembre" };
        static readonly string[] Garba = { "garba", "alloco", "bissap", "gingembre" };
        static readonly string[] Grill = { "alloco", "poulet", "poisson", "bissap", "gingembre" };

        /// <summary>Le nom de chaque enseigne.</summary>
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            ["maquis_tchin"] = "Le Tchin-Tchin", ["bar_duchesse"] = "La Duchesse", ["maquis_rondpoint"] = "Le Tourne-en-Rond", ["maquis_lagune"] = "Vue sur Lagune",
            ["le_12_bar"] = "Le 12 Bar", ["poisson_braise"] = "Poisson Braisé", ["pieds_eau"] = "Les Pieds dans l'Eau",
            ["garba_50"] = "Garba 50 Degrés", ["garba_choco"] = "Garba Choco", ["garba_deluxe"] = "Garbadrome Deluxe",
            ["maquis_coude"] = "Le Coude-à-Coude", ["maquis_virage"] = "Le Dernier Virage", ["maquis_manguier"] = "Sous le Manguier", ["maquis_pause"] = "La Pause-Kpakpato",
            ["garba_minute"] = "Garba Minute", ["garba_voisin"] = "Chez le Voisin", ["garba_tonton"] = "Garba du Tonton",
        };

        /// <summary>Le nom d'une enseigne, ou null si l'on n'y mange pas.</summary>
        public static string NameOf(string sign) => sign != null && Names.TryGetValue(sign, out string name) ? name : null;

        public string Id { get; private set; }
        public string Name { get; private set; }

        /// <summary>Là où le livreur vient chercher la commande, au bord de la route.</summary>
        public MapPoint Stop { get; private set; }
        string[] menu;

        public IEnumerable<Dish> Menu
        {
            get
            {
                foreach (string id in menu) yield return Dish.Find(id);
            }
        }

        static readonly ConcurrentDictionary<string, List<Kitchen>> Known = new ConcurrentDictionary<string, List<Kitchen>>();

        public static IReadOnlyList<Kitchen> Of(string communeId) => Known.GetOrAdd(communeId, Find);

        public static Kitchen Find(string communeId, string id)
        {
            foreach (Kitchen kitchen in Of(communeId))
                if (kitchen.Id == id) return kitchen;
            return null;
        }

        static List<Kitchen> Find(string communeId)
        {
            var kitchens = new List<Kitchen>();
            StreetMap street = StreetMap.Of(communeId);
            Roads roads = Roads.Of(communeId);
            StreetProp grill = null;
            foreach (StreetProp prop in street.Props)
            {
                if (prop.Model == "gril") grill = prop;
                string name = prop.Model == "maquis" || prop.Model == "garbadrome" ? NameOf(prop.Sign) : null;
                if (name == null) continue;
                if (kitchens.Exists(other => other.Id == prop.Sign)) continue;
                kitchens.Add(new Kitchen { Id = prop.Sign, Name = name, Stop = roads.ParkNear(new MapPoint(prop.X, prop.Y)).Place, menu = prop.Model == "maquis" ? Everything : Garba });
            }
            // À Cocody, on mange aux grils en plein air.
            if (kitchens.Count == 0 && grill != null)
                kitchens.Add(new Kitchen { Id = "grils", Name = "L'Allokodrome", Stop = roads.ParkNear(new MapPoint(grill.X, grill.Y)).Place, menu = Grill });
            return kitchens;
        }

        public static string Write(IEnumerable<Dish> dishes)
        {
            var ids = new List<string>();
            foreach (Dish dish in dishes) ids.Add(dish.Id);
            return string.Join(Separator.ToString(), ids);
        }

        /// <summary>Lit une commande ; null si elle est vide, trop longue ou hors de la carte.</summary>
        public List<Dish> Read(string meal)
        {
            string[] ids = meal.Split(Separator);
            if (ids.Length > MaxDishes || Array.Exists(ids, id => Array.IndexOf(menu, id) < 0)) return null;
            return DishesOf(meal);
        }

        /// <summary>Les plats d'une commande déjà vérifiée.</summary>
        public static List<Dish> DishesOf(string meal)
        {
            var dishes = new List<Dish>();
            foreach (string id in meal.Split(Separator))
            {
                Dish dish = Dish.Find(id);
                if (dish != null) dishes.Add(dish);
            }
            return dishes;
        }

        public static int PriceOf(IEnumerable<Dish> dishes)
        {
            int price = 0;
            foreach (Dish dish in dishes) price += dish.Price;
            return price;
        }
    }
}
