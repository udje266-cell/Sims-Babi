using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Amis, joueurs bloqués, porte de la maison et compte. S'ouvre dans la maison comme dans la rue, sans passer par le téléphone du jeu.</summary>
    public sealed class FriendsPanel
    {
        const float Width = 720f, Height = 640f, Header = 116f, RowStep = 112f, Inside = Width - 36f;

        readonly OnlineClient client;
        readonly Action<Friend> showFriend;
        readonly Action openAccount;
        readonly RectTransform panel;
        int tab, shownVersion, shownFound;

        /// <summary>Texte de la recherche, gardé quand le panneau se refait ; asked = celui auquel le serveur répond.</summary>
        string typed = "", asked = "";
        bool isWaiting;
        InputField input;
        readonly FaceShelf faces;

        /// <summary>Joueur dont la fiche est ouverte, ou null. Le signalement, puis le blocage, demandent un deuxième appui.</summary>
        string seenId, seenName;
        bool isReporting, isBlocking;
        string shownHome = "";
        const int FriendsTab = 0, BlockedTab = 1, HomeTab = 2, PrivacyTab = 3, RequestsTab = 4;

        /// <summary>Ouvre la maisonnée depuis l'onglet « Porte ».</summary>
        public Action OnHousehold;

        public bool IsOpen => panel.gameObject.activeSelf;

        /// <param name="corner">Coin de l'écran auquel le panneau s'accroche.</param>
        /// <param name="onFriend">Touche d'un ami présent dans la même rue, à qui l'on peut faire signe ; null à la maison.</param>
        /// <param name="onAccount">Ouvre le compte ; null pour ne pas montrer l'onglet.</param>
        public FriendsPanel(Transform parent, OnlineClient client, Shapes shapes, Vector2 corner, Vector2 offset, Action<Friend> onFriend, Action onAccount)
        {
            this.client = client;
            showFriend = onFriend;
            openAccount = onAccount;
            faces = new FaceShelf(shapes);
            panel = Ui.Anchored(parent, corner, offset, new Vector2(Width, Height), Ui.Window, "Amis");
            panel.gameObject.SetActive(false);
        }

        /// <summary>Demande envoyée que l'on s'apprête à annuler : elle demande un deuxième appui.</summary>
        string cancelId;

        /// <summary>Liste des demandes à l'écran, pour rester au même endroit quand elle se refait.</summary>
        RectTransform requests;

        /// <summary>Vrai si quelqu'un attend une réponse, ou a accepté pendant l'absence.</summary>
        public bool HasRequest
        {
            get
            {
                foreach (Friend friend in client.Friends)
                    if (friend.State == FriendState.AskedMe) return true;
                return HasNews || client.FlatAsker.Length > 0;
            }
        }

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
            bool open = !IsOpen;
            panel.gameObject.SetActive(open);
            tab = FriendsTab;
            typed = asked = "";
            seenId = cancelId = null;
            requests = null;
            if (open) Build();
            else faces.Clear();
        }

        public void Close()
        {
            panel.gameObject.SetActive(false);
            faces.Clear();
        }

        /// <summary>Refait la liste quand le serveur en envoie une nouvelle.</summary>
        public void Tick()
        {
            if (!IsOpen) return;
            faces.Tick();
            if (shownFound != client.FoundVersion) isWaiting = false;
            // Refaire le panneau fermerait le clavier : on attend que le joueur ait fini d'écrire.
            else if (tab == FriendsTab && input != null && input.isFocused) return;
            if (shownVersion != client.FriendsVersion || shownFound != client.FoundVersion || tab == HomeTab && shownHome != HomeState) Build();
        }

        void Build()
        {
            shownVersion = client.FriendsVersion;
            shownFound = client.FoundVersion;
            input = null;
            faces.Forget();
            Ui.Clear(panel);
            if (seenId != null)
            {
                BuildProfile();
                return;
            }
            Ui.Tab(panel, new Rect(18f, 14f, 92f, 88f), "Amis", tab == FriendsTab, () => ShowTab(FriendsTab));
            Ui.Tab(panel, new Rect(114f, 14f, 148f, 88f), "Demandes", tab == RequestsTab, () => ShowTab(RequestsTab));
            if (tab != RequestsTab && (client.Received.Count > 0 || HasNews))
                Ui.Badge(panel, new Rect(222f, 6f, 46f, 38f), client.Received.Count > 0 ? client.Received.Count.ToString() : "!", Ui.Red);
            Ui.Tab(panel, new Rect(266f, 14f, 126f, 88f), "Bloqués", tab == BlockedTab, () => ShowTab(BlockedTab));
            // Sa porte et son compte se règlent depuis chez soi.
            if (openAccount != null)
            {
                Ui.Tab(panel, new Rect(396f, 14f, 96f, 88f), "Porte", tab == HomeTab, () => ShowTab(HomeTab));
                Ui.Tab(panel, new Rect(496f, 14f, 114f, 88f), "Compte", false, () => { Close(); openAccount(); });
            }
            Ui.CloseButton(panel, Width, Close);
            if (tab == HomeTab)
            {
                BuildHome();
                return;
            }
            if (tab == RequestsTab)
            {
                BuildRequests();
                return;
            }
            if (tab == PrivacyTab)
            {
                BuildPrivacy();
                return;
            }

            float top = Header;
            if (tab == FriendsTab)
            {
                BuildSearch();
                top += SearchHeight;
                if (asked.Length > 0)
                {
                    BuildFound(top);
                    return;
                }
                BuildCard(top);
                top += CardHeight;
            }
            var people = new List<Friend>();
            foreach (Friend friend in tab == BlockedTab ? client.BlockedPlayers : client.Friends)
                if (friend.State != FriendState.AskedMe) people.Add(friend);
            if (people.Count == 0)
                Ui.Label(panel, new Rect(40f, top + 30f, Width - 80f, 160f), tab == BlockedTab
                    ? "Tu n'as bloqué personne."
                    : "Pas encore d'amis.\nCherche quelqu'un ici, ou touche un joueur dans la rue.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
            RectTransform list = Ui.Scroll(panel, new Rect(18f, top, Inside, Height - top - 16f), new Vector2(Inside, people.Count * RowStep));
            for (int i = 0; i < people.Count; i++) AddRow(list, people[i], i * RowStep);
        }

        void ShowTab(int chosen)
        {
            tab = chosen;
            cancelId = null;
            requests = null;
            Build();
        }

        // ---------------------------------------------------------------- Demandes

        /// <summary>Qui veut être ami, qui a dit oui, et à qui l'on a demandé.</summary>
        void BuildRequests()
        {
            bool hadNews = HasNews;
            float scrolled = requests != null ? requests.anchoredPosition.y : 0f;
            requests = null;
            if (client.Received.Count + client.Sent.Count + client.Accepted.Count == 0)
            {
                Ui.Label(panel, new Rect(40f, Header + 60f, Width - 80f, 160f), "Aucune demande.\nCherche quelqu'un dans l'onglet Amis pour lui en envoyer une.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            const float title = 48f;
            int lists = (client.Received.Count > 0 ? 1 : 0) + (client.Sent.Count > 0 ? 1 : 0) + (client.Accepted.Count > 0 ? 1 : 0);
            float tall = lists * title + (client.Received.Count + client.Sent.Count + client.Accepted.Count) * RowStep, view = Height - Header - 16f;
            RectTransform list = Ui.Scroll(panel, new Rect(18f, Header, Inside, view), new Vector2(Inside, tall));
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrolled, 0f, Mathf.Max(0f, tall - view)));
            requests = list;
            float y = 0f;
            void Part(IReadOnlyList<PlayerNote> notes, string label, Action<Image, PlayerNote> fill)
            {
                if (notes.Count == 0) return;
                Ui.Label(list, new Rect(8f, y, Inside - 16f, title - 4f), label, Ui.Small, Ui.Muted);
                y += title;
                foreach (PlayerNote note in notes)
                {
                    Image row = Ui.Box(list, new Rect(0f, y, Inside, RowStep - 10f), Ui.Card);
                    Ui.MakeClickable(row, () => OpenProfile(note.Id, note.Name));
                    faces.Show(row.transform, new Rect(9f, 9f, 84f, 84f), note.Id, note.Look, 128);
                    fill(row, note);
                    y += RowStep;
                }
            }
            void Words(Image row, float width, string name, string detail)
            {
                Ui.Fit(Ui.Label(row.transform, new Rect(110f, 6f, width, 50f), name, 30));
                Ui.Fit(Ui.Label(row.transform, new Rect(110f, 52f, width, 38f), detail, Ui.Small, Ui.Muted));
            }

            var right = new Rect(Inside - 206f, 5f, 194f, Ui.Touch);
            Part(client.Received, "Reçues", (row, note) =>
            {
                Words(row, 256f, note.Name, note.Days == PlayerNote.NoDate ? "Veut être ton ami" : $"Demande {Since(note.Days)}");
                Ui.Button(row.transform, right, "Accepter", Ui.Accent, () => client.Do(ActionKind.AcceptFriend, note.Id));
                Ui.Button(row.transform, new Rect(Inside - 308f, 5f, 94f, Ui.Touch), null, Ui.Card, () => client.Do(ActionKind.RemoveFriend, note.Id), Ui.Body, "fermer");
            });
            Part(client.Accepted, "Acceptées", (row, note) => Words(row, Inside - 130f, note.Name, $"A dit oui {Since(note.Days)}"));
            Part(client.Sent, "Envoyées", (row, note) =>
            {
                Words(row, note.Flag ? 220f : 350f, note.Name, $"Envoyée {Since(note.Days)}");
                bool isSure = cancelId == note.Id;
                Ui.Button(row.transform, right, isSure ? "Oui, annuler" : "Annuler", isSure ? Ui.Red : Ui.Card, () =>
                {
                    if (isSure) client.Do(ActionKind.CancelRequest, note.Id);
                    cancelId = isSure ? null : note.Id;
                    Build();
                }, isSure ? Ui.Small : Ui.Body);
                if (note.Flag) Ui.Button(row.transform, new Rect(Inside - 354f, 5f, 142f, Ui.Touch), "Relancer", Ui.Accent, () => client.Do(ActionKind.AskFriend, note.Id), Ui.Small);
            });
            if (!hadNews) return;
            client.Do(ActionKind.SeeRequests);
            foreach (PlayerNote note in client.Accepted) note.Flag = true;
        }

        static string Since(int days) => days == 0 ? "aujourd'hui" : days == 1 ? "hier" : $"il y a {days} jours";

        const float SearchHeight = 104f, CardHeight = 98f;

        void BuildSearch()
        {
            Image field = Ui.Box(panel, new Rect(18f, Header, Inside - 104f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            Ui.Icon(field.transform, new Rect(22f, (Ui.Touch - 36f) / 2f, 36f, 36f), "loupe", Ui.Muted);
            input = field.gameObject.AddComponent<InputField>();
            var place = new Rect(74f, 0f, Inside - 200f, Ui.Touch);
            input.textComponent = Ui.Label(field.transform, place, "", Ui.Body);
            input.placeholder = Ui.Label(field.transform, place, "Nom ou code d'un joueur", Ui.Body, Ui.Muted);
            input.characterLimit = Protocol.MaxSearchLength;
            input.text = typed;
            input.onValueChanged.AddListener(text => typed = text);
            input.onSubmit.AddListener(_ => Search());
            bool isShown = asked.Length > 0 && typed.Trim() == asked;
            Ui.Button(panel, new Rect(Inside - 78f, Header, Ui.Touch, Ui.Touch), null, isShown ? Ui.Card : Ui.Accent, () =>
            {
                if (asked.Length > 0 && typed.Trim() == asked) typed = "";
                Search();
            }, Ui.Body, isShown ? "fermer" : "suivant");
        }

        void Search()
        {
            string text = typed.Trim();
            // Le même appui peut arriver deux fois : du clavier, puis du bouton.
            if (isWaiting && text == asked) return;
            asked = text;
            isWaiting = text.Length > 0;
            if (isWaiting) client.Do(ActionKind.SearchPlayers, text);
            Build();
        }

        /// <summary>Son code à donner, et la porte de ses réglages.</summary>
        void BuildCard(float top)
        {
            Ui.Label(panel, new Rect(28f, top - 4f, 380f, 38f), "Ton code, à donner à un ami", Ui.Small, Ui.Muted);
            Ui.Label(panel, new Rect(28f, top + 32f, 380f, 46f), client.MyCode.Length > 0 ? Protocol.CodePrefix + client.MyCode : "…", Ui.Body);
            Ui.Button(panel, new Rect(Inside - 292f, top - 4f, 310f, 84f), "Confidentialité", Ui.Card, () => ShowTab(PrivacyTab), Ui.Small, "cadenas");
        }

        /// <summary>Ce que les autres voient de soi. Le serveur applique ; l'écran ne fait que montrer.</summary>
        void BuildPrivacy()
        {
            const float choice = 150f;
            void Line(int row, string label, string detail, string[] choices, int current, Action<int> choose)
            {
                Image line = Ui.Box(panel, new Rect(18f, Header + row * RowStep, Inside, RowStep - 10f), Ui.Card);
                float left = Inside - 12f - choices.Length * choice;
                Ui.Label(line.transform, new Rect(24f, 6f, left - 24f, 50f), label, Ui.Small);
                Ui.Label(line.transform, new Rect(24f, 48f, left - 24f, 40f), detail, Ui.Small, Ui.Muted);
                for (int i = 0; i < choices.Length; i++)
                {
                    int picked = i;
                    Ui.Button(line.transform, new Rect(left + i * choice, 7f, choice - 6f, 88f), choices[i], i == current ? Ui.Accent : Ui.Card, () =>
                    {
                        if (picked != current) choose(picked);
                    }, Ui.Small);
                }
            }
            void Set(PrivacySetting setting, Audience audience) => client.Do(ActionKind.SetPrivacy, "", (int)setting * 4 + (int)audience);

            string[] all = { "Tous", "Amis", "Personne" };
            Audience place = client.Privacy[0], state = client.Privacy[1], requests = client.Privacy[2];
            Line(0, "Où je suis", place == Audience.Nobody ? "Personne ne te rejoint" : "La commune ou le quartier", new[] { "Amis", "Personne" }, place == Audience.Nobody ? 1 : 0,
                i => Set(PrivacySetting.Place, i == 0 ? Audience.Known : Audience.Nobody));
            Line(1, "Mon état", state == Audience.Nobody ? "Vu hors ligne" : "En ligne, absent", all, (int)state, i => Set(PrivacySetting.State, (Audience)i));
            Line(2, "Demandes", "Pour être ami", new[] { "Tous", "Croisés", "Personne" }, (int)requests, i => Set(PrivacySetting.Requests, (Audience)i));
            Line(3, "Me trouver par mon nom", client.IsFindable ? "Dans la recherche" : "Ton code marche toujours", new[] { "Oui", "Non" }, client.IsFindable ? 0 : 1,
                i => client.Do(ActionKind.SetFindable, "", i == 0 ? 1 : 0));
            Ui.Label(panel, new Rect(24f, Header + 4f * RowStep, Inside, 56f), "Dans la même rue, les autres te voient quand même.", Ui.Small, Ui.Muted);
        }

        // ---------------------------------------------------------------- Fiche

        void OpenProfile(string id, string name)
        {
            seenId = id;
            seenName = name;
            isReporting = isBlocking = false;
            cancelId = null;
            client.Do(ActionKind.SeePlayer, id);
            Build();
        }

        void CloseProfile()
        {
            seenId = null;
            Build();
        }

        void BuildProfile()
        {
            Ui.Button(panel, new Rect(18f, 14f, Ui.Touch, 88f), null, Ui.Card, () =>
            {
                if (!isReporting) seenId = null;
                isReporting = false;
                Build();
            }, Ui.Body, "precedent");
            Ui.CloseButton(panel, Width, Close);
            string id = seenId;
            if (isReporting)
            {
                Ui.Fit(Ui.Label(panel, new Rect(130f, 14f, Width - 270f, 88f), $"Signaler {seenName}", Ui.Heading));
                for (int i = 0; i < StreetHud.ReportReasons.Length; i++)
                {
                    int reason = i;
                    Ui.Button(panel, new Rect(18f, Header + 8f + i * 106f, Inside, Ui.Touch), StreetHud.ReportReasons[i], Ui.Card, () =>
                    {
                        client.Do(ActionKind.Report, id, reason);
                        isReporting = false;
                        Build();
                    });
                }
                return;
            }
            Ui.Label(panel, new Rect(130f, 14f, Width - 270f, 88f), "Fiche", Ui.Heading);
            PlayerCard card = client.Profile;
            if (card.Id != id || card.Status != ProfileState.Shown)
            {
                Ui.Label(panel, new Rect(40f, Header + 100f, Width - 80f, 120f), card.Id != id ? "…"
                    : card.Status == ProfileState.TooMany ? "Beaucoup de fiches d'un coup.\nAttends une minute." : "Ce joueur est introuvable.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }

            const float face = 230f, text = 18f + face + 28f;
            faces.Show(panel, new Rect(18f, Header + 8f, face, face), id, card.Look, 320);
            Ui.Fit(Ui.Label(panel, new Rect(text, Header + 4f, Width - text - 24f, 60f), card.Name, Ui.Heading));
            Ui.Label(panel, new Rect(text, Header + 62f, Width - text - 24f, 40f), Protocol.CodePrefix + card.Code, Ui.Small, Ui.Muted);
            // La liste d'amis est plus fraîche que la fiche.
            Friend friend = client.FindFriend(id);
            bool isFriend = friend != null && friend.State != FriendState.AskedMe;
            FriendState state = isFriend ? friend.State : card.State;
            if (state != FriendState.Hidden)
            {
                Ui.Box(panel, new Rect(text, Header + 118f, 22f, 22f), DotOf(state), "_rond");
                string where = isFriend && card.Place.Length > 0 && friend.IsHere ? $"{StateLabel(state)}, {card.Place}" : StateLabel(state);
                Ui.Fit(Ui.Label(panel, new Rect(text + 36f, Header + 106f, Width - text - 60f, 46f), where, Ui.Small));
            }
            if (isFriend && card.PersonaId.Length > 0)
            {
                string job = card.JobId.Length > 0 ? Job.Find(card.JobId)?.Name : null;
                Ui.Fit(Ui.Label(panel, new Rect(text, Header + 154f, Width - text - 24f, 40f), Persona.Find(card.PersonaId).Name + (job != null ? $", {job}" : ""), Ui.Small, Ui.Muted));
            }

            float y = Header + face + 28f;
            const float half = (Inside - 8f) / 2f;
            void Act(int side, bool isWide, string label, Color color, string icon, Action onClick) =>
                Ui.Button(panel, new Rect(18f + side * (half + 8f), y, isWide ? Inside : half, Ui.Touch), label, color, onClick, Ui.Body, icon);
            if (friend != null && friend.State == FriendState.AskedMe)
            {
                Act(0, false, "Accepter", Ui.Accent, "ok", () =>
                {
                    client.Do(ActionKind.AcceptFriend, id);
                    // Un ami en voit davantage.
                    client.Do(ActionKind.SeePlayer, id);
                });
                Act(1, false, "Refuser", Ui.Card, "fermer", () => client.Do(ActionKind.RemoveFriend, id));
            }
            else if (isFriend)
            {
                bool canJoin = friend.IsHere && friend.SharesPlace;
                if (canJoin) Act(0, false, "Rejoindre", Ui.Accent, "suivant", () =>
                {
                    client.Do(ActionKind.JoinFriend, id);
                    Close();
                });
                Act(canJoin ? 1 : 0, !canJoin, canJoin ? "Retirer" : "Retirer de mes amis", Ui.Card, "fermer", () => client.Do(ActionKind.RemoveFriend, id));
            }
            else if (card.IsAsked)
            {
                Ui.Label(panel, new Rect(18f, y, half, Ui.Touch), "Demande envoyée", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
                bool isSure = cancelId == id;
                Act(1, false, isSure ? "Oui, annuler" : "Annuler", isSure ? Ui.Red : Ui.Card, "fermer", () =>
                {
                    if (isSure) client.Do(ActionKind.CancelRequest, id);
                    cancelId = isSure ? null : id;
                    Build();
                });
            }
            else if (!card.TakesRequests) Ui.Label(panel, new Rect(18f, y, Inside, Ui.Touch), "Ses demandes d'ami sont fermées pour l'instant.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            else Act(0, true, "Demander en ami", Ui.Accent, "coeur", () =>
            {
                card.IsAsked = true;
                foreach (FoundPlayer found in client.Found)
                    if (found.Id == id) found.IsAsked = true;
                client.Do(ActionKind.AskFriend, id);
                Build();
            });
            y += 108f;
            Act(0, false, isBlocking ? "Oui, bloquer" : "Bloquer", isBlocking ? Ui.Red : Ui.Card, "alerte", () =>
            {
                if (isBlocking)
                {
                    client.Do(ActionKind.Block, id);
                    // Il ne doit plus rester dans les résultats affichés.
                    typed = asked = "";
                    CloseProfile();
                    return;
                }
                isBlocking = true;
                Build();
            });
            Act(1, false, "Signaler", Ui.Card, "drapeau", () =>
            {
                isReporting = true;
                Build();
            });
        }

        static Color DotOf(FriendState state) => state == FriendState.Online ? new Color(0.14f, 0.65f, 0.35f) : state == FriendState.Away ? new Color(0.94f, 0.63f, 0f) : new Color(0.6f, 0.64f, 0.69f);

        void BuildFound(float top)
        {
            string words = isWaiting ? "Recherche…"
                : client.FoundState == SearchState.TooShort ? $"Écris au moins {Protocol.MinSearchLength} lettres."
                : client.FoundState == SearchState.TooMany ? "Beaucoup de recherches d'un coup.\nAttends une minute."
                : client.Found.Count > 0 ? null
                : Protocol.ReadCode(asked) != null ? "Aucun joueur trouvé avec ce code."
                : "Personne à ce nom.\nDemande-lui son code, dans son menu Amis.";
            if (words != null)
            {
                Ui.Label(panel, new Rect(40f, top + 60f, Width - 80f, 120f), words, Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            bool hasMore = client.FoundState == SearchState.More;
            RectTransform list = Ui.Scroll(panel, new Rect(18f, top, Inside, Height - top - 16f), new Vector2(Inside, client.Found.Count * RowStep + (hasMore ? 60f : 0f)));
            for (int i = 0; i < client.Found.Count; i++) AddFound(list, client.Found[i], i * RowStep);
            if (hasMore) Ui.Label(list, new Rect(0f, client.Found.Count * RowStep, Inside, 50f), "Il y en a d'autres : ajoute le nom de famille.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }

        void AddFound(RectTransform list, FoundPlayer found, float y)
        {
            Image row = Ui.Box(list, new Rect(0f, y, Inside, RowStep - 10f), Ui.Card);
            Ui.MakeClickable(row, () => OpenProfile(found.Id, found.Name));
            faces.Show(row.transform, new Rect(9f, 9f, 84f, 84f), found.Id, found.Look, 128);
            Ui.Fit(Ui.Label(row.transform, new Rect(110f, 6f, 356f, 50f), found.Name, 30));
            Ui.Label(row.transform, new Rect(110f, 52f, 240f, 38f), Protocol.CodePrefix + found.Code, Ui.Small, Ui.Muted);
            if (found.State != FriendState.Hidden) Ui.Box(row.transform, new Rect(78f, 74f, 22f, 22f), DotOf(found.State), "_rond");
            Friend friend = null;
            foreach (Friend known in client.Friends)
                if (known.Id == found.Id) friend = known;
            var area = new Rect(Inside - 206f, 5f, 194f, Ui.Touch);
            if (friend != null && friend.State == FriendState.AskedMe) Answer(row, area, "Accepter", Ui.Accent, ActionKind.AcceptFriend, friend);
            else if (friend != null || found.IsAsked)
                Ui.Label(row.transform, area, friend != null ? "Déjà ami" : "Demande envoyée", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            else Ui.Button(row.transform, area, "Ajouter", Ui.Accent, () =>
            {
                found.IsAsked = true;
                client.Do(ActionKind.AskFriend, found.Id);
                Build();
            });
        }

        string HomeState
        {
            get
            {
                string state = $"{client.World.IsHomeOpen} {client.World.LendsBedAndShower} {client.World.Household.All.Count} {client.FlatVersion}";
                foreach (SimAgent sim in client.World.Sims) state += " " + sim.Id;
                return state;
            }
        }

        /// <summary>Qui peut entrer, et qui est là.</summary>
        void BuildHome()
        {
            shownHome = HomeState;
            World world = client.World;
            void Switch(float at, string label, string detail, bool isOn, bool open, bool lends)
            {
                Image row = Ui.Box(panel, new Rect(18f, at, Inside, RowStep - 10f), Ui.Card);
                Ui.Label(row.transform, new Rect(24f, 6f, 480f, 50f), label, Ui.Body);
                Ui.Label(row.transform, new Rect(24f, 52f, 480f, 38f), detail, Ui.Small, Ui.Muted);
                Ui.Button(row.transform, new Rect(Inside - 156f, 5f, 144f, Ui.Touch), isOn ? "Oui" : "Non", isOn ? Ui.Accent : Ui.Card, () =>
                    client.Do(ActionKind.SetAccess, "", (open ? 1 : 0) | (lends ? 2 : 0)));
            }
            bool isOpen = world.IsHomeOpen, isLent = world.LendsBedAndShower;
            Switch(Header, "Porte ouverte aux amis", isOpen ? "Ils entrent quand tu joues" : "Personne n'entre", isOpen, !isOpen, isLent);
            Switch(Header + RowStep, "Prêter le lit et la douche", isLent ? "Ils peuvent dormir chez toi" : "Le reste de la maison leur sert", isLent, isOpen, !isLent);

            Image mates = Ui.Box(panel, new Rect(18f, Header + 2f * RowStep, Inside, RowStep - 10f), Ui.Card);
            int living = world.Household.All.Count + (client.FlatmateId.Length > 0 && client.IsFlatHost ? 1 : 0);
            Ui.Label(mates.transform, new Rect(24f, 6f, 460f, 50f), "Ma maisonnée", Ui.Body);
            Ui.Label(mates.transform, new Rect(24f, 52f, 480f, 38f), client.FlatAsker.Length > 0 ? $"{client.FlatAsker} te propose d'habiter ensemble"
                : living == 0 ? "Vivre avec un proche ou un ami" : living == 1 ? "Une personne habite avec toi" : $"{living} personnes habitent avec toi", Ui.Small, client.FlatAsker.Length > 0 ? Ui.GoldEdge : Ui.Muted);
            Ui.Button(mates.transform, new Rect(Inside - 156f, 5f, 144f, Ui.Touch), "Voir", client.FlatAsker.Length > 0 ? Ui.Accent : Ui.Card, () => OnHousehold?.Invoke());

            const float top = Header + 3f * RowStep;
            Ui.Label(panel, new Rect(24f, top, Inside, 48f), $"Chez toi en ce moment : {world.VisitorCount}/{World.MaxVisitors}", Ui.Small, Ui.Muted);
            RectTransform list = Ui.Scroll(panel, new Rect(18f, top + 52f, Inside, Height - top - 68f), new Vector2(Inside, world.VisitorCount * RowStep));
            float y = 0f;
            foreach (SimAgent sim in world.Sims)
            {
                if (!sim.IsVisitor) continue;
                string id = sim.Id;
                Image row = Ui.Box(list, new Rect(0f, y, Inside, RowStep - 10f), Ui.Card);
                Ui.Label(row.transform, new Rect(24f, 0f, 380f, RowStep - 10f), sim.Name, Ui.Body);
                Ui.Button(row.transform, new Rect(Inside - 246f, 5f, 234f, Ui.Touch), "Faire sortir", Ui.Card, () => client.Do(ActionKind.SeeOff, id));
                y += RowStep;
            }
        }

        void AddRow(RectTransform list, Friend friend, float y)
        {
            Image row = Ui.Box(list, new Rect(0f, y, Inside, RowStep - 10f), Ui.Card);
            if (friend.State != FriendState.Blocked) Ui.MakeClickable(row, () =>
            {
                if (showFriend != null && client.Players.ContainsKey(friend.Id)) showFriend(friend);
                else OpenProfile(friend.Id, friend.Name);
            });
            Ui.Box(row.transform, new Rect(24f, 40f, 22f, 22f), DotOf(friend.State), "_rond");
            Ui.Fit(Ui.Label(row.transform, new Rect(64f, 6f, 300f, 50f), friend.Name, 30));
            Ui.Label(row.transform, new Rect(64f, 52f, 320f, 38f), StateLabel(friend.State), Ui.Small, Ui.Muted);

            var area = new Rect(Inside - 206f, 5f, 194f, Ui.Touch);
            if (friend.State == FriendState.Blocked) Answer(row, area, "Débloquer", Ui.Card, ActionKind.Unblock, friend);
            else if (friend.IsHere && friend.SharesPlace) Answer(row, area, "Rejoindre", Ui.Card, ActionKind.JoinFriend, friend);
        }

        void Answer(Image row, Rect area, string label, Color color, ActionKind kind, Friend friend) =>
            Ui.Button(row.transform, area, label, color, () =>
            {
                client.Do(kind, friend.Id);
                if (kind == ActionKind.JoinFriend) Close();
            });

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
