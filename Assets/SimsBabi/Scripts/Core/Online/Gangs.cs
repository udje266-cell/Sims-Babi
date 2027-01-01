using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un rôle dans un coup : ce qu'il faut y faire, et trois façons dont une seule est la bonne.</summary>
    public sealed class GangRole
    {
        public readonly string Name, Ask;
        public readonly string[] Ways;
        public readonly int Right;
        public GangRole(string name, string ask, int right, params string[] ways) { Name = name; Ask = ask; Right = right; Ways = ways; }
    }

    /// <summary>
    /// Un coup de groupe. Toujours contre le jeu, jamais contre un joueur ; ni drogue ni armes.
    /// Avec un essai par jour réel, un membre gagne sur un mois moins qu'un petit métier honnête.
    /// </summary>
    public sealed class GangJob
    {
        public string Id, Name, Icon;

        /// <summary>Commune où il se fait, ou null pour celle de la planque.</summary>
        public string CommuneId;

        /// <summary>Seulement la nuit, quand les magasins sont fermés.</summary>
        public bool IsNight;

        /// <summary>Gain quand tout réussit, par participant : quatre coups par mois restent sous le plus petit salaire honnête, puis indices que chacun laisse et indices contre le groupe.</summary>
        public int Gain, Clues, GangClues;
        public GangRole[] Roles;

        public static readonly IReadOnlyList<GangJob> All = new[]
        {
            new GangJob { Id = "concert", Name = "Faux billets de concert", Icon = "fete", Gain = 14000, Clues = 14, GangClues = 12, Roles = new[]
            {
                new GangRole("Imprimeur", "Les billets sortent trop pâles", 1, "Les vendre quand même", "Changer l'encre", "Les colorier au feutre"),
                new GangRole("Vendeur", "Un client regarde le billet de près", 0, "Lui parler du chanteur", "Partir en courant", "Lui dire que c'est un faux"),
                new GangRole("Guetteur", "Un agent tourne au coin de la rue", 2, "Lui faire signe", "Crier « police ! »", "Siffler deux fois, doucement"),
            } },
            new GangJob { Id = "contrefacon", Name = "Contrefaçon", Icon = "vetement", CommuneId = "adjame", Gain = 16000, Clues = 16, GangClues = 14, Roles = new[]
            {
                new GangRole("Couturier", "Le logo est à l'envers", 2, "Dire que c'est la mode", "Tout jeter", "Découdre et recommencer"),
                new GangRole("Livreur", "Un contrôle au carrefour", 0, "Prendre la petite rue", "Klaxonner", "Doubler tout le monde"),
                new GangRole("Vendeur", "On demande un reçu", 1, "Demander sa carte d'identité", "Dire que la caisse est en panne", "Écrire son vrai nom"),
            } },
            new GangJob { Id = "essence", Name = "Trafic d'essence", Icon = "gaz", CommuneId = "port-bouet", Gain = 17000, Clues = 18, GangClues = 16, Roles = new[]
            {
                new GangRole("Pompiste", "Un bidon fuit", 1, "Continuer", "Changer de bidon", "Mettre du chewing-gum"),
                new GangRole("Chauffeur", "La voiture sent l'essence", 0, "Ouvrir toutes les vitres", "Mettre du parfum", "Allumer la clim"),
                new GangRole("Guetteur", "Une patrouille ralentit", 2, "Courir", "Se cacher sous la voiture", "Faire semblant de réparer un pneu"),
            } },
            new GangJob { Id = "arnaque", Name = "Arnaque en ligne", Icon = "bureau", Gain = 17000, Clues = 18, GangClues = 16, Roles = new[]
            {
                new GangRole("Rédacteur", "Le message est plein de fautes", 0, "Le relire à voix haute", "En ajouter d'autres", "L'écrire en majuscules"),
                new GangRole("Technicien", "La connexion saute", 1, "Appeler l'opérateur à son nom", "Passer sur une autre puce", "Souffler sur le téléphone"),
                new GangRole("Caissier", "Le virement est bloqué", 2, "Appeler la vraie banque", "Se plaindre en ligne", "Attendre sans rien toucher"),
            } },
            new GangJob { Id = "contrebande", Name = "Contrebande au port", Icon = "colis", CommuneId = "port-bouet", Gain = 20000, Clues = 22, GangClues = 20, Roles = new[]
            {
                new GangRole("Docker", "La caisse est trop lourde", 1, "La pousser à l'eau", "Prendre le chariot", "L'ouvrir sur le quai"),
                new GangRole("Pisteur", "Le douanier compte les caisses", 0, "Lui demander l'heure", "Compter avec lui", "Cacher la dernière"),
                new GangRole("Chauffeur", "Le portail se ferme", 2, "Forcer le passage", "Abandonner le camion", "Sortir derrière un autre camion"),
            } },
            new GangJob { Id = "magasin", Name = "Magasin vide, la nuit", Icon = "courses", IsNight = true, Gain = 22000, Clues = 26, GangClues = 24, Roles = new[]
            {
                new GangRole("Serrurier", "La serrure résiste", 0, "Essayer la porte de derrière", "Sonner", "Secouer le rideau de fer"),
                new GangRole("Électricien", "Une lumière rouge clignote", 1, "Danser devant", "Couper le compteur", "La recouvrir d'un pagne"),
                new GangRole("Porteur", "Un chien arrive", 2, "Aboyer", "Tout lâcher", "Lui laisser son sandwich"),
                new GangRole("Guetteur", "Une fenêtre s'allume en face", 0, "Ne plus bouger", "Faire coucou", "Allumer sa lampe"),
            } },
        };

        public static GangJob Find(string id)
        {
            foreach (GangJob job in All)
                if (job.Id == id) return job;
            return null;
        }
    }

    public enum GangRank : byte { Member, Chief }

    public sealed class GangMember
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public GangRank Rank { get; set; }

        /// <summary>Ce qu'il a versé dans la caisse depuis qu'il est là, puis jour réel (depuis 1970) de son dernier coup.</summary>
        public int Given { get; set; }
        public int LastJobDay { get; set; }

        /// <summary>Remplis à l'envoi.</summary>
        public bool IsOnline, IsJailed;

        internal void Write(PacketWriter packet) => packet.Add(Id).Add(Name).Add((byte)Rank).Add(Given).Add((byte)((IsOnline ? 1 : 0) | (IsJailed ? 2 : 0)));
        internal static GangMember Read(PacketReader packet)
        {
            var member = new GangMember { Id = packet.Text(), Name = packet.Text(), Rank = (GangRank)packet.Byte(), Given = packet.Int() };
            byte state = packet.Byte();
            member.IsOnline = (state & 1) != 0;
            member.IsJailed = (state & 2) != 0;
            return member;
        }
    }

    /// <summary>Un groupe illégal, tel que le voit un membre. Il n'existe que dans la ville des adultes, et personne d'autre n'en connaît la liste.</summary>
    public sealed class Gang
    {
        public const int MinCrew = 3, MaxMembers = 10, MinName = 3, MaxName = 20;

        /// <summary>Loyer de la planque, en liquide, pour un mois de jeu payé d'avance ; et ce que la caisse peut garder.</summary>
        /// <summary>Destination du voyage rapide (ActionKind.FastTravel) : devant la porte de sa planque, d'où que l'on parte.</summary>
        public const string HideoutTravel = "planque";

        /// <summary>Le prix pour y être déposé : celui du voyage rapide, même dans sa propre commune.</summary>
        public static int HideoutFare(string from, string to, float hour)
        {
            from = Area.ParentId(from);
            return Fares.Fast(Fares.UriGo(Roads.Between(from, to).Count, hour, false, Roads.Toll(from, to)));
        }

        public const int HideoutRent = 30000, MaxTill = 1000000;

        /// <summary>Retrait d'un membre par jour réel, sauf le chef.</summary>
        public const int MemberLimit = 50000;

        /// <summary>Secondes réelles : pour que l'équipe se présente, pour le geste de chacun, pour rentrer à la planque.</summary>
        public const int GatherSeconds = 120, WorkSeconds = 15, JobSeconds = 480;

        /// <summary>Chances de réussir en pour cent : au départ, puis pour chaque rôle bien joué. Au plus 85.</summary>
        public const int BaseChance = 25, ChancePerRole = 20, MaxChance = 85;

        /// <summary>Indices contre le groupe : à partir de là une perquisition peut être demandée ; ce qui s'efface par jour réel.</summary>
        public const int WarrantClues = 60, MaxClues = 100, CluesLostPerDay = 5;

        /// <summary>Relevés d'enquêteurs joueurs à réunir pour trouver la planque, et heures réelles pendant lesquelles un lieu garde des traces.</summary>
        public const int ReportsNeeded = 3, TraceHours = 24;

        /// <summary>Celui qui parle : sa peine baisse d'autant, en pour cent, et cela vaut un relevé. Après une perquisition, jours réels sans planque.</summary>
        public const int TalkCut = 50, ClosedDays = 2;

        /// <summary>Chances de réussir, en pour cent, avec tant de rôles bien joués.</summary>
        public static int ChanceOf(int right) => Math.Min(MaxChance, BaseChance + ChancePerRole * Math.Max(0, right));

        public string Id = "", Name = "", CommuneId = "";
        public int Till, Clues, Reports;

        /// <summary>Heure du serveur où le loyer est à repayer, 0 sans planque ; puis fin de l'interdiction après une perquisition.</summary>
        public long RentUntil, ClosedUntil;

        /// <summary>La porte de la planque, dans la rue de CommuneId.</summary>
        public MapPoint Door;
        public readonly List<GangMember> Members = new List<GangMember>();

        public GangMember Find(string id) => Members.Find(member => member.Id == id);

        public void Write(PacketWriter packet)
        {
            packet.Add(Id).Add(Name).Add(CommuneId).Add(Till).Add(Clues).Add(Reports).Add(RentUntil).Add(ClosedUntil).Add(Door.X).Add(Door.Y).Add((byte)Members.Count);
            foreach (GangMember member in Members) member.Write(packet);
        }

        public static Gang Read(PacketReader packet)
        {
            var gang = new Gang { Id = packet.Text(), Name = packet.Text(), CommuneId = packet.Text(), Till = packet.Int(), Clues = packet.Int(), Reports = packet.Int(), RentUntil = packet.Long(), ClosedUntil = packet.Long(), Door = new MapPoint(packet.Float(), packet.Float()) };
            for (int count = packet.Byte(); count > 0; count--) gang.Members.Add(GangMember.Read(packet));
            return gang;
        }
    }

    /// <summary>On me propose d'entrer dans un groupe.</summary>
    public sealed class GangInvite
    {
        public string GangId = "", GangName = "", FromName = "";
        public void Write(PacketWriter packet) => packet.Add(GangId).Add(GangName).Add(FromName);
        public static GangInvite Read(PacketReader packet) => new GangInvite { GangId = packet.Text(), GangName = packet.Text(), FromName = packet.Text() };
    }

    public enum HeistStep : byte { None, Gathering, Working, Leaving }

    /// <summary>Le coup en cours, vu par un participant.</summary>
    public sealed class HeistView
    {
        public string JobId = "", CommuneId = "";
        public HeistStep Step;

        /// <summary>Son rôle, son rang dans GangJob.Roles ; ou 255 s'il n'en a pas encore.</summary>
        public byte Role = 255;

        /// <summary>Bit d'un rôle : pris, puis joué.</summary>
        public byte Taken, Played;

        /// <summary>Heure du serveur où l'étape expire, puis où son geste se termine (0 s'il ne fait rien).</summary>
        public long Until, WorkUntil;

        /// <summary>Où il doit aller : son poste, puis la planque.</summary>
        public MapPoint Place;

        public GangJob Job => GangJob.Find(JobId);

        public void Write(PacketWriter packet) => packet.Add(JobId).Add(CommuneId).Add((byte)Step).Add(Role).Add(Taken).Add(Played).Add(Until).Add(WorkUntil).Add(Place.X).Add(Place.Y);
        public static HeistView Read(PacketReader packet) => new HeistView
        {
            JobId = packet.Text(), CommuneId = packet.Text(), Step = (HeistStep)packet.Byte(), Role = packet.Byte(), Taken = packet.Byte(), Played = packet.Byte(),
            Until = packet.Long(), WorkUntil = packet.Long(), Place = new MapPoint(packet.Float(), packet.Float())
        };
    }

    /// <summary>Ce qu'un policier joueur en service sait d'une enquête. Le nom du groupe et sa planque ne viennent qu'avec assez de relevés.</summary>
    public sealed class InquiryView
    {
        public string Id = "", GangName = "", CommuneId = "", JobId = "";
        public int Reports, Clues;

        /// <summary>Un lieu à relever, ou la planque quand la perquisition est accordée.</summary>
        public MapPoint Place;
        public bool HasWarrant;

        public void Write(PacketWriter packet) => packet.Add(Id).Add(GangName).Add(CommuneId).Add(JobId).Add(Reports).Add(Clues).Add(Place.X).Add(Place.Y).Add((byte)(HasWarrant ? 1 : 0));
        public static InquiryView Read(PacketReader packet) => new InquiryView
        {
            Id = packet.Text(), GangName = packet.Text(), CommuneId = packet.Text(), JobId = packet.Text(), Reports = packet.Int(), Clues = packet.Int(), Place = new MapPoint(packet.Float(), packet.Float()), HasWarrant = packet.Byte() != 0
        };
    }
}
