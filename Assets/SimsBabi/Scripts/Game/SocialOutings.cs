using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La rubrique « Sorties » : qui attend le joueur, ses rendez-vous, et en proposer un.</summary>
    public sealed partial class SocialScreen
    {
        /// <summary>Le rendez-vous ouvert à droite ; et si l'on s'apprête à l'annuler.</summary>
        string meetupId;
        bool isCancelling;

        /// <summary>Le rendez-vous que l'on prépare.</summary>
        bool isPlanning;
        string planCommune = "", planPlace = "";
        int planDelay = Meetup.Delays[0];
        readonly HashSet<string> planGuests = new HashSet<string>();

        bool HasOuting
        {
            get
            {
                if (client.Invites.Count > 0) return true;
                foreach (Meetup meetup in client.Meetups)
                    if (meetup.Mine == MeetupAnswer.Waiting) return true;
                return false;
            }
        }

        int WaitingOutings => client.Invites.Count + client.Meetups.Count(meetup => meetup.Mine == MeetupAnswer.Waiting);

        /// <summary>Tout ce dont dépend l'affichage des sorties. Les « dans 12 min » avancent chaque minute.</summary>
        string OutingsKey => section != Section.Outings ? "" : $"{client.OutingsVersion} {client.Now / 60000} {meetupId} {isCancelling} {isPlanning} {planCommune} {planPlace} {planDelay} {string.Join(",", planGuests)}";

        string CommuneName(string id) => client.World?.City.Find(id)?.Name ?? "";

        /// <summary>« dans 25 min » ; les jours et les heures sont réels.</summary>
        internal static string In(long at, long now)
        {
            long minutes = (at - now + 59999) / 60000;
            return minutes <= 0 ? "maintenant" : minutes < 60 ? $"dans {minutes} min" : minutes % 60 == 0 ? $"dans {minutes / 60} h" : $"dans {minutes / 60} h {minutes % 60:00}";
        }

        /// <summary>L'heure à la montre du joueur, pas celle du jeu.</summary>
        internal static string WatchTime(long at, long now)
        {
            // L'horloge du serveur et celle du téléphone peuvent différer : on part de l'écart.
            DateTime time = DateTime.Now.AddMilliseconds(at - now);
            string hour = time.Minute == 0 ? $"{time.Hour} h" : $"{time.Hour} h {time.Minute:00}";
            return time.Date > DateTime.Now.Date ? $"demain à {hour}" : $"à {hour}";
        }

        /// <summary>Prépare un rendez-vous, avec cet ami déjà choisi.</summary>
        void StartPlan(string friendId = null)
        {
            Show(Section.Outings);
            isPlanning = true;
            meetupId = null;
            planGuests.Clear();
            if (friendId != null) planGuests.Add(friendId);
            string here = client.IsInStreet ? Area.ParentId(client.StreetCommuneId) : client.World.StreetId;
            planCommune = client.World.City.Find(here) != null ? here : client.World.City.Find(Area.ParentId(client.World.StreetId))?.Id ?? "yopougon";
            planPlace = "";
            list = null;
            BuildTop();
        }

        void StopPlan()
        {
            isPlanning = false;
            list = null;
            BuildTop();
        }

        /// <summary>Titre de la rubrique, et le bouton qui ouvre ou ferme la préparation.</summary>
        void BuildOutingsTop(float inside)
        {
            float button = isPlanning ? 176f : isCompact ? 220f : 330f;
            Ui.Fit(Ui.Label(top, new Rect(Pad + 4f, 28f, inside - button - 16f, Ui.Touch), isPlanning ? "Rendez-vous" : "Sorties", Ui.Heading));
            if (isPlanning) Ui.Button(top, new Rect(Pad + inside - button, 28f, button, Ui.Touch), "Annuler", Ui.Card, StopPlan);
            else Ui.Button(top, new Rect(Pad + inside - button, 28f, button, Ui.Touch), isCompact ? "Proposer" : "Donner rendez-vous", Ui.Accent, () => StartPlan());
        }

        // ---------------------------------------------------------------- Liste

        void BuildOutings()
        {
            if (isPlanning)
            {
                BuildPlan();
                return;
            }
            int invites = client.Invites.Count, meetups = client.Meetups.Count;
            if (invites + meetups == 0)
            {
                Say("Rien de prévu.\nInvite un ami depuis sa fiche,\nou propose un rendez-vous dans la ville.");
                return;
            }
            const float title = 48f;
            OpenList((invites > 0 ? title + invites * RowStep : 0f) + (meetups > 0 ? title + meetups * RowStep : 0f));
            float y = 0f, inside = listWidth - 2f * Pad, button = isCompact ? Ui.Touch : 176f, up = (RowHeight - Ui.Touch) / 2f;
            void Title(string words)
            {
                Ui.Label(list, new Rect(8f, y, inside - 16f, title - 4f), words, Ui.Small, Ui.Muted);
                y += title;
            }
            if (invites > 0) Title("Un ami t'attend");
            foreach (Invite invite in client.Invites)
            {
                Image row = AddPerson(y, invite.Id, invite.Look, invite.Name, isCompact ? invite.Place : $"{invite.Place}, encore {Math.Max(1, (invite.Until - client.Now + 59999) / 60000)} min", FriendState.Hidden, button + Ui.Touch + 24f, invite.Id == selectedId, () =>
                {
                    meetupId = null;
                    Select(invite.Id, invite.Name);
                });
                Ui.Button(row.transform, new Rect(inside - button - 14f, up, button, Ui.Touch), isCompact ? null : invite.IsAccepted ? "Taxi" : "J'y vais", Ui.Accent, () =>
                {
                    client.Do(ActionKind.AnswerInvite, invite.Id, (int)(invite.IsAccepted ? InviteAnswer.Taxi : InviteAnswer.Yes));
                    Close();
                }, Ui.Body, isCompact ? "ok" : null);
                Ui.Button(row.transform, new Rect(inside - button - Ui.Touch - 24f, up, Ui.Touch, Ui.Touch), null, Ui.Card, () => client.Do(ActionKind.AnswerInvite, invite.Id), Ui.Body, "fermer");
                y += RowStep;
            }
            if (meetups > 0) Title("Rendez-vous");
            foreach (Meetup meetup in client.Meetups)
            {
                string state = meetup.Mine == MeetupAnswer.Waiting ? isCompact ? "à répondre" : "à toi de répondre" : meetup.HostId == client.PlayerId ? Coming(meetup) : "tu y vas";
                AddPerson(y, meetup.HostId, meetup.HostLook, $"{meetup.Place}, {CommuneName(meetup.CommuneId)}", isCompact ? $"{Capital(In(meetup.At, client.Now))}, {state}" : $"{Capital(In(meetup.At, client.Now))} ({WatchTime(meetup.At, client.Now)}), {state}", FriendState.Hidden, 0f, meetup.Id == meetupId, () =>
                {
                    selectedId = null;
                    isCancelling = false;
                    meetupId = meetup.Id;
                });
                y += RowStep;
            }
        }

        static string Capital(string words) => char.ToUpper(words[0]) + words.Substring(1);

        string Coming(Meetup meetup)
        {
            int yes = meetup.Guests.Count(guest => guest.Answer == MeetupAnswer.Yes);
            return yes == 0 ? isCompact ? "sans réponse" : "pas encore de réponse" : yes == 1 ? "un ami vient" : $"{yes} amis viennent";
        }

        // ---------------------------------------------------------------- Préparer

        /// <summary>Le lieu et l'heure ; les amis se choisissent à droite.</summary>
        void BuildPlan()
        {
            const float gap = 10f, title = 46f;
            float inside = listWidth - 2f * Pad, step = Ui.Touch + gap;
            List<StreetPlace> places = Meetup.PlacesOf(planCommune);
            int wide = isCompact ? 2 : 3, times = isCompact ? 3 : Meetup.Delays.Length, rows = (places.Count + wide - 1) / wide;
            OpenList(title * 2f + step * (1 + rows + (Meetup.Delays.Length + times - 1) / times));
            Ui.Label(list, new Rect(4f, 0f, inside, title - 6f), "Où ?", Ui.Small, Ui.Muted);
            float y = title;
            Ui.Button(list, new Rect(0f, y, Ui.Touch, Ui.Touch), null, Ui.Card, () => Turn(-1), Ui.Body, "precedent");
            Ui.Fit(Ui.Label(list, new Rect(Ui.Touch, y, inside - 2f * Ui.Touch, Ui.Touch), CommuneName(planCommune), Ui.Heading, null, TextAnchor.MiddleCenter));
            Ui.Button(list, new Rect(inside - Ui.Touch, y, Ui.Touch, Ui.Touch), null, Ui.Card, () => Turn(1), Ui.Body, "suivant");
            y += step;
            void Grid(int count, int perRow, Func<int, string> label, Func<int, bool> isChosen, Action<int> choose)
            {
                float each = (inside - (perRow - 1) * gap) / perRow;
                for (int i = 0; i < count; i++)
                {
                    int picked = i;
                    Ui.Button(list, new Rect(i % perRow * (each + gap), y + i / perRow * step, each, Ui.Touch), label(i), isChosen(i) ? Ui.Accent : Ui.Card, () => choose(picked), Ui.Small);
                }
                y += (count + perRow - 1) / perRow * step;
            }
            Grid(places.Count, wide, i => places[i].Name, i => places[i].Name == planPlace, i => planPlace = places[i].Name);
            Ui.Label(list, new Rect(4f, y, inside, title - 6f), isCompact ? "Quand ? En temps réel" : "Quand ? En temps réel, pas en heures du jeu", Ui.Small, Ui.Muted);
            y += title;
            Grid(Meetup.Delays.Length, times, i => Meetup.Delays[i] < 60 ? $"{Meetup.Delays[i]} min" : Meetup.Delays[i] == 1440 ? "Demain" : $"{Meetup.Delays[i] / 60} h", i => Meetup.Delays[i] == planDelay, i => planDelay = Meetup.Delays[i]);
        }

        void Turn(int by)
        {
            List<Commune> communes = client.World.City.Communes.ToList();
            int index = communes.FindIndex(commune => commune.Id == planCommune);
            planCommune = communes[(index + by + communes.Count) % communes.Count].Id;
            planPlace = "";
        }

        void SendPlan()
        {
            client.Do(ActionKind.PlanMeetup, $"{planCommune}|{planPlace}|{string.Join(",", planGuests)}", planDelay);
            StopPlan();
        }

        // ---------------------------------------------------------------- À droite

        void BuildOutingSide()
        {
            AddRule();
            if (isPlanning)
            {
                BuildPlanGuests();
                return;
            }
            Meetup meetup = client.Meetups.FirstOrDefault(one => one.Id == meetupId);
            if (meetup == null)
            {
                SayAside(client.Meetups.Count > 0 ? "Touche un rendez-vous pour voir qui vient." : "");
                return;
            }
            float inside = sideWidth - 2f * Pad, low = Height - Pad - Ui.Touch, half = (inside - 10f) / 2f;
            Ui.Fit(Ui.Label(side, new Rect(Pad, 28f, inside - Ui.Touch, 52f), meetup.Place, Ui.Heading));
            Ui.Fit(Ui.Label(side, new Rect(Pad, 80f, inside - Ui.Touch, 38f), CommuneName(meetup.CommuneId), Ui.Small, Ui.Muted));
            Ui.Fit(Ui.Label(side, new Rect(Pad, 130f, inside, 42f), $"{Capital(In(meetup.At, client.Now))}, {WatchTime(meetup.At, client.Now)}", Ui.Body));
            bool isMine = meetup.HostId == client.PlayerId;
            Ui.Fit(Ui.Label(side, new Rect(Pad, 172f, inside, 38f), isMine ? "Proposé par toi" : $"Proposé par {meetup.HostName}", Ui.Small, Ui.Muted));

            bool canGo = meetup.Mine == MeetupAnswer.Yes && meetup.IsOpen(client.Now);
            float bottom = canGo ? low - Ui.Touch - 10f : low;
            RectTransform people = Ui.Scroll(side, new Rect(Pad, 226f, inside, bottom - 242f - (canGo ? 0f : 40f)), new Vector2(inside, meetup.Guests.Count * 56f));
            for (int i = 0; i < meetup.Guests.Count; i++)
            {
                MeetupGuest guest = meetup.Guests[i];
                Ui.Fit(Ui.Label(people, new Rect(0f, i * 56f, inside - 150f, 50f), guest.Id == client.PlayerId ? "Toi" : guest.Name, Ui.Body));
                Ui.Label(people, new Rect(inside - 146f, i * 56f, 146f, 50f), guest.Answer == MeetupAnswer.Yes ? "Vient" : guest.Answer == MeetupAnswer.No ? "Ne vient pas" : "Pas répondu", 22,
                    guest.Answer == MeetupAnswer.Yes ? Ui.Accent : Ui.Muted, TextAnchor.MiddleRight);
            }

            if (canGo) Ui.Button(side, new Rect(Pad, low - Ui.Touch - 10f, inside, Ui.Touch), "Y aller", Ui.Accent, () => Leave(ActionKind.GoToMeetup, meetup.Id));
            else if (meetup.Mine == MeetupAnswer.Yes) Ui.Fit(Ui.Label(side, new Rect(Pad, low - 46f, inside, 40f), $"Trajet offert {Meetup.ReminderMinutes} minutes avant l'heure.", 22, Ui.Muted, TextAnchor.MiddleCenter));
            if (isMine)
            {
                Ui.Button(side, new Rect(Pad, low, inside, Ui.Touch), isCancelling ? "Oui, annuler" : "Annuler le rendez-vous", isCancelling ? Ui.Red : Ui.Card, () =>
                {
                    if (isCancelling) client.Do(ActionKind.CancelMeetup, meetup.Id);
                    isCancelling = !isCancelling;
                });
                return;
            }
            if (meetup.Mine == MeetupAnswer.Yes)
            {
                Ui.Button(side, new Rect(Pad, low, inside, Ui.Touch), "Je ne viens plus", Ui.Card, () => client.Do(ActionKind.AnswerMeetup, meetup.Id));
                return;
            }
            Ui.Button(side, new Rect(Pad, low, half, Ui.Touch), "Non", Ui.Card, () => client.Do(ActionKind.AnswerMeetup, meetup.Id));
            Ui.Button(side, new Rect(Pad + half + 10f, low, half, Ui.Touch), "Je viens", Ui.Accent, () => client.Do(ActionKind.AnswerMeetup, meetup.Id, 1));
        }

        RectTransform guestList;

        void BuildPlanGuests()
        {
            float inside = sideWidth - 2f * Pad, low = Height - Pad - Ui.Touch;
            List<Friend> friends = Sorted();
            Ui.Label(side, new Rect(Pad, 28f, inside - Ui.Touch, 60f), "Avec qui ?", Ui.Heading);
            if (friends.Count == 0)
            {
                SayAside("Il te faut d'abord un ami.");
                return;
            }
            float scrolled = guestList != null ? guestList.anchoredPosition.y : 0f, view = low - 180f;
            guestList = Ui.Scroll(side, new Rect(Pad, 112f, inside, view), new Vector2(inside, friends.Count * 100f));
            guestList.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrolled, 0f, Mathf.Max(0f, friends.Count * 100f - view)));
            for (int i = 0; i < friends.Count; i++)
            {
                Friend friend = friends[i];
                bool isIn = planGuests.Contains(friend.Id);
                Image row = Ui.Box(guestList, new Rect(0f, i * 100f, inside, 92f), isIn ? Chosen : Color.white);
                Ui.MakeClickable(row, () =>
                {
                    if (!planGuests.Remove(friend.Id) && planGuests.Count < Meetup.MaxGuests) planGuests.Add(friend.Id);
                });
                var face = new Rect(10f, 10f, 72f, 72f);
                if (client.DetailOf(friend.Id)?.Look is { } look) faces.Show(row.transform, face, friend.Id, look, 128, true);
                else Ui.Box(row.transform, face, Rule, "_rond");
                Ui.Fit(Ui.Label(row.transform, new Rect(98f, 0f, inside - 172f, 92f), friend.Name, Ui.Body));
                if (isIn) Ui.Icon(row.transform, new Rect(inside - 60f, 26f, 40f, 40f), "ok", Ui.Accent);
            }
            string missing = planPlace.Length == 0 ? "Choisis un lieu." : planGuests.Count == 0 ? "Choisis au moins un ami." : null;
            Ui.Fit(Ui.Label(side, new Rect(Pad, low - 58f, inside, 48f), missing ?? $"{planPlace}, {WatchTime(client.Now + planDelay * 60000L, client.Now)}", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter));
            if (missing == null) Ui.Button(side, new Rect(Pad, low, inside, Ui.Touch), "Proposer", Ui.Accent, SendPlan);
            else Ui.Button(side, new Rect(Pad, low, inside, Ui.Touch), "Proposer", Ui.Disabled, () => { });
        }
    }
}
