using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Phrases toutes faites. Le téléphone n'envoie que leur numéro (rang dans All) : on en ajoute à la fin, on n'en déplace pas.</summary>
    public sealed class Phrase
    {
        public static readonly string[] Topics = { "Bonjour", "Discuter", "Travail", "Aide", "Prix" };

        public readonly int Topic;
        public readonly string Text;

        Phrase(int topic, string text)
        {
            Topic = topic;
            Text = text;
        }

        public static readonly IReadOnlyList<Phrase> All = new[]
        {
            new Phrase(0, "Bonjour, c'est comment ?"), new Phrase(0, "Bonsoir tout le monde !"), new Phrase(0, "On dit quoi ?"),
            new Phrase(0, "Enchanté, on fait connaissance ?"), new Phrase(0, "Y a longtemps !"), new Phrase(0, "Bon, on se voit après."),
            new Phrase(1, "Ça va, et toi ?"), new Phrase(1, "Y a pas drap."), new Phrase(1, "Tu habites où dans la ville ?"),
            new Phrase(1, "On va au maquis ?"), new Phrase(1, "Viens, on marche un peu."), new Phrase(1, "Merci, c'est gentil."),
            new Phrase(1, "Pardon, je me suis trompé."), new Phrase(1, "Non, pas maintenant."),
            new Phrase(2, "Tu fais quoi comme travail ?"), new Phrase(2, "Je cherche du travail."), new Phrase(2, "Je suis au travail, on parle après."),
            new Phrase(2, "Je peux t'aider ?"), new Phrase(2, "Montre-moi tes papiers, s'il te plaît."), new Phrase(2, "C'est bon, tu peux y aller."),
            new Phrase(3, "Tu peux m'aider ?"), new Phrase(3, "Je suis perdu."), new Phrase(3, "Ma voiture est en panne."),
            new Phrase(3, "Je ne me sens pas bien."), new Phrase(3, "Appelle quelqu'un, vite !"), new Phrase(3, "Tout va bien, merci."),
            new Phrase(4, "C'est combien ?"), new Phrase(4, "C'est trop cher !"), new Phrase(4, "Fais-moi un bon prix."),
            new Phrase(4, "D'accord, on fait comme ça."), new Phrase(4, "Je n'ai pas l'argent."), new Phrase(4, "Je t'envoie la facture."),
        };

        public static Phrase At(int number) => number >= 0 && number < All.Count ? All[number] : null;
    }
}
