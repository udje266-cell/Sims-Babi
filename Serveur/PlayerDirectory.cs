using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// L'annuaire de tous les joueurs de la ville. Il ne connaît ni rue ni exemplaire : le jour où plusieurs serveurs se partagent Abidjan,
    /// il se met derrière une base de données sans changer le reste.
    /// </summary>
    public interface IPlayerDirectory
    {
        /// <summary>Inscrit un compte, ou met sa fiche à jour.</summary>
        void Put(string id, string code, string name, bool isFoundByName);

        /// <summary>Ce compte n'est plus dans cette ville.</summary>
        void Remove(string id);

        /// <summary>Le compte qui porte ce code public, ou null.</summary>
        string FindByCode(string code);

        /// <summary>Les comptes dont chaque mot demandé commence un mot du nom, par ordre alphabétique.</summary>
        IEnumerable<string> FindByName(string query);

        /// <summary>Un code que personne ne porte.</summary>
        string NewCode();
    }

    public sealed class PlayerDirectory : IPlayerDirectory
    {
        sealed class Card
        {
            public string Code;
            public string[] Words;
            public bool IsListed;
        }

        /// <summary>Noms regardés au plus pour une recherche : un prénom très courant ne ralentit pas le serveur.</summary>
        const int MaxLooked = 3000;

        static readonly Comparer<(string Word, string Id)> Alphabetical = Comparer<(string Word, string Id)>.Create((a, b) =>
        {
            int order = string.CompareOrdinal(a.Word, b.Word);
            return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
        });

        readonly Dictionary<string, Card> cards = new Dictionary<string, Card>();
        readonly Dictionary<string, string> byCode = new Dictionary<string, string>();
        readonly SortedSet<(string Word, string Id)> words = new SortedSet<(string Word, string Id)>(Alphabetical);

        public void Put(string id, string code, string name, bool isFoundByName)
        {
            Remove(id);
            var card = new Card { Code = code, Words = WordsOf(name), IsListed = isFoundByName };
            cards[id] = card;
            byCode[code] = id;
            if (!isFoundByName) return;
            foreach (string word in card.Words) words.Add((word, id));
        }

        public void Remove(string id)
        {
            if (!cards.Remove(id, out Card old)) return;
            byCode.Remove(old.Code);
            if (!old.IsListed) return;
            foreach (string word in old.Words) words.Remove((word, id));
        }

        public string FindByCode(string code) => byCode.GetValueOrDefault(code);

        public IEnumerable<string> FindByName(string query)
        {
            string[] asked = WordsOf(query);
            if (asked.Length == 0) yield break;
            // Le mot le plus long écarte le plus de monde.
            string main = asked.MaxBy(word => word.Length);
            var seen = new HashSet<string>();
            int looked = 0;
            foreach ((string _, string id) in words.GetViewBetween((main, ""), (main + "\uffff", "")))
            {
                if (++looked > MaxLooked) yield break;
                if (asked.All(word => cards[id].Words.Any(own => own.StartsWith(word, StringComparison.Ordinal))) && seen.Add(id)) yield return id;
            }
        }

        public string NewCode()
        {
            string code;
            do code = RandomNumberGenerator.GetString(Protocol.CodeSigns, Protocol.CodeLength);
            while (byCode.ContainsKey(code));
            return code;
        }

        /// <summary>« Aïcha N'Dri-Koné » donne « aicha », « ndri » et « kone ».</summary>
        public static string[] WordsOf(string name)
        {
            var text = new StringBuilder();
            foreach (char c in name.Normalize(NormalizationForm.FormD))
            {
                if (char.IsLetterOrDigit(c)) text.Append(char.ToLowerInvariant(c));
                else if (c == '-' || char.IsWhiteSpace(c)) text.Append(' ');
            }
            return text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
        }
    }
}
