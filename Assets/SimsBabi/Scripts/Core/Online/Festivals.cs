using System;
using System.Collections.Concurrent;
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

        /// <summary>Tout ce que l'organisateur paie d'avance, agents compris.</summary>
        public int Cost(int guards) => Hire + Permit + guards * Festival.GuardPay;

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

        /// <summary>Le moral compte par minute (FestivalKind.Fun) ; le social aussi, pour tous les événements.</summary>
        public const float SocialPerMinute = 2f;

        /// <summary>Agents qu'il faut pour ce monde : aucun sous dix personnes, puis un pour dix commencées, jamais plus que l'on ne peut en prendre.</summary>
        public static int GuardsNeeded(int guests) => guests < GuestsPerGuard ? 0 : Math.Min(MaxGuards, (guests + GuestsPerGuard - 1) / GuestsPerGuard);

        /// <summary>Monde que tiennent ces agents ; au-delà, l'événement finit à la moitié du temps.</summary>
        public static int MostGuests(int guards) => guards >= MaxGuards ? int.MaxValue : guards <= 0 ? GuestsPerGuard - 1 : guards * GuestsPerGuard;

        const int WidestSpot = 9, DoorRoom = 3;
        static readonly ConcurrentDictionary<string, MapPoint> Known = new ConcurrentDictionary<string, MapPoint>();

        /// <summary>Le lieu des événements d'une commune, toujours le même : l'endroit libre le plus large de sa rue, hors chaussée, loin des portes, où l'on vient à pied.</summary>
        public static MapPoint PlaceIn(string communeId) => Known.GetOrAdd(communeId, id => FindPlace(StreetMap.Of(id)));

        static MapPoint FindPlace(StreetMap street)
        {
            var isTaken = new bool[street.Width, street.Depth];
            for (int x = 0; x < street.Width; x++)
                for (int y = 0; y < street.Depth; y++)
                {
                    var cell = new MapPoint(x + 0.5f, y + 0.5f);
                    isTaken[x, y] = !street.IsFree(cell) || street.GroundAt(cell.X, cell.Y) == Ground.Tarmac || StreetMap.Distance(cell, street.Spawn) < DoorRoom;
                }
            foreach (StreetPlace place in street.Places)
                for (int x = Math.Max(0, (int)place.Entrance.X - DoorRoom); x < Math.Min(street.Width, place.Entrance.X + DoorRoom); x++)
                    for (int y = Math.Max(0, (int)place.Entrance.Y - DoorRoom); y < Math.Min(street.Depth, place.Entrance.Y + DoorRoom); y++) isTaken[x, y] = true;

            var spots = new List<(MapPoint Place, float Room)>();
            for (int x = 0; x < street.Width; x++)
                for (int y = 0; y < street.Depth; y++)
                    if (!isTaken[x, y]) spots.Add((new MapPoint(x + 0.5f, y + 0.5f), RoomAt(isTaken, x, y)));
            // À largeur égale, le plus près du centre ; puis l'ordre du plan, pour ne jamais hésiter.
            spots.Sort((a, b) => a.Room != b.Room ? b.Room.CompareTo(a.Room) : Order(street, a.Place).CompareTo(Order(street, b.Place)));
            foreach ((MapPoint place, _) in spots)
                if (street.FindPath(street.Spawn, place) != null) return place;
            return street.Spawn;
        }

        static double Order(StreetMap street, MapPoint place) => Math.Round(StreetMap.Distance(place, street.Spawn), 2) * 1000000 + place.X * 1000 + place.Y;

        /// <summary>Distance jusqu'à la première case prise ou au bord du plan.</summary>
        static float RoomAt(bool[,] isTaken, int x, int y)
        {
            int best = WidestSpot * WidestSpot;
            for (int dx = -WidestSpot; dx <= WidestSpot; dx++)
                for (int dy = -WidestSpot; dy <= WidestSpot; dy++)
                {
                    int far = dx * dx + dy * dy, atX = x + dx, atY = y + dy;
                    if (far < best && (atX < 0 || atY < 0 || atX >= isTaken.GetLength(0) || atY >= isTaken.GetLength(1) || isTaken[atX, atY])) best = far;
                }
            return (float)Math.Sqrt(best);
        }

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
