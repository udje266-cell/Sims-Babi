using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// L'écran social : amis, demandes, recherche et confidentialité, au même endroit. Les messages restent dans le téléphone. S'ouvre dans la maison comme dans la rue.
    /// Trois colonnes : les rubriques, la liste, puis la fiche. Le serveur décide ; l'écran ne montre que ce qu'il envoie.
    /// Ce fichier : le cadre et les listes. La fiche est dans SocialSide.cs.
    /// </summary>
    public sealed partial class SocialScreen
    {
        enum Section { Friends, Requests, Find, Privacy, Outings, Talk }

        const float Height = 808f, Pad = 28f, RowStep = 132f, RowHeight = 124f, Face = 96f, CompactWidth = 1500f;
        const long RefreshMilliseconds = 15000;
        static readonly Color Rail = new Color(0.945f, 0.955f, 0.97f), Chosen = new Color(0.886f, 0.922f, 0.992f), Rule = new Color(0.9f, 0.915f, 0.935f);

        readonly OnlineClient client;
        readonly Action<Friend> greet;
        readonly Action openDoor;
        readonly FaceShelf faces;
        readonly RectTransform root, window, menu, top, body, side;
        readonly bool isCompact = Ui.Width < CompactWidth;
        readonly float width, menuWidth, listWidth, sideWidth;

        Section section;
        string menuKey = "", bodyKey = "", sideKey = "";
        long refreshAt;
        int askedVersion;

        /// <summary>Texte de la recherche ; asked = celui auquel le serveur répond.</summary>
        string typed = "", asked = "";
        bool isWaiting;
        IReadOnlyList<FoundPlayer> foundBefore;

        /// <summary>Demande envoyée que l'on s'apprête à annuler : elle demande un deuxième appui.</summary>
        string cancelId;

        /// <summary>Appelé juste avant l'ouverture : le téléphone se range.</summary>
        public Action OnOpen;

        /// <summary>Sort le téléphone sur la conversation avec cet ami.</summary>
        public Action<Friend> OnWrite;

        /// <summary>Ouvre l'histoire avec cet ami (identifiant, nom).</summary>
        public Action<string, string> OnTogether;

        public bool IsOpen => root.gameObject.activeSelf;

        /// <param name="onGreet">Un ami présent dans la même rue, à qui l'on peut faire signe ; null à la maison.</param>
        /// <param name="onDoor">Ouvre la porte et le compte ; null hors de chez soi.</param>
        public SocialScreen(Transform parent, OnlineClient client, Shapes shapes, Action<Friend> onGreet, Action onDoor)
        {
            this.client = client;
            greet = onGreet;
            openDoor = onDoor;
            faces = new FaceShelf(shapes);
            root = Ui.Fill(parent, "Social");
            root.gameObject.AddComponent<Daylight>();
            var veil = root.gameObject.AddComponent<Image>();
            veil.color = Ui.Veil;
            Ui.MakeClickable(veil, Close);
            veil.GetComponent<Button>().transition = Selectable.Transition.None;
            width = Mathf.Min(1700f, Ui.Width - 2f * Ui.Margin);
            menuWidth = isCompact ? 172f : 300f;
            sideWidth = isCompact ? 440f : 500f;
            listWidth = width - menuWidth - sideWidth;
            window = Ui.Anchored(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(width, Height), Ui.Window, "Fenêtre");
            menu = Ui.Place(Ui.Rect(window, "Rubriques"), new Rect(0f, 0f, menuWidth, Height));
            top = Ui.Rect(window, "Haut");
            body = Ui.Rect(window, "Liste");
            side = Ui.Rect(window, "Fiche");
            Ui.CloseButton(window, width, Close);
            root.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- Ouvrir, fermer

        /// <summary>Vrai si quelqu'un attend une réponse, ou a accepté pendant l'absence.</summary>
        public bool HasRequest => IsAwaited || HasTalk && client.UnreadTownLines > 0;

        bool IsAwaited => client.Received.Count > 0 || HasNews || HasOuting || client.FlatAsker.Length > 0;

        /// <summary>Ce qui attend une réponse, en chiffres ; sinon, les messages à tous pas encore lus.</summary>
        public int RequestCount => IsAwaited ? client.Received.Count + WaitingOutings : Math.Min(99, client.UnreadTownLines);

        /// <summary>L'écran social est devant : rien ne s'affiche par-dessus.</summary>
        public static bool IsShown { get; private set; }

        bool HasNews
        {
            get
            {
                foreach (PlayerNote note in client.Accepted)
                    if (!note.Flag) return true;
                return false;
            }
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
                return;
            }
            OnOpen?.Invoke();
            IsShown = true;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            typed = asked = "";
            selectedId = null;
            refreshAt = 0;
            // Quelqu'un attend une réponse : on tombe directement dessus.
            Show(HasOuting ? Section.Outings : client.Received.Count > 0 || HasNews ? Section.Requests : HasTalk && client.UnreadTownLines > 0 ? Section.Talk : Section.Friends);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsShown = false;
            root.gameObject.SetActive(false);
            faces.Clear();
        }

        void Show(Section chosen)
        {
            if (section != chosen) selectedId = null;
            section = chosen;
            // Le nombre de joueurs en ligne se remet à jour.
            if (section == Section.Talk) client.Do(ActionKind.AskTownTalk);
            cancelId = null;
            pending = Pending.None;
            isPlanning = isCancelling = isWritingStory = false;
            meetupId = null;
            bool hasField = section == Section.Friends || section == Section.Find;
            float head = hasField || section == Section.Outings ? 136f : 108f;
            // Une discussion s'écrit en bas, sous les messages.
            if (section == Section.Talk) head = 0f;
            float foot = section == Section.Talk ? TalkFoot : 0f;
            Ui.Place(top, section == Section.Talk ? new Rect(menuWidth, Height - foot, listWidth, foot) : new Rect(menuWidth, 0f, listWidth, head));
            Ui.Place(body, new Rect(menuWidth, head, listWidth, Height - head - foot));
            Ui.Place(side, new Rect(menuWidth + listWidth, 0f, sideWidth, Height));
            list = null;
            menuKey = bodyKey = sideKey = "";
            BuildTop();
            Tick();
        }

        /// <summary>Refait les colonnes dont le contenu a changé, et elles seules : ce que l'on tape reste en place.</summary>
        public void Tick()
        {
            if (!IsOpen) return;
            // Les lieux changent sans que la liste d'amis bouge.
            if (client.Now >= refreshAt || askedVersion != client.FriendsVersion && client.Now >= refreshAt - RefreshMilliseconds + 2000)
            {
                askedVersion = client.FriendsVersion;
                refreshAt = client.Now + RefreshMilliseconds;
                client.Do(ActionKind.SeeFriends);
            }
            if (!ReferenceEquals(foundBefore, client.Found)) isWaiting = false;
            if (section == Section.Friends && selectedId == null && Sorted().Count > 0) Select(Sorted()[0].Id, Sorted()[0].Name);

            TickTalk();
            Refresh(ref menuKey, $"{section} {client.Received.Count} {HasNews} {client.FlatAsker} {client.OutingsVersion} {client.Town} {client.UnreadTownLines}", menu, BuildMenu);
            Refresh(ref bodyKey, section == Section.Talk ? TalkKey : $"{section} {client.FriendsVersion} {client.DetailsVersion} {client.FoundVersion} {asked} {isWaiting} {selectedId} {cancelId} {client.FlatAsker} {OutingsKey}", body, BuildBody);
            TickSide();
            faces.Tick();
        }

        /// <summary>Ouvre droit sur la discussion générale.</summary>
        public void OpenTalk()
        {
            if (!IsOpen) Toggle();
            if (HasTalk) Show(Section.Talk);
        }

        static void Refresh(ref string drawn, string wanted, Transform place, Action build)
        {
            if (drawn == wanted) return;
            drawn = wanted;
            Ui.Clear(place);
            build();
        }

        // ---------------------------------------------------------------- Rubriques

        void BuildMenu()
        {
            Glass rail = Ui.Pane(menu, new Rect(0f, 0f, menuWidth, Height), Rail, Daylight.Corner, Color.clear);
            if (!isCompact) Ui.Label(rail.transform, new Rect(34f, 24f, menuWidth - 50f, 68f), "Social", Ui.Title);
            float step = openDoor != null ? 112f : 116f, y = isCompact ? 20f : 108f;
            if (!isCompact) step = 102f;
            int rows = (HasTalk ? 6 : 5) + (openDoor != null ? 1 : 0);
            step = Mathf.Min(step, (Height - y) / rows);
            void Item(string label, string icon, bool isCurrent, string badge, Action onClick)
            {
                Image item = Ui.Box(rail.transform, new Rect(16f, y, menuWidth - 32f, step - 8f), isCurrent ? Ui.Accent : Color.clear);
                Ui.MakeClickable(item, onClick);
                float right = menuWidth - 32f;
                if (isCompact)
                {
                    Ui.Icon(item.transform, new Rect((right - 40f) / 2f, 14f, 40f, 40f), icon);
                    Ui.Fit(Ui.Label(item.transform, new Rect(2f, 58f, right - 4f, 36f), label, 22, null, TextAnchor.MiddleCenter));
                }
                else
                {
                    Ui.Icon(item.transform, new Rect(18f, (step - 8f - 38f) / 2f, 38f, 38f), icon);
                    // Une seule ligne de haut : un mot trop long rétrécit au lieu de se couper.
                    Ui.Fit(Ui.Label(item.transform, new Rect(68f, (step - 8f - 44f) / 2f, right - (badge != null ? 122f : 82f), 44f), label, Ui.Body));
                }
                if (badge != null)
                {
                    Image dot = Ui.Box(item.transform, new Rect(right - (isCompact ? 54f : 48f), isCompact ? 8f : (step - 8f - 40f) / 2f, 40f, 40f), Ui.Red, "_rond");
                    Ui.Label(dot.transform, new Rect(0f, 0f, 40f, 40f), badge, 23, null, TextAnchor.MiddleCenter);
                }
                y += step;
            }
            string Count(int count) => count == 0 ? null : count > 99 ? "99" : count.ToString();
            if (HasTalk) Item("Discussion", "message", section == Section.Talk, Count(client.UnreadTownLines), () => Show(Section.Talk));
            Item("Amis", "groupe", section == Section.Friends, null, () => Show(Section.Friends));
            int waiting = WaitingOutings;
            Item("Sorties", "fete", section == Section.Outings, Count(waiting), () => Show(Section.Outings));
            Item("Demandes", "coeur", section == Section.Requests, Count(client.Received.Count) ?? (HasNews ? "!" : null), () => Show(Section.Requests));
            Item("Trouver", "loupe", section == Section.Find, null, () => Show(Section.Find));
            Item("Confidentialité", "cadenas", section == Section.Privacy, null, () => Show(Section.Privacy));
            if (openDoor != null) Item("Ma porte", "maison", false, client.FlatAsker.Length > 0 ? "!" : null, () =>
            {
                Close();
                openDoor();
            });
        }

        // ---------------------------------------------------------------- Haut de la liste

        InputField search;

        void BuildTop()
        {
            Ui.Clear(top);
            search = null;
            float inside = listWidth - 2f * Pad;
            if (section == Section.Talk)
            {
                BuildTalkFoot(inside);
                return;
            }
            if (section == Section.Outings)
            {
                BuildOutingsTop(inside);
                return;
            }
            if (section != Section.Friends && section != Section.Find)
            {
                string title = section == Section.Requests ? "Demandes d'ami" : "Ce que les autres voient";
                Ui.Fit(Ui.Label(top, new Rect(Pad + 4f, 28f, inside, 60f), title, Ui.Heading));
                return;
            }
            Image field = Ui.Box(top, new Rect(Pad, 28f, inside - Ui.Touch - 10f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            Ui.Icon(field.transform, new Rect(24f, (Ui.Touch - 36f) / 2f, 36f, 36f), "loupe", Ui.Muted);
            search = field.gameObject.AddComponent<InputField>();
            var place = new Rect(78f, 0f, inside - Ui.Touch - 104f, Ui.Touch);
            search.textComponent = Ui.Label(field.transform, place, "", Ui.Body);
            search.placeholder = Ui.Label(field.transform, place, isCompact ? "Nom ou code" : "Nom ou code d'un joueur", Ui.Body, Ui.Muted);
            search.customCaretColor = true;
            search.caretColor = Daylight.Ink;
            search.characterLimit = Protocol.MaxSearchLength;
            search.text = typed;
            bool isShown = asked.Length > 0;
            search.onValueChanged.AddListener(text => typed = text);
            search.onSubmit.AddListener(_ => Search());
            Ui.Button(top, new Rect(Pad + inside - Ui.Touch, 28f, Ui.Touch, Ui.Touch), null, isShown ? Ui.Card : Ui.Accent, () =>
            {
                if (asked.Length > 0 && typed.Trim() == asked) typed = "";
                Search();
            }, Ui.Body, isShown ? "fermer" : "suivant");
        }

        void Search()
        {
            string text = typed.Trim();
            // Le même appui peut arriver deux fois : du clavier, puis du bouton.
            if (text == asked && (isWaiting || text.Length == 0)) return;
            asked = text;
            isWaiting = text.Length > 0;
            foundBefore = client.Found;
            if (isWaiting) client.Do(ActionKind.SearchPlayers, text);
            selectedId = null;
            Show(Section.Find);
        }

        // ---------------------------------------------------------------- Listes

        /// <summary>Liste à l'écran, pour rester au même endroit quand elle se refait.</summary>
        RectTransform list;

        RectTransform OpenList(float height, float from = 0f)
        {
            float scrolled = list != null ? list.anchoredPosition.y : 0f, view = body.sizeDelta.y - from - 16f;
            list = Ui.Scroll(body, new Rect(Pad, from, listWidth - 2f * Pad, view), new Vector2(listWidth - 2f * Pad, height));
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrolled, 0f, Mathf.Max(0f, height - view)));
            return list;
        }

        void Say(string words, float y = 60f) =>
            Ui.Label(body, new Rect(Pad + 10f, y, listWidth - 2f * Pad - 20f, 200f), words, Ui.Body, Ui.Muted, TextAnchor.UpperCenter);

        void BuildBody()
        {
            switch (section)
            {
                case Section.Friends: BuildFriends(); break;
                case Section.Requests: BuildRequests(); break;
                case Section.Find: BuildFound(); break;
                case Section.Outings: BuildOutings(); break;
                case Section.Talk: BuildTalk(); break;
                default: BuildPrivacy(); break;
            }
        }

        /// <summary>Une personne : son visage, son nom, une ligne de détail. right = place gardée pour les boutons.</summary>
        Image AddPerson(float y, string id, PlayerLook look, string name, string detail, FriendState state, float right, bool isChosen, Action onClick)
        {
            float inside = listWidth - 2f * Pad;
            Image row = Ui.Box(list, new Rect(0f, y, inside, RowHeight), isChosen ? Chosen : new Color(1f, 1f, 1f, 1f));
            Ui.MakeClickable(row, onClick);
            if (!isChosen) AddLine(list, new Rect(Face + 40f, y + RowStep - 5f, inside - Face - 40f, 2f));
            var place = new Rect(16f, (RowHeight - Face) / 2f, Face, Face);
            if (look != null) faces.Show(row.transform, place, id, look, 128, true);
            else Ui.Box(row.transform, place, Rule, "_rond");
            if (state != FriendState.Hidden) AddDot(row.transform, place, state, 22f);
            Ui.Fit(Ui.Label(row.transform, new Rect(Face + 40f, 18f, inside - Face - 60f - right, 48f), name, 32));
            Text under = Ui.Label(row.transform, new Rect(Face + 40f, 66f, inside - Face - 60f - right, 40f), detail, Ui.Small, Ui.Muted);
            Ui.Fit(under);
            return row;
        }

        /// <summary>Trait fin de séparation.</summary>
        static void AddLine(Transform parent, Rect area)
        {
            var line = Ui.Place(Ui.Rect(parent, "Trait"), area).gameObject.AddComponent<Image>();
            line.color = Rule;
            line.raycastTarget = false;
        }

        /// <summary>Pastille d'état, posée sur le bord du visage.</summary>
        static void AddDot(Transform parent, Rect face, FriendState state, float size)
        {
            float x = face.xMax - size - 4f, y = face.yMax - size - 4f;
            Ui.Box(parent, new Rect(x - 5f, y - 5f, size + 10f, size + 10f), Color.white, "_rond");
            Ui.Box(parent, new Rect(x, y, size, size), DotOf(state), "_rond");
        }

        /// <summary>Ses amis : ceux qui sont là d'abord, puis par ordre alphabétique.</summary>
        List<Friend> Sorted()
        {
            var friends = new List<Friend>();
            foreach (Friend friend in client.Friends)
                if (friend.State != FriendState.AskedMe) friends.Add(friend);
            friends.Sort((a, b) => a.IsHere != b.IsHere ? a.IsHere ? -1 : 1 : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            return friends;
        }

        static string Where(Friend friend, FriendDetail detail) =>
            friend.IsHere && detail != null && detail.Place.Length > 0 ? $"{StateLabel(friend.State)}, {detail.Place}" : StateLabel(friend.State);

        void BuildFriends()
        {
            List<Friend> friends = Sorted();
            if (friends.Count == 0)
            {
                Say("Pas encore d'amis.\nCherche quelqu'un par son nom ou son code,\nou touche un joueur dans la rue.");
                return;
            }
            OpenList(friends.Count * RowStep);
            for (int i = 0; i < friends.Count; i++)
            {
                Friend friend = friends[i];
                FriendDetail detail = client.DetailOf(friend.Id);
                AddPerson(i * RowStep, friend.Id, detail?.Look, friend.Name, Where(friend, detail), friend.State, 0f, friend.Id == selectedId, () => Select(friend.Id, friend.Name));
            }
        }

        // ---------------------------------------------------------------- Demandes

        /// <summary>Qui veut être ami, qui a dit oui, et à qui l'on a demandé.</summary>
        void BuildRequests()
        {
            bool hadNews = HasNews;
            float from = 0f;
            if (client.FlatAsker.Length > 0)
            {
                Image offer = Ui.Box(body, new Rect(Pad, 0f, listWidth - 2f * Pad, 88f), Chosen);
                Ui.Label(offer.transform, new Rect(24f, 0f, listWidth - 2f * Pad - 48f, 88f), $"{client.FlatAsker} te propose d'habiter ensemble. Réponds de chez toi, dans « Ma porte ».", Ui.Small);
                from = 100f;
            }
            if (client.Received.Count + client.Sent.Count + client.Accepted.Count == 0)
            {
                Say("Aucune demande en attente.", from + 60f);
                return;
            }
            const float title = 48f;
            float tall = 0f;
            foreach (IReadOnlyList<PlayerNote> notes in new[] { client.Received, client.Accepted, client.Sent })
                if (notes.Count > 0) tall += title + notes.Count * RowStep;
            OpenList(tall, from);
            float y = 0f, inside = listWidth - 2f * Pad;
            void Part(IReadOnlyList<PlayerNote> notes, string label, float right, Func<PlayerNote, string> detail, Action<Transform, PlayerNote> fill)
            {
                if (notes.Count == 0) return;
                Ui.Label(list, new Rect(8f, y, inside - 16f, title - 4f), label, Ui.Small, Ui.Muted);
                y += title;
                foreach (PlayerNote note in notes)
                {
                    Image row = AddPerson(y, note.Id, note.Look, note.Name, detail(note), FriendState.Hidden, right, note.Id == selectedId, () => Select(note.Id, note.Name));
                    fill?.Invoke(row.transform, note);
                    y += RowStep;
                }
            }
            // Sur tablette, une coche suffit : le nom a besoin de la place.
            float button = isCompact ? Ui.Touch : 176f, up = (RowHeight - Ui.Touch) / 2f;
            Part(client.Received, "Reçues", button + Ui.Touch + 24f, note => note.Days == PlayerNote.NoDate ? "Veut être ton ami" : isCompact ? Since(note.Days) : $"Reçue {Since(note.Days)}", (row, note) =>
            {
                Ui.Button(row, new Rect(inside - button - 14f, up, button, Ui.Touch), isCompact ? null : "Accepter", Ui.Accent, () => Accept(note.Id), Ui.Body, isCompact ? "ok" : null);
                Ui.Button(row, new Rect(inside - button - Ui.Touch - 24f, up, Ui.Touch, Ui.Touch), null, Ui.Card, () => client.Do(ActionKind.RemoveFriend, note.Id), Ui.Body, "fermer");
            });
            Part(client.Accepted, "Acceptées", 0f, note => $"A dit oui {Since(note.Days)}", null);
            const float wide = 176f;
            Part(client.Sent, "Envoyées", isCompact ? 0f : wide + 24f, note => $"Envoyée {Since(note.Days)}", (row, note) =>
            {
                // Sur tablette, tout est sur la fiche.
                if (isCompact) return;
                bool isSure = cancelId == note.Id;
                var place = new Rect(inside - wide - 14f, up, wide, Ui.Touch);
                // Sans réponse depuis une semaine : on relance d'ici, et l'on annule depuis la fiche.
                if (note.Flag) Ui.Button(row, place, "Relancer", Ui.Accent, () => client.Do(ActionKind.AskFriend, note.Id));
                else Ui.Button(row, place, isSure ? "Oui, annuler" : "Annuler", isSure ? Ui.Red : Ui.Card, () => CancelRequest(note.Id), isSure ? Ui.Small : Ui.Body);
            });
            if (!hadNews) return;
            client.Do(ActionKind.SeeRequests);
            foreach (PlayerNote note in client.Accepted) note.Flag = true;
        }

        void Accept(string id)
        {
            client.Do(ActionKind.AcceptFriend, id);
            // Un ami en voit davantage.
            if (selectedId == id) client.Do(ActionKind.SeePlayer, id);
        }

        void CancelRequest(string id)
        {
            if (cancelId == id) client.Do(ActionKind.CancelRequest, id);
            cancelId = cancelId == id ? null : id;
        }

        static string Since(int days) => days == PlayerNote.NoDate ? "il y a longtemps" : days == 0 ? "aujourd'hui" : days == 1 ? "hier" : $"il y a {days} jours";

        // ---------------------------------------------------------------- Trouver

        void BuildFound()
        {
            float inside = listWidth - 2f * Pad;
            if (asked.Length == 0)
            {
                Image card = Ui.Box(body, new Rect(Pad, 8f, inside, 176f), Chosen);
                Ui.Label(card.transform, new Rect(30f, 22f, inside - 60f, 40f), "Ton code, à donner à un ami", Ui.Small, Ui.Muted);
                Ui.Fit(Ui.Label(card.transform, new Rect(30f, 62f, inside - 60f, 84f), client.MyCode.Length > 0 ? Protocol.CodePrefix + client.MyCode : "…", 56));
                Say(client.IsFindable ? "On te trouve aussi par ton nom.\nTu peux changer ça dans « Confidentialité »." : "On ne te trouve pas par ton nom, seulement avec ce code.\nTu peux changer ça dans « Confidentialité ».", 216f);
                return;
            }
            string words = isWaiting ? "Recherche…"
                : client.FoundState == SearchState.TooShort ? $"Écris au moins {Protocol.MinSearchLength} lettres."
                : client.FoundState == SearchState.TooMany ? "Beaucoup de recherches d'un coup.\nAttends une minute."
                : client.Found.Count > 0 ? null
                : Protocol.ReadCode(asked) != null ? "Aucun joueur trouvé avec ce code."
                : "Personne à ce nom.\nDemande-lui son code : il est dans « Trouver ».";
            if (words != null)
            {
                Say(words);
                return;
            }
            bool hasMore = client.FoundState == SearchState.More;
            OpenList(client.Found.Count * RowStep + (hasMore ? 60f : 0f));
            float button = isCompact ? 128f : 176f;
            int size = isCompact ? 22 : Ui.Body;
            for (int i = 0; i < client.Found.Count; i++)
            {
                FoundPlayer found = client.Found[i];
                Image row = AddPerson(i * RowStep, found.Id, found.Look, found.Name, Protocol.CodePrefix + found.Code, found.State, button + 24f, found.Id == selectedId, () => Select(found.Id, found.Name));
                var place = new Rect(inside - button - 14f, (RowHeight - Ui.Touch) / 2f, button, Ui.Touch);
                Friend friend = client.FindFriend(found.Id);
                if (friend != null && friend.State == FriendState.AskedMe) Ui.Button(row.transform, place, "Accepter", Ui.Accent, () => Accept(found.Id), size);
                else if (friend != null || found.IsAsked) Ui.Label(row.transform, place, friend != null ? "Déjà ami" : "Demandé", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                else Ui.Button(row.transform, place, "Ajouter", Ui.Accent, () => Ask(found.Id), size);
            }
            if (hasMore) Ui.Label(list, new Rect(0f, client.Found.Count * RowStep, inside, 50f), "Il y en a d'autres : ajoute le nom de famille.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }

        void Ask(string id)
        {
            if (client.Profile.Id == id) client.Profile.IsAsked = true;
            foreach (FoundPlayer found in client.Found)
                if (found.Id == id) found.IsAsked = true;
            client.Do(ActionKind.AskFriend, id);
            bodyKey = sideKey = "";
        }

        // ---------------------------------------------------------------- Confidentialité

        /// <summary>Ce que les autres voient de soi. Le serveur applique ; l'écran ne fait que montrer.</summary>
        void BuildPrivacy()
        {
            float inside = listWidth - 2f * Pad;
            // Sur tablette, les choix passent sous leur titre.
            bool isTall = inside < 780f;
            float choice = isTall ? inside / 3f : 158f, step = isTall ? 146f : 120f;
            OpenList(5f * step + 82f);
            void Line(int row, string label, string detail, string[] choices, int current, Action<int> choose)
            {
                float y = row * step, left = inside - choices.Length * choice;
                if (isTall) left = 0f;
                Ui.Label(list, new Rect(4f, y + (isTall ? 0f : 12f), isTall ? inside : left - 12f, isTall ? 42f : 46f), label, Ui.Body);
                if (!isTall) Ui.Label(list, new Rect(4f, y + 58f, left - 12f, 40f), detail, Ui.Small, Ui.Muted);
                for (int i = 0; i < choices.Length; i++)
                {
                    int picked = i;
                    Ui.Button(list, new Rect(left + i * choice, y + (isTall ? 44f : 14f), choice - 8f, Ui.Touch), choices[i], i == current ? Ui.Accent : Ui.Card, () =>
                    {
                        if (picked != current) choose(picked);
                    }, Ui.Small);
                }
            }
            void Set(PrivacySetting setting, Audience audience) => client.Do(ActionKind.SetPrivacy, "", (int)setting * 4 + (int)audience);

            Audience place = client.Privacy[0], state = client.Privacy[1], asks = client.Privacy[2], story = client.Privacy[3];
            Line(0, "Où je suis", place == Audience.Nobody ? "Personne ne te rejoint" : "La commune ou le quartier", new[] { "Amis", "Personne" }, place == Audience.Nobody ? 1 : 0,
                i => Set(PrivacySetting.Place, i == 0 ? Audience.Known : Audience.Nobody));
            Line(1, "Mon état", state == Audience.Nobody ? "On te voit hors ligne" : "En ligne ou absent", new[] { "Tous", "Amis", "Personne" }, (int)state, i => Set(PrivacySetting.State, (Audience)i));
            Line(2, "Demandes d'ami", "Qui peut t'en envoyer", new[] { "Tous", "Croisés", "Personne" }, (int)asks, i => Set(PrivacySetting.Requests, (Audience)i));
            Line(3, "Mon histoire", "Qui la lit sur ta fiche", new[] { "Tous", "Amis", "Personne" }, (int)story, i => Set(PrivacySetting.Story, (Audience)i));
            Line(4, "Me trouver par mon nom", client.IsFindable ? "Dans la recherche" : "Ton code marche toujours", new[] { "Oui", "Non" }, client.IsFindable ? 0 : 1,
                i => client.Do(ActionKind.SetFindable, "", i == 0 ? 1 : 0));
            Ui.Label(list, new Rect(4f, 5f * step + 6f, inside, 70f), "Dans la même rue, les autres te voient quand même.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
        }

        // ---------------------------------------------------------------- États

        internal static Color DotOf(FriendState state) => state == FriendState.Online ? new Color(0.14f, 0.65f, 0.35f) : state == FriendState.Away ? new Color(0.94f, 0.63f, 0f) : new Color(0.6f, 0.64f, 0.69f);

        internal static string StateLabel(FriendState state)
        {
            switch (state)
            {
                case FriendState.Online: return "En ligne";
                case FriendState.Away: return "Absent";
                case FriendState.Jailed: return "En prison";
                case FriendState.AskedMe: return "Demande d'ami";
                case FriendState.Blocked: return "Vous ne vous voyez plus";
                default: return "Hors ligne";
            }
        }
    }
}
