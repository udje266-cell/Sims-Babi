using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using Terms = SimsBabi.Core.Online.Deal;

namespace SimsBabi.Server
{
    /// <summary>
    /// Deux villes sans contact, chacune avec son GameServer, son fil et ses comptes. Un joueur passe de l'une à l'autre avec sa vie, jamais avec ses amis.
    /// Le passage : il règle ses affaires ici (Settling), devient prêt (Ready, une seule écriture), s'écrit là-bas, puis il ne reste ici qu'une trace (Gone).
    /// Chaque pas se refait sans dommage : une panne n'importe où se rattrape au démarrage.
    /// </summary>
    public sealed partial class GameServer
    {
        const int MovesMilliseconds = 250, RetryMilliseconds = 5000;
        const string NotHere = "Ton personnage change de ville. Réessaie dans une minute.";

        public Town Town { get; set; }

        /// <summary>Porte un compte à l'autre ville, qui répond par Confirm. Null : pas d'autre ville, donc aucun passage.</summary>
        Action<byte[]> cross;

        /// <summary>Demande à l'autre ville d'oublier la trace d'un compte supprimé ici.</summary>
        Action<string> forgetThere;

        /// <summary>Comptes en passage ; puis ceux trouvés en passage au démarrage, par empreinte de leur secret.</summary>
        readonly Dictionary<string, Account> moving = new Dictionary<string, Account>();
        readonly List<string> asleep = new List<string>();

        /// <summary>Comptes partis, et le nombre de leurs passages : un vieux message ne les ramène pas.</summary>
        readonly Dictionary<string, int> gone = new Dictionary<string, int>();

        /// <summary>Téléphones à envoyer dans l'autre ville dès que le compte y est écrit.</summary>
        readonly Dictionary<string, IConnection> waiting = new Dictionary<string, IConnection>();
        long nextMoves, nextRetry;

        Town OtherTown => Town == Town.Main ? Town.Youth : Town.Main;

        /// <summary>Relie les deux villes. « post » dépose un travail sur le fil de chacune.</summary>
        public static void Connect(GameServer one, Action<Action> postOne, GameServer two, Action<Action> postTwo)
        {
            one.cross = data => postTwo(() => { if (two.Arrive(data) is { } id) postOne(() => one.Confirm(id)); });
            two.cross = data => postOne(() => { if (one.Arrive(data) is { } id) postTwo(() => two.Confirm(id)); });
            one.forgetThere = id => postTwo(() => two.ForgetTrace(id));
            two.forgetThere = id => postOne(() => one.ForgetTrace(id));
        }

        /// <summary>Un âge vérifié décide ; sinon la réponse du joueur ; sans réponse, il ne bouge pas.</summary>
        Town TownOf(Account account) => account.Age == AgeState.Minor ? Town.Youth : account.Age == AgeState.Adult ? Town.Main
            : !account.HasToldBirth ? Town : account.IsAdult ? Town.Main : Town.Youth;

        bool MustMove(Account account) => cross != null && TownOf(account) != Town;

        /// <summary>Au démarrage. Vrai si ce compte vit encore ici.</summary>
        bool LoadTown(Account account)
        {
            if (account.Step == MoveStep.Gone) gone[account.Id] = account.Moves;
            else if (account.Step != MoveStep.None) asleep.Add(account.TokenHash);
            if (account.Stake != null && account.Step < MoveStep.Ready) staked.Add(account.Id);
            return account.Step < MoveStep.Ready;
        }

        // ---------------------------------------------------------------- Le départ

        /// <summary>Un téléphone se présente ici pour un compte qui n'y vit pas, ou plus pour longtemps.</summary>
        void Depart(Account account, IConnection connection)
        {
            if (account.Step == MoveStep.Gone)
            {
                Redirect(connection);
                return;
            }
            if (waiting.TryGetValue(account.Id, out IConnection old) && old != connection) old.Close();
            waiting[account.Id] = connection;
            if (account.Step == MoveStep.None) Begin(account);
            else Advance(account);
        }

        void Redirect(IConnection connection)
        {
            connection.Send(new PacketWriter(ServerMessage.MoveTown).Add((byte)OtherTown).ToArray());
            connection.Close();
        }

