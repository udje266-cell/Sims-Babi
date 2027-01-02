using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Un immeuble posé dans une rue, et ce que les passants en ont vu en dernier.</summary>
    public sealed class StreetBuilding
    {
        public Holding Holding;
        public string Shown = "";
    }

    /// <summary>
    /// UrImmobilier entre joueurs : terrains, permis, chantiers, location, vente et hôtels. Règles et prix dans Core/Online/Property.cs, registre et argent dans PropertyState.cs.
    /// </summary>
    public sealed partial class GameServer
    {
        const int SamePressMilliseconds = 10000, MarketsPerWindow = 30, StreetBuildings = 3;
        const string PermitText = "Permis de construire", GoneText = "Cette annonce n'existe plus", ChangedText = "Le prix a changé : relis l'annonce", LivingText = "Tu y habites : déménage d'abord", NoticeText = "dans un mois, soit 4 jours réels";

        readonly Dictionary<string, Queue<long>> markets = new Dictionary<string, Queue<long>>();

        /// <summary>Dernier achat de terrain ou d'équipement de chacun : un double appui n'en paie pas deux.</summary>
        readonly Dictionary<string, (string What, long At)> pressed = new Dictionary<string, (string, long)>();

        /// <summary>Traite une demande sur les biens des joueurs. Faux si l'action n'en est pas une.</summary>
        bool ApplyProperty(Player player, ClientAction action)
        {
            if (action.Kind < ActionKind.AskProperties || action.Kind > ActionKind.RateHotel) return false;
            Account me = player.Account;
            if (action.Kind == ActionKind.AskProperties)
            {
                SendProperties(player);
                return true;
            }
            if (action.Kind == ActionKind.AskMarket)
            {
                SendMarket(player, action.Text);
                return true;
            }
            // Une demande d'avant une panne du disque passe d'abord ; rien ne se paie tant que le registre n'est pas écrit.
            if (!ApplyOrders() || me.Orders.Count > 0 || isPropertyDirty && !SaveProperties())
            {
                player.Notify("L'agence est débordée. Réessaie dans un instant.");
                return true;
            }
            SyncHomes();
            // À la mairie, on est au guichet ; et l'on peut toujours donner son congé ou un avis, même sans internet.
            bool needsPhone = action.Kind != ActionKind.AskPermit && action.Kind != ActionKind.LeaveUnit && action.Kind != ActionKind.RateHotel;
            string problem = needsPhone && !me.World.Phone.HasSim ? "Il te faut une puce" : needsPhone && !me.World.Phone.UseApp() ? "" : Handle(player, action);
            if (problem.Length > 0) player.Notify(problem + ".");
            ApplyOrders();
            SyncHomes();
            SettleLeases();
            SettlePayouts();
            if (isPropertyDirty) SaveProperties();
            // Même après un refus : l'écran pouvait être en retard.
            toShow.Add(me.Id);
            ShowProperties();
            return true;
        }

        /// <summary>Renvoie la raison du refus, ou vide.</summary>
        string Handle(Player player, ClientAction action)
        {
            Account me = player.Account;
            switch (action.Kind)
            {
                case ActionKind.BuyParcel: return BuyParcel(player, me.World.City.Find(action.Text), action.Value);
                case ActionKind.AskPermit: return AskPermit(player, action.Text, action.Value);
                case ActionKind.BuyProperty: return BuyProperty(player, action.Text, action.Value);
                case ActionKind.RentUnit: return RentUnit(player, action.Text, action.Value);
                case ActionKind.LeaveUnit: return LeaveUnit(player, action.Text);
                case ActionKind.BookHotel: return BookHotel(player, action.Text, action.Value);
                case ActionKind.RateHotel: return RateHotel(player, action.Text, action.Value);
            }
            Holding holding = HoldingOf(action.Text);
            if (holding == null || holding.OwnerId != me.Id) return "Ce bien n'est pas à toi";
            return action.Kind switch
            {
                ActionKind.BuildProperty => BuildProperty(player, holding),
                ActionKind.SellProperty => SellProperty(holding),
                ActionKind.OfferProperty => OfferProperty(player, holding, action.Value),
                ActionKind.SetAsk => SetAsk(player, holding, action.Value),
                ActionKind.SetDeposit => SetDeposit(holding, action.Value),
                ActionKind.EndLease => EndLease(player, holding, action.Value),
                ActionKind.RepairProperty => RepairProperty(player, holding),
                ActionKind.CollectRent => CollectRent(player, holding),
                ActionKind.LiveInProperty => LiveInProperty(player, holding),
                ActionKind.UpgradeHotel => UpgradeHotel(player, holding),
                ActionKind.SetHotelStaff => SetHotelStaff(holding, action.Value),
                _ => ""
            };
        }

        static string NameOf(Property one) => $"{one.Kind?.Name ?? "Terrain"}, {CommuneName(one.CommuneId)}";

        // ---------------------------------------------------------------- Cinq biens au plus

        /// <summary>Un logement à lui qui compte à part : sa maison bâtie est déjà dans ses biens.</summary>
        static bool OwnsHome(World world) => world.IsOwner && !world.LivesInProperty;

        /// <summary>Un achat payé qui attend encore le disque compte déjà.</summary>
        int CountOf(Account account) => HoldingsOf(account.Id).Count + account.Orders.Count(order => order.Kind is OrderKind.Parcel or OrderKind.Purchase && IsWaiting(account, order.Kind, order.PropertyId)) + (OwnsHome(account.World) ? 1 : 0) + (account.World.HasSite ? 1 : 0);

        string WhyTooMany(Account account) => CountOf(account) >= Realty.Limit ? $"{Realty.Limit} biens au plus : vends-en un d'abord" : null;

        // ---------------------------------------------------------------- Une seule maison par habitant

        /// <summary>
        /// Une maison par habitant (demandé le 2 janvier 2027), contrairement aux business : ni immeuble, ni hôtel, ni terrain nu ne comptent. Ceux qui en avaient déjà plusieurs les gardent.
        /// Changer de maison reste permis : l'ancienne est revendue au passage.
        /// </summary>
        bool HasHouseToLet(Account account) => HoldingsOf(account.Id).Exists(holding => holding.Property.Kind is { IsHouse: true })
            || account.Orders.Exists(order => order.Kind is OrderKind.Permit or OrderKind.Purchase && IsWaiting(account, order.Kind, order.PropertyId) && (order.Kind == OrderKind.Permit ? BuildingKind.Find(order.Text) : HoldingOf(order.PropertyId)?.Property.Kind) is { IsHouse: true });

        const string OneHouseText = "Une seule maison par habitant : vends d'abord la tienne";

        /// <summary>Une maison de plus dans ses biens.</summary>
        string WhyNoMoreHouse(Account account) => OwnsHome(account.World) || account.World.HasSite || HasHouseToLet(account) ? OneHouseText : null;

        /// <summary>Un logement à lui, alors qu'il n'en a pas : sa maison est peut-être dans ses biens.</summary>
        string WhyNoHome(Account account) => WhyTooMany(account) ?? (HasHouseToLet(account) ? OneHouseText : null);

        /// <summary>Ce qui empêche ce joueur de prendre un bien de plus, à ce prix, ou null.</summary>
        string WhyCannotOwn(Account account, int price) => !account.World.Wave.IsOpen ? "Ouvre d'abord un compte La Vague" : WhyTooMany(account) ?? account.World.WhyCannotPayClean(price);

        /// <summary>Le même achat, deux fois en dix secondes : un double appui.</summary>
        bool IsSamePress(string id, string what) => pressed.TryGetValue(id, out var last) && last.What == what && Now - last.At < SamePressMilliseconds;

        // ---------------------------------------------------------------- Terrain, permis et chantier

        string BuyParcel(Player player, Commune commune, int size)
        {
            Account me = player.Account;
            if (commune == null || Array.IndexOf(Realty.Sizes, size) < 0 || Realty.MeterPrice(commune.Id) == 0) return "Pas de terrain ici";
            string what = $"{commune.Id} {size}";
            if (IsSamePress(me.Id, what)) return "";
            int price = Realty.LandPrice(commune.Id, size);
            if (WhyCannotOwn(me, price) is { } problem) return problem;
            pressed[me.Id] = (what, Now);
            me.World.PayClean(price, $"Terrain, {commune.Name}");
            AddOrder(me, new PropertyOrder { Kind = OrderKind.Parcel, PropertyId = Guid.NewGuid().ToString("N"), Text = commune.Id, Value = size, Amount = price });
            player.Notify($"Le terrain est à toi : {size} m² à {commune.Name}. Demande le permis à la mairie.");
            return "";
        }

        string AskPermit(Player player, string text, int look)
        {
            Account me = player.Account;
            if (InsideOf(player)?.Id != "mairie" || !IsAt(player, PlaceUse.CivicDesk)) return "Va à l'accueil de la mairie";
            string[] parts = text.Split('|');
            Holding holding = HoldingOf(parts[0]);
            BuildingKind kind = parts.Length == 2 ? BuildingKind.Find(parts[1]) : null;
            if (holding == null || holding.OwnerId != me.Id) return "Ce terrain n'est pas à toi";
            Property one = holding.Property;
            if (kind == null || look < 0 || look >= Math.Max(1, kind.Models.Length)) return "Ce bâtiment n'existe pas";
            if (InsideOf(player).CommuneOf(player.District.Commune.Id) != one.CommuneId) return $"Ce terrain dépend de la mairie de {CommuneName(one.CommuneId)}";
            if (one.Stage != BuildStage.Land || one.IsBuilding) return "Le chantier a déjà commencé";
            if (kind.Size != one.Size) return $"{kind.Name} : il faut un terrain de {kind.Size} m²";
            if (one.KindId == kind.Id && one.Look == look) return "Tu as déjà ce permis";
            if (kind.IsHouse && one.Kind is not { IsHouse: true } && WhyNoMoreHouse(me) is { } tooMany) return tooMany;
            int price = (int)((long)kind.WorksPrice * Realty.PermitPercent / 100);
            if (me.World.WhyCannotPayClean(price) is { } problem) return problem;
            me.World.PayClean(price, $"{PermitText}, {CommuneName(one.CommuneId)}");
            // La commune reçoit ses droits comme une taxe : une seule fois, même après une panne.
            me.Taxes.Add(new TaxDue { Number = ++me.TaxNumber, CommuneId = one.CommuneId, Amount = price, Text = PermitText });
            taxed.Add(me.Id);
            AddOrder(me, new PropertyOrder { Kind = OrderKind.Permit, PropertyId = one.Id, Text = kind.Id, Value = look, Amount = price });
            player.Notify($"Permis accordé : {kind.Name}. Droits payés à la commune : {Francs.Of(price)}.");
            return "";
        }

        string BuildProperty(Player player, Holding holding)
        {
            Account me = player.Account;
            Property one = holding.Property;
            if (one.Kind == null) return "Demande d'abord le permis à la mairie";
            if (one.IsFinished) return "Rien à construire";
            if (one.IsBuilding) return "Les maçons y travaillent déjà";
            if (me.World.WhyCannotPayClean(one.NextPrice) is { } problem) return problem;
            string stage = Works.Label(one.NextStage);
            me.World.PayClean(one.NextPrice, $"Chantier : {stage.ToLowerInvariant()}");
            AddOrder(me, new PropertyOrder { Kind = OrderKind.Stage, PropertyId = one.Id, Value = (int)one.NextStage, Amount = one.NextPrice });
            player.Notify($"C'est parti pour l'étape « {stage} ».");
            return "";
        }

        string RepairProperty(Player player, Holding holding)
        {
            Account me = player.Account;
            int price = holding.Property.RepairPrice;
            if (price == 0) return holding.Property.IsFinished ? "Rien à réparer" : "Finis d'abord le chantier";
            if (me.World.WhyCannotPayClean(price) is { } problem) return problem;
            me.World.PayClean(price, $"Réparations, {CommuneName(holding.Property.CommuneId)}");
            AddOrder(me, new PropertyOrder { Kind = OrderKind.Repair, PropertyId = holding.Id, Amount = price });
            player.Notify("Remis à neuf.");
            return "";
        }

        // ---------------------------------------------------------------- Vendre et acheter

        string SellProperty(Holding holding)
        {
            if (holding.Property.IsLivedIn) return LivingText;
            int price = holding.Property.Resale;
            string name = NameOf(holding.Property);
            EmptyTill(holding);
            Pay(holding.OwnerId, price, $"Vente : {name}", $"Vendu à l'agence ({name}) : {Francs.Of(price)} arrivent sur La Vague.");
            Forget(holding, true);
            return "";
        }

        string OfferProperty(Player player, Holding holding, int price)
        {
            Property one = holding.Property;
            if (price == 0)
            {
                if (one.SalePrice == 0) return "Il n'était pas à vendre";
                player.Notify("Annonce retirée.");
            }
            else
            {
                if (one.IsLivedIn) return LivingText;
                long least = (long)one.Paid * Realty.MinSale / 100, most = Math.Min(2000000000L, (long)one.Paid * Realty.MaxSale / 100);
                if (price < least || price > most) return $"Le prix va de {Francs.Of(least)} à {Francs.Of(most)}";
                player.Notify($"À vendre : {Francs.Of(price)}.");
            }
            one.SalePrice = price;
            isPropertyDirty = true;
            return "";
        }

        /// <summary>L'annonce telle que ce joueur la voit, ou null : elle a disparu, ou un blocage les sépare et on ne le dit pas.</summary>
        Holding Reach(Account me, string id) => HoldingOf(id) is { } holding && (holding.OwnerId == me.Id || Reachable(me, holding.OwnerId) != null) ? holding : null;

        /// <summary>Un locataire qui l'a bloqué, ou qu'il a bloqué, ne change pas de propriétaire sans le vouloir. On ne dit pas pourquoi.</summary>
        string WhyCannotBuy(Account me, Holding holding) => holding.OwnerId == me.Id ? "C'est déjà à toi" : holding.Property.Units.Exists(unit => unit.IsPlayer && unit.TenantId != me.Id && Reachable(me, unit.TenantId) == null) ? "Vente impossible pour le moment" : tenants.GetValueOrDefault(me.Id) == holding ? "Tu en es locataire : quitte d'abord ce logement"
            : (holding.Property.Kind is { IsHouse: true } ? WhyNoMoreHouse(me) : null) ?? WhyCannotOwn(me, holding.Property.SalePrice);

        string BuyProperty(Player player, string id, int price)
        {
            Account me = player.Account;
            Holding holding = Reach(me, id);
            if (holding == null || holding.OwnerId != me.Id && holding.Property.SalePrice == 0) return GoneText;
            if (holding.OwnerId != me.Id && holding.Property.SalePrice != price) return ChangedText;
            if (WhyCannotBuy(me, holding) is { } problem) return problem;
            me.World.PayClean(price, $"Achat : {NameOf(holding.Property)}");
            AddOrder(me, new PropertyOrder { Kind = OrderKind.Purchase, PropertyId = id, Text = holding.OwnerId, Amount = price });
            player.Notify($"C'est à toi : {NameOf(holding.Property)}.");
            return "";
        }

        // ---------------------------------------------------------------- Louer

        string SetAsk(Player player, Holding holding, int asked)
        {
            Property one = holding.Property;
            if (!one.IsFinished) return "Finis d'abord le chantier";
            if (one.IsLivedIn) return LivingText;
            if (asked != 0 && !Realty.IsAskAllowed(asked, one.UsualAsk)) return $"Le prix va de {Francs.Of((long)one.UsualAsk * Realty.MinAsk / 100)} à {Francs.Of((long)one.UsualAsk * Realty.MaxAsk / 100)}";
            one.Ask = asked;
            isPropertyDirty = true;
            player.Notify(asked == 0 ? one.Kind.IsHotel ? "Ton hôtel est fermé." : "Plus à louer. Les baux en cours continuent."
                : one.Kind.IsHotel ? $"Une nuit : {Francs.Of(asked)}." : $"À louer : {Francs.Of(asked)} par mois. Les baux en cours gardent leur loyer.");
            return "";
        }

        string SetDeposit(Holding holding, int months)
        {
            if (holding.IsHotel) return "Pas de caution dans un hôtel";
            if (months < 0 || months > Realty.MaxDepositMonths) return $"{Realty.MaxDepositMonths} mois de caution au plus";
            holding.Property.DepositMonths = months;
            isPropertyDirty = true;
            return "";
        }

        string WhyCannotRent(Account me, Holding holding) => holding.OwnerId == me.Id ? "C'est à toi" : tenants.GetValueOrDefault(me.Id) == holding ? "Tu habites déjà là"
            : holding.Property.Units.TrueForAll(unit => unit.IsTaken) ? "Plus de logement libre" : me.World.WhyCannotRentFrom(Realty.FirstRent(holding.Property.Ask, me.World.Clock) + holding.Property.Ask * holding.Property.DepositMonths);

        /// <param name="text">Le bien, puis les mois de caution que le joueur a lus : « bien|2 ».</param>
        string RentUnit(Player player, string text, int rent)
        {
            string[] parts = text.Split('|');
            string id = parts[0];
            Account me = player.Account;
            Holding holding = Reach(me, id);
            if (holding == null || holding.IsHotel || !holding.IsOpen) return GoneText;
            Property one = holding.Property;
            if ((one.Ask != rent || parts.Length != 2 || !int.TryParse(parts[1], out int months) || months != one.DepositMonths) && holding.OwnerId != me.Id) return ChangedText;
            if (WhyCannotRent(me, holding) is { } problem) return problem;
            int deposit = rent * one.DepositMonths, first = Realty.FirstRent(rent, me.World.Clock);
            me.World.RentFrom(id, me.World.City.Find(one.CommuneId), one.Kind.UnitType, rent, deposit, first);
            AddOrder(me, new PropertyOrder { Kind = OrderKind.Lease, PropertyId = id, Value = deposit, Amount = rent, First = first });
            SyncLots(me);
            TellFriends(player);
            return "";
        }

        /// <summary>Un mois de préavis, d'un côté comme de l'autre ; le premier qui l'a demandé fixe le jour.</summary>
        string GiveNotice(Tenancy unit)
        {
            if (unit.EndDay > 0) return "Le départ est déjà prévu";
            unit.EndDay = Today + Realty.DaysPerMonth;
            isPropertyDirty = true;
            return "";
        }

        string LeaveUnit(Player player, string id)
        {
            Account me = player.Account;
            if (!tenants.TryGetValue(me.Id, out Holding holding) || holding.Id != id) return "Tu n'es pas locataire ici";
            string problem = GiveNotice(holding.Property.Units.Find(unit => unit.TenantId == me.Id));
            if (problem.Length > 0) return problem;
            toShow.Add(holding.OwnerId);
            player.Notify($"C'est noté : tu pars {NoticeText}. Cherche un autre logement d'ici là.");
            if (store.Find(holding.OwnerId) is { } owner) TellSafely(owner, $"{me.Name} quitte ton logement à {CommuneName(holding.Property.CommuneId)} {NoticeText}.");
            return "";
        }

        string EndLease(Player player, Holding holding, int rank)
        {
            List<Tenancy> units = holding.Property.Units;
            if (rank < 0 || rank >= units.Count || !units[rank].IsTaken) return "Personne n'habite ce logement";
            Tenancy unit = units[rank];
            string problem = GiveNotice(unit);
            if (problem.Length > 0) return problem;
            player.Notify($"{unit.Name} partira {NoticeText}.");
            if (!unit.IsPlayer) return "";
            toShow.Add(unit.TenantId);
            if (store.Find(unit.TenantId) is { } tenant) TellSafely(tenant, $"{player.Account.Name} met fin à ton bail {NoticeText}. Cherche un autre logement d'ici là.");
            return "";
        }

        string CollectRent(Player player, Holding holding)
        {
            int amount = holding.Property.Till;
            if (amount == 0) return "La caisse est vide";
            EmptyTill(holding);
            player.Notify($"{Francs.Of(amount)} arrivent sur La Vague.");
            return "";
        }

        string LiveInProperty(Player player, Holding holding)
        {
            Property one = holding.Property;
            World world = player.Account.World;
            if (one.Kind is not { IsHouse: true }) return "On n'habite que sa propre maison";
            if (!one.IsFinished) return "La maison n'est pas finie";
            if (one.IsLivedIn) return "Tu y habites déjà";
            if (one.Taken > 0) return "Quelqu'un y habite : attends la fin de son bail";
            if (world.WhyCannotLiveIn() is { } problem) return problem;
            world.LiveIn(one.Id, world.City.Find(one.CommuneId), one.Kind.UnitType);
            moved.Add(player.Account.Id);
            SyncLots(player.Account);
            TellFriends(player);
            return "";
        }

        // ---------------------------------------------------------------- Hôtel

        string UpgradeHotel(Player player, Holding holding)
        {
            Account me = player.Account;
            Property one = holding.Property;
            if (!holding.IsHotel || !one.IsFinished) return "Il te faut un hôtel fini";
            if (IsSamePress(me.Id, holding.Id)) return "";
            int price = one.LevelPrice;
            if (price == 0) return "Ton hôtel a déjà le meilleur équipement";
            if (me.World.WhyCannotPayClean(price) is { } problem) return problem;
            pressed[me.Id] = (holding.Id, Now);
            me.World.PayClean(price, $"Équipement, {NameOf(one)}");
            AddOrder(me, new PropertyOrder { Kind = OrderKind.Level, PropertyId = one.Id, Value = one.Level + 1, Amount = price });
            player.Notify($"Équipement de ton hôtel : {Realty.Levels[one.Level + 1].ToLowerInvariant()}.");
            return "";
        }

        string SetHotelStaff(Holding holding, int staff)
        {
            if (!holding.IsHotel) return "Ce n'est pas un hôtel";
            if (staff < Realty.MinStaff || staff > Realty.FullStaff) return $"Un hôtel emploie de {Realty.MinStaff} à {Realty.FullStaff} personnes";
            holding.Property.Staff = staff;
            isPropertyDirty = true;
            return "";
        }

        string WhyCannotSleep(Account me, Holding holding, int nights) => holding.OwnerId == me.Id ? "C'est ton hôtel" : nights < 1 || nights > Realty.MaxNights ? $"{Realty.MaxNights} nuits au plus"
            : holding.FreeRooms == 0 ? "L'hôtel est plein ce soir" : me.World.WhyCannotSleepAt(Realty.StayPrice(holding.Property.Ask, nights));

        string BookHotel(Player player, string text, int nights)
        {
            Account me = player.Account;
            string[] parts = text.Split('|');
            Holding holding = parts.Length == 2 ? Reach(me, parts[0]) : null;
            if (holding == null || !holding.IsHotel || !holding.IsOpen) return GoneText;
            Property one = holding.Property;
            if (one.Ask.ToString(CultureInfo.InvariantCulture) != parts[1]) return ChangedText;
            if (WhyCannotSleep(me, holding, nights) is { } problem) return problem;
            int price = Realty.StayPrice(one.Ask, nights);
            me.World.SleepAt(one.Id, me.World.City.Find(one.CommuneId), nights, price);
            AddOrder(me, new PropertyOrder { Kind = OrderKind.Nights, PropertyId = one.Id, Value = nights, Amount = price });
            TellFriends(player);
            return "";
        }

        /// <summary>L'hôtel que ce joueur peut encore noter, ou null. Un avis par mois, et jamais sur son propre hôtel.</summary>
        Holding ToRate(Account me) => me.ToRate.Length > 0 && HoldingOf(me.ToRate) is { } holding && holding.OwnerId != me.Id
            && !(holding.Raters.TryGetValue(me.Id, out int month) && month == Holding.MonthOf(Today)) ? holding : null;

        string RateHotel(Player player, string id, int stars)
        {
            Account me = player.Account;
            Holding holding = ToRate(me);
            if (stars < 1 || stars > 5) return "Donne de 1 à 5 étoiles";
            if (holding == null || holding.Id != id) return "Tu ne peux pas noter cet hôtel";
            holding.Raters[me.Id] = Holding.MonthOf(Today);
            holding.Property.StarSum += stars;
            holding.Property.StarCount++;
            isPropertyDirty = true;
            me.ToRate = "";
            toShow.Add(holding.OwnerId);
            player.Notify("Merci pour ton avis.");
            return "";
        }

        // ---------------------------------------------------------------- Ce que le téléphone reçoit

        void SendProperties(Player player)
        {
            if (player == null || !player.IsConnected) return;
            Account me = player.Account;
            Holding toRate = ToRate(me);
            var book = new PropertyBook { Mine = HoldingsOf(me.Id).Select(holding => holding.Property).ToList(), Count = CountOf(me) };
            if (tenants.TryGetValue(me.Id, out Holding home))
            {
                book.LeaseId = home.Id;
                book.Lease = home.Property.Units.Find(unit => unit.TenantId == me.Id);
                book.LandlordName = store.Find(home.OwnerId)?.Name ?? "";
            }
            if (toRate != null)
            {
                book.ToRateId = toRate.Id;
                book.ToRateName = Reachable(me, toRate.OwnerId) is { } owner ? $"Hôtel de {owner.Name}" : NameOf(toRate.Property);
            }
            var packet = new PacketWriter(ServerMessage.Properties);
            book.Write(packet);
            player.Send(packet);
        }

        /// <summary>Met à jour les téléphones et les rues que quelque chose a changés.</summary>
        void ShowProperties()
        {
            foreach (string id in toShow) SendProperties(players.GetValueOrDefault(id));
            toShow.Clear();
            foreach (string communeId in streetsToShow)
                if (districts.TryGetValue(communeId, out District district)) SyncBuildings(district);
            streetsToShow.Clear();
        }

        void SendMarket(Player player, string placeId)
        {
            Account me = player.Account;
            string communeId = Area.ParentId(placeId);
            if (Abidjan.City.Find(communeId) == null) return;
            if (!IsUnder(markets, me.Id, MarketsPerWindow))
            {
                player.Notify("Doucement, attends un peu.");
                return;
            }
            var here = PropertiesNow.Holdings.Where(holding => holding.Property.CommuneId == communeId).ToList();
            var found = new List<Listing>();
            void Add(ListingKind kind, IEnumerable<Holding> choices, Func<Holding, int> price, Func<Holding, int> free, Func<Holding, string> problem)
            {
                // Du moins cher au plus cher. Le compte d'un propriétaire ne se lit que pour les annonces qui seront montrées.
                foreach (Holding holding in choices.OrderBy(price).ThenBy(one => one.Number).Where(one => Reach(me, one.Id) != null).Take(Listing.Most))
                {
                    Property one = holding.Property;
                    found.Add(new Listing
                    {
                        Kind = kind, PropertyId = one.Id, CommuneId = communeId, KindId = one.KindId, OwnerName = store.Find(holding.OwnerId)?.Name ?? "", Look = one.Look, Stage = (byte)one.Stage, Size = one.Size, Price = price(holding),
                        DepositMonths = one.DepositMonths, Free = free(holding), Condition = one.Condition, Stars = holding.IsHotel ? one.Stars : 0, IsMine = holding.OwnerId == me.Id, Problem = problem(holding) ?? ""
                    });
                }
            }
            int FreeIn(Holding one) => one.IsHotel ? one.FreeRooms : one.Property.Units.Count - one.Property.Taken;
            Add(ListingKind.Rent, here.Where(one => !one.IsHotel && one.IsOpen && FreeIn(one) > 0), one => one.Property.Ask, FreeIn, one => WhyCannotRent(me, one));
            Add(ListingKind.Sale, here.Where(one => one.Property.SalePrice > 0), one => one.Property.SalePrice, FreeIn, one => WhyCannotBuy(me, one));
            Add(ListingKind.Hotel, here.Where(one => one.IsHotel && one.IsOpen), one => one.Property.Ask, FreeIn, one => WhyCannotSleep(me, one, 1));
            var packet = new PacketWriter(ServerMessage.Market).Add(communeId).Add((byte)found.Count);
            foreach (Listing listing in found) listing.Write(packet);
            player.Send(packet);
        }

        // ---------------------------------------------------------------- Dans la rue

        static string ShownAs(Holding holding) => $"{holding.Id} {holding.OwnerId} {holding.Property.KindId} {holding.Property.Look} {holding.Property.Stage}";

        /// <summary>
        /// Pose dans la rue centrale les plus grands immeubles de la commune, propriétaire présent ou non, chacun toujours à la même place.
        /// Il reste au moins une grande parcelle pour les maisons de luxe : une commune qui n'en a pas ne montre donc aucun immeuble.
        /// </summary>
        void SyncBuildings(District district)
        {
            string communeId = district.Commune.Id;
            List<Holding> built = PropertiesNow.Holdings.Where(holding => holding.Property.CommuneId == communeId && holding.Property.Kind is { Models: { Length: > 0 } }).ToList();
            if (built.Count == 0 && district.Buildings.Count == 0) return;
            IReadOnlyList<Plot> plots = Plots.Of(StreetMap.Of(communeId));
            int first = Plots.CommonCount(StreetMap.Of(communeId)), most = Math.Max(0, Math.Min(StreetBuildings, plots.Count - first - 1));
            var wanted = new Dictionary<int, Holding>();
            List<Holding> chosen = built.OrderByDescending(holding => holding.Property.Kind.WorksPrice).ThenBy(holding => holding.Number).Take(most).ToList();
            foreach (Holding holding in chosen)
                if (holding.Plot < first || holding.Plot >= plots.Count || !wanted.TryAdd(holding.Plot, holding)) holding.Plot = -1;
            foreach (Holding holding in chosen)
            {
                if (holding.Plot >= 0) continue;
                holding.Plot = Enumerable.Range(first, plots.Count - first).First(plot => !wanted.ContainsKey(plot));
                wanted.Add(holding.Plot, holding);
                isPropertyDirty = true;
            }
            foreach (Holding holding in built.Except(chosen)) holding.Plot = -1;

            foreach (int plot in district.Buildings.Keys.Where(plot => !wanted.ContainsKey(plot)).ToList())
            {
                district.Buildings.Remove(plot);
                foreach (Instance street in district.Instances) SendAll(street, EmptyPlot(plot));
            }
            foreach (KeyValuePair<int, Holding> place in wanted)
            {
                if (!district.Buildings.TryGetValue(place.Key, out StreetBuilding building)) building = MakeRoom(district, place.Key, plots[place.Key].Covers);
                building.Holding = place.Value;
                if (building.Shown == ShownAs(place.Value)) continue;
                building.Shown = ShownAs(place.Value);
                foreach (Player viewer in district.Instances.SelectMany(street => street.Players)) SendBuilding(viewer, place.Key, place.Value);
            }
        }

        /// <summary>Les maisons et les commerces qui étaient là se retrouvent un peu plus loin.</summary>
        StreetBuilding MakeRoom(District district, int plot, int[] covers)
        {
            var building = new StreetBuilding();
            district.Buildings.Add(plot, building);
            foreach (Instance street in district.Instances)
            {
                var houses = new List<Player>();
                var shops = new List<StreetShop>();
                foreach (int taken in covers.Append(plot))
                {
                    if (street.Houses.TryGetValue(taken, out Player owner))
                    {
                        HideHouse(owner);
                        houses.Add(owner);
                    }
                    if (!street.Shops.Remove(taken, out StreetShop shop)) continue;
                    shops.Add(shop);
                    SendAll(street, EmptyPlot(taken));
                }
                foreach (StreetShop shop in shops)
                    if (shop.Firm != null)
                    {
                        shop.Firm.Streets.Remove(street);
                        PlaceFirm(shop.Firm, street);
                    }
                    else if (shop.Owner.Account.World?.Businesses.Find(shop.KindId) is { } business) PlaceShop(shop.Owner, business, street);
                foreach (Player owner in houses)
                {
                    TakePlot(owner, street, district.Commune);
                    ShowHouse(owner);
                }
            }
            return building;
        }

        void SendBuilding(Player viewer, int plot, Holding holding)
        {
            // Entre deux joueurs dont l'un a bloqué l'autre, le bâtiment reste, mais on ne dit pas à qui il est.
            Account owner = holding.OwnerId == viewer.Account.Id ? viewer.Account : Reachable(viewer.Account, holding.OwnerId);
            viewer.Send(new PacketWriter(ServerMessage.Facade).Add(new Facade
            {
                Plot = plot, Id = owner?.Id ?? Facade.Someone, Name = owner?.Name ?? "Voisin", BuildingId = holding.Property.KindId, PropertyId = owner != null ? holding.Id : "", Look = holding.Property.Look, Stage = holding.Property.Stage
            }));
        }

        /// <summary>Tous les immeubles de la rue, pour celui qui arrive, ou après un blocage.</summary>
        void SendBuildings(Player viewer)
        {
            if (viewer?.Instance == null) return;
            foreach (KeyValuePair<int, StreetBuilding> building in viewer.District.Buildings) SendBuilding(viewer, building.Key, building.Value.Holding);
        }
    }
}
