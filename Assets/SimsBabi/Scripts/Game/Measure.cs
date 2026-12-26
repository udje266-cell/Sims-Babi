using System;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Une mesure du corps : un curseur, et une case où l'on tape le nombre exact.</summary>
    public sealed class Measure
    {
        readonly InputField field;
        readonly Slide slide;
        readonly Text limits;
        readonly string unit;
        int current, min, max;

        /// <param name="onChange">Reçoit un nombre toujours compris entre les limites.</param>
        public Measure(Transform parent, float y, string name, string unit, Action<int> onChange)
        {
            this.unit = unit;
            Ui.Label(parent, new Rect(32f, y + 4f, 150f, 52f), name, Ui.Body);
            limits = Ui.Label(parent, new Rect(32f, y + 54f, 210f, 36f), "", Ui.Small, Ui.Muted);
            slide = Slide.Add(parent, new Rect(240f, y, 348f, Ui.Touch), 0f, share => onChange(Mathf.RoundToInt(Mathf.Lerp(min, max, share))), false);
            Image box = Ui.Box(parent, new Rect(604f, y, 192f, Ui.Touch), Ui.Card);
            box.raycastTarget = true;
            field = box.gameObject.AddComponent<InputField>();
            field.textComponent = Ui.Label(box.transform, new Rect(24f, 0f, 90f, Ui.Touch), "", 36);
            field.contentType = InputField.ContentType.IntegerNumber;
            field.characterLimit = 3;
            Ui.Label(box.transform, new Rect(116f, 0f, 64f, Ui.Touch), unit, Ui.Body, Ui.Muted);
            field.onEndEdit.AddListener(typed =>
            {
                // Case vide ou nombre hors limites : on revient à une valeur possible.
                if (!int.TryParse(typed, out int value)) value = current;
                value = Mathf.Clamp(value, min, max);
                if (value == current) field.text = current.ToString();
                else onChange(value);
            });
        }

        public void Show(int value, int newMin, int newMax)
        {
            current = value;
            min = newMin;
            max = newMax;
            field.text = value.ToString();
            limits.text = $"{min} à {max} {unit}";
            slide.Move(Mathf.InverseLerp(min, max, value));
        }
    }
}
