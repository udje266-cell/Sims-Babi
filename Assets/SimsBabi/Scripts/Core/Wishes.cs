using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Une envie du personnage. Elle rapporte du bonheur, du moral et parfois un peu d'argent quand elle se réalise.</summary>
    public sealed class Wish
    {
        /// <summary>Souhaits suivis en même temps.</summary>
        public const int MaxActive = 4;
        public const float MoralGain = 20f;

        /// <summary>Souhaits nés d'un événement, en même temps : il reste de la place pour les autres.</summary>
        public const int MaxBorn = 2;
        const int MinJoy = 10, MaxJoy = 50, FrancsPerJoy = 200, BornJoy = 30;

        public string Id, Text, Icon;
        public WishTheme Theme;
        public int Target = 1, Reward;

        /// <summary>Ce qu'il faut faire, tel que World.Report l'annonce. Vide quand Measure suffit.</summary>
        public string Deed = "";

        /// <summary>État actuel de la vie du joueur, pour les souhaits qui ne se comptent pas.</summary>
        public Func<World, int> Measure;

        /// <summary>Ce qui l'a fait naître, à l'écran. Null pour les souhaits de tous les jours, tirés au hasard.</summary>
        public string Cause;
        public bool IsBorn => Cause != null;

        /// <summary>Points de bonheur, dépensés en avantages (voir Dreams).</summary>
        public int Joy => IsBorn ? BornJoy : Math.Max(MinJoy, Math.Min(MaxJoy, Reward / FrancsPerJoy));

        /// <summary>Vrai si le souhait a un sens maintenant ; null = toujours. Un souhait né d'un événement s'efface quand il n'en a plus.</summary>
        public Func<World, bool> CanCome;

        /// <summary>Passe avant tous les autres : sans travail ni téléphone, le reste attendra.</summary>
        public bool ComesFirst;

        const string Work = "travail", Raise = "augmentation", Earn = "gain", Rent = "loyer", Cook = "cuisine", Gas = "gaz",
            Buy = "achat", Bigger = "logement", Friend = "ami", Say = "discussion", Enroll = "inscription", Graduate = "diplome",
            Laugh = "rire", Feed = "repas_voisin",
            Repair = "reparation", Harvest = "recolte", GoodMeal = "bon_plat", Pardon = "pardon_";

        static readonly Wish[] Everyday =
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
                Deed = Bigger, CanCome = w => w.Housing < HousingType.Villa },

            new Wish { Id = "marche", Text = "Faire le marché", Icon = "courses", Theme = WishTheme.Food, Reward = 1000, Deed = "marche" },
            new Wish { Id = "cuisiner", Text = "Cuisiner 3 repas", Icon = "cuisine", Theme = WishTheme.Food, Reward = 2000,
                Deed = Cook, Target = 3, CanCome = w => w.Owns("stove") },
            new Wish { Id = "garba", Text = "Manger 2 garbas", Icon = "repas", Theme = WishTheme.Food, Reward = 500, Deed = "garba", Target = 2 },
            new Wish { Id = "gaz", Text = "Changer la bouteille de gaz", Icon = "gaz", Theme = WishTheme.Food, Reward = 1500,
                Deed = Gas, CanCome = w => w.GasPercent < 30 },
        };

        /// <summary>Ceux qui naissent de ce qui arrive au personnage (World.Inspire). Jamais tirés au hasard.</summary>
        static readonly Wish[] Born =
        {
            new Wish { Id = "plainte", Text = "Porter plainte pour le vol", Icon = "police", Theme = WishTheme.Money, Cause = "Après le vol",
                Measure = w => w.Law.ComplaintDay > 0 ? 1 : 0, CanCome = w => w.Law.Stolen > 0 && w.Law.ComplaintDay == 0 },
            new Wish { Id = "rattraper", Text = "Réussir mon prochain plat", Icon = "cuisine", Theme = WishTheme.Food, Cause = "Après le plat brûlé",
                Deed = GoodMeal },
            new Wish { Id = "revanche", Text = "Décrocher un poste sur concours", Icon = "etudes", Theme = WishTheme.Career, Cause = "Après le concours raté",
                Measure = w => w.Job != null && w.Job.ExamFee > 0 ? 1 : 0, CanCome = w => w.Job == null || w.Job.ExamFee == 0 },
            new Wish { Id = "annoncer", Text = "Annoncer mon diplôme à la famille", Icon = "telephone", Theme = WishTheme.Friends, Cause = "Après ton diplôme",
                Deed = "appel" },
            new Wish { Id = "arroser", Text = "Fêter mon augmentation au maquis", Icon = "fete", Theme = WishTheme.Party, Cause = "Après ton augmentation",
                Deed = "maquis" },
            new Wish { Id = "amenager", Text = "Décorer mon nouveau chez-moi", Icon = "meuble", Theme = WishTheme.Home, Cause = "Après le déménagement",
                Deed = Buy, Target = 2 },
            new Wish { Id = "panne", Text = "Réparer ce qui est en panne", Icon = "coupure", Theme = WishTheme.Home, Cause = "Après la panne",
                Measure = w => w.HasBreakdown ? 0 : 1, CanCome = w => w.HasBreakdown },
            new Wish { Id = "factures", Text = "Payer mes factures en retard", Icon = "argent", Theme = WishTheme.Money, Cause = "Après l'impayé",
                Measure = w => w.UnpaidMonths == 0 ? 1 : 0, CanCome = w => w.UnpaidMonths > 0 },
            // Ceux-ci ne viennent qu'à un joueur adulte : Love est fermé pour les autres.
            new Wish { Id = "tete_a_tete", Text = "Sortir en tête-à-tête", Icon = "coeur", Theme = WishTheme.Friends, Cause = "Après ton aveu",
                Deed = Love.Outing, CanCome = w => w.Love.IsOpen && (w.Love.Partner != null || w.Love.HasCrush) },
            new Wish { Id = "oui", Text = "Dire oui devant tout le quartier", Icon = "fete", Theme = WishTheme.Friends, Cause = "Après tes fiançailles",
                Measure = w => w.Love.Stage == LoveStage.Married ? 1 : 0, CanCome = w => w.Love.IsOpen && w.Love.Stage >= LoveStage.Engaged },
            new Wish { Id = "changer_idees", Text = "Me changer les idées au maquis", Icon = "fete", Theme = WishTheme.Party, Cause = "Après votre rupture",
                Deed = "maquis", CanCome = w => w.Love.IsOpen },
            new Wish { Id = "histoire", Text = "Lire une histoire à un enfant", Icon = "etudes", Theme = WishTheme.Home, Cause = "Après son arrivée",
                Deed = "enfant_lire", CanCome = w => w.Family.HasLittleOnes },
            new Wish { Id = "devoirs", Text = "Aider deux fois aux devoirs", Icon = "etudes", Theme = WishTheme.Home, Cause = "Après le bulletin",
                Deed = "enfant_devoirs", Target = 2, CanCome = w => w.Family.HasPupils },
        };

        /// <summary>Un ami que l'on n'a pas vu depuis tant de jours manque au personnage.</summary>
        internal const int MissedDays = 5;

        public static readonly IReadOnlyList<Wish> All = Gather();

        static List<Wish> Gather()
        {
            var all = new List<Wish>(Everyday);
            all.AddRange(Born);
            foreach (Neighbour neighbour in Neighbour.All)
            {
                string id = neighbour.Id;
                all.Add(new Wish { Id = ReconcileWith(neighbour), Text = $"Me réconcilier avec {neighbour.Name}", Icon = "coeur", Theme = WishTheme.Friends,
                    Cause = "Après votre dispute", Deed = PardonOf(neighbour), CanCome = w => w.Neighbours.IsUpset(w.Neighbours.Find(id)) });
                all.Add(new Wish { Id = Miss(neighbour), Text = $"Prendre des nouvelles {(StartsWithVowel(neighbour.Name) ? "d'" : "de ")}{neighbour.Name}", Icon = "message", Theme = WishTheme.Friends,
                    Cause = "Ça fait longtemps", Measure = w => w.Neighbours.HasSeen(w.Neighbours.Find(id)) ? 1 : 0, CanCome = w => w.Neighbours.IsMissed(w.Neighbours.Find(id)) });
            }
            return all;
        }

        static bool StartsWithVowel(string name) => "AEIOUÉÈ".Contains(name.Substring(0, 1));

        internal static string ReconcileWith(Neighbour neighbour) => "reconcilier_" + neighbour.Id;
        internal static string Miss(Neighbour neighbour) => "manque_" + neighbour.Id;
        internal static string PardonOf(Neighbour neighbour) => Pardon + neighbour.Id;

        /// <summary>L'émotion, puis le souhait qu'elle fait naître.</summary>
        internal static readonly Dictionary<string, string> ByFeeling = new Dictionary<string, string>
        {
            ["vole"] = "plainte", ["rate"] = "rattraper", ["concours"] = "revanche", ["diplome"] = "annoncer", ["promu"] = "arroser", ["demenage"] = "amenager"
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

        /// <summary>Annoncés par Repairs, Garden et Pastimes.</summary>
        internal const string Repaired = Repair, Harvested = Harvest, CookedWell = GoodMeal;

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
            foreach (Wish wish in Everyday)
            {
                if (!CanAdd(wish)) continue;
                if (wish.ComesFirst) return wish;
                total += WeightOf(wish);
            }
            if (total == 0) return null;
            int draw = world.Random.Next(total);
            foreach (Wish wish in Everyday)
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
        /// <summary>Au-delà, on montre un pourcentage plutôt qu'un compte.</summary>
        public const int CountedUpTo = 25;

        public Wish Wish;
        public int Done;

        public float Share => Math.Min(1f, Done / (float)Wish.Target);
        /// <summary>« 1/3 », ou un pourcentage pour les grands nombres.</summary>
        public string Label => Wish.Target > CountedUpTo ? $"{(int)(Share * 100f)} %" : $"{Done}/{Wish.Target}";
    }
}
