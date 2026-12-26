using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SimsBabi.Core.Online
{
    public static class Protocol
    {
        /// <summary>À augmenter à chaque changement incompatible : le serveur refuse les anciennes versions.</summary>
        public const int Version = 10;
        public const int MaxPacketBytes = 16 * 1024;
        public const int MaxNameLength = 14;
        public const int MaxChatLength = 120;

        /// <summary>Au-delà de cette distance, on n'entend plus quelqu'un parler dans la rue.</summary>
        public const float HearingMeters = 15f;

        /// <summary>Le téléphone parle au moins toutes les 3 s ; après 10 s de silence, la connexion est jugée perdue.</summary>
        public const int PingMilliseconds = 3000;
        public const int SilenceMilliseconds = 10000;

        /// <summary>Une case, un mur ou un meuble tournent dans un seul nombre.</summary>
        public static int Encode(Cell cell, int extra = 0) => cell.X + 1 + (cell.Y + 1) * 100 + extra * 10000;

        public static Cell DecodeCell(int value) => new Cell(value % 100 - 1, value / 100 % 100 - 1);
        public static int DecodeExtra(int value) => value / 10000;
    }

    /// <summary>Du téléphone vers le serveur.</summary>
    public enum ClientMessage : byte { Hello, Ping, Move, Action }

    /// <summary>
    /// Actions numérotées : renvoyées après une coupure, elles ne s'appliquent qu'une fois.
    /// Text et Number dépendent de l'action.
    /// </summary>
    public enum ActionKind : byte
    {
        /// <summary>Text = message.</summary>
        Say,
        /// <summary>Text = joueur, pour les six actions suivantes.</summary>
        AskFriend, AcceptFriend, RemoveFriend, Block, Unblock, JoinFriend,
        /// <summary>Text = joueur, Number = motif.</summary>
        Report,
        /// <summary>Text = commune, Number = type de logement.</summary>
        MoveHome,
        /// <summary>Text = métier.</summary>
        TakeJob,
        /// <summary>Text = activité.</summary>
        DoActivity,
        /// <summary>Text = meuble, Number = case et rotation (Protocol.Encode).</summary>
        BuyFurniture,
        BuyGas,
        /// <summary>Text = événement, Number = numéro du choix.</summary>
        AnswerEvent,
        /// <summary>Number = une case du meuble, pour les deux actions suivantes.</summary>
        SellFurniture, UseFurniture,
        /// <summary>Number = case, et 1 en plus pour un mur vertical. Construit ou démolit.</summary>
        ToggleWall,
        /// <summary>Number = case de la maison.</summary>
        WalkHome,
        TalkToGuest,
        /// <summary>Arrête ce que l'habitant fait.</summary>
        CancelOrders,
        StayWithFamily,
        /// <summary>Passer de la maison à la rue de sa commune, et retour.</summary>
        GoOut, GoHome,
        /// <summary>Text = souhait à remplacer par un autre.</summary>
        DropWish,
        /// <summary>Number = chaise (rang dans StreetMap.Seats).</summary>
        Sit,
        StandUp,
        /// <summary>Text = plat.</summary>
        OrderDish,
        /// <summary>Text = boisson, offerte aux autres joueurs de la table.</summary>
        TreatTable,
        /// <summary>S'inscrire au diplôme suivant d'une filière. Number = rang dans StudyField.All.</summary>
        Enroll,
        /// <summary>Se livrer à la police : la peine est divisée par deux.</summary>
        Surrender,
        /// <summary>Text = joueur recherché, à portée de main. Réservé aux policiers.</summary>
        Arrest,
        /// <summary>Text = joueur recherché : les policiers du quartier viennent vers lui.</summary>
        CallPolice,
        /// <summary>Text = occupation (PrisonActivity), devant l'endroit où elle se fait.</summary>
        DoInPrison,
        /// <summary>Entrer au commissariat devant sa porte, en ressortir.</summary>
        EnterStation, LeaveStation,
        /// <summary>À l'accueil du commissariat : plainte contre X pour le dernier vol, ou contre un joueur (Text).</summary>
        ReportTheft, Accuse,
        /// <summary>Devant la prison : Text = ami détenu, à qui l'on apporte un repas.</summary>
        VisitPrisoner,
    }

    /// <summary>Du serveur vers le téléphone.</summary>
    public enum ServerMessage : byte { Welcome, Refused, Pong, PlayerHere, PlayerGone, PlayerWalks, Chat, Life, Friends, Notice, ActionDone, Place, Home, Sims, Chase }

    /// <summary>Blocked n'est pas un ami : c'est un joueur que l'on a bloqué.</summary>
    public enum FriendState : byte { Offline, Online, AskedMe, Blocked, Jailed }

    /// <summary>Apparence d'un personnage : des numéros dans les listes de l'affichage, qui ramène les valeurs inconnues dans ses listes.</summary>
    public sealed class PlayerLook
    {
        /// <summary>Nombre de curseurs du visage et du corps.</summary>
        public const int ShapeCount = 19;
        public const byte NeutralShape = 128;

        /// <summary>0 = femme, 1 = homme.</summary>
        public byte Sex;
        public byte Skin, Eyes, Brows, Hair, HairColor, Beard;
        public byte Top, TopColor, Bottom, BottomColor, Shoes, ShoesColor;

        /// <summary>Taille en centimètres et poids en kilos.</summary>
        public byte Height = 170, Weight = 65;

        /// <summary>Un curseur par octet, de 0 à 255.</summary>
        public byte[] Shape = NewShape();

        static byte[] NewShape()
        {
            var shape = new byte[ShapeCount];
            for (int i = 0; i < shape.Length; i++) shape[i] = NeutralShape;
            return shape;
        }
    }

    public sealed class ClientAction
    {
        public int Number;
        public ActionKind Kind;
        public string Text = "";
        public int Value;
    }

    public sealed class RemotePlayer
    {
        public string Id;
        public string Name;
        public PlayerLook Look;

        /// <summary>Persona et métier, montrés sur sa fiche ; le métier peut être vide.</summary>
        public string PersonaId = "", JobId = "";
        public Walk Walk;

        /// <summary>Chaise occupée, ou NoSeat. Il s'assoit une fois arrivé au bout de son trajet.</summary>
        public byte Seat = NoSeat;
        public const byte NoSeat = 255;

        /// <summary>Plat sur sa table : rang dans Dish.All plus un, ou 0.</summary>
        public byte Dish;

        /// <summary>Niveau de recherche, de 0 à 3 (voir Law).</summary>
        public byte Wanted;

        /// <summary>Occupation en prison (PrisonActivity.Number), ou 0.</summary>
        public byte Doing;

        /// <summary>Un policier ou un détenu géré par le serveur, pas un joueur.</summary>
        public bool IsOfficer => Id.StartsWith(OfficerPrefix, StringComparison.Ordinal);
        public bool IsExtra => IsOfficer || Id.StartsWith(InmatePrefix, StringComparison.Ordinal);
        public const string OfficerPrefix = "police-", InmatePrefix = "detenu-";
    }

    public sealed class Friend
    {
        public string Id;
        public string Name;
        public FriendState State;
    }

    /// <summary>Écriture et lecture compactes des messages.</summary>
    public sealed class PacketWriter
    {
        readonly MemoryStream stream = new MemoryStream();
        readonly BinaryWriter writer;

        public PacketWriter(ClientMessage type) : this((byte)type) { }
        public PacketWriter(ServerMessage type) : this((byte)type) { }

        PacketWriter(byte type)
        {
            writer = new BinaryWriter(stream, Encoding.UTF8);
            writer.Write(type);
        }

        public PacketWriter Add(byte value) { writer.Write(value); return this; }
        public PacketWriter Add(int value) { writer.Write(value); return this; }
        public PacketWriter Add(long value) { writer.Write(value); return this; }
        public PacketWriter Add(float value) { writer.Write(value); return this; }
        public PacketWriter Add(string value) { writer.Write(value ?? ""); return this; }

        public PacketWriter Add(PlayerLook look)
        {
            Add(look.Sex).Add(look.Skin).Add(look.Eyes).Add(look.Brows).Add(look.Hair).Add(look.HairColor).Add(look.Beard);
            Add(look.Top).Add(look.TopColor).Add(look.Bottom).Add(look.BottomColor).Add(look.Shoes).Add(look.ShoesColor).Add(look.Height).Add(look.Weight);
            for (int i = 0; i < PlayerLook.ShapeCount; i++) Add(look.Shape[i]);
            return this;
        }

        public PacketWriter Add(Walk walk)
        {
            Add(walk.StartedAt).Add((byte)Math.Round(walk.Speed * 10f)).Add((byte)walk.Points.Length);
            foreach (MapPoint p in walk.Points) Add(p.X).Add(p.Y);
            return this;
        }

        public PacketWriter Add(RemotePlayer player) => 
            Add(player.Id).Add(player.Name).Add(player.Look).Add(player.PersonaId).Add(player.JobId).Add(player.Walk).Add(player.Seat).Add(player.Dish).Add(player.Wanted).Add(player.Doing);

        /// <summary>Situation du joueur, pour World.ShowLife. Les prochains événements restent secrets.</summary>
        public PacketWriter AddLife(SaveData data)
        {
            writer.Write(data.totalMinutes);
            Add(data.money).Add(data.provisions).Add(data.gas).Add((byte)(data.studyField + 1)).Add((byte)data.lessonsDone);
            foreach (int diploma in data.diplomas) Add((byte)diploma);
            Add(data.rent).Add(data.deposit).Add(data.debt).Add((byte)data.unpaidMonths);
            Add(data.jobId).Add(data.jobLevel);
            Add((byte)data.wanted).Add((byte)data.arrests).Add(data.recordUntilDay).Add(data.clues).Add(data.stolen).Add(data.complaintDay);
            writer.Write(data.jailUntil);
            Add((byte)(data.tontine.IsActive ? 1 : 0)).Add((byte)data.tontine.RoundsDone);
            Add(data.friendship).Add(data.persona).Add(data.pendingEventId);
            writer.Write(data.powerBackAt);
            foreach (float need in data.needs) Add((byte)Math.Round(need));
            Add((byte)data.wishes.Count);
            foreach (SaveData.WishState wish in data.wishes) Add(wish.id).Add(wish.done);
            return this;
        }

        /// <summary>Logement, murs et meubles, pour World.ShowHome.</summary>
        public PacketWriter AddHome(SaveData data)
        {
            Add(data.communeId).Add((byte)data.housing).Add(data.furniture.Count);
            foreach (SaveData.Item item in data.furniture)
                Add(item.id).Add(Protocol.Encode(new Cell(item.x, item.y), item.rotation)).Add((byte)(item.included ? 1 : 0));
            Add(data.walls.Count);
            foreach (SaveData.Wall wall in data.walls) Add(Protocol.Encode(new Cell(wall.x, wall.y), wall.vertical ? 1 : 0));
            return this;
        }

        public PacketWriter Add(SimPose pose) =>
            Add(pose.Name).Add((byte)(pose.IsGuest ? 1 : 0)).Add((byte)pose.State).Add(pose.Activity).Add(pose.Furniture)
                .Add((byte)pose.Queued).Add(Protocol.Encode(pose.Facing)).Add(pose.Walk);

        public byte[] ToArray() => stream.ToArray();
    }

    public sealed class PacketReader
    {
        readonly BinaryReader reader;

        public PacketReader(byte[] data, int length)
        {
            reader = new BinaryReader(new MemoryStream(data, 0, length, false), Encoding.UTF8);
        }

        public byte Byte() => reader.ReadByte();
        public int Int() => reader.ReadInt32();
        public long Long() => reader.ReadInt64();
        public float Float() => reader.ReadSingle();
        public string Text() => reader.ReadString();

        public PlayerLook Look()
        {
            // L'ordre est celui de PacketWriter.
            var look = new PlayerLook
            {
                Sex = Byte(), Skin = Byte(), Eyes = Byte(), Brows = Byte(), Hair = Byte(), HairColor = Byte(), Beard = Byte(),
                Top = Byte(), TopColor = Byte(), Bottom = Byte(), BottomColor = Byte(), Shoes = Byte(), ShoesColor = Byte(), Height = Byte(), Weight = Byte()
            };
            for (int i = 0; i < PlayerLook.ShapeCount; i++) look.Shape[i] = Byte();
            return look;
        }

        public Walk Walk()
        {
            long startedAt = Long();
            float speed = Byte() / 10f;
            var points = new MapPoint[Byte()];
            for (int i = 0; i < points.Length; i++) points[i] = new MapPoint(Float(), Float());
            return new Walk(points, startedAt, speed);
        }

        public RemotePlayer Player() => new RemotePlayer
        {
            Id = Text(), Name = Text(), Look = Look(), PersonaId = Text(), JobId = Text(), Walk = Walk(), Seat = Byte(), Dish = Byte(), Wanted = Byte(), Doing = Byte()
        };

        int[] Diplomas()
        {
            var diplomas = new int[StudyField.All.Count];
            for (int i = 0; i < diplomas.Length; i++) diplomas[i] = Byte();
            return diplomas;
        }

        public SaveData Life()
        {
            var data = new SaveData
            {
                totalMinutes = reader.ReadDouble(), money = Int(), provisions = Int(), gas = Float(), studyField = Byte() - 1, lessonsDone = Byte(), diplomas = Diplomas(),
                rent = Int(), deposit = Int(), debt = Int(), unpaidMonths = Byte(), jobId = Text(), jobLevel = Int(),
                wanted = Byte(), arrests = Byte(), recordUntilDay = Int(), clues = Float(), stolen = Int(), complaintDay = Int(), jailUntil = reader.ReadDouble(),
                tontine = new Tontine { IsActive = Byte() == 1, RoundsDone = Byte() },
                friendship = Float(), persona = Text(), pendingEventId = Text(), powerBackAt = reader.ReadDouble()
            };
            for (int i = 0; i < data.needs.Length; i++) data.needs[i] = Byte();
            for (int count = Byte(); count > 0; count--) data.wishes.Add(new SaveData.WishState { id = Text(), done = Int() });
            return data;
        }

        public SaveData Home()
        {
            var data = new SaveData { communeId = Text(), housing = Byte() };
            for (int count = Int(); count > 0; count--)
            {
                string id = Text();
                int place = Int();
                Cell cell = Protocol.DecodeCell(place);
                data.furniture.Add(new SaveData.Item
                {
                    id = id, x = cell.X, y = cell.Y, rotation = Protocol.DecodeExtra(place), included = Byte() == 1
                });
            }
            for (int count = Int(); count > 0; count--)
            {
                int place = Int();
                Cell cell = Protocol.DecodeCell(place);
                data.walls.Add(new SaveData.Wall { x = cell.X, y = cell.Y, vertical = Protocol.DecodeExtra(place) == 1 });
            }
            return data;
        }

        public SimPose Pose() => new SimPose
        {
            Name = Text(), IsGuest = Byte() == 1, State = (SimState)Byte(), Activity = Text(), Furniture = Int(),
            Queued = Byte(), Facing = Protocol.DecodeCell(Int()), Walk = Walk()
        };

        public List<SimPose> Poses()
        {
            var poses = new List<SimPose>();
            for (int count = Byte(); count > 0; count--) poses.Add(Pose());
            return poses;
        }
    }
}
