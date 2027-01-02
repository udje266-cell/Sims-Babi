using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Ce que font là ceux qui sont posés dans le décor d'un lieu de travail : un métier du lieu pour ceux qui y travaillent, et pour les autres ce qui les amène
    /// (demandé par le créateur le 2 janvier 2027 : une coiffeuse tenait le bureau de la directrice). Leur nom et leur visage ne changent pas.
    /// </summary>
    static class WorkPeople
    {
        /// <summary>Un rôle au masculin, au féminin, et ce qu'il ou elle en raconte.</summary>
        static string[] Role(string man, string woman, string news) => new[] { man, woman, news };

        /// <summary>Ceux qui ont leur place à eux, au mètre près : « lieu|x|y ».</summary>
        static readonly Dictionary<string, string[]> Posts = new Dictionary<string, string[]>
        {
            ["bureaux|26|20"] = Role("directeur", "directrice", "Je signe, je décide, et je bois trop de café."),
            ["bureaux|6|9"] = Role("assistant de direction", "assistante de direction", "Son agenda, c'est moi. Et il est plein."),
            ["bureaux|9|9"] = Role("comptable", "comptable", "La fin du mois, c'est mon marathon."),
            ["bureaux|12|9"] = Role("analyste de données", "analyste de données", "Un tableau ne ment pas, mais il faut bien le lire."),
            ["bureaux|12|17"] = Role("développeur", "développeuse", "Ça marche. Surtout, ne touche à rien."),
            ["bureaux|9|13"] = Role("technicien informatique", "technicienne informatique", "J'ai éteint, rallumé, et ils m'ont pris pour un génie."),
            ["bureaux|18|18"] = Role("chef de projet", "cheffe de projet", "Cette réunion devait durer dix minutes."),
            ["bureaux|19|18"] = Role("contrôleur de gestion", "contrôleuse de gestion", "Je demande toujours combien ça coûte."),
            ["bureaux|17|18"] = Role("graphiste", "graphiste", "Ils veulent le logo plus gros. Encore."),
            ["hotel|10|9"] = Role("réceptionniste", "réceptionniste", "Bienvenue ! Ta clé, ton sourire, et l'ascenseur est par là."),
            ["caserne|13|6"] = Role("sapeur-pompier", "sapeuse-pompière", "Quarante secondes pour s'habiller. Aujourd'hui, trente-huit."),
            ["caserne|12|7"] = Role("instituteur", "institutrice", "Ma classe visite la caserne. Trois veulent déjà s'engager."),
            ["chantier|29|9"] = Role("conducteur de travaux", "conductrice de travaux", "Casque obligatoire, même pour saluer."),
            ["quai|11|18"] = Role("mareyeur", "mareyeuse", "J'attends la prochaine pirogue, les hôtels ont déjà commandé."),
            ["disques|7|9"] = Role("ingénieur du son", "ingénieure du son", "On la refait. C'était presque la bonne."),
            ["disques|24|12"] = Role("musicien", "musicienne", "J'attends mon tour depuis deux chansons."),
            ["disques|19|8"] = Role("choriste", "choriste", "Je chauffe ma voix. Et les oreilles du voisin."),
            ["plateau_tv|7|14"] = Role("costumier", "costumière", "Il me manque un bouton, et on tourne dans une minute."),
            ["plateau_tv|34|16"] = Role("technicien lumière", "technicienne lumière", "Un peu plus à gauche. Voilà, ne bouge plus."),
            ["studio|6|9"] = Role("invité de l'émission", "invitée de l'émission", "On m'a dit de rester simple. Je répète depuis ce matin."),
            ["universite|26|8"] = Role("professeur", "professeure", "Mon amphi était plein. Le café devait être fermé."),
        };

        /// <summary>Les autres, lieu par lieu : d'abord ceux qui vendent, puis ceux qui sont de passage.</summary>
        static readonly Dictionary<string, string[]> Sellers = new Dictionary<string, string[]>
        {
            ["halles"] = Role("vendeur de légumes", "vendeuse de légumes", "Mes tomates sont de ce matin, touche !"),
            ["quai"] = Role("vendeur de poisson", "vendeuse de poisson", "Il nageait encore il y a une heure."),
            ["stade"] = Role("vendeur de jus", "vendeuse de jus", "À chaque but, je vends dix bissaps."),
            ["cinema"] = Role("vendeur de pop-corn", "vendeuse de pop-corn", "Le film est long, prends le grand."),
            ["hotel"] = Role("réceptionniste", "réceptionniste", "Bienvenue ! Ta chambre est prête."),
            ["palace"] = Role("concierge", "concierge", "Demande-moi l'impossible, je dirai demain matin."),
        };
        static readonly Dictionary<string, string[]> Visitors = new Dictionary<string, string[]>
        {
            ["hopital"] = Role("patient", "patiente", "J'attends mes résultats. Ça va déjà mieux."),
            ["commissariat"] = Role("plaignant", "plaignante", "On m'a pris mon téléphone au marché. Je viens porter plainte."),
            ["mairie"] = Role("usager", "usagère", "Je viens chercher un extrait de naissance. J'ai le numéro 42."),
            ["tribunal"] = Role("plaignant", "plaignante", "Mon voisin et moi, on n'est pas d'accord sur un manguier."),
            ["universite"] = Role("étudiant", "étudiante", "J'ai un examen lundi, et déjà trois excuses."),
            ["ecole"] = Role("parent d'élève", "parent d'élève", "La maîtresse veut me voir. Je révise."),
            ["bureaux"] = Role("client", "cliente", "J'ai rendez-vous à l'accueil, je suis en avance."),
            ["restaurant"] = Role("client", "cliente", "Ne le dis à personne, mais leur sauce est la meilleure."),
            ["atelier"] = Role("client", "cliente", "Ma voiture fait un bruit. Ou alors c'est moi."),
            ["salon"] = Role("client", "cliente", "Juste les pointes. C'est ce que je dis toujours."),
            ["supermarche"] = Role("client", "cliente", "Je venais pour du sel. Regarde mon panier."),
            ["halles"] = Role("client", "cliente", "Je négocie depuis dix minutes, elle commence à rire."),
            ["quai"] = Role("docker", "docker", "Le bateau de riz arrive, garde ton dos droit."),
            ["studio"] = Role("danseur", "danseuse", "Le clip sort vendredi, mes genoux le savent déjà."),
            ["depot"] = Role("voyageur", "voyageuse", "Je pars au village avec deux sacs et une poule."),
            ["pepiniere"] = Role("client", "cliente", "Je cherche une plante qui pardonne les oublis."),
            ["scene"] = Role("spectateur", "spectatrice", "Je suis là depuis l'ouverture, j'ai la meilleure place."),
            ["stade"] = Role("supporter", "supportrice", "On va gagner. On le dit chaque semaine."),
            ["cinema"] = Role("spectateur", "spectatrice", "Chut, ça commence !"),
            ["hotel"] = Role("client de l'hôtel", "cliente de l'hôtel", "Le lit est si bon que j'ai raté le petit déjeuner."),
            ["palace"] = Role("client du palace", "cliente du palace", "Ils ont plié ma serviette en cygne. Je n'ose plus l'utiliser."),
        };
        static readonly string[] Dancer = Role("danseur", "danseuse", "Cinq, six, sept, huit, et on sourit !"), Player = Role("footballeur", "footballeuse", "L'entraîneur regarde, alors je cours."),
            Seller = Role("vendeur", "vendeuse", "Regarde bien, touche, et dis-moi ton prix.");

        /// <summary>Le rôle de cette personne du décor, ou null hors d'un lieu de travail.</summary>
        public static string[] RoleOf(string streetId, StreetProp prop)
        {
            if (!(Workplace.Inside(streetId) is { } place) || !StreetModels.IsPerson(prop.Model)) return null;
            if (Posts.TryGetValue($"{place.Id}|{(int)prop.X}|{(int)prop.Y}", out string[] role)) return role;
            if (prop.Model.StartsWith("danse", StringComparison.Ordinal)) return Dancer;
            if (prop.Model.StartsWith("vendeu", StringComparison.Ordinal)) return Sellers.TryGetValue(place.Id, out role) ? role : Seller;
            // Ceux qui sont sur la pelouse jouent, ceux des gradins regardent.
            if (place.Id == "stade" && prop.Y < 30f) return Player;
            return Visitors.TryGetValue(place.Id, out role) ? role : null;
        }

        static readonly Lazy<Dictionary<int, string[]>> Known = new Lazy<Dictionary<int, string[]>>(Gather);

        /// <summary>Le rôle de l'habitant qui a ce tirage, ou null. Il le garde partout : dans la liste des amis comme sur place. Les hôtels des joueurs se lisent à l'arrivée.</summary>
        public static string[] RoleOf(int seed) => Known.Value.TryGetValue(seed, out string[] role) ? role : null;

        static Dictionary<int, string[]> Gather()
        {
            var found = new Dictionary<int, string[]>();
            foreach (Workplace place in Workplace.All)
            {
                if (place.IsHotel) continue;
                foreach (Commune commune in Abidjan.City.Communes)
                {
                    string plan = place.PlanIn(commune.Id);
                    foreach (StreetProp prop in StreetMap.Of(plan).Props)
                        if (RoleOf(plan, prop) is { } role) found[Citizens.SeedAt(plan, prop)] = role;
                }
            }
            return found;
        }
    }
}
