using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les groupes illégaux : fonder, inviter, partir, louer une planque et tenir la caisse. Montants et règles dans Core/Online/Gangs.cs,
    /// registre et argent dans GangState.cs, coups dans GangHeists.cs, enquêtes dans GangInquiries.cs, endroits dans GangPlaces.cs.
    /// </summary>
    public sealed partial class GameServer
    {
        const int SmallGangDays = 3, MaxGangInvites = 5, GangInviteHours = 24;

        /// <summary>On peut payer un mois de plus à partir de là, jamais deux mois d'avance.</summary>
        const long RentAheadMilliseconds = GangMonthMilliseconds - RealDayMilliseconds;
        const string NoGangText = "Tu n'as pas de groupe", GangInviteGone = "Cette proposition n'attend plus", NoHideoutText = "Le groupe n'a pas de planque : le chef doit en louer une", ChiefOnly = "Seul le chef en décide";

        /// <summary>Traite une demande sur les groupes. Faux si l'action n'en est pas une.</summary>
        bool ApplyGang(Player player, ClientAction action)
        {
            if (action.Kind < ActionKind.AskGang || action.Kind > ActionKind.TalkToPolice) return false;
            Account me = player.Account;
            if (Town != Town.Main || !me.World.Law.IsOpen)
            {
                // Le téléphone demande tout seul à l'ouverture de l'écran : rien à en dire.
                if (action.Kind != ActionKind.AskGang && action.Kind != ActionKind.AskInquiries) player.Notify(NotInThisTown);
                return true;
            }
            switch (action.Kind)
            {
                case ActionKind.AskGang:
                    ForgetSentGang(player);
                    ShowGang(player);
                    return true;
                case ActionKind.AskInquiries:
                    if (WhyNoInquiry(player) is { } reason) player.Notify(reason + ".");
                    player.SentInquiries = null;
                    ShowInquiries(player);
                    return true;
            }
            // Une somme d'avant une panne du disque passe d'abord ; rien de neuf tant qu'il refuse d'écrire.
            if (!FlushGangPayments(me) || isGangDiskBroken && !SaveGangs())
            {
                player.Notify("Rien ne bouge pour le moment. Réessaie dans un instant.");
                return true;
            }
            GangRecord gang = GangOf(me.Id);
            string problem = gang != null && action.Number <= gang.LastActions.GetValueOrDefault(me.Id) ? "Cette demande est déjà passée" : HandleGang(player, gang, action);
            if (problem.Length > 0) player.Notify(problem + ".");
            else
            {
                // Écrit avec ce que le registre vient de faire.
                if (gang?.Find(me.Id) != null) gang.LastActions[me.Id] = action.Number;
                isGangDirty = true;
            }
            FlushGangPayments(me);
            SettleGangPayouts();
            if (isGangDirty) SaveGangs();
            // Les autres, dont celui que l'on invite ou renvoie, l'apprennent au prochain passage.
            foreach (Player other in players.Values)
                if (other == player || gang != null && GangOf(other.Account.Id) == gang) ShowGang(other);
            SendLife(player);
            return true;
        }

        /// <summary>Renvoie la raison du refus, ou vide.</summary>
        string HandleGang(Player player, GangRecord gang, ClientAction action)
        {
            switch (action.Kind)
            {
                case ActionKind.FoundGang: return FoundGang(player, action.Text);
                case ActionKind.AnswerGang: return AnswerGang(player, action.Text, action.Value == 1);
                case ActionKind.TakeTraces: return TakeTraces(player, action.Text);
                case ActionKind.RaidHideout: return RaidHideout(player, action.Text);
            }
            if (gang == null) return NoGangText;
            GangMember mine = gang.Find(player.Account.Id);
            return action.Kind switch
            {
                ActionKind.InviteToGang => InviteToGang(player, gang, mine, action.Text),
                ActionKind.KickFromGang => KickFromGang(gang, mine, action.Text),
                ActionKind.LeaveGang => QuitGang(player, gang, mine),
                ActionKind.RentHideout => RentHideout(player, gang, mine, action.Text),
                ActionKind.MoveGangCash => MoveGangCash(player, gang, mine, action.Value),
                ActionKind.StartHeist => StartHeist(player, gang, mine, action.Text),
                ActionKind.TakeRole => TakeRole(player, gang, action.Value),
                ActionKind.PlayRole => PlayRole(player, gang, action.Value),
                ActionKind.QuitHeist => QuitHeist(player, gang, mine),
                ActionKind.TalkToPolice => TalkToPolice(player, gang),
                _ => ""
            };
        }

        // ---------------------------------------------------------------- Fonder et inviter

        string FoundGang(Player player, string text)
        {
            Account me = player.Account;
            if (GangOf(me.Id) != null) return "Tu as déjà un groupe : un seul par personne";
            if (ReadGangName(player, text, out string name) is { } problem) return problem;
            var gang = new GangRecord { Id = Guid.NewGuid().ToString("N"), Name = name, CaseId = Guid.NewGuid().ToString("N") };
            GangsNow.Gangs.Add(gang);
            JoinGang(gang, me, GangRank.Chief);
            player.Notify($"{name} est né, et tu en es le chef. Réunis au moins {Gang.MinCrew} membres en {SmallGangDays} jours, puis loue une planque.");
            return "";
        }

        /// <summary>Les règles des noms d'entreprise. Null si le nom convient.</summary>
        string ReadGangName(Player player, string text, out string name)
        {
            name = text.Trim(' ');
            string wanted = name;
            if (!MayWrite(player.Account)) return "Tu ne peux pas écrire de nom pour le moment";
            if (wanted.Length < Gang.MinName || wanted.Length > Gang.MaxName) return $"Le nom compte de {Gang.MinName} à {Gang.MaxName} signes";
            if (!wanted.All(IsNameSign) || wanted.Contains("  ") || !wanted.Any(char.IsLetter)) return "Le nom ne prend que des lettres, des chiffres et des espaces";
            if (filter.Clean(wanted) != wanted || filter.IsForbidden(wanted) || wanted.Split(' ', '\'', '’', '-', '&', '.', '!').Any(filter.IsForbidden)) return "Ce nom n'est pas permis";
            string key = NameKey(wanted);
            return GangsNow.Gangs.Exists(gang => NameKey(gang.Name) == key) ? "Ce nom est déjà pris" : null;
        }

        void JoinGang(GangRecord gang, Account account, GangRank rank)
        {
            gang.Members.Add(new GangMember { Id = account.Id, Name = account.Name, Rank = rank });
            gangOf[account.Id] = gang;
            CountSmall(gang);
            isGangDirty = true;
        }

        void CountSmall(GangRecord gang) => gang.SmallSince = gang.Members.Count >= Gang.MinCrew ? 0 : gang.SmallSince > 0 ? gang.SmallSince : Now;

        string InviteToGang(Player player, GangRecord gang, GangMember mine, string id)
        {
            Account me = player.Account;
            if (mine.Rank != GangRank.Chief) return ChiefOnly;
            if (gang.Members.Count >= Gang.MaxMembers) return $"Le groupe est complet : {Gang.MaxMembers} membres au plus";
            if (gang.Find(id) != null) return "Cette personne est déjà du groupe";
            Account other = Candidate(player, id, out string problem);
            if (other == null) return problem;
            // Être déjà d'un autre groupe est un secret : on ne le dit qu'à celui qui reçoit la proposition.
            if (GangsNow.Invites.Exists(old => old.GangId == gang.Id && old.ToId == id)) return $"Une proposition attend déjà {other.Name}";
            if (GangsNow.Invites.Count(old => old.ToId == id) >= MaxGangInvites) return $"{other.Name} a déjà trop de propositions";
            if (WhyCannotInsist(me, other) is { } pause) return pause.TrimEnd('.');
            if (!IsUnder(paperAsks, me.Id, PaperAsksPerWindow)) return "Beaucoup de propositions d'un coup. Attends une minute";
            GangsNow.Invites.Add(new SentGangInvite { GangId = gang.Id, FromId = me.Id, ToId = id, Until = Now + GangInviteHours * 3600000L });
            player.Notify($"Proposition envoyée à {other.Name}. Elle attend {GangInviteHours} heures.");
            if (players.TryGetValue(id, out Player online))
            {
                RememberText(online, me, "groupe", gang.Name);
                online.Notify($"{me.Name} te propose d'entrer dans {gang.Name}.");
            }
            return "";
        }

        /// <summary>Celui qui proposait est toujours le chef, et aucun des deux n'a bloqué l'autre.</summary>
        bool IsWaiting(SentGangInvite invite) => Now < invite.Until && GangOf(invite.FromId) is { } gang && gang.Id == invite.GangId && gang.Chief.Id == invite.FromId
            && store.Find(invite.ToId) is { } account && Reachable(account, invite.FromId) != null;

        void DropInvite(SentGangInvite invite)
        {
            GangsNow.Invites.Remove(invite);
            isGangDirty = true;
        }

        string AnswerGang(Player player, string gangId, bool isYes)
        {
            Account me = player.Account;
            SentGangInvite invite = GangsNow.Invites.Find(one => one.GangId == gangId && one.ToId == me.Id);
            if (invite == null || !IsWaiting(invite))
            {
                if (invite != null) DropInvite(invite);
                return GangInviteGone;
            }
            GangRecord gang = GangOf(invite.FromId);
            Account chief = store.Find(invite.FromId);
            if (!isYes)
            {
                DropInvite(invite);
                refusals[$"{chief.Id}>{me.Id}"] = Now + AfterRefusalMilliseconds;
                TellSafely(chief, $"{me.Name} refuse ta proposition.");
                return "";
            }
            if (GangOf(me.Id) != null) return "Tu as déjà un groupe : quitte-le d'abord";
            if (gang.Members.Count >= Gang.MaxMembers) return $"Le groupe est complet : {Gang.MaxMembers} membres au plus";
            TellGang(gang, $"{me.Name} rejoint {gang.Name}.");
            foreach (SentGangInvite old in GangsNow.Invites.Where(old => old.ToId == me.Id).ToList()) DropInvite(old);
            JoinGang(gang, me, GangRank.Member);
            player.Notify($"Te voilà dans {gang.Name}. Ici, tout argent est illégal.");
            return "";
        }

        // ---------------------------------------------------------------- Partir

        string KickFromGang(GangRecord gang, GangMember mine, string id)
        {
            if (mine.Rank != GangRank.Chief) return ChiefOnly;
            GangMember member = gang.Find(id);
            if (member == null) return "Cette personne n'est pas du groupe";
            if (member == mine) return "Pour t'en aller, quitte le groupe";
            LeaveGang(gang, member);
            if (store.Find(id) is { } account) TellSafely(account, $"Tu ne fais plus partie de {gang.Name}.");
            TellGang(gang, $"{member.Name} n'est plus dans {gang.Name}.");
            return "";
        }

        string QuitGang(Player player, GangRecord gang, GangMember mine)
        {
            if (gang.Members.Count == 1)
            {
                // Sinon, fermer puis refonder effacerait l'enquête, et sortirait la caisse de n'importe où.
                if (gang.Clues > 0) return "Tu es le dernier, et la police enquête : attends que les indices s'effacent";
                if (gang.Till > 0 && !IsAtHideout(player, gang)) return "Tu es le dernier : va d'abord vider la caisse à la planque";
            }
            player.Notify($"Tu as quitté {gang.Name}.");
            LeaveGang(gang, mine);
            TellGang(gang, $"{mine.Name} a quitté {gang.Name}." + (mine.Rank == GangRank.Chief && gang.Members.Count > 0 ? $" {gang.Chief.Name} devient le chef." : ""));
            return "";
        }

        /// <summary>Il n'est plus du groupe. Le plus ancien remplace un chef parti ; le dernier emporte la caisse.</summary>
        void LeaveGang(GangRecord gang, GangMember member)
        {
            if (gang.Members.Count == 1)
            {
                Dissolve(gang, member);
                return;
            }
            // Avant le départ : celui qui s'en va en plein coup laisse ses indices.
            if (heists.TryGetValue(gang.Id, out Heist heist) && heist.Find(member.Id) is { } runner) Drop(heist, runner, "");
            gang.Members.Remove(member);
            gang.LastActions.Remove(member.Id);
            gangOf.Remove(member.Id);
            if (member.Rank == GangRank.Chief) gang.Members[0].Rank = GangRank.Chief;
            CountSmall(gang);
            isGangDirty = true;
        }

        void Dissolve(GangRecord gang, GangMember last)
        {
            if (heists.TryGetValue(gang.Id, out Heist heist))
            {
                foreach (HeistRunner runner in heist.Crew.ToList()) Drop(heist, runner, "");
                heists.Remove(gang.Id);
            }
            PayFromGangs(last.Id, gang.Till, $"{gang.Name} n'existe plus. La caisse te revient : {Francs.Of(gang.Till)} en liquide.");
            gang.Till = 0;
            foreach (GangMember member in gang.Members) gangOf.Remove(member.Id);
            gang.Members.Clear();
            GangsNow.Gangs.Remove(gang);
            foreach (SentGangInvite invite in GangsNow.Invites.Where(invite => invite.GangId == gang.Id).ToList()) DropInvite(invite);
            isGangDirty = true;
        }

        void TellGang(GangRecord gang, string text, string except = null)
        {
            foreach (GangMember member in gang.Members)
                if (member.Id != except && store.Find(member.Id) is { } account) TellSafely(account, text);
        }

        // ---------------------------------------------------------------- Planque et caisse

        /// <summary>La police sur les talons, ou en voiture, on n'approche pas d'une planque.</summary>
        static string WhyNotCalm(Player player) => player.Car != null ? "Descends d'abord de voiture" : player.IsChased || player.Escort != null ? "La police s'occupe de toi" : null;

        /// <param name="chosen">La commune choisie depuis le téléphone ; vide pour celle où l'on se trouve.</param>
        string RentHideout(Player player, GangRecord gang, GangMember mine, string chosen)
        {
            Account me = player.Account;
            if (mine.Rank != GangRank.Chief) return ChiefOnly;
            string communeId = chosen.Length > 0 ? chosen : player.Instance == null ? null : player.District.Commune.Id;
            if (communeId == null || Abidjan.City.Find(communeId) == null) return chosen.Length > 0 ? "Choisis une commune" : "Va dans la grande rue d'une commune";
            if (me.World.Law.IsJailed || me.World.Hospital.IsWakingUp) return "Pas d'ici";
            if (WhyNotCalm(player) is { } problem) return problem;
            if (Now < gang.ClosedUntil) return $"Trop tôt après la perquisition : encore {HoursUntil(gang.ClosedUntil)} h";
            if (gang.HasHideout && gang.CommuneId != communeId) return $"Votre planque est à {CommuneName(gang.CommuneId)}. Une seule par groupe";
            if (gang.HasHideout && gang.RentUntil - Now > RentAheadMilliseconds) return "Le loyer est déjà payé. Reviens dans un jour pour un mois de plus";
            if (!me.World.TrySpend(Gang.HideoutRent)) return $"Le loyer est de {Francs.Of(Gang.HideoutRent)}, en liquide";
            bool isNew = !gang.HasHideout;
            PayToGang(me, new GangPayment { Kind = GangPaymentKind.Rent, GangId = gang.Id, Amount = Gang.HideoutRent, CommuneId = communeId });
            TellGang(gang, isNew ? $"{gang.Name} a une planque à {CommuneName(communeId)}, pour {GangMonthMilliseconds / RealDayMilliseconds} jours." : "Le loyer de la planque est payé pour un mois de plus.");
            return "";
        }

        long HoursUntil(long time) => (time - Now + 3599999) / 3600000;

        string MoveGangCash(Player player, GangRecord gang, GangMember mine, int amount)
        {
            Account me = player.Account;
            World world = me.World;
            if (!gang.HasHideout) return NoHideoutText;
            if (!IsAtHideout(player, gang)) return "Va devant la planque";
            if (WhyNotCalm(player) is { } problem) return problem;
            if (amount == 0 || amount == int.MinValue) return "Choisis un montant";
            string what = $"groupe {amount}";
            if (IsSamePress(me.Id, what)) return FirmPaidAgain;
            if (amount > 0)
            {
                if (amount > world.Money) return "Pas assez de liquide";
                if (amount > Gang.MaxTill - gang.Till) return $"La caisse garde {Francs.Of(Gang.MaxTill)} au plus : encore {Francs.Of(Gang.MaxTill - gang.Till)}";
                world.TrySpend(amount);
                PayToGang(me, new GangPayment { Kind = GangPaymentKind.Deposit, GangId = gang.Id, Amount = amount });
                player.Notify($"{Francs.Of(amount)} versés dans la caisse.");
            }
            else
            {
                amount = -amount;
                int taken = GangsNow.Days.GetValueOrDefault(me.Id)?.Withdrawn ?? 0;
                if (amount > gang.Till) return $"Il n'y a que {Francs.Of(gang.Till)} dans la caisse";
                if (mine.Rank != GangRank.Chief && amount > Gang.MemberLimit - taken) return $"Un membre retire {Francs.Of(Gang.MemberLimit)} au plus par jour : encore {Francs.Of(Math.Max(0, Gang.MemberLimit - taken))}";
                if (amount > world.CashRoom) return $"Pas plus de {Francs.Of(World.CashLimit)} en espèces sur toi";
                gang.Till -= amount;
                DayOf(me.Id).Withdrawn = Francs.Sum(taken, amount);
                PayFromGangs(me.Id, amount, $"{Francs.Of(amount)} retirés de la caisse. C'est de l'argent illégal.");
                TellGang(gang, $"{me.Name} retire {Francs.Of(amount)} de la caisse de {gang.Name}.", me.Id);
            }
            pressed[me.Id] = (what, Now);
            return "";
        }

        // ---------------------------------------------------------------- Ce que voit le téléphone

        static void ForgetSentGang(Player player) => player.SentGang = player.SentGangInvites = player.SentHeist = player.SentInquiries = null;

        /// <summary>N'envoie que ce qui a changé. À une nouvelle connexion, tout : le téléphone a pu garder un groupe qui n'est plus le sien.</summary>
        void ShowGang(Player player)
        {
            if (!player.IsConnected || !player.Account.World.Law.IsOpen || StaysHome(player.Account)) return;
            if (player.GangConnection != player.Connection)
            {
                ForgetSentGang(player);
                player.GangConnection = player.Connection;
            }
            GangRecord gang = GangOf(player.Account.Id);
            var packet = new PacketWriter(ServerMessage.Gang);
            Describe(gang, player.Account).Write(packet);
            player.SentGang = SendIfNew(player, player.SentGang, packet);

            List<SentGangInvite> invites = GangsNow.Invites.FindAll(invite => invite.ToId == player.Account.Id && IsWaiting(invite));
            packet = new PacketWriter(ServerMessage.GangInvites).Add((byte)invites.Count);
            foreach (SentGangInvite invite in invites) new GangInvite { GangId = invite.GangId, GangName = GangOf(invite.FromId).Name, FromName = store.Find(invite.FromId).Name }.Write(packet);
            player.SentGangInvites = SendIfNew(player, player.SentGangInvites, packet);
            ShowHeist(player, gang);
            ShowInquiries(player);
        }

        Gang Describe(GangRecord record, Account viewer)
        {
            var gang = new Gang();
            if (record == null) return gang;
            (gang.Id, gang.Name, gang.CommuneId, gang.Till, gang.Clues, gang.Reports) = (record.Id, record.Name, record.CommuneId, record.Till, record.Clues, record.Reports);
            (gang.RentUntil, gang.ClosedUntil, gang.Door) = (record.RentUntil, record.ClosedUntil > Now ? record.ClosedUntil : 0, record.Door);
            foreach (GangMember member in record.Members)
            {
                Account account = store.Find(member.Id);
                // Un blocage, ou un joueur qui ne montre son état à personne : rien de plus que son nom.
                bool isShown = account == viewer || account != null && account.ShowsStateTo != Audience.Nobody && Reachable(viewer, member.Id) != null;
                Player online = players.GetValueOrDefault(member.Id);
                gang.Members.Add(new GangMember
                {
                    Id = member.Id, Name = member.Name, Rank = member.Rank, Given = member.Given, IsOnline = isShown && online != null && online.IsConnected,
                    IsJailed = isShown && (account.World != null ? account.World.Law.IsJailed : account.Life != null && SharedTime.At(utcNow()) < account.Life.jailUntil)
                });
            }
            return gang;
        }
    }
}
