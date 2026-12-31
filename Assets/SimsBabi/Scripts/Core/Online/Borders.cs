using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Le bord des communes, là où une route passe chez la voisine : arbres, haies, fleurs, bancs et panneau d'entrée, pour ne jamais rouler entre deux terrains nus.
    /// Les places sont dans BorderPlaces.cs, choisies une fois pour ne fermer aucun chemin ni aucune porte.
    /// </summary>
    public static partial class Borders
    {
        static readonly string[] Models = { "arbre", "haie", "vasque", "banc", "panneau", "jardiniere" };

        internal static void Complete(string communeId, List<StreetProp> props)
        {
            if (!Places.TryGetValue(communeId, out float[] spots)) return;
            for (int i = 0; i + 3 < spots.Length; i += 4)
            {
                string model = Models[(int)spots[i]];
                props.Add(new StreetProp { Model = model, Sign = model == "panneau" ? "bienvenue_" + communeId : null, X = spots[i + 1], Y = spots[i + 2], Yaw = spots[i + 3] });
            }
        }
    }
}
