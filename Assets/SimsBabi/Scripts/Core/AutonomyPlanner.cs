using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Choisit quoi faire quand le joueur n'a rien demandé.</summary>
    public static class AutonomyPlanner
    {
        const float ActBelow = 55f;
        const float SleepAtNightBelow = 85f;
        const float StarvingBelow = 25f;

        // Sans autonomie, il ne s'occupe que de ce qui presse vraiment.
        const float PressingBelow = 30f;
        const float ChattyBelow = 85f, QuietBelow = 25f;
        const float LikesBelow = 85f, LikesChance = 0.35f;
        const float LateBedtime = 1f;
        const double HabitChance = 0.08, PlayChance = 0.2;
        const float PlaysBelow = 80f;

        public static SimOrder Choose(World world, SimAgent sim)
        {
            // Un ami en visite attend ce que son joueur demande.
            if (sim.IsVisitor) return null;
            if (sim.IsChild)
            {
                // Un bébé attend qu'on vienne à lui.
                if (sim.Child.Stage == ChildStage.Baby) return null;
                if (world.Family.WantsToStudy(sim.Child)) return SimOrder.Do(CareAct.DoingHomework, true);
            }
            if (sim.IsHousemate && world.Household.WantsToWash(sim.Housemate)) return SimOrder.Do(Activity.Dishes, true);
            var options = new List<KeyValuePair<float, SimOrder>>();

            if (!sim.IsGuest)
            {
                foreach (Furniture furniture in world.Furniture)
                {
                    FurnitureDefinition definition = furniture.Definition;
                    if (furniture.IsFull || !definition.Need.HasValue || sim.IsChild && !world.Family.MayUse(definition) || world.WhyCannotUse(furniture, UserOf(sim)) != null) continue;
                    float urgency = Urgency(world, sim, definition.Need.Value);
                    if (urgency <= 0f) continue;
                    // À besoin égal, le meilleur meuble puis le plus proche.
                    float score = urgency + definition.GainPerHour * 0.05f - sim.Cell.DistanceTo(furniture.Origin);
                    options.Add(new KeyValuePair<float, SimOrder>(score, SimOrder.Use(furniture, true)));
                }
            }

            foreach (SimAgent other in world.Sims)
            {
                if (other == sim || other.State != SimState.Idle || !other.IsHome) continue;
                float social = sim.IsGuest ? 40f : Urgency(world, sim, NeedType.Social);
                if (social > 0f) options.Add(new KeyValuePair<float, SimOrder>(social + 10f, SimOrder.TalkTo(other, true)));
            }

            SimOrder meal = sim.IsChild ? null : EatOutside(world, sim);
            if (meal != null) options.Add(new KeyValuePair<float, SimOrder>(Urgency(world, sim, NeedType.Hunger), meal));

            options.Sort((a, b) => b.Key.CompareTo(a.Key));
            foreach (KeyValuePair<float, SimOrder> option in options)
                if (option.Value.Furniture == null || IsReachable(world, sim, option.Value.Furniture)) return option.Value;

            if (sim.IsChild) return Play(world, sim) ?? Wander(world, sim);
            if (!sim.IsGuest && !sim.IsHousemate && IsHeld(world)) return null;
            return CallFamily(world, sim) ?? FollowTraits(world, sim) ?? Wander(world, sim);
        }

        /// <summary>Celui qui habite ici ne se sert pas comme le joueur : il a ses propres courses (voir World.WhyCannotUse).</summary>
        static SimAgent UserOf(SimAgent sim) => sim.IsHousemate || sim.IsChild ? sim : null;

        /// <summary>Un enfant qui s'ennuie un peu trouve toujours un jeu.</summary>
        static SimOrder Play(World world, SimAgent sim) =>
            !world.Clock.IsNight && sim.Needs[NeedType.Fun] < PlaysBelow && world.Random.NextDouble() < PlayChance ? SimOrder.Do(CareAct.Playing, true) : null;

        /// <summary>0 si le besoin peut attendre, sinon de plus en plus grand quand il baisse.</summary>
        static float Urgency(World world, SimAgent sim, NeedType need)
        {
            float threshold = sim.IsGuest ? ActBelow : sim.IsHousemate || sim.IsChild ? HousemateThreshold(world, need) : ThresholdOf(world, need);
            float value = sim.Needs[need];
            if (value >= threshold) return 0f;
            float missing = Needs.Max - value;
            return 20f + missing * missing / Needs.Max;
        }

        static float HousemateThreshold(World world, NeedType need) => need == NeedType.Energy && world.Clock.IsNight ? SleepAtNightBelow : ActBelow;

        /// <summary>Le joueur a coupé l'autonomie, et il est là pour décider.</summary>
        static bool IsHeld(World world) => !world.IsFree && world.IsPlaying;

        static float ThresholdOf(World world, NeedType need)
        {
            if (IsHeld(world)) return PressingBelow;
            if (need == NeedType.Social) return world.Traits.Has("sociable") ? ChattyBelow : world.Traits.Has("solitaire") ? QuietBelow : ActBelow;
            if (need != NeedType.Energy || !world.Clock.IsNight) return ActBelow;
            float hour = world.Clock.HourOfDay;
            bool staysUp = world.Traits.Has("couche_tard") && (hour > 12f || hour < LateBedtime);
            return staysUp ? ActBelow : SleepAtNightBelow;
        }

        /// <summary>Rien ne presse : il va vers ce qu'il aime, ou se laisse aller à une habitude. Seulement quand le joueur est là pour le voir.</summary>
        static SimOrder FollowTraits(World world, SimAgent sim)
        {
            if (sim.IsHousemate)
            {
                Trait own = sim.Housemate.Traits[world.Random.Next(Trait.PerPerson)];
                bool canDo = own.HabitNeeds == null || world.Owns(own.HabitNeeds);
                return canDo && world.Random.NextDouble() < HabitChance ? SimOrder.Do(own.Habit, true) : null;
            }
            if (sim.IsGuest || !world.IsPlaying || !world.Traits.AreChosen) return null;
            Trait trait = world.Traits.Chosen[world.Random.Next(Trait.PerPerson)];
            if (sim.Needs[NeedType.Fun] < LikesBelow && world.Random.NextDouble() < LikesChance)
                foreach (Furniture item in world.Furniture)
                    if (System.Array.IndexOf(trait.Likes, item.Definition.Kind) >= 0 && !item.IsFull && world.WhyCannotUse(item) == null && IsReachable(world, sim, item))
                        return SimOrder.Use(item, true);
            if (trait.HabitNeeds != null && !world.Owns(trait.HabitNeeds) || !world.Feelings.TryStartHabit()) return null;
            return SimOrder.Do(trait.Habit, true);
        }

        static bool IsReachable(World world, SimAgent sim, Furniture furniture) =>
            world.Route(sim.Cell, furniture.AccessCells(world.Grid)) != null;

        /// <summary>Rien à manger à la maison : un garba, ou l'assiette du voisin quand on n'a plus rien.</summary>
        static SimOrder EatOutside(World world, SimAgent sim)
        {
            if (sim.IsGuest || sim.Needs[NeedType.Hunger] >= StarvingBelow) return null;
            Activity garba = Activity.Find("garba");
            if (sim.IsHousemate) return SimOrder.Do(garba, true);
            return SimOrder.Do(world.Money >= garba.Cost ? garba : Activity.NeighbourMeal, true);
        }

        static SimOrder CallFamily(World world, SimAgent sim)
        {
            Activity call = Activity.Find("appel");
            bool lonely = !sim.IsGuest && !sim.IsHousemate && sim.Needs[NeedType.Social] < 35f;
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
