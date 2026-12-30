using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Ce que l'on fait à deux, entre joueurs. Le rang sert dans les paquets et les comptes : on ajoute à la fin, seize au plus.</summary>
    public enum CourtKind : byte { Confess, Compliment, Joke, Secret, Date, Couple, HoldHand, Hug, CheekKiss, Home, Engage, Marry, Kiss }

    public sealed class CourtAct
    {
        public CourtKind Kind { get; private set; }
        public string Label { get; private set; }
        public string Icon { get; private set; }

        /// <summary>Points d'amour, gagnés une seule fois par jour de jeu pour les deux.</summary>
        public float Points { get; private set; }

        /// <summary>Niveau d'amour demandé.</summary>
        public float From { get; private set; }

        /// <summary>Après le prénom : la question posée à l'autre, ou, pour un mot doux, ce qu'il lit.</summary>
        public string Told { get; private set; }

        /// <summary>Le geste joué dans la rue ; null pour le reste.</summary>
        public Gesture? Gesture { get; private set; }

        /// <summary>Un mot doux se dit ; tout le reste se demande.</summary>
        public bool IsAsked => Kind != CourtKind.Compliment && Kind != CourtKind.Joke && Kind != CourtKind.Secret;

        static CourtAct Of(CourtKind kind, string label, string icon, float points, float from, string told, Gesture? gesture = null) =>
            new CourtAct { Kind = kind, Label = label, Icon = icon, Points = points, From = from, Told = told, Gesture = gesture };

        /// <summary>Dans l'ordre de CourtKind. Les niveaux sont ceux de l'amour avec un habitant du jeu.</summary>
        public static readonly IReadOnlyList<CourtAct> All = new[]
        {
            Of(CourtKind.Confess, "Avouer ton faible", "coeur", 12f, 0f, "a un faible pour toi. Et toi ?"),
            Of(CourtKind.Compliment, "Un compliment", "etoile", 3f, 0f, "te fait un compliment"),
            Of(CourtKind.Joke, "Le faire rire", "humeur", 3f, 0f, "te raconte une blague"),
            Of(CourtKind.Secret, "Se confier", "message", 4f, 0f, "se confie à toi"),
            Of(CourtKind.Date, "Un tête-à-tête", "horloge", 14f, 0f, "te propose un tête-à-tête"),
            Of(CourtKind.Couple, "Sortir ensemble", "coeur", 10f, Love.TogetherFrom, "te propose de sortir ensemble"),
            Of(CourtKind.HoldHand, "La main", "social", 3f, 0f, "voudrait te tenir la main", Online.Gesture.HoldHand),
            Of(CourtKind.Hug, "Un câlin", "humeur", 4f, 0f, "voudrait te faire un câlin", Online.Gesture.Hug),
            Of(CourtKind.CheekKiss, "Un bisou", "coeur", 4f, 0f, "voudrait te faire un bisou sur la joue", Online.Gesture.CheekKiss),
            Of(CourtKind.Home, "Vivre ensemble", "maison", 8f, Love.HomeFrom, "te propose de vivre ensemble"),
            Of(CourtKind.Engage, "Se fiancer", "fete", 12f, Love.ProposeFrom, "te demande en mariage"),
            Of(CourtKind.Marry, "Se marier", "fete", 0f, 0f, "est devant toi pour le grand jour. Tu dis oui ?"),
            Of(CourtKind.Kiss, "S'embrasser", "coeur", 5f, RomanceView.KissFrom, "voudrait t'embrasser", Online.Gesture.Kiss),
        };

        public static CourtAct At(int rank) => rank >= 0 && rank < All.Count ? All[rank] : null;
    }

    /// <summary>L'histoire entre deux joueurs, telle que l'un des deux la voit. Le serveur et le téléphone y lisent les mêmes règles.</summary>
    public sealed class RomanceView
    {
        public const int WeddingDayOfWeek = 5, MinEngagedDays = 3;
        public const float WedFrom = 9f, WedUntil = 20f, NearMeters = 6f, KissFrom = 60f;

        /// <summary>Temps réel à passer ensemble pour qu'un tête-à-tête compte.</summary>
        public const int DateSeconds = 90;

        public string OtherId = "", OtherName = "";
        public float Heart;
        public LoveStage Stage;

        /// <summary>L'aveu a été accepté.</summary>
        public bool IsStarted;

        /// <summary>Ils habitent déjà ensemble ; puis : le joueur ne veut plus de questions de l'autre.</summary>
        public bool IsHome, IsClosed;

        /// <summary>Tête-à-tête déjà faits, puis jours de jeu : début, mariage, fin de l'attente après une rupture.</summary>
        public int Dates, Since, WeddingDay, CoolUntil;

        /// <summary>Le jour de la dernière demande du joueur, et ce qu'il a déjà tenté ce jour-là, un bit chacun.</summary>
        public int TriedDay, Tried;

        /// <summary>L'heure où le tête-à-tête en cours sera réussi, ou 0.</summary>
        public long DateEndsAt;

        public bool IsCouple => Stage != LoveStage.None;
        public bool IsCooling(int day) => day < CoolUntil;
        public bool HasTried(CourtKind kind, int day) => TriedDay == day && (Tried & 1 << (int)kind) != 0;

        /// <summary>Null si c'est possible aujourd'hui, sinon la raison, assez courte pour un bouton.</summary>
        /// <param name="isTaken">Le joueur est déjà en couple avec quelqu'un d'autre, habitants du jeu compris.</param>
        public string WhyCannot(CourtKind kind, int day, float hour, bool isTaken)
        {
            if (isTaken && !IsCouple) return "Tu es déjà en couple";
            if (IsCooling(day)) return Days(CoolUntil - day);
            if (kind == CourtKind.Confess) return IsStarted ? "C'est déjà dit" : HasTried(kind, day) ? "Pas deux fois par jour" : null;
            if (!IsStarted) return "Avoue d'abord ton faible";
            CourtAct act = CourtAct.All[(int)kind];
            switch (kind)
            {
                case CourtKind.Couple:
                    if (IsCouple) return "Vous êtes ensemble";
                    if (Heart < act.From) return $"Niveau {act.From:0} demandé";
                    if (Dates == 0) return "Un tête-à-tête d'abord";
                    break;
                case CourtKind.HoldHand:
                case CourtKind.Hug:
                case CourtKind.CheekKiss:
                    if (!IsCouple) return "Quand vous serez en couple";
                    break;
                case CourtKind.Kiss:
                    if (!IsCouple) return "Quand vous serez en couple";
                    if (Heart < act.From) return $"Niveau {act.From:0} demandé";
                    break;
                case CourtKind.Home:
                    if (!IsCouple) return "Quand vous serez en couple";
                    if (IsHome) return "Vous vivez ensemble";
                    if (Heart < act.From) return $"Niveau {act.From:0} demandé";
                    break;
                case CourtKind.Engage:
                    if (!IsCouple) return "Quand vous serez en couple";
                    if (Stage != LoveStage.Couple) return "C'est déjà fait";
                    if (Heart < act.From) return $"Niveau {act.From:0} demandé";
                    if (day < Since + Love.DaysBeforeEngagement) return Days(Since + Love.DaysBeforeEngagement - day);
                    break;
                case CourtKind.Marry:
                    if (Stage != LoveStage.Engaged) return Stage == LoveStage.Married ? "C'est déjà fait" : "Fiancez-vous d'abord";
                    if (day < WeddingDay) return Days(WeddingDay - day);
                    if ((day - 1) % GameClock.DaysPerMonth != WeddingDayOfWeek || hour < WedFrom || hour >= WedUntil) return "Un samedi, de 9 h à 20 h";
                    break;
                case CourtKind.Date:
                    if (DateEndsAt > 0) return "Vous y êtes";
                    break;
            }
            return HasTried(kind, day) ? "Déjà fait aujourd'hui" : null;
        }

        static string Days(int count) => $"Dans {count} jour{(count > 1 ? "s" : "")}";

        /// <summary>Minutes de jeu avant la prochaine heure où l'on se marie ; 0 si c'est maintenant.</summary>
        public double MinutesToWedding(double now)
        {
            int day = (int)(now / GameClock.MinutesPerDay) + 1;
            double hour = now % GameClock.MinutesPerDay / 60.0;
            for (int next = Math.Max(day, WeddingDay); ; next++)
            {
                if ((next - 1) % GameClock.DaysPerMonth != WeddingDayOfWeek || next == day && hour >= WedUntil) continue;
                return Math.Max(0.0, (next - 1) * GameClock.MinutesPerDay + WedFrom * 60.0 - now);
            }
        }

        /// <summary>« En couple depuis 3 jours », « Une histoire qui commence ».</summary>
        public string LabelAt(int day)
        {
            if (IsCooling(day)) return "Votre histoire est finie";
            if (!IsStarted) return "Rien n'est dit encore";
            int days = day - Since;
            string since = days > 0 ? $" depuis {days} jour{(days > 1 ? "s" : "")}" : " depuis aujourd'hui";
            switch (Stage)
            {
                case LoveStage.Couple: return "En couple" + since;
                case LoveStage.Engaged: return "Promesse de mariage";
                case LoveStage.Married: return "Mariage" + since;
                default: return Heart >= Love.TogetherFrom ? "Vous vous plaisez beaucoup" : "Une histoire qui commence";
            }
        }

        public void Write(PacketWriter packet) => packet.Add(OtherId).Add(OtherName).Add(Heart).Add((byte)Stage).Add((byte)((IsStarted ? 1 : 0) | (IsHome ? 2 : 0) | (IsClosed ? 4 : 0)))
            .Add(Dates).Add(Since).Add(WeddingDay).Add(CoolUntil).Add(TriedDay).Add(Tried).Add(DateEndsAt);

        public static RomanceView Read(PacketReader packet)
        {
            var view = new RomanceView { OtherId = packet.Text(), OtherName = packet.Text(), Heart = packet.Float(), Stage = (LoveStage)packet.Byte() };
            byte flags = packet.Byte();
            view.IsStarted = (flags & 1) != 0;
            view.IsHome = (flags & 2) != 0;
            view.IsClosed = (flags & 4) != 0;
            view.Dates = packet.Int();
            view.Since = packet.Int();
            view.WeddingDay = packet.Int();
            view.CoolUntil = packet.Int();
            view.TriedDay = packet.Int();
            view.Tried = packet.Int();
            view.DateEndsAt = packet.Long();
            return view;
        }
    }

    /// <summary>La question d'un joueur à un autre. Sans réponse, c'est non.</summary>
    public sealed class CourtAsked
    {
        public string FromId = "", FromName = "";
        public CourtKind Kind;

        /// <summary>Pour vivre ensemble : la part du loyer, par mois de jeu.</summary>
        public int Share;
        public long Until;

        public void Write(PacketWriter packet) => packet.Add(FromId).Add(FromName).Add((byte)Kind).Add(Share).Add(Until);

        public static CourtAsked Read(PacketReader packet) =>
            new CourtAsked { FromId = packet.Text(), FromName = packet.Text(), Kind = (CourtKind)packet.Byte(), Share = packet.Int(), Until = packet.Long() };
    }
}
