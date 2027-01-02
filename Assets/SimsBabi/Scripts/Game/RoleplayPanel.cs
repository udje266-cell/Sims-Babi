using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Jouer son personnage : des gestes, des phrases toutes faites et l'action écrite, « Koffi cherche ses clés ».
    /// Sert dans la rue et à la maison. Un choix ferme la feuille : on veut voir son personnage le faire.
    /// </summary>
    public sealed class RoleplayPanel
    {
        enum Page { Gestures, Phrases, Act }

        const float Height = 650f, Pad = 20f, Gap = 10f, Head = 122f, TabWidth = 212f;

        static readonly (string Name, Gesture Gesture)[] Moves =
        {
            ("Saluer", Gesture.Wave), ("Danser", Gesture.Dance), ("Applaudir", Gesture.Clap),
            ("Rire", Gesture.Laugh), ("Refuser", Gesture.Refuse), ("Se fâcher", Gesture.Anger),
            ("Faire venir", Gesture.Beckon), ("Montrer du doigt", Gesture.Point), ("Lever les mains", Gesture.HandsUp),
            ("S'incliner", Gesture.Bow), ("Téléphoner", Gesture.OnPhone), ("S'adosser", Gesture.Lean),
        };

        static readonly string[] Examples =
        {
            "cherche ses clés", "regarde l'heure", "tend la main", "hausse les épaules", "compte sa monnaie", "attend quelqu'un",
            "sourit", "soupire", "s'essuie le front",
        };

        /// <summary>Couleur d'une action écrite : violette sur du blanc, plus claire sur un panneau sombre.</summary>
        public static readonly Color ActColor = new Color(0.43f, 0.18f, 0.72f);
        static readonly Color ActOnDark = new Color(0.84f, 0.74f, 1f);

        public static Color ActColorOn(Transform place) => Daylight.Covers(place) ? ActColor : ActOnDark;

        readonly OnlineClient client;
        readonly RectTransform root, body;
        readonly float width = Mathf.Min(1040f, Ui.Width - 2f * Ui.Margin);

        Page page;
        int topic;
        string targetId = "", targetName = "", typed = "";
        bool hasGestures, mayWrite;

        public bool IsOpen => root.gameObject.activeSelf;

        public RoleplayPanel(Transform parent, OnlineClient client)
        {
            this.client = client;
            root = Ui.Fill(parent, "Jouer");
            root.gameObject.AddComponent<Daylight>();
            // Toucher à côté ferme, sans assombrir : la rue reste visible.
            var around = root.gameObject.AddComponent<Image>();
            around.color = Color.clear;
            Ui.MakeClickable(around, Close);
            RectTransform window = Ui.Anchored(root, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(width, Height), Ui.Window, "Feuille");
            body = Ui.Fill(window, "Contenu");
            Ui.CloseButton(window, width, Close);
            root.gameObject.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        /// <param name="id">Joueur à qui les gestes s'adressent ; vide pour tout le monde autour.</param>
        public void Open(string id = "", string name = "")
        {
            targetId = id;
            targetName = name;
            // Le serveur n'accepte les gestes que dans la rue.
            hasGestures = CanGesture;
            if (id.Length > 0) page = Page.Gestures;
            if (!hasGestures && page == Page.Gestures) page = Page.Phrases;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            Build();
        }

        /// <summary>Droit aux phrases toutes faites, à la place du champ de la discussion.</summary>
        public void OpenPhrases()
        {
            page = Page.Phrases;
            Open();
        }

        public void Close() => root.gameObject.SetActive(false);

        bool CanGesture => client.IsInStreet && !client.IsVisiting;

        /// <summary>On est parti, monté en voiture, ou la personne visée n'est plus là : la feuille se range.</summary>
        public void Tick()
        {
            if (!IsOpen) return;
            if (client.IsDriving || hasGestures != CanGesture || mayWrite != client.MayWrite || targetId.Length > 0 && !client.Players.ContainsKey(targetId)) Close();
        }

        void Show(Page chosen)
        {
            page = chosen;
            Build();
        }

        void Build()
        {
            Ui.Clear(body);
            mayWrite = client.MayWrite;
            if (!mayWrite && page != Page.Gestures) SetPhrases.Explain();
            float x = Pad;
            void Tab(Page tab, string label, string icon)
            {
                Ui.Tab(body, new Rect(x, 14f, TabWidth, Ui.Touch), label, page == tab, () => Show(tab), icon);
                x += TabWidth + 8f;
            }
            if (hasGestures) Tab(Page.Gestures, "Gestes", "humeur");
            Tab(Page.Phrases, "Phrases", "message");
            Tab(Page.Act, "Action", "etoile");
            // Seuls les gestes visent quelqu'un ; ce que l'on dit ou écrit est pour tous.
            string to = page == Page.Gestures && targetId.Length > 0 ? $"À {Protocol.FirstName(targetName)}" : "Autour de toi";
            Ui.Fit(Ui.Label(body, new Rect(x + 8f, 14f, width - x - Ui.Touch - 40f, Ui.Touch), to, Ui.Small, Ui.Muted));

            if (page == Page.Gestures) BuildGestures();
            else if (page == Page.Phrases) BuildPhrases();
            else if (mayWrite) BuildAct();
            else BuildSetActs();
        }

        /// <summary>Une case de la grille qui remplit le bas de la feuille à partir de top.</summary>
        void Cell(int index, int columns, int rows, float top, string label, Action onClick)
        {
            float wide = (width - 2f * Pad - (columns - 1) * Gap) / columns, high = (Height - top - Pad - (rows - 1) * Gap) / rows;
            Ui.Button(body, new Rect(Pad + index % columns * (wide + Gap), top + index / columns * (high + Gap), wide, high), label, Ui.Card, onClick);
        }

        void BuildGestures()
        {
            for (int i = 0; i < Moves.Length; i++)
            {
                Gesture gesture = Moves[i].Gesture;
                Cell(i, 3, 4, Head, Moves[i].Name, () => Send(ActionKind.MakeGesture, targetId, (int)gesture));
            }
        }

        void BuildPhrases()
        {
            const float gap = 8f;
            float wide = (width - 2f * Pad - (Phrase.Topics.Length - 1) * gap) / Phrase.Topics.Length;
            for (int i = 0; i < Phrase.Topics.Length; i++)
            {
                int chosen = i;
                Ui.Tab(body, new Rect(Pad + i * (wide + gap), Head, wide, Ui.Touch), Phrase.Topics[i], i == topic, () =>
                {
                    topic = chosen;
                    Build();
                });
            }
            var numbers = new List<int>();
            for (int i = 0; i < Phrase.All.Count; i++)
                if (Phrase.All[i].Topic == topic) numbers.Add(i);
            // Quatre rangées tiennent ; un sujet plus fourni défile.
            float top = Head + Ui.Touch + 14f, half = (width - 2f * Pad - Gap) / 2f, view = Height - top - Pad, step = (view + Gap) / 4f;
            RectTransform list = Ui.Scroll(body, new Rect(Pad, top, width - 2f * Pad, view), new Vector2(width - 2f * Pad, (numbers.Count + 1) / 2 * step - Gap));
            for (int i = 0; i < numbers.Count; i++)
            {
                int number = numbers[i];
                Ui.Button(list, new Rect(i % 2 * (half + Gap), i / 2 * step, half, step - Gap), Phrase.All[number].Text, Ui.Card, () => Send(ActionKind.SayPhrase, "", number));
            }
        }

        /// <summary>Les actions toutes faites, pour qui ne peut pas écrire la sienne.</summary>
        void BuildSetActs()
        {
            const int columns = 3;
            for (int i = 0; i < SetTexts.Acts.Count; i++)
            {
                string act = SetTexts.Acts[i];
                Cell(i, columns, (SetTexts.Acts.Count + columns - 1) / columns, Head, act, () => Send(ActionKind.DoAct, act));
            }
        }

        void BuildAct()
        {
            float inside = width - 2f * Pad;
            Image field = Ui.Box(body, new Rect(Pad, Head, inside - Ui.Touch - Gap, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            Text who = Ui.Label(field.transform, new Rect(24f, 0f, 260f, Ui.Touch), Protocol.FirstName(client.PlayerName), Ui.Body, ActColor);
            float left = 24f + Mathf.Min(260f, who.preferredWidth) + 10f;
            Ui.Fit(who);
            var place = new Rect(left, 0f, inside - Ui.Touch - Gap - left - 20f, Ui.Touch);
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, place, "", Ui.Body);
            input.placeholder = Ui.Label(field.transform, place, "fait quoi ?", Ui.Body, Ui.Muted);
            input.customCaretColor = true;
            input.caretColor = Daylight.Ink;
            input.characterLimit = Protocol.MaxActLength;
            EmojiPicker.AddTo(input);
            input.text = typed;
            Text count = Ui.Label(body, new Rect(Pad + inside - 160f, Head + Ui.Touch + 8f, 156f, 40f), "", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            void Count() => count.text = $"{typed.Length} / {Protocol.MaxActLength}";
            Count();
            input.onValueChanged.AddListener(text =>
            {
                typed = text;
                Count();
            });
            input.onSubmit.AddListener(_ => SendAct());
            Ui.Button(body, new Rect(Pad + inside - Ui.Touch, Head, Ui.Touch, Ui.Touch), null, Ui.Accent, SendAct, Ui.Body, "suivant");
            Ui.Label(body, new Rect(Pad + 4f, Head + Ui.Touch + 8f, inside - 180f, 40f), "Touche un exemple, ou écris le tien.", Ui.Small, Ui.Muted);
            for (int i = 0; i < Examples.Length; i++)
            {
                string example = Examples[i];
                // L'exemple se pose dans le champ : on peut encore le changer avant de l'envoyer.
                Cell(i, 3, 3, Head + Ui.Touch + 62f, example, () => input.text = example);
            }
        }

        void SendAct()
        {
            string text = typed.Trim();
            // Le même appui peut arriver deux fois : du clavier, puis du bouton.
            if (text.Length == 0 || !IsOpen) return;
            typed = "";
            Send(ActionKind.DoAct, text);
        }

        void Send(ActionKind kind, string text, int number = 0)
        {
            Close();
            client.Do(kind, text, number);
        }
    }
}
