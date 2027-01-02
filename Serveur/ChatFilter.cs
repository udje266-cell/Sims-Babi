using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SimsBabi.Server
{
    /// <summary>
    /// Nettoie les messages : insultes masquées, liens et numéros de téléphone retirés
    /// (le numéro et le lien sont les deux outils des arnaqueurs).
    /// </summary>
    public sealed class ChatFilter
    {
        const string Mask = "•••";
        static readonly Regex Links = new Regex(@"(https?://|www\.)\S+|\b[\w-]+\.(com|net|org|ci|fr|me|ly|app|link|xyz|info)\b\S*", RegexOptions.IgnoreCase);
        static readonly Regex Phones = new Regex(@"(?:\+|\b)\d(?:[\s.\-]?\d){7,}");
        static readonly Regex Words = new Regex(@"[^\s,;:?]+");

        readonly HashSet<string> forbidden = new HashSet<string>();

        public ChatFilter(IEnumerable<string> words)
        {
            foreach (string line in words)
            {
                string word = line.Trim();
                if (word.Length > 0 && word[0] != '#') forbidden.Add(Simplify(word));
            }
        }

        public static ChatFilter FromFile(string path) => new ChatFilter(File.ReadAllLines(path));

        public string Clean(string text)
        {
            var visible = new StringBuilder();
            foreach (char c in text)
                // Le liant reste entre deux émojis : sans lui, un cœur en feu devient un cœur puis un feu. Ailleurs, il servirait à couper un mot interdit.
                if (!char.IsControl(c) && (char.GetUnicodeCategory(c) != UnicodeCategory.Format || c == '\u200d' && visible.Length > 0 && (visible[^1] >= '\u2600' || char.IsSurrogate(visible[^1])))) visible.Append(c);
            string result = Links.Replace(visible.ToString().Trim(), "[lien retiré]");
            result = Phones.Replace(result, "[numéro retiré]");
            return Words.Replace(result, match => IsForbidden(match.Value) ? Mask : match.Value);
        }

        public bool IsForbidden(string word)
        {
            string simple = Simplify(word);
            return forbidden.Contains(simple) || (simple.EndsWith('s') && forbidden.Contains(simple[..^1]));
        }

        /// <summary>« C0nnâââard! » devient « conard », la même forme que « connard ».</summary>
        static string Simplify(string word)
        {
            var result = new StringBuilder();
            foreach (char raw in Accents.Drop(word.ToLowerInvariant()))
            {
                char c = raw switch { '0' => 'o', '1' => 'i', '3' => 'e', '4' => 'a', '5' => 's', '7' => 't', '@' => 'a', '$' => 's', _ => raw };
                if (c < 'a' || c > 'z') continue;
                if (result.Length == 0 || result[^1] != c) result.Append(c);
            }
            return result.ToString();
        }
    }
}
