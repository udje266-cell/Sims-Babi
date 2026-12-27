using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La garde-robe, chez soi : tout ce que le joueur possède. Le serveur vérifie que le vêtement est à lui.</summary>
    public sealed class ClosetPanel
    {
        const float Width = 760f, Height = 640f, Top = 212f;
        const int Columns = 3;
        static readonly string[] Names = { "Hauts", "Bas", "Chaussures" };

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly FittingRoom fitting;
        RectTransform panel;
        GarmentSlot slot;
        string drawn = "";

        public ClosetPanel(RectTransform parent, OnlineClient client, Shapes shapes)
        {
            root = parent;
            this.client = client;
            fitting = new FittingRoom(parent, shapes);
        }

        public bool IsOpen => panel != null;

        public void Toggle()
        {
            if (IsOpen) Close();
            else Draw();
        }

        public void Close()
        {
            RectTransform old = panel;
            panel = null;
            if (old != null) Object.Destroy(old.gameObject);
            fitting.Hide();
        }

        string State() => $"{slot} {client.LookVersion} {client.World.Closet.Garments.Count} {client.IsWaitingFor(ActionKind.Wear)}";

        public void Tick()
        {
            if (!IsOpen) return;
            if (State() != drawn) Draw();
            fitting.Tick();
        }

        void Draw()
        {
            float scrolled = panel != null && panel.name == slot.ToString() ? panel.GetComponentInChildren<ScrollRect>().content.anchoredPosition.y : 0f;
            RectTransform old = panel;
            panel = null;
            if (old != null) Object.Destroy(old.gameObject);
            drawn = State();
            PlayerLook look = client.Look;
            panel = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Height), Ui.Window, slot.ToString());
            RectTransform opened = panel;
            // Quitter la maison ferme aussi la garde-robe.
            panel.gameObject.AddComponent<PanelLife>().Gone = () => { if (panel == opened) Close(); };
            Ui.Icon(panel, new Rect(28f, 30f, 48f, 48f), "garderobe", Ui.GoldEdge);
            Ui.Label(panel, new Rect(92f, 8f, 320f, 92f), "Garde-robe", Ui.Heading);
            int owned = client.World.Closet.Garments.Count;
            Ui.Label(panel, new Rect(380f, 8f, 250f, 92f), $"{owned} pièce{(owned > 1 ? "s" : "")}", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            Ui.CloseButton(panel, Width, Close);
            const float tab = (Width - 36f) / 3f;
            for (int i = 0; i < Names.Length; i++)
            {
                var target = (GarmentSlot)i;
                Ui.Tab(panel, new Rect(18f + i * tab, 108f, tab - 8f, 88f), Names[i], slot == target, () => slot = target);
            }

            var garments = new List<Garment>();
            foreach (Garment garment in client.World.Closet.Garments)
                if (garment.Slot == slot && Outfit.ItemOf(look.Sex, garment) != null) garments.Add(garment);
            bool hidesLegs = Wardrobe.Tops(look.Sex % 2)[look.Top].CoversLegs && slot == GarmentSlot.Bottom;
            float list = Height - Top - 16f - (hidesLegs ? 50f : 0f);
            if (hidesLegs) Ui.Label(panel, new Rect(28f, Height - 60f, Width - 56f, 44f), "Ta robe cache le bas. Change de haut pour le voir.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            const float cell = (Width - 36f) / Columns, cellHeight = 208f;
            RectTransform rows = Ui.Scroll(panel, new Rect(18f, Top, Width - 36f, list), new Vector2(Width - 36f, Mathf.Max(list, (garments.Count + Columns - 1) / Columns * cellHeight)));
            rows.anchoredPosition = new Vector2(0f, scrolled);
            Garment worn = Garment.WornBy(look, slot);
            for (int i = 0; i < garments.Count; i++)
            {
                Garment garment = garments[i];
                var area = new Rect(i % Columns * cell + 4f, i / Columns * cellHeight + 4f, cell - 8f, cellHeight - 8f);
                Image card = Ui.Box(rows, area, Ui.Card);
                Ui.MakeClickable(card, () => Wear(garment));
                Outfit.Picture(card.transform, new Rect(8f, 6f, area.width - 16f, 134f), look.Sex, garment);
                Ui.Fit(Ui.Label(card.transform, new Rect(6f, 142f, area.width - 12f, 54f), Outfit.ItemOf(look.Sex, garment).Name, Ui.Small, null, TextAnchor.MiddleCenter));
                if (garment.Equals(worn)) Ui.Outline(rows, area, Ui.Accent);
            }
            fitting.Show(look, Width, "Ta tenue");
        }

        void Wear(Garment garment)
        {
            if (garment.Equals(Garment.WornBy(client.Look, garment.Slot)) || client.IsWaitingFor(ActionKind.Wear)) return;
            client.Do(ActionKind.Wear, garment.ToString());
        }
    }
}
