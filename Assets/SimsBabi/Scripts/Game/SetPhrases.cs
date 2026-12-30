using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les textes tout faits d'un joueur qui ne peut pas écrire : ils prennent la place des champs, partout où l'on s'adresse à quelqu'un.
    /// Le texte choisi part comme un texte tapé ; le serveur vérifie qu'il est dans la liste.
    /// </summary>
    public static class SetPhrases
    {
        const string ToldKey = "phrases_dites";
        const float Gap = 10f;

        /// <summary>L'explique une seule fois, au premier choix ouvert. Jamais la raison.</summary>
        public static void Explain()
        {
            if (Overlay.Current == null || PlayerPrefs.GetInt(ToldKey, 0) == 1) return;
            PlayerPrefs.SetInt(ToldKey, 1);
            Overlay.Current.Say("Ici, on parle avec des phrases toutes faites.");
        }

        public static List<string> Of(int topic)
        {
            var texts = new List<string>();
            foreach (Phrase phrase in Phrase.All)
                if (phrase.Topic == topic) texts.Add(phrase.Text);
            return texts;
        }

        /// <summary>Une liste de textes à toucher, qui défile s'il le faut.</summary>
        /// <param name="rowHeight">Assez haut pour deux lignes dans une colonne étroite.</param>
        public static void List(Transform parent, Rect area, IReadOnlyList<string> texts, float rowHeight, Action<string> onPick)
        {
            float step = rowHeight + Gap;
            RectTransform list = Ui.Scroll(parent, area, new Vector2(area.width, Mathf.Max(area.height, texts.Count * step - Gap)));
            for (int i = 0; i < texts.Count; i++)
            {
                string text = texts[i];
                Ui.Button(list, new Rect(0f, i * step, area.width, rowHeight), text, Ui.Card, () => onPick(text), Ui.Small);
            }
        }

        /// <summary>Une flèche de chaque côté du choix en cours : tient dans la colonne la plus étroite.</summary>
        /// <param name="chosen">Texte déjà choisi, ou vide.</param>
        /// <param name="hint">Ce que l'on lit tant que rien n'est choisi.</param>
        public static void Stepper(Transform parent, Rect area, IReadOnlyList<string> texts, string chosen, string hint, Action<string> onPick)
        {
            int index = -1;
            for (int i = 0; i < texts.Count; i++)
                if (texts[i] == chosen) index = i;
            Image middle = Ui.Box(parent, new Rect(area.x + Ui.Touch + 8f, area.y, area.width - 2f * (Ui.Touch + 8f), Ui.Touch), Ui.Card);
            Text shown = PaperCard.Shrink(Ui.Label(middle.transform, new Rect(12f, 0f, middle.rectTransform.sizeDelta.x - 24f, Ui.Touch), index < 0 ? hint : texts[index], Ui.Body, null, TextAnchor.MiddleCenter));
            void Turn(int by)
            {
                index = index < 0 ? by > 0 ? 0 : texts.Count - 1 : (index + by + texts.Count) % texts.Count;
                shown.text = texts[index];
                onPick(texts[index]);
            }
            Ui.MakeClickable(middle, () => Turn(1));
            Ui.Button(parent, new Rect(area.x, area.y, Ui.Touch, Ui.Touch), null, Ui.Card, () => Turn(-1), Ui.Body, "precedent");
            Ui.Button(parent, new Rect(area.x + area.width - Ui.Touch, area.y, Ui.Touch, Ui.Touch), null, Ui.Card, () => Turn(1), Ui.Body, "suivant");
        }
    }
}
