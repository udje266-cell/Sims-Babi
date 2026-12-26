using System;
using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le choix des trois traits : à la création, ou à la première connexion d'un ancien personnage.</summary>
    public sealed class TraitPicker
    {
        const int Columns = 3;
        const float Row = 96f, Note = 76f;

        readonly Action changed;
        readonly List<Trait> chosen = new List<Trait>();
        RectTransform list;
        Trait last;
        bool isFull;

        /// <param name="onChange">Le choix a changé : l'écran se redessine.</param>
        public TraitPicker(Action onChange) => changed = onChange;

        public bool IsDone => chosen.Count == Trait.PerPerson;
        public string Ids => Traits.Join(chosen);

        /// <summary>« Encore 2 traits », pour le bouton qui attend.</summary>
        public string Missing => chosen.Count == Trait.PerPerson - 1 ? "Encore 1 trait" : $"Encore {Trait.PerPerson - chosen.Count} traits";

        public void Shuffle(System.Random random)
        {
            chosen.Clear();
            while (!IsDone)
            {
                Trait trait = Trait.All[random.Next(Trait.All.Count)];
                if (!chosen.Contains(trait) && !chosen.Exists(trait.IsOpposite)) chosen.Add(trait);
            }
            last = null;
            changed();
        }

        /// <summary>Trois colonnes à faire défiler au doigt, puis ce que veut dire le dernier trait touché.</summary>
        public void Draw(Transform parent, Rect area, bool isWoman)
        {
            float shown = area.height - Note, full = Mathf.Ceil(Trait.All.Count / (float)Columns) * Row, step = area.width / Columns;
            // La liste reste où elle était après chaque appui.
            Vector2 scrolled = list != null ? list.anchoredPosition : Vector2.zero;
            list = Ui.Scroll(parent, new Rect(area.x, area.y, area.width, shown), new Vector2(area.width, Mathf.Max(full, shown)));
            list.anchoredPosition = scrolled;
            for (int i = 0; i < Trait.All.Count; i++)
            {
                Trait trait = Trait.All[i];
                bool isChosen = chosen.Contains(trait);
                Image card = Ui.Box(list, new Rect(i % Columns * step, i / Columns * Row, step - 8f, Row - 8f), isChosen ? Ui.Selected : Ui.Card);
                Color tint = isChosen ? Ui.Ink : Color.white;
                Ui.Icon(card.transform, new Rect(18f, 24f, 40f, 40f), trait.Icon, tint);
                Ui.Fit(Ui.Label(card.transform, new Rect(68f, 0f, step - 84f, Row - 8f), trait.NameFor(isWoman), Ui.Small, tint));
                Ui.MakeClickable(card, () => Touch(trait));
            }
            string note = isFull ? "Trois traits, pas plus. Retire d'abord un trait." : last != null ? $"{last.NameFor(isWoman)} : {last.Description}" : "Choisis trois traits. Ils ne changeront plus.";
            Ui.Label(parent, new Rect(area.x, area.y + shown, area.width, Note), note, Ui.Small, isFull ? Ui.Warning : Ui.Muted, TextAnchor.MiddleCenter);
        }

        /// <summary>Un contraire prend la place de l'autre : personne n'est zen et nerveux à la fois.</summary>
        void Touch(Trait trait)
        {
            isFull = false;
            last = trait;
            if (!chosen.Remove(trait))
            {
                chosen.RemoveAll(trait.IsOpposite);
                if (IsDone) isFull = true;
                else chosen.Add(trait);
            }
            changed();
        }
    }
}
