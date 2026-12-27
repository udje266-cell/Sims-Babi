using System.IO;
using System.Runtime.CompilerServices;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    static class AreaLoader
    {
        /// <summary>Avant tout le reste : les rues des quartiers sont celles du téléphone.</summary>
        [ModuleInitializer]
        internal static void Load()
        {
            using var reader = new StreamReader(typeof(AreaLoader).Assembly.GetManifestResourceStream("quartiers.txt"));
            AreaFile.Load(reader.ReadToEnd());
        }
    }
}
