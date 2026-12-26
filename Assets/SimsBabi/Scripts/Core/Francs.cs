using System.Globalization;

namespace SimsBabi.Core
{
    /// <summary>Écrit une somme comme on la lit : « 25 000 F », sans jamais la couper en fin de ligne.</summary>
    public static class Francs
    {
        static readonly NumberFormatInfo Numbers = new NumberFormatInfo { NumberGroupSeparator = "\u00A0", NumberDecimalDigits = 0 };

        public static string Of(int amount) => amount.ToString("N0", Numbers) + "\u00A0F";
    }
}
