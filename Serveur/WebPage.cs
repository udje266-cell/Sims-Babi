using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace SimsBabi.Server
{
    /// <summary>Le jeu web, servi par le serveur du jeu : une seule adresse pour la page et la partie.</summary>
    static class WebPage
    {
        /// <summary>Renvoie faux si le jeu web n'a pas été fabriqué dans ce dossier.</summary>
        public static bool Map(WebApplication app, string folder)
        {
            folder = Path.GetFullPath(folder);
            if (!File.Exists(Path.Combine(folder, "index.html"))) return false;
            var files = new PhysicalFileProvider(folder);
            app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = files, ServeUnknownFileTypes = true, OnPrepareResponse = Describe
            });
            app.MapPost(StatePath, Note);
            return true;
        }

        const string StatePath = "/page/etat";
        const int LongestNote = 320, NotesPerMinute = 30;
        static long minute;
        static int notes;

        /// <summary>Une page qui s'arrête le dit ici, en une ligne pour les journaux : version, genre d'appareil et mémoire prise, rien du joueur.</summary>
        static async Task Note(HttpContext context)
        {
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            long now = Environment.TickCount64 / 60000;
            if (Interlocked.Exchange(ref minute, now) != now) Interlocked.Exchange(ref notes, 0);
            if (Interlocked.Increment(ref notes) > NotesPerMinute) return;
            var bytes = new byte[LongestNote * 2];
            int length = await context.Request.Body.ReadAtLeastAsync(bytes, bytes.Length, false);
            string text = Clean(Encoding.UTF8.GetString(bytes, 0, length));
            if (text.Length > 0) Console.WriteLine("Page : " + text);
        }

        /// <summary>Une seule ligne, courte, sans adresse ni caractère caché : n'importe qui peut écrire ici.</summary>
        public static string Clean(string text)
        {
            text = Regex.Replace(text, @"https?://\S+", "").Trim();
            var line = new StringBuilder();
            foreach (char letter in text)
            {
                if (line.Length == LongestNote) break;
                line.Append(char.IsControl(letter) || char.IsSurrogate(letter) ? ' ' : letter);
            }
            return line.ToString().Trim();
        }

        /// <summary>Unity compresse ses fichiers une fois pour toutes : le navigateur doit le savoir.</summary>
        static void Describe(StaticFileResponseContext file)
        {
            var headers = file.Context.Response.Headers;
            string name = file.File.Name;
            string packing = name.EndsWith(".br") ? "br" : name.EndsWith(".gz") ? "gzip" : null;
            if (packing != null)
            {
                headers.ContentEncoding = packing;
                name = Path.GetFileNameWithoutExtension(name);
            }
            headers.ContentType = name.EndsWith(".wasm") ? "application/wasm" : name.EndsWith(".js") ? "text/javascript"
                : name.EndsWith(".html") ? "text/html; charset=utf-8" : name.EndsWith(".webmanifest") ? "application/manifest+json"
                : name.EndsWith(".png") ? "image/png" : name.EndsWith(".mp3") ? "audio/mpeg" : "application/octet-stream";
            // Le nom de ces fichiers change avec leur contenu ; la page, elle, se redemande à chaque fois.
            headers.CacheControl = name.EndsWith(".html") || name.EndsWith(".txt") || name.EndsWith(".webmanifest") || name == "service.js" ? "no-cache" : "public, max-age=31536000, immutable";
        }
    }
}
