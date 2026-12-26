using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Ce dont parlent les souhaits.</summary>
    public enum WishTheme { Money, Career, Party, Friends, Home, Food }

    /// <summary>Caractère choisi à la création. Il décide des souhaits qui reviennent le plus souvent.</summary>
    public sealed class Persona
    {
        public string Id;
        public string Name;
        public string Description;
        public WishTheme First, Second;

        public static readonly IReadOnlyList<Persona> All = new[]
        {
            new Persona { Id = "debrouillard", Name = "Débrouillard", First = WishTheme.Money, Second = WishTheme.Food,
                Description = "Tu trouves toujours un plan pour t'en sortir." },
            new Persona { Id = "ambianceur", Name = "Ambianceur", First = WishTheme.Party, Second = WishTheme.Friends,
                Description = "Là où il y a la musique, on te trouve." },
            new Persona { Id = "ambitieux", Name = "Ambitieux", First = WishTheme.Career, Second = WishTheme.Money,
                Description = "Tu vises le grade au-dessus, puis le suivant." },
            new Persona { Id = "casanier", Name = "Casanier", First = WishTheme.Home, Second = WishTheme.Food,
                Description = "Ton plaisir, c'est ta maison bien équipée." },
            new Persona { Id = "gourmand", Name = "Gourmand", First = WishTheme.Food, Second = WishTheme.Party,
                Description = "Un bon garba règle beaucoup de problèmes." },
            new Persona { Id = "grandcoeur", Name = "Grand cœur", First = WishTheme.Friends, Second = WishTheme.Home,
                Description = "Tu connais tout le quartier par son prénom." },
        };

        /// <summary>Jamais null : un identifiant inconnu donne le premier persona.</summary>
        public static Persona Find(string id)
        {
            foreach (Persona persona in All)
                if (persona.Id == id) return persona;
            return All[0];
        }
    }
}
