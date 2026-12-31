using System;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>À droite de l'écran, dans une maison : « Me voir » ramène à son personnage, puis viennent les étages, absents d'une maison de plain-pied.</summary>
    public sealed class FloorPicker
    {
        const float Width = 116f, Gap = 8f, Edge = 10f;

        readonly RectTransform parent;
        GameObject panel;
        HomeScene shown;
        int shownLevel, shownLowest, shownHighest;

        readonly Action onFind;

        public FloorPicker(RectTransform parent, Action onFind)
        {
            this.parent = parent;
            this.onFind = onFind;
        }

        static string Label(int level) => level < 0 ? "S-Sol" : level == 0 ? "RDC" : $"R+{level}";

        /// <param name="scene">La maison à l'écran, ou null dans la rue et sur la carte.</param>
        public void Tick(HomeScene scene)
        {
            int lowest = scene != null ? scene.LowestLevel : 0, highest = scene != null ? scene.HighestLevel : 0, level = scene != null ? scene.Level : 0;
            if (scene == shown && lowest == shownLowest && highest == shownHighest && level == shownLevel) return;
            shown = scene;
            shownLowest = lowest;
            shownHighest = highest;
            shownLevel = level;
            if (panel != null) UnityEngine.Object.Destroy(panel);
            panel = null;
            if (scene == null) return;
            // Avant d'acheter, on visite sans personnage.
            bool canFind = !scene.IsTour;
            int floors = highest > lowest ? highest - lowest + 1 : 0, first = canFind ? 1 : 0, count = floors + first;
            if (count == 0) return;
            float height = 2f * Edge + count * Ui.Touch + (count - 1) * Gap;
            RectTransform bar = Ui.Anchored(parent, new Vector2(1f, 0.5f), new Vector2(-Ui.Margin, 40f), new Vector2(Width + 2f * Edge, height), Ui.Panel, "Étages");
            panel = bar.gameObject;
            panel.transform.SetAsFirstSibling();
            if (canFind)
            {
                Image find = Ui.Button(bar, new Rect(Edge, Edge, Width, Ui.Touch), null, Ui.Accent, onFind);
                Ui.Icon(find.transform, new Rect((Width - 40f) / 2f, 8f, 40f, 40f), "loupe");
                Ui.Label(find.transform, new Rect(0f, 48f, Width, 36f), "Me voir", Ui.Small, null, TextAnchor.MiddleCenter);
            }
            // Le plus haut en haut.
            for (int i = 0; i < floors; i++)
            {
                int choice = highest - i;
                Ui.Tab(bar, new Rect(Edge, Edge + (i + first) * (Ui.Touch + Gap), Width, Ui.Touch), Label(choice), choice == level, () => scene.SetLevel(choice));
            }
        }
    }
}
