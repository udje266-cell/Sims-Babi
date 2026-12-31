using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Un rendez-vous, rangé dans le compte de celui qui le propose.</summary>
    public sealed class PlannedMeetup
    {
        public string Id { get; set; }
        public string CommuneId { get; set; }
        public string Place { get; set; }
        public DateTime At { get; set; }
        public Dictionary<string, MeetupAnswer> Guests { get; set; } = new Dictionary<string, MeetupAnswer>();

        /// <summary>Invités déjà prévenus, puis rappels déjà donnés.</summary>
        public HashSet<string> Told { get; set; } = new HashSet<string>();
        public bool IsReminded { get; set; }
        public bool IsStarted { get; set; }

        internal Account Host;
        internal long AtMilliseconds => new DateTimeOffset(DateTime.SpecifyKind(At, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
        internal string Label => $"{Place}, {Abidjan.City.Find(CommuneId)?.Name}";
    }

    /// <summary>
    /// Les sorties entre amis : inviter quelqu'un là où l'on est, ou lui donner rendez-vous dans un lieu de la ville.
    /// Tout marche sans téléphone du jeu. Une invitation vaut accord : elle montre où l'on est à cet ami-là, et pour cette fois.
    /// </summary>
    public sealed partial class GameServer
    {
        const int InvitesPerWindow = 10, PlannedPerDay = 10, OutingsMilliseconds = 1000, MaxShownMeetups = 30, RepeatInviteMilliseconds = 60000;

        sealed class SentInvite
        {
            public string From, To;
            public long At, Until;
            /// <summary>Refusée, elle reste ici sans être montrée : pas de deuxième invitation dans la minute.</summary>
            public bool IsClosed, IsAccepted;

            /// <summary>Où l'ami se trouvait au dernier envoi : s'il bouge, le chemin suit.</summary>
            public string ShownCommune = "";
            public MapPoint Shown;
        }

        readonly List<SentInvite> invites = new List<SentInvite>();
        readonly Dictionary<string, PlannedMeetup> meetups = new Dictionary<string, PlannedMeetup>();
        readonly Dictionary<string, HashSet<PlannedMeetup>> meetupsOf = new Dictionary<string, HashSet<PlannedMeetup>>();
        readonly Dictionary<string, Queue<long>> inviteTimes = new Dictionary<string, Queue<long>>();
        long nextOutings;

        /// <summary>Le rendez-vous garde son hôte en mémoire jusqu'à ce qu'il soit passé.</summary>
        void LoadMeetups(Account host)
        {
            foreach (PlannedMeetup meetup in host.Meetups)
            {
                meetup.Host = host;
                Track(meetup);
            }
        }

        void Track(PlannedMeetup meetup)
        {
            meetups[meetup.Id] = meetup;
            foreach (string id in meetup.Guests.Keys.Append(meetup.Host.Id)) MeetupsOf(id, true).Add(meetup);
        }

        /// <summary>Le rendez-vous ne regarde plus ce joueur.</summary>
        void Untrack(PlannedMeetup meetup, string id)
        {
            HashSet<PlannedMeetup> mine = MeetupsOf(id);
            mine.Remove(meetup);
            if (mine.Count == 0) meetupsOf.Remove(id);
        }

        /// <summary>Les rendez-vous où ce joueur est invité, ou qu'il a proposés.</summary>
        HashSet<PlannedMeetup> MeetupsOf(string id, bool isKept = false)
        {
            if (meetupsOf.TryGetValue(id, out HashSet<PlannedMeetup> mine)) return mine;
            mine = new HashSet<PlannedMeetup>();
            if (isKept) meetupsOf.Add(id, mine);
            return mine;
        }

        bool ApplyOuting(Player player, ClientAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.InviteFriend: InviteFriend(player, action.Text); return true;
                case ActionKind.AnswerInvite: AnswerInvite(player, action.Text, (InviteAnswer)action.Value); return true;
                case ActionKind.PlanMeetup: PlanMeetup(player, action.Text, action.Value); return true;
                case ActionKind.AnswerMeetup: AnswerMeetup(player, action.Text, action.Value == 1); return true;
                case ActionKind.CancelMeetup: CancelMeetup(player, action.Text); return true;
                case ActionKind.GoToMeetup: GoToMeetup(player, action.Text); return true;
                default: return false;
            }
        }

        // ---------------------------------------------------------------- Inviter tout de suite

        void InviteFriend(Player player, string id)
        {
            Account me = player.Account;
            Player friend = players.GetValueOrDefault(id);
            if (!me.Friends.Contains(id)) return;
            string name = store.Find(id).Name;
            // Un ami qui se dit hors ligne l'est pour tout le monde.
            string problem = friend == null || !friend.IsConnected || StateFor(me, friend.Account) == FriendState.Offline ? $"{name} n'est pas en ligne. Propose plutôt un rendez-vous."
                : friend.Account.World.Law.IsJailed ? $"{name} est en prison."
                : player.IsChased ? "Pas maintenant : la police te suit."
                : player.Host != null ? "Tu es chez quelqu'un : c'est à lui d'inviter."
                : friend.Instance != null && friend.Instance == player.Instance || friend.Host == player ? $"{name} est déjà avec toi."
                : player.Instance == null && me.World.WhyCannotVisit(id) != null ? WhyHomeIsClosed(me.World)
                : null;
            SentInvite old = invites.Find(invite => invite.From == me.Id && invite.To == id);
            if (problem == null && old != null && (!old.IsClosed || Now < old.At + RepeatInviteMilliseconds)) problem = old.IsClosed ? $"Laisse un peu de temps à {name}." : $"{name} a déjà ton invitation.";
            if (problem == null && !IsUnder(inviteTimes, me.Id, InvitesPerWindow)) problem = "Beaucoup d'invitations d'un coup. Attends une minute.";
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            invites.Remove(old);
            invites.Add(new SentInvite { From = me.Id, To = id, At = Now, Until = Now + Invite.Minutes * 60000L });
            player.Notify($"Invitation envoyée à {name}.");
            friend.Notify($"{me.Name} t'invite ({WhereIs(player)}).");
            SendOutings(friend);
        }

        static string WhyHomeIsClosed(World home) =>
            !home.HasHome ? "Tu n'as pas de logement en ce moment." : home.IsHomeOpen ? "Il y a déjà trop de monde chez toi." : "Ouvre d'abord ta porte aux amis, dans « Ma porte ».";

        void AnswerInvite(Player player, string id, InviteAnswer answer)
        {
            Account me = player.Account;
            SentInvite invite = invites.Find(one => one.From == id && one.To == me.Id && !one.IsClosed);
            Player friend = players.GetValueOrDefault(id);
            if (invite == null || friend == null || !friend.IsConnected || !me.Friends.Contains(id))
            {
                if (answer != InviteAnswer.No) player.Notify("Cette invitation n'est plus valable.");
                SendOutings(player);
                return;
            }
            if (answer == InviteAnswer.No)
            {
                invite.IsClosed = true;
                friend.Notify($"{me.Name} ne peut pas venir.");
                SendOutings(player);
                return;
            }
            if (me.World.Law.IsJailed || me.World.Hospital.IsWakingUp)
            {
                player.Notify("Pas maintenant.");
                return;
            }
            if (answer == InviteAnswer.Yes)
            {
                if (invite.IsAccepted) return;
                invite.IsAccepted = true;
                invite.Until = Now + Invite.TravelMinutes * 60000L;
                friend.Notify($"{me.Name} a dit oui et se met en route.");
                SendOutings(player);
                return;
            }
            int price = answer == InviteAnswer.Taxi ? TaxiTo(player, friend) : 0;
            bool isInCash = me.World.CanPay(price, false);
            string problem = answer == InviteAnswer.Taxi
                ? player.Car != null ? "Gare d'abord ta voiture et descends." : TripOf(player) != null ? "Termine d'abord ta course ou ta commande en cours."
                    : !isInCash && !me.World.CanPay(price, true) ? $"Le taxi coûte {price} F : tu n'as pas assez." : null
                : answer != InviteAnswer.Enter || !IsNear(player, friend) ? "Rapproche-toi encore un peu." : player.Car != null ? "Descends d'abord de voiture." : null;
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            JoinFriend(player, id, true);
            // Rue pleine, porte refermée entre-temps : l'invitation reste, le jeu a déjà dit pourquoi, et rien n'est payé.
            if (!IsWith(player, friend)) return;
            if (price > 0) me.World.PayRide(price, !isInCash, "Taxi");
            Arrive(invite, player, friend);
            SendLife(player);
        }

        static bool IsWith(Player player, Player friend) => player.Host == friend || player.Instance != null && player.Instance == friend.Instance;

        void Arrive(SentInvite invite, Player player, Player friend)
        {
            invites.Remove(invite);
            // Chez lui, il l'a déjà appris par sa porte.
            if (player.Instance != null) friend.Notify($"{player.Account.Name} te rejoint.");
            SendOutings(player);
        }

        /// <summary>La commune, le quartier ou la cité où se tient ce joueur, et l'endroit précis : sa porte s'il est chez lui, celle du magasin s'il est dedans.</summary>
        (string CommuneId, MapPoint Spot) WhereToFind(Player friend)
        {
            World world = friend.Account.World;
            if (friend.Instance == null)
                return friend.Host != null || !world.HasHome ? ("", default) : (world.StreetId, Doors.HomeOf(world, friend.Account.Id));
            string id = friend.District.Commune.Id;
            MapPoint spot = friend.Car != null ? friend.Car.State.Place : PlaceOf(friend.Walk);
            while (Shop.InPlan(id) is { } shop)
            {
                id = shop.CommuneId;
                spot = StreetMap.Of(id).Places.First(place => place.Use == PlaceUse.EnterShop && place.Name == shop.PlaceName).Entrance;
            }
            if (Workplace.Inside(id) is { } work)
            {
                string street = work.CommuneOf(id);
                StreetPlace door = StreetMap.Of(street).Places.FirstOrDefault(place => place.Work == work);
                return door == null ? ("", default) : (street, door.Entrance);
            }
            return Abidjan.City.FindPlace(id) == null ? ("", default) : (id, spot);
        }

        /// <summary>Le taxi de la rue, au prix habituel : tant par commune traversée.</summary>
        int TaxiTo(Player player, Player friend)
        {
            string from = Area.ParentId(player.Instance != null ? WhereToFind(player).CommuneId : player.Account.World.StreetId ?? ""), to = Area.ParentId(WhereToFind(friend).CommuneId);
            return Fares.Street(Service.Taxi, from.Length == 0 || to.Length == 0 || from == to ? 1 : Roads.Between(from, to).Count);
        }

        bool IsNear(Player player, Player friend)
        {
            if (player.Instance == null) return false;
            (string there, MapPoint spot) = WhereToFind(friend);
            return player.District.Commune.Id == there && StreetMap.Distance(PlaceOf(player.Walk), spot) <= Invite.ArriveMeters;
        }

        /// <summary>L'ami a bougé : le chemin de ceux qui viennent change. Et celui qui arrive près de lui l'a rejoint.</summary>
        void FollowInvites()
        {
            const float moved = 6f;
            foreach (SentInvite invite in invites.Where(invite => invite.IsAccepted).ToList())
            {
                Player guest = players.GetValueOrDefault(invite.To), friend = players.GetValueOrDefault(invite.From);
                if (guest == null || friend == null) continue;
                if (IsWith(guest, friend) && (guest.Instance == null || StreetMap.Distance(PlaceOf(guest.Walk), WhereToFind(friend).Spot) <= Invite.ArriveMeters)) Arrive(invite, guest, friend);
                else
                {
                    (string there, MapPoint spot) = WhereToFind(friend);
                    if (there != invite.ShownCommune || StreetMap.Distance(spot, invite.Shown) > moved) SendOutings(guest);
                }
            }
        }

        /// <summary>Le joueur quitte le jeu : ses invitations tombent.</summary>
        void ForgetInvites(string id)
        {
            foreach (SentInvite invite in invites.Where(invite => invite.From == id || invite.To == id).ToList())
            {
                invites.Remove(invite);
                SendOutings(players.GetValueOrDefault(invite.To));
            }
        }

        // ---------------------------------------------------------------- Rendez-vous

        void PlanMeetup(Player player, string text, int delay)
        {
            Account me = player.Account;
            string[] parts = text.Split('|');
            if (parts.Length != 3 || Array.IndexOf(Meetup.Delays, delay) < 0 || Abidjan.City.Find(parts[0]) is not { } commune) return;
            StreetPlace place = Meetup.PlacesOf(commune.Id).Find(one => one.Name == parts[1]);
            List<string> guests = parts[2].Split(',').Where(me.Friends.Contains).Distinct().ToList();
            if (place == null || guests.Count == 0 || guests.Count > Meetup.MaxGuests) return;
            string problem = me.Meetups.Count >= Meetup.MaxHosted ? $"Tu as déjà {Meetup.MaxHosted} rendez-vous en cours. Annules-en un d'abord."
                : me.PlannedOn == utcNow().Date && me.PlannedCount >= PlannedPerDay ? "Tu as proposé beaucoup de rendez-vous aujourd'hui. Réessaie demain." : null;
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            if (me.PlannedOn != utcNow().Date) me.PlannedCount = 0;
            me.PlannedOn = utcNow().Date;
            me.PlannedCount++;
            var meetup = new PlannedMeetup { Id = Guid.NewGuid().ToString("N"), Host = me, CommuneId = commune.Id, Place = place.Name, At = utcNow().AddMinutes(delay) };
            foreach (string id in guests) meetup.Guests[id] = MeetupAnswer.Waiting;
            me.Meetups.Add(meetup);
            Track(meetup);
            foreach (string id in guests)
                if (players.GetValueOrDefault(id) is { IsConnected: true } guest)
                {
                    meetup.Told.Add(id);
                    guest.Notify($"{me.Name} te donne rendez-vous : {meetup.Label}, {In(meetup)}.");
                }
            Save(me);
            player.Notify(guests.Count == 1 ? $"Rendez-vous proposé à {store.Find(guests[0]).Name}." : $"Rendez-vous proposé à {guests.Count} amis.");
            ShowMeetup(meetup);
        }

        string In(PlannedMeetup meetup)
        {
            int minutes = Math.Max(0, (int)Math.Ceiling((meetup.At - utcNow()).TotalMinutes));
            return minutes == 0 ? "maintenant" : minutes < 60 ? $"dans {minutes} min" : minutes % 60 == 0 ? $"dans {minutes / 60} h" : $"dans {minutes / 60} h {minutes % 60:00}";
        }

        void AnswerMeetup(Player player, string id, bool isYes)
        {
            Account me = player.Account;
            PlannedMeetup meetup = meetups.GetValueOrDefault(id);
            var answer = isYes ? MeetupAnswer.Yes : MeetupAnswer.No;
            if (meetup == null || !meetup.Guests.TryGetValue(me.Id, out MeetupAnswer before))
            {
                player.Notify("Ce rendez-vous n'existe plus.");
                SendOutings(player);
                return;
            }
            if (before == answer) return;
            meetup.Guests[me.Id] = answer;
            meetup.Told.Add(me.Id);
            Save(meetup.Host);
            // Une seule nouvelle par réponse : changer d'avis en boucle ne dérange personne.
            if (IsUnder(inviteTimes, me.Id, InvitesPerWindow))
                players.GetValueOrDefault(meetup.Host.Id)?.Notify(isYes ? $"{me.Name} viendra : {meetup.Label}." : $"{me.Name} ne viendra pas : {meetup.Label}.");
            ShowMeetup(meetup);
        }

        void CancelMeetup(Player player, string id)
        {
            PlannedMeetup meetup = player.Account.Meetups.Find(one => one.Id == id);
            if (meetup == null) return;
            Drop(meetup);
            foreach (string guest in meetup.Guests.Where(pair => pair.Value != MeetupAnswer.No).Select(pair => pair.Key))
                players.GetValueOrDefault(guest)?.Notify($"{player.Account.Name} annule le rendez-vous : {meetup.Label}.");
            player.Notify("Rendez-vous annulé.");
        }

        void Drop(PlannedMeetup meetup)
        {
            meetups.Remove(meetup.Id);
            foreach (string id in meetup.Guests.Keys.Append(meetup.Host.Id)) Untrack(meetup, id);
            meetup.Host.Meetups.Remove(meetup);
            Save(meetup.Host);
            ShowMeetup(meetup);
        }

        /// <summary>Ceux qui viennent, celui qui propose compris.</summary>
        static IEnumerable<string> Comers(PlannedMeetup meetup) => meetup.Guests.Where(pair => pair.Value == MeetupAnswer.Yes).Select(pair => pair.Key).Append(meetup.Host.Id);

        /// <summary>Trajet gratuit, mais seulement autour de l'heure et si quelqu'un d'autre vient : ce n'est pas un taxi.</summary>
        void GoToMeetup(Player player, string id)
        {
            Account me = player.Account;
            PlannedMeetup meetup = meetups.GetValueOrDefault(id);
            if (meetup == null || !Comers(meetup).Contains(me.Id)) return;
            StreetPlace place = Meetup.PlacesOf(meetup.CommuneId).Find(one => one.Name == meetup.Place);
            string problem = !Meetup.IsOpen(meetup.AtMilliseconds, Now) ? $"C'est trop tôt. On peut y aller {Meetup.ReminderMinutes} minutes avant."
                : Comers(meetup).Count() < 2 ? "Personne d'autre n'a encore dit oui."
                : me.World.Hospital.IsWakingUp || place == null ? "Pas maintenant."
                : player.IsChased ? "Pas maintenant : la police te suit."
                : player.Car != null ? "Descends d'abord de voiture."
                : TripOf(player) != null ? "Termine d'abord ta course ou ta commande en cours." : null;
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            District district = DistrictOf(meetup.CommuneId);
            // Dans la même rue que ceux qui y sont déjà.
            Instance instance = Comers(meetup).Where(one => one != me.Id).Select(players.GetValueOrDefault)
                .FirstOrDefault(other => other?.Instance != null && other.District == district && other.Instance.Players.Count < District.CapacityForFriends && CanSee(player, other))?.Instance;
            if (instance != null && instance == player.Instance)
            {
                player.Notify($"Tu y es déjà. Le lieu : {meetup.Place}.");
                return;
            }
            Leave(player);
            // Choisi après être sorti : quitter une rue vide la ferme.
            if (instance == null || !district.Instances.Contains(instance)) instance = district.Choose(me);
            Enter(player, district, instance, SpotNear(StreetMap.Of(meetup.CommuneId), place.Entrance, instance));
            SendPlace(player);
            player.Notify($"Te voilà au rendez-vous : {meetup.Label}.");
        }

        /// <summary>Devant le lieu, sans marcher sur les pieds de ceux qui attendent déjà.</summary>
        MapPoint SpotNear(StreetMap street, MapPoint entrance, Instance instance)
        {
            for (int i = 0; i < 25; i++)
            {
                float turn = i * 2.4f, away = i == 0 ? 0f : 0.7f + i * 0.12f;
                var spot = new MapPoint(entrance.X + (float)Math.Cos(turn) * away, entrance.Y + (float)Math.Sin(turn) * away);
                if (street.IsFree(spot) && instance.Players.TrueForAll(other => StreetMap.Distance(PlaceOf(other.Walk), spot) > 0.8f)) return spot;
            }
            return entrance;
        }

        // ---------------------------------------------------------------- Rappels et envoi

        void TickOutings(long now)
        {
            if (now < nextOutings) return;
            nextOutings = now + OutingsMilliseconds;
            foreach (SentInvite invite in invites.Where(invite => now >= invite.Until).ToList())
            {
                invites.Remove(invite);
                SendOutings(players.GetValueOrDefault(invite.To));
            }
            FollowInvites();
            foreach (PlannedMeetup meetup in meetups.Values.ToArray())
            {
                long at = meetup.AtMilliseconds;
                if (now < at - Meetup.ReminderMinutes * 60000L) continue;
                if (now >= at + Meetup.OpenMinutes * 60000L)
                {
                    Drop(meetup);
                    continue;
                }
                bool isStart = now >= at;
                if (isStart ? meetup.IsStarted : meetup.IsReminded) continue;
                meetup.IsReminded = true;
                meetup.IsStarted = isStart;
                Save(meetup.Host);
                if (Comers(meetup).Count() < 2) continue;
                foreach (string id in Comers(meetup))
                    players.GetValueOrDefault(id)?.Notify(isStart ? $"C'est l'heure du rendez-vous : {meetup.Label}." : $"Rendez-vous {In(meetup)} : {meetup.Label}.");
            }
        }

        /// <summary>À la connexion : ce qui a été proposé pendant l'absence.</summary>
        void TellMeetups(Player player)
        {
            string id = player.Account.Id;
            List<PlannedMeetup> untold = MeetupsOf(id).Where(meetup => meetup.Guests.ContainsKey(id) && !meetup.Told.Contains(id)).OrderBy(meetup => meetup.At).ToList();
            foreach (PlannedMeetup meetup in untold)
            {
                meetup.Told.Add(id);
                Save(meetup.Host);
            }
            if (untold.Count == 1) player.Notify($"{untold[0].Host.Name} te donne rendez-vous : {untold[0].Label}, {In(untold[0])}.");
            else if (untold.Count > 1) player.Notify($"{untold.Count} rendez-vous t'attendent dans « Social ».");
        }

        /// <summary>Plus amis, ou bloqué : plus d'invitation ni de rendez-vous de l'un à l'autre.</summary>
        void ForgetOutings(Account a, Account b)
        {
            invites.RemoveAll(invite => invite.From == a.Id && invite.To == b.Id || invite.From == b.Id && invite.To == a.Id);
            foreach (PlannedMeetup meetup in MeetupsOf(a.Id).ToArray())
            {
                string guest = meetup.Host == a ? b.Id : a.Id;
                if (meetup.Host != a && meetup.Host != b || !meetup.Guests.Remove(guest)) continue;
                Untrack(meetup, guest);
                if (meetup.Guests.Count == 0) Drop(meetup);
                else
                {
                    Save(meetup.Host);
                    ShowMeetup(meetup);
                }
            }
            foreach (Account account in new[] { a, b }) SendOutings(players.GetValueOrDefault(account.Id));
        }

        void ShowMeetup(PlannedMeetup meetup)
        {
            foreach (string id in meetup.Guests.Keys.Append(meetup.Host.Id)) SendOutings(players.GetValueOrDefault(id));
        }

        void SendOutings(Player player)
        {
            if (player == null || !player.IsConnected) return;
            Account me = player.Account;
            var packet = new PacketWriter(ServerMessage.Outings);
            var waiting = invites.Where(invite => invite.To == me.Id && !invite.IsClosed && players.ContainsKey(invite.From)).OrderByDescending(invite => invite.At).Take(byte.MaxValue).ToList();
            packet.Add((byte)waiting.Count);
            foreach (SentInvite invite in waiting)
            {
                Player from = players[invite.From];
                var shown = new Invite { Id = invite.From, Name = from.Account.Name, Look = from.Account.Look, Place = WhereIs(from), Until = invite.Until, IsAccepted = invite.IsAccepted, IsHome = from.Instance == null };
                if (invite.IsAccepted)
                {
                    (shown.CommuneId, shown.Spot) = (invite.ShownCommune, invite.Shown) = WhereToFind(from);
                    shown.TaxiPrice = TaxiTo(player, from);
                }
                shown.Write(packet);
            }
            // Un « non » retire le rendez-vous de l'écran de celui qui refuse.
            var mine = MeetupsOf(me.Id).Where(meetup => meetup.Host == me || meetup.Guests.TryGetValue(me.Id, out MeetupAnswer answer) && answer != MeetupAnswer.No).OrderBy(meetup => meetup.At).Take(MaxShownMeetups).ToList();
            packet.Add((byte)mine.Count);
            foreach (PlannedMeetup meetup in mine)
            {
                var shown = new Meetup
                {
                    Id = meetup.Id, HostId = meetup.Host.Id, HostName = meetup.Host.Name, HostLook = meetup.Host.Look, CommuneId = meetup.CommuneId, Place = meetup.Place, At = meetup.AtMilliseconds,
                    Mine = meetup.Host == me ? MeetupAnswer.Yes : meetup.Guests[me.Id], IsOn = Comers(meetup).Any(id => id != me.Id)
                };
                foreach (KeyValuePair<string, MeetupAnswer> guest in meetup.Guests)
                {
                    // Un invité que l'on a bloqué, ou qui nous a bloqués, n'apparaît pas.
                    Account other = store.Find(guest.Key);
                    if (other != null && (other == me || Reachable(me, other.Id) != null)) shown.Guests.Add(new MeetupGuest { Id = other.Id, Name = other.Name, Answer = guest.Value });
                }
                shown.Write(packet);
            }
            player.Send(packet);
        }
    }
}
