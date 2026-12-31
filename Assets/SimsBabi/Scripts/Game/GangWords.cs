using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Ce que le téléphone, la planque et la rue disent du groupe avec les mêmes mots.</summary>
    internal static class GangWords
    {
        /// <summary>De quoi se présenter devant la planque : trois mètres de la porte, comme au poste.</summary>
        public const float NearMeters = 3f;

        /// <summary>Un mois de jeu en jours réels.</summary>
        public const string RentLength = "4 jours réels";

        const int SomeClues = 30;

        static readonly ActionKind[] Actions =
        {
            ActionKind.FoundGang, ActionKind.InviteToGang, ActionKind.KickFromGang, ActionKind.AnswerGang, ActionKind.LeaveGang, ActionKind.RentHideout, ActionKind.MoveGangCash, ActionKind.StartHeist
        };

        public static bool HasGang(OnlineClient client) => client.MyGang.Id.Length > 0;
        public static bool HasHideout(OnlineClient client) => HasGang(client) && client.MyGang.RentUntil > client.Now;
        public static bool IsChief(OnlineClient client) => client.MyGang.Find(client.PlayerId)?.Rank == GangRank.Chief;

        /// <summary>Les groupes n'existent pas dans la ville des jeunes : rien n'en parle.</summary>
        public static bool IsOpen(OnlineClient client) => client.World != null && client.World.Law.IsOpen && client.Town != Town.Youth;

        /// <summary>Une demande est partie : ses boutons attendent la réponse.</summary>
        public static bool IsBusy(OnlineClient client)
        {
            foreach (ActionKind one in Actions)
                if (client.IsWaitingFor(one)) return true;
            return false;
        }

        /// <summary>Un geste, puis l'état qui en résulte.</summary>
        public static void Do(OnlineClient client, ActionKind action, string text = "", int value = 0)
        {
            if (IsBusy(client)) return;
            client.Do(action, text, value);
            client.Do(ActionKind.AskGang);
        }

        /// <summary>0 : la police sait peu ; 1 : elle commence à comprendre ; 2 : elle est tout près.</summary>
        static int Heat(Gang gang) => gang.Clues >= Gang.WarrantClues || gang.Reports >= Gang.ReportsNeeded - 1 ? 2 : gang.Clues >= SomeClues || gang.Reports > 0 ? 1 : 0;

        public static string HeatText(Gang gang)
        {
            int heat = Heat(gang);
            return heat == 2 ? "La police est tout près" : heat == 1 ? "La police commence à comprendre" : "La police sait peu";
        }

        public static Color HeatColor(Gang gang)
        {
            int heat = Heat(gang);
            return heat == 2 ? Ui.Warning : heat == 1 ? PhoneScreen.AmberText : Ui.Muted;
        }

        /// <summary>Dans une vraie rue : on ne loue pas une planque dans un magasin ni dans un commissariat.</summary>
        public static bool CanRentHere(OnlineClient client) => client.IsInStreet && !client.IsVisiting && Abidjan.City.FindPlace(client.StreetCommuneId) != null;

        /// <summary>Deux images nommées par le contrat n'existent pas encore : une voisine les remplace.</summary>
        public static string IconOf(GangJob job) => job.Icon == "habits" ? "vetement" : job.Icon == "essence" ? "gaz" : job.Icon;

        /// <summary>Où se fait ce coup.</summary>
        public static string PlaceOf(OnlineClient client, GangJob job) => RouteTo.NameOf(client, job.CommuneId ?? client.MyGang.CommuneId);

        /// <summary>Les membres qui peuvent venir maintenant.</summary>
        public static int ReadyCount(Gang gang) => gang.Members.FindAll(one => one.IsOnline && !one.IsJailed).Count;
    }
}
