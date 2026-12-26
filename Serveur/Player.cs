using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Lien vers un téléphone. Les tests en fournissent une version sans réseau.</summary>
    public interface IConnection
    {
        void Send(byte[] packet);
        void Close();
    }

    /// <summary>Joueur présent dans un quartier. Il y reste un moment après une coupure, le temps de revenir.</summary>
    public sealed class Player
    {
        public Account Account;
        public IConnection Connection;
        public Instance Instance;
        public Walk Walk;
        public long LostAt;
        public long NextLife;
        public readonly Queue<long> RecentMessages = new Queue<long>();
        public readonly Queue<string> HeardMessages = new Queue<string>();

        public bool IsConnected => Connection != null;

        public void Send(PacketWriter packet) => Connection?.Send(packet.ToArray());
        public void Notify(string text) => Send(new PacketWriter(ServerMessage.Notice).Add(text));
    }
}
