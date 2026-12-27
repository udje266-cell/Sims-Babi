// Remplace le peu d'Unity dont se servent les tests des règles (Tests/MapText.cs).
using System;
using System.IO;

namespace UnityEngine
{
    public sealed class TextAsset
    {
        public string text;
    }

    public static class Resources
    {
        public static T Load<T>(string name) where T : TextAsset, new() =>
            new T { text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Resources", name + ".txt")) };
    }
}
