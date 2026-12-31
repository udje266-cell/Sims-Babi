using System.IO;
using Microsoft.AspNetCore.Builder;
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
            return true;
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
