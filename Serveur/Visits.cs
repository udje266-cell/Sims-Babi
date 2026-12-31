using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Visites entre amis. L'intérieur d'une maison ne part que vers ceux qui y sont : un inconnu ne reçoit rien.
    /// Un visiteur se sert des meubles, mais toute action qui change la maison reste sur la sienne.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>La maison où se trouve le joueur, la sienne ou celle d'un ami.</summary>
        static World HouseOf(Player player) => player.Host != null ? player.Host.Account.World : player.Account.World;

        /// <summary>Son personnage dans cette maison.</summary>
        static SimAgent BodyOf(Player player) =>
            player.Host != null ? player.Host.Account.World.FindVisitor(player.Account.Id) : player.Account.World.Player;

        void Visit(Player player, string id, bool isInvited = false)
        {
            Account me = player.Account, friend = store.Find(id);
            if (friend == null) return;
            if (!me.Friends.Contains(id))
            {
                player.Notify("Seuls les amis peuvent entrer. Fais d'abord une demande.");
                return;
            }
            Player host = players.GetValueOrDefault(id);
            if (host != null && player.Host == host) return;
            string problem = player.IsChased ? "Pas maintenant : la police te suit"
                : host == null || !host.IsConnected || StaysHome(friend) || !isInvited && friend.ShowsStateTo == Audience.Nobody && friend.World.Household.FlatmateId != me.Id ? $"{friend.Name} n'est pas là, sa porte est fermée"
                : friend.World.WhyCannotVisit(me.Id);
            // Deux joueurs dont l'un a bloqué l'autre ne se retrouvent pas dans la même pièce ; on ne dit pas pourquoi.
            if (problem == null && Housemates(host).Exists(other => !CanSee(player, other))) problem = $"Il y a déjà trop de monde chez {friend.Name}";
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }
            Leave(player);
            player.Host = host;
            player.HostCommune = friend.World.City.FindPlace(friend.World.StreetId);
            player.HostBlock = friend.World.StreetBlock;
            player.HostDoor = null;
            me.World.SetOutside(true);
            friend.World.Welcome(me.Id, me.Name, me.Look, me.World);
            player.SentHome = player.SentPoses = -1;
            SendPlace(player);
            host.Notify($"{me.Name} arrive chez toi.");
        }

        /// <summary>Quitte la maison d'un ami, sans dire où l'on va ensuite.</summary>
        static void LeaveHost(Player player)
        {
            if (player.Host == null) return;
            player.Host.Account.World?.SeeOff(player.Account.Id);
            player.Host = null;
            player.SentHome = player.SentPoses = -1;
        }

        /// <summary>Remet un visiteur dans la rue, devant la maison.</summary>
        void PutOutside(Player player, string reason)
        {
            District district = DistrictOf(player.HostCommune.Id, player.HostBlock);
            LeaveHost(player);
            Enter(player, district, district.Choose(player.Account), player.HostDoor);
            SendPlace(player);
            player.Notify(reason);
        }

        /// <summary>Fin des visites entre deux joueurs qui ne sont plus amis.</summary>
        void EndVisits(Player player, string id)
        {
            Player other = players.GetValueOrDefault(id);
            if (other == null) return;
            if (player.Host == other) PutOutside(player, "La visite est terminée.");
            if (other.Host == player) PutOutside(other, "La visite est terminée.");
        }

        void SeeOff(Player player, string id)
        {
            Player visitor = players.GetValueOrDefault(id);
            if (visitor == null || visitor.Host != player) return;
            PutOutside(visitor, $"{player.Account.Name} te raccompagne à la porte.");
        }

        void SetAccess(Player player, int access)
        {
            player.Account.World.SetAccess((access & 1) != 0, (access & 2) != 0);
            TellFriends(player);
        }

        IEnumerable<Player> VisitorsOf(Player host) => players.Values.Where(player => player.Host == host);

        /// <summary>Les autres joueurs dans la même maison ; l'habitant n'y est pas quand il est sorti.</summary>
        List<Player> Housemates(Player player)
        {
            Player host = player.Host ?? player;
            var mates = VisitorsOf(host).ToList();
            if (host.Instance == null && host.Host == null) mates.Add(host);
            mates.Remove(player);
            return mates;
        }

        void SayAtHome(Player player, string clean, string text)
        {
            PacketWriter packet = new PacketWriter(ServerMessage.HomeChat).Add(player.Account.Name).Add(clean);
            player.Send(packet);
            foreach (Player other in Housemates(player))
            {
                if (!CanSee(player, other)) continue;
                other.Send(packet);
                Remember(other, player, text);
            }
        }

        /// <summary>Parle à quelqu'un dans la maison où l'on se trouve. Vide : le voisin de passage. Sinon un joueur, ou quelqu'un du jeu qui habite là.</summary>
        void TalkTo(Player player, string id)
        {
            World house = HouseOf(player);
            SimAgent other = id.Length == 0 ? house.Guest
                : id == (player.Host ?? player).Account.Id ? house.Player : house.FindVisitor(id) ?? house.FindBody(Household.Person(id));
            if (other != null && other != BodyOf(player)) Order(player, SimOrder.TalkTo(other));
        }

        /// <summary>Parle à un voisin croisé dans la rue de sa commune. Lui aussi doit y être, et assez près.</summary>
        void SayInStreet(Player player, Neighbour neighbour, Topic topic)
        {
            World world = player.Account.World;
            Bond bond = neighbour == null ? null : world.Neighbours.Find(neighbour.Id);
            if (bond == null || player.Car != null || player.District?.Commune.Id != world.StreetId) return;
            player.Walk.At(Now, out MapPoint mine, out _);
            if (!Strolls.CanTalk(world, neighbour, Now, mine)) player.Notify($"{neighbour.Name} est déjà loin.");
            else if (player.IsChased) player.Notify("La police te suit : ce n'est pas le moment.");
            else world.Neighbours.SayOutside(bond, topic);
        }

        /// <summary>L'habitant a déménagé ou perdu son logement : ses visiteurs se retrouvent dehors.</summary>
        void TickVisits()
        {
            foreach (Player player in players.Values.ToArray())
                if (player.Host != null && BodyOf(player) == null) PutOutside(player, "La visite est terminée.");
        }
    }
}
