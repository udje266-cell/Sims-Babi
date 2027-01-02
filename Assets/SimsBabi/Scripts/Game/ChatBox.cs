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
        readonly List<(string Text, bool IsAct)> heard = new List<(string, bool)>();
        readonly Color plain, act;
        readonly InputField input;
        readonly GameObject writing, choosing;
        readonly OnlineClient client;

        readonly RectTransform panel;

        public GameObject Root { get; }

        /// <param name="onPlay">Ouvre les gestes, les phrases et l'action écrite ; null pour ne pas montrer le bouton.</param>
        /// <param name="onPhrases">Ouvre les phrases toutes faites, à la place du champ, pour qui ne peut pas écrire.</param>
        public ChatBox(Transform parent, OnlineClient client, Vector2 anchor, Vector2 offset, string invitation, Action onPhrases, Action onPlay = null)
        {
            this.client = client;
            panel = Ui.Anchored(parent, anchor, offset, new Vector2(Width, Height), Ui.Panel, "Discussion");
            Root = panel.gameObject;
            for (int i = 0; i < Lines; i++) rows[i] = Ui.Label(panel, new Rect(22f, 8f + i * 37f, 600f, 37f), "", Ui.Small);
            plain = rows[0].color;
            act = RoleplayPanel.ActColorOn(panel);
            float wide = onPlay != null ? 398f : 500f;
            RectTransform free = Ui.Fill(panel, "Champ"), set = Ui.Fill(panel, "Phrases");
            writing = free.gameObject;
            choosing = set.gameObject;
            Ui.Button(set, new Rect(14f, 202f, onPlay != null ? 510f : Width - 28f, Ui.Touch), "Choisir une phrase", Ui.Accent, onPhrases, Ui.Body, "message");
            Image field = Ui.Box(free, new Rect(14f, 202f, wide, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(24f, 0f, wide - 40f, Ui.Touch), "", Ui.Body);
            Text hint = Ui.Label(field.transform, new Rect(24f, 0f, wide - 40f, Ui.Touch), invitation, Ui.Body, Ui.Muted);
            input.placeholder = hint;
            input.characterLimit = Protocol.MaxChatLength;
            EmojiPicker.AddTo(input);
            // Au clavier, Entrée envoie.
            if (Desk.IsOn) input.onSubmit.AddListener(_ => Send());
            if (onPlay != null)
            {
                Ui.Button(free, new Rect(422f, 202f, Ui.Touch, Ui.Touch), null, Ui.Card, onPlay, Ui.Body, "humeur");
                Ui.Button(set, new Rect(Width - 14f - Ui.Touch, 202f, Ui.Touch, Ui.Touch), null, Ui.Card, onPlay, Ui.Body, "humeur");
            }
            Ui.Button(free, new Rect(526f, 202f, 100f, Ui.Touch), null, Ui.Accent, Send, Ui.Body, "suivant");
            Tick();
        }

        /// <summary>Le serveur dit à tout moment si le joueur peut écrire.</summary>
        public void Tick()
        {
            if (writing.activeSelf != client.MayWrite) writing.SetActive(client.MayWrite);
            if (choosing.activeSelf == client.MayWrite) choosing.SetActive(!client.MayWrite);
        }

        /// <summary>Prêt à écrire, sans cliquer.</summary>
        public void Focus()
        {
            if (writing.activeInHierarchy) input.ActivateInputField();
        }

        public void MoveTo(Vector2 offset) => panel.anchoredPosition = offset;

        void Send()
        {
            string text = input.text.Trim();
            if (text.Length == 0 || !client.MayWrite) return;
            client.Do(ActionKind.Say, text);
            input.text = "";
        }

        public void Add(string author, string text)
        {
            string line = $"{author} : {text}";
            Push(line.Length > MaxLine ? line.Substring(0, char.IsHighSurrogate(line[MaxLine - 2]) ? MaxLine - 2 : MaxLine - 1) + "…" : line, false);
            Refresh();
        }

        /// <summary>Une action écrite, « Koffi cherche ses clés » : sans deux-points et d'une autre couleur. À la maison elle n'a pas de bulle, on la montre donc entière.</summary>
        public void AddAct(string name, string text)
        {
            string left = $"{Protocol.FirstName(name)} {text}";
            while (left.Length > MaxLine)
            {
                int cut = left.LastIndexOf(' ', MaxLine);
                if (cut <= 0) cut = char.IsHighSurrogate(left[MaxLine - 1]) ? MaxLine - 1 : MaxLine;
                Push(left.Substring(0, cut), true);
                left = left.Substring(cut).TrimStart();
            }
            if (left.Length > 0) Push(left, true);
            Refresh();
        }

        void Push(string line, bool isAct)
        {
            heard.Add((line, isAct));
            if (heard.Count > Lines) heard.RemoveAt(0);
        }

        public void Clear()
        {
            heard.Clear();
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < Lines; i++)
            {
                rows[i].text = i < heard.Count ? heard[i].Text : "";
                rows[i].color = i < heard.Count && heard[i].IsAct ? act : plain;
            }
        }
    }
}
