using System.Linq;
using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using Terms = SimsBabi.Core.Online.Deal;

namespace SimsBabi.Server
{
    /// <summary>
    /// Contrats écrits par un avocat en service, à côté de deux joueurs face à face : prêt plus grand, travail plus long.
    /// Chacun signe de son côté. Celui qui propose paie les honoraires une seule fois, à la deuxième signature.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <param name="text">« celui qui propose|Deal.Encode() ».</param>
        void DraftDeal(Player player, string text, int fee)
        {
            Account me = player.Account;
            string[] parts = text.Split('|', 2);
            Terms terms = parts.Length == 2 ? Terms.Decode(parts[1]) : null;
            if (terms == null) return;
            if (player.OnDuty != DutyKind.Law)
            {
                player.Notify("Prends d'abord ton service d'avocat.");
                return;
            }
            string what = $"contrat {text} {fee}";
            if (IsSamePress(me.Id, what))
            {
                player.Notify("Ce contrat vient de partir.");
                return;
            }
            if (parts[0] == me.Id || terms.ToId == me.Id || parts[0] == terms.ToId)
            {
                player.Notify("Un avocat écrit pour deux autres personnes, jamais pour lui.");
                return;
            }
            // Écrit par un avocat : les limites sont plus larges.
            terms.LawyerName = me.Name;
            terms.Fee = fee;
            string problem = fee < Terms.MinFee || fee > Terms.MaxFee ? $"Les honoraires vont de {Francs.Of(Terms.MinFee)} à {Francs.Of(Terms.MaxFee)}." : terms.Refusal();
            if (problem.Length > 0)
            {
                player.Notify(problem);
                return;
            }
            if (terms.Kind == DealKind.Work && !MaySay(player, terms.Task) || !(Facing(player, parts[0]) is { } first) || !(Facing(player, terms.ToId) is { } second)) return;
            Account from = first.Account, to = second.Account;
            string typed = terms.Task;
            problem = WhyNotFacing(first, to.Id, out _) != null ? $"{from.Name} et {to.Name} doivent être côte à côte." : WhyCannotInsist(me, from) ?? WhyCannotInsist(me, to) ?? WhyCannotInsist(from, to);
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            Fill(terms, from, to);
            if (terms.Kind == DealKind.Work && !terms.Task.Any(char.IsLetterOrDigit)) problem = "Écris d'abord la tâche à faire.";
            else if (WhyCannotPropose(terms, from, to) is { } obstacle)
            {
                // La raison peut parler de son solde ou de ses contrats : elle ne se dit qu'à lui.
                first.Notify($"{me.Name} voulait écrire votre contrat. {obstacle}.");
                problem = $"{from.Name} ne peut pas proposer ce contrat pour le moment.";
            }
            else if (!IsUnder(paperAsks, me.Id, PaperAsksPerWindow)) problem = "Beaucoup de papiers d'un coup. Attends une minute.";
            if (problem != null)
            {
                player.Notify(problem);
                return;
            }
            pressed[me.Id] = (what, Now);
            Put(terms, from, to, me.Id);
            if (terms.Task.Length > 0)
                foreach (Player reader in new[] { first, second }) RememberText(reader, me, "contrat", Cut(typed, Terms.MaxTaskLength));
            player.Notify($"Contrat écrit pour {from.Name} et {to.Name}. Ils ont {Terms.ProposalMinutes} minutes pour signer.");
            first.Notify($"{me.Name}, avocat, a écrit ton contrat avec {to.Name} : {Describe(terms)}. Honoraires à ta charge quand vous aurez signé tous les deux : {Francs.Of(fee)}, frais d'envoi en plus.");
            second.Notify($"{me.Name}, avocat, a écrit ton contrat avec {from.Name} : {Describe(terms)}. Relis-le avant de signer.");
            SendPapers(from.Id, to.Id);
        }

        /// <summary>Les honoraires s'ajoutent à la somme prêtée : tout doit pouvoir partir ensemble.</summary>
        static string WhyCannotPayFee(Terms terms, Wave wave)
        {
            if (wave.WhyCannotSend(terms.Fee) is { } problem) return problem;
            long total = (long)terms.Fee + Wave.FeeOf(terms.Fee) + (terms.Kind == DealKind.Loan ? (long)terms.Amount + Wave.FeeOf(terms.Amount) : 0);
            return total > wave.Balance ? "Solde insuffisant, honoraires et frais compris" : null;
        }

