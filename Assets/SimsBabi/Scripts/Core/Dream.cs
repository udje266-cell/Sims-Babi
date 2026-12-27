using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Un pas vers un rêve. Il se compte (Deed) ou se constate dans la vie du joueur (Measure).</summary>
    public sealed class DreamStep
    {
        public string Text;
        public int Target = 1;

        /// <summary>Action annoncée à World.Report. Vide quand Measure suffit.</summary>
        public string Deed = "";
        public Func<World, int> Measure;
    }

    /// <summary>Un rêve de vie, en trois pas. Le caractère en propose trois à la fois, le joueur en poursuit un seul.</summary>
    public sealed class Dream
    {
        public const int StepCount = 3;

        public string Id, Name, Icon;

        /// <summary>Une ligne courte, à l'écran.</summary>
        public string Pitch;
        public WishTheme Theme;

        /// <summary>Traits qui font ce rêve plus que les autres.</summary>
        public string[] Suits;
        public DreamStep[] Steps;

        static DreamStep Do(string text, string deed, int target) => new DreamStep { Text = text, Deed = deed, Target = target };
        static DreamStep Reach(string text, int target, Func<World, int> measure) => new DreamStep { Text = text, Target = target, Measure = measure };
        static DreamStep Be(string text, Func<World, bool> condition) => Reach(text, 1, w => condition(w) ? 1 : 0);

        /// <summary>Le rang sert dans les paquets : on ajoute à la fin, on ne change pas l'ordre.</summary>
        public static readonly IReadOnlyList<Dream> All = new[]
        {
            new Dream { Id = "fortune", Name = "Vivre sans compter", Icon = "argent", Theme = WishTheme.Money, Suits = new[] { "pessimiste", "travailleur" },
                Pitch = "Ne plus jamais regarder les prix.", Steps = new[]
                {
                    Do("Gagner 500 000 F au travail", Wish.Deeds.Earned, 500000),
                    Reach("Avoir 2 000 000 F de côté", 2000000, w => w.Funds),
                    Reach("Avoir 10 000 000 F de côté", 10000000, w => w.Funds)
                } },
            new Dream { Id = "libre", Name = "Ne rien devoir à personne", Icon = "ok", Theme = WishTheme.Money, Suits = new[] { "tetu", "solitaire" },
                Pitch = "Ton toit, ton véhicule, et pas une dette.", Steps = new[]
                {
                    Reach("Avoir 1 000 000 F de côté", 1000000, w => w.Funds),
                    Be("Avoir un véhicule sans crédit", w => w.Garage.Car != null && !w.Garage.IsRented && w.Garage.LoanLeft == 0),
                    Be("Devenir propriétaire", w => w.IsOwner)
                } },

            new Dream { Id = "sommet", Name = "Arriver au sommet", Icon = "trophee", Theme = WishTheme.Career, Suits = new[] { "travailleur", "leve_tot", "nerveux" },
                Pitch = "Le plus haut poste de ton métier.", Steps = new[]
                {
                    Do("Finir 10 journées de travail", Wish.Deeds.DayWorked, 10),
                    Do("Obtenir 2 augmentations", Wish.Deeds.GotRaise, 2),
                    Reach($"Atteindre l'échelon {Job.MaxLevel}", Job.MaxLevel, w => w.Job != null ? w.JobLevel : 0)
                } },
            new Dream { Id = "savoir", Name = "Devenir docteur", Icon = "etudes", Theme = WishTheme.Career, Suits = new[] { "tetu", "nerveux", "solitaire" },
                Pitch = "Le plus haut diplôme de l'université.", Steps = new[]
                {
                    Do("Suivre 10 cours", Activity.Course, 10),
                    Do("Obtenir un diplôme", Wish.Deeds.Graduated, 1),
                    Be("Décrocher un doctorat", w => w.Education == Education.Doctorat)
                } },

            new Dream { Id = "ambiance", Name = "Être de toutes les fêtes", Icon = "fete", Theme = WishTheme.Party, Suits = new[] { "drole", "melomane", "couche_tard", "aventurier" },
                Pitch = "Pas de soirée réussie sans toi.", Steps = new[]
                {
                    Do("Passer 12 soirées au maquis", "maquis", 12),
                    Do("Aller 4 fois à la plage", "bassam", 4),
                    Do("Faire rire les voisins 8 fois", Wish.MadeLaugh, 8)
                } },
            new Dream { Id = "terrain", Name = "La légende du maracana", Icon = "drapeau", Theme = WishTheme.Party, Suits = new[] { "sportif", "neglige" },
                Pitch = "Tout le quartier connaît tes buts.", Steps = new[]
                {
                    Do("Jouer 15 fois au maracana", "football", 15),
                    Do("Manger 10 garbas", "garba", 10),
                    Do("Fêter ça 5 fois au maquis", "maquis", 5)
                } },

            new Dream { Id = "quartier", Name = "L'ami de tout le quartier", Icon = "groupe", Theme = WishTheme.Friends, Suits = new[] { "sociable", "optimiste", "drole" },
                Pitch = "Huit voisins, huit portes ouvertes.", Steps = new[]
                {
                    Reach("Rencontrer les 8 voisins", 8, w => w.Neighbours.MetCount),
                    Reach("Avoir 4 voisins amis", 4, w => w.Neighbours.FriendCount),
                    Reach("Avoir 8 voisins amis", 8, w => w.Neighbours.FriendCount)
                } },
            new Dream { Id = "liens", Name = "Des liens pour la vie", Icon = "coeur", Theme = WishTheme.Friends, Suits = new[] { "zen", "optimiste" },
                Pitch = "Peu de monde, mais pour toujours.", Steps = new[]
                {
                    Do("Appeler 10 fois la famille", "appel", 10),
                    Do("Faire 6 fois à manger à un voisin", Wish.FedNeighbour, 6),
                    Be("Avoir un voisin ami proche", w => w.Neighbours.Closest.Level == BondLevel.Close)
                } },

            new Dream { Id = "maison", Name = "Bâtir la maison familiale", Icon = "maison", Theme = WishTheme.Home, Suits = new[] { "maniaque", "bricoleur", "pantouflard" },
                Pitch = "Une villa à toi, où tout le monde a sa place.", Steps = new[]
                {
                    Be("Avoir un terrain ou un toit à moi", w => w.IsOwner || w.HasSite),
                    Be("Habiter une villa qui est à moi", w => w.IsOwner && w.MainHousing >= HousingType.Villa),
                    Reach("Installer 25 meubles", 25, w => w.IsStaying ? 0 : w.Furniture.Count)
                } },
            new Dream { Id = "cocon", Name = "Le cocon parfait", Icon = "lampe", Theme = WishTheme.Home, Suits = new[] { "pantouflard", "paresseux", "maniaque", "solitaire", "bricoleur" },
                Pitch = "Être mieux chez toi que partout ailleurs.", Steps = new[]
                {
                    Reach("Avoir télé, radio et canapé", 3, w => (w.Owns("tv") ? 1 : 0) + (w.Owns("radio") ? 1 : 0) + (w.Owns("sofa") ? 1 : 0)),
                    Do("Acheter 15 meubles", Wish.Deeds.FurnitureBought, 15),
                    Do("Réparer 5 pannes de mes mains", Wish.Repaired, 5)
                } },

            new Dream { Id = "table", Name = "La meilleure table du quartier", Icon = "cuisine", Theme = WishTheme.Food, Suits = new[] { "cordon_bleu", "sociable" },
                Pitch = "On sent ta cuisine depuis la rue.", Steps = new[]
                {
                    Do("Cuisiner 20 repas", Wish.Deeds.Cooked, 20),
                    Reach("Atteindre le niveau 5 en cuisine", 5, w => w.Skills.Level(Skill.Cooking)),
                    Do("Faire 8 fois à manger à un voisin", Wish.FedNeighbour, 8)
                } },
            new Dream { Id = "terre", Name = "Vivre de mes mains", Icon = "plante", Theme = WishTheme.Food, Suits = new[] { "main_verte", "aventurier", "zen" },
                Pitch = "Le potager, la lagune, et rien d'autre.", Steps = new[]
                {
                    Do("Faire 6 récoltes", Wish.Harvested, 6),
                    Reach("Atteindre le niveau 5 au jardin", 5, w => w.Skills.Level(Skill.Gardening)),
                    Reach("Atteindre le niveau 5 à la pêche", 5, w => w.Skills.Level(Skill.Fishing))
                } },
        };

        public static int IndexOf(Dream dream)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == dream) return i;
            return -1;
        }

        /// <summary>Null si l'identifiant est inconnu.</summary>
        public static Dream Find(string id)
        {
            foreach (Dream dream in All)
                if (dream.Id == id) return dream;
            return null;
        }
    }

    /// <summary>Un petit avantage, pour toujours, payé en points de bonheur et jamais en argent.</summary>
    public sealed class Perk
    {
        public string Id, Name, Icon, Description;
        public int Price;

        /// <summary>Besoin qui baisse moins vite.</summary>
        public NeedType? Need;
        public float Drain = 1f;

        /// <summary>Durée des émotions agréables, force des désagréables, apprentissage, amitié gagnée.</summary>
        public float JoyTime = 1f, PainPoints = 1f, Learning = 1f, Friendship = 1f;

        /// <summary>Remplit les besoins une fois ; il se reprend un autre jour.</summary>
        public bool IsTreat;

        /// <summary>Le rang sert dans les paquets : on ajoute à la fin, on ne change pas l'ordre.</summary>
        public static readonly IReadOnlyList<Perk> All = new[]
        {
            new Perk { Id = "journee", Name = "Journée de rêve", Icon = "soleil", Price = 100, IsTreat = true, Description = "Tous tes besoins au plus haut." },
            new Perk { Id = "appetit", Name = "Petit appétit", Icon = "faim", Price = 150, Need = NeedType.Hunger, Drain = 0.75f, Description = "La faim vient moins vite." },
            new Perk { Id = "frais", Name = "Toujours frais", Icon = "hygiene", Price = 150, Need = NeedType.Hygiene, Drain = 0.75f, Description = "Tu te salis moins vite." },
            new Perk { Id = "vessie", Name = "Longue route", Icon = "vessie", Price = 150, Need = NeedType.Bladder, Drain = 0.5f, Description = "Tu tiens deux fois plus." },
            new Perk { Id = "dormeur", Name = "Bon dormeur", Icon = "lit", Price = 200, Need = NeedType.Energy, Drain = 0.8f, Description = "La fatigue vient moins vite." },
            new Perk { Id = "coeur", Name = "Cœur léger", Icon = "coeur", Price = 250, JoyTime = 1.5f, Description = "Les bons moments durent plus." },
            new Perk { Id = "peau", Name = "Peau dure", Icon = "pluie", Price = 250, PainPoints = 0.7f, Description = "Les mauvais te touchent moins." },
            new Perk { Id = "reputation", Name = "Bonne réputation", Icon = "groupe", Price = 300, Friendship = 1.25f, Description = "Les voisins t'aiment plus vite." },
            new Perk { Id = "esprit", Name = "Esprit vif", Icon = "lecture", Price = 300, Learning = 1.2f, Description = "Tu apprends tout plus vite." },
        };

        public static int IndexOf(Perk perk)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == perk) return i;
            return -1;
        }

        public static Perk Find(string id)
        {
            foreach (Perk perk in All)
                if (perk.Id == id) return perk;
            return null;
        }
    }

    /// <summary>Le rêve que poursuit le personnage, ceux qu'il a déjà vécus, son bonheur et ce qu'il en a fait.</summary>
    public sealed class Dreams
    {
        public const int Choices = 3, StepJoy = 40, DreamJoy = 150;
        const int FirstTheme = 5, SecondTheme = 3, PerTraitTheme = 2, PerSuit = 4;

        readonly World world;
        readonly int[] done = new int[Dream.StepCount];
        readonly List<Dream> lived = new List<Dream>();
        readonly List<Perk> perks = new List<Perk>();
        int treatDay = -1;

        internal Dreams(World world) => this.world = world;

        /// <summary>Null tant que le joueur n'a pas choisi, ou quand le dernier rêve vient de se réaliser.</summary>
        public Dream Current { get; private set; }

        /// <summary>Points de bonheur à dépenser.</summary>
        public int Joy { get; private set; }

        /// <summary>Rêves réalisés, du plus ancien au plus récent.</summary>
        public IReadOnlyList<Dream> Lived => lived;

        public int DoneOf(int step) => done[step];
        public bool IsStepDone(int step) => Current != null && done[step] >= Current.Steps[step].Target;
        public int StepsDone
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Dream.StepCount; i++)
                    if (IsStepDone(i)) count++;
                return count;
            }
        }

        // ---------------------------------------------------------------- Choisir

        /// <summary>Les trois rêves que son caractère lui souffle, le plus fort d'abord, de trois thèmes différents si possible.</summary>
        public List<Dream> Proposals()
        {
            var open = new List<Dream>();
            foreach (Dream dream in Dream.All)
                if (dream != Current && !lived.Contains(dream) && !IsAlreadyTrue(dream)) open.Add(dream);
            // Tout est vécu : les plus anciens reviennent, le jeu n'a pas de fin.
            foreach (Dream dream in lived)
                if (open.Count < Choices && dream != Current && !IsAlreadyTrue(dream)) open.Add(dream);

            var chosen = new List<Dream>();
            while (chosen.Count < Choices && open.Count > 0)
            {
                Dream best = null;
                foreach (Dream dream in open)
                    if (best == null || ScoreOf(dream, chosen) > ScoreOf(best, chosen)) best = dream;
                chosen.Add(best);
                open.Remove(best);
            }
            return chosen;
        }

        /// <summary>Un rêve dont tout est déjà là n'en est plus un.</summary>
        bool IsAlreadyTrue(Dream dream)
        {
            foreach (DreamStep step in dream.Steps)
                if (step.Measure == null || step.Measure(world) < step.Target) return false;
            return true;
        }

        int ScoreOf(Dream dream, List<Dream> chosen)
        {
            int score = dream.Theme == world.Persona.First ? FirstTheme : dream.Theme == world.Persona.Second ? SecondTheme : 0;
            foreach (Trait trait in world.Traits.Chosen)
                score += (trait.Theme == dream.Theme ? PerTraitTheme : 0) + (Array.IndexOf(dream.Suits, trait.Id) >= 0 ? PerSuit : 0);
            return chosen.Exists(other => other.Theme == dream.Theme) ? score - 100 : score;
        }

        /// <summary>Le trait qui explique ce rêve, ou null s'il vient du reste de son caractère.</summary>
        public Trait ReasonFor(Dream dream)
        {
            foreach (Trait trait in world.Traits.Chosen)
                if (Array.IndexOf(dream.Suits, trait.Id) >= 0) return trait;
            return null;
        }

        /// <summary>Choisit l'un des rêves proposés. Changer en route fait perdre les pas déjà faits, jamais le bonheur.</summary>
        public bool Choose(string id)
        {
            Dream dream = Dream.Find(id);
            if (dream == null || !world.Traits.AreChosen || !Proposals().Contains(dream)) return false;
            Current = dream;
            // Ce qui est déjà vrai est acquis, mais ne rapporte rien : changer sans cesse de rêve n'enrichit pas.
            for (int i = 0; i < Dream.StepCount; i++)
            {
                DreamStep step = dream.Steps[i];
                done[i] = step.Measure != null ? Math.Max(0, Math.Min(step.Target, step.Measure(world))) : 0;
            }
            world.Feelings.Feel("espoir");
            world.Notify($"Ton rêve : {dream.Name}.");
            return true;
        }

        // ---------------------------------------------------------------- Avancer

        internal void Gain(int joy) => Joy += joy;

        internal void OnDeed(string deed, int amount)
        {
            if (Current == null) return;
            for (int i = 0; i < Dream.StepCount; i++)
                if (Current.Steps[i].Deed == deed) Advance(i, Math.Min(Current.Steps[i].Target, done[i] + amount));
        }

        /// <summary>Regarde où en est sa vie. Un pas franchi le reste, même si l'argent repart.</summary>
        internal void Update()
        {
            if (Current == null) return;
            for (int i = 0; i < Dream.StepCount && Current != null; i++)
            {
                DreamStep step = Current.Steps[i];
                if (step.Measure != null && !IsStepDone(i)) Advance(i, Math.Min(step.Target, step.Measure(world)));
            }
            if (Current != null && StepsDone == Dream.StepCount) ComeTrue();
        }

        void Advance(int step, int value)
        {
            if (IsStepDone(step)) return;
            done[step] = Math.Max(0, value);
            if (!IsStepDone(step)) return;
            Joy += StepJoy;
            if (StepsDone == Dream.StepCount) return;
            world.Feelings.Feel("progres");
            world.Notify($"Un pas vers ton rêve : {Current.Steps[step].Text}. +{StepJoy} bonheur.");
        }

        void ComeTrue()
        {
            Dream dream = Current;
            Current = null;
            Array.Clear(done, 0, done.Length);
            lived.Remove(dream);
            lived.Add(dream);
            Joy += DreamJoy;
            world.Player.Needs[NeedType.Fun] = Needs.Max;
            world.Feelings.Feel("accompli");
            world.Notify($"Rêve réalisé : {dream.Name} ! +{DreamJoy} bonheur. Un autre rêve t'attend.");
        }

        // ---------------------------------------------------------------- Avantages

        public bool Has(Perk perk) => perks.Contains(perk);

        /// <summary>Null si on peut le prendre, sinon la raison, assez courte pour un bouton.</summary>
        public string WhyCannotTake(Perk perk)
        {
            if (Has(perk)) return "À toi";
            if (perk.IsTreat && treatDay == world.Clock.Day) return "Demain";
            return Joy < perk.Price ? $"Encore {perk.Price - Joy}" : null;
        }

        public bool Take(Perk perk)
        {
            if (perk == null || WhyCannotTake(perk) != null) return false;
            Joy -= perk.Price;
            if (perk.IsTreat)
            {
                treatDay = world.Clock.Day;
                for (int i = 0; i < Needs.Count; i++) world.Player.Needs[(NeedType)i] = Needs.Max;
            }
            else perks.Add(perk);
            world.Notify($"{perk.Name} : {perk.Description}");
            return true;
        }

        internal float DrainOf(int need)
        {
            float rate = 1f;
            foreach (Perk perk in perks)
                if (perk.Need == (NeedType)need) rate *= perk.Drain;
            return rate;
        }

        internal float JoyTime => Product(perk => perk.JoyTime);
        internal float PainPoints => Product(perk => perk.PainPoints);
        internal float Learning => Product(perk => perk.Learning);
        internal float Friendship => Product(perk => perk.Friendship);

        float Product(Func<Perk, float> rate)
        {
            float product = 1f;
            foreach (Perk perk in perks) product *= rate(perk);
            return product;
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            data.dream = Current != null ? Current.Id : "";
            data.dreamSteps = (int[])done.Clone();
            foreach (Dream dream in lived) data.dreamsLived.Add(dream.Id);
            data.joy = Joy;
            foreach (Perk perk in perks) data.perks.Add(perk.Id);
            data.treatDay = treatDay;
        }

        internal void LoadFrom(SaveData data)
        {
            Current = Dream.Find(data.dream);
            for (int i = 0; i < done.Length; i++) done[i] = data.dreamSteps != null && i < data.dreamSteps.Length ? data.dreamSteps[i] : 0;
            lived.Clear();
            foreach (string id in data.dreamsLived)
                if (Dream.Find(id) != null) lived.Add(Dream.Find(id));
            Joy = data.joy;
            perks.Clear();
            foreach (string id in data.perks)
                if (Perk.Find(id) != null) perks.Add(Perk.Find(id));
            treatDay = data.treatDay;
        }
    }
}
