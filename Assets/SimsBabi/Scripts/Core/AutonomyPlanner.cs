using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Choisit quoi faire quand le joueur n'a rien demandé.</summary>
    public static class AutonomyPlanner
    {
        const float ActBelow = 60f;
        const float SleepAtNightBelow = 85f;
        const int LowMoney = 30000;

        public static SimOrder Choose(World world, SimAgent sim)
        {
            var options = new List<KeyValuePair<float, SimOrder>>();

            foreach (Furniture furniture in world.Furniture)
            {
                FurnitureDefinition definition = furniture.Definition;
                if (furniture.User != null || world.Money < definition.CostPerUse) continue;

                float urgency = definition.Need.HasValue
                    ? Urgency(world, sim, definition.Need.Value)
                    : WorkUrgency(world, sim);
                if (urgency <= 0f) continue;
                Add(options, urgency - sim.Cell.DistanceTo(furniture.Origin), SimOrder.Use(furniture, true));
            }

            float social = Urgency(world, sim, NeedType.Social);
            if (social > 0f)
            {
                foreach (SimAgent other in world.Sims)
                {
                    if (other == sim || other.State != SimState.Idle) continue;
                    // Léger bonus : on préfère se parler plutôt que téléphoner.
                    Add(options, social + 10f - sim.Cell.DistanceTo(other.Cell), SimOrder.TalkTo(other, true));
                }
            }

            options.Sort((a, b) => b.Key.CompareTo(a.Key));
            foreach (KeyValuePair<float, SimOrder> option in options)
                if (IsReachable(world, sim, option.Value)) return option.Value;

            return Wander(world, sim);
        }

        static void Add(List<KeyValuePair<float, SimOrder>> options, float score, SimOrder order) =>
            options.Add(new KeyValuePair<float, SimOrder>(score, order));

        /// <summary>0 si le besoin peut attendre, sinon de plus en plus grand quand il baisse.</summary>
        static float Urgency(World world, SimAgent sim, NeedType need)
        {
            float threshold = need == NeedType.Energy && world.Clock.IsNight ? SleepAtNightBelow : ActBelow;
            float value = sim.Needs[need];
            if (value >= threshold) return 0f;
            float missing = Needs.Max - value;
            return 20f + missing * missing / Needs.Max;
        }

        static float WorkUrgency(World world, SimAgent sim)
        {
            float hour = world.Clock.HourOfDay;
            bool canWork = world.Money < LowMoney && hour >= 8f && hour < 18f && sim.Needs[sim.Needs.Lowest] > 40f;
            return canWork ? 60f : 0f;
        }

        static bool IsReachable(World world, SimAgent sim, SimOrder order)
        {
            if (order.Kind == OrderKind.Talk) return true; // vérifié au moment de partir
            List<Cell> access = order.Furniture.AccessCells(world.Grid);
            return Pathfinder.Find(world.Grid, sim.Cell, access) != null;
        }

        static SimOrder Wander(World world, SimAgent sim)
        {
            if (world.Random.NextDouble() < 0.6) return null;
            var target = new Cell(
                sim.Cell.X + world.Random.Next(-3, 4),
                sim.Cell.Y + world.Random.Next(-3, 4));
            return world.Grid.IsFree(target) ? SimOrder.MoveTo(target, true) : null;
        }
    }
}
