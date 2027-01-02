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
    public sealed partial class GameServer
    {
        /// <summary>Après une coupure, le personnage reste visible ce temps-là et sa place est gardée.</summary>
        public const int GraceMilliseconds = 45000;
        const int LifeMilliseconds = 2000;

        /// <summary>À la maison, on suit l'habitant de près ; dans la rue, sa vie avance plus lentement à l'écran.</summary>
        const int HomeMilliseconds = 250;
        /// <summary>Un tour sur 1200 dans la minute ; on en compte deux fois moins pour rattraper un retard.</summary>
        const int SaveMilliseconds = 60000, SavesPerTurn = 600;
        const int ChatWindowMilliseconds = 10000, ChatPerWindow = 5;
        const int MaxFriends = 200, HeardMessagesKept = 40;

        /// <summary>Un plat se mange avant d'en commander un autre ; évite aussi de payer deux fois en touchant vite.</summary>
        public const int MealMilliseconds = 6000;
        const float TreatSocial = 10f;

        readonly IStore store;
        readonly ChatFilter filter;
        readonly Func<DateTime> utcNow;
        readonly StartPoint start;
        readonly Dictionary<string, Player> players = new Dictionary<string, Player>();
        readonly Dictionary<string, District> districts = new Dictionary<string, District>();
        readonly List<Call> calls = new List<Call>();

        /// <summary>Compte et nom : ce que lit un jeu trop ancien pour lier sa partie à Google dans le navigateur. Posé par le serveur web ; null si Google n'est pas réglé.</summary>
        public Func<string, string, string> LinkWords;

        /// <param name="start">Autre point de départ, pour les tests.</param>
        public GameServer(IStore store, ChatFilter filter, Func<DateTime> utcNow, StartPoint start = null)
        {
            this.start = start;
            this.store = store;
            this.filter = filter;
            this.utcNow = utcNow;
            LoadAccounts();
        }

        /// <param name="block">La tranche, dans un quartier ou une cité : chacune est une rue à part.</param>
        public District DistrictOf(string communeId, int block = 1)
        {
            string key = block > 1 ? $"{communeId}/{block}" : communeId;
            if (!districts.TryGetValue(key, out District district))
            {
                districts.Add(key, district = new District(communeId == StreetMap.PrisonId ? Prison : Workplace.Inside(communeId) != null ? WorkplaceOf(communeId) : Shop.InPlan(communeId) is { } shop ? MallOf(shop) : Abidjan.City.FindPlace(communeId), block));
                if (district.Area == null && Abidjan.City.Find(communeId) != null) SyncBuildings(district);
            }
            return district;
        }

        /// <summary>La rue devant le logement de ce joueur.</summary>
        District HomeStreetOf(World world) => DistrictOf(world.StreetId, world.StreetBlock);

        public int ConnectedCount => players.Values.Count(p => p.IsConnected);
        long Now => new DateTimeOffset(utcNow()).ToUnixTimeMilliseconds();

        // ---------------------------------------------------------------- Connexion

        /// <summary>Traite le premier message d'une connexion. Renvoie le joueur, ou null s'il est refusé.</summary>
        public Player Connect(IConnection connection, PacketReader hello)
        {
            if ((ClientMessage)hello.Byte() != ClientMessage.Hello) return Refuse(connection, UpdateWords, false);
            int version = hello.Int();
            if (version != Protocol.Version) return Refuse(connection, WordsForOldGame(version, hello), false);

            ResumeMoves();
            string token = hello.Text(), name = hello.Text();
            PlayerLook look = hello.Look();
            BodyMeasures.Clamp(look);
            Closet.KeepToStart(look);
            string personaId = hello.Text();
            byte edition = hello.IsAtEnd ? (byte)0 : hello.Byte();
            string newToken = "";
            Account account;
            if (token.Length > 0)
            {
                account = store.FindByToken(Hash(token));
                if (account == null) return Refuse(connection, "Ce compte ne s'ouvre plus sur ce téléphone.");
            }
            else
            {
                newToken = NewToken();
                account = CreateAccount(name, look, personaId, Hash(newToken));
            }

            // Sa vie est dans l'autre ville, ou doit y passer.
            if (account.Step != MoveStep.None || MustMove(account))
            {
                Depart(account, connection);
                return null;
            }

            if (players.TryGetValue(account.Id, out Player player))
            {
                // Retour après une coupure, ou même compte ouvert ailleurs : la nouvelle connexion l'emporte.
                player.Connection?.Close();
                StopShift(player, "");
                player.Connection = connection;
            }
            else
            {
                account.World ??= LoadWorld(account);
                player = new Player
                {
                    Account = account, Connection = connection, NextSave = Now + SaveMilliseconds
                };
                players.Add(account.Id, player);
            }
            player.SentHome = player.SentPoses = player.SentPhone = player.SentBag = player.SentOrders = player.SentNeighbours = player.SentLove = player.SentWorks = player.SentArts = -1;
            player.ActiveAt = Now;
            player.IsShownAway = false;
            account.World.Orders.GoesInside = edition < 1;

            // Hors ligne jusqu'ici : la vie a continué sans lui.
            account.World.AdvanceTo(SharedTime.At(utcNow()), false);
            SyncPrison(player, true);
            SendWelcome(player, newToken);
            SendFriends(player);
            SendRequests(player);
            TellNews(player);
            TellMeetups(player);
            SendOutings(player);
            TellPapers(player);
            SendPapers(player);
            SendProperties(player);
            SendFirmFully(player);
            TellDuty(player);
            player.SentShift = null;
            player.SentAtms = null;
            SendShift(player);
            foreach (string friend in account.Friends) SendFriends(players.GetValueOrDefault(friend));
            // La 0.5.0 s'est signée avec une clé perdue : pour passer à la suivante, il faut la désinstaller, et donc avoir lié sa partie avant.
            if (edition < 1 && newToken.Length == 0 && LinkWords != null && !IsLinked(account)) player.Notify(LinkFirst);
            return player;
        }

        internal const string LinkFirst = "Avant d'installer la nouvelle version, lie ta partie à Google dans les réglages.";
        const string UpdateWords = "Mets le jeu à jour pour te connecter.";

        /// <summary>Premier jeu dont le salut commence comme aujourd'hui, par le secret du compte.</summary>
        const int OldestReadable = 55;

        /// <summary>
        /// Un jeu trop ancien n'entre plus, et ne montre donc plus son bouton Google. Le désinstaller effacerait le secret du compte :
        /// on lui donne une adresse courte et un code, pour lier sa partie dans le navigateur. La fenêtre de ces jeux tient trois lignes.
        /// </summary>
        string WordsForOldGame(int version, PacketReader hello)
        {
            if (version < OldestReadable || version > Protocol.Version) return UpdateWords;
            string token = hello.Text();
            Account account = token.Length > 0 ? FindByToken(token) : null;
            if (account == null) return UpdateWords;
            if (IsLinked(account)) return "Ta partie est gardée sur Google.\nInstalle la nouvelle version, puis touche « J'ai un compte ».";
            return LinkWords?.Invoke(account.Id, account.Name) ?? UpdateWords;
        }

        static Player Refuse(IConnection connection, string reason, bool canRestart = true)
        {
            connection.Send(new PacketWriter(ServerMessage.Refused).Add(reason).Add((byte)(canRestart ? 1 : 0)).ToArray());
            connection.Close();
            return null;
        }

        static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        Account CreateAccount(string name, PlayerLook look, string personaId, string tokenHash)
        {
            // Le filtre voit le nom entier : un mot interdit coupé entre prénom et nom ne passe pas.
            name = filter.Clean(name);
            name = Protocol.FullName(Protocol.FirstName(name), Protocol.FamilyName(name));
            if (name.Length == 0 || name.Contains('•') || name.Contains('[')) name = "Voisin";

            var account = new Account
            {
                Id = Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant(),
                Name = name, TokenHash = tokenHash, CreatedAt = utcNow(), Look = look,
            };
            account.World = new World(Abidjan.City, name, NewSeed(), SharedTime.At(utcNow()), personaId, start);
            account.World.Bag.KeepWorn(look);
            if (Town == Town.Youth) account.World.Law.Close();
            Listen(account);
            List(account);
            Save(account);
            return account;
        }

        World LoadWorld(Account account)
        {
            account.World = World.Load(Abidjan.City, account.Life, NewSeed());
            // Seul le compte ouvre l'amour, jamais la partie enregistrée.
            if (MayLove(account)) account.World.Love.Open();
            account.World.Love.SetTaken(CoupleOf(account) != null);
            if (Town == Town.Youth) account.World.Law.Close();
            account.World.Bag.KeepWorn(account.Look);
            Listen(account);
            return account.World;
        }

        void Listen(Account account)
        {
            account.World.Message += text =>
            {
                if (players.TryGetValue(account.Id, out Player player)) player.Notify(text);
            };
            ListenCivic(account);
            ListenProperties(account);
            account.World.Love.Shown += (person, gesture) => ShowTender(account, person, gesture);
        }

        static int NewSeed() => RandomNumberGenerator.GetInt32(int.MaxValue);

        void SendWelcome(Player player, string newToken)
        {
            player.Send(new PacketWriter(ServerMessage.Welcome).Add(player.Account.Id).Add(player.Account.Name).Add(newToken)
                .Add(player.Account.Look).Add(Now).Add(player.Account.LastAction)
                .Add((byte)(player.Account.GoogleId != null ? 1 : 0)));
            SendCard(player);
            SendPlace(player);
            if (player.FollowsTown) SendTownTalk(player);
            if (Town == Town.Main) SendTown(player);
            SendLife(player);
            // Le téléphone n'a pas encore de partie avant « Life », et la ville des jeunes y ferme le crime.
            if (Town == Town.Youth) SendTown(player);
            SendCircle(player);
            SendFlat(player);
            SendRomances(player);
            SendAskBirth(player);
            SendDesk(player);
            if (player.Account.TownNotes.Count > 0) SendTownNotes(player);
            DropPastime(player);
            player.VoiceRoom = null;
            SyncVoice(player);
        }

        /// <summary>Dit au téléphone où est son joueur, et qui est là.</summary>
        void SendPlace(Player player)
        {
            if (player.Instance == null)
            {
                var home = new PacketWriter(ServerMessage.Place).Add("").Add("").Add((short)1);
                if (player.Host == null) home.Add("");
                else home.Add(player.Host.Account.Id).Add(player.Host.Account.Name).Add(player.Host.Account.Look);
                player.Send(home);
                SendTrip(player);
                return;
            }
            player.Send(new PacketWriter(ServerMessage.Place).Add(player.District.NameOf(player.Instance)).Add(player.District.Commune.Id).Add((short)player.District.Block).Add(""));
            player.Send(Here(player));
            foreach (Car car in player.Instance.Cars) player.Send(Here(car, player));
            foreach (Player other in player.Instance.Players)
                if (other != player && CanSee(player, other)) player.Send(Here(other));
            foreach (Officer officer in player.Instance.Officers) player.Send(Here(officer));
            foreach (Inmate inmate in player.Instance.Inmates) player.Send(Here(inmate));
            foreach (RemotePlayer clerk in player.Instance.Clerks) player.Send(Here(clerk));
            if (ShopOf(player) is { } shop) player.Send(ShelvesPacket(player, shop));
            foreach (Npc npc in player.Instance.Npcs) player.Send(Here(npc));
            SendGuests(player);
            SendHouses(player);
            SendBuildings(player);
            SendStreetShops(player);
            SendChase(player);
            SendTrip(player);
        }

        public void Disconnect(Player player, IConnection connection)
        {
            // Une vieille connexion qui se ferme ne doit pas couper la nouvelle.
            if (player.Connection != connection) return;
            player.Connection = null;
            player.LostAt = Now;
            StopShift(player, "");
            EndCall(player, "Appel coupé.");
            Save(player.Account);
        }

        void Remove(Player player)
        {
            QuitDuties(player);
            // Quitter le jeu en pleine poursuite compte comme une arrestation.
            if (player.IsChased) player.Account.World.Law.Arrest("Tu as disparu en pleine poursuite.");
            foreach (Player visitor in VisitorsOf(player).ToArray()) PutOutside(visitor, $"{player.Account.Name} n'est plus là, sa porte se ferme.");
            if (player.OwnCar != null) PutAway(player.OwnCar, $"{player.Account.Name} n'est plus là, sa voiture rentre au garage.");
            ForgetMeals(player);
            Leave(player);
            HideHouse(player);
            HideShops(player);
            player.Account.World.SetOutside(player.Account.World.Law.IsJailed);
            players.Remove(player.Account.Id);
            ForgetInvites(player.Account.Id);
            Save(player.Account);
            player.Account.World = null;
            foreach (string friend in player.Account.Friends) SendFriends(players.GetValueOrDefault(friend));
        }

        // ---------------------------------------------------------------- Quartier

        /// <param name="spot">Où il arrive ; à l'entrée de la rue si rien n'est donné.</param>
        void Enter(Player player, District district, Instance instance, MapPoint? spot = null)
        {
            player.Doing = 0;
            player.Seat = RemotePlayer.NoSeat;
            player.Dish = 0;
            player.District = district;
            player.Instance = instance;
            player.Walk = Walk.Standing(spot ?? StreetMap.Of(district.Commune.Id).FreeSpot(NewSeed()), Now);
            player.Account.World.SetOutside(true);
            foreach (Player other in instance.Players)
                if (CanSee(player, other)) Meet(player.Account, other.Account);
            instance.Players.Add(player);
            if (instance.Clerks.Count == 0 && ShopOf(player) != null) HireClerks(instance, StreetMap.Of(district.Commune.Id));
            if (instance.Clerks.Count == 0 && InsideOf(player) is { } work) HireColleagues(instance, StreetMap.Of(district.Commune.Id), work);
            Broadcast(player, Here(player));
            ShowHouse(player);
            ShowShops(player);
            ParkAtHome(player, instance, district);
            if (FirmOf(player.Account.Id) is { } firm) SyncStreets(firm);
        }

        void Leave(Player player)
        {
            EndStage(player);
            LeavePost(player, "");
            StopShift(player, "Tu t'éloignes : service terminé.");
            DropDuties(player);
            ForgetTrips(player);
            CloseDesk(player);
            DropPastime(player);
            LeaveHost(player);
            if (player.Instance == null) return;
            StepOut(player);
            Broadcast(player, new PacketWriter(ServerMessage.PlayerGone).Add(player.Account.Id));
            Instance left = player.Instance;
            player.District.Leave(left, player);
            player.Instance = null;
            PutAwayForgotten(left);
            if (FirmOf(player.Account.Id) is { } firm) SyncStreets(firm);
        }

        static PacketWriter Here(Player player) => new PacketWriter(ServerMessage.PlayerHere).Add(new RemotePlayer
        {
            Id = player.Account.Id, Name = player.Account.Name, Look = player.Account.Look, Walk = player.Walk,
            PersonaId = player.Account.World.Persona.Id, JobId = player.Account.World.Job?.Id ?? "", Seat = player.Seat, Dish = player.Dish,
            Wanted = player.ShownWanted, Doing = player.Doing, HomeId = player.Account.World.StreetId,
            CarId = player.Car?.Id ?? "", CarSeat = (byte)(player.Car != null ? Array.IndexOf(player.Car.Riders, player) : 0),
            OnDuty = player.OnDuty, Body = player.Body, Uniform = UniformOf(player), Carry = player.Account.World.Bag.Carry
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

        void GoOut(Player player)
        {
            World world = player.Account.World;
            // Le téléphone ressort tout seul après une coupure : pas avant d'avoir lu la facture.
            if (player.Instance != null || world.Law.IsJailed || world.Hospital.IsWakingUp || (player.Host == null && !world.HasHome)) return;
            // Depuis la maison d'un ami, on sort dans sa rue.
            bool isHome = player.Host == null;
            District district = isHome ? HomeStreetOf(world) : DistrictOf(player.HostCommune.Id, player.HostBlock);
            Leave(player);
            Enter(player, district, district.Choose(player.Account), isHome ? world.StreetLot != null || world.HomePlot >= 0 ? Doors.HomeOf(world, player.Account.Id) : (MapPoint?)null : player.HostDoor);
            SendPlace(player);
        }

        void GoHome(Player player)
        {
            if ((player.Instance == null && player.Host == null) || player.Account.World.Law.IsJailed) return;
            if (player.IsChased)
            {
                player.Notify("Pas maintenant : la police te suit. Sème-la d'abord.");
                return;
            }
            Leave(player);
            World world = player.Account.World;
            world.SetOutside(false);
            SendPlace(player);
        }

        // ---------------------------------------------------------------- Messages du téléphone

        public void Receive(Player player, PacketReader packet)
        {
            // Parti ou supprimé : ce que son téléphone envoie encore ne compte plus.
            if (player.Account.Step >= MoveStep.Ready) return;
            var message = (ClientMessage)packet.Byte();
            // Le téléphone envoie « Ping » tout seul : ce n'est pas un signe de vie du joueur.
            if (message != ClientMessage.Ping) player.ActiveAt = Now;
            switch (message)
            {
                case ClientMessage.Ping:
                    player.Send(new PacketWriter(ServerMessage.Pong).Add(packet.Long()).Add(Now));
                    break;
                case ClientMessage.Move:
                    var goal = new MapPoint(packet.Float(), packet.Float());
                    if (player.Stage == null && MayMove(player)) Move(player, goal);
                    break;
                case ClientMessage.Stroll:
                    var told = new MapPoint(packet.Float(), packet.Float());
                    int heading = packet.Short(), pace = packet.Byte();
                    if (player.Stage == null && (pace == 0 || MayMove(player))) Stroll(player, told, heading, pace);
                    break;
                case ClientMessage.Drive: DriveCar(player, packet); break;
                case ClientMessage.Action:
                    var action = new ClientAction { Number = packet.Int(), Kind = (ActionKind)(ushort)packet.Short(), Text = packet.Text(), Value = packet.Int() };
                    // Déjà appliquée avant une coupure : on confirme sans la refaire.
                    if (action.Number > player.Account.LastAction)
                    {
                        if (action.Kind == ActionKind.EraseAccount && Protocol.IsEraseWord(action.Text))
                        {
                            Erase(player.Account);
                            return;
                        }
                        player.Account.LastAction = action.Number;
                        player.Account.World.AdvanceTo(SharedTime.At(utcNow()), true);
                        SyncHospital(player);
                        Apply(player, action);
                        // Les gestes sans conséquence durable attendent la sauvegarde de chaque minute.
                        if (!IsLight(action.Kind)) Save(player.Account);
                    }
                    player.Send(new PacketWriter(ServerMessage.ActionDone).Add(player.Account.LastAction));
                    break;
                default:
                    throw new InvalidDataException("Message inconnu.");
            }
        }

        static bool IsLight(ActionKind kind) => kind == ActionKind.Say || kind == ActionKind.DoAct || kind == ActionKind.SayPhrase || kind == ActionKind.SayToTown || kind == ActionKind.AskTownTalk || kind == ActionKind.WalkHome || kind == ActionKind.UseFurniture
            || kind == ActionKind.TalkTo || kind == ActionKind.CancelOrders || kind == ActionKind.CancelOrder || kind == ActionKind.Sit || kind == ActionKind.StandUp || kind == ActionKind.SayInCall || kind == ActionKind.AskVoice || kind == ActionKind.ReportVoice
            || kind == ActionKind.Board || kind == ActionKind.LeaveCar || kind == ActionKind.Honk || kind == ActionKind.MakeGesture || kind == ActionKind.TakeLift || kind == ActionKind.ReadNews
            || kind == ActionKind.SearchPlayers || kind == ActionKind.SeePlayer || kind == ActionKind.SeeFriends || kind == ActionKind.SeeCivic
            || kind == ActionKind.AskProperties || kind == ActionKind.AskMarket || kind == ActionKind.AskFestivals || kind == ActionKind.AskGang || kind == ActionKind.AskInquiries || kind == ActionKind.AskTownHall || kind == ActionKind.AskStars || kind == ActionKind.SeeStar
            || kind == ActionKind.AskCompany || kind == ActionKind.WorkInCompany || kind == ActionKind.ServeOrder || kind == ActionKind.GoToCompany || kind == ActionKind.VisitPlot || kind == ActionKind.EnterHotel;

        void Move(Player player, MapPoint target)
        {
            if (player.Instance == null || player.Car != null) return;
            player.Boarding = null;
            player.OpeningTrunk = false;
            player.Walk.At(Now, out MapPoint position, out _);
            player.IsRunning = false;
            if (BringBack(player, position)) return;
            if (WalkOut(player, position, target)) return;
            MapPoint[] path = StreetMap.Of(player.District.Commune.Id).FindPath(position, target, ParkedIn(player.Instance));
            if (path != null) StartWalk(player, path);
        }

        /// <summary>Dans un mur, plus aucun pas n'est permis : on le remet tout de suite là où l'on peut marcher.</summary>
        bool BringBack(Player player, MapPoint place)
        {
            StreetMap street = StreetMap.Of(player.District.Commune.Id);
            if (street.IsFree(place)) return false;
            StartWalk(player, new[] { street.WayOut(place) });
            return true;
        }

        /// <summary>Ce que le téléphone peut avancer sur le serveur, en mètres et en mètres par seconde : l'écart du réseau, pas une course gratuite.</summary>
        const float MaxLead = 1.5f, LeadPerSecond = 0.5f;

        /// <summary>Le joystick : tout droit, ou le long des murs. Le joueur est là où il le dit si c'est possible ; sinon on le remet à sa place.</summary>
        void Stroll(Player player, MapPoint told, int heading, int pace)
        {
            if (player.Instance == null || player.Car != null || float.IsNaN(told.X) || float.IsNaN(told.Y) || pace > 2) return;
            long now = Now;
            player.Boarding = null;
            player.OpeningTrunk = false;
            bool isUp = player.Seat != RemotePlayer.NoSeat || player.Doing != 0;
            if (pace == 0 && (isUp || player.Leaving != null || !player.IsStrolling)) return;
            StreetMap street = StreetMap.Of(player.District.Commune.Id);
            player.Walk.At(now, out MapPoint place, out _);
            player.Lead = Math.Min(MaxLead, player.Lead + (now - player.LeadAt) / 1000f * LeadPerSecond);
            player.LeadAt = now;
            float gap = StreetMap.Distance(place, told);
            bool isTrusted = gap <= player.Lead && (gap < 0.05f || street.CanStep(place, told));
            if (isTrusted)
            {
                player.Lead -= gap;
                place = told;
            }
            if (BringBack(player, place)) return;
            player.IsRunning = pace == 2;
            float meters = SpeedOf(player) * Walk.StrollSeconds;
            MapPoint way = CarState.Direction(heading);
            var goal = new MapPoint(place.X + way.X * meters, place.Y + way.Y * meters);
            if (pace > 0 && Abidjan.City.FindPlace(street.CommuneId) != null && Roads.Of(street.CommuneId).StrollOut(place, goal) is RoadExit exit)
            {
                // Il sort déjà par là : on le laisse finir.
                if (player.Leaving == exit) return;
                if (WalkOut(player, place, goal)) return;
            }
            MapPoint? end = pace == 0 ? null : street.Stroll(place, heading, meters, ParkedIn(player.Instance));
            StartWalk(player, end == null ? new[] { place } : new[] { place, end.Value }, isTrusted && !isUp);
            player.IsStrolling = pace > 0;
        }

        /// <param name="isKnown">Son téléphone le montre déjà.</param>
        void StartWalk(Player player, MapPoint[] path, bool isKnown = false)
        {
            player.IsStrolling = false;
            player.Leaving = null;
            player.Walk = new Walk(path, Now, SpeedOf(player));
            if (player.Seat != RemotePlayer.NoSeat || player.Doing != 0)
            {
                player.Seat = RemotePlayer.NoSeat;
                player.Dish = player.Doing = 0;
                player.TaskEnds = 0;
                ShowToAll(player);
                return;
            }
            PacketWriter packet = new PacketWriter(ServerMessage.PlayerWalks).Add(player.Account.Id).Add(player.Walk);
            if (!isKnown) player.Send(packet);
            Broadcast(player, packet);
        }

        /// <summary>Renvoie la fiche complète du joueur, à lui comme aux autres.</summary>
        void ShowToAll(Player player)
        {
            PacketWriter here = Here(player);
            player.Send(here);
            Broadcast(player, here);
        }

        // ---------------------------------------------------------------- Maquis

        void Sit(Player player, int seat)
        {
            if (player.Instance == null || player.Car != null || seat < 0 || seat == player.Seat) return;
            StreetMap street = StreetMap.Of(player.District.Commune.Id);
            if (seat >= street.Seats.Count) return;
            // Vaut aussi pour quelqu'un que l'on ne voit pas : la chaise est vraiment occupée.
            if (player.Instance.Players.Exists(other => other.Seat == seat))
            {
                player.Notify("Cette place est déjà prise.");
                return;
            }
            player.Walk.At(Now, out MapPoint position, out _);
            MapPoint[] path = street.FindPath(position, street.Seats[seat].Access);
            if (path == null) return;
            player.Walk = new Walk(path, Now);
            player.Seat = (byte)seat;
            player.Dish = 0;
            ShowToAll(player);
        }

        void StandUp(Player player)
        {
            if (player.Seat == RemotePlayer.NoSeat) return;
            player.Seat = RemotePlayer.NoSeat;
            player.Dish = 0;
            ShowToAll(player);
        }

        /// <summary>Assis, et plus en chemin vers sa chaise.</summary>
        bool IsSeated(Player player) => player.Instance != null && player.Seat != RemotePlayer.NoSeat && !player.Walk.At(Now, out _, out _);

        /// <summary>Les autres joueurs assis à sa table, sauf ceux qu'un blocage sépare de lui.</summary>
        List<Player> TableOf(Player player)
        {
            var seats = StreetMap.Of(player.District.Commune.Id).Seats;
            return player.Instance.Players.FindAll(other => other != player && IsSeated(other) && CanSee(player, other)
                && seats[other.Seat].Table == seats[player.Seat].Table);
        }

        bool CanOrder(Player player)
        {
            if (!IsSeated(player)) return false;
            if (Now >= player.EatsUntil) return true;
            player.Notify("Finis d'abord ce que tu as commandé.");
            return false;
        }

        /// <param name="withWave">Payer par QR code avec La Vague plutôt qu'en liquide.</param>
        void OrderDish(Player player, Dish dish, bool withWave)
        {
            if (dish == null || !CanOrder(player)) return;
            if (!player.Account.World.Eat(dish, withWave, DishPrice(player, dish.Price)))
            {
                player.Notify(withWave ? "Solde La Vague insuffisant." : "Pas assez de liquide.");
                return;
            }
            Serve(player, dish);
        }

        void Serve(Player player, Dish dish)
        {
            player.EatsUntil = Now + MealMilliseconds;
            for (int i = 0; i < Dish.All.Count; i++)
                if (Dish.All[i] == dish) player.Dish = (byte)(i + 1);
            ShowToAll(player);
        }

        void TreatTable(Player player, Dish drink, bool withWave)
        {
            if (drink == null || !drink.IsDrink || !CanOrder(player)) return;
            List<Player> guests = TableOf(player);
            if (guests.Count == 0) player.Notify("Tu es seul à cette table.");
            else if (withWave && !player.Account.World.Wave.TryPay(DishPrice(player, drink.Price) * guests.Count, "Tournée au maquis")) player.Notify("Solde La Vague insuffisant.");
            else if (!withWave && !player.Account.World.TrySpend(DishPrice(player, drink.Price) * guests.Count)) player.Notify("Pas assez de liquide.");
            else
            {
                player.EatsUntil = Now + MealMilliseconds;
                player.Account.World.Player.Needs[NeedType.Social] += TreatSocial * guests.Count;
                foreach (Player guest in guests)
                {
                    drink.ApplyTo(guest.Account.World.Player.Needs);
                    guest.Notify($"{player.Account.Name} t'offre un {drink.Name.ToLowerInvariant()}.");
                    Serve(guest, drink);
                    SendLife(guest);
                }
                player.Notify(guests.Count == 1 ? $"{guests[0].Account.Name} te remercie !" : "Toute la table te remercie !");
            }
        }

        void Apply(Player player, ClientAction action)
        {
            World world = player.Account.World;
            if (IsHeldAtHome(player, action.Kind))
            {
                SendLife(player);
                return;
            }
            if (HasHandsFull(player, action))
            {
                SendLife(player);
                return;
            }
            // Une facture ou un contrat se refuse toujours.
            bool isRefusal = action.Value == 0 && (action.Kind == ActionKind.AnswerBill || action.Kind == ActionKind.AnswerDeal || action.Kind == ActionKind.AnswerCompany);
            if (world.Law.IsJailed && !isRefusal && !IsAllowedInPrison(action.Kind))
            {
                player.Notify("Pas depuis la prison.");
                SendLife(player);
                return;
            }
            if (ApplyDuty(player, action) || ApplyCivic(player, action) || ApplyTownHall(player, action) || ApplyArts(player, action))
            {
                SendLife(player);
                return;
            }
            if (ApplySocial(player, action) || ApplyActing(player, action) || ApplyCompany(player, action) || ApplyGang(player, action) || ApplyFestival(player, action)) return;
            if (ApplyPhone(player, action) || ApplyCircle(player, action) || ApplyHousehold(player, action) || ApplyFamily(player, action) || ApplyLove(player, action) || ApplyDesk(player, action) || ApplyPastime(player, action)
                || ApplyHousing(player, action) || ApplyProperty(player, action) || ApplyBusiness(player, action) || ApplyCar(player, action) || ApplyTrip(player, action) || ApplyPapers(player, action) || ApplyDeals(player, action))
            {
                SendLife(player);
                return;
            }
            switch (action.Kind)
            {
                case ActionKind.Say: Say(player, action.Text); break;
                case ActionKind.AskTownTalk: FollowTown(player); break;
                case ActionKind.SayToTown: SayToTown(player, action.Value > 0 ? Phrase.At(action.Value - 1)?.Text ?? "" : action.Text); break;
                case ActionKind.AskFriend: AskFriend(player, action.Text); break;
                case ActionKind.AcceptFriend: AcceptFriend(player, action.Text); break;
                case ActionKind.RemoveFriend: RemoveFriend(player, action.Text); break;
                case ActionKind.Block: Block(player, action.Text); break;
                case ActionKind.Unblock: Unblock(player, action.Text); break;
                case ActionKind.JoinFriend: JoinFriend(player, action.Text); break;
                case ActionKind.Visit: Visit(player, action.Text); break;
                case ActionKind.SeeOff: SeeOff(player, action.Text); break;
                case ActionKind.SetAccess: SetAccess(player, action.Value); break;
                case ActionKind.Report: ReportPlayer(player, action.Text, action.Value); break;

                case ActionKind.MoveHome:
                    Commune commune = world.City.Find(action.Text);
                    if (commune == null || action.Value < 0 || action.Value >= Housing.Count) break;
                    if (world.LivesIn(commune, (HousingType)action.Value)) player.Notify("Tu habites déjà là.");
                    else if (!world.MoveTo(commune, (HousingType)action.Value))
                        player.Notify(world.WhyCannotMove ?? "Ce logement n'est pas dans ton budget.");
                    else TellFriends(player);
                    break;
                case ActionKind.TakeJob:
                    Job job = Job.Find(action.Text);
                    if (job == null || job == world.Job) break;
                    string refusal = world.WhyCannotTake(job);
                    if (refusal != null) player.Notify(refusal);
                    else world.TakeJob(job);
                    break;
                case ActionKind.PayHospital: world.Hospital.PayAll(); break;
                case ActionKind.LeaveHospital: world.Hospital.Leave(); break;
                case ActionKind.QuitJob:
                    if (world.Job == null) break;
                    world.QuitJob();
                    player.Notify("Tu as quitté ton travail.");
                    break;
                case ActionKind.DoActivity:
                    Activity activity = Activity.All.FirstOrDefault(a => a.Id == action.Text);
                    if (activity != null && world.HasHome) world.Do(activity);
                    break;
                case ActionKind.AnswerLesson: world.Quiz.Answer(action.Value >> 2, action.Value & 3); break;
                case ActionKind.QuitStudy: world.QuitStudy(); break;
                case ActionKind.Enroll:
                    if (action.Value >= 0 && action.Value < StudyField.All.Count) world.Enroll(StudyField.All[action.Value]);
                    break;
                case ActionKind.BuyFurniture:
                    FurnitureDefinition definition = FurnitureCatalog.All.FirstOrDefault(d => d.Id == action.Text);
                    if (definition != null && world.HasHome && action.Value >= 0)
                        world.TryBuy(definition, Protocol.DecodeCell(action.Value), Protocol.DecodeExtra(action.Value) % 4, Protocol.DecodeExtra(action.Value) / 4);
                    break;
                case ActionKind.BuyGas: world.BuyGas(); break;
                case ActionKind.AnswerEvent:
                    EventChoice[] choices = world.PendingEvent?.Choices;
                    // Text = événement affiché : une réponse en retard ne doit pas tomber sur le suivant.
                    if (choices != null && action.Text == world.PendingEvent.Id && action.Value >= 0 && action.Value < choices.Length)
                        world.Answer(choices[action.Value]);
                    break;

                case ActionKind.SellFurniture:
                    Furniture sold = world.FurnitureAt(Protocol.DecodeCell(action.Value));
                    if (world.HasHome && sold != null && world.Sell(sold)) player.Notify($"{sold.Definition.Name} : vendu {sold.Definition.ResaleValue} F");
                    break;
                case ActionKind.MoveFurniture:
                    Furniture moved = world.HasHome && int.TryParse(action.Text, out int where) ? world.FurnitureAt(Protocol.DecodeCell(where)) : null;
                    if (moved != null && action.Value >= 0) world.Move(moved, Protocol.DecodeCell(action.Value), Protocol.DecodeExtra(action.Value) % 4);
                    break;
                case ActionKind.EditHome:
                    if (Stroke.TryParse(action.Text, out Stroke stroke)) world.Draw(stroke);
                    break;
                case ActionKind.UndoEdit: world.UndoEdit(); break;
                case ActionKind.RedoEdit: world.RedoEdit(); break;
                case ActionKind.UseFurniture:
                    Furniture used = HouseOf(player).FurnitureAt(Protocol.DecodeCell(action.Value));
                    string problem = used != null ? HouseOf(player).WhyCannotUse(used, player.Host != null ? BodyOf(player) : null, FurnitureUse.At(used.Definition, int.TryParse(action.Text, out int wish) ? wish : 0)) : null;
                    // Un ancien jeu ne sait pas montrer ces usages-là : il n'envoie pas de rang.
                    if (problem == null && used != null && !used.Definition.IsUsable && action.Text.Length == 0) problem = $"{used.Definition.Name} : mets le jeu à jour pour t'en servir.";
                    if (problem != null) player.Notify(problem);
                    else if (used != null) Order(player, SimOrder.Use(used, false, int.TryParse(action.Text, out int use) ? use : 0));
                    break;
                case ActionKind.SwitchScreen:
                    // Dans la rue, on n'éteint pas la télé de chez soi.
                    string stuck = player.Instance != null ? "Tu n'es pas à la maison." : HouseOf(player).Switch(HouseOf(player).FurnitureAt(Protocol.DecodeCell(action.Value)), action.Text == "1");
                    if (stuck != null) player.Notify(stuck);
                    break;
                case ActionKind.WalkHome:
                    Cell target = Protocol.DecodeCell(action.Value);
                    if (HouseOf(player).Grid.IsFree(target)) Order(player, SimOrder.MoveTo(target));
                    break;
                case ActionKind.TalkTo: TalkTo(player, action.Text); break;
                case ActionKind.CancelOrders: BodyOf(player)?.CancelAll(); break;
                case ActionKind.CancelOrder: BodyOf(player)?.Cancel(action.Value); break;
                case ActionKind.StayWithFamily:
                    if (world.CanStayWithFamily) world.StayWithFamily();
                    else if (!world.HasHome) player.Notify("Tu as encore de quoi payer un loyer.");
                    break;
                case ActionKind.GoOut: GoOut(player); break;
                case ActionKind.GoHome: GoHome(player); break;
                case ActionKind.EndWorkDay: world.StopWorkEarly(); break;
                case ActionKind.DropWish: world.DropWish(action.Text); break;
                case ActionKind.ChooseTraits:
                    if (!world.ChooseTraits(action.Text)) player.Notify(world.Traits.AreChosen ? "Ton caractère est déjà choisi." : "Choisis trois traits qui vont ensemble.");
                    break;
                case ActionKind.SetAutonomy: world.SetFree(action.Value == 1); break;
                case ActionKind.ChooseDream:
                    if (!world.Dreams.Choose(action.Text)) player.Notify("Ce rêve n'est plus proposé.");
                    break;
                case ActionKind.TakePerk: world.Dreams.Take(Perk.Find(action.Text)); break;
                case ActionKind.ReadNews: world.Quarter.MarkRead(); break;
                case ActionKind.SayToNeighbour:
                    if (player.Instance != null) SayInStreet(player, Household.At(action.Value - 1), Topic.Find(action.Text));
                    else if (player.Host == null) world.Neighbours.Say(Topic.Find(action.Text), Household.At(action.Value - 1));
                    break;
                case ActionKind.SayToCitizen: SayToCitizen(player, action.Text, Topic.At(action.Value)); break;
                case ActionKind.VisitCitizen: VisitCitizen(player, action.Text); break;
                case ActionKind.TakeDwelling: TakeDwelling(player, action.Text, action.Value); break;
                case ActionKind.CallNeighbour:
                case ActionKind.InviteNeighbour:
                case ActionKind.MeetNeighbour:
                    Bond bond = world.Neighbours.Find(action.Text);
                    if (bond == null || !world.HasHome) break;
                    if (action.Kind == ActionKind.CallNeighbour) world.Neighbours.Call(bond);
                    // Chez un ami ou dans la rue, on rentre d'abord.
                    else if (player.Host != null || player.Instance != null) player.Notify("Rentre d'abord chez toi.");
                    else if (action.Kind == ActionKind.InviteNeighbour) world.Neighbours.Invite(bond);
                    else world.Neighbours.Meet(bond);
                    break;
                case ActionKind.MakeGesture: Perform(player, action.Text, action.Value); break;
                case ActionKind.Sit: Sit(player, action.Value); break;
                case ActionKind.StandUp: StandUp(player); break;
                case ActionKind.OrderDish: OrderDish(player, Dish.Find(action.Text), action.Value == 1); break;
                case ActionKind.TreatTable: TreatTable(player, Dish.Find(action.Text), action.Value == 1); break;
                case ActionKind.Surrender: Surrender(player); break;
                case ActionKind.Arrest: ArrestPlayer(player, action.Text); break;
                case ActionKind.CallPolice: CallPolice(player, action.Text); break;
                case ActionKind.DoInPrison: DoInPrison(player, PrisonActivity.Find(action.Text)); break;
                case ActionKind.EnterStation: EnterStation(player); break;
                case ActionKind.LeaveStation: LeaveStation(player); break;
                case ActionKind.EnterWork: EnterWork(player); break;
                case ActionKind.LeaveWork: LeaveWork(player); break;
                case ActionKind.GoToWork: GoToWork(player); break;
                case ActionKind.AnswerTask: AnswerTask(player, action.Value); break;
                case ActionKind.RobAtm: RobAtm(player, action.Value == 1); break;
                case ActionKind.TakePost: TakePost(player, action.Value == 1); break;
                case ActionKind.DoTask: DoTask(player); break;
                case ActionKind.WearUniform: WearUniform(player, action.Value == 1); break;
                case ActionKind.EnterShop: EnterShop(player); break;
                case ActionKind.LeaveShop: LeaveShop(player); break;
                case ActionKind.TakeLift: TakeLift(player, action.Value); break;
                case ActionKind.OrderOnline: OrderOnline(player, action.Text, action.Value == 1); break;
                case ActionKind.BuyBasket: BuyBasket(player, action.Text, action.Value == 1); break;
                case ActionKind.ReturnGood: ReturnGood(player, action.Text, action.Value); break;
                case ActionKind.UseGood: UseGood(player, action.Text); break;
                case ActionKind.UnpackBag: UnpackBag(player); break;
                case ActionKind.Wear: Wear(player, action.Text); break;
                case ActionKind.Haggle: Haggle(player, Shop.FindGood(action.Text), action.Value); break;
                case ActionKind.ReportTheft:
                    if (IsAt(player, PlaceUse.Complain)) world.Law.ReportTheft();
                    break;
                case ActionKind.Accuse: Accuse(player, action.Text); break;
                case ActionKind.VisitPrisoner: VisitPrisoner(player, action.Text); break;
                case ActionKind.AskVoice: AskVoice(player, action.Text, action.Value); break;
                case ActionKind.ReportVoice: HearReport(player, action.Text, action.Value); break;
            }
            SendLife(player);
        }

        static void Order(Player player, SimOrder order)
        {
            SimAgent body = BodyOf(player);
            if (body == null || !HouseOf(player).HasHome || player.Instance != null) return;
            if (body.Command(order)) return;
            player.Notify(body.State == SimState.Away ? $"{body.Name} n'est pas à la maison." : $"{body.Name} a déjà trop de choses à faire.");
        }

        // ---------------------------------------------------------------- Discussion et relations

        void Say(Player player, string text)
        {
            if (player.Instance == null && Housemates(player).Count == 0) return;
            long now = Now;
            if (!MaySay(player, text) || !IsCalm(player)) return;
            if (text.Length > Protocol.MaxChatLength) text = text[..Protocol.MaxChatLength];
            string clean = filter.Clean(text);
            if (clean.Length == 0) return;
            player.Account.World.Report(Wish.SaidSomething);
            if (player.Instance == null)
            {
                SayAtHome(player, clean, text);
                return;
            }

            PacketWriter packet = new PacketWriter(ServerMessage.Chat).Add(player.Account.Id).Add(clean);
            player.Walk.At(now, out MapPoint speaker, out _);
            foreach (Player other in player.Instance.Players)
            {
                other.Walk.At(now, out MapPoint listener, out _);
                if (!CanSee(player, other) || StreetMap.Distance(speaker, listener) > Protocol.HearingMeters) continue;
                other.Send(packet);
                Remember(other, player, text);
            }
        }

        /// <summary>Garde les derniers messages entendus, au cas où ce joueur ferait un signalement.</summary>
        static void Remember(Player listener, Player speaker, string text)
        {
            listener.HeardMessages.Enqueue($"{speaker.Account.Id} {speaker.Account.Name} : {text}");
            if (listener.HeardMessages.Count > HeardMessagesKept) listener.HeardMessages.Dequeue();
        }

        void RemoveFriend(Player player, string id)
        {
            Account other = store.Find(id), me = player.Account;
            if (other == null) return;
            RefuseFriend(me, id);
            if (player.Call != null && player.Call.Other(player).Account.Id == id) EndCall(player, "Appel terminé.");
            ForgetRomance(me, other);
            ForgetFlat(me, other);
            ForgetOutings(me, other);
            ForgetFirmOffers(me, other);
            if (me.Friends.Remove(id))
            {
                EndVisits(player, id);
                other.Friends.Remove(me.Id);
                ForgetPapers(me, other);
                Forget(me, other);
                Forget(other, me);
                Save(other);
                SendFriends(players.GetValueOrDefault(id));
                SendRequests(players.GetValueOrDefault(id));
            }
            SendFriends(player);
            SendRequests(player);
        }

        void Block(Player player, string id)
        {
            Account other = store.Find(id);
            if (other == null || other == player.Account) return;
            RemoveFriend(player, id);
            ForgetPapers(player.Account, other);
            // Fermée, mais pas oubliée : bloquer puis débloquer n'efface pas la semaine d'attente.
            if (player.Account.AskedTo.TryGetValue(id, out SentRequest sent)) sent.IsOpen = false;
            TakeBack(player.Account, other);
            player.Account.Blocked.Add(id);
            Player online = players.GetValueOrDefault(id);
            if (online != null && online.Instance != null && online.Instance == player.Instance)
            {
                player.Send(new PacketWriter(ServerMessage.PlayerGone).Add(id));
                online.Send(new PacketWriter(ServerMessage.PlayerGone).Add(player.Account.Id));
            }
            if (online != null)
            {
                ShowHouseTo(player, online);
                ShowShopsTo(player, online);
                ShowHouseTo(online, player);
                ShowShopsTo(online, player);
            }
            SendBuildings(player);
            SendBuildings(online);
            ShowFirmsTo(player);
            ShowFirmsTo(online);
            SendFriends(online);
            SendFriends(player);
            SendRequests(player);
            player.Notify($"{other.Name} est bloqué.");
        }

        void Unblock(Player player, string id)
        {
            if (!player.Account.Blocked.Remove(id)) return;
            SendFriends(player);
            Player other = players.GetValueOrDefault(id);
            SendBuildings(player);
            SendBuildings(other);
            ShowFirmsTo(player);
            ShowFirmsTo(other);
            if (other == null) return;
            ShowHouseTo(player, other);
            ShowShopsTo(player, other);
            ShowHouseTo(other, player);
            ShowShopsTo(other, player);
            if (player.Instance == null || other.Instance != player.Instance || !CanSee(player, other)) return;
            player.Send(Here(other));
            other.Send(Here(player));
        }

        /// <param name="isInvited">L'ami a lui-même proposé de venir : son lieu et son état cachés ne comptent plus.</param>
        void JoinFriend(Player player, string id, bool isInvited = false)
        {
            Player friend = players.GetValueOrDefault(id);
            // Un ami qui se dit hors ligne l'est pour tout le monde.
            if (friend == null || !player.Account.Friends.Contains(id) || !isInvited && StateFor(player.Account, friend.Account) == FriendState.Offline) return;
            if (!isInvited && friend.Account.ShowsPlaceTo == Audience.Nobody)
            {
                player.Notify($"{friend.Account.Name} ne montre pas où il est.");
                return;
            }
            if (friend.Instance == null)
            {
                if (friend.Host == null) Visit(player, id, isInvited);
                else player.Notify($"{friend.Account.Name} est en visite chez quelqu'un.");
                return;
            }
            if (friend.Instance == player.Instance) return;
            if (friend.Account.World.Law.IsJailed || player.IsChased)
            {
                player.Notify(player.IsChased ? "Pas maintenant : la police te suit." : $"{friend.Account.Name} est en prison.");
                return;
            }
            if (friend.Instance.Players.Count >= District.CapacityForFriends)
            {
                player.Notify($"Le quartier de {friend.Account.Name} est plein.");
                return;
            }
            Leave(player);
            Enter(player, friend.District, friend.Instance);
            SendPlace(player);
        }

        void ReportPlayer(Player player, string id, int reason)
        {
            if (store.Find(id) == null) return;
            if (!player.Reported.Add(id))
            {
                player.Notify("Tu as déjà signalé ce joueur.");
                return;
            }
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
            // Quelqu'un parti dans l'autre ville : ce compte-ci ne l'apprend qu'à son retour.
            me.Blocked.RemoveWhere(id => store.Find(id) == null);
            me.FriendRequests.RemoveWhere(id => store.Find(id) == null);
            var packet = new PacketWriter(ServerMessage.Friends).Add(me.FriendRequests.Count + me.Friends.Count + me.Blocked.Count);
            void Add(string id, FriendState state)
            {
                Account other = store.Find(id);
                // Le numéro ne se donne qu'aux amis.
                SimCard sim = me.Friends.Contains(id) ? SimOf(other) : null;
                packet.Add(id).Add(other.Name).Add((byte)state).Add(sim?.operatorId).Add(sim?.number).Add((byte)me.Unread.GetValueOrDefault(id));
                // La maison d'un ami ne se visite que quand il est là.
                bool isFlatmate = other.World != null && other.World.Household.FlatmateId == me.Id;
                World life = me.Friends.Contains(id) && players.ContainsKey(id) && (isFlatmate || other.ShowsStateTo != Audience.Nobody) ? other.World : null;
                packet.Add(life?.StreetId).Add((byte)(life != null && life.HasHome && (life.IsHomeOpen || isFlatmate) ? 1 : 0));
                packet.Add((byte)(me.Friends.Contains(id) && other.ShowsPlaceTo != Audience.Nobody ? 1 : 0));
            }
            foreach (string id in me.FriendRequests) Add(id, FriendState.AskedMe);
            foreach (string id in me.Friends) Add(id, StateFor(me, store.Find(id)));
            foreach (string id in me.Blocked) Add(id, FriendState.Blocked);
            player.Send(packet);
        }

        // ---------------------------------------------------------------- Vie

        void SendLife(Player player)
        {
            player.NextFullLife = Now + LifeMilliseconds;
            // Avant la vie, pour que l'événement qu'elle ouvre trouve ses prénoms. À la connexion, le téléphone n'a encore rien où le ranger.
            if (player.SentLove >= 0) SendLove(player);
            player.Send(new PacketWriter(ServerMessage.Life).AddLife(player.Account.World.Save()));
            SendChanges(player);
        }

        /// <summary>Le logement et les gestes ne partent que lorsqu'ils changent.</summary>
        void SendChanges(Player player)
        {
            World world = player.Account.World, house = HouseOf(player);
            if (player.SentHome != house.HomeVersion)
            {
                player.SentHome = house.HomeVersion;
                player.SentPoses = -1;
                player.Send(new PacketWriter(ServerMessage.Home).AddHome(house.Save()));
            }
            if (player.SentPhone != world.Phone.Version)
            {
                player.SentPhone = world.Phone.Version;
                player.Send(new PacketWriter(ServerMessage.Phone).AddPhone(world.Save()));
            }
            if (player.SentBag != world.Bag.Version)
            {
                player.SentBag = world.Bag.Version;
                player.Send(new PacketWriter(ServerMessage.Bag).AddBag(world.Save()).Add(player.Account.Look));
                if (player.ShownCarry != world.Bag.Carry && player.Instance != null) ShowToAll(player);
                player.ShownCarry = world.Bag.Carry;
            }
            if (player.SentOrders != world.Orders.Version && (player.SentOrders >= 0 || !world.Orders.IsEmpty))
            {
                player.SentOrders = world.Orders.Version;
                player.Send(new PacketWriter(ServerMessage.Orders).AddOrders(world.Save()));
            }
            if (player.SentArts != world.Arts.Version && (player.SentArts >= 0 || !world.Arts.IsEmpty))
            {
                player.SentArts = world.Arts.Version;
                player.Send(new PacketWriter(ServerMessage.Arts).AddArts(world.Save()));
                NoteStar(player.Account);
            }
            if (player.SentNeighbours != world.Neighbours.Version)
            {
                player.SentNeighbours = world.Neighbours.Version;
                player.Send(new PacketWriter(ServerMessage.Neighbours).AddNeighbours(world.Save()));
            }
            SendLove(player);
            if (player.SentPoses == house.PoseVersion) return;
            player.SentPoses = house.PoseVersion;
            var poses = house.Poses(Now);
            var packet = new PacketWriter(ServerMessage.Sims).Add((byte)(house.IsOutside ? 1 : 0)).Add((byte)poses.Count);
            foreach (SimPose pose in poses) packet.Add(pose);
            player.Send(packet.AddPlates(house.Meals.Plates));
        }

        /// <summary>À appeler plusieurs fois par seconde.</summary>
        public void Tick()
        {
            long now = Now;
            double gameTime = SharedTime.At(utcNow());
            TickMoves(now);
            TickBorders(now);
            TickPolice(now);
            TickCalls(now);
            TickVoice(now);
            TickCars(now);
            TickTraffic(now);
            TickTrips(now);
            TickVisits();
            TickCitizens(gameTime);
            TickGift();
            TickShops(now);
            TickColleagues(now);
            TickCircles();
            TickFlats();
            TickRomances(now);
            TickDesks(now);
            TickOutings(now);
            TickPapers(now);
            TickDuties(now);
            TickWork(now);
            TickStages(now);
            TickAtms(now);
            TickCivic(now);
            TickProperties(now);
            TickFirms(now);
            TickGangs(now);
            TickFestivals(now);
            foreach (Player player in players.Values.ToArray())
            {
                SyncAway(player);
                if (!player.IsConnected)
                {
                    if (now - player.LostAt > GraceMilliseconds) Remove(player);
                    continue;
                }
                if (now < player.NextLife) continue;
                // Une maison avec des visiteurs avance vite, même quand l'habitant est dans la rue.
                bool isHome = player.Instance == null || player.Account.World.VisitorCount > 0;
                player.NextLife = now + (isHome ? HomeMilliseconds : LifeMilliseconds);
                player.Account.World.AdvanceTo(gameTime, true);
                SyncHospital(player);
                SyncPrison(player);
                if (player.HouseVersion != player.Account.World.HomeVersion) ShowHouse(player);
                SyncLots(player.Account);
                if (IsSeated(player) && TableOf(player).Count > 0)
                    player.Account.World.ShareTable((float)(LifeMilliseconds / 1000.0 * SharedTime.GameMinutesPerSecond));
                if (!isHome || now >= player.NextFullLife) SendLife(player);
                else SendChanges(player);
            }
        }

        // ---------------------------------------------------------------- Récupération du compte (voir GoogleAccounts)

        /// <summary>Null pour un compte en route vers l'autre ville, ou parti.</summary>
        public Account FindByToken(string token) => store.FindByToken(Hash(token)) is { Step: MoveStep.None } account ? account : null;

        /// <summary>Renvoie null si c'est fait, sinon la raison du refus.</summary>
        public string LinkGoogle(string accountId, string googleId)
        {
            Account owner = store.FindByGoogle(googleId), account = store.Find(accountId);
            if (account == null) return NotHere;
            if (owner == account) return null;
            if (owner != null) return AccountLink.TakenWords;
            if (account.GoogleId != null) return "Ton personnage est déjà lié à un autre compte Google.";
            account.GoogleId = googleId;
            Save(account);
            return null;
        }

        /// <summary>Donne un nouveau secret au téléphone qui a prouvé son compte Google ; l'ancien téléphone est déconnecté.</summary>
        public string Recover(string googleId)
        {
            Account account = store.FindByGoogle(googleId);
            if (account == null || account.Step != MoveStep.None) return null;
            string token = NewToken();
            account.TokenHash = Hash(token);
            Save(account);
            if (players.TryGetValue(account.Id, out Player player))
            {
                IConnection old = player.Connection;
                if (old != null)
                {
                    Refuse(old, "Ton compte vient d'être ouvert sur un autre téléphone.");
                    Disconnect(player, old);
                }
            }
            return token;
        }

        static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        void Save(Account account)
        {
            if (account.World != null) account.Life = account.World.Save();
            store.Save(account);
        }

        /// <summary>Enregistre quelques joueurs connectés, chacun une fois par minute : les enregistrer tous d'un coup figerait le jeu.</summary>
        public void SaveSome()
        {
            int left = 1 + players.Count / SavesPerTurn;
            foreach (Player player in players.Values)
            {
                if (Now < player.NextSave) continue;
                player.NextSave = Now + SaveMilliseconds;
                Save(player.Account);
                if (--left == 0) break;
            }
            store.Rest();
        }

        public void SaveAll()
        {
            if (isFirmDirty) SaveFirms();
            foreach (Player player in players.Values) Save(player.Account);
        }
    }
}
