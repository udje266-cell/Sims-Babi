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

    /// <summary>Un joueur en pleine prestation : on peut aller le voir, ou jouer dans son film si on est son ami.</summary>
    public sealed class LiveShow
    {
        public string StarId = "", StarName = "", Show = "", Title = "";
        public bool CanJoin;

        public void Write(PacketWriter packet) => packet.Add(StarId).Add(StarName).Add(Show).Add(Title).Add((byte)(CanJoin ? 1 : 0));
        public static LiveShow Read(PacketReader packet) => new LiveShow { StarId = packet.Text(), StarName = packet.Text(), Show = packet.Text(), Title = packet.Text(), CanJoin = packet.Byte() == 1 };
    }

    /// <summary>L'instru d'un joueur, à vendre aux autres.</summary>
    public sealed class BeatOffer
    {
        public string MakerId = "", MakerName = "", Title = "", Style = "", Words = "";
        public int Id, Price, Groove, Tempo;

        public void Write(PacketWriter packet) => packet.Add(MakerId).Add(MakerName).Add(Title).Add(Style).Add(Words).Add(Id).Add(Price).Add(Groove).Add((byte)Tempo);
        public static BeatOffer Read(PacketReader packet) => new BeatOffer
        {
            MakerId = packet.Text(), MakerName = packet.Text(), Title = packet.Text(), Style = packet.Text(), Words = packet.Text(), Id = packet.Int(), Price = packet.Int(), Groove = packet.Int(), Tempo = packet.Byte()
        };
    }

    /// <summary>Sa prestation, telle que l'écran la montre : le moment, les trois réponses, la jauge, puis le résultat.</summary>
    public sealed class ShowState
    {
        public string KindId = "", Title = "", Text = "", Result = "";
        public string[] Answers = { "", "", "" };
        public int Step, Count, Seconds;

        /// <summary>La jauge, de 0 à 100 ; puis ce qu'a donné le dernier choix : 0, 1 ou 2, et 3 au début.</summary>
        public int Mood, Last = 3;
        public bool IsOver => Result.Length > 0;
        public ShowKind Kind => ShowKind.Find(KindId);

        public void Write(PacketWriter packet)
        {
            packet.Add(KindId).Add(Title).Add(Text).Add(Result);
            foreach (string answer in Answers) packet.Add(answer);
            packet.Add((byte)Step).Add((byte)Count).Add((byte)Seconds).Add((byte)Mood).Add((byte)Last);
        }

        public static ShowState Read(PacketReader packet) => new ShowState
        {
            KindId = packet.Text(), Title = packet.Text(), Text = packet.Text(), Result = packet.Text(), Answers = new[] { packet.Text(), packet.Text(), packet.Text() },
            Step = packet.Byte(), Count = packet.Byte(), Seconds = packet.Byte(), Mood = packet.Byte(), Last = packet.Byte()
        };
    }

    /// <summary>UriStar : à la une, le classement, et ce qui sort bientôt.</summary>
    public sealed class StarsView
    {
        public const int Ranked = 20, Shown = 10;
        public List<StarWork> News = new List<StarWork>(), Soon = new List<StarWork>();
        public List<StarRow> Ranking = new List<StarRow>();

        /// <summary>L'onglet Scène : ceux qui jouent en ce moment, les instrus à vendre et les films à l'affiche.</summary>
        public List<LiveShow> Live = new List<LiveShow>();
        public List<BeatOffer> Beats = new List<BeatOffer>();
        public List<StarWork> Films = new List<StarWork>();

        /// <summary>Sa place parmi toutes les stars, ou 0 tant que personne ne le connaît.</summary>
        public int MyRank;

        public void Write(PacketWriter packet)
        {
            Add(packet, News);
            Add(packet, Soon);
            packet.Add((byte)Ranking.Count);
            foreach (StarRow one in Ranking) one.Write(packet);
            packet.Add(MyRank).Add((byte)Live.Count);
            foreach (LiveShow one in Live) one.Write(packet);
            packet.Add((byte)Beats.Count);
            foreach (BeatOffer one in Beats) one.Write(packet);
            Add(packet, Films);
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
            for (int left = packet.Byte(); left > 0; left--) view.Live.Add(LiveShow.Read(packet));
            for (int left = packet.Byte(); left > 0; left--) view.Beats.Add(BeatOffer.Read(packet));
            for (int left = packet.Byte(); left > 0; left--) view.Films.Add(StarWork.Read(packet));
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
