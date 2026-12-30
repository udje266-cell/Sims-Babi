using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Deux villes sans aucun contact : celle des adultes, et celle des moins de 18 ans, sans crime ni amour.</summary>
    public enum Town : byte { Main, Youth }

    /// <summary>Ce que l'on sait de l'âge d'un compte. Unverified : seulement ce que le joueur a déclaré.</summary>
    public enum AgeState : byte { Unverified, Adult, Minor }

    public static class Towns
    {
        public const string MainPath = "/jeu", YouthPath = "/jeunes";

        /// <summary>La même adresse, dans l'autre ville.</summary>
        public static Uri AddressOf(Uri address, Town town) => new UriBuilder(address) { Path = town == Town.Youth ? YouthPath : MainPath }.Uri;
    }

    /// <summary>
    /// Textes tout faits pour un joueur dont l'âge n'est pas vérifié. Le téléphone les envoie comme un texte tapé ;
    /// le serveur n'accepte de lui que ceux de ces listes. Phrases : voir Phrase.
    /// </summary>
    public static class SetTexts
    {
        public static readonly IReadOnlyList<string> Acts = new[]
        {
            "cherche ses clés", "regarde l'heure", "s'essuie le front", "fait signe à un gbaka", "compte ses pièces", "ajuste sa tenue",
            "sourit", "soupire", "réfléchit", "tend la main", "ouvre la porte", "note quelque chose", "vérifie les papiers", "examine la blessure",
        };

        public static readonly IReadOnlyList<string> Reasons = new[]
        {
            "Repas", "Course", "Réparation", "Coiffure", "Ménage", "Livraison", "Soins", "Conseil", "Marchandises", "Remboursement",
        };

        public static readonly IReadOnlyList<string> Tasks = new[]
        {
            "Tenir le stand", "Faire le ménage", "Livrer des colis", "Conduire", "Accueillir les clients", "Garder la boutique", "Faire la cuisine",
        };

        public static bool IsSet(string text)
        {
            foreach (IReadOnlyList<string> list in new[] { Acts, Reasons, Tasks })
                foreach (string known in list)
                    if (known == text) return true;
            foreach (Phrase phrase in Phrase.All)
                if (phrase.Text == text) return true;
            return false;
        }
    }
}
