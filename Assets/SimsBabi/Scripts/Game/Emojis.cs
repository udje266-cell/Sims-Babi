using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les émojis, que l'écriture du jeu ne sait pas dessiner : une planche de petites images (Noto Emoji, licence libre) et la liste de ce qui s'y trouve, dans le même ordre
    /// (demandé par le créateur le 2 janvier 2027). La planche ne se charge qu'au premier émoji montré. Fabriquée par Outils/emojis.py.
    /// </summary>
    public static class Emojis
    {
        /// <summary>Ce qui tient la place d'un émoji dans une ligne : un tiret cadratin, large comme la lettre est haute. Il est caché (voir EmojiText).</summary>
        public const char Mark = '—';
        const int Cell = 40, Across = 51, Size = 2048;
        const char Joiner = '\u200d', Styled = '\ufe0f', Key = '\u20e3', FirstHigh = '\u2300', LastHigh = '\u33ff';

        static Dictionary<string, int> ranks;
        static int longest;
        static Texture2D sheet;

        public static Texture2D Sheet => sheet != null ? sheet : sheet = Resources.Load<Texture2D>("Icones/emojis_planche");

        /// <summary>La place d'un émoji sur la planche, de 0 à 1, l'origine en bas à gauche.</summary>
        public static Rect PlaceOf(int rank)
        {
            const float side = Cell / (float)Size;
            return new Rect(rank % Across * side, 1f - (rank / Across + 1) * side, side, side);
        }

        static void Load()
        {
            ranks = new Dictionary<string, int>();
            string[] lines = Resources.Load<TextAsset>("emojis").text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string emoji = lines[i].TrimEnd('\r');
                if (emoji.Length == 0 || ranks.ContainsKey(emoji)) continue;
                ranks.Add(emoji, i);
                longest = Mathf.Max(longest, emoji.Length);
            }
        }

        static bool MayHold(string text)
        {
            foreach (char one in text)
                if (char.IsSurrogate(one) || one == Styled || one == Key || one >= FirstHigh && one <= LastHigh) return true;
            return false;
        }

        /// <summary>Le texte à écrire, avec une marque à la place de chaque émoji ; leurs rangs sur la planche, dans l'ordre, ou null s'il n'y en a pas.</summary>
        public static string Read(string text, out List<int> found)
        {
            found = null;
            if (string.IsNullOrEmpty(text) || !MayHold(text)) return text;
            if (ranks == null) Load();
            var drawn = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length;)
            {
                int end = Match(text, i, out int rank);
                if (end > 0)
                {
                    (found = found ?? new List<int>()).Add(rank);
                    drawn.Append(Mark);
                    i = end;
                    continue;
                }
                char one = text[i];
                // Un émoji trop récent, ou coupé en deux : rien plutôt qu'un carré vide.
                if (one == Styled || one == Joiner || one == Key) i++;
                else if (char.IsSurrogate(one)) i += char.IsSurrogatePair(text, i) ? 2 : 1;
                else
                {
                    drawn.Append(one == Mark ? '–' : one);
                    i++;
                }
            }
            return drawn.ToString();
        }

        static bool IsTone(string text, int at) => at + 1 < text.Length && text[at] == '\ud83c' && text[at + 1] >= '\udffb' && text[at + 1] <= '\udfff';

        /// <summary>L'émoji qui commence ici, le plus long possible : la position juste après lui, ou 0.</summary>
        static int Match(string text, int from, out int rank)
        {
            rank = -1;
            char first = text[from];
            bool isPair = char.IsSurrogatePair(text, from);
            // Un chiffre, © ou une flèche ne deviennent des émojis que si on l'a demandé.
            if (!isPair && first < FirstHigh && !(from + 1 < text.Length && (text[from + 1] == Styled || text[from + 1] == Key))) return 0;
            var key = new StringBuilder();
            var ends = new List<int>();
            for (int i = from; i < text.Length && key.Length < longest; i++)
            {
                if (text[i] == Styled) continue;
                key.Append(text[i]);
                ends.Add(i + 1);
            }
            string all = key.ToString();
            int length = all.Length;
            while (length > 0 && !ranks.TryGetValue(all.Substring(0, length), out rank)) length--;
            if (length == 0) return 0;
            int end = ends[length - 1];
            // Une nuance ou une variante que la planche n'a pas : on garde l'émoji de base, et on passe le reste.
            while (end < text.Length)
            {
                if (text[end] == Styled) end++;
                else if (IsTone(text, end)) end += 2;
                else if (text[end] == Joiner && end + 1 < text.Length) end += 1 + (char.IsSurrogatePair(text, end + 1) ? 2 : 1);
                else break;
            }
            return end;
        }

        /// <summary>Découpe une suite d'émojis, pour le clavier d'émojis.</summary>
        public static List<(string Emoji, int Rank)> Split(string row)
        {
            if (ranks == null) Load();
            var all = new List<(string, int)>();
            for (int i = 0; i < row.Length;)
            {
                int end = Match(row, i, out int rank);
                if (end > 0) all.Add((row.Substring(i, end - i), rank));
                i = Mathf.Max(end, i + 1);
            }
            return all;
        }
    }
}
