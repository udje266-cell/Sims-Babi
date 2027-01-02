using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    /// <summary>Ce qu'est un métier, et ce que le joueur doit faire pour l'obtenir, le tenir et y gagner plus.</summary>
    public static class JobGuide
    {
        static readonly Dictionary<string, string> About = new Dictionary<string, string>
        {
            { "gardien", "Tu surveilles l'entrée, tu fais des rondes et tu gardes ton calme." },
            { "apprenti", "Tu appelles les passagers, tu encaisses et tu tapes sur la carrosserie pour repartir." },
            { "livreur", "Tu portes repas et colis à moto, à l'heure et sans rien renverser." },
            { "coiffure", "Tu tresses, tu coupes, et tu écoutes toutes les histoires du quartier." },
            { "garba", "Ton propre étal : attiéké, thon frit, et la file de midi à servir vite." },
            { "caisse", "Tu scannes, tu encaisses, et ta caisse doit tomber juste le soir." },
            { Job.PoliceId, "Tu patrouilles, tu règles les disputes et tu arrêtes ceux que l'on recherche." },
            { "ambulancier", "Tu vas chercher les malades et tu les conduis à l'hôpital." },
            { "etat_civil", "Tu établis les actes de naissance et de mariage, et tu orientes le public." },
            { "comptable", "Tu enregistres chaque facture, et les comptes doivent tomber juste." },
            { "controleur", "Tu compares ce qui était prévu et ce qui a été dépensé." },
            { "banque", "Tu montes les gros financements et tu calcules leurs risques." },
            { "directeur", "Tu décides où va l'argent de toute l'entreprise." },
            { "soignant", "Tu accueilles les malades, tu les installes et tu veilles sur eux." },
            { "infirmier", "Tu fais les soins, les pansements et les perfusions." },
            { "pharmacien", "Tu prépares les ordonnances et tu vérifies chaque dose." },
            { "medecin", "Tu examines les malades et tu choisis leur traitement." },
            { "technicien", "Tu remets en marche les ordinateurs des bureaux et des boutiques." },
            { "developpeur", "Tu écris des programmes, puis tu corriges leurs erreurs." },
            { "ingenieur", "Tu conçois de gros logiciels qui doivent tenir la charge." },
            { "chercheur", "Tu entraînes des programmes à apprendre, et tu vérifies ce qu'ils valent." },
            { "cybercafe", "Tu loues des ordinateurs à l'heure, tu imprimes et tu dépannes les clients." },
            { "saisie", "Tu tapes des documents toute la journée, vite et sans faute." },
            { "telephones", "Tu changes les écrans et les batteries, sous une loupe." },
            { "donnees", "Tu fouilles les chiffres d'une entreprise pour l'aider à décider." },
            { "chef_projet", "Tu partages le travail entre les équipes et tu tiens les délais." },
            { "reseau", "Tu tires les câbles et tu relies les bureaux entre eux." },
            { "systeme", "Tu gardes les serveurs en marche, jour et nuit." },
            { "cybersecurite", "Tu cherches les failles avant les pirates, avec l'accord du client." },
            { "securite_info", "Tu protèges toute une entreprise et tu diriges la réponse aux attaques." },
            { "webdesign", "Tu dessines des sites clairs et agréables à lire." },
            { "mobile", "Tu crées les applications que les gens ouvrent tous les jours." },
            { "jeux_video", "Tu inventes des règles, des mondes et des personnages." },
            { "studio", "Tu diriges une équipe de création, du premier dessin à la sortie." },
            { "juriste", "Tu prépares les dossiers et tu relis les contrats." },
            { "clerc", "Tu prépares les actes et tu vérifies chaque papier." },
            { "avocat", "Tu défends ceux que l'on accuse et tu fais baisser leur peine." },
            { "magistrat", "Tu écoutes les deux côtés, puis tu juges." },
            { "animateur", "Tu occupes les enfants après la classe : jeux, chants, devoirs." },
            { "enseignant", "Tu fais cours à une classe entière et tu corriges ses copies." },
            { "proviseur", "Tu diriges un lycée : les professeurs, les élèves et les parents." },
            { "professeur", "Tu donnes des cours en amphi et tu guides les étudiants." },
            { "cuisinier", "Tu tiens les marmites du maquis pendant le coup de feu." },
            { "chef", "Tu composes la carte d'un grand hôtel et tu diriges la cuisine." },
            { "pecheur", "Tu pars en pirogue avant le jour et tu reviens avec la pêche." },
            { "mareyeur", "Tu achètes le poisson au débarcadère et tu le revends en gros." },
            { "mecanicien", "Tu trouves la panne, tu répares et tu remorques s'il le faut." },
            { "frigoriste", "Tu sauves les frigos et les clims après chaque délestage." },
            { "atelier", "Ton propre atelier : on t'apporte tout ce qui est cassé." },
            { "jardinier", "Tu tailles, tu tonds et tu arroses les jardins des villas." },
            { "maraicher", "Tes propres planches de légumes, vendues dès la récolte." },
            { Job.FireId, "Tu éteins les départs de feu et tu dégages les gens coincés." },
            { "sage_femme", "Tu suis les grossesses et tu accompagnes les naissances." },
            { "urgentiste", "Tu décides vite quand chaque minute compte." },
            { "chirurgien", "Tu opères, avec des mains sûres et beaucoup de calme." },
            { "agent_immo", "Tu fais visiter des logements et tu rapproches vendeurs et acheteurs." },
            { "notaire", "Tu rends les ventes et les contrats officiels." },
            { "architecte", "Tu dessines des maisons belles, solides et à leur prix." },
            { "chantier", "Tu diriges les ouvriers et tu surveilles la solidité des murs." },
            { "electricien", "Tu tires les fils et tu mets les tableaux en sécurité." },
            { "telecom", "Tu montes et tu règles les antennes du réseau." },
            { "plombier", "Tu répares les fuites et tu poses douches et lavabos." },
            { "eboueur", "Tu nettoies la commune avant que la ville se réveille." },
            { "chef_gare", "Tu organises les départs des gbakas et tu calmes les files." },
            { "docker", "Tu charges et tu décharges les bateaux du port." },
            { "cariste", "Tu déplaces les palettes au chariot élévateur, sans rien écraser." },
            { "transitaire", "Tu fais passer la douane aux marchandises, papiers en règle." },
            { "journaliste", "Tu enquêtes, tu vérifies, puis tu écris." },
            { "radio", "Tu réveilles la ville au micro, avec le sourire." },
            { "photographe", "Tu photographies mariages, baptêmes et portraits." },
            { "dj", "Tu fais danser la salle et tu sens quand changer de son." },
            { "vulcanisateur", "Tu répares les pneus au bord de la route." },
            { "couturier", "Tu prends les mesures, tu coupes le pagne et tu couds." },
            { "cireur", "Tu fais briller les chaussures des bureaux du Plateau." },
            { "menuisier", "Tu fabriques portes, lits et tables sur mesure." },
            { "soudeur", "Tu assembles portails et grilles, masque sur le visage." },
            { "vendeur_marche", "Tu achètes au petit matin et tu négocies toute la journée." },
            { "instituteur", "Tu apprends aux petits à lire, écrire et compter." },
            { "college", "Tu enseignes ta matière à des classes qui bougent beaucoup." },
            { "moniteur", "Tu apprends aux autres à conduire, un pied sur le deuxième frein." },
            { "huissier", "Tu portes les décisions de justice et tu dresses des constats." },
            { "billets", "Tu vends de faux billets de concert. Tout le monde finit par s'en rendre compte." },
            { "contrefacon", "Tu vends des copies en les faisant passer pour des vraies." },
            { "arnaque", "Tu trompes des gens en ligne. Chaque victime peut porter plainte." },
            { "essence", "Tu revends de l'essence sans autorisation, dans le dos de la police." },
        };

        /// <summary>Le métier en une phrase.</summary>
        public static string Of(Job job) => About.TryGetValue(job.Id, out string text) ? text : "";

        /// <summary>Comment obtenir ce poste ; vide s'il est ouvert à tous.</summary>
        public static string ToGetIt(Job job)
        {
            var needs = new List<string>();
            if (job.Required > Education.Bac)
                needs.Add(job.Field != null ? $"Prépare «\u00A0{Degree.Of(job.Required).Name}, {job.Field.Name}\u00A0» dans Études et réponds juste aux questions des cours."
                    : $"Obtiens un diplôme de niveau {Degree.Of(job.Required).Name}, dans la filière de ton choix.");
            if (job.Craft != null) needs.Add($"Monte en {Skills.NameOf(job.Craft.Value).ToLowerInvariant()} jusqu'au niveau {job.CraftLevel}, en pratiquant.");
            if (job.NeedsLicence) needs.Add("Passe le permis, dans la rue.");
            if (job.ExamFee > 0) needs.Add($"Passe le concours, {Francs.Of(job.ExamFee)} l'essai, un par jour. Un diplôme augmente tes chances.");
            if (job.Investment > 0) needs.Add($"Garde {Francs.Of(job.Investment)} pour ta mise de départ.");
            if (job.NeedsCleanRecord) needs.Add("Il faut un casier vide.");
            return string.Join(" ", needs);
        }

        /// <summary>Ce qu'il faut faire, dans l'ordre.</summary>
        /// <param name="hasJob">Il a déjà ce poste : on ne redit pas comment l'obtenir.</param>
        /// <param name="duty">Le service que ce métier permet dans cette ville (voir Duty.In).</param>
        public static List<string> Steps(Job job, bool hasJob, DutyKind duty)
        {
            var steps = new List<string>();
            string way = hasJob ? "" : ToGetIt(job);
            if (way.Length > 0) steps.Add(way);
            steps.Add($"Ton personnage part seul au travail, pour {job.StartHour}\u00A0h, cinq jours sur sept. Ta paie tombe toute seule{(job.PaidDaily ? " chaque soir" : "")}. Garde de l'énergie et l'argent du trajet.");

            Workplace place = Workplace.Of(job);
            if (place != null)
                steps.Add($"Pour gagner plus, touche «\u00A0Me voir\u00A0» pendant ses heures : tu le rejoins {place.At}. Suis le trait au sol : {Tasks(job)}. Deux missions par jour, et chaque étape ajoute {Workplace.BonusPerTask} % à ta journée. Quitte ton poste quand tu veux : ta journée et tes primes sont payées tout de suite.");
            if (duty != DutyKind.None)
                steps.Add($"Dans la rue, touche «\u00A0Prendre mon service\u00A0», puis «\u00A0J'y vais\u00A0» quand un appel arrive. {OnCall(duty)} Bien fait : {Francs.Of(Duty.Bonus)} de prime, {Duty.MaxPaidPerDay} fois par jour.");
            if (job.Id == "livreur") steps.Add("Avec ta propre moto, mets-toi aussi en ligne sur UriDeliver : chaque livraison s'ajoute à ta paie.");
            else if (job.Id == "apprenti") steps.Add("Avec le permis, tu peux louer un gbaka et faire la ligne toi-même : la recette est pour toi.");
            else if (place == null && duty == DutyKind.None && !job.IsIllegal)
                steps.Add("Rien à faire sur place : il travaille seul. S'il part heureux, sa journée rapporte 10 % de plus. Soigne ses besoins avant le départ.");

            if (job.IsIllegal) steps.Add("Tu es payé en liquide, et chaque journée laisse des indices. Repéré, tu risques la prison, et tout ton liquide avec. La Vague refuse les gros dépôts de cet argent.");
            else steps.Add($"Pour monter, réussis tes missions toi-même : {Promotion.MissionsFor(1)} pour passer «\u00A0{Promotion.TitleOf(job, 2)}\u00A0», et jusqu'à «\u00A0{Promotion.TitleOf(job, Job.MaxLevel)}\u00A0». À chaque échelon, ton travail change et ton salaire monte, jusqu'au double." + (job.Craft != null ? $" Tu progresses aussi en {Skills.NameOf(job.Craft.Value).ToLowerInvariant()}." : ""));
            return steps;
        }

        static string Tasks(Job job)
        {
            string[] names = WorkMission.ForJob(job).Where(mission => mission.Grade == 1).SelectMany(mission => mission.Steps).Select(step => step.Task.Name).Distinct().Take(3).Select(name => char.ToLowerInvariant(name[0]) + name.Substring(1)).ToArray();
            return string.Join(", ", names);
        }

        static string OnCall(DutyKind duty)
        {
            switch (duty)
            {
                case DutyKind.Police: return "Suis le trajet, parle aux gens et choisis la bonne réponse. Tu peux aussi contrôler et arrêter les joueurs recherchés.";
                case DutyKind.Health: return "Suis le trajet, examine le malade, puis choisis le bon soin ou emmène-le à l'hôpital.";
                case DutyKind.Repair: return "Suis le trajet, examine la voiture, puis choisis la bonne réparation ou remorque-la.";
                case DutyKind.Law: return "Va à l'accueil d'un commissariat, lis le dossier, puis choisis comment plaider.";
                default: return "Suis le trajet, regarde ce qui se passe, puis choisis la bonne façon d'agir.";
            }
        }
    }
}
