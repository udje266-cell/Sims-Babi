using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Boutons d'étage, à droite de l'écran, chez soi, en visite et avant d'acheter. Absents d'une maison de plain-pied.</summary>
    public sealed class FloorPicker
    {
        const float Width = 116f, Gap = 8f, Edge = 10f;

        readonly RectTransform parent;
        GameObject panel;
        HomeScene shown;
        int shownLevel, shownLowest, shownHighest;

        public FloorPicker(RectTransform parent) => this.parent = parent;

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
            if (panel != null) Object.Destroy(panel);
            panel = null;
            if (highest == lowest) return;

            int count = highest - lowest + 1;
            float height = 2f * Edge + count * Ui.Touch + (count - 1) * Gap;
            RectTransform bar = Ui.Anchored(parent, new Vector2(1f, 0.5f), new Vector2(-Ui.Margin, 40f), new Vector2(Width + 2f * Edge, height), Ui.Panel, "Étages");
            panel = bar.gameObject;
            panel.transform.SetAsFirstSibling();
            // Le plus haut en haut.
            for (int i = 0; i < count; i++)
            {
                int choice = highest - i;
                Ui.Tab(bar, new Rect(Edge, Edge + i * (Ui.Touch + Gap), Width, Ui.Touch), Label(choice), choice == level, () => scene.SetLevel(choice));
            }
        }
    }
}
