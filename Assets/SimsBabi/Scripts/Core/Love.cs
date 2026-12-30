using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    /// <summary>Le rang sert dans les paquets et les sauvegardes : on ajoute à la fin.</summary>
    public enum LoveStage : byte { None, Couple, Engaged, Married }

    /// <summary>Une façon de répondre pendant un rendez-vous : le caractère de l'autre décide si elle plaît.</summary>
    public enum LoveTone : byte { Funny, Sincere, Bold, Caring }

    /// <summary>Ce que l'on dit ou fait en tête-à-tête. Tout public : une main, un câlin, un bisou sur la joue, rien de plus.</summary>
    public sealed class LoveAct
    {
        public string Id, Label, Icon;

        /// <summary>Points de cœur gagnés quand ça se passe bien.</summary>
        public float Points;

        /// <summary>Traits de l'autre qui aident, puis ceux qui freinent.</summary>
        public string[] Likes = { }, Dislikes = { };

        /// <summary>La réaction, après le prénom : bien, puis moins bien.</summary>
        public string Good, Shy;

        /// <summary>Geste montré à l'écran ; null pour des paroles.</summary>
        public Gesture? Gesture;

        public const string Confess = "avouer", Together = "ensemble", Hands = "main", Hug = "calin", Kiss = "bisou", Home = "habiter", Propose = "fiancer";

        /// <summary>Le rang sert dans les paquets et les sauvegardes : on ajoute à la fin.</summary>
        public static readonly IReadOnlyList<LoveAct> All = new[]
        {
            new LoveAct { Id = Confess, Label = "Avouer ton faible", Icon = "coeur", Points = 12f, Likes = new[] { "optimiste", "sociable", "aventurier" }, Dislikes = new[] { "solitaire", "pessimiste" },
                Good = "sourit et baisse les yeux : « Toi aussi, je t'aime bien. »", Shy = "ne sait pas quoi répondre. Laisse-lui un peu de temps." },
            new LoveAct { Id = Together, Label = "Proposer d'être ensemble", Icon = "coeur", Points = 10f, Likes = new[] { "optimiste", "pantouflard", "zen" }, Dislikes = new[] { "solitaire", "tetu" },
                Good = "dit oui, sans même réfléchir.", Shy = "préfère attendre encore un peu." },
            new LoveAct { Id = Hands, Label = "Lui tenir la main", Icon = "social", Points = 3f, Likes = new[] { "zen", "pantouflard", "optimiste" }, Dislikes = new[] { "nerveux" },
                Good = "serre ta main dans la sienne.", Shy = "rit et reprend sa main : « On nous regarde ! »", Gesture = Online.Gesture.HoldHand },
            new LoveAct { Id = Hug, Label = "Un câlin", Icon = "humeur", Points = 4f, Likes = new[] { "sociable", "optimiste", "paresseux" }, Dislikes = new[] { "solitaire", "maniaque" },
                Good = "te serre dans ses bras.", Shy = "te tapote l'épaule, un peu raide.", Gesture = Online.Gesture.Hug },
            new LoveAct { Id = Kiss, Label = "Un bisou sur la joue", Icon = "coeur", Points = 4f, Likes = new[] { "drole", "aventurier", "melomane" }, Dislikes = new[] { "nerveux", "tetu" },
                Good = "rougit, puis fait semblant de rien.", Shy = "tourne la tête au mauvais moment. Vous éclatez de rire.", Gesture = Online.Gesture.CheekKiss },
            new LoveAct { Id = Home, Label = "Proposer de vivre ensemble", Icon = "maison", Points = 8f, Likes = new[] { "pantouflard", "sociable", "optimiste" }, Dislikes = new[] { "solitaire", "aventurier" },
                Good = "a déjà choisi son côté de l'armoire.", Shy = "aime encore trop sa tranquillité." },
            new LoveAct { Id = Propose, Label = "Demander en mariage", Icon = "fete", Points = 12f, Likes = new[] { "optimiste", "travailleur", "pantouflard" }, Dislikes = new[] { "aventurier", "pessimiste" },
                Good = "dit oui, puis appelle tout le quartier.", Shy = "te demande un peu de patience." },
        };

        public static LoveAct Find(string id)
        {
            foreach (LoveAct act in All)
                if (act.Id == id) return act;
            return null;
        }

        public static int IndexOf(LoveAct act)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == act) return i;
            return -1;
        }

        internal int FitFor(Neighbour person) => Love.Fit(person, Likes, Dislikes);
    }

    /// <summary>Un lieu de rendez-vous. Son activité garde un nom ordinaire : un ami en visite ne voit que « Au cinéma ».</summary>
    public sealed class DatePlace
    {
        public string Name, Icon;
        public Activity Activity;

        /// <summary>Événements possibles sur place (LifeEvents).</summary>
        public string[] Scenes;

        /// <summary>Le rang sert dans les paquets : on ajoute à la fin.</summary>
        public static readonly IReadOnlyList<DatePlace> All = new[]
        {
            new DatePlace { Name = "Au maquis", Icon = "fete", Activity = Activity.Find("maquis"), Scenes = new[] { "coeur_maquis", "coeur_danse" } },
            new DatePlace { Name = "À la plage", Icon = "sortie", Activity = Activity.Find("bassam"), Scenes = new[] { "coeur_plage", "coeur_vague" } },
            new DatePlace { Name = "Au marché", Icon = "courses", Activity = Activity.Stroll, Scenes = new[] { "coeur_marche", "coeur_mangue" } },
            new DatePlace { Name = "Au cinéma", Icon = "tele", Activity = Activity.Cinema, Scenes = new[] { "coeur_cinema", "coeur_film" } },
        };
    }

    /// <summary>
    /// L'amour avec un habitant du jeu. Fermé tant que le serveur n'a pas dit que le joueur est adulte : rien ne naît, rien ne s'affiche,
    /// rien ne se fait. L'autre est toujours un voisin adulte et libre, jamais un parent, et il a son mot à dire.
    /// </summary>
    public sealed class Love
    {
        public const float Max = 100f, TogetherFrom = 45f, HomeFrom = 60f, ProposeFrom = 80f;
        public const int DaysBeforeEngagement = 7, CoolDays = 5, PartyCost = 50000;
        const float CourtedFrom = 30f, LeavesBelow = 12f, FirstHeart = 12f, EndOfDate = 4f, SceneGood = 12f, SceneFlat = 4f, SceneBad = -4f;
        const float QuarrelHeart = -10f, PeaceHeart = 8f, NeglectHeart = -3f, BreakFriendship = -25f, GuestPoints = 4f;
        const int MinEngagedDays = 3, NeglectDays = 4, QuarrelDays = 3, WeddingDayOfWeek = 5;
        const double UsualChance = 0.68, PerFit = 0.15, PerLikeness = 0.05, QuarrelChance = 0.05, MorningChance = 0.45;
        const float DateFrom = 10f, DateUntil = 21f, WedFrom = 9f, WedUntil = 20f;

        /// <summary>Causes de dispute, après « Il y a de l'orage : ». Les deux premières sont vraies ; les autres se tirent au hasard. On ajoute à la fin.</summary>
        static readonly string[] Reasons =
        {
            "plus un mot gentil depuis des jours", "la vaisselle s'entasse", "tu as fini l'alloco sans demander", "tu as répondu « hum » à une longue histoire",
            "la télécommande a encore disparu", "tu as dit que sa sauce était « spéciale »"
        };
        const int Neglected = 0, Dirty = 1, FirstRandom = 2;

        static readonly string[] Mornings =
        {
            "« Bien dormi ? Moi, j'ai rêvé d'alloco. Et de toi. »", "« Mange quelque chose avant de sortir, hein. »", "« Le soleil est déjà fort. Toi aussi, courage ! »",
            "« J'ai entendu notre chanson dans le gbaka. »", "« Bonne journée. On se raconte tout ce soir. »"
        };

        readonly World world;
        readonly Random dice;
        readonly float[] hearts = new float[Neighbour.All.Count];

        /// <summary>Rendez-vous déjà faits, puis le dernier jour où on l'a invité, et les gestes de la journée, un bit chacun.</summary>
        readonly int[] outings = new int[Neighbour.All.Count], askedDay = new int[Neighbour.All.Count], actDay = new int[Neighbour.All.Count], acts = new int[Neighbour.All.Count];

        int since, careDay, weddingDay;

        /// <summary>Après une rupture : avec qui, et jusqu'à quel jour on laisse passer le temps.</summary>
        Neighbour former;
        int coolUntil;

        /// <summary>Rendez-vous accepté, avec le lieu ; puis celui à qui l'on répond pendant la scène.</summary>
        Neighbour dateWith, sceneWith;
        int datePlace;
        bool isSceneDone;

        /// <summary>Cause de la dispute dont on n'a pas encore parlé, ou -1.</summary>
        int quarrel = -1;

        internal Love(World world, int seed)
        {
            this.world = world;
            // Des dés à part, comme pour le quartier.
            dice = new Random(seed * 13 + 11);
            for (int i = 0; i < hearts.Length; i++) askedDay[i] = actDay[i] = -1;
        }

        /// <summary>Vrai seulement pour un joueur adulte. Le serveur le décide à chaque connexion ; ce n'est pas dans la partie enregistrée.</summary>
        public bool IsOpen { get; private set; }
        public void Open() => IsOpen = true;

        /// <summary>Le joueur n'est plus reconnu adulte. L'histoire reste enregistrée, mais plus rien n'en paraît.</summary>
        public void Close()
        {
            IsOpen = false;
            world.CloseEvent(id => id.StartsWith(LifeEvents.LovePrefix, StringComparison.Ordinal));
        }

        /// <summary>En couple avec un autre joueur. Le serveur le dit ; ce n'est pas dans la partie enregistrée.</summary>
        public bool IsTaken { get; private set; }

        /// <summary>Une histoire commence ou finit avec un autre joueur : on ne court pas deux histoires à la fois.</summary>
        public void SetTaken(bool isTaken)
        {
            if (IsTaken == isTaken) return;
            IsTaken = isTaken;
            if (isTaken && Partner == null)
            {
                Array.Clear(hearts, 0, hearts.Length);
                dateWith = sceneWith = null;
                world.CloseEvent(id => id.StartsWith(LifeEvents.LovePrefix, StringComparison.Ordinal));
            }
            Changed();
        }

        /// <summary>Ce que le joueur ressent d'un moment partagé avec un autre joueur (Emotion).</summary>
        public void Live(string emotion, bool isOuting = false)
        {
            if (!IsOpen) return;
            world.Feelings.Feel(emotion);
            if (isOuting) world.Report(Outing);
        }

        /// <summary>Augmente quand quelque chose change.</summary>
        public int Version { get; private set; }

        /// <summary>Celui ou celle avec qui le joueur est en couple, ou null.</summary>
        public Neighbour Partner { get; private set; }
        public LoveStage Stage { get; private set; }
        public int DaysToWedding => Math.Max(0, weddingDay - Today);

        /// <summary>Le joueur et son voisin échangent un geste tendre : le serveur choisit qui a le droit de le voir.</summary>
        public event Action<Neighbour, Gesture> Shown;

        int Today => world.Clock.Day;
        static int RankOf(Neighbour person)
        {
            for (int i = 0; i < Neighbour.All.Count; i++)
                if (Neighbour.All[i] == person) return i;
            return -1;
        }

        Bond BondOf(Neighbour person) => world.Neighbours.Find(person.Id);

        internal static int Fit(Neighbour person, string[] likes, string[] dislikes)
        {
            int fit = 0;
            foreach (string trait in person.Character) fit += Array.IndexOf(likes, trait) >= 0 ? 1 : Array.IndexOf(dislikes, trait) >= 0 ? -1 : 0;
            return fit;
        }

        // ---------------------------------------------------------------- Avec qui

        /// <summary>Le joueur est adulte, et cette personne aussi, libre et sans lien de famille. Vérifié à chaque étape.</summary>
        public bool CanLove(Neighbour person) =>
            IsOpen && person != null && person.Kin == null && person.IsAdult && RankOf(person) >= 0 && world.Quarter.SpouseOf(person) == null && !world.Quarter.IsPromised(person);

        public float HeartOf(Neighbour person) => IsOpen && RankOf(person) >= 0 ? hearts[RankOf(person)] : 0f;

        /// <summary>Le joueur et lui se plaisent : il ne se fiance pas avec un autre voisin.</summary>
        internal bool IsCourting(Neighbour person) => IsOpen && (person == Partner || HeartOf(person) >= CourtedFrom);

        /// <summary>Quelqu'un lui plaît, sans être encore en couple.</summary>
        internal bool HasCrush => IsOpen && !IsTaken && Partner == null && Array.Exists(hearts, heart => heart > 0f);

        /// <summary>« ta compagne », « ton mari » ; null pour les autres.</summary>
        public string TitleFor(Neighbour person)
        {
            if (!IsOpen || person == null || person != Partner) return null;
            switch (Stage)
            {
                case LoveStage.Married: return person.IsWoman ? "ta femme" : "ton mari";
                case LoveStage.Engaged: return person.IsWoman ? "ta fiancée" : "ton fiancé";
                default: return person.IsWoman ? "ta compagne" : "ton compagnon";
            }
        }

        /// <summary>« Ta compagne depuis 3 jours », « Un petit faible », ou la fin d'une histoire.</summary>
        public string LabelOf(Neighbour person)
        {
            if (!CanLove(person)) return "";
            string title = TitleFor(person);
            if (Stage == LoveStage.Engaged && title != null) return DaysToWedding > 0 ? $"Mariage dans {DaysToWedding} jour{(DaysToWedding > 1 ? "s" : "")}" : "Le mariage, c'est aujourd'hui";
            if (title != null)
            {
                int days = Today - since;
                return char.ToUpperInvariant(title[0]) + title.Substring(1) + (days > 0 ? $" depuis {days} jour{(days > 1 ? "s" : "")}" : " depuis aujourd'hui");
            }
            if (person == former && Today < coolUntil) return "Votre histoire est finie";
            float heart = HeartOf(person);
            return heart >= TogetherFrom ? "Vous vous plaisez beaucoup" : heart > 0f ? "Un petit faible" : "De bons amis";
        }

        /// <summary>Null si l'on peut se rapprocher de cette personne, sinon la raison, assez courte pour un bouton.</summary>
        string WhyCannotCourt(Neighbour person)
        {
            if (!CanLove(person)) return "Impossible";
            if (IsTaken || Partner != null && Partner != person) return "Tu es déjà en couple";
            if (person == former && Today < coolUntil) return "Laisse passer un peu de temps";
            return world.Neighbours.IsUpset(BondOf(person)) ? "Excuse-toi d'abord" : null;
        }

        // ---------------------------------------------------------------- Paroles et gestes

        /// <summary>Ce qui a un sens avec cette personne maintenant ; vide si rien n'est permis.</summary>
        public List<LoveAct> ActsFor(Neighbour person)
        {
            var list = new List<LoveAct>();
            if (!CanLove(person) || IsTaken || Partner != null && Partner != person) return list;
            // Rien à proposer à quelqu'un que l'on connaît à peine.
            if (Partner == null && HeartOf(person) <= 0f && BondOf(person).Level < BondLevel.Friend) return list;
            foreach (LoveAct act in LoveAct.All)
                if (Fits(act, person)) list.Add(act);
            return list;
        }

        bool Fits(LoveAct act, Neighbour person)
        {
            if (act.Id == LoveAct.Confess || act.Id == LoveAct.Together) return Partner == null;
            if (Partner != person) return false;
            return act.Id == LoveAct.Home ? !world.Household.Has(person) : act.Id != LoveAct.Propose || Stage == LoveStage.Couple;
        }

        bool HasDone(LoveAct act, int rank) => actDay[rank] == Today && (acts[rank] & 1 << LoveAct.IndexOf(act)) != 0;

        /// <summary>Null si c'est possible, sinon la raison.</summary>
        public string WhyCannot(LoveAct act, Neighbour person)
        {
            string problem = WhyCannotCourt(person);
            if (problem != null) return problem;
            if (!Fits(act, person)) return "Pas maintenant";
            int rank = RankOf(person);
            if (HasDone(act, rank)) return "Déjà fait aujourd'hui";
            switch (act.Id)
            {
                case LoveAct.Confess: return hearts[rank] <= 0f && BondOf(person).Level < BondLevel.Close ? "Soyez d'abord amis proches" : null;
                case LoveAct.Together: return outings[rank] == 0 ? "Sortez d'abord ensemble" : hearts[rank] < TogetherFrom ? "C'est encore trop tôt" : null;
                case LoveAct.Home: return hearts[rank] < HomeFrom ? "C'est encore trop tôt" : world.Household.WhyCannotHost(person);
                case LoveAct.Propose:
                    int left = since + DaysBeforeEngagement - Today;
                    return left > 0 ? $"Encore {left} jour{(left > 1 ? "s" : "")}" : hearts[rank] < ProposeFrom ? "C'est encore trop tôt" : null;
                default: return null;
            }
        }

        /// <summary>Son personnage dans la maison, voisin de passage ou habitant ; null s'il n'est pas là.</summary>
        SimAgent BodyOf(Neighbour person)
        {
            SimAgent body = world.FindBody(person) ?? (world.Guest != null && world.Guest.Name == person.Name ? world.Guest : null);
            return body != null && body.IsHome && !body.IsAsleep ? body : null;
        }

        public bool IsHere(Neighbour person) => person != null && BodyOf(person) != null;

        /// <summary>Le joueur le rejoint d'abord s'il le faut.</summary>
        public bool Do(LoveAct act, Neighbour person)
        {
            if (act == null || !CanLove(person)) return false;
            SimAgent body = BodyOf(person);
            string problem = WhyCannot(act, person) ?? (world.IsOutside || world.Player.State == SimState.Away ? "Rentre d'abord chez toi" : body == null ? $"{person.Name} n'est pas avec toi" : null);
            if (Refuse(problem)) return false;
            return world.Player.Tell(body, null, act);
        }

        bool Refuse(string problem)
        {
            if (problem != null) world.Notify(problem + ".");
            return problem != null;
        }

        /// <summary>Les deux sont face à face : l'autre répond.</summary>
        internal void Settle(LoveAct act, Neighbour person)
        {
            if (WhyCannot(act, person) != null) return;
            int rank = RankOf(person);
            if (actDay[rank] != Today) acts[rank] = 0;
            actDay[rank] = Today;
            acts[rank] |= 1 << LoveAct.IndexOf(act);
            careDay = Today;
            bool isYes = dice.NextDouble() < ChanceOf(person, act.FitFor(person));
            Changed();
            if (!isYes)
            {
                // Un non n'est pas une dispute : on pourra redemander demain.
                if (act.Gesture == null) world.Feelings.Fail("rateau");
                world.Notify($"{person.Name} {act.Shy}");
                return;
            }
            Warm(rank, act.Id == LoveAct.Confess && hearts[rank] <= 0f ? FirstHeart : act.Points);
            world.Notify($"{person.Name} {act.Good}");
            switch (act.Id)
            {
                case LoveAct.Confess:
                    world.Feelings.Feel("papillons");
                    world.Inspire("tete_a_tete");
                    break;
                case LoveAct.Together:
                    Partner = person;
                    Stage = LoveStage.Couple;
                    since = Today;
                    // On ne court pas deux histoires à la fois.
                    for (int i = 0; i < hearts.Length; i++)
                        if (i != rank) hearts[i] = 0f;
                    world.Feelings.Feel("couple");
                    world.Quarter.TellAbout(NewsKind.Together, person);
                    break;
                case LoveAct.Home: world.Household.MoveIn(person); break;
                case LoveAct.Propose:
                    Stage = LoveStage.Engaged;
                    weddingDay = NextSaturday(MinEngagedDays);
                    world.Feelings.Feel("fiance");
                    world.Quarter.TellAbout(NewsKind.Betrothed, person);
                    world.Inspire("oui");
                    break;
                default:
                    world.Feelings.Feel("tendre");
                    Shown?.Invoke(person, act.Gesture.Value);
                    break;
            }
        }

        double ChanceOf(Neighbour person, int fit)
        {
            double chance = UsualChance + PerFit * fit + PerLikeness * world.Neighbours.LikenessOf(person) + HeartOf(person) / 400 + BondOf(person).Warmth;
            if (world.Feelings.Spirit == Spirit.Low) chance -= 0.1;
            return Math.Max(0.1, Math.Min(0.97, chance));
        }

        void Warm(int rank, float points) => hearts[rank] = Math.Max(0f, Math.Min(Max, hearts[rank] + points));

        void Changed()
        {
            Version++;
            world.Neighbours.Touch();
        }

        int NextSaturday(int after)
        {
            int day = Today + after;
            while ((day - 1) % GameClock.DaysPerMonth != WeddingDayOfWeek) day++;
            return day;
        }

        // ---------------------------------------------------------------- Rendez-vous

        /// <summary>Null si l'on peut l'inviter là maintenant.</summary>
        public string WhyCannotDate(Neighbour person, DatePlace place)
        {
            string problem = WhyCannotCourt(person);
            if (problem != null) return problem;
            int rank = RankOf(person);
            if (hearts[rank] <= 0f) return "Avoue d'abord ton faible";
            if (askedDay[rank] == Today) return "Déjà demandé aujourd'hui";
            if (!world.HasHome || world.IsOutside) return "Rentre d'abord chez toi";
            float hour = world.Clock.HourOfDay;
            if (hour < DateFrom || hour >= DateUntil) return "Pas à cette heure-ci";
            if (BodyOf(person) == null) problem = world.Household.Has(person) ? "N'est pas disponible" : world.Neighbours.WhyCannotReach(BondOf(person));
            return problem ?? world.Quarter.WhyBusy(person) ?? world.WhyCannotDo(place.Activity);
        }

        /// <summary>L'invite : il accepte ou non, puis les deux partent.</summary>
        public bool Date(Neighbour person, DatePlace place)
        {
            if (place == null || !CanLove(person) || Refuse(WhyCannotDate(person, place))) return false;
            askedDay[RankOf(person)] = Today;
            Changed();
            if (dice.NextDouble() >= ChanceOf(person, 0) + (person == Partner ? 0.25 : 0.1))
            {
                world.Notify($"{person.Name} aimerait bien, mais pas aujourd'hui.");
                return false;
            }
            SimAgent housemate = world.FindBody(person);
            if (!world.Player.Command(SimOrder.Do(place.Activity, false, person))) return false;
            housemate?.Command(SimOrder.Do(place.Activity));
            dateWith = person;
            for (int i = 0; i < DatePlace.All.Count; i++)
                if (DatePlace.All[i] == place) datePlace = i;
            isSceneDone = false;
            world.Notify($"{person.Name} dit oui. En route !");
            return true;
        }

        /// <summary>Une sortie entre amis n'est pas un rendez-vous.</summary>
        internal void ForgetDate() => dateWith = null;

        /// <summary>Le joueur rentre : vrai si c'était un rendez-vous.</summary>
        internal bool OnOuting(Activity activity, Neighbour company)
        {
            if (!IsOpen || company == null || company != dateWith || activity != DatePlace.All[datePlace].Activity) return false;
            dateWith = null;
            if (!CanLove(company)) return true;
            int rank = RankOf(company);
            outings[rank]++;
            careDay = Today;
            Warm(rank, EndOfDate);
            Changed();
            world.Feelings.Feel("tete_a_tete");
            world.Report(Outing);
            world.Notify($"Tu rentres le sourire aux lèvres. {company.Name} t'envoie déjà un message.");
            return true;
        }

        internal const string Outing = "rendez_vous";

        static readonly string[][] ToneLikes =
        {
            new[] { "drole", "optimiste", "sociable", "paresseux" }, new[] { "zen", "solitaire", "pantouflard", "optimiste" },
            new[] { "aventurier", "sportif", "melomane", "couche_tard" }, new[] { "travailleur", "maniaque", "cordon_bleu", "main_verte", "nerveux" }
        };
        static readonly string[][] ToneDislikes =
        {
            new[] { "pessimiste", "nerveux" }, new[] { "drole", "tetu" }, new[] { "pantouflard", "nerveux", "solitaire" }, new[] { "aventurier", "tetu" }
        };

        /// <summary>Sa réponse pendant la scène. Le trait que le joueur a en commun avec ce ton l'aide à sonner juste.</summary>
        internal void Reply(LoveTone tone)
        {
            Neighbour person = sceneWith;
            sceneWith = null;
            if (!CanLove(person)) return;
            int fit = Fit(person, ToneLikes[(int)tone], ToneDislikes[(int)tone]);
            double chance = ChanceOf(person, fit);
            foreach (string trait in ToneLikes[(int)tone])
                if (world.Traits.Has(trait)) chance += 0.1;
            bool isGood = dice.NextDouble() < chance;
            Warm(RankOf(person), isGood ? SceneGood : fit < 0 ? SceneBad : SceneFlat);
            Changed();
            if (isGood) world.Feelings.Feel("papillons");
            world.Notify(isGood ? $"{person.Name} te regarde autrement. Bien joué." : fit < 0 ? $"{person.Name} regarde ailleurs. Ce n'était pas le bon ton." : $"{person.Name} sourit et parle d'autre chose.");
        }

        // ---------------------------------------------------------------- Disputes et rupture

        void Quarrel(int reason)
        {
            quarrel = reason;
            Warm(RankOf(Partner), QuarrelHeart);
            BondOf(Partner).Upset(Today + QuarrelDays);
            world.Feelings.Fail("orage");
            world.Inspire(Wish.ReconcileWith(Partner));
            Changed();
        }

        /// <summary>Le joueur répond à la dispute. S'il la laisse passer, elle s'oublie toute seule en quelques jours.</summary>
        /// <param name="chance">De base ; le caractère de l'autre fait le reste.</param>
        internal void MakeUp(double chance)
        {
            quarrel = -1;
            if (Partner == null) return;
            if (Partner.Is("zen") || Partner.Is("optimiste")) chance += 0.15;
            if (Partner.Is("tetu")) chance -= 0.15;
            if (dice.NextDouble() < chance)
            {
                world.Notify($"{Partner.Name} finit par sourire. L'orage est passé.");
                Forgive();
            }
            else if (chance > 0) world.Notify($"{Partner.Name} a besoin d'un peu de temps.");
            Changed();
        }

        void Forgive()
        {
            world.Report(Wish.PardonOf(Partner));
            BondOf(Partner).Forgive();
            OnForgiven(Partner);
        }

        /// <summary>Des excuses acceptées, dites en face ou au téléphone.</summary>
        internal void OnForgiven(Neighbour person)
        {
            if (!IsOpen || person != Partner) return;
            quarrel = -1;
            careDay = Today;
            world.CloseEvent(id => id == LifeEvents.LoveQuarrel);
            Warm(RankOf(person), PeaceHeart);
            Version++;
        }

        /// <summary>À tout moment, et sans rien payer.</summary>
        public bool BreakUp(Neighbour person)
        {
            if (!IsOpen || person == null || person != Partner) return false;
            End($"{person.Name} et toi, c'est fini. Ça passera.");
            return true;
        }

        void End(string text)
        {
            Neighbour person = Partner;
            former = person;
            coolUntil = Today + CoolDays;
            hearts[RankOf(person)] = 0f;
            Partner = null;
            Stage = LoveStage.None;
            quarrel = -1;
            dateWith = sceneWith = null;
            BondOf(person).Grow(BreakFriendship);
            world.CloseEvent(id => id.StartsWith(LifeEvents.LovePrefix, StringComparison.Ordinal));
            world.Household.LeaveAfter(person, "vous n'êtes plus ensemble");
            world.Feelings.Feel("peine");
            world.Inspire("changer_idees");
            world.Notify(text);
            world.Quarter.TellAbout(NewsKind.Parted, person);
            Changed();
        }

        // ---------------------------------------------------------------- Le temps qui passe

        internal void NewDay(bool isPlaying)
        {
            if (!IsOpen) return;
            // Fiancé ou marié avec un autre entre-temps : le petit faible s'éteint.
            for (int i = 0; i < hearts.Length; i++)
                if (hearts[i] > 0f && !CanLove(Neighbour.All[i])) hearts[i] = 0f;
            Version++;
            if (Partner == null) return;
            // Absent ou en prison, on ne lui reproche pas son silence.
            if (!isPlaying || world.Law.IsJailed)
            {
                careDay++;
                return;
            }
            int rank = RankOf(Partner);
            bool isUpset = world.Neighbours.IsUpset(BondOf(Partner)), isNeglected = Today - careDay >= NeglectDays;
            if (isNeglected) Warm(rank, NeglectHeart);
            if (hearts[rank] < LeavesBelow)
            {
                End($"{Partner.Name} préfère en rester là. Vous vous quittez sans crier.");
                return;
            }
            if (isUpset) return;
            quarrel = -1;
            bool isDirty = world.Household.Has(Partner) && world.Household.IsMessy;
            double chance = QuarrelChance + (isNeglected ? 0.25 : 0) + (isDirty ? 0.15 : 0) + (Partner.Is("nerveux") || Partner.Is("tetu") ? 0.02 : 0);
            // La veille de la noce, tout le monde fait un effort.
            if (Stage != LoveStage.Engaged && dice.NextDouble() < chance) Quarrel(isNeglected ? Neglected : isDirty ? Dirty : FirstRandom + dice.Next(Reasons.Length - FirstRandom));
            else if (dice.NextDouble() < MorningChance)
            {
                world.Feelings.Feel("attention");
                world.Notify($"{Partner.Name} : {Mornings[dice.Next(Mornings.Length)]}");
            }
        }

        /// <summary>L'événement que l'amour lui réserve maintenant, ou null.</summary>
        internal LifeEvent Pending()
        {
            if (!IsOpen) return null;
            SimAgent player = world.Player;
            if (player.State == SimState.Away)
            {
                if (dateWith == null || isSceneDone || player.Current.Company != dateWith) return null;
                isSceneDone = true;
                sceneWith = dateWith;
                Version++;
                string[] scenes = DatePlace.All[datePlace].Scenes;
                return LifeEvents.Find(scenes[dice.Next(scenes.Length)]);
            }
            if (Partner == null || !world.IsAvailable) return null;
            if (quarrel >= 0)
            {
                if (world.Neighbours.IsUpset(BondOf(Partner))) return LifeEvents.Find(LifeEvents.LoveQuarrel);
                // La fâcherie est passée toute seule, pendant une absence : la vie reprend, noce comprise.
                quarrel = -1;
            }
            float hour = world.Clock.HourOfDay;
            bool isTime = Stage == LoveStage.Engaged && Today >= weddingDay && hour >= WedFrom && hour < WedUntil && !world.Neighbours.IsUpset(BondOf(Partner));
            return isTime ? LifeEvents.Find(LifeEvents.LoveWedding) : null;
        }

        /// <summary>{qui}, {cause} et {invites}.</summary>
        internal string Fill(string text)
        {
            Neighbour person = sceneWith ?? Partner;
            if (person == null) return text;
            return text.Replace("{qui}", person.Name).Replace("{cause}", Reasons[Math.Max(0, quarrel)]).Replace("{invites}", GuestNames());
        }

        List<Bond> Guests()
        {
            var guests = new List<Bond>();
            foreach (Bond bond in world.Neighbours.All)
                if (bond.HasMet && bond.Neighbour != Partner && !world.Neighbours.IsUpset(bond) && bond.Level >= BondLevel.Acquaintance) guests.Add(bond);
            return guests;
        }

        string GuestNames()
        {
            List<Bond> guests = Guests();
            if (guests.Count == 0) return "Tout le quartier";
            var names = new List<string>();
            foreach (Bond bond in guests) names.Add(bond.Neighbour.Name);
            string last = names[names.Count - 1];
            names.RemoveAt(names.Count - 1);
            return names.Count == 0 ? last : $"{string.Join(", ", names)} et {last}";
        }

        internal void Postpone()
        {
            if (Stage != LoveStage.Engaged) return;
            weddingDay = NextSaturday(1);
            Changed();
        }

        internal void Marry()
        {
            if (Stage != LoveStage.Engaged || !CanLove(Partner)) return;
            foreach (Bond guest in Guests()) guest.Grow(GuestPoints);
            Stage = LoveStage.Married;
            since = careDay = Today;
            Warm(RankOf(Partner), Max);
            world.Feelings.Feel("marie");
            world.Quarter.TellAbout(NewsKind.Wed, Partner);
            Changed();
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            data.love = new SaveData.LoveState
            {
                hearts = (float[])hearts.Clone(), outings = (int[])outings.Clone(), askedDay = (int[])askedDay.Clone(), actDay = (int[])actDay.Clone(), acts = (int[])acts.Clone(),
                partner = RankOf(Partner), stage = (int)Stage, since = since, careDay = careDay, weddingDay = weddingDay, former = RankOf(former), coolUntil = coolUntil,
                dateWith = RankOf(dateWith), sceneWith = RankOf(sceneWith), datePlace = datePlace, isSceneDone = isSceneDone, quarrel = quarrel
            };
        }

        internal void LoadFrom(SaveData data)
        {
            SaveData.LoveState state = data.love;
            // Une partie d'avant cette étape.
            if (state == null || state.hearts.Length != hearts.Length) return;
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i] = state.hearts[i];
                outings[i] = state.outings[i];
                askedDay[i] = state.askedDay[i];
                actDay[i] = state.actDay[i];
                acts[i] = state.acts[i];
            }
            Partner = At(state.partner);
            Stage = Partner != null ? (LoveStage)state.stage : LoveStage.None;
            since = state.since;
            careDay = state.careDay;
            weddingDay = state.weddingDay;
            former = At(state.former);
            coolUntil = state.coolUntil;
            dateWith = At(state.dateWith);
            sceneWith = At(state.sceneWith);
            datePlace = state.datePlace;
            isSceneDone = state.isSceneDone;
            quarrel = state.quarrel;
            Version++;
        }

        static Neighbour At(int rank) => rank >= 0 && rank < Neighbour.All.Count ? Neighbour.All[rank] : null;
    }
}
