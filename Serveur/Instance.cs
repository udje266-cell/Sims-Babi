using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Un exemplaire d'un quartier, partagé par une trentaine de joueurs.</summary>
    public sealed class Instance
    {
        public int Number;
        public readonly List<Player> Players = new List<Player>();
        public readonly List<Officer> Officers = new List<Officer>();
        public readonly List<Inmate> Inmates = new List<Inmate>();
        public readonly List<RemotePlayer> Clerks = new List<RemotePlayer>();
        public long NextPolice, NextClerk, NextTraffic;

        public readonly List<Car> Cars = new List<Car>();

        /// <summary>Chauffeurs et clients gérés par le jeu.</summary>
        public readonly List<Npc> Npcs = new List<Npc>();

        /// <summary>Maisons montrées, par parcelle (Plots.Of). Leur habitant peut être rentré chez lui.</summary>
        public readonly Dictionary<int, Player> Houses = new Dictionary<int, Player>();

        /// <summary>Commerces des joueurs, sur les mêmes parcelles que les maisons.</summary>
        public readonly Dictionary<int, StreetShop> Shops = new Dictionary<int, StreetShop>();

        /// <summary>Immeubles et hôtels des joueurs, sur les grandes parcelles : les mêmes dans tous les exemplaires de la rue.</summary>
        public Dictionary<int, StreetBuilding> Buildings = new Dictionary<int, StreetBuilding>();
    }

    /// <summary>
    /// Répartit les joueurs d'un quartier : d'abord avec leurs amis, sinon dans l'exemplaire le plus animé.
    /// </summary>
    public sealed class District
    {
        /// <summary>Au-delà de Capacity, les places restantes sont gardées pour rejoindre un ami.</summary>
        public const int Capacity = 30, CapacityForFriends = 36;

        public readonly List<Instance> Instances = new List<Instance>();
        public readonly Dictionary<int, StreetBuilding> Buildings = new Dictionary<int, StreetBuilding>();

        /// <summary>Une commune, un quartier ou une cité.</summary>
        public Commune Commune { get; }
        public Area Area => Commune as Area;

        /// <summary>La tranche d'une cité, ou l'îlot d'un quartier.</summary>
        public int Block { get; }

        public District(Commune commune, int block = 1)
        {
            Commune = commune;
            Block = block;
        }

        public string NameOf(Instance instance) => Area != null ? Area.StreetName(Block) : $"{Commune.Name} {instance.Number}";

        public Instance Choose(Account account)
        {
            Instance best = null;
            int bestFriends = 0;
            foreach (Instance instance in Instances)
            {
                int friends = instance.Players.Count(p => account.Friends.Contains(p.Account.Id));
                if (friends <= bestFriends || instance.Players.Count >= CapacityForFriends) continue;
                best = instance;
                bestFriends = friends;
            }
            if (best != null) return best;
            List<Instance> open = Instances.Where(i => i.Players.Count < Capacity).ToList();
            // Deux joueurs peuvent avoir choisi la même maison : chacun va plutôt là où sa place est libre.
            return open.Where(i => !HasNeighbourAt(i, account)).MaxBy(i => i.Players.Count) ?? open.MaxBy(i => i.Players.Count) ?? Open();
        }

        bool HasNeighbourAt(Instance instance, Account account)
        {
            int plot = account.World?.HomePlot ?? -1;
            return plot >= 0 && account.World.Commune == Commune && instance.Houses.TryGetValue(plot, out Player there) && there.Account != account && there.Account.World.HomePlot == plot;
        }

        Instance Open()
        {
            int number = 1;
            while (Instances.Exists(i => i.Number == number)) number++;
            var instance = new Instance { Number = number, Buildings = Buildings };
            Instances.Add(instance);
            return instance;
        }

        public void Leave(Instance instance, Player player)
        {
            instance.Players.Remove(player);
            if (instance.Players.Count == 0) Instances.Remove(instance);
        }
    }
}
