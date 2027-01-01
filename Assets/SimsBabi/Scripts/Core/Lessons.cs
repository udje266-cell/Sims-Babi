using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Une question de cours. La bonne réponse est la première ; l'écran les mélange.</summary>
    public sealed class LessonQuestion
    {
        public readonly string Text;
        readonly string[] answers;

        LessonQuestion(string line)
        {
            string[] parts = line.Split('|');
            Text = parts[0];
            answers = new[] { parts[1], parts[2], parts[3] };
        }

        public const int Choices = 3;

        /// <param name="shuffle">Décalage propre à chaque question d'un cours.</param>
        public string Answer(int choice, int shuffle) => answers[(choice + shuffle) % Choices];
        public static bool IsRight(int choice, int shuffle) => (choice + shuffle) % Choices == 0;

        /// <summary>Le rang de la bonne réponse à l'écran.</summary>
        public static int RightChoice(int shuffle) => (Choices - shuffle % Choices) % Choices;

        /// <summary>Les questions d'une filière pour un diplôme, de la plus facile à la plus dure.</summary>
        public static IReadOnlyList<LessonQuestion> For(StudyField field, Education level) => All[field.Index][(int)level - 1];

        static LessonQuestion[][] Field(params string[] levels)
        {
            var field = new LessonQuestion[levels.Length][];
            for (int i = 0; i < levels.Length; i++)
                field[i] = Array.ConvertAll(levels[i].Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries), line => new LessonQuestion(line.Trim()));
            return field;
        }

        // Une ligne par question : la question, la bonne réponse, puis deux mauvaises. Dans l'ordre de StudyField.All, du BTS au doctorat.
        static readonly LessonQuestion[][][] All =
        {
            // Finance.
            Field(
@"Une recette, c'est…|L'argent qui entre|L'argent qui sort|L'argent que l'on doit
Tu vends 10 000 F ce que tu as payé 7 000 F. Ta marge ?|3 000 F|7 000 F|17 000 F
À quoi sert une facture ?|À prouver une vente|À demander un prêt|À payer un salaire
Que montre le bilan d'une entreprise ?|Ce qu'elle possède et ce qu'elle doit|Ses clients fidèles|Ses horaires d'ouverture
10 % de 250 000 F, cela fait…|25 000 F|2 500 F|12 500 F
Le loyer d'une boutique est une charge…|Fixe|Variable|Exceptionnelle
Le taux normal de la TVA en Côte d'Ivoire ?|18 %|10 %|25 %
Prix hors taxe : 100 000 F. Prix avec 18 % de TVA ?|118 000 F|108 000 F|180 000 F
En partie double, chaque opération s'écrit…|Au débit et au crédit|Deux fois au crédit|Dans deux banques
Un achat payé dans 60 jours s'inscrit en…|Dette fournisseur|Créance client|Produit financier",
@"Le bénéfice, c'est…|Les produits moins les charges|Les ventes plus les stocks|L'argent en caisse
L'amortissement sert à…|Répartir l'usure d'un bien sur sa durée|Baisser le prix de vente|Rembourser un client
Machine à 5 000 000 F, amortie sur 5 ans. Par an ?|1 000 000 F|500 000 F|2 500 000 F
Le seuil de rentabilité, c'est le niveau de ventes où…|Le résultat est nul|Le stock est vide|L'impôt est payé
Charges fixes 600 000 F, marge par article 2 000 F. Il faut vendre…|300 articles|120 articles|1 200 articles
Le fonds de roulement finance surtout…|Le besoin de tous les jours|Les vacances du patron|La publicité seule
Une entreprise qui gagne de l'argent peut-elle manquer de trésorerie ?|Oui, si les clients paient tard|Non, jamais|Seulement la première année
Un écart budgétaire défavorable sur un coût veut dire…|On a dépensé plus que prévu|On a trop vendu|Le budget est respecté
Le coût variable total augmente avec…|Les quantités produites|L'âge de l'entreprise|Le nombre de banques
Stock de départ 40, achats 100, stock final 30. Consommé ?|110|130|170",
@"La valeur actuelle nette d'un projet est positive. Il…|Crée de la valeur|Perd de l'argent|Est illégal
100 000 F placés à 10 % par an, intérêts composés. Dans 2 ans ?|121 000 F|120 000 F|110 000 F
Le taux de rentabilité interne est le taux qui rend la VAN…|Nulle|Maximale|Égale au capital
Quand les taux du marché montent, une obligation déjà émise…|Perd de la valeur|Prend de la valeur|Ne bouge jamais
Diversifier un portefeuille réduit surtout…|Le risque propre à chaque titre|Tout le risque du marché|Les impôts
L'effet de levier, c'est utiliser…|La dette pour augmenter la rentabilité|Un stock plus grand|Un prix plus bas
Un bêta de 1,5 indique une action…|Plus agitée que le marché|Sans aucun risque|Moins chère que les autres
Le coût moyen pondéré du capital mélange…|Coût des fonds propres et de la dette|Loyer et salaires|Prix d'achat et de vente
L'EBE mesure la richesse créée avant…|Amortissements, intérêts et impôts|Les ventes|Les achats
Dans un rachat avec endettement, la dette se rembourse avec…|Les flux de la société achetée|Le salaire du vendeur|Une subvention",
@"Le MEDAF relie la rentabilité attendue d'un titre à…|Son risque de marché|Son prix d'hier|La taille du dividende
Selon Modigliani et Miller, sans impôt, la dette…|Ne change pas la valeur|Double la valeur|Annule la valeur
Avec l'impôt, l'avantage de la dette vient…|De l'économie d'impôt|D'un taux toujours nul|De la hausse des ventes
Un marché efficient au sens semi-fort reflète…|Toute l'information publique|Les seuls prix passés|Les secrets des dirigeants
Le conflit d'agence oppose souvent…|Actionnaires et dirigeants|Deux clients|Banque et facteur
La duration d'une obligation mesure…|Sa sensibilité aux taux|Son année de création|Le nombre d'acheteurs
Une option d'achat donne…|Le droit d'acheter, sans obligation|L'obligation d'acheter|Le droit de vote
Si la volatilité monte, le prix d'une option…|Monte|Baisse|Reste fixe
La valeur en risque à 99 % sur un jour est la perte…|Dépassée environ un jour sur cent|Certaine chaque jour|Impossible à dépasser
Dans Black et Scholes, quelle donnée ne s'observe pas directement ?|La volatilité|Le prix d'exercice|L'échéance"),

            // Santé.
            Field(
@"Avant de toucher un malade, on commence par…|Se laver les mains|Prendre sa photo|Ouvrir son dossier
La température normale du corps est d'environ…|37 °C|34 °C|40 °C
Le paludisme se transmet par…|Un moustique|L'air|Une poignée de main
Contre le paludisme, la nuit, on dort sous…|Une moustiquaire imprégnée|Un drap épais|Un ventilateur éteint
Quel organe pompe le sang ?|Le cœur|Le foie|Le rein
Un enfant a une forte diarrhée. Le premier risque ?|La déshydratation|La toux|La myopie
Une personne saigne beaucoup du bras. D'abord…|Appuyer sur la plaie|Lui donner à manger|La faire marcher
Combien de compressions par minute dans un massage cardiaque ?|100 à 120|40 à 60|180 à 200
Une victime inconsciente qui respire se place…|Sur le côté|Assise|Debout contre un mur
Une brûlure récente se passe sous l'eau…|Tempère, plusieurs minutes|Glacée, avec des glaçons|Bouillante",
@"Une tension de 12/8 correspond à…|120/80 mmHg|12/8 battements|1,2/0,8 litre
Un pouls normal d'adulte au repos ?|60 à 100 par minute|20 à 40 par minute|130 à 160 par minute
L'insuline fait…|Baisser le sucre dans le sang|Monter la tension|Coaguler le sang
Un malade diabétique sue, tremble et a faim. On pense à…|Une hypoglycémie|Une fracture|Une allergie au soleil
Quelle voie agit le plus vite ?|Intraveineuse|Orale|Cutanée
Dose prescrite : 500 mg. Comprimés de 250 mg. On donne…|2 comprimés|1 comprimé|4 comprimés
1 litre à perfuser en 8 heures. Débit ?|125 ml/h|80 ml/h|250 ml/h
Le groupe sanguin donneur universel de globules rouges ?|O négatif|AB positif|A positif
Une escarre vient surtout…|D'un appui prolongé|D'un microbe de l'air|D'un excès de sommeil
Quel signe doit alerter pendant une transfusion ?|Frissons et fièvre|Une légère faim|Un bâillement",
@"Un antibiotique agit contre…|Les bactéries|Les virus|Toutes les fièvres
Arrêter trop tôt un antibiotique favorise…|La résistance des bactéries|La perte de poids|L'anémie
La demi-vie d'un médicament est le temps pour…|Éliminer la moitié de sa quantité|Le fabriquer|Qu'il fasse effet
Quel organe transforme la plupart des médicaments ?|Le foie|La rate|Le poumon
Le surdosage de paracétamol abîme surtout…|Le foie|Les yeux|Les os
Les anti-inflammatoires sont déconseillés en cas de…|Ulcère de l'estomac|Rhume léger|Mal de tête
Un générique contient…|Le même principe actif|Une dose toujours plus faible|Seulement des plantes
Les combinaisons à base d'artémisinine soignent…|Le paludisme simple|Le diabète|L'asthme
Après 5 demi-vies, il reste d'un médicament environ…|3 %|25 %|50 %
Un inhibiteur enzymatique ajouté au traitement peut…|Augmenter la dose dans le sang|Annuler toute allergie|Changer le groupe sanguin",
@"Douleur dans la poitrine qui serre et gagne le bras gauche. On cherche…|Un infarctus|Une appendicite|Une otite
Douleur en bas à droite du ventre, fièvre. On pense à…|Une appendicite|Une angine|Une sciatique
Bouche déviée et bras faible d'un coup. Il faut…|Agir en urgence, c'est peut-être un AVC|Attendre demain|Masser le bras
Un test très sensible, quand il est négatif, aide à…|Écarter la maladie|Confirmer la maladie|Choisir la dose
Un test très spécifique, quand il est positif, aide à…|Confirmer la maladie|Écarter la maladie|Mesurer la fièvre
Dans un essai en double aveugle, qui ignore le traitement reçu ?|Le patient et le soignant|Le patient seul|Personne
Premier geste devant un choc anaphylactique ?|Adrénaline intramusculaire|Un antibiotique|Un scanner
Une maladie rare et un test positif : le risque de faux positif est…|Élevé|Nul|Toujours de 1 %
Quel examen confirme un paludisme ?|Goutte épaisse et frottis|Une radio du poumon|Un électrocardiogramme
Une valeur p de 0,03 signifie…|Un résultat peu probable si l'effet était nul|97 % de malades guéris|Un effet forcément important"),

            // Informatique.
            Field(
@"Quel composant est le cerveau de l'ordinateur ?|Le processeur|L'écran|Le clavier
La mémoire vive s'efface quand…|On éteint la machine|On ouvre une fenêtre|On tape au clavier
Un ordinateur ne s'allume pas. On vérifie d'abord…|L'alimentation|L'antivirus|Le fond d'écran
1 Go fait environ…|1 000 Mo|10 Mo|1 000 000 Go
Quel mot de passe est le plus solide ?|Une longue phrase unique|123456|Ton prénom
Un courriel inconnu réclame ton mot de passe. C'est…|De l'hameçonnage|Une mise à jour|Un concours
Pour ne pas perdre ses fichiers, on fait…|Des sauvegardes|Des captures d'écran|Un redémarrage
Un disque SSD est, face à un disque dur…|Plus rapide|Plus lent|Plus bruyant
Le système d'exploitation sert à…|Gérer le matériel et les logiciels|Dessiner des logos|Refroidir la machine
En binaire, 101 vaut…|5|3|101",
@"Une variable sert à…|Garder une valeur|Allumer l'écran|Relier deux ordinateurs
Une boucle permet de…|Répéter des instructions|Effacer un fichier|Dessiner un cercle
Le premier indice d'un tableau, en C# ou en Java ?|0|1|-1
Que vaut 17 modulo 5 ?|2|3|12
Git sert à…|Suivre les versions du code|Accélérer internet|Créer des images
En SQL, on lit des données avec…|SELECT|DELETE|INSERT
Une fonction qui s'appelle elle-même est…|Récursive|Publique|Vide
Une boucle de 1 à n dans une autre de 1 à n. Combien de tours ?|n × n|2 × n|n + 1
Une clé primaire doit être…|Unique|Secrète|Très longue
Dans une pile, on retire d'abord…|Le dernier ajouté|Le premier ajouté|Le plus petit",
@"Une recherche dichotomique demande un tableau…|Trié|Vide|De texte
Sa complexité est de…|O(log n)|O(n²)|O(n!)
Un test unitaire vérifie…|Une petite partie du code|L'avis des clients|La vitesse du réseau
L'injection SQL se bloque avec…|Des requêtes préparées|Un écran plus grand|Un nom de table secret
Accéder à une clé dans une table de hachage prend en moyenne…|O(1)|O(n)|O(n²)
Deux fils d'exécution attendent chacun l'autre. C'est…|Un interblocage|Une fuite de mémoire|Une récursion
L'intégration continue consiste à…|Compiler et tester à chaque changement|Travailler la nuit|Livrer une fois par an
Le principe de responsabilité unique dit qu'une classe…|N'a qu'une raison de changer|N'a qu'une méthode|N'a qu'un auteur
Le tri fusion est, dans le pire des cas, en…|O(n log n)|O(n²)|O(log n)
Un index de base de données accélère les lectures et…|Ralentit un peu les écritures|Supprime les doublons seul|Chiffre les données",
@"Un modèle parfait à l'entraînement et mauvais ailleurs souffre de…|Surapprentissage|Sous-alimentation|Compression
On garde un jeu de test pour…|Mesurer sur des données jamais vues|Entraîner plus vite|Gagner de la place
La descente de gradient cherche à…|Réduire l'erreur|Trier les données|Augmenter les couches
La rétropropagation calcule les gradients avec…|La règle de dérivation en chaîne|Un tirage au sort|Un tri fusion
Classe rare à 1 %. Un modèle qui dit toujours non a une exactitude de…|99 %|1 %|50 %
Le rappel mesure la part…|Des vrais cas retrouvés|Des alertes justes|Des données effacées
La régularisation L2 pénalise…|Les grands poids|Les petites images|Les données récentes
Dans un transformeur, l'attention permet de…|Peser l'importance de chaque mot|Refroidir le processeur|Compresser le disque
Un problème NP-complet : on sait, en temps polynomial…|Vérifier une solution|Toujours le résoudre|Ne rien faire du tout
Un biais dans les données d'entraînement…|Se retrouve dans les décisions du modèle|Disparaît tout seul|Accélère les calculs"),

            // Droit.
            Field(
@"Un contrat demande d'abord…|L'accord des parties|Un tampon bleu|Un témoin célèbre
En Côte d'Ivoire, on est majeur à…|18 ans|16 ans|25 ans
Tant qu'il n'est pas jugé, un accusé est…|Présumé innocent|Déjà coupable|Forcément libre
Qui rend un jugement ?|Le juge|Le greffier|Le témoin
Qui défend l'accusé ?|L'avocat|Le procureur|L'huissier
Pour prouver un prêt entre amis, le mieux est…|Un écrit signé|Une promesse orale|Un souvenir
La loi est votée par…|Le Parlement|La police|Le tribunal
Le loyer se paie parce que…|Le bail y oblige|Le voisin le demande|La mairie le conseille
La règle la plus haute du pays est dans…|La Constitution|Un décret|Un arrêté municipal
Qui notifie officiellement un jugement à quelqu'un ?|Le commissaire de justice|Le notaire|Le maire",
@"Le droit civil règle surtout…|Les rapports entre personnes|Les crimes|Les élections
Un crime est, face à un délit…|Plus grave|Moins grave|La même chose
Un vice du consentement ?|L'erreur, le dol ou la violence|Le retard|La pauvreté
Faire appel, c'est demander…|Un nouvel examen de l'affaire|Une grâce|Un remboursement
La vente d'un terrain passe devant…|Un notaire|Un policier|Un agent de voyage
La prescription, c'est…|La perte d'un droit d'agir avec le temps|Une ordonnance du juge|Une amende
Un contrat conclu sous la menace peut être…|Annulé|Doublé|Prolongé d'office
Une hypothèque garantit une dette par…|Un immeuble|Un salaire|Un bijou
Non bis in idem veut dire qu'on ne peut être…|Jugé deux fois pour les mêmes faits|Témoin et voisin|Avocat dans deux villes
Qui doit prouver, en principe ?|Celui qui réclame|Le juge|Celui qui se tait",
@"L'OHADA harmonise le droit…|Des affaires|De la famille|Du sport
La cour commune de l'OHADA siège à…|Abidjan|Paris|New York
Dans une SARL, les associés perdent au plus…|Leurs apports|Tous leurs biens|Leur nationalité
Le secret professionnel de l'avocat couvre…|Ce que son client lui confie|Le prix des livres|Les audiences publiques
Le principe du contradictoire veut que chaque partie…|Puisse discuter les preuves de l'autre|Parle en même temps|Change d'avocat
Une clause abusive est…|Réputée non écrite|Toujours valable|Payée double
Le capital minimum d'une SA classique dans l'OHADA ?|10 millions F|100 000 F|1 milliard F
La force majeure est un événement…|Imprévisible et irrésistible|Coûteux|Prévu au contrat
La Cour de cassation juge…|L'application du droit|À nouveau tous les faits|Les seuls mineurs
La responsabilité civile demande une faute, un dommage et…|Un lien de causalité|Un contrat écrit|Une plainte pénale",
@"Un juge lié à l'une des parties doit…|Se récuser|Juger plus vite|Doubler la peine
Une loi pénale plus douce s'applique…|Aux faits passés pas encore jugés|Seulement dans dix ans|Jamais
« Nulla poena sine lege » signifie…|Pas de peine sans loi|La loi est dure|Le doute condamne
Le doute, au procès pénal, profite…|À l'accusé|Au procureur|À la victime
La proportionnalité d'une peine se juge selon…|La gravité et la personne|La foule présente|L'heure de l'audience
Le contrôle de constitutionnalité vérifie qu'une loi…|Respecte la Constitution|Coûte peu|Plaît au public
Un jugement sans motifs est…|Exposé à la cassation|Définitif|Plus fort
L'autorité de la chose jugée empêche de…|Rejuger la même affaire|Publier la décision|Payer l'amende
Un traité ratifié et publié a une autorité…|Supérieure à la loi|Inférieure à un décret|Nulle
Une opinion de la doctrine lie-t-elle le juge ?|Non, elle l'éclaire|Oui, toujours|Oui, si elle est récente"),

            // Enseignement.
            Field(
@"Pour apprendre le nom des élèves, on peut…|Faire un plan de classe|Les numéroter|Attendre la fin de l'année
Un enfant n'a pas compris. On…|Explique autrement|Le punit|Passe à la suite
Une consigne claire est…|Courte et précise|Longue et savante|Écrite tout petit
La récréation sert à…|Se dépenser et mieux se concentrer|Gagner du temps|Corriger les copies
Deux élèves se disputent. D'abord…|Les séparer et les écouter|Punir toute la classe|Ne rien faire
Pour intéresser des petits, rien ne vaut…|Manipuler et jouer|Une heure de dictée|Le silence complet
Une évaluation au début d'une leçon sert à…|Voir ce que l'on sait déjà|Classer pour l'année|Mettre une punition
Un élève lit de très près et plisse les yeux. On pense à…|Un problème de vue|De la paresse|Une allergie
Féliciter un effort précis…|Encourage à continuer|Rend paresseux|Ne sert à rien
Réviser un peu chaque jour vaut…|Mieux que tout la veille|Moins qu'une nuit blanche|Autant que rien",
@"Un bon objectif de leçon commence par…|Un verbe d'action|Une date|Le nom du directeur
La pédagogie différenciée, c'est…|Adapter l'aide à chaque élève|Trier les élèves par taille|Donner la même fiche à tous
Une évaluation formative sert à…|Aider pendant l'apprentissage|Donner le diplôme|Noter le professeur
Une erreur d'élève est surtout…|Une information sur ce qu'il comprend|Une faute à cacher|Un manque de respect
Pour qu'une classe bavarde se calme…|On fixe des règles et on s'y tient|On crie plus fort|On quitte la salle
Une question ouverte…|Demande de développer|Se répond par oui ou non|N'a pas de réponse
Un barème sert à noter…|De façon égale pour tous|Plus vite seulement|Selon l'humeur
Piaget a surtout étudié…|Le développement de l'enfant|Les volcans|La monnaie
Faire expliquer un élève à un autre…|Aide les deux|N'aide que le premier|Fait perdre du temps
Le meilleur moment pour revoir une notion ?|Plusieurs fois, espacées|Une seule fois|Jamais après l'examen",
@"La zone proximale de développement vient de…|Vygotski|Newton|Darwin
Elle désigne ce que l'élève réussit…|Avec un peu d'aide|Sans jamais essayer|Depuis longtemps
Un projet d'établissement se construit avec…|Toute l'équipe et les familles|Le directeur seul|Un inspecteur seul
Le taux de réussite baisse. Un chef d'établissement commence par…|Chercher les causes|Changer tous les professeurs|Baisser le niveau
Le décrochage scolaire se prévient surtout en…|Repérant tôt les absences|Fermant le portail|Supprimant les notes
La taxonomie de Bloom classe…|Les niveaux d'apprentissage|Les plantes|Les diplômes
Dans cette taxonomie, « analyser » est, face à « mémoriser »…|Plus exigeant|Plus simple|Identique
Un conflit entre un parent et un professeur se règle…|En les recevant calmement|Par téléphone, en criant|En public
L'effet Pygmalion montre que…|Les attentes du maître influencent l'élève|Les statues parlent|La note ne compte pas
Une évaluation est fidèle si…|Deux correcteurs donnent la même note|Elle est longue|Tout le monde réussit",
@"Une source primaire en recherche est…|Un document d'origine|Un résumé de manuel|Une encyclopédie
Citer ses sources permet…|De vérifier et d'éviter le plagiat|D'allonger le texte|De cacher ses doutes
Une hypothèse scientifique doit pouvoir être…|Réfutée|Votée|Gardée secrète
Corrélation veut-elle dire cause ?|Non|Oui, toujours|Oui, au-delà de 50 %
L'évaluation par les pairs, c'est…|Une relecture par d'autres chercheurs|Une note des étudiants|Un vote du public
Un échantillon représentatif doit…|Ressembler à la population étudiée|Compter mille personnes|Être fait d'amis
La charge cognitive augmente quand…|Trop d'informations arrivent ensemble|La salle est vide|On fait une pause
Se tester soi-même, face à relire, mémorise…|Mieux|Moins bien|Pareil
Dans une étude, le groupe témoin…|Ne reçoit pas ce que l'on teste|Raconte l'expérience|Choisit les résultats
Une taille d'effet mesure…|L'ampleur d'une différence|Le nombre de pages|L'âge moyen"),

            // Réseaux et cybersécurité.
            Field(
@"Le wifi relie les appareils…|Sans fil|Par un câble|Par l'écran
La box d'une maison sert surtout de…|Routeur|Imprimante|Disque dur
Une adresse IP sert à…|Repérer un appareil sur le réseau|Payer internet|Choisir une langue
Plus d'internet à la maison. On commence par…|Vérifier la box et les câbles|Changer d'ordinateur|Effacer ses fichiers
Un mot de passe wifi protège contre…|Les intrus sur le réseau|Les coupures de courant|La pluie
La fibre transporte l'information avec…|De la lumière|De l'eau|Du son
Un commutateur (switch) relie…|Les machines d'un réseau local|Deux pays|Des haut-parleurs
Le débit s'exprime en…|Mbit/s|Kilogrammes|Pixels
Quel câble porte une prise RJ45 ?|Ethernet|HDMI|USB
La commande ping sert à…|Voir si une machine répond|Effacer un disque|Changer un mot de passe",
@"Le DNS traduit…|Un nom de site en adresse IP|Du français en anglais|Une image en texte
Le DHCP distribue…|Des adresses IP|Des mots de passe|Des mises à jour
Le modèle OSI compte…|7 couches|3 couches|12 couches
Quel port est celui du HTTPS ?|443|21|8
TCP, face à UDP…|Vérifie que tout est arrivé|Ne vérifie rien|Marche sans réseau
192.168.1.10 est une adresse…|Privée|Publique|De courriel
Un masque /24 laisse combien d'adresses utilisables ?|254|24|1 000
SSH permet de…|Se connecter à distance, chiffré|Imprimer en couleur|Regarder la télé
Un VLAN sert à…|Séparer des réseaux sur le même matériel|Doubler le débit|Remplacer la fibre
Une sauvegarde 3-2-1, c'est 3 copies, 2 supports et…|1 copie ailleurs|1 mot de passe|1 seul disque",
@"Un pare-feu sert à…|Filtrer ce qui entre et sort|Éteindre un incendie|Refroidir un serveur
La double authentification demande…|Deux preuves différentes|Deux fois le même code|Deux ordinateurs
Un rançongiciel…|Chiffre tes fichiers et réclame de l'argent|Accélère la machine|Efface la publicité
Un test d'intrusion se fait…|Avec l'accord écrit du propriétaire|En secret|Sans aucune règle
Le chiffrement asymétrique utilise…|Une clé publique et une clé privée|Une seule clé partagée|Aucune clé
Un mot de passe se garde en base…|Haché, avec un sel|En clair|Dans un tableur
Le principe du moindre privilège donne…|Les seuls droits nécessaires|Tous les droits au chef|Aucun droit
Une attaque par déni de service vise à…|Rendre un service indisponible|Copier un logo|Réparer un site
Une faille zero-day est…|Sans correctif connu|Déjà corrigée|Sans danger
Un certificat TLS prouve surtout…|L'identité du site|La vitesse du site|L'âge du site",
@"Après une intrusion, la première étape est de…|Contenir l'incident|Tout effacer au hasard|Annoncer un coupable
Le modèle « zero trust » part du principe que…|Rien n'est sûr par défaut|Le réseau interne est sûr|Les mots de passe suffisent
Confidentialité, intégrité et…|Disponibilité|Popularité|Rapidité
Un risque s'évalue par sa probabilité et…|Son impact|Sa couleur|Son auteur
Un SOC est une équipe qui…|Surveille et réagit aux alertes|Vend des ordinateurs|Écrit la publicité
L'échange de Diffie-Hellman permet de…|Convenir d'un secret sur un canal public|Compresser un fichier|Deviner un mot de passe
Un ordinateur quantique menace surtout…|RSA et les courbes elliptiques|Les sauvegardes papier|Le hachage de fichiers
Un plan de reprise fixe un RTO, c'est…|Le temps maximal d'arrêt accepté|Le prix du serveur|Le nombre d'employés
Le RPO, lui, mesure…|Les données que l'on accepte de perdre|La vitesse du réseau|La taille de l'équipe
Un pot de miel (honeypot) sert à…|Attirer et étudier les attaquants|Stocker des mots de passe|Accélérer le DNS"),

            // Création numérique.
            Field(
@"Pour un texte lisible, il faut surtout…|Un bon contraste avec le fond|Dix polices différentes|Des lettres minuscules partout
Rouge, vert et bleu servent à fabriquer les couleurs…|D'un écran|D'une peinture à l'huile|D'un tissu
Une image agrandie sans perte est…|Vectorielle|En pixels|Floue
Le HTML décrit…|La structure d'une page|Le son d'une page|La facture du site
Le CSS change…|L'apparence de la page|Le nom du site|La vitesse du réseau
Un fond transparent se garde en…|PNG|JPEG|MP3
Sur téléphone, un bouton doit être…|Assez grand pour le doigt|Tout petit|Caché
Une maquette sert à…|Montrer l'écran avant de coder|Payer le client|Protéger le code
Trop de texte sur une page…|Fait fuir le lecteur|Rassure toujours|Accélère le site
En CSS, « #000000 » est…|Le noir|Le blanc|Le rouge",
@"Une application « responsive »…|S'adapte à la taille de l'écran|Répond au téléphone|Marche sans batterie
JavaScript sert surtout à…|Rendre la page interactive|Imprimer la page|Choisir le papier
Une API permet à deux logiciels de…|Se parler|Se copier|S'effacer
Le JSON est un format de…|Données|Musique|Vidéo
Une application garde un achat hors connexion. Au retour du réseau, elle…|Le synchronise|L'oublie|Le paie deux fois
Le code 404 signifie…|Page introuvable|Tout va bien|Paiement refusé
Pour économiser la batterie, on évite…|Les tâches de fond inutiles|Les boutons|Le texte
Un test utilisateur consiste à…|Regarder quelqu'un se servir de l'application|Relire le code|Compter les pages
Un appel réseau se fait hors du fil principal pour…|Ne pas figer l'écran|Changer la couleur|Gagner des étoiles
Une requête PUT répétée doit donner…|Le même résultat|Deux commandes|Une erreur 500",
@"À 30 images par seconde, chaque image dispose de…|33 millisecondes|3 millisecondes|300 millisecondes
Un « sprite » est…|Une image 2D du jeu|Un joueur en ligne|Un serveur
La boucle de jeu répète…|Lire les commandes, calculer, afficher|Vendre, livrer, encaisser|Dormir et sauver
Multiplier par le temps écoulé entre deux images rend le mouvement…|Égal sur toutes les machines|Plus joli|Aléatoire
Un appel de dessin (draw call) demande…|À la carte graphique d'afficher|Au joueur de dessiner|Au serveur de sauver
Dans un jeu en ligne, l'argent des joueurs se vérifie…|Sur le serveur|Sur le téléphone|Dans le logo
Un niveau de détail (LOD) sert à…|Simplifier ce qui est loin|Monter la difficulté|Traduire le jeu
Le « game design » décide surtout…|Des règles et du plaisir de jeu|De la boîte|Du salaire des testeurs
Une réserve d'objets (pooling) évite…|De créer et détruire sans cesse|De sauver la partie|D'avoir des ennemis
Un quaternion sert à représenter…|Une rotation|Une couleur|Un score",
@"Le premier risque d'un petit studio est…|Un projet trop grand pour l'équipe|Un logo trop simple|Trop de testeurs
Un prototype sert à…|Vérifier vite si l'idée est amusante|Vendre le jeu fini|Remplacer les tests
La rétention à 7 jours mesure…|Les joueurs revenus après une semaine|Le temps de chargement|Les jours de congé
Une musique trouvée en ligne s'utilise si…|Sa licence le permet|Elle est courte|Personne ne regarde
Un test A/B compare…|Deux versions auprès de vrais utilisateurs|Deux employés|Deux années
La valeur vie d'un client doit rester, face à son coût d'acquisition…|Plus grande|Plus petite|Égale à zéro
La dette technique, c'est…|Le travail remis à plus tard dans le code|Un prêt de la banque|Une facture d'écran
Un chemin critique de planning est…|La suite de tâches sans aucune marge|La tâche la plus drôle|Le trajet du bureau
Une licence copyleft oblige souvent à…|Partager les modifications sous la même licence|Payer l'auteur chaque mois|Cacher le code
Un cycle de production finit souvent par une phase où l'on n'ajoute plus rien, dite…|Gel des fonctionnalités|Brouillon|Préproduction"),
        };
    }

    /// <summary>
    /// Les questions d'un cours, comme à l'examen du permis. Le cours, ce sont elles : personne ne part à l'université, et il compte dès la dernière bonne réponse. Plus le diplôme et le cours avancent, plus elles sont dures.
    /// Un cours raté ne compte pas : il se refait. Le serveur choisit les questions et juge les réponses.
    /// </summary>
    public sealed class LessonQuiz
    {
        public const int MaxMistakes = 1;

        /// <summary>Un cours tire dans cette part de la liste, qui glisse vers les plus dures.</summary>
        const int Window = 6;
        const int Passed = 100, Failed = 101;

        readonly World world;
        int seed;

        /// <summary>Question en cours, à partir de 1 ; 0 s'il n'y en a pas.</summary>
        public int Step => state < Passed ? state : 0;
        int state;
        public int Mistakes { get; private set; }

        /// <summary>Il ne manque que les réponses. Faux seulement pour une partie d'avant, où l'on partait encore en cours.</summary>
        public bool IsAttended { get; private set; }

        internal LessonQuiz(World world) => this.world = world;

        public bool IsOpen => Step > 0 && world.Study != null;
        public bool IsPassed => state == Passed;
        public bool IsFailed => state == Failed;

        /// <summary>Trois questions au BTS, quatre en licence, cinq ensuite.</summary>
        public static int CountFor(Education level) => Math.Min(5, 2 + (int)level);
        public int Count => world.Study != null ? CountFor(world.Study.Level) : 0;

        /// <summary>Le dernier cours d'un diplôme est son examen.</summary>
        public bool IsFinal => world.Study != null && world.LessonsDone + 1 >= world.Study.Lessons;

        public LessonQuestion Question => IsOpen ? At(Step) : null;

        /// <summary>Décalage des réponses affichées.</summary>
        public int Shuffle => seed / 7 + Step * 2;

        LessonQuestion At(int step)
        {
            IReadOnlyList<LessonQuestion> all = LessonQuestion.For(world.StudyField, world.Study.Level);
            int first = (all.Count - Window) * world.LessonsDone / Math.Max(1, world.Study.Lessons - 1);
            // Cinq rangs différents dans une part de six : aucune question ne revient dans le même cours.
            return all[first + (seed + step) % Window];
        }

        internal void Begin()
        {
            seed = world.Random.Next(10000);
            state = 1;
            Mistakes = 0;
            IsAttended = false;
        }

        internal void Clear()
        {
            state = Mistakes = seed = 0;
            IsAttended = false;
        }

        /// <param name="step">Question à laquelle on répond : un double appui ne compte qu'une fois.</param>
        public void Answer(int step, int choice)
        {
            if (!IsOpen || step != Step || choice < 0 || choice >= LessonQuestion.Choices) return;
            if (!LessonQuestion.IsRight(choice, Shuffle)) Mistakes++;
            if (Mistakes > MaxMistakes) state = Failed;
            else if (step >= Count) state = Passed;
            else state++;
            if (state < Passed) return;
            if (IsAttended) Finish();
            else world.Notify(state == Passed ? "Bien répondu ! Ce cours va compter." : "Trop d'erreurs. Ce cours ne comptera pas, il faudra le refaire.");
        }

        /// <summary>Le cours est payé : seules ses réponses comptent encore.</summary>
        internal void OnAttended()
        {
            // Une partie d'avant les questions : elles se posent maintenant.
            if (state == 0) Begin();
            IsAttended = true;
            if (state >= Passed) Finish();
            else world.Notify("Réponds aux questions : le cours compte dès la dernière.");
        }

        void Finish()
        {
            bool isPassed = state == Passed;
            Clear();
            if (isPassed) world.OnLessonPassed();
            else world.Notify("Cours à refaire : trop d'erreurs dans les réponses.");
        }

        internal void SaveTo(SaveData data)
        {
            data.lessonState = state;
            data.lessonMistakes = Mistakes;
            data.lessonSeed = seed;
            data.lessonAttended = IsAttended;
        }

        internal void Load(SaveData data)
        {
            state = data.lessonState;
            Mistakes = data.lessonMistakes;
            seed = data.lessonSeed;
            IsAttended = data.lessonAttended;
        }
    }
}
