using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>L'ordre voyage et se sauvegarde : on ajoute à la fin.</summary>
    public enum Art : byte { Book, Painting, Song, Beat, Film, Skit, Clip }

    /// <summary>En cours, fini, imprimé, envoyé, accepté, sorti, puis terminé : tout est vendu, ou l'on n'en parle plus.</summary>
    public enum WorkStage : byte { Making, Ready, Printed, Sent, Accepted, Out, Done }

    public enum Reception : byte { Unknown, Flop, Quiet, Good, Hit, Phenomenon }

    /// <summary>Ce que l'on fait pour son œuvre, devant un meuble de la maison (voir FurnitureUse.Craft).</summary>
    public enum Craft : byte { Write, Reread, Print, Paint, Retouch, Sing, Mix, Compose, Tune, Script, Montage, Joke, Rehearse, Shoot, Cut }

    /// <summary>Quelqu'un qui a sa part dans une œuvre : un acteur du film, ou celui qui a fait l'instru.</summary>
    [Serializable]
    public sealed class Partner
    {
        public string id = "", name = "";

        /// <summary>Sa part de ce que touche l'auteur, en pour cent.</summary>
        public int percent;
    }

    /// <summary>Une œuvre : son auteur en choisit le nom et la description, rien d'autre à rédiger.</summary>
    [Serializable]
    public sealed class Work
    {
        public int id;
        public Art art;
        public string title = "", about = "";

        /// <summary>Rangs dans ArtKind.Styles et ArtKind.Sizes.</summary>
        public int style, size;
        public WorkStage stage;

        /// <summary>Minutes de jeu déjà passées dessus.</summary>
        public float done;

        /// <summary>De 0 à 1, connue une fois l'œuvre finie.</summary>
        public float quality;
        public bool isReread, isByPost;

        /// <summary>Où elle est partie (Outlet.Id), ceux qui l'ont refusée, et leur dernière réponse.</summary>
        public string outlet = "", word = "";
        public List<string> refusedBy = new List<string>();

        /// <summary>Heures communes du jeu : la prochaine étape, puis la sortie.</summary>
        public double due, outAt = -1;

        /// <summary>L'accueil du public est décidé à la sortie, mais ne se découvre que peu à peu.</summary>
        public Reception reception;
        public bool isKnown;
        public int target, sold, price, paidFor, earned, day;

        /// <summary>Un film : le tournage est fait. Un sketch ou une chanson : combien de fois sur scène.</summary>
        public bool isShot;
        public int plays;

        /// <summary>Le rythme d'une instru ou d'une chanson (voir Groove) ; puis l'instru choisie, et celui qui l'a vendue.</summary>
        public int groove;
        public string beat = "", maker = "";
        public float beatQuality = PlainBeat;

        /// <summary>Sans instru choisie : un rythme tout fait.</summary>
        public const float PlainBeat = 0.25f;

        /// <summary>Une instru achetée à un autre joueur : elle sert une fois.</summary>
        public bool isBought;
        public List<Partner> partners = new List<Partner>();

        /// <summary>L'accueil, ou Unknown tant que le public n'a pas tranché.</summary>
        public Reception Seen => isKnown ? reception : Reception.Unknown;
        public ArtKind Kind => ArtKind.Of(art);
        public Outlet Outlet => Core.Outlet.Find(outlet);
        public bool IsMine => stage == WorkStage.Ready || stage == WorkStage.Printed;
    }

    /// <summary>Ce qui se garde dans la partie.</summary>
    [Serializable]
    public sealed class ArtsState
    {
        public List<Work> works = new List<Work>();
        public int lastId;

        /// <summary>L'heure du vernissage prévu à la galerie, ou -1.</summary>
        public double opensAt = -1;
        public float fame, image, best;
        public double lastOut = -1;

        /// <summary>Son métier du moment, pour UriStar ; puis les prestations qui se reposent (voir Shows.cs).</summary>
        public string trade = "";
        public List<ShowRest> rests = new List<ShowRest>();
        public List<FameNote> notes = new List<FameNote>();
    }

    public sealed class WorkSize
    {
        public string Name;

        /// <summary>Minutes de jeu pour la faire : soixante valent deux minutes et demie réelles.</summary>
        public float Minutes;

        /// <summary>Un livre : son prix en librairie, et la part du public qu'il touche.</summary>
        public int Price;
        public float Reach = 1f;

        /// <summary>Une toile : ses points, comme chez les vrais peintres, et le prix de la toile et des couleurs.</summary>
        public int Points, Cost;

        /// <summary>Un film : ce que coûte le tournage. Une vidéo avec une marque : l'étoile demandée.</summary>
        public int ShootCost, Stars;
    }

    /// <summary>Un art que l'on pratique chez soi : ses genres, ses formats et ses mots.</summary>
    public sealed class ArtKind
    {
        public string Name, One, Icon, Trade;
        public Skill Skill;
        public string[] Styles;
        public WorkSize[] Sizes;

        /// <summary>Ce que l'on fait pour la créer, puis pour l'améliorer.</summary>
        public Craft Make, Polish;

        /// <summary>Elle sort et se vend jour après jour ; sinon, elle se vend une fois, ou se joue sur scène.</summary>
        public bool IsReleased, IsStaged;

        /// <summary>« exemplaires », « écoutes »… ; puis le prix d'un lot de tant d'unités, et le plus que l'on puisse atteindre.</summary>
        public string Unit = "";
        public int Lot = 1, Most = 10000;

        /// <summary>Jours de vente, jour du verdict, et combien peuvent être dehors en même temps.</summary>
        public int Days = Arts.SellDays, Verdict = Arts.VerdictDay, Together = 1;

        /// <summary>Les mots de son écran (voir ArtScreen).</summary>
        public string Mine, New, NewTitle, NameIt, None, Hint, MakeWord, PolishWord, Polished, SendWord, OutWord, EndWord, DoneWord, PayLabel;

        /// <summary>Des titres tout prêts : en manque d'idées, et pour ceux qui n'écrivent pas librement.</summary>
        public string[] Titles;

        static readonly ArtKind[] Kinds =
        {
            new ArtKind
            {
                Name = "Livre", One = "ton livre", Icon = "lecture", Trade = "Écriture", Skill = Skill.Writing, Make = Craft.Write, Polish = Craft.Reread, IsReleased = true, Unit = "exemplaires",
                Mine = "Mes livres", New = "Nouveau livre", NewTitle = "Un nouveau livre", NameIt = "Écris son titre", None = "Aucun livre encore.", MakeWord = "Écrire", PolishWord = "Relire", Polished = "relu", SendWord = "Envoyer par mail",
                OutWord = "En librairie", EndWord = "Le livre a fait son chemin. Tu peux en sortir un autre.", DoneWord = "Tu as fini d'écrire « {0} » ! Relis-le, puis envoie-le à un éditeur.", PayLabel = "Droits d'auteur",
                Hint = "Choisis un titre et une description : ton personnage écrit le livre.\n\nEnsuite, relis-le, envoie-le à un éditeur, et attends le verdict des lecteurs.",
                Styles = new[] { "Roman", "Policier", "Amour", "Conte", "Poésie", "Science-fiction", "Vie de quartier", "Aventure" },
                Sizes = new[]
                {
                    new WorkSize { Name = "Petit livre", Minutes = 60f, Price = 2000, Reach = 0.6f },
                    new WorkSize { Name = "Roman", Minutes = 120f, Price = 3500 },
                    new WorkSize { Name = "Gros roman", Minutes = 190f, Price = 5000, Reach = 1.3f }
                },
                Titles = new[]
                {
                    "Le pont de la pluie", "Une cour à Treichville", "Le dernier gbaka", "Lettres de la lagune", "Le silence du marché", "La maison aux volets bleus", "Les enfants du goudron",
                    "Demain la mer", "Le secret de Tantie Rose", "Sous le fromager", "Minuit à Bassam", "La couleur du vent", "Trois voisins et un mystère", "Le garçon qui comptait les avions"
                }
            },
            new ArtKind
            {
                Name = "Toile", One = "ta toile", Icon = "pinceau", Trade = "Peinture", Skill = Skill.Painting, Make = Craft.Paint, Polish = Craft.Retouch,
                Mine = "Mes toiles", New = "Nouvelle toile", NewTitle = "Une nouvelle toile", NameIt = "Écris son nom", None = "Aucune toile encore.", MakeWord = "Peindre", PolishWord = "Retoucher", Polished = "retouchée", SendWord = "Vendre",
                OutWord = "Au bord de la route", DoneWord = "« {0} » est finie ! Retouche-la, ou vends-la.", PayLabel = "Vente d'une toile",
                Hint = "Choisis un nom et une description : ton personnage peint la toile.\n\nEnsuite, vends-la au bord de la route, ou confie-la à la galerie.",
                Styles = new[] { "Portrait", "Marché", "Lagune", "Masques", "Abstrait", "Ville", "Nature", "Fête" },
                Sizes = new[]
                {
                    new WorkSize { Name = "Petite toile", Minutes = 60f, Points = 5, Cost = 2000 },
                    new WorkSize { Name = "Toile moyenne", Minutes = 110f, Points = 15, Cost = 6000 },
                    new WorkSize { Name = "Grande toile", Minutes = 180f, Points = 40, Cost = 15000 }
                },
                Titles = new[]
                {
                    "Matin rouge", "Le marché de ma mère", "Lagune endormie", "Les masques rient", "Adjamé, midi", "La femme au pagne jaune", "Trois pirogues", "Le bruit des klaxons",
                    "Soir de fête", "Après l'orage", "Les danseurs", "Racines", "Bleu Cocody", "Le vendeur d'oranges"
                }
            },
            new ArtKind
            {
                Name = "Chanson", One = "ta chanson", Icon = "micro", Trade = "Musique", Skill = Skill.Singing, Make = Craft.Sing, Polish = Craft.Mix, IsReleased = true, Unit = "écoutes", Lot = 1000, Most = 5000000,
                Mine = "Mes chansons", New = "Nouvelle chanson", NewTitle = "Une nouvelle chanson", NameIt = "Écris son titre", None = "Aucune chanson encore.", MakeWord = "Enregistrer", PolishWord = "Mixer", Polished = "mixée", SendWord = "Sortir",
                OutWord = "Partout en ville", EndWord = "On l'a beaucoup entendue. Elle reste à ton répertoire, pour la scène.", DoneWord = "« {0} » est enregistrée ! Mixe-la, puis sors-la.", PayLabel = "Droits musicaux",
                Hint = "Choisis un titre, un genre et une instru : ton personnage enregistre, chez toi ou au studio.\n\nUne chanson sortie ouvre les concerts, dans UriStar.",
                Styles = Groove.Genres,
                Sizes = new[]
                {
                    new WorkSize { Name = "Single", Minutes = 50f, Price = 2000 },
                    new WorkSize { Name = "Mini-album", Minutes = 100f, Price = 2000, Reach = 1.9f },
                    new WorkSize { Name = "Album", Minutes = 170f, Price = 2000, Reach = 3.2f }
                },
                Titles = new[]
                {
                    "Doucement le matin", "Mon numéro a changé", "La pluie de juin", "On verra lundi", "Tout le quartier danse", "Chauffeur, ralentis", "Merci la vie", "Deux glaces et un pagne", "Ça ira mieux demain",
                    "Le bruit de la mer", "Appelle ta maman", "Garde ta place", "Nuit blanche à Marcory", "Le dernier bus"
                }
            },
            new ArtKind
            {
                Name = "Instru", One = "ton instru", Icon = "radio", Trade = "Beatmaking", Skill = Skill.Producing, Make = Craft.Compose, Polish = Craft.Tune,
                Mine = "Mes instrus", New = "Nouvelle instru", NewTitle = "Une nouvelle instru", NameIt = "Écris son nom", None = "Aucune instru encore.", MakeWord = "Composer", PolishWord = "Peaufiner", Polished = "peaufinée", SendWord = "Vendre",
                OutWord = "En vente", DoneWord = "« {0} » est prête ! Garde-la pour ta chanson, ou vends-la.", PayLabel = "Vente d'une instru",
                Hint = "Pose ton rythme sur les pads, écoute-le, et ton personnage finit le travail.\n\nGarde l'instru pour ta chanson, ou vends-la à un autre joueur : tu touches une part de son succès.",
                Styles = Groove.Genres,
                Sizes = new[]
                {
                    new WorkSize { Name = "Boucle", Minutes = 30f, Points = 5 },
                    new WorkSize { Name = "Instru", Minutes = 60f, Points = 12 },
                    new WorkSize { Name = "Grande prod", Minutes = 110f, Points = 28 }
                },
                Titles = new[]
                {
                    "Tôle chaude", "Minuit deux", "Basse lagune", "Trois klaxons", "Poussière", "Caisse vide", "Gbaka sans freins", "Étage dix", "Piment doux", "Tambour de poche", "Feu orange", "Retour du marché", "Mille volts", "Petit matin"
                }
            },
            new ArtKind
            {
                Name = "Film", One = "ton film", Icon = "tele", Trade = "Cinéma", Skill = Skill.Directing, Make = Craft.Script, Polish = Craft.Montage, IsReleased = true, Unit = "entrées", Most = 40000,
                Mine = "Mes films", New = "Nouveau film", NewTitle = "Un nouveau film", NameIt = "Écris son titre", None = "Aucun film encore.", MakeWord = "Écrire le scénario", PolishWord = "Monter", Polished = "monté", SendWord = "Sortir",
                OutWord = "Au cinéma", EndWord = "Le film a quitté les salles. Tu peux en sortir un autre.", DoneWord = "Le scénario de « {0} » est fini ! Va le tourner : UriStar, onglet Scène.", PayLabel = "Part des entrées",
                Hint = "Choisis un titre et une histoire : ton personnage écrit le scénario.\n\nEnsuite, tourne-le au plateau de Bingerville, avec tes amis si tu veux, monte-le, et sors-le au cinéma.",
                Styles = new[] { "Comédie", "Drame", "Policier", "Amour", "Action", "Frisson", "Documentaire", "Famille" },
                Sizes = new[]
                {
                    new WorkSize { Name = "Court métrage", Minutes = 50f, Price = 1000, Reach = 0.35f, ShootCost = 30000 },
                    new WorkSize { Name = "Film", Minutes = 110f, Price = 3000, ShootCost = 300000 },
                    new WorkSize { Name = "Grand film", Minutes = 180f, Price = 3000, Reach = 2.2f, ShootCost = 1500000 }
                },
                Titles = new[]
                {
                    "Le taxi bleu", "Une semaine à Bassam", "Le mystère du dixième étage", "Trois mariages à Yopougon", "La dernière séance", "Papa a dit non", "Le trésor de la lagune", "Silence radio", "Demain, on déménage",
                    "Le coq de la voisine", "Sous la pluie", "Un maillot pour deux", "Les vacances du chef", "La clé du garage"
                }
            },
            new ArtKind
            {
                Name = "Sketch", One = "ton sketch", Icon = "humeur", Trade = "Humour", Skill = Skill.Comedy, Make = Craft.Joke, Polish = Craft.Rehearse, IsStaged = true, Unit = "spectateurs",
                Mine = "Mes sketchs", New = "Nouveau sketch", NewTitle = "Un nouveau sketch", NameIt = "Écris son titre", None = "Aucun sketch encore.", MakeWord = "Écrire", PolishWord = "Répéter", Polished = "répété", SendWord = "Jouer",
                OutWord = "Sur scène", DoneWord = "« {0} » est écrit ! Répète-le, puis joue-le sur scène : UriStar, onglet Scène.", PayLabel = "Spectacle",
                Hint = "Choisis un titre et un sujet : ton personnage écrit le sketch.\n\nEnsuite, répète-le et joue-le sur scène. Après trois soirs, le public le connaît par cœur.",
                Styles = new[] { "Belle-famille", "Bureau", "Transport", "École", "Téléphone", "Marché", "Voisins", "Imitation" },
                Sizes = new[]
                {
                    new WorkSize { Name = "Petit sketch", Minutes = 35f, Reach = 0.85f },
                    new WorkSize { Name = "Sketch", Minutes = 70f },
                    new WorkSize { Name = "Grand sketch", Minutes = 120f, Reach = 1.15f }
                },
                Titles = new[]
                {
                    "J'arrive dans cinq minutes", "Le groupe de la famille", "Mon chef a dit", "La réunion de parents", "Le mariage du cousin", "Il n'y a pas de monnaie", "Ma voisine sait tout", "Le mot de passe", "Première visite chez elle",
                    "Le climatiseur", "Permis de conduire", "On s'appelle", "Le dernier beignet", "Une place pour deux"
                }
            },
            new ArtKind
            {
                Name = "Vidéo", One = "ta vidéo", Icon = "lecture", Trade = "Influence", Skill = Skill.Presence, Make = Craft.Shoot, Polish = Craft.Cut, IsReleased = true, Unit = "vues", Lot = 1000, Most = 8000000, Days = 3, Verdict = 1, Together = 3,
                Mine = "Mes vidéos", New = "Nouvelle vidéo", NewTitle = "Une nouvelle vidéo", NameIt = "Écris son titre", None = "Aucune vidéo encore.", MakeWord = "Filmer", PolishWord = "Monter", Polished = "montée", SendWord = "Publier",
                OutWord = "En ligne", EndWord = "On en a fini de parler. À la prochaine !", DoneWord = "« {0} » est filmée ! Monte-la, puis publie-la.", PayLabel = "Vues de tes vidéos",
                Hint = "Choisis un titre et un sujet : ton personnage se filme.\n\nPublie souvent, et les marques viendront : dès une étoile, une vidéo avec une marque est payée d'avance.",
                Styles = new[] { "Cuisine", "Danse", "Mode", "Conseils", "Défi", "Vie de quartier", "Humour", "Jeux" },
                Sizes = new[]
                {
                    new WorkSize { Name = "Vidéo courte", Minutes = 20f, Price = 600 },
                    new WorkSize { Name = "Longue vidéo", Minutes = 50f, Price = 900, Reach = 1.7f },
                    new WorkSize { Name = "Avec une marque", Minutes = 30f, Price = 600, Reach = 0.8f, Stars = 1 }
                },
                Titles = new[]
                {
                    "Je teste trois garbas", "Ma routine du matin", "Une journée sans téléphone", "Je danse avec ma tante", "Le marché à 5 heures", "Mes cinq astuces de ménage", "Défi piment", "Je range ma chambre", "Le tour de ma commune",
                    "Une tenue avec 5 000 F", "Je réponds aux commentaires", "Mon premier gâteau", "Partie perdue d'avance", "Ce que je garde dans mon sac"
                }
            }
        };

        public static ArtKind Of(Art art) => Kinds[(int)art];
        public static int Count => Kinds.Length;
        public WorkSize SizeOf(Work work) => Sizes[Math.Max(0, Math.Min(Sizes.Length - 1, work.size))];
        public string StyleOf(Work work) => Styles[Math.Max(0, Math.Min(Styles.Length - 1, work.style))];
    }

    /// <summary>Là où une œuvre rencontre le public. Les noms sont inventés.</summary>
    public sealed class Outlet
    {
        public string Id, Name, Words;
        public Art Art;

        /// <summary>La qualité qui lui plaît une fois sur deux, de 0 à 1 ; 0 : il prend tout.</summary>
        public float Demands;

        /// <summary>Lecteurs d'un livre bien accueilli d'un auteur inconnu, puis part de l'auteur, en pour cent.</summary>
        public int Reach, Percent;

        /// <summary>Poids d'un succès obtenu ici sur la notoriété.</summary>
        public float Weight = 1f;
        public bool IsAlone => Demands <= 0f;

        /// <summary>Une instru proposée aux autres joueurs, dans UriStar.</summary>
        public const string PlayersMarket = "joueurs";

        public static readonly IReadOnlyList<Outlet> All = new[]
        {
            new Outlet { Id = "cahiers", Art = Art.Book, Name = "Les Petits Cahiers", Words = "Petite maison, accueille les débutants", Demands = 0.2f, Reach = 150, Percent = 12, Weight = 0.8f },
            new Outlet { Id = "ebrie", Art = Art.Book, Name = "La Plume d'Ébrié", Words = "Connue dans toutes les librairies", Demands = 0.45f, Reach = 400, Percent = 10 },
            new Outlet { Id = "fromager", Art = Art.Book, Name = "Éditions Grand Fromager", Words = "La plus exigeante, et la plus lue", Demands = 0.65f, Reach = 800, Percent = 10, Weight = 1.3f },
            new Outlet { Id = "seul", Art = Art.Book, Name = "Se publier seul, en ligne", Words = "Sans attendre : peu de lecteurs, mais la moitié du prix pour toi", Reach = 45, Percent = 50, Weight = 0.6f },
            new Outlet { Id = "route", Art = Art.Painting, Name = "Vendre au bord de la route", Words = "Un passant finit par l'acheter", Percent = 100, Weight = 0.3f },
            new Outlet { Id = "ligne", Art = Art.Song, Name = "Sortir seul, en ligne", Words = "Tout de suite : peu d'écoutes, mais la plus grosse part pour toi", Reach = 9000, Percent = 70, Weight = 0.7f },
            new Outlet { Id = "lagune", Art = Art.Song, Name = "Lagune Records", Words = "Une vraie maison de disques, qui aime les nouveaux", Demands = 0.4f, Reach = 60000, Percent = 45, Weight = 1.1f },
            new Outlet { Id = "kora", Art = Art.Song, Name = "Kora d'Or Musique", Words = "La plus grande : elle choisit peu, et passe partout", Demands = 0.62f, Reach = 150000, Percent = 40, Weight = 1.3f },
            new Outlet { Id = "instrus", Art = Art.Beat, Name = "Vendre à un artiste du jeu", Words = "Un artiste finit par l'acheter", Percent = 100, Weight = 0.3f },
            new Outlet { Id = PlayersMarket, Art = Art.Beat, Name = "Proposer aux joueurs", Words = "Dans UriStar, plus cher, et 10 % de ce que rapportera leur chanson", Percent = 100, Weight = 0.5f },
            new Outlet { Id = "web", Art = Art.Film, Name = "Sortir seul, en ligne", Words = "Sans salle : peu de monde, mais tout de suite", Reach = 500, Percent = 14, Weight = 0.6f },
            new Outlet { Id = "majestueux", Art = Art.Film, Name = "Cinéma Le Majestueux", Words = "La salle du Plateau, avec son affiche devant la porte", Demands = 0.35f, Reach = 1500, Percent = 12, Weight = 1.1f },
            new Outlet { Id = "dixsalles", Art = Art.Film, Name = "Ciné Lagune, dix salles", Words = "Dans toute la ville, pour les films que l'on attend", Demands = 0.6f, Reach = 4500, Percent = 10, Weight = 1.5f },
            new Outlet { Id = "clip", Art = Art.Clip, Name = "Publier sur UriClip", Words = "En ligne dans la minute. Le premier verdict tombe demain", Reach = 5000, Percent = 100, Weight = 0.3f },
            new Outlet { Id = "galerie", Art = Art.Painting, Name = "Galerie Mille Pagnes", Words = "Prix doublé, moitié pour la galerie. Vernissage dès trois toiles", Demands = 0.4f, Percent = 50, Weight = 1.1f }
        };

        public static Outlet Find(string id)
        {
            foreach (Outlet one in All)
                if (one.Id == id) return one;
            return null;
        }
    }

    /// <summary>
    /// Les métiers d'art que l'on fait chez soi, écrivain et peintre, et la notoriété qui va avec. Le succès se joue, il ne s'achète pas :
    /// la qualité compte pour beaucoup, le public décide du reste, et le verdict se découvre jour après jour.
    /// </summary>
    public sealed partial class Arts
    {
        public const int MinTitle = 2, MaxTitle = 40, MaxAbout = 200, WorksKept = 14, MaxOnRoad = 3, CanvasesToOpen = 3;
        public const int SellDays = 10, VerdictDay = 5, StampPrice = 1000, PaperPrice = 2500;
        public const float RereadMinutes = 30f, PrintMinutes = 10f;
        const string Printer = "printer_stand";
        const float RereadGain = 0.12f, PostGain = 0.08f, PointsPerMinute = 0.8f, OpeningHour = 18f;
        const double Day = GameClock.MinutesPerDay;

        /// <summary>Le prix d'un point pour un peintre de 0 à 5 étoiles, comme la cote des vrais peintres.</summary>
        static readonly int[] PointPrices = { 1000, 1500, 2200, 3200, 5000, 8000 };
        static readonly float[] Usual = { 20f, 35f, 30f, 12f, 3f }, Tilt = { -1.6f, -0.5f, 0.5f, 1.6f, 2.4f };

        readonly World world;
        readonly List<Work> works = new List<Work>();
        int lastId;
        double opensAt = -1;

        /// <summary>Relecture, retouche ou impression en cours, puis ce qui a été pratiqué sans être encore compté ; en minutes.</summary>
        float sideMinutes, practised;

        public Fame Fame { get; }
        public IReadOnlyList<Work> Works => works;

        /// <summary>Le vernissage prévu, en heure commune du jeu, ou -1.</summary>
        public double OpensAt => opensAt;

        int version;

        /// <summary>Change avec les œuvres comme avec la notoriété : il reste à l'envoyer au téléphone.</summary>
        public int Version => version + Fame.Changes;
        public bool IsEmpty => works.Count == 0 && Fame.Points <= 0f && Fame.Notes.Count == 0;

        internal Arts(World world)
        {
            this.world = world;
            Fame = new Fame(world);
        }

        bool CanPay(int amount) => amount <= world.Funds;

        public Work Find(int id) => works.Find(work => work.id == id);

        /// <summary>L'œuvre en cours, ou null.</summary>
        public Work Making(Art art) => works.Find(work => work.art == art && work.stage == WorkStage.Making);

        /// <summary>Le dernier livre, ou la dernière toile, que l'on peut encore relire ou retoucher.</summary>
        Work Rough(Art art) => works.FindLast(work => work.art == art && work.stage == WorkStage.Ready && !work.isReread && !work.isBought && (art != Art.Film || work.isShot));
        Work Unprinted => works.FindLast(work => work.art == Art.Book && work.stage == WorkStage.Ready);

        // ---------------------------------------------------------------- Créer

        /// <summary>Renvoie null s'il peut commencer, sinon la raison.</summary>
        public string WhyCannotStart(Art art, int size)
        {
            ArtKind kind = ArtKind.Of(art);
            if (size < 0 || size >= kind.Sizes.Length) return "Choisis un format.";
            if (Making(art) is Work now) return $"Finis d'abord « {now.title} ».";
            int cost = kind.Sizes[size].Cost;
            if (Fame.Stars < kind.Sizes[size].Stars) return "Les marques viennent dès une étoile.";
            if (!CanPay(cost)) return $"Il faut {Francs.Of(cost)} pour la toile et les couleurs.";
            return null;
        }

        /// <summary>Le titre et la description ont déjà été relus par le serveur.</summary>
        public string Start(Art art, int style, int size, string title, string about, int groove = 0, int beatId = 0)
        {
            string problem = WhyCannotStart(art, size);
            if (problem != null) return problem;
            ArtKind kind = ArtKind.Of(art);
            if (style < 0 || style >= kind.Styles.Length) return "Choisis un genre.";
            int cost = kind.Sizes[size].Cost;
            if (cost > 0 && !world.TryPay(cost, "Toile et couleurs")) return "Tu n'as pas assez d'argent.";
            var work = new Work { id = ++lastId, art = art, style = style, size = size, title = title, about = about };
            if (art == Art.Beat || art == Art.Song) work.groove = groove != 0 ? groove : Groove.Of(style);
            if (art == Art.Song) TakeBeat(work, beatId);
            works.Add(work);
            Forget();
            version++;
            return null;
        }

        /// <summary>Les plus anciennes œuvres terminées laissent leur place.</summary>
        void Forget()
        {
            for (int i = 0; i < works.Count && works.Count > WorksKept;)
                if (works[i].stage == WorkStage.Done) works.RemoveAt(i);
                else i++;
        }

        /// <summary>Jette une œuvre qui n'est nulle part ailleurs que chez lui.</summary>
        public string Drop(int id)
        {
            Work work = Find(id);
            if (work == null) return null;
            if (work.stage != WorkStage.Making && !work.IsMine && !(work.stage == WorkStage.Out && work.outlet == Outlet.PlayersMarket)) return "Elle est déjà partie.";
            works.Remove(work);
            version++;
            return null;
        }

        /// <summary>L'art d'un geste ; l'impression est un geste du livre.</summary>
        public static Art ArtOf(Craft craft)
        {
            for (int i = 0; i < ArtKind.Count; i++)
                if (ArtKind.Of((Art)i).Make == craft || ArtKind.Of((Art)i).Polish == craft) return (Art)i;
            return Art.Book;
        }

        /// <summary>Un geste qui crée, et non qui améliore ou imprime.</summary>
        public static bool IsMaking(Craft craft) => ArtKind.Of(ArtOf(craft)).Make == craft;

        /// <summary>L'œuvre dont s'occupe ce geste, ou null.</summary>
        public Work TargetOf(Craft craft) => IsMaking(craft) ? Making(ArtOf(craft)) : craft == Craft.Print ? Unprinted : Rough(ArtOf(craft));

        /// <summary>Renvoie null s'il peut s'y mettre, sinon la raison.</summary>
        public string WhyCannotPractice(Craft craft)
        {
            if (TargetOf(craft) != null)
                return craft == Craft.Print && !CanPay(PaperPrice) ? $"Il faut {Francs.Of(PaperPrice)} de papier et d'encre." : null;
            if (craft == Craft.Print) return "Aucun livre fini à imprimer.";
            ArtKind kind = ArtKind.Of(ArtOf(craft));
            return IsMaking(craft) ? $"Choisis d'abord {(kind.NameIt.Contains("titre") ? "le titre" : "le nom")} de {kind.One}." : craft == Craft.Montage ? "Aucun film tourné à monter." : $"Rien de fini à {kind.PolishWord.ToLowerInvariant()}.";
        }

        static float MinutesOf(Craft craft, Work work) => IsMaking(craft) ? work.Kind.SizeOf(work).Minutes : craft == Craft.Print ? PrintMinutes : RereadMinutes;

        /// <summary>Minutes de jeu qui restent, pour la jauge au-dessus de sa tête.</summary>
        internal float MinutesLeft(Craft craft)
        {
            Work work = TargetOf(craft);
            if (work == null) return 1f;
            return Math.Max(1f, MinutesOf(craft, work) - (IsMaking(craft) ? work.done : 0f));
        }

        /// <summary>Il se met à la relecture, à la retouche ou à l'impression : cela se fait d'une traite.</summary>
        internal void Begin() => sideMinutes = 0f;

        /// <summary>Il y passe un moment. Vrai quand c'est fini.</summary>
        internal bool Practice(Craft craft, FurnitureDefinition tool, float minutes)
        {
            Work work = TargetOf(craft);
            if (work == null) return true;
            float all = MinutesOf(craft, work);
            if (IsMaking(craft))
            {
                int before = (int)(work.done / 10f);
                work.done += minutes;
                practised += minutes;
                if ((int)(work.done / 10f) != before)
                {
                    world.Skills.Gain(work.Kind.Skill, (int)(practised * PointsPerMinute));
                    practised = 0f;
                    version++;
                }
                if (work.done < all) return false;
                Finish(work, Math.Min(1f, 0.4f + 0.2f * tool.Decor), work.art == Art.Beat ? Groove.ScoreOf(work.style, work.groove) : (float)world.Random.NextDouble());
                return true;
            }
            sideMinutes += minutes;
            if (sideMinutes < all) return false;
            sideMinutes = 0f;
            version++;
            if (craft == Craft.Print)
            {
                if (!world.TryPay(PaperPrice, "Papier et encre")) return true;
                work.stage = WorkStage.Printed;
                world.Notify($"« {work.title} » est imprimé. Mets-le dans ta boîte aux lettres, devant ta maison, pour l'envoyer à un éditeur.");
                return true;
            }
            work.isReread = true;
            work.quality = Math.Min(1f, work.quality + RereadGain);
            world.Skills.Gain(work.Kind.Skill, (int)(all * PointsPerMinute));
            world.Notify($"« {work.title} » est meilleur : {QualityOf(work)}.");
            return true;
        }

        /// <param name="gear">Le matériel, de 0 à 1.</param>
        /// <param name="touch">La chance du jour, ou ce que l'on a joué au studio, de 0 à 1.</param>
        void Finish(Work work, float gear, float touch)
        {
            float level = world.Skills.Level(work.Kind.Skill) / (float)Skills.MaxLevel;
            // Une chanson vaut aussi par son instru.
            if (work.art == Art.Song) gear = 0.5f * gear + 0.5f * work.beatQuality;
            float mood = world.Player.Needs[world.Player.Needs.Lowest] >= 30f ? 1f : 0.3f;
            work.quality = Math.Max(0.03f, Math.Min(0.97f, 0.5f * level + 0.3f * gear + 0.1f * mood + 0.1f * touch));
            work.stage = WorkStage.Ready;
            version++;
            world.Notify(string.Format(work.Kind.DoneWord, work.title));
        }

        /// <summary>Ce que l'auteur en pense, lui qui est trop près pour juger juste.</summary>
        public static string QualityOf(Work work) => work.quality < 0.25f ? "encore fragile" : work.quality < 0.42f ? "correct" : work.quality < 0.6f ? "bon" : work.quality < 0.8f ? "très bon" : "remarquable";

        // ---------------------------------------------------------------- Envoyer

        /// <summary>Renvoie null si cette œuvre peut partir là, sinon la raison.</summary>
        public string WhyCannotSend(Work work, Outlet outlet, bool isByPost)
        {
            if (work == null || outlet == null || outlet.Art != work.art || !work.IsMine) return "Cette œuvre ne peut pas partir.";
            if (work.isBought) return "Tu l'as achetée pour ta chanson.";
            if (work.art == Art.Film && !work.isShot) return "Tourne-le d'abord : UriStar, onglet Scène.";
            if (work.refusedBy.Contains(outlet.Id)) return $"{outlet.Name} l'a déjà refusé.";
            if (isByPost)
            {
                if (work.stage != WorkStage.Printed) return "Imprime-le d'abord.";
                if (outlet.IsAlone) return "Cela se fait sur l'ordinateur.";
                if (!CanPay(StampPrice)) return $"Il faut {Francs.Of(StampPrice)} de timbres.";
            }
            else if (work.art == Art.Book && !world.HasWorking("desk")) return "Il te faut un ordinateur qui marche.";
            if (work.Kind.IsReleased)
            {
                List<Work> busy = works.FindAll(other => other.art == work.art && other.stage >= WorkStage.Sent && other.stage < WorkStage.Done);
                if (busy.Count >= work.Kind.Together) return busy[0].stage == WorkStage.Out ? $"« {busy[0].title} » fait encore parler. Attends un peu." : $"« {busy[0].title} » attend déjà une réponse.";
            }
            else if (outlet.IsAlone && works.FindAll(other => other.art == work.art && other.outlet == outlet.Id && other.stage == WorkStage.Out).Count >= MaxOnRoad)
                return $"Pas plus de {MaxOnRoad} à la fois ici.";
            return null;
        }

        /// <param name="isByPost">Par la boîte aux lettres : plus long, mais un vrai manuscrit est mieux lu.</param>
        public string Send(int id, string outletId, bool isByPost)
        {
            Work work = Find(id);
            Outlet outlet = Outlet.Find(outletId);
            string problem = WhyCannotSend(work, outlet, isByPost);
            if (problem != null) return problem;
            if (isByPost && !world.TryPay(StampPrice, "Timbres")) return "Tu n'as pas assez d'argent.";
            double now = world.Clock.TotalMinutes;
            work.outlet = outlet.Id;
            work.isByPost = isByPost;
            work.word = "";
            version++;
            if (outlet.IsAlone)
            {
                Release(work, now);
                return null;
            }
            work.stage = WorkStage.Sent;
            work.due = now + Day * (isByPost ? 2 : 1) + Day * world.Random.NextDouble();
            world.Notify(work.art != Art.Book ? $"{outlet.Name} {(work.art == Art.Song ? "écoute" : "regarde")} « {work.title} »." : isByPost ? $"« {work.title} » est parti par la poste pour {outlet.Name}." : $"« {work.title} » est parti par mail chez {outlet.Name}.");
            return null;
        }

        // ---------------------------------------------------------------- Le temps passe

        internal void Tick()
        {
            if (works.Count == 0) return;
            double now = world.Clock.TotalMinutes;
            if (opensAt >= 0 && now >= opensAt) Open();
            for (int i = works.Count - 1; i >= 0; i--)
            {
                Work work = works[i];
                if (work.stage < WorkStage.Sent || work.stage == WorkStage.Done || work.due < 0 || now < work.due) continue;
                version++;
                if (work.stage == WorkStage.Sent) Judge(work);
                else if (work.stage == WorkStage.Accepted) Release(work, work.due);
                else if (work.Kind.IsReleased) SellBooks(work);
                else MeetPasser(work);
            }
        }

        internal void NewDay()
        {
            if (Fame.NewDay()) version++;
        }

        internal void OnArrest()
        {
            if (Fame.OnArrest()) version++;
        }

        /// <summary>Le comité de lecture, ou la galerie, répond.</summary>
        void Judge(Work work)
        {
            Outlet outlet = work.Outlet;
            double chance = 0.5 + (work.quality - outlet.Demands) * 2.2 + (work.isByPost ? PostGain : 0f) + 0.05 * Fame.Stars;
            bool isBook = work.art == Art.Book;
            if (world.Random.NextDouble() >= Math.Max(0.05, Math.Min(0.97, chance)))
            {
                work.stage = work.isByPost ? WorkStage.Printed : WorkStage.Ready;
                work.refusedBy.Add(outlet.Id);
                work.word = work.quality < outlet.Demands - 0.15f ? "Pas encore au niveau. Continuez à travailler." : work.isReread ? "Belle plume, mais ce n'est pas pour nous." : "Il manque une relecture soignée.";
                if (work.art == Art.Song) work.word = work.quality < outlet.Demands ? "Il y a une voix. Retravaillez-la, et revenez." : "Ce n'est pas notre son du moment.";
                else if (work.art == Art.Film) work.word = work.quality < outlet.Demands ? "Trop de longueurs pour nos salles." : "Notre programme est plein ce mois-ci.";
                else if (!isBook) work.word = work.quality < outlet.Demands ? "La main est encore hésitante. Revenez nous voir." : "Notre mur est plein en ce moment.";
                world.Notify($"{outlet.Name} refuse « {work.title} » : {char.ToLowerInvariant(work.word[0])}{work.word.Substring(1)}");
                return;
            }
            work.stage = WorkStage.Accepted;
            if (work.Kind.IsReleased)
            {
                work.word = isBook ? "Nous avons aimé votre texte. Il part à l'imprimerie." : work.art == Art.Song ? "On a monté le son. On la sort." : "L'affiche est déjà à l'imprimerie.";
                work.due += Day;
                world.Notify($"{outlet.Name} {(isBook ? "publie" : work.art == Art.Song ? "sort" : "projette")} « {work.title} » : c'est pour demain !");
                return;
            }
            work.word = "Nous l'accrochons au prochain vernissage.";
            work.due = -1;
            int waiting = works.FindAll(other => other.outlet == outlet.Id && other.stage == WorkStage.Accepted).Count;
            if (opensAt < 0 && waiting >= CanvasesToOpen)
            {
                double now = world.Clock.TotalMinutes;
                opensAt = Math.Floor(now / Day + 1.0) * Day + OpeningHour * 60.0;
                world.Notify($"{outlet.Name} accroche tes {waiting} toiles : vernissage demain soir à {OpeningHour:0} h.");
            }
            else world.Notify($"{outlet.Name} prend « {work.title} »." + (opensAt < 0 ? $" Encore {CanvasesToOpen - waiting} pour un vernissage." : ""));
        }

        /// <summary>Une œuvre ratée n'est presque jamais un phénomène, une œuvre réussie presque jamais un bide ; entre les deux, tout peut arriver.</summary>
        internal static Reception Draw(float quality, double roll)
        {
            float s = 2f * (quality - 0.5f), all = 0f;
            var weights = new float[Usual.Length];
            for (int i = 0; i < weights.Length; i++) all += weights[i] = Usual[i] * (float)Math.Exp(Tilt[i] * s);
            float left = (float)roll * all;
            for (int i = 0; i < weights.Length; i++)
                if ((left -= weights[i]) < 0f) return (Reception)(i + 1);
            return Reception.Phenomenon;
        }

        void Release(Work work, double at)
        {
            work.stage = WorkStage.Out;
            work.outAt = at;
            work.due = at + Day;
            work.day = 0;
            if (!work.Kind.IsReleased)
            {
                work.price = RoadPrice(work);
                if (work.outlet == Outlet.PlayersMarket)
                {
                    // Elle attend un joueur, aussi longtemps qu'il faut.
                    work.price = work.price * 3 / 200 * 100;
                    work.due = -1;
                }
                world.Notify($"« {work.title} » est {(work.art == Art.Painting ? "exposée au bord de la route" : "en vente")}, à {Francs.Of(work.price)}.");
                return;
            }
            WorkSize size = work.Kind.SizeOf(work);
            work.reception = Draw(work.quality, world.Random.NextDouble());
            work.price = size.Price;
            float[] low = { 0f, 0.15f, 0.5f, 1f, 2.3f, 6f }, high = { 0f, 0.35f, 0.9f, 1.6f, 4f, 10f };
            int kind = (int)work.reception;
            double factor = low[kind] + (high[kind] - low[kind]) * world.Random.NextDouble();
            work.target = Math.Max(3, Math.Min(work.Kind.Most, (int)(work.Outlet.Reach * size.Reach * factor * (1f + 0.5f * Fame.Stars))));
            Fame.OnRelease();
            Trade = work.Kind.Trade;
            int brand = BrandFee(size);
            if (brand > 0)
            {
                work.earned += brand;
                world.EarnSale(brand, "Une marque");
                Fame.Change(0f, -2f, $"« {work.title} », avec une marque");
            }
            world.Notify(brand > 0 ? $"« {work.title} » est en ligne : la marque te paie {Francs.Of(brand)}." : $"« {work.title} » est sorti : {work.Outlet.Name}. Premiers chiffres demain.");
        }

        static readonly int[] BrandFees = { 0, 20000, 50000, 110000, 240000, 500000 };

        /// <summary>Ce qu'une marque paie à ce format de vidéo, ou 0.</summary>
        public int BrandFee(WorkSize size) => size.Stars > 0 ? BrandFees[Fame.Stars] : 0;

        /// <summary>Part des ventes déjà faites au bout de ce nombre de jours. Un bide s'éteint vite ; un succès grandit de bouche à oreille.</summary>
        static double Share(Reception reception, int day, int days)
        {
            double t = Math.Min(1.0, day / (double)days);
            return reception >= Reception.Hit ? t * t * (3.0 - 2.0 * t) : reception == Reception.Good ? t : 1.0 - Math.Pow(1.0 - t, 2.2);
        }

        void SellBooks(Work work)
        {
            work.day++;
            work.due += Day;
            work.sold = (int)(work.target * Share(work.reception, work.day, work.Kind.Days));
            if (work.day == work.Kind.Verdict)
            {
                work.isKnown = true;
                PayAuthor(work);
                Applaud(work);
            }
            if (work.day < work.Kind.Days) return;
            work.sold = work.target;
            work.stage = WorkStage.Done;
            int paid = PayAuthor(work);
            world.Notify($"« {work.title} » : {Count(work.sold)} {work.Kind.Unit} en tout" + (paid > 0 ? $", et encore {Francs.Of(paid)} pour toi." : "."));
        }

        /// <summary>Ses droits d'auteur, deux fois : au verdict, puis à la fin.</summary>
        int PayAuthor(Work work)
        {
            int amount = (int)((long)(work.sold - work.paidFor) * work.price / work.Kind.Lot * work.Outlet.Percent / 100);
            work.paidFor = work.sold;
            amount -= PayPartners(work, amount);
            work.earned += amount;
            if (amount > 0) world.EarnSale(amount, work.Kind.PayLabel);
            return amount;
        }

        static readonly string[] Verdicts = { "", "un bide", "un accueil discret", "un bon accueil", "un succès", "un phénomène" };
        public static string NameOf(Reception reception) => Verdicts[(int)reception];

        /// <summary>Le public a tranché : la notoriété et l'image suivent.</summary>
        void Applaud(Work work)
        {
            float[] gains = { 0f, -2f, 1f, 4f, 11f, 15f }, likings = { 0f, -8f, 0f, 4f, 10f, 16f };
            int kind = (int)work.reception;
            float gain = gains[kind] * (gains[kind] > 0f ? work.Outlet.Weight : 1f);
            if (work.reception == Reception.Phenomenon) gain = Math.Max(gain, Fame.ToNextStar);
            string count = work.Kind.IsReleased ? $", déjà {Count(work.sold)} {work.Kind.Unit}" : "";
            world.Notify(work.reception == Reception.Phenomenon ? $"Tout Abidjan parle de « {work.title} »{count} !" : $"« {work.title} » : {NameOf(work.reception)}{count}.");
            Fame.Change(gain, likings[kind] * (work.art == Art.Clip ? 0.4f : 1f), $"« {work.title} », {NameOf(work.reception)}");
            foreach (Partner one in work.partners) OnShare?.Invoke(one.id, 0, gain * 0.5f, $"« {work.title} », avec {world.Player.Name}");
        }

        // ---------------------------------------------------------------- Vendre une toile

        /// <summary>Le prix d'une toile au bord de la route : ses points, fois la cote du peintre, et un peu plus si elle est belle.</summary>
        int RoadPrice(Work work) => (int)(work.Kind.SizeOf(work).Points * PointPrices[Fame.Stars] * (0.7f + 0.6f * work.quality)) / 100 * 100;

        /// <summary>Un passant s'arrête, ou non. Au sixième jour, il marchande.</summary>
        void MeetPasser(Work work)
        {
            work.day++;
            work.due += Day;
            bool isBargain = work.day >= 6;
            if (!isBargain && world.Random.NextDouble() >= 0.4 + 0.06 * Fame.Stars) return;
            if (isBargain) work.price = work.price * 6 / 1000 * 100;
            Sell(work, work.price);
            Fame.OnRelease();
            Fame.Change((0.4f + work.quality) * (work.art == Art.Beat ? 0.6f : 1f), 0.5f, $"« {work.title} », vendue");
            world.Notify($"{(work.art == Art.Beat ? "Un artiste" : "Un passant")} achète « {work.title} » {Francs.Of(work.price)}" + (isBargain ? ", après avoir marchandé." : "."));
        }

        void Sell(Work work, int amount)
        {
            work.sold = 1;
            work.earned = amount;
            work.stage = WorkStage.Done;
            work.isKnown = true;
            Trade = work.Kind.Trade;
            world.EarnSale(amount, work.Kind.PayLabel);
        }

        /// <summary>Le vernissage : tout se vend le même soir, ou presque rien.</summary>
        void Open()
        {
            double at = opensAt;
            opensAt = -1;
            version++;
            List<Work> shown = works.FindAll(work => work.art == Art.Painting && work.stage == WorkStage.Accepted);
            if (shown.Count == 0) return;
            float quality = 0f;
            foreach (Work work in shown) quality += work.quality / shown.Count;
            Reception reception = Draw(quality, world.Random.NextDouble());
            float[] shares = { 0f, 0.1f, 0.4f, 0.7f, 1f, 1f };
            int sold = 0, earned = 0;
            foreach (Work work in shown)
            {
                work.outAt = at;
                work.reception = reception;
                if (world.Random.NextDouble() >= shares[(int)reception])
                {
                    work.stage = WorkStage.Ready;
                    work.word = "Elle n'a pas trouvé d'acheteur au vernissage.";
                    work.refusedBy.Add(work.outlet);
                    continue;
                }
                work.price = RoadPrice(work) * (reception == Reception.Phenomenon ? 4 : 2);
                int mine = work.price * work.Outlet.Percent / 100;
                Sell(work, mine);
                sold++;
                earned += mine;
            }
            Fame.OnRelease();
            world.Notify($"Vernissage : {sold} toile{(sold > 1 ? "s" : "")} sur {shown.Count} vendue{(sold > 1 ? "s" : "")}" + (earned > 0 ? $", {Francs.Of(earned)} pour toi." : "."));
            Applaud(shown[0]);
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            data.arts = new ArtsState { works = new List<Work>(works), lastId = lastId, opensAt = opensAt, trade = Trade, rests = new List<ShowRest>(rests) };
            Fame.SaveTo(data.arts);
        }

        internal void LoadFrom(SaveData data)
        {
            works.Clear();
            ArtsState arts = data.arts ?? new ArtsState();
            if (arts.works != null) works.AddRange(arts.works);
            lastId = arts.lastId;
            opensAt = arts.opensAt;
            Trade = arts.trade ?? "";
            rests.Clear();
            if (arts.rests != null) rests.AddRange(arts.rests);
            Fame.LoadFrom(arts);
            version++;
        }
    }
}
