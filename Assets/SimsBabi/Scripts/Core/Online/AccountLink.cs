using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Côté téléphone : lier son compte à Google, ou le retrouver sur un nouvel appareil.
    /// Le joueur s'identifie dans son navigateur, qui revient tout seul dans le jeu avec un code à 6 chiffres ; à défaut, il le recopie.
    /// </summary>
    public sealed class AccountLink
    {
        public const string StartPath = "/compte/google/demande", FinishPath = "/compte/google/code";

        /// <summary>D'où vient la demande : le jeu installé, où l'on revient par AppLink, ou la page web, qui se rouvre avec PageMark et le code.</summary>
        public const string FromApp = "appli", FromPage = "page", AppScheme = "babisims", AppLink = AppScheme + "://compte/", PageMark = "#compte=";

        /// <summary>Une demande dure dix minutes sur le serveur.</summary>
        public const int MinutesToFinish = 10, CodeLength = 6;

        /// <summary>La réponse du serveur quand ce compte Google garde déjà un autre personnage : le jeu propose alors de l'ouvrir.</summary>
        public const string TakenWords = "Ce compte Google est déjà lié à un autre personnage.";

        /// <summary>Rien n'est perdu : la même demande peut se finir un peu plus tard.</summary>
        public const string NoNetworkWords = "Pas de réseau. Réessaie.";

        static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        /// <summary>Dans un navigateur : envoie un texte et rend la réponse, réussie ou non. Null partout ailleurs.</summary>
        public static Func<Uri, string, Task<(bool, string)>> Post;

        readonly Uri server;
        readonly string token;
        string secret;

        /// <param name="gameAddress">Adresse du jeu, en ws:// ou wss://.</param>
        /// <param name="token">Secret du compte à lier ; vide pour retrouver un compte.</param>
        public AccountLink(string gameAddress, string token)
        {
            var address = new UriBuilder(gameAddress);
            address.Scheme = address.Scheme == "wss" ? "https" : "http";
            server = address.Uri;
            this.token = token;
        }

        /// <summary>Ce qu'il faut garder pour finir après être sorti du jeu ; vide avant StartAsync.</summary>
        public string Secret => secret ?? "";

        /// <summary>Reprend une demande commencée avant que la page, ou l'application, ne se recharge.</summary>
        /// <param name="token">Secret du compte à lier, pour pouvoir recommencer ; vide pour retrouver un compte.</param>
        public static AccountLink Resume(string gameAddress, string secret, string token = "") => new AccountLink(gameAddress, token) { secret = secret };

        /// <summary>Le code que porte une adresse de retour, ou un texte vide.</summary>
        public static string CodeIn(string address)
        {
            if (address == null) return "";
            foreach (string mark in new[] { AppLink, PageMark })
            {
                int at = address.IndexOf(mark, StringComparison.Ordinal);
                if (at < 0) continue;
                string code = address.Substring(at + mark.Length).TrimEnd('/');
                if (code.Length != CodeLength) return "";
                foreach (char digit in code)
                    if (digit < '0' || digit > '9') return "";
                return code;
            }
            return "";
        }

        /// <summary>Renvoie la page à ouvrir dans le navigateur. Une AccountException porte un message pour le joueur.</summary>
        /// <param name="from">FromApp ou FromPage ; vide pour recopier le code à la main.</param>
        public async Task<string> StartAsync(string from = "")
        {
            string[] lines = (await PostAsync(StartPath, from.Length > 0 ? $"{token}\n{from}" : token)).Split('\n');
            secret = lines[0];
            return lines[1];
        }

        /// <summary>Renvoie le nouveau secret du compte retrouvé, ou un texte vide après une liaison.</summary>
        public Task<string> FinishAsync(string code) => PostAsync(FinishPath, $"{secret}\n{code}");

        static AccountException Refusal(string text) => new AccountException(text.Length > 0 && text.Length < 200 ? text : "Le serveur ne répond pas correctement.");

        async Task<string> PostAsync(string path, string body)
        {
            try
            {
                if (Post != null)
                {
                    (bool isDone, string answer) = await Post(new Uri(server, path), body);
                    return isDone ? answer : throw Refusal(answer);
                }
                using (var content = new StringContent(body))
                using (HttpResponseMessage response = await Http.PostAsync(new Uri(server, path), content))
                {
                    string text = await response.Content.ReadAsStringAsync();
                    if (response.IsSuccessStatusCode) return text;
                    throw Refusal(text);
                }
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException)
            {
                throw new AccountException(NoNetworkWords);
            }
        }
    }

    public sealed class AccountException : Exception
    {
        public AccountException(string message) : base(message) { }
    }
}
