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
        int tab, shownVersion;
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
            if (open) Build();
        }

        public void Close() => panel.gameObject.SetActive(false);

        /// <summary>Refait la liste quand le serveur en envoie une nouvelle.</summary>
        public void Tick()
        {
            if (IsOpen && (shownVersion != client.FriendsVersion || tab == HomeTab && shownHome != HomeState)) Build();
        }

        void Build()
        {
            shownVersion = client.FriendsVersion;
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

            IReadOnlyList<Friend> people = tab == BlockedTab ? client.BlockedPlayers : client.Friends;
            if (people.Count == 0)
                Ui.Label(panel, new Rect(40f, 190f, Width - 80f, 160f), tab == BlockedTab
                    ? "Tu n'as bloqué personne."
                    : "Pas encore d'amis.\nDans la rue, touche un joueur pour le demander en ami.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
            RectTransform list = Ui.Scroll(panel, new Rect(18f, Header, Inside, Height - Header - 16f), new Vector2(Inside, people.Count * RowStep));
            for (int i = 0; i < people.Count; i++) AddRow(list, people[i], i * RowStep);
        }

        void ShowTab(int chosen)
        {
            tab = chosen;
            Build();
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
