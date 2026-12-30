
namespace SimsBabi.Core.Online
{
    /// <summary>Papiers du personnage, montrés à quelqu'un juste à côté. Jamais l'âge, la naissance ni rien du vrai joueur.</summary>
    public enum PaperKind : byte { Identity, Licence, CarPapers }

    /// <summary>Un papier que quelqu'un vient de montrer, tel que le serveur l'a rempli.</summary>
    public sealed class Paper
    {
        public PaperKind Kind;
        public string OwnerId = "", OwnerName = "", Number = "";
        public PlayerLook Look;

        /// <summary>Commune où il habite, métier affiché (vide s'il est illégal) et, pour la carte grise, modèle de la voiture.</summary>
        public string HomeId = "", JobId = "", CarId = "";
        public byte CarColor;

        public void Write(PacketWriter packet) =>
            packet.Add((byte)Kind).Add(OwnerId).Add(OwnerName).Add(Number).Add(Look).Add(HomeId).Add(JobId).Add(CarId).Add(CarColor);

        public static Paper Read(PacketReader packet) => new Paper
        {
            Kind = (PaperKind)packet.Byte(), OwnerId = packet.Text(), OwnerName = packet.Text(), Number = packet.Text(),
            Look = packet.Look(), HomeId = packet.Text(), JobId = packet.Text(), CarId = packet.Text(), CarColor = packet.Byte(),
        };
    }

    /// <summary>Une facture en attente, reçue ou envoyée.</summary>
    public sealed class Bill
    {
        /// <summary>Trois en attente au plus vers une même personne ; sans réponse, elle tombe au bout de trois jours réels.</summary>
        public const int MaxWaiting = 3, MaxAmount = 1000000, MinAmount = 100, MaxReasonLength = 60, Days = 3;

        public string Id { get; set; } = "";

        /// <summary>L'autre joueur : celui qui la fait si elle est reçue, celui qui doit payer sinon.</summary>
        public string OtherId { get; set; } = "";
        public string OtherName { get; set; } = "";
        public string Reason { get; set; } = "";
        public int Amount { get; set; }
        public bool IsMine { get; set; }

        public void Write(PacketWriter packet) => packet.Add(Id).Add(OtherId).Add(OtherName).Add(Reason).Add(Amount).Add((byte)(IsMine ? 1 : 0));

        public static Bill Read(PacketReader packet) => new Bill
        {
            Id = packet.Text(), OtherId = packet.Text(), OtherName = packet.Text(), Reason = packet.Text(), Amount = packet.Int(), IsMine = packet.Byte() == 1,
        };
    }

    /// <summary>Work : celui qui propose emploie l'autre. Loan : il lui prête de l'argent. CarRent : il lui loue sa voiture.</summary>
    public enum DealKind : byte { Work, Loan, CarRent }

    public enum DealState : byte { Proposed, Running, Late }

    /// <summary>Un contrat entre deux joueurs. Ses termes ne changent plus une fois proposés : pour les changer, on en propose un autre.</summary>
    public sealed class Deal
    {
        /// <summary>Contrats en cours ou proposés, au plus, pour un joueur.</summary>
        public const int MaxDeals = 4, MaxTaskLength = 60, ProposalMinutes = 10;

        /// <summary>Salaire ou location par jour de jeu, et durée en jours de jeu.</summary>
        public const int MinDaily = 1000, MaxDaily = 100000, MaxDays = 14;

        /// <summary>Prêt entre amis : somme, intérêt en pour cent et mensualités, une par mois de jeu.</summary>
        public const int MinLoan = 10000, MaxLoan = 500000, MaxInterest = 10, MaxMonths = 6;

        /// <summary>Écrit par un avocat : prêt plus grand et plus long, travail d'un mois. Honoraires permis, payés par celui qui propose quand les deux ont signé.</summary>
        public const int MaxDraftedLoan = 2000000, MaxDraftedMonths = 12, MaxDraftedDays = GameClock.DaysPerMonth, MinFee = 5000, MaxFee = 50000;

        public string Id { get; set; } = "";
        public DealKind Kind { get; set; }
        public DealState State { get; set; }

        /// <summary>Celui qui propose, puis celui qui signe.</summary>
        public string FromId { get; set; } = "";
        public string FromName { get; set; } = "";
        public string ToId { get; set; } = "";
        public string ToName { get; set; } = "";

        /// <summary>Tâche à faire, écrite par celui qui embauche ; vide pour les autres contrats.</summary>
        public string Task { get; set; } = "";

        /// <summary>Voiture louée, remplie par le serveur ; vide pour les autres contrats.</summary>
        public string CarId { get; set; } = "";

        /// <summary>Par jour pour un travail ou une location, somme prêtée pour un prêt.</summary>
        public int Amount { get; set; }

        /// <summary>Jours, ou mois pour un prêt.</summary>
        public int Length { get; set; }

