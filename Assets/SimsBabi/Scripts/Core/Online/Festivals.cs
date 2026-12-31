using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Une soirée, un match ou une cérémonie que des joueurs organisent dans la rue, avec l'accord de la mairie.</summary>
    public sealed class FestivalKind
    {
        public string Id, Name, Icon, Effect;

        /// <summary>Location du lieu et du matériel, puis droits de la mairie. Tous deux payés d'avance, avec La Vague.</summary>
        public int Hire, Permit;

        /// <summary>Durée en minutes réelles, prix du billet le plus haut, puis moral que chaque minute sur place redonne.</summary>
        public int Minutes, MaxTicket, Fun;

        /// <summary>Payée sur le budget de la commune, et décidée par son maire. L'entrée est toujours libre.</summary>
        public bool IsPublic;

        /// <summary>Demande deux mariés : la fête de deux joueurs déjà en couple, ou d'un joueur et de son voisin.</summary>
        public bool IsWedding;

        public static readonly IReadOnlyList<FestivalKind> All = new[]
        {
            new FestivalKind { Id = "quartier", Name = "Fête de quartier", Icon = "fete", Hire = 200000, Minutes = 20, Fun = 6, IsPublic = true, Effect = "Musique et grillades pour tout le monde." },
            new FestivalKind { Id = "concert", Name = "Concert", Icon = "fete", Hire = 150000, Permit = 25000, Minutes = 15, MaxTicket = 10000, Fun = 8, Effect = "Une scène, un groupe, et tout le monde danse." },
            new FestivalKind { Id = "match", Name = "Match de maracana", Icon = "trophee", Hire = 60000, Permit = 10000, Minutes = 12, MaxTicket = 3000, Fun = 6, Effect = "Deux équipes, un petit terrain, beaucoup de bruit." },
            new FestivalKind { Id = "mariage", Name = "Mariage", Icon = "coeur", Hire = 250000, Permit = 25000, Minutes = 15, Fun = 8, IsWedding = true, Effect = "Les invités, le gâteau et la photo de famille." },
        };

        public static FestivalKind Find(string id)
        {
            foreach (FestivalKind kind in All)
                if (kind.Id == id) return kind;
            return null;
        }
    }

    /// <summary>Un événement prévu ou en cours, tel que le voit un joueur.</summary>
    public sealed class Festival
    {
        /// <summary>Entre la demande et le début, en minutes réelles : au moins, au plus.</summary>
        public const int MinNotice = 10, MaxNotice = 7 * 24 * 60;

        /// <summary>Billets au plus : une rue tient environ trente joueurs. Un événement à la fois par commune, un seul prévu par joueur.</summary>
        public const int Seats = 25;

        /// <summary>Part des billets pour le budget de la commune, en pour cent. Le reste va à l'organisateur, à la fin.</summary>
        public const int CityPercent = 10;

        /// <summary>Un agent de sécurité du jeu ; sans eux, la soirée finit deux fois plus tôt quand il y a du monde.</summary>
        public const int GuardPay = 10000, MaxGuards = 3, GuestsPerGuard = 10;

        public const int MinTitle = 3, MaxTitle = 30;

        /// <summary>On est à la fête à cette distance de son centre, en mètres.</summary>
        public const float Reach = 14f;

        public string Id = "", KindId = "", Title = "", CommuneId = "", HostId = "", HostName = "";
        public long StartsAt, EndsAt;
        public int Price, Sold;
        public byte Guards;
        public MapPoint Place;

        /// <summary>Propre à celui qui lit : il a son billet, il peut l'annuler, il est sur place.</summary>
        public bool HasTicket, IsMine, IsThere;

        public FestivalKind Kind => FestivalKind.Find(KindId);
        public bool IsOn(long now) => now >= StartsAt && now < EndsAt;

        public void Write(PacketWriter packet) => packet.Add(Id).Add(KindId).Add(Title).Add(CommuneId).Add(HostId).Add(HostName).Add(StartsAt).Add(EndsAt).Add(Price).Add(Sold).Add(Guards)
            .Add(Place.X).Add(Place.Y).Add((byte)((HasTicket ? 1 : 0) | (IsMine ? 2 : 0) | (IsThere ? 4 : 0)));

        public static Festival Read(PacketReader packet)
        {
            var one = new Festival
            {
                Id = packet.Text(), KindId = packet.Text(), Title = packet.Text(), CommuneId = packet.Text(), HostId = packet.Text(), HostName = packet.Text(), StartsAt = packet.Long(), EndsAt = packet.Long(),
                Price = packet.Int(), Sold = packet.Int(), Guards = packet.Byte(), Place = new MapPoint(packet.Float(), packet.Float())
            };
            byte state = packet.Byte();
            one.HasTicket = (state & 1) != 0;
            one.IsMine = (state & 2) != 0;
            one.IsThere = (state & 4) != 0;
            return one;
        }
    }
}
