using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    public enum OrderKind : byte { Parcel, Permit, Stage, Repair, Level, Purchase, Lease, Rent, Nights }

    /// <summary>Une demande déjà payée, rangée avec l'argent du joueur tant que le registre des biens ne l'a pas écrite.</summary>
    public sealed class PropertyOrder
    {
        /// <summary>Toujours croissant, d'un compte à l'autre et d'un démarrage à l'autre.</summary>
        public long Number { get; set; }
        public OrderKind Kind { get; set; }
        public string PropertyId { get; set; } = "";
        public int Amount { get; set; }

        /// <summary>Taille du terrain, finition, étape, niveau, caution ou nuits, selon la demande.</summary>
        public int Value { get; set; }

        /// <summary>Location : loyer versé en entrant, pour les jours qui restent dans le mois.</summary>
        public int First { get; set; }

        /// <summary>Commune, type de bâtiment ou vendeur, selon la demande.</summary>
        public string Text { get; set; } = "";
    }

    /// <summary>Un versement décidé par le registre et pas encore écrit chez le joueur.</summary>
    public sealed class Payout
    {
        public long Number { get; set; }
        public string AccountId { get; set; } = "";
        public int Amount { get; set; }
        public string Label { get; set; } = "";
        public string Text { get; set; } = "";
    }

    /// <summary>Un locataire dont le bail s'arrête : chez un parent, ou loué par l'agence. Le refaire deux fois ne change rien.</summary>
    public sealed class LeaseEnd
    {
        public string AccountId { get; set; } = "";
        public string PropertyId { get; set; } = "";
        public bool ToAgency { get; set; }
        public string Text { get; set; } = "";
    }

    public sealed class HotelGuest
    {
        public string AccountId { get; set; } = "";

        /// <summary>Dernier jour de jeu payé.</summary>
        public int LastDay { get; set; }
    }

    /// <summary>Un bien, son propriétaire, et ce que le propriétaire n'a pas besoin de voir.</summary>
    public sealed class Holding
    {
        /// <summary>Rang dans l'ordre des achats.</summary>
        public long Number { get; set; }
        public string OwnerId { get; set; } = "";
        public Property Property { get; set; } = new Property();

        /// <summary>Recette du mois en cours.</summary>
        public int MonthSoFar { get; set; }

        /// <summary>Sa grande parcelle dans la rue (Plots.Of), ou -1.</summary>
        public int Plot { get; set; } = -1;
        public List<HotelGuest> Stays { get; set; } = new List<HotelGuest>();

        /// <summary>Mois du dernier avis de chaque joueur.</summary>
        public Dictionary<string, int> Raters { get; set; } = new Dictionary<string, int>();

        internal string Id => Property.Id;
        internal bool IsHotel => Property.Kind is { IsHotel: true };
        internal bool IsOpen => Property.IsFinished && Property.Ask > 0 && !Property.IsLivedIn && Property.Condition >= Realty.WorstForTenants;
        internal int FreeRooms => Math.Max(0, Property.Kind.Units - Property.Guests - Stays.Count);

        /// <summary>Arrondi au-dessus : 120,1 % dépasse 120.</summary>
        int PercentOf(int price) => (int)((price * 100L + Property.UsualAsk - 1) / Property.UsualAsk);

        /// <summary>Le jour où tombent les loyers et les salaires : une fois par jour réel.</summary>
        internal static bool IsPayday(int day) => (day - 1) % Realty.DaysPerPaidDay == 0;
        internal static int MonthOf(int day) => (day - 1) / Realty.DaysPerMonth;

        // ---------------------------------------------------------------- Une journée de jeu

        /// <summary>L'argent des clients du jeu s'arrête quand la caisse est pleine ; celui d'un joueur entre toujours.</summary>
        void Earn(int amount)
        {
            Property one = Property;
            long monthly = (long)one.UsualAsk * one.Kind.Units;
            if (one.Kind.IsHotel) monthly = monthly * Realty.NightsPerMonth * Realty.UsualGuests / 100;
            Take((int)Math.Min(amount, Math.Max(0, monthly * Realty.TillMonths - one.Till)));
        }

        internal void Take(int amount)
        {
            Property.Till = Francs.Sum(Property.Till, amount);
            MonthSoFar = Francs.Sum(MonthSoFar, amount);
        }

        /// <summary>Loyer d'un habitant du jeu depuis la dernière paie, ou depuis son arrivée.</summary>
        void PayRent(Tenancy unit, int day)
        {
            int last = day - 1 - (day - 2) % Realty.DaysPerPaidDay, days = day - Math.Max(unit.SinceDay, last);
            if (days > 0) Earn((int)((long)unit.Rent * days / Realty.DaysPerMonth));
        }

        /// <summary>Le matin de ce jour : loyers et départs, arrivée, nuit d'hôtel, usure. Les locataires joueurs paient dans leur propre partie. Vrai si le propriétaire doit le voir.</summary>
        internal bool LiveDay(int day, Random dice, Func<string> newName)
        {
            Property one = Property;
            if (!one.IsFinished || one.Kind == null) return false;
            bool isPayday = IsPayday(day), hasChanged = isPayday;
            if (IsHotel)
            {
                hasChanged |= Stays.RemoveAll(guest => guest.LastDay < day) > 0;
                if (isPayday)
                {
                    int guests = IsOpen ? Math.Max(0, Math.Min(95, Realty.Guests(one.Stars, PercentOf(one.Ask)) + dice.Next(-6, 7))) * one.Kind.Units / 100 : 0;
                    one.Guests = Math.Max(0, Math.Min(guests, one.Kind.Units - Stays.Count));
                    // Fermé, l'hôtel ne paie personne.
                    if (IsOpen) Earn((int)Math.Max(0, ((long)one.Guests * one.Ask * Realty.NightsPerMonth - (long)one.Staff * Realty.StaffPay) * Realty.DaysPerPaidDay / Realty.DaysPerMonth));
                }
            }
            else
            {
                foreach (Tenancy unit in one.Units)
                {
                    if (!unit.IsTaken || unit.IsPlayer) continue;
                    bool isLeaving = unit.EndDay > 0 && day >= unit.EndDay;
                    if (isPayday || isLeaving) PayRent(unit, day);
                    if (isPayday && dice.NextDouble() < Realty.LeaveChance(PercentOf(unit.Rent)) * Realty.DaysPerPaidDay / Realty.DaysPerMonth) isLeaving = true;
                    if (!isLeaving) continue;
                    Free(unit);
                    hasChanged = true;
                }
                // Un visiteur par tranche de douze logements : un grand immeuble se remplit aussi vite qu'un petit.
                for (int visitor = 0; visitor < Math.Max(1, one.Units.Count / 12) && day % Realty.DaysPerArrival == 0 && IsOpen; visitor++)
                {
                    if (one.Units.Find(unit => !unit.IsTaken) is not { } free) break;
                    if (dice.NextDouble() >= Realty.ArrivalChance(PercentOf(one.Ask))) continue;
                    free.Name = newName();
                    free.Rent = one.Ask;
                    free.SinceDay = day;
                    hasChanged = true;
                }
            }
            if ((day - 1) % Realty.DaysPerMonth != 0) return hasChanged;
            one.LastMonth = MonthSoFar;
            MonthSoFar = 0;
            one.Condition = Math.Max(0, one.Condition - Realty.WearPerMonth);
            foreach (string old in Raters.Where(pair => pair.Value < MonthOf(day)).Select(pair => pair.Key).ToList()) Raters.Remove(old);
            return true;
        }

        internal static void Free(Tenancy unit)
        {
            unit.TenantId = unit.Name = "";
            unit.Rent = unit.Deposit = unit.SinceDay = unit.UnpaidMonths = unit.EndDay = 0;
        }
    }

    /// <summary>Tous les biens d'une ville, écrits d'un seul coup.</summary>
    public sealed class PropertyState
    {
        public long Number { get; set; }

        /// <summary>Dernier jour de jeu passé pour tous les biens.</summary>
        public int Day { get; set; }
        public List<Holding> Holdings { get; set; } = new List<Holding>();

        /// <summary>Dernière demande écrite de chaque compte : relue après une panne, elle ne compte pas deux fois.</summary>
        public Dictionary<string, long> OrdersSeen { get; set; } = new Dictionary<string, long>();
        public List<Payout> Payouts { get; set; } = new List<Payout>();
        public List<LeaseEnd> Ends { get; set; } = new List<LeaseEnd>();
    }

    /// <summary>
    /// Le registre des biens, et l'argent entre lui et les comptes.
    /// Ce qu'un joueur paie s'écrit d'abord dans son compte, avec sa demande ; puis le registre l'exécute et note son numéro ; enfin le compte l'oublie.
    /// Ce qu'un joueur reçoit s'écrit d'abord dans le registre ; puis dans son compte, avec le numéro du versement ; enfin le registre l'oublie.
    /// Le compte dit où quelqu'un habite : au démarrage, il corrige le registre. Une coupure entre deux écritures ne perd donc rien et ne double rien.
    /// </summary>
    public sealed partial class GameServer
    {
        const int PropertyMilliseconds = 1000, PropertySaveMilliseconds = 5000, OrdersAtOnce = 50, ClosingsAtOnce = 2;

        /// <summary>Après un long arrêt, les biens ne revivent pas plus de temps qu'il n'en faut pour remplir leur caisse.</summary>
        const int MostDaysBack = Realty.TillMonths * Realty.DaysPerMonth;

        PropertyState properties;
        readonly Dictionary<string, Holding> holdings = new Dictionary<string, Holding>(), tenants = new Dictionary<string, Holding>();
        readonly Dictionary<string, List<Holding>> holdingsOf = new Dictionary<string, List<Holding>>();

        /// <summary>Comptes avec une demande en attente ; ceux qui ont peut-être déménagé ; ceux dont le téléphone doit être mis à jour ; puis les locataires absents, dont la partie doit avancer.</summary>
        readonly HashSet<string> ordering = new HashSet<string>(), moved = new HashSet<string>(), toShow = new HashSet<string>();
        readonly Queue<string> closing = new Queue<string>();

        /// <summary>Au démarrage : le bien où chaque compte dit habiter.</summary>
        readonly Dictionary<string, string> housed = new Dictionary<string, string>();
        readonly HashSet<string> streetsToShow = new HashSet<string>();
        bool isPropertyDirty;
        long lastNumber, nextProperty, nextPropertySave;

        /// <summary>Ouvert au premier besoin : les comptes sont alors déjà connus.</summary>
        PropertyState PropertiesNow => properties ?? OpenProperties();

        Holding HoldingOf(string id) => PropertiesNow != null && holdings.TryGetValue(id, out Holding holding) ? holding : null;
        IReadOnlyList<Holding> HoldingsOf(string ownerId) => PropertiesNow != null && holdingsOf.TryGetValue(ownerId, out List<Holding> mine) ? mine : Array.Empty<Holding>();

        void LoadProperties(Account account)
        {
            if (account.Orders.Count > 0) ordering.Add(account.Id);
            if (!string.IsNullOrEmpty(account.Life?.homeProperty)) housed[account.Id] = account.Life.homeProperty;
        }

        PropertyState OpenProperties()
        {
            string json = store.LoadProperties();
            properties = json == null ? new PropertyState { Day = Today } : JsonSerializer.Deserialize<PropertyState>(json, CivicJson);
            lastNumber = Math.Max(lastNumber, properties.Number);
            foreach (Holding holding in properties.Holdings)
            {
                Index(holding);
                foreach (Tenancy unit in holding.Property.Units)
                    if (unit.IsPlayer) tenants[unit.TenantId] = holding;
            }
            while (ordering.Count > 0 && ApplyOrders()) { }
            foreach (KeyValuePair<string, string> home in housed)
                if (tenants.GetValueOrDefault(home.Key)?.Id != home.Value) moved.Add(home.Key);
            foreach (KeyValuePair<string, Holding> tenant in tenants)
            {
                if (housed.GetValueOrDefault(tenant.Key) != tenant.Value.Id) moved.Add(tenant.Key);
                closing.Enqueue(tenant.Key);
            }
            foreach (Holding holding in properties.Holdings)
                if (holding.Property.IsLivedIn) moved.Add(holding.OwnerId);
            housed.Clear();
            isPropertyDirty = true;
            return properties;
        }

        void Index(Holding holding)
        {
            holdings[holding.Id] = holding;
            AddTo(holdingsOf, holding.OwnerId, holding);
        }

        /// <summary>Écrit le registre. Faux si le disque a refusé : rien de ce qui en dépend ne doit continuer.</summary>
        bool SaveProperties()
        {
            nextPropertySave = Now + PropertySaveMilliseconds;
            isPropertyDirty = true;
            try
            {
                PropertiesNow.Number = Math.Max(PropertiesNow.Number, lastNumber);
                store.SaveProperties(JsonSerializer.Serialize(PropertiesNow, CivicJson));
            }
            catch (IOException) { return false; }
            isPropertyDirty = false;
            return true;
        }

        // ---------------------------------------------------------------- Du compte au registre

        /// <summary>L'heure fait avancer les numéros, même si la dernière écriture du registre est perdue.</summary>
        long NextNumber(Account account) => lastNumber = Math.Max(Math.Max(lastNumber, Math.Max(account.LastOrder, account.PaidOut)) + 1, Now);

        /// <summary>À appeler juste après avoir pris l'argent. Part avec la prochaine écriture du compte.</summary>
        void AddOrder(Account account, PropertyOrder order)
        {
            order.Number = account.LastOrder = NextNumber(account);
            account.Orders.Add(order);
            ordering.Add(account.Id);
        }

        /// <summary>Écrit et exécute les demandes en attente. Faux si le disque a refusé quelque part : la boucle réessaie.</summary>
        bool ApplyOrders()
        {
            if (ordering.Count == 0) return true;
            var written = new List<Account>();
            bool isFine = true;
            foreach (string id in ordering.Take(OrdersAtOnce).ToList())
            {
                Account account = store.Find(id);
                if (account == null || account.Orders.Count == 0)
                {
                    ordering.Remove(id);
                    continue;
                }
                try { Save(account); }
                catch (IOException)
                {
                    isFine = false;
                    continue;
                }
                written.Add(account);
            }
            if (written.Count == 0) return isFine;
            // Dans l'ordre où elles ont été données : après une panne, le terrain s'achète avant d'être bâti.
            foreach ((Account account, PropertyOrder order) in written.SelectMany(account => account.Orders.Select(order => (account, order))).OrderBy(pair => pair.order.Number).ToList())
            {
                if (order.Number <= PropertiesNow.OrdersSeen.GetValueOrDefault(account.Id)) continue;
                PropertiesNow.OrdersSeen[account.Id] = order.Number;
                Execute(account, order);
            }
            if (!SaveProperties()) return false;
            foreach (Account account in written)
            {
                account.Orders.Clear();
                ordering.Remove(account.Id);
            }
            return isFine;
        }

        bool IsWaiting(Account account, OrderKind kind, string propertyId) =>
            account.Orders.Exists(order => order.Kind == kind && order.PropertyId == propertyId && order.Number > PropertiesNow.OrdersSeen.GetValueOrDefault(account.Id));

        /// <summary>L'argent est déjà pris : ce qui n'est plus possible se rembourse.</summary>
        void Execute(Account payer, PropertyOrder order)
        {
            Holding holding = HoldingOf(order.PropertyId);
            Property one = holding?.Property;
            bool isMine = holding != null && holding.OwnerId == payer.Id;
            toShow.Add(payer.Id);
            switch (order.Kind)
            {
                case OrderKind.Parcel when holding == null:
                    holding = new Holding { Number = order.Number, OwnerId = payer.Id, Property = new Property { Id = order.PropertyId, CommuneId = order.Text, Size = order.Value, Paid = order.Amount } };
                    PropertiesNow.Holdings.Add(holding);
                    Index(holding);
                    return;
                case OrderKind.Permit when isMine && one.Stage == BuildStage.Land && !one.IsBuilding:
                    one.KindId = order.Text;
                    one.Look = (byte)order.Value;
                    streetsToShow.Add(one.CommuneId);
                    return;
                // Les droits sont déjà à la commune.
                case OrderKind.Permit: return;
                case OrderKind.Stage when isMine && one.Kind != null && !one.IsBuilding && !one.IsFinished && one.NextStage == (BuildStage)order.Value:
                    one.WorksUntil = SharedTime.At(utcNow()) + one.Kind.StageDays(one.NextStage) * GameClock.MinutesPerDay;
                    one.Paid = Francs.Sum(one.Paid, order.Amount);
                    return;
                case OrderKind.Repair when isMine:
                    one.Condition = 100;
                    return;
                case OrderKind.Level when isMine && one.LevelPrice > 0 && one.Level + 1 == order.Value:
                    one.Level++;
                    one.Paid = Francs.Sum(one.Paid, order.Amount);
                    return;
                case OrderKind.Purchase when holding != null && holding.OwnerId == order.Text && !one.IsLivedIn:
                    ChangeOwner(holding, payer, order.Amount);
                    return;
                case OrderKind.Lease when holding != null && one.IsFinished && !one.IsLivedIn && one.Units.Find(unit => !unit.IsTaken) is { } free:
                    // Venu du logement d'un autre joueur : l'ancien se libère d'abord.
                    FreeUnitOf(payer.Id);
                    free.TenantId = payer.Id;
                    free.Name = payer.Name;
                    free.Rent = order.Amount;
                    free.Deposit = order.Value;
                    free.SinceDay = Today;
                    tenants[payer.Id] = holding;
                    holding.Take(order.First);
                    toShow.Add(holding.OwnerId);
                    if (store.Find(holding.OwnerId) is { } landlord) TellSafely(landlord, $"{payer.Name} loue ton logement à {CommuneName(one.CommuneId)} : {Francs.Of(order.Amount)} par mois.");
                    return;
                case OrderKind.Lease:
                    // Le premier loyer est rendu ici ; la caution, avec la fin du bail.
                    moved.Add(payer.Id);
                    break;
                case OrderKind.Rent when holding != null:
                    holding.Take(order.Amount);
                    toShow.Add(holding.OwnerId);
                    return;
                // Il le devait, mais plus personne n'est là pour le recevoir.
                case OrderKind.Rent: return;
                case OrderKind.Nights when holding != null && holding.OwnerId != payer.Id:
                    holding.Take(order.Amount);
                    holding.Stays.Add(new HotelGuest { AccountId = payer.Id, LastDay = Today + order.Value });
                    toShow.Add(holding.OwnerId);
                    return;
            }
            int back = order.Kind == OrderKind.Lease ? order.First : order.Amount;
            Pay(payer.Id, back, "UrImmobilier, remboursement", $"Ta demande n'a pas pu aboutir : {Francs.Of(back)} te sont rendus.");
        }

        /// <summary>L'ancien propriétaire reçoit sa caisse puis son prix. Pour l'agence, le bien ne vaudra jamais plus que ce qu'il a coûté à bâtir : deux complices ne gagnent rien à se le vendre.</summary>
        void ChangeOwner(Holding holding, Account buyer, int price)
        {
            Property one = holding.Property;
            string sellerId = holding.OwnerId, name = NameOf(one);
            EmptyTill(holding);
            Pay(sellerId, price, $"Vente : {name}", $"{buyer.Name} a acheté ton bien ({name}) : {Francs.Of(price)} arrivent sur La Vague.");
            RemoveFrom(holdingsOf, sellerId, holding);
            holding.OwnerId = buyer.Id;
            AddTo(holdingsOf, buyer.Id, holding);
            one.Paid = Math.Min(price, one.Cost);
            one.SalePrice = 0;
            streetsToShow.Add(one.CommuneId);
            toShow.Add(sellerId);
            foreach (Tenancy unit in one.Units)
            {
                if (!unit.IsPlayer) continue;
                toShow.Add(unit.TenantId);
                if (store.Find(unit.TenantId) is { } tenant) TellSafely(tenant, $"Ton logement a changé de propriétaire : {buyer.Name}. Ton bail continue, au même loyer.");
            }
        }

        /// <summary>Sort un bien du registre. Ses locataires joueurs gardent un toit.</summary>
        void Forget(Holding holding, bool toAgency)
        {
            foreach (Tenancy unit in holding.Property.Units)
            {
                if (!unit.IsPlayer) continue;
                tenants.Remove(unit.TenantId);
                PropertiesNow.Ends.RemoveAll(end => end.AccountId == unit.TenantId);
                PropertiesNow.Ends.Add(new LeaseEnd
                {
                    AccountId = unit.TenantId, PropertyId = holding.Id, ToAgency = toAgency && unit.EndDay == 0, Text = toAgency ? "Ton bail est fini." : "Ton propriétaire a quitté la ville : ton bail est fini."
                });
                toShow.Add(unit.TenantId);
            }
            holdings.Remove(holding.Id);
            RemoveFrom(holdingsOf, holding.OwnerId, holding);
            PropertiesNow.Holdings.Remove(holding);
            streetsToShow.Add(holding.Property.CommuneId);
            toShow.Add(holding.OwnerId);
            isPropertyDirty = true;
        }

        // ---------------------------------------------------------------- Du registre au compte

        void Pay(string accountId, int amount, string label, string text = "")
        {
            Account account = store.Find(accountId);
            if (amount <= 0 || account == null) return;
            PropertiesNow.Payouts.Add(new Payout { Number = NextNumber(account), AccountId = accountId, Amount = amount, Label = label, Text = text });
            isPropertyDirty = true;
        }

        void EmptyTill(Holding holding)
        {
            Pay(holding.OwnerId, holding.Property.Till, $"Recette : {NameOf(holding.Property)}");
            holding.Property.Till = 0;
        }

        /// <summary>Verse ce que le registre a écrit, jamais avant. Un compte que le disque refuse attend le prochain passage.</summary>
        void SettlePayouts()
        {
            if (PropertiesNow.Payouts.Count == 0 || isPropertyDirty && !SaveProperties()) return;
            var stuck = new HashSet<string>();
            foreach (Payout payout in PropertiesNow.Payouts.OrderBy(payout => payout.Number).ToList())
            {
                if (stuck.Contains(payout.AccountId)) continue;
                Account account = store.Find(payout.AccountId);
                if (account != null && !TryWith(account, world =>
                {
                    if (account.PaidOut >= payout.Number) return;
                    account.PaidOut = payout.Number;
                    world.Wave.ReceivePot(payout.Amount, payout.Label);
                    Whisper(account, payout.Text);
                }))
                {
                    stuck.Add(payout.AccountId);
                    continue;
                }
                PropertiesNow.Payouts.Remove(payout);
                isPropertyDirty = true;
                ShowMoney(payout.AccountId);
            }
        }

        /// <summary>Change la partie d'un joueur, même absent, et l'écrit. Faux si le disque a refusé : ce qui est fait en mémoire partira avec la prochaine écriture.</summary>
        bool TryWith(Account account, Action<World> act)
        {
            try
            {
                With(account, world =>
                {
                    act(world);
                    return true;
                });
            }
            catch (IOException) { return false; }
            // Resté ouvert après une écriture ratée.
            if (!players.ContainsKey(account.Id) && account.Step == MoveStep.None) account.World = null;
            return true;
        }

        /// <summary>Dit une nouvelle sans écrire le compte : l'appelant s'en charge.</summary>
        void Whisper(Account account, string text)
        {
            if (text.Length == 0) return;
            if (players.TryGetValue(account.Id, out Player online) && online.IsConnected)
            {
                online.Notify(text);
                return;
            }
            account.PaperNews.Add(text);
            if (account.PaperNews.Count > MaxPaperNews) account.PaperNews.RemoveAt(0);
        }

        // ---------------------------------------------------------------- Qui habite où

        /// <summary>Branché à l'ouverture d'une partie. Le registre n'est touché qu'après, au prochain passage.</summary>
        void ListenProperties(Account account)
        {
            World world = account.World;
            world.OnRentPaid = (propertyId, amount) => AddOrder(account, new PropertyOrder { Kind = OrderKind.Rent, PropertyId = propertyId, Amount = amount });
            ListenArts(account);
            world.OnLeaseChanged = () => moved.Add(account.Id);
            world.OnHotelLeft = propertyId =>
            {
                account.ToRate = propertyId;
                toShow.Add(account.Id);
            };
            if (account.Orders.Count > 0) ordering.Add(account.Id);
        }

        void FreeUnitOf(string accountId)
        {
            if (!tenants.Remove(accountId, out Holding holding)) return;
            foreach (Tenancy unit in holding.Property.Units)
            {
                if (unit.TenantId != accountId) continue;
                if (store.Find(holding.OwnerId) is { } owner) TellSafely(owner, $"{unit.Name} a quitté ton logement à {CommuneName(holding.Property.CommuneId)}.");
                Holding.Free(unit);
            }
            toShow.Add(holding.OwnerId);
            isPropertyDirty = true;
        }

        /// <summary>Remet le registre d'accord avec le logement de ce joueur, et recopie l'état de son bail.</summary>
        void SyncHomeOf(string id)
        {
            Account account = store.Find(id);
            string home = account?.World != null ? account.World.HomeProperty : account?.Life?.homeProperty ?? "";
            // Il vient de payer ; le registre l'écrira au prochain passage.
            if (account != null && IsWaiting(account, OrderKind.Lease, home)) return;
            toShow.Add(id);
            if (tenants.TryGetValue(id, out Holding old) && old.Id != home) FreeUnitOf(id);
            foreach (Holding mine in HoldingsOf(id))
            {
                bool isHome = mine.Id == home;
                if (mine.Property.IsLivedIn == isHome) continue;
                mine.Property.IsLivedIn = isHome;
                if (isHome) mine.Property.Ask = mine.Property.SalePrice = 0;
                isPropertyDirty = true;
            }
            if (account == null || home.Length == 0) return;
            Holding now = HoldingOf(home);
            if (now != null && now.OwnerId == id) return;
            Tenancy unit = now?.Property.Units.Find(one => one.TenantId == id);
            if (unit == null)
            {
                if (PropertiesNow.Ends.Exists(end => end.AccountId == id && end.PropertyId == home)) return;
                PropertiesNow.Ends.Add(new LeaseEnd { AccountId = id, PropertyId = home, Text = "Ce logement n'est plus à louer." });
                isPropertyDirty = true;
                return;
            }
            int unpaid = account.World?.UnpaidMonths ?? account.Life.unpaidMonths;
            int deposit = account.World?.Deposit ?? account.Life.deposit;
            if (unit.UnpaidMonths == unpaid && unit.Deposit == deposit) return;
            string news = unpaid > unit.UnpaidMonths ? $"{unit.Name} n'a pas payé son loyer. Au deuxième mois impayé, son bail s'arrête." : deposit < unit.Deposit ? $"{unit.Name} n'a pas payé son loyer : sa caution l'a couvert." : "";
            if (news.Length > 0 && store.Find(now.OwnerId) is { } owner) TellSafely(owner, news);
            unit.Deposit = deposit;
            unit.UnpaidMonths = unpaid;
            toShow.Add(now.OwnerId);
            isPropertyDirty = true;
        }

        void SyncHomes()
        {
            foreach (string id in moved.ToList())
            {
                moved.Remove(id);
                SyncHomeOf(id);
            }
        }

        /// <summary>Applique les fins de bail déjà écrites. Refaite, l'une d'elles ne trouve plus rien à faire.</summary>
        void SettleLeases()
        {
            if (PropertiesNow.Ends.Count == 0 || isPropertyDirty && !SaveProperties()) return;
            foreach (LeaseEnd end in PropertiesNow.Ends.ToList())
            {
                if (store.Find(end.AccountId) is { } account)
                {
                    if (!TryWith(account, world =>
                    {
                        if (world.HomeProperty != end.PropertyId) return;
                        if (end.ToAgency)
                        {
                            world.RentFromAgency();
                            Whisper(account, "Ton propriétaire a rendu ton logement à l'agence. Tu y restes, au même loyer.");
                            return;
                        }
                        world.EndLease(end.Text);
                        if (!players.ContainsKey(account.Id)) Whisper(account, $"{end.Text} Un parent t'héberge.");
                    })) continue;
                    if (players.TryGetValue(account.Id, out Player player))
                    {
                        SyncLots(account);
                        TellFriends(player);
                        SendLife(player);
                    }
                }
                PropertiesNow.Ends.Remove(end);
                isPropertyDirty = true;
            }
            SyncHomes();
        }

        // ---------------------------------------------------------------- Changer de ville

        /// <summary>Exécute tout de suite les demandes de ce compte, ou lève une erreur de disque : le passage recommencera.</summary>
        void SendOrders(Account me)
        {
            if (me.Orders.Count > 0) ordering.Add(me.Id);
            while (me.Orders.Count > 0)
                if (!ApplyOrders() && me.Orders.Count > 0) throw new IOException("Registre des biens indisponible.");
        }

        /// <summary>Ses biens sont remboursés au prix payé, sa caisse versée ; ses locataires repassent chez un parent. Renvoie la somme reçue.</summary>
        long LeaveProperties(Account me)
        {
            SendOrders(me);
            long total = 0;
            foreach (Holding holding in HoldingsOf(me.Id).ToList())
            {
                total += (long)holding.Property.Paid + holding.Property.Till;
                EmptyTill(holding);
                Pay(me.Id, holding.Property.Paid, $"Remboursé : {NameOf(holding.Property)}");
                Forget(holding, false);
            }
            SettlePayouts();
            if (PropertiesNow.Payouts.Exists(payout => payout.AccountId == me.Id)) throw new IOException("Registre des biens indisponible.");
            return total;
        }

        // ---------------------------------------------------------------- Le temps

        void TickProperties(long now)
        {
            if (now < nextProperty) return;
            nextProperty = now + PropertyMilliseconds;
            PropertyState state = PropertiesNow;
            ApplyOrders();
            FinishWorks();
            PassDays(state);
            CloseLeases();
            SyncHomes();
            SettleLeases();
            SettlePayouts();
            ShowProperties();
            if (isPropertyDirty && now >= nextPropertySave) SaveProperties();
        }

        void FinishWorks()
        {
            double now = SharedTime.At(utcNow());
            foreach (Holding holding in PropertiesNow.Holdings)
            {
                Property one = holding.Property;
                if (!one.IsBuilding || now < one.WorksUntil) continue;
                one.Stage = one.NextStage;
                one.WorksUntil = 0;
                if (one.IsFinished && !one.Kind.IsHotel)
                    while (one.Units.Count < one.Kind.Units) one.Units.Add(new Tenancy());
                isPropertyDirty = true;
                toShow.Add(holding.OwnerId);
                streetsToShow.Add(one.CommuneId);
                if (store.Find(holding.OwnerId) is { } owner)
                    TellSafely(owner, one.IsFinished ? $"{NameOf(one)} : le chantier est fini ! Fixe un prix pour {(one.Kind.IsHotel ? "ouvrir" : "louer")}."
                        : $"{NameOf(one)}, {Works.Label(one.Stage).ToLowerInvariant()} : c'est fait. Étape suivante : {Works.Label(one.NextStage).ToLowerInvariant()}.");
            }
        }

        void PassDays(PropertyState state)
        {
            int today = Today;
            if (state.Day >= today) return;
            for (int day = Math.Max(state.Day, today - MostDaysBack) + 1; day <= today; day++)
            {
                foreach (Holding holding in state.Holdings)
                {
                    bool wasFine = holding.Property.Condition >= Realty.WorstForTenants;
                    if (holding.LiveDay(day, dice, NewTenantName)) toShow.Add(holding.OwnerId);
                    if (wasFine && holding.Property.Condition < Realty.WorstForTenants && store.Find(holding.OwnerId) is { } owner) TellSafely(owner, $"{NameOf(holding.Property)} est trop abîmé : plus personne n'y vient. Fais des réparations.");
                    foreach (Tenancy unit in holding.Property.Units)
                        if (unit.IsPlayer && unit.EndDay > 0 && day >= unit.EndDay && !state.Ends.Exists(end => end.AccountId == unit.TenantId && end.PropertyId == holding.Id))
                            state.Ends.Add(new LeaseEnd { AccountId = unit.TenantId, PropertyId = holding.Id, Text = "Ton bail est fini." });
                }
                if (Holding.IsPayday(day))
                    foreach (string id in tenants.Keys.Except(closing).ToList()) closing.Enqueue(id);
            }
            state.Day = today;
            isPropertyDirty = true;
        }

        /// <summary>Un locataire absent paie quand même : sa partie avance chaque jour réel, et la clôture de ses mois y tombe toute seule. Quelques comptes à la fois.</summary>
        void CloseLeases()
        {
            for (int left = Math.Min(ClosingsAtOnce, closing.Count); left > 0; left--)
            {
                string id = closing.Dequeue();
                if (players.ContainsKey(id) || !(store.Find(id) is { } account)) continue;
                if (!TryWith(account, world => { })) closing.Enqueue(id);
            }
        }

        string NewTenantName() => $"{NpcNames[dice.Next(NpcNames.Length)]} {(char)('A' + dice.Next(26))}.";
    }
}
