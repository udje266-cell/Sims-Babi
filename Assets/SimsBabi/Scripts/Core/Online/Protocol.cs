using System;
using System.IO;
using System.Text;

namespace SimsBabi.Core.Online
{
    public static class Protocol
    {
        /// <summary>À augmenter à chaque changement incompatible : le serveur refuse les anciennes versions.</summary>
        public const int Version = 1;
        public const int MaxPacketBytes = 16 * 1024;
        public const int MaxNameLength = 14;
        public const int MaxChatLength = 120;

        /// <summary>Le téléphone parle au moins toutes les 3 s ; après 10 s de silence, la connexion est jugée perdue.</summary>
        public const int PingMilliseconds = 3000;
        public const int SilenceMilliseconds = 10000;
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
        /// <summary>Text = meuble, Number = x + 100 y + 10000 rotation.</summary>
        BuyFurniture,
        BuyGas,
        /// <summary>Number = numéro du choix.</summary>
        AnswerEvent,
    }

    /// <summary>Du serveur vers le téléphone.</summary>
    public enum ServerMessage : byte { Welcome, Refused, Pong, PlayerHere, PlayerGone, PlayerWalks, Chat, Life, Friends, Notice, ActionDone }

    public enum FriendState : byte { Offline, Online, AskedMe }

    public sealed class PlayerLook
    {
        public byte Outfit, Skin, Hair, Shirt;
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
        public Walk Walk;
    }

    public sealed class Friend
    {
        public string Id;
        public string Name;
        public FriendState State;
    }

    /// <summary>Ce que le serveur dit de la vie du joueur. Le téléphone l'affiche et ne calcule rien.</summary>
    public sealed class LifeState
    {
        public int Money, Charges, Debt, Provisions;
        public float[] Needs = new float[Core.Needs.Count];
        public string Activity = "", CommuneId = "", JobId = "", EventId = "";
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

        public PacketWriter Add(PlayerLook look) => Add(look.Outfit).Add(look.Skin).Add(look.Hair).Add(look.Shirt);

        public PacketWriter Add(Walk walk)
        {
            Add(walk.StartedAt).Add((byte)walk.Points.Length);
            foreach (MapPoint p in walk.Points) Add(p.X).Add(p.Y);
            return this;
        }

        public PacketWriter Add(RemotePlayer player) => Add(player.Id).Add(player.Name).Add(player.Look).Add(player.Walk);

        public PacketWriter Add(LifeState life)
        {
            Add(life.Money).Add(life.Charges).Add(life.Debt).Add(life.Provisions);
            foreach (float need in life.Needs) Add((byte)Math.Round(need));
            return Add(life.Activity).Add(life.CommuneId).Add(life.JobId).Add(life.EventId);
        }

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

        public PlayerLook Look() => new PlayerLook { Outfit = Byte(), Skin = Byte(), Hair = Byte(), Shirt = Byte() };

        public Walk Walk()
        {
            long startedAt = Long();
            var points = new MapPoint[Byte()];
            for (int i = 0; i < points.Length; i++) points[i] = new MapPoint(Float(), Float());
            return new Walk(points, startedAt);
        }

        public RemotePlayer Player() => new RemotePlayer { Id = Text(), Name = Text(), Look = Look(), Walk = Walk() };

        public LifeState Life()
        {
            var life = new LifeState { Money = Int(), Charges = Int(), Debt = Int(), Provisions = Int() };
            for (int i = 0; i < life.Needs.Length; i++) life.Needs[i] = Byte();
            life.Activity = Text();
            life.CommuneId = Text();
            life.JobId = Text();
            life.EventId = Text();
            return life;
        }
    }
}
