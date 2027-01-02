using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Une prestation qui se repose : on ne remplit pas la même salle tous les soirs.</summary>
    [Serializable]
    public sealed class ShowRest
    {
        public string id = "";
        public double until;
    }

    public enum ShowGenre : byte { Studio, Concert, Comedy, Shoot, Acting, Football, Tv, Fashion, Dance, Kitchen, Esport, Photo, Cinema }

    /// <summary>
    /// Une prestation en personne (validée le 2 janvier 2027) : on va sur place, on joue cinq moments, et le résultat dépend de ses choix et de son niveau.
    /// Concerts, sketchs, rôles, matchs… passent tous par ici.
    /// </summary>
    public sealed class ShowKind
    {
        public string Id, Name, Words, Icon, Trade;
        public ShowGenre Genre;

        /// <summary>Le lieu où cela se passe (voir Workplace).</summary>
        public string Place;

        /// <summary>Le plan où l'on va : toujours la même commune, pour que l'on s'y retrouve.</summary>
        public string Plan
        {
            get
            {
                Workplace place = Workplace.Find(Place);
                return place.IsVenue ? place.HomePlan : place.PlanIn(Genre == ShowGenre.Kitchen ? "cocody" : "plateau");
            }
        }

        /// <summary>Là où l'on se tient (WorkTask.Id) : c'est aussi ce qui choisit les gestes.</summary>
        public string Mark
        {
            get
            {
                switch (Genre)
                {
                    case ShowGenre.Studio: return "act_cabine";
                    case ShowGenre.Concert: return "act_chant";
                    case ShowGenre.Comedy: return "act_rire";
                    case ShowGenre.Shoot: return "act_realiser";
                    case ShowGenre.Acting: return "act_jouer";
                    case ShowGenre.Football: return "act_ballon";
                    case ShowGenre.Tv: return "act_direct";
                    case ShowGenre.Fashion: return "act_podium";
                    case ShowGenre.Dance: return "act_danse";
                    case ShowGenre.Kitchen: return "cuisine_feu";
                    case ShowGenre.Esport: return "act_manette";
                    case ShowGenre.Photo: return "studio_photo";
                    default: return "act_fauteuil";
                }
            }
        }

        /// <summary>La compétence qui compte, puis ce qu'il faut pour être pris.</summary>
        public Skill Skill;
        public int Level, Stars;

        /// <summary>L'œuvre qu'il faut avoir : une chanson sortie, un sketch écrit, un scénario fini.</summary>
        public Art? Art;

        /// <summary>Ce que coûte la salle, puis les places, le prix du billet et la part de l'artiste ; ou un cachet fixe.</summary>
        public int Hire, Seats, Ticket, Percent, Fee;

        /// <summary>Jours de jeu avant de recommencer, et ce que cela pèse dans la notoriété.</summary>
        public int Rest;
        public float Weight;

        /// <summary>L'art d'une chanson ou d'un film ne se joue pas deux fois : c'est une étape de sa création.</summary>
        public bool IsMaking => Genre == ShowGenre.Studio || Genre == ShowGenre.Shoot;

        public static readonly IReadOnlyList<ShowKind> All = new[]
        {
            new ShowKind { Id = "studio", Name = "Séance au studio", Words = "Enregistre ta chanson avec un ingénieur du son", Icon = "micro", Genre = ShowGenre.Studio, Place = "disques", Trade = "Musique", Skill = Skill.Singing, Art = Core.Art.Song, Hire = 15000, Rest = 0, Weight = 0f },
            new ShowKind { Id = "maquis", Name = "Concert au maquis", Words = "Quatre-vingts places, et tout le monde te voit transpirer", Icon = "micro", Genre = ShowGenre.Concert, Place = "scene", Trade = "Musique", Skill = Skill.Singing, Art = Core.Art.Song, Hire = 5000, Seats = 80, Ticket = 1000, Percent = 50, Rest = 4, Weight = 1.2f },
            new ShowKind { Id = "palais", Name = "Concert au Palais", Words = "Mille deux cents fauteuils rouges", Icon = "micro", Genre = ShowGenre.Concert, Place = "scene", Trade = "Musique", Skill = Skill.Singing, Level = 3, Stars = 2, Art = Core.Art.Song, Hire = 200000, Seats = 1200, Ticket = 3000, Percent = 30, Rest = 10, Weight = 3f },
            new ShowKind { Id = "grandstade", Name = "Concert au stade", Words = "Vingt mille personnes connaissent tes paroles", Icon = "micro", Genre = ShowGenre.Concert, Place = "stade", Trade = "Musique", Skill = Skill.Singing, Level = 6, Stars = 5, Art = Core.Art.Song, Hire = 4000000, Seats = 20000, Ticket = 5000, Percent = 9, Rest = 24, Weight = 5f },
            new ShowKind { Id = "rire1", Name = "Soirée rire au maquis", Words = "Le public mange pendant que tu parles", Icon = "humeur", Genre = ShowGenre.Comedy, Place = "scene", Trade = "Humour", Skill = Skill.Comedy, Art = Core.Art.Skit, Hire = 5000, Seats = 80, Ticket = 1000, Percent = 50, Rest = 4, Weight = 1.2f },
            new ShowKind { Id = "rire2", Name = "Seul en scène au Palais", Words = "Une heure, un micro, et toi", Icon = "humeur", Genre = ShowGenre.Comedy, Place = "scene", Trade = "Humour", Skill = Skill.Comedy, Level = 3, Stars = 2, Art = Core.Art.Skit, Hire = 200000, Seats = 1200, Ticket = 3000, Percent = 30, Rest = 10, Weight = 3f },
            new ShowKind { Id = "rire3", Name = "Gala du rire au stade", Words = "Un stade entier qui rit en même temps", Icon = "humeur", Genre = ShowGenre.Comedy, Place = "stade", Trade = "Humour", Skill = Skill.Comedy, Level = 6, Stars = 5, Art = Core.Art.Skit, Hire = 4000000, Seats = 20000, Ticket = 5000, Percent = 9, Rest = 24, Weight = 5f },
            new ShowKind { Id = "tournage", Name = "Tourner mon film", Words = "Ton scénario, ta caméra, ton équipe", Icon = "tele", Genre = ShowGenre.Shoot, Place = "plateau_tv", Trade = "Cinéma", Skill = Skill.Directing, Art = Core.Art.Film, Rest = 0, Weight = 0f },
            new ShowKind { Id = "figurant", Name = "Figurant", Words = "Tu passes au fond de l'image, mais tu y es", Icon = "tele", Genre = ShowGenre.Acting, Place = "plateau_tv", Trade = "Cinéma", Skill = Skill.Acting, Fee = 8000, Rest = 3, Weight = 0.5f },
            new ShowKind { Id = "second", Name = "Second rôle", Words = "Le meilleur ami, celui qui fait rire", Icon = "tele", Genre = ShowGenre.Acting, Place = "plateau_tv", Trade = "Cinéma", Skill = Skill.Acting, Level = 2, Fee = 25000, Rest = 5, Weight = 1.2f },
            new ShowKind { Id = "premier", Name = "Premier rôle", Words = "C'est toi sur l'affiche", Icon = "tele", Genre = ShowGenre.Acting, Place = "plateau_tv", Trade = "Cinéma", Skill = Skill.Acting, Level = 4, Stars = 2, Fee = 90000, Rest = 8, Weight = 2.5f },
            new ShowKind { Id = "tete", Name = "Tête d'affiche", Words = "Le film ne se fait pas sans toi", Icon = "tele", Genre = ShowGenre.Acting, Place = "plateau_tv", Trade = "Cinéma", Skill = Skill.Acting, Level = 7, Stars = 4, Fee = 400000, Rest = 14, Weight = 4f },
            new ShowKind { Id = "football1", Name = "Tournoi du quartier", Words = "Le terrain est bosselé, le public est exigeant", Icon = "trophee", Genre = ShowGenre.Football, Place = "stade", Trade = "Football", Skill = Skill.Football, Level = 0, Stars = 0, Fee = 10000, Rest = 3, Weight = 0.7f },
            new ShowKind { Id = "football2", Name = "Match de championnat", Words = "Maillot propre, et recruteur dans la tribune", Icon = "trophee", Genre = ShowGenre.Football, Place = "stade", Trade = "Football", Skill = Skill.Football, Level = 3, Stars = 1, Fee = 45000, Rest = 6, Weight = 1.7f },
            new ShowKind { Id = "football3", Name = "Grand match au stade", Words = "Toute la ville retient son souffle", Icon = "trophee", Genre = ShowGenre.Football, Place = "stade", Trade = "Football", Skill = Skill.Football, Level = 6, Stars = 3, Fee = 220000, Rest = 12, Weight = 3.2f },
            new ShowKind { Id = "tv1", Name = "Chronique du matin", Words = "Trois minutes, entre la météo et la recette", Icon = "tele", Genre = ShowGenre.Tv, Place = "plateau_tv", Trade = "Télévision", Skill = Skill.Presence, Level = 0, Stars = 0, Fee = 10000, Rest = 3, Weight = 0.7f },
            new ShowKind { Id = "tv2", Name = "Animer une émission", Words = "Ton nom au générique", Icon = "tele", Genre = ShowGenre.Tv, Place = "plateau_tv", Trade = "Télévision", Skill = Skill.Presence, Level = 3, Stars = 1, Fee = 45000, Rest = 6, Weight = 1.7f },
            new ShowKind { Id = "tv3", Name = "Grande soirée en direct", Words = "Aucune deuxième prise possible", Icon = "tele", Genre = ShowGenre.Tv, Place = "plateau_tv", Trade = "Télévision", Skill = Skill.Presence, Level = 6, Stars = 3, Fee = 220000, Rest = 12, Weight = 3.2f },
            new ShowKind { Id = "fashion1", Name = "Photos pour une boutique", Words = "Dix tenues avant midi", Icon = "vetement", Genre = ShowGenre.Fashion, Place = "scene", Trade = "Mannequinat", Skill = Skill.Presence, Level = 0, Stars = 0, Fee = 10000, Rest = 3, Weight = 0.7f },
            new ShowKind { Id = "fashion2", Name = "Défilé de créateur", Words = "Un podium, et des flashs", Icon = "vetement", Genre = ShowGenre.Fashion, Place = "scene", Trade = "Mannequinat", Skill = Skill.Presence, Level = 3, Stars = 1, Fee = 45000, Rest = 6, Weight = 1.7f },
            new ShowKind { Id = "fashion3", Name = "Ouvrir la semaine de la mode", Words = "La première tenue, c'est toi", Icon = "vetement", Genre = ShowGenre.Fashion, Place = "scene", Trade = "Mannequinat", Skill = Skill.Presence, Level = 6, Stars = 3, Fee = 220000, Rest = 12, Weight = 3.2f },
            new ShowKind { Id = "dance1", Name = "Battle de quartier", Words = "Un cercle, une enceinte, et du courage", Icon = "fete", Genre = ShowGenre.Dance, Place = "scene", Trade = "Danse", Skill = Skill.Dancing, Level = 0, Stars = 0, Fee = 10000, Rest = 3, Weight = 0.7f },
            new ShowKind { Id = "dance2", Name = "Danser dans un clip", Words = "Huit temps, quarante fois", Icon = "fete", Genre = ShowGenre.Dance, Place = "scene", Trade = "Danse", Skill = Skill.Dancing, Level = 3, Stars = 1, Fee = 45000, Rest = 6, Weight = 1.7f },
            new ShowKind { Id = "dance3", Name = "Ballet au Palais", Words = "Le rideau se lève sur toi", Icon = "fete", Genre = ShowGenre.Dance, Place = "scene", Trade = "Danse", Skill = Skill.Dancing, Level = 6, Stars = 3, Fee = 220000, Rest = 12, Weight = 3.2f },
            new ShowKind { Id = "kitchen1", Name = "Chef d'un soir", Words = "Vingt couverts, et une seule plaque qui marche", Icon = "repas", Genre = ShowGenre.Kitchen, Place = "restaurant", Trade = "Gastronomie", Skill = Skill.Cooking, Level = 0, Stars = 0, Fee = 10000, Rest = 3, Weight = 0.7f },
            new ShowKind { Id = "kitchen2", Name = "Concours de cuisine", Words = "Trois juges qui ne sourient pas", Icon = "repas", Genre = ShowGenre.Kitchen, Place = "restaurant", Trade = "Gastronomie", Skill = Skill.Cooking, Level = 3, Stars = 1, Fee = 45000, Rest = 6, Weight = 1.7f },
            new ShowKind { Id = "kitchen3", Name = "Banquet de gala", Words = "Quatre cents assiettes, toutes chaudes", Icon = "repas", Genre = ShowGenre.Kitchen, Place = "restaurant", Trade = "Gastronomie", Skill = Skill.Cooking, Level = 6, Stars = 3, Fee = 220000, Rest = 12, Weight = 3.2f },
            new ShowKind { Id = "esport1", Name = "Tournoi en ligne", Words = "Ta connexion a intérêt à tenir", Icon = "trophee", Genre = ShowGenre.Esport, Place = "plateau_tv", Trade = "Jeux vidéo", Skill = Skill.Gaming, Level = 0, Stars = 0, Fee = 10000, Rest = 3, Weight = 0.7f },
            new ShowKind { Id = "esport2", Name = "Ligue d'Abidjan", Words = "Cinq contre cinq, et un commentateur qui crie", Icon = "trophee", Genre = ShowGenre.Esport, Place = "plateau_tv", Trade = "Jeux vidéo", Skill = Skill.Gaming, Level = 3, Stars = 1, Fee = 45000, Rest = 6, Weight = 1.7f },
            new ShowKind { Id = "esport3", Name = "Finale d'Afrique", Words = "La scène, les écrans, la coupe", Icon = "trophee", Genre = ShowGenre.Esport, Place = "plateau_tv", Trade = "Jeux vidéo", Skill = Skill.Gaming, Level = 6, Stars = 3, Fee = 220000, Rest = 12, Weight = 3.2f },
            new ShowKind { Id = "photo1", Name = "Photos d'un mariage", Words = "Personne ne regarde l'objectif en même temps", Icon = "loupe", Genre = ShowGenre.Photo, Place = "studio", Trade = "Photographie", Skill = Skill.Photo, Level = 0, Stars = 0, Fee = 10000, Rest = 3, Weight = 0.7f },
            new ShowKind { Id = "photo2", Name = "Reportage en ville", Words = "La lumière ne t'attend pas", Icon = "loupe", Genre = ShowGenre.Photo, Place = "studio", Trade = "Photographie", Skill = Skill.Photo, Level = 3, Stars = 1, Fee = 45000, Rest = 6, Weight = 1.7f },
            new ShowKind { Id = "photo3", Name = "Portrait d'une star", Words = "Elle a onze minutes", Icon = "loupe", Genre = ShowGenre.Photo, Place = "studio", Trade = "Photographie", Skill = Skill.Photo, Level = 6, Stars = 3, Fee = 220000, Rest = 12, Weight = 3.2f }
        };

        /// <summary>La séance de cinéma, du côté des fauteuils.</summary>
        public const int CinemaTicket = 3000;
        public static readonly ShowKind Cinema = new ShowKind { Id = "seance", Name = "Séance de cinéma", Words = "", Icon = "tele", Genre = ShowGenre.Cinema, Place = "cinema", Trade = "", Hire = CinemaTicket };

        /// <summary>Un rôle dans le film d'un autre joueur : sa part vient des entrées.</summary>
        public static readonly ShowKind Friend = new ShowKind { Id = "ami", Name = "Jouer dans son film", Words = "", Icon = "tele", Genre = ShowGenre.Acting, Place = "plateau_tv", Trade = "Cinéma", Skill = Skill.Acting, Weight = 0f };

        public static ShowKind Find(string id)
        {
            foreach (ShowKind kind in All)
                if (kind.Id == id) return kind;
            return id == Cinema.Id ? Cinema : id == Friend.Id ? Friend : null;
        }
    }

    /// <summary>Une prestation en cours : cinq moments, trois façons de faire à chaque fois.</summary>
    public sealed class ShowRun
    {
        public const int Moments = 5, Answers = 3, BestAnswer = 2;

        /// <summary>De vraies secondes pour choisir ; après, on est resté planté là.</summary>
        public const int Seconds = 30;

        public readonly ShowKind Kind;
        readonly ShowMoment[] moments;
        readonly int[][] orders;
        int points;

        public int Step { get; private set; }
        public int Count => moments.Length;
        public bool IsOver => Step >= Count;

        /// <summary>De 0 à 1, sur ce qui a déjà été joué : c'est la jauge de la salle.</summary>
        public float Score => Step == 0 ? 0.5f : points / (float)(Step * BestAnswer);

        /// <summary>Ce que vient de donner son dernier choix, pour le dire à l'écran.</summary>
        public int Last { get; private set; } = -1;

        public ShowRun(ShowKind kind, Random random)
        {
            Kind = kind;
            List<ShowMoment> pool = ShowMoment.Of(kind.Genre);
            moments = new ShowMoment[Math.Min(Moments, pool.Count)];
            orders = new int[moments.Length][];
            var left = new List<ShowMoment>(pool);
            for (int i = 0; i < moments.Length; i++)
            {
                int pick = random.Next(left.Count);
                moments[i] = left[pick];
                left.RemoveAt(pick);
                int first = random.Next(Answers), second = (first + 1 + random.Next(Answers - 1)) % Answers;
                orders[i] = new[] { first, second, Answers - first - second };
            }
        }

        public string Text => IsOver ? "" : moments[Step].Text;
        public string AnswerAt(int rank) => IsOver ? "" : moments[Step].Answers[orders[Step][rank]];

        /// <summary>Son choix, ou -1 s'il n'a rien fait à temps.</summary>
        public void Play(int rank)
        {
            if (IsOver) return;
            Last = rank < 0 || rank >= Answers ? 0 : BestAnswer - orders[Step][rank];
            points += Last;
            Step++;
        }

        /// <summary>Il part avant la fin : ce qui n'a pas été joué ne vaut rien.</summary>
        public float FinalScore => points / (float)(Count * BestAnswer);
    }

    /// <summary>Ce qu'a donné une prestation.</summary>
    public sealed class ShowResult
    {
        public int Crowd, Pay;
        public float Score, Fame;
        public string Text = "";
    }

    public sealed partial class Arts
    {
        public const int StudioGear = 1, MostPlays = 3, MostPartners = 4, CastPercent = 5, BeatPercent = 10;
        const int ShowGain = 45;
        readonly List<ShowRest> rests = new List<ShowRest>();

        /// <summary>Son métier du moment, tel que l'affiche UriStar.</summary>
        public string Trade { get; private set; } = "";

        /// <summary>Quelqu'un d'autre a sa part : celui à qui elle va, le montant, la notoriété, et pourquoi.</summary>
        public Action<string, int, float, string> OnShare;

        public double RestOf(ShowKind kind)
        {
            ShowRest rest = rests.Find(one => one.id == kind.Id);
            return rest == null ? 0 : Math.Max(0, rest.until - world.Clock.TotalMinutes);
        }

        /// <summary>Ce qu'il peut jouer là : ses chansons sorties, ses sketchs, son scénario.</summary>
        public List<Work> RepertoireOf(ShowKind kind)
        {
            switch (kind.Genre)
            {
                case ShowGenre.Studio: return works.FindAll(work => work.art == Art.Song && work.stage == WorkStage.Making);
                case ShowGenre.Shoot: return works.FindAll(work => work.art == Art.Film && work.stage == WorkStage.Ready && !work.isShot);
                case ShowGenre.Concert: return works.FindAll(work => work.art == Art.Song && work.stage >= WorkStage.Out);
                case ShowGenre.Comedy: return works.FindAll(work => work.art == Art.Skit && work.stage == WorkStage.Ready && work.plays < MostPlays);
                default: return new List<Work>();
            }
        }

        public static int HireOf(ShowKind kind, Work work) => kind.Genre == ShowGenre.Shoot && work != null ? work.Kind.SizeOf(work).ShootCost : kind.Hire;

        /// <summary>Renvoie null s'il peut y aller maintenant, sinon la raison.</summary>
        public string WhyCannotPlay(ShowKind kind, Work work)
        {
            if (kind == null) return "Cette prestation n'existe plus.";
            if (Fame.Stars < kind.Stars) return $"Il faut {kind.Stars} étoile{(kind.Stars > 1 ? "s" : "")}.";
            if (world.Skills.Level(kind.Skill) < kind.Level) return $"{Skills.NameOf(kind.Skill)} : il faut le niveau {kind.Level}.";
            if (kind.Art != null && (work == null || !RepertoireOf(kind).Contains(work)))
                return kind.Genre == ShowGenre.Concert ? "Sors d'abord une chanson." : kind.Genre == ShowGenre.Comedy ? "Écris d'abord un sketch." : kind.Genre == ShowGenre.Shoot ? "Écris d'abord un scénario." : "Choisis d'abord le nom de ta chanson.";
            double rest = RestOf(kind);
            if (rest > 0) return $"Encore {Math.Ceiling(rest / Day):0} jour{(rest > Day ? "s" : "")} avant de recommencer.";
            if (world.Player.Needs[NeedType.Energy] < 15f) return "Tu es trop fatigué. Repose-toi d'abord.";
            int hire = HireOf(kind, work);
            return CanPay(hire) ? null : $"Il faut {Francs.Of(hire)}.";
        }

        /// <summary>Il entre en scène : la salle se paie d'avance.</summary>
        public string BeginShow(ShowKind kind, Work work)
        {
            string problem = WhyCannotPlay(kind, work);
            if (problem != null) return problem;
            int hire = HireOf(kind, work);
            if (hire > 0 && !world.TryPay(hire, kind.Name)) return "Tu n'as pas assez d'argent.";
            if (kind.Rest > 0)
            {
                rests.RemoveAll(one => one.id == kind.Id || one.until <= world.Clock.TotalMinutes);
                rests.Add(new ShowRest { id = kind.Id, until = world.Clock.TotalMinutes + kind.Rest * Day });
            }
            Trade = kind.Trade;
            version++;
            return null;
        }

        /// <summary>Le rideau tombe. Le niveau compte autant que ce que l'on a joué.</summary>
        /// <param name="played">De 0 à 1 : les cinq moments.</param>
        /// <param name="partners">Ceux qui jouaient avec lui, pour un film.</param>
        public ShowResult EndShow(ShowKind kind, Work work, float played, List<Partner> partners = null)
        {
            float level = Math.Min(1f, world.Skills.Level(kind.Skill) / (kind.Level + 3f)), score = Math.Max(0f, Math.Min(1f, 0.6f * played + 0.4f * level));
            var result = new ShowResult { Score = score };
            version++;
            world.Skills.Gain(kind.Skill, (int)(ShowGain * (0.6f + 0.8f * played)));
            world.Player.Needs[NeedType.Energy] -= 12f;
            world.Player.Needs[NeedType.Fun] += 10f;
            if (work != null && works.Contains(work) && kind.IsMaking)
            {
                if (kind.Genre == ShowGenre.Studio)
                {
                    Finish(work, StudioGear, played);
                    result.Text = $"« {work.title} » est dans la boîte : {QualityOf(work)}.";
                    return result;
                }
                if (partners != null) work.partners.AddRange(partners);
                float help = 0.02f * work.partners.Count;
                work.isShot = true;
                work.quality = Math.Max(0.03f, Math.Min(0.97f, 0.55f * work.quality + 0.4f * score + help));
                result.Text = $"« {work.title} » est tourné : {QualityOf(work)}. Monte-le, puis sors-le.";
                return result;
            }
            bool isStaged = work != null && works.Contains(work);
            if (isStaged) score = result.Score = Math.Max(0f, Math.Min(1f, 0.7f * score + 0.3f * work.quality * work.Kind.SizeOf(work).Reach - 0.1f * (work.art == Art.Skit ? work.plays : 0)));
            if (kind.Seats > 0)
            {
                // Une salle se remplit d'abord avec son nom ; au-delà de ce qu'il fallait, elle déborde.
                double fill = 0.3 + 0.13 * (Fame.Stars - kind.Stars) + 0.45 * score + 0.1 * world.Random.NextDouble() + (Fame.Image < -35f ? -0.15 : 0);
                result.Crowd = (int)(kind.Seats * Math.Max(0.08, Math.Min(1.0, fill)));
                result.Pay = (int)((long)result.Crowd * kind.Ticket * kind.Percent / 100) / 100 * 100;
            }
            else result.Pay = (int)(kind.Fee * (0.5f + 0.7f * score)) / 100 * 100;
            result.Fame = kind.Weight * (score * 3f - 0.8f);
            if (result.Pay > 0) world.EarnSale(result.Pay, kind.Name);
            Fame.OnRelease();
            Fame.Change(result.Fame, score * 8f - 3f, isStaged ? $"{kind.Name} : « {work.title} »" : kind.Name);
            if (isStaged)
            {
                work.plays++;
                work.earned += result.Pay;
                if (work.art == Art.Skit && work.plays >= MostPlays)
                {
                    work.stage = WorkStage.Done;
                    work.word = "Le public le connaît par cœur.";
                }
            }
            string word = score < 0.25f ? "Un soir à oublier" : score < 0.5f ? "C'est passé, sans plus" : score < 0.75f ? "Belle prestation" : "Un triomphe";
            result.Text = word + (result.Crowd > 0 ? $" devant {Count(result.Crowd)} personnes" : "") + (result.Pay > 0 ? $" : {Francs.Of(result.Pay)} pour toi." : ".");
            return result;
        }

        // ---------------------------------------------------------------- À plusieurs

        int PayPartners(Work work, int amount)
        {
            int given = 0;
            if (amount <= 0 || OnShare == null) return 0;
            foreach (Partner one in work.partners)
            {
                int share = (int)((long)amount * one.percent / 100);
                if (share <= 0) continue;
                given += share;
                OnShare(one.id, share, 0f, $"Ta part de « {work.title} », avec {world.Player.Name}");
            }
            return given;
        }

        /// <summary>Sa part de l'œuvre d'un autre.</summary>
        public void Receive(int amount, float fame, string text)
        {
            if (amount > 0)
            {
                world.EarnSale(amount, "Part d'une œuvre");
                world.Notify($"{text} : {Francs.Of(amount)}.");
            }
            if (fame != 0f) Fame.Change(fame, 0f, text);
            version++;
        }

        /// <summary>Ses instrus qui peuvent porter une chanson.</summary>
        public List<Work> Beats => works.FindAll(work => work.art == Art.Beat && work.stage == WorkStage.Ready);

        void TakeBeat(Work song, int beatId)
        {
            Work beat = beatId == 0 ? null : Find(beatId);
            if (beat == null || beat.art != Art.Beat || beat.stage != WorkStage.Ready) return;
            song.beat = beat.title;
            song.beatQuality = beat.quality;
            song.groove = beat.groove;
            song.maker = beat.maker;
            foreach (Partner one in beat.partners) song.partners.Add(one);
            beat.stage = WorkStage.Done;
            beat.word = $"Dans ta chanson « {song.title} ».";
        }

        /// <summary>Une de ses instrus part chez un autre joueur, qui l'a payée. Null si elle n'est plus en vente.</summary>
        public Work SellBeat(int id, string buyer)
        {
            Work beat = Find(id);
            if (beat == null || beat.art != Art.Beat || beat.stage != WorkStage.Out || beat.outlet != Outlet.PlayersMarket) return null;
            beat.stage = WorkStage.Done;
            beat.earned += beat.price;
            beat.word = $"Achetée par {buyer}.";
            Trade = beat.Kind.Trade;
            world.EarnSale(beat.price, beat.Kind.PayLabel);
            Fame.OnRelease();
            Fame.Change(beat.Outlet.Weight + beat.quality, 0.5f, $"« {beat.title} », vendue à {buyer}");
            world.Notify($"{buyer} achète ton instru « {beat.title} » : {Francs.Of(beat.price)}. Tu toucheras {BeatPercent} % de sa chanson.");
            version++;
            return beat;
        }

        /// <summary>L'instru d'un autre arrive dans ses affaires : elle sert pour une chanson.</summary>
        public void TakeBought(Work beat, string makerId, string makerName)
        {
            works.Add(new Work
            {
                id = ++lastId, art = Art.Beat, style = beat.style, size = beat.size, title = beat.title, about = beat.about, groove = beat.groove, quality = beat.quality, stage = WorkStage.Ready, isReread = true,
                isBought = true, maker = makerName, partners = new List<Partner> { new Partner { id = makerId, name = makerName, percent = BeatPercent } }
            });
            Forget();
            version++;
        }

        /// <summary>Un spectateur de plus, venu en personne.</summary>
        public void AddVisitor(int id)
        {
            Work film = Find(id);
            if (film == null || film.art != Art.Film || film.stage != WorkStage.Out) return;
            film.target++;
            film.sold++;
            version++;
        }

        /// <summary>« 12 400 », pour lire un grand nombre.</summary>
        public static string Count(int number) => number.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '\u00a0');
    }
}
