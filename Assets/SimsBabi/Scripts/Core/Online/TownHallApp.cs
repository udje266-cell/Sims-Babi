using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Les trois annonces d'une élection.</summary>
    public enum TownNoteKind : byte { Entries, Vote, Mayor }

    /// <summary>
    /// Une annonce de sa mairie. Rangée dans le compte dès qu'elle est dite : c'est ce qui empêche de la redire après une panne.
    /// Sur un téléphone à applications, elle se lit dans UriMairie ; sur La Brique, dans les messages.
    /// </summary>
    public sealed class TownNote
    {
        /// <summary>Annonces gardées et montrées, de la plus ancienne à la plus récente.</summary>
        public const int Shown = 8;

        public TownNoteKind Kind { get; set; }
        public string CommuneId { get; set; } = "";

        /// <summary>Le mois dont elle parle (voir CivicState.Month) ; il reste au serveur.</summary>
        public int Month { get; set; }
        public long At { get; set; }
        public string Text { get; set; } = "";
        public bool IsRead { get; set; }

        public void Write(PacketWriter packet) => packet.Add((byte)Kind).Add(CommuneId).Add(At).Add(Text).Add((byte)(IsRead ? 1 : 0));
        public static TownNote Read(PacketReader packet) => new TownNote { Kind = (TownNoteKind)packet.Byte(), CommuneId = packet.Text(), At = packet.Long(), Text = packet.Text(), IsRead = packet.Byte() == 1 };
    }

    /// <summary>
    /// Sa mairie, vue d'UriMairie : tout se lit, rien ne se décide. Voter, se présenter et les pouvoirs du maire restent à l'accueil (CivicView).
    /// Pendant le vote, aucun nombre de voix n'y est, même celles d'avant.
    /// </summary>
    public sealed class TownView
    {
        /// <summary>Vide : il n'habite aucune commune, et rien d'autre n'est rempli.</summary>
        public string CommuneId = "";
        public string MayorId = "", MayorName = "";
        public PlayerLook MayorLook = new PlayerLook();
        public RacePhase Phase;

        /// <summary>Fin de l'étape, puis fin du mandat, en millisecondes UTC.</summary>
        public long PhaseEnds, TermEnds;
        public byte Tax;
        public int Budget;

        /// <summary>L'heure où chaque chantier finit, dans l'ordre de CivicWork.All, ou 0.</summary>
        public long[] WorksEnd = Array.Empty<long>();

        /// <summary>Ceux qui se présentent, puis la dernière élection comptée, du plus voté au moins voté.</summary>
        public List<Candidate> Candidates = new List<Candidate>(), Results = new List<Candidate>();

        /// <summary>« Puis-je me présenter ? » et « Puis-je voter ? » : oui ou non, et la réponse en une phrase.</summary>
        public bool MayRun, MayVote;
        public string RunAnswer = "", VoteAnswer = "";

        /// <summary>Les événements à venir ou en cours dans la commune.</summary>
        public List<Festival> Festivals = new List<Festival>();

        public void Write(PacketWriter packet)
        {
            packet.Add(CommuneId).Add(MayorId).Add(MayorName).Add(MayorLook).Add((byte)Phase).Add(PhaseEnds).Add(TermEnds).Add(Tax).Add(Budget).Add((byte)WorksEnd.Length);
            foreach (long end in WorksEnd) packet.Add(end);
            packet.Add((byte)Candidates.Count);
            foreach (Candidate one in Candidates) one.Write(packet);
            packet.Add((byte)Results.Count);
            foreach (Candidate one in Results) one.Write(packet);
            packet.Add((byte)((MayRun ? 1 : 0) | (MayVote ? 2 : 0))).Add(RunAnswer).Add(VoteAnswer).Add((byte)Festivals.Count);
            foreach (Festival one in Festivals) one.Write(packet);
        }

        public static TownView Read(PacketReader packet)
        {
            var view = new TownView
            {
                CommuneId = packet.Text(), MayorId = packet.Text(), MayorName = packet.Text(), MayorLook = packet.Look(), Phase = (RacePhase)packet.Byte(),
                PhaseEnds = packet.Long(), TermEnds = packet.Long(), Tax = packet.Byte(), Budget = packet.Int(), WorksEnd = new long[packet.Byte()]
            };
            for (int i = 0; i < view.WorksEnd.Length; i++) view.WorksEnd[i] = packet.Long();
            for (int left = packet.Byte(); left > 0; left--) view.Candidates.Add(Candidate.Read(packet));
            for (int left = packet.Byte(); left > 0; left--) view.Results.Add(Candidate.Read(packet));
            byte may = packet.Byte();
            view.MayRun = (may & 1) != 0;
            view.MayVote = (may & 2) != 0;
            view.RunAnswer = packet.Text();
            view.VoteAnswer = packet.Text();
            for (int left = packet.Byte(); left > 0; left--) view.Festivals.Add(Festival.Read(packet));
            return view;
        }

        /// <summary>La porte de la mairie dans la rue de cette commune, ou null.</summary>
        public static StreetPlace DoorOf(string communeId)
        {
            foreach (StreetPlace place in StreetMap.Of(communeId).Places)
                if (place.Work?.Id == "mairie") return place;
            return null;
        }
    }
}
