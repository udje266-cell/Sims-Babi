using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Monter dans son métier, en travaillant (demandé par le créateur le 2 janvier 2027). Chaque mission finie soi-même, question comprise, fait avancer ;
    /// à chaque échelon, un autre titre, un autre travail (WorkMission.Grade) et un meilleur salaire. Les métiers illégaux n'ont pas de missions : ils montent à l'ancienneté.
    /// </summary>
    public static class Promotion
    {
        /// <summary>Salaire de chaque échelon, en pour cent du premier (proposé).</summary>
        static readonly int[] Percents = { 100, 115, 135, 160, 200 };

        /// <summary>Missions à réussir pour quitter chaque échelon : trois jours de travail au début, quinze à la fin (proposé).</summary>
        static readonly int[] Missions = { 6, 12, 20, 30 };

        static readonly string[] Duties =
        {
            "Tu apprends les gestes du métier.",
            "On te confie seul les cas difficiles.",
            "Tu formes un nouveau.",
            "Tu organises le travail de l'équipe.",
            "Tu diriges, et c'est toi qui décides."
        };

        public static int PercentAt(int level) => Percents[Clamp(level) - 1];

        /// <summary>Missions à réussir avant l'échelon suivant ; 0 tout en haut.</summary>
        public static int MissionsFor(int level) => level >= Job.MaxLevel ? 0 : Missions[Clamp(level) - 1];

        /// <summary>Ce que l'on fait à cet échelon.</summary>
        public static string DutyAt(int level) => Duties[Clamp(level) - 1];

        /// <summary>Le titre de cet échelon, « Chef de quai » ; sans titre, « Échelon 3 ».</summary>
        public static string TitleOf(Job job, int level)
        {
            string[] titles = job.Grades ?? (Titles.TryGetValue(job.Id, out string all) ? all.Split('|') : null);
            return titles != null ? titles[Clamp(level) - 1] : $"Échelon {level}";
        }

        /// <summary>Vrai si l'on y monte par ses missions.</summary>
        public static bool IsEarned(Job job) => !job.IsIllegal && Workplace.Of(job) != null;

        static int Clamp(int level) => level < 1 ? 1 : level > Job.MaxLevel ? Job.MaxLevel : level;

        static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
        {
            ["gardien"] = "Agent stagiaire|Agent de sécurité|Agent instructeur|Chef d'équipe|Responsable de la sécurité",
            ["apprenti"] = "Petit apprenti|Apprenti gbaka|Apprenti confirmé|Responsable de ligne|Patron de ligne",
            ["livreur"] = "Livreur débutant|Livreur confirmé|Livreur formateur|Chef de tournée|Patron de livraison",
            ["coiffure"] = "Shampooing et soins|Coiffure confirmée|Maître d'apprentissage|Responsable du salon|Patron de maison de beauté",
            ["garba"] = "Une table au coin|Garbadrome connu|Garba et apprenti|Chef de trois points|Patron du garba",
            ["caisse"] = "Caisse débutante|Caisse confirmée|Caisse et formation|Chef de caisse|Direction du magasin",
            ["ambulancier"] = "Équipier|Ambulancier|Ambulancier formateur|Chef de bord|Responsable des secours",
            ["etat_civil"] = "Agent de guichet|Officier d'état civil|Agent formateur|Chef de service|Secrétaire général",
            ["comptable"] = "Aide-comptable|Comptable|Comptable principal|Chef comptable|Direction comptable",
            ["controleur"] = "Assistant de gestion|Contrôleur de gestion|Contrôleur principal|Responsable du contrôle|Direction du contrôle",
            ["banque"] = "Analyste junior|Analyste|Analyste principal|Directeur adjoint|Directeur associé",
            ["directeur"] = "Adjoint financier|Directeur financier|Directeur et mentor|Directeur du groupe|Membre du conseil",
            ["soignant"] = "Aide-soignant stagiaire|Aide-soignant|Aide-soignant référent|Chef d'équipe|Cadre de service",
            ["infirmier"] = "Infirmier débutant|Infirmier|Infirmier tuteur|Chef d'équipe|Cadre de santé",
            ["pharmacien"] = "Pharmacien assistant|Pharmacien|Maître de stage|Responsable du comptoir|Pharmacien titulaire",
            ["medecin"] = "Interne|Médecin|Médecin encadrant|Chef de service|Direction médicale",
            ["technicien"] = "Technicien débutant|Technicien|Technicien référent|Responsable technique|Direction technique",
            ["developpeur"] = "Développeur junior|Développeur|Développeur senior|Chef d'équipe|Direction technique",
            ["ingenieur"] = "Ingénieur débutant|Ingénieur|Ingénieur senior|Architecte logiciel|Direction technique",
            ["chercheur"] = "Doctorant invité|Chercheur|Directeur de thèse|Chef de laboratoire|Direction de la recherche",
            ["cybercafe"] = "Aide au cybercafé|Gérant|Gérant formateur|Gérant de deux salles|Patron du réseau",
            ["saisie"] = "Opérateur débutant|Opérateur de saisie|Opérateur référent|Chef de la saisie|Responsable des données",
            ["telephones"] = "Apprenti réparateur|Réparateur|Réparateur formateur|Responsable de l'atelier|Patron d'ateliers",
            ["donnees"] = "Analyste junior|Analyste|Analyste senior|Responsable des chiffres|Direction des données",
            ["chef_projet"] = "Coordinateur|Chef de projet|Chef de projet senior|Responsable des projets|Direction des projets",
            ["reseau"] = "Technicien débutant|Technicien réseau|Technicien référent|Responsable réseau|Direction du réseau",
            ["systeme"] = "Administrateur junior|Administrateur|Administrateur senior|Responsable des systèmes|Direction informatique",
            ["cybersecurite"] = "Analyste sécurité|Expert|Expert senior|Responsable de la défense|Direction de la sécurité",
            ["securite_info"] = "Adjoint sécurité|Directeur sécurité|Directeur et mentor|Directeur du groupe|Membre du conseil",
            ["webdesign"] = "Graphiste débutant|Graphiste|Graphiste senior|Direction artistique|Patron d'agence",
            ["mobile"] = "Développeur junior|Développeur|Développeur senior|Chef d'équipe|Direction technique",
            ["jeux_video"] = "Testeur|Créateur de jeux|Créateur senior|Chef de projet jeu|Direction de la création",
            ["studio"] = "Producteur adjoint|Directeur de studio|Directeur et mentor|Directeur de deux studios|Fondateur",
            ["juriste"] = "Assistant débutant|Assistant juridique|Assistant principal|Responsable juridique|Direction juridique",
            ["clerc"] = "Clerc stagiaire|Clerc|Premier clerc|Responsable de l'étude|Associé de l'étude",
            ["avocat"] = "Avocat stagiaire|Avocat|Maître de stage|Associé|Patron du cabinet",
            ["magistrat"] = "Juge suppléant|Juge|Juge formateur|Président de chambre|Président du tribunal",
            ["animateur"] = "Animateur stagiaire|Animateur|Animateur référent|Responsable des animations|Direction du centre",
            ["enseignant"] = "Professeur stagiaire|Professeur|Professeur tuteur|Responsable de niveau|Conseiller pédagogique",
            ["proviseur"] = "Proviseur adjoint|Proviseur|Proviseur mentor|Proviseur de grand lycée|Inspection",
            ["professeur"] = "Assistant|Maître de conférences|Professeur|Chef de département|Présidence de l'université",
            ["cuisinier"] = "Commis|Cuisinier|Cuisinier formateur|Chef de cuisine|Patron du maquis",
            ["chef"] = "Commis d'hôtel|Chef de partie|Second de cuisine|Chef de cuisine|Chef étoilé",
            ["pecheur"] = "Mousse|Pêcheur|Pêcheur formateur|Patron de pirogue|Président de coopérative",
            ["mareyeur"] = "Petit étal|Mareyeur|Mareyeur et apprenti|Chef de trois étals|Grossiste",
            ["mecanicien"] = "Apprenti mécano|Mécanicien|Mécanicien formateur|Chef d'atelier|Patron du garage",
            ["frigoriste"] = "Apprenti frigoriste|Frigoriste|Frigoriste formateur|Responsable des réparations|Patron d'ateliers",
            ["atelier"] = "Petit atelier|Atelier connu|Atelier école|Chef d'équipe|Patron d'ateliers",
            ["jardinier"] = "Aide-jardinier|Jardinier|Jardinier formateur|Chef jardinier|Paysagiste",
            ["maraicher"] = "Trois planches|Maraîcher|Maraîcher formateur|Chef de culture|Exploitant",
            ["sage_femme"] = "Stagiaire en maternité|Sage-femme|Sage-femme tutrice|Chef d'équipe|Cadre de la maternité",
            ["urgentiste"] = "Interne aux urgences|Urgentiste|Urgentiste encadrant|Chef des urgences|Direction médicale",
            ["chirurgien"] = "Interne en chirurgie|Chirurgien|Chirurgien encadrant|Chef du bloc|Direction médicale",
            ["agent_immo"] = "Négociateur débutant|Agent immobilier|Agent senior|Responsable d'agence|Patron d'agence",
            ["notaire"] = "Notaire stagiaire|Notaire|Notaire et maître de stage|Notaire associé|Patron de l'étude",
            ["architecte"] = "Dessinateur|Architecte|Architecte senior|Chef de projet|Patron du cabinet",
            ["chantier"] = "Chef d'équipe adjoint|Chef d'équipe|Chef formateur|Chef de chantier|Conducteur de travaux",
            ["electricien"] = "Apprenti électricien|Électricien|Électricien formateur|Chef d'équipe|Conducteur de travaux",
            ["telecom"] = "Technicien débutant|Technicien télécom|Technicien référent|Responsable technique|Direction du réseau",
            ["plombier"] = "Apprenti plombier|Plombier|Plombier formateur|Chef d'équipe|Conducteur de travaux",
            ["eboueur"] = "Équipier de collecte|Éboueur|Éboueur formateur|Chef de tournée|Responsable de la propreté",
            ["chef_gare"] = "Aide à la gare|Agent de gare|Agent formateur|Responsable de ligne|Chef de gare",
            ["docker"] = "Docker débutant|Docker|Docker formateur|Chef de quai|Responsable du terminal",
            ["cariste"] = "Cariste débutant|Cariste|Cariste formateur|Chef de quai|Responsable du terminal",
            ["transitaire"] = "Aide-déclarant|Déclarant|Déclarant principal|Responsable des dossiers|Direction d'agence",
            ["journaliste"] = "Pigiste|Journaliste|Grand reporter|Chef de rubrique|Rédaction en chef",
            ["radio"] = "Chroniqueur|Animateur|Animateur vedette|Responsable des programmes|Direction d'antenne",
            ["photographe"] = "Assistant photo|Photographe|Photographe formateur|Chef du service photo|Direction du studio",
            ["dj"] = "DJ de quartier|DJ|DJ formateur|Responsable des soirées|Patron de la nuit",
            ["vulcanisateur"] = "Apprenti|Vulcanisateur|Vulcanisateur formateur|Chef d'atelier|Patron du garage",
            ["couturier"] = "Apprenti couturier|Couturier|Maître couturier|Chef d'atelier|Créateur de mode",
            ["cireur"] = "Cireur débutant|Cireur connu|Cireur formateur|Chef du coin|Patron cordonnier",
            ["menuisier"] = "Apprenti menuisier|Menuisier|Maître menuisier|Chef d'atelier|Patron de l'atelier",
            ["soudeur"] = "Apprenti soudeur|Soudeur|Maître soudeur|Chef d'atelier|Patron de l'atelier",
            ["vendeur_marche"] = "Petit étal|Étal connu|Étal et apprentie|Trois étals|Grossiste",
            ["instituteur"] = "Instituteur stagiaire|Instituteur|Instituteur tuteur|Responsable de niveau|Conseiller pédagogique",
            ["college"] = "Professeur stagiaire|Professeur|Professeur tuteur|Responsable de niveau|Conseiller pédagogique",
            ["moniteur"] = "Moniteur stagiaire|Moniteur|Moniteur formateur|Responsable de l'école|Patron d'auto-écoles",
            ["huissier"] = "Huissier stagiaire|Huissier|Huissier formateur|Responsable de l'étude|Patron de l'étude",
        };
    }
}
