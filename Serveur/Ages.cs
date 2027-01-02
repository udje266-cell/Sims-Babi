using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Ce que l'âge permet : sortir de chez soi, écrire librement, parler. La date de naissance déclarée suffit (décision du créateur) :
    /// elle choisit la ville, et seule la ville des jeunes est stricte. Aucun refus ne dit que c'est une question d'âge.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Tant que la question sur la naissance attend, le joueur reste seul chez lui.</summary>
        public bool AsksAgeFirst { get; set; }

        /// <summary>Un âge non vérifié n'écrit que des textes tout faits, et ne parle pas. Vrai dans la ville des jeunes.</summary>
        public bool IsStrict { get; set; }

        /// <summary>Essais privés seulement : tout compte écrit et parle comme s'il était vérifié. Il reste dans sa ville.</summary>
        public bool IsTrial { get; set; }

        /// <summary>Ce qui se fait seul chez soi, et ce qui protège le joueur : ouvert avant la réponse.</summary>
        static readonly HashSet<ActionKind> AloneAtHome = new HashSet<ActionKind>
        {
            ActionKind.TellBirth, ActionKind.RemoveFriend, ActionKind.Block, ActionKind.Unblock, ActionKind.Report, ActionKind.EndFlat, ActionKind.HangUp,
            ActionKind.MoveHome, ActionKind.TakeJob, ActionKind.QuitJob, ActionKind.DoActivity, ActionKind.Enroll, ActionKind.QuitStudy, ActionKind.AnswerLesson, ActionKind.StayWithFamily,
            ActionKind.BuyFurniture, ActionKind.SellFurniture, ActionKind.UseFurniture, ActionKind.EditHome, ActionKind.UndoEdit, ActionKind.RedoEdit,
            ActionKind.WalkHome, ActionKind.CancelOrders, ActionKind.EndWorkDay, ActionKind.BuyGas, ActionKind.PayDebt, ActionKind.PayBill, ActionKind.AnswerEvent, ActionKind.GoHome,
            ActionKind.DropWish, ActionKind.ChooseTraits, ActionKind.SetAutonomy, ActionKind.ChooseDream, ActionKind.TakePerk, ActionKind.ReadNews,
            ActionKind.SayToNeighbour, ActionKind.PayHospital, ActionKind.LeaveHospital, ActionKind.PayBail, ActionKind.DoInPrison,
            ActionKind.OrderOnline, ActionKind.TakeParcel, ActionKind.StoreParcel, ActionKind.UseGood, ActionKind.UnpackBag, ActionKind.Wear, ActionKind.WashDishes, ActionKind.CancelOrder, ActionKind.EatPlate, ActionKind.ClearTable, ActionKind.WashPlate, ActionKind.AskChore, ActionKind.CareForChild,
            ActionKind.StartCooking, ActionKind.SwitchScreen, ActionKind.FinishCooking, ActionKind.StartRepair, ActionKind.FinishRepair, ActionKind.CallTechnician,
            ActionKind.PlantCrop, ActionKind.WaterGarden, ActionKind.Harvest, ActionKind.EndStay, ActionKind.SetPrivacy, ActionKind.SetFindable,
            ActionKind.StartWork, ActionKind.DropWork, ActionKind.AskTownTalk
        };

        /// <summary>Pas encore de réponse, ou sur le point de changer de ville : personne ne le rencontre.</summary>
        bool StaysHome(Account account) => AsksAgeFirst && !account.HasToldBirth || MustMove(account);

        /// <summary>Vrai si l'action est refusée, après l'avoir dit.</summary>
        bool IsHeldAtHome(Player player, ActionKind kind)
        {
            if (AloneAtHome.Contains(kind) || !StaysHome(player.Account)) return false;
            player.Notify(player.Account.HasToldBirth ? "Un instant, ta ville se prépare." : "Réponds d'abord à la question sur ta date de naissance.");
            return true;
        }

        bool IsTrusted(Account account) => !IsStrict || IsTrial || account.Age != AgeState.Unverified;
        bool MayWrite(Account account) => IsTrusted(account);
        bool MaySpeak(Account account) => IsTrusted(account);

        /// <summary>À appeler partout où un texte tapé part vers quelqu'un, avec le texte tel qu'il est arrivé.</summary>
        bool MaySay(Player player, string text)
        {
            if (MayWrite(player.Account) || SetTexts.IsSet(text)) return true;
            player.Notify("Choisis un texte de la liste.");
            return false;
        }

        void SendTown(Player player) => player.Send(new PacketWriter(ServerMessage.Town).Add((byte)Town)
            .Add((byte)(MayWrite(player.Account) ? 1 : 0)).Add((byte)(MaySpeak(player.Account) ? 1 : 0)));

        /// <summary>
        /// Pour le serveur seulement : aucune action d'un joueur n'y mène. Le changement vaut tout de suite, même en pleine conversation.
        /// Unverified retire la vérification et garde la réponse du joueur.
        /// </summary>
        /// <param name="source">« google », « service » ou « essai ».</param>
        /// <returns>Faux si ce compte n'est pas dans cette ville, ou s'il est en train d'en changer.</returns>
        public bool SetAge(string accountId, AgeState state, string source)
        {
            Account account = store.Find(accountId);
            if (account == null || account.Step != MoveStep.None) return false;
            account.Age = state;
            account.AgeSource = state == AgeState.Unverified ? "" : source;
            if (state != AgeState.Unverified)
            {
                account.IsAdult = state == AgeState.Adult;
                account.HasToldBirth = true;
            }
            List(account);
            Save(account);
            if (MustMove(account))
            {
                Begin(account);
                return true;
            }
            if (!players.TryGetValue(accountId, out Player player)) return true;
            if (MayLove(account)) account.World.Love.Open();
            else account.World.Love.Close();
            SendTown(player);
            SendAskBirth(player);
            SendCard(player);
            SyncVoice(player);
            TellFriends(player);
            SendLife(player);
            return true;
        }
    }
}
