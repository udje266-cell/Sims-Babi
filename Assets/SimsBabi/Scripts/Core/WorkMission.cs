using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Une étape d'une mission : où aller (la tâche a son endroit dans le lieu) et ce qu'il faut y faire.</summary>
    public sealed class MissionStep
    {
        public WorkTask Task;
        public string Text;
    }

    /// <summary>
    /// Une petite mission de travail : quatre étapes à suivre dans l'ordre, chacune à un endroit du lieu, puis une question sur le métier.
    /// Deux missions font la part du jour (Workplace.TasksPerDay) : la prime reste celle d'une tâche, rien de plus.
    /// </summary>
    public sealed partial class WorkMission
    {
        public const int StepsPerMission = 4, Choices = 3;

        public string Title, Question;
        public string[] Jobs, Answers;
        public int Right;
        public MissionStep[] Steps;

        /// <summary>L'échelon où on la reçoit : 1 pour celles de ce fichier, 2 à 5 pour celles de WorkPromotions.cs.</summary>
        public int Grade = 1;

        static WorkMission Up(int grade, string jobs, string title, params string[] lines)
        {
            WorkMission mission = Of(jobs, title, lines);
            mission.Grade = grade;
            return mission;
        }

        /// <param name="jobs">Métiers, séparés par des virgules.</param>
        /// <param name="lines">Quatre étapes « tâche|consigne », la question, puis trois réponses, la bonne précédée d'une étoile.</param>
        static WorkMission Of(string jobs, string title, params string[] lines)
        {
            var mission = new WorkMission { Jobs = jobs.Split(','), Title = title, Steps = new MissionStep[StepsPerMission], Question = lines[StepsPerMission], Answers = new string[Choices] };
            for (int i = 0; i < StepsPerMission; i++)
            {
                int cut = lines[i].IndexOf('|');
                mission.Steps[i] = new MissionStep { Task = WorkTask.Find(lines[i].Substring(0, cut)), Text = lines[i].Substring(cut + 1) };
            }
            for (int i = 0; i < Choices; i++)
            {
                string answer = lines[StepsPerMission + 1 + i];
                if (answer[0] == '*') mission.Right = i;
                mission.Answers[i] = answer.TrimStart('*');
            }
            return mission;
        }

        public bool IsFor(Job job) => job != null && Array.IndexOf(Jobs, job.Id) >= 0;

        /// <summary>
        /// La mission en cours : elle ne dépend que du jour, de l'échelon et de la part déjà faite, donc une coupure ne la perd pas. Null une fois la part du jour faite.
        /// Au-dessus du premier échelon, la journée commence par le travail de cet échelon ; la suite vient de l'un des deux d'avant.
        /// </summary>
        public static WorkMission Now(Job job, int day, int done, int level = 1)
        {
            if (job == null || done >= Workplace.TasksPerDay) return null;
            const int perDay = Workplace.TasksPerDay / StepsPerMission;
            int rank = done / StepsPerMission;
            List<WorkMission> mine = ForJob(job);
            List<WorkMission> own = level > 1 ? mine.FindAll(mission => mission.Grade == level) : null, known = mine.FindAll(mission => mission.Grade < Math.Max(2, level) && mission.Grade >= level - 2);
            if (own != null && own.Count > 0 && rank == 0) return own[day % own.Count];
            return known.Count == 0 ? null : known[(level > 1 ? day * (perDay - 1) + rank - 1 : day * perDay + rank) % known.Count];
        }

        /// <summary>La place d'une mission dans la liste, -1 pour aucune. Elle voyage sur le réseau : on ajoute à la fin.</summary>
        public static int RankOf(WorkMission mission)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == mission) return i;
            return -1;
        }

        public static WorkMission At(int rank) => rank >= 0 && rank < All.Count ? All[rank] : null;

        public static List<WorkMission> ForJob(Job job)
        {
            var mine = new List<WorkMission>();
            foreach (WorkMission mission in All)
                if (mission.IsFor(job)) mine.Add(mission);
            return mine;
        }

        /// <summary>D'abord celles de tous, puis celles que l'on gagne en montant : la place voyage sur le réseau.</summary>
        public static readonly IReadOnlyList<WorkMission> All = Everything();

        static WorkMission[] Everything()
        {
            var all = new List<WorkMission>(Firsts());
            all.AddRange(Promoted());
            return all.ToArray();
        }

        static WorkMission[] Firsts() => new[]
        {
            // ---------------------------------------------------------------- Hôpital
            Of("medecin,urgentiste", "Kouamé a de la fièvre",
                "accueil_malade|Va à l'accueil et appelle le petit Kouamé.", "tension|Installe-le aux urgences et prends sa tension.", "labo|Porte sa prise de sang au laboratoire.", "consultation|Retourne à ton bureau et parle à sa maman.",
                "Il a 39 et n'a rien bu depuis ce matin. Que dis-tu à sa maman ?", "*De l'eau souvent, du repos, et on le revoit demain", "Une heure de football au soleil", "Un peu plus de piment dans la sauce"),
            Of("medecin,urgentiste,chirurgien", "Une chute de moto",
                "installer|Aide les brancardiers à installer le blessé.", "radio|Va lire la radio de sa jambe.", "perfusion|Vérifie sa perfusion contre la douleur.", "consultation|Explique-lui la suite à ton bureau.",
                "La radio montre un os cassé, bien en place. Que fais-tu ?", "Je lui demande de marcher un peu", "*Je fais poser un plâtre", "Je lui rends son casque et au revoir"),
            Of("chirurgien", "L'appendicite de Tantie Rose",
                "radio|Regarde d'abord ses images au négatoscope.", "labo|Vérifie son groupe sanguin au laboratoire.", "perfusion|Contrôle sa perfusion avant le bloc.", "pansement|L'opération est finie : vérifie son pansement.",
                "Avant d'opérer, que vérifies-tu toujours ?", "La couleur du drap", "L'heure du match", "*Son nom, et ce qu'on doit opérer"),
            Of("infirmier,soignant,sage_femme", "Le tour du matin",
                "transmission|Lis les consignes de la nuit à l'accueil.", "tension|Prends la tension du lit un.", "pansement|Change le pansement du lit trois.", "perfusion|Va vérifier la perfusion, côté chambres.",
                "Avant de toucher un pansement, que fais-tu ?", "*Je me lave les mains", "Je souffle dessus", "Je demande à un visiteur de le faire"),
            Of("infirmier,soignant", "La salle d'attente est pleine",
                "accueil_malade|Va à l'accueil : note qui arrive, et pourquoi.", "installer|Accompagne un vieux monsieur jusqu'à son lit.", "reserve|Prends des compresses dans la réserve.", "pansement|Soigne la petite coupure du lit trois.",
                "Trois personnes attendent. Qui passe en premier ?", "Celui qui parle le plus fort", "*Celle qui respire mal", "Celui qui a apporté des beignets"),
            Of("sage_femme", "Un bébé est en route",
                "accueil_malade|Accueille la future maman, elle souffle fort.", "installer|Installe-la au calme, avec deux oreillers.", "tension|Surveille sa tension entre deux contractions.", "perfusion|Vérifie la perfusion, tout avance bien.",
                "Le bébé est né et crie très fort. Que fais-tu d'abord ?", "Je l'inscris à l'école", "Je lui demande de se calmer", "*Je le mets au chaud contre sa maman"),
            Of("ambulancier", "Départ dans cinq minutes",
                "materiel|Vérifie le matériel de secours dans le casier.", "transmission|Prends l'adresse et le nom à l'accueil.", "reserve|Complète la trousse à la réserve.", "installer|Tu es de retour : installe le malade.",
                "Une voiture ne s'écarte pas devant l'ambulance. Que fais-tu ?", "Je descends lui faire la leçon", "*Je garde la sirène et je double quand c'est sûr", "Je rentre à l'hôpital"),
            Of("ambulancier", "Le transfert de Papi Ali",
                "accueil_malade|Demande à l'accueil où est Papi Ali.", "tension|Vérifie qu'il peut voyager : prends sa tension.", "materiel|Prépare l'oxygène et la couverture.", "transmission|Donne ses papiers à l'équipe suivante.",
                "Papi Ali a froid pendant le trajet. Que fais-tu ?", "*Je le couvre et je lui parle", "J'ouvre les fenêtres", "Je roule plus vite en chantant"),
            Of("pharmacien", "La file de la pharmacie",
                "ordonnance|Va au comptoir lire la première ordonnance.", "reserve|Cherche la boîte dans l'armoire.", "labo|Passe au laboratoire vérifier une préparation.", "ordonnance|Reviens donner la boîte et expliquer.",
                "L'écriture du médecin est illisible. Que fais-tu ?", "Je devine", "Je donne la boîte la plus jolie", "*J'appelle le médecin"),
            Of("pharmacien", "L'inventaire",
                "reserve|Compte les boîtes et sors celles qui périment.", "labo|Note ce qui manque au laboratoire.", "accueil_malade|Préviens l'accueil que la livraison arrive.", "reserve|Range la livraison, les plus anciennes devant.",
                "Une boîte est périmée depuis hier. Que fais-tu ?", "*Je la retire de l'armoire", "Je la mets en promotion", "Je gratte la date"),

            // ---------------------------------------------------------------- Commissariat
            Of("police", "Le coq volé de Tonton Blé",
                "plainte|Va au bureau et prends la plainte de Tonton Blé.", "main_courante|Note tout dans la main courante.", "cellules|Passe voir si le suspect d'hier a parlé.", "rapport|Tape ton rapport au bureau du fond.",
                "Un voisin jure avoir vu le coq. Que lui demandes-tu ?", "La recette du kedjenou", "*Où, quand, et avec qui", "S'il a un coq à vendre"),
            Of("police", "La garde de jour",
                "cellules|Commence par la ronde des cellules.", "rapport|Relis le rapport de la nuit.", "plainte|Une dame a perdu son sac : reçois-la.", "main_courante|Écris son histoire dans la main courante.",
                "La dame ne sait plus la couleur de son sac. Que fais-tu ?", "*Je lui laisse le temps et je note ce qu'elle sait", "J'écris rose, c'est plus gai", "Je ferme le bureau"),

            // ---------------------------------------------------------------- Mairie
            Of("etat_civil", "Bienvenue à la petite Aya",
                "guichet|Oriente le jeune papa qui cherche le bon guichet.", "extrait|Au premier guichet, établis l'extrait de naissance.", "registre|Écris la naissance dans le registre.", "signature|Légalise la signature du papa.",
                "Le papa a oublié le papier de la maternité. Que fais-tu ?", "J'invente la date", "*Je garde son dossier et il revient avec le papier", "Je déclare deux bébés"),
            Of("etat_civil", "Mariage à dix heures",
                "salle_mariage|Prépare la salle : chaises et fleurs.", "registre|Sors le grand registre des mariages.", "guichet|Guide les invités, ils sont très nombreux.", "extrait|Prépare le livret des mariés au guichet.",
                "Les mariés ont quarante minutes de retard. Que fais-tu ?", "Je marie les témoins", "Je pars avec le gâteau", "*Je fais patienter tout le monde avec le sourire"),

            // ---------------------------------------------------------------- Tribunal
            Of("avocat,juriste", "L'affaire de la clôture",
                "client|Reçois ton client, il est très en colère.", "dossier|Étudie le dossier : où passe la limite du terrain ?", "acte|Demande une copie de l'acte au greffe.", "archives|Cherche l'ancien plan dans les archives.",
                "L'acte donne raison au voisin. Que dis-tu à ton client ?", "*La vérité, et je propose un arrangement", "De déplacer la clôture la nuit", "Que je n'ai rien vu"),
            Of("avocat", "Première plaidoirie",
                "dossier|Relis ton dossier une dernière fois.", "client|Rassure ton client.", "acte|Dépose tes pièces au greffe.", "plaider|Va à la barre et plaide.",
                "Le juge te pose une question dont tu ignores la réponse.", "Je change de sujet", "*Je demande un instant pour vérifier", "J'éternue jusqu'à la pause"),
            Of("magistrat", "L'affaire du mouton",
                "dossier|Lis le dossier dans le bureau.", "audience|Ouvre l'audience et écoute les deux voisins.", "archives|Cherche une affaire semblable aux archives.", "jugement|Rédige ton jugement.",
                "L'un des voisins est le cousin de ton chauffeur. Que fais-tu ?", "Je lui donne raison", "Je demande un gigot", "*Je le signale, et je juge comme pour tout le monde"),
            Of("magistrat", "Une longue matinée",
                "sieges|Attends que la salle soit installée.", "audience|Fais entrer la première affaire.", "dossier|Vérifie une pièce du dossier.", "jugement|Écris ta décision et signe-la.",
                "Quelqu'un crie dans la salle. Que fais-tu ?", "*Je demande le silence, puis je suspends si ça continue", "Je crie plus fort", "Je compte jusqu'à mille"),
            Of("clerc,notaire,huissier", "La vente de la maison bleue",
                "client|Reçois le vendeur et l'acheteuse.", "dossier|Vérifie que les papiers sont complets.", "acte|Copie l'acte au greffe.", "archives|Classe l'original aux archives.",
                "Il manque la signature du frère, copropriétaire. Que fais-tu ?", "Je l'imite", "*Rien ne se signe sans lui", "Je dis que la maison est verte"),
            Of("juriste,clerc,notaire,huissier", "Le dossier introuvable",
                "archives|Cherche le dossier aux archives.", "acte|Il est au greffe : fais-en une copie.", "dossier|Étudie la page douze dans le bureau.", "client|Explique le résultat au client.",
                "Le client veut une réponse tout de suite. Que dis-tu ?", "Oui à tout", "Non à tout", "*Ce qui est sûr, et ce qui reste à vérifier"),
            Of("gardien", "Ouverture des portes",
                "entree|Va au portique et contrôle les sacs.", "ronde|Fais le tour par la gauche.", "sieges|Vérifie la salle d'audience.", "entree|Reviens au portique, la foule arrive.",
                "Un homme refuse de montrer son sac. Que fais-tu ?", "*Il n'entre pas, et j'appelle un collègue", "Je fouille de force", "Je ferme les yeux"),
            Of("gardien", "Un sac oublié",
                "sieges|Un sac est resté sous un banc : va voir.", "ronde|Éloigne les gens par le couloir de gauche.", "entree|Demande à l'entrée à qui il est.", "sieges|Son propriétaire l'attend dans la salle.",
                "Comment être sûr que le sac est à lui ?", "Il a l'air gentil", "*Il me dit ce qu'il y a dedans", "C'est le premier arrivé"),

            // ---------------------------------------------------------------- Université
            Of("professeur", "Le grand amphi",
                "bibliotheque|Prends ton livre à la bibliothèque.", "cours|Va au pupitre et commence le cours.", "tableau|Explique la partie difficile au tableau.", "copies|Corrige les copies de la semaine dernière.",
                "Deux copies sont identiques, fautes comprises. Que fais-tu ?", "Je donne la moyenne à la classe", "Je félicite les jumeaux", "*Je reçois les deux étudiants"),
            Of("professeur,chercheur", "La thèse de Mariam",
                "copies|Lis son chapitre à ton bureau.", "bibliotheque|Vérifie ses sources à la bibliothèque.", "programme|Relance ses calculs sur l'ordinateur.", "copies|Note tes remarques dans la marge.",
                "Un résultat te paraît trop beau. Que conseilles-tu ?", "*Refaire la mesure", "Arrondir un peu", "L'encadrer au mur"),
            Of("chercheur", "La machine apprend",
                "programme|Lance l'entraînement sur l'ordinateur.", "bibliotheque|Pendant ce temps, lis un article récent.", "copies|Note tes résultats au bureau.", "tableau|Explique-les aux étudiants, au tableau.",
                "Ton programme confond un chat et un pagne. Que fais-tu ?", "Je renomme le chat", "*Je lui montre plus d'exemples", "J'éteins l'écran"),

            // ---------------------------------------------------------------- École
            Of("instituteur,animateur", "La lettre A",
                "classe_appel|Va au pupitre et fais l'appel.", "classe_tableau|Écris un grand A au tableau.", "classe_exercice|Passe entre les tables pour aider.", "classe_cahiers|Corrige les cahiers à ton bureau.",
                "Yao a écrit son A à l'envers. Que fais-tu ?", "Je barre la page", "Je retourne le cahier", "*Je refais le geste avec lui"),
            Of("instituteur,animateur", "L'après-midi des petits",
                "ecole_lecture|Lis une histoire au coin lecture.", "ecole_dessin|Installe l'atelier de dessin.", "ecole_recre|Surveille la récréation.", "ecole_cantine|Aide à servir le goûter.",
                "Deux enfants veulent le même crayon rouge. Que fais-tu ?", "*Chacun son tour, et je donne le bleu en attendant", "Je garde le crayon pour moi", "Je le casse en deux"),
            Of("enseignant,college", "Contrôle surprise",
                "classe_appel|Fais l'appel, ils sont tous là.", "classe_exercice|Distribue les sujets entre les tables.", "classe_tableau|Écris la correction au tableau.", "classe_cahiers|Note les copies à ton bureau.",
                "La moitié de la classe a raté la même question. Que fais-tu ?", "Je retire cinq points à tous", "*Je réexplique cette partie demain", "Je cache les copies"),
            Of("enseignant,college", "La réunion des parents",
                "ecole_registre|Prends le carnet de notes dans le classeur.", "ecole_parents|Reçois la maman de Koffi.", "classe_cahiers|Montre-lui les progrès de son fils.", "ecole_recre|Va en parler avec Koffi dans la cour.",
                "Koffi bavarde, mais il progresse. Comment le dire ?", "Il parle trop, c'est tout", "Il sera président", "*D'abord ses progrès, puis un effort précis"),
            Of("proviseur", "Lundi, huit heures",
                "ecole_recre|Accueille les élèves dans la cour.", "ecole_registre|Signe les registres.", "classe_appel|Remplace un professeur en retard : fais l'appel.", "ecole_parents|Reçois un papa inquiet.",
                "Un professeur sera absent toute la semaine. Que fais-tu ?", "*Je trouve un remplaçant et je préviens les parents", "Je ferme le lycée", "Je mets un poster de lui en classe"),
            Of("proviseur", "La nouvelle cantine",
                "ecole_cantine|Goûte le repas avant les élèves.", "ecole_parents|Explique les prix aux parents.", "ecole_registre|Vérifie les comptes dans le classeur.", "classe_exercice|Passe dire le menu aux classes.",
                "Le budget ne suffit pas pour le mois. Que fais-tu ?", "Je sers une portion sur deux", "*Je cherche un fournisseur moins cher et je le dis aux parents", "J'emprunte à un élève"),

            // ---------------------------------------------------------------- Bureaux : les chiffres
            Of("comptable,controleur", "Il manque 500 F",
                "bureau_chiffres|Va à ton poste et refais les comptes.", "bureau_archives|Cherche la facture dans le classeur.", "bureau_impression|Imprime le relevé du mois.", "bureau_chiffres|Corrige la ligne et recompte.",
                "Tu trouves enfin : un café payé deux fois. Que fais-tu ?", "Je bois le deuxième", "J'ajoute 500 F de ma poche", "*Je corrige et je note pourquoi"),
            Of("comptable,controleur,directeur", "La clôture du mois",
                "bureau_archives|Rassemble les factures au classeur.", "bureau_chiffres|Vérifie les comptes à ton poste.", "bureau_reunion|Présente les chiffres en réunion.", "bureau_direction|Fais signer la direction.",
                "Un service a dépensé le double de son budget. Que dis-tu ?", "*Je demande ce qui s'est passé avant de juger", "Je cache la ligne", "Je supprime le service"),
            Of("banque,directeur", "Le financement du pont",
                "bureau_accueil|Accueille le client à l'entrée.", "bureau_chiffres|Calcule ce qu'il pourra rembourser.", "bureau_tableau|Explique les risques au tableau.", "bureau_direction|Va défendre le dossier à la direction.",
                "Le projet est beau, mais le client cache une dette. Que fais-tu ?", "Je fais comme si de rien n'était", "*Je m'arrête et je lui demande des explications", "Je double la somme"),
            Of("banque", "Un prêt pour la boulangerie",
                "bureau_telephone|Rappelle la boulangère.", "bureau_archives|Sors son dossier du classeur.", "bureau_chiffres|Étudie ses ventes des six derniers mois.", "bureau_accueil|Reçois-la et donne ta réponse.",
                "Ses ventes sont bonnes, mais irrégulières. Que proposes-tu ?", "De tout refuser", "De prêter sans regarder", "*Un prêt plus petit, avec des échéances souples"),

            // ---------------------------------------------------------------- Bureaux : l'informatique
            Of("developpeur,ingenieur,mobile", "Le bouton qui ne fait rien",
                "bureau_telephone|Écoute le client : le bouton ne marche pas.", "bureau_code|Cherche l'erreur dans le code.", "bureau_tests|Teste la correction.", "bureau_reunion|Annonce la bonne nouvelle à l'équipe.",
                "La correction marche sur ton téléphone seulement. Que fais-tu ?", "Je prête mon téléphone au client", "*Je teste sur d'autres appareils", "Je dis que c'est voulu"),
            Of("developpeur,ingenieur,mobile", "Une nouvelle application",
                "bureau_tableau|Dessine l'idée au tableau.", "bureau_code|Écris la première version.", "bureau_tests|Fais-la essayer à un collègue.", "bureau_code|Corrige ce qu'il n'a pas compris.",
                "Ton collègue se perd dès le premier écran. Que fais-tu ?", "J'écris un manuel de 80 pages", "Je change de collègue", "*Je rends l'écran plus simple"),
            Of("jeux_video,studio", "Le boss est trop fort",
                "bureau_tests|Joue au niveau trois : le boss gagne toujours.", "bureau_code|Baisse un peu sa force.", "bureau_dessin|Redessine ses yeux, il fait peur aux petits.", "bureau_reunion|Montre la nouvelle version à l'équipe.",
                "Les testeurs le trouvent maintenant trop facile. Que fais-tu ?", "*Je cherche un réglage entre les deux", "Je supprime le boss", "Je triple sa force"),
            Of("jeux_video,studio", "Le jour de la sortie",
                "bureau_reunion|Fais le point avec l'équipe.", "bureau_tests|Lance un dernier essai complet.", "bureau_impression|Imprime l'affiche du jeu.", "bureau_telephone|Réponds aux premiers joueurs.",
                "Un joueur trouve un gros défaut une heure avant. Que fais-tu ?", "Je débranche le téléphone", "*Je repousse un peu et je corrige", "J'appelle ça une surprise"),
            Of("webdesign", "Le site de la couturière",
                "bureau_accueil|Accueille la couturière et écoute ses envies.", "bureau_dessin|Dessine une maquette.", "bureau_impression|Imprime-la pour la lui montrer.", "bureau_dessin|Ajoute ses photos de pagnes.",
                "Elle veut douze couleurs sur la page. Que réponds-tu ?", "Douze, c'est trop peu", "Je n'en mets aucune", "*Je lui montre la même page avec trois couleurs"),
            Of("webdesign", "Un logo pour le maquis",
                "bureau_telephone|Appelle le patron du maquis.", "bureau_tableau|Essaie des idées au tableau.", "bureau_dessin|Dessine les deux meilleures.", "bureau_reunion|Présente-les en réunion.",
                "Le patron préfère celle que tu aimes le moins. Que fais-tu ?", "*Je lui explique mon avis, puis il choisit", "J'efface la sienne", "Je dis que le fichier est perdu"),
            Of("donnees,saisie", "Les fiches du recensement",
                "bureau_archives|Prends la pile de fiches.", "bureau_saisie|Saisis-les à ton poste.", "bureau_chiffres|Vérifie que le total est juste.", "bureau_impression|Imprime le résultat.",
                "Une fiche dit que Moussa a 214 ans. Que fais-tu ?", "Je lui souhaite bon anniversaire", "*Je la mets de côté et je fais vérifier", "J'écris 21, ça passe"),
            Of("donnees,saisie", "Le tableau de la directrice",
                "bureau_telephone|Demande ce qu'elle veut savoir.", "bureau_saisie|Rassemble les chiffres.", "bureau_tableau|Dessine la courbe au tableau.", "bureau_direction|Va la lui expliquer.",
                "La courbe monte, mais il manque un mois. Que dis-tu ?", "Rien, elle est jolie", "J'invente le mois", "*Je le dis avant tout le reste"),
            Of("reseau,systeme,telecom,technicien,cybercafe", "Plus d'internet au deuxième",
                "bureau_telephone|Écoute la panne au téléphone.", "bureau_serveur|Regarde les voyants des serveurs.", "bureau_cables|Trouve le câble débranché.", "bureau_depannage|Vérifie le poste de la comptable.",
                "Tout remarche. Que fais-tu avant de partir ?", "*Je note la panne et je fixe le câble", "Je débranche autre chose", "Je demande un pourboire au câble"),
            Of("reseau,systeme,telecom,technicien,cybercafe", "L'ordinateur qui rame",
                "bureau_accueil|Un client arrive avec son ordinateur.", "bureau_depannage|Ouvre-le et cherche pourquoi il rame.", "bureau_tests|Fais un essai.", "bureau_accueil|Rends-le et explique.",
                "Il avait quarante programmes ouverts. Que lui conseilles-tu ?", "D'en ouvrir quarante de plus", "D'acheter trois ordinateurs", "*De fermer ceux dont il ne se sert pas"),
            Of("cybersecurite,securite_info", "Le message bizarre",
                "bureau_alerte|Une alerte s'affiche : va voir les écrans.", "bureau_depannage|Regarde le poste qui a reçu le message.", "bureau_serveur|Vérifie que rien n'est entré.", "bureau_reunion|Préviens toute l'équipe.",
                "« Vous avez gagné, donnez votre mot de passe. » Que dis-tu ?", "De répondre vite", "*De ne jamais donner son mot de passe", "De partager le gain"),
            Of("cybersecurite,securite_info", "La visite de contrôle",
                "bureau_serveur|Fais le tour des serveurs.", "bureau_alerte|Lis les alertes de la nuit.", "bureau_tableau|Explique les points faibles au tableau.", "bureau_direction|Propose un plan à la direction.",
                "Le mot de passe du directeur est « 1234 ». Que fais-tu ?", "Je l'écris au tableau", "J'ajoute un 5", "*Je lui en fais choisir un long, en privé"),
            Of("chef_projet,ingenieur", "Livraison vendredi",
                "bureau_reunion|Ouvre la réunion du matin.", "bureau_tableau|Partage les tâches au tableau.", "bureau_tests|Regarde où en sont les essais.", "bureau_telephone|Donne des nouvelles au client.",
                "Il reste cinq jours de travail et trois jours. Que dis-tu ?", "*Je préviens le client et on choisit l'essentiel", "Tout sera prêt, promis", "Je change le calendrier du mur"),
            Of("chef_projet", "Deux équipes fâchées",
                "bureau_accueil|Écoute la première équipe.", "bureau_telephone|Appelle la deuxième.", "bureau_reunion|Réunis tout le monde.", "bureau_archives|Écris l'accord et range-le.",
                "Chacun dit que c'est la faute de l'autre. Que fais-tu ?", "Je tire à pile ou face", "*On cherche d'abord comment avancer", "Je pars en congé"),
            Of("architecte,agent_immo", "La maison de la famille Koné",
                "bureau_accueil|Accueille la famille et écoute ses besoins.", "bureau_dessin|Dessine le plan de la maison.", "bureau_chiffres|Calcule le prix.", "bureau_reunion|Présente-leur le tout.",
                "Ils veulent cinq chambres avec le budget de trois. Que dis-tu ?", "Cinq chambres sans murs", "De dormir debout", "*On en fait trois, et on prévoit la place des autres"),
            Of("architecte,agent_immo", "Visite à seize heures",
                "bureau_telephone|Confirme la visite au téléphone.", "bureau_archives|Prends le dossier de l'appartement.", "bureau_impression|Imprime le plan.", "bureau_accueil|Reçois l'acheteuse.",
                "Elle demande s'il y a des fuites. Il y en a une. Que dis-tu ?", "*La vérité, et le prix de la réparation", "Que c'est une fontaine", "Que je n'entends rien"),

            // ---------------------------------------------------------------- Restaurant
            Of("cuisinier,garba", "Le coup de feu de midi",
                "cuisine_commandes|Prends la commande de la table du fond.", "cuisine_braise|Mets le poisson sur la braise.", "cuisine_dressage|Dresse l'assiette avec l'attiéké.", "cuisine_service|Apporte-la tant que c'est chaud.",
                "Le client voulait sans piment, tu en as mis. Que fais-tu ?", "Je lui apporte un seau d'eau", "*Je refais son assiette", "Je lui dis d'être courageux"),
            Of("cuisinier,chef", "La sauce du jour",
                "cuisine_frigo|Sors les légumes du frigo.", "cuisine_decoupe|Coupe-les sur le plan de travail.", "cuisine_feu|Surveille la marmite.", "cuisine_epices|Goûte et assaisonne.",
                "La sauce est trop salée. Que fais-tu ?", "J'ajoute du sel", "Je la sers dans le noir", "*J'allonge avec de l'eau et des légumes"),
            Of("garba", "Le garba de onze heures",
                "cuisine_frigo|Sors le thon du frigo.", "cuisine_feu|Fais chauffer l'huile.", "cuisine_dressage|Prépare les assiettes : attiéké, oignon, piment.", "cuisine_caisse|Encaisse, la file est longue.",
                "Il reste dix portions et quinze clients. Que fais-tu ?", "*Je préviens la fin de la file tout de suite", "Je coupe les assiettes en deux sans le dire", "Je me cache"),
            Of("chef", "Le grand dîner de l'hôtel",
                "cuisine_decoupe|Montre la découpe à ta brigade.", "cuisine_feu|Lance le plat principal.", "cuisine_dressage|Dresse vingt assiettes identiques.", "cuisine_service|Va saluer la table d'honneur.",
                "Un invité est allergique à l'arachide. Que fais-tu ?", "J'en mets moins", "*Je prépare son plat à part, sans arachide", "Je ne dis rien"),
            Of("cuisinier,chef,garba", "Tout doit briller",
                "cuisine_vaisselle|Commence par la plonge.", "cuisine_frigo|Range le frigo et vérifie les dates.", "cuisine_epices|Remplis les pots d'épices.", "cuisine_caisse|Compte la caisse du service.",
                "Un plat a passé la nuit hors du frigo. Que fais-tu ?", "Je le sers au petit matin", "J'ajoute du citron", "*Je le jette"),

            // ---------------------------------------------------------------- Atelier
            Of("mecanicien,vulcanisateur", "Le taxi qui tire à gauche",
                "atelier_accueil|Écoute le chauffeur du taxi.", "atelier_roue|Regarde la roue avant.", "atelier_outils|Prends la clé en croix dans le casier.", "atelier_essai|Remonte la roue et fais un essai.",
                "Le pneu a un clou, mais il tient encore. Que fais-tu ?", "*Je retire le clou et je répare", "Je peins le clou en noir", "J'en ajoute un de l'autre côté"),
            Of("mecanicien,vulcanisateur", "Ça fume sous le capot",
                "atelier_capot|Ouvre le capot, doucement.", "atelier_outils|Va chercher une durite neuve.", "atelier_capot|Change la durite et remets de l'eau.", "atelier_facture|Fais la facture, sans rien gonfler.",
                "Le moteur est encore brûlant. Que fais-tu ?", "J'ouvre le bouchon tout de suite", "*J'attends qu'il refroidisse", "Je souffle dessus"),
            Of("frigoriste,atelier", "Le frigo de la poissonnière",
                "atelier_accueil|La poissonnière est pressée : écoute-la.", "atelier_frigo|Contrôle le moteur du frigo.", "atelier_etabli|Répare la pièce à l'établi.", "atelier_frigo|Remonte-la et vérifie le froid.",
                "La réparation coûte presque le prix d'un neuf. Que dis-tu ?", "Rien, je répare", "Je garde le frigo", "*Je lui donne les deux prix et elle choisit"),
            Of("telephones,frigoriste,atelier", "Après le délestage",
                "atelier_accueil|Trois appareils sont arrivés : note-les.", "atelier_etabli|Teste les fusibles à l'établi.", "atelier_outils|Cherche un fusible neuf.", "atelier_essai|Rebranche et fais l'essai.",
                "Le nouveau fusible grille aussitôt. Que fais-tu ?", "J'en mets un plus gros", "*Je cherche le court-circuit d'abord", "J'en grille dix autres"),
            Of("telephones", "L'écran en étoile",
                "atelier_accueil|Une étudiante apporte son téléphone.", "atelier_ecran|Démonte l'écran sous la loupe.", "atelier_outils|Prends un écran neuf.", "atelier_ecran|Pose-le et teste chaque coin.",
                "Ses photos s'affichent pendant le test. Que fais-tu ?", "*Je ne regarde pas et j'éteins", "Je choisis les plus belles", "J'appelle mon cousin"),
            Of("menuisier,soudeur", "Un portail pour la villa",
                "atelier_accueil|Note les mesures du client.", "atelier_mesure|Trace les pièces.", "atelier_decoupe|Coupe-les à la bonne longueur.", "atelier_soudure|Assemble le tout.",
                "Une barre est trop courte de deux centimètres. Que fais-tu ?", "Je tire dessus", "Je raccourcis la villa", "*J'en coupe une autre"),
            Of("menuisier", "Le lit des jumeaux",
                "atelier_mesure|Mesure deux fois les planches.", "atelier_decoupe|Coupe une seule fois.", "atelier_etabli|Ponce et monte le lit.", "atelier_facture|Prépare la facture et la livraison.",
                "Une planche a un nœud fendu. Que fais-tu ?", "Je la mets au milieu", "*Je la garde pour une petite pièce", "Je la couvre de colle"),
            Of("soudeur", "La grille qui lâche",
                "atelier_outils|Mets ton masque et tes gants.", "atelier_soudure|Refais la soudure.", "atelier_mesure|Vérifie que la grille est droite.", "atelier_essai|Tire dessus : elle doit tenir.",
                "Un enfant s'approche pour regarder l'étincelle. Que fais-tu ?", "*J'arrête et je l'éloigne", "Je lui prête la torche", "Je soude plus vite"),
            Of("atelier", "La journée du patron",
                "atelier_facture|Regarde les commandes du jour.", "atelier_etabli|Répare le ventilateur de la voisine.", "atelier_accueil|Rends-le, elle est ravie.", "atelier_facture|Compte la recette.",
                "Un client ne vient pas payer depuis un mois. Que fais-tu ?", "Je vends sa télé", "Je répare gratuitement", "*Je l'appelle et on fixe une date"),

            // ---------------------------------------------------------------- Salon
            Of("coiffure", "Tresses pour un mariage",
                "salon_accueil|Accueille la demoiselle d'honneur.", "salon_lavage|Lave ses cheveux au bac.", "salon_tresses|Commence les tresses au fauteuil.", "salon_caisse|Montre-lui le résultat et encaisse.",
                "Elle a mal : les tresses tirent. Que fais-tu ?", "Je lui dis que c'est la mode", "*Je desserre et je reprends plus doucement", "Je monte la musique"),
            Of("coiffure", "Juste les pointes",
                "salon_accueil|Écoute bien ce que veut le client.", "salon_coupe|Coupe un centimètre, pas dix.", "salon_lavage|Rince et sèche.", "salon_coupe|Dernier coup de peigne au miroir.",
                "Tu as coupé un peu trop à droite. Que fais-tu ?", "Je lui vends un chapeau", "Je tourne son fauteuil", "*Je le lui dis et j'égalise"),
            Of("couturier", "Une robe en pagne",
                "couture_mesures|Prends les mesures de la cliente.", "couture_coupe|Coupe le pagne sur la table.", "couture_piquer|Couds à la machine.", "couture_repassage|Repasse, et c'est prêt.",
                "Le motif tombe de travers sur l'épaule. Que fais-tu ?", "*Je défais et je recouds droit", "Je dis que c'est la mode", "J'ajoute une fleur énorme"),
            Of("couturier", "Trois costumes pour samedi",
                "couture_coupe|Coupe les trois vestes.", "couture_piquer|Assemble-les à la machine.", "couture_mesures|Fais l'essayage sur le mannequin.", "salon_caisse|Prends l'acompte à la caisse.",
                "Un client a grossi depuis les mesures. Que fais-tu ?", "Je lui conseille de ne pas respirer", "*J'élargis avec le tissu gardé", "Je couds sur lui"),
            Of("cireur", "Les chaussures du ministre",
                "cirage_brosse|Brosse la poussière.", "cirage_creme|Passe la crème en petits ronds.", "cirage_brillance|Fais briller au chiffon.", "salon_caisse|Rends-les et encaisse.",
                "Tu n'as plus de crème de sa couleur. Que fais-tu ?", "J'essaie le ketchup", "Je les peins en bleu", "*Je le lui dis avant de commencer"),
            Of("cireur", "La file du matin",
                "salon_accueil|Fais asseoir le premier client.", "cirage_brosse|Brosse vite et bien.", "cirage_brillance|Fais briller la pointe.", "cirage_creme|Protège le cuir avec la crème.",
                "Il pleut dans une heure. Que proposes-tu ?", "*Une crème qui protège de l'eau", "De rentrer pieds nus", "De prier"),

            // ---------------------------------------------------------------- Supermarché
            Of("caisse", "Samedi, tout le monde est là",
                "super_scan|Va à ta caisse et scanne les articles.", "super_prix|Un prix manque : va le lire au rayon.", "super_scan|Reviens finir la cliente.", "super_fond|Compte ta caisse.",
                "Tu as rendu 1 000 F de trop à une cliente. Que fais-tu ?", "Je cours après elle en criant", "*Je le signale tout de suite au chef", "Je prends 1 000 F au suivant"),
            Of("caisse", "Avant l'ouverture",
                "super_rayon|Remplis le rayon épicerie.", "super_frais|Vérifie les dates au frais.", "super_chariots|Range les chariots à l'entrée.", "super_scan|Ouvre ta caisse.",
                "Un yaourt périme aujourd'hui. Que fais-tu ?", "Je le mets tout devant sans rien dire", "Je le mange", "*Je le sors du rayon et je préviens"),

            // ---------------------------------------------------------------- Marché
            Of("vendeur_marche,mareyeur", "Le marché s'éveille",
                "marche_livraison|Décharge les sacs du matin.", "marche_etal|Installe ton étal, les plus beaux devant.", "marche_negocier|Une cliente négocie : va lui parler.", "marche_monnaie|Encaisse et rends la monnaie.",
                "Elle propose la moitié du prix. Que fais-tu ?", "Je double le prix", "*On se rencontre au milieu, avec le sourire", "Je ferme l'étal"),
            Of("mareyeur", "Le thon de l'aube",
                "marche_glace|Mets la pêche sur la glace.", "marche_peser|Pèse les caisses.", "marche_negocier|Vends-les aux restaurants.", "marche_glace|Remets de la glace avant midi.",
                "La balance affiche 200 g de trop. Que fais-tu ?", "Je garde le secret", "J'appuie dessus", "*Je la règle avant de vendre"),
            Of("vendeur_marche", "Tomates et gombos",
                "marche_etal|Trie les tomates abîmées.", "marche_peser|Pèse un kilo pour la maman.", "marche_monnaie|Rends-lui la monnaie.", "marche_livraison|Va chercher un autre sac.",
                "Des tomates sont trop mûres. Que fais-tu ?", "*Je les vends moins cher, pour la sauce", "Je les cache au fond du sac", "Je les lance"),

            // ---------------------------------------------------------------- Chantier
            Of("chantier", "La dalle du premier",
                "chantier_casque|Distribue les casques à l'équipe.", "chantier_plan|Relis le plan au bureau de chantier.", "chantier_beton|Surveille le coulage.", "chantier_mur|Vérifie que le mur est droit.",
                "Le mur penche de trois centimètres. Que fais-tu ?", "Je penche la tête", "*On le refait avant de continuer", "On construit l'autre pareil"),
            Of("chantier", "La grue arrive",
                "chantier_plan|Montre au grutier où poser.", "chantier_grue|Guide la grue, bras levés.", "chantier_casque|Vérifie que chacun a son casque.", "chantier_mur|Contrôle la pose.",
                "Un ouvrier passe sous la charge. Que fais-tu ?", "*J'arrête tout et je le fais sortir", "Je lui dis bonjour", "Je compte jusqu'à dix"),
            Of("electricien", "La lumière chez Maman Adjoua",
                "chantier_casque|Prends ton casque et tes gants.", "chantier_fils|Tire les fils dans le mur.", "chantier_tableau|Branche le tableau.", "chantier_essai|Remets le courant et essaie.",
                "Avant de toucher un fil, que fais-tu ?", "Je croise les doigts", "Je me mouille les mains", "*Je coupe le courant au tableau"),
            Of("plombier", "L'eau coule au mur",
                "chantier_fuite|Cherche d'où vient la fuite.", "chantier_casque|Va prendre tes outils au casier.", "chantier_tuyau|Change le tuyau percé.", "chantier_essai|Rouvre l'eau et regarde.",
                "Il reste une goutte toutes les minutes. Que fais-tu ?", "Je laisse un seau", "*Je resserre et je vérifie encore", "Je pars avant la suivante"),
            Of("electricien,plombier", "La visite avant les clés",
                "chantier_plan|Prends le plan de la maison.", "chantier_tableau|Contrôle le tableau électrique.", "chantier_tuyau|Contrôle les tuyaux de la salle d'eau.", "chantier_essai|Essaie tout, pièce par pièce.",
                "Une prise est trop près de la douche. Que fais-tu ?", "*Je la fais déplacer", "Je mets un rideau", "Je conseille de se laver vite"),

            // ---------------------------------------------------------------- Port
            Of("docker,cariste", "Le cargo de riz",
                "quai_compter|Prends la liste du cargo.", "quai_decharger|Décharge les sacs au pied du bateau.", "quai_palette|Empile-les sur la palette.", "quai_chariot|Range la palette à l'entrepôt.",
                "Un sac est percé et le riz coule. Que fais-tu ?", "Je le mets tout en bas", "J'ouvre un restaurant", "*Je le mets à part et je le signale"),
            Of("docker,cariste", "Il pleut sur le quai",
                "quai_palette|Couvre les palettes.", "quai_chariot|Rentre les plus fragiles à l'entrepôt.", "quai_compter|Recompte ce qui est à l'abri.", "quai_decharger|La pluie s'arrête : reprends le déchargement.",
                "La charge te cache la route. Que fais-tu ?", "Je klaxonne et je fonce", "*Je recule, avec quelqu'un pour me guider", "Je ferme un œil"),
            Of("transitaire", "Un conteneur en attente",
                "quai_compter|Compare la liste et le conteneur.", "quai_douane|Présente le dossier à la douane.", "quai_tampon|Fais tamponner les papiers.", "quai_chariot|Donne le feu vert à l'entrepôt.",
                "Le client te demande d'écrire moins que la réalité. Que fais-tu ?", "J'écris « cadeau »", "Je partage avec lui", "*Je refuse : la déclaration doit être juste"),
            Of("transitaire", "Les mangues n'attendent pas",
                "quai_douane|Va expliquer l'urgence à la douane.", "quai_palette|Vérifie les caisses sur la palette.", "quai_tampon|Récupère le tampon sanitaire.", "quai_decharger|Lance le chargement du bateau.",
                "Il manque un certificat, le bateau part dans une heure. Que fais-tu ?", "*J'appelle le service qui le délivre", "J'en dessine un", "Je mange les mangues"),
            Of("pecheur", "Sortie avant le jour",
                "quai_filet|Vérifie les mailles du filet.", "quai_pirogue|Prépare la pirogue.", "quai_peche|Lance le filet au bout du ponton.", "quai_vente|Vends ta pêche sur le quai.",
                "Tu as pris de tout petits poissons. Que fais-tu ?", "Je les vends comme des grands", "*Je les remets à l'eau", "Je leur donne un nom"),
            Of("pecheur", "Le filet déchiré",
                "quai_peche|Remonte le filet : il est déchiré.", "quai_filet|Répare les mailles à terre.", "quai_pirogue|Recharge la pirogue.", "quai_vente|Propose ce que tu as pris ce matin.",
                "Le ciel noircit au large. Que fais-tu ?", "Je pars plus loin", "Je chante pour le calmer", "*Je reste à quai"),

            // ---------------------------------------------------------------- Studio
            Of("radio,dj", "Le réveil d'Abidjan",
                "studio_disques|Choisis le premier morceau.", "studio_son|Règle le son à la console.", "studio_micro|Dis bonjour à la ville au micro.", "studio_danse|Lance le morceau et fais danser.",
                "Un auditeur dit un gros mot en direct. Que fais-tu ?", "*Je coupe poliment et je passe un morceau", "Je répète plus fort", "Je lui offre l'antenne"),
            Of("radio", "L'invitée du jour",
                "studio_verifier|Prépare tes questions au bureau.", "studio_interview|Accueille la chanteuse sur le canapé.", "studio_micro|Passe à l'antenne avec elle.", "studio_disques|Joue sa nouvelle chanson.",
                "Elle ne veut pas parler de sa famille. Que fais-tu ?", "J'insiste trois fois", "*Je passe à une autre question", "J'appelle sa mère"),
            Of("dj", "La soirée de ce soir",
                "studio_son|Branche et règle les enceintes.", "studio_disques|Prépare la liste de la soirée.", "studio_danse|Chauffe la piste.", "studio_son|Baisse un peu, les voisins dorment.",
                "La piste se vide sur ton morceau préféré. Que fais-tu ?", "Je le remets", "J'éteins tout", "*J'enchaîne avec un son que tout le monde connaît"),
            Of("journaliste", "Rumeur au marché",
                "studio_verifier|Cherche qui a vu quoi.", "studio_interview|Interroge un témoin.", "studio_article|Écris l'article.", "studio_tirage|Imprime et relis.",
                "Une seule personne confirme l'histoire. Que fais-tu ?", "J'écris que tout le monde le dit", "*Je cherche une deuxième source", "Je signe d'un autre nom"),
            Of("journaliste", "Le journal de dix-huit heures",
                "studio_article|Écris les titres.", "studio_verifier|Vérifie les chiffres.", "studio_lumiere|Installe-toi sous la lumière.", "studio_micro|Lis le journal au micro.",
                "Tu viens de dire un mauvais chiffre à l'antenne. Que fais-tu ?", "Rien, personne n'écoute", "Je tousse", "*Je corrige tout de suite"),
            Of("photographe", "Photo de famille",
                "studio_lumiere|Règle les lampes.", "studio_photo|Place tout le monde et déclenche.", "studio_tirage|Imprime les portraits.", "studio_interview|Montre-les à la famille sur le canapé.",
                "Le petit dernier ne veut pas sourire. Que fais-tu ?", "*Je le fais rire avec une grimace", "Je dessine un sourire dessus", "Je le cache derrière son père"),
            Of("photographe", "L'album du mariage",
                "studio_photo|Photographie les alliances.", "studio_lumiere|Adoucis la lumière pour la mariée.", "studio_photo|Reprends la photo.", "studio_tirage|Imprime l'album.",
                "Ta carte mémoire est presque pleine. Que fais-tu ?", "J'efface la mariée", "*J'en mets une autre avant la cérémonie", "Je photographie plus vite"),

            // ---------------------------------------------------------------- Caserne
            Of("pompier", "Prêts en une minute",
                "caserne_casier|Mets ta tenue au casier.", "caserne_vehicule|Vérifie le véhicule.", "caserne_radio|Écoute l'appel à la radio.", "caserne_rapport|De retour : écris ton rapport.",
                "On t'appelle pour un feu d'huile. Que prends-tu ?", "Un seau d'eau", "Un éventail", "*Une couverture pour l'étouffer"),
            Of("pompier", "La visite de l'école",
                "caserne_visite|Accueille la classe devant le camion.", "caserne_materiel|Montre les tuyaux et les masques.", "caserne_sport|Fais ton entraînement devant eux.", "caserne_casier|Laisse-les essayer un casque.",
                "Un enfant demande quoi faire si ça brûle chez lui.", "*Sortir vite et appeler les pompiers", "Se cacher sous le lit", "Aller chercher ses jouets"),

            // ---------------------------------------------------------------- Gare et dépôt
            Of("apprenti", "Adjamé, Adjamé, Adjamé !",
                "gare_appel|Appelle les passagers.", "gare_bagages|Charge les sacs sur le toit.", "gare_encaisser|Encaisse le transport.", "gare_depart|Tape sur la carrosserie : on y va !",
                "Une mamie monte avec trois gros sacs. Que fais-tu ?", "Je la laisse choisir un sac", "*Je l'aide à monter et je charge ses sacs", "Je compte quatre places"),
            Of("apprenti,chef_gare", "La file déborde",
                "gare_file|Mets de l'ordre dans la file.", "gare_tableau|Écris l'heure des prochains départs.", "gare_appel|Annonce le prochain gbaka.", "gare_depart|Donne le signal du départ.",
                "Deux personnes disent avoir la dernière place. Que fais-tu ?", "*La première arrivée monte, l'autre a le prochain", "Elles s'assoient l'une sur l'autre", "Je prends la place"),
            Of("chef_gare", "Un gbaka en retard",
                "gare_tableau|Regarde qui manque au tableau.", "gare_file|Explique le retard aux passagers.", "gare_bagages|Fais passer leurs sacs dans un autre gbaka.", "gare_encaisser|Vérifie les tickets.",
                "Le chauffeur est trop fatigué pour repartir. Que fais-tu ?", "Je lui donne six cafés", "Je conduis les yeux fermés", "*Un autre prend le volant"),
            Of("livreur", "Le repas de midi",
                "livre_colis|Prends le sac au guichet.", "livre_adresse|Lis l'adresse sur le plan.", "livre_moto|Casque, freins, lumières : vérifie la moto.", "livre_client|Remets le sac au client.",
                "L'adresse dit « à côté du grand arbre ». Que fais-tu ?", "J'essaie tous les arbres", "*J'appelle le client", "Je mange le repas"),
            Of("livreur", "Un colis fragile",
                "livre_moto|Prépare la moto.", "livre_colis|Cale bien le colis.", "livre_adresse|Choisis la route sans nids-de-poule.", "livre_client|Fais signer le client.",
                "Le colis a fait un drôle de bruit en chemin. Que fais-tu ?", "Je le secoue pour vérifier", "Je dis que c'est de la musique", "*Je le dis au client et on ouvre ensemble"),
            Of("moniteur", "Première leçon",
                "ecole_code|Explique les panneaux au tableau.", "ecole_voiture|Installe l'élève : siège, miroir, ceinture.", "ecole_creneau|Fais-lui essayer un créneau.", "ecole_code|Note ses progrès.",
                "L'élève tremble au volant. Que fais-tu ?", "*On respire et on recommence doucement", "Je saute de la voiture", "Je mets la radio à fond"),
            Of("moniteur", "La veille de l'examen",
                "ecole_voiture|Fais le tour de la voiture avec l'élève.", "ecole_code|Pose-lui dix questions.", "ecole_creneau|Un dernier créneau.", "livre_adresse|Montre-lui le trajet sur le plan.",
                "Au feu orange, que doit faire ton élève ?", "Accélérer", "*S'arrêter s'il le peut sans danger", "Klaxonner"),
            Of("eboueur", "La tournée de cinq heures",
                "dechets_bacs|Vide les bacs de la rue.", "dechets_tri|Sépare le plastique.", "dechets_balai|Balaie ce qui est tombé.", "dechets_camion|Ferme la benne et donne le départ.",
                "Tu trouves un téléphone dans un bac. Que fais-tu ?", "Je le garde", "*Je le remets au chef pour le rendre", "Je joue dessus"),
            Of("eboueur", "Après le marché",
                "dechets_balai|Commence par les feuilles et les cartons.", "dechets_bacs|Remplis les bacs.", "dechets_camion|Charge-les dans le camion.", "dechets_tri|Trie ce qui peut resservir.",
                "Il y a du verre cassé par terre. Que fais-tu ?", "Je le pousse du pied", "Je le couvre de feuilles", "*Mes gants, la pelle, et un bac à part"),

            // ---------------------------------------------------------------- Pépinière
            Of("jardinier,maraicher", "Réveil des plantes",
                "jardin_outils|Prends l'arrosoir au cabanon.", "jardin_arroser|Arrose les jeunes plants.", "jardin_compost|Ajoute un peu de compost.", "jardin_planter|Plante une nouvelle rangée.",
                "À quel moment arroser ?", "À midi, en plein soleil", "*Tôt le matin ou le soir", "Quand il pleut"),
            Of("maraicher", "La récolte du jour",
                "jardin_recolter|Cueille les tomates mûres.", "jardin_arroser|Arrose celles qui restent.", "jardin_recolter|Remplis les caisses de gombo.", "jardin_vendre|Vends tes légumes à l'entrée.",
                "Des feuilles sont mangées par des chenilles. Que fais-tu ?", "*Je les enlève à la main et je surveille", "Je leur mets une assiette", "J'arrache tout"),
            Of("jardinier", "La haie de la villa",
                "jardin_outils|Prends le sécateur.", "jardin_tailler|Taille la haie bien droite.", "jardin_compost|Porte les branches au compost.", "jardin_planter|Ajoute des fleurs devant.",
                "Il y a un nid d'oiseau dans la haie. Que fais-tu ?", "Je le déplace sur ma tête", "Je taille quand même", "*Je laisse ce coin pour plus tard"),
        };
    }
}
