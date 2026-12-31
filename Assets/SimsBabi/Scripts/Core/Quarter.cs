using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Le rang sert dans les paquets et les sauvegardes : on ajoute à la fin.</summary>
    public enum NewsKind : byte { Friends, Quarrel, Peace, NewTrade, Engaged, Married,
        /// <summary>L'histoire du joueur avec A : ensemble, fiancés, mariés, séparés (voir Love).</summary>
        Together, Betrothed, Wed, Parted,
        /// <summary>Le joueur et A ont accueilli un enfant (voir Family).</summary>
        NewChild }

    /// <summary>Une nouvelle du quartier : elle concerne un ou deux voisins.</summary>
    public sealed class QuarterNews
    {
        public int Day;
        public NewsKind Kind;

        /// <summary>B vaut A quand la nouvelle ne concerne que lui.</summary>
        public Neighbour A, B;

        /// <summary>Rang de la cause d'une dispute ou du nouveau métier ; pour une réconciliation, 1 si c'est grâce au joueur.</summary>
        public int Detail;

        public string Text
        {
            get
            {
                string pair = $"{A.Name} et {B.Name}";
                bool areWomen = A.IsWoman && B.IsWoman;
                switch (Kind)
                {
                    case NewsKind.Friends: return $"{pair} sont devenu{(areWomen ? "es amies" : "s amis")}.";
                    case NewsKind.Quarrel: return $"{pair} ne se parlent plus : {Quarter.Reasons[Detail]}.";
                    case NewsKind.Peace: return $"{(Detail == 1 ? "Grâce à toi, " : "")}{pair} se sont réconcilié{(areWomen ? "es" : "s")}.";
                    case NewsKind.NewTrade: return $"{A.Name} change de métier : {Trade.All[Detail].NameFor(A.IsWoman)}.";
                    case NewsKind.Engaged: return $"{pair} vont se marier.";
                    case NewsKind.Together: return $"{A.Name} et toi, vous êtes ensemble.";
                    case NewsKind.Betrothed: return $"{A.Name} et toi, vous allez vous marier.";
                    case NewsKind.Wed: return $"{A.Name} et toi, vous êtes mariés.";
                    case NewsKind.Parted: return $"{A.Name} et toi, vous n'êtes plus ensemble.";
                    case NewsKind.NewChild: return $"{A.Name} et toi, vous avez accueilli un enfant.";
                    default: return $"{pair} se sont mariés.";
                }
            }
        }

        public string Icon => Kind == NewsKind.Quarrel ? "alerte" : Kind == NewsKind.Peace ? "ok" : Kind == NewsKind.NewTrade ? "travail" : Kind == NewsKind.Friends ? "groupe" : Kind == NewsKind.Engaged || Kind == NewsKind.Together || Kind == NewsKind.Betrothed ? "coeur" : Kind == NewsKind.Parted ? "social" : "fete";
        public bool Concerns(Neighbour neighbour) => A == neighbour || B == neighbour;
    }

    /// <summary>
    /// La vie du quartier, sans le joueur : les journées des huit voisins, leurs amitiés, leurs disputes, leurs métiers et leurs mariages.
    /// Chacun prend une décision par jour de jeu, sur le serveur. Une nouvelle par jour au plus ; trois en tout pendant une absence, puis le quartier attend.
    /// </summary>
    public sealed class Quarter
    {
        public const int MaxNews = 12, MaxAway = 3, MaxCouples = 2;
        const int Strangers = 40, PerLikeness = 10, FriendsFrom = 60, LoversFrom = 82, Highest = 100;
        const int AfterQuarrel = -25, AfterPeace = 15, MaxFeuds = 2;
        const double QuarrelChance = 0.02, QuarrelPerClash = 0.05, HotHeadChance = 0.02, PeaceChance = 0.22, CalmBonus = 0.15, StubbornMalus = 0.1;
        const double TradeChance = 0.012, RestlessTradeChance = 0.03, EngagedChance = 0.35;
        const int TradeDays = 14, DaysBetweenWeddings = 28, MinEngagedDays = 2, WeddingDayOfWeek = 5;
        const int AskEvery = 4, AskWithin = 2, FreshDays = 7;
        const float AskFrom = 9f, AskUntil = 20f;
        const float CrossedPoints = 3f;
        const int EarlyRiser = 5, Riser = 6, LateRiser = 9;

        /// <summary>Causes de dispute, après « ne se parlent plus : ». On ajoute à la fin.</summary>
        public static readonly string[] Reasons =
        {
            "une histoire de musique trop forte", "une dette de 500 F jamais rendue", "une marmite prêtée et jamais revenue", "un coq qui chante à quatre heures",
            "une place de parking", "un secret répété à tout le quartier", "un match des Éléphants", "du linge tombé dans la poussière"
        };

        sealed class Feud
        {
            public int A, B, Reason;
        }

        readonly World world;
        readonly Random dice;
        readonly int count = Neighbour.All.Count;
        readonly int[] trades, tradeDays, spouses;

        /// <summary>Amitié entre deux voisins, de 0 à 100, lue dans les deux sens.</summary>
        readonly int[] ties;
        readonly List<Feud> feuds = new List<Feud>();
        readonly List<QuarterNews> news = new List<QuarterNews>();
        int groom = -1, bride = -1, weddingDay, lastWeddingDay = -DaysBetweenWeddings;

        /// <summary>Nouvelles arrivées pendant l'absence du joueur.</summary>
        int away;
        int crossedDay = -1;

        /// <summary>La dispute dont le joueur doit entendre parler, puis le jour de la dernière.</summary>
        int askA = -1, askB = -1, askReason, askDay = -AskEvery;

        /// <param name="seed">Des dés à part : la vie du quartier ne change pas les autres tirages.</param>
        internal Quarter(World world, int seed)
        {
            this.world = world;
            dice = new Random(seed * 31 + 7);
            trades = new int[count];
            tradeDays = new int[count];
            spouses = new int[count];
            ties = new int[count * count];
            Reset();
        }

        void Reset()
        {
            for (int a = 0; a < count; a++)
            {
                trades[a] = a;
                tradeDays[a] = 0;
                spouses[a] = -1;
                for (int b = 0; b < count; b++) ties[a * count + b] = Strangers + PerLikeness * LikenessOf(a, b);
            }
        }

        /// <summary>De la plus récente à la plus ancienne.</summary>
        public IReadOnlyList<QuarterNews> News => news;

        /// <summary>Nouvelles pas encore lues dans le téléphone.</summary>
        public int Unread { get; private set; }

        int Today => world.Clock.Day;
        internal static int RankOf(Neighbour neighbour)
        {
            for (int i = 0; i < Neighbour.All.Count; i++)
                if (Neighbour.All[i] == neighbour) return i;
            return -1;
        }

        static int LikenessOf(int a, int b)
        {
            int likeness = 0;
            foreach (Trait mine in Neighbour.All[a].Traits)
                foreach (Trait other in Neighbour.All[b].Traits)
                    likeness += mine == other ? 1 : mine.IsOpposite(other) ? -1 : 0;
            return likeness;
        }

        // ---------------------------------------------------------------- Ce que l'on sait d'un voisin

        public Trade TradeOf(Neighbour neighbour) => Trade.All[trades[RankOf(neighbour)]];

        /// <summary>Son mari ou sa femme, ou null.</summary>
        public Neighbour SpouseOf(Neighbour neighbour)
        {
            int spouse = spouses[RankOf(neighbour)];
            return spouse >= 0 ? Neighbour.All[spouse] : null;
        }

        /// <summary>Un voisin à qui il ne parle plus, ou null.</summary>
        public Neighbour RivalOf(Neighbour neighbour)
        {
            int rank = RankOf(neighbour);
            Feud feud = feuds.Find(each => each.A == rank || each.B == rank);
            return feud == null ? null : Neighbour.All[feud.A == rank ? feud.B : feud.A];
        }

        /// <summary>« Voisine, couturière », ou « Couturière, mariée à Koffi ».</summary>
        public string LabelOf(Neighbour neighbour)
        {
            if (neighbour.IsCitizen) return $"{neighbour.FullName}, {neighbour.Trade}";
            string trade = TradeOf(neighbour).NameFor(neighbour.IsWoman);
            if (LivesWithPlayer(neighbour)) return $"{Capital(trade)}, habite chez toi";
            Neighbour spouse = SpouseOf(neighbour);
            if (spouse == null) return $"{(neighbour.IsWoman ? "Voisine" : "Voisin")}, {trade}";
            return $"{Capital(trade)}, marié{(neighbour.IsWoman ? "e" : "")} à {spouse.Name}";
        }

        /// <summary>Il a quitté son ancienne adresse pour celle du joueur.</summary>
        internal bool LivesWithPlayer(Neighbour neighbour) => world.Household.Has(neighbour);

        static string Capital(string text) => text.Substring(0, 1).ToUpperInvariant() + text.Substring(1);

        /// <summary>
        /// Où il est à cette heure : au travail en semaine, au marché certains jours, au maquis certains soirs s'il aime ça, sinon chez lui.
        /// Ne dépend que du jour, de l'heure et de lui : le téléphone le calcule comme le serveur.
        /// </summary>
        public Spot WhereIs(Neighbour neighbour)
        {
            float hour = world.Clock.HourOfDay;
            Trade trade = TradeOf(neighbour);
            if (world.Clock.IsWorkDay && trade.IsOpenAt(hour)) return trade.Place;
            // Chez le joueur, on le voit vivre : il est là où est son personnage.
            if (LivesWithPlayer(neighbour)) return Spot.Home;
            // Chaque voisin a ses jours à lui, toujours les mêmes pour tous ceux qui regardent.
            int habit = Today * 5 + RankOf(neighbour) * 3;
            bool isWeekend = !world.Clock.IsWorkDay;
            if (habit % 3 == 0 && (isWeekend ? hour >= 9f && hour < 11.5f : hour >= 17f && hour < 18.5f)) return Spot.Market;
            if (hour < 19f || hour >= (neighbour.Is("couche_tard") ? 23f : 22f) || neighbour.Is("solitaire")) return Spot.Home;
            return habit % (LikesMaquis(neighbour) ? 2 : 6) == 0 ? Spot.Maquis : Spot.Home;
        }

        static bool LikesMaquis(Neighbour neighbour) => Topic.Find(Topic.Outing).FitFor(neighbour) > 0;

        /// <summary>Vrai s'il dort chez lui.</summary>
        public bool IsAsleep(Neighbour neighbour)
        {
            float hour = world.Clock.HourOfDay;
            int wakes = neighbour.Is("leve_tot") ? EarlyRiser : neighbour.Is("couche_tard") ? LateRiser : Riser;
            return WhereIs(neighbour) == Spot.Home && (hour < wakes || hour >= (neighbour.Is("couche_tard") ? 24f : 22f));
        }

        /// <summary>« au marché », « au travail », « chez elle », « dort ».</summary>
        public string PlaceOf(Neighbour neighbour)
        {
            if (neighbour.IsCitizen) return neighbour.Trade;
            if (LivesWithPlayer(neighbour)) return WhereIs(neighbour) == Spot.Home ? "chez toi" : "au travail";
            if (IsAsleep(neighbour)) return "dort";
            switch (WhereIs(neighbour))
            {
                case Spot.Work: return "au travail";
                case Spot.Market: return "au marché";
                case Spot.Maquis: return "au maquis";
                default: return neighbour.IsWoman ? "chez elle" : "chez lui";
            }
        }

        /// <summary>Null s'il peut bouger, sinon la raison : on ne quitte pas son poste pour une visite.</summary>
        internal string WhyBusy(Neighbour neighbour)
        {
            Trade trade = TradeOf(neighbour);
            return world.Clock.IsWorkDay && trade.IsOpenAt(world.Clock.HourOfDay) ? $"Au travail jusqu'à {(int)trade.Until} h" : null;
        }

        /// <summary>Ce qu'il raconte aujourd'hui : d'abord ce qui lui arrive.</summary>
        internal string StoryOf(Neighbour neighbour)
        {
            Neighbour rival = RivalOf(neighbour);
            if (rival != null) return $"{rival.Name} et moi, on ne se parle plus.";
            int rank = RankOf(neighbour);
            if (rank == groom || rank == bride) return $"Je me marie avec {Neighbour.All[rank == groom ? bride : groom].Name}, tu te rends compte ?";
            QuarterNews last = news.Find(each => each.Concerns(neighbour) && Today - each.Day <= FreshDays);
            if (last != null && last.Kind == NewsKind.Married) return "Depuis le mariage, la maison est pleine de rires.";
            string[] stories = trades[rank] == rank ? neighbour.News : TradeOf(neighbour).News;
            return stories[Today % stories.Length];
        }

        // ---------------------------------------------------------------- Une journée

        /// <summary>Une décision par voisin. Dès que l'une fait une nouvelle, les autres vivent une journée ordinaire.</summary>
        internal void NewDay(bool isPlaying)
        {
            if (!isPlaying && away >= MaxAway) return;
            int first = dice.Next(count);
            bool isQuiet = !TryMarry(isPlaying);
            for (int i = 0; i < count; i++)
                if (Decide((first + i) % count, isQuiet)) isQuiet = false;
        }

        /// <param name="mayTell">Faux si la journée a déjà sa nouvelle.</param>
        /// <returns>Vrai si sa décision fait une nouvelle.</returns>
        bool Decide(int who, bool mayTell)
        {
            Neighbour neighbour = Neighbour.All[who];
            Feud feud = feuds.Find(each => each.A == who || each.B == who);
            if (feud != null)
            {
                // Le joueur a son mot à dire avant eux.
                if (feud == AskedFeud) return false;
                double calm = PeaceChance + (neighbour.Is("zen") || neighbour.Is("optimiste") ? CalmBonus : 0) - (neighbour.Is("tetu") ? StubbornMalus : 0);
                if (!mayTell || dice.NextDouble() >= calm) return false;
                Reconcile(feud, false);
                return true;
            }
            int other = dice.Next(count - 1);
            if (other >= who) other++;
            if (feuds.Exists(each => each.A == other || each.B == other)) return false;
            int likeness = LikenessOf(who, other), before = ties[who * count + other];
            if (mayTell && feuds.Count < MaxFeuds && spouses[who] != other && !IsPromised(who) && !IsPromised(other) && dice.NextDouble() < QuarrelChanceOf(who, other, likeness))
            {
                Quarrel(who, other);
                return true;
            }
            int gain = likeness > 0 ? 7 : likeness == 0 ? 4 : 2;
            // Une amitié qui naît est une nouvelle : elle attend un jour où l'on peut la raconter.
            if (!mayTell && before < FriendsFrom) gain = Math.Min(gain, FriendsFrom - 1 - before);
            Tie(who, other, gain);
            if (!mayTell) return false;
            if (before < FriendsFrom && ties[who * count + other] >= FriendsFrom)
            {
                Tell(NewsKind.Friends, who, other);
                return true;
            }
            if (CanMarry(who, other) && dice.NextDouble() < EngagedChance)
            {
                Engage(who, other);
                return true;
            }
            double leaves = neighbour.Is("aventurier") || neighbour.Is("nerveux") ? RestlessTradeChance : TradeChance;
            if (Today - tradeDays[who] < TradeDays || dice.NextDouble() >= leaves) return false;
            ChangeTrade(who);
            return true;
        }

        static double QuarrelChanceOf(int a, int b, int likeness)
        {
            double chance = QuarrelChance + QuarrelPerClash * Math.Max(0, -likeness);
            if (Neighbour.All[a].Is("tetu") || Neighbour.All[a].Is("nerveux")) chance += HotHeadChance;
            if (Neighbour.All[b].Is("tetu") || Neighbour.All[b].Is("nerveux")) chance += HotHeadChance;
            return chance;
        }

        void Tie(int a, int b, int change)
        {
            int tie = Math.Max(0, Math.Min(Highest, ties[a * count + b] + change));
            ties[a * count + b] = ties[b * count + a] = tie;
        }

        bool IsPromised(int who) => who == groom || who == bride;
        internal bool IsPromised(Neighbour neighbour) => IsPromised(RankOf(neighbour));

        /// <summary>Entre adultes seulement. Deux ménages au plus : les autres restent libres.</summary>
        bool CanMarry(int a, int b)
        {
            if (!Neighbour.All[a].IsAdult || !Neighbour.All[b].IsAdult) return false;
            if (LivesWithPlayer(Neighbour.All[a]) || LivesWithPlayer(Neighbour.All[b])) return false;
            if (world.Love.IsCourting(Neighbour.All[a]) || world.Love.IsCourting(Neighbour.All[b])) return false;
            if (groom >= 0 || ties[a * count + b] < LoversFrom || Neighbour.All[a].IsWoman == Neighbour.All[b].IsWoman) return false;
            if (spouses[a] >= 0 || spouses[b] >= 0 || Today - lastWeddingDay < DaysBetweenWeddings) return false;
            int married = 0;
            foreach (int spouse in spouses)
                if (spouse >= 0) married++;
            return married < 2 * MaxCouples;
        }

        internal void Quarrel(int a, int b)
        {
            int reason = dice.Next(Reasons.Length);
            feuds.Add(new Feud { A = a, B = b, Reason = reason });
            Tie(a, b, AfterQuarrel);
            Tell(NewsKind.Quarrel, a, b, reason);
            if (!Knows(a) || !Knows(b) || Today - askDay < AskEvery) return;
            // Le joueur entend d'abord celui dont il est le plus proche.
            bool isCloserToB = BondOf(b).Friendship > BondOf(a).Friendship;
            askA = isCloserToB ? b : a;
            askB = isCloserToB ? a : b;
            askReason = reason;
            askDay = Today;
        }

        void Reconcile(Feud feud, bool isThanksToPlayer)
        {
            feuds.Remove(feud);
            Tie(feud.A, feud.B, AfterPeace);
            if (askA >= 0 && (askA == feud.A || askA == feud.B)) askA = askB = -1;
            Tell(NewsKind.Peace, feud.A, feud.B, isThanksToPlayer ? 1 : 0);
        }

        void ChangeTrade(int who)
        {
            Neighbour neighbour = Neighbour.All[who];
            int best = -1;
            double most = 0;
            for (int i = 0; i < Trade.All.Count; i++)
            {
                if (Array.IndexOf(trades, i) >= 0) continue;
                double wish = dice.NextDouble() + Trade.All[i].FitFor(neighbour);
                if (wish <= most) continue;
                most = wish;
                best = i;
            }
            trades[who] = best;
            tradeDays[who] = Today;
            Tell(NewsKind.NewTrade, who, who, best);
        }

        /// <summary>Le mariage se fête un samedi, deux jours plus tard au moins.</summary>
        internal void Engage(int a, int b)
        {
            groom = Neighbour.All[a].IsWoman ? b : a;
            bride = groom == a ? b : a;
            weddingDay = Today + MinEngagedDays;
            while ((weddingDay - 1) % GameClock.DaysPerWeek != WeddingDayOfWeek) weddingDay++;
            Tell(NewsKind.Engaged, groom, bride);
        }

        bool IsInvited => Knows(groom) || Knows(bride);

        /// <summary>Un mariage sans invitation se fait sans lui. Sinon, on l'attend.</summary>
        bool TryMarry(bool isPlaying)
        {
            if (groom < 0 || Today < weddingDay || IsInvited) return false;
            Marry();
            return true;
        }

        void Marry()
        {
            spouses[groom] = bride;
            spouses[bride] = groom;
            lastWeddingDay = Today;
            int a = groom, b = bride;
            groom = bride = -1;
            Tie(a, b, Highest);
            Tell(NewsKind.Married, a, b);
        }

        /// <summary>Ce qui arrive au joueur lui-même entre au journal ; il vient de le vivre, on ne le lui annonce pas.</summary>
        internal void TellAbout(NewsKind kind, Neighbour person) => Write(kind, RankOf(person), RankOf(person), 0);

        void Write(NewsKind kind, int a, int b, int detail)
        {
            news.Insert(0, new QuarterNews { Day = Today, Kind = kind, A = Neighbour.All[a], B = Neighbour.All[b], Detail = detail });
            if (news.Count > MaxNews) news.RemoveAt(MaxNews);
            world.Neighbours.Touch();
        }

        void Tell(NewsKind kind, int a, int b, int detail = 0)
        {
            Write(kind, a, b, detail);
            Unread = Math.Min(MaxNews, Unread + 1);
            if (!world.IsPlaying) away++;
            // On ne parle au joueur que de ceux qu'il connaît ; le téléphone garde tout.
            else if (Knows(a) || Knows(b)) world.Notify(news[0].Text);
        }

        Bond BondOf(int rank) => world.Neighbours.Find(Neighbour.All[rank].Id);
        bool Knows(int rank) => BondOf(rank).HasMet;

        // ---------------------------------------------------------------- Avec le joueur

        /// <summary>Au retour du joueur : la dernière nouvelle, et combien d'autres l'attendent.</summary>
        internal void TellAbsence()
        {
            if (away == 0) return;
            int others = away - 1;
            away = 0;
            world.Notify($"Pendant ton absence : {news[0].Text}" + (others > 0 ? $" Et {others} autre{(others > 1 ? "s" : "")} nouvelle{(others > 1 ? "s" : "")} du quartier." : ""));
        }

        /// <summary>L'événement que le quartier lui réserve maintenant, ou null.</summary>
        internal LifeEvent Pending()
        {
            float hour = world.Clock.HourOfDay;
            if (hour < AskFrom || hour >= AskUntil) return null;
            if (groom >= 0 && Today >= weddingDay && IsInvited) return LifeEvents.Find(LifeEvents.Wedding);
            if (askA < 0) return null;
            if (Today - askDay <= AskWithin) return LifeEvents.Find(LifeEvents.Dispute);
            askA = askB = -1;
            return null;
        }

        /// <summary>Met les prénoms du moment dans le texte d'un événement : {a}, {b} et {cause}, ou celui qui veut s'installer.</summary>
        public string Fill(string text)
        {
            if (world.PendingEvent != null && world.PendingEvent.Id == LifeEvents.MovingIn) return world.Household.Fill(text);
            if (world.PendingEvent != null && LifeEvents.IsLove(world.PendingEvent)) return world.Love.Fill(text);
            if (world.PendingEvent != null && Family.IsFamily(world.PendingEvent)) return world.Family.Fill(text);
            bool isWedding = world.PendingEvent != null && world.PendingEvent.Id == LifeEvents.Wedding;
            int a = isWedding ? groom : askA, b = isWedding ? bride : askB;
            if (a < 0 || b < 0) return text;
            return text.Replace("{a}", Neighbour.All[a].Name).Replace("{b}", Neighbour.All[b].Name).Replace("{cause}", Reasons[askReason]);
        }

        /// <summary>Le joueur a fêté le mariage, ou l'a félicité de loin.</summary>
        internal void Celebrate(float points)
        {
            if (groom < 0) return;
            Befriend(groom, points);
            Befriend(bride, points);
            Marry();
            if (points >= CrossedPoints) world.Feelings.Feel("noces");
        }

        void Befriend(int rank, float points)
        {
            Bond bond = BondOf(rank);
            bond.HasMet = true;
            bond.Grow(points);
        }

        /// <summary>Le joueur réunit les deux fâchés.</summary>
        internal void MakePeace(float points)
        {
            Feud feud = AskedFeud;
            if (feud == null) return;
            Befriend(feud.A, points);
            Befriend(feud.B, points);
            Reconcile(feud, true);
            world.Feelings.Feel("paix");
        }

        /// <summary>Il leur parle : son caractère et leur amitié décident.</summary>
        internal void TryPeace(float points)
        {
            Feud feud = AskedFeud;
            if (feud == null) return;
            double chance = 0.35 + (BondOf(feud.A).Friendship + BondOf(feud.B).Friendship) / 500;
            foreach (string gift in new[] { "zen", "drole", "sociable" })
                if (world.Traits.Has(gift)) chance += 0.12;
            if (dice.NextDouble() < chance)
            {
                MakePeace(points);
                return;
            }
            world.Notify("On t'a écouté, mais chacun reste sur sa position.");
            Forget();
        }

        /// <summary>Il prend le parti du premier : l'autre s'en souvient.</summary>
        internal void TakeSide(float points)
        {
            if (AskedFeud == null) return;
            Befriend(askA, points);
            Befriend(askB, -points);
            Forget();
        }

        internal void Forget()
        {
            askA = askB = -1;
            world.Neighbours.Touch();
        }

        Feud AskedFeud => askA < 0 ? null : feuds.Find(feud => feud.A == askA && feud.B == askB || feud.A == askB && feud.B == askA);

        /// <summary>Le joueur est passé au marché ou au maquis : il y croise peut-être un voisin, une fois par jour.</summary>
        internal void Cross(Spot spot, Neighbour company = null)
        {
            if (crossedDay == Today || !world.IsPlaying) return;
            int first = dice.Next(count);
            for (int i = 0; i < count; i++)
            {
                int rank = (first + i) % count;
                Neighbour neighbour = Neighbour.All[rank];
                if (neighbour == company || WhereIs(neighbour) != spot) continue;
                crossedDay = Today;
                Bond bond = BondOf(rank);
                string place = spot == Spot.Market ? "au marché" : "au maquis";
                if (world.Neighbours.IsUpset(bond)) world.Notify($"Tu croises {neighbour.Name} {place}. {neighbour.Pronoun} détourne les yeux.");
                else
                {
                    string who = bond.HasMet ? "" : $" {LabelOf(neighbour)}.";
                    Befriend(rank, CrossedPoints);
                    world.Notify($"Tu croises {neighbour.Name} {place}.{who} Amitié +{CrossedPoints:0}.");
                }
                world.Neighbours.Touch();
                return;
            }
        }

        public void MarkRead()
        {
            if (Unread == 0) return;
            Unread = 0;
            world.Neighbours.Touch();
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            SaveData.QuarterState state = data.quarter;
            state.trades = (int[])trades.Clone();
            state.tradeDays = (int[])tradeDays.Clone();
            state.spouses = (int[])spouses.Clone();
            state.ties = (int[])ties.Clone();
            foreach (Feud feud in feuds) state.feuds.Add(new SaveData.FeudState { a = feud.A, b = feud.B, reason = feud.Reason });
            foreach (QuarterNews each in news) state.news.Add(new SaveData.NewsState { day = each.Day, kind = (int)each.Kind, a = RankOf(each.A), b = RankOf(each.B), detail = each.Detail });
            state.groom = groom;
            state.bride = bride;
            state.weddingDay = weddingDay;
            state.lastWeddingDay = lastWeddingDay;
            state.away = away;
            state.unread = Unread;
            state.crossedDay = crossedDay;
            state.askA = askA;
            state.askB = askB;
            state.askReason = askReason;
            state.askDay = askDay;
        }

        internal void LoadFrom(SaveData data)
        {
            SaveData.QuarterState state = data.quarter;
            // Une partie d'avant cette étape : le quartier commence sa vie aujourd'hui.
            if (state == null || state.trades.Length != count) return;
            for (int i = 0; i < count; i++)
            {
                trades[i] = state.trades[i];
                spouses[i] = state.spouses[i];
                if (state.tradeDays.Length == count) tradeDays[i] = state.tradeDays[i];
            }
            // Le téléphone ne reçoit pas les amitiés entre voisins.
            if (state.ties.Length == count * count)
                for (int i = 0; i < state.ties.Length; i++) ties[i] = state.ties[i];
            feuds.Clear();
            foreach (SaveData.FeudState feud in state.feuds) feuds.Add(new Feud { A = feud.a, B = feud.b, Reason = feud.reason });
            news.Clear();
            foreach (SaveData.NewsState each in state.news)
                news.Add(new QuarterNews { Day = each.day, Kind = (NewsKind)each.kind, A = Neighbour.All[each.a], B = Neighbour.All[each.b], Detail = each.detail });
            groom = state.groom;
            bride = state.bride;
            weddingDay = state.weddingDay;
            lastWeddingDay = state.lastWeddingDay;
            away = state.away;
            Unread = state.unread;
            crossedDay = state.crossedDay;
            askA = state.askA;
            askB = state.askB;
            askReason = state.askReason;
            askDay = state.askDay;
        }
    }
}
