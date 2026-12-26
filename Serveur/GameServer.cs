using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Le jeu côté serveur. Il décide de tout : positions, argent, besoins, loyers, amis et messages.
    /// Un seul fil d'exécution l'appelle (voir GameLoop) : aucun verrou n'est nécessaire.
    /// </summary>
    public sealed class GameServer
    {
        /// <summary>Après une coupure, le personnage reste visible ce temps-là et sa place est gardée.</summary>
        public const int GraceMilliseconds = 45000;
        const int LifeMilliseconds = 2000;
        const int ChatWindowMilliseconds = 10000, ChatPerWindow = 5;
        const int MaxFriends = 200, HeardMessagesKept = 20;

        readonly IStore store;
        readonly ChatFilter filter;
        readonly Func<DateTime> utcNow;
        readonly Dictionary<string, Player> players = new Dictionary<string, Player>();
        readonly District district = new District("Yopougon");
        readonly StreetMap street = StreetMap.Yopougon;

        public GameServer(IStore store, ChatFilter filter, Func<DateTime> utcNow)
        {
            this.store = store;
            this.filter = filter;
            this.utcNow = utcNow;
        }

        public District District => district;
        public int ConnectedCount => players.Values.Count(p => p.IsConnected);
        long Now => new DateTimeOffset(utcNow()).ToUnixTimeMilliseconds();

        // ---------------------------------------------------------------- Connexion

        /// <summary>Traite le premier message d'une connexion. Renvoie le joueur, ou null s'il est refusé.</summary>
        public Player Connect(IConnection connection, PacketReader hello)
        {
            if ((ClientMessage)hello.Byte() != ClientMessage.Hello || hello.Int() != Protocol.Version)
                return Refuse(connection, "Mets le jeu à jour pour te connecter.");

            string token = hello.Text(), name = hello.Text(), profileId = hello.Text();
            PlayerLook look = hello.Look();
            string newToken = "";
            Account account;
            if (token.Length > 0)
            {
                account = store.FindByToken(Hash(token));
                if (account == null) return Refuse(connection, "Compte introuvable sur ce serveur.");
            }
            else
            {
                newToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
                account = CreateAccount(name, profileId, look, Hash(newToken));
            }

            if (players.TryGetValue(account.Id, out Player player))
            {
                // Retour après une coupure, ou même compte ouvert ailleurs : la nouvelle connexion l'emporte.
                player.Connection?.Close();
                player.Connection = connection;
            }
            else
            {
                account.World ??= LoadWorld(account);
                player = new Player
                {
                    Account = account, Connection = connection, Walk = Walk.Standing(FreeSpawn(), Now)
                };
                players.Add(account.Id, player);
                Enter(player, district.Choose(account));
            }

            // Hors ligne jusqu'ici : la vie a continué sans lui.
            account.World.AdvanceTo(SharedTime.At(utcNow()), false);
            SendWelcome(player, newToken);
            SendFriends(player);
            foreach (string friend in account.Friends) SendFriends(players.GetValueOrDefault(friend));
            return player;
        }

        static Player Refuse(IConnection connection, string reason)
        {
            connection.Send(new PacketWriter(ServerMessage.Refused).Add(reason).ToArray());
            connection.Close();
            return null;
        }

        static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        Account CreateAccount(string name, string profileId, PlayerLook look, string tokenHash)
        {
            name = filter.Clean(name);
            if (name.Length > Protocol.MaxNameLength) name = name[..Protocol.MaxNameLength];
            if (name.Length == 0 || name.Contains('•') || name.Contains('[')) name = "Voisin";
            StartProfile profile = StartProfile.All.FirstOrDefault(p => p.Id == profileId) ?? StartProfile.All[0];

            var account = new Account
            {
                Id = Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant(),
                Name = name, TokenHash = tokenHash, CreatedAt = utcNow(), Look = look,
            };
            account.World = new World(Abidjan.City, profile, name, NewSeed(), SharedTime.At(utcNow()));
            // Tant que le choix du logement n'est pas raccordé, chacun commence hébergé par sa famille.
            account.World.StayWithFamily();
            Listen(account);
            Save(account);
            return account;
        }

        World LoadWorld(Account account)
        {
            account.World = World.Load(Abidjan.City, account.Life, NewSeed());
            Listen(account);
            return account.World;
        }

        void Listen(Account account) => account.World.Message += text =>
        {
            if (players.TryGetValue(account.Id, out Player player)) player.Notify(text);
        };

        static int NewSeed() => RandomNumberGenerator.GetInt32(int.MaxValue);

        MapPoint FreeSpawn()
        {
            for (int i = 0; i < 20; i++)
            {
                var point = new MapPoint(StreetMap.Spawn.X + NewSeed() % 80 / 10f - 4f, StreetMap.Spawn.Y + NewSeed() % 14 / 10f);
                if (street.IsFree(point)) return point;
            }
            return StreetMap.Spawn;
        }

        void SendWelcome(Player player, string newToken)
        {
            player.Send(new PacketWriter(ServerMessage.Welcome).Add(player.Account.Id).Add(player.Account.Name).Add(newToken)
                .Add($"{district.Name} {player.Instance.Number}").Add(Now).Add(player.Account.LastAction));
            player.Send(Here(player));
            foreach (Player other in player.Instance.Players)
                if (other != player && CanSee(player, other)) player.Send(Here(other));
            SendLife(player);
        }

        public void Disconnect(Player player, IConnection connection)
        {
            // Une vieille connexion qui se ferme ne doit pas couper la nouvelle.
            if (player.Connection != connection) return;
            player.Connection = null;
            player.LostAt = Now;
            Save(player.Account);
        }

        void Remove(Player player)
        {
            Leave(player);
            players.Remove(player.Account.Id);
            Save(player.Account);
            player.Account.World = null;
            foreach (string friend in player.Account.Friends) SendFriends(players.GetValueOrDefault(friend));
        }

        // ---------------------------------------------------------------- Quartier

        void Enter(Player player, Instance instance)
        {
            player.Instance = instance;
            instance.Players.Add(player);
            Broadcast(player, Here(player));
        }

        void Leave(Player player)
        {
            Broadcast(player, new PacketWriter(ServerMessage.PlayerGone).Add(player.Account.Id));
            district.Leave(player.Instance, player);
        }

        static PacketWriter Here(Player player) => new PacketWriter(ServerMessage.PlayerHere).Add(new RemotePlayer
        {
            Id = player.Account.Id, Name = player.Account.Name, Look = player.Account.Look, Walk = player.Walk
        });

        /// <summary>Un blocage vaut dans les deux sens.</summary>
        static bool CanSee(Player a, Player b) =>
            !a.Account.Blocked.Contains(b.Account.Id) && !b.Account.Blocked.Contains(a.Account.Id);

        static void Broadcast(Player from, PacketWriter packet)
        {
            byte[] data = packet.ToArray();
            foreach (Player other in from.Instance.Players)
                if (other != from && CanSee(from, other)) other.Connection?.Send(data);
        }

        // ---------------------------------------------------------------- Messages du téléphone

        public void Receive(Player player, PacketReader packet)
        {
            switch ((ClientMessage)packet.Byte())
            {
                case ClientMessage.Ping:
                    player.Send(new PacketWriter(ServerMessage.Pong).Add(packet.Long()).Add(Now));
                    break;
                case ClientMessage.Move:
                    Move(player, new MapPoint(packet.Float(), packet.Float()));
                    break;
                case ClientMessage.Action:
                    var action = new ClientAction { Number = packet.Int(), Kind = (ActionKind)packet.Byte(), Text = packet.Text(), Value = packet.Int() };
                    // Déjà appliquée avant une coupure : on confirme sans la refaire.
                    if (action.Number > player.Account.LastAction)
                    {
                        player.Account.LastAction = action.Number;
                        Apply(player, action);
                        Save(player.Account);
                    }
                    player.Send(new PacketWriter(ServerMessage.ActionDone).Add(player.Account.LastAction));
                    break;
                default:
                    throw new InvalidDataException("Message inconnu.");
            }
        }

        void Move(Player player, MapPoint target)
        {
            player.Walk.At(Now, out MapPoint position, out _);
            MapPoint[] path = street.FindPath(position, target);
            if (path == null) return;
            player.Walk = new Walk(path, Now);
            PacketWriter packet = new PacketWriter(ServerMessage.PlayerWalks).Add(player.Account.Id).Add(player.Walk);
            player.Send(packet);
            Broadcast(player, packet);
        }

        void Apply(Player player, ClientAction action)
        {
            World world = player.Account.World;
            switch (action.Kind)
            {
                case ActionKind.Say: Say(player, action.Text); break;
                case ActionKind.AskFriend: AskFriend(player, action.Text); break;
                case ActionKind.AcceptFriend: AcceptFriend(player, action.Text); break;
                case ActionKind.RemoveFriend: RemoveFriend(player, action.Text); break;
                case ActionKind.Block: Block(player, action.Text); break;
                case ActionKind.Unblock: player.Account.Blocked.Remove(action.Text); break;
                case ActionKind.JoinFriend: JoinFriend(player, action.Text); break;
                case ActionKind.Report: ReportPlayer(player, action.Text, action.Value); break;

                case ActionKind.MoveHome:
                    Commune commune = world.City.Find(action.Text);
                    if (commune == null || action.Value < 0 || action.Value >= Housing.Count || !world.MoveTo(commune, (HousingType)action.Value))
                        player.Notify("Ce logement n'est pas dans ton budget.");
                    break;
                case ActionKind.TakeJob:
                    Job job = Job.Find(action.Text);
                    if (job != null && !world.TakeJob(job)) player.Notify(world.WhyCannotTake(job));
                    break;
                case ActionKind.DoActivity:
                    Activity activity = Activity.All.FirstOrDefault(a => a.Id == action.Text);
                    if (activity != null) world.Do(activity);
                    break;
                case ActionKind.BuyFurniture:
                    FurnitureDefinition definition = FurnitureCatalog.All.FirstOrDefault(d => d.Id == action.Text);
                    if (definition != null && world.HasHome && action.Value >= 0)
                        world.TryBuy(definition, new Cell(action.Value % 100, action.Value / 100 % 100), action.Value / 10000 % 4);
                    break;
                case ActionKind.BuyGas: world.BuyGas(); break;
                case ActionKind.AnswerEvent:
                    EventChoice[] choices = world.PendingEvent?.Choices;
                    if (choices != null && action.Value >= 0 && action.Value < choices.Length) world.Answer(choices[action.Value]);
                    break;
            }
            SendLife(player);
        }

        // ---------------------------------------------------------------- Discussion et relations

        void Say(Player player, string text)
        {
            long now = Now;
            while (player.RecentMessages.Count > 0 && now - player.RecentMessages.Peek() > ChatWindowMilliseconds) player.RecentMessages.Dequeue();
            if (player.RecentMessages.Count >= ChatPerWindow)
            {
                player.Notify("Doucement, tu écris trop vite.");
                return;
            }
            if (text.Length > Protocol.MaxChatLength) text = text[..Protocol.MaxChatLength];
            string clean = filter.Clean(text);
            if (clean.Length == 0) return;
            player.RecentMessages.Enqueue(now);

            PacketWriter packet = new PacketWriter(ServerMessage.Chat).Add(player.Account.Id).Add(clean);
            player.Send(packet);
            Broadcast(player, packet);
            foreach (Player other in player.Instance.Players)
            {
                if (!CanSee(player, other)) continue;
                other.HeardMessages.Enqueue($"{player.Account.Id} {player.Account.Name} : {text}");
                if (other.HeardMessages.Count > HeardMessagesKept) other.HeardMessages.Dequeue();
            }
        }

        void AskFriend(Player player, string id)
        {
            Account other = store.Find(id), me = player.Account;
            if (other == null || other == me || me.Friends.Contains(id)) return;
            if (me.FriendRequests.Contains(id))
            {
                AcceptFriend(player, id);
                return;
            }
            // Réponse identique en cas de blocage : la personne bloquée n'a pas à le savoir.
            player.Notify($"Demande envoyée à {other.Name}.");
            if (me.Blocked.Contains(id) || other.Blocked.Contains(me.Id) || other.FriendRequests.Count >= MaxFriends) return;
            if (!other.FriendRequests.Add(me.Id)) return;
            Save(other);
            Player online = players.GetValueOrDefault(id);
            online?.Notify($"{me.Name} veut devenir ton ami.");
            SendFriends(online);
        }

        void AcceptFriend(Player player, string id)
        {
            Account other = store.Find(id), me = player.Account;
            if (other == null || !me.FriendRequests.Remove(id)) return;
            if (me.Friends.Count >= MaxFriends || other.Friends.Count >= MaxFriends)
            {
                player.Notify("Liste d'amis pleine.");
                return;
            }
            me.Friends.Add(id);
            other.Friends.Add(me.Id);
            other.FriendRequests.Remove(me.Id);
            Save(other);
            player.Notify($"{other.Name} et toi êtes amis !");
            Player online = players.GetValueOrDefault(id);
            online?.Notify($"{me.Name} et toi êtes amis !");
            SendFriends(player);
            SendFriends(online);
        }

        void RemoveFriend(Player player, string id)
        {
            Account other = store.Find(id), me = player.Account;
            if (other == null) return;
            me.FriendRequests.Remove(id);
            if (me.Friends.Remove(id))
            {
                other.Friends.Remove(me.Id);
                Save(other);
                SendFriends(players.GetValueOrDefault(id));
            }
            SendFriends(player);
        }

        void Block(Player player, string id)
        {
            Account other = store.Find(id);
            if (other == null || other == player.Account) return;
            RemoveFriend(player, id);
            if (other.FriendRequests.Remove(player.Account.Id)) Save(other);
            player.Account.Blocked.Add(id);
            Player online = players.GetValueOrDefault(id);
            if (online != null && online.Instance == player.Instance)
            {
                player.Send(new PacketWriter(ServerMessage.PlayerGone).Add(id));
                online.Send(new PacketWriter(ServerMessage.PlayerGone).Add(player.Account.Id));
            }
            SendFriends(online);
            player.Notify($"{other.Name} est bloqué.");
        }

        void JoinFriend(Player player, string id)
        {
            Player friend = players.GetValueOrDefault(id);
            if (friend == null || !player.Account.Friends.Contains(id) || friend.Instance == player.Instance) return;
            if (friend.Instance.Players.Count >= District.CapacityForFriends)
            {
                player.Notify($"Le quartier de {friend.Account.Name} est plein.");
                return;
            }
            Leave(player);
            Enter(player, friend.Instance);
            SendWelcome(player, "");
        }

        void ReportPlayer(Player player, string id, int reason)
        {
            if (store.Find(id) == null) return;
            store.Add(new Report
            {
                At = utcNow(), Reporter = player.Account.Id, Reported = id, Reason = reason, Messages = player.HeardMessages.ToList()
            });
            player.Notify("Merci. Un modérateur va regarder.");
        }

        void SendFriends(Player player)
        {
            if (player == null || !player.IsConnected) return;
            Account me = player.Account;
            var packet = new PacketWriter(ServerMessage.Friends).Add(me.FriendRequests.Count + me.Friends.Count);
            foreach (string id in me.FriendRequests) packet.Add(id).Add(store.Find(id).Name).Add((byte)FriendState.AskedMe);
            foreach (string id in me.Friends)
                packet.Add(id).Add(store.Find(id).Name).Add((byte)(players.ContainsKey(id) ? FriendState.Online : FriendState.Offline));
            player.Send(packet);
        }

        // ---------------------------------------------------------------- Vie

        static void SendLife(Player player)
        {
            World world = player.Account.World;
            var life = new LifeState
            {
                Money = world.Money, Charges = world.MonthlyCharges, Debt = world.Debt, Provisions = world.Provisions,
                Activity = world.Player.ActivityLabel, CommuneId = world.HasHome ? world.Commune.Id : "",
                JobId = world.Job?.Id ?? "", EventId = world.PendingEvent?.Id ?? ""
            };
            for (int i = 0; i < life.Needs.Length; i++) life.Needs[i] = world.Player.Needs[(NeedType)i];
            player.Send(new PacketWriter(ServerMessage.Life).Add(life));
        }

        /// <summary>À appeler plusieurs fois par seconde.</summary>
        public void Tick()
        {
            long now = Now;
            double gameTime = SharedTime.At(utcNow());
            foreach (Player player in players.Values.ToArray())
            {
                if (!player.IsConnected)
                {
                    if (now - player.LostAt > GraceMilliseconds) Remove(player);
                    continue;
                }
                if (now < player.NextLife) continue;
                player.NextLife = now + LifeMilliseconds;
                player.Account.World.AdvanceTo(gameTime, true);
                SendLife(player);
            }
        }

        void Save(Account account)
        {
            if (account.World != null) account.Life = account.World.Save();
            store.Save(account);
        }

        public void SaveAll()
        {
            foreach (Player player in players.Values) Save(player.Account);
        }
    }
}
