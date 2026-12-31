using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Ce que les habitants répondent, avec leurs mots à eux. Aucune règle ici : seulement des phrases, à changer ou à compléter librement.
    /// Tout public : on se fâche sans gros mots.
    /// </summary>
    public static class Replies
    {
        sealed class Lines
        {
            public string[] Good = { }, Flat = { }, Bad = { };
        }

        static readonly Dictionary<string, Lines> All = new Dictionary<string, Lines>
        {
            ["blague"] = new Lines
            {
                Good = new[] { "Eh toi ! Arrête, j'ai mal au ventre !", "Hé hé hé… Celle-là, je la ressors ce soir au maquis.", "Toi, tu n'es pas normal. Encore une !", "Attends, attends, je respire… Oh là là !" },
                Flat = new[] { "Ah… c'était ça, la chute ?", "Elle est mignonne, celle-là.", "Mon oncle la raconte aussi. Depuis 1998.", "Mouais. Tu feras mieux demain." },
                Bad = new[] { "Franchement ? Non.", "Tu trouves ça drôle, toi ?", "J'ai la tête ailleurs, laisse les blagues.", "On va faire comme si je n'avais rien entendu." }
            },
            [Topic.News] = new Lines
            {
                Flat = new[] { "Ça va, on est là. Et toi ?", "Petite fatigue, mais ça va aller.", "La routine, hein. Rien de cassé.", "On se débrouille, comme tout le monde." },
                Bad = new[] { "Pas maintenant, s'il te plaît.", "Si je commence, on est là jusqu'à demain. Laisse.", "Ça va. Voilà. Ça va.", "Tu poses beaucoup de questions aujourd'hui, non ?" }
            },
            ["compliment"] = new Lines
            {
                Good = new[] { "Oh ! Tu viens de sauver ma journée.", "Merci hein, ça me touche vraiment.", "Continue, continue, je t'écoute.", "C'est gentil, ça. Personne ne me le dit jamais." },
                Flat = new[] { "Bof, c'est normal.", "Si tu le dis…", "Ah bon ? Merci.", "C'est la chemise, elle fait tout le travail." },
                Bad = new[] { "Tu te moques de moi, là ?", "Toi, tu veux me demander quelque chose.", "Mets tes lunettes, on en reparle après.", "Arrête, je n'aime pas ça." }
            },
            ["manger"] = new Lines
            {
                Good = new[] { "C'est toi qui as fait ça ? Donne-moi encore !", "Ma mère ne doit jamais savoir que j'ai préféré le tien.", "Je ne parle plus, je mange.", "Il en reste ? Je demande pour un ami." },
                Flat = new[] { "Merci, c'était bien. J'avais déjà un peu mangé.", "Ça cale. Merci hein.", "Pas mal ! Un peu plus de piment, peut-être.", "Merci pour l'invitation, ça m'a fait du bien." },
                Bad = new[] { "Hum… Tu as goûté avant de servir ?", "J'ai le ventre bizarre, je vais m'arrêter là.", "C'est… original.", "Tu as mis le sel deux fois, je crois." }
            },
            ["cadeau"] = new Lines
            {
                Good = new[] { "Pour moi ? Vraiment ? Oh, merci !", "Il ne fallait pas ! Bon, donne quand même.", "Tu as deviné, c'est exactement ce que je voulais.", "Je vais le montrer à tout le quartier." },
                Flat = new[] { "Ah, merci. Je vais lui trouver une place.", "C'est gentil, merci.", "J'ai presque le même. Mais merci !", "Merci. La prochaine fois, c'est moi." },
                Bad = new[] { "Et tu veux quoi en échange ?", "Un cadeau, comme ça, un mardi ? Hum.", "Reprends ça, je n'aime pas devoir quelque chose.", "C'est ton anniversaire ou c'est le mien ?" }
            },
            ["plainte"] = new Lines
            {
                Good = new[] { "Ah pardon, on n'a pas vu l'heure. Je baisse.", "Tu as raison, excuse-nous. C'est fini.", "Oh, pardon ! La prochaine fois, tape au mur.", "D'accord, d'accord. Bonne nuit, va." },
                Bad = new[] { "Chez moi, je fais ce que je veux !", "Du bruit ? Quel bruit ? C'est toi qui en fais, là !", "Va te plaindre au maire, si tu veux !", "Et ta télé d'hier soir, on en parle ?" }
            },
            [Topic.Sorry] = new Lines
            {
                Good = new[] { "C'est bon, c'est oublié. Viens là.", "Allez, on ne va pas se fâcher pour ça.", "J'attendais que tu viennes. C'est bien d'être passé.", "Ça va. Mais ne recommence pas, hein !" },
                Flat = new[] { "J'ai compris. Laisse-moi un peu de temps.", "On verra demain.", "Hum. D'accord. Pas aujourd'hui.", "C'est encore un peu chaud, là." },
                Bad = new[] { "Trop facile. Non.", "Garde tes excuses pour demain.", "Tu dis pardon, mais tes yeux disent autre chose.", "Je ne suis pas d'humeur. Laisse." }
            },
            [Topic.Outing] = new Lines
            {
                Good = new[] { "On refait ça quand ? Demain ?", "J'ai trop dansé, je ne sens plus mes pieds !", "Voilà une vraie soirée. Merci !", "Le poisson, la musique, toi… Tout était bon." },
                Flat = new[] { "C'était sympa. Bon, je rentre.", "Pas mal, l'attiéké. Bonne nuit !", "On a bien causé. À bientôt.", "Merci pour la soirée. Demain, je me lève tôt." },
                Bad = new[] { "Il est quelle heure ? Ah. Encore ?", "La musique était trop forte, j'ai la tête qui tourne.", "La prochaine fois, on reste à la maison.", "Bon… je vais y aller, hein." }
            },
            [Topic.Hello] = new Lines
            {
                Good = new[] { "Bonjour, bonjour ! On dit quoi ?", "Eh, bonjour ! Ça fait plaisir, un voisin qui salue.", "Salut ! Bien dormi ?", "Bonne arrivée ! Tu es du quartier ?" },
                Flat = new[] { "Bonjour.", "Hum, bonjour.", "Ouais, salut.", "Bonjour, excuse-moi, je file, je suis en retard." }
            },
            [Topic.Friends] = new Lines
            {
                Good = new[] { "Mais on est déjà ensemble ! Passe à la maison quand tu veux.", "Avec plaisir. Ma porte est ouverte, viens manger un jour.", "J'allais te le proposer ! Tu connais ma maison ?", "D'accord ! Par contre, tu ne refuses jamais mon thé." },
                Flat = new[] { "Doucement ! On se connaît à peine.", "Reviens me saluer, on verra.", "Tu as l'air bien. Laisse-moi un peu de temps.", "On cause encore quelques jours, d'accord ?" },
                Bad = new[] { "Je suis mieux tranquille, en ce moment.", "Non, merci. Ce n'est pas contre toi.", "Des amis, j'en ai déjà trop qui me doivent de l'argent.", "Pas maintenant." }
            },
            [Topic.Insult] = new Lines
            {
                Bad = new[] { "Répète un peu ? Va apprendre la politesse !", "C'est à moi que tu parles comme ça ? On ne se connaît plus !", "On ne parle pas aux gens comme ça. Au revoir !", "Garde ta mauvaise bouche pour toi !" }
            }
        };

        /// <summary>Une réponse d'après la façon dont il l'a pris : 1 bien, 0 tiède, -1 mal. Vide s'il n'a rien à dire.</summary>
        /// <param name="turn">Change la phrase d'une fois à l'autre.</param>
        public static string Of(Topic topic, int mood, int turn)
        {
            if (!All.TryGetValue(topic.Id, out Lines lines)) return "";
            string[] said = mood > 0 ? lines.Good : mood < 0 ? lines.Bad : lines.Flat;
            return said.Length == 0 ? "" : said[(turn % said.Length + said.Length) % said.Length];
        }
    }
}
