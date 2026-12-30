using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un métier qui se joue dans la rue. Le salaire du métier tombe toujours seul ; le service ajoute des primes.</summary>
    public enum DutyKind : byte { None, Police, Health }

    /// <summary>Pourquoi on appelle. Les quatre premiers vont à la police, les autres aux soignants.</summary>
    public enum HelpKind : byte { Accident, Dispute, LostItem, Suspect, Faint, Fall, Hunger }

    /// <summary>
    /// Où en est une intervention. Going : en route. Police : Talking, puis Done. Santé : Examining, Caring, puis Carrying
    /// jusqu'au brancard et Driving jusqu'à la sortie de la commune, si le malade doit être hospitalisé.
    /// </summary>
    public enum HelpStep : byte { Offered, Going, Talking, Examining, Caring, Carrying, Driving, Done }

    /// <summary>La posture d'un personnage, en plus de son trajet.</summary>
    public enum BodyState : byte { Standing, Lying, OnStretcher, Cuffed }

    /// <summary>Motif d'une contravention. Le serveur garde ce que chacun a fait au volant et vérifie.</summary>
    public enum OffenceKind : byte { Speeding, RedLight, Shocks, NoPapers }

    public static class Duty
    {
        /// <summary>Temps réel pour accepter un appel, puis pour arriver, en secondes. Ensuite le jeu envoie quelqu'un.</summary>
        public const int OfferSeconds = 20, ArriveSeconds = 180;

        /// <summary>Prime d'une intervention terminée, à l'échelon 1 ; 10 % de plus par échelon. Elle demande une note de 3 au moins.</summary>
        public const int Bonus = 3000, MaxPaidPerDay = 10, MinStars = 3;

        /// <summary>Contravention, et soin payé par un joueur soigné sur place ; bien moins que l'hôpital.</summary>
        public const int FineAmount = 10000, CareFee = 5000;

        /// <summary>Une infraction se verbalise pendant deux minutes réelles. Trois contraventions sans motif dans un jour de jeu : suspension.</summary>
        public const int OffenceSeconds = 120, MaxWrongFines = 3, SuspendedDays = 2;

        /// <summary>Un joueur arrêté suit le policier au plus ce temps-là, en secondes ; ensuite une patrouille l'emmène.</summary>
        public const int EscortSeconds = 120;

        /// <summary>Distance pour agir sur quelqu'un.</summary>
        public const float ReachMeters = 3f;

        public static DutyKind Of(Job job) => job == null ? DutyKind.None : job.IsPolice ? DutyKind.Police : IsHealth(job.Id) ? DutyKind.Health : DutyKind.None;
        public static DutyKind Of(HelpKind help) => help < HelpKind.Faint ? DutyKind.Police : DutyKind.Health;

        static bool IsHealth(string job) => job == "ambulancier" || job == "soignant" || job == "infirmier" || job == "medecin";

        /// <summary>Peut donner les soins lui-même ; sinon un collègue du jeu les donne, un peu plus lentement.</summary>
        public static bool CanCare(string job) => job == "infirmier" || job == "medecin";
    }

    /// <summary>Ce dont souffre un malade : trois soins proposés, un seul est le bon.</summary>
    public sealed class Case
    {
        public string Id, Signs, Finding;
        public string[] Cares;
        public int Right;
        public bool NeedsHospital;

        static Case Of(string id, string signs, string finding, bool needsHospital, int right, params string[] cares) =>
            new Case { Id = id, Signs = signs, Finding = finding, NeedsHospital = needsHospital, Right = right, Cares = cares };

        public static readonly IReadOnlyList<Case> All = new[]
        {
            Of("chaleur", "Tête qui tourne, peau très chaude", "Coup de chaleur", false, 0, "L'installer à l'ombre et le faire boire", "Le faire marcher", "Le couvrir"),
            Of("faim", "Jambes molles, mains qui tremblent", "Il n'a rien mangé depuis longtemps", false, 1, "Le faire courir un peu", "Lui donner à boire et à manger", "Lui bander la main"),
            Of("cheville", "Il ne pose plus le pied par terre", "Cheville foulée", false, 2, "Lui faire faire des pas", "Masser fort", "Mettre du froid et un bandage"),
            Of("coupure", "Une main qui saigne un peu", "Petite coupure", false, 0, "Nettoyer et mettre un pansement", "Attendre que ça passe", "Mettre du froid"),
            Of("bras", "Un bras gonflé qu'il tient contre lui", "Bras sans doute cassé", true, 1, "Tirer sur le bras", "Immobiliser le bras", "Masser le bras"),
            Of("malaise", "Pâle, il répond lentement", "Malaise à surveiller", true, 2, "Le mettre debout", "Le laisser seul", "L'allonger et surveiller sa respiration"),
        };

        public static Case Find(string id)
        {
            foreach (Case known in All)
                if (known.Id == id) return known;
            return null;
        }
    }

    /// <summary>Un appel, vu par celui qui y répond.</summary>
    public sealed class HelpCall
    {
        public string Id = "", ClientId = "", ClientName = "", CommuneId = "", CaseId = "";
        public HelpKind Kind;
        public HelpStep Step;
        public MapPoint Place;

        /// <summary>Heure du serveur où l'étape se termine ou expire, ou 0.</summary>
        public long Until;

        public void Write(PacketWriter packet) => packet.Add(Id).Add(ClientId).Add(ClientName).Add(CommuneId).Add(CaseId)
            .Add((byte)Kind).Add((byte)Step).Add(Place.X).Add(Place.Y).Add(Until);

        public static HelpCall Read(PacketReader packet) => new HelpCall
        {
            Id = packet.Text(), ClientId = packet.Text(), ClientName = packet.Text(), CommuneId = packet.Text(), CaseId = packet.Text(),
            Kind = (HelpKind)packet.Byte(), Step = (HelpStep)packet.Byte(), Place = new MapPoint(packet.Float(), packet.Float()), Until = packet.Long(),
        };
    }

    /// <summary>Le service d'un joueur : en cours ou non, appel proposé ou accepté, bilan du jour.</summary>
    public sealed class DutyState
    {
        public DutyKind Kind;
        public bool IsOn, HasCar;

        /// <summary>Jours de jeu de suspension restants.</summary>
        public byte SuspendedDays;

        /// <summary>Interventions et primes de la journée de jeu, puis contraventions sans motif.</summary>
        public byte Done, WrongFines;
        public int Earned;
        public HelpCall Call;

        /// <summary>Joueur menotté que l'on escorte, ou vide.</summary>
        public string EscortId = "";

        public void Write(PacketWriter packet)
        {
            packet.Add((byte)Kind).Add((byte)((IsOn ? 1 : 0) | (HasCar ? 2 : 0) | (Call != null ? 4 : 0))).Add(SuspendedDays).Add(Done).Add(WrongFines).Add(Earned).Add(EscortId);
            Call?.Write(packet);
        }

        public static DutyState Read(PacketReader packet)
        {
            var kind = (DutyKind)packet.Byte();
            byte flags = packet.Byte();
            return new DutyState
            {
                Kind = kind, IsOn = (flags & 1) != 0, HasCar = (flags & 2) != 0, SuspendedDays = packet.Byte(), Done = packet.Byte(), WrongFines = packet.Byte(),
                Earned = packet.Int(), EscortId = packet.Text(), Call = (flags & 4) != 0 ? HelpCall.Read(packet) : null,
            };
        }
    }

    public enum HelpPhase : byte { None, Searching, Coming, Here, Rating }

    /// <summary>Son propre appel, vu par celui qui a demandé de l'aide.</summary>
    public sealed class HelpStatus
    {
        public HelpPhase Phase;
        public HelpKind Kind;
        public string WorkerId = "", WorkerName = "";

        public void Write(PacketWriter packet) => packet.Add((byte)Phase).Add((byte)Kind).Add(WorkerId).Add(WorkerName);

        public static HelpStatus Read(PacketReader packet) =>
            new HelpStatus { Phase = (HelpPhase)packet.Byte(), Kind = (HelpKind)packet.Byte(), WorkerId = packet.Text(), WorkerName = packet.Text() };
    }

    /// <summary>Une question posée par quelqu'un en service : montrer un papier, ou accepter un soin payant.</summary>
    public enum AskKind : byte { Paper, Care }

    public sealed class Asked
    {
        public AskKind Kind;
        public string FromId = "", FromName = "";

        /// <summary>Le papier (PaperKind), ou le prix du soin.</summary>
        public int Value;
        public long Until;

        public void Write(PacketWriter packet) => packet.Add((byte)Kind).Add(FromId).Add(FromName).Add(Value).Add(Until);

        public static Asked Read(PacketReader packet) =>
            new Asked { Kind = (AskKind)packet.Byte(), FromId = packet.Text(), FromName = packet.Text(), Value = packet.Int(), Until = packet.Long() };
    }
}
