using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Le contenu de Resources/quartiers.txt. Le téléphone et le serveur le donnent au démarrage, avant de demander une rue :
    /// les deux doivent lire le même fichier, sinon une maison ne serait pas au même endroit pour l'un et pour l'autre.
    /// </summary>
    public static class AreaFile
    {
        static Dictionary<string, List<string[]>> areas = new Dictionary<string, List<string[]>>();

        public static int Count => areas.Count;

        public static void Load(string text)
        {
            var read = new Dictionary<string, List<string[]>>();
            List<string[]> current = null;
            foreach (string line in text.Split('\n'))
            {
                string[] words = line.Split(new[] { ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0 || words[0][0] == '#') continue;
                if (words[0] == "lieu") read[words[1]] = current = new List<string[]>();
                current?.Add(words);
            }
            areas = read;
        }

        internal static bool TryFind(string areaId, out List<string[]> lines) => areas.TryGetValue(areaId, out lines);
    }
}
