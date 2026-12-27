using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le nom et la photo d'un vêtement, dans les magasins, le sac et la garde-robe.</summary>
    public static class Outfit
    {
        public static List<Wardrobe.Item> ListOf(int sex, GarmentSlot slot) =>
            slot == GarmentSlot.Top ? Wardrobe.Tops(sex % 2) : slot == GarmentSlot.Bottom ? Wardrobe.Bottoms(sex % 2) : Wardrobe.Shoes(sex % 2);

        /// <summary>Null si le catalogue n'a plus ce modèle.</summary>
        public static Wardrobe.Item ItemOf(int sex, Garment garment)
        {
            List<Wardrobe.Item> items = ListOf(sex, garment.Slot);
            return garment.Model < items.Count ? items[garment.Model] : null;
        }

        /// <summary>Les photos des tissus unis sont blanches : on les teint ici.</summary>
        public static Color TintOf(Wardrobe.Item item, byte color) => item.CanTint && color < Wardrobe.Fabrics.Count ? Wardrobe.Fabrics[color] : Color.white;

        public static Image Picture(Transform parent, Rect area, int sex, Garment garment, bool isLocked = false)
        {
            Wardrobe.Item item = ItemOf(sex, garment);
            if (item == null) return Ui.Icon(parent, area, "vetement", Ui.Muted);
            Image picture = Ui.Picture(parent, area, item.Picture);
            Color tint = TintOf(item, garment.Color);
            if (isLocked) tint.a = 0.35f;
            picture.color = tint;
            return picture;
        }

        public static PlayerLook Copy(PlayerLook look) => new PlayerLook
        {
            Sex = look.Sex, Skin = look.Skin, Eyes = look.Eyes, Brows = look.Brows, Hair = look.Hair, HairColor = look.HairColor, Beard = look.Beard,
            Top = look.Top, TopColor = look.TopColor, Bottom = look.Bottom, BottomColor = look.BottomColor, Shoes = look.Shoes, ShoesColor = look.ShoesColor,
            Height = look.Height, Weight = look.Weight, Shape = (byte[])look.Shape.Clone()
        };

        public static bool IsSame(PlayerLook a, PlayerLook b)
        {
            foreach (GarmentSlot slot in new[] { GarmentSlot.Top, GarmentSlot.Bottom, GarmentSlot.Shoes })
                if (!Garment.WornBy(a, slot).Equals(Garment.WornBy(b, slot))) return false;
            return true;
        }
    }
}
