using UnityEngine;

namespace SimsBabi.Core.Tests
{
    static class MapText
    {
        public static string Load() => Resources.Load<TextAsset>("abidjan_carte").text;
        public static string Shops() => Resources.Load<TextAsset>("commerces").text;
    }
}
