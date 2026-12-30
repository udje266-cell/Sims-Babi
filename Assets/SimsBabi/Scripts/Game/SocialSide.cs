using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La colonne de droite de l'écran social : la fiche d'un joueur, ou les joueurs bloqués.</summary>
    public sealed partial class SocialScreen
    {
        /// <summary>Ce que l'on s'apprête à faire : retirer et bloquer demandent un deuxième appui, signaler un motif.</summary>
        enum Pending { None, Remove, Block, Report }

        Pending pending;
        string selectedId, selectedName = "";
        bool wasFriend;

        void Select(string id, string name)
        {
            selectedId = id;
            selectedName = name;
            wasFriend = IsFriend(client.FindFriend(id));
            pending = Pending.None;
            cancelId = null;
            client.Do(ActionKind.SeePlayer, id);
        }

        static bool IsFriend(Friend friend) => friend != null && friend.State != FriendState.AskedMe;

        void TickSide()
        {
            // Devenu ami, ou retiré, pendant que sa fiche est ouverte : le serveur n'en montre plus la même chose.
            if (selectedId != null && wasFriend != IsFriend(client.FindFriend(selectedId)))
            {
                wasFriend = !wasFriend;
                client.Do(ActionKind.SeePlayer, selectedId);
            }
            Refresh(ref sideKey, $"{section} {selectedId} {client.FriendsVersion} {client.FoundVersion} {client.DetailsVersion} {pending} {cancelId} {OutingsKey}", side,
                section == Section.Privacy ? BuildBlocked : section == Section.Outings && selectedId == null ? BuildOutingSide : (Action)BuildProfile);
        }

        void AddRule() => AddLine(side, new Rect(0f, 0f, 2f, Height));

        void SayAside(string words) =>
            Ui.Label(side, new Rect(30f, 300f, sideWidth - 60f, 200f), words, Ui.Body, Ui.Muted, TextAnchor.UpperCenter);

        // ---------------------------------------------------------------- Fiche

        void BuildProfile()
        {
            AddRule();
            string id = selectedId;
            if (id == null)
            {
                SayAside(section == Section.Friends && Sorted().Count == 0 ? "" : "Touche quelqu'un pour voir sa fiche.");
                return;
            }
            float inside = sideWidth - 2f * Pad;
            if (pending == Pending.Report)
            {
                Ui.Fit(Ui.Label(side, new Rect(Pad, 28f, inside - Ui.Touch, 80f), $"Signaler {selectedName}", Ui.Heading));
                for (int i = 0; i < StreetHud.ReportReasons.Length; i++)
                {
                    int reason = i;
                    Ui.Button(side, new Rect(Pad, 136f + i * 104f, inside, Ui.Touch), StreetHud.ReportReasons[i], Ui.Card, () =>
                    {
                        client.Do(ActionKind.Report, id, reason);
                        pending = Pending.None;
                    });
                }
                Ui.Button(side, new Rect(Pad, Height - Pad - Ui.Touch, inside, Ui.Touch), "Retour", Ui.Card, () => pending = Pending.None, Ui.Body, "precedent");
                return;
            }
            PlayerCard card = client.Profile;
            if (card.Id != id || card.Status != ProfileState.Shown)
            {
                SayAside(card.Id != id ? "…" : card.Status == ProfileState.TooMany ? "Beaucoup de fiches d'un coup.\nAttends une minute." : "Ce joueur est introuvable.");
                return;
            }

            const float face = 212f;
            var place = new Rect((sideWidth - face) / 2f, 34f, face, face);
            faces.Show(side, place, id, card.Look, 320, true);
            void Line(float y, float height, string words, int size, Color? color = null) =>
                Ui.Fit(Ui.Label(side, new Rect(Pad, y, inside, height), words, size, color, TextAnchor.MiddleCenter));
            Line(260f, 56f, card.Name, 40);
            Line(314f, 38f, Protocol.CodePrefix + card.Code, Ui.Small, Ui.Muted);
            // La liste d'amis est plus fraîche que la fiche.
            Friend friend = client.FindFriend(id);
            bool isFriend = IsFriend(friend);
            FriendState state = isFriend ? friend.State : card.State;
            if (state != FriendState.Hidden)
            {
                string at = client.DetailOf(id)?.Place ?? card.Place;
                Line(358f, 42f, isFriend && friend.IsHere && at.Length > 0 ? $"{StateLabel(state)}, {at}" : StateLabel(state), Ui.Small);
                AddDot(side, new Rect(place.x, place.y, face - 14f, face - 8f), state, 30f);
            }
            if (isFriend && card.PersonaId.Length > 0)
            {
                string job = card.JobId.Length > 0 ? Job.Find(card.JobId)?.Name : null;
                Line(402f, 40f, Persona.Find(card.PersonaId).Name + (job != null ? $", {job}" : ""), Ui.Small, Ui.Muted);
            }

            // Du bas vers le haut : ce qui éloigne, puis ce qui rapproche.
            const float step = Ui.Touch + 10f, gap = 10f;
            float half = (inside - gap) / 2f, low = Height - Pad - Ui.Touch, middle = low - step, high = middle - step;
            void Act(float y, int part, int parts, string label, Color color, string icon, Action onClick, int size = Ui.Body)
            {
                float each = (inside - (parts - 1) * gap) / parts;
                Ui.Button(side, new Rect(Pad + part * (each + gap), y, each, Ui.Touch), label, color, onClick, size, icon);
            }
            if (pending != Pending.None)
            {
                bool isBlock = pending == Pending.Block;
                Ui.Label(side, new Rect(Pad, high, inside, Ui.Touch), isBlock ? "Vous ne pourrez plus vous voir, vous écrire ni vous trouver." : $"{Protocol.FirstName(card.Name)} ne sera plus dans tes amis.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                Act(middle, 0, 1, isBlock ? "Oui, bloquer" : "Oui, retirer", Ui.Red, null, () =>
                {
                    client.Do(isBlock ? ActionKind.Block : ActionKind.RemoveFriend, id);
                    pending = Pending.None;
                    selectedId = null;
                    if (!isBlock || section != Section.Find) return;
                    // Il ne doit plus rester dans les résultats affichés.
                    typed = asked = "";
                    Show(Section.Find);
                });
                Act(low, 0, 1, "Non", Ui.Card, null, () => pending = Pending.None);
                return;
            }
            Act(low, 0, isFriend ? 3 : 2, "Signaler", Ui.Card, null, () => pending = Pending.Report, Ui.Small);
            Act(low, 1, isFriend ? 3 : 2, "Bloquer", Ui.Card, null, () => pending = Pending.Block, Ui.Small);
            if (isFriend)
            {
                Act(low, 2, 3, "Retirer", Ui.Card, null, () => pending = Pending.Remove, Ui.Small);
                bool canVisit = friend.IsHomeOpen;
                Act(middle, 0, canVisit ? 2 : 1, "Écrire", Ui.Card, "message", () =>
                {
                    Close();
                    OnWrite?.Invoke(friend);
                });
                if (canVisit) Act(middle, 1, 2, "Visiter", Ui.Card, "maison", () => Leave(ActionKind.Visit, id));
                if (greet != null && client.Players.ContainsKey(id)) Act(high, 0, 1, "Lui faire signe", Ui.Accent, "humeur", () =>
                {
                    Close();
                    greet(friend);
                });
                else if (friend.IsHere)
                {
                    // En prison ou hors ligne, on ne peut qu'attendre : un rendez-vous, plus bas.
                    if (friend.SharesPlace) Act(high, 0, 2, "Rejoindre", Ui.Accent, null, () => Leave(ActionKind.JoinFriend, id));
                    Act(high, friend.SharesPlace ? 1 : 0, friend.SharesPlace ? 2 : 1, "Inviter ici", friend.SharesPlace ? Ui.Card : Ui.Accent, null, () => client.Do(ActionKind.InviteFriend, id));
                }
                else Act(high, 0, 1, "Donner rendez-vous", Ui.Accent, "horloge", () => StartPlan(id));
                return;
            }
            if (friend != null)
            {
                Act(middle, 0, 2, "Refuser", Ui.Card, null, () => client.Do(ActionKind.RemoveFriend, id));
                Act(middle, 1, 2, "Accepter", Ui.Accent, null, () => Accept(id));
            }
            else if (card.IsAsked)
            {
                bool isSure = cancelId == id;
                Ui.Label(side, new Rect(Pad, middle - 50f, inside, 44f), "Demande envoyée", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                // Sans réponse depuis une semaine : on peut relancer.
                foreach (PlayerNote note in client.Sent)
                    if (note.Id == id && note.Flag) Act(high - 40f, 0, 1, "Relancer", Ui.Accent, null, () => client.Do(ActionKind.AskFriend, id));
                Act(middle, 0, 1, isSure ? "Oui, annuler" : "Annuler ma demande", isSure ? Ui.Red : Ui.Card, null, () => CancelRequest(id));
            }
            else if (!card.TakesRequests) Ui.Label(side, new Rect(Pad, middle, inside, Ui.Touch), "Ses demandes d'ami sont fermées pour l'instant.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            else Act(middle, 0, 1, "Demander en ami", Ui.Accent, "coeur", () => Ask(id));
        }

        /// <summary>On part retrouver quelqu'un : l'écran se ferme.</summary>
        void Leave(ActionKind kind, string id)
        {
            client.Do(kind, id);
            Close();
        }

        // ---------------------------------------------------------------- Joueurs bloqués

        void BuildBlocked()
        {
            AddRule();
            float inside = sideWidth - 2f * Pad;
            Ui.Label(side, new Rect(Pad, 28f, inside - Ui.Touch, 60f), "Bloqués", Ui.Heading);
            if (client.BlockedPlayers.Count == 0)
            {
                Ui.Label(side, new Rect(Pad, 150f, inside, 80f), "Tu n'as bloqué personne.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            RectTransform people = Ui.Scroll(side, new Rect(Pad, 120f, inside, Height - 136f), new Vector2(inside, client.BlockedPlayers.Count * 112f));
            for (int i = 0; i < client.BlockedPlayers.Count; i++)
            {
                Friend other = client.BlockedPlayers[i];
                Ui.Fit(Ui.Label(people, new Rect(4f, i * 112f, inside - 196f, 104f), other.Name, Ui.Body));
                Ui.Button(people, new Rect(inside - 182f, i * 112f + 6f, 182f, Ui.Touch), "Débloquer", Ui.Card, () => client.Do(ActionKind.Unblock, other.Id), Ui.Small);
            }
        }
    }
}