        void Begin(Account account)
        {
            account.Step = MoveStep.Settling;
            account.Heading = OtherTown;
            moving[account.Id] = account;
            Advance(account);
        }

        /// <summary>Fait avancer un passage. Un disque en panne n'arrête pas les autres joueurs : on recommence plus tard.</summary>
        void Advance(Account account)
        {
            try
            {
                if (account.Step == MoveStep.Settling) Settle(account);
                store.Save(account);
                cross(FileStore.Pack(account));
            }
            catch (IOException) { }
        }

        void ResumeMoves()
        {
            if (cross == null || asleep.Count == 0) return;
            List<Account> found = asleep.Select(store.FindByToken).Where(account => account != null).ToList();
            asleep.Clear();
            foreach (Account account in found) moving[account.Id] = account;
            foreach (Account account in found) Advance(account);
        }

        void TickMoves(long now)
        {
            if (cross == null || now < nextMoves) return;
            nextMoves = now + MovesMilliseconds;
            ResumeMoves();
            foreach (Player player in players.Values.Where(player => MustMove(player.Account)).ToList()) Begin(player.Account);
            if (now < nextRetry) return;
            nextRetry = now + RetryMilliseconds;
            foreach (Account account in moving.Values.ToList()) Advance(account);
        }

        /// <summary>L'autre ville a écrit ce compte : ici, il n'en reste qu'une trace.</summary>
        void Confirm((string Id, int Moves) arrived)
        {
            if (!moving.TryGetValue(arrived.Id, out Account account) || account.Step != MoveStep.Ready || account.Moves != arrived.Moves) return;
            try
            {
                store.Save(new Account { Id = account.Id, TokenHash = account.TokenHash, Heading = account.Heading, Step = MoveStep.Gone, Moves = account.Moves });
            }
            catch (IOException) { return; }
            account.Step = MoveStep.Gone;
            moving.Remove(account.Id);
            gone[account.Id] = account.Moves;
            if (waiting.Remove(account.Id, out IConnection connection)) Redirect(connection);
        }

        // ---------------------------------------------------------------- L'arrivée

        /// <summary>Écrit ici un compte venu de l'autre ville. Le même envoyé deux fois ne compte qu'une fois. Null si rien n'est sûr.</summary>
        (string Id, int Moves)? Arrive(byte[] data)
        {
            Account account = FileStore.Unpack(data);
            var arrived = (account.Id, account.Moves);
            Account known = store.Find(account.Id) ?? moving.GetValueOrDefault(account.Id);
            try
            {
                if ((known?.Moves ?? gone.GetValueOrDefault(account.Id, -1)) >= account.Moves)
                {
                    // Peut-être seulement en mémoire, si le disque a lâché la première fois.
                    if (known != null) store.Save(known);
                    return arrived;
                }
                account.Step = MoveStep.None;
                account.Heading = null;
                if (directory.FindByCode(account.Code) is { } owner && owner != account.Id) account.Code = "";
                if (account.GoogleId != null && store.FindByGoogle(account.GoogleId) is { } linked && linked.Id != account.Id) account.GoogleId = null;
                gone.Remove(account.Id);
                moving.Remove(account.Id);
                List(account);
                store.Save(account);
                return arrived;
            }
            catch (IOException)
            {
                return null;
            }
        }

        // ---------------------------------------------------------------- Régler ses affaires

