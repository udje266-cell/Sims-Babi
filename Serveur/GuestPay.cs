namespace SimsBabi.Server
{
    /// <summary>Ce qu'un chauffeur ou un livreur a reçu des clients du jeu pendant une journée de jeu.</summary>
    public sealed class GuestTakings
    {
        public int Day { get; set; }
        public int Earned { get; set; }

        /// <summary>Journée où on lui a dit que c'était fini, pour ne le dire qu'une fois.</summary>
        public int ToldDay { get; set; }
    }

    /// <summary>
    /// Les clients du jeu paient jusqu'à un plafond par journée de jeu (voir Fares.GuestLimit), pour que conduire ne rapporte pas bien plus qu'un métier.
    /// Une seule recette pour tous les véhicules : en changer ne remet rien à zéro. Les courses des vrais joueurs ne comptent pas.
    /// </summary>
    public sealed partial class GameServer
    {
        static GuestTakings TakingsOf(Player player)
        {
            GuestTakings takings = player.Account.Guests;
            int day = player.Account.World.Clock.Day;
            if (takings.Day == day) return takings;
            takings.Day = day;
            takings.Earned = 0;
            return takings;
        }

        static bool HasNoMoreGuests(Player player, Core.Service service) => TakingsOf(player).Earned >= Core.Fares.GuestLimit(service);

        static void AddTakings(Player player, int amount) => TakingsOf(player).Earned += amount;

        const string NoMoreGuests = "Tu as fait ta recette : plus de clients du jeu avant minuit";

        static void TellNoMoreGuests(Player player)
        {
            GuestTakings takings = TakingsOf(player);
            if (takings.ToldDay == takings.Day) return;
            takings.ToldDay = takings.Day;
            player.Notify(NoMoreGuests + ", heure du jeu. Les autres joueurs peuvent toujours t'appeler.");
        }
    }
}
