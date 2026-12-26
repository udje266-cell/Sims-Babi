using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Plat ou boisson servi à table dans un maquis. Sans alcool : des mineurs joueront.</summary>
    public sealed class Dish
    {
        public string Id, Name, Description;
        public int Price;
        public float Hunger, Energy, Fun, Social;

        /// <summary>Une boisson peut s'offrir à toute la table.</summary>
        public bool IsDrink;

        public static readonly IReadOnlyList<Dish> All = new[]
        {
            new Dish { Id = "garba", Name = "Garba", Description = "Attiéké et thon frit", Price = 500, Hunger = 55, Fun = 3 },
            new Dish { Id = "alloco", Name = "Alloco", Description = "Banane plantain frite", Price = 500, Hunger = 35, Fun = 10 },
            new Dish { Id = "poulet", Name = "Poulet braisé", Description = "Avec attiéké et piment", Price = 4000, Hunger = 80, Fun = 20 },
            new Dish { Id = "poisson", Name = "Poisson braisé", Description = "Une carpe pour toi seul", Price = 5000, Hunger = 85, Fun = 25 },
            new Dish { Id = "bissap", Name = "Bissap", Description = "Fleur d'hibiscus glacée", Price = 500, Hunger = 5, Fun = 6, Social = 5, IsDrink = true },
            new Dish { Id = "gingembre", Name = "Gnamakoudji", Description = "Jus de gingembre", Price = 500, Hunger = 5, Energy = 6, Social = 5, IsDrink = true },
        };

        public void ApplyTo(Needs needs)
        {
            needs[NeedType.Hunger] += Hunger;
            needs[NeedType.Energy] += Energy;
            needs[NeedType.Fun] += Fun;
            needs[NeedType.Social] += Social;
            if (IsDrink) needs[NeedType.Bladder] -= 8f;
        }

        public static Dish Find(string id)
        {
            foreach (Dish dish in All)
                if (dish.Id == id) return dish;
            return null;
        }
    }
}
