using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les habitants ordinaires de la rue : on leur parle, on devient ami, puis on entre chez eux. Leur maison n'existe que tant que quelqu'un y est.
    /// Et les maisons vides de la rue, à vendre ou à louer sur place.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Les maisons ouvertes en ce moment, par habitant. Elles ne sont jamais enregistrées.</summary>
        readonly Dictionary<string, Player> citizenHomes = new Dictionary<string, Player>();

        static float HourNow(World world) => world.Clock.HourOfDay;

        /// <summary>L'habitant à qui ce joueur peut parler d'ici, ou null.</summary>
        Citizen NearCitizen(Player player, string id)
        {
            if (player.Instance == null || player.Car != null || Citizens.Find(player.District.Commune.Id, id) is not { } citizen) return null;
            player.Walk.At(Now, out MapPoint mine, out _);
            return Citizens.CanTalk(player.District.Commune, citizen, Now, HourNow(player.Account.World), mine) ? citizen : null;
        }

        void SayToCitizen(Player player, string id, Topic topic)
        {
            if (topic == null || !Citizens.Is(id)) return;
            World world = player.Account.World;
            bool isVisiting = player.Host != null && player.Host.Account.Id == id;
            if (!isVisiting)
            {
                if (player.Instance == null || Citizens.Find(player.District.Commune.Id, id) is not { } citizen) return;
                if (NearCitizen(player, id) == null)
                {
                    player.Notify($"{citizen.Person.Name} est déjà loin.");
                    return;
                }
                if (player.IsChased)
                {
                    player.Notify("La police te suit : ce n'est pas le moment.");
                    return;
                }
            }
            world.Neighbours.SayOutside(world.Neighbours.Encounter(id), topic);
            // Chez lui, les deux se rejoignent et discutent.
            if (isVisiting && BodyOf(player)?.State == SimState.Idle) TalkTo(player, id);
        }

        void VisitCitizen(Player player, string id)
        {
            World world = player.Account.World;
            if (player.Instance == null || Citizens.Find(player.District.Commune.Id, id) is not { } citizen) return;
            Neighbour person = citizen.Person;
            float hour = HourNow(world);
            citizenHomes.TryGetValue(id, out Player host);
            string problem = player.IsChased ? "Pas maintenant : la police te suit"
                : citizen.Home == null ? $"{person.Name} n'habite pas ici"
                : !(world.Neighbours.Find(id) is { } bond) || bond.Level < BondLevel.Friend ? $"Deviens d'abord ami avec {person.Name}"
                : world.Neighbours.IsUpset(bond) ? $"{person.Name} est encore fâché{(person.IsWoman ? "e" : "")}"
                : hour < Citizens.OpensAt || hour >= Citizens.ClosesAt ? $"{person.Name} dort à cette heure-ci"
                : NearCitizen(player, id) == null ? $"{person.Name} est trop loin"
                : host != null && (host.Account.World.WhyCannotVisit() != null || Housemates(host).Exists(other => !CanSee(player, other))) ? $"Il y a déjà trop de monde chez {person.Name}" : null;
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }
            Commune street = player.District.Commune;
            int block = player.District.Block;
            if (host == null) citizenHomes[id] = host = OpenHome(citizen, street, world.Clock.TotalMinutes);
            Leave(player);
            player.Host = host;
            player.HostCommune = street;
            player.HostBlock = block;
            player.HostDoor = citizen.Home.Door;
            world.SetOutside(true);
            host.Account.World.Welcome(player.Account.Id, player.Account.Name, player.Account.Look, world);
            player.SentHome = player.SentPoses = -1;
            SendPlace(player);
            SendLife(player);
            player.Notify($"{person.Name} t'ouvre sa porte.");
        }

        static Player OpenHome(Citizen citizen, Commune street, double now)
        {
            World home = World.HomeOf(citizen, World.ParentOf(street), now);
            return new Player { Account = new Account { Id = citizen.Person.Id, Name = citizen.Person.FullName, Look = new PlayerLook(), World = home }, HostCommune = street };
        }

        /// <summary>Fait vivre les maisons ouvertes ; vides, elles se ferment. Le soir, l'habitant raccompagne tout le monde.</summary>
        void TickCitizens(double gameTime)
        {
            foreach (KeyValuePair<string, Player> home in citizenHomes.ToArray())
            {
                World world = home.Value.Account.World;
                world.AdvanceTo(gameTime, false);
                List<Player> visitors = VisitorsOf(home.Value).ToList();
                float hour = HourNow(world);
                if (hour < Citizens.OpensAt || hour >= Citizens.ClosesAt)
                {
                    foreach (Player visitor in visitors) PutOutside(visitor, $"Il se fait tard : {Citizens.Person(home.Key).Name} te raccompagne à la porte.");
                    visitors.Clear();
                }
                if (visitors.Count == 0) citizenHomes.Remove(home.Key);
            }
        }

        // ---------------------------------------------------------------- À vendre, à louer

        /// <summary>Devant le panneau : le logement devient celui du joueur, à cette place précise.</summary>
        void TakeDwelling(Player player, string communeId, int value)
        {
            if (player.Instance == null || player.Car != null || player.District.Commune.Id != communeId || value < 0) return;
            int plot = value / 2;
            Commune commune = player.District.Commune;
            Dwelling dwelling = Citizens.VacantAt(communeId, plot);
            if (dwelling == null) return;
            player.Walk.At(Now, out MapPoint mine, out _);
            string problem = StreetMap.Distance(mine, dwelling.Door) > Citizens.DoorMeters ? "Approche-toi de la maison"
                : player.IsChased ? "Pas maintenant : la police te suit"
                : IsPlotTaken(player, plot) ? "Quelqu'un vient de prendre cette maison" : null;
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }
            if (!player.Account.World.TakeDwelling(commune, dwelling, value % 2 == 1)) return;
            HideHouse(player);
            ShowHouse(player);
            Save(player.Account);
            TellFriends(player);
        }

        static bool IsPlotTaken(Player player, int plot)
        {
            Instance street = player.Instance;
            return street.Houses.TryGetValue(plot, out Player tenant) && tenant != player || street.Shops.ContainsKey(plot) || IsCovered(street, StreetMap.Of(player.District.Commune.Id), plot);
        }
    }
}
