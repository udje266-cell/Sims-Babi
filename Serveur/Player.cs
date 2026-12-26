using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Lien vers un téléphone. Les tests en fournissent une version sans réseau.</summary>
    public interface IConnection
    {
        void Send(byte[] packet);
        void Close();
    }

    public sealed class Deal
    {
        public int Day, Price, Tries;
    }

    /// <summary>Joueur présent dans un quartier. Il y reste un moment après une coupure, le temps de revenir.</summary>
    public sealed class Player
    {
        public Account Account;
        public IConnection Connection;

        /// <summary>Rue où il se trouve, ou null s'il est chez lui.</summary>
        public Instance Instance;
        public District District;

        /// <summary>Ami chez qui il est en visite, et la commune de cette maison ; null sinon.</summary>
        public Player Host;
        public Commune HostCommune;
        public Walk Walk;

        /// <summary>Chaise de maquis (rang dans StreetMap.Seats), ou RemotePlayer.NoSeat.</summary>
        public byte Seat = RemotePlayer.NoSeat;
        /// <summary>Plat posé devant lui : rang dans Dish.All plus un, ou 0.</summary>
        public byte Dish;
        public long EatsUntil;
        public long LostAt;
        public long NextLife, NextFullLife;

        /// <summary>Dernières versions envoyées au téléphone ; -1 pour tout renvoyer.</summary>
        public int SentHome = -1, SentPoses = -1, SentPhone = -1, SentBag = -1;
        public readonly Queue<long> RecentMessages = new Queue<long>();
        public readonly Queue<string> HeardMessages = new Queue<string>();

        /// <summary>Prix discutés en friperie, valables pour la journée.</summary>
        public readonly Dictionary<Good, Deal> Deals = new Dictionary<Good, Deal>();

        /// <summary>Joueurs déjà signalés depuis la connexion : un seul signalement chacun.</summary>
        public readonly HashSet<string> Reported = new HashSet<string>();

        /// <summary>Un policier l'a vu : la poursuite dure jusqu'à cette heure, repoussée tant qu'il reste en vue. 0 sinon.</summary>
        public long ChasedUntil;
        public bool IsChased => ChasedUntil > 0;

        /// <summary>Niveau de recherche connu des autres téléphones.</summary>
        public byte ShownWanted;
        public long NextSearch, NextCall, NextVisit;

        /// <summary>Occupation en prison (PrisonActivity.Number), jusqu'à cette heure.</summary>
        public byte Doing;
        public long DoingUntil;

        /// <summary>Appel en cours ou qui sonne, ou null.</summary>
        public Call Call;

        public bool IsConnected => Connection != null;

        public void Send(PacketWriter packet) => Connection?.Send(packet.ToArray());
        public void Notify(string text) => Send(new PacketWriter(ServerMessage.Notice).Add(text));
    }
}
