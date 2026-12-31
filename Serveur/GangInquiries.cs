using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>L'enquête sur un groupe : relever des traces, obtenir la perquisition, saisir la caisse. Le policier n'apprend jamais le nom d'un joueur.</summary>
    public sealed partial class GameServer
    {
        /// <summary>Null s'il peut enquêter.</summary>
        string WhyNoInquiry(Player player) => player.OnDuty != DutyKind.Police ? "Il faut être policier et en service"
            : GangOf(player.Account.Id) != null ? "Pas toi : tu fais partie d'un groupe" : null;

        string WhyNoFieldWork(Player player) => WhyNoInquiry(player) ?? (player.Car != null ? "Descends d'abord de voiture" : player.Held != null ? "Finis d'abord ton escorte" : null);

        string TakeTraces(Player player, string caseId)
        {
            if (WhyNoFieldWork(player) is { } problem) return problem;
            GangRecord gang = GangsNow.Gangs.Find(one => one.CaseId == caseId);
            List<GangTrace> near = gang?.Traces.FindAll(trace => Now < trace.Until && IsNear(player, trace.CommuneId, trace.Place));
            if (near == null || near.Count == 0) return "Il n'y a rien à relever ici";
            if (near.Find(trace => !trace.IsTaken) is not { } found) return "Ces traces sont déjà relevées";
            found.IsTaken = true;
            gang.Reports++;
            if (!gang.Reporters.Contains(player.Account.Id)) gang.Reporters.Add(player.Account.Id);
            player.Notify(gang.HasWarrant ? $"Traces relevées. La perquisition est accordée : la planque est à {CommuneName(gang.CommuneId)}."
                : gang.Reports < Gang.ReportsNeeded ? $"Traces relevées : {gang.Reports} sur {Gang.ReportsNeeded}."
                : gang.Clues < Gang.WarrantClues ? "Traces relevées. Il faut plus d'indices contre ce groupe pour une perquisition." : "Traces relevées. Ce groupe n'a pas de planque en ce moment.");
            return "";
        }

        string RaidHideout(Player player, string caseId)
        {
            if (WhyNoFieldWork(player) is { } problem) return problem;
            GangRecord gang = GangsNow.Gangs.Find(one => one.CaseId == caseId);
            if (gang == null || !gang.HasWarrant) return "Aucune perquisition n'est accordée";
            if (!IsAtHideout(player, gang)) return "Va devant la planque";
            if (heists.TryGetValue(gang.Id, out Heist heist))
            {
                if (!heist.HasLeft) Cancel(heist, "La police est à la planque : le coup est annulé.");
                else
                {
                    // Plus d'endroit où rentrer : le coup est raté.
                    foreach (HeistRunner runner in heist.Crew) runner.IsBack = false;
                    Finish(heist);
                }
            }
            int seized = gang.Till;
            gang.Till = 0;
            gang.Clues = 0;
            gang.ClosedUntil = Now + Gang.ClosedDays * RealDayMilliseconds;
            gang.CloseCase();
            CloseHideout(gang);
            CountDone(player);
            player.Notify($"Perquisition terminée : {Francs.Of(seized)} saisis et détruits. {gang.Name} n'a plus de planque.");
            TellGang(gang, $"La police a perquisitionné la planque de {gang.Name} : {Francs.Of(seized)} saisis. Pas de nouvelle planque avant {Gang.ClosedDays} jours.");
            return "";
        }

        string TalkToPolice(Player player, GangRecord gang)
        {
            Account me = player.Account;
            Law law = me.World.Law;
            if (!law.IsJailed) return "Tu n'es pas en cellule";
            if (me.TalkedAtArrest == law.Arrests) return "Tu as déjà parlé pour cette peine";
            if (gang.Clues == 0) return "La police n'a rien contre ton groupe : ta parole ne vaut rien";
            me.TalkedAtArrest = law.Arrests;
            law.ShortenFor(Gang.TalkCut);
            // Annoncé tout de suite, le seul membre en cellule serait démasqué : la police recoupe d'abord, une à trois heures réelles.
            gang.Talks.Add(Now + 3600000L + RandomNumberGenerator.GetInt32(7200000));
            player.Notify($"Tu as parlé : {Gang.TalkCut} % de peine en moins. Les autres apprendront dans quelques heures que quelqu'un a parlé, sans savoir qui.");
            return "";
        }

        void ShowInquiries(Player player)
        {
            bool isOn = WhyNoInquiry(player) == null && player.Instance != null;
            // Rien n'a été envoyé à celui qui n'enquête pas ; s'il vient d'arrêter, sa liste se vide.
            if (!isOn && player.SentInquiries == null) return;
            List<InquiryView> views = isOn ? InquiriesOf(player) : new List<InquiryView>();
            var packet = new PacketWriter(ServerMessage.Inquiries).Add((byte)views.Count);
            foreach (InquiryView view in views) view.Write(packet);
            byte[] sent = SendIfNew(player, player.SentInquiries, packet);
            player.SentInquiries = isOn ? sent : null;
        }

        /// <summary>Les traces de la commune où il est, les perquisitions qu'on peut y faire, et les enquêtes où il a déjà travaillé.</summary>
        List<InquiryView> InquiriesOf(Player player)
        {
            string here = Area.ParentId(player.District.Commune.Id);
            var views = new List<InquiryView>();
            foreach (GangRecord gang in GangsNow.Gangs)
            {
                bool isMine = gang.Reporters.Contains(player.Account.Id);
                GangTrace fresh = gang.Traces.Find(trace => !trace.IsTaken && Now < trace.Until && trace.CommuneId == here), elsewhere = isMine && fresh == null ? gang.Traces.Find(trace => !trace.IsTaken && Now < trace.Until) : null, last = fresh ?? elsewhere ?? gang.Traces.LastOrDefault();
                bool isRaid = gang.HasWarrant && (isMine || gang.CommuneId == here);
                if (!isRaid && fresh == null && !isMine) continue;
                if (views.Count == byte.MaxValue) break;
                views.Add(new InquiryView
                {
                    Id = gang.CaseId, GangName = gang.Reports >= Gang.ReportsNeeded ? gang.Name : "", CommuneId = isRaid ? gang.CommuneId : last?.CommuneId ?? "", JobId = last?.JobId ?? "",
                    Reports = gang.Reports, Clues = gang.Clues, Place = isRaid ? gang.Door : (fresh ?? elsewhere)?.Place ?? default, HasWarrant = isRaid
                });
            }
            return views;
        }
    }
}
