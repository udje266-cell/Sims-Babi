using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Game
{
    /// <summary>Où mène le service en cours : le même endroit pour le repère de la rue et pour le GPS.</summary>
    public sealed class DutyGoal
    {
        readonly OnlineClient client;

        public DutyGoal(OnlineClient client) => this.client = client;

        /// <param name="communeId">La rue où il faut aller ; si c'est une autre, place ne vaut que là-bas.</param>
        public bool TryFind(out string communeId, out MapPoint place)
        {
            DutyState duty = client.MyDuty;
            string here = client.StreetCommuneId;
            communeId = here;
            place = default;
            if (!duty.IsOn || !client.IsInStreet) return false;
            HelpCall call = duty.Call;
            if (call == null) return duty.EscortId.Length > 0 && TryStation(here, out place);
            switch (call.Step)
            {
                case HelpStep.Going when Duty.Of(call.Kind) == DutyKind.Law: return TryDesk(ref communeId, out place);
                case HelpStep.Going:
                    communeId = call.CommuneId;
                    // Un joueur a pu bouger depuis son appel.
                    if (communeId == here && client.Players.TryGetValue(call.ClientId, out RemotePlayer person)) person.Walk.At(client.Now, out place, out _);
                    else place = call.Place;
                    return true;
                // Le malade ne bouge plus ; en ambulance ou en dépanneuse, c'est la sortie de la commune.
                case HelpStep.Carrying:
                case HelpStep.Driving:
                    place = call.Place;
                    return true;
                default: return false;
            }
        }

        public MapPoint MyPlace
        {
            get
            {
                if (client.MyCar != null) return client.MyCar.At(client.Now).Place;
                MapPoint place = default;
                client.Me?.Walk.At(client.Now, out place, out _);
                return place;
            }
        }

        /// <summary>La route vers l'hôpital ou le garage, un malade ou une voiture à bord ; sinon null.</summary>
        public RoadExit WayOut
        {
            get
            {
                HelpCall call = client.MyDuty.Call;
                if (!client.MyDuty.IsOn || !client.IsInStreet || call == null || call.Step != HelpStep.Driving) return null;
                RoadExit best = null;
                foreach (RoadExit exit in Roads.Of(client.StreetCommuneId).Exits)
                    if (best == null || StreetMap.Distance(exit.Place, call.Place) < StreetMap.Distance(best.Place, call.Place)) best = exit;
                return best;
            }
        }

        /// <summary>L'accueil d'un commissariat, n'importe lequel : on y est déjà, il y en a un dans cette rue, ou dans la commune de ce quartier.</summary>
        static bool TryDesk(ref string communeId, out MapPoint place)
        {
            place = default;
            if (!StreetMap.IsStation(communeId))
            {
                if (TryStation(communeId, out place)) return true;
                string parent = Area.ParentId(communeId);
                if (parent == communeId) return false;
                communeId = parent;
                return TryStation(parent, out place);
            }
            foreach (StreetPlace desk in StreetMap.Of(communeId).Places)
            {
                if (desk.Use != PlaceUse.Complain) continue;
                place = desk.Entrance;
                return true;
            }
            return false;
        }

        static bool TryStation(string communeId, out MapPoint door)
        {
            door = default;
            foreach (StreetPlace place in StreetMap.Of(communeId).Places)
            {
                if (place.Use != PlaceUse.EnterStation) continue;
                door = place.Entrance;
                return true;
            }
            return false;
        }
    }
}
