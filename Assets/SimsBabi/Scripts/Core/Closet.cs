using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    public enum GarmentSlot : byte { Top, Bottom, Shoes }

    /// <summary>Un vêtement : son emplacement, son rang dans la liste du catalogue et sa couleur.</summary>
    public readonly struct Garment : IEquatable<Garment>
    {
        public readonly GarmentSlot Slot;
        public readonly byte Model, Color;

        public Garment(GarmentSlot slot, byte model, byte color)
        {
            Slot = slot;
            Model = model;
            Color = color;
        }

        public bool Equals(Garment other) => Slot == other.Slot && Model == other.Model && Color == other.Color;
        public override bool Equals(object other) => other is Garment garment && Equals(garment);
        public override int GetHashCode() => (int)Slot << 16 | Model << 8 | Color;

        /// <summary>« emplacement.modèle.couleur »</summary>
        public override string ToString() => $"{(int)Slot}.{Model}.{Color}";

        public static bool TryParse(string text, out Garment garment)
        {
            string[] part = text.Split('.');
            garment = default;
            if (part.Length != 3 || !byte.TryParse(part[0], out byte slot) || slot > 2 || !byte.TryParse(part[1], out byte model) || !byte.TryParse(part[2], out byte color)) return false;
            garment = new Garment((GarmentSlot)slot, model, color);
            return true;
        }

        public static Garment WornBy(PlayerLook look, GarmentSlot slot) =>
            slot == GarmentSlot.Top ? new Garment(slot, look.Top, look.TopColor)
            : slot == GarmentSlot.Bottom ? new Garment(slot, look.Bottom, look.BottomColor) : new Garment(slot, look.Shoes, look.ShoesColor);

        public void PutOn(PlayerLook look)
        {
            switch (Slot)
            {
                case GarmentSlot.Top: (look.Top, look.TopColor) = (Model, Color); break;
                case GarmentSlot.Bottom: (look.Bottom, look.BottomColor) = (Model, Color); break;
                default: (look.Shoes, look.ShoesColor) = (Model, Color); break;
            }
        }
    }

    /// <summary>La garde-robe du joueur : tout ce qu'il a le droit de porter. La tenue de départ en fait partie.</summary>
    public sealed class Closet
    {
        /// <summary>Le nombre de pièces tient dans un octet du paquet.</summary>
        public const int Capacity = 200;

        static readonly byte[,] StartModels = { { byte.MaxValue, byte.MaxValue, byte.MaxValue }, { byte.MaxValue, byte.MaxValue, byte.MaxValue } };

        readonly List<Garment> garments = new List<Garment>();
        public IReadOnlyList<Garment> Garments => garments;
        public bool IsFull => garments.Count >= Capacity;
        public bool Has(Garment garment) => garments.Contains(garment);

        /// <summary>À la création, seuls les premiers modèles de chaque liste sont offerts ; les autres s'achètent.</summary>
        public static int StartCount(int sex, GarmentSlot slot) => StartModels[sex % 2, (int)slot];

        internal static void SetStart(int sex, GarmentSlot slot, byte count) => StartModels[sex, (int)slot] = count;

        /// <summary>Ramène une tenue de départ aux modèles offerts.</summary>
        public static void KeepToStart(PlayerLook look)
        {
            look.Sex %= 2;
            foreach (GarmentSlot slot in new[] { GarmentSlot.Top, GarmentSlot.Bottom, GarmentSlot.Shoes })
            {
                Garment worn = Garment.WornBy(look, slot);
                int count = StartCount(look.Sex, slot);
                if (worn.Model >= count) new Garment(slot, (byte)(worn.Model % count), worn.Color).PutOn(look);
            }
        }

        internal bool Add(Garment garment)
        {
            if (Has(garment)) return false;
            garments.Add(garment);
            return true;
        }

        /// <summary>Ce que l'on porte est toujours à soi.</summary>
        internal bool AddWorn(PlayerLook look)
        {
            bool isNew = false;
            foreach (GarmentSlot slot in new[] { GarmentSlot.Top, GarmentSlot.Bottom, GarmentSlot.Shoes }) isNew |= Add(Garment.WornBy(look, slot));
            return isNew;
        }

        internal void SaveTo(SaveData data)
        {
            data.closet = new List<string>();
            foreach (Garment garment in garments) data.closet.Add(garment.ToString());
        }

        internal void LoadFrom(SaveData data)
        {
            garments.Clear();
            if (data.closet == null) return;
            foreach (string text in data.closet)
                if (Garment.TryParse(text, out Garment garment)) Add(garment);
        }
    }
}
