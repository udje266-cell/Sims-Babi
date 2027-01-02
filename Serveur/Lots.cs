using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les adresses des quartiers et des cités : une même adresse peut avoir plusieurs propriétaires (demandé le 2 janvier 2027) : personne ne prive un autre de la maison qu'il veut.
    /// Chacun y voit la sienne ; sinon celle d'un ami, sinon celle du premier arrivé.
    /// Le registre se déduit des comptes, il n'est donc écrit nulle part ailleurs. Les maisons restent visibles quand leur propriétaire n'est pas là.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Adresses libres envoyées par quartier : un paquet reste petit, même si beaucoup de voisins sont partis.</summary>
        const int ShownLots = 60;
        const float SignMeters = 6f;

        sealed class Owned
        {
            public Lot Lot;
            public string OwnerId;

            /// <summary>Un terrain ou un chantier, pas encore un logement.</summary>
            public bool IsSite;

            /// <summary>Version de la maison, ou étape du chantier, montrée aux voisins.</summary>
            public int Version;
            public Facade Facade;
        }

        /// <summary>Par Lot.Id, du premier propriétaire au dernier.</summary>
        readonly Dictionary<string, List<Owned>> lots = new Dictionary<string, List<Owned>>();

        Owned OwnedBy(string lotId, string ownerId) => lots.TryGetValue(lotId, out List<Owned> owners) ? owners.Find(owned => owned.OwnerId == ownerId) : null;

        void AddOwned(Owned owned)
        {
            if (!lots.TryGetValue(owned.Lot.Id, out List<Owned> owners)) lots.Add(owned.Lot.Id, owners = new List<Owned>());
            owners.Add(owned);
        }

        void LoadLots(Account account)
        {
            if (account.Life == null) return;
            Claim(account.Id, Lot.Parse(Abidjan.City, account.Life.homeLot), false, 0);
            Claim(account.Id, Lot.Parse(Abidjan.City, account.Life.siteLot), true, account.Life.siteStage);
        }

        void Claim(string ownerId, Lot lot, bool isSite, int version)
        {
            if (lot != null && OwnedBy(lot.Id, ownerId) == null) AddOwned(new Owned { Lot = lot, OwnerId = ownerId, IsSite = isSite, Version = version });
        }

        AreaSales SalesOf(Area area)
        {
            int last = 0;
            foreach (List<Owned> owners in lots.Values)
                if (owners[0].Lot.Area == area) last = Math.Max(last, owners[0].Lot.Block);
            return AreaSales.Of(area, lot => lots.ContainsKey(lot.Id), last);
        }

        /// <summary>Ce que ce joueur peut acheter : toutes les adresses des tranches ouvertes, sauf la sienne. Un voisin qui habite là n'empêche rien.</summary>
        AreaSales SalesFor(Area area, string playerId)
        {
            AreaSales open = SalesOf(area);
            var sales = new AreaSales { AreaId = area.Id, Blocks = open.Blocks };
            for (int block = 1; block <= open.Blocks; block++)
                for (int number = 1; number <= area.Lots.Count; number++)
                {
                    var lot = new Lot(area, block, number);
                    if (OwnedBy(lot.Id, playerId) == null) sales.Free.Add(lot);
                }
            return sales;
        }

        /// <summary>Tout ce qui se vend dans les quartiers et les cités d'une commune.</summary>
        void SendLots(Player player, string placeId)
        {
            string communeId = Area.ParentId(placeId);
            var sales = Abidjan.City.Areas.Where(area => area.Parent.Id == communeId && !area.IsCenter).Select(area => SalesFor(area, player.Account.Id)).ToList();
            if (sales.Count == 0) return;
            foreach (AreaSales sale in sales)
                if (sale.Free.Count > ShownLots) sale.Free.RemoveRange(ShownLots, sale.Free.Count - ShownLots);
            player.Send(new PacketWriter(ServerMessage.Lots).Add(communeId).Add(sales));
        }

        /// <summary>Depuis UrImmobilier, ou devant le panneau « À vendre », sans téléphone.</summary>
        void BuyLot(Player player, string id, HousingType type, bool isFurnished)
        {
            World world = player.Account.World;
            Lot lot = Lot.Parse(world.City, id);
            if (lot == null) return;
            bool isThere = player.Instance != null && player.District.Area == lot.Area && player.District.Block == lot.Block
                && StreetMap.Distance(PlaceOf(player.Walk), Plots.Of(StreetMap.Of(lot.Area.Id))[lot.Number - 1].Door) <= SignMeters;
            if (!isThere && (!world.Phone.HasSim || !world.Phone.UseApp())) return;
            if (OwnedBy(lot.Id, player.Account.Id) != null) player.Notify("Cette adresse est déjà à toi.");
            else if (lot.Block > SalesOf(lot.Area).Blocks) player.Notify("Cette tranche n'est pas encore ouverte.");
            else if ((lot.IsLand ? !world.HasSite : !OwnsHome(world)) && WhyTooMany(player.Account) is { } tooMany) player.Notify(tooMany + ".");
            else
            {
                Commune commune = lot.Area.Parent;
                if (lot.IsLand) world.BuyLand(commune, type, lot);
                else world.BuyHome(commune, lot.Type.Value, isFurnished, lot);
                SyncLots(player.Account);
                TellFriends(player);
            }
            SendLots(player, lot.Area.Id);
        }

        /// <summary>Met le registre à jour d'après la vie du joueur, et montre ce qui a changé dans les rues concernées.</summary>
        void SyncLots(Account account)
        {
            World world = account.World;
            Lot home = world.HomeLot, site = world.SiteLot;
            if (home == null && site == null && !lots.Values.Any(owners => owners.Exists(owned => owned.OwnerId == account.Id))) return;
            foreach (Owned gone in lots.Values.SelectMany(owners => owners).Where(owned => owned.OwnerId == account.Id && !owned.Lot.Equals(owned.IsSite ? site : home)).ToArray())
            {
                lots[gone.Lot.Id].Remove(gone);
                if (lots[gone.Lot.Id].Count == 0) lots.Remove(gone.Lot.Id);
                foreach (Player neighbour in PeopleOf(gone.Lot)) SendLotHouse(neighbour, gone.Lot);
            }
            Show(account, home, false, world.HomeVersion);
            Show(account, site, true, (int)world.SiteStage);
        }

        void Show(Account account, Lot lot, bool isSite, int version)
        {
            if (lot == null) return;
            Owned owned = OwnedBy(lot.Id, account.Id);
            if (owned == null) AddOwned(owned = new Owned { Lot = lot, OwnerId = account.Id, IsSite = isSite, Version = version });
            else if (owned.IsSite == isSite && owned.Version == version && owned.Facade != null) return;
            owned.IsSite = isSite;
            owned.Version = version;
            owned.Facade = null;
            foreach (Player neighbour in PeopleOf(lot)) SendLotHouse(neighbour, lot);
        }

        /// <summary>Les joueurs dans la rue de cette adresse, tous exemplaires compris.</summary>
        List<Player> PeopleOf(Lot lot) => DistrictOf(lot.Area.Id, lot.Block).Instances.SelectMany(instance => instance.Players).ToList();

        void SendLotHouses(Player player)
        {
            District district = player.District;
            foreach (Lot lot in lots.Values.Select(owners => owners[0].Lot).ToArray())
                if (lot.Area == district.Area && lot.Block == district.Block) SendLotHouse(player, lot);
        }

        /// <summary>La maison que ce joueur voit à cette adresse : la sienne, puis celle d'un ami, puis celle du premier arrivé avec qui rien ne va mal.</summary>
        Owned SeenAt(Player viewer, Lot lot)
        {
            if (!lots.TryGetValue(lot.Id, out List<Owned> owners)) return null;
            Account me = viewer.Account;
            return owners.Find(owned => owned.OwnerId == me.Id) ?? owners.Find(owned => me.Friends.Contains(owned.OwnerId)) ?? owners.Find(owned => !me.Blocked.Contains(owned.OwnerId) && !store.Find(owned.OwnerId).Blocked.Contains(me.Id)) ?? owners[0];
        }

        void SendLotHouse(Player viewer, Lot lot)
        {
            Owned owned = SeenAt(viewer, lot);
            if (owned == null)
            {
                viewer.Send(EmptyPlot(lot.Number - 1));
                return;
            }
            Account owner = store.Find(owned.OwnerId);
            Facade facade = owned.Facade ??= Build(owner, owned);
            // Entre deux joueurs dont l'un a bloqué l'autre, l'adresse est prise, mais on ne dit pas par qui.
            if (viewer.Account.Blocked.Contains(owner.Id) || owner.Blocked.Contains(viewer.Account.Id))
                facade = new Facade { Plot = facade.Plot, Id = Facade.Someone, Name = "Voisin", Stage = facade.Stage, House = facade.House };
            viewer.Send(new PacketWriter(ServerMessage.Facade).Add(facade));
        }

        static Facade Build(Account owner, Owned owned)
        {
            World world = owner.World ?? World.Load(Abidjan.City, owner.Life, 0);
            HouseGrid house = owned.IsSite ? World.Plan(world.SiteHousing, Fitting.Empty).Grid : world.MainGrid;
            return new Facade
            {
                Plot = owned.Lot.Number - 1, Id = owner.Id, Name = owner.Name, House = Facade.Of(house), Stage = owned.IsSite ? world.SiteStage : BuildStage.Finished
            };
        }

        // ---------------------------------------------------------------- D'un quartier à l'autre

        /// <summary>Le joueur dit à son GPS dans quelle tranche il va : il y arrivera par la route, sans rien toucher.</summary>
        static void HeadTo(Player player, string id, int block)
        {
            player.HeadedTo = id;
            player.HeadedBlock = block;
        }

        /// <summary>La tranche où l'on entre par la route : celle que l'on a choisie, sinon la sienne, sinon la première.</summary>
        int BlockFor(Player player, string id)
        {
            if (player == null || !(Abidjan.City.FindPlace(id) is Area area) || area.IsCenter) return 1;
            World world = player.Account.World;
            int block = player.HeadedTo == id ? player.HeadedBlock : world.StreetLot != null && world.StreetId == id ? world.StreetBlock : 1;
            return block >= 1 && block <= SalesOf(area).Blocks ? block : 1;
        }

        /// <summary>Tourne vers un quartier sans s'arrêter, devant son panneau.</summary>
        void TurnInto(Player player, string id, int block)
        {
            Car car = player.Car;
            if (car == null && player.Instance != null)
            {
                Turning way = Turnings.To(player.Account.World.City, player.District.Commune.Id, id);
                if (way != null && StreetMap.Distance(way.Post, PlaceOf(player.Walk)) <= Turnings.TurnMeters) GoToArea(player, id, block, true);
                return;
            }
            if (car == null || car.Driver != player) return;
            Turning turning = Turnings.To(player.Account.World.City, car.District.Commune.Id, id);
            if (turning == null || StreetMap.Distance(turning.Place, car.State.Place) > Turnings.TurnMeters + TurnSlack || Math.Abs(car.State.Speed) > Turnings.TurnSpeed + 1f) return;
            GoToArea(player, id, block, true);
        }

        /// <summary>Marge du serveur : la voiture a pu avancer pendant que la demande arrivait.</summary>
        const float TurnSlack = 5f;

        /// <summary>Change de quartier sans quitter la commune : à pied, ou au volant avec ses passagers. C'est gratuit.</summary>
        void GoToArea(Player player, string id, int block, bool isRolling = false)
        {
            World world = player.Account.World;
            Commune place = world.City.FindPlace(id);
            if (place == null || player.Instance == null || !IsOutside(player) || Area.ParentId(id) != Area.ParentId(player.District.Commune.Id)) return;
            if (!(place is Area area)) block = 1;
            else if (area.IsCenter ? block != 1 : block < 1 || block > SalesOf(area).Blocks) return;
            District district = DistrictOf(id, block);
            Car car = player.Car;
            string problem = district == player.District ? "Tu y es déjà" : player.IsChased || car != null && car.Riders.Any(rider => rider != null && rider.IsChased) ? "Pas maintenant : la police te suit"
                : TripOf(player) != null || LineOf(player) != null ? "Termine d'abord ta course, ta ligne ou ta commande en cours"
                : car != null && car.Driver != player ? "C'est le conducteur qui choisit la route" : car != null && !isRolling && Math.Abs(car.State.Speed) > 0.5f ? "Arrête-toi d'abord" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (car != null)
            {
                MoveCar(car, id, Roads.Of(id).ArriveFrom(player.District.Commune.Id, isRolling ? Math.Max(0f, car.State.Speed) : 0f), block);
                return;
            }
            bool isHome = world.StreetLot != null && district == HomeStreetOf(world);
            Leave(player);
            Enter(player, district, district.Choose(player.Account), isHome ? Doors.HomeOf(world, player.Account.Id) : isRolling ? EntryOf(id) : null);
            SendPlace(player);
            SendTrip(player);
            player.Notify(isHome ? "Te voilà devant chez toi." : $"Te voilà ici : {district.NameOf(player.Instance)}.");
        }
    }
}
