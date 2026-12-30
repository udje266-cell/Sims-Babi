using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>La mairie : maire élu par les habitants, taxe, budget public et travaux. Règles dans Core/Online/Civic.cs.</summary>
    public sealed partial class GameServer
    {
        /// <summary>Traite une demande faite à la mairie. Faux si l'action continue son chemin.</summary>
        bool ApplyCivic(Player player, ClientAction action) => false;

        /// <summary>À chaque passage de la boucle : élections, fin des travaux, subvention du jour.</summary>
        void TickCivic(long now) { }

        /// <summary>Quand une partie s'ouvre : branche sa taxe sur les mairies.</summary>
        void ListenCivic(Account account) { }
    }
}
