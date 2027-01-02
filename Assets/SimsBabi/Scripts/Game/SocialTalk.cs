using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>L'écran social, rubrique « Discussion » : tous les joueurs en ligne s'y écrivent, où qu'ils soient. Toucher un message ouvre la fiche de son auteur.</summary>
    public sealed partial class SocialScreen
    {
        const float TalkFoot = 120f, TalkHead = 104f, TalkName = 36f, TalkGap = 18f;
        static readonly Color Ours = new Color(0.16f, 0.42f, 0.86f);

        /// <summary>Ce qui est tapé, gardé si l'on change de rubrique.</summary>
        string drafted = "";

        /// <summary>La ville des jeunes n'en a pas.</summary>
        bool HasTalk => client.Town == Town.Main;

        string TalkKey => $"Talk {client.TownTalkVersion} {client.OnlineCount} {selectedId}";

        bool wroteBefore;

        void TickTalk()
        {
            if (section != Section.Talk) return;
            if (client.TownLines.Count > 0) client.TownReadAt = Math.Max(client.TownReadAt, client.TownLines[client.TownLines.Count - 1].At);
            if (wroteBefore != client.MayWrite) BuildTop();
        }

        void BuildTalk()
        {
            float inside = listWidth - 2f * Pad, view = body.sizeDelta.y - TalkHead - 8f;
            Ui.Fit(Ui.Label(body, new Rect(Pad + 4f, 20f, inside - 8f, 48f), "Discussion générale", Ui.Heading));
            int online = client.OnlineCount;
            Ui.Label(body, new Rect(Pad + 4f, 66f, inside - 8f, 34f), online > 1 ? $"{online} joueurs en ligne" : "Tu es seul en ligne pour l'instant", Ui.Small, Ui.Muted);
            IReadOnlyList<TownLine> lines = client.TownLines;
            if (lines.Count == 0)
            {
                Say("Personne n'a encore écrit.\nDis bonjour à tout le monde !", TalkHead + 60f);
                return;
            }
            // Déjà tout en bas, on y reste ; remonté pour relire, la liste ne bouge pas.
            bool wasLow = list == null || list.anchoredPosition.y >= list.sizeDelta.y - view - 40f;
            float scrolled = list != null ? list.anchoredPosition.y : 0f;
            list = Ui.Scroll(body, new Rect(Pad, TalkHead, inside, view), new Vector2(inside, view));
            float y = 8f;
            string before = null;
            foreach (TownLine line in lines)
            {
                bool isMine = line.Id == client.PlayerId;
                if (before != null && before != line.Id) y += TalkGap;
                string id = line.Id, name = line.Name;
                Image row = Ui.Box(list, new Rect(0f, y, inside, 40f), id == selectedId ? Chosen : new Color(1f, 1f, 1f, 0f));
                if (!isMine) Ui.MakeClickable(row, () => Select(id, name));
                float tall = 4f;
                if (before != line.Id)
                {
                    Text who = Ui.Label(row.transform, new Rect(12f, tall, inside - 130f, TalkName), isMine ? "Toi" : name, Ui.Small, isMine ? Ui.GoldEdge : Ours);
                    Ui.Fit(who);
                    Ui.Label(row.transform, new Rect(inside - 118f, tall, 106f, TalkName), HourOf(line.At), 22, Ui.Muted, TextAnchor.MiddleRight);
                    tall += TalkName;
                }
                before = line.Id;
                Text words = Ui.Label(row.transform, new Rect(12f, tall, inside - 24f, 40f), line.Text, Ui.Body, null, TextAnchor.UpperLeft);
                Vector2 size = Ui.Fit(words, inside - 24f);
                Ui.Place(words.rectTransform, new Rect(12f, tall, inside - 24f, size.y));
                tall += size.y + 6f;
                Ui.Place(row.rectTransform, new Rect(0f, y, inside, tall));
                y += tall + 2f;
            }
            float height = Mathf.Max(view, y + 8f);
            list.sizeDelta = new Vector2(inside, height);
            list.anchoredPosition = new Vector2(0f, wasLow ? height - view : Mathf.Clamp(scrolled, 0f, height - view));
        }

        /// <summary>L'heure du téléphone, pas celle du jeu.</summary>
        static string HourOf(long at) => DateTimeOffset.FromUnixTimeMilliseconds(at).ToLocalTime().ToString("HH:mm");

        /// <summary>Le champ pour écrire, ou les phrases toutes faites pour qui ne peut pas écrire librement.</summary>
        void BuildTalkFoot(float inside)
        {
            Ui.Clear(top);
            wroteBefore = client.MayWrite;
            const float y = (TalkFoot - Ui.Touch) / 2f;
            if (!client.MayWrite)
            {
                const float wide = 350f;
                RectTransform row = Ui.Scroll(top, new Rect(Pad, y, inside, Ui.Touch), new Vector2(Phrase.All.Count * (wide + 10f), Ui.Touch), true);
                for (int i = 0; i < Phrase.All.Count; i++)
                {
                    int number = i + 1;
                    Ui.Button(row, new Rect(i * (wide + 10f), 0f, wide, Ui.Touch), Phrase.All[i].Text, Ui.Card, () => client.Do(ActionKind.SayToTown, "", number), Ui.Small);
                }
                return;
            }
            Image field = Ui.Box(top, new Rect(Pad, y, inside - Ui.Touch - 10f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            var place = new Rect(26f, 0f, inside - Ui.Touch - 62f, Ui.Touch);
            input.textComponent = Ui.Label(field.transform, place, "", Ui.Body);
            input.placeholder = Ui.Label(field.transform, place, isCompact ? "Écris à tous…" : "Écris à tout le monde…", Ui.Body, Ui.Muted);
            input.customCaretColor = true;
            input.caretColor = Daylight.Ink;
            input.characterLimit = Protocol.MaxChatLength;
            EmojiPicker.AddTo(input);
            input.text = drafted;
            input.onValueChanged.AddListener(text => drafted = text);
            void Send()
            {
                string text = input.text.Trim();
                if (text.Length == 0) return;
                client.Do(ActionKind.SayToTown, text);
                input.text = drafted = "";
            }
            if (Desk.IsOn) input.onSubmit.AddListener(_ =>
            {
                Send();
                input.ActivateInputField();
            });
            Ui.Button(top, new Rect(Pad + inside - Ui.Touch, y, Ui.Touch, Ui.Touch), null, Ui.Accent, Send, Ui.Body, "suivant");
        }
    }
}
