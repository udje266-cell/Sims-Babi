using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les distributeurs dans la rue. Un braquage est un essai : la machine est hors service une heure réelle pour tous, et le joueur attend un jour réel,
    /// qu'il gagne, rate ou s'en aille. Le tirage est fait à la fin, ici, jamais sur le téléphone.
    /// </summary>
    public sealed partial class GameServer
    {
        const int AtmMilliseconds = 250;
        long nextAtms;

        /// <summary>Hors service jusqu'à cette heure. La même machine l'est dans toutes les copies de la rue.</summary>
        readonly Dictionary<Kiosk, long> brokenAtms = new Dictionary<Kiosk, long>();

        bool IsBroken(Kiosk atm) => brokenAtms.TryGetValue(atm, out long until) && Now < until;

        string WhyCannotForce(Player player, Kiosk atm) =>
            player.Instance == null || CounterOf(player) != atm ? "Reste devant le distributeur"
            : player.Car != null ? "Descends d'abord de voiture"
            : player.Escort != null || player.Account.World.Law.IsJailed ? "La police s'occupe de toi"
            : player.Body != BodyState.Standing ? "Relève-toi d'abord"
            : player.HasPost || player.OnDuty != DutyKind.None || player.Rescue != null || player.Held != null || player.Shift != null || player.IsWorking || player.Desk != null ? "Finis d'abord ton travail" : null;

        void RobAtm(Player player, bool wantsIt)
        {
            Law law = player.Account.World.Law;
            if (!wantsIt)
            {
                if (player.Robbing != null) LeaveAtm(player);
                return;
            }
            if (!law.IsOpen || player.Robbing != null) return;
            Kiosk atm = CounterOf(player);
            string problem = atm == null || !atm.IsAtm ? "Va devant un distributeur" : IsBroken(atm) ? "Ce distributeur est déjà hors service"
                : player.IsChased ? "La police te suit" : WhyCannotForce(player, atm) ?? law.WhyCannotRob;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            law.StartRobbery();
            player.Robbing = atm;
            player.RobbingUntil = Now + Atms.RobSeconds * 1000;
            brokenAtms[atm] = Now + Atms.BrokenSeconds * 1000L;
            player.Walk = Walk.Standing(PlaceOf(player.Walk), Now);
            ShowToAll(player);
            string place = CommuneName(player.District.Commune.Id);
            foreach (Player officer in players.Values)
                if (officer.OnDuty == DutyKind.Police && officer.District?.Commune.Id == player.District.Commune.Id) officer.Notify($"Alarme : on force un distributeur à {place}.");
        }

        void LeaveAtm(Player player)
        {
            player.Robbing = null;
            player.RobbingUntil = 0;
            player.Account.World.Law.LeaveRobbery();
        }

        void TickAtms(long now)
        {
            if (now < nextAtms) return;
            nextAtms = now + AtmMilliseconds;
            foreach (Kiosk atm in brokenAtms.Where(one => now >= one.Value).Select(one => one.Key).ToList()) brokenAtms.Remove(atm);
            foreach (Player player in players.Values)
            {
                if (player.Robbing != null)
                {
                    if (!player.IsConnected || WhyCannotForce(player, player.Robbing) != null) LeaveAtm(player);
                    else if (now >= player.RobbingUntil)
                    {
                        player.Robbing = null;
                        player.RobbingUntil = 0;
                        player.Account.World.Law.FinishRobbery();
                    }
                }
                SendAtms(player);
            }
        }

        void SendAtms(Player player)
        {
            if (!player.IsConnected || player.Instance == null) return;
            var state = new AtmState { RobbingUntil = player.RobbingUntil };
            if (brokenAtms.Count > 0)
                foreach (Kiosk kiosk in Kiosk.Of(StreetMap.Of(player.District.Commune.Id)))
                    if (brokenAtms.TryGetValue(kiosk, out long until)) state.Broken[kiosk.Index] = until;
            if (player.SentAtms == null && state.Broken.Count == 0 && state.RobbingUntil == 0) return;
            var packet = new PacketWriter(ServerMessage.Atms);
            state.Write(packet);
            byte[] data = packet.ToArray();
            if (player.SentAtms != null && player.SentAtms.AsSpan().SequenceEqual(data)) return;
            player.SentAtms = data;
            player.Send(packet);
        }
    }
}
