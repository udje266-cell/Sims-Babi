using System;
using System.IO;
using System.Runtime.CompilerServices;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    static class AreaLoader
    {
        /// <summary>Avant tout le reste, et dans cet ordre : les rues des quartiers, celles du téléphone, puis les magasins qui y ouvrent.</summary>
        [ModuleInitializer]
        internal static void Load()
        {
            using var reader = new StreamReader(typeof(AreaLoader).Assembly.GetManifestResourceStream("quartiers.txt"));
            AreaFile.Load(reader.ReadToEnd());
            StoreLooks.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "grandes_surfaces.txt")));
            Shop.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "commerces.txt")));
        }
    }
}
