using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    /// <summary>L'histoire d'un joueur avec un de ses voisins : l'amitié, ce qu'il sait de lui, et ce dont le voisin se souvient.</summary>
    public sealed class Bond
    {
        public const float Max = 100f;
        const int MaxMemories = 4;
        static readonly float[] Steps = { 10f, 30f, FriendFrom, 85f };
        internal const float FriendFrom = 60f;
        static readonly string[] Labels = { "Inconnu", "Connaissance", "Copain", "Ami", "Ami proche" };
        static readonly string[] Feminine = { "Inconnue", "Connaissance", "Copine", "Amie", "Amie proche" };

        readonly List<Memory> memories = new List<Memory>();

        /// <summary>Jour des derniers sujets abordés, et lesquels, un bit par rang dans Topic.All.</summary>
        int saidDay = -1, said;

        internal Bond(Neighbour neighbour) => Neighbour = neighbour;

        public Neighbour Neighbour { get; }
        public float Friendship { get; private set; }

        /// <summary>Traits découverts, de zéro à trois.</summary>
        public int Known { get; private set; }

        /// <summary>Il est déjà passé à la maison : son numéro est dans le téléphone.</summary>
        public bool HasMet { get; internal set; }

        /// <summary>Jour où il ne sera plus fâché ; puis celui de la dernière invitation.</summary>
        internal int CalmDay { get; private set; }
        internal int InvitedDay { get; set; } = -1;

        /// <summary>Du plus récent au plus ancien.</summary>
        public IReadOnlyList<Memory> Memories => memories;

        public BondLevel Level
        {
            get
            {
                int level = 0;
                while (level < Steps.Length && Friendship >= Steps[level]) level++;
                return (BondLevel)level;
            }
        }

        public string LevelLabel => (Neighbour.IsWoman ? Feminine : Labels)[(int)Level];

        /// <summary>Jour de la dernière vraie discussion, ou -1.</summary>
        internal int LastDay => saidDay;

        public bool IsUpsetOn(int day) => day < CalmDay;
        public bool HasSaid(Topic topic, int day) => saidDay == day && (said & 1 << Topic.IndexOf(topic)) != 0;

        /// <summary>Ce que les souvenirs changent à la prochaine discussion : un mauvais pèse plus qu'un bon.</summary>
        internal double Warmth
        {
            get
            {
                double warmth = 0;
                foreach (Memory memory in memories) warmth += memory.IsGood ? 0.03 : -0.08;
                return warmth;
            }
        }

        internal void Grow(float points) => Friendship = Math.Max(0f, Math.Min(Max, Friendship + points));

        internal void Note(Topic topic, int day)
        {
            if (saidDay != day) said = 0;
            saidDay = day;
            said |= 1 << Topic.IndexOf(topic);
        }

        internal void Learn() => Known = Math.Min(Known + 1, Trait.PerPerson);

        internal void Remember(Topic topic, bool isGood)
        {
            memories.RemoveAll(memory => memory.Topic == topic);
            memories.Insert(0, new Memory { Topic = topic, IsGood = isGood });
            if (memories.Count > MaxMemories) memories.RemoveAt(MaxMemories);
        }

        internal void Upset(int untilDay) => CalmDay = untilDay;

        /// <summary>Le reproche s'oublie avec la dispute.</summary>
        internal void Forgive()
        {
            CalmDay = 0;
            memories.RemoveAll(memory => memory.Topic.IsHarsh);
        }

        internal SaveData.BondState Save()
        {
            var state = new SaveData.BondState
            {
                id = Neighbour.Id, friendship = Friendship, known = Known, hasMet = HasMet, calmDay = CalmDay, invitedDay = InvitedDay, saidDay = saidDay, said = said
            };
            foreach (Memory memory in memories) state.memories.Add(Topic.IndexOf(memory.Topic) * 2 + (memory.IsGood ? 1 : 0));
            return state;
        }

        internal void Load(SaveData.BondState state)
        {
            Friendship = state.friendship;
            Known = state.known;
            HasMet = state.hasMet;
            CalmDay = state.calmDay;
            InvitedDay = state.invitedDay;
            saidDay = state.saidDay;
            said = state.said;
            memories.Clear();
            foreach (int memory in state.memories) memories.Add(new Memory { Topic = Topic.All[memory / 2], IsGood = memory % 2 == 1 });
        }
    }

    /// <summary>
    /// Les huit voisins du joueur, gardés dans sa partie : ce qu'il peut leur dire, comment ils le prennent, et quand ils viennent.
    /// Le résultat dépend des deux caractères, de l'humeur du joueur et des souvenirs du voisin.
    /// </summary>
    public sealed class Neighbours
    {
        const double UsualChance = 0.7, PerFit = 0.22, PerLikeness = 0.08, TalentBonus = 0.15, HappyBonus = 0.1, SadMalus = 0.15;
        const double MinChance = 0.08, MaxChance = 0.96;
        const float PerLikenessGain = 0.2f, FlatPoints = 1f, BadShare = 0.6f, FightPoints = -12f;
        const int UpsetDays = 3;
        const float SharedMeal = 35f, SharedMealSocial = 10f;
        const float PhoneFrom = 7f, PhoneUntil = 22f, InviteFrom = 9f, InviteUntil = 21f, OutingFrom = 11f, OutingUntil = 22f;

        /// <summary>Ce qu'un quartier d'avant les huit voisins devient pour chacun d'eux.</summary>
        const float MaxInherited = 40f;

        readonly World world;
        readonly List<Bond> bonds = new List<Bond>();

        /// <summary>Les habitants rencontrés dans la rue (voir Online.Citizens), du plus ancien au plus récent.</summary>
        readonly List<Bond> met = new List<Bond>();
        const int MostMet = 60;
        const float CitizenGain = 1.6f, FriendsFrom = 30f;

        internal Neighbours(World world)
        {
            this.world = world;
            foreach (Neighbour neighbour in Neighbour.All) bonds.Add(new Bond(neighbour));
        }

        /// <summary>Les huit voisins.</summary>
        public IReadOnlyList<Bond> All => bonds;
        public IReadOnlyList<Bond> Met => met;

        /// <summary>L'histoire avec un habitant de la rue, commencée s'il le faut. Au-delà de soixante, le moins proche s'oublie. Null s'il n'existe pas.</summary>
        internal Bond Encounter(string id)
        {
            Bond known = Find(id);
            if (known != null || !Citizens.Is(id)) return known;
            Neighbour person = Citizens.Person(id);
            if (person == null) return null;
            if (met.Count >= MostMet)
            {
                Bond least = met[0];
                foreach (Bond bond in met)
                    if (bond.Friendship < least.Friendship) least = bond;
                met.Remove(least);
            }
            met.Add(known = new Bond(person));
            return known;
        }

        /// <summary>Ce que le téléphone montre d'un habitant : l'histoire en cours, ou une feuille blanche.</summary>
        public Bond Meeting(Neighbour person) => Find(person.Id) ?? new Bond(person);

        /// <summary>Augmente quand une relation change.</summary>
        public int Version { get; private set; }

        /// <summary>Le voisin présent à la maison, ou null.</summary>
        public Bond Present => world.Guest != null ? Of(world.Guest) : null;

        /// <summary>Celui dont le joueur est le plus proche.</summary>
        public Bond Closest
        {
            get
            {
                Bond closest = bonds[0];
                foreach (Bond bond in bonds)
                    if (bond.Friendship > closest.Friendship) closest = bond;
                return closest;
            }
        }

        public int FriendCount
        {
            get
            {
                int count = 0;
                foreach (Bond bond in bonds)
                    if (bond.Level >= BondLevel.Friend) count++;
                return count;
            }
        }

        /// <summary>Voisins dont on a fait la connaissance.</summary>
        public int MetCount => bonds.FindAll(bond => bond.HasMet).Count;

        /// <summary>Le quartier a changé : le téléphone doit le savoir.</summary>
        internal void Touch() => Version++;

        internal bool HasSeen(Bond bond) => bond.LastDay == Today;

        /// <summary>Un ami que l'on n'a pas vu depuis longtemps.</summary>
        internal bool IsMissed(Bond bond) => bond.Level >= BondLevel.Friend && bond.HasMet && !IsUpset(bond) && !LivesHere(bond) && Today - bond.LastDay >= Wish.MissedDays;

        /// <summary>Le premier ami perdu de vue lui revient en tête.</summary>
        internal void NewDay()
        {
            Bond missed = bonds.Find(IsMissed);
            if (missed != null) world.Inspire(Wish.Miss(missed.Neighbour));
        }

        public Bond Find(string id) => bonds.Find(bond => bond.Neighbour.Id == id) ?? met.Find(bond => bond.Neighbour.Id == id);
        internal Bond Of(SimAgent guest) => bonds.Find(bond => bond.Neighbour.Name == guest.Name);

        int Today => world.Clock.Day;
        bool LivesHere(Bond bond) => world.Household.Has(bond.Neighbour);
        public bool IsUpset(Bond bond) => bond.IsUpsetOn(Today);

        /// <summary>Traits en commun, moins les contraires.</summary>
        public int LikenessOf(Neighbour neighbour)
        {
            int likeness = 0;
            foreach (Trait mine in world.Traits.Chosen)
                foreach (Trait other in neighbour.Traits)
                    likeness += mine == other ? 1 : mine.IsOpposite(other) ? -1 : 0;
            return likeness;
        }

        // ---------------------------------------------------------------- Parler

        /// <summary>Les sujets possibles à la maison. Un voisin fâché n'attend que des excuses.</summary>
        public List<Topic> TopicsFor(Bond bond)
        {
            var topics = new List<Topic>();
            foreach (Topic topic in Topic.All)
                if (!topic.IsOuting && !topic.IsMeeting && (topic.Id == Topic.Sorry) == IsUpset(bond)) topics.Add(topic);
            return topics;
        }

        /// <summary>Dans la rue : rien qui demande une cuisine, ni une plainte pour le bruit.</summary>
        public List<Topic> TopicsOutside(Bond bond)
        {
            List<Topic> topics = TopicsFor(bond).FindAll(topic => topic.Meals == 0 && (!topic.IsHarsh || topic.IsInsult));
            if (!bond.Neighbour.IsCitizen || IsUpset(bond)) return topics;
            if (bond.Level == BondLevel.Stranger) topics.Insert(0, Topic.Find(Topic.Hello));
            else if (bond.Friendship >= FriendsFrom && bond.Level < BondLevel.Friend) topics.Insert(0, Topic.Find(Topic.Friends));
            return topics;
        }

        /// <summary>Croisé dans la rue (voir Strolls) : le voisin réagit tout de suite.</summary>
        public bool SayOutside(Bond bond, Topic topic)
        {
            if (bond == null || topic == null || !TopicsOutside(bond).Contains(topic) || Refuse(WhyCannotSay(bond, topic))) return false;
            bond.HasMet = true;
            Settle(bond, topic);
            return true;
        }

        /// <summary>Null si on peut aborder ce sujet, sinon la raison, assez courte pour un bouton.</summary>
        public string WhyCannotSay(Bond bond, Topic topic)
        {
            if (IsUpset(bond) != (topic.Id == Topic.Sorry)) return IsUpset(bond) ? "Excuse-toi d'abord" : "Rien à pardonner";
            if (bond.HasSaid(topic, Today)) return "Déjà fait aujourd'hui";
            if (world.Funds < topic.Cost) return "Pas assez d'argent";
            if (topic.Meals == 0) return null;
            if (!world.HasWorking("stove")) return "Il faut une cuisinière";
            if (world.GasPercent < 1) return "Plus de gaz";
            return world.Provisions < topic.Meals ? $"Il faut {topic.Meals} repas" : null;
        }

        /// <summary>Aborde un sujet avec le voisin présent : le personnage le rejoint d'abord s'il le faut.</summary>
        /// <param name="housemate">Un voisin qui habite ici ; null pour celui qui est de passage.</param>
        public bool Say(Topic topic, Neighbour housemate = null)
        {
            SimAgent other = housemate != null ? world.FindBody(housemate) : world.Guest;
            Bond bond = other != null ? Of(other) : null;
            if (bond == null || topic == null || topic.IsOuting) return false;
            string problem = WhyCannotSay(bond, topic);
            if (problem == null && (!other.IsHome || other.IsAsleep)) problem = $"{other.Name} n'est pas disponible";
            if (problem == null) return world.Player.Tell(other, topic);
            world.Notify($"{topic.Label} : {problem.Substring(0, 1).ToLowerInvariant()}{problem.Substring(1)}.");
            return false;
        }

        /// <summary>Les deux sont face à face, au téléphone ou au maquis : le voisin réagit.</summary>
        internal void Settle(Bond bond, Topic topic)
        {
            if (WhyCannotSay(bond, topic) != null) return;
            Pay(topic);
            bond.Note(topic, Today);
            int fit = topic.FitFor(bond.Neighbour), likeness = LikenessOf(bond.Neighbour);
            if (world.Random.NextDouble() < ChanceOf(bond, topic, fit, likeness))
            {
                float points = topic.Points * (topic.IsHarsh ? 1f : 1f + PerLikenessGain * Math.Max(-2, Math.Min(2, likeness)));
                if (points > 0f) points *= world.Dreams.Friendship;
                bool isCitizen = bond.Neighbour.IsCitizen;
                if (isCitizen && points > 0f) points *= CitizenGain;
                if (topic.Id == Topic.Friends) points = Math.Max(points, Bond.FriendFrom - bond.Friendship);
                bond.Grow(points);
                if (topic.Id == Topic.Sorry)
                {
                    if (!isCitizen) world.Report(Wish.PardonOf(bond.Neighbour));
                    bond.Forgive();
                    if (!isCitizen) world.Love.OnForgiven(bond.Neighbour);
                }
                if (!topic.IsMeeting) bond.Remember(topic, true);
                world.Feelings.Feel(topic.Joy);
                if (topic.Deed.Length > 0) world.Report(topic.Deed);
                if (topic.Id == Topic.News) TellNews(bond);
                else world.Notify($"{Answer(bond, topic, 1)} {Signed(points)}");
            }
            else if (fit < 0 || topic.IsHarsh)
            {
                float points = topic.IsHarsh ? FightPoints : -topic.Points * BadShare;
                bond.Grow(points);
                if (!topic.IsMeeting) bond.Remember(topic, false);
                if (topic.IsHarsh) bond.Upset(Today + UpsetDays);
                world.Feelings.Fail(topic.IsHarsh ? "dispute" : "gene");
                world.Notify($"{Answer(bond, topic, -1)} {Signed(points)}");
                if (topic.IsHarsh && !bond.Neighbour.IsCitizen) world.Inspire(Wish.ReconcileWith(bond.Neighbour));
            }
            else
            {
                bond.Grow(FlatPoints);
                world.Notify($"{Answer(bond, topic, 0)} {Signed(FlatPoints)}");
            }
            Version++;
        }

        /// <summary>Il répond avec ses mots. La phrase dépend de la personne, du jour et de ce qu'ils se sont déjà dit.</summary>
        string Answer(Bond bond, Topic topic, int mood)
        {
            int turn = Today + bond.Neighbour.Id.Length * 3 + bond.Neighbour.Name[0] + (int)Math.Abs(bond.Friendship);
            string said = Replies.Of(topic, mood, turn), name = bond.Neighbour.Name;
            if (said.Length == 0) return $"{name} {(mood > 0 ? topic.Good : mood < 0 ? topic.Bad : topic.Flat)}";
            string end = topic.Id == Topic.Friends && mood > 0 ? " Vous êtes amis : sa porte t'est ouverte." : "";
            return $"{name} : « {said} »{end}";
        }

        static string Signed(float points) => $"Amitié {(points < 0f ? "-" : "+")}{Math.Round(Math.Abs(points)):0}.";

        void Pay(Topic topic)
        {
            if (topic.Cost > 0) world.TryPay(topic.Cost, "Cadeau pour un voisin");
            if (topic.Meals == 0) return;
            world.TakeIngredients(topic.Meals);
            world.Player.Needs[NeedType.Hunger] += SharedMeal;
            world.Player.Needs[NeedType.Social] += SharedMealSocial;
        }

        double ChanceOf(Bond bond, Topic topic, int fit, int likeness)
        {
            if (topic.IsInsult) return 0.0;
            double chance = UsualChance + PerFit * fit + PerLikeness * likeness + bond.Warmth;
            if (topic.Talent != null && world.Traits.Has(topic.Talent)) chance += TalentBonus;
            if (world.Feelings.Spirit == Spirit.High) chance += HappyBonus;
            if (world.Feelings.Spirit == Spirit.Low) chance -= SadMalus;
            return Math.Max(MinChance, Math.Min(MaxChance, chance));
        }

        /// <summary>Il se confie : le joueur découvre un trait de plus, ou entend les nouvelles du jour.</summary>
        void TellNews(Bond bond)
        {
            Neighbour neighbour = bond.Neighbour;
            string news = $"{neighbour.Name} : « {(neighbour.IsCitizen ? neighbour.News[Today % neighbour.News.Length] : world.Quarter.StoryOf(neighbour))} »";
            if (bond.Known < Trait.PerPerson)
            {
                Trait learned = neighbour.Traits[bond.Known];
                bond.Learn();
                news += $" Tu découvres un trait : {learned.NameFor(neighbour.IsWoman)}.";
            }
            world.Notify(news);
        }

        /// <summary>Le personnage discute de lui-même : il place un sujet qui lui ressemble.</summary>
        internal void SayByNature(Bond bond)
        {
            if (!world.IsFree || !world.IsPlaying) return;
            foreach (Topic topic in Topic.All)
            {
                bool isEasy = topic.Cost == 0 && topic.Meals == 0 && !topic.IsHarsh && !topic.IsOuting && !topic.IsMeeting;
                if (!isEasy || topic.Talent == null || !world.Traits.Has(topic.Talent) || WhyCannotSay(bond, topic) != null) continue;
                Settle(bond, topic);
                return;
            }
        }

        /// <summary>Le temps passé ensemble rapproche, sauf quand il est fâché.</summary>
        internal void Chat(Bond bond, float points)
        {
            if (IsUpset(bond)) return;
            int before = (int)bond.Friendship;
            bond.Grow(points);
            if ((int)bond.Friendship != before) Version++;
        }

        // ---------------------------------------------------------------- Au téléphone

        internal string WhyCannotReach(Bond bond)
        {
            if (!world.Phone.HasSim) return "Il te faut un téléphone et une puce";
            if (!bond.HasMet) return "Tu n'as pas encore son numéro";
            float hour = world.Clock.HourOfDay;
            return hour < PhoneFrom || hour >= PhoneUntil ? "Pas à cette heure-ci" : null;
        }

        /// <summary>Ce que l'on dit au téléphone : des excuses s'il est fâché, sinon on prend de ses nouvelles.</summary>
        public Topic CallTopic(Bond bond) => Topic.Find(IsUpset(bond) ? Topic.Sorry : Topic.News);

        public string WhyCannotCall(Bond bond) => WhyCannotReach(bond) ?? WhyCannotSay(bond, CallTopic(bond));

        public bool Call(Bond bond)
        {
            string problem = WhyCannotCall(bond);
            if (problem == null && !world.Phone.CallGoesThrough()) problem = "Le réseau est trop faible, réessaie";
            if (problem == null && !world.Phone.Use(Usage.Call)) problem = "Forfait et crédit épuisés";
            if (Refuse(problem)) return false;
            Settle(bond, CallTopic(bond));
            return true;
        }

        public string WhyCannotInvite(Bond bond)
        {
            string problem = WhyCannotReach(bond);
            if (problem != null) return problem;
            if (LivesHere(bond)) return "Vous habitez ensemble";
            if (bond.Neighbour.IsCitizen) return "Passe plutôt chez " + (bond.Neighbour.IsWoman ? "elle" : "lui");
            if (IsUpset(bond)) return "Excuse-toi d'abord";
            if (bond.Level < BondLevel.Acquaintance) return "Vous vous connaissez à peine";
            if (!world.HasHome || !world.Player.IsHome) return "Rentre d'abord chez toi";
            if (world.Guest != null) return "Il y a déjà un voisin";
            float hour = world.Clock.HourOfDay;
            if (hour < InviteFrom || hour >= InviteUntil) return "Pas à cette heure-ci";
            return bond.InvitedDay == Today ? "Déjà fait aujourd'hui" : world.Quarter.WhyBusy(bond.Neighbour);
        }

        public bool Invite(Bond bond)
        {
            if (Refuse(WhyCannotInvite(bond)) || !world.Receive(bond, true)) return false;
            bond.InvitedDay = Today;
            Version++;
            return true;
        }

        static Activity Maquis => Activity.Find(Topic.Outing);

        public string WhyCannotMeet(Bond bond)
        {
            string problem = WhyCannotReach(bond);
            if (problem != null) return problem;
            if (LivesHere(bond)) return "Vous habitez ensemble";
            if (bond.Neighbour.IsCitizen) return "Passe plutôt chez " + (bond.Neighbour.IsWoman ? "elle" : "lui");
            if (IsUpset(bond)) return "Excuse-toi d'abord";
            if (bond.Level < BondLevel.Buddy) return "Pas encore assez proches";
            if (bond.HasSaid(Topic.Find(Topic.Outing), Today)) return "Déjà fait aujourd'hui";
            float hour = world.Clock.HourOfDay;
            return hour < OutingFrom || hour >= OutingUntil ? "Pas à cette heure-ci" : world.Quarter.WhyBusy(bond.Neighbour) ?? world.WhyCannotDo(Maquis);
        }

        /// <summary>Le retrouve au maquis : la soirée compte pour l'amitié au retour.</summary>
        public bool Meet(Bond bond)
        {
            if (Refuse(WhyCannotMeet(bond))) return false;
            world.Love.ForgetDate();
            return world.Player.Command(SimOrder.Do(Maquis, false, bond.Neighbour));
        }

        internal void OnOuting(Neighbour company) => Settle(Find(company.Id), Topic.Find(Topic.Outing));

        bool Refuse(string problem)
        {
            if (problem != null) world.Notify(problem + ".");
            return problem != null;
        }

        // ---------------------------------------------------------------- Visites

        /// <summary>Qui passe ce soir : plutôt un proche, jamais quelqu'un de fâché. Null si personne.</summary>
        internal Bond Visitor()
        {
            double total = 0;
            foreach (Bond bond in bonds) total += WeightOf(bond);
            double draw = world.Random.NextDouble() * total;
            foreach (Bond bond in bonds)
                if ((draw -= WeightOf(bond)) < 0) return bond;
            return null;
        }

        double WeightOf(Bond bond) => IsUpset(bond) || LivesHere(bond) || world.Quarter.WhyBusy(bond.Neighbour) != null || bond.Neighbour.Name == Protocol.FirstName(world.Player.Name) ? 0 : 1 + bond.Friendship / 25;

        /// <summary>Il arrive : on fait connaissance, ou il repense à la dernière fois.</summary>
        internal void Greet(Bond bond, bool isInvited)
        {
            Neighbour neighbour = bond.Neighbour;
            string arrival = isInvited ? $"{neighbour.Name} arrive chez toi." : $"{neighbour.Name} passe te saluer.";
            if (bond.Memories.Count > 0) arrival += $" {neighbour.Pronoun} se souvient : {bond.Memories[0].Text}.";
            else if (!bond.HasMet) arrival += $" {world.Quarter.LabelOf(neighbour)}.";
            if (!bond.HasMet) Version++;
            bond.HasMet = true;
            world.Notify(arrival);
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            foreach (Bond bond in bonds) data.bonds.Add(bond.Save());
            foreach (Bond bond in met) data.bonds.Add(bond.Save());
        }

        internal void LoadFrom(SaveData data)
        {
            foreach (SaveData.BondState state in data.bonds) Encounter(state.id)?.Load(state);
            // Une partie d'avant les huit voisins n'avait qu'une jauge pour tout le quartier.
            if (data.bonds.Count == 0)
                foreach (Bond bond in bonds) bond.Grow(Math.Min(data.friendship, MaxInherited));
            Version++;
        }
    }
}
