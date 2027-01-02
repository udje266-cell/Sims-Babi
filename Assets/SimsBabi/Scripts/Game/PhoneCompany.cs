using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// « Mon entreprise », rangée avec les commerces : la caisse, les marchandises, l'équipe et le journal d'une entreprise jouée, puis les propositions reçues.
    /// Chacun ne voit que ce que son rôle permet ; le serveur vérifie tout. Un geste d'argent passe toujours par une page qui montre la somme.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        /// <summary>Ce que l'on tape sur le clavier de chiffres.</summary>
        enum Sum { PutIn, TakeOut, Share, Price }

        static readonly ActionKind[] CompanyActions =
        {
            ActionKind.CreateCompany, ActionKind.OfferJob, ActionKind.OfferShares, ActionKind.AnswerCompany, ActionKind.SetMember, ActionKind.FireMember, ActionKind.LeaveCompany,
            ActionKind.PayIntoCompany, ActionKind.TakeFromCompany, ActionKind.ShareProfit, ActionKind.StockCompany, ActionKind.CloseCompany,
            ActionKind.FoundCompany, ActionKind.UpgradeCompany, ActionKind.RepaintCompany, ActionKind.SetHelpers, ActionKind.GoToCompany, ActionKind.VisitPlot
        };
        static readonly string[] EntryNames = { "Mise de départ", "Ventes", "Marchandises", "Salaires", "Versement", "Retrait", "Partage", "Parts", "Frais", "Fermeture", "Travaux", "Ventes des PNJ", "Formation" };

        /// <summary>Le patron garde toujours la majorité.</summary>
        const int BossShares = 51, SmallPayStep = 1000, BigPayStep = 5000, ShareStep = 5;

        /// <summary>Celui que l'on embauche, que l'on règle ou à qui l'on propose des parts.</summary>
        string memberId = "", memberName = "", offerId = "";
        CompanyRole memberRole;
        int memberPay, memberQuota, memberShares, companySum;
        Sum sum;
        Text sumNote;

        Company Firm => client.MyCompany;
        bool HasCompany => Firm.Id.Length > 0 && Firm.Kind != null;
        CompanyMember Myself => Firm.Find(client.PlayerId);
        CompanyRole MyRole => Myself?.Role ?? CompanyRole.Seller;

        /// <summary>Une demande est partie : ses boutons attendent la réponse.</summary>
        bool IsCompanyBusy
        {
            get
            {
                foreach (ActionKind one in CompanyActions)
                    if (client.IsWaitingFor(one)) return true;
                return false;
            }
        }

        /// <summary>Ceux qui passent à côté ne comptent que sur les pages où l'on choisit quelqu'un.</summary>
        string CompanyState
        {
            get
            {
                Action current = path.Count > 0 ? path[path.Count - 1] : null;
                string near = "";
                if (current == ShowHire || current == ShowBuyers)
                    foreach (RemotePlayer player in PeopleNear(client)) near += player.Id + " ";
                return $"{client.CompanyVersion} {IsCompanyBusy} {near}";
            }
        }

        /// <summary>Depuis la rue, devant son entreprise.</summary>
        public void OpenCompany()
        {
            if (!Phone.HasSim || !Phone.IsSmart || !HasCompany) return;
            Open(ShowHome);
            Go(ShowBusinesses);
            Go(ShowCompany);
        }

        /// <summary>Un geste, puis l'état qui en résulte.</summary>
        void DoCompany(ActionKind action, string text = "", int value = 0)
        {
            if (IsCompanyBusy) return;
            client.Do(action, text, value);
            client.Do(ActionKind.AskCompany);
        }

        /// <summary>Les joueurs à portée de main, sans soi ni les personnages du jeu.</summary>
        internal static List<RemotePlayer> PeopleNear(OnlineClient client)
        {
            var near = new List<RemotePlayer>();
            if (client.Me == null || !client.IsInStreet) return near;
            client.Me.Walk.At(client.Now, out MapPoint here, out _);
            foreach (RemotePlayer player in client.Players.Values)
            {
                if (player.IsNpc || player.Id == client.PlayerId) continue;
                player.Walk.At(client.Now, out MapPoint there, out _);
                if (StreetMap.Distance(here, there) <= Protocol.HandMeters) near.Add(player);
            }
            return near;
        }

        static string RoleName(CompanyRole role)
        {
            switch (role)
            {
                case CompanyRole.Boss: return "Patron";
                case CompanyRole.Partner: return "Associé";
                case CompanyRole.Manager: return "Gérant";
                default: return "Vendeur";
            }
        }

        /// <summary>On ne règle que quelqu'un placé en dessous de soi. Un associé a des parts : il part de lui-même.</summary>
        bool MayManage(CompanyMember member) => MyRole >= CompanyRole.Manager && member.Role < MyRole && member.Role < CompanyRole.Partner;

        int Dues
        {
            get
            {
                int total = Firm.OldDues;
                foreach (CompanyMember one in Firm.Team) total += one.Owed;
                return total;
            }
        }

        // ---------------------------------------------------------------- L'entreprise

        void ShowCompany()
        {
            if (!HasCompany)
            {
                Back();
                return;
            }
            bool isHead = MyRole >= CompanyRole.Manager;
            CompanyMember me = Myself;
            Head(Firm.Name);
            StartSheet("entreprise");
            CompanyLogo.Draw(sheet, new Rect(Pad, at, 84f, 84f), Firm.Logo);
            PaperCard.Shrink(Ui.Label(sheet, new Rect(Pad + 100f, at + 2f, Column - 106f, 42f), Firm.Stage.Name, Ui.Body));
            Ui.Label(sheet, new Rect(Pad + 100f, at + 42f, Column - 106f, 38f), $"{CommuneName(Firm.CommuneId)}, {RoleName(MyRole).ToLowerInvariant()}", Ui.Small, Ui.Muted);
            at += 92f;
            AddNextStep();
            AddGoThere();
            SheetLink($"Niveau {Firm.Level} sur {Firm.Kind.Stages.Length}", Firm.Next == null ? "Tout en haut" : Firm.GoalsLeft == 0 ? "Objectifs remplis : place aux travaux" : $"Objectifs remplis : {Firm.Stage.Goals.Length - Firm.GoalsLeft} sur {Firm.Stage.Goals.Length}", () => Go(ShowGrowth));
            if (IsCompanyBusy) SheetNote("On enregistre…", Ui.GoldEdge);
            if (isHead && Firm.MissedPays > 0) SheetNote($"Paies manquées : {Firm.MissedPays} sur {Company.MissedBeforeFailure}. Après, c'est la faillite.", AmberText);
            if (isHead)
            {
                SheetLine("Vendu aujourd'hui", Ui.Money(Firm.SoldToday));
                if (Dues > 0) SheetLine("Salaires dus", Ui.Money(Dues), AmberText);
                SheetLink("Caisse", Ui.Money(Firm.Till), () => Go(ShowTill));
                SheetLink("Marchandises", Firm.Stock == 0 ? "Plus rien à vendre" : $"{Ui.Money(Firm.Stock)} à vendre", () => Go(ShowStock));
            }
            SheetLink("Équipe", $"{Firm.Crew} sur {Firm.Stage.Seats}, joueurs ou PNJ", () => Go(ShowTeam));
            SheetLink("PNJ", Firm.HelperCount == 0 ? "Ils vendent sans toi" : $"{Firm.HelperCount}, ils vendent sans toi", () => Go(ShowHelpers));
            if (isHead) SheetLink("Journal", "Ce qui entre et ce qui sort", () => Go(ShowJournal));
            if (me != null && me.Pay > 0)
            {
                SheetTitle("Ma paie");
                AddPayLines(me);
            }
            if (me != null && me.Shares > 0) SheetLine("Mes parts", $"{me.Shares} %");
            at += 6f;
            if (MyRole == CompanyRole.Boss) SheetButton("Fermer l'entreprise", Ui.Card, () => Go(ShowClosing));
            else SheetButton("Partir", Ui.Card, () => Go(ShowLeaving));
            EndSheet();
        }

        void AddPayLines(CompanyMember one)
        {
            int quota = Firm.QuotaOf(one);
            SheetLine("Par jour de jeu", Ui.Money(one.Pay));
            SheetLine("Quota du jour", $"{one.Served} sur {quota} clients", one.IsPaid ? Ui.Gain : (Color?)null);
            Ui.Bar(sheet, new Rect(Pad + 6f, at, Column - 12f, 10f), Mathf.Clamp01(one.Served / (float)quota), Ui.Accent);
            at += 24f;
            if (one.IsPaid) SheetNote("Journée gagnée. Le quota repart à zéro au prochain jour de jeu.", Ui.Gain);
            if (one.Missed > 0) SheetLine("Clients perdus", one.Missed.ToString(), one.IsPayCut ? AmberText : (Color?)null);
            if (one.IsPayCut) SheetNote($"Plus de clients perdus que servis : {Company.CutPayPercent} % de la paie.");
            if (one.Owed > 0) SheetLine("Encore dû", Ui.Money(one.Owed), AmberText);
        }

        void ShowLeaving()
        {
            bool isPartner = MyRole == CompanyRole.Partner;
            Confirm("Partir ?", Firm.Name, null, isPartner ? $"On te rend la valeur de tes parts : {Myself?.Shares} % de la caisse et du matériel, repris à {Company.ResalePercent} %. Si la caisse ne suffit pas, il faudra attendre."
                : "Tu n'y travailleras plus. Pour revenir, il faudra une nouvelle embauche.", "Partir", () => DoCompany(ActionKind.LeaveCompany), ShowBusinesses, true);
        }

        void ShowClosing() => Confirm("Fermer pour toujours ?", Firm.Name, null,
            $"Le matériel est repris à {Company.ResalePercent} %. On paie les salaires, puis on partage le reste selon les parts.", "Fermer l'entreprise", () => DoCompany(ActionKind.CloseCompany), ShowBusinesses, true);

        // ---------------------------------------------------------------- La caisse

        void ShowTill()
        {
            if (!HasCompany || MyRole < CompanyRole.Manager)
            {
                Back();
                return;
            }
            Head("Caisse");
            StartSheet("caisse");
            Ui.Label(sheet, new Rect(Pad, at, Column, 70f), Ui.Money(Firm.Till), Ui.Title, null, TextAnchor.MiddleCenter);
            at += 80f;
            SheetButton("Verser", Ui.Card, () => StartSum(Sum.PutIn));
            string problem = Dues > 0 ? $"Les salaires dus passent d'abord : {Ui.Money(Dues)}." : Firm.Till <= 0 ? "La caisse est vide." : "";
            if (problem.Length > 0) SheetNote(problem);
            else
            {
                SheetButton("Retirer", Ui.Card, () => StartSum(Sum.TakeOut));
                if (TakeLimit > 0) SheetNote($"Jusqu'à {Ui.Money(TakeLimit)} par jour de jeu. Le patron et les associés sont prévenus.");
                if (MyRole == CompanyRole.Boss && Firm.Team.Exists(one => one.Shares > 0 && one.Id != client.PlayerId)) SheetButton("Partager un bénéfice", Ui.Card, () => StartSum(Sum.Share));
            }
            int wages = 0;
            foreach (CompanyMember one in Firm.Team) wages += one.Pay;
            SheetTitle("Paie de l'équipe");
            SheetLine("Par jour de jeu, au plus", Ui.Money(wages));
            SheetNote($"Payé à qui a rempli son quota de clients. {Company.CutPayPercent} % s'il en perd plus qu'il n'en sert. Sans travail, rien n'est dû.");
            EndSheet();
        }

        /// <summary>Retrait permis par journée de jeu, ou 0 pour le patron, qui n'a pas de limite.</summary>
        int TakeLimit => MyRole == CompanyRole.Boss ? 0 : MyRole == CompanyRole.Partner ? Company.PartnerLimit : Company.ManagerLimit;

        void StartSum(Sum wanted)
        {
            sum = wanted;
            companySum = 0;
            Go(ShowSum);
        }

        void ShowSum()
        {
            if (!HasCompany)
            {
                Back();
                return;
            }
            string[] titles = { "Verser combien ?", "Retirer combien ?", "Partager combien ?", "À quel prix ?" };
            Head(titles[(int)sum]);
            Text shown = Ui.Label(page, new Rect(Pad, TitleHeight + 4f, Column, 76f), Ui.Money(companySum), 52, null, TextAnchor.MiddleCenter);
            string note = sum == Sum.PutIn ? $"La Vague : {Ui.Money(Wave.Total)}" : sum == Sum.Price ? $"{memberShares} % pour {Protocol.FirstName(memberName)}" : $"En caisse : {Ui.Money(Firm.Till)}";
            sumNote = Ui.Label(page, new Rect(Pad, TitleHeight + 78f, Column, 64f), note, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            Keypad(TitleHeight + 148f, shown, () => companySum, value => companySum = value);
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Continuer", IsCompanyBusy ? Ui.Disabled : Ui.Accent, IsCompanyBusy ? (Action)null : () =>
            {
                string problem = SumProblem();
                if (problem.Length == 0) Go(ShowSumConfirm);
                else
                {
                    sumNote.text = problem;
                    sumNote.color = Daylight.Writing(page, Ui.Warning);
                }
            }, Ui.Body);
        }

        /// <summary>De quoi éviter un aller-retour ; le serveur refait le compte.</summary>
        string SumProblem()
        {
            if (companySum <= 0) return "Tape une somme.";
            if (sum == Sum.PutIn) return Wave.CanPay(companySum + Company.DepositFee(MyRole, companySum)) ? "" : "Pas assez sur La Vague.";
            if (sum == Sum.Price) return "";
            if (companySum > Firm.Till) return $"La caisse n'a que {Ui.Money(Firm.Till)}.";
            return sum == Sum.TakeOut && TakeLimit > 0 && companySum > TakeLimit ? $"{Ui.Money(TakeLimit)} au plus par jour de jeu." : "";
        }

        void ShowSumConfirm()
        {
            int amount = companySum;
            string first = Protocol.FirstName(memberName);
            switch (sum)
            {
                case Sum.PutIn:
                    Confirm("Verser dans la caisse ?", Firm.Name, amount, (MyRole == CompanyRole.Boss ? "" : $"Frais : {Ui.Money(Company.DepositFee(MyRole, amount))}. ") + "Pris sur La Vague. Cet argent devient celui de l'entreprise.", "Verser", () => DoCompany(ActionKind.PayIntoCompany, "", amount), ShowTill);
                    break;
                case Sum.TakeOut:
                    Confirm("Retirer de la caisse ?", Firm.Name, amount, "Le retrait s'écrit dans le journal, à ton nom.", "Retirer", () => DoCompany(ActionKind.TakeFromCompany, "", amount), ShowTill);
                    break;
                case Sum.Share:
                    var parts = new List<string>();
                    foreach (CompanyMember one in Firm.Team)
                        if (one.Shares > 0) parts.Add($"{Protocol.FirstName(one.Name)} {one.Shares} %");
                    Confirm("Partager ce bénéfice ?", Firm.Name, amount, string.Join(", ", parts) + ".", "Partager", () => DoCompany(ActionKind.ShareProfit, "", amount), ShowTill);
                    break;
                default:
                    string buyer = memberId;
                    int percent = memberShares;
                    Confirm($"Proposer {percent} % à {first} ?", $"Tu garderas {(Myself?.Shares ?? 0) - percent} %", amount, $"{first} paie cette somme dans la caisse, pas à toi. Sa réponse est attendue {Company.OfferMinutes} minutes.", "Proposer",
                        () => DoCompany(ActionKind.OfferShares, $"{buyer}|{percent}", amount), ShowTeam);
                    break;
            }
        }

        // ---------------------------------------------------------------- Les marchandises

        void ShowStock()
        {
            if (!HasCompany || MyRole < CompanyRole.Manager)
            {
                Back();
                return;
            }
            CompanyKind kind = Firm.Kind;
            Head("Marchandises");
            StartSheet("marchandises");
            SheetNote(char.ToUpperInvariant(kind.StockName[0]) + kind.StockName.Substring(1) + ".");
            Ui.Bar(sheet, new Rect(Pad + 6f, at, Column - 12f, 18f), Firm.Stock / (float)Mathf.Max(1, Firm.MaxStock), Firm.Stock >= Firm.Stage.DayLimit ? Ui.Accent : Amber);
            at += 28f;
            SheetLine("De quoi vendre", Ui.Money(Firm.Stock));
            SheetLine("Au plus", Ui.Money(Firm.MaxStock));
            SheetLine("En caisse", Ui.Money(Firm.Till));
            int room = Firm.MaxStock - Firm.Stock;
            if (room <= 0) SheetNote("La réserve est pleine.");
            else
            {
                SheetTitle("Acheter avec la caisse");
                foreach (int days in new[] { 1, 3, 8 })
                    if (Firm.Stage.DayLimit * days < room) AddStockButton(days == 1 ? "1 jour de vente" : $"{days} jours de vente", Firm.Stage.DayLimit * days);
                AddStockButton("Remplir", room);
            }
            EndSheet();
        }

        void AddStockButton(string label, int value)
        {
            int cost = Company.StockCost(value);
            bool canPay = cost <= Firm.Till;
            SheetButton($"{label}, {Ui.Money(cost)}", Ui.Card, !canPay ? (Action)null : () => Go(() => Confirm("Acheter ces marchandises ?", $"De quoi vendre {Ui.Money(value)}", cost, "Pris dans la caisse de l'entreprise.", "Acheter",
                () => DoCompany(ActionKind.StockCompany, "", value), ShowStock)));
        }

        // ---------------------------------------------------------------- Le journal

        void ShowJournal()
        {
            if (!HasCompany || MyRole < CompanyRole.Manager)
            {
                Back();
                return;
            }
            Head("Journal");
            if (Firm.Journal.Count == 0)
            {
                Empty("Rien pour l'instant.");
                return;
            }
            // Le plus récent en haut.
            RectTransform list = List(4f, Firm.Journal.Count * Row);
            for (int i = 0; i < Firm.Journal.Count; i++)
            {
                CompanyEntry entry = Firm.Journal[i];
                bool isGain = entry.Amount > 0;
                int days = world.Clock.Day - entry.Day;
                string when = days <= 0 ? "Aujourd'hui" : days == 1 ? "Hier" : $"Il y a {days} jours", who = entry.Who.Length > 0 ? $", {Protocol.FirstName(entry.Who)}" : "";
                int kind = Mathf.Min((int)entry.Kind, EntryNames.Length - 1);
                Image row = AddRow(list, i * Row, isGain ? "descendre" : "monter", isGain ? new Color(0.09f, 0.48f, 0.25f) : new Color(0.39f, 0.455f, 0.545f), "", "", null);
                Shorten(Ui.Label(row.transform, new Rect(90f, 8f, Inside - 256f, 44f), EntryNames[kind], Ui.Small));
                Shorten(Ui.Label(row.transform, new Rect(90f, 48f, Inside - 104f, 38f), when + who, Ui.Small, Ui.Muted));
                Ui.Label(row.transform, new Rect(Inside - 174f, 8f, 160f, 44f), Signed(entry.Amount), Ui.Small, isGain ? new Color(0.09f, 0.48f, 0.25f) : (Color?)null, TextAnchor.MiddleRight);
            }
        }

        // ---------------------------------------------------------------- L'équipe

        void ShowTeam()
        {
            if (!HasCompany)
            {
                Back();
                return;
            }
            bool canHire = MyRole >= CompanyRole.Manager && !Firm.IsFull;
            bool canSell = MyRole == CompanyRole.Boss && Firm.IsSociety && (Myself?.Shares ?? 0) > BossShares;
            Head("Équipe", 0f, 110f);
            Ui.Label(page, new Rect(Inside - 124f, 0f, 110f, TitleHeight - 6f), $"{Firm.Crew} sur {Firm.Stage.Seats}", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            bool canHelp = MyRole >= CompanyRole.Manager;
            float foot = (canHelp ? Ui.Touch + 10f : 0f) + (canHire ? Ui.Touch + 10f : 0f) + (canSell ? Ui.Touch + 10f : 0f);
            RectTransform list = Ui.Scroll(page, new Rect(0f, TitleHeight + 4f, Inside, PageHeight - 4f - foot), new Vector2(Inside, Firm.Team.Count * Row));
            for (int i = 0; i < Firm.Team.Count; i++)
            {
                CompanyMember one = Firm.Team[i];
                bool isMe = one.Id == client.PlayerId;
                var words = new List<string> { RoleName(one.Role) };
                if (one.Shares > 0) words.Add($"{one.Shares} %");
                if (one.Pay > 0) words.Add(one.IsPaid ? "quota rempli" : $"{one.Served} sur {Firm.QuotaOf(one)} clients");
                Image row = AddRow(list, i * Row, one.Name.Length > 0 ? one.Name.Substring(0, 1) : "?", new Color(0.39f, 0.455f, 0.545f), "", "", MayManage(one) ? () => OpenMember(one) : (Action)null);
                Shorten(Ui.Label(row.transform, new Rect(90f, 8f, Inside - 100f - (one.IsOnShift ? 80f : 10f), 44f), isMe ? "Toi" : one.IsOnShift ? Protocol.FirstName(one.Name) : one.Name, one.IsOnShift ? Ui.Small : Ui.Body));
                Shorten(Ui.Label(row.transform, new Rect(90f, 48f, Inside - 104f, 38f), string.Join(", ", words), Ui.Small, one.Owed > 0 ? AmberText : Ui.Muted));
                if (one.IsOnShift) Ui.Label(row.transform, new Rect(Inside - 94f, 8f, 80f, 44f), "Sert", Ui.Small, new Color(0.09f, 0.48f, 0.25f), TextAnchor.MiddleRight);
            }
            float y = FootY;
            if (canSell)
            {
                Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), "Proposer des parts", IsCompanyBusy ? Ui.Disabled : Ui.Card, IsCompanyBusy ? (Action)null : () => Go(ShowBuyers), Ui.Body);
                y -= Ui.Touch + 10f;
            }
            if (canHelp)
            {
                Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), Firm.HelperCount == 0 ? "Embaucher des PNJ" : $"Les PNJ : {Firm.HelperCount}", Ui.Card, () => Go(ShowHelpers), Ui.Body);
                y -= Ui.Touch + 10f;
            }
            if (canHire) Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), "Embaucher un joueur", IsCompanyBusy ? Ui.Disabled : Ui.Accent, IsCompanyBusy ? (Action)null : () => Go(ShowHire), Ui.Body);
        }

        void OpenMember(CompanyMember one)
        {
            memberId = one.Id;
            memberName = one.Name;
            memberRole = one.Role;
            memberPay = Mathf.Max(one.Pay, Company.MinPay);
            memberQuota = Firm.QuotaOf(one);
            Go(ShowMember);
        }

        /// <summary>Par petits pas pour un petit salaire, par grands pas ensuite.</summary>
        static int NextPay(int pay, int by)
        {
            int step = pay < 2 * BigPayStep || pay == 2 * BigPayStep && by < 0 ? SmallPayStep : BigPayStep;
            // Un salaire qui ne tombe pas juste revient sur un compte rond.
            int next = by > 0 ? (pay / step + 1) * step : (pay + step - 1) / step * step - step;
            return Mathf.Clamp(next, Company.MinPay, Company.MaxPay);
        }

        /// <summary>Rôle et salaire, pour une embauche comme pour un membre.</summary>
        /// <param name="lowest">Un salaire ne baisse pas.</param>
        /// <param name="highest">Un quota ne monte pas.</param>
        void AddTerms(int lowest, int highest)
        {
            if (MyRole >= CompanyRole.Partner)
            {
                float half = (Column - 10f) / 2f;
                void Choice(float x, CompanyRole role) => Ui.Tab(sheet, new Rect(x, at, half, Ui.Touch), RoleName(role), memberRole == role, () =>
                {
                    memberRole = role;
                    Draw();
                });
                Choice(Pad, CompanyRole.Seller);
                Choice(Pad + half + 10f, CompanyRole.Manager);
                at += Ui.Touch + 8f;
            }
            if (memberRole == CompanyRole.Manager) SheetNote($"Il sert, embauche, achète et retire jusqu'à {Ui.Money(Company.ManagerLimit)} par jour de jeu.");
            SheetStep($"{memberQuota} clients", "à servir par jour de jeu", memberQuota > Company.MinQuota ? () => memberQuota-- : (Action)null, memberQuota < highest ? () => memberQuota++ : (Action)null);
            SheetStep(Ui.Money(memberPay), "par jour de jeu", memberPay > lowest ? () => memberPay = Mathf.Max(lowest, NextPay(memberPay, -1)) : (Action)null, memberPay < Company.MaxPay ? () => memberPay = NextPay(memberPay, 1) : (Action)null);
            SheetNote($"Il vient servir lui-même. Ses {memberQuota} clients rapportent environ {Ui.Money(memberQuota * Firm.AveragePrice)}. Quota pas rempli : rien à payer.");
        }

        void ShowMember()
        {
            CompanyMember one = HasCompany ? Firm.Find(memberId) : null;
            if (one == null || !MayManage(one))
            {
                Back();
                return;
            }
            Head(one.Name);
            StartSheet("membre");
            SheetTitle(RoleName(one.Role));
            if (one.Pay > 0) AddPayLines(one);
            SheetTitle("Son contrat");
            memberPay = Mathf.Max(memberPay, one.Pay);
            memberQuota = Mathf.Clamp(memberQuota, Company.MinQuota, Firm.QuotaOf(one));
            AddTerms(Mathf.Max(one.Pay, Company.MinPay), Firm.QuotaOf(one));
            string id = one.Id, first = Protocol.FirstName(one.Name);
            int pay = memberPay, quota = memberQuota;
            CompanyRole role = memberRole;
            if (role != one.Role || pay != one.Pay || quota != Firm.QuotaOf(one)) SheetButton("Changer son contrat", Ui.Accent, () => Go(() => Confirm($"Changer le contrat {OfName(one.Name)} ?", $"{RoleName(role)}, {quota} clients par jour de jeu", pay, "Son salaire ne pourra plus baisser, ni son quota monter.", "Changer",
                () => DoCompany(ActionKind.SetMember, $"{id}|{(int)role}|{quota}", pay), ShowTeam)));
            at += 6f;
            SheetButton("Renvoyer", Ui.Card, () => Go(() => Confirm($"Renvoyer {first} ?", Firm.Name, null, one.Owed > 0 ? $"On lui doit encore {Ui.Money(one.Owed)}." : "Il ne pourra plus servir ici.", "Renvoyer",
                () => DoCompany(ActionKind.FireMember, id), ShowTeam, true)));
            EndSheet();
        }

        // ---------------------------------------------------------------- Embaucher, vendre des parts

        /// <summary>Les joueurs à côté d'abord, puis les amis.</summary>
        void AddPeople(Action<string, string> onPick, bool withTeam)
        {
            var people = new List<(string Id, string Name, string Detail)>();
            void Add(string id, string name, string detail)
            {
                if (!people.Exists(one => one.Id == id)) people.Add((id, name, detail));
            }
            if (withTeam)
                foreach (CompanyMember one in Firm.Team)
                    if (one.Role < CompanyRole.Partner) Add(one.Id, one.Name, RoleName(one.Role));
            foreach (RemotePlayer player in PeopleNear(client))
                if (Firm.Find(player.Id) == null) Add(player.Id, player.Name, "À côté de toi");
            foreach (Friend friend in Contacts())
                if (friend.State != FriendState.Blocked && Firm.Find(friend.Id) == null) Add(friend.Id, friend.Name, SocialScreen.StateLabel(friend.State));
            if (people.Count == 0)
            {
                Empty("Personne pour l'instant.\nAjoute des amis, ou mets-toi à côté d'un joueur.");
                return;
            }
            RectTransform list = List(4f, people.Count * Row);
            for (int i = 0; i < people.Count; i++)
            {
                (string id, string name, string detail) = people[i];
                Image row = AddRow(list, i * Row, name.Length > 0 ? name.Substring(0, 1) : "?", new Color(0.39f, 0.455f, 0.545f), "", detail, () => onPick(id, name));
                Shorten(Ui.Label(row.transform, new Rect(90f, 8f, Inside - 104f, 44f), name, Ui.Body));
            }
        }

        void ShowHire()
        {
            if (!HasCompany || MyRole < CompanyRole.Manager)
            {
                Back();
                return;
            }
            Head("Embaucher qui ?");
            AddPeople((id, name) =>
            {
                memberId = id;
                memberName = name;
                memberRole = CompanyRole.Seller;
                memberQuota = Firm.DefaultQuota;
                memberPay = Firm.PayFor(memberQuota);
                Go(ShowJobTerms);
            }, false);
        }

        void ShowJobTerms()
        {
            if (!HasCompany || MyRole < CompanyRole.Manager)
            {
                Back();
                return;
            }
            string id = memberId, first = Protocol.FirstName(memberName);
            memberQuota = Mathf.Clamp(memberQuota, Company.MinQuota, Firm.MaxQuota);
            int pay = memberPay, quota = memberQuota;
            CompanyRole role = memberRole;
            Head(memberName);
            StartSheet("embauche", TitleHeight, Ui.Touch + 14f);
            AddTerms(Company.MinPay, Firm.MaxQuota);
            EndSheet();
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Proposer", IsCompanyBusy ? Ui.Disabled : Ui.Accent, IsCompanyBusy ? (Action)null : () => Go(() => Confirm($"Embaucher {first} ?", $"{RoleName(role)}, {quota} clients par jour de jeu", pay,
                $"{first} a {Company.OfferMinutes} minutes pour accepter ou refuser. Payé seulement les jours où son quota est rempli.", "Proposer", () => DoCompany(ActionKind.OfferJob, $"{id}|{(int)role}|{quota}", pay), ShowTeam)), Ui.Body);
        }

        void ShowBuyers()
        {
            if (!HasCompany || MyRole != CompanyRole.Boss || !Firm.IsSociety)
            {
                Back();
                return;
            }
            Head("Des parts pour qui ?");
            if (Firm.Team.FindAll(one => one.Role == CompanyRole.Partner).Count >= Company.MaxPartners)
            {
                Empty($"Tu as déjà {Company.MaxPartners} associés, le plus possible.");
                return;
            }
            AddPeople((id, name) =>
            {
                memberId = id;
                memberName = name;
                memberShares = Mathf.Min(2 * ShareStep, (Myself?.Shares ?? 0) - BossShares);
                Go(ShowShares);
            }, true);
        }

        void ShowShares()
        {
            int most = HasCompany && MyRole == CompanyRole.Boss ? (Myself?.Shares ?? 0) - BossShares : 0;
            if (most < 1)
            {
                Back();
                return;
            }
            memberShares = Mathf.Clamp(memberShares, 1, most);
            Head(memberName);
            StartSheet("parts", TitleHeight, Ui.Touch + 14f);
            SheetTitle("Combien de parts ?");
            // De cinq en cinq, puis jusqu'au bout s'il reste moins.
            int less = (memberShares - 1) / ShareStep * ShareStep, more = Mathf.Min(most, (memberShares / ShareStep + 1) * ShareStep);
            SheetStep($"{memberShares} %", $"il t'en reste {Myself.Shares - memberShares} %", memberShares > 1 ? () => memberShares = Mathf.Max(1, less) : (Action)null, memberShares < most ? () => memberShares = more : (Action)null);
            SheetNote($"Un associé touche sa part de chaque bénéfice et peut retirer {Ui.Money(Company.PartnerLimit)} par jour de jeu. Tu gardes au moins {BossShares} %.");
            EndSheet();
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Fixer le prix", Ui.Accent, () => StartSum(Sum.Price), Ui.Body);
        }

        // ---------------------------------------------------------------- Une proposition reçue

        void ShowCompanyOffer()
        {
            CompanyOffer offer = client.CompanyOffers.Find(one => one.Id == offerId);
            if (offer == null)
            {
                Back();
                return;
            }
            bool isJob = offer.Kind == CompanyOfferKind.Job;
            string from = Protocol.FirstName(offer.FromName), id = offer.Id;
            Head(offer.CompanyName);
            StartSheet("proposition", TitleHeight, 2f * Ui.Touch + 24f);
            SheetNote(isJob ? $"{from} veut t'embaucher." : $"{from} te propose des parts.");
            SheetLine("Genre", CompanyKind.Find(offer.KindId)?.Name ?? "");
            if (isJob)
            {
                SheetLine("Rôle", RoleName(offer.Role));
                SheetLine("Par jour de jeu", Ui.Money(offer.Amount), Ui.Gain, Ui.Body);
                if (offer.Quota > 0) SheetLine("Quota", $"{offer.Quota} clients", null, Ui.Body);
                SheetNote($"Tu viens servir toi-même. Dès que ton quota est rempli, ta journée est payée, à {Company.CutPayPercent} % si tu perds plus de clients que tu n'en sers. Tu gardes ton métier et son salaire.");
            }
            else
            {
                SheetLine("Parts", $"{offer.Percent} %");
                SheetLine("Prix", Ui.Money(offer.Amount), Ui.GoldEdge, Ui.Body);
                SheetNote("Tu touches ta part de chaque bénéfice. Si tu pars, on te rend la valeur de tes parts.");
            }
            // Une seule entreprise par joueur, mais la sienne peut lui proposer mieux.
            string problem = HasCompany && Firm.Name != offer.CompanyName ? $"Tu es déjà dans {Firm.Name}. Il faut d'abord en partir." : !isJob && !Wave.CanPay(offer.Amount) ? "Pas assez sur La Vague." : "";
            if (problem.Length > 0) SheetNote(problem, AmberText);
            EndSheet();
            void Answer(bool isYes) => DoCompany(ActionKind.AnswerCompany, id, isYes ? 1 : 0);
            Action accept = isJob ? () =>
            {
                Answer(true);
                BackTo(ShowBusinesses);
            } : (Action)(() => Go(() => Confirm($"Acheter {offer.Percent} % ?", offer.CompanyName, offer.Amount, "Payé avec La Vague, dans la caisse de l'entreprise.", "Acheter ces parts", () => Answer(true), ShowBusinesses)));
            bool canAccept = problem.Length == 0 && !IsCompanyBusy;
            Ui.Button(page, new Rect(Pad, FootY - Ui.Touch - 10f, Column, Ui.Touch), "Accepter", canAccept ? Ui.Accent : Ui.Disabled, canAccept ? accept : null, Ui.Body);
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Refuser", IsCompanyBusy ? Ui.Disabled : Ui.Card, IsCompanyBusy ? (Action)null : () =>
            {
                Answer(false);
                BackTo(ShowBusinesses);
            }, Ui.Body);
        }
    }
}
