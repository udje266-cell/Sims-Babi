using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la rue : vie du joueur, discussion, amis et fiche d'un joueur.</summary>
    public sealed class StreetHud
    {
        const int ChatLines = 5;
        const float NoticeSeconds = 4f;
        static readonly string[] NeedIcons = { "faim", "energie", "hygiene", "vessie", "loisirs", "social" };
        static readonly string[] ReportReasons = { "Insultes", "Arnaque", "Harcèlement", "Autre" };
        static readonly Color Money = new Color(0.55f, 0.92f, 0.68f);

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly Text place, clock, money, notice;
        readonly Text[] chat = new Text[ChatLines];
        readonly List<string> lines = new List<string>();
        readonly Image[] needRings = new Image[Needs.Count];
        readonly GameObject offline, noticePanel, requestBadge;
        readonly Queue<string> notices = new Queue<string>();
        InputField input;
        RectTransform card;
        float noticeUntil;

        /// <summary>Prénoms et bulles, sous le reste de l'interface.</summary>
        public RectTransform Labels { get; }

        public StreetHud(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            Labels = Ui.Fill(parent, "Prénoms");
            root = Ui.Fill(parent, "Rue");

            RectTransform where = Ui.Anchored(root, new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(330f, 68f), Ui.Panel);
            Ui.Icon(where, new Rect(18f, 16f, 36f, 36f), "carte", Ui.Accent);
            place = Ui.Label(where, new Rect(66f, 0f, 256f, 68f), "", 26);

            RectTransform time = Ui.Anchored(root, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(330f, 68f), Ui.Panel);
            clock = Ui.Label(time, new Rect(0f, 0f, 330f, 68f), "", 26, null, TextAnchor.MiddleCenter);

            RectTransform purse = Ui.Anchored(root, Vector2.one, new Vector2(-20f, -16f), new Vector2(290f, 68f), Ui.Panel);
            Ui.Icon(purse, new Rect(18f, 14f, 40f, 40f), "argent", Money);
            money = Ui.Label(purse, new Rect(72f, 0f, 210f, 68f), "", 30);

            RectTransform needs = Ui.Anchored(root, Vector2.one, new Vector2(-20f, -96f), new Vector2(84f, 484f), Ui.Panel);
            for (int i = 0; i < needRings.Length; i++)
            {
                var area = new Rect(11f, 12f + i * 77f, 62f, 62f);
                Ui.Box(needs, area, new Color(1f, 1f, 1f, 0.12f), "_anneau");
                Image ring = needRings[i] = Ui.Box(needs, area, Color.white, "_anneau");
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                Ui.Icon(needs, new Rect(area.x + 17f, area.y + 17f, 28f, 28f), NeedIcons[i]);
            }

            BuildChat();

            RectTransform friends = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-20f, 16f), new Vector2(124f, 124f), Ui.Panel);
            Ui.MakeClickable(friends.GetComponent<Image>(), ToggleFriends);
            Ui.Icon(friends, new Rect(37f, 18f, 50f, 50f), "groupe");
            Ui.Label(friends, new Rect(0f, 78f, 124f, 36f), "Amis", 23, null, TextAnchor.MiddleCenter);
            requestBadge = Ui.Box(friends, new Rect(88f, 8f, 26f, 26f), Ui.Red, "_rond").gameObject;

            RectTransform toast = Ui.Anchored(root, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(620f, 58f), new Color(0.98f, 0.97f, 0.93f, 0.97f));
            toast.GetComponent<Image>().raycastTarget = false;
            notice = Ui.Label(toast, new Rect(14f, 0f, 592f, 58f), "", 24, new Color(0.1f, 0.18f, 0.25f), TextAnchor.MiddleCenter);
            noticePanel = toast.gameObject;
            noticePanel.SetActive(false);

            RectTransform lostPanel = Ui.Anchored(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(620f, 110f), Ui.Panel);
            offlineText = Ui.Label(lostPanel, new Rect(20f, 0f, 580f, 110f), "", 28, null, TextAnchor.MiddleCenter);
            offline = lostPanel.gameObject;

            client.ChatReceived += AddChat;
            client.NoticeReceived += notices.Enqueue;
        }

        readonly Text offlineText;

        void BuildChat()
        {
            RectTransform panel = Ui.Anchored(root, Vector2.zero, new Vector2(20f, 16f), new Vector2(620f, 242f), new Color(0.07f, 0.16f, 0.24f, 0.78f));
            for (int i = 0; i < ChatLines; i++) chat[i] = Ui.Label(panel, new Rect(20f, 8f + i * 32f, 585f, 32f), "", 21);
            Image field = Ui.Box(panel, new Rect(12f, 174f, 516f, 56f), Ui.Card);
            field.raycastTarget = true;
            input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(18f, 0f, 480f, 56f), "", 23);
            Text hint = Ui.Label(field.transform, new Rect(18f, 0f, 480f, 56f), "Dis quelque chose…", 23, Ui.Muted);
            input.placeholder = hint;
            input.characterLimit = Protocol.MaxChatLength;
            Ui.Button(panel, new Rect(538f, 174f, 70f, 56f), null, Ui.Accent, SendChat, 24, "suivant");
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

        static string Shorten(string line) => line.Length > 56 ? line.Substring(0, 55) + "…" : line;

        RectTransform OpenCard(Vector2 size)
        {
            CloseCard();
            card = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-160f, 16f), size, Ui.Panel, "Fiche");
            Ui.Button(card, new Rect(size.x - 70f, 12f, 58f, 52f), null, Ui.Card, CloseCard, 24, "fermer");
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
            RectTransform panel = OpenCard(new Vector2(420f, 330f));
            Ui.Label(panel, new Rect(24f, 10f, 310f, 56f), name, 32);
            Friend friend = null;
            foreach (Friend f in client.Friends)
                if (f.Id == id) friend = f;

            void Act(float y, string label, Color color, string icon, ActionKind kind) =>
                Ui.Button(panel, new Rect(16f, y, 388f, 70f), label, color, () => { client.Do(kind, id); CloseCard(); }, 25, icon);

            if (friend == null) Act(82f, "Demander en ami", Ui.Green, "coeur", ActionKind.AskFriend);
            else if (friend.State == FriendState.AskedMe) Act(82f, "Accepter la demande", Ui.Green, "ok", ActionKind.AcceptFriend);
            else Act(82f, "Retirer de mes amis", Ui.Card, "fermer", ActionKind.RemoveFriend);
            Act(162f, "Bloquer", Ui.Card, "alerte", ActionKind.Block);
            Ui.Button(panel, new Rect(16f, 242f, 388f, 70f), "Signaler", Ui.Red, () => ShowReport(id, name), 25, "drapeau");
        }

        void ShowReport(string id, string name)
        {
            RectTransform panel = OpenCard(new Vector2(420f, 410f));
            Ui.Label(panel, new Rect(24f, 10f, 320f, 56f), $"Signaler {name}", 27);
            for (int i = 0; i < ReportReasons.Length; i++)
            {
                int reason = i;
                Ui.Button(panel, new Rect(16f, 82f + i * 80f, 388f, 70f), ReportReasons[i], Ui.Card, () =>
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
            RectTransform panel = OpenCard(new Vector2(560f, 560f));
            Ui.Label(panel, new Rect(24f, 10f, 400f, 56f), "Mes amis", 32);
            if (client.Friends.Count == 0)
                Ui.Label(panel, new Rect(24f, 90f, 510f, 90f), "Touche un joueur dans la rue pour le demander en ami.", 24, Ui.Muted, TextAnchor.UpperLeft);
            RectTransform list = Ui.Scroll(panel, new Rect(16f, 80f, 528f, 464f), new Vector2(528f, client.Friends.Count * 80f));
            for (int i = 0; i < client.Friends.Count; i++)
            {
                Friend friend = client.Friends[i];
                Image row = Ui.Box(list, new Rect(0f, i * 80f, 528f, 72f), Ui.Card);
                Ui.Box(row.transform, new Rect(18f, 27f, 18f, 18f), friend.State == FriendState.Offline ? Ui.Muted : Ui.Green, "_rond");
                Ui.Label(row.transform, new Rect(52f, 0f, 270f, 72f), friend.Name, 26);
                if (friend.State == FriendState.Offline)
                {
                    Ui.Label(row.transform, new Rect(330f, 0f, 180f, 72f), "Hors ligne", 21, Ui.Muted, TextAnchor.MiddleCenter);
                    continue;
                }
                bool asked = friend.State == FriendState.AskedMe;
                Ui.Button(row.transform, new Rect(340f, 10f, 176f, 52f), asked ? "Accepter" : "Rejoindre", asked ? Ui.Green : Ui.Accent, () =>
                {
                    client.Do(asked ? ActionKind.AcceptFriend : ActionKind.JoinFriend, friend.Id);
                    CloseCard();
                }, 23);
            }
        }

        public void Tick(GameClock now)
        {
            place.text = client.InstanceName;
            clock.text = $"{now.DateLabel}   {now.TimeLabel}";
            LifeState life = client.Life;
            if (life != null)
            {
                money.text = Ui.Money(life.Money);
                for (int i = 0; i < needRings.Length; i++)
                {
                    needRings[i].fillAmount = life.Needs[i] / Needs.Max;
                    needRings[i].color = life.Needs[i] < 25f ? Ui.Red : life.Needs[i] < 55f ? Ui.Accent : new Color(0.3f, 0.82f, 0.45f);
                }
            }

            bool asked = false;
            foreach (Friend friend in client.Friends) asked |= friend.State == FriendState.AskedMe;
            if (requestBadge.activeSelf != asked) requestBadge.SetActive(asked);

            if (offline.activeSelf == client.IsConnected) offline.SetActive(!client.IsConnected);
            if (!client.IsConnected) offlineText.text = client.Refusal ?? "Connexion au quartier…";

            if (notices.Count > 0 && Time.unscaledTime > noticeUntil - NoticeSeconds + 1.2f)
            {
                notice.text = notices.Dequeue();
                noticeUntil = Time.unscaledTime + NoticeSeconds;
            }
            bool show = Time.unscaledTime < noticeUntil;
            if (noticePanel.activeSelf != show) noticePanel.SetActive(show);
        }
    }
}
