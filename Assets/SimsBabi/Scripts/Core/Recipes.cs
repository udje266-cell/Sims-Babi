using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Un plat à cuisiner soi-même, geste après geste.</summary>
    public sealed class Recipe
    {
        public string Id, Name;

        /// <summary>Niveau de cuisine demandé, et repas de provisions qu'il prend.</summary>
        public int Level, Provisions = 1;
        public float Hunger, Fun;
        public string[] Steps;

        public static readonly IReadOnlyList<Recipe> All = new[]
        {
            new Recipe { Id = "omelette", Name = "Omelette et pain", Hunger = 50, Fun = 5, Steps = new[] { "Bats les œufs", "Verse dans la poêle", "Retourne l'omelette" } },
            new Recipe { Id = "alloco", Name = "Alloco", Level = 1, Hunger = 45, Fun = 14, Steps = new[] { "Coupe les bananes", "Plonge-les dans l'huile", "Sors-les bien dorées" } },
            new Recipe { Id = "poisson", Name = "Attiéké poisson", Level = 2, Hunger = 75, Fun = 16, Steps = new[] { "Assaisonne le poisson", "Pose-le sur la braise", "Retourne-le", "Égraine l'attiéké" } },
            new Recipe { Id = "arachide", Name = "Riz sauce arachide", Level = 3, Provisions = 2, Hunger = 90, Fun = 18, Steps = new[] { "Fais revenir la viande", "Délaie la pâte d'arachide", "Baisse le feu", "Arrête le riz" } },
            new Recipe { Id = "kedjenou", Name = "Kédjénou de poulet", Level = 5, Provisions = 2, Hunger = 95, Fun = 26, Steps = new[] { "Coupe les légumes", "Ferme le canari", "Secoue sans ouvrir", "Secoue encore", "Sors du feu" } },
            new Recipe { Id = "graine", Name = "Foutou sauce graine", Level = 7, Provisions = 3, Hunger = 100, Fun = 34, Steps = new[] { "Pile les graines", "Filtre la sauce", "Laisse réduire", "Pile le foutou", "Forme la boule" } },
        };

        public static Recipe Find(string id)
        {
            foreach (Recipe recipe in All)
                if (recipe.Id == id) return recipe;
            return null;
        }
    }

    /// <summary>Une prise possible, en lagune ou en mer.</summary>
    public sealed class Fish
    {
        public string Id, Name;
        public int Price, Meals = 1, Level;

        /// <summary>Chances relatives d'être celui qui mord, et force au bout de la ligne, de 0 à 1.</summary>
        public int Weight;
        public float Strength;
        public bool InLagoon = true, InSea = true;

        public static readonly IReadOnlyList<Fish> All = new[]
        {
            new Fish { Id = "crabe", Name = "Crabe de lagune", Price = 1000, Weight = 26, Strength = 0.1f, InSea = false },
            new Fish { Id = "carpe", Name = "Carpe", Price = 1500, Weight = 34, Strength = 0.2f, InSea = false },
            new Fish { Id = "machoiron", Name = "Mâchoiron", Price = 2500, Meals = 2, Weight = 22, Strength = 0.4f },
            new Fish { Id = "thon", Name = "Petit thon", Price = 3000, Meals = 2, Weight = 26, Strength = 0.5f, InLagoon = false },
            new Fish { Id = "capitaine", Name = "Capitaine", Price = 5000, Meals = 3, Level = 3, Weight = 12, Strength = 0.65f },
            new Fish { Id = "barracuda", Name = "Barracuda", Price = 8000, Meals = 3, Level = 5, Weight = 7, Strength = 0.85f, InLagoon = false },
        };

        public static Fish Find(string id)
        {
            foreach (Fish fish in All)
                if (fish.Id == id) return fish;
            return null;
        }

        /// <summary>Le poisson qui mord. Les plus gros ne s'approchent que des bons pêcheurs.</summary>
        public static Fish Bite(System.Random random, int level, bool isSea)
        {
            int total = 0;
            foreach (Fish fish in All)
                if (fish.IsHere(level, isSea)) total += fish.Weight;
            int roll = random.Next(total);
            foreach (Fish fish in All)
            {
                if (!fish.IsHere(level, isSea)) continue;
                roll -= fish.Weight;
                if (roll < 0) return fish;
            }
            return null;
        }

        bool IsHere(int level, bool isSea) => level >= Level && (isSea ? InSea : InLagoon);
    }
}
