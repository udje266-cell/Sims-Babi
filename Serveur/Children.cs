using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les enfants du jeu. Les règles sont dans Family ; ici, qui a le droit de demander quoi.
    /// Un bébé et une adoption demandent un compte adulte : pour un autre joueur, la demande est ignorée sans un mot.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Vrai si l'action concerne les enfants ; elle est alors appliquée ou refusée.</summary>
        bool ApplyFamily(Player player, ClientAction action)
        {
            Family family = player.Account.World.Family;
            // Un enfant se trouve par sa place dans cette famille-ci : ni voisin, ni joueur.
            Child child = family.Find(action.Text);
            bool isAtHome = player.Host == null && player.Instance == null;
            switch (action.Kind)
            {
                case ActionKind.PlanBaby:
                    if (player.Account.IsAdult) family.PlanBaby();
                    return true;
                case ActionKind.AdoptChild:
                    if (player.Account.IsAdult && (action.Value == (int)ChildStage.Baby || action.Value == (int)ChildStage.Child)) family.Adopt((ChildStage)action.Value);
                    return true;
                case ActionKind.OfferCousin: family.OfferCousin(); return true;
                case ActionKind.TakeCousinHome: family.TakeCousinHome(child); return true;
                case ActionKind.NameChild: NameChild(player, action.Text); return true;
                case ActionKind.CareForChild:
                    if (isAtHome && child != null) family.Care(CareAct.All.ElementAtOrDefault(action.Value), child);
                    return true;
                case ActionKind.ChooseSchool:
                    if (action.Value == 0 || action.Value == 1) family.ChooseSchool(child, action.Value == 1);
                    return true;
                default: return false;
            }
        }

        /// <summary>Même filtre que pour le prénom d'un joueur. Refusé, le prénom reste à choisir.</summary>
        void NameChild(Player player, string text)
        {
            int space = text.IndexOf(' ');
            Child child = space > 0 ? player.Account.World.Family.Find(text[..space]) : null;
            if (child == null || child.IsNamed) return;
            string name = filter.Clean(text[(space + 1)..]).Trim();
            if (name.Length > Protocol.MaxNameLength) name = name[..Protocol.MaxNameLength].Trim();
            // Des lettres, et rien d'autre qu'un trait d'union, une apostrophe ou une espace.
            bool isName = name.Any(char.IsLetter) && name.All(letter => char.IsLetter(letter) || letter == '-' || letter == '\'' || letter == '’' || letter == ' ');
            // Coupé en morceaux, un mot interdit ne passe pas non plus.
            if (!isName || filter.IsForbidden(name)) player.Notify("Ce prénom n'est pas possible. Essaie un autre.");
            else player.Account.World.Family.Name(child, name);
        }
    }
}
