using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Sortie ou occupation lancée depuis le menu, hors des meubles.</summary>
    public sealed class Activity
    {
        public string Id;
        public string Name;
        public string Description;
        public int Cost;
        public float Minutes;

        /// <summary>Vrai si l'habitant quitte la maison.</summary>
        public bool Outside = true;

        public float Hunger, Energy, Hygiene, Fun, Social;
        public int Provisions;

        /// <summary>Ce que le personnage fait de lui-même, selon ses traits. Jamais dans le menu.</summary>
        public bool IsHabit => Id.StartsWith(HabitPrefix, StringComparison.Ordinal);
        public const string HabitPrefix = "habitude_";

        /// <summary>Un cours : il faut être inscrit à l'université. Ce sont ses questions, et rien d'autre : personne ne part (voir World.Do).</summary>
        public bool IsLesson;

        public void ApplyTo(Needs needs)
        {
            needs[NeedType.Hunger] += Hunger;
            needs[NeedType.Energy] += Energy;
            needs[NeedType.Hygiene] += Hygiene;
            needs[NeedType.Fun] += Fun;
            needs[NeedType.Social] += Social;
            if (Outside) needs[NeedType.Bladder] += 40f;
        }

        public const string Course = "cours";

        public static readonly IReadOnlyList<Activity> All = new[]
        {
            new Activity { Id = "garba", Name = "Manger un garba", Description = "Attiéké et thon frit au coin de la rue.",
                Cost = 500, Minutes = 40, Hunger = 60, Social = 5 },
            new Activity { Id = "marche", Name = "Faire le marché", Description = "Attiéké, igname, poisson... 8 repas de provisions.",
                Cost = 5000, Minutes = 90, Energy = -8, Hygiene = -10, Provisions = 8 },
            new Activity { Id = "maquis", Name = "Maquis entre amis", Description = "Poulet braisé, alloco et musique jusqu'au soir.",
                Cost = 3000, Minutes = 180, Hunger = 70, Energy = -10, Fun = 50, Social = 45 },
            new Activity { Id = "football", Name = "Jouer au maracana", Description = "Petit foot du quartier. Gratuit, mais ça fait transpirer.",
                Cost = 0, Minutes = 120, Hunger = -10, Energy = -20, Hygiene = -35, Fun = 45, Social = 30 },
            new Activity { Id = "bassam", Name = "Journée à Grand-Bassam", Description = "La plage, les paillotes et le vieux quartier.",
                Cost = 10000, Minutes = 420, Hunger = 40, Energy = -15, Hygiene = -15, Fun = 80, Social = 40 },
            new Activity { Id = Course, Name = "Cours à l'université", Description = "Des questions sur ta filière, depuis ton téléphone. Une erreur permise.",
                Cost = 500, Minutes = 0, Outside = false, Energy = -18, Fun = -10, Social = 10, IsLesson = true },
            new Activity { Id = "appel", Name = "Appeler la famille", Description = "Prendre des nouvelles du village, depuis une cabine.",
                Cost = 200, Minutes = 25, Outside = false, Social = 30, Fun = 5 },
        };

        /// <summary>Filet de sécurité : sans argent ni provisions, un voisin partage son repas.</summary>
        public static readonly Activity NeighbourMeal = new Activity
        {
            Id = "voisin", Name = "Manger chez le voisin", Minutes = 45, Hunger = 55, Social = 10
        };

        /// <summary>La vaisselle que la maisonnée a laissée (voir Household).</summary>
        public static readonly Activity Dishes = new Activity
        {
            Id = "vaisselle", Name = "Fait la vaisselle", Minutes = 20, Outside = false, Energy = -4, Hygiene = -4
        };

        /// <summary>Le colis UriEx posé devant la porte : on le ramasse, puis on range ce qu'il contient (voir OnlineOrders). Deux et cinq secondes réelles.</summary>
        public static readonly Activity TakeParcel = new Activity { Id = "colis_prendre", Name = "Ramasse son colis", Minutes = 0.8f, Outside = false };
        public static readonly Activity StoreParcel = new Activity { Id = "colis_ranger", Name = "Range ses courses", Minutes = 2f, Outside = false };

        /// <summary>Du fourneau à l'évier (voir Meals) : se servir, poser ou prendre une assiette, puis la laver. De deux à treize secondes réelles.</summary>
        public static readonly Activity ServePlate = new Activity { Id = "plat_servir", Name = "Sert son plat", Minutes = 1.8f, Outside = false };
        public static readonly Activity PutPlate = new Activity { Id = "plat_poser", Name = "Pose son assiette", Minutes = 0.6f, Outside = false };
        public static readonly Activity TakePlate = new Activity { Id = "plat_prendre", Name = "Débarrasse la table", Minutes = 0.8f, Outside = false };
        public static readonly Activity WashPlate = new Activity { Id = "plat_laver", Name = "Lave son assiette", Minutes = 5f, Outside = false, Energy = -1, Hygiene = -1 };

        /// <summary>Deux sorties qui ne se font qu'à deux (voir Love). Leur nom ne dit rien de plus à un ami en visite.</summary>
        public static readonly Activity Stroll = new Activity
        {
            Id = "balade", Name = "Balade au marché", Cost = 2000, Minutes = 90, Hunger = 20, Energy = -8, Fun = 30, Social = 30
        };
        public static readonly Activity Cinema = new Activity
        {
            Id = "cinema", Name = "Au cinéma", Cost = 6000, Minutes = 150, Hunger = 15, Fun = 55, Social = 25
        };

        public static Activity Find(string id)
        {
            if (id == Stroll.Id) return Stroll;
            if (id == Cinema.Id) return Cinema;
            if (id == Dishes.Id) return Dishes;
            if (id == TakeParcel.Id) return TakeParcel;
            if (id == StoreParcel.Id) return StoreParcel;
            if (id == NeighbourMeal.Id) return NeighbourMeal;
            if (id == ServePlate.Id) return ServePlate;
            if (id == PutPlate.Id) return PutPlate;
            if (id == TakePlate.Id) return TakePlate;
            if (id == WashPlate.Id) return WashPlate;
            foreach (Activity activity in All)
                if (activity.Id == id) return activity;
            if (CareAct.FindActivity(id) is Activity care) return care;
            foreach (Trait trait in Trait.All)
                if (trait.Habit.Id == id) return trait.Habit;
            return null;
        }
    }
}
