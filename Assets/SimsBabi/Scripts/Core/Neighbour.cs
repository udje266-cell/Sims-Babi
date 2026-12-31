using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Un habitant du quartier : les huit mêmes pour tout le monde, mais chaque joueur a sa propre histoire avec eux (voir Bond).</summary>
    public sealed class Neighbour
    {
        public string Id, Name;

        /// <summary>Son premier métier ; il peut en changer (voir Quarter).</summary>
        public string Trade;
        public bool IsWoman;

        /// <summary>Pour un parent du joueur : « cousin », « tante »... Null pour un voisin.</summary>
        public string Kin;

        /// <summary>À dire pour chaque voisin : sans cela, il ne se fiance ni ne se marie jamais (voir Quarter).</summary>
        public bool IsAdult;

        /// <summary>Un habitant ordinaire rencontré dans la rue (voir Citizens) : un ami possible, jamais un amoureux.</summary>
        public bool IsCitizen;
        public string FamilyName = "";
        public string FullName => FamilyName.Length > 0 ? $"{Name} {FamilyName}" : Name;

        /// <summary>Ses trois traits, dans l'ordre où le joueur les découvre.</summary>
        public string[] Character;

        /// <summary>Ce qu'il raconte quand on prend de ses nouvelles.</summary>
        public string[] News;

        List<Trait> traits;
        public IReadOnlyList<Trait> Traits
        {
            get
            {
                if (traits != null) return traits;
                traits = new List<Trait>();
                foreach (string id in Character) traits.Add(Trait.Find(id));
                return traits;
            }
        }

        public bool Is(string trait) => Array.IndexOf(Character, trait) >= 0;

        public string Pronoun => IsWoman ? "Elle" : "Il";

        /// <summary>Le rang sert dans les paquets : on ajoute à la fin, on ne change pas l'ordre.</summary>
        public static readonly IReadOnlyList<Neighbour> All = new[]
        {
            new Neighbour { Id = "koffi", Name = "Koffi", Trade = "mécanicien", IsAdult = true, Character = new[] { "travailleur", "bricoleur", "leve_tot" },
                News = new[] { "Un gbaka est tombé en panne devant mon garage. Encore.", "J'ai trouvé un apprenti, il pose mille questions.", "À six heures, j'ai déjà les mains dans le moteur." } },
            new Neighbour { Id = "aya", Name = "Aya", Trade = "couturière", IsWoman = true, IsAdult = true, Character = new[] { "drole", "tetu", "optimiste" },
                News = new[] { "J'ai dix robes à finir avant samedi. On va y arriver !", "Une cliente a voulu négocier le prix d'un bouton.", "Ma machine fait un bruit de vieux taxi." } },
            new Neighbour { Id = "moussa", Name = "Moussa", Trade = "chauffeur de taxi", IsAdult = true, Character = new[] { "melomane", "couche_tard", "zen" },
                News = new[] { "Deux heures de bouchon, trois albums écoutés.", "La nuit, la ville est à moi.", "Un client a chanté avec moi jusqu'à la gare." } },
            new Neighbour { Id = "adjoua", Name = "Adjoua", Trade = "vendeuse au marché", IsWoman = true, IsAdult = true, Character = new[] { "sociable", "nerveux", "cordon_bleu" },
                News = new[] { "Le prix de la tomate me donne des palpitations.", "J'ai une nouvelle recette de kedjenou, tu vas goûter.", "Il a plu sur mon étal, j'ai couru partout." } },
            new Neighbour { Id = "fatou", Name = "Fatou", Trade = "infirmière", IsWoman = true, IsAdult = true, Character = new[] { "maniaque", "travailleur", "zen" },
                News = new[] { "Garde de nuit, puis grand ménage. Une journée normale.", "Un petit garçon m'a offert un dessin.", "J'ai enfin un dimanche libre." } },
            new Neighbour { Id = "yao", Name = "Yao", Trade = "jardinier", IsAdult = true, Character = new[] { "solitaire", "main_verte", "pessimiste" },
                News = new[] { "Mes piments poussent. Ça ne va pas durer.", "Il va pleuvoir. Il pleut toujours quand j'arrose.", "Une chèvre a mangé mes salades." } },
            new Neighbour { Id = "clarisse", Name = "Clarisse", Trade = "coiffeuse", IsWoman = true, IsAdult = true, Character = new[] { "aventurier", "sportif", "sociable" },
                News = new[] { "Dimanche, je monte à Man voir la cascade.", "J'ai coiffé une mariée et ses douze cousines.", "J'ai couru jusqu'à la lagune ce matin." } },
            new Neighbour { Id = "drissa", Name = "Drissa", Trade = "menuisier", IsAdult = true, Character = new[] { "pantouflard", "cordon_bleu", "paresseux" },
                News = new[] { "J'ai fait un fauteuil. Je le teste depuis hier.", "Le feuilleton de ce soir, il ne faut pas le rater.", "Une armoire à livrer au quatrième. Sans ascenseur." } },
        };

        /// <summary>
        /// La famille, à part des voisins : elle ne vit pas dans le quartier, n'a pas de jauge d'amitié et peut venir habiter chez le joueur (voir Household).
        /// Des adultes seulement. Le rang sert dans les sauvegardes : on ajoute à la fin.
        /// </summary>
        public static readonly IReadOnlyList<Neighbour> Family = new[]
        {
            new Neighbour { Id = "cousin_serge", Name = "Serge", Kin = "cousin", Trade = "livreur", IsAdult = true, Character = new[] { "melomane", "neglige", "optimiste" } },
            new Neighbour { Id = "cousine_mariam", Name = "Mariam", Kin = "cousine", Trade = "photographe", IsWoman = true, IsAdult = true, Character = new[] { "aventurier", "travailleur", "drole" } },
            new Neighbour { Id = "tante_rosalie", Name = "Rosalie", Kin = "tante", Trade = "couturière", IsWoman = true, IsAdult = true, Character = new[] { "maniaque", "cordon_bleu", "leve_tot" } },
            new Neighbour { Id = "oncle_bernard", Name = "Bernard", Kin = "oncle", Trade = "électricien", IsAdult = true, Character = new[] { "pantouflard", "bricoleur", "zen" } },
        };

        /// <summary>Null si l'identifiant est inconnu.</summary>
        public static Neighbour Find(string id)
        {
            foreach (Neighbour neighbour in All)
                if (neighbour.Id == id) return neighbour;
            return null;
        }

        public static Neighbour Named(string name)
        {
            foreach (Neighbour neighbour in All)
                if (neighbour.Name == name) return neighbour;
            return null;
        }
    }

    /// <summary>Quelque chose à dire ou à faire avec un voisin. Son caractère décide s'il apprécie.</summary>
    public sealed class Topic
    {
        public string Id, Label, Icon;

        /// <summary>Amitié gagnée quand ça se passe bien.</summary>
        public float Points;

        /// <summary>Traits qui rendent le voisin plus ouvert à ce sujet, puis ceux qui le ferment.</summary>
        public string[] Likes = { }, Dislikes = { };

        /// <summary>Trait du joueur qui l'aide à bien s'y prendre.</summary>
        public string Talent;
        public int Cost, Meals;

        /// <summary>Un reproche : mal pris, il fâche le voisin.</summary>
        public bool IsHarsh;

        /// <summary>Une insulte : elle ne se passe jamais bien.</summary>
        public bool IsInsult;

        /// <summary>Se passe hors de la maison : jamais dans la liste des choses à dire.</summary>
        public bool IsOuting;

        /// <summary>Seulement dans la rue ou devant une porte : premier bonjour, puis demander à devenir amis.</summary>
        public bool IsMeeting;

        /// <summary>La réaction, après le prénom : bien, tiède, puis mal.</summary>
        public string Good, Flat, Bad;

        /// <summary>Ce que le voisin en garde, après « se souvient : ».</summary>
        public string GoodMemory, BadMemory;

        /// <summary>Ce que le joueur ressent quand ça se passe bien.</summary>
        public string Joy = "complice";

        /// <summary>Action annoncée à World.Report quand ça se passe bien.</summary>
        public string Deed = "";

        public const string News = "nouvelles", Sorry = "excuses", Outing = "maquis", Hello = "saluer", Friends = "amis", Insult = "insulte";

        /// <summary>Le rang sert dans les paquets et les sauvegardes : on ajoute à la fin, on ne change pas l'ordre.</summary>
        public static readonly IReadOnlyList<Topic> All = new[]
        {
            new Topic { Id = "blague", Label = "Raconter une blague", Icon = "humeur", Points = 5f, Talent = "drole", Deed = Wish.MadeLaugh,
                Likes = new[] { "drole", "optimiste", "sociable" }, Dislikes = new[] { "pessimiste", "nerveux" },
                Good = "rit aux éclats.", Flat = "sourit poliment.", Bad = "ne trouve pas ça drôle.",
                GoodMemory = "tu l'as fait rire", BadMemory = "ta blague est mal tombée" },
            new Topic { Id = News, Label = "Prendre des nouvelles", Icon = "message", Points = 4f, Talent = "sociable",
                Likes = new[] { "sociable", "optimiste" }, Dislikes = new[] { "solitaire" },
                Good = "", Flat = "répond que tout va bien.", Bad = "n'a pas envie d'en parler.",
                GoodMemory = "tu as pris de ses nouvelles", BadMemory = "tu as posé trop de questions" },
            new Topic { Id = "compliment", Label = "Faire un compliment", Icon = "etoile", Points = 4f, Talent = "optimiste",
                Likes = new[] { "travailleur", "maniaque", "cordon_bleu" }, Dislikes = new[] { "pessimiste", "tetu" },
                Good = "te remercie avec un grand sourire.", Flat = "hausse les épaules.", Bad = "croit que tu te moques.",
                GoodMemory = "tu as admiré son travail", BadMemory = "ton compliment sonnait faux" },
            new Topic { Id = "manger", Label = "Inviter à manger", Icon = "repas", Points = 9f, Talent = "cordon_bleu", Meals = 2, Deed = Wish.FedNeighbour,
                Likes = new[] { "pantouflard", "paresseux", "cordon_bleu" },
                Good = "se ressert deux fois.", Flat = "mange un peu, puis te remercie.", Bad = "touche à peine son assiette.",
                GoodMemory = "tu lui as fait à manger", BadMemory = "ton plat ne passait pas" },
            new Topic { Id = "cadeau", Label = "Offrir un cadeau", Icon = "cadeau", Points = 10f, Cost = 2000, Joy = "genereux",
                Likes = new[] { "sociable", "aventurier", "optimiste" }, Dislikes = new[] { "pessimiste" },
                Good = "adore ton cadeau.", Flat = "te remercie.", Bad = "se demande ce que tu veux en échange.",
                GoodMemory = "tu lui as offert un cadeau", BadMemory = "ton cadeau cachait quelque chose" },
            new Topic { Id = "plainte", Label = "Se plaindre du bruit", Icon = "alerte", Points = -3f, Talent = "zen", IsHarsh = true, Joy = "soulage",
                Likes = new[] { "zen", "optimiste", "solitaire" }, Dislikes = new[] { "tetu", "nerveux", "melomane", "couche_tard" },
                Good = "promet de faire moins de bruit.", Flat = "", Bad = "se fâche et hausse le ton.",
                GoodMemory = "tu lui as parlé du bruit sans crier", BadMemory = "tu lui as reproché le bruit" },
            new Topic { Id = Sorry, Label = "S'excuser", Icon = "ok", Points = 6f, Talent = "drole", Joy = "soulage",
                Likes = new[] { "zen", "optimiste", "sociable" }, Dislikes = new[] { "tetu", "pessimiste" },
                Good = "accepte tes excuses.", Flat = "a besoin d'encore un peu de temps.", Bad = "ne veut rien entendre aujourd'hui.",
                GoodMemory = "tu as su t'excuser", BadMemory = "tes excuses sonnaient faux" },
            new Topic { Id = Outing, Label = "Une soirée au maquis", Icon = "fete", Points = 10f, Talent = "melomane", IsOuting = true,
                Likes = new[] { "melomane", "couche_tard", "sociable", "aventurier" }, Dislikes = new[] { "solitaire", "pantouflard", "leve_tot" },
                Good = "a passé une très belle soirée.", Flat = "a trouvé la soirée agréable.", Bad = "a regardé l'heure toute la soirée.",
                GoodMemory = "vous avez passé une belle soirée au maquis", BadMemory = "la soirée au maquis était trop longue" },
            new Topic { Id = Hello, Label = "Dire bonjour", Icon = "humeur", Points = 6f, Talent = "sociable", IsMeeting = true,
                Likes = new[] { "sociable", "optimiste", "zen", "drole", "leve_tot" },
                Good = "te rend ton bonjour avec le sourire.", Flat = "te fait un signe de tête.", Bad = "" },
            new Topic { Id = Friends, Label = "Devenir amis", Icon = "groupe", Points = 30f, Talent = "sociable", IsMeeting = true,
                Likes = new[] { "sociable", "optimiste", "aventurier" }, Dislikes = new[] { "solitaire" },
                Good = "est d'accord : vous êtes amis ! Sa porte t'est ouverte.", Flat = "préfère te connaître encore un peu.", Bad = "préfère garder ses distances pour l'instant." },
            new Topic { Id = Insult, Label = "Insulter", Icon = "alerte", Points = -12f, IsHarsh = true, IsInsult = true,
                Good = "", Flat = "", Bad = "t'insulte à son tour et te tourne le dos.", GoodMemory = "", BadMemory = "tu lui as manqué de respect" }
        };

        public static int IndexOf(Topic topic)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == topic) return i;
            return -1;
        }

        public static Topic At(int rank) => rank >= 0 && rank < All.Count ? All[rank] : null;

        /// <summary>Null si l'identifiant est inconnu.</summary>
        public static Topic Find(string id)
        {
            foreach (Topic topic in All)
                if (topic.Id == id) return topic;
            return null;
        }

        /// <summary>1 pour chaque trait du voisin que le sujet touche en bien, -1 en mal.</summary>
        /// <param name="known">Nombre de traits à compter : ce que le joueur sait, ou tous.</param>
        public int FitFor(Neighbour neighbour, int known = Trait.PerPerson)
        {
            int fit = 0;
            for (int i = 0; i < known; i++) fit += FitFor(neighbour.Character[i]);
            return fit;
        }

        public int FitFor(string trait) => Array.IndexOf(Likes, trait) >= 0 ? 1 : Array.IndexOf(Dislikes, trait) >= 0 ? -1 : 0;
    }

    public enum BondLevel { Stranger, Acquaintance, Buddy, Friend, Close }

    /// <summary>Un moment que le voisin garde en tête.</summary>
    public sealed class Memory
    {
        public Topic Topic;
        public bool IsGood;
        public string Text => IsGood ? Topic.GoodMemory : Topic.BadMemory;
    }
}
