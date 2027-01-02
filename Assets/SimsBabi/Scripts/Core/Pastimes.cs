using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Cuisiner et pêcher de ses mains. Le mini-jeu se joue sur le téléphone, qui rend une note de 0 à 100 ;
    /// ici, on fixe ce qu'il coûte et ce qu'il rapporte.
    /// </summary>
    public sealed class Pastimes
    {
        public const int RodPrice = 8000, Caught = 50;
        const int Delicious = 85;
        const float CastEnergy = 4f, FightEnergy = 6f, Tired = 12f;
        /// <summary>Même brûlé, un plat nourrit un peu.</summary>
        const float WorstMeal = 0.45f;
        const float GuestShare = 0.6f, GuestSocial = 12f;
        const int PointsPerRecipeLevel = 12, RecipePoints = 40;

        readonly World world;

        internal Pastimes(World world) => this.world = world;

        public bool HasRod { get; private set; }

        /// <summary>Recette en cours, poisson au bout de la ligne, ou prise à vendre ou à garder. Rien de cela n'est sauvegardé.</summary>
        public Recipe Cooking { get; private set; }
        public Fish Hooked { get; private set; }
        public Fish Catch { get; private set; }

        /// <summary>Oublie ce qui était en cours : le joueur est parti.</summary>
        public void Forget()
        {
            Cooking = null;
            Hooked = Catch = null;
        }

        // ---------------------------------------------------------------- Cuisine

        public string WhyCannotCook(Recipe recipe)
        {
            if (!world.Owns("stove")) return "Il te faut une cuisinière";
            if (world.Player.State == SimState.Away) return "Tu n'es pas chez toi";
            if (world.Skills.Level(Skill.Cooking) < recipe.Level) return $"Cuisine niveau {recipe.Level}";
            if (world.Provisions < recipe.Provisions) return $"Il faut {recipe.Provisions} provision{(recipe.Provisions > 1 ? "s" : "")}";
            return world.WhyCannotUse(FurnitureCatalog.Get("stove"))?.TrimEnd('.');
        }

        /// <param name="stove">La cuisinière touchée, ou null.</param>
        public bool StartCooking(Recipe recipe, Furniture stove = null)
        {
            // Un double toucher ne prend pas les provisions deux fois.
            if (Cooking != null) return false;
            string problem = WhyCannotCook(recipe);
            if (problem != null)
            {
                world.Notify($"{problem}.");
                return false;
            }
            world.TakeIngredients(recipe.Provisions);
            Cooking = recipe;
            world.Player.StartRecipe(world.StoveFor(stove));
            return true;
        }

        /// <summary>Le plat est servi, à l'habitant et à ses visiteurs.</summary>
        public void FinishCooking(int score)
        {
            Recipe recipe = Cooking;
            Cooking = null;
            if (recipe == null) return;
            world.Player.EndRecipe();
            float quality = WorstMeal + (1f - WorstMeal) * score / 100f;
            bool isServed = world.Meals.Serve(recipe, quality);
            foreach (SimAgent sim in world.Sims)
            {
                if (sim.IsAsleep || sim.State == SimState.Away) continue;
                // Son assiette l'attend : il la mangera à table. Les autres se servent tout de suite.
                if (sim == world.Player && isServed)
                {
                    if (world.Sims.Count > 1) sim.Needs[NeedType.Social] += GuestSocial * quality;
                    continue;
                }
                float share = quality * (sim == world.Player ? 1f : GuestShare);
                sim.Needs[NeedType.Hunger] += recipe.Hunger * share;
                sim.Needs[NeedType.Fun] += recipe.Fun * share;
                if (world.Sims.Count > 1) sim.Needs[NeedType.Social] += GuestSocial * quality;
            }
            world.Skills.Gain(Skill.Cooking, (RecipePoints + PointsPerRecipeLevel * recipe.Level) * Math.Max(20, score) / 100);
            if (score >= Delicious) world.Feelings.Feel("delice");
            else if (score >= Caught) world.Feelings.Feel("regale");
            else world.Feelings.Fail("rate");
            if (score >= Caught) world.Report(Wish.CookedWell);
            world.Notify((score >= Delicious ? $"{recipe.Name} : un délice !" : score >= Caught ? $"{recipe.Name} : c'est bon." : $"{recipe.Name} : un peu brûlé, mais ça se mange.") + (isServed ? " Va t'asseoir à table." : ""));
        }

        // ---------------------------------------------------------------- Pêche

        public bool BuyRod()
        {
            if (HasRod || !world.TryPay(RodPrice, "Canne à pêche")) return false;
            HasRod = true;
            world.Notify("La canne est à toi. Lance ta ligne quand tu veux.");
            return true;
        }

        public string WhyCannotFish
        {
            get
            {
                if (!HasRod) return "Il te faut une canne";
                return world.Player.Needs[NeedType.Energy] < Tired ? "Trop de fatigue pour pêcher" : null;
            }
        }

        public bool Cast(bool isSea)
        {
            string problem = WhyCannotFish;
            if (problem != null)
            {
                world.Notify($"{problem}.");
                return false;
            }
            Catch = null;
            world.Player.Needs[NeedType.Energy] -= CastEnergy;
            Hooked = Fish.Bite(world.Random, world.Skills.Level(Skill.Fishing), isSea);
            return true;
        }

        public void Reel(int score)
        {
            Fish fish = Hooked;
            Hooked = null;
            if (fish == null) return;
            bool isCaught = score >= Caught;
            world.Skills.Gain(Skill.Fishing, isCaught ? 25 + (int)(60 * fish.Strength) : 6);
            if (!isCaught)
            {
                world.Notify("Il s'est décroché.");
                return;
            }
            Catch = fish;
            world.Player.Needs[NeedType.Energy] -= FightEnergy;
            world.Player.Needs[NeedType.Fun] += 8f;
            world.Feelings.Feel("prise");
        }

        /// <summary>Vend la prise sur place, en liquide, ou la garde pour la cuisine.</summary>
        public void Take(bool sell)
        {
            Fish fish = Catch;
            Catch = null;
            if (fish == null) return;
            if (sell) world.Earn(fish.Price, CashOrigin.Sale);
            else world.AddProvisions(fish.Meals);
            world.Notify(sell ? $"{fish.Name} : vendu {Francs.Of(fish.Price)}." : $"{fish.Name} : {fish.Meals} repas de provisions.");
        }

        internal void SaveTo(SaveData data) => data.hasRod = HasRod;
        internal void LoadFrom(SaveData data) => HasRod = data.hasRod;
    }
}
