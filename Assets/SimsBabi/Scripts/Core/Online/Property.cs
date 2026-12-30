using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Ce que l'on bâtit sur un terrain. Les prix sont proposés, le créateur peut les changer.</summary>
    public sealed class BuildingKind
    {
        public string Id = "", Name = "";

        /// <summary>Taille du terrain en mètres carrés, prix de la construction seule, puis durée en jours de jeu.</summary>
        public int Size, WorksPrice, WorksDays;

        /// <summary>Logements à louer, ou chambres d'un hôtel.</summary>
        public int Units;
        public HousingType UnitType;
        public bool IsHotel;

        /// <summary>Une maison : son propriétaire peut l'habiter.</summary>
        public bool IsHouse => Units == 1;

        /// <summary>Modèles de Resources/Modeles, un par finition au choix (Property.Look). Une maison n'en a pas : sa façade vient de son plan.</summary>
        public string[] Models = Array.Empty<string>();

        public static readonly IReadOnlyList<BuildingKind> All = new[]
        {
            new BuildingKind { Id = "villa", Name = "Villa basse", Size = 200, WorksPrice = 45000000, WorksDays = 5, Units = 1, UnitType = HousingType.LowVilla },
            new BuildingKind { Id = "duplex", Name = "Duplex", Size = 200, WorksPrice = 70000000, WorksDays = 6, Units = 1, UnitType = HousingType.Duplex },
            new BuildingKind { Id = "triplex", Name = "Triplex", Size = 400, WorksPrice = 110000000, WorksDays = 7, Units = 1, UnitType = HousingType.Triplex },
            new BuildingKind { Id = "immeuble2", Name = "Immeuble de 2 étages", Size = 400, WorksPrice = 120000000, WorksDays = 7, Units = 12, UnitType = HousingType.TwoRooms, Models = new[] { "immeuble_balcons_0", "immeuble_balcons_1", "immeuble_balcons_2", "immeuble_balcons_3" } },
            new BuildingKind { Id = "immeuble4", Name = "Immeuble de 4 étages", Size = 600, WorksPrice = 290000000, WorksDays = 10, Units = 24, UnitType = HousingType.TwoRooms, Models = new[] { "immeuble_rue_0", "immeuble_rue_1", "immeuble_rue_2" } },
            new BuildingKind { Id = "grand", Name = "Grand immeuble", Size = 1000, WorksPrice = 620000000, WorksDays = 14, Units = 48, UnitType = HousingType.TwoRooms, Models = new[] { "residence_0", "residence_1" } },
            new BuildingKind { Id = "hotel", Name = "Hôtel", Size = 1000, WorksPrice = 500000000, WorksDays = 14, Units = 40, UnitType = HousingType.Studio, IsHotel = true, Models = new[] { "hotel" } },
        };

        public static BuildingKind Find(string id)
        {
            foreach (BuildingKind kind in All)
                if (kind.Id == id) return kind;
            return null;
        }

        /// <summary>Prix d'une étape du chantier ; le terrain n'en est pas une.</summary>
        public int StagePrice(BuildStage stage) => (int)(WorksPrice * (long)Shares[(int)stage] / 100);

        /// <summary>Durée d'une étape, en jours de jeu.</summary>
        public float StageDays(BuildStage stage) => WorksDays * Shares[(int)stage] / 100f;
        static readonly int[] Shares = { 0, 20, 35, 25, 20 };
    }

    /// <summary>Prix, loyers et limites des biens que l'on possède pour les louer ou les vendre.</summary>
    public static class Realty
    {
        /// <summary>Biens immobiliers au plus par joueur, son logement et son chantier compris (décidé par le créateur).</summary>
        public const int Limit = 5;
        public static readonly int[] Sizes = { 200, 400, 600, 1000 };

        /// <summary>Un mois des biens dure quatre jours réels (décidé par le créateur) ; loyers et salaires y tombent par petites parts, une par jour réel. En jours de jeu.</summary>
        public const int DaysPerMonth = GameClock.DaysPerMonth, DaysPerPaidDay = GameClock.DaysPerPayday;

        /// <summary>Jours de jeu entre deux arrivées possibles d'un habitant du jeu dans un même bien.</summary>
        public const int DaysPerArrival = 2;

        /// <summary>Un bien plein rembourse son prix en 48 mois de jeu, avant l'entretien.</summary>
        public const int PaybackMonths = 48;

        /// <summary>Loyer ou prix d'une nuit que l'on peut demander, en pour cent du prix conseillé.</summary>
        public const int MinAsk = 30, MaxAsk = 150;

        /// <summary>Au-delà, plus aucun habitant du jeu ne vient.</summary>
        public const int MostForGame = 120;
        public const int MaxDepositMonths = 2;

        /// <summary>Reprise par l'agence, puis prix demandé à un joueur : en pour cent de ce que le bien a coûté.</summary>
        public const int ResalePercent = 85, MinSale = 50, MaxSale = 200;

        /// <summary>Permis de construire, en pour cent du chantier, versé à la commune.</summary>
        public const int PermitPercent = 1;

        /// <summary>Usure par mois de jeu, prix d'un point réparé en dix-millièmes de la valeur, et état sous lequel plus personne ne s'installe.</summary>
        public const int WearPerMonth = 5, RepairPerPoint = 5, WorstForTenants = 40;

        /// <summary>Un hôtel est conseillé pour 70 % de chambres prises.</summary>
        public const int NightsPerMonth = 7, UsualGuests = 70, MaxNights = Estate.MaxNights;

        /// <summary>Loyers non retirés gardés au plus, en mois de jeu : le compte n'est pas un coffre sans fin.</summary>
        public const int TillMonths = 6;

        static readonly Dictionary<string, int> MeterPrices = new Dictionary<string, int>
        {
            { "abobo", 40000 }, { "attecoube", 45000 }, { "bingerville", 50000 }, { "yopougon", 75000 }, { "port-bouet", 80000 }, { "koumassi", 110000 },
            { "adjame", 130000 }, { "treichville", 160000 }, { "cocody", 300000 }, { "marcory", 400000 }, { "plateau", 900000 },
        };

        /// <summary>Prix d'un mètre carré de terrain ; 0 si la commune est inconnue.</summary>
        public static int MeterPrice(string communeId) => MeterPrices.TryGetValue(communeId, out int price) ? price : 0;
        public static int LandPrice(string communeId, int size) => MeterPrice(communeId) * size;

        /// <summary>Loyer conseillé d'un logement par mois de jeu, au millier de francs.</summary>
        public static int UsualRent(string communeId, BuildingKind kind) => (int)(Value(communeId, kind) / PaybackMonths / kind.Units / 1000) * 1000;

        /// <summary>Prix conseillé d'une nuit d'hôtel, aux 500 francs. Un mois rapporte sept nuits, versées en quatre parts.</summary>
        public static int UsualNight(string communeId, BuildingKind kind) =>
            (int)(Value(communeId, kind) * 100 / PaybackMonths / NightsPerMonth / kind.Units / UsualGuests / 500) * 500;

        /// <summary>Terrain et construction.</summary>
        public static long Value(string communeId, BuildingKind kind) => (long)LandPrice(communeId, kind.Size) + kind.WorksPrice;

        /// <summary>
        /// Tous les DaysPerArrival jours, la chance qu'un habitant du jeu prenne un logement libre ; puis, chaque mois, celle qu'il s'en aille. Selon le loyer, en pour cent du conseillé.
        /// Réglées pour qu'un bien entretenu, au loyer conseillé, rembourse son prix en 48 à 60 mois ; trop cher, un grand immeuble reste à moitié vide.
        /// </summary>
        public static double ArrivalChance(int askPercent)
        {
            double left = 1 - Math.Max(0, askPercent - 100) / (double)(MostForGame - 100);
            return askPercent > MostForGame ? 0 : 0.05 + 0.9 * left * left;
        }
        public static double LeaveChance(int rentPercent) => 0.015 + 0.335 * Math.Max(0, Math.Min(rentPercent, MostForGame) - 100) / (MostForGame - 100);

        /// <summary>Le loyer se paie en fin de mois, à la même date pour tous : en entrant, on ne règle que les jours qui restent.</summary>
        public static int FirstRent(int rent, GameClock clock) => (int)((long)rent * Math.Min(DaysPerMonth, clock.DaysToMonthEnd) / DaysPerMonth);

        /// <summary>Toutes les nuits d'un joueur, avec la remise des longs séjours.</summary>
        public static int StayPrice(int night, int nights) => night * nights / 100 * (100 - Estate.Discount(nights));
        public static bool IsAskAllowed(int asked, int usual) => asked >= (long)usual * MinAsk / 100 && asked <= (long)usual * MaxAsk / 100;

        // ---------------------------------------------------------------- Hôtel

        /// <summary>Équipement : simple, confortable, haut de gamme. Passer au suivant coûte cette part de la construction, en pour cent.</summary>
        public static readonly string[] Levels = { "Simple", "Confortable", "Haut de gamme" };
        public const int LevelPercent = 8;

        /// <summary>Employés d'un hôtel gérés par le jeu, et salaire de chacun par mois de jeu.</summary>
        public const int MinStaff = 2, FullStaff = 8, StaffPay = 110000;

        /// <summary>De une à cinq étoiles : l'équipement, le personnel, l'état des chambres et les avis des joueurs.</summary>
        /// <param name="rating">Moyenne des avis, de 1 à 5 ; 0 sans avis.</param>
        public static int Stars(int level, int staff, int condition, float rating)
        {
            float points = 1f + level + Math.Min(staff, FullStaff) / (float)FullStaff + (condition >= 80 ? 1f : condition >= 60 ? 0.5f : 0f);
            if (rating > 0f) points += rating >= 4f ? 0.5f : rating < 2.5f ? -1f : 0f;
            return Math.Max(1, Math.Min(5, (int)points));
        }

        /// <summary>Chambres prises chaque nuit par les clients du jeu, en pour cent. Un prix trop haut les fait fuir plus vite qu'un petit prix ne les attire.</summary>
        public static int Guests(int stars, int askPercent) => Math.Max(0, Math.Min(95, 62 + 10 * (stars - 2) - (askPercent > 100 ? (askPercent - 100) * 7 / 10 : (askPercent - 100) / 2)));
    }

    /// <summary>Un logement d'un immeuble. Sans locataire, Name est vide.</summary>
    public sealed class Tenancy
    {
        /// <summary>Compte du locataire ; vide pour un habitant du jeu.</summary>
        public string TenantId { get; set; } = "";
        public string Name { get; set; } = "";
        public int Rent { get; set; }

        /// <summary>Caution gardée par le serveur, jamais par le propriétaire.</summary>
        public int Deposit { get; set; }
        public int SinceDay { get; set; }
        public int UnpaidMonths { get; set; }

        /// <summary>Jour de jeu où le bail finit, quand l'un des deux l'a demandé ; 0 sinon.</summary>
        public int EndDay { get; set; }
        public bool IsTaken => Name.Length > 0;
        public bool IsPlayer => TenantId.Length > 0;
    }

    /// <summary>Un bien, tel que son propriétaire le voit.</summary>
    public sealed class Property
    {
        public string Id { get; set; } = "";
        public string CommuneId { get; set; } = "";
        public int Size { get; set; }

        /// <summary>BuildingKind.Id, ou vide tant qu'il n'y a pas de permis.</summary>
        public string KindId { get; set; } = "";
        public byte Look { get; set; }

        /// <summary>Dernière étape finie, puis fin des travaux en cours (minutes de jeu), ou 0.</summary>
        public BuildStage Stage { get; set; }
        public double WorksUntil { get; set; }

        /// <summary>Tout ce que ce propriétaire a payé : l'achat, ou le terrain et les étapes.</summary>
        public int Paid { get; set; }
        public int Condition { get; set; } = 100;

        /// <summary>Loyer demandé, ou prix d'une nuit ; 0 = pas à louer. Puis la caution demandée, en mois.</summary>
        public int Ask { get; set; }
        public int DepositMonths { get; set; }

        /// <summary>Prix demandé aux joueurs, ou 0.</summary>
        public int SalePrice { get; set; }

        /// <summary>Loyers et nuits à retirer.</summary>
        public int Till { get; set; }
        public int LastMonth { get; set; }
        public List<Tenancy> Units { get; set; } = new List<Tenancy>();

        /// <summary>Son propriétaire y habite.</summary>
        public bool IsLivedIn { get; set; }

        /// <summary>Hôtel : équipement, employés, chambres prises la nuit dernière, somme et nombre des avis.</summary>
        public int Level { get; set; }
        public int Staff { get; set; } = Realty.MinStaff;
        public int Guests { get; set; }
        public int StarSum { get; set; }
        public int StarCount { get; set; }

        public BuildingKind Kind => BuildingKind.Find(KindId);
        public bool IsFinished => Stage == BuildStage.Finished;
        public bool IsBuilding => WorksUntil > 0;
        public float Rating => StarCount > 0 ? StarSum / (float)StarCount : 0f;
        public int Stars => Realty.Stars(Level, Staff, Condition, Rating);
        public int Taken => Units.FindAll(unit => unit.IsTaken).Count;
        public BuildStage NextStage => IsFinished ? BuildStage.Finished : Stage + 1;
        public int NextPrice => Kind == null || IsFinished ? 0 : Kind.StagePrice(NextStage);
        public int UsualAsk => Kind == null ? 0 : Kind.IsHotel ? Realty.UsualNight(CommuneId, Kind) : Realty.UsualRent(CommuneId, Kind);

        /// <summary>Ce que ce bien a coûté à bâtir jusqu'ici : terrain, étapes payées et équipement. L'agence ne compte jamais plus.</summary>
        public int Cost
        {
            get
            {
                long total = Realty.LandPrice(CommuneId, Size);
                for (BuildStage stage = BuildStage.Foundations; Kind != null && stage <= (IsBuilding ? NextStage : Stage); stage++) total += Kind.StagePrice(stage);
                if (Kind != null && Kind.IsHotel) total += Level * (Kind.WorksPrice * (long)Realty.LevelPercent / 100);
                return (int)Math.Min(int.MaxValue, total);
            }
        }
        public int Resale => (int)(Paid * (long)Realty.ResalePercent / 100 * (50 + Condition / 2) / 100);
        public int RepairPrice => Kind == null || !IsFinished ? 0 : (int)(Realty.Value(CommuneId, Kind) * Realty.RepairPerPoint / 10000) * (100 - Condition);
        public int LevelPrice => Kind == null || !Kind.IsHotel || Level >= Realty.Levels.Length - 1 ? 0 : (int)(Kind.WorksPrice * (long)Realty.LevelPercent / 100);

        public void Write(PacketWriter packet)
        {
            packet.Add(Id).Add(CommuneId).Add(Size).Add(KindId).Add(Look).Add((byte)Stage).Add((long)WorksUntil).Add(Paid).Add(Condition).Add(Ask).Add((byte)DepositMonths).Add(SalePrice).Add(Till).Add(LastMonth)
                .Add((byte)(IsLivedIn ? 1 : 0)).Add((byte)Level).Add((byte)Staff).Add((byte)Guests).Add(StarSum).Add(StarCount).Add((byte)Units.Count);
            // Le propriétaire n'a pas à connaître le compte de son locataire.
            foreach (Tenancy unit in Units) packet.Add(unit.IsPlayer ? "joueur" : "").Add(unit.Name).Add(unit.Rent).Add(unit.Deposit).Add(unit.SinceDay).Add(unit.UnpaidMonths).Add(unit.EndDay);
        }

        public static Property Read(PacketReader packet)
        {
            var one = new Property
            {
                Id = packet.Text(), CommuneId = packet.Text(), Size = packet.Int(), KindId = packet.Text(), Look = packet.Byte(), Stage = (BuildStage)packet.Byte(), WorksUntil = packet.Long(), Paid = packet.Int(), Condition = packet.Int(),
                Ask = packet.Int(), DepositMonths = packet.Byte(), SalePrice = packet.Int(), Till = packet.Int(), LastMonth = packet.Int(), IsLivedIn = packet.Byte() == 1, Level = packet.Byte(), Staff = packet.Byte(), Guests = packet.Byte(),
                StarSum = packet.Int(), StarCount = packet.Int()
            };
            for (int left = packet.Byte(); left > 0; left--)
                one.Units.Add(new Tenancy { TenantId = packet.Text(), Name = packet.Text(), Rent = packet.Int(), Deposit = packet.Int(), SinceDay = packet.Int(), UnpaidMonths = packet.Int(), EndDay = packet.Int() });
            return one;
        }
    }

    /// <summary>Mes biens, et le logement que je loue à un joueur.</summary>
    public sealed class PropertyBook
    {
        public List<Property> Mine = new List<Property>();

        /// <summary>Biens comptés dans la limite de cinq, logement et chantier compris.</summary>
        public int Count;

        /// <summary>Le bail où je suis locataire, ou null ; puis son bien et son propriétaire.</summary>
        public Tenancy Lease;
        public string LeaseId = "", LandlordName = "";

        /// <summary>Hôtel d'un joueur que je peux encore noter, ou vide.</summary>
        public string ToRateId = "", ToRateName = "";

        public void Write(PacketWriter packet)
        {
            packet.Add((byte)Mine.Count);
            foreach (Property one in Mine) one.Write(packet);
            packet.Add((byte)Count).Add(LeaseId);
            if (LeaseId.Length > 0) packet.Add(LandlordName).Add(Lease.Rent).Add(Lease.Deposit).Add(Lease.SinceDay).Add(Lease.UnpaidMonths).Add(Lease.EndDay);
            packet.Add(ToRateId).Add(ToRateName);
        }

        public static PropertyBook Read(PacketReader packet)
        {
            var book = new PropertyBook();
            for (int left = packet.Byte(); left > 0; left--) book.Mine.Add(Property.Read(packet));
            book.Count = packet.Byte();
            book.LeaseId = packet.Text();
            if (book.LeaseId.Length > 0)
            {
                book.LandlordName = packet.Text();
                book.Lease = new Tenancy { Rent = packet.Int(), Deposit = packet.Int(), SinceDay = packet.Int(), UnpaidMonths = packet.Int(), EndDay = packet.Int() };
            }
            book.ToRateId = packet.Text();
            book.ToRateName = packet.Text();
            return book;
        }
    }

    public enum ListingKind : byte { Rent, Sale, Hotel }

    /// <summary>Une annonce d'un joueur : à louer, à vendre, ou un hôtel.</summary>
    public sealed class Listing
    {
        /// <summary>Annonces envoyées au plus par commune et par sorte.</summary>
        public const int Most = 30;
        public ListingKind Kind;
        public string PropertyId = "", CommuneId = "", KindId = "", OwnerName = "";
        public byte Look, Stage;

        /// <summary>Taille du terrain, prix (loyer, vente ou nuit), caution en mois, logements libres, état, étoiles.</summary>
        public int Size, Price, DepositMonths, Free, Condition, Stars;
        public bool IsMine;

        /// <summary>Pourquoi ce joueur ne peut pas la prendre, ou vide.</summary>
        public string Problem = "";

        public void Write(PacketWriter packet) => packet.Add((byte)Kind).Add(PropertyId).Add(CommuneId).Add(KindId).Add(OwnerName).Add(Look).Add(Stage).Add(Size).Add(Price).Add((byte)DepositMonths).Add((byte)Free)
            .Add((byte)Condition).Add((byte)Stars).Add((byte)(IsMine ? 1 : 0)).Add(Problem);

        public static Listing Read(PacketReader packet) => new Listing
        {
            Kind = (ListingKind)packet.Byte(), PropertyId = packet.Text(), CommuneId = packet.Text(), KindId = packet.Text(), OwnerName = packet.Text(), Look = packet.Byte(), Stage = packet.Byte(), Size = packet.Int(), Price = packet.Int(),
            DepositMonths = packet.Byte(), Free = packet.Byte(), Condition = packet.Byte(), Stars = packet.Byte(), IsMine = packet.Byte() == 1, Problem = packet.Text()
        };
    }
}
