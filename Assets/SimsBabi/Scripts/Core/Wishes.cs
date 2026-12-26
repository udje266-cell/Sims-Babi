using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Une envie du personnage. Elle rapporte un peu d'argent et du moral quand elle se réalise.</summary>
    public sealed class Wish
    {
        /// <summary>Souhaits suivis en même temps.</summary>
        public const int MaxActive = 4;
        public const float MoralGain = 20f;

        public string Id, Text, Icon;
        public WishTheme Theme;
        public int Target = 1, Reward;

        /// <summary>Ce qu'il faut faire, tel que World.Report l'annonce. Vide quand Measure suffit.</summary>
        public string Deed = "";

        /// <summary>État actuel de la vie du joueur, pour les souhaits qui ne se comptent pas.</summary>
        public Func<World, int> Measure;

        /// <summary>Vrai si le souhait a un sens maintenant ; null = toujours.</summary>
        public Func<World, bool> CanCome;

        /// <summary>Passe avant tous les autres : sans travail ni téléphone, le reste attendra.</summary>
        public bool ComesFirst;

        const string Work = "travail", Raise = "augmentation", Earn = "gain", Rent = "loyer", Cook = "cuisine", Gas = "gaz",
            Buy = "achat", Bigger = "logement", Friend = "ami", Say = "discussion", Enroll = "inscription", Graduate = "diplome",
            Laugh = "rire", Feed = "repas_voisin";

        public static readonly IReadOnlyList<Wish> All = new[]
        {
            new Wish { Id = "emploi", Text = "Trouver un travail", Icon = "travail", Theme = WishTheme.Career, Reward = 5000, ComesFirst = true,
                Measure = w => w.Job != null ? 1 : 0, CanCome = w => w.Job == null },
            new Wish { Id = "telephone", Text = "Acheter un téléphone", Icon = "telephone", Theme = WishTheme.Friends, Reward = 2000, ComesFirst = true,
                Measure = w => w.Phone.Handset != null ? 1 : 0, CanCome = w => w.Phone.Handset == null },
            new Wish { Id = "puce", Text = "Acheter une puce", Icon = "telephone", Theme = WishTheme.Friends, Reward = 1000, ComesFirst = true,
                Measure = w => w.Phone.HasSim ? 1 : 0, CanCome = w => w.Phone.Handset != null && !w.Phone.HasSim },
            new Wish { Id = "journees", Text = "Finir 3 journées de travail", Icon = "travail", Theme = WishTheme.Career, Reward = 3000,
                Deed = Work, Target = 3, CanCome = w => w.Job != null },
            new Wish { Id = "augmentation", Text = "Obtenir une augmentation", Icon = "trophee", Theme = WishTheme.Career, Reward = 8000,
                Deed = Raise, CanCome = w => w.Job != null && w.JobLevel < Job.MaxLevel },
            new Wish { Id = "cours", Text = "Suivre 2 cours", Icon = "etudes", Theme = WishTheme.Career, Reward = 5000,
                Deed = Activity.Course, Target = 2, CanCome = w => w.Study != null },
            new Wish { Id = "inscription", Text = "M'inscrire à l'université", Icon = "etudes", Theme = WishTheme.Career, Reward = 5000,
                Deed = Enroll, CanCome = w => w.Study == null && w.Education < Education.Doctorat },
            new Wish { Id = "diplome", Text = "Obtenir mon diplôme", Icon = "trophee", Theme = WishTheme.Career, Reward = 15000,
                Deed = Graduate, CanCome = w => w.Study != null },

            new Wish { Id = "gagner", Text = "Gagner 20 000 F", Icon = "argent", Theme = WishTheme.Money, Reward = 2000,
                Deed = Earn, Target = 20000, CanCome = w => w.Job != null },
            new Wish { Id = "epargne", Text = "Avoir 500 000 F de côté", Icon = "argent", Theme = WishTheme.Money, Reward = 10000,
                Measure = w => w.Funds, Target = 500000, CanCome = w => w.Funds >= 200000 && w.Funds < 500000 },
            new Wish { Id = "loyer", Text = "Payer un mois de loyer", Icon = "maison", Theme = WishTheme.Money, Reward = 3000,
                Deed = Rent, CanCome = w => w.Rent > 0 },

            new Wish { Id = "maquis", Text = "Passer une soirée au maquis", Icon = "fete", Theme = WishTheme.Party, Reward = 1500, Deed = "maquis" },
            new Wish { Id = "plage", Text = "Aller à la plage à Bassam", Icon = "sortie", Theme = WishTheme.Party, Reward = 4000, Deed = "bassam" },
            new Wish { Id = "maracana", Text = "Jouer 2 fois au maracana", Icon = "trophee", Theme = WishTheme.Party, Reward = 1500,
                Deed = "football", Target = 2 },

            new Wish { Id = "famille", Text = "Appeler la famille", Icon = "telephone", Theme = WishTheme.Friends, Reward = 500, Deed = "appel" },
            new Wish { Id = "ami", Text = "Me faire un nouvel ami", Icon = "groupe", Theme = WishTheme.Friends, Reward = 5000, Deed = Friend },
            new Wish { Id = "discuter", Text = "Discuter dans la rue", Icon = "social", Theme = WishTheme.Friends, Reward = 1000,
                Deed = Say, Target = 3 },
            new Wish { Id = "voisin", Text = "Devenir proche d'un voisin", Icon = "coeur", Theme = WishTheme.Friends, Reward = 4000,
                Measure = w => (int)w.Neighbours.Closest.Friendship, Target = 60, CanCome = w => w.Neighbours.Closest.Friendship < 60f },
            new Wish { Id = "rire", Text = "Faire rire un voisin", Icon = "humeur", Theme = WishTheme.Friends, Reward = 1000, Deed = Laugh },
            new Wish { Id = "invite", Text = "Faire à manger à un voisin", Icon = "repas", Theme = WishTheme.Food, Reward = 2000,
                Deed = Feed, CanCome = w => w.Owns("stove") },

            new Wish { Id = "ventilateur", Text = "Acheter un ventilateur", Icon = "ventilo", Theme = WishTheme.Home, Reward = 3000,
                Measure = w => w.Owns("fan") ? 1 : 0, CanCome = w => !w.Owns("fan") },
            new Wish { Id = "tele", Text = "Installer une télé", Icon = "tele", Theme = WishTheme.Home, Reward = 6000,
                Measure = w => w.Owns("tv") ? 1 : 0, CanCome = w => !w.Owns("tv") },
            new Wish { Id = "meubles", Text = "Acheter 2 meubles", Icon = "meuble", Theme = WishTheme.Home, Reward = 2000, Deed = Buy, Target = 2 },
            new Wish { Id = "logement", Text = "Améliorer mon logement", Icon = "maison", Theme = WishTheme.Home, Reward = 15000,
                Deed = Bigger, CanCome = w => w.Housing != HousingType.Villa },

            new Wish { Id = "marche", Text = "Faire le marché", Icon = "courses", Theme = WishTheme.Food, Reward = 1000, Deed = "marche" },
            new Wish { Id = "cuisiner", Text = "Cuisiner 3 repas", Icon = "cuisine", Theme = WishTheme.Food, Reward = 2000,
                Deed = Cook, Target = 3, CanCome = w => w.Owns("stove") },
            new Wish { Id = "garba", Text = "Manger 2 garbas", Icon = "repas", Theme = WishTheme.Food, Reward = 500, Deed = "garba", Target = 2 },
            new Wish { Id = "gaz", Text = "Changer la bouteille de gaz", Icon = "gaz", Theme = WishTheme.Food, Reward = 1500,
                Deed = Gas, CanCome = w => w.GasPercent < 30 },
        };

        /// <summary>Actions annoncées par World ; les sorties utilisent leur propre identifiant.</summary>
        internal static class Deeds
        {
            public const string DayWorked = Work, GotRaise = Raise, Earned = Earn, RentPaid = Rent, Cooked = Cook, GasBought = Gas,
                FurnitureBought = Buy, MovedUp = Bigger, Enrolled = Enroll, Graduated = Graduate;
        }

        /// <summary>Annoncés par le serveur, qui seul connaît les autres joueurs.</summary>
        public const string MadeFriend = Friend, SaidSomething = Say;

        /// <summary>Annoncés par Topic.</summary>
        internal const string MadeLaugh = Laugh, FedNeighbour = Feed;

        public static Wish Find(string id)
        {
            foreach (Wish wish in All)
                if (wish.Id == id) return wish;
            return null;
        }

        /// <summary>Tire un souhait qui a un sens maintenant, plus souvent dans les thèmes du persona et des traits.</summary>
        /// <param name="avoid">Souhait qui vient de partir, pour ne pas le revoir aussitôt.</param>
        public static Wish Pick(World world, string avoid)
        {
            int total = 0;
            foreach (Wish wish in All)
            {
                if (!CanAdd(wish)) continue;
                if (wish.ComesFirst) return wish;
                total += WeightOf(wish);
            }
            if (total == 0) return null;
            int draw = world.Random.Next(total);
            foreach (Wish wish in All)
            {
                if (!CanAdd(wish)) continue;
                draw -= WeightOf(wish);
                if (draw < 0) return wish;
            }
            return null;

            bool CanAdd(Wish wish)
            {
                if (wish.Id == avoid || wish.CanCome != null && !wish.CanCome(world)) return false;
                foreach (ActiveWish active in world.Wishes)
                    if (active.Wish == wish) return false;
                return true;
            }

            int WeightOf(Wish wish)
            {
                int weight = wish.Theme == world.Persona.First ? 5 : wish.Theme == world.Persona.Second ? 3 : 1;
                foreach (Trait trait in world.Traits.Chosen)
                    if (trait.Theme == wish.Theme) weight += 2;
                return weight;
            }
        }
    }

    /// <summary>Souhait en cours, avec ce qui est déjà fait.</summary>
    public sealed class ActiveWish
    {
        public Wish Wish;
        public int Done;

        public float Share => Math.Min(1f, Done / (float)Wish.Target);
        /// <summary>« 1/3 », ou un pourcentage pour les grands nombres.</summary>
        public string Label => Wish.Target > 20 ? $"{(int)(Share * 100f)} %" : $"{Done}/{Wish.Target}";
    }
}
