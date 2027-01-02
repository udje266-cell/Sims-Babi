using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// L'avocat en service écrit un contrat entre deux joueurs à côté de lui : qui propose, qui signe, les termes et ses honoraires.
    /// Les deux lisent puis signent de leur côté ; il n'est payé qu'ensuite, par celui qui propose.
    /// </summary>
    public sealed partial class PaperPanel
    {
        const int FeeStep = 5000;
        static readonly int[] DraftedLoans = { 50000, 100000, 250000, 500000, 1000000, 2000000 };

        /// <summary>Celui qui propose, puis l'autre.</summary>
        string fromId = "", fromName = "", toId = "", toName = "";
        int fee = 2 * FeeStep;
        bool isWriting;

        /// <summary>À part de « draft » : un contrat à soi commencé ne se mélange pas avec celui des autres.</summary>
        Deal lawDraft = new Deal { Length = 1 };

        bool IsLawyer => client.MyDuty.IsOn && client.MyDuty.Kind == DutyKind.Law;
        bool IsDrafting => section == Section.Draft;

        /// <summary>Le contrat que remplit le formulaire ouvert.</summary>
        Deal Form
        {
            get => IsDrafting ? lawDraft : draft;
            set
            {
                if (IsDrafting) lawDraft = value;
                else draft = value;
            }
        }

        /// <summary>L'avocat en service, devant deux joueurs.</summary>
        public void OpenDraft()
        {
            if (!IsLawyer) return;
            targetId = targetName = "";
            Appear(Section.Draft);
        }

        const int RealDay = GameClock.DaysPerRealDay;

        /// <summary>Durées proposées : un à quatorze jours de jeu, puis un, deux, trois jours réels, jusqu'au mois.</summary>
        static int DaysAt(int rank) => rank <= Deal.MaxDays ? rank : (rank - Deal.MaxDays) * RealDay;
        static int RankOf(int days) => days <= Deal.MaxDays ? days : Deal.MaxDays + days / RealDay;

        void TickDraft()
        {
            List<RemotePlayer> people = PhoneScreen.PeopleNear(client);
            string near = "";
            foreach (RemotePlayer one in people) near += one.Id + " ";
            string pair = $"{isWriting} {fromId} {toId}";
            // Pendant qu'on écrit les termes, un passant ne doit pas refermer le clavier.
            Refresh(ref bodyKey, isWriting ? $"{client.MayWrite} {pair} {lawDraft.Kind}" : $"{pair} {near}", body, isWriting ? BuildDealForm : (Action)(() => BuildPair(people)));
            Refresh(ref sideKey, $"{pair} {near} {lawDraft.Encode()} {fee} {IsBusy}", side, isWriting ? (Action)(() => BuildDraftSide(people)) : BuildPairSide);
        }

        void BuildPair(List<RemotePlayer> people)
        {
            Head("Un contrat entre qui ?");
            if (people.Count < 2 && fromId.Length == 0)
            {
                Say(body, BodyInside, "Il faut deux joueurs juste à côté de toi.");
                return;
            }
            OpenList(people.Count * RowStep);
            for (int i = 0; i < people.Count; i++)
            {
                string id = people[i].Id, name = people[i].Name;
                bool isFrom = id == fromId, isTo = id == toId;
                AddRow(i * RowStep, isFrom || isTo ? "ok" : "groupe", name, isFrom ? "Propose" : isTo ? "Reçoit" : "À côté de toi", isFrom || isTo ? Ui.Accent : Ui.Muted, isFrom || isTo, () => PickParty(id, name));
            }
        }

        /// <summary>Le premier touché propose, le deuxième reçoit ; retoucher quelqu'un l'enlève.</summary>
        void PickParty(string id, string name)
        {
            if (id == fromId) fromId = fromName = "";
            else if (id == toId) toId = toName = "";
            else if (fromId.Length == 0) (fromId, fromName) = (id, name);
            else (toId, toName) = (id, name);
        }

        void BuildPairSide()
        {
            SideHead("Contrat d'avocat", "Les deux joueurs");
            bool isReady = fromId.Length > 0 && toId.Length > 0;
            string first = Protocol.FirstName(fromName), second = Protocol.FirstName(toName);
            SideText(isReady ? $"{first} propose : il emploie {second}, lui prête de l'argent ou lui loue sa voiture.\n\n{first} paie aussi tes honoraires."
                : fromId.Length == 0 ? "Touche celui qui emploie, qui prête ou qui loue sa voiture." : "Touche l'autre joueur.", 156f, Low - Step - 16f);
            if (!isReady) return;
            SideButton(1, "Inverser", Ui.Card, () => (fromId, fromName, toId, toName) = (toId, toName, fromId, fromName));
            SideButton(0, "Continuer", Ui.Accent, () => isWriting = true);
        }

        void BuildDraftSide(List<RemotePlayer> people)
        {
            string first = Protocol.FirstName(fromName), second = Protocol.FirstName(toName);
            SideHead($"{first} et {second}", DealNames[(int)lawDraft.Kind]);
            var deal = new Deal
            {
                Kind = lawDraft.Kind, FromId = fromId, FromName = fromName, ToId = toId, ToName = toName, Amount = lawDraft.Amount, Length = lawDraft.Length,
                Interest = lawDraft.Kind == DealKind.Loan ? lawDraft.Interest : 0, Task = lawDraft.Kind == DealKind.Work ? lawDraft.Task.Trim() : "",
                // Les limites d'un contrat d'avocat dépendent de ce nom.
                LawyerName = client.World.Player.Name, Fee = fee,
            };
            string refusal = deal.Refusal(), gone = !people.Exists(one => one.Id == fromId) ? first : !people.Exists(one => one.Id == toId) ? second : "";
            string problem = refusal.Length > 0 ? refusal : deal.Kind == DealKind.Work && deal.Task.Length == 0 ? client.MayWrite ? "Écris la tâche à faire." : "Choisis la tâche à faire."
                : gone.Length > 0 ? $"{gone} n'est plus à côté de toi." : "";
            const float room = 76f;
            SideText(refusal.Length > 0 ? "Remplis le contrat : le résumé s'écrit ici." : $"{PlainTerms(deal)}\n\nTes honoraires : {Ui.Money(fee)}, payés par {first} quand les deux ont signé.", 156f, problem.Length > 0 ? Low - Step - room - 24f : Low - Step - 16f);
            if (problem.Length > 0) Ui.Label(side, new Rect(Pad, Low - Step - room - 8f, SideInside, room), problem, Ui.Small, Ui.Warning, TextAnchor.MiddleCenter);
            SideButton(1, "Changer de joueurs", Ui.Card, () => isWriting = false);
            SideButton(0, IsBusy ? "Envoi…" : "Faire signer", problem.Length > 0 ? Ui.Disabled : Ui.Accent, problem.Length > 0 ? (Action)null : () => Ask(ActionKind.DraftDeal, $"{fromId}|{deal.Encode()}", fee));
        }

        /// <summary>Le contrat vu de l'extérieur, avec les deux noms.</summary>
        static string PlainTerms(Deal deal)
        {
            string first = Protocol.FirstName(deal.FromName), second = Protocol.FirstName(deal.ToName), sum = Ui.Money(deal.Amount), total = $"En tout : {Ui.Money(deal.Total)}";
            string days = deal.Length == 1 ? "pendant un jour de jeu" : $"pendant {deal.Length} jours de jeu";
            if (deal.Kind == DealKind.Work) return $"{first} paie {sum} par jour à {second}, {days}.\n\nTâche : {deal.Task}\n\n{total}.";
            if (deal.Kind == DealKind.CarRent) return $"{first} loue sa voiture à {second}, {days}.\n\n{second} paie {sum} par jour.\n\n{total}.";
            string part = Ui.Money(deal.Due(0)), last = Ui.Money(deal.Due(deal.Length - 1));
            string back = deal.Length == 1 ? $"{second} rend {part} au bout d'un mois de jeu." : $"{second} rend {part} par mois, pendant {deal.Length} mois" + (part == last ? "." : $" ; le dernier mois, {last}.");
            return $"{first} prête {sum} à {second}.\n\n{back}\n\n{total}.";
        }

        /// <summary>Qui l'a écrit et qui le paie, lu avant de signer. Vide sans avocat.</summary>
        string LawyerWords(Deal deal)
        {
            if (!deal.IsDrafted) return "";
            string payer = deal.FromId == client.PlayerId ? "payés par toi" : $"payés par {Protocol.FirstName(deal.FromName)}";
            return $"Écrit par maître {deal.LawyerName}. Honoraires : {Ui.Money(deal.Fee)}, {payer} quand vous avez signé tous les deux.\n\n";
        }
    }
}