        /// <summary>
        /// Tout ce qui lie ce compte à d'autres prend fin, les autres d'abord. Refait après une panne, chaque pas ne trouve plus rien à faire.
        /// La dernière écriture, chez l'appelant, porte d'un coup les biens remboursés et le départ.
        /// </summary>
        void Settle(Account me)
        {
            if (players.TryGetValue(me.Id, out Player player))
            {
                IConnection connection = player.Connection;
                EndCall(player, "Appel terminé.");
                // Partir d'ici n'est pas fuir la police.
                player.ChasedUntil = 0;
                Remove(player);
                player.Connection = null;
                if (connection != null) waiting[me.Id] = connection;
            }
            else Save(me);

            foreach (DueMoney due in me.Owed.ToList()) HandOver(me, due);
            foreach (AskedBill bill in BillsOf(me.Id).ToList()) Drop(bill);
            foreach (SignedDeal deal in DealsOf(me.Id).Where(deal => deal.IsFeeDue).ToList()) PayFee(deal);
            foreach (SignedDeal deal in DealsOf(me.Id).ToList())
                if (deal.Terms.State == DealState.Proposed) Drop(deal);
                else if (deal.Terms.Kind == DealKind.Loan) CloseLoan(deal, me);
                else Break(deal, me);
            LeaveCircles(me);
            if (HostOfFlat(me) is { Flat: not null } host) EndFlat(host, "La colocation est terminée.");
            ForgetInvites(me.Id);
            foreach (PlannedMeetup meetup in MeetupsOf(me.Id).ToList())
                if (meetup.Host == me) Drop(meetup);
                else ForgetOutings(me, meetup.Host);
            foreach (string id in me.Friends.Concat(me.AskedTo.Keys).Concat(me.FriendRequests).Distinct().ToList())
                if (store.Find(id) is { } other) ForgetGone(other, me);

            long refunded = LeaveProperties(me), shares = LeaveFirms(me);
            World world = me.World ?? LoadWorld(me);
            world.AdvanceTo(SharedTime.At(utcNow()), false);
            LeaveCivic(me, world);
            long before = (long)world.Money + world.Wave.Balance;
            world.LeaveTown();
            world.Wave.ForgetFriends();
            world.SetOutside(false);
            SyncLots(me);
            long back = (long)world.Money + world.Wave.Balance - before + refunded;
            // Le propriétaire de son logement reçoit d'ici les loyers en retard.
            SendOrders(me);
            me.ToRate = "";
            me.Friends.Clear();
            me.FriendRequests.Clear();
            me.Blocked.Clear();
            me.AskedTo.Clear();
            me.Refused.Clear();
            me.News.Clear();
            me.Met.Clear();
            me.Talks.Clear();
            me.Unread.Clear();
            me.Romances.Clear();
            me.ClosedTo.Clear();
            me.Collected.Clear();
            me.Squared.Clear();
            me.FeesPaid.Clear();
            me.PaperNews.Clear();
            me.TownNotes.Clear();
            me.CircleId = me.CircleInvite = me.FlatId = me.FlatInvite = "";
            me.FlatInviteShare = 0;
            if (back > 0) me.PaperNews.Add($"tes biens immobiliers t'ont été remboursés, {Francs.Of((int)Math.Min(back, int.MaxValue))}.");
            if (shares > 0) me.PaperNews.Add($"tu as quitté ton entreprise, {Francs.Of(shares)} t'ont été versés.");
            // Là-bas, il est un nouvel habitant.
            me.HomeCommune = world.MainCommune?.Id ?? "";
            me.HomeSince = utcNow();
            me.Moves++;
            me.Step = MoveStep.Ready;
            me.Life = world.Save();
            me.World = null;
            directory.Remove(me.Id);
        }

        /// <summary>Efface chez l'autre tout ce qui menait à celui qui part.</summary>
        void ForgetGone(Account other, Account me)
        {
            ForgetRomance(me, other);
            ForgetFlat(me, other);
            other.Friends.Remove(me.Id);
            Forget(other, me);
            other.Talks.Remove(me.Id);
            other.Unread.Remove(me.Id);
            if (other.CircleInvite == me.Id) other.CircleInvite = "";
            Save(other);
            Player online = players.GetValueOrDefault(other.Id);
            SendFriends(online);
            SendRequests(online);
        }

