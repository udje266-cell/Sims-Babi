using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Personne ne grandit au-delà de l'adolescence.</summary>
    public enum ChildStage : byte { Baby, Child, Teen }

    public enum ChildOrigin : byte { Birth, Adoption, Cousin }

    /// <summary>Ce que l'on donne à un enfant ; son caractère en vient (voir Family.GiveTrait).</summary>
    public enum CareKind : byte { Tender, Play, Mind, Rules, Alone }

    public enum HomeworkState : byte { None, ToDo, DoneAlone, DoneTogether }

    /// <summary>Un bébé, un enfant ou un adolescent du jeu, qui vit chez le joueur. Ce n'est jamais un adulte : aucune règle de Love ne le connaît.</summary>
    public sealed class Child
    {
        /// <summary>Sa place dans la famille, de 0 à Family.MaxChildren - 1. Elle ne change pas.</summary>
        public int Slot { get; internal set; }
        public string Name { get; internal set; } = "";
        public bool IsGirl { get; internal set; }
        public ChildStage Stage { get; internal set; }
        public ChildOrigin Origin { get; internal set; }

        /// <summary>Pour que son visage reste le même.</summary>
        public byte LookSeed { get; internal set; }

        /// <summary>Le joueur choisit son prénom une fois. Un petit cousin a déjà le sien.</summary>
        public bool IsNamed { get; internal set; }

        /// <summary>Minutes de jeu passées à cet âge, le joueur connecté.</summary>
        public double Minutes { get; internal set; }

        public Needs Needs { get; } = new Needs(80f);

        /// <summary>De 0 à 100 : la complicité avec le joueur.</summary>
        public float Closeness { get; internal set; } = 50f;

        /// <summary>De 5 à 20, comme sur un bulletin.</summary>
        public float Grade { get; internal set; } = 12f;
        public bool IsPrivateSchool { get; internal set; }
        public HomeworkState Homework { get; internal set; }

        /// <summary>Dernier jour où il est allé à l'école, et jours d'école depuis le dernier bulletin.</summary>
        internal int LastSchoolDay = -1, SchoolDays;

        /// <summary>Dernier jour où on l'a félicité, puis repris.</summary>
        internal int PraiseDay = -1, ScoldDay = -1;

        /// <summary>Soins reçus depuis son dernier trait, rangés par CareKind.</summary>
        internal readonly int[] Cares = new int[5];

        /// <summary>Ce que ses jours à la maison ont coûté, payé en fin de mois.</summary>
        internal int Due;

        internal readonly List<Trait> OwnTraits = new List<Trait>();
        public IReadOnlyList<Trait> Traits => OwnTraits;
        public bool Has(string trait) => OwnTraits.Exists(each => each.Id == trait);

        public const string IdPrefix = "enfant";
        public string Id => IdPrefix + Slot;

        public string Kin => Origin == ChildOrigin.Cousin ? IsGirl ? "petite cousine" : "petit cousin" : IsGirl ? "fille" : "fils";
        public string Pronoun => IsGirl ? "Elle" : "Il";

        public string StageLabel => Stage == ChildStage.Baby ? "Bébé" : Stage == ChildStage.Child ? "Enfant" : IsGirl ? "Adolescente" : "Adolescent";

        public string ClosenessLabel => Closeness >= 75f ? "Très proche de toi" : Closeness >= 45f ? "Bien avec toi" : "A besoin de toi";

        Neighbour person;

        /// <summary>Le même, vu comme une personne : toujours mineur, et jamais dans la liste des voisins ni de la famille adulte.</summary>
        public Neighbour Person
        {
            get
            {
                if (person == null || person.Name != Name || person.IsWoman != IsGirl)
                    person = new Neighbour { Id = Id, Name = Name, IsWoman = IsGirl, Kin = Kin, IsAdult = false, Trade = "", Character = new string[0], News = new string[0] };
                return person;
            }
        }
    }

    /// <summary>Un geste du joueur envers un enfant. Le rang sert dans les paquets : on ajoute à la fin.</summary>
    public sealed class CareAct
    {
        public string Id, Label, Icon;

        /// <summary>Ce que fait le joueur, à l'écran, et ce que fait l'enfant pendant ce temps (null : rien de spécial).</summary>
        public Activity Activity, Together;

        public CareKind Kind;
        public float Hunger, Energy, Hygiene, Fun, Social, Closeness = 2f;
        public bool ForBaby, ForChild, ForTeen;

        /// <summary>Le besoin qui doit avoir baissé pour que le geste serve ; null = aucun.</summary>
        public NeedType? Need;

        /// <summary>Dit au joueur une fois fait ; {enfant} devient le prénom.</summary>
        public string Done;

        public const string Praise = "feliciter", Scold = "parler", Homework = "devoirs", Meal = "repas", Story = "lire";

        public bool Fits(ChildStage stage) => stage == ChildStage.Baby ? ForBaby : stage == ChildStage.Child ? ForChild : ForTeen;

        static Activity Doing(string id, string name, float minutes, float energy = 0f, float fun = 0f, float social = 0f) =>
            new Activity { Id = "enfant_" + id, Name = name, Minutes = minutes, Outside = false, Energy = energy, Fun = fun, Social = social };

        /// <summary>L'école, puis ce que l'enfant fait à la maison.</summary>
        public static readonly Activity School = new Activity { Id = "enfant_ecole", Name = "À l'école", Minutes = 480, Outside = true };
        public static readonly Activity Playing = Doing("joue", "Joue", 30f, fun: 25f);
        public static readonly Activity DoingHomework = Doing("cahiers", "Fait ses devoirs", 30f);
        public static readonly Activity Listening = Doing("ecoute", "Écoute une histoire", 25f);

        public static readonly IReadOnlyList<CareAct> All = new[]
        {
            new CareAct { Id = "biberon", Label = "Donner le biberon", Icon = "faim", Activity = Doing("biberon", "Donne le biberon", 15f), Kind = CareKind.Tender,
                Hunger = 65f, Social = 8f, ForBaby = true, Need = NeedType.Hunger, Done = "{enfant} a tout bu." },
            new CareAct { Id = "couche", Label = "Changer la couche", Icon = "menage", Activity = Doing("couche", "Change la couche", 10f), Kind = CareKind.Tender,
                Hygiene = 55f, ForBaby = true, Need = NeedType.Hygiene, Done = "Couche propre. {enfant} approuve." },
            new CareAct { Id = "bain", Label = "Donner le bain", Icon = "hygiene", Activity = Doing("bain", "Donne le bain", 25f), Kind = CareKind.Tender,
                Hygiene = 100f, Fun = 10f, ForBaby = true, ForChild = true, Need = NeedType.Hygiene, Done = "Bain donné. {enfant} sent bon le savon." },
            new CareAct { Id = "porter", Label = "Porter", Icon = "groupe", Activity = Doing("porter", "Porte le bébé", 15f, social: 8f), Kind = CareKind.Tender,
                Social = 40f, ForBaby = true, Need = NeedType.Social, Done = "{enfant} s'est calé contre ton épaule." },
            new CareAct { Id = "endormir", Label = "Bercer", Icon = "lune", Activity = Doing("bercer", "Berce le bébé", 20f), Kind = CareKind.Tender,
                Energy = 70f, ForBaby = true, Need = NeedType.Energy, Done = "{enfant} dort. Marche doucement." },
            new CareAct { Id = "caliner", Label = "Faire un câlin", Icon = "humeur", Activity = Doing("caliner", "Fait un gros câlin", 6f, social: 8f), Kind = CareKind.Tender,
                Social = 35f, ForBaby = true, ForChild = true, Need = NeedType.Social, Done = "Un câlin, et {enfant} repart en souriant." },
            new CareAct { Id = "jouer", Label = "Jouer ensemble", Icon = "loisirs", Activity = Doing("jouer", "Joue avec un enfant", 30f, energy: -5f, fun: 15f, social: 8f), Together = Playing, Kind = CareKind.Play,
                Fun = 50f, Social = 10f, ForBaby = true, ForChild = true, ForTeen = true, Need = NeedType.Fun, Done = "Partie terminée. {enfant} dit avoir gagné." },
            new CareAct { Id = Story, Label = "Lire une histoire", Icon = "etudes", Activity = Doing("lire", "Lit une histoire", 25f, fun: 5f, social: 6f), Together = Listening, Kind = CareKind.Mind,
                Fun = 20f, Social = 20f, ForBaby = true, ForChild = true, Need = NeedType.Social, Done = "{enfant} veut encore la page du crocodile." },
            new CareAct { Id = Meal, Label = "Préparer son repas", Icon = "cuisine", Activity = Doing("repas", "Prépare un repas", 30f), Kind = CareKind.Tender,
                Hunger = 60f, ForChild = true, ForTeen = true, Need = NeedType.Hunger, Done = "Assiette vide. {enfant} a bien mangé." },
            new CareAct { Id = Homework, Label = "Aider aux devoirs", Icon = "etudes", Activity = Doing("devoirs", "Aide aux devoirs", 30f, energy: -4f), Together = DoingHomework, Kind = CareKind.Mind,
                Closeness = 3f, ForChild = true, ForTeen = true, Done = "Devoirs faits, ensemble. {enfant} a compris." },
            new CareAct { Id = "discuter", Label = "Discuter", Icon = "social", Activity = Doing("discuter", "Discute en famille", 20f, social: 15f), Kind = CareKind.Tender,
                Social = 40f, Closeness = 3f, ForChild = true, ForTeen = true, Need = NeedType.Social, Done = "{enfant} t'a raconté sa journée, avec les détails." },
            new CareAct { Id = Praise, Label = "Féliciter", Icon = "etoile", Activity = Doing("feliciter", "Félicite un enfant", 4f), Kind = CareKind.Mind,
                Fun = 15f, Closeness = 4f, ForChild = true, ForTeen = true, Done = "{enfant} est tout fier de lui.|{enfant} est toute fière d'elle." },
            new CareAct { Id = Scold, Label = "Rappeler les règles", Icon = "ok", Activity = Doing("parler", "Parle calmement", 8f), Kind = CareKind.Rules,
                Closeness = 0f, ForChild = true, ForTeen = true, Done = "Tu as parlé calmement. {enfant} a compris." },
        };

        public static int IndexOf(CareAct act)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == act) return i;
            return -1;
        }

        public static CareAct Find(string id)
        {
            foreach (CareAct act in All)
                if (act.Id == id) return act;
            return null;
        }

        internal static Activity FindActivity(string id)
        {
            if (id == School.Id) return School;
            if (id == Playing.Id) return Playing;
            if (id == DoingHomework.Id) return DoingHomework;
            if (id == Listening.Id) return Listening;
            foreach (CareAct act in All)
                if (act.Activity.Id == id) return act.Activity;
            return null;
        }
    }
}
