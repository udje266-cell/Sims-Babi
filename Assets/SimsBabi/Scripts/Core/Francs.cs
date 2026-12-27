using System;
using System.Globalization;

namespace SimsBabi.Core
{
    /// <summary>Écrit une somme comme on la lit : « 25 000 F », sans jamais la couper en fin de ligne.</summary>
    public static class Francs
    {
        static readonly NumberFormatInfo Numbers = new NumberFormatInfo { NumberGroupSeparator = "\u00A0", NumberDecimalDigits = 0 };

        /// <summary>Additionne sans jamais devenir négatif : sert aux prix et aux comparaisons, qui tiennent dans un int. Le solde de La Vague, lui, n'a pas de plafond (Wave.Total).</summary>
        public static int Sum(long a, long b, long c = 0) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, a + b + c));

        public static string Of(long amount) => amount.ToString("N0", Numbers) + "\u00A0F";
    }
}
