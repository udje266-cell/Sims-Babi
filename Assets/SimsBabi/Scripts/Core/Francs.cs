using System;
using System.Globalization;

namespace SimsBabi.Core
{
    /// <summary>Écrit une somme comme on la lit : « 25 000 F », sans jamais la couper en fin de ligne.</summary>
    public static class Francs
    {
        static readonly NumberFormatInfo Numbers = new NumberFormatInfo { NumberGroupSeparator = "\u00A0", NumberDecimalDigits = 0 };

        /// <summary>Additionne sans jamais devenir négatif : un joueur très riche s'arrête au plus grand nombre possible.</summary>
        public static int Sum(long a, long b, long c = 0) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, a + b + c));

        public static string Of(int amount) => amount.ToString("N0", Numbers) + "\u00A0F";
    }
}
