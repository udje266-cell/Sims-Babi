using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Un texte de l'écran qui montre aussi les émojis : chacun garde sa place dans la ligne, et son image se pose dessus.</summary>
    public sealed class EmojiText : Text
    {
        /// <summary>Un peu plus grand que la place, comme sur un téléphone.</summary>
        const float Scale = 1.1f;

        List<int> shown;
        EmojiLayer layer;
        readonly List<(int Rank, Rect Place)> places = new List<(int, Rect)>();

        /// <summary>Rangs de ses émojis sur la planche, ou null.</summary>
        public IReadOnlyList<int> Shown => shown;

        public override string text
        {
            get => base.text;
            set
            {
                base.text = Emojis.Read(value, out List<int> found);
                if (found == null && shown == null) return;
                shown = found;
                if (layer == null) AddLayer();
                SetVerticesDirty();
            }
        }

        public override void SetVerticesDirty()
        {
            base.SetVerticesDirty();
            if (layer != null) layer.SetVerticesDirty();
        }

        void AddLayer()
        {
            var child = (RectTransform)new GameObject("Émojis", typeof(RectTransform)).transform;
            child.SetParent(transform, false);
            child.anchorMin = Vector2.zero;
            child.anchorMax = Vector2.one;
            child.pivot = rectTransform.pivot;
            child.offsetMin = child.offsetMax = Vector2.zero;
            layer = child.gameObject.AddComponent<EmojiLayer>();
            layer.raycastTarget = false;
            layer.Owner = this;
        }

        /// <summary>Où va chaque émoji, dans le repère du texte.</summary>
        internal IReadOnlyList<(int Rank, Rect Place)> Measure()
        {
            places.Clear();
            string written = base.text;
            if (shown == null || font == null || string.IsNullOrEmpty(written)) return places;
            TextGenerator lines = cachedTextGenerator;
            lines.PopulateWithErrors(written, GetGenerationSettings(rectTransform.rect.size), gameObject);
            float unit = 1f / pixelsPerUnit;
            IList<UICharInfo> letters = lines.characters;
            IList<UILineInfo> rows = lines.lines;
            int row = 0, next = 0;
            for (int i = 0; i < written.Length && i < letters.Count && rows.Count > 0 && next < shown.Count; i++)
            {
                while (row + 1 < rows.Count && rows[row + 1].startCharIdx <= i) row++;
                if (written[i] != Emojis.Mark) continue;
                int rank = shown[next++];
                float width = letters[i].charWidth * unit, height = rows[row].height * unit;
                // Hors de la place donnée au texte : pas écrit, donc pas dessiné.
                if (width <= 0f) continue;
                float side = Mathf.Min(width * Scale, height), x = letters[i].cursorPos.x * unit + width / 2f, y = rows[row].topY * unit - height / 2f;
                places.Add((rank, new Rect(x - side / 2f, y - side / 2f, side, side)));
            }
            return places;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            if (shown == null) return;
            // Les marques ne se voient pas : leurs quatre coins se rejoignent.
            IReadOnlyList<(int Rank, Rect Place)> hidden = Measure();
            UIVertex corner = default;
            for (int i = 0; i + 3 < mesh.currentVertCount; i += 4)
            {
                mesh.PopulateUIVertex(ref corner, i);
                Vector3 middle = corner.position;
                mesh.PopulateUIVertex(ref corner, i + 2);
                middle = (middle + corner.position) / 2f;
                bool isMark = false;
                foreach ((int _, Rect place) in hidden) isMark |= Mathf.Abs(middle.x - place.center.x) < place.width * 0.3f && Mathf.Abs(middle.y - place.center.y) < place.height * 0.6f;
                if (!isMark) continue;
                for (int k = i; k < i + 4; k++)
                {
                    mesh.PopulateUIVertex(ref corner, k);
                    corner.position = middle;
                    mesh.SetUIVertex(corner, k);
                }
            }
        }
    }

    /// <summary>Les images des émojis d'un texte, par-dessus lui. Elles suivent son défilement et sa transparence.</summary>
    public sealed class EmojiLayer : MaskableGraphic
    {
        internal EmojiText Owner;

        public override Texture mainTexture => Emojis.Sheet != null ? Emojis.Sheet : base.mainTexture;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Owner == null) return;
            var tint = new Color(1f, 1f, 1f, Owner.color.a);
            foreach ((int rank, Rect place) in Owner.Measure())
            {
                Rect from = Emojis.PlaceOf(rank);
                int first = mesh.currentVertCount;
                mesh.AddVert(new Vector3(place.xMin, place.yMin, 0f), tint, new Vector2(from.xMin, from.yMin));
                mesh.AddVert(new Vector3(place.xMin, place.yMax, 0f), tint, new Vector2(from.xMin, from.yMax));
                mesh.AddVert(new Vector3(place.xMax, place.yMax, 0f), tint, new Vector2(from.xMax, from.yMax));
                mesh.AddVert(new Vector3(place.xMax, place.yMin, 0f), tint, new Vector2(from.xMax, from.yMin));
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }
    }
}
