using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les entreprises que des joueurs font tourner : création à la mairie, équipe, parts, caisse et marchandises.
    /// Règles et prix dans Core/Online/Company.cs, registre et argent dans FirmState.cs, service et clients dans FirmShifts.cs.
    /// </summary>
    public sealed partial class GameServer
    {
        const int MaxFirmOffers = 5, StockStep = 100;
        const string NoFirmText = "Tu n'as pas d'entreprise", NoKindText = "Cette entreprise n'existe pas", OfferGoneText = "Cette proposition n'attend plus", NeedsWaveText = "Il te faut un compte La Vague", FirmPaidAgain = "Cette demande vient de partir";

        /// <summary>Traite une demande sur les entreprises. Faux si l'action n'en est pas une.</summary>
        bool ApplyCompany(Player player, ClientAction action)
        {
            if ((action.Kind < ActionKind.AskCompany || action.Kind > ActionKind.BuyFromCompany) && (action.Kind < ActionKind.FoundCompany || action.Kind > ActionKind.EnterHotel)) return false;
            Account me = player.Account;
            switch (action.Kind)
            {
                case ActionKind.AskCompany: SendFirmFully(player); return true;
                case ActionKind.WorkInCompany:
                    if (action.Value == 1) StartShift(player);
                    else StopShift(player, "Service terminé.");
                    ShowFirms();
                    return true;
                case ActionKind.ServeOrder: ServeOrder(player, action.Text, action.Value); return true;
                case ActionKind.GoToCompany: GoToCompany(player, action.Value == 1); return true;
                case ActionKind.EnterHotel: EnterHotel(player, action.Text); return true;
                case ActionKind.VisitPlot: VisitPlot(player, action.Text, action.Value); return true;
            }
            // Une somme d'avant une panne du disque passe d'abord ; rien de neuf tant qu'il refuse d'écrire.
            if (!ApplyFirmPayments() || me.FirmPayments.Count > 0 || isFirmDiskBroken && !SaveFirms())
            {
                player.Notify("Les papiers des entreprises sont bloqués. Réessaie dans un instant.");
                return true;
            }
            StaffNote note = FirmOf(me.Id)?.NoteOf(me.Id);
            string problem = note != null && action.Number <= note.LastAction ? "Cette demande est déjà passée" : HandleFirm(player, action);
            // Écrit avec ce que le registre vient de faire.
            if (problem.Length == 0 && note != null) note.LastAction = Math.Max(note.LastAction, action.Number);
            if (problem.Length > 0) player.Notify(problem + ".");
            ApplyFirmPayments();
            SettleFirmPayouts();
            if (isFirmDirty) SaveFirms();
            // Même après un refus : l'écran pouvait être en retard.
            firmViewers.Add(me.Id);
            ShowFirms();
            SendLife(player);
            return true;
        }

        /// <summary>Renvoie la raison du refus, ou vide.</summary>
        string HandleFirm(Player player, ClientAction action)
        {
            Account me = player.Account;
            switch (action.Kind)
            {
                case ActionKind.CreateCompany: return CreateAtCityHall(player, action.Text, action.Value == 1);
                case ActionKind.FoundCompany: return CreateByPhone(player, action.Text, action.Value == 1);
                case ActionKind.AnswerCompany: return AnswerOffer(player, action.Text, action.Value == 1);
                case ActionKind.BuyFromCompany: return BuyFromFirm(player, action.Text, action.Value == 1);
            }
            Firm firm = FirmOf(me.Id);
            if (firm == null) return NoFirmText;
            isFirmDirty = true;
            CompanyMember mine = firm.Company.Find(me.Id);
            return action.Kind switch
            {
                ActionKind.OfferJob => OfferJob(player, firm, mine, action.Text, action.Value),
                ActionKind.OfferShares => OfferShares(player, firm, mine, action.Text, action.Value),
                ActionKind.SetMember => SetMember(player, firm, mine, action.Text, action.Value),
                ActionKind.FireMember => FireMember(player, firm, mine, action.Text),
                ActionKind.LeaveCompany => LeaveCompany(player, firm, mine),
                ActionKind.PayIntoCompany => PayIntoCompany(player, firm, mine, action.Value),
                ActionKind.TakeFromCompany => TakeFromCompany(me, firm, mine, action.Value),
                ActionKind.ShareProfit => ShareProfit(me, firm, mine, action.Value),
                ActionKind.StockCompany => StockCompany(player, firm, mine, action.Value),
                ActionKind.CloseCompany => CloseCompany(firm, mine),
                ActionKind.UpgradeCompany => UpgradeCompany(player, firm, mine, action.Value),
                ActionKind.RepaintCompany => RepaintCompany(player, firm, mine, action.Value),
                ActionKind.SetHelpers => SetHelpers(player, firm, mine, action.Value),
                _ => ""
            };
        }

        // ---------------------------------------------------------------- Créer

        string CreateAtCityHall(Player player, string text, bool isSociety)
        {
            if (InsideOf(player)?.Id != "mairie" || !IsAt(player, PlaceUse.CivicDesk)) return "Va à l'accueil de la mairie";
            string[] parts = text.Split('|', 3);
            return parts.Length != 3 ? NoKindText : CreateCompany(player, parts[0], parts[1], InsideOf(player).CommuneOf(player.District.Commune.Id), -1, parts[2], isSociety);
        }

        /// <param name="communeId">Une vraie commune ; plot : une parcelle ordinaire de sa rue, ou -1 pour la première libre.</param>
        string CreateCompany(Player player, string kindId, string logoText, string communeId, int plot, string nameText, bool isSociety, int paint = -1)
        {
            Account me = player.Account;
            World world = me.World;
            CompanyKind kind = CompanyKind.Find(kindId);
            if (kind == null || !byte.TryParse(logoText, out byte logo) || logo >= Company.LogoIcons * Company.LogoColors) return NoKindText;
            if (FirmOf(me.Id) != null) return "Tu as déjà une entreprise : une seule par personne";
            if (world.Law.IsJailed || world.Law.Wanted > 0 || player.IsChased) return "Pas tant que la police te cherche";
            if (world.Law.RecordDaysLeft > 0) return $"Casier judiciaire : encore {world.Law.RecordDaysLeft} jours";
            if (FirmsNow.Failures.TryGetValue(me.Id, out int day) && day > Today) return $"Après une faillite, il faut attendre : encore {GameClock.RealTime(day - Today)}";
            string problem = ReadName(player, nameText, out string name);
            if (problem.Length > 0) return problem;
            int price = Company.CreationCost(kind, isSociety);
            if (WhyCannotPayFirm(world, price, false) is { } refusal) return refusal;

            world.Wave.TryPay(price, $"{kind.Name} : {name}");
            // La commune reçoit la déclaration comme une taxe : une seule fois, même après une panne.
            me.Taxes.Add(new TaxDue { Number = ++me.TaxNumber, CommuneId = communeId, Amount = price - kind.Stake, Text = "Déclaration d'entreprise" });
            taxed.Add(me.Id);
            PayToFirm(me, new FirmPayment { Kind = FirmPaymentKind.Creation, FirmId = Guid.NewGuid().ToString("N"), Amount = price, Value = logo, Name = name, KindId = kind.Id, CommuneId = communeId, Plot = plot, Paint = paint, IsSociety = isSociety });
            player.Notify($"{name} est à toi, à {CommuneName(communeId)}. Verse de l'argent dans la caisse pour acheter les premières marchandises.");
            return "";
        }

        /// <summary>Le nom choisi, ou la raison du refus. Chez les jeunes, il se compose : personne n'y écrit librement.</summary>
        string ReadName(Player player, string text, out string name)
        {
            name = "";
            if (Town == Town.Youth)
            {
                string[] ranks = text.Split('|');
                if (ranks.Length != 2 || !int.TryParse(ranks[0], out int first) || !int.TryParse(ranks[1], out int second)
                    || first < 0 || first >= Company.FirstWords.Length || second < 0 || second >= Company.SecondWords.Length) return "Choisis le nom dans la liste";
                name = FreeName($"{Company.FirstWords[first]} {Company.SecondWords[second]}");
                return name != null ? "" : "Ce nom est déjà pris";
            }
            if (!MayWrite(player.Account)) return "Tu ne peux pas écrire de nom pour le moment";
            text = text.Trim(' ');
            if (text.Length < Company.MinName || text.Length > Company.MaxName) return $"Le nom compte de {Company.MinName} à {Company.MaxName} signes";
            if (!text.All(IsNameSign) || text.Contains("  ") || !text.Any(char.IsLetter)) return "Le nom ne prend que des lettres, des chiffres et des espaces";
            if (filter.Clean(text) != text || filter.IsForbidden(text) || text.Split(' ', '\'', '’', '-', '&', '.', '!').Any(filter.IsForbidden)) return "Ce nom n'est pas permis";
            if (IsNameTaken(text)) return "Ce nom est déjà pris";
            name = text;
            return "";
        }

        /// <summary>Lettres latines, chiffres et quelques signes : ni retour à la ligne, ni caractère invisible, ni lettre d'un autre alphabet qui imite un nom déjà pris.</summary>
        static bool IsNameSign(char c) => c <= '\u024F' && char.IsLetterOrDigit(c) || c >= '\u1E00' && c <= '\u1EFF' || " '’-&.!".IndexOf(c) >= 0;

        /// <summary>« Chez Tantie ! » et « CHEZ-TANTIE » sont le même nom.</summary>
        static string NameKey(string name) => new string(Accents.Drop(name).Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

        bool IsNameTaken(string name)
        {
            string key = NameKey(name);
            return FirmsNow.Firms.Exists(firm => NameKey(firm.Company.Name) == key);
        }

        /// <summary>Ce nom, ou le même avec un numéro s'il est pris : la liste des jeunes est courte. Null s'il n'en reste pas.</summary>
        string FreeName(string name)
        {
            string free = name;
            for (int number = 2; IsNameTaken(free); number++) free = $"{name} {number}";
            return free.Length <= Company.MaxName ? free : null;
        }

        /// <summary>Seule La Vague entre dans une entreprise : l'argent illégal n'y est jamais. Null si la somme peut partir.</summary>
        /// <param name="isGift">Vers la caisse des autres : comme un envoi, pas depuis un compte tout neuf.</param>
        static string WhyCannotPayFirm(World world, int amount, bool isGift)
        {
            Wave wave = world.Wave;
            if (!wave.IsOpen) return NeedsWaveText;
            if (wave.IsBlocked) return "Compte La Vague bloqué";
            if (isGift && wave.IsNew) return "Compte trop récent : attends un jour de jeu";
            return wave.CanPay(amount) ? null : $"Il te manque {Francs.Of((long)amount - wave.Balance)} sur La Vague";
        }

        // ---------------------------------------------------------------- Embaucher et céder des parts

        static bool IsPayAllowed(int pay) => pay >= Company.MinPay && pay <= Company.MaxPay;
        static readonly string PayText = $"Un salaire va de {Francs.Of(Company.MinPay)} à {Francs.Of(Company.MaxPay)} par jour de jeu";
        static string WhyNoQuota(Company one, int quota) => quota >= Company.MinQuota && quota <= one.MaxQuota ? null : $"Un quota va de {Company.MinQuota} à {one.MaxQuota} clients par jour de jeu";

        /// <summary>« joueur|rôle|quota » ; sans quota, un jeu d'avant la 0.7.3 : quota vaut -1.</summary>
        static bool ReadTerms(string text, out string id, out int role, out int quota)
        {
            string[] parts = text.Split('|');
            id = parts[0];
            (role, quota) = (0, -1);
            return (parts.Length == 2 || parts.Length == 3 && int.TryParse(parts[2], out quota) && quota >= 0) && int.TryParse(parts[1], out role);
        }
        static string RoleName(CompanyRole role) => role switch { CompanyRole.Seller => "employé", CompanyRole.Manager => "gérant", CompanyRole.Partner => "associé", _ => "patron" };

        /// <summary>« joueur|nombre », ou faux.</summary>
        static bool ReadPair(string text, out string id, out int number)
        {
            string[] parts = text.Split('|');
            id = parts[0];
            number = 0;
            return parts.Length == 2 && int.TryParse(parts[1], out number);
        }

        /// <summary>Un ami, même loin, ou quelqu'un à portée de main ; sinon null, avec la raison.</summary>
        Account Candidate(Player player, string id, out string problem)
        {
            Account other = Reachable(player.Account, id);
            problem = other != null && player.Account.Friends.Contains(id) ? null : WhyNotFacing(player, id, out _)?.TrimEnd('.');
            return problem == null ? other : null;
        }

        /// <summary>Ce qui empêche ce joueur d'entrer dans l'équipe, dit à celui qui propose, ou null.</summary>
        string WhyCannotJoin(Firm firm, Account other) =>
            FirmOf(other.Id) != null ? $"{other.Name} a déjà une entreprise"
            : firm.Company.IsFull ? $"L'équipe est complète : {firm.Company.Stage.Seats} personnes à ce niveau"
            : firm.Boss.Id != other.Id && Reachable(other, firm.Boss.Id) == null ? $"{other.Name} ne peut pas rejoindre cette équipe" : null;

        string OfferJob(Player player, Firm firm, CompanyMember mine, string text, int pay)
        {
            if (mine.Role < CompanyRole.Manager) return "Seuls le patron, les associés et le gérant embauchent";
            if (!ReadTerms(text, out string id, out int number, out int quota) || number < 0 || number > (int)CompanyRole.Manager) return "On embauche un employé ou un gérant";
            var role = (CompanyRole)number;
            if (role >= mine.Role) return "Seuls le patron et les associés nomment un gérant";
            if (!IsPayAllowed(pay)) return PayText;
            if (quota < 0) quota = firm.Company.DefaultQuota;
            if (WhyNoQuota(firm.Company, quota) is { } refusal) return refusal;
            Account other = Candidate(player, id, out string problem);
            if (other == null) return problem;
            return WhyCannotJoin(firm, other) ?? Send(player, firm, other, new CompanyOffer { Kind = CompanyOfferKind.Job, Role = role, Amount = pay, Quota = quota }, $"{(role == CompanyRole.Manager ? "un poste de gérant" : "un travail")}, {Francs.Of(pay)} par jour de jeu pour {quota} clients servis");
        }

        /// <summary>Ce qui empêche ce joueur de prendre ces parts, ou null.</summary>
        string WhyNoShares(Firm firm, string id, int percent)
        {
            Company one = firm.Company;
            CompanyMember member = one.Find(id);
            if (!one.IsSociety) return "Seule une société a des associés";
            if (percent < 1 || firm.Boss.Shares - percent < MinBossShares) return firm.Boss.Shares > MinBossShares ? $"Le patron garde au moins {MinBossShares} % : il peut céder {firm.Boss.Shares - MinBossShares} %" : $"Le patron garde au moins {MinBossShares} % : plus de parts à céder";
            if (member?.Role == CompanyRole.Boss) return "C'est déjà le patron";
            if (member?.Role != CompanyRole.Partner && one.Team.Count(other => other.Role == CompanyRole.Partner) >= Company.MaxPartners) return $"{Company.MaxPartners} associés au plus";
            if (member != null) return null;
            if (FirmOf(id) != null) return "Une seule entreprise par personne";
            return one.IsFull ? $"L'équipe est complète : {one.Stage.Seats} personnes à ce niveau" : null;
        }

        string OfferShares(Player player, Firm firm, CompanyMember mine, string text, int price)
        {
            if (mine.Role != CompanyRole.Boss) return "Seul le patron cède des parts";
            if (!ReadPair(text, out string id, out int percent) || price < 0) return "Choisis des parts et un prix";
            Account other = Candidate(player, id, out string problem);
            if (other == null) return problem;
            if (WhyNoShares(firm, id, percent) is { } refusal) return refusal;
            if (!firm.HasRoom(price)) return "La caisse est pleine";
            return Send(player, firm, other, new CompanyOffer { Kind = CompanyOfferKind.Shares, Role = CompanyRole.Partner, Percent = percent, Amount = price }, $"{percent} % des parts pour {Francs.Of(price)}");
        }

        string Send(Player player, Firm firm, Account other, CompanyOffer offer, string terms)
        {
            Account me = player.Account;
            if (FirmsNow.Offers.Exists(old => old.FirmId == firm.Id && old.ToId == other.Id)) return $"Une proposition attend déjà {other.Name}";
            if (FirmsNow.Offers.Count(old => old.ToId == other.Id) >= MaxFirmOffers) return $"{other.Name} a déjà trop de propositions";
            if (WhyCannotInsist(me, other) is { } pause) return pause.TrimEnd('.');
            if (!IsUnder(paperAsks, me.Id, PaperAsksPerWindow)) return "Beaucoup de papiers d'un coup. Attends une minute";
            offer.Id = Guid.NewGuid().ToString("N");
            offer.CompanyName = firm.Company.Name;
            offer.KindId = firm.Company.KindId;
            offer.FromName = me.Name;
            FirmsNow.Offers.Add(new SentOffer { Offer = offer, FirmId = firm.Id, FromId = me.Id, ToId = other.Id, At = utcNow() });
            firmViewers.Add(other.Id);
            player.Notify($"Proposition envoyée à {other.Name}. Elle attend {Company.OfferMinutes} minutes.");
            if (players.TryGetValue(other.Id, out Player online))
            {
                RememberText(online, me, "entreprise", firm.Company.Name);
                online.Notify($"{me.Name} te propose {terms}, chez {firm.Company.Name}.");
            }
            return "";
        }

        bool IsStale(SentOffer offer) => utcNow() >= offer.At.AddMinutes(Company.OfferMinutes);

        void DropOffer(SentOffer offer)
        {
            FirmsNow.Offers.Remove(offer);
            firmViewers.Add(offer.ToId);
            isFirmDirty = true;
        }

        /// <summary>Plus amis, ou bloqué : ce qui attendait entre eux tombe. Un contrat déjà signé continue.</summary>
        void ForgetFirmOffers(Account me, Account other)
        {
            foreach (SentOffer offer in FirmsNow.Offers.Where(offer => offer.FromId == me.Id && offer.ToId == other.Id || offer.FromId == other.Id && offer.ToId == me.Id).ToList()) DropOffer(offer);
        }

        string AnswerOffer(Player player, string id, bool isYes)
        {
            Account me = player.Account;
            SentOffer sent = FirmsNow.Offers.Find(one => one.Offer.Id == id && one.ToId == me.Id);
            Firm firm = sent == null ? null : FindFirm(sent.FirmId);
            CompanyMember from = firm?.Company.Find(sent.FromId);
            Account asker = from == null ? null : Reachable(me, sent.FromId);
            CompanyOffer offer = sent?.Offer;
            // Celui qui proposait a pu partir, ou perdre le droit de le faire.
            if (asker == null || IsStale(sent) || from.Role <= offer.Role)
            {
                if (sent != null) DropOffer(sent);
                return OfferGoneText;
            }
            if (!isYes)
            {
                DropOffer(sent);
                refusals[$"{asker.Id}>{me.Id}"] = Now + AfterRefusalMilliseconds;
                TellSafely(asker, $"{me.Name} refuse ta proposition.");
                return "";
            }
            World world = me.World;
            if (!world.Wave.IsOpen) return NeedsWaveText;
            string name = firm.Company.Name;
            if (offer.Kind == CompanyOfferKind.Job)
            {
                if (FirmOf(me.Id) != null) return "Tu as déjà une entreprise : une seule par personne";
                if (WhyCannotJoin(firm, me) != null) return "L'équipe est complète";
                DropOffer(sent);
                int quota = offer.Quota > 0 ? Math.Min(offer.Quota, firm.Company.MaxQuota) : firm.Company.DefaultQuota;
                Join(firm, me, offer.Role, offer.Amount, 0, quota);
                SyncStreets(firm);
                player.Notify($"Te voilà {RoleName(offer.Role)} chez {name}. Va devant la porte, prends ton service et sers {quota} clients dans la journée de jeu : ta paie tombe aussitôt.");
                TellOwners(firm, me, $"{me.Name} rejoint {name} comme {RoleName(offer.Role)}.", $"Une personne de plus dans l'équipe de {name}.");
                return "";
            }
            if (WhyNoShares(firm, me.Id, offer.Percent) is { } problem) return problem;
            if (WhyCannotPayFirm(world, offer.Amount, true) is { } refusal) return refusal;
            if (!firm.HasRoom(offer.Amount)) return "La caisse est pleine";
            world.Wave.TryPay(offer.Amount, $"{offer.Percent} % de {name}");
            PayToFirm(me, new FirmPayment { Kind = FirmPaymentKind.Shares, FirmId = firm.Id, Amount = offer.Amount, Value = offer.Percent });
            DropOffer(sent);
            player.Notify($"Te voilà associé de {name}, avec {offer.Percent} % de plus.");
            TellSafely(asker, $"{me.Name} prend {offer.Percent} % de {name}. {Francs.Of(offer.Amount)} entrent dans la caisse.");
            return "";
        }

        // ---------------------------------------------------------------- L'équipe

        string SetMember(Player player, Firm firm, CompanyMember mine, string text, int pay)
        {
            if (!ReadTerms(text, out string id, out int number, out int quota) || number < 0 || number > (int)CompanyRole.Manager) return "Choisis employé ou gérant";
            var role = (CompanyRole)number;
            CompanyMember member = firm.Company.Find(id);
            if (member == null) return "Cette personne n'est pas dans l'équipe";
            if (mine.Role < CompanyRole.Manager || member.Role >= mine.Role || role >= mine.Role) return "Ce n'est pas à toi d'en décider";
            if (!IsPayAllowed(pay)) return PayText;
            if (pay < member.Pay) return "Un salaire ne baisse pas";
            int before = firm.Company.QuotaOf(member);
            if (quota < 0) quota = before;
            if (WhyNoQuota(firm.Company, quota) is { } refusal) return refusal;
            if (quota > before) return "Un quota ne monte pas : il faut une nouvelle embauche";
            if (role == member.Role && pay == member.Pay && quota == before) return "Rien n'a changé";
            member.Role = role;
            member.Pay = pay;
            if (member.Quota > 0) member.Quota = quota;
            // Ce qu'il proposait à d'autres dépendait de son poste.
            if (role == CompanyRole.Seller)
                foreach (SentOffer offer in FirmsNow.Offers.Where(offer => offer.FirmId == firm.Id && offer.FromId == id).ToList()) DropOffer(offer);
            ShowFirm(firm);
            player.Notify($"C'est noté : {member.Name}, {RoleName(role)}, {Francs.Of(pay)} par jour de jeu pour {quota} clients servis.");
            TellMember(player.Account, id, $"{firm.Company.Name} : te voilà {RoleName(role)}, {Francs.Of(pay)} par jour de jeu pour {quota} clients servis.");
            return "";
        }

        string FireMember(Player player, Firm firm, CompanyMember mine, string id)
        {
            CompanyMember member = firm.Company.Find(id);
            if (member == null) return "Cette personne n'est pas dans l'équipe";
            if (member == mine) return "Pour partir, quitte l'entreprise";
            if (member.Role >= CompanyRole.Partner) return "Un associé a des parts : lui seul décide de partir";
            if (mine.Role <= member.Role) return "Ce n'est pas à toi d'en décider";
            string name = firm.Company.Name;
            Depart(firm, member);
            player.Notify(firm.Debts.TryGetValue(id, out int debt) ? $"{member.Name} n'est plus de l'équipe. {Francs.Of(debt)} de salaire lui restent dus." : $"{member.Name} n'est plus de l'équipe.");
            TellMember(player.Account, id, $"Ton contrat chez {name} est terminé." + (debt > 0 ? $" {Francs.Of(debt)} te restent dus : ils tomberont dès que la caisse le permet." : ""));
            return "";
        }

        string LeaveCompany(Player player, Firm firm, CompanyMember mine)
        {
            if (mine.Role == CompanyRole.Boss) return "Tu es le patron : ferme l'entreprise pour partir";
            string name = firm.Company.Name;
            if (mine.Role == CompanyRole.Partner)
            {
                int worth = WorthOf(firm, mine.Shares);
                if (worth > firm.Company.Till - firm.Owed) return $"Tes parts valent {Francs.Of(worth)} et la caisse ne suffit pas encore. Attends qu'elle se remplisse";
                TakeOut(firm, mine, worth);
            }
            Depart(firm, mine);
            int debt = firm.Debts.GetValueOrDefault(mine.Id);
            player.Notify($"Tu ne travailles plus chez {name}." + (debt > 0 ? $" {Francs.Of(debt)} te restent dus : ils tomberont dès que la caisse le permet." : ""));
            TellOwners(firm, player.Account, $"{mine.Name} quitte {name}.", $"Quelqu'un de l'équipe quitte {name}.");
            return "";
        }

        /// <summary>Une nouvelle pour un membre. Rien ne passe entre deux joueurs dont l'un a bloqué l'autre, sauf ce qui concerne son propre contrat, sans dire qui.</summary>
        void TellMember(Account from, string id, string text)
        {
            if (id != from.Id && store.Find(id) is { } other) TellSafely(other, text);
        }

        /// <summary>Prévient le patron et les associés.</summary>
        /// <param name="by">Celui qui a agi, ou null : il n'est pas prévenu de ce qu'il fait lui-même.</param>
        /// <param name="unnamed">Pour ceux qu'un blocage sépare de lui.</param>
        void TellOwners(Firm firm, Account by, string text, string unnamed = "")
        {
            foreach (CompanyMember member in firm.Company.Team.Where(member => member.Role >= CompanyRole.Partner && member.Id != by?.Id).ToList())
                if (store.Find(member.Id) is { } owner) TellSafely(owner, by == null || Reachable(by, owner.Id) != null ? text : unnamed);
        }

        // ---------------------------------------------------------------- La caisse

        string PayIntoCompany(Player player, Firm firm, CompanyMember mine, int amount)
        {
            Account me = player.Account;
            if (mine.Role < CompanyRole.Manager) return "La caisse ne regarde pas les employés";
            if (amount <= 0) return "Choisis un montant";
            string what = $"verse {amount}";
            if (IsSamePress(me.Id, what)) return FirmPaidAgain;
            int fee = Company.DepositFee(mine.Role, amount);
            if ((long)amount + fee > int.MaxValue) return "La caisse est pleine";
            if (WhyCannotPayFirm(me.World, amount + fee, true) is { } problem) return problem;
            if (!firm.HasRoom(amount)) return "La caisse est pleine";
            pressed[me.Id] = (what, Now);
            me.World.Wave.TryPay(amount + fee, $"Versé : {firm.Company.Name}");
            PayToFirm(me, new FirmPayment { Kind = FirmPaymentKind.Deposit, FirmId = firm.Id, Amount = amount, Value = fee });
            player.Notify($"{Francs.Of(amount)} dans la caisse de {firm.Company.Name}.{(fee > 0 ? $" Frais : {Francs.Of(fee)}." : "")}");
            // Verser à répétition dans la caisse d'un autre, c'est lui envoyer de l'argent.
            if (mine.Role != CompanyRole.Boss && firm.Company.Team.Find(member => member.Role == CompanyRole.Boss) is { } boss && store.Find(boss.Id) is { } owner)
            {
                cashPaid[$"{me.Id}>{owner.Id}"] = (Today, CashPaidToday(me.Id, owner.Id) + 1);
                WarnRepeats(me, owner);
            }
            return "";
        }

        /// <summary>Ce qui empêche de sortir cette somme de la caisse, ou null.</summary>
        static string WhyCannotTake(Firm firm, int amount) => amount <= 0 ? "Choisis un montant" : firm.Owed > 0 ? $"{Francs.Of(firm.Owed)} de salaires sont dus : la caisse les paie d'abord"
            : amount > firm.Company.Till ? $"La caisse n'a que {Francs.Of(firm.Company.Till)}" : null;

        string TakeFromCompany(Account me, Firm firm, CompanyMember mine, int amount)
        {
            if (mine.Role < CompanyRole.Manager) return "La caisse ne regarde pas les employés";
            string what = $"retire {amount}";
            if (IsSamePress(me.Id, what)) return FirmPaidAgain;
            if (WhyCannotTake(firm, amount) is { } problem) return problem;
            StaffNote note = firm.NoteOf(me.Id);
            int today = Today, limit = mine.Role == CompanyRole.Boss ? int.MaxValue : mine.Role == CompanyRole.Partner ? Company.PartnerLimit : Company.ManagerLimit;
            if (note.WithdrawnDay != today)
            {
                note.WithdrawnDay = today;
                note.Withdrawn = 0;
            }
            if ((long)note.Withdrawn + amount > limit) return $"Tu retires au plus {Francs.Of(limit)} par jour de jeu, encore {Francs.Of(Math.Max(0, limit - note.Withdrawn))} aujourd'hui";
            pressed[me.Id] = (what, Now);
            note.Withdrawn = Francs.Sum(note.Withdrawn, amount);
            firm.Company.Till -= amount;
            firm.Log(today, EntryKind.Withdrawal, me.Name, -amount);
            PayFromFirms(me.Id, amount, $"Retrait : {firm.Company.Name}", $"{Francs.Of(amount)} arrivent sur La Vague.");
            ShowFirm(firm);
            TellOwners(firm, me, $"{me.Name} retire {Francs.Of(amount)} de la caisse de {firm.Company.Name}.", $"Quelqu'un de l'équipe retire {Francs.Of(amount)} de la caisse de {firm.Company.Name}.");
            return "";
        }

        string ShareProfit(Account me, Firm firm, CompanyMember mine, int amount)
        {
            if (mine.Role != CompanyRole.Boss) return "Seul le patron partage le bénéfice";
            string what = $"partage {amount}";
            if (IsSamePress(me.Id, what)) return FirmPaidAgain;
            if (WhyCannotTake(firm, amount) is { } problem) return problem;
            pressed[me.Id] = (what, Now);
            Company one = firm.Company;
            one.Till -= amount;
            firm.Log(Today, EntryKind.Profit, me.Name, -amount);
            int left = amount;
            foreach (CompanyMember member in one.Team.Where(member => member.Role == CompanyRole.Partner))
            {
                int part = (int)((long)amount * member.Shares / 100);
                left -= part;
                PayFromFirms(member.Id, part, $"Bénéfice : {one.Name}", $"{one.Name} partage son bénéfice : {Francs.Of(part)} pour tes {member.Shares} %.");
            }
            // L'arrondi va au patron.
            PayFromFirms(me.Id, left, $"Bénéfice : {one.Name}", $"Bénéfice partagé. Ta part : {Francs.Of(left)}.");
            ShowFirm(firm);
            return "";
        }

        string StockCompany(Player player, Firm firm, CompanyMember mine, int stock)
        {
            Company one = firm.Company;
            if (mine.Role < CompanyRole.Manager) return "Seuls le patron, les associés et le gérant achètent les marchandises";
            if (stock <= 0 || stock % StockStep != 0) return $"Les marchandises s'achètent par {Francs.Of(StockStep)}";
            string what = $"stock {stock}";
            if (IsSamePress(mine.Id, what)) return FirmPaidAgain;
            if ((long)one.Stock + stock > one.MaxStock) return $"La réserve est trop petite : encore {Francs.Of(one.MaxStock - one.Stock)} de marchandises au plus";
            int cost = Company.StockCost(stock);
            if (cost > one.Till) return $"Il faut {Francs.Of(cost)} et la caisse n'a que {Francs.Of(one.Till)}";
            pressed[mine.Id] = (what, Now);
            one.Till -= cost;
            one.Stock += stock;
            firm.Log(Today, EntryKind.Stock, mine.Name, -cost);
            ShowFirm(firm);
            player.Notify($"Livré : {one.Kind.StockName}. De quoi vendre pour {Francs.Of(one.Stock)}.");
            return "";
        }

        string CloseCompany(Firm firm, CompanyMember mine)
        {
            if (mine.Role != CompanyRole.Boss) return "Seul le patron ferme l'entreprise";
            Dissolve(firm, false);
            return "";
        }

        // ---------------------------------------------------------------- Ce que le téléphone reçoit

        /// <summary>L'entreprise telle que ce membre a le droit de la voir.</summary>
        static Company ViewFor(Firm firm, CompanyMember viewer)
        {
            Company one = firm.Company;
            bool seesAll = viewer.Role >= CompanyRole.Manager;
            var view = new Company
            {
                Id = one.Id, Name = one.Name, KindId = one.KindId, CommuneId = one.CommuneId, Logo = one.Logo, IsSociety = one.IsSociety, Stock = one.Stock, Level = one.Level, ServedHere = one.ServedHere, SoldHere = one.SoldHere, HelperCount = one.HelperCount, Plot = one.Plot, Paint = one.Paint,
                Till = seesAll ? one.Till : 0, SoldToday = seesAll ? one.SoldToday : 0, MissedPays = seesAll ? one.MissedPays : 0, OldDues = seesAll ? (int)Math.Min(int.MaxValue, firm.Debts.Values.Sum(debt => (long)debt)) : 0
            };
            if (seesAll) view.Journal = one.Journal;
            foreach (CompanyMember member in one.Team)
            {
                bool seesPay = seesAll || member == viewer;
                view.Team.Add(new CompanyMember
                {
                    Id = member.Id, Name = member.Name, Role = member.Role, Shares = member.Shares, Pay = seesPay ? member.Pay : 0, Worked = seesPay ? member.Worked : 0, Served = seesPay ? member.Served : 0, Missed = seesPay ? member.Missed : 0, Owed = seesPay ? member.Owed : 0,
                    Quota = seesPay && member.Pay > 0 ? one.QuotaOf(member) : 0, IsPaid = seesPay && member.IsPaid,
                    IsOnShift = firm.OnShift.Exists(player => player.Account.Id == member.Id)
                });
            }
            return view;
        }

        void SendFirm(Player player)
        {
            if (player == null || !player.IsConnected) return;
            Firm firm = FirmOf(player.Account.Id);
            var packet = new PacketWriter(ServerMessage.Company);
            (firm == null ? new Company() : ViewFor(firm, firm.Company.Find(player.Account.Id))).Write(packet);
            player.SentFirm = SendIfNew(player, player.SentFirm, packet);
            List<SentOffer> offers = FirmsNow.Offers.Where(offer => offer.ToId == player.Account.Id && Reachable(player.Account, offer.FromId) != null).ToList();
            packet = new PacketWriter(ServerMessage.CompanyOffers).Add((byte)offers.Count);
            foreach (SentOffer offer in offers) offer.Offer.Write(packet);
            foreach (SentOffer offer in offers) packet.Add((byte)offer.Offer.Quota);
            player.SentFirmOffers = SendIfNew(player, player.SentFirmOffers, packet);
        }

        /// <summary>Tout renvoyer, à la connexion ou à l'ouverture de l'écran.</summary>
        void SendFirmFully(Player player)
        {
            player.SentFirm = player.SentFirmOffers = null;
            SendFirm(player);
            SendShiftOrder(player);
        }

        /// <summary>Met à jour les téléphones que quelque chose a changés.</summary>
        void ShowFirms()
        {
            foreach (string id in firmViewers) SendFirm(players.GetValueOrDefault(id));
            firmViewers.Clear();
        }
    }
}
