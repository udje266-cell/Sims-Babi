using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Les missions que l'on ne reçoit qu'en montant (voir Promotion) : 2, on se débrouille seul avec les cas difficiles ; 3, on forme un nouveau ;
    /// 4, on organise l'équipe ; 5, on dirige et l'on décide. Une par échelon et par famille de métiers, avec les mêmes règles que les autres.
    /// </summary>
    public sealed partial class WorkMission
    {
        static IEnumerable<WorkMission> Promoted()
        {
            // ---------------------------------------------------------------- Hôpital
            yield return Up(2, "medecin,urgentiste,chirurgien", "Un diagnostic difficile",
                "consultation|Seul au bureau, écoute madame Kouadio : elle a mal partout.", "labo|Demande une analyse de plus.", "radio|Compare ses deux radios.", "consultation|Explique-lui ce que tu as trouvé.",
                "Les analyses ne disent rien de clair. Que fais-tu ?", "Je choisis une maladie au hasard", "*Je le lui dis, et je demande l'avis d'un confrère", "Je lui prescris des vacances");
            yield return Up(3, "medecin,urgentiste,chirurgien", "Ton premier interne",
                "transmission|Présente ton interne, Moussa, à l'équipe.", "tension|Laisse-le prendre une tension devant toi.", "radio|Fais-lui lire une radio avant toi.", "perfusion|Vérifie la perfusion qu'il a réglée.",
                "Moussa s'est trompé sur la radio. Que lui dis-tu ?", "*Ce qu'il a raté, et où regarder la prochaine fois", "Qu'il devrait vendre des lunettes", "Rien, il verra bien");
            yield return Up(4, "medecin,urgentiste,chirurgien", "Chef de service",
                "transmission|Ouvre la réunion du matin avec l'équipe.", "reserve|Vérifie qu'il reste assez de médicaments pour la semaine.", "installer|Trouve un lit pour un malade de plus.", "consultation|Fais le planning des gardes.",
                "Deux médecins veulent le même week-end de repos. Que fais-tu ?", "Je prends le week-end pour moi", "Ils jouent à pile ou face au bloc", "*Je regarde qui a fait les dernières gardes");
            yield return Up(5, "medecin,urgentiste,chirurgien", "La direction médicale",
                "accueil_malade|Compte combien de temps on attend à l'accueil.", "labo|Écoute ce qui manque au laboratoire.", "transmission|Annonce ta décision à toutes les équipes.", "consultation|Signe l'achat d'une machine à ton bureau.",
                "Le budget paie une machine ou deux infirmiers. Comment choisis-tu ?", "*Je regarde ce qui soignera le plus de malades", "La machine, elle clignote", "Un nouveau canapé pour mon bureau");

            yield return Up(2, "infirmier,soignant,sage_femme", "Seul pour six lits",
                "transmission|Lis les consignes : ce matin, le couloir est à toi.", "perfusion|Commence par la perfusion la plus urgente.", "pansement|Refais le pansement qui saigne.", "tension|Finis par les tensions.",
                "Trois sonnettes en même temps. Laquelle d'abord ?", "La plus proche du café", "*Celle du malade le plus fragile", "Celle qui sonne le plus joliment");
            yield return Up(3, "infirmier,soignant,sage_femme", "La nouvelle s'appelle Mariam",
                "reserve|Montre à Mariam où tout se range.", "tension|Fais-lui prendre une tension.", "pansement|Montre-lui le geste, puis laisse-la faire.", "transmission|Apprends-lui à écrire les consignes.",
                "Ses mains tremblent devant le malade. Que fais-tu ?", "Je tremble avec elle", "Je prends sa place sans un mot", "*Je reste à côté et je la rassure tout bas");
            yield return Up(4, "infirmier,soignant,sage_femme", "Responsable d'équipe",
                "transmission|Répartis les malades entre les collègues.", "reserve|Commande ce qui va manquer.", "accueil_malade|Calme une famille inquiète à l'accueil.", "installer|Aide l'équipe à libérer un lit.",
                "Une collègue est épuisée. Que fais-tu ?", "*Je change le planning et je lui laisse une pause", "Je lui offre un deuxième service", "Je note qu'elle bâille");
            yield return Up(5, "infirmier,soignant,sage_femme", "Cadre de santé",
                "accueil_malade|Écoute les remarques des familles.", "labo|Mets-toi d'accord avec le laboratoire sur les horaires.", "materiel|Choisis le nouveau matériel.", "transmission|Présente les nouvelles règles d'hygiène.",
                "Une infirmière avoue une erreur de dose, sans gravité. Que fais-tu ?", "Je cache la fiche", "*Je préviens le médecin, et on cherche comment l'éviter", "Je la gronde devant les malades");

            yield return Up(2, "ambulancier", "Un accident au grand carrefour",
                "transmission|Prends les détails de l'appel.", "materiel|Prépare les attelles et l'oxygène.", "installer|Installe le blessé sans bouger son cou.", "tension|Surveille sa tension jusqu'au médecin.",
                "Le blessé veut se lever tout de suite. Que lui dis-tu ?", "*De rester allongé, et je lui explique pourquoi", "De faire quelques pas de danse", "De rentrer à pied");
            yield return Up(3, "ambulancier", "Un équipier à former",
                "materiel|Fais réciter la liste du matériel à Yacouba.", "reserve|Montre-lui comment remplir la trousse.", "installer|Entraînez-vous à porter un malade.", "transmission|Laisse-le faire les transmissions.",
                "Yacouba a oublié les ciseaux. Que fais-tu ?", "Je coupe avec les dents", "Je l'oublie à la réserve", "*On refait la liste ensemble avant de partir");
            yield return Up(4, "ambulancier", "Chef de bord",
                "transmission|Partage les appels entre les deux ambulances.", "materiel|Contrôle les deux véhicules.", "accueil_malade|Préviens l'accueil de ce qui arrive.", "installer|Organise l'arrivée de trois blessés.",
                "Deux appels, une seule ambulance libre. Que fais-tu ?", "Je tire au sort", "*J'envoie au plus grave et j'appelle du renfort", "Je coupe l'ambulance en deux");
            yield return Up(5, "ambulancier", "Responsable des secours",
                "accueil_malade|Regarde les temps d'arrivée du mois.", "reserve|Décide du stock de chaque ambulance.", "materiel|Choisis le nouveau brancard.", "transmission|Présente le nouveau plan aux équipes.",
                "Les embouteillages rallongent les trajets. Que proposes-tu ?", "*Poster une ambulance de l'autre côté du pont", "Des sirènes plus fortes", "Demander aux gens de tomber malades plus près");

            yield return Up(2, "pharmacien", "Deux médicaments fâchés",
                "ordonnance|Lis une ordonnance de sept lignes.", "labo|Vérifie si deux produits se contredisent.", "ordonnance|Prépare seulement ce qui est sûr.", "accueil_malade|Explique au malade pourquoi tu attends.",
                "Deux médicaments ne vont pas ensemble. Que fais-tu ?", "Je donne les deux, un dans chaque main", "*J'appelle le médecin avant de donner quoi que ce soit", "Je garde le plus cher");
            yield return Up(3, "pharmacien", "Le stage de Grâce",
                "reserve|Apprends à Grâce l'ordre de l'armoire.", "ordonnance|Laisse-la lire une ordonnance.", "labo|Prépare un sirop avec elle.", "ordonnance|Vérifie tout avant qu'elle le donne.",
                "Grâce a pris la boîte d'à côté. Que fais-tu ?", "Rien, elles se ressemblent", "Je change l'étiquette", "*Je l'arrête et on relit le nom ensemble");
            yield return Up(4, "pharmacien", "Responsable du comptoir",
                "accueil_malade|Organise deux files à l'accueil.", "reserve|Négocie la livraison du mois.", "ordonnance|Contrôle dix ordonnances au hasard.", "transmission|Préviens l'équipe des ruptures.",
                "Un médicament manque dans toute la ville. Que fais-tu ?", "*Je cherche avec les médecins ce qui peut le remplacer", "J'écris « bientôt » sur une boîte vide", "Je ferme à midi");
            yield return Up(5, "pharmacien", "La pharmacie de garde",
                "labo|Vérifie le registre des produits dangereux.", "reserve|Décide du stock de secours pour la nuit.", "transmission|Fais le planning des gardes.", "accueil_malade|Ouvre un coin conseils pour les familles.",
                "Un grossiste propose des boîtes sans étiquette, à moitié prix. Que réponds-tu ?", "J'en prends mille", "*Non : je n'achète que ce que je peux vérifier", "J'écris les étiquettes moi-même");

            // ---------------------------------------------------------------- Commissariat
            yield return Up(2, "police", "L'enquête du scooter",
                "plainte|Écoute la victime, et pose tes propres questions.", "main_courante|Cherche un vol pareil dans la main courante.", "cellules|Interroge celui qu'on a retrouvé dessus.", "rapport|Rédige l'enquête, seul cette fois.",
                "Il dit avoir acheté le scooter hier. Que lui demandes-tu ?", "S'il roule bien", "*À qui, où, et avec quel papier", "De me le prêter");
            yield return Up(3, "police", "Une recrue à tes côtés",
                "main_courante|Montre à la recrue comment écrire la main courante.", "plainte|Laisse-la recevoir une plainte devant toi.", "cellules|Fais la ronde avec elle.", "rapport|Relis son premier rapport.",
                "La recrue a coupé la parole à la plaignante. Que lui dis-tu ?", "De parler plus fort", "De sortir les menottes", "*D'écouter jusqu'au bout, puis de demander");
            yield return Up(4, "police", "Chef de patrouille",
                "rapport|Lis les rapports de la nuit.", "main_courante|Repère les rues où il se passe le plus de choses.", "plainte|Reçois les commerçants du quartier.", "cellules|Vérifie que les droits de chacun sont respectés.",
                "Trois patrouilles pour cinq quartiers. Comment choisis-tu ?", "*D'après les plaintes de la semaine", "D'après les meilleurs maquis", "Par ordre alphabétique");
            yield return Up(5, "police", "Le bureau du commissaire",
                "plainte|Reçois le chef du quartier.", "main_courante|Étudie les chiffres du mois.", "cellules|Décide qui peut rentrer chez lui.", "rapport|Signe le plan de la semaine.",
                "On accuse un de tes agents d'avoir pris un billet. Que fais-tu ?", "Je demande la moitié", "*J'ouvre une enquête, comme pour n'importe qui", "Je change de bureau");

            // ---------------------------------------------------------------- Mairie
            yield return Up(2, "etat_civil", "Un nom, trois orthographes",
                "guichet|Reçois monsieur N'Guessan, qui a trois papiers différents.", "registre|Cherche l'acte d'origine.", "extrait|Établis le bon extrait.", "signature|Fais-lui signer sa demande de correction.",
                "Quel nom écris-tu ?", "*Celui du registre, et je lance la correction", "Un mélange des trois", "Le plus court");
            yield return Up(3, "etat_civil", "Deux nouveaux au guichet",
                "extrait|Montre à Aminata un extrait sans faute.", "signature|Apprends-lui à comparer deux signatures.", "guichet|Laisse-la recevoir le public.", "registre|Relis ce qu'elle a écrit.",
                "Elle a inversé le jour et le mois. Que fais-tu ?", "Je change le calendrier", "Je passe au blanc correcteur", "*On corrige selon la règle, et elle voit comment");
            yield return Up(4, "etat_civil", "Chef de service",
                "guichet|Ouvre un guichet de plus, la file sort dans la rue.", "registre|Contrôle les registres de la semaine.", "salle_mariage|Organise quatre mariages le même samedi.", "extrait|Signe les extraits préparés par l'équipe.",
                "Un monsieur pressé te tend un billet pour passer devant. Que fais-tu ?", "Je demande s'il a la monnaie", "*Je refuse : il prend son tour comme les autres", "Je le fais passer deux fois");
            yield return Up(5, "etat_civil", "La mairie de demain",
                "registre|Choisis par où commencer pour tout numériser.", "guichet|Demande aux habitants ce qui les agace.", "salle_mariage|Présente ton projet dans la grande salle.", "signature|Signe la décision.",
                "Le nouveau système tombe en panne le premier jour. Que fais-tu ?", "*On revient au papier, et on répare sans perdre un acte", "Je supprime les naissances du jour", "Je dis que c'était prévu");

            // ---------------------------------------------------------------- Tribunal
            yield return Up(2, "avocat,juriste", "Un dossier à toi",
                "client|Reçois seul un nouveau client.", "dossier|Trouve la pièce qui manque.", "archives|Cherche une décision qui lui ressemble.", "acte|Dépose la demande au greffe, avant midi.",
                "Le délai finit ce soir et il manque un papier. Que fais-tu ?", "Je change la date", "*Je dépose ce que j'ai et j'annonce la suite", "J'attends demain");
            yield return Up(3, "avocat,juriste", "Ton stagiaire en droit",
                "dossier|Explique à Serge comment lire un dossier.", "archives|Envoie-le chercher, puis vérifie avec lui.", "client|Laisse-le prendre des notes devant le client.", "acte|Relis l'acte qu'il a préparé.",
                "Serge a raconté l'affaire à un ami. Que lui dis-tu ?", "De raconter aussi la fin", "D'inviter l'ami au procès", "*Que le secret du client ne se partage jamais");
            yield return Up(4, "avocat,juriste", "Associé du cabinet",
                "client|Accepte ou refuse trois nouvelles affaires.", "dossier|Partage les dossiers entre les collègues.", "archives|Fais ranger les affaires finies.", "client|Négocie un arrangement entre deux familles.",
                "Un nouveau client attaque ton ancien client. Que fais-tu ?", "*Je refuse : je ne peux pas servir les deux", "Je plaide des deux côtés", "Je double mes honoraires");
            yield return Up(5, "avocat,juriste", "La grande affaire",
                "dossier|Bâtis la stratégie avec ton équipe.", "client|Dis au client la vérité sur ses chances.", "acte|Contrôle chaque pièce avant le dépôt.", "archives|Prépare l'équipe aux questions du juge.",
                "Une pièce te fait gagner, mais tu la crois fausse. Que fais-tu ?", "Je la fais encadrer", "*Je ne l'utilise pas, et j'en parle au client", "Je la glisse au milieu");

            yield return Up(2, "magistrat", "Seul sur le siège",
                "dossier|Lis un dossier de trois cents pages.", "audience|Conduis l'audience, sans collègue à côté.", "archives|Vérifie ce que dit la loi.", "jugement|Explique ta décision en mots simples.",
                "Les deux côtés ont un peu raison. Que fais-tu ?", "Je donne raison au plus grand", "Je partage le tribunal en deux", "*Je dis ce qui revient à chacun, et pourquoi");
            yield return Up(3, "magistrat", "Former une jeune juge",
                "dossier|Étudie une affaire avec Rokia.", "audience|Laisse-la poser les questions.", "jugement|Relis sa première décision.", "archives|Montre-lui comment trouver un cas semblable.",
                "Rokia a déjà son idée avant l'audience. Que lui conseilles-tu ?", "*D'écouter comme si elle ne savait rien", "De rendre la décision plus vite", "De fermer la porte");
            yield return Up(4, "magistrat", "Président de chambre",
                "sieges|Vérifie que les audiences tiennent dans la journée.", "dossier|Partage les affaires entre les juges.", "audience|Préside l'affaire la plus délicate.", "jugement|Relis les décisions de la chambre.",
                "Un juge connaît l'un des plaignants. Que fais-tu ?", "Je le félicite", "*Je donne l'affaire à un autre juge", "Je demande une remise");
            yield return Up(5, "magistrat", "À la tête du tribunal",
                "entree|Regarde combien de temps les gens attendent.", "archives|Décide du grand rangement des archives.", "sieges|Réunis les juges dans la salle.", "jugement|Signe les nouvelles règles du tribunal.",
                "Un homme puissant te demande un service au téléphone. Que fais-tu ?", "Je note le service", "Je demande un café en échange", "*Je refuse, et je le signale");

            yield return Up(2, "clerc,notaire,huissier", "L'héritage des cinq cousins",
                "client|Écoute les cinq cousins, chacun son tour.", "archives|Retrouve le testament.", "dossier|Calcule la part de chacun.", "acte|Prépare l'acte de partage.",
                "Un sixième cousin arrive avec un papier. Que fais-tu ?", "*Je vérifie son papier avant de signer", "Je ferme à clé", "Je lui donne la chaise en héritage");
            yield return Up(3, "clerc,notaire,huissier", "L'apprentie de l'étude",
                "acte|Fais copier un acte à Fanta.", "dossier|Apprends-lui la liste des pièces.", "client|Présente-la aux clients.", "archives|Classez ensemble les actes du mois.",
                "Fanta a oublié une signature page sept. Que fais-tu ?", "Je signe pour aller vite", "*Je rappelle le client, avec elle", "J'enlève la page sept");
            yield return Up(4, "clerc,notaire,huissier", "Responsable de l'étude",
                "dossier|Contrôle les dossiers de chaque collègue.", "client|Reçois le client que personne n'arrive à calmer.", "acte|Vérifie les actes avant signature.", "entree|Organise les rendez-vous à l'entrée.",
                "Un acheteur veut payer la maison en liquide, sans dire d'où vient l'argent.", "Je compte les billets", "Je demande un sac plus grand", "*J'arrête la vente et je demande d'où il vient");
            yield return Up(5, "clerc,notaire,huissier", "Ton étude à toi",
                "archives|Choisis comment protéger dix ans d'actes.", "client|Signe avec ton plus gros client.", "dossier|Fixe des prix clairs pour tous.", "acte|Mets ton nom au bas de l'acte.",
                "Une vieille dame signe sans comprendre. Que fais-tu ?", "*Je m'arrête et je lui explique tout, doucement", "Je lui tiens la main et le stylo", "Je parle plus vite");

            yield return Up(2, "gardien", "Seul à l'entrée principale",
                "entree|Tiens le portique, seul aujourd'hui.", "ronde|Fais une ronde entre deux files.", "sieges|Fouille la salle avant l'audience.", "entree|Gère la sortie de la foule.",
                "Un homme énervé crie devant le portique. Que fais-tu ?", "Je crie aussi", "*Je lui parle calmement et je l'écarte de la file", "Je ferme le tribunal");
            yield return Up(3, "gardien", "Le nouveau collègue",
                "ronde|Montre le bon chemin à Lassina.", "entree|Apprends-lui le portique.", "sieges|Montre-lui où les sacs se cachent.", "ronde|Laisse-le mener la ronde.",
                "Lassina s'est endormi debout. Que fais-tu ?", "Je lui mets un oreiller", "Je le photographie", "*Je le réveille, et on partage les pauses");
            yield return Up(4, "gardien", "Chef d'équipe",
                "entree|Place trois agents pour un grand procès.", "ronde|Contrôle chaque poste.", "sieges|Décide qui s'assoit où.", "archives|Range le rapport du jour.",
                "Deux familles fâchées arrivent en même temps. Que fais-tu ?", "*Je les fais entrer par deux côtés, avec un agent chacune", "Je les mets sur le même banc", "Je vends des places");
            yield return Up(5, "gardien", "Responsable de la sécurité",
                "ronde|Cherche les points faibles du bâtiment.", "entree|Choisis un nouveau portique.", "sieges|Organise un exercice d'évacuation.", "archives|Écris le plan de sécurité.",
                "L'exercice a pris dix minutes, c'est trop. Que fais-tu ?", "Je casse le chronomètre", "*Je dégage les sorties et on recommence", "J'écris deux minutes");

            // ---------------------------------------------------------------- Université
            yield return Up(2, "professeur,chercheur", "Ton propre sujet",
                "bibliotheque|Trouve une question que personne n'a posée.", "programme|Lance un premier calcul.", "copies|Écris deux pages claires.", "tableau|Présente ton idée aux étudiants.",
                "Quelqu'un a déjà publié la même idée. Que fais-tu ?", "Je change la date de mes pages", "Je lis le sien à l'envers", "*Je le cite, et je cherche ce qu'il reste à trouver");
            yield return Up(3, "professeur,chercheur", "Directeur de mémoire",
                "copies|Lis le plan de deux étudiants.", "bibliotheque|Montre-leur les bons livres.", "tableau|Aide-les à faire un schéma.", "programme|Vérifie leurs chiffres.",
                "Un étudiant a recopié une page entière. Que fais-tu ?", "*On en parle, et il la réécrit avec ses mots", "J'encadre la page", "Je la recopie aussi");
            yield return Up(4, "professeur,chercheur", "Responsable du département",
                "tableau|Dessine l'emploi du temps du semestre.", "copies|Partage les copies entre les collègues.", "bibliotheque|Choisis les livres à acheter.", "programme|Obtiens une nouvelle salle d'ordinateurs.",
                "Deux cours tombent à la même heure. Que fais-tu ?", "Les étudiants se coupent en deux", "*J'en déplace un et je préviens tout le monde", "J'éteins l'horloge");
            yield return Up(5, "professeur,chercheur", "À la tête de la recherche",
                "programme|Choisis le projet que l'université va financer.", "copies|Lis les dossiers des candidats.", "bibliotheque|Ouvre la bibliothèque le soir.", "tableau|Annonce le prix du meilleur étudiant.",
                "Une entreprise veut payer pour changer un résultat. Que réponds-tu ?", "Combien ?", "Je change la virgule", "*Non : un résultat ne se vend pas");

            // ---------------------------------------------------------------- École
            yield return Up(2, "instituteur,animateur,enseignant,college", "L'élève qui ne parle pas",
                "classe_appel|Aujourd'hui, Ismaël n'a pas répondu à l'appel.", "classe_exercice|Assieds-toi près de lui pendant l'exercice.", "ecole_recre|Observe-le dans la cour.", "ecole_parents|Parles-en avec sa maman.",
                "Ismaël n'ose pas dire qu'il voit mal le tableau. Que fais-tu ?", "J'écris plus petit", "*Je le mets devant, et je conseille un contrôle des yeux", "Je lui décris le tableau en chantant");
            yield return Up(3, "instituteur,animateur,enseignant,college", "Le stagiaire du fond",
                "classe_tableau|Laisse Paul écrire la leçon.", "classe_exercice|Regarde comment il aide les élèves.", "classe_cahiers|Corrigez trois cahiers ensemble.", "ecole_registre|Montre-lui comment remplir le registre.",
                "La classe de Paul fait trop de bruit. Que lui conseilles-tu ?", "De se boucher les oreilles", "De crier le premier", "*De baisser la voix et d'attendre le calme");
            yield return Up(4, "instituteur,animateur,enseignant,college", "Responsable de niveau",
                "ecole_registre|Compare les notes des trois classes.", "ecole_parents|Mène la réunion des parents.", "ecole_cantine|Règle le problème de la cantine.", "classe_cahiers|Prépare le même contrôle pour tous.",
                "Une classe est très en retard. Que proposes-tu ?", "*Des séances de soutien, partagées entre collègues", "De cacher ses notes", "De raccourcir l'année");
            yield return Up(5, "instituteur,animateur,enseignant,college", "Conseiller pédagogique",
                "classe_appel|Visite une classe et écoute.", "ecole_lecture|Lance une heure de lecture par jour.", "ecole_registre|Mesure les progrès dans le registre.", "ecole_parents|Explique la nouvelle méthode aux parents.",
                "Un collègue refuse la nouvelle méthode. Que fais-tu ?", "Je cache ses craies", "*Je l'écoute, puis je lui propose un essai d'un mois", "Je lui donne la pire classe");

            yield return Up(2, "proviseur", "La rentrée, seul aux commandes",
                "ecole_registre|Inscris les derniers élèves.", "classe_appel|Vérifie que chaque classe a son professeur.", "ecole_parents|Trouve une place pour deux jumeaux.", "ecole_recre|Parle aux élèves dans la cour.",
                "Une classe a soixante élèves. Que fais-tu ?", "*Je cherche une salle et un professeur pour la partager", "J'achète des élèves plus petits", "J'enlève les tables");
            yield return Up(3, "proviseur", "Former ton adjointe",
                "ecole_registre|Montre les dossiers à Madame Sylla.", "ecole_parents|Laisse-la recevoir un parent.", "ecole_cantine|Faites ensemble le tour de la cantine.", "classe_exercice|Visitez une classe toutes les deux.",
                "Elle veut tout régler elle-même. Que lui conseilles-tu ?", "De dormir au lycée", "*De confier une partie aux bonnes personnes", "De tout me donner");
            yield return Up(4, "proviseur", "Un lycée sans absents",
                "classe_appel|Compte les absents du mois.", "ecole_parents|Appelle trois familles.", "ecole_recre|Lance un club pour les élèves.", "ecole_registre|Suis les résultats dans le classeur.",
                "Un élève manque l'école pour travailler. Que fais-tu ?", "Je le renvoie", "Je lui demande un emploi", "*Je cherche une aide avec sa famille");
            yield return Up(5, "proviseur", "Le lycée modèle",
                "ecole_cantine|Décide d'un repas pour tous.", "ecole_dessin|Ouvre un atelier d'art.", "classe_tableau|Présente le projet aux professeurs.", "ecole_registre|Signe le budget de l'année.",
                "L'argent suffit pour des ordinateurs ou pour un toit neuf. Il pleut en classe.", "*Le toit d'abord", "Les ordinateurs, avec des parapluies", "Une statue de moi");

            // ---------------------------------------------------------------- Bureaux
            yield return Up(2, "comptable,controleur,banque,directeur", "Le dossier que personne ne veut",
                "bureau_archives|Sors le vieux dossier du classeur.", "bureau_chiffres|Retrouve, seul, d'où vient l'écart.", "bureau_telephone|Appelle le fournisseur.", "bureau_chiffres|Boucle enfin le compte.",
                "Le fournisseur s'est trompé en ta faveur. Que fais-tu ?", "Je l'invite à déjeuner", "*Je le lui dis et on corrige", "J'efface le téléphone");
            yield return Up(3, "comptable,controleur,banque,directeur", "L'assistante débute",
                "bureau_accueil|Accueille Estelle, ta nouvelle assistante.", "bureau_archives|Explique-lui le classement.", "bureau_chiffres|Fais-lui vérifier une page.", "bureau_tableau|Dessine-lui le trajet d'une facture.",
                "Estelle n'ose pas dire qu'elle n'a pas compris. Que fais-tu ?", "J'explique plus vite", "Je fais semblant aussi", "*Je lui demande de me l'expliquer à son tour");
            yield return Up(4, "comptable,controleur,banque,directeur", "Le budget de l'équipe",
                "bureau_reunion|Demande à chaque service ce qu'il lui faut.", "bureau_chiffres|Fais tenir le tout dans le budget.", "bureau_tableau|Montre les choix au tableau.", "bureau_direction|Défends-les devant la direction.",
                "Tout le monde veut plus, et il n'y a pas plus. Que fais-tu ?", "*Je classe les besoins, et j'explique ce qui attend", "J'imprime des billets", "Je donne tout au premier arrivé");
            yield return Up(5, "comptable,controleur,banque,directeur", "La décision de l'année",
                "bureau_direction|Écoute les trois projets à ton bureau.", "bureau_chiffres|Refais toi-même le calcul le plus risqué.", "bureau_reunion|Réunis les chefs de service.", "bureau_accueil|Annonce ton choix au partenaire.",
                "Le projet le plus rentable met vingt personnes dehors. Que fais-tu ?", "Je signe sans lire", "*Je cherche une version qui garde les postes, et je compare", "Je laisse un mot sur la porte");

            yield return Up(2, "developpeur,ingenieur,mobile,jeux_video,studio,chef_projet", "Ta première fonction, seul",
                "bureau_reunion|Dis ce que tu vas livrer.", "bureau_code|Écris-la de bout en bout.", "bureau_tests|Essaie de la casser.", "bureau_telephone|Demande l'avis d'un utilisateur.",
                "Elle marche, mais elle est lente. Que fais-tu ?", "J'ajoute une image de tortue", "Je change l'horloge", "*Je cherche ce qui prend du temps, puis je le corrige");
            yield return Up(3, "developpeur,ingenieur,mobile,jeux_video,studio,chef_projet", "Relire le code d'Ange",
                "bureau_code|Lis le travail d'Ange, le débutant.", "bureau_tableau|Explique-lui une façon plus simple.", "bureau_tests|Apprends-lui à écrire un test.", "bureau_code|Regarde sa deuxième version.",
                "Le code d'Ange marche, mais personne ne le comprend. Que dis-tu ?", "*On le rend lisible ensemble", "Bravo, c'est un secret", "J'efface tout");
            yield return Up(4, "developpeur,ingenieur,mobile,jeux_video,studio,chef_projet", "Chef d'équipe technique",
                "bureau_reunion|Partage le travail de la semaine.", "bureau_tableau|Choisis comment bâtir le projet.", "bureau_tests|Décide si la version est prête.", "bureau_direction|Explique le retard à la direction.",
                "Le client veut tout pour demain. Que réponds-tu ?", "Oui, et l'équipe dormira en avril", "*Voici ce qui peut sortir demain, et la suite", "Je coupe le téléphone");
            yield return Up(5, "developpeur,ingenieur,mobile,jeux_video,studio,chef_projet", "Le cap des deux prochaines années",
                "bureau_direction|Choisis le produit de demain.", "bureau_accueil|Reçois un candidat pour l'équipe.", "bureau_tableau|Dessine le plan des deux ans.", "bureau_reunion|Donne envie à tout le monde.",
                "Ton idée préférée n'intéresse pas les joueurs ni les clients. Que fais-tu ?", "Je leur explique qu'ils ont tort", "Je la sors deux fois", "*Je l'abandonne et je garde ce qui leur sert");

            yield return Up(2, "webdesign,architecte,agent_immo", "Un client à toi seul",
                "bureau_accueil|Reçois seul un client exigeant.", "bureau_dessin|Propose-lui deux idées.", "bureau_chiffres|Annonce un prix juste.", "bureau_telephone|Rappelle-le le lendemain.",
                "Il veut le travail avant de payer l'avance. Que fais-tu ?", "*Je lui explique que tout commence après l'avance", "Je travaille gratuitement", "Je dessine une facture géante");
            yield return Up(3, "webdesign,architecte,agent_immo", "L'œil du débutant",
                "bureau_dessin|Regarde le dessin de Kevin.", "bureau_tableau|Montre-lui ce qui accroche l'œil.", "bureau_impression|Imprimez les deux versions.", "bureau_reunion|Laisse-le présenter la sienne.",
                "Kevin a copié l'idée d'un concurrent. Que lui dis-tu ?", "De copier aussi le prix", "*De s'en inspirer, puis de faire la sienne", "De changer la couleur");
            yield return Up(4, "webdesign,architecte,agent_immo", "Trois projets, une équipe",
                "bureau_reunion|Partage les trois projets.", "bureau_dessin|Corrige le plan le plus délicat.", "bureau_telephone|Rassure le client qui s'inquiète.", "bureau_archives|Range les contrats signés.",
                "Deux projets finissent le même jour. Que fais-tu ?", "Je les mélange", "Je dis que lundi n'existe pas", "*J'en avance un, et je préviens les deux clients");
            yield return Up(5, "webdesign,architecte,agent_immo", "L'agence porte ton nom",
                "bureau_direction|Choisis les projets que l'agence accepte.", "bureau_accueil|Gagne un grand client.", "bureau_chiffres|Fixe les salaires de l'équipe.", "bureau_tableau|Écris les valeurs de l'agence.",
                "Un grand client demande de cacher un défaut du projet. Que réponds-tu ?", "*Non : on le répare, ou on le dit", "Oui, avec une plante devant", "Seulement le lundi");

            yield return Up(2, "donnees,saisie", "Dix mille lignes",
                "bureau_saisie|Nettoie, seul, un tableau de dix mille lignes.", "bureau_chiffres|Trouve les doublons.", "bureau_telephone|Demande d'où vient une ligne étrange.", "bureau_impression|Livre un tableau propre.",
                "Il manque un prix sur dix. Que fais-tu ?", "J'écris 7 partout", "*Je le signale, et je demande les vrais prix", "J'efface la colonne");
            yield return Up(3, "donnees,saisie", "Transmettre la méthode",
                "bureau_saisie|Montre ton raccourci à Bintou.", "bureau_archives|Explique-lui d'où viennent les fiches.", "bureau_chiffres|Laisse-la vérifier un total.", "bureau_tableau|Écrivez la méthode au tableau.",
                "Bintou va vite, mais avec des fautes. Que lui dis-tu ?", "D'aller encore plus vite", "De cacher les fautes", "*De ralentir et de relire : la vitesse viendra");
            yield return Up(4, "donnees,saisie", "Responsable des chiffres",
                "bureau_reunion|Demande à chacun ce qu'il veut mesurer.", "bureau_saisie|Organise la saisie entre quatre collègues.", "bureau_tableau|Choisis les trois chiffres qui comptent.", "bureau_direction|Présente-les à la direction.",
                "La direction veut un chiffre plus joli. Que réponds-tu ?", "*Le chiffre reste ; je peux expliquer pourquoi il baisse", "Je lui mets un ruban", "J'ajoute un zéro");
            yield return Up(5, "donnees,saisie", "Protéger les données de tous",
                "bureau_serveur|Décide où dorment les données.", "bureau_archives|Détruis les vieilles fiches selon la règle.", "bureau_direction|Fais signer la charte.", "bureau_reunion|Explique-la à toute l'entreprise.",
                "Un vendeur veut acheter les numéros des clients. Que fais-tu ?", "Je fais un prix de gros", "*Je refuse : ils ne sont pas à vendre", "Je donne le mien");

            yield return Up(2, "reseau,systeme,telecom,technicien,cybercafe,cybersecurite,securite_info", "La panne du dimanche",
                "bureau_telephone|Tu es seul de garde : écoute la panne.", "bureau_serveur|Trouve le serveur qui chauffe.", "bureau_cables|Fais un branchement de secours.", "bureau_tests|Vérifie que tout est revenu.",
                "Redémarrer coupe tout le monde cinq minutes. Que fais-tu ?", "Je redémarre en silence", "J'attends mardi", "*Je préviens d'abord, puis je redémarre");
            yield return Up(3, "reseau,systeme,telecom,technicien,cybercafe,cybersecurite,securite_info", "L'apprenti câbleur",
                "bureau_cables|Montre à Issa comment ranger les câbles.", "bureau_serveur|Explique-lui chaque voyant.", "bureau_depannage|Laisse-le réparer un poste.", "bureau_archives|Apprends-lui à noter ce qu'il fait.",
                "Issa a débranché le mauvais câble. Que fais-tu ?", "*On rebranche, et on étiquette les câbles", "Je l'attache avec", "J'accuse l'imprimante");
            yield return Up(4, "reseau,systeme,telecom,technicien,cybercafe,cybersecurite,securite_info", "Responsable technique",
                "bureau_alerte|Classe les alertes de la semaine.", "bureau_reunion|Partage les pannes entre les techniciens.", "bureau_chiffres|Prépare l'achat de trois serveurs.", "bureau_direction|Explique pourquoi il faut les changer.",
                "Le moins cher tombe souvent en panne. Que conseilles-tu ?", "D'en prendre dix", "*De compter aussi le prix des pannes", "De prier le lundi");
            yield return Up(5, "reseau,systeme,telecom,technicien,cybercafe,cybersecurite,securite_info", "Le plan de secours",
                "bureau_serveur|Décide où garder une copie de tout.", "bureau_tableau|Dessine le plan en cas de gros problème.", "bureau_tests|Lance un vrai exercice.", "bureau_direction|Engage-toi devant la direction.",
                "Un pirate demande une rançon pour rendre les fichiers. Que fais-tu ?", "Je paie en pièces de cinq", "Je lui demande son CV", "*Je restaure nos copies, et je préviens la police");

            // ---------------------------------------------------------------- Restaurant
            yield return Up(2, "cuisinier,chef,garba", "Ta recette à la carte",
                "cuisine_decoupe|Prépare les légumes de ton propre plat.", "cuisine_epices|Trouve le bon dosage.", "cuisine_feu|Laisse mijoter sans quitter la marmite.", "cuisine_service|Fais-le goûter à une cliente.",
                "La cliente trouve ta sauce trop pimentée. Que fais-tu ?", "*Je propose le piment à part", "J'en rajoute pour l'habituer", "Je goûte son verre d'eau");
            yield return Up(3, "cuisinier,chef,garba", "Le commis s'appelle Drissa",
                "cuisine_decoupe|Apprends à Drissa à couper sans se couper.", "cuisine_frigo|Montre-lui ce qui se garde, et combien de temps.", "cuisine_braise|Laisse-le surveiller la braise.", "cuisine_dressage|Corrige son assiette.",
                "Drissa a brûlé six poissons. Que fais-tu ?", "Je les vends « bien cuits »", "*On en refait, et je lui montre le bon feu", "Je brûle le septième");
            yield return Up(4, "cuisinier,chef,garba", "Chef de cuisine",
                "cuisine_commandes|Annonce les commandes à toute la cuisine.", "cuisine_frigo|Décide des achats de demain.", "cuisine_dressage|Contrôle chaque assiette au passe.", "cuisine_vaisselle|Organise le grand nettoyage.",
                "Le poisson livré ne sent pas bon. Que fais-tu ?", "J'ajoute du citron", "Je le sers le premier", "*Je le refuse et je change le plat du jour");
            yield return Up(5, "cuisinier,chef,garba", "Le restaurant qui fait parler de lui",
                "cuisine_caisse|Calcule ce que coûte vraiment chaque plat.", "cuisine_commandes|Demande leur avis aux habitués.", "cuisine_feu|Invente le plat de la maison.", "cuisine_service|Reçois une critique culinaire.",
                "Le plat préféré des clients te fait perdre de l'argent. Que fais-tu ?", "*J'ajuste la recette ou le prix, et je le dis", "J'en vends deux fois plus", "Je réduis l'assiette en cachette");

            // ---------------------------------------------------------------- Atelier
            yield return Up(2, "mecanicien,vulcanisateur", "Le bruit que personne n'entend",
                "atelier_accueil|Un client parle d'un bruit « comme un oiseau ».", "atelier_essai|Écoute-le toi-même.", "atelier_capot|Cherche, seul, sous le capot.", "atelier_facture|Explique la réparation sur la facture.",
                "Tu ne trouves toujours pas. Que dis-tu au client ?", "Que c'est bien un oiseau", "*Que je garde la voiture un peu plus, sans compter mes recherches", "De monter la radio");
            yield return Up(3, "mecanicien,vulcanisateur", "Former Junior",
                "atelier_outils|Fais ranger la caisse à outils à Junior.", "atelier_roue|Montre-lui comment serrer en croix.", "atelier_capot|Fais-lui nommer les pièces.", "atelier_essai|Vérifie son travail avant le client.",
                "Junior a oublié un boulon. Que fais-tu ?", "Un boulon, c'est lourd", "Je le garde en souvenir", "*On reprend la roue : la voiture ne part pas ainsi");
            yield return Up(4, "mecanicien,vulcanisateur", "Chef d'atelier",
                "atelier_accueil|Donne une heure juste à cinq clients.", "atelier_etabli|Partage le travail entre les mécaniciens.", "atelier_capot|Contrôle la réparation la plus dure.", "atelier_facture|Vérifie chaque facture.",
                "Un mécano veut changer une pièce encore bonne. Que dis-tu ?", "*Non : on ne change que ce qui est usé", "Change aussi les autres", "Seulement chez les riches");
            yield return Up(5, "mecanicien,vulcanisateur", "Le garage de confiance",
                "atelier_facture|Affiche des prix clairs.", "atelier_outils|Choisis la nouvelle machine.", "atelier_accueil|Signe avec une compagnie de taxis.", "atelier_essai|Crée la garantie de trois mois.",
                "Une voiture réparée hier retombe en panne. Que fais-tu ?", "Je ferme le portail", "*Je la reprends gratuitement et je cherche pourquoi", "Je vends une corde");

            yield return Up(2, "frigoriste,atelier,telephones", "L'appareil condamné",
                "atelier_accueil|On te confie un appareil que tous ont refusé.", "atelier_etabli|Démonte-le pièce par pièce.", "atelier_mesure|Mesure où le courant s'arrête.", "atelier_essai|Rallume-le.",
                "Le réparer coûte plus que d'en acheter un. Que dis-tu ?", "Rien, et je facture", "*Je donne les deux prix au client", "Je garde l'appareil");
            yield return Up(3, "frigoriste,atelier,telephones", "Un apprenti à l'établi",
                "atelier_outils|Confie ton meilleur tournevis à Abou.", "atelier_etabli|Montre-lui un geste, lentement.", "atelier_ecran|Laisse-le changer un écran.", "atelier_essai|Testez ensemble.",
                "Abou a cassé la pièce du client. Que fais-tu ?", "Je souffle dessus", "Je rends la boîte vide", "*Je préviens le client et l'atelier la remplace");
            yield return Up(4, "frigoriste,atelier,telephones", "Responsable des réparations",
                "atelier_accueil|Classe les appareils : urgent, demain, semaine.", "atelier_frigo|Contrôle le frigo de la clinique en premier.", "atelier_facture|Commande les pièces au bon prix.", "atelier_etabli|Aide le collègue qui bloque.",
                "Le frigo de la clinique ou la télé du patron du maquis, avant le match ?", "*Le frigo : il garde les vaccins", "La télé, il y a penalty", "Les deux, à moitié");
            yield return Up(5, "frigoriste,atelier,telephones", "Ton réseau d'ateliers",
                "atelier_facture|Calcule si un deuxième atelier est possible.", "atelier_accueil|Choisis celui qui le dirigera.", "atelier_outils|Équipe-le.", "atelier_essai|Ouvre les portes.",
                "Un fournisseur vend des batteries sans marque, très peu chères. Que fais-tu ?", "J'en remplis l'atelier", "*Je n'en prends pas : une mauvaise batterie peut brûler", "Je les peins");

            yield return Up(2, "menuisier,soudeur", "Une commande signée de ta main",
                "atelier_accueil|Écoute ce que veut la cliente.", "atelier_mesure|Trace ton propre plan.", "atelier_decoupe|Coupe sans gâcher.", "atelier_facture|Annonce un prix qui te paie aussi.",
                "Elle change d'avis après la coupe. Que fais-tu ?", "Je recolle en secret", "Je coupe encore plus court", "*Je lui montre ce qui est faisable, et le prix");
            yield return Up(3, "menuisier,soudeur", "Apprendre le geste",
                "atelier_outils|Équipe l'apprenti : gants et lunettes.", "atelier_mesure|Fais-lui mesurer deux fois.", "atelier_soudure|Montre-lui comment assembler solide.", "atelier_essai|Essayez l'ouvrage ensemble.",
                "Il travaille sans lunettes, « pour mieux voir ». Que fais-tu ?", "*Je l'arrête : pas de lunettes, pas de machine", "J'enlève les miennes", "Je lui prête un parapluie");
            yield return Up(4, "menuisier,soudeur", "Chef d'atelier bois et fer",
                "atelier_mesure|Prépare les plans de trois commandes.", "atelier_decoupe|Partage les coupes dans l'équipe.", "atelier_etabli|Contrôle les finitions.", "atelier_accueil|Livre à l'heure promise.",
                "Il manque une planche pour finir ce soir. Que fais-tu ?", "J'enlève un pied", "*J'en trouve une pareille, ou je préviens le client", "Je prends la porte du bureau");
            yield return Up(5, "menuisier,soudeur", "La grande commande de l'hôtel",
                "atelier_facture|Chiffre cinquante lits.", "atelier_accueil|Négocie l'avance et les délais.", "atelier_outils|Décide d'une nouvelle machine.", "atelier_etabli|Valide le premier modèle.",
                "L'hôtel veut du bois d'un arbre protégé. Que réponds-tu ?", "J'irai la nuit", "Seulement les branches", "*Non, et je propose un bois autorisé");

            // ---------------------------------------------------------------- Salon
            yield return Up(2, "coiffure", "Ta clientèle à toi",
                "salon_accueil|Tes habituées demandent après toi.", "salon_lavage|Soigne des cheveux abîmés.", "salon_tresses|Crée un modèle qui n'existe pas encore.", "salon_caisse|Fixe un prix juste pour deux heures.",
                "Une cliente veut une couleur qui va casser ses cheveux. Que dis-tu ?", "*Je lui explique le risque et je propose autre chose", "Oui, et un bonnet offert", "Je ferme les yeux");
            yield return Up(3, "coiffure", "L'apprentie Mimi",
                "salon_lavage|Apprends à Mimi le bon lavage.", "salon_tresses|Fais-lui faire ses premières tresses.", "salon_coupe|Montre-lui une coupe, mèche par mèche.", "salon_accueil|Laisse-la accueillir.",
                "Mimi serre trop les tresses. Que fais-tu ?", "J'offre un casque", "*Je desserre et je lui montre la bonne tension", "Je dis que la beauté fait mal");
            yield return Up(4, "coiffure", "Responsable du salon",
                "salon_accueil|Organise les rendez-vous du samedi.", "salon_coupe|Aide la collègue débordée.", "salon_caisse|Vérifie la caisse du jour.", "salon_lavage|Commande les produits.",
                "Trois clientes ont le même rendez-vous. Que fais-tu ?", "Une seule tresse pour les trois", "Je me cache au lavage", "*Je m'excuse, je partage avec l'équipe et j'offre un soin");
            yield return Up(5, "coiffure", "La maison de beauté",
                "salon_caisse|Calcule si tu peux ouvrir un deuxième salon.", "salon_tresses|Crée la collection de l'année.", "salon_accueil|Choisis ta responsable.", "salon_coupe|Coiffe un défilé entier.",
                "Une vendeuse propose un produit interdit qui éclaircit la peau. Que réponds-tu ?", "J'en prends deux cartons", "*Non : il abîme la peau, il n'entrera pas ici", "Je change l'étiquette");

            yield return Up(2, "couturier", "Un modèle dessiné par toi",
                "couture_mesures|Prends les mesures d'une cliente difficile.", "couture_coupe|Coupe ton propre patron.", "couture_piquer|Assemble sans modèle.", "couture_repassage|Présente-le sans un faux pli.",
                "Il ne reste plus assez de tissu pour la manche. Que fais-tu ?", "*Je propose un modèle sans manches ou un autre pagne", "Une seule manche, c'est la mode", "Je couds le rideau");
            yield return Up(3, "couturier", "Apprendre à couper droit",
                "couture_mesures|Fais prendre les mesures à Fatim.", "couture_coupe|Trace avec elle avant de couper.", "couture_piquer|Règle la machine pour elle.", "couture_repassage|Montre-lui comment finir un col.",
                "Fatim a coupé la robe trop court. Que fais-tu ?", "Je raccourcis la cliente", "Je l'appelle chemise", "*On ajoute une bande de pagne, et elle retient la marge");
            yield return Up(4, "couturier", "Chef d'atelier couture",
                "couture_coupe|Partage vingt uniformes dans l'équipe.", "couture_piquer|Contrôle les coutures au hasard.", "salon_accueil|Donne une vraie date de livraison.", "salon_caisse|Vérifie les avances.",
                "L'école veut les uniformes deux jours plus tôt. Que fais-tu ?", "Je livre des pagnes", "*Je vois avec l'équipe ce qui est possible, puis je réponds", "Je promets et je disparais");
            yield return Up(5, "couturier", "Ta marque",
                "couture_mesures|Choisis les tailles de ta collection.", "couture_coupe|Décide du tissu de la saison.", "salon_caisse|Fixe les prix.", "salon_accueil|Reçois une boutique qui veut te vendre.",
                "On te propose un faux logo célèbre pour vendre plus cher. Que fais-tu ?", "Je couds deux logos", "*Je refuse : ma marque porte mon nom", "Je le mets à l'intérieur");

            yield return Up(2, "cireur", "Le cuir précieux",
                "salon_accueil|On te confie des chaussures très chères.", "cirage_brosse|Brosse sans rayer.", "cirage_creme|Choisis la bonne crème.", "cirage_brillance|Rends-les comme neuves.",
                "Tu ne connais pas ce cuir. Que fais-tu ?", "Je prends la crème noire", "Je les lave à l'eau chaude", "*J'essaie sur un petit coin caché");
            yield return Up(3, "cireur", "Deux brosses, deux paires de mains",
                "cirage_brosse|Apprends le métier à Petit Ali, ton grand cousin.", "cirage_creme|Montre-lui combien en mettre.", "cirage_brillance|Laisse-le faire briller.", "salon_caisse|Partage la recette.",
                "Il a mis du noir sur du marron. Que fais-tu ?", "*On nettoie, je m'excuse, et le client ne paie pas", "Je fais l'autre pareille", "Je dis que c'est l'ombre");
            yield return Up(4, "cireur", "Le coin des cireurs",
                "salon_accueil|Organise quatre cireurs et une seule file.", "cirage_brosse|Vérifie le matériel.", "cirage_brillance|Contrôle le résultat.", "salon_caisse|Tiens les comptes du groupe.",
                "Deux cireurs se disputent un client. Que fais-tu ?", "Une chaussure chacun", "*Chacun son tour, et on l'écrit", "Je prends le client");
            yield return Up(5, "cireur", "La cordonnerie",
                "salon_caisse|Compte ce qu'il faut pour ouvrir ton atelier.", "cirage_creme|Crée ta propre crème.", "salon_accueil|Signe avec un grand hôtel.", "cirage_brillance|Montre ton savoir-faire.",
                "L'hôtel veut payer dans six mois. Que réponds-tu ?", "D'accord, je mangerai en juillet", "Je garde les chaussures gauches", "*Une avance maintenant, le reste à la fin du mois");

            // ---------------------------------------------------------------- Supermarché
            yield return Up(2, "caisse", "La caisse difficile",
                "super_scan|Prends la caisse la plus longue, seul.", "super_prix|Règle un désaccord sur un prix.", "super_scan|Rattrape la file.", "super_fond|Compte sans erreur.",
                "Un client dit que tu as mal rendu la monnaie. Que fais-tu ?", "*Je recompte avec lui, calmement", "Je lui rends ses courses", "Je ferme la caisse");
            yield return Up(3, "caisse", "Première caisse de Rachelle",
                "super_scan|Montre la caisse à Rachelle.", "super_prix|Apprends-lui à chercher un prix.", "super_rayon|Fais-lui connaître les rayons.", "super_fond|Comptez ensemble.",
                "Il manque 500 F dans la caisse de Rachelle. Que fais-tu ?", "J'accuse le client suivant", "*On recompte ensemble avant de conclure", "Je ne dis rien à personne");
            yield return Up(4, "caisse", "Chef de caisse",
                "super_chariots|Ouvre le magasin.", "super_scan|Ouvre une caisse de plus au bon moment.", "super_frais|Fais retirer ce qui périme.", "super_fond|Vérifie toutes les caisses.",
                "Deux caissières sont absentes un samedi. Que fais-tu ?", "J'enlève les clients", "Je scanne des deux mains", "*J'appelle du renfort et je prends une caisse");
            yield return Up(5, "caisse", "À la tête du magasin",
                "super_rayon|Décide de la place de chaque rayon.", "super_prix|Choisis la promotion de la semaine.", "super_frais|Négocie avec les producteurs d'ici.", "super_fond|Analyse les ventes du mois.",
                "Il reste des yaourts qui périment demain. Que fais-tu ?", "*Je baisse le prix et je le dis clairement", "Je change la date", "Je les mets tout en bas");

            // ---------------------------------------------------------------- Marché
            yield return Up(2, "vendeur_marche,mareyeur", "Tes propres clientes",
                "marche_etal|Arrange l'étal à ta façon.", "marche_negocier|Négocie avec une restauratrice.", "marche_peser|Pèse vingt kilos sans te tromper.", "marche_monnaie|Note ce qu'elle paiera demain.",
                "Elle demande un crédit d'une semaine. Que fais-tu ?", "Je lui donne aussi la table", "*J'accepte une petite somme, écrite dans le cahier", "Je ris très fort");
            yield return Up(3, "vendeur_marche,mareyeur", "Une aide à l'étal",
                "marche_livraison|Montre à Adjoua comment choisir.", "marche_glace|Explique-lui ce qui craint la chaleur.", "marche_peser|Laisse-la peser.", "marche_negocier|Écoute-la négocier.",
                "Adjoua baisse le prix dès la première grimace. Que lui dis-tu ?", "De grimacer aussi", "De donner gratuitement", "*Le prix le plus bas qu'elle peut accepter");
            yield return Up(4, "vendeur_marche,mareyeur", "Trois étals à faire tourner",
                "marche_livraison|Partage la livraison entre les étals.", "marche_etal|Passe voir chaque vendeuse.", "marche_glace|Sauve ce qui chauffe.", "marche_monnaie|Ramasse et compte les recettes.",
                "Un étal vend deux fois moins que les autres. Que fais-tu ?", "*Je regarde pourquoi : la place, le produit, l'heure", "Je cache l'étal", "Je crie pour deux");
            yield return Up(5, "vendeur_marche,mareyeur", "Grossiste du marché",
                "marche_negocier|Signe directement avec les producteurs.", "marche_livraison|Organise trois camions.", "marche_peser|Impose une balance juste pour tous.", "marche_monnaie|Paie tout le monde à l'heure.",
                "Il y a pénurie et tu pourrais tripler les prix. Que fais-tu ?", "Je quadruple", "*Je garde un prix juste, mes clients s'en souviendront", "Je ferme jusqu'à lundi");

            // ---------------------------------------------------------------- Chantier
            yield return Up(2, "chantier,electricien,plombier", "Ton étage à toi",
                "chantier_plan|Lis seul le plan du deuxième étage.", "chantier_tuyau|Contrôle l'arrivée d'eau.", "chantier_fils|Vérifie le passage des fils.", "chantier_essai|Fais l'essai de l'étage.",
                "Le plan et le mur ne disent pas la même chose. Que fais-tu ?", "Je plie le plan", "Je pousse le mur", "*J'arrête et j'appelle l'architecte");
            yield return Up(3, "chantier,electricien,plombier", "Le casque neuf de Bakary",
                "chantier_casque|Équipe Bakary, c'est son premier jour.", "chantier_plan|Apprends-lui à lire un plan.", "chantier_mur|Fais-lui vérifier un mur.", "chantier_fuite|Cherchez une fuite ensemble.",
                "Bakary enlève son casque parce qu'il fait chaud. Que fais-tu ?", "*Une pause à l'ombre, puis il le remet", "J'enlève le mien", "Je lui souffle dessus");
            yield return Up(4, "chantier,electricien,plombier", "Chef d'équipe",
                "chantier_plan|Partage le travail de la journée.", "chantier_grue|Coordonne la grue et les maçons.", "chantier_tableau|Contrôle le tableau électrique.", "chantier_casque|Vérifie la sécurité de chacun.",
                "La pluie arrive et le béton vient d'être coulé. Que fais-tu ?", "J'ajoute du ciment", "*On le couvre tout de suite, tous ensemble", "Je danse pour le soleil");
            yield return Up(5, "chantier,electricien,plombier", "Conducteur de travaux",
                "chantier_plan|Compare l'avancement de trois chantiers.", "chantier_beton|Accepte ou refuse la livraison de béton.", "chantier_mur|Fais contrôler la structure.", "chantier_essai|Remets les clés au client.",
                "Finir à temps demande de retirer une partie des barres de fer. Que fais-tu ?", "On en mettra au prochain", "Je peins des barres", "*Non : on prend du retard, mais la maison tiendra");

            // ---------------------------------------------------------------- Port
            yield return Up(2, "docker,cariste", "La cargaison fragile",
                "quai_compter|On te confie les caisses de verre.", "quai_decharger|Décharge sans un bruit.", "quai_palette|Invente un calage.", "quai_chariot|Conduis au pas.",
                "Une caisse fait un bruit de verre cassé. Que fais-tu ?", "*Je l'ouvre avec le responsable et on le note", "Je la mets dessous", "Je chante plus fort");
            yield return Up(3, "docker,cariste", "Apprendre à soulever",
                "quai_decharger|Montre à Olivier comment plier les genoux.", "quai_palette|Fais-lui monter une palette droite.", "quai_chariot|Laisse-le faire dix mètres.", "quai_compter|Apprends-lui la liste.",
                "Olivier veut porter trois sacs d'un coup. Que lui dis-tu ?", "Quatre, pour voir", "*Un à la fois : ton dos doit durer", "De m'en porter un aussi");
            yield return Up(4, "docker,cariste", "Chef de quai",
                "quai_compter|Organise deux bateaux le même matin.", "quai_decharger|Place les équipes.", "quai_chariot|Règle l'embouteillage de l'entrepôt.", "quai_tampon|Fais signer la fin du travail.",
                "Un câble de levage est abîmé, et le bateau attend. Que fais-tu ?", "Un nœud et on continue", "Je regarde ailleurs", "*On s'arrête et on change le câble");
            yield return Up(5, "docker,cariste", "Responsable du terminal",
                "quai_douane|Mets-toi d'accord avec la douane.", "quai_compter|Étudie le temps perdu par bateau.", "quai_palette|Choisis de nouveaux engins.", "quai_tampon|Signe le planning du mois.",
                "Une caisse n'est sur aucune liste. Que fais-tu ?", "Je l'emporte", "*Je la bloque et j'appelle la douane", "Je l'ajoute au crayon");

            yield return Up(2, "transitaire", "Un dossier sans modèle",
                "quai_compter|Le client importe des pianos : lis la liste.", "quai_douane|Trouve seul la bonne règle.", "quai_tampon|Obtiens le tampon.", "quai_chariot|Fais sortir la marchandise.",
                "Le client te dit d'écrire « jouets » pour payer moins. Que fais-tu ?", "J'écris « petits jouets »", "*Je refuse : je déclare ce qu'il y a dedans", "Je joue du piano");
            yield return Up(3, "transitaire", "Transmettre le métier",
                "quai_douane|Explique un dossier à Nadia.", "quai_compter|Fais-lui vérifier une liste.", "quai_tampon|Présente-la à la douane.", "quai_douane|Relis son premier dossier.",
                "Nadia a oublié une page et le conteneur attend. Que fais-tu ?", "Je dessine la page", "J'accuse le vent", "*On la renvoie vite, et on fait une liste de contrôle");
            yield return Up(4, "transitaire", "Dix conteneurs, une équipe",
                "quai_compter|Classe les dossiers par urgence.", "quai_douane|Confie chaque dossier au bon collègue.", "quai_chariot|Libère l'entrepôt.", "quai_tampon|Contrôle avant le dépôt.",
                "Un conteneur de médicaments et un de téléphones attendent. Lequel d'abord ?", "*Les médicaments", "Les téléphones, le mien est vieux", "Le plus joli");
            yield return Up(5, "transitaire", "Directeur d'agence",
                "quai_vente|Gagne un gros importateur.", "quai_douane|Négocie une procédure plus rapide.", "quai_compter|Fixe les prix de l'agence.", "quai_tampon|Signe le contrat.",
                "Un agent te propose d'aller plus vite contre une enveloppe. Que fais-tu ?", "Je demande la taille de l'enveloppe", "*Je refuse, et je le signale", "J'envoie un timbre");

            yield return Up(2, "pecheur", "Ta place dans la pirogue",
                "quai_pirogue|Prépare seul la pirogue.", "quai_peche|Choisis l'endroit où lancer.", "quai_filet|Trie et démêle le filet.", "quai_vente|Vends ta part toi-même.",
                "Le ciel devient noir au large. Que fais-tu ?", "J'ouvre un parapluie", "Encore un petit lancer", "*Je rentre tout de suite");
            yield return Up(3, "pecheur", "Apprendre la mer à Samuel",
                "quai_filet|Apprends un nœud à Samuel.", "quai_pirogue|Fais-lui vérifier les gilets.", "quai_peche|Laisse-le lancer le filet.", "quai_compter|Comptez la pêche ensemble.",
                "Samuel garde de tout petits poissons. Que lui dis-tu ?", "*De les relâcher : ce sont ceux de l'an prochain", "D'en faire des boucles d'oreilles", "De les compter double");
            yield return Up(4, "pecheur", "Patron de pirogue",
                "quai_pirogue|Choisis ton équipage.", "quai_peche|Décide de la route.", "quai_vente|Négocie pour tout le monde.", "quai_compter|Partage la recette.",
                "La pêche est mauvaise trois jours de suite. Que fais-tu ?", "Je gronde la lagune", "*On change d'endroit, et on partage ce qu'il y a", "Je vends les rames");
            yield return Up(5, "pecheur", "La coopérative",
                "quai_compter|Réunis dix pirogues.", "quai_vente|Signe un bon prix avec les hôtels.", "quai_filet|Achetez les filets ensemble.", "quai_tampon|Fais enregistrer la coopérative.",
                "Certains veulent pêcher pendant le repos des poissons. Que décides-tu ?", "Seulement la nuit", "Chacun fait ce qu'il veut", "*Non : on respecte le repos, sinon il n'y aura plus rien");

            // ---------------------------------------------------------------- Studio
            yield return Up(2, "radio,dj", "Ta propre émission",
                "studio_disques|Choisis toi-même toute la playlist.", "studio_son|Règle le son sans technicien.", "studio_micro|Lance ton émission.", "studio_interview|Improvise avec un auditeur.",
                "Le disque s'arrête en direct. Que fais-tu ?", "*Je parle au public en lançant le suivant", "Je chante la fin", "Je quitte le studio");
            yield return Up(3, "radio,dj", "Une voix à former",
                "studio_micro|Fais essayer le micro à Carelle.", "studio_son|Montre-lui les boutons.", "studio_disques|Laisse-la enchaîner deux morceaux.", "studio_verifier|Écoutez l'enregistrement.",
                "Carelle parle trop vite, elle a peur. Que fais-tu ?", "Je ralentis l'horloge", "*On respire, et elle recommence pour une seule personne", "Je coupe son micro");
            yield return Up(4, "radio,dj", "Responsable des programmes",
                "studio_article|Écris la grille de la semaine.", "studio_interview|Reçois les animateurs.", "studio_verifier|Regarde ce que les gens écoutent.", "studio_danse|Organise la grande soirée.",
                "Deux animateurs veulent le matin. Que fais-tu ?", "Ils parlent en même temps", "Je passe de la musique douce", "*Un essai chacun, et on écoute le public");
            yield return Up(5, "radio,dj", "La direction d'antenne",
                "studio_interview|Accueille un annonceur.", "studio_verifier|Vérifie les comptes de la station.", "studio_article|Écris la charte de l'antenne.", "studio_micro|Annonce la nouvelle saison.",
                "L'annonceur veut qu'on dise du mal de son concurrent. Que réponds-tu ?", "*Non : la publicité, pas le mensonge", "Seulement tout bas", "Après minuit");

            yield return Up(2, "journaliste,photographe", "Ton premier grand sujet",
                "studio_article|Choisis ton sujet, seul.", "studio_photo|Fais l'image qui raconte tout.", "studio_verifier|Recoupe avec deux sources.", "studio_tirage|Sors la page.",
                "Une dame refuse d'être en photo. Que fais-tu ?", "Je la prends de dos", "*Je respecte son refus et je cherche une autre image", "Je dessine une moustache");
            yield return Up(3, "journaliste,photographe", "La stagiaire du studio",
                "studio_lumiere|Apprends la lumière à Inès.", "studio_photo|Laisse-la déclencher.", "studio_article|Corrige son premier texte.", "studio_verifier|Montre-lui comment vérifier.",
                "Inès a écrit « tout le monde dit que ». Que lui demandes-tu ?", "Si c'est joli", "D'ajouter trois points", "*Qui le dit, et comment elle le sait");
            yield return Up(4, "journaliste,photographe", "Chef de rubrique",
                "studio_interview|Partage les sujets de la semaine.", "studio_article|Relis quatre articles.", "studio_tirage|Choisis la photo de une.", "studio_verifier|Bloque ce qui n'est pas sûr.",
                "Une information énorme, mais une seule source. Que fais-tu ?", "*J'attends d'en avoir une deuxième", "Je la publie deux fois", "J'ajoute un point d'exclamation");
            yield return Up(5, "journaliste,photographe", "Rédacteur en chef",
                "studio_article|Écris l'éditorial.", "studio_interview|Reçois le ministre, et pose la vraie question.", "studio_verifier|Défends un article devant l'avocat.", "studio_tirage|Donne le feu vert.",
                "Le journal s'est trompé hier. Que fais-tu ?", "Je brûle les exemplaires", "*Je publie une correction bien visible", "Je l'écris en tout petit");

            // ---------------------------------------------------------------- Caserne
            yield return Up(2, "pompier", "Premier de la ligne",
                "caserne_radio|Prends l'appel : un immeuble enfumé.", "caserne_casier|Équipe-toi en quarante secondes.", "caserne_materiel|Choisis le bon matériel.", "caserne_rapport|Raconte l'intervention, seul.",
                "La porte est chaude. Que fais-tu ?", "J'ouvre d'un coup", "*Je n'ouvre pas : le feu est derrière", "Je frappe poliment");
            yield return Up(3, "pompier", "Les jeunes sapeurs",
                "caserne_sport|Mène l'entraînement des recrues.", "caserne_materiel|Apprends-leur à dérouler un tuyau.", "caserne_casier|Contrôle leurs tenues.", "caserne_visite|Laisse-les accueillir une classe.",
                "Une recrue a peur de l'échelle. Que fais-tu ?", "Je retire l'échelle", "Je la traite de poule", "*On monte trois barreaux aujourd'hui, et un de plus demain");
            yield return Up(4, "pompier", "Chef d'agrès",
                "caserne_radio|Décide qui part et avec quoi.", "caserne_vehicule|Vérifie le camion avec l'équipe.", "caserne_materiel|Place chacun à son poste.", "caserne_rapport|Fais le bilan avec tous.",
                "On te signale un enfant à l'intérieur, et le toit craque. Que fais-tu ?", "*J'envoie un binôme équipé, sous une lance, et je surveille le toit", "On entre tous en courant", "J'attends que ça passe");
            yield return Up(5, "pompier", "Chef de caserne",
                "caserne_rapport|Étudie les incendies de l'année.", "caserne_visite|Explique la prévention au quartier.", "caserne_vehicule|Choisis le prochain camion.", "caserne_sport|Organise le grand exercice.",
                "Un marché entier n'a pas d'extincteur. Que fais-tu ?", "J'offre un seau", "*Je forme les commerçants et j'exige des extincteurs", "J'y fais mes courses ailleurs");

            // ---------------------------------------------------------------- Gare et dépôt
            yield return Up(2, "apprenti,chef_gare", "La ligne difficile",
                "gare_appel|Remplis le gbaka de la ligne la plus longue.", "gare_bagages|Cale les sacs et la chèvre.", "gare_encaisser|Encaisse sans oublier personne.", "gare_depart|Pars à l'heure.",
                "Un passager dit qu'il a déjà payé. Que fais-tu ?", "Il paie deux fois", "Je demande à la chèvre", "*Je vérifie avec ses voisins et mes pièces");
            yield return Up(3, "apprenti,chef_gare", "Un petit nouveau sur le marchepied",
                "gare_appel|Apprends les arrêts à Seydou.", "gare_bagages|Montre-lui comment attacher.", "gare_encaisser|Fais-lui rendre la monnaie.", "gare_depart|Vérifie qu'il est bien assis.",
                "Seydou voyage accroché dehors, « comme les grands ». Que fais-tu ?", "*Je le fais entrer : dehors, c'est interdit et dangereux", "Je m'accroche aussi", "Je lui prête des gants");
            yield return Up(4, "apprenti,chef_gare", "Responsable de la ligne",
                "gare_tableau|Organise douze gbakas.", "gare_file|Ouvre une deuxième file le matin.", "gare_encaisser|Contrôle les recettes.", "gare_appel|Règle le différend de deux chauffeurs.",
                "Un chauffeur roule depuis quatorze heures. Que fais-tu ?", "Je lui donne du café", "*Je l'arrête et un autre prend la ligne", "Je klaxonne à sa place");
            yield return Up(5, "apprenti,chef_gare", "Le patron de la gare",
                "gare_tableau|Crée une nouvelle ligne.", "gare_file|Fais installer des abris.", "gare_encaisser|Fixe un prix juste, même les jours de pluie.", "gare_depart|Retire un gbaka dangereux.",
                "Le propriétaire veut faire rouler le gbaka sans freins neufs. Que réponds-tu ?", "Oui, mais en montée", "Oui, avec une corde", "*Non : pas de freins, pas de départ");

            yield return Up(2, "livreur", "La tournée express",
                "livre_adresse|Range seul dix adresses dans le bon ordre.", "livre_colis|Charge dans l'ordre inverse.", "livre_moto|Vérifie l'essence pour tout le tour.", "livre_client|Livre le dernier à l'heure.",
                "Un embouteillage bloque le pont. Que fais-tu ?", "*Je change l'ordre et je préviens le client", "Je roule sur le trottoir", "Je lance le colis");
            yield return Up(3, "livreur", "Un casque pour Éric",
                "livre_moto|Apprends à Éric à vérifier sa moto.", "livre_adresse|Montre-lui les raccourcis sûrs.", "livre_colis|Fais-lui caler un colis.", "livre_client|Laisse-le parler au client.",
                "Éric veut griller un feu pour gagner du temps. Que lui dis-tu ?", "De klaxonner", "*Qu'un colis en retard vaut mieux qu'un accident", "D'en griller deux");
            yield return Up(4, "livreur", "Chef de tournée",
                "livre_adresse|Partage la ville entre six livreurs.", "livre_colis|Donne les urgences aux plus proches.", "livre_client|Rappelle un client mécontent.", "gare_tableau|Affiche les tournées de demain.",
                "Un colis a disparu. Que fais-tu ?", "J'envoie une boîte vide", "J'attends qu'il revienne", "*Je remonte sa route et je rembourse si besoin");
            yield return Up(5, "livreur", "Ta société de livraison",
                "gare_tableau|Étudie les quartiers sans livreur.", "livre_moto|Achète des motos en bon état.", "livre_client|Signe avec vingt boutiques.", "livre_adresse|Crée un suivi pour les clients.",
                "Payer les livreurs à la course les pousse à rouler trop vite. Que fais-tu ?", "*Je garantis une paie fixe et je limite les courses", "Je vends des pansements", "Je paie les pneus");

            yield return Up(2, "moniteur", "L'élève qui a raté trois fois",
                "ecole_code|Trouve ce qu'elle ne comprend pas.", "ecole_voiture|Redonne-lui confiance au volant.", "ecole_creneau|Travaille son point faible.", "livre_adresse|Refaites le parcours de l'examen.",
                "Elle dit : « je suis nulle ». Que réponds-tu ?", "On verra à la vingtième", "*Regarde tout ce que tu sais déjà faire", "Prends le bus");
            yield return Up(3, "moniteur", "Former un moniteur",
                "ecole_code|Écoute Marius donner un cours.", "ecole_voiture|Monte derrière pendant sa leçon.", "ecole_creneau|Montre-lui quand freiner pour l'élève.", "ecole_code|Fais-lui ton retour.",
                "Marius crie sur l'élève. Que lui dis-tu ?", "De crier en rythme", "De sortir la tête", "*Qu'un élève qui a peur n'apprend pas");
            yield return Up(4, "moniteur", "Responsable de l'auto-école",
                "ecole_voiture|Contrôle les trois voitures.", "gare_tableau|Fais le planning des leçons.", "ecole_code|Prépare l'examen blanc.", "livre_client|Explique les tarifs aux familles.",
                "Un père veut acheter le permis de son fils. Que réponds-tu ?", "*Non : il le passera, et on l'aidera", "Avec ou sans photo ?", "En deux fois");
            yield return Up(5, "moniteur", "Une école par commune",
                "gare_tableau|Choisis où ouvrir la prochaine.", "ecole_voiture|Achète des voitures à double commande.", "ecole_code|Crée une leçon sur la pluie et la nuit.", "ecole_creneau|Forme les moniteurs toi-même.",
                "Beaucoup d'élèves ont des accidents la première année. Que fais-tu ?", "Je change le nom de l'école", "*J'ajoute une leçon de suivi après le permis", "Je vends des casques");

            yield return Up(2, "eboueur", "Le quartier oublié",
                "dechets_camion|Prends seul une nouvelle rue.", "dechets_bacs|Vide des bacs très pleins.", "dechets_tri|Sépare le verre et le fer.", "dechets_balai|Rends la rue propre.",
                "Un bac contient des piles et des médicaments. Que fais-tu ?", "Je secoue le bac", "Je les avale du regard", "*Je les mets à part, dans le bac des produits dangereux");
            yield return Up(3, "eboueur", "Le coéquipier de l'aube",
                "dechets_camion|Montre le marchepied à Hamed.", "dechets_bacs|Apprends-lui à soulever un bac.", "dechets_tri|Fais-lui reconnaître ce qui se recycle.", "dechets_balai|Finissez la rue à deux.",
                "Hamed monte avant que le camion s'arrête. Que fais-tu ?", "*Je lui explique : on attend l'arrêt complet, toujours", "J'accélère", "Je chronomètre");
            yield return Up(4, "eboueur", "Chef de tournée",
                "gare_tableau|Trace quatre tournées.", "dechets_camion|Vérifie les camions.", "dechets_bacs|Repère où il manque des bacs.", "dechets_tri|Contrôle la qualité du tri.",
                "Un camion est en panne. Que fais-tu ?", "On pousse", "*Je partage ses rues entre les autres équipes", "On ramassera l'an prochain");
            yield return Up(5, "eboueur", "La ville propre",
                "gare_tableau|Présente le plan de la commune.", "dechets_tri|Ouvre un centre de tri.", "dechets_bacs|Installe des bacs de trois couleurs.", "dechets_balai|Lance une journée propreté avec les écoles.",
                "Une usine jette ses déchets dans la lagune. Que fais-tu ?", "Je pose un petit bac", "Je me bouche le nez", "*Je réunis les preuves et je préviens la mairie");

            // ---------------------------------------------------------------- Pépinière
            yield return Up(2, "jardinier,maraicher", "La parcelle malade",
                "jardin_outils|Prends ta loupe et tes gants.", "jardin_tailler|Coupe, seul, les branches atteintes.", "jardin_compost|Nourris la terre fatiguée.", "jardin_arroser|Arrose juste ce qu'il faut.",
                "Les feuilles jaunissent alors que tu arroses beaucoup. Que fais-tu ?", "J'arrose deux fois plus", "*J'arrose moins : les racines se noient", "Je peins les feuilles");
            yield return Up(3, "jardinier,maraicher", "La main verte de Sita",
                "jardin_planter|Apprends à Sita la bonne profondeur.", "jardin_arroser|Montre-lui comment arroser au pied.", "jardin_tailler|Laisse-la tailler une branche.", "jardin_recolter|Récoltez ensemble.",
                "Sita a arraché une jeune pousse avec l'herbe. Que fais-tu ?", "J'arrache la voisine", "Je fais un deuil d'une semaine", "*On la replante vite et je lui montre la différence");
            yield return Up(4, "jardinier,maraicher", "Chef de culture",
                "jardin_planter|Décide quoi planter cette saison.", "jardin_outils|Partage les outils et les parcelles.", "jardin_recolter|Organise la récolte à quatre.", "jardin_vendre|Fixe le prix des paniers.",
                "Il n'a pas plu depuis trois semaines. Que fais-tu ?", "*J'arrose le soir et je couvre la terre de paille", "J'arrose à midi, pour les réveiller", "J'attends un nuage");
            yield return Up(5, "jardinier,maraicher", "L'exploitation",
                "jardin_vendre|Signe avec les cantines de la ville.", "jardin_compost|Passe toute la ferme au compost.", "jardin_planter|Loue deux hectares de plus.", "jardin_recolter|Montre la ferme à une école.",
                "Un vendeur propose un produit très fort, interdit ailleurs. Que réponds-tu ?", "J'en mets un peu partout", "*Non : on mangera ces légumes", "Seulement sur les radis");
        }
    }
}
