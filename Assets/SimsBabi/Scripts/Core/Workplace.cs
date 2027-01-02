using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>La tenue d'un métier. L'ordre voyage sur le réseau : on ajoute à la fin.</summary>
    public enum Uniform : byte
    {
        None, Police, Guard, Nurse, Doctor, Aide, Ambulance, Pharmacist, TownHall, Lawyer, Magistrate, Office, Teacher, Cashier, Cook, Mechanic, Gardener, Rider, Barber, Firefighter, Worker
    }

    /// <summary>Une petite tâche à faire à un endroit précis de son lieu de travail.</summary>
    public sealed class WorkTask
    {
        /// <summary>Les numéros des tâches suivent ceux des occupations de la prison dans le même champ : 100 à 255, puis la suite à partir de 20.</summary>
        const int First = 100, Room = 156, More = 20;

        public string Id, Name, Icon, Result;
        public string[] Jobs;

        public bool IsFor(Job job)
        {
            if (job == null) return false;
            if (Array.IndexOf(Jobs, job.Id) >= 0) return true;
            foreach (WorkMission mission in WorkMission.All)
                if (mission.IsFor(job))
                    foreach (MissionStep step in mission.Steps)
                        if (step.Task == this) return true;
            return false;
        }

        static WorkTask Of(string id, string name, string icon, string result, params string[] jobs) => new WorkTask { Id = id, Name = name, Icon = icon, Result = result, Jobs = jobs };

        public static readonly IReadOnlyList<WorkTask> All = new[]
        {
            // Hôpital.
            Of("accueil_malade", "Accueillir un malade", "groupe", "Nom, âge, douleur : tout est noté.", "soignant", "infirmier", "sage_femme"),
            Of("tension", "Prendre la tension", "sante", "12/8. Il avait surtout peur du tensiomètre.", "soignant", "infirmier", "medecin", "sage_femme", "urgentiste"),
            Of("pansement", "Refaire un pansement", "sante", "Propre et bien serré.", "infirmier", "soignant", "sage_femme", "chirurgien"),
            Of("perfusion", "Vérifier une perfusion", "sante", "Le débit est bon.", "infirmier", "medecin", "urgentiste", "chirurgien"),
            Of("consultation", "Recevoir un patient", "sante", "Du repos, de l'eau, et moins de piment.", "medecin", "urgentiste", "chirurgien"),
            Of("radio", "Lire une radio", "loupe", "Rien de cassé.", "medecin", "urgentiste", "chirurgien"),
            Of("labo", "Analyser une prise de sang", "loupe", "Les résultats partent au médecin.", "medecin", "pharmacien"),
            Of("ordonnance", "Préparer une ordonnance", "papier", "Une boîte, trois fois par jour, après manger.", "pharmacien"),
            Of("reserve", "Ranger les médicaments", "colis", "Les plus anciens devant.", "pharmacien", "soignant"),
            Of("installer", "Installer un malade", "lit", "Bien calé, avec deux oreillers.", "ambulancier", "soignant", "sage_femme", "urgentiste"),
            Of("materiel", "Vérifier le matériel de secours", "ok", "Tout est là, même les ciseaux.", "ambulancier"),
            Of("transmission", "Passer les consignes", "message", "L'équipe suivante sait tout.", "ambulancier", "infirmier"),

            // Commissariat.
            Of("main_courante", "Remplir la main courante", "crayon", "Trois pages, et l'encre coule encore.", Job.PoliceId),
            Of("plainte", "Prendre une plainte", "papier", "Un coq volé, encore. C'est noté.", Job.PoliceId),
            Of("cellules", "Vérifier les cellules", "cadenas", "Tout le monde est là, et tout va bien.", Job.PoliceId),
            Of("rapport", "Taper un rapport", "bureau", "Avec deux doigts, mais sans faute.", Job.PoliceId),

            // Mairie.
            Of("extrait", "Établir un extrait de naissance", "papier", "Tamponné, signé, délivré.", "etat_civil"),
            Of("signature", "Légaliser une signature", "crayon", "La signature est bien la sienne.", "etat_civil"),
            Of("registre", "Tenir les registres", "papier", "Deux naissances et un mariage de plus.", "etat_civil"),
            Of("guichet", "Orienter le public", "groupe", "Guichet deux, au fond à droite.", "etat_civil"),
            Of("salle_mariage", "Préparer la salle des mariages", "coeur", "Les chaises sont droites, les fleurs aussi.", "etat_civil"),

            // Tribunal.
            Of("plaider", "Plaider un dossier", "message", "La salle a écouté jusqu'au bout.", "avocat"),
            Of("client", "Recevoir un client", "groupe", "On a une chance. Une petite.", "avocat", "juriste", "notaire"),
            Of("audience", "Tenir l'audience", "bureau", "Affaire suivante !", "magistrat"),
            Of("jugement", "Rédiger un jugement", "crayon", "Motivé, daté, signé.", "magistrat"),
            Of("dossier", "Étudier un dossier", "papier", "La pièce 14 change tout.", "avocat", "magistrat", "juriste", "clerc", "notaire", "huissier"),
            Of("archives", "Classer les archives", "colis", "Rangé par année, enfin.", "juriste", "clerc", "notaire", "huissier"),
            Of("acte", "Copier un acte", "papier", "Conforme à l'original.", "clerc", "juriste", "notaire", "huissier"),
            Of("ronde", "Faire une ronde", "police", "Rien à signaler.", "gardien"),
            Of("entree", "Surveiller l'entrée", "loupe", "Chacun a montré son sac.", "gardien"),
            Of("sieges", "Vérifier la salle", "ok", "Un parapluie oublié, c'est tout.", "gardien"),

            // Université.
            Of("cours", "Donner un cours", "etudes", "Personne n'a dormi. Presque personne.", "professeur"),
            Of("copies", "Corriger des copies", "crayon", "De belles idées, et quelques inventions.", "professeur", "chercheur"),
            Of("tableau", "Expliquer au tableau", "etudes", "Tout le monde a compris au troisième essai.", "professeur"),
            Of("programme", "Tester un programme", "bureau", "Ça marche. Il ne faut plus y toucher.", "chercheur"),
            Of("bibliotheque", "Chercher un livre", "etudes", "Il était rangé à l'envers.", "professeur", "chercheur"),

            // Lieux ajoutés le 1er janvier 2027 : qui fait quoi se lit dans les missions (WorkMission).
            // École.
            Of("classe_appel", "Faire l'appel", "etudes", "Trente-deux présents, un en retard."),
            Of("classe_tableau", "Écrire au tableau", "crayon", "Même le fond de la classe peut lire."),
            Of("classe_exercice", "Passer entre les tables", "groupe", "Trois mains levées, trois réponses."),
            Of("classe_cahiers", "Corriger à son bureau", "crayon", "Du vert partout, et un peu de rouge."),
            Of("ecole_lecture", "Lire une histoire", "lecture", "Ils veulent déjà la suite."),
            Of("ecole_dessin", "Lancer l'atelier dessin", "crayon", "Beaucoup de soleils, un seul lion."),
            Of("ecole_recre", "Surveiller la cour", "groupe", "Un genou écorché, vite consolé."),
            Of("ecole_cantine", "Passer à la cantine", "repas", "Les assiettes reviennent vides."),
            Of("ecole_parents", "Recevoir un parent", "message", "On s'est bien compris."),
            Of("ecole_registre", "Ouvrir le classeur", "papier", "Tout est à jour."),
            // Bureaux.
            Of("bureau_accueil", "Accueillir à l'entrée", "groupe", "Un café, et on peut parler."),
            Of("bureau_telephone", "Répondre au téléphone", "telephone", "C'est noté, avec le numéro."),
            Of("bureau_saisie", "Saisir les données", "bureau", "Deux cents lignes, zéro faute."),
            Of("bureau_code", "Écrire du code", "bureau", "Ça marche. Il ne faut plus y toucher."),
            Of("bureau_tests", "Faire un essai", "ok", "Ça tient, même en cliquant partout."),
            Of("bureau_chiffres", "Vérifier les comptes", "argent", "Tout tombe juste."),
            Of("bureau_dessin", "Dessiner une maquette", "crayon", "Simple et joli."),
            Of("bureau_serveur", "Regarder les serveurs", "energie", "Tous les voyants sont verts."),
            Of("bureau_cables", "Rebrancher un câble", "reglages", "Clic. Le deuxième étage respire."),
            Of("bureau_alerte", "Surveiller les alertes", "alerte", "Une fausse alerte, et une vraie."),
            Of("bureau_reunion", "Mener la réunion", "groupe", "Vingt minutes, pas une de plus."),
            Of("bureau_tableau", "Expliquer au tableau", "etudes", "Trois flèches ont suffi."),
            Of("bureau_impression", "Imprimer", "papier", "Sans bourrage, un miracle."),
            Of("bureau_archives", "Ouvrir le classeur", "papier", "Le bon dossier, du premier coup."),
            Of("bureau_direction", "Voir la direction", "bureau", "La direction a dit oui."),
            Of("bureau_depannage", "Dépanner un poste", "reglages", "Éteint, rallumé, et un peu plus."),
            // Restaurant.
            Of("cuisine_commandes", "Prendre une commande", "message", "Deux braisés, un sans piment."),
            Of("cuisine_frigo", "Ouvrir le frigo", "frigo", "Tout est frais."),
            Of("cuisine_decoupe", "Découper", "cuisine", "Des dés bien réguliers."),
            Of("cuisine_feu", "Surveiller le feu", "cuisine", "Ça mijote doucement."),
            Of("cuisine_braise", "Braiser", "cuisine", "Doré des deux côtés."),
            Of("cuisine_epices", "Assaisonner", "cuisine", "Juste ce qu'il faut."),
            Of("cuisine_dressage", "Dresser les assiettes", "repas", "Presque trop beau pour être mangé."),
            Of("cuisine_service", "Servir la table", "repas", "Bon appétit !"),
            Of("cuisine_caisse", "Tenir la caisse", "argent", "Le compte est bon."),
            Of("cuisine_vaisselle", "Faire la plonge", "menage", "Ça brille."),
            // Atelier.
            Of("atelier_accueil", "Écouter le client", "message", "La panne est notée, avec les bruits."),
            Of("atelier_outils", "Prendre les outils", "colis", "La clé de 13 était là, pour une fois."),
            Of("atelier_capot", "Ouvrir le capot", "voiture", "Trouvé."),
            Of("atelier_roue", "S'occuper de la roue", "voiture", "Serrée en croix, comme il faut."),
            Of("atelier_etabli", "Réparer à l'établi", "reglages", "Comme neuf, ou presque."),
            Of("atelier_frigo", "Contrôler un frigo", "frigo", "Il refait du froid."),
            Of("atelier_ecran", "Changer un écran", "telephone", "Plus une rayure."),
            Of("atelier_mesure", "Mesurer et tracer", "crayon", "Mesuré deux fois."),
            Of("atelier_decoupe", "Couper", "reglages", "Coupé une seule fois."),
            Of("atelier_soudure", "Souder", "energie", "Propre et solide."),
            Of("atelier_essai", "Faire l'essai", "ok", "Ça marche."),
            Of("atelier_facture", "Faire la facture", "papier", "Le prix juste."),
            // Salon.
            Of("salon_accueil", "Accueillir", "groupe", "Installez-vous, c'est à vous."),
            Of("salon_lavage", "Laver les cheveux", "eau", "Tiède et bien rincé."),
            Of("salon_coupe", "Couper", "coupure", "Net des deux côtés."),
            Of("salon_tresses", "Tresser", "humeur", "Fines, droites, sans tirer."),
            Of("salon_caisse", "Encaisser", "argent", "Merci, à bientôt !"),
            Of("couture_mesures", "Prendre les mesures", "vetement", "Tour, longueur, épaules : noté."),
            Of("couture_coupe", "Couper le tissu", "vetement", "Le motif est respecté."),
            Of("couture_piquer", "Coudre à la machine", "vetement", "Une ligne bien droite."),
            Of("couture_repassage", "Repasser", "vetement", "Pas un faux pli."),
            Of("cirage_brosse", "Brosser", "chaussure", "La poussière est partie."),
            Of("cirage_creme", "Passer la crème", "chaussure", "En petits ronds."),
            Of("cirage_brillance", "Faire briller", "chaussure", "On s'y voit dedans."),
            // Supermarché.
            Of("super_scan", "Tenir la caisse", "argent", "Bip, bip, bip, et un sourire."),
            Of("super_prix", "Vérifier un prix", "loupe", "850 F, c'est écrit dessous."),
            Of("super_rayon", "Remplir le rayon", "colis", "Plus un trou."),
            Of("super_frais", "Vérifier les dates", "frigo", "Les plus anciens devant."),
            Of("super_chariots", "Ranger les chariots", "courses", "Emboîtés jusqu'au dernier."),
            Of("super_fond", "Compter sa caisse", "argent", "Au franc près."),
            // Marché.
            Of("marche_livraison", "Décharger les sacs", "colis", "Dix sacs, et un dos qui s'en souvient."),
            Of("marche_etal", "Arranger l'étal", "courses", "Les couleurs appellent les clientes."),
            Of("marche_negocier", "Négocier", "message", "Elle rit, tu ris, c'est vendu."),
            Of("marche_peser", "Peser", "courses", "Juste le poids, pas plus."),
            Of("marche_monnaie", "Rendre la monnaie", "argent", "Avec un petit cadeau en plus."),
            Of("marche_glace", "Mettre de la glace", "frigo", "Bien au frais."),
            // Chantier.
            Of("chantier_casque", "S'équiper au casier", "colis", "Casque, gants, chaussures."),
            Of("chantier_plan", "Lire le plan", "papier", "Le nord est en haut, cette fois."),
            Of("chantier_beton", "Surveiller le béton", "travail", "Lisse et sans bulles."),
            Of("chantier_mur", "Vérifier le mur", "ok", "Droit comme il faut."),
            Of("chantier_grue", "Guider la grue", "travail", "Posé au centimètre."),
            Of("chantier_fils", "Tirer les fils", "energie", "Trois fils, trois couleurs."),
            Of("chantier_tableau", "Monter le tableau", "energie", "Chaque disjoncteur a son nom."),
            Of("chantier_tuyau", "Poser un tuyau", "eau", "Bien serré."),
            Of("chantier_fuite", "Chercher la fuite", "eau", "Elle était derrière, évidemment."),
            Of("chantier_essai", "Faire l'essai", "ok", "Tout marche du premier coup."),
            // Port.
            Of("quai_compter", "Lire la liste", "papier", "Tout y est, sauf un sac."),
            Of("quai_decharger", "Décharger", "colis", "Un de moins sur le bateau."),
            Of("quai_palette", "Empiler la palette", "colis", "Ça ne bouge plus."),
            Of("quai_chariot", "Conduire à l'entrepôt", "colis", "Rangé au millimètre."),
            Of("quai_douane", "Passer à la douane", "papier", "Le dossier est complet."),
            Of("quai_tampon", "Faire tamponner", "ok", "Tampon posé, un peu de travers."),
            Of("quai_filet", "Réparer le filet", "travail", "Plus une maille ouverte."),
            Of("quai_pirogue", "Préparer la pirogue", "travail", "Rames, eau, glacière : prête."),
            Of("quai_peche", "Lancer le filet", "faim", "Ça remue là-dedans."),
            Of("quai_vente", "Vendre sur le quai", "argent", "Parti en dix minutes."),
            // Studio.
            Of("studio_micro", "Parler au micro", "micro", "La ville écoute."),
            Of("studio_son", "Régler le son", "radio", "Ni trop, ni trop peu."),
            Of("studio_disques", "Choisir les morceaux", "radio", "Ceux-là, personne ne résiste."),
            Of("studio_danse", "Lancer le morceau", "fete", "Toute la salle bouge."),
            Of("studio_lumiere", "Régler la lumière", "lampe", "Douce sur le visage."),
            Of("studio_photo", "Prendre la photo", "loupe", "Une seule a suffi."),
            Of("studio_tirage", "Imprimer", "papier", "Les couleurs sont belles."),
            Of("studio_article", "Écrire", "crayon", "Clair, court, vérifié."),
            Of("studio_interview", "S'installer au canapé", "message", "Une belle conversation."),
            Of("studio_verifier", "Vérifier", "loupe", "Deux sources disent pareil."),
            // Caserne.
            Of("caserne_casier", "Ouvrir son casier", "vetement", "Prêt en quarante secondes."),
            Of("caserne_vehicule", "Vérifier le véhicule", "voiture", "Plein fait, pneus bons."),
            Of("caserne_materiel", "Sortir le matériel", "eau", "Tuyaux roulés, masques propres."),
            Of("caserne_radio", "Écouter la radio", "radio", "L'adresse est notée."),
            Of("caserne_sport", "S'entraîner", "sante", "Vingt de plus que hier."),
            Of("caserne_visite", "Accueillir les enfants", "groupe", "Douze futurs pompiers."),
            Of("caserne_rapport", "Écrire le rapport", "papier", "Court et précis."),
            // Gare et dépôt.
            Of("gare_appel", "Appeler les passagers", "message", "Encore deux places !"),
            Of("gare_bagages", "Charger les sacs", "colis", "Attaché, et la chèvre aussi."),
            Of("gare_encaisser", "Encaisser", "argent", "Chacun a payé sa place."),
            Of("gare_depart", "Donner le départ", "voiture", "On y va !"),
            Of("gare_file", "Calmer la file", "groupe", "Chacun derrière l'autre, enfin."),
            Of("gare_tableau", "Tenir le tableau", "papier", "Les heures sont justes."),
            Of("livre_colis", "Prendre le colis", "colis", "Bien calé dans le sac."),
            Of("livre_adresse", "Lire le plan", "carte", "Deuxième à gauche après la pharmacie."),
            Of("livre_moto", "Vérifier la moto", "moto", "Freins, feux, casque."),
            Of("livre_client", "Remettre le colis", "ok", "Livré, avec le sourire."),
            Of("ecole_code", "Revoir le code", "etudes", "Le stop, c'est un arrêt complet."),
            Of("ecole_voiture", "Régler la voiture", "voiture", "Siège, miroir, ceinture."),
            Of("ecole_creneau", "Faire un créneau", "voiture", "Sans toucher le trottoir."),
            Of("dechets_bacs", "Vider les bacs", "menage", "Bac suivant !"),
            Of("dechets_tri", "Trier", "menage", "Le plastique d'un côté."),
            Of("dechets_balai", "Balayer", "menage", "On voit enfin le trottoir."),
            Of("dechets_camion", "S'occuper du camion", "voiture", "Benne fermée."),
            // Pépinière.
            Of("jardin_outils", "Prendre les outils", "colis", "Arrosoir, sécateur, gants."),
            Of("jardin_arroser", "Arroser", "eau", "La terre boit tout."),
            Of("jardin_planter", "Planter", "plante", "Une rangée de plus."),
            Of("jardin_tailler", "Tailler", "plante", "Droite, à l'œil."),
            Of("jardin_recolter", "Récolter", "plante", "Un panier bien plein."),
            Of("jardin_compost", "Nourrir le compost", "plante", "Ça sent la terre, c'est bon signe."),
            Of("jardin_vendre", "Vendre sa récolte", "argent", "Cueilli ce matin, vendu ce matin."),

            // Lieux de spectacle du 2 janvier 2027 : là où l'on se tient pendant sa prestation (ShowKind.Mark).
            Of("act_chant", "Chanter", "micro", ""), Of("act_rire", "Faire rire", "humeur", ""), Of("act_podium", "Défiler", "vetement", ""), Of("act_danse", "Danser", "bouger", ""),
            Of("act_cabine", "Enregistrer", "micro", ""), Of("act_realiser", "Réaliser", "tele", ""), Of("act_jouer", "Jouer la scène", "tele", ""), Of("act_direct", "Passer à l'antenne", "tele", ""),
            Of("act_manette", "Jouer la finale", "trophee", ""), Of("act_ballon", "Jouer le match", "trophee", ""), Of("act_fauteuil", "Regarder le film", "tele", ""),
        };

        public static WorkTask Find(string id)
        {
            foreach (WorkTask task in All)
                if (task.Id == id) return task;
            return null;
        }

        public byte Number
        {
            get
            {
                for (int i = 0; i < All.Count; i++)
                    if (All[i] == this) return (byte)(i < Room ? First + i : More + i - Room);
                return 0;
            }
        }

        public static WorkTask At(byte number)
        {
            int rank = number >= First ? number - First : number >= More ? number - More + Room : -1;
            return rank >= 0 && rank < All.Count ? All[rank] : null;
        }
    }

    /// <summary>
    /// Un lieu où l'on va travailler en personne. Le salaire tombe toujours seul : y aller ajoute une prime par tâche, et la journée se paie dès qu'on quitte son poste.
    /// Chaque commune a le sien, avec le même intérieur : « hopital-treichville ». Le commissariat existait déjà et garde ses propres portes.
    /// </summary>
    public sealed class Workplace
    {
        public const int TasksPerDay = 8, BonusPerTask = 20;
        public const string Station = "commissariat", Hotel = "hotel", Palace = "palace";

        /// <summary>Dernier niveau d'un hôtel qui garde le petit intérieur.</summary>
        public const int SmallHotelLevels = 4;
        public static string HotelAt(int level) => level > SmallHotelLevels ? Palace : Hotel;
        public bool IsHotel => Id == Hotel || Id == Palace;

        /// <summary>Un lieu de spectacle : personne n'y a son poste, on y vient jouer ou regarder (voir ShowKind). Il n'y en a qu'un, dans la commune Home.</summary>
        public bool IsVenue => Home.Length > 0;
        public string Home = "";
        public string HomePlan => PlanIn(Home);

        public string Id, Name, Icon;

        /// <summary>Pour écrire « Va à l'hôpital ».</summary>
        public string At;

        public static readonly IReadOnlyList<Workplace> All = new[]
        {
            new Workplace { Id = "hopital", Name = "Hôpital", Icon = "sante", At = "à l'hôpital" },
            new Workplace { Id = Station, Name = "Commissariat", Icon = "police", At = "au commissariat" },
            new Workplace { Id = "mairie", Name = "Mairie", Icon = "papier", At = "à la mairie" },
            new Workplace { Id = "tribunal", Name = "Tribunal", Icon = "bureau", At = "au tribunal" },
            new Workplace { Id = "universite", Name = "Université", Icon = "etudes", At = "à l'université" },

            // Lieux du 1er janvier 2027 (Online/WorkPlans.cs) : on y va par « Me voir » ou « Aller au travail », sans porte dans la rue.
            new Workplace { Id = "ecole", Name = "École", Icon = "etudes", At = "à l'école" },
            new Workplace { Id = "bureaux", Name = "Bureaux", Icon = "bureau", At = "au bureau" },
            new Workplace { Id = "restaurant", Name = "Restaurant", Icon = "repas", At = "au restaurant" },
            new Workplace { Id = "atelier", Name = "Atelier", Icon = "reglages", At = "à l'atelier" },
            new Workplace { Id = "salon", Name = "Salon", Icon = "vetement", At = "au salon" },
            new Workplace { Id = "supermarche", Name = "Supermarché", Icon = "courses", At = "au supermarché" },
            new Workplace { Id = "halles", Name = "Marché", Icon = "courses", At = "au marché" },
            new Workplace { Id = "chantier", Name = "Chantier", Icon = "travail", At = "sur le chantier" },
            new Workplace { Id = "quai", Name = "Port", Icon = "colis", At = "au port" },
            new Workplace { Id = "studio", Name = "Studio", Icon = "radio", At = "au studio" },
            new Workplace { Id = "caserne", Name = "Caserne", Icon = "eau", At = "à la caserne" },
            new Workplace { Id = "depot", Name = "Gare et dépôt", Icon = "voiture", At = "au dépôt" },
            new Workplace { Id = "pepiniere", Name = "Pépinière", Icon = "plante", At = "à la pépinière" },

            // Lieux de spectacle du 2 janvier 2027.
            new Workplace { Id = "scene", Name = "Palais de la Kulture", Icon = "micro", At = "sur scène", Home = "treichville" },
            new Workplace { Id = "stade", Name = "Grand stade", Icon = "trophee", At = "au stade", Home = "abobo" },
            new Workplace { Id = "disques", Name = "Studio d'enregistrement", Icon = "micro", At = "au studio", Home = "marcory" },
            new Workplace { Id = "plateau_tv", Name = "Plateau de tournage", Icon = "tele", At = "sur le plateau", Home = "bingerville" },
            new Workplace { Id = "cinema", Name = "Cinéma Le Majestueux", Icon = "tele", At = "au cinéma", Home = "plateau" },

            // L'intérieur des hôtels des joueurs, jusqu'au niveau 4 puis au-dessus : on y entre par la porte de l'hôtel. Personne n'y a son poste.
            new Workplace { Id = Hotel, Name = "Hôtel", Icon = "lit", At = "à l'hôtel" },
            new Workplace { Id = Palace, Name = "Palace", Icon = "lit", At = "au palace" },
        };

        static readonly Dictionary<string, string> PlaceOfJob = new Dictionary<string, string>
        {
            { "ambulancier", "hopital" }, { "soignant", "hopital" }, { "infirmier", "hopital" }, { "pharmacien", "hopital" }, { "medecin", "hopital" },
            { "sage_femme", "hopital" }, { "urgentiste", "hopital" }, { "chirurgien", "hopital" }, { "notaire", "tribunal" }, { "huissier", "tribunal" },
            { Job.PoliceId, Station }, { "etat_civil", "mairie" },
            { "juriste", "tribunal" }, { "clerc", "tribunal" }, { "avocat", "tribunal" }, { "magistrat", "tribunal" }, { "gardien", "tribunal" },
            { "professeur", "universite" }, { "chercheur", "universite" },
            { "instituteur", "ecole" }, { "animateur", "ecole" }, { "enseignant", "ecole" }, { "college", "ecole" }, { "proviseur", "ecole" },
            { "comptable", "bureaux" }, { "controleur", "bureaux" }, { "banque", "bureaux" }, { "directeur", "bureaux" }, { "technicien", "bureaux" }, { "developpeur", "bureaux" }, { "ingenieur", "bureaux" },
            { "cybercafe", "bureaux" }, { "saisie", "bureaux" }, { "donnees", "bureaux" }, { "chef_projet", "bureaux" }, { "reseau", "bureaux" }, { "systeme", "bureaux" }, { "cybersecurite", "bureaux" }, { "securite_info", "bureaux" },
            { "webdesign", "bureaux" }, { "mobile", "bureaux" }, { "jeux_video", "bureaux" }, { "studio", "bureaux" }, { "telecom", "bureaux" }, { "architecte", "bureaux" }, { "agent_immo", "bureaux" },
            { "cuisinier", "restaurant" }, { "chef", "restaurant" }, { "garba", "restaurant" },
            { "mecanicien", "atelier" }, { "vulcanisateur", "atelier" }, { "frigoriste", "atelier" }, { "atelier", "atelier" }, { "telephones", "atelier" }, { "menuisier", "atelier" }, { "soudeur", "atelier" },
            { "coiffure", "salon" }, { "couturier", "salon" }, { "cireur", "salon" }, { "caisse", "supermarche" }, { "vendeur_marche", "halles" }, { "mareyeur", "halles" },
            { "chantier", "chantier" }, { "electricien", "chantier" }, { "plombier", "chantier" }, { "docker", "quai" }, { "cariste", "quai" }, { "transitaire", "quai" }, { "pecheur", "quai" },
            { "radio", "studio" }, { "dj", "studio" }, { "journaliste", "studio" }, { "photographe", "studio" }, { Job.FireId, "caserne" },
            { "apprenti", "depot" }, { "chef_gare", "depot" }, { "livreur", "depot" }, { "moniteur", "depot" }, { "eboueur", "depot" }, { "jardinier", "pepiniere" }, { "maraicher", "pepiniere" },
        };

        /// <summary>Là où ce métier s'exerce en personne, ou null s'il n'a pas encore son lieu.</summary>
        public static Workplace Of(Job job) => job != null && PlaceOfJob.TryGetValue(job.Id, out string id) ? Find(id) : null;

        public static Workplace Find(string id)
        {
            foreach (Workplace place in All)
                if (place.Id == id) return place;
            return null;
        }

        public string PlanIn(string communeId) => Id + "-" + communeId;

        /// <summary>L'intérieur où ce métier s'exerce, dans la commune du poste ; null s'il n'a pas de lieu.</summary>
        public static string PlanOf(Job job) => Of(job)?.PlanIn(job.CommuneId);

        /// <summary>Le lieu dont ce plan est l'intérieur, ou null.</summary>
        public static Workplace Inside(string planId)
        {
            foreach (Workplace place in All)
                if (planId.Length > place.Id.Length && planId[place.Id.Length] == '-' && planId.StartsWith(place.Id, StringComparison.Ordinal)) return place;
            return null;
        }

        /// <summary>La commune autour de cet intérieur.</summary>
        public string CommuneOf(string planId)
        {
            int end = planId.IndexOf(OwnerMark);
            return end < 0 ? planId.Substring(Id.Length + 1) : planId.Substring(Id.Length + 1, end - Id.Length - 1);
        }

        /// <summary>L'entreprise à qui est cet hôtel, ou vide : chaque hôtel a son intérieur à lui.</summary>
        public string OwnerOf(string planId)
        {
            int end = planId.IndexOf(OwnerMark);
            return end < 0 ? "" : planId.Substring(end + 1);
        }

        const char OwnerMark = '~';
        public static string HotelPlan(int level, string communeId, string companyId) => HotelAt(level) + "-" + communeId + OwnerMark + companyId;

        /// <summary>La tenue de ce métier, ou None.</summary>
        public static Uniform UniformOf(Job job)
        {
            switch (job?.Id)
            {
                case Job.PoliceId: return Uniform.Police;
                case "gardien": return Uniform.Guard;
                case "infirmier": case "sage_femme": return Uniform.Nurse;
                case "medecin": case "urgentiste": case "chirurgien": return Uniform.Doctor;
                case "soignant": return Uniform.Aide;
                case "ambulancier": return Uniform.Ambulance;
                case "pharmacien": return Uniform.Pharmacist;
                case "etat_civil": return Uniform.TownHall;
                case "avocat": return Uniform.Lawyer;
                case "magistrat": return Uniform.Magistrate;
                case "notaire": case "huissier": case "agent_immo": case "architecte": case "transitaire": case "journaliste": case "juriste": case "clerc": case "comptable": case "controleur": case "banque": case "directeur": return Uniform.Office;
                case "instituteur": case "college": case "enseignant": case "proviseur": case "professeur": case "animateur": return Uniform.Teacher;
                case "caisse": return Uniform.Cashier;
                case "garba": case "cuisinier": case "chef": return Uniform.Cook;
                case "mecanicien": case "frigoriste": case "atelier": return Uniform.Mechanic;
                case "jardinier": case "maraicher": return Uniform.Gardener;
                case "livreur": return Uniform.Rider;
                case "coiffure": return Uniform.Barber;
                case Job.FireId: return Uniform.Firefighter;
                case "chantier": case "electricien": case "telecom": case "plombier": case "eboueur": case "docker": case "cariste": case "chef_gare": case "soudeur": case "vulcanisateur": return Uniform.Worker;
                default: return Uniform.None;
            }
        }
    }

    /// <summary>Son poste, vu par celui qui travaille sur place.</summary>
    public sealed class ShiftState
    {
        public bool IsOn, WearsUniform, IsAsked;

        /// <summary>La mission en cours, ou null une fois la part du jour faite ; et son étape.</summary>
        public WorkMission Mission;
        public int Step => Done % WorkMission.StepsPerMission;

        /// <summary>Ce qu'il y a à faire maintenant, ou null une fois la part du jour faite.</summary>
        public WorkTask Task;
        public byte Done;

        public int Bonus => Done * Workplace.BonusPerTask;

        public void Write(Online.PacketWriter packet) => packet.Add(Flags).Add(Task?.Id ?? "").Add(Done).Add((byte)Math.Min(byte.MaxValue, WorkMission.RankOf(Mission) + 1)).Add((short)(WorkMission.RankOf(Mission) + 1));

        /// <summary>1 : à son poste ; 2 : en tenue ; 4 : une question attend sa réponse.</summary>
        public byte Flags => (byte)((IsOn ? 1 : 0) | (WearsUniform ? 2 : 0) | (IsAsked ? 4 : 0));

        public static ShiftState Read(Online.PacketReader packet)
        {
            byte flags = packet.Byte();
            var state = new ShiftState { IsOn = (flags & 1) != 0, WearsUniform = (flags & 2) != 0, IsAsked = (flags & 4) != 0, Task = WorkTask.Find(packet.Text()), Done = packet.Byte() };
            int rank = packet.Byte();
            state.Mission = WorkMission.At((packet.IsAtEnd ? rank : packet.Short()) - 1);
            return state;
        }
    }
}
