using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Un parent ou un voisin qui habite chez le joueur.</summary>
    public sealed class Housemate
    {
        public Neighbour Person { get; internal set; }
        public Needs Needs { get; } = new Needs();
        public int SinceDay { get; internal set; }

        /// <summary>Jour du départ, ou -1. Vrai si c'est lui qui a décidé de partir : le joueur ne peut alors plus le retenir.</summary>
        public int LeavesDay { get; internal set; } = -1;
        public bool IsOwnChoice { get; internal set; }
        public bool IsLeaving => LeavesDay >= 0;

        /// <summary>De 0 à 100 : ce qu'il pense de la vie ici. Trop bas, il s'en va.</summary>
        public float Spirit { get; internal set; } = Household.FirstSpirit;

        /// <summary>Fins de mois de suite où il n'a pas donné sa part.</summary>
        public int Missed { get; internal set; }

        /// <summary>Dernier jour où le joueur lui a demandé de faire la vaisselle.</summary>
        internal int ChoreDay = -1;

        public string SpiritLabel => IsLeaving ? "Fait ses valises" : Spirit >= 65f ? "Se sent bien ici" : Spirit >= 40f ? "Ça va" : Person.IsWoman ? "Agacée" : "Agacé";
    }

    /// <summary>
    /// Ceux qui vivent avec le joueur : trois au plus, et toujours un lit pour chacun. Ils paient leur part des charges et leurs repas,
    /// mais laissent parfois leur vaisselle. Quand le joueur est absent, leur vie à la maison s'arrête : ils ne coûtent et n'abîment rien.
    /// </summary>
    public sealed class Household
    {
        public const int MaxHousemates = 3, NoticeDays = 2, MaxDishes = 12, DirtyFrom = 4, BillPerHousemate = 2000, MaxMissed = 2;
        internal const float FirstSpirit = 70f;
        const float LeavesBelow = 15f, NeedsFloor = 10f, Tired = 25f;
        const int PayShare = 4, Rounding = 500, AskEvery = 5, AskWithin = 2;
        const double AskChance = 0.3, FamilyYes = 0.85, FriendYes = 0.6, SolitaryMalus = 0.25, LateChance = 0.04, CarelessLateChance = 0.12;
        const float AskFrom = 9f, AskUntil = 20f;
        const float Upset = -8f;

        /// <summary>Le rang d'un parent dans les paquets et les sauvegardes commence ici, pour laisser la place à d'autres voisins.</summary>
        const int FamilyFrom = 100;

        readonly World world;
        readonly Random dice;
        readonly List<Housemate> mates = new List<Housemate>();

        /// <summary>Celui qui demande à venir, et le jour de sa demande.</summary>
        Neighbour asker;
        int askDay = -AskEvery;

        /// <summary>Le dernier à avoir dit non, et quand.</summary>
        Neighbour refused;
        int refusedDay = -1;

        internal Household(World world, int seed)
        {
            this.world = world;
            // Des dés à part, comme pour le quartier.
            dice = new Random(seed * 17 + 3);
        }

        public IReadOnlyList<Housemate> All => mates;

        /// <summary>Assiettes sales que les autres ont laissées.</summary>
        public int Dishes { get; internal set; }
        public bool IsMessy => Dishes >= DirtyFrom;

        /// <summary>L'autre joueur qui habite ici, ou vide (voir Colocation, sur le serveur).</summary>
        public string FlatmateId { get; private set; } = "";
        public string FlatmateName { get; private set; } = "";
        public bool HasFlatmate => FlatmateId.Length > 0;

        int Today => world.Clock.Day;

        public Housemate Find(Neighbour person) => person == null ? null : mates.Find(mate => mate.Person == person);
        public bool Has(Neighbour person) => Find(person) != null;

        /// <summary>Un voisin ou un parent, par son identifiant ; null s'il est inconnu.</summary>
        public static Neighbour Person(string id)
        {
            foreach (Neighbour parent in Neighbour.Family)
                if (parent.Id == id) return parent;
            return Neighbour.Find(id);
        }

        public static int CodeOf(Neighbour person)
        {
            for (int i = 0; i < Neighbour.Family.Count; i++)
                if (Neighbour.Family[i] == person) return FamilyFrom + i;
            for (int i = 0; i < Neighbour.All.Count; i++)
                if (Neighbour.All[i] == person) return i;
            return -1;
        }

        public static Neighbour At(int code)
        {
            IReadOnlyList<Neighbour> list = code >= FamilyFrom ? Neighbour.Family : Neighbour.All;
            int rank = code >= FamilyFrom ? code - FamilyFrom : code;
            return rank >= 0 && rank < list.Count ? list[rank] : null;
        }

        // ---------------------------------------------------------------- La place

        /// <summary>Lits de la maison, pas les canapés.</summary>
        public int Beds
        {
            get
            {
                int beds = 0;
                foreach (Furniture item in world.Furniture)
                    if (item.Definition.Pose == UsePose.Lie && item.Definition.Need == NeedType.Energy) beds++;
                return beds;
            }
        }

        int People => 1 + mates.Count + (HasFlatmate ? 1 : 0);

        /// <summary>Lits libres une fois que chacun a le sien, le joueur compris.</summary>
        public int FreeBeds => Beds - People - world.Family.BedsNeeded;

        /// <summary>Null si quelqu'un peut encore s'installer, sinon la raison, assez courte pour un bouton.</summary>
        public string WhyNoRoom() => WhyIsNoHome() ?? (world.IsStaying ? "Pas dans une résidence" : FreeBeds <= 0 ? "Il faut un lit libre" : null);

        /// <summary>Null si le joueur a un logement à lui, loué ou acheté.</summary>
        public string WhyIsNoHome() => !world.HasHome ? "Trouve d'abord un logement" : world.IsWithFamily ? "Tu es toi-même hébergé" : null;

        /// <summary>Null si cette personne peut venir habiter ici, sinon la raison.</summary>
        public string WhyCannotHost(Neighbour person)
        {
            if (Has(person)) return "Vous habitez déjà ensemble";
            string problem = mates.Count >= MaxHousemates ? "Déjà trois personnes chez toi" : WhyNoRoom();
            if (problem != null) return problem;
            Bond bond = world.Neighbours.Find(person.Id);
            if (bond == null) return null;
            if (world.Neighbours.IsUpset(bond)) return "Excuse-toi d'abord";
            if (!bond.HasMet || bond.Level < BondLevel.Friend) return "Pas encore assez amis";
            Neighbour spouse = world.Quarter.SpouseOf(person);
            if (spouse != null) return $"Habite avec {spouse.Name}";
            return world.Quarter.IsPromised(person) ? "Se marie bientôt" : null;
        }

        /// <summary>Null si le joueur peut le lui proposer maintenant.</summary>
        public string WhyCannotInvite(Neighbour person) =>
            WhyCannotHost(person) ?? (refused == person && refusedDay == Today ? "A déjà dit non aujourd'hui" : null);

        /// <summary>Le joueur le lui propose ; il accepte ou non.</summary>
        public bool Invite(Neighbour person)
        {
            string problem = WhyCannotInvite(person);
            if (problem != null)
            {
                world.Notify($"{person.Name} : {char.ToLowerInvariant(problem[0])}{problem.Substring(1)}.");
                return false;
            }
            Bond bond = world.Neighbours.Find(person.Id);
            double chance = bond == null ? FamilyYes : FriendYes + (bond.Friendship - 60f) / 100f;
            if (person.Is("solitaire")) chance -= SolitaryMalus;
            if (dice.NextDouble() >= chance)
            {
                refused = person;
                refusedDay = Today;
                world.Notify($"{person.Name} te remercie, mais préfère rester où {(person.IsWoman ? "elle" : "il")} est pour l'instant.");
                return false;
            }
            MoveIn(person);
            return true;
        }

        internal void MoveIn(Neighbour person)
        {
            if (WhyCannotHost(person) != null) return;
            world.SeeGuestOff(person);
            mates.Add(new Housemate { Person = person, SinceDay = Today });
            if (asker == person) asker = null;
            Changed();
            world.Notify($"{person.Name} s'installe chez toi, et participera aux charges : {Francs.Of(ShareOf(Find(person)))} par mois.");
        }

        // ---------------------------------------------------------------- Le départ

        /// <summary>Le joueur lui demande de partir : il a deux jours de jeu pour s'organiser.</summary>
        public bool AskToLeave(Neighbour person)
        {
            Housemate mate = Find(person);
            if (mate == null || mate.IsLeaving) return false;
            mate.LeavesDay = Today + NoticeDays;
            world.Neighbours.Find(person.Id)?.Grow(Upset);
            Changed();
            world.Notify($"{person.Name} comprend, et partira dans {NoticeDays} jours.");
            return true;
        }

        /// <summary>Le joueur a changé d'avis.</summary>
        public bool Keep(Neighbour person)
        {
            Housemate mate = Find(person);
            if (mate == null || !mate.IsLeaving) return false;
            if (mate.IsOwnChoice)
            {
                world.Notify($"{person.Name} a pris sa décision.");
                return false;
            }
            mate.LeavesDay = -1;
            world.Neighbours.Find(person.Id)?.Grow(-Upset / 2f);
            Changed();
            world.Notify($"{person.Name} défait ses valises. Merci !");
            return true;
        }

        /// <summary>Une rupture : celui qui habitait ici cherche un autre toit.</summary>
        internal void LeaveAfter(Neighbour person, string reason)
        {
            Housemate mate = Find(person);
            if (mate != null) GiveNotice(mate, reason);
        }

        void GiveNotice(Housemate mate, string reason)
        {
            if (mate.IsLeaving && mate.IsOwnChoice) return;
            if (!mate.IsLeaving) mate.LeavesDay = Today + NoticeDays;
            mate.IsOwnChoice = true;
            Changed();
            world.Notify($"{mate.Person.Name} va partir dans {Math.Max(0, mate.LeavesDay - Today)} jours : {reason}.");
        }

        void Remove(Housemate mate)
        {
            mates.Remove(mate);
            world.RemoveBody(mate.Person);
            Changed();
        }

        /// <summary>Plus de maison, ou une chambre chez un parent : chacun rentre chez soi.</summary>
        void Disband()
        {
            for (int i = mates.Count - 1; i >= 0; i--) Remove(mates[i]);
            asker = null;
            Dishes = 0;
            world.Notify("Ceux qui vivaient avec toi sont rentrés chez eux.");
        }

        void Changed() => world.Neighbours.Touch();

        // ---------------------------------------------------------------- Le temps qui passe

        /// <summary>Suit la maison : les corps ne sont là que quand le joueur est connecté, et chez lui plutôt qu'en résidence.</summary>
        internal void Tick()
        {
            if (mates.Count == 0) return;
            if (!world.HasHome || world.IsWithFamily && !world.IsStaying)
            {
                Disband();
                return;
            }
            if (world.IsPlaying)
                for (int i = mates.Count - 1; i >= 0; i--)
                {
                    Housemate mate = mates[i];
                    if (!mate.IsLeaving || Today < mate.LeavesDay) continue;
                    Remove(mate);
                    world.Notify($"{mate.Person.Name} est parti{(mate.Person.IsWoman ? "e" : "")}, avec ses affaires. Son lit est libre.");
                }
            foreach (Housemate mate in mates)
            {
                bool isHere = world.FindBody(mate.Person) != null, shouldBe = world.IsPlaying && !world.IsStaying;
                if (shouldBe && !isHere) world.AddBody(mate);
                else if (!shouldBe && isHere) world.RemoveBody(mate.Person);
            }
        }

        /// <summary>Personne ne meurt de faim chez le joueur : sans repas à la maison, on mange dehors.</summary>
        internal static void KeepAlive(Needs needs)
        {
            for (int i = 0; i < Needs.Count; i++) needs[(NeedType)i] = Math.Max(needs[(NeedType)i], NeedsFloor);
        }

        internal void NewDay(bool isPlaying)
        {
            if (!isPlaying) return;
            for (int i = mates.Count - 1; i >= 0; i--) Judge(mates[i]);
            // Un lit vendu, ou un logement plus petit : le dernier arrivé cherche ailleurs. Un enfant qui grandit ne chasse personne.
            if (!world.IsStaying && Beds < People)
            {
                Housemate last = mates.FindLast(mate => !mate.IsLeaving);
                int leaving = mates.FindAll(mate => mate.IsLeaving).Count;
                if (last != null && Beds - People + leaving < 0) GiveNotice(last, "il n'y a plus de lit pour tout le monde");
            }
            if (asker != null || Today - askDay < AskEvery || mates.Count >= MaxHousemates || WhyNoRoom() != null || dice.NextDouble() >= AskChance) return;
            var candidates = new List<Neighbour>();
            foreach (Neighbour neighbour in Neighbour.All)
                if (WhyCannotHost(neighbour) == null) candidates.Add(neighbour);
            foreach (Neighbour parent in Neighbour.Family)
                if (WhyCannotHost(parent) == null) candidates.Add(parent);
            if (candidates.Count == 0) return;
            asker = candidates[dice.Next(candidates.Count)];
            askDay = Today;
        }

        /// <summary>Sa journée chez le joueur : ce qui l'agace, ou une bonne ambiance.</summary>
        void Judge(Housemate mate)
        {
            float change = 4f;
            string reason = "la vie ici ne lui convient plus";
            if (IsMessy && !IsCareless(mate.Person))
            {
                change -= mate.Person.Is("maniaque") ? 14f : 8f;
                reason = "la vaisselle s'entasse";
            }
            if (mate.Needs[mate.Needs.Lowest] < Tired) change -= 6f;
            if (world.UnpaidMonths > 0) change -= 6f;
            Bond bond = world.Neighbours.Find(mate.Person.Id);
            if (bond != null && world.Neighbours.IsUpset(bond))
            {
                change -= 14f;
                reason = "vous êtes fâchés";
            }
            Please(mate, change);
            if (mate.Spirit < LeavesBelow) GiveNotice(mate, reason);
        }

        static void Please(Housemate mate, float points) => mate.Spirit = Math.Max(0f, Math.Min(100f, mate.Spirit + points));

        // ---------------------------------------------------------------- La demande

        /// <summary>Quelqu'un frappe à la porte avec sa valise : l'événement, ou null.</summary>
        internal LifeEvent Pending()
        {
            if (asker == null) return null;
            if (Today - askDay > AskWithin || WhyCannotHost(asker) != null)
            {
                asker = null;
                return null;
            }
            float hour = world.Clock.HourOfDay;
            return hour >= AskFrom && hour < AskUntil ? LifeEvents.Find(LifeEvents.MovingIn) : null;
        }

        internal void AcceptAsker()
        {
            if (asker == null) return;
            string problem = WhyCannotHost(asker);
            if (problem == null) MoveIn(asker);
            else world.Notify($"{asker.Name} ne peut plus venir : {char.ToLowerInvariant(problem[0])}{problem.Substring(1)}.");
            asker = null;
        }

        internal void DeclineAsker()
        {
            if (asker == null) return;
            world.Notify($"{asker.Name} comprend, et cherche ailleurs.");
            asker = null;
        }

        /// <summary>{qui} : « Ta cousine Mariam », {part} : ce qu'il paiera.</summary>
        internal string Fill(string text) =>
            asker == null ? text : text.Replace("{qui}", TitleOf(asker)).Replace("{part}", Francs.Of(ShareWith(asker, People + 1)));

        /// <summary>« Ta cousine Mariam », ou « Aya » pour un voisin.</summary>
        public static string TitleOf(Neighbour person) =>
            person.Kin == null ? person.Name : $"{(person.IsWoman ? "Ta" : "Ton")} {person.Kin} {person.Name}";

        /// <summary>« Cousine, étudiante », ou ce que le quartier sait d'un voisin.</summary>
        public string LabelOf(Neighbour person)
        {
            string trade = TradeOf(person).NameFor(person.IsWoman);
            if (person == world.Love.Partner) return $"{(world.Love.Stage == LoveStage.Married ? "Marié" : world.Love.Stage == LoveStage.Engaged ? "Fiancé" : "En couple")}{(person.IsWoman && world.Love.Stage > LoveStage.Couple ? "e" : "")} avec toi, {trade}";
            return $"{(person.Kin == null ? person.IsWoman ? "Voisine" : "Voisin" : char.ToUpperInvariant(person.Kin[0]) + person.Kin.Substring(1))}, {trade}";
        }

        // ---------------------------------------------------------------- L'argent

        public Trade TradeOf(Neighbour person) => person.Kin == null ? world.Quarter.TradeOf(person) : Trade.Named(person.Trade);

        /// <summary>Ce que chacun paie : une part égale des charges, jamais plus du quart de son salaire.</summary>
        int ShareWith(Neighbour person, int people)
        {
            int charges = world.Rent + world.UtilityBill + (Has(person) ? 0 : BillPerHousemate);
            return Math.Min(charges / people, TradeOf(person).Pay / PayShare) / Rounding * Rounding;
        }

        public int ShareOf(Housemate mate) => ShareWith(mate.Person, People);

        /// <summary>Ce que cette personne paierait en s'installant maintenant.</summary>
        public int OfferOf(Neighbour person) => ShareWith(person, People + 1);

        /// <summary>L'eau et le courant de chacun.</summary>
        internal int ExtraBill => BillPerHousemate * mates.Count;

        /// <summary>Ce que les autres doivent verser à la fin du mois.</summary>
        public int Contribution
        {
            get
            {
                int total = 0;
                foreach (Housemate mate in mates) total += ShareOf(mate);
                return total;
            }
        }

        /// <summary>Fin de mois : ce que les autres versent, déduit des charges. Une installation récente se paie au nombre de jours.</summary>
        internal int Collect(bool isPlaying)
        {
            int total = 0;
            string late = null;
            foreach (Housemate mate in mates.ToArray())
            {
                int days = Math.Min(GameClock.DaysPerMonth, Math.Max(0, Today - mate.SinceDay));
                int share = ShareOf(mate) * days / GameClock.DaysPerMonth;
                if (share == 0) continue;
                // En l'absence du joueur, personne ne lui fait faux bond.
                if (isPlaying && dice.NextDouble() < (IsCareless(mate.Person) ? CarelessLateChance : LateChance))
                {
                    late = mate.Person.Name;
                    if (++mate.Missed >= MaxMissed) GiveNotice(mate, "l'argent manque pour sa part");
                    continue;
                }
                mate.Missed = 0;
                total += share;
            }
            if (total > 0) world.Notify($"Ta maisonnée a payé {Francs.Of(total)} des charges.");
            if (late != null) world.Notify($"{late} n'a pas pu payer sa part ce mois-ci.");
            return total;
        }

        // ---------------------------------------------------------------- La vaisselle

        static bool IsCareless(Neighbour person) => person.Is("paresseux") || person.Is("neglige");

        /// <summary>Il a mangé à la maison, avec ses propres courses. Il lave son assiette, ou pas.</summary>
        internal void OnMeal(Neighbour person)
        {
            double leaves = person.Is("maniaque") ? 0 : IsCareless(person) ? 0.9 : 0.5;
            if (dice.NextDouble() < leaves) Dishes = Math.Min(MaxDishes, Dishes + 1);
        }

        /// <summary>De lui-même, un maniaque lave vite, un paresseux jamais.</summary>
        internal bool WantsToWash(Neighbour person) =>
            Dishes >= 2 && !IsCareless(person) && dice.NextDouble() < (person.Is("maniaque") ? 0.3 : 0.01);

        internal void OnWashed(SimAgent washer)
        {
            Dishes = 0;
            if (washer != world.Player) return;
            foreach (Housemate mate in mates) Please(mate, 3f);
        }

        /// <summary>Null si le joueur peut laver maintenant.</summary>
        public string WhyCannotWash() => Dishes == 0 ? "Tout est propre" : world.Player.State == SimState.Away || world.IsOutside ? "Rentre d'abord chez toi" : null;

        public bool Wash()
        {
            SimAgent player = world.Player;
            // Un double appui ne lave pas deux fois.
            if (WhyCannotWash() != null || player.Current?.Activity == Activity.Dishes) return false;
            return player.Command(SimOrder.Do(Activity.Dishes));
        }

        /// <summary>Null si l'on peut lui demander de laver, sinon la raison.</summary>
        public string WhyCannotAskChore(Neighbour person)
        {
            Housemate mate = Find(person);
            if (mate == null) return "N'habite pas ici";
            if (Dishes == 0) return "Tout est propre";
            if (mate.ChoreDay == Today) return "Déjà demandé aujourd'hui";
            SimAgent body = world.FindBody(person);
            if (body == null || body.State == SimState.Away) return "N'est pas à la maison";
            return body.IsAsleep ? "Dort en ce moment" : null;
        }

        /// <summary>Il accepte ou refuse, selon son caractère et l'ambiance.</summary>
        public bool AskChore(Neighbour person)
        {
            if (WhyCannotAskChore(person) != null) return false;
            Housemate mate = Find(person);
            mate.ChoreDay = Today;
            double chance = 0.45 + mate.Spirit / 200;
            if (person.Is("maniaque") || person.Is("travailleur")) chance += 0.25;
            if (IsCareless(person)) chance -= 0.35;
            bool accepts = dice.NextDouble() < chance;
            Please(mate, accepts ? -1f : -3f);
            if (accepts) world.FindBody(person).Command(SimOrder.Do(Activity.Dishes));
            world.Notify(accepts ? $"{person.Name} s'occupe de la vaisselle." : $"{person.Name} soupire : « Plus tard... »");
            return accepts;
        }

        // ---------------------------------------------------------------- L'autre joueur

        /// <summary>La part de l'autre joueur : comme celle des autres, sans plafond de salaire. Elle s'affiche avant qu'il accepte.</summary>
        public int FlatmateShare => (world.Rent + world.UtilityBill) / (People + (HasFlatmate ? 0 : 1)) / Rounding * Rounding;

        /// <summary>Décidé par le serveur, quand la colocation commence ou finit.</summary>
        public void SetFlatmate(string id, string name)
        {
            if (FlatmateId == id) return;
            FlatmateId = id;
            FlatmateName = name;
            Changed();
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            SaveData.HouseholdState state = data.household;
            foreach (Housemate mate in mates)
            {
                var saved = new SaveData.HousemateState
                {
                    who = CodeOf(mate.Person), since = mate.SinceDay, leaves = mate.LeavesDay, ownChoice = mate.IsOwnChoice, spirit = mate.Spirit, missed = mate.Missed, choreDay = mate.ChoreDay
                };
                for (int i = 0; i < Needs.Count; i++) saved.needs[i] = mate.Needs[(NeedType)i];
                state.mates.Add(saved);
            }
            state.dishes = Dishes;
            state.asker = CodeOf(asker);
            state.askDay = askDay;
            state.refused = CodeOf(refused);
            state.refusedDay = refusedDay;
            state.flatmateId = FlatmateId;
            state.flatmateName = FlatmateName;
        }

        internal void LoadFrom(SaveData data)
        {
            SaveData.HouseholdState state = data.household;
            // Une partie d'avant cette étape.
            if (state == null) return;
            var before = new List<Housemate>(mates);
            mates.Clear();
            foreach (SaveData.HousemateState saved in state.mates)
            {
                Neighbour person = At(saved.who);
                if (person == null) continue;
                // Le téléphone relit la vie plusieurs fois par seconde : chacun garde son objet.
                Housemate mate = before.Find(each => each.Person == person) ?? new Housemate { Person = person };
                mate.SinceDay = saved.since;
                mate.LeavesDay = saved.leaves;
                mate.IsOwnChoice = saved.ownChoice;
                mate.Spirit = saved.spirit;
                mate.Missed = saved.missed;
                mate.ChoreDay = saved.choreDay;
                for (int i = 0; i < Needs.Count; i++) mate.Needs[(NeedType)i] = saved.needs[i];
                mates.Add(mate);
            }
            Dishes = state.dishes;
            asker = At(state.asker);
            askDay = state.askDay;
            refused = At(state.refused);
            refusedDay = state.refusedDay;
            FlatmateId = state.flatmateId ?? "";
            FlatmateName = state.flatmateName ?? "";
        }
    }
}
