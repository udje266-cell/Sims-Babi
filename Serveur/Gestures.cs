using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Gestes dans la rue, devant tout le monde ou vers un joueur. On répond à un salut et à une danse ; chacun est libre de le faire.</summary>
    public sealed partial class GameServer
    {
        const float GestureMeters = 6f;

        /// <summary>Un geste rendu dans ce délai est un moment partagé ; puis l'attente avant le suivant.</summary>
        const int AnswerMilliseconds = 20000, SharedMilliseconds = 60000;

        /// <summary>Des gestes qui se font debout.</summary>
        static bool NeedsToStand(Gesture gesture) => gesture == Gesture.Dance || gesture == Gesture.Lean || gesture == Gesture.Bow;

        /// <summary>Les gestes tendres demandent l'accord de l'autre (voir Romances).</summary>
        static bool IsOpenToPlayers(Gesture gesture) => gesture <= Gesture.Bow && gesture != Gesture.HoldHand && gesture != Gesture.Hug && gesture != Gesture.CheekKiss;

        /// <summary>Ce que l'autre lit quand on lui adresse un geste sans attendre de réponse ; null s'il n'y a rien à en dire.</summary>
        static string Describe(Gesture gesture) => gesture switch
        {
            Gesture.Laugh => "rit avec toi", Gesture.Refuse => "te fait non de la tête", Gesture.Clap => "t'applaudit", Gesture.Point => "te montre du doigt",
            Gesture.Anger => "se fâche contre toi", Gesture.Beckon => "te fait signe de venir", Gesture.Bow => "s'incline devant toi", _ => null
        };

        /// <param name="id">Le joueur visé, ou vide pour un geste fait devant tout le monde.</param>
        void Perform(Player player, string id, int number)
        {
            if (player.Instance == null || player.Car != null || number < 0 || number > byte.MaxValue || !IsOpenToPlayers((Gesture)number)) return;
            var gesture = (Gesture)number;
            Player other = null;
            if (id.Length > 0)
            {
                other = player.Instance.Players.FirstOrDefault(someone => someone.Account.Id == id);
                if (other == null || other == player || !CanSee(player, other)) return;
            }
            if (!IsCalm(player)) return;
            if (other != null && (other.Car != null || StreetMap.Distance(PlaceOf(player.Walk), PlaceOf(other.Walk)) > GestureMeters))
            {
                player.Notify("Approche-toi d'abord.");
                return;
            }
            if (NeedsToStand(gesture) && player.Seat != RemotePlayer.NoSeat)
            {
                player.Notify("Lève-toi d'abord.");
                return;
            }
            PacketWriter packet = new PacketWriter(ServerMessage.Gesture).Add(player.Account.Id).Add((byte)gesture).Add(id);
            player.Send(packet);
            Broadcast(player, packet);
            if (other == null) return;

            string name = Protocol.FirstName(player.Account.Name);
            if (gesture != Gesture.Wave && gesture != Gesture.Dance)
            {
                // Le geste se voit ; le message, lui, ne se répète pas à chaque fois.
                if (Describe(gesture) is not { } text || Now < player.NextGestureNotice) return;
                player.NextGestureNotice = Now + AnswerMilliseconds;
                other.Notify($"{name} {text}.");
                if (gesture == Gesture.Anger) Quarrel(player.Account, other.Account);
                return;
            }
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
