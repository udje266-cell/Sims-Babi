using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Discussion à voix haute : les dernières phrases entendues et un champ pour répondre. Sert dans la rue et dans une maison.</summary>
    public sealed class ChatBox
    {
        public const float Width = 640f, Height = 306f;

        // Une ligne plus longue passerait sur la suivante.
        const int Lines = 5, MaxLine = 44;

        readonly Text[] rows = new Text[Lines];
        readonly List<string> heard = new List<string>();
        readonly InputField input;
        readonly OnlineClient client;

        readonly RectTransform panel;

        public GameObject Root { get; }

        public ChatBox(Transform parent, OnlineClient client, Vector2 anchor, Vector2 offset, string invitation)
        {
            this.client = client;
            panel = Ui.Anchored(parent, anchor, offset, new Vector2(Width, Height), Ui.Panel, "Discussion");
            Root = panel.gameObject;
            for (int i = 0; i < Lines; i++) rows[i] = Ui.Label(panel, new Rect(22f, 8f + i * 37f, 600f, 37f), "", Ui.Small);
            Image field = Ui.Box(panel, new Rect(14f, 202f, 500f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(24f, 0f, 460f, Ui.Touch), "", Ui.Body);
            Text hint = Ui.Label(field.transform, new Rect(24f, 0f, 460f, Ui.Touch), invitation, Ui.Body, Ui.Muted);
            input.placeholder = hint;
            input.characterLimit = Protocol.MaxChatLength;
            Ui.Button(panel, new Rect(526f, 202f, 100f, Ui.Touch), null, Ui.Accent, Send, Ui.Body, "suivant");
        }

        public void MoveTo(Vector2 offset) => panel.anchoredPosition = offset;

        void Send()
        {
            string text = input.text.Trim();
            if (text.Length == 0) return;
            client.Do(ActionKind.Say, text);
            input.text = "";
        }

        public void Add(string author, string text)
        {
            string line = $"{author} : {text}";
            heard.Add(line.Length > MaxLine ? line.Substring(0, MaxLine - 1) + "…" : line);
            if (heard.Count > Lines) heard.RemoveAt(0);
            Refresh();
        }

        public void Clear()
        {
            heard.Clear();
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < Lines; i++) rows[i].text = i < heard.Count ? heard[i] : "";
        }
    }
}
