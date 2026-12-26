using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Choisit quoi faire quand le joueur n'a rien demandé.</summary>
    public static class AutonomyPlanner
    {
        const float ActBelow = 55f;
        const float SleepAtNightBelow = 85f;
        const float StarvingBelow = 25f;

        public static SimOrder Choose(World world, SimAgent sim)
        {
            // Un ami en visite attend ce que son joueur demande.
            if (sim.IsVisitor) return null;
            var options = new List<KeyValuePair<float, SimOrder>>();

            if (!sim.IsGuest)
            {
                foreach (Furniture furniture in world.Furniture)
                {
                    FurnitureDefinition definition = furniture.Definition;
                    if (furniture.IsFull || !definition.Need.HasValue || world.WhyCannotUse(definition) != null) continue;
                    float urgency = Urgency(world, sim, definition.Need.Value);
                    if (urgency <= 0f) continue;
                    // À besoin égal, le meilleur meuble puis le plus proche.
                    float score = urgency + definition.GainPerHour * 0.05f - sim.Cell.DistanceTo(furniture.Origin);
                    options.Add(new KeyValuePair<float, SimOrder>(score, SimOrder.Use(furniture, true)));
                }
            }

            foreach (SimAgent other in world.Sims)
            {
                if (other == sim || other.State != SimState.Idle) continue;
                float social = sim.IsGuest ? 40f : Urgency(world, sim, NeedType.Social);
                if (social > 0f) options.Add(new KeyValuePair<float, SimOrder>(social + 10f, SimOrder.TalkTo(other, true)));
            }

            SimOrder meal = EatOutside(world, sim);
            if (meal != null) options.Add(new KeyValuePair<float, SimOrder>(Urgency(world, sim, NeedType.Hunger), meal));

            options.Sort((a, b) => b.Key.CompareTo(a.Key));
            foreach (KeyValuePair<float, SimOrder> option in options)
                if (option.Value.Furniture == null || IsReachable(world, sim, option.Value.Furniture)) return option.Value;

            return CallFamily(world, sim) ?? Wander(world, sim);
        }

        /// <summary>0 si le besoin peut attendre, sinon de plus en plus grand quand il baisse.</summary>
        static float Urgency(World world, SimAgent sim, NeedType need)
        {
            float threshold = need == NeedType.Energy && world.Clock.IsNight ? SleepAtNightBelow : ActBelow;
            float value = sim.Needs[need];
            if (value >= threshold) return 0f;
            float missing = Needs.Max - value;
            return 20f + missing * missing / Needs.Max;
        }

        static bool IsReachable(World world, SimAgent sim, Furniture furniture) =>
            Pathfinder.Find(world.Grid, sim.Cell, furniture.AccessCells(world.Grid)) != null;

        /// <summary>Rien à manger à la maison : un garba, ou l'assiette du voisin quand on n'a plus rien.</summary>
        static SimOrder EatOutside(World world, SimAgent sim)
        {
            if (sim.IsGuest || sim.Needs[NeedType.Hunger] >= StarvingBelow) return null;
            Activity garba = Activity.Find("garba");
            return SimOrder.Do(world.Money >= garba.Cost ? garba : Activity.NeighbourMeal, true);
        }

        static SimOrder CallFamily(World world, SimAgent sim)
        {
            Activity call = Activity.Find("appel");
            bool lonely = !sim.IsGuest && sim.Needs[NeedType.Social] < 35f;
            return lonely && world.Money >= call.Cost && !world.Clock.IsNight ? SimOrder.Do(call, true) : null;
        }

        static SimOrder Wander(World world, SimAgent sim)
        {
            if (world.Random.NextDouble() < 0.6) return null;
            var target = new Cell(
                sim.Cell.X + world.Random.Next(-3, 4),
                sim.Cell.Y + world.Random.Next(-3, 4));
            return world.Grid.IsFree(target) && world.Grid.IsIndoor(target) ? SimOrder.MoveTo(target, true) : null;
        }
    }
}
