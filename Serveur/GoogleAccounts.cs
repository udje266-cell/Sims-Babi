using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Réglages : variables d'environnement Google__ClientId, Google__ClientSecret et Google__AdressePublique
    /// (par exemple https://jeu.exemple.ci). Sans elles, le jeu marche mais la liaison est désactivée.
    /// </summary>
    public sealed class GoogleOptions
    {
        public string ClientId, ClientSecret, PublicAddress;
        public string AuthorizeUrl = "https://accounts.google.com/o/oauth2/v2/auth";
        public string TokenUrl = "https://oauth2.googleapis.com/token";

        public bool IsReady => !string.IsNullOrEmpty(ClientId) && !string.IsNullOrEmpty(ClientSecret) && !string.IsNullOrEmpty(PublicAddress);
        public string ReturnUrl => PublicAddress.TrimEnd('/') + "/compte/google/retour";

        public static GoogleOptions From(IConfiguration configuration)
        {
            IConfigurationSection google = configuration.GetSection("Google");
            var options = new GoogleOptions
            {
                ClientId = google["ClientId"], ClientSecret = google["ClientSecret"], PublicAddress = google["AdressePublique"]
            };
            options.AuthorizeUrl = google["AuthorizeUrl"] ?? options.AuthorizeUrl;
            options.TokenUrl = google["TokenUrl"] ?? options.TokenUrl;
            return options;
        }
    }

    /// <summary>
    /// Lie un personnage à un compte Google, ou le retrouve depuis un nouveau téléphone.
    /// Le joueur s'identifie dans son navigateur, qui rend un code à 6 chiffres au jeu : il y revient seul (page web) ou d'un appui (application),
    /// et le code reste affiché pour être recopié. Ce code prouve que le téléphone et le navigateur sont à la même personne :
    /// un lien envoyé par un arnaqueur ne lui donne rien, car le code ne sert qu'avec le secret resté dans le jeu qui a fait la demande.
    /// </summary>
    public sealed class GoogleAccounts
    {
        const int MaxTries = 5, MaxRequests = 10000, MaxBody = 1024;
        static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

        sealed class Request
        {
            public string Secret, State, Nonce, Verifier, GoogleId, Code;

            /// <summary>Compte à lier, ou null pour une récupération.</summary>
            public string AccountId;
            public DateTime Expires;
            public bool IsVisited;
            public int Tries;

            /// <summary>AccountLink.FromApp, FromPage, ou vide pour un ancien jeu.</summary>
            public string From = "";
        }

        /// <summary>Une boucle par ville : la page et le compte Google sont communs aux deux.</summary>
        readonly GameLoop[] towns;

        /// <summary>Une liaison ou une récupération à la fois : un compte Google ne se lie pas dans les deux villes au même instant.</summary>
        readonly SemaphoreSlim turn = new SemaphoreSlim(1);
        readonly GoogleOptions options;
        readonly Func<DateTime> utcNow;
        readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        readonly ConcurrentDictionary<string, Request> bySecret = new ConcurrentDictionary<string, Request>();
        readonly ConcurrentDictionary<string, Request> byState = new ConcurrentDictionary<string, Request>();

        public GoogleAccounts(GameLoop[] towns, GoogleOptions options, Func<DateTime> utcNow)
        {
            this.towns = towns;
            this.options = options;
            this.utcNow = utcNow;
        }

        public void Map(WebApplication app)
        {
            app.MapPost(AccountLink.StartPath, Start);
            app.MapPost(AccountLink.FinishPath, Finish);
            app.MapGet("/compte/google/aller/{state}", Go);
            app.MapGet("/compte/google/retour", Return);
        }

        static string NewSecret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        /// <summary>Le jeu dans le navigateur.</summary>
        string HomePage => options.PublicAddress.TrimEnd('/') + "/";

        static async Task<string[]> ReadLines(HttpContext context)
        {
            var buffer = new byte[MaxBody];
            int length = await context.Request.Body.ReadAtLeastAsync(buffer, MaxBody, false);
            return Encoding.UTF8.GetString(buffer, 0, length).Split('\n');
        }

        static Task Answer(HttpContext context, int status, string text)
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = "text/plain; charset=utf-8";
            return context.Response.WriteAsync(text);
        }

        /// <summary>Le téléphone ouvre une demande. Corps : le secret du compte à lier, ou rien pour récupérer.</summary>
        async Task Start(HttpContext context)
        {
            if (!options.IsReady)
            {
                await Answer(context, 503, "La liaison Google n'est pas encore activée sur ce serveur.");
                return;
            }
            foreach (Request old in bySecret.Values.Where(r => r.Expires < utcNow())) Forget(old);
            if (bySecret.Count >= MaxRequests)
            {
                await Answer(context, 503, "Trop de demandes en ce moment. Réessaie dans quelques minutes.");
                return;
            }

            string[] asked = await ReadLines(context);
            string token = asked[0], from = asked.Length > 1 ? asked[1].Trim() : "";
            string accountId = null;
            if (token.Length > 0)
            {
                foreach (GameLoop town in towns) accountId ??= await town.Ask(() => town.Game.FindByToken(token)?.Id);
                if (accountId == null)
                {
                    await Answer(context, 403, "Compte introuvable sur ce serveur.");
                    return;
                }
            }
            var request = new Request
            {
                Secret = NewSecret(), State = NewSecret(), Nonce = NewSecret(), Verifier = NewSecret(),
                AccountId = accountId, Expires = utcNow() + Lifetime, From = from == AccountLink.FromApp || from == AccountLink.FromPage ? from : ""
            };
            bySecret[request.Secret] = request;
            byState[request.State] = request;
            await Answer(context, 200, $"{request.Secret}\n{options.PublicAddress.TrimEnd('/')}/compte/google/aller/{request.State}");
        }

        void Forget(Request request)
        {
            bySecret.TryRemove(request.Secret, out _);
            byState.TryRemove(request.State, out _);
        }

        Request FindByState(string state) =>
            state != null && byState.TryGetValue(state, out Request request) && request.Expires >= utcNow() ? request : null;

        /// <summary>Le navigateur part chez Google. On ne demande que l'identifiant, ni l'adresse ni les contacts.</summary>
        async Task Go(HttpContext context)
        {
            Request request = FindByState((string)context.Request.RouteValues["state"]);
            if (request == null)
            {
                await Page(context, "Lien expiré", "Retourne dans le jeu et recommence.");
                return;
            }
            string challenge = Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(request.Verifier)))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var query = QueryString.Create(new Dictionary<string, string>
            {
                { "client_id", options.ClientId }, { "redirect_uri", options.ReturnUrl }, { "response_type", "code" }, { "scope", "openid" },
                { "state", request.State }, { "nonce", request.Nonce }, { "code_challenge", challenge }, { "code_challenge_method", "S256" },
                { "prompt", "select_account" }
            });
            context.Response.Redirect(options.AuthorizeUrl + query);
        }

        async Task Return(HttpContext context)
        {
            Request request = FindByState(context.Request.Query["state"]);
            string code = context.Request.Query["code"];
            if (request == null || string.IsNullOrEmpty(code))
            {
                await Page(context, "Connexion annulée", "Retourne dans le jeu et recommence.", request?.From == AccountLink.FromPage ? HomePage : null);
                return;
            }
            bool isFirst;
            lock (request)
            {
                // Une demande ne sert qu'une fois.
                isFirst = !request.IsVisited;
                request.IsVisited = true;
            }
            string googleId = isFirst ? await Identify(code, request) : null;
            if (googleId == null)
            {
                await Page(context, "Connexion impossible", "Google n'a pas confirmé ton compte. Retourne dans le jeu et recommence.", request.From == AccountLink.FromPage ? HomePage : null);
                return;
            }
            lock (request)
            {
                request.GoogleId = googleId;
                request.Code = RandomNumberGenerator.GetInt32(1000000).ToString("000000");
            }
            if (request.From == AccountLink.FromPage)
            {
                // Le morceau après # ne quitte pas le navigateur : il n'apparaît dans aucun journal.
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Redirect(HomePage + AccountLink.PageMark + request.Code);
                return;
            }
            bool isApp = request.From == AccountLink.FromApp;
            await Page(context, request.Code, isApp ? "C'est bon. Reviens dans le jeu, ou recopie ce code. Ne le donne à personne : il ouvre ton compte."
                : "Recopie ce code dans le jeu. Ne le donne à personne : il ouvre ton compte.", isApp ? AccountLink.AppLink + request.Code : null);
        }

        /// <summary>Échange le code de Google contre l'identifiant du joueur. Null si quelque chose ne colle pas.</summary>
        async Task<string> Identify(string code, Request request)
        {
            try
            {
                using HttpResponseMessage response = await http.PostAsync(options.TokenUrl, new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    { "code", code }, { "client_id", options.ClientId }, { "client_secret", options.ClientSecret },
                    { "redirect_uri", options.ReturnUrl }, { "grant_type", "authorization_code" }, { "code_verifier", request.Verifier }
                }));
                if (!response.IsSuccessStatusCode) return null;
                using JsonDocument answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                // Le jeton vient directement de Google en HTTPS : c'est la connexion qui garantit son origine, pas sa signature.
                string payload = answer.RootElement.GetProperty("id_token").GetString().Split('.')[1].Replace('-', '+').Replace('_', '/');
                using JsonDocument identity = JsonDocument.Parse(Convert.FromBase64String(payload.PadRight((payload.Length + 3) / 4 * 4, '=')));
                JsonElement claims = identity.RootElement;
                string issuer = claims.GetProperty("iss").GetString();
                bool valid = (issuer == "https://accounts.google.com" || issuer == "accounts.google.com")
                    && claims.GetProperty("aud").GetString() == options.ClientId
                    && claims.GetProperty("nonce").GetString() == request.Nonce
                    && claims.GetProperty("exp").GetInt64() > new DateTimeOffset(utcNow()).ToUnixTimeSeconds();
                return valid ? claims.GetProperty("sub").GetString() : null;
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is JsonException
                || error is KeyNotFoundException || error is FormatException || error is InvalidOperationException || error is IndexOutOfRangeException)
            {
                return null;
            }
        }

        /// <summary>Le téléphone envoie sa demande et le code recopié. Réponse : le nouveau secret, ou rien pour une liaison.</summary>
        async Task Finish(HttpContext context)
        {
            string[] lines = await ReadLines(context);
            if (lines.Length < 2 || !bySecret.TryGetValue(lines[0], out Request request) || request.Expires < utcNow())
            {
                await Answer(context, 410, "Demande expirée. Recommence.");
                return;
            }
            string googleId;
            lock (request)
            {
                googleId = request.GoogleId;
                if (googleId != null)
                {
                    bool matches = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(lines[1].Trim()), Encoding.UTF8.GetBytes(request.Code));
                    if (matches || ++request.Tries >= MaxTries) Forget(request);
                    if (!matches) googleId = "";
                }
            }
            if (string.IsNullOrEmpty(googleId))
            {
                await Answer(context, 400, googleId == null ? "Connecte-toi d'abord dans le navigateur." : "Ce n'est pas le bon code.");
                return;
            }

            await turn.WaitAsync();
            try
            {
                if (request.AccountId != null)
                {
                    string problem = await Link(request.AccountId, googleId);
                    await Answer(context, problem == null ? 200 : 409, problem ?? "");
                    return;
                }
                string token = await Recover(googleId);
                await Answer(context, token != null ? 200 : 404, token ?? "Aucun personnage n'est lié à ce compte Google.");
            }
            finally { turn.Release(); }
        }

        async Task<string> Link(string accountId, string googleId)
        {
            GameLoop home = null;
            foreach (GameLoop town in towns)
            {
                string owner = await town.Ask(() => town.Game.OwnerOfGoogle(googleId));
                if (owner != null && owner != accountId) return "Ce compte Google est déjà lié à un autre personnage.";
                if (await town.Ask(() => town.Game.Owns(accountId))) home = town;
            }
            // Parti entre-temps : LinkGoogle le dit.
            home ??= towns[0];
            return await home.Ask(() => home.Game.LinkGoogle(accountId, googleId));
        }

        async Task<string> Recover(string googleId)
        {
            foreach (GameLoop town in towns)
            {
                string token = await town.Ask(() => town.Game.Recover(googleId));
                if (token == null) continue;
                string id = await town.Ask(() => town.Game.OwnerOfGoogle(googleId));
                foreach (GameLoop other in towns)
                    if (other != town) await other.Ask(() => { other.Game.Follow(id, token); return true; });
                return token;
            }
            return null;
        }

        /// <param name="back">Adresse du bouton « Revenir dans le jeu », ou null.</param>
        static Task Page(HttpContext context, string title, string text, string back = null)
        {
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            return context.Response.WriteAsync($@"<!doctype html><html lang=""fr""><meta charset=""utf-8""><meta name=""viewport"" content=""width=device-width"">
<title>Sims Babi</title><body style=""font:18px sans-serif;background:#12293d;color:#fff;text-align:center;padding:12vh 24px"">
<h1 style=""font-size:44px;letter-spacing:4px"">{title}</h1><p>{text}</p>{(back == null ? "" : $"<p style=\"margin-top:36px\"><a href=\"{back}\" style=\"display:inline-block;padding:20px 44px;border-radius:22px;background:#1f9d57;color:#fff;font-weight:600;font-size:22px;text-decoration:none\">Revenir dans le jeu</a></p>")}</body></html>");
        }
    }
}