        /// <summary>Intérêt du prêt, en pour cent.</summary>
        public int Interest { get; set; }

        /// <summary>L'avocat qui l'a écrit, ou vide, et ses honoraires. NeedsMe : proposé et pas encore signé par celui qui le reçoit dans ce paquet.</summary>
        public string LawyerName { get; set; } = "";
        public int Fee { get; set; }
        public bool NeedsMe;
        public bool IsDrafted => LawyerName.Length > 0;

        /// <summary>Échéances déjà payées, et celles manquées de suite.</summary>
        public int Paid { get; set; }
        public int Missed { get; set; }

        /// <summary>Jour de jeu de la prochaine échéance, une fois signé.</summary>
        public int NextDay { get; set; }

        /// <summary>Celui qui paie les échéances : l'employeur, l'emprunteur ou le locataire.</summary>
        public string PayerId => Kind == DealKind.Work ? FromId : ToId;

        /// <summary>Ce que l'échéance numéro n, comptée depuis zéro, fait payer. La dernière d'un prêt prend le reste de l'arrondi.</summary>
        public int Due(int n)
        {
            if (Kind != DealKind.Loan) return Amount;
            int total = Total, part = total / Length;
            return n == Length - 1 ? total - part * (Length - 1) : part;
        }

        /// <summary>Tout ce que le payeur aura versé à la fin.</summary>
        public int Total => Kind == DealKind.Loan ? Amount + (int)((long)Amount * Interest / 100) : Amount * Length;

        /// <summary>Vide si les termes sont permis, sinon la raison à montrer.</summary>
        public string Refusal()
        {
            if (Kind > DealKind.CarRent) return "Ce contrat n'existe pas.";
            if (Kind == DealKind.Loan)
            {
                if (Amount < MinLoan || Amount > (IsDrafted ? MaxDraftedLoan : MaxLoan)) return $"Un prêt va de {Francs.Of(MinLoan)} à {Francs.Of(IsDrafted ? MaxDraftedLoan : MaxLoan)}.";
                if (Interest < 0 || Interest > MaxInterest) return $"L'intérêt ne dépasse pas {MaxInterest} %.";
                return Length < 1 || Length > (IsDrafted ? MaxDraftedMonths : MaxMonths) ? $"Un prêt se rend en {(IsDrafted ? MaxDraftedMonths : MaxMonths)} mois au plus." : "";
            }
            if (Amount < MinDaily || Amount > MaxDaily) return $"Le prix va de {Francs.Of(MinDaily)} à {Francs.Of(MaxDaily)} par jour.";
            return Length < 1 || Length > (IsDrafted ? MaxDraftedDays : MaxDays) ? $"Un contrat dure {(IsDrafted ? MaxDraftedDays : MaxDays)} jours au plus." : "";
        }

        /// <summary>Texte de ProposeDeal : joueur, genre, somme, durée, intérêt, tâche. La tâche vient en dernier : elle peut contenir n'importe quoi.</summary>
        public string Encode() => string.Join("|", ToId, ((int)Kind).ToString(), Amount.ToString(), Length.ToString(), Interest.ToString(), Task);

        /// <summary>Null si le texte est mal formé.</summary>
        public static Deal Decode(string text)
        {
            string[] parts = (text ?? "").Split(new[] { '|' }, 6);
            if (parts.Length != 6 || !byte.TryParse(parts[1], out byte kind) || !int.TryParse(parts[2], out int amount)
                || !int.TryParse(parts[3], out int length) || !int.TryParse(parts[4], out int interest)) return null;
            return new Deal { ToId = parts[0], Kind = (DealKind)kind, Amount = amount, Length = length, Interest = interest, Task = parts[5].Trim() };
        }

        public void Write(PacketWriter packet) => packet.Add(Id).Add((byte)Kind).Add((byte)State).Add(FromId).Add(FromName).Add(ToId).Add(ToName)
            .Add(Task).Add(Amount).Add((byte)Length).Add((byte)Interest).Add((byte)Paid).Add((byte)Missed).Add(NextDay).Add(CarId).Add(LawyerName).Add(Fee).Add((byte)(NeedsMe ? 1 : 0));

        public static Deal Read(PacketReader packet) => new Deal
        {
            Id = packet.Text(), Kind = (DealKind)packet.Byte(), State = (DealState)packet.Byte(), FromId = packet.Text(), FromName = packet.Text(),
            ToId = packet.Text(), ToName = packet.Text(), Task = packet.Text(), Amount = packet.Int(), Length = packet.Byte(), Interest = packet.Byte(),
            Paid = packet.Byte(), Missed = packet.Byte(), NextDay = packet.Int(), CarId = packet.Text(), LawyerName = packet.Text(), Fee = packet.Int(), NeedsMe = packet.Byte() == 1,
        };
    }
}
