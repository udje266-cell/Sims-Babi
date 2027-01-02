using System.Collections.Generic;
using System.IO;
using System.Linq;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Supprimer son compte. Il règle d'abord ses affaires, comme pour changer de ville (voir Settle) : prêts rendus, tontine, colocation, maison et business quittés.
    /// Puis son fichier et sa copie disparaissent, et son compte Google redevient libre. Seuls restent les signalements, pour qu'on n'échappe pas à une plainte.
    /// </summary>
    public sealed partial class GameServer
    {
        internal const string ErasedWords = "Ton compte est supprimé. Tu peux recommencer de zéro.";

        void Erase(Account me)
        {
            IConnection connection = players.GetValueOrDefault(me.Id)?.Connection;
            bool isErased = false;
            try
            {
                LeaveForever(me);
                Settle(me);
                store.Erase(me.Id);
                isErased = true;
            }
            // Un disque en panne : le compte vit encore, son téléphone revient et l'on peut recommencer.
            catch (IOException) { me.Step = MoveStep.None; }
            waiting.Remove(me.Id);
            if (isErased)
            {
                playerStars.Remove(me.Id);
                townLines.RemoveAll(line => line.Id == me.Id);
                foreach (Player other in players.Values.Where(HearsTown)) SendTownTalk(other);
                forgetThere?.Invoke(me.Id);
                connection?.Send(new PacketWriter(ServerMessage.Refused).Add(ErasedWords).Add((byte)1).ToArray());
            }
            connection?.Close();
        }

        /// <summary>Ce que le passage d'une ville à l'autre laisse se régler plus tard, et qu'un compte supprimé doit finir tout de suite.</summary>
        void LeaveForever(Account me)
        {
            if (GangOf(me.Id) is { } gang && gang.Find(me.Id) is { } member)
            {
                LeaveGang(gang, member);
                TellGang(gang, $"{me.Name} n'est plus dans {gang.Name}.");
            }
            if (GangsNow != null)
                foreach (SentGangInvite invite in GangsNow.Invites.Where(invite => invite.FromId == me.Id || invite.ToId == me.Id).ToList()) DropInvite(invite);
            if (FestivalsNow == null) return;
            foreach (PlannedFestival one in FestivalsNow.Festivals.Where(one => one.Event.HostId == me.Id && Now < one.Event.StartsAt).ToList()) Annul(one, "est annulé");
            SaveFestivals();
        }

        void ForgetTrace(string id)
        {
            if (!gone.Remove(id)) return;
            try { store.Erase(id); }
            catch (IOException) { }
        }
    }
}
