using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La colonne de droite de l'écran social : la fiche d'un joueur, ou son histoire à soi et les joueurs bloqués.</summary>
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
            Refresh(ref sideKey, isWritingStory && client.MayWrite ? "histoire" : $"{client.MayWrite} {section} {selectedId} {client.FriendsVersion} {client.FoundVersion} {client.DetailsVersion} {pending} {cancelId} {OutingsKey}", side,
                section == Section.Privacy ? BuildMine : section == Section.Outings && selectedId == null ? BuildOutingSide : (Action)BuildProfile);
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

            // Une histoire à lire : le visage rapetisse pour lui laisser la place.
            bool hasStory = card.Story.Length > 0;
            float face = hasStory ? 112f : 212f, y = hasStory ? 18f : 34f;
            var place = new Rect((sideWidth - face) / 2f, y, face, face);
            faces.Show(side, place, id, card.Look, 320, true);
            // Entre amis adultes seulement ; de loin aussi, pour pouvoir rompre sans se revoir.
            if (OnTogether != null && pending == Pending.None && client.MayCourt(id)) Ui.Button(side, new Rect(Pad, 24f, Ui.Touch, Ui.Touch), null, Ui.Card, () =>
            {
                Close();
                OnTogether(id, card.Name);
            }, Ui.Body, "coeur");
            y += face + (hasStory ? 4f : 14f);
            void Line(float height, string words, int size, Color? color = null)
            {
                Ui.Fit(Ui.Label(side, new Rect(Pad, y, inside, height), words, size, color, TextAnchor.MiddleCenter));
                y += height;
            }
            Line(hasStory ? 48f : 56f, card.Name, 40);
            Line(hasStory ? 36f : 42f, Protocol.CodePrefix + card.Code, Ui.Small, Ui.Muted);
            // La liste d'amis est plus fraîche que la fiche.
            Friend friend = client.FindFriend(id);
            bool isFriend = IsFriend(friend);
            FriendState state = isFriend ? friend.State : card.State;
            if (state != FriendState.Hidden)
            {
                string at = client.DetailOf(id)?.Place ?? card.Place;
                Line(hasStory ? 36f : 44f, isFriend && friend.IsHere && at.Length > 0 ? $"{StateLabel(state)}, {at}" : StateLabel(state), Ui.Small);
                AddDot(side, new Rect(place.x, place.y, face - 14f, face - 8f), state, 30f);
            }
            if (isFriend && card.PersonaId.Length > 0)
            {
                string job = card.JobId.Length > 0 ? Job.Find(card.JobId)?.Name : null;
                Line(hasStory ? 36f : 40f, Persona.Find(card.PersonaId).Name + (job != null ? $", {job}" : ""), Ui.Small, Ui.Muted);
            }

            // Du bas vers le haut : ce qui éloigne, puis ce qui rapproche.
            const float step = Ui.Touch + 10f, gap = 10f;
            float half = (inside - gap) / 2f, low = Height - Pad - Ui.Touch, middle = low - step, high = middle - step;
            void Act(float top, int part, int parts, string label, Color color, string icon, Action onClick, int size = Ui.Body)
            {
                float each = (inside - (parts - 1) * gap) / parts;
                Ui.Button(side, new Rect(Pad + part * (each + gap), top, each, Ui.Touch), label, color, onClick, size, icon);
            }
            // L'histoire s'arrête au premier bouton ou texte du bas, qui dépend de ce que l'on est l'un pour l'autre.
            if (hasStory) ShowStory(card.Story, y + 8f, (pending != Pending.None || isFriend ? high : card.IsAsked ? high - 40f : middle) - 12f);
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

        /// <summary>Le texte d'une histoire entre ces deux hauteurs ; il défile s'il est trop long.</summary>
        void ShowStory(string story, float top, float bottom)
        {
            float inside = sideWidth - 2f * Pad;
            Image box = Ui.Box(side, new Rect(Pad, top, inside, bottom - top), Ui.Card);
            RectTransform sheet = Ui.Scroll(box.transform, new Rect(18f, 10f, inside - 36f, bottom - top - 20f), new Vector2(inside - 36f, 100f));
            Text text = Ui.Label(sheet, new Rect(0f, 0f, inside - 36f, 100f), story, Ui.Small, null, TextAnchor.UpperLeft);
            float tall = text.preferredHeight + 4f;
            text.rectTransform.sizeDelta = sheet.sizeDelta = new Vector2(inside - 36f, tall);
        }

        // ---------------------------------------------------------------- Son histoire, et les joueurs bloqués

        /// <summary>Son histoire, en train d'être écrite ; gardée si le serveur la refuse, pour la corriger.</summary>
        string storyDraft, storyBefore;
        bool isWritingStory;

        void BuildMine()
        {
            AddRule();
            float inside = sideWidth - 2f * Pad;
            Ui.Fit(Ui.Label(side, new Rect(Pad, 28f, inside - Ui.Touch, 60f), "Mon histoire", Ui.Heading));
            if (!client.MayWrite) isWritingStory = false;
            if (isWritingStory)
            {
                WriteStory(inside);
                return;
            }
            bool hasStory = client.MyStory.Length > 0;
            if (hasStory) ShowStory(client.MyStory, 108f, 318f);
            else if (!client.MayWrite) Ui.Label(side, new Rect(Pad, 120f, inside, 190f), "Ton personnage n'a pas d'histoire pour l'instant.", Ui.Body, Ui.Muted, TextAnchor.UpperLeft);
            else Ui.Label(side, new Rect(Pad, 120f, inside, 190f), "D'où vient ton personnage ? Que cherche-t-il ? Les autres le liront sur ta fiche.", Ui.Body, Ui.Muted, TextAnchor.UpperLeft);
            if (client.MayWrite) Ui.Button(side, new Rect(Pad, 330f, inside, Ui.Touch), hasStory ? "Modifier" : "Écrire", hasStory ? Ui.Card : Ui.Accent, () =>
            {
                if (storyDraft == null || storyBefore != client.MyStory) storyDraft = client.MyStory;
                storyBefore = client.MyStory;
                isWritingStory = true;
            }, Ui.Body, "crayon");
            BuildBlocked(inside, 442f);
        }

        void WriteStory(float inside)
        {
            Image field = Ui.Box(side, new Rect(Pad, 108f, inside, 330f), Ui.Card);
            field.raycastTarget = true;
            var place = new Rect(20f, 16f, inside - 40f, 298f);
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, place, "", Ui.Small, null, TextAnchor.UpperLeft);
            input.placeholder = Ui.Label(field.transform, place, "Koffi vient de Bouaké. Il rêve d'ouvrir son maquis…", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            input.lineType = InputField.LineType.MultiLineSubmit;
            input.customCaretColor = true;
            input.caretColor = Daylight.Ink;
            input.characterLimit = Protocol.MaxStoryLength;
            input.text = storyDraft;
            Text count = Ui.Label(side, new Rect(Pad, 442f, inside - 4f, 40f), "", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            void Count() => count.text = $"{storyDraft.Length} / {Protocol.MaxStoryLength}";
            Count();
            input.onValueChanged.AddListener(text =>
            {
                storyDraft = text;
                Count();
            });
            Ui.Label(side, new Rect(Pad, 480f, inside, 96f), "Parle du personnage, jamais de toi : ni ton vrai nom, ni ton adresse.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(side, new Rect(Pad, Height - Pad - 2f * Ui.Touch - 10f, inside, Ui.Touch), "Enregistrer", Ui.Accent, () =>
            {
                storyDraft = storyDraft.Trim();
                if (storyDraft != client.MyStory) client.Do(ActionKind.SetStory, storyDraft);
                isWritingStory = false;
            }, Ui.Body, "ok");
            Ui.Button(side, new Rect(Pad, Height - Pad - Ui.Touch, inside, Ui.Touch), "Annuler", Ui.Card, () =>
            {
                storyDraft = null;
                isWritingStory = false;
            });
        }

        void BuildBlocked(float inside, float top)
        {
            Ui.Label(side, new Rect(Pad, top, inside, 60f), "Bloqués", Ui.Heading);
            if (client.BlockedPlayers.Count == 0)
            {
                Ui.Label(side, new Rect(Pad, top + 76f, inside, 80f), "Tu n'as bloqué personne.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            RectTransform people = Ui.Scroll(side, new Rect(Pad, top + 68f, inside, Height - top - 84f), new Vector2(inside, client.BlockedPlayers.Count * 112f));
            for (int i = 0; i < client.BlockedPlayers.Count; i++)
            {
                Friend other = client.BlockedPlayers[i];
                Ui.Fit(Ui.Label(people, new Rect(4f, i * 112f, inside - 196f, 104f), other.Name, Ui.Body));
                Ui.Button(people, new Rect(inside - 182f, i * 112f + 6f, 182f, Ui.Touch), "Débloquer", Ui.Card, () => client.Do(ActionKind.Unblock, other.Id), Ui.Small);
            }
        }
    }
}
