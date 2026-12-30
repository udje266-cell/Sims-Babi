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
        string shownHome = "";
        const int FriendsTab = 0, BlockedTab = 1, HomeTab = 2;

        /// <summary>Ouvre la maisonnée depuis l'onglet « Porte ».</summary>
        public Action OnHousehold;

        public bool IsOpen => panel.gameObject.activeSelf;

        /// <param name="corner">Coin de l'écran auquel le panneau s'accroche.</param>
        /// <param name="onFriend">Touche d'un ami ; null si sa fiche ne peut pas s'ouvrir ici.</param>
        /// <param name="onAccount">Ouvre le compte ; null pour ne pas montrer l'onglet.</param>
        public FriendsPanel(Transform parent, OnlineClient client, Vector2 corner, Vector2 offset, Action<Friend> onFriend, Action onAccount)
        {
            this.client = client;
            showFriend = onFriend;
            openAccount = onAccount;
            panel = Ui.Anchored(parent, corner, offset, new Vector2(Width, Height), Ui.Window, "Amis");
            panel.gameObject.SetActive(false);
        }

        /// <summary>Vrai si quelqu'un attend une réponse.</summary>
        public bool HasRequest
        {
            get
            {
                foreach (Friend friend in client.Friends)
                    if (friend.State == FriendState.AskedMe) return true;
                return client.FlatAsker.Length > 0;
            }
        }

        public void Toggle()
        {
            bool open = !IsOpen;
            panel.gameObject.SetActive(open);
            tab = FriendsTab;
            typed = asked = "";
            if (open) Build();
        }

        public void Close() => panel.gameObject.SetActive(false);

        /// <summary>Refait la liste quand le serveur en envoie une nouvelle.</summary>
        public void Tick()
        {
            if (!IsOpen) return;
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
            Ui.Clear(panel);
            Ui.Tab(panel, new Rect(18f, 14f, 138f, 88f), "Amis", tab == FriendsTab, () => ShowTab(FriendsTab));
            Ui.Tab(panel, new Rect(162f, 14f, 138f, 88f), "Bloqués", tab == BlockedTab, () => ShowTab(BlockedTab));
            // Sa porte et son compte se règlent depuis chez soi.
            if (openAccount != null)
            {
                Ui.Tab(panel, new Rect(306f, 14f, 138f, 88f), "Porte", tab == HomeTab, () => ShowTab(HomeTab));
                Ui.Tab(panel, new Rect(450f, 14f, 138f, 88f), "Compte", false, () => { Close(); openAccount(); });
            }
            Ui.CloseButton(panel, Width, Close);
            if (tab == HomeTab)
            {
                BuildHome();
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
            IReadOnlyList<Friend> people = tab == BlockedTab ? client.BlockedPlayers : client.Friends;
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
            Build();
        }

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

        /// <summary>Son code à donner, et le droit d'être trouvé par son nom.</summary>
        void BuildCard(float top)
        {
            Ui.Label(panel, new Rect(28f, top - 4f, 380f, 38f), "Ton code, à donner à un ami", Ui.Small, Ui.Muted);
            Ui.Label(panel, new Rect(28f, top + 32f, 380f, 46f), client.MyCode.Length > 0 ? Protocol.CodePrefix + client.MyCode : "…", Ui.Body);
            bool isOn = client.IsFindable;
            Ui.Label(panel, new Rect(Inside - 366f, top - 4f, 240f, 84f), "Me trouver\npar mon nom", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            Ui.Button(panel, new Rect(Inside - 112f, top - 4f, 130f, 84f), isOn ? "Oui" : "Non", isOn ? Ui.Accent : Ui.Card, () => client.Do(ActionKind.SetFindable, "", isOn ? 0 : 1));
        }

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
            Ui.Fit(Ui.Label(row.transform, new Rect(24f, 6f, 430f, 50f), found.Name, 30));
            Ui.Label(row.transform, new Rect(24f, 52f, 430f, 38f), Protocol.CodePrefix + found.Code, Ui.Small, Ui.Muted);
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
            if (showFriend != null && friend.State != FriendState.Blocked) Ui.MakeClickable(row, () => showFriend(friend));
            bool isOnline = friend.State == FriendState.Online;
            Ui.Box(row.transform, new Rect(24f, 40f, 22f, 22f), isOnline ? Ui.Gain : Ui.Disabled, "_rond");
            Ui.Fit(Ui.Label(row.transform, new Rect(64f, 6f, 300f, 50f), friend.Name, 30));
            Ui.Label(row.transform, new Rect(64f, 52f, 320f, 38f), StateLabel(friend.State), Ui.Small, Ui.Muted);

            var area = new Rect(Inside - 206f, 5f, 194f, Ui.Touch);
            if (friend.State == FriendState.Blocked) Answer(row, area, "Débloquer", Ui.Card, ActionKind.Unblock, friend);
            else if (isOnline) Answer(row, area, "Rejoindre", Ui.Card, ActionKind.JoinFriend, friend);
            else if (friend.State == FriendState.AskedMe)
            {
                Answer(row, area, "Accepter", Ui.Accent, ActionKind.AcceptFriend, friend);
                Ui.Button(row.transform, new Rect(Inside - 308f, 5f, 94f, Ui.Touch), null, Ui.Card, () => client.Do(ActionKind.RemoveFriend, friend.Id), Ui.Body, "fermer");
            }
        }

        void Answer(Image row, Rect area, string label, Color color, ActionKind kind, Friend friend) =>
            Ui.Button(row.transform, area, label, color, () =>
            {
                client.Do(kind, friend.Id);
                if (kind == ActionKind.JoinFriend) Close();
            });

        static string StateLabel(FriendState state)
        {
            switch (state)
            {
                case FriendState.Online: return "En ligne";
                case FriendState.Jailed: return "En prison";
                case FriendState.AskedMe: return "Demande d'ami";
                case FriendState.Blocked: return "Vous ne vous voyez plus";
                default: return "Hors ligne";
            }
        }
    }
}
