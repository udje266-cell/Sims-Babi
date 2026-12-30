using System;
using System.Globalization;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Qui a droit à l'amour, et qui a le droit de le voir. Les règles de l'histoire sont dans Love ; ici, l'âge des vrais joueurs.
    /// Un joueur qui n'est pas adulte ne reçoit rien : ni paquet, ni message, pas même un refus.
    /// </summary>
    public sealed partial class GameServer
    {
        const int AdultYears = 18, OldestYears = 120;

        /// <summary>
        /// Deux joueurs ne se courtisent jamais, même adultes d'après leur réponse : rien ne vérifie vraiment leur âge, et des mineurs jouent.
        /// Volontairement sans réglage ni commande : l'ouvrir demande un vrai contrôle d'âge, et une décision du créateur.
        /// </summary>
        static bool MayCourt(Account one, Account other) => false;

        /// <summary>Un adulte, et jamais dans la ville des jeunes.</summary>
        bool MayLove(Account account) => account.IsAdult && Town == Town.Main;

        /// <summary>Vrai si l'action concerne l'âge ou l'amour ; elle est alors appliquée, ou refusée sans un mot.</summary>
        bool ApplyLove(Player player, ClientAction action)
        {
            if (action.Kind == ActionKind.TellBirth)
            {
                TellBirth(player, action.Value);
                return true;
            }
            if (action.Kind != ActionKind.LoveAct && action.Kind != ActionKind.AskOnDate && action.Kind != ActionKind.BreakUp) return false;
            Account me = player.Account;
            if (!MayLove(me)) return true;
            if (store.Find(action.Text) is { } someone && !MayCourt(me, someone)) return true;
            Neighbour person = Neighbour.Find(action.Text);
            if (person == null) return true;
            Love love = me.World.Love;
            if (action.Kind == ActionKind.BreakUp) love.BreakUp(person);
            else if (player.Host == null && player.Instance == null)
            {
                if (action.Kind == ActionKind.LoveAct) love.Do(LoveAct.All.ElementAtOrDefault(action.Value), person);
                else love.Date(person, DatePlace.All.ElementAtOrDefault(action.Value));
            }
            return true;
        }

        /// <summary>La réponse ne se donne qu'une fois. On n'en garde que « adulte » ou non : la date n'est ni enregistrée, ni écrite, ni répétée.</summary>
        void TellBirth(Player player, int date)
        {
            Account account = player.Account;
            if (account.HasToldBirth) return;
            DateTime today = utcNow().Date;
            if (date != 0)
            {
                // Une date impossible n'est pas une réponse : la question reste posée.
                if (!DateTime.TryParseExact(date.ToString("D8", CultureInfo.InvariantCulture), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime birth)
                    || birth > today || birth < today.AddYears(-OldestYears))
                {
                    player.Notify("Cette date n'existe pas. Vérifie le jour, le mois et l'année.");
                    SendAskBirth(player);
                    return;
                }
                account.IsAdult = birth.AddYears(AdultYears) <= today;
            }
            account.HasToldBirth = true;
            // Un adulte devient trouvable par son nom, sauf s'il a déjà choisi.
            List(account);
            SendCard(player);
            // Un adulte montre à ses amis où il est, sauf choix contraire.
            TellFriends(player);
            if (MayLove(account)) account.World.Love.Open();
            SendAskBirth(player);
        }

        static void SendAskBirth(Player player) => player.Send(new PacketWriter(ServerMessage.AskBirth).Add((byte)(player.Account.HasToldBirth ? 0 : 1)));

        void SendLove(Player player)
        {
            World world = player.Account.World;
            if (!MayLove(player.Account) || player.SentLove == world.Love.Version) return;
            player.SentLove = world.Love.Version;
            player.Send(new PacketWriter(ServerMessage.Love).AddLove(world.Save().love));
        }

        /// <summary>Un geste tendre chez le joueur : seuls lui et ses visiteurs adultes le reçoivent. Les autres voient deux personnes qui discutent.</summary>
        void ShowTender(Account account, Neighbour person, Gesture gesture)
        {
            if (!MayLove(account) || !players.TryGetValue(account.Id, out Player player) || player.Host != null || player.Instance != null) return;
            PacketWriter packet = new PacketWriter(ServerMessage.Tender).Add(person.Id).Add((byte)gesture);
            player.Send(packet);
            foreach (Player visitor in VisitorsOf(player))
                if (MayLove(visitor.Account)) visitor.Send(packet);
        }
    }
}