        /// <summary>Celui qui a emprunté rend tout de suite ce qu'il peut, frais compris ; le reste est effacé.</summary>
        void CloseLoan(SignedDeal deal, Account leaver)
        {
            Terms terms = deal.Terms;
            Account borrower = deal.Payer, lender = store.Find(terms.FromId);
            int left = LeftOf(terms), paid = 0;
            if (lender != null)
            {
                paid = With(borrower, world =>
                {
                    long most = Math.Min(left, world.Wave.Balance * 100L / 101);
                    return most > 0 && world.Wave.WhyCannotSend((int)most) == null ? (int)most : 0;
                });
                if (paid > 0 && Transfer(borrower, lender, paid, $"Prêt de {lender.Name}, solde", $"Prêt à {borrower.Name}, solde", () => borrower.Deals.Remove(deal)) != null) paid = 0;
            }
            Drop(deal);
            Account stays = leaver == borrower ? lender : borrower;
            if (stays != null) Tell(stays, $"{leaver.Name} n'est plus en ville. Votre prêt est soldé : {Francs.Of(paid)} rendus sur {Francs.Of(left)}.");
        }

        /// <summary>Pas encore lancée, la tontine continue sans lui. Lancée, elle s'arrête pour tous, et chacun reprend ce qu'il a versé.</summary>
        void LeaveCircles(Account me)
        {
            Circle circle = me.Circle ?? CircleOf(me);
            if (circle == null || circle.Find(me.Id) == null) return;
            if (!circle.IsRunning && circle.OrganizerId != me.Id)
            {
                circle.Members.RemoveAll(member => member.Id == me.Id);
                me.CircleId = "";
                ShowCircle(circle);
                return;
            }
            for (int i = 0; i < circle.Members.Count; i++)
                for (int j = 0; j < circle.Members.Count; j++)
                {
                    CircleMember from = circle.Members[i], to = circle.Members[j];
                    // Il a reçu de l'autre, dont le tour n'est pas venu ; ou les deux ont eu leur tour, et il doit encore sa part.
                    bool isOwing = i < circle.RoundsDone && (j < circle.RoundsDone ? circle.Owes(from.Id, to.Id) : !circle.Owes(to.Id, from.Id));
                    if (i != j && isOwing) Square(circle, store.Find(from.Id), store.Find(to.Id));
                }
            Tell(circle, "Un membre n'est plus en ville : la tontine s'arrête, chacun reprend ce qu'il a versé.");
            // La tontine d'abord : après une panne, personne n'est remboursé une seconde fois.
            Account organizer = store.Find(circle.OrganizerId);
            organizer.Circle = null;
            Save(organizer);
            foreach (CircleMember member in circle.Members)
            {
                Account account = store.Find(member.Id);
                account.CircleId = "";
                account.Squared.Clear();
                Save(account);
                SendCircle(players.GetValueOrDefault(member.Id));
            }
        }

        void Square(Circle circle, Account from, Account to)
        {
            if (from == null || to == null) return;
            string key = $"{circle.OrganizerId}:{circle.NextRoundAt}:{to.Id}";
            if (from.Squared.Contains(key)) return;
            DueMoney due = With(from, world =>
            {
                if (!world.Wave.TryPay(circle.Amount, $"Tontine arrêtée, rendu à {to.Name}")) return null;
                from.Squared.Add(key);
                return Owe(from, to, circle.Amount, $"Tontine arrêtée, rendu par {from.Name}");
            });
            if (due == null)
            {
                Tell(to, $"{from.Name} n'a pas pu te rendre ta cotisation de {Francs.Of(circle.Amount)}.");
                return;
            }
            HandOver(from, due);
            ShowMoney(from.Id);
            ShowMoney(to.Id);
        }

        // ---------------------------------------------------------------- Compte Google, commun aux deux villes (voir GoogleAccounts)

        /// <summary>Le compte de cette ville lié à cet identifiant Google, même en passage, ou null.</summary>
        public string OwnerOfGoogle(string googleId) => store.FindByGoogle(googleId)?.Id;

        public bool Owns(string accountId) => store.Find(accountId) is { Step: MoveStep.None };

        /// <summary>Le compte a reçu un nouveau secret dans l'autre ville : ici, sa trace doit le reconnaître.</summary>
        public void Follow(string accountId, string token)
        {
            if (moving.TryGetValue(accountId, out Account account))
            {
                account.TokenHash = Hash(token);
                store.Save(account);
            }
            else if (gone.TryGetValue(accountId, out int moves))
                store.Save(new Account { Id = accountId, TokenHash = Hash(token), Heading = OtherTown, Step = MoveStep.Gone, Moves = moves });
        }
    }
}
