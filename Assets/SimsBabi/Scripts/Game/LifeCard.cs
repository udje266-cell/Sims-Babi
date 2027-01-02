using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Carte du joueur, en bas à gauche : son visage, son humeur et ses cinq besoins.
    /// La vessie ne s'ajoute que quand elle presse ; au-dessus, ce que le joueur fait ou ce qui lui manque.
    /// </summary>
    public sealed class LifeCard
    {
        public const float Height = 172f;
        const float Face = 170f, Urgent = 40f;
        const float LowRow = Height + 26f, HighRow = LowRow + 88f, FeelingWidth = 372f;

        /// <summary>File d'attente : trois actions visibles, la prochaine en bas, juste au-dessus de celle en cours.</summary>
        const int Lines = 3;
        const float QueueRow = 64f, QueueTall = 58f, QueueWidth = 360f;
        readonly RectTransform line;
        readonly Action<int> onDrop;
        string shownLine = "";
        int rows;
        static readonly Color Bad = new Color(1f, 0.8f, 0.24f);

        static readonly NeedType[] Shown = { NeedType.Hunger, NeedType.Energy, NeedType.Hygiene, NeedType.Social, NeedType.Fun };
        static readonly string[] Icons = { "faim", "lit", "douche", "vessie", "humeur", "groupe" };

        readonly Image[] rings = new Image[Shown.Length];
        readonly Text[] names = new Text[Shown.Length];
        readonly Glass portrait;
        readonly Image smile;
        readonly Text activity;
        readonly RectTransform doing;
        readonly RectTransform feeling;
        float nextFeeling;
        readonly Text feelingText;
        readonly GameObject cancel, bladder, thought, request;
        readonly Image thoughtIcon, feelingIcon;
        readonly RawImage photo;

        /// <summary>Première hauteur libre au-dessus de la carte : l'occupation, la vessie et l'émotion restent visibles.</summary>
        public float FreeRow => feeling.gameObject.activeSelf ? feeling.anchoredPosition.y + 94f : HighRow + 8f + rows * QueueRow;

        public void ShowFace(Texture face)
        {
            photo.texture = face;
            photo.enabled = face != null;
        }

        /// <param name="onFace">Touche du portrait : amis, joueurs bloqués et compte.</param>
        /// <param name="onCharacter">Touche des besoins ou de l'émotion : les traits et ce qu'il ressent.</param>
        /// <param name="drop">Retire de la file l'action de ce numéro.</param>
        public LifeCard(Transform parent, string playerName, Texture face, bool isCompact, Action onFace, Action onCharacter, Action onCancel, Action<int> drop = null)
        {
            onDrop = drop;
            // Sur tablette, les menus prennent la place des noms : les icônes suffisent.
            float step = isCompact ? 68f : 108f, ring = isCompact ? 62f : 76f, width = Face + Shown.Length * step + 26f;
            RectTransform card = Ui.Anchored(parent, Vector2.zero, new Vector2(Ui.Margin, 16f), new Vector2(width, Height), Ui.Panel, "Joueur");

            portrait = Ui.Pane(card, new Rect(0f, 0f, Face, Height), Ui.Accent, 40f, Color.white);
            Ui.MakeClickable(portrait, onFace);
            RectTransform picture = Ui.Place(Ui.Rect(portrait.transform, "Visage"), new Rect(6f, 3f, Face - 12f, Face - 12f));
            photo = picture.gameObject.AddComponent<RawImage>();
            photo.raycastTarget = false;
            ShowFace(face);
            Ui.Pane(portrait.transform, new Rect(14f, Height - 48f, Face - 28f, 40f), new Color(0.08f, 0.13f, 0.2f, 0.92f), 20f, Color.clear);
            // Un prénom un peu long rétrécit, au lieu de passer à la ligne.
            Ui.Fit(Ui.Label(portrait.transform, new Rect(56f, Height - 48f, Face - 74f, 40f), Shorten(Protocol.FirstName(playerName)), Ui.Small, null, TextAnchor.MiddleCenter));
            Ui.Box(portrait.transform, new Rect(2f, Height - 54f, 52f, 52f), Color.white, "_rond");
            smile = Ui.Icon(portrait.transform, new Rect(4f, Height - 52f, 48f, 48f), "humeur");
            Image dot = Ui.Box(portrait.transform, new Rect(Face - 46f, 8f, 38f, 38f), Ui.Red, "_rond");
            Ui.Icon(dot.transform, new Rect(8f, 8f, 22f, 22f), "groupe");
            request = dot.gameObject;

            for (int i = 0; i < Shown.Length; i++)
            {
                float x = Face + 14f + i * step;
                rings[i] = Ui.Ring(card, new Rect(x + (step - ring) / 2f, isCompact ? (Height - ring) / 2f : 24f, ring, ring), Icons[(int)Shown[i]]);
                names[i] = Ui.Label(card, new Rect(x + 4f, 110f, step - 8f, 38f), isCompact ? "" : Needs.Label(Shown[i]), Ui.Small - 3, null, TextAnchor.MiddleCenter);
                Ui.Fit(names[i]);
            }

            Ui.MakeClickable(Ui.Box(card, new Rect(Face, 0f, width - Face, Height), Color.clear), onCharacter);

            // L'émotion la plus forte, au-dessus de l'occupation quand il y en a une.
            feeling = Ui.Capsule(parent, Vector2.zero, new Vector2(Ui.Margin, LowRow), new Vector2(FeelingWidth, 62f), "Émotion");
            feelingIcon = Ui.Icon(feeling, new Rect(22f, 13f, 36f, 36f), "humeur");
            feelingText = Ui.Label(feeling, new Rect(70f, 0f, FeelingWidth - 86f, 62f), "", Ui.Small);
            Ui.Fit(feelingText);
            Ui.MakeClickable(Ui.Box(feeling, new Rect(0f, -15f, FeelingWidth, Ui.Touch), Color.clear), onCharacter);

            // La vessie, en pastille au bord de la carte.
            RectTransform alert = Ui.Capsule(parent, Vector2.zero, new Vector2(Ui.Margin + width - 176f, Height + 26f), new Vector2(176f, 54f), "Vessie");
            alert.GetComponent<Glass>().color = Daylight.Red;
            Ui.Icon(alert, new Rect(20f, 10f, 34f, 34f), Icons[(int)NeedType.Bladder]);
            Ui.Label(alert, new Rect(64f, 0f, 104f, 54f), Needs.Label(NeedType.Bladder), Ui.Small);
            bladder = alert.gameObject;

            doing = Ui.Capsule(parent, Vector2.zero, new Vector2(Ui.Margin, Height + 26f), new Vector2(360f, 76f), "Occupation");
            activity = Ui.Label(doing, new Rect(28f, 0f, 250f, 76f), "", Ui.Small);
            // Croix dans une zone à toucher plus haute que la pastille.
            Image stop = Ui.Box(doing, new Rect(276f, -8f, Ui.Touch, Ui.Touch), Color.clear);
            Ui.Icon(stop.transform, new Rect(26f, 26f, 40f, 40f), "fermer");
            Ui.MakeClickable(stop, onCancel);
            cancel = stop.gameObject;
            line = Ui.Anchored(parent, Vector2.zero, new Vector2(Ui.Margin, HighRow), new Vector2(QueueWidth, 0f), Color.clear, "File");

            RectTransform bubble = Ui.Place(Ui.Rect(card, "Envie"), new Rect(Face - 26f, -66f, 62f, 62f));
            Ui.Box(bubble, new Rect(0f, 46f, 16f, 16f), Color.white, "_rond");
            Ui.Box(bubble, new Rect(0f, 0f, 62f, 62f), Color.white, "_rond");
            thoughtIcon = Ui.Icon(bubble, new Rect(12f, 12f, 38f, 38f), Icons[0], new Color(0.29f, 0.23f, 0.42f));
            thought = bubble.gameObject;
        }

        static string Shorten(string name) => name.Length > 11 ? name.Substring(0, 10) + "…" : name;

        /// <param name="hasRequest">Quelqu'un veut devenir ami.</param>
        public void Tick(SimAgent player, bool hasRequest)
        {
            Show(request, hasRequest);
            for (int i = 0; i < Shown.Length; i++)
            {
                float value = player.Needs[Shown[i]];
                rings[i].fillAmount = value / Needs.Max;
                Daylight.Paint(rings[i], Ui.Level(value));
                Daylight.Write(names[i], value < Urgent ? Ui.Level(value) : Color.white);
            }
            smile.color = portrait.color = Daylight.Level(player.Mood);

            bool isBusy = player.State != SimState.Idle;
            Show(doing.gameObject, isBusy);
            if (isBusy)
            {
                activity.text = player.ActivityLabel;
                Show(cancel, player.State != SimState.Away || player.Current?.Kind == OrderKind.Work);
            }
            ShowLine(player.Waiting);
            Show(bladder, player.Needs[NeedType.Bladder] < Urgent);

            NeedType lowest = player.Needs.Lowest;
            bool isLacking = !isBusy && player.Needs[lowest] < Urgent;
            Show(thought, isLacking);
            if (isLacking) thoughtIcon.sprite = Ui.Sprite(Icons[(int)lowest]);
            feeling.anchoredPosition = new Vector2(Ui.Margin, (isBusy || isLacking ? HighRow : LowRow) + rows * QueueRow);
        }

        /// <summary>Ce qu'il fera ensuite ; la croix retire une action sans toucher aux autres.</summary>
        void ShowLine(IReadOnlyList<QueuedOrder> waiting)
        {
            string now = "";
            foreach (QueuedOrder order in waiting) now += order.Ticket + " ";
            if (now == shownLine) return;
            shownLine = now;
            Ui.Clear(line);
            rows = Mathf.Min(waiting.Count, Lines);
            for (int i = 0; i < rows; i++)
            {
                QueuedOrder order = waiting[i];
                bool isLast = i == Lines - 1 && waiting.Count > Lines;
                RectTransform pill = Ui.Capsule(line, Vector2.zero, new Vector2(0f, i * QueueRow), new Vector2(QueueWidth, QueueTall), "Attend");
                Ui.Icon(pill, new Rect(18f, 12f, 34f, 34f), isLast ? "horloge" : order.Icon, Ui.GoldEdge);
                Ui.Fit(Ui.Label(pill, new Rect(64f, 0f, 216f, QueueTall), isLast ? $"Et {waiting.Count - i} autres" : order.Title, Ui.Small));
                if (isLast || onDrop == null) continue;
                Image drop = Ui.Box(pill, new Rect(QueueWidth - 84f, -3f, 84f, QueueRow), Color.clear);
                Ui.Icon(drop.transform, new Rect(28f, 18f, 28f, 28f), "fermer");
                Ui.MakeClickable(drop, () => onDrop(order.Ticket));
            }
        }

        /// <summary>L'émotion la plus forte, et combien d'autres avec elle.</summary>
        public void ShowFeeling(World world, bool isWoman)
        {
            // Deux fois par seconde suffit : une émotion ne change pas à chaque image.
            if (Time.unscaledTime < nextFeeling) return;
            nextFeeling = Time.unscaledTime + 0.5f;
            List<Feeling> now = world.Feelings.Now;
            bool isAsking = !world.Traits.AreChosen;
            Show(feeling.gameObject, isAsking || now.Count > 0);
            if (isAsking)
            {
                feelingText.text = "Choisis ton caractère";
                Daylight.Write(feelingText, Ui.GoldEdge);
                feelingIcon.sprite = Ui.Sprite("humeur");
            }
            if (isAsking || now.Count == 0) return;
            Emotion first = now[0].Emotion;
            feelingText.text = first.NameFor(isWoman) + (now.Count > 1 ? $" (+{now.Count - 1})" : "");
            Daylight.Write(feelingText, first.IsGood ? Color.white : Bad);
            feelingIcon.sprite = Ui.Sprite(first.Icon);
        }

        static void Show(GameObject target, bool isVisible)
        {
            if (target.activeSelf != isVisible) target.SetActive(isVisible);
        }
    }
}
