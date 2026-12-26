using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Amis, joueurs bloqués et compte. S'ouvre dans la maison comme dans la rue, sans passer par le téléphone du jeu.</summary>
    public sealed class FriendsPanel
    {
        const float Width = 720f, Height = 640f, Header = 116f, RowStep = 112f, Inside = Width - 36f;

        readonly OnlineClient client;
        readonly Action<Friend> showFriend;
        readonly Action openAccount;
        readonly RectTransform panel;
        bool isBlockedShown;
        int shownVersion;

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
                return false;
            }
        }

        public void Toggle()
        {
            bool open = !IsOpen;
            panel.gameObject.SetActive(open);
            isBlockedShown = false;
            if (open) Build();
        }

        public void Close() => panel.gameObject.SetActive(false);

        /// <summary>Refait la liste quand le serveur en envoie une nouvelle.</summary>
        public void Tick()
        {
            if (IsOpen && shownVersion != client.FriendsVersion) Build();
        }

        void Build()
        {
            shownVersion = client.FriendsVersion;
            Ui.Clear(panel);
            Ui.Tab(panel, new Rect(18f, 14f, 176f, 88f), "Amis", !isBlockedShown, () => ShowTab(false), "groupe");
            Ui.Tab(panel, new Rect(202f, 14f, 176f, 88f), "Bloqués", isBlockedShown, () => ShowTab(true));
            if (openAccount != null)
                Ui.Tab(panel, new Rect(386f, 14f, 206f, 88f), "Compte", false, () => { Close(); openAccount(); }, "cadenas");
            Ui.CloseButton(panel, Width, Close);

            IReadOnlyList<Friend> people = isBlockedShown ? client.BlockedPlayers : client.Friends;
            if (people.Count == 0)
                Ui.Label(panel, new Rect(40f, 190f, Width - 80f, 160f), isBlockedShown
                    ? "Tu n'as bloqué personne."
                    : "Pas encore d'amis.\nDans la rue, touche un joueur pour le demander en ami.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
            RectTransform list = Ui.Scroll(panel, new Rect(18f, Header, Inside, Height - Header - 16f), new Vector2(Inside, people.Count * RowStep));
            for (int i = 0; i < people.Count; i++) AddRow(list, people[i], i * RowStep);
        }

        void ShowTab(bool blocked)
        {
            isBlockedShown = blocked;
            Build();
        }

        void AddRow(RectTransform list, Friend friend, float y)
        {
            Image row = Ui.Box(list, new Rect(0f, y, Inside, RowStep - 10f), Ui.Card);
            if (showFriend != null && friend.State != FriendState.Blocked) Ui.MakeClickable(row, () => showFriend(friend));
            bool isOnline = friend.State == FriendState.Online;
            Ui.Box(row.transform, new Rect(24f, 40f, 22f, 22f), isOnline ? Ui.Gain : Ui.Disabled, "_rond");
            Ui.Label(row.transform, new Rect(64f, 6f, 300f, 50f), friend.Name, 30);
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
