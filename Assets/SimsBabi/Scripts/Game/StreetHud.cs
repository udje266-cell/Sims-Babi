using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la rue : besoins du joueur, discussion, amis et fiche d'un joueur.</summary>
    public sealed class StreetHud
    {
        // Une ligne plus longue passerait sur la suivante.
        const int ChatLines = 5, MaxLine = 44;
        static readonly string[] ReportReasons = { "Insultes", "Arnaque", "Harcèlement", "Autre" };
        const float RowHeight = 104f, HeaderHeight = 116f;

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly Text place;
        readonly Text[] chat = new Text[ChatLines];
        readonly List<string> lines = new List<string>();
        readonly NeedChips needs;
        readonly Purse purse;
        readonly GameObject requestBadge;
        InputField input;
        RectTransform card;

        public GameObject Root { get; }

        /// <summary>Prénoms et bulles, sous le reste de l'interface.</summary>
        public RectTransform Labels { get; }

        public StreetHud(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            root = Ui.Fill(parent, "Rue");
            Root = root.gameObject;
            Labels = Ui.Fill(root, "Prénoms");

            // Le lieu ; le toucher montre ou cache tous les besoins.
            RectTransform where = Ui.Capsule(root, new Vector2(0f, 1f), new Vector2(Ui.Margin + Purse.Width + 12f, -16f), new Vector2(400f, Purse.Height), "Lieu");
            Ui.Icon(where, new Rect(22f, 13f, 38f, 38f), "carte", Ui.GoldEdge);
            place = Ui.Label(where, new Rect(72f, 0f, 316f, Purse.Height), "", Ui.Body);
            // Zone à toucher plus haute que la pastille.
            Ui.MakeClickable(Ui.Box(where, new Rect(0f, -14f, 400f, Ui.Touch), Color.clear), () => needs.Toggle());
            needs = new NeedChips(root, 152f, Ui.Width < 1500f ? 2 : 3);
            purse = new Purse(root);

            BuildChat();

            RectTransform dock = Ui.Dock(root, 1f, -Ui.Margin, 2);
            Ui.DockButton(dock, 0, "Rentrer", "maison", () => client.Do(ActionKind.GoHome));
            Transform friends = Ui.DockButton(dock, 1, "Amis", "groupe", ToggleFriends);
            requestBadge = Ui.Box(friends, new Rect(82f, 8f, 28f, 28f), Ui.Accent, "_rond").gameObject;

            client.ChatReceived += AddChat;
        }

        void BuildChat()
        {
            RectTransform panel = Ui.Anchored(root, Vector2.zero, new Vector2(Ui.Margin, 16f), new Vector2(640f, 306f), Ui.Panel, "Discussion");
            for (int i = 0; i < ChatLines; i++) chat[i] = Ui.Label(panel, new Rect(22f, 8f + i * 37f, 600f, 37f), "", Ui.Small);
            Image field = Ui.Box(panel, new Rect(14f, 202f, 500f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(24f, 0f, 460f, Ui.Touch), "", Ui.Body);
            Text hint = Ui.Label(field.transform, new Rect(24f, 0f, 460f, Ui.Touch), "Dis quelque chose…", Ui.Body, Ui.Muted);
            input.placeholder = hint;
            input.characterLimit = Protocol.MaxChatLength;
            Ui.Button(panel, new Rect(526f, 202f, 100f, 86f), null, Ui.Accent, SendChat, Ui.Body, "suivant");
        }

        void SendChat()
        {
            string text = input.text.Trim();
            if (text.Length == 0) return;
            client.Do(ActionKind.Say, text);
            input.text = "";
        }

        void AddChat(RemotePlayer author, string text)
        {
            lines.Add($"{author.Name} : {text}");
            if (lines.Count > ChatLines) lines.RemoveAt(0);
            for (int i = 0; i < ChatLines; i++) chat[i].text = i < lines.Count ? Shorten(lines[i]) : "";
        }

        static string Shorten(string line) => line.Length > MaxLine ? line.Substring(0, MaxLine - 1) + "…" : line;

        RectTransform OpenCard(Vector2 size)
        {
            CloseCard();
            card = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), size, Ui.Window, "Fiche");
            Ui.CloseButton(card, size.x, CloseCard);
            return card;
        }

        void CloseCard()
        {
            if (card != null) UnityEngine.Object.Destroy(card.gameObject);
            card = null;
        }

        /// <summary>Fiche ouverte en touchant un joueur.</summary>
        public void ShowPlayer(string id, string name)
        {
            RectTransform panel = OpenCard(new Vector2(480f, HeaderHeight + 3f * RowHeight + 8f));
            Ui.Label(panel, new Rect(26f, 14f, 330f, 86f), name, Ui.Heading);
            Friend friend = null;
            foreach (Friend f in client.Friends)
                if (f.Id == id) friend = f;

            void Act(int row, string label, Color color, string icon, ActionKind kind) =>
                AddRow(panel, row, label, color, () => { client.Do(kind, id); CloseCard(); }, icon);

            if (friend == null) Act(0, "Demander en ami", Ui.Accent, "coeur", ActionKind.AskFriend);
            else if (friend.State == FriendState.AskedMe) Act(0, "Accepter la demande", Ui.Accent, "ok", ActionKind.AcceptFriend);
            else Act(0, "Retirer de mes amis", Ui.Card, "fermer", ActionKind.RemoveFriend);
            Act(1, "Bloquer", Ui.Card, "alerte", ActionKind.Block);
            AddRow(panel, 2, "Signaler", Ui.Red, () => ShowReport(id, name), "drapeau");
        }

        static void AddRow(RectTransform panel, int row, string label, Color color, Action onClick, string icon = null) =>
            Ui.Button(panel, new Rect(18f, HeaderHeight + row * RowHeight, 444f, Ui.Touch), label, color, onClick, Ui.Body, icon);

        void ShowReport(string id, string name)
        {
            RectTransform panel = OpenCard(new Vector2(480f, HeaderHeight + ReportReasons.Length * RowHeight + 8f));
            Ui.Label(panel, new Rect(26f, 14f, 330f, 86f), $"Signaler {name}", 30);
            for (int i = 0; i < ReportReasons.Length; i++)
            {
                int reason = i;
                AddRow(panel, i, ReportReasons[i], Ui.Card, () =>
                {
                    client.Do(ActionKind.Report, id, reason);
                    CloseCard();
                });
            }
        }

        void ToggleFriends()
        {
            if (card != null)
            {
                CloseCard();
                return;
            }
            RectTransform panel = OpenCard(new Vector2(620f, 640f));
            Ui.Label(panel, new Rect(26f, 14f, 440f, 86f), "Mes amis", Ui.Title);
            if (client.Friends.Count == 0)
                Ui.Label(panel, new Rect(26f, 126f, 568f, 100f), "Touche un joueur dans la rue pour le demander en ami.", Ui.Body, Ui.Muted, TextAnchor.UpperLeft);
            RectTransform list = Ui.Scroll(panel, new Rect(18f, HeaderHeight, 584f, 512f), new Vector2(584f, client.Friends.Count * 116f));
            for (int i = 0; i < client.Friends.Count; i++)
            {
                Friend friend = client.Friends[i];
                bool isOffline = friend.State == FriendState.Offline;
                Image row = Ui.Box(list, new Rect(0f, i * 116f, 584f, 106f), Ui.Card);
                Ui.Box(row.transform, new Rect(24f, 42f, 22f, 22f), isOffline ? Ui.Disabled : Ui.Gain, "_rond");
                Ui.Label(row.transform, new Rect(64f, 0f, 300f, 106f), friend.Name, 30, isOffline ? Ui.Muted : Color.white);
                if (isOffline)
                {
                    Ui.Label(row.transform, new Rect(372f, 0f, 190f, 106f), "Hors ligne", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
                    continue;
                }
                bool asked = friend.State == FriendState.AskedMe;
                Ui.Button(row.transform, new Rect(376f, 6f, 194f, 88f), asked ? "Accepter" : "Rejoindre", asked ? Ui.Accent : Ui.Card, () =>
                {
                    client.Do(asked ? ActionKind.AcceptFriend : ActionKind.JoinFriend, friend.Id);
                    CloseCard();
                });
            }
        }

        public void Tick(GameClock now)
        {
            place.text = client.InstanceName;
            World life = client.World;
            purse.Tick(life, now);
            if (life != null) needs.Tick(life.Player.Needs);

            bool asked = false;
            foreach (Friend friend in client.Friends) asked |= friend.State == FriendState.AskedMe;
            if (requestBadge.activeSelf != asked) requestBadge.SetActive(asked);
        }
    }
}