        void SignDrafted(Player player, SignedDeal deal, bool isYes)
        {
            Account me = player.Account;
            Terms terms = deal.Terms;
            bool isFrom = terms.FromId == me.Id;
            Account other = store.Find(isFrom ? terms.ToId : terms.FromId), lawyer = store.Find(deal.LawyerId);
            if (other == null) return;
            if (!isYes)
            {
                refusals[$"{deal.LawyerId}>{me.Id}"] = Now + AfterRefusalMilliseconds;
                if (!isFrom) refusals[$"{other.Id}>{me.Id}"] = Now + AfterRefusalMilliseconds;
                Drop(deal);
                player.Notify("Contrat refusé. Tu ne paies rien.");
                Tell(other, $"{me.Name} refuse votre contrat.");
                if (lawyer != null && Reachable(me, lawyer.Id) != null) Tell(lawyer, $"{me.Name} refuse le contrat que tu as écrit.");
                return;
            }
            string WhyNot(Account one, World world) => one.Id == terms.FromId ? WhyCannotKeep(deal, one, world) : WhyCannotSign(terms, one);
            string problem = WhyNot(me, me.World);
            bool isLast = isFrom ? deal.ToSigned : deal.FromSigned;
            if (problem == null && isLast && With(other, world => WhyNot(other, world)) is { } obstacle)
            {
                Tell(other, $"{me.Name} voulait signer. {obstacle}.");
                problem = $"{other.Name} ne peut pas tenir ce contrat pour le moment";
            }
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }
            if (!isLast)
            {
                if (isFrom) deal.FromSigned = true;
                else deal.ToSigned = true;
                Save(deal.Payer);
                player.Notify($"Signé. Il manque la signature de {other.Name}.");
                Tell(other, $"{me.Name} a signé votre contrat. Il ne manque que toi.");
                SendPapers(me.Id, other.Id);
                return;
            }
            if (!Conclude(deal, isFrom ? me : other, isFrom ? other : me)) return;
            PayFee(deal);
            ShowMoney(other.Id);
            player.Notify("Contrat signé.");
            Tell(other, $"{me.Name} a signé : votre contrat commence.");
            SendPapers(me.Id, other.Id);
        }

        /// <summary>
        /// Verse les honoraires une seule fois. Le compte qui paie s'en souvient dans la même écriture que l'argent, jusqu'à ce que le contrat le sache :
        /// une panne ou un disque qui refuse se rattrape au prochain passage (voir TickDeals). Un avocat parti de la ville ne reçoit rien, et rien n'est pris.
        /// </summary>
        void PayFee(SignedDeal deal)
        {
            Terms terms = deal.Terms;
            Account from = store.Find(terms.FromId), lawyer = store.Find(deal.LawyerId);
            string key = $"{terms.Id}-honoraires";
            bool isNew = from != null && lawyer != null && !from.FeesPaid.Contains(terms.Id);
            if (isNew)
                isNew = With(from, world =>
                {
                    if (world.Wave.WhyCannotSend(terms.Fee) != null) return false;
                    world.Wave.PayPlayer(terms.Fee, lawyer.Id, $"Honoraires de {lawyer.Name}");
                    from.FeesPaid.Add(terms.Id);
                    Owe(from, lawyer, terms.Fee, $"Honoraires : contrat de {from.Name}").Id = key;
                    return true;
                });
            else if (from != null) Save(from);
            if (from?.Owed.Find(due => due.Id == key) is { } waiting) HandOver(from, waiting);
            deal.IsFeeDue = false;
            Save(deal.Payer);
            if (from == null) return;
            from.FeesPaid.Remove(terms.Id);
            if (!isNew) return;
            ShowMoney(from.Id);
            ShowMoney(lawyer.Id);
            Tell(lawyer, $"{from.Name} et {terms.ToName} ont signé : {Francs.Of(terms.Fee)} d'honoraires sur La Vague.");
            WarnRepeats(from, lawyer);
        }
    }
}
