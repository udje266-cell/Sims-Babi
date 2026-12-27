using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Gestes amicaux entre deux joueurs dans la rue : saluer, danser. Chacun est libre de répondre.</summary>
    public sealed partial class GameServer
    {
        const float GestureMeters = 6f;

        /// <summary>Un geste rendu dans ce délai est un moment partagé ; puis l'attente avant le suivant.</summary>
        const int AnswerMilliseconds = 20000, SharedMilliseconds = 60000;

        void Perform(Player player, string id, int number)
        {
            if (player.Instance == null || player.Car != null || number < 0 || number > (int)Gesture.Dance) return;
            var gesture = (Gesture)number;
            Player other = player.Instance.Players.FirstOrDefault(someone => someone.Account.Id == id);
            if (other == null || other == player || !CanSee(player, other) || !IsCalm(player)) return;
            player.Walk.At(Now, out MapPoint place, out _);
            other.Walk.At(Now, out MapPoint target, out _);
            if (other.Car != null || StreetMap.Distance(place, target) > GestureMeters)
            {
                player.Notify("Approche-toi d'abord.");
                return;
            }
            if (gesture == Gesture.Dance && player.Seat != RemotePlayer.NoSeat)
            {
                player.Notify("Lève-toi d'abord.");
                return;
            }
            PacketWriter packet = new PacketWriter(ServerMessage.Gesture).Add(player.Account.Id).Add((byte)gesture).Add(id);
            player.Send(packet);
            Broadcast(player, packet);

            string name = Protocol.FirstName(player.Account.Name);
            bool isAnswer = other.GestureTo == player.Account.Id && other.Gesture == gesture && Now - other.GestureAt < AnswerMilliseconds;
            if (!isAnswer)
            {
                // Insister ne prévient pas l'autre une seconde fois.
                bool isRepeat = player.GestureTo == id && player.Gesture == gesture && Now - player.GestureAt < AnswerMilliseconds;
                if (isRepeat) return;
                player.Gesture = gesture;
                player.GestureTo = id;
                player.GestureAt = Now;
                other.Notify(gesture == Gesture.Dance ? $"{name} t'invite à danser. Touche son personnage pour répondre." : $"{name} te salue. Touche son personnage pour répondre.");
                return;
            }
            other.GestureTo = "";
            Share(player);
            Share(other);
        }

        void Share(Player player)
        {
            if (Now < player.NextShared) return;
            player.NextShared = Now + SharedMilliseconds;
            player.Account.World.ShareGesture();
        }
    }
}
