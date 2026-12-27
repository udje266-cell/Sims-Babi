using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Un trait de caractère. Le joueur en choisit trois, une fois pour toutes : ils changent les besoins,
    /// les émotions, l'apprentissage, les souhaits, et ce que le personnage fait quand on ne lui demande rien.
    /// </summary>
    public sealed class Trait
    {
        /// <summary>Traits d'un personnage.</summary>
        public const int PerPerson = 3;

        public string Id, Name, Feminine, Icon;

        /// <summary>Une ligne courte, à l'écran.</summary>
        public string Description;

        /// <summary>Souhaits qui reviennent plus souvent ; null = aucun en particulier.</summary>
        public WishTheme? Theme;

        /// <summary>Compétence qui monte une fois et demie plus vite.</summary>
        public Skill? Talent;

        /// <summary>Besoin qui baisse plus ou moins vite que chez les autres.</summary>
        public NeedType? Need;
        public float Drain = 1f;

        /// <summary>Durée des émotions agréables.</summary>
        public float JoyTime = 1f;

        /// <summary>Force des émotions désagréables sur l'humeur.</summary>
        public float PainPoints = 1f;

        /// <summary>Vitesse d'apprentissage, toutes compétences confondues.</summary>
        public float Learning = 1f;

        /// <summary>Meubles vers lesquels il va de lui-même.</summary>
        public string[] Likes = { };

        /// <summary>Meuble sans lequel l'habitude n'a pas de sens ; null = aucun.</summary>
        public string HabitNeeds;

        /// <summary>Ce qu'il fait chez lui quand il est libre.</summary>
        public Activity Habit;

        public string NameFor(bool isWoman) => isWoman && Feminine != null ? Feminine : Name;

        static Activity Doing(string id, string name, float minutes, float fun = 6f, float energy = 0f, float hygiene = 0f, float social = 0f) =>
            new Activity { Id = Activity.HabitPrefix + id, Name = name, Minutes = minutes, Outside = false, Fun = fun, Energy = energy, Hygiene = hygiene, Social = social };

        /// <summary>Le rang sert dans les paquets : on ajoute à la fin, on ne change pas l'ordre.</summary>
        public static readonly IReadOnlyList<Trait> All = new[]
        {
            new Trait { Id = "sociable", Name = "Sociable", Icon = "groupe", Theme = WishTheme.Friends, Need = NeedType.Social, Drain = 1.3f,
                Description = "La solitude te pèse vite.",
                Habit = Doing("sociable", "Salue les voisins par la fenêtre", 15f, social: 8f) },
            new Trait { Id = "solitaire", Name = "Solitaire", Icon = "maison", Theme = WishTheme.Home, Need = NeedType.Social, Drain = 0.5f,
                Description = "Tu es bien sans personne.",
                Habit = Doing("solitaire", "Lit dans son coin", 25f, 9f) },
            new Trait { Id = "drole", Name = "Drôle", Icon = "humeur", Theme = WishTheme.Party,
                Description = "On rit toujours quand tu discutes.",
                Habit = Doing("drole", "Répète une blague", 15f) },
            new Trait { Id = "melomane", Name = "Mélomane", Icon = "radio", Theme = WishTheme.Party, Need = NeedType.Fun, Drain = 1.15f, Likes = new[] { "radio" },
                Description = "La radio te met de bonne humeur.",
                Habit = Doing("melomane", "Chante à tue-tête", 20f, 9f) },
            new Trait { Id = "tetu", Name = "Têtu", Feminine = "Têtue", Icon = "cadenas", Theme = WishTheme.Career,
                Description = "Ta mauvaise humeur ne te ralentit pas.",
                Habit = Doing("tetu", "Refait ses calculs", 20f, 4f) },
            new Trait { Id = "optimiste", Name = "Optimiste", Icon = "soleil", Theme = WishTheme.Friends, JoyTime = 1.5f,
                Description = "Tes bons moments durent plus longtemps.",
                Habit = Doing("optimiste", "Fait des projets", 20f) },
            new Trait { Id = "pessimiste", Name = "Pessimiste", Icon = "pluie", Theme = WishTheme.Money, JoyTime = 0.7f,
                Description = "Un échec ne te déçoit jamais.",
                Habit = Doing("pessimiste", "Prévoit le pire", 15f, 3f) },
            new Trait { Id = "zen", Name = "Zen", Icon = "pause", Theme = WishTheme.Home, PainPoints = 0.5f,
                Description = "Les mauvais moments te touchent moins.",
                Habit = Doing("zen", "Médite", 25f, 8f, 3f) },
            new Trait { Id = "nerveux", Name = "Nerveux", Feminine = "Nerveuse", Icon = "alerte", Theme = WishTheme.Career, PainPoints = 1.4f, Learning = 1.15f,
                Description = "Tu apprends vite, un rien te contrarie.",
                Habit = Doing("nerveux", "Tourne en rond", 15f, 3f) },
            new Trait { Id = "maniaque", Name = "Maniaque", Icon = "menage", Theme = WishTheme.Home,
                Description = "La saleté te gêne vite.",
                Habit = Doing("maniaque", "Range la maison", 25f, 7f, -2f) },
            new Trait { Id = "neglige", Name = "Négligé", Feminine = "Négligée", Icon = "vetement", Theme = WishTheme.Party, Need = NeedType.Hygiene, Drain = 0.7f,
                Description = "La saleté ne te gêne jamais.",
                Habit = Doing("neglige", "Traîne en pyjama", 20f, 7f) },
            new Trait { Id = "travailleur", Name = "Travailleur", Feminine = "Travailleuse", Icon = "travail", Theme = WishTheme.Career,
                Description = "Tu gagnes un peu plus au travail.",
                Habit = Doing("travailleur", "Prépare sa journée", 20f, 5f) },
            new Trait { Id = "paresseux", Name = "Paresseux", Feminine = "Paresseuse", Icon = "lit", Theme = WishTheme.Home, Need = NeedType.Energy, Drain = 1.15f, Likes = new[] { "sofa" },
                Description = "Tu aimes le canapé, le travail te vide.",
                Habit = Doing("paresseux", "Ne fait rien, exprès", 25f, 7f, 4f) },
            new Trait { Id = "aventurier", Name = "Aventurier", Feminine = "Aventurière", Icon = "sortie", Theme = WishTheme.Party, Need = NeedType.Fun, Drain = 1.2f,
                Description = "Chaque sortie te fait du bien.",
                Habit = Doing("aventurier", "Rêve devant une carte", 20f) },
            new Trait { Id = "pantouflard", Name = "Pantouflard", Feminine = "Pantouflarde", Icon = "tele", Theme = WishTheme.Home, Likes = new[] { "tv", "sofa" },
                Description = "La télé et le canapé te suffisent.",
                Habit = Doing("pantouflard", "Refait la déco dans sa tête", 20f) },
            new Trait { Id = "leve_tot", Name = "Lève-tôt", Icon = "horloge", Theme = WishTheme.Career,
                Description = "Tu es de bonne humeur le matin.",
                Habit = Doing("leve_tot", "S'étire", 15f, 5f, 3f) },
            new Trait { Id = "couche_tard", Name = "Couche-tard", Icon = "lune", Theme = WishTheme.Party,
                Description = "Tu es de bonne humeur le soir.",
                Habit = Doing("couche_tard", "Regarde les étoiles", 20f, 8f) },
            new Trait { Id = "cordon_bleu", Name = "Cordon-bleu", Icon = "cuisine", Theme = WishTheme.Food, Talent = Skill.Cooking,
                Description = "Tu progresses vite en cuisine.",
                HabitNeeds = "stove", Habit = Doing("cordon_bleu", "Invente une recette", 20f) },
            new Trait { Id = "bricoleur", Name = "Bricoleur", Feminine = "Bricoleuse", Icon = "meuble", Theme = WishTheme.Home, Talent = Skill.Repair,
                Description = "Tu progresses vite en réparation.",
                Habit = Doing("bricoleur", "Resserre des vis", 20f) },
            new Trait { Id = "main_verte", Name = "Main verte", Icon = "plante", Theme = WishTheme.Food, Talent = Skill.Gardening,
                Description = "Tu progresses vite au jardin.",
                HabitNeeds = "plant", Habit = Doing("main_verte", "Parle à ses plantes", 20f, 8f) },
            new Trait { Id = "sportif", Name = "Sportif", Feminine = "Sportive", Icon = "trophee", Theme = WishTheme.Party, Need = NeedType.Energy, Drain = 0.85f,
                Description = "Tu te fatigues moins vite.",
                Habit = Doing("sportif", "Fait des pompes", 15f, 8f, -3f, -5f) },
        };

        static readonly string[,] Opposites =
        {
            { "sociable", "solitaire" }, { "optimiste", "pessimiste" }, { "zen", "nerveux" }, { "maniaque", "neglige" },
            { "travailleur", "paresseux" }, { "sportif", "paresseux" }, { "aventurier", "pantouflard" }, { "leve_tot", "couche_tard" }
        };

        public bool IsOpposite(Trait other)
        {
            for (int i = 0; i < Opposites.GetLength(0); i++)
                if (Opposites[i, 0] == Id && Opposites[i, 1] == other.Id || Opposites[i, 1] == Id && Opposites[i, 0] == other.Id) return true;
            return false;
        }

        public static int IndexOf(Trait trait)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == trait) return i;
            return -1;
        }

        /// <summary>Null si l'identifiant est inconnu.</summary>
        public static Trait Find(string id)
        {
            foreach (Trait trait in All)
                if (trait.Id == id) return trait;
            return null;
        }
    }

    /// <summary>Les trois traits d'un personnage, ou aucun tant qu'il ne les a pas choisis.</summary>
    public sealed class Traits
    {
        const float TalentRate = 1.5f;
        const char Separator = ',';

        readonly List<Trait> chosen = new List<Trait>();
        readonly float[] drains = new float[Needs.Count];

        internal Traits() => Measure();

        public IReadOnlyList<Trait> Chosen => chosen;
        public bool AreChosen => chosen.Count == Trait.PerPerson;

        public float JoyTime { get; private set; }
        public float PainPoints { get; private set; }

        public bool Has(string id)
        {
            foreach (Trait trait in chosen)
                if (trait.Id == id) return true;
            return false;
        }

        /// <summary>Vitesse à laquelle ce besoin baisse ; 1 comme tout le monde.</summary>
        public float DrainOf(int need) => drains[need];

        public float LearningOf(Skill skill)
        {
            float rate = 1f;
            foreach (Trait trait in chosen) rate *= trait.Learning * (trait.Talent == skill ? TalentRate : 1f);
            return rate;
        }

        /// <summary>Lit « drole,tetu,zen ». Null si ce n'est pas trois traits différents qui vont ensemble.</summary>
        public static List<Trait> Parse(string ids)
        {
            string[] parts = (ids ?? "").Split(Separator);
            if (parts.Length != Trait.PerPerson) return null;
            var traits = new List<Trait>();
            foreach (string id in parts)
            {
                Trait trait = Trait.Find(id);
                if (trait == null || traits.Contains(trait)) return null;
                foreach (Trait other in traits)
                    if (trait.IsOpposite(other)) return null;
                traits.Add(trait);
            }
            return traits;
        }

        public static string Join(IEnumerable<Trait> traits)
        {
            string ids = "";
            foreach (Trait trait in traits) ids += (ids.Length > 0 ? Separator.ToString() : "") + trait.Id;
            return ids;
        }

        internal string Ids => Join(chosen);

        internal void Set(List<Trait> traits)
        {
            chosen.Clear();
            if (traits != null) chosen.AddRange(traits);
            Measure();
        }

        void Measure()
        {
            JoyTime = PainPoints = 1f;
            for (int i = 0; i < drains.Length; i++) drains[i] = 1f;
            foreach (Trait trait in chosen)
            {
                JoyTime *= trait.JoyTime;
                PainPoints *= trait.PainPoints;
                if (trait.Need.HasValue) drains[(int)trait.Need.Value] *= trait.Drain;
            }
        }
    }
}
