using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Une star, joueur ou personnage du jeu, dans le classement d'UriStar.</summary>
    public sealed class StarRow
    {
        public string Id = "", Name = "", Trade = "";
        public PlayerLook Look = new PlayerLook();
        public float Fame, Image;
        public bool IsPlayer;
        public int Stars => Core.Fame.StarsOf(Fame);

        public void Write(PacketWriter packet) => packet.Add(Id).Add(Name).Add(Trade).Add(Look).Add(Fame).Add(Image).Add((byte)(IsPlayer ? 1 : 0));
        public static StarRow Read(PacketReader packet) => new StarRow { Id = packet.Text(), Name = packet.Text(), Trade = packet.Text(), Look = packet.Look(), Fame = packet.Float(), Image = packet.Float(), IsPlayer = packet.Byte() == 1 };
    }

    /// <summary>Une œuvre sortie, vue par tout le monde. Les heures sont celles, communes, du jeu.</summary>
    public sealed class StarWork
    {
        public string StarId = "", StarName = "", Kind = "", Style = "", Title = "", About = "", Count = "";
        public double At;
        public Reception Reception;

        public void Write(PacketWriter packet) => packet.Add(StarId).Add(StarName).Add(Kind).Add(Style).Add(Title).Add(About).Add(Count).Add((long)At).Add((byte)Reception);
        public static StarWork Read(PacketReader packet) => new StarWork
        {
            StarId = packet.Text(), StarName = packet.Text(), Kind = packet.Text(), Style = packet.Text(), Title = packet.Text(), About = packet.Text(), Count = packet.Text(), At = packet.Long(), Reception = (Reception)packet.Byte()
        };
    }

    /// <summary>UriStar : à la une, le classement, et ce qui sort bientôt.</summary>
    public sealed class StarsView
    {
        public const int Ranked = 20, Shown = 10;
        public List<StarWork> News = new List<StarWork>(), Soon = new List<StarWork>();
        public List<StarRow> Ranking = new List<StarRow>();

        /// <summary>Sa place parmi toutes les stars, ou 0 tant que personne ne le connaît.</summary>
        public int MyRank;

        public void Write(PacketWriter packet)
        {
            Add(packet, News);
            Add(packet, Soon);
            packet.Add((byte)Ranking.Count);
            foreach (StarRow one in Ranking) one.Write(packet);
            packet.Add(MyRank);
        }

        static void Add(PacketWriter packet, List<StarWork> works)
        {
            packet.Add((byte)works.Count);
            foreach (StarWork one in works) one.Write(packet);
        }

        public static StarsView Read(PacketReader packet)
        {
            var view = new StarsView();
            for (int left = packet.Byte(); left > 0; left--) view.News.Add(StarWork.Read(packet));
            for (int left = packet.Byte(); left > 0; left--) view.Soon.Add(StarWork.Read(packet));
            for (int left = packet.Byte(); left > 0; left--) view.Ranking.Add(StarRow.Read(packet));
            view.MyRank = packet.Int();
            return view;
        }
    }

    /// <summary>La fiche d'une star et ses œuvres, de la plus récente à la plus ancienne.</summary>
    public sealed class StarCard
    {
        public const int Shown = 8;
        public StarRow Star = new StarRow();
        public string Words = "";
        public List<StarWork> Works = new List<StarWork>();

        public void Write(PacketWriter packet)
        {
            Star.Write(packet);
            packet.Add(Words).Add((byte)Works.Count);
            foreach (StarWork one in Works) one.Write(packet);
        }

        public static StarCard Read(PacketReader packet)
        {
            var card = new StarCard { Star = StarRow.Read(packet), Words = packet.Text() };
            for (int left = packet.Byte(); left > 0; left--) card.Works.Add(StarWork.Read(packet));
            return card;
        }
    }
}
