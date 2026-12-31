using System.Text;

namespace SimsBabi.Server
{
    /// <summary>
    /// Retire les accents. Sans les réglages de langue du système (InvariantGlobalization), string.Normalize ne fait rien :
    /// un mot interdit accentué passait alors le filtre.
    /// </summary>
    public static class Accents
    {
        const string From = "àáâãäåāăąçćčèéêëēėęěìíîïīįñńňòóôõöøōùúûüūůųýÿžźżśšɛɔŋÀÁÂÃÄÅĀĂĄÇĆČÈÉÊËĒĖĘĚÌÍÎÏĪĮÑŃŇÒÓÔÕÖØŌÙÚÛÜŪŮŲÝŸŽŹŻŚŠƐƆŊ";
        const string To = "aaaaaaaaaccceeeeeeeeiiiiiinnnooooooouuuuuuuyyzzzsseonAAAAAAAAACCCEEEEEEEEIIIIIINNNOOOOOOOUUUUUUUYYZZZSSEON";

        public static string Drop(string text)
        {
            var result = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                int rank = From.IndexOf(c);
                // Un accent écrit à part, après sa lettre.
                if (c >= '\u0300' && c <= '\u036F') continue;
                result.Append(rank < 0 ? c : To[rank]);
            }
            return result.ToString();
        }
    }
}
