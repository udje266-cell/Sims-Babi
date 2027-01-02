using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum Art : byte { Book, Painting }

    /// <summary>En cours, fini, imprimé, envoyé, accepté, sorti, puis terminé : tout est vendu, ou l'on n'en parle plus.</summary>
    public enum WorkStage : byte { Making, Ready, Printed, Sent, Accepted, Out, Done }

    public enum Reception : byte { Unknown, Flop, Quiet, Good, Hit, Phenomenon }

    /// <summary>Ce que l'on fait pour son œuvre, devant un meuble de la maison (voir FurnitureUse.Craft).</summary>
    public enum Craft : byte { Write, Reread, Print, Paint, Retouch }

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
    }

    /// <summary>Un art que l'on pratique chez soi : ses genres, ses formats et ses mots.</summary>
    public sealed class ArtKind
    {
        public string Name, One, Icon, Trade;
        public Skill Skill;
        public string[] Styles;
        public WorkSize[] Sizes;

        /// <summary>Des titres tout prêts : en manque d'idées, et pour ceux qui n'écrivent pas librement.</summary>
        public string[] Titles;

        static readonly ArtKind[] Kinds =
        {
            new ArtKind
            {
                Name = "Livre", One = "ton livre", Icon = "lecture", Trade = "Écriture", Skill = Skill.Writing,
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
                Name = "Toile", One = "ta toile", Icon = "pinceau", Trade = "Peinture", Skill = Skill.Painting,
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

        public static readonly IReadOnlyList<Outlet> All = new[]
        {
            new Outlet { Id = "cahiers", Art = Art.Book, Name = "Les Petits Cahiers", Words = "Petite maison, accueille les débutants", Demands = 0.2f, Reach = 150, Percent = 12, Weight = 0.8f },
            new Outlet { Id = "ebrie", Art = Art.Book, Name = "La Plume d'Ébrié", Words = "Connue dans toutes les librairies", Demands = 0.45f, Reach = 400, Percent = 10 },
            new Outlet { Id = "fromager", Art = Art.Book, Name = "Éditions Grand Fromager", Words = "La plus exigeante, et la plus lue", Demands = 0.65f, Reach = 800, Percent = 10, Weight = 1.3f },
            new Outlet { Id = "seul", Art = Art.Book, Name = "Se publier seul, en ligne", Words = "Sans attendre : peu de lecteurs, mais la moitié du prix pour toi", Reach = 45, Percent = 50, Weight = 0.6f },
            new Outlet { Id = "route", Art = Art.Painting, Name = "Vendre au bord de la route", Words = "Un passant finit par l'acheter", Percent = 100, Weight = 0.3f },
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
    public sealed class Arts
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

        /// <summary>Change dès qu'il y a quelque chose de nouveau à montrer.</summary>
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
        Work Rough(Art art) => works.FindLast(work => work.art == art && work.stage == WorkStage.Ready && !work.isReread);
        Work Unprinted => works.FindLast(work => work.art == Art.Book && work.stage == WorkStage.Ready);

        // ---------------------------------------------------------------- Créer

        /// <summary>Renvoie null s'il peut commencer, sinon la raison.</summary>
        public string WhyCannotStart(Art art, int size)
        {
            ArtKind kind = ArtKind.Of(art);
            if (size < 0 || size >= kind.Sizes.Length) return "Choisis un format.";
            if (Making(art) is Work now) return $"Finis d'abord « {now.title} ».";
            int cost = kind.Sizes[size].Cost;
            if (!CanPay(cost)) return $"Il faut {Francs.Of(cost)} pour la toile et les couleurs.";
            return null;
        }

        /// <summary>Le titre et la description ont déjà été relus par le serveur.</summary>
        public string Start(Art art, int style, int size, string title, string about)
        {
            string problem = WhyCannotStart(art, size);
            if (problem != null) return problem;
            ArtKind kind = ArtKind.Of(art);
            if (style < 0 || style >= kind.Styles.Length) return "Choisis un genre.";
            int cost = kind.Sizes[size].Cost;
            if (cost > 0 && !world.TryPay(cost, "Toile et couleurs")) return "Tu n'as pas assez d'argent.";
            works.Add(new Work { id = ++lastId, art = art, style = style, size = size, title = title, about = about });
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
            if (work.stage != WorkStage.Making && !work.IsMine) return "Elle est déjà partie.";
            works.Remove(work);
            version++;
            return null;
        }

        static Art ArtOf(Craft craft) => craft >= Craft.Paint ? Art.Painting : Art.Book;

        /// <summary>L'œuvre dont s'occupe ce geste, ou null.</summary>
        public Work TargetOf(Craft craft) => craft == Craft.Write || craft == Craft.Paint ? Making(ArtOf(craft)) : craft == Craft.Print ? Unprinted : Rough(ArtOf(craft));

        /// <summary>Renvoie null s'il peut s'y mettre, sinon la raison.</summary>
        public string WhyCannotPractice(Craft craft)
        {
            if (TargetOf(craft) != null)
                return craft == Craft.Print && !CanPay(PaperPrice) ? $"Il faut {Francs.Of(PaperPrice)} de papier et d'encre." : null;
            switch (craft)
            {
                case Craft.Write: return "Choisis d'abord le titre de ton livre.";
                case Craft.Paint: return "Choisis d'abord le nom de ta toile.";
                case Craft.Print: return "Aucun livre fini à imprimer.";
                case Craft.Reread: return "Aucun livre fini à relire.";
                default: return "Aucune toile finie à retoucher.";
            }
        }

        static float MinutesOf(Craft craft, Work work) => craft == Craft.Write || craft == Craft.Paint ? work.Kind.SizeOf(work).Minutes : craft == Craft.Print ? PrintMinutes : RereadMinutes;

        /// <summary>Minutes de jeu qui restent, pour la jauge au-dessus de sa tête.</summary>
        internal float MinutesLeft(Craft craft)
        {
            Work work = TargetOf(craft);
            if (work == null) return 1f;
            return Math.Max(1f, MinutesOf(craft, work) - (craft == Craft.Write || craft == Craft.Paint ? work.done : 0f));
        }

        /// <summary>Il se met à la relecture, à la retouche ou à l'impression : cela se fait d'une traite.</summary>
        internal void Begin() => sideMinutes = 0f;

        /// <summary>Il y passe un moment. Vrai quand c'est fini.</summary>
        internal bool Practice(Craft craft, FurnitureDefinition tool, float minutes)
        {
            Work work = TargetOf(craft);
            if (work == null) return true;
            float all = MinutesOf(craft, work);
            if (craft == Craft.Write || craft == Craft.Paint)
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
                Finish(work, tool);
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

        void Finish(Work work, FurnitureDefinition tool)
        {
            float level = world.Skills.Level(work.Kind.Skill) / (float)Skills.MaxLevel, gear = Math.Min(1f, 0.4f + 0.2f * tool.Decor);
            float mood = world.Player.Needs[world.Player.Needs.Lowest] >= 30f ? 1f : 0.3f;
            work.quality = Math.Max(0.03f, Math.Min(0.97f, 0.5f * level + 0.3f * gear + 0.1f * mood + 0.1f * (float)world.Random.NextDouble()));
            work.stage = WorkStage.Ready;
            version++;
            world.Notify(work.art == Art.Book ? $"Tu as fini d'écrire « {work.title} » ! Relis-le, puis envoie-le à un éditeur." : $"« {work.title} » est finie ! Retouche-la, ou vends-la.");
        }

        /// <summary>Ce que l'auteur en pense, lui qui est trop près pour juger juste.</summary>
        public static string QualityOf(Work work) => work.quality < 0.25f ? "encore fragile" : work.quality < 0.42f ? "correct" : work.quality < 0.6f ? "bon" : work.quality < 0.8f ? "très bon" : "remarquable";

        // ---------------------------------------------------------------- Envoyer

        /// <summary>Renvoie null si cette œuvre peut partir là, sinon la raison.</summary>
        public string WhyCannotSend(Work work, Outlet outlet, bool isByPost)
        {
            if (work == null || outlet == null || outlet.Art != work.art || !work.IsMine) return "Cette œuvre ne peut pas partir.";
            if (work.refusedBy.Contains(outlet.Id)) return $"{outlet.Name} l'a déjà refusé.";
            if (isByPost)
            {
                if (work.stage != WorkStage.Printed) return "Imprime-le d'abord.";
                if (outlet.IsAlone) return "Cela se fait sur l'ordinateur.";
                if (!CanPay(StampPrice)) return $"Il faut {Francs.Of(StampPrice)} de timbres.";
            }
            else if (work.art == Art.Book && !world.HasWorking("desk")) return "Il te faut un ordinateur qui marche.";
            if (work.art == Art.Book)
            {
                Work busy = works.Find(other => other.art == Art.Book && other.stage >= WorkStage.Sent && other.stage < WorkStage.Done);
                if (busy != null) return busy.stage == WorkStage.Out ? $"« {busy.title} » est encore en librairie." : $"« {busy.title} » attend déjà une réponse.";
            }
            else if (outlet.IsAlone && works.FindAll(other => other.art == Art.Painting && other.outlet == outlet.Id && other.stage == WorkStage.Out).Count >= MaxOnRoad)
                return $"Pas plus de {MaxOnRoad} toiles à la fois au bord de la route.";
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
            world.Notify(work.art == Art.Painting ? $"{outlet.Name} regarde « {work.title} »." : isByPost ? $"« {work.title} » est parti par la poste pour {outlet.Name}." : $"« {work.title} » est parti par mail chez {outlet.Name}.");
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
                else if (work.art == Art.Book) SellBooks(work);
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
                if (!isBook) work.word = work.quality < outlet.Demands ? "La main est encore hésitante. Revenez nous voir." : "Notre mur est plein en ce moment.";
                world.Notify($"{outlet.Name} refuse « {work.title} » : {char.ToLowerInvariant(work.word[0])}{work.word.Substring(1)}");
                return;
            }
            work.stage = WorkStage.Accepted;
            if (isBook)
            {
                work.word = "Nous avons aimé votre texte. Il part à l'imprimerie.";
                work.due += Day;
                world.Notify($"{outlet.Name} publie « {work.title} » ! Il sort demain.");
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
            if (work.art == Art.Painting)
            {
                work.price = RoadPrice(work);
                world.Notify($"« {work.title} » est exposée au bord de la route, à {Francs.Of(work.price)}.");
                return;
            }
            WorkSize size = work.Kind.SizeOf(work);
            work.reception = Draw(work.quality, world.Random.NextDouble());
            work.price = size.Price;
            float[] low = { 0f, 0.15f, 0.5f, 1f, 2.3f, 6f }, high = { 0f, 0.35f, 0.9f, 1.6f, 4f, 10f };
            int kind = (int)work.reception;
            double factor = low[kind] + (high[kind] - low[kind]) * world.Random.NextDouble();
            work.target = Math.Max(3, Math.Min(MostBooks, (int)(work.Outlet.Reach * size.Reach * factor * (1f + 0.5f * Fame.Stars))));
            Fame.OnRelease();
            world.Notify($"« {work.title} » est sorti : {work.Outlet.Name}. Premiers chiffres demain.");
        }

        /// <summary>Un best-seller, ici, c'est 5 000 à 10 000 exemplaires.</summary>
        const int MostBooks = 10000;

        /// <summary>Part des ventes déjà faites au bout de ce nombre de jours. Un bide s'éteint vite ; un succès grandit de bouche à oreille.</summary>
        static double Share(Reception reception, int day)
        {
            double t = Math.Min(1.0, day / (double)SellDays);
            return reception >= Reception.Hit ? t * t * (3.0 - 2.0 * t) : reception == Reception.Good ? t : 1.0 - Math.Pow(1.0 - t, 2.2);
        }

        void SellBooks(Work work)
        {
            work.day++;
            work.due += Day;
            work.sold = (int)(work.target * Share(work.reception, work.day));
            if (work.day == VerdictDay)
            {
                work.isKnown = true;
                PayAuthor(work);
                Applaud(work);
            }
            if (work.day < SellDays) return;
            work.sold = work.target;
            work.stage = WorkStage.Done;
            int paid = PayAuthor(work);
            world.Notify($"« {work.title} » : {work.sold} exemplaires vendus en tout" + (paid > 0 ? $", derniers droits {Francs.Of(paid)}." : "."));
        }

        /// <summary>Ses droits d'auteur, deux fois : au verdict, puis à la fin.</summary>
        int PayAuthor(Work work)
        {
            int amount = (int)((long)(work.sold - work.paidFor) * work.price * work.Outlet.Percent / 100);
            work.paidFor = work.sold;
            work.earned += amount;
            if (amount > 0) world.EarnSale(amount, "Droits d'auteur");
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
            string count = work.art == Art.Book ? $", déjà {work.sold} exemplaires" : "";
            world.Notify(work.reception == Reception.Phenomenon ? $"Tout Abidjan parle de « {work.title} »{count} !" : $"« {work.title} » : {NameOf(work.reception)}{count}.");
            Fame.Change(gain, likings[kind], $"« {work.title} », {NameOf(work.reception)}");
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
            Fame.Change(0.4f + work.quality, 0.5f, $"« {work.title} », vendue dans la rue");
            world.Notify($"Un passant achète « {work.title} » {Francs.Of(work.price)}" + (isBargain ? ", après avoir marchandé." : "."));
        }

        void Sell(Work work, int amount)
        {
            work.sold = 1;
            work.earned = amount;
            work.stage = WorkStage.Done;
            work.isKnown = true;
            world.EarnSale(amount, "Vente d'une toile");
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
            data.arts = new ArtsState { works = new List<Work>(works), lastId = lastId, opensAt = opensAt };
            Fame.SaveTo(data.arts);
        }

        internal void LoadFrom(SaveData data)
        {
            works.Clear();
            ArtsState arts = data.arts ?? new ArtsState();
            if (arts.works != null) works.AddRange(arts.works);
            lastId = arts.lastId;
            opensAt = arts.opensAt;
            Fame.LoadFrom(arts);
            version++;
        }
    }
}
