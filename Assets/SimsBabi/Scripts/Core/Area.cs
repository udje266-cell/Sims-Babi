using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Un quartier ou une cité d'une commune. Il a ses propres rues, mais les prix, les coupures et la couleur des woro-woros de sa commune.
    /// Son Id commence par celui de la commune : « cocody/papayes ».
    /// </summary>
    public sealed class Area : Commune
    {
        const char Slash = '/';

        public Commune Parent;

        /// <summary>Une cité fermée, avec ses maisons à vendre. Sinon un quartier ouvert.</summary>
        public bool IsEstate;

        /// <summary>Le bloc autour d'un centre commercial, à sa vraie place. On y vient faire ses courses ; rien n'y est à vendre.</summary>
        public bool IsCenter;

        /// <summary>Ce qui se vend dans une tranche, dans l'ordre des numéros : une maison toute faite, ou null pour un terrain vierge.</summary>
        public IReadOnlyList<HousingType?> Lots;

        /// <summary>Une cité s'agrandit par tranches, un quartier par îlots.</summary>
        public string BlockLabel(int block) => !IsEstate ? $"îlot {block}" : block == 1 ? "1re tranche" : $"{block}e tranche";

        /// <summary>Le nom à l'arrivée dans la rue : le premier îlot d'un quartier est le quartier lui-même.</summary>
        public string StreetName(int block) => IsEstate || block > 1 ? $"{Name}, {BlockLabel(block)}" : Name;

        /// <summary>La commune d'un lieu, d'après son Id ; une commune donne la sienne.</summary>
        public static string ParentId(string id)
        {
            int slash = id.IndexOf(Slash);
            return slash < 0 ? id : id.Substring(0, slash);
        }

        public static bool IsArea(string id) => id.IndexOf(Slash) >= 0;
    }

    /// <summary>Une adresse à vendre : la tranche et le numéro, dans un quartier ou une cité. Id : « cocody/papayes/3/7 ».</summary>
    public sealed class Lot : IEquatable<Lot>
    {
        public const int MaxBlocks = 9999;

        public Area Area { get; }

        /// <summary>À partir de 1, comme le numéro.</summary>
        public int Block { get; }
        public int Number { get; }

        /// <summary>La maison vendue avec, ou null pour un terrain vierge.</summary>
        public HousingType? Type => Area.Lots[Number - 1];
        public bool IsLand => Type == null;
        public string Id => $"{Area.Id}/{Block}/{Number}";
        public string Address => $"{Area.StreetName(Block)}, n° {Number}";

        public Lot(Area area, int block, int number)
        {
            Area = area;
            Block = block;
            Number = number;
        }

        /// <summary>Lit une adresse ; null si elle n'existe pas dans cette ville.</summary>
        public static Lot Parse(City city, string id)
        {
            string[] parts = (id ?? "").Split('/');
            if (parts.Length != 4 || !(city.FindPlace($"{parts[0]}/{parts[1]}") is Area area)) return null;
            if (!int.TryParse(parts[2], out int block) || !int.TryParse(parts[3], out int number)) return null;
            return block < 1 || block > MaxBlocks || number < 1 || number > area.Lots.Count ? null : new Lot(area, block, number);
        }

        public bool Equals(Lot other) => other != null && other.Area == Area && other.Block == Block && other.Number == Number;
        public override bool Equals(object other) => Equals(other as Lot);
        public override int GetHashCode() => Block * 31 + Number;
    }
}
