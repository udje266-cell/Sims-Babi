# CAHIER DES CHARGES DE BABISIMS

Donné par le créateur du jeu le 26 décembre 2026. À relire avant chaque étape.
En cas d'écart, les « Décisions prises depuis » passent avant le reste.

# DÉCISIONS PRISES DEPUIS
- Vision officielle (30 décembre 2026) : un mélange entre inZOI (personnages, vie quotidienne, relations, logement, famille, animations) et GTA RP (monde ouvert, véhicules, métiers, entreprises, police, roleplay, monde persistant partagé), situé à Abidjan. Notre propre expérience, pas une copie : une véritable seconde vie. Elle passe avant « Les Sims 3 » cité plus bas comme référence. « Stylized Premium », Unity 6 et la priorité Android restent. On ne reconstruit pas ce qui marche ; on ne supprime rien sans autorisation. État des lieux, manques et ordre proposé : `Docs/VISION.md`.
- Système social central (demandé le 30 décembre 2026) : retrouver, ajouter, contacter et rejoindre n'importe quel joueur, où qu'il soit dans la ville. Annuaire indépendant des rues, confidentialité, blocage, anti-spam. Une fonction à la fois, testée et présentée avant la suivante. Plan validé le 30 décembre 2026 : `Docs/SOCIAL.md`. Étape 1, annuaire et recherche par nom ou par code : validée. Étape 2, fiches et confidentialité : validée. Étape 3, demandes d'amitié et nouvelles gardées : validée. Étape 4, écran social dans le style Clair : validée. Avant l'étape 5, le téléphone refait (« Debout », choisi le 30 décembre 2026) : validé. Étape 5, sorties (inviter, donner rendez-vous, rejoindre) : validée ; étape 6, essai avec 100 000 comptes fictifs : fait, PostgreSQL attend le choix de l'hébergement ; règles, limites et mesures dans `Docs/SOCIAL.md`. Les messages restent dans le téléphone (demandé le 30 décembre 2026) : « Écrire » y ouvre la conversation.
- Roleplay, avant les petites annonces (30 décembre 2026) : validés, les mises de départ (table de garba 500 000 F, kiosque 1 200 000 F, maquis 3 000 000 F, petit immeuble vers 150 millions), un maire par commune élu pour un mois réel, cinq biens immobiliers au plus par joueur (il peut en vendre un pour en acheter un autre), dont une seule maison par habitant depuis le 2 janvier 2027 (les immeubles, les hôtels et les business n'ont pas cette limite), des groupes illégaux, et un serveur à part pour les moins de 18 ans, sans aucun crime. Âge non vérifié : gestes et phrases toutes faites, ni voix ni messages libres. Premiers métiers joués : policier, soignant, mécanicien, avocat, puis le maire et l'immobilier. Métiers, prix et sources : `Docs/METIERS_RP.md`. Plan complet en douze étapes, validé le 30 décembre 2026 : `Docs/ROLEPLAY.md`. Fait en parallèle avec des agents, par vagues : étapes 1 et 3 d'abord. Étapes 1 à 6 validées, avec leurs règles et leurs prix ; un maire absent est remplacé par le suivant de l'élection. Étapes 7 et 8 faites. Étape 9 validée le 31 décembre 2026 : un employé qui perd plus de clients qu'il n'en sert touche 85 % de sa paie. En cours : étapes 10 à 12.
- Distributeurs La Vague (demandés le 31 décembre 2026) : un peu partout, dans les dix communes et chaque quartier ou cité. On y dépose et retire à toute heure, sans frais, avec un compte La Vague. On peut les braquer : une chance de réussir sur trois, et un gain au hasard entre 10 000 et 750 000 F. Les deux sont décidés par le créateur, comme leur nombre « un peu partout ».
  - Proposé : 15 secondes devant la machine, alarme en marche et policiers joueurs de la commune prévenus ; gain en liquide d'origine illégale ; raté, une étoile ; réussi, des indices ; un essai par joueur et par jour réel ; machine hors service une heure réelle pour tous. Jamais dans la ville des moins de 18 ans. Règles dans `Core/Online/Atms.cs`, places dans `AtmPlaces.cs`.
- Groupes, métiers et événements (vague 5, écrite le 31 décembre 2026) : montants proposés, que le créateur peut changer.
  - Groupes, ville des adultes seulement : 3 à 10 membres, planque à 30 000 F par mois, caisse de 1 000 000 F au plus, un coup par membre et par jour réel, 14 000 à 22 000 F chacun s'il réussit (85 % de chances au plus). Règles dans `Core/Online/Gangs.cs`.
    - Planque sans chercher (demandé le 1er janvier 2027 : « une option pour accéder au terrain de QG rapidement je peux pas chercher ») : le chef choisit la commune dans « Le Cercle » et loue de n'importe où ; « M'y déposer » amène tout membre devant la porte, de chez lui ou de la rue, au prix du voyage rapide (le double d'un UriGo). Refusé en voiture, pendant une course ou avec la police derrière soi. Le GPS gratuit reste.
  - Trente métiers de plus, dans `Careers.cs`. Le salaire tombe seul ; le pompier répond à des appels, et cinq métiers ont leurs tâches à l'hôpital ou au tribunal. Pour les autres, des tâches sur place restent à décider.
  - Événements : fête de quartier (payée par la commune, décidée par le maire), concert, match, mariage. Demandés à l'accueil d'une mairie, 10 % des billets vont à la commune. Règles dans `Core/Online/Festivals.cs`.
- Lieux de travail et tenues (demandés le 30 décembre 2026) : validés, huit tâches par jour au plus. Prime par tâche baissée de moitié le 30 décembre 2026 : 20 % de la journée, qui est devenue plus petite avec le mois de 4 jours. Hôpital, mairie, tribunal, université et commissariat où l'on va travailler en personne ; le salaire tombe toujours seul, chaque tâche ajoute une prime. Dix-huit tenues de métier. Règles, sources et reste à faire : `Docs/LIEUX_TRAVAIL.md`.
- Travail guidé (demandé le 1er janvier 2027) : chaque métier a son vrai lieu, « Me voir » y emmène, et des missions en étapes numérotées disent quoi faire et où. `Core/WorkMission.cs`, `Core/Online/WorkPlans.cs`, `Docs/LIEUX_TRAVAIL.md`.
- Business des joueurs (demandés le 1er janvier 2027) : l'appli MyBusiness, logo MB, montre tous les business et permet de créer le sien, d'embaucher de vrais joueurs ou des PNJ, de s'y rendre ou de visiter un terrain. Un business grandit par objectifs (ne jamais écrire « mission ») puis par travaux payés ; un hôtel part d'une auberge et monte jusqu'à 50 étages. Deux joueurs n'ont jamais le même bâtiment. Chiffres proposés, à sa validation : `Docs/BUSINESS.md`.
- UriMairie (demandée le 2 janvier 2027) : application du téléphone pour suivre la mairie de sa commune, sur le téléphone tourné (maquette « Couché », choisie parmi deux). On y lit tout (élection, candidats, maire, taxe, budget, travaux, fêtes) et on n'y décide rien : voter, se présenter et les pouvoirs du maire restent à l'accueil, et le serveur refuse le reste. Trois annonces (candidatures ouvertes, jour du vote, nouveau maire), dites une seule fois ; par SMS sur La Brique. Pendant le vote, aucun nombre de voix ne part vers le téléphone. `Core/Online/TownHallApp.cs`, `Serveur/TownNotes.cs`, `Game/TownHallScreen.cs`, `Docs/ROLEPLAY.md`.
- Âge (30 décembre 2026) : on se contente de la date de naissance donnée par le joueur, sans service de vérification. « On va faire confiance aux joueurs. » Elle décide de la ville, et se donne une seule fois. Adultes : on écrit et on parle librement, avec blocage, signalement et filtre. Proposé, par prudence : phrases toutes faites et pas de voix chez les jeunes, car un adulte peut mentir. Couples entre deux joueurs : débloqués par le créateur le même jour, avec un niveau d'amour à faire monter avant chaque étape, dans l'esprit d'inZOI. Écrits et testés, à valider ; règles et réglages dans `Docs/SUITE_VIE.md`.
- Une journée de jeu dure une heure réelle (validé le 26 décembre 2026).
- Factures (demandées le 2 janvier 2027) : électricité, eau et loyer arrivent chacune à part et se paient dans l'application « Factures » du téléphone. Un pour cent d'intérêt tous les deux jours de retard. Règles dans `Core/Bills.cs`. Choisi en l'écrivant : elles arrivent au dernier quart du mois ; sans rien faire, elles se paient seules le dernier jour (La Vague, puis le liquide) ; jours du jeu ; l'intérêt porte sur le montant de départ et s'arrête en l'absence du joueur ; deux mois de retard coupent l'eau ou le courant, et rendent le logement loué.
- Un mois dure 4 jours réels, soit 96 jours de jeu (décidé le 30 décembre 2026), pour que les bons commerces et les immeubles ne rapportent pas sans que l'on dépense. Prix et montants par mois inchangés. Remplace « un mois de jeu dure 7 jours », plus bas. Vaut pour tout ce qui est « par mois » : biens, commerces, salaires, loyers, factures, crédits, tontine et forfait du mois. Ne changent pas : nourriture, essence, courses, livraisons et primes des tâches faites sur place. En cours : les biens d'abord, le reste d'un seul coup ensuite.
  - Primes baissées (validé le 30 décembre 2026) : une intervention dans la rue rapporte 1 500 F au lieu de 3 000, cinq payées par jour de jeu au lieu de dix. Tâches sur place : voir plus haut.
  - Choisi en l'écrivant : le salaire tombe une fois par jour réel, en quatre parts ; une augmentation toutes les 70 journées de travail, environ un mois, au lieu de dix ; un commerce tourne un jour réel sans son patron, ou quatre avec un gérant, et sa réserve couvre un mois.
  - Validé le même jour : l'aller-retour au travail coûte trois fois moins, et la faim baisse deux fois moins vite. Sans cela, un débutant perd son logement au deuxième mois.
  - Plafonds validés, par jour de jeu, avec les clients du jeu : 15 000 F pour UriGo et UriDeliver, 25 000 F en woro-woro, 40 000 F en gbaka. Une seule recette pour tous les véhicules. Les courses des vrais joueurs ne sont pas limitées. Règles dans `Serveur/GuestPay.cs`.
- Fabrication sur GitHub (1er janvier 2027) : `.github/workflows/apk.yml` fabrique l'APK et la version iPhone à chaque envoi sur une branche `claude/apk-*`, avec les deux secrets du créateur, puis range les fichiers dans `Telechargement` sur cette branche. La mise en ligne reste un geste à part.
- Web et ordinateur (demandé le 2 janvier 2027) : la version web doit être conforme à l'application (mêmes fonctions, mêmes lumières) et se jouer aussi sur PC « comme un jeu PC en ligne », au clavier et à la souris (`Game/Desk.cs`, touches dans F1 et les Réglages). Un nouveau bouton reçoit sa touche quand il est courant.
- APK de nouveau (29 décembre 2026) : BabiSims redevient une application Android, avant tout le reste. La version web ne sert plus qu'aux joueurs sur iPhone (31 décembre 2026). Remplace la ligne suivante, et « Jeu web » dans la vision et la méthode.
- Direction artistique « Stylized Premium », validée le 29 décembre 2026 : proportions humaines naturelles et visages légèrement stylisés, architecture détaillée et matériaux riches, ambiance élégante et moderne, couleurs maîtrisées, formes organiques et géométriques, éclairage soigné.
  - Scène de référence : le carrefour du Plateau. On ne reconstruit aucun bâtiment, on ne supprime rien.
  - Étendue à toute la ville le 30 décembre 2026, à la demande du créateur : communes, quartiers et cités (`PremiumLight.Covers`), avec terre rouge, sable, planches (`Outils/sols.py`) et eau (`Shaders/Eau.shader`). Le mobilier chic reste au Plateau, à Cocody et à Marcory (`PremiumLight.IsChic`) : ailleurs, chacun garde ses chaises en plastique. Un nouveau bâtiment demande son image dans `matieres.py` ; un gbaka refait, `Outils/bandes.py`.
  - Plan validé, dans l'ordre : lumière (faite : `PremiumLight.cs`, `Shaders/Ciel.shader`, niveau de qualité « Plateau »), façades et vitres (faites : `Shaders/Facade.shader`, images de matières refaites par `Outils/blender/matieres.py` dès qu'un bâtiment change), sol (fait : `Shaders/Sol.shader`, `Outils/sols.py` ; on s'arrête aux feux avant le passage piéton, voir `Crossing.cs`), nuit (faite : `NightView.cs`, `Shaders/Halo.shader`, fenêtres et enseignes dans `Facade.shader` ; aucune vraie lampe), végétation et mobilier (faits : `Outils/vegetation.py`, `Shaders/Feuillage.shader`, `Outils/blender/mobilier.py` ; modèles `verdure_*` et `*_chic`), allègement (fait : `Outils/silhouettes.py`, à relancer dès qu'un véhicule change ; `Shaders/Silhouette.shader` ; niveau « Plateau léger » pris tout seul quand le téléphone peine, voir `PremiumLight.Watch`), personnages en dernier (style validé le 30 décembre 2026, généralisation par lots avec un comparatif après chacun : défauts et garde-robe de tous les jours, vestes, costumes, sweats, marques parodiées et chaussures, validés ; coiffures et accessoires, validés ; sandales, boubous et ensembles en pagne (`Outils/Uma/couturier.py`), validés ; variété des coupes et des motifs, matières distinctes, plis discrets, identité ivoirienne d'aujourd'hui et traditionnelle ; puis une approche à part pour les enfants, validée, par lots, détails dans `Docs/PERSONNAGES_ENFANTS.md` : visage, peau, torse et uniformes validés, tenues de tous les jours et chaussures faites, à valider ; éteint chez les joueurs tant que `Refinement.IsOn` est faux ; les réglages d'UMA et les anciens morceaux restent).
  - Objectif : 30 images par seconde sur un Android moyen, 300 appels de dessin et 250 000 triangles au plus. Captures avant/après à chaque étape.
- Jeu web (26 décembre 2026) : BabiSims se joue dans le navigateur, plutôt qu'en APK. Les versions APK se verront plus tard. Le créateur n'a pas d'ordinateur : tout se fabrique en ligne.
- Serveur .NET gardé, plutôt que Netcode for GameObjects ou Photon Fusion. Comparaison et coûts dans `Docs/ARCHITECTURE.md`.
- Voix : Vivox. Les appels passent par le téléphone du jeu, même de loin. Entre joueurs côte à côte (rue, voiture, maison), on se parle directement, à quelques mètres, sans écrire. L'application et le web partagent les mêmes salons, sans position (un navigateur n'en gère pas). Détails dans `Docs/ARCHITECTURE.md`.
- Création de personnage : UMA, lu et préparé par `Outils/Uma`. Taille et poids se tapent en vraies valeurs (186 cm, 75 kg).
- Interface « Clair », choisie le 30 décembre 2026 parmi trois propositions, à la place du style « Verre » et des panneaux gris : panneaux blancs, texte presque noir, bleu pour agir, ambre et rouge pour alerter. Couleurs dans `Daylight.cs`, qui traduit celles de `Ui.cs` pour tout l'écran où il est posé.
  - Rue faite, avec tout ce qui s'y ouvre (amis, sac, trajets, volant, boutiques, agences) : validée. Écran social : validé. Téléphone fait, validé. Maison, boutique de meubles, création de personnage, choix du quartier et messages faits le 31 décembre 2026, à valider : tout le jeu est dans ce style, plus aucun écran gris.
- Interface « allégée », choisie le 26 décembre 2026 d'après une image du créateur : panneaux gris foncé cerclés, icônes pleines, portrait et besoins en bas à gauche, une seule barre de menus en bas à droite, un seul souhait affiché. Un menu ne s'ajoute que quand il marche.
- Besoins affichés : faim, sommeil, hygiène, social, moral. La vessie n'apparaît que quand elle presse.
- Des captures à chaque étape.
- Noms parodiques des commerces (`Docs/COMMERCES.md`) et « Maison d'Arrêt et de Réflexion » : validés le 26 décembre 2026.
- Véhicules : modelés dans le projet, sans achat. La Karité est validée comme référence. Chaque modèle existe en plusieurs couleurs. Détails dans `Docs/VEHICULES.md`.
- Rien n'est réservé au premier (demandé le 2 janvier 2027) : une maison, une adresse de cité ou un terrain déjà pris reste à vendre pour les autres joueurs. Chacun voit la sienne à cette adresse (`Serveur/Lots.cs`) ; dans la même rue au même moment, la deuxième maison ou le deuxième business se pose juste à côté.
- Métiers célèbres (plan validé le 2 janvier 2027) : règles, étapes et fichiers dans `Docs/METIERS_CELEBRES.md`. Les quatre étapes sont faites ; il a donné son accord pour toutes le 2 janvier 2027. Une boîte aux lettres devant chaque maison (`StreetHouses.cs`).
- Repas et file d'attente (demandés le 2 janvier 2027) : un plat cuisiné se porte à table, se mange assis, puis l'assiette sale se prend et se lave ; propre, elle se range seule (`Core/Meals.cs`, `Game/PlateView.cs`, `Game/CookTools.cs`, modèles dans `Outils/blender/repas.py`). Sans table, il mange debout. Les actions demandées attendent leur tour (`SimAgent.Waiting`), chacune avec sa croix dans `LifeCard`. Une recette passe devant la file sans la vider.
- Quartiers et cités, validés le 27 décembre 2026 : 44 quartiers sous leur vrai nom, 22 cités au nom parodié. Une cité s'agrandit par tranches de sept maisons et trois terrains vierges, tous à vendre ; il y a aussi des terrains dans les quartiers. Liste, règles et reste à faire dans `Docs/QUARTIERS.md`.
- Même départ pour tous : 300 000 F et le bac. Rien à choisir.
- Université : on s'inscrit dans une filière (finance, santé, informatique, droit, enseignement) et on suit des cours. BTS 300 000 F, licence 750 000 F, master 1 500 000 F, doctorat 2 500 000 F. Salaires : +20 %, +35 %, +60 %, doublé. Chaque diplôme ouvre un métier de sa filière. Changer de filière oblige à repartir du BTS et à repayer.
- Crime et police, à faire juste après l'étape 3 :
  - Métiers illégaux sans diplôme, mieux payés, qui font monter un niveau de recherche. Ni drogue ni armes.
  - Policier est un métier de joueur, avec concours et grades. On n'arrête qu'un joueur que le serveur déclare recherché.
  - Des policiers gérés par le jeu dans chaque commune : patrouilles à pied et en voiture, commissariat, prison, renforts.
  - La prison dure 10 à 30 minutes réelles et prend tout l'argent liquide. Le solde La Vague reste. L'argent illégal est payé en liquide et ne peut pas être déposé librement sur La Vague.
  - Poursuite (validé) : un policier voit le joueur recherché à moins de 20 mètres ; le joueur court, son énergie baisse, il se cache dans un maquis, une cour ou un marché, ou monte dans un gbaka. Perdu de vue 30 secondes, il est libre mais reste recherché. Un policier à côté de lui 3 secondes l'arrête. Se rendre divise la peine par deux. Quitter le jeu en pleine poursuite compte comme une arrestation. Chez lui, la police attend dehors et n'entre que s'il est très recherché. En voiture : voir la conduite, plus bas.
  - Sans policier en vue : pas de poursuite. Un témoin, passant ou joueur, peut appeler la police. Chaque coup laisse des indices ; à force, le joueur devient recherché. Ils s'effacent en quelques jours de jeu.
  - Blanchir l'argent illégal (les trois validés) : un commerce couverture (30 % de perte par jour de passage, enquête si les chiffres dépassent un vrai commerce) ; un intermédiaire géré par le jeu (40 %, peut disparaître ou dénoncer) ; des dépôts de 500 000 F par jour de jeu sans question (50 000 F avant le 2 janvier 2027, changé par le créateur), au-delà le dépôt est refusé et le compte peut être bloqué. L'argent propre arrive sur le solde La Vague.
  - Question de l'agent (demandée par le créateur le 2 janvier 2027) : passé 500 000 F dans la journée, honnêtes ou non, l'agent demande une fois sur trois d'où vient l'argent. Le joueur choisit une réponse, une seule fois, et le serveur la compare à ce qu'il a vraiment gagné. Vraie et légale : le dépôt passe. Fausse, illégale ou sans réponse : compte bloqué deux heures réelles. Un distributeur ne demande rien ; la ville des jeunes n'a pas de question.
  - La police doit être pénible, pour que le crime reste un dernier recours même quand il paie bien : contrôles au hasard des joueurs recherchés, fouilles et saisie au-delà de 100 000 F de liquide, maison et travail surveillés, peine et amende doublées à chaque arrestation, renvoi possible. Un métier illégal paie environ deux fois plus sur un coup, mais moins qu'un métier normal sur un mois. Un joueur honnête n'est presque jamais dérangé.
  - Une caution, payée avec La Vague, fait sortir plus tôt. Le casier ferme certains métiers pendant quelques mois de jeu.
- Téléphone (étape 4) : personne n'en a au départ. On l'achète en liquide dans une agence, puis une puce.
  - Trois modèles : La Brique, à touches, 10 000 F (appels et messages, rien d'autre : décidé par le créateur le 30 décembre 2026) ; Presque Neuf, d'occasion, 45 000 F (toutes les applications) ; Galère Zéro, neuf, 150 000 F (capte mieux). Prix proposés, que le créateur peut changer.
  - Interface « Debout », choisie le 30 décembre 2026, et trois appareils différents à l'écran, validés : La Brique et ses vraies touches, sur écran vert ; Presque Neuf au coin fissuré ; Galère Zéro impeccable. Coque et accueil dans `PhoneBody.cs`.
  - Avec La Brique, La Vague se gère en agence (dépôt, retrait) et les forfaits aussi. Envoyer ou demander de l'argent et entrer dans une tontine demandent un téléphone à applications : le serveur refuse sinon. Payer un commerçant avec La Vague reste possible (proposé).
  - Les forfaits durent 1 jour de jeu, 3 jours de jeu ou un mois.
  - Couleurs loin des vraies marques : Mandarine en vert, ATN en violet, Bouj en turquoise, La Vague en corail avec un crabe.
  - Un petit dépôt d'argent illégal laisse aussi des indices, pour qu'un métier illégal rapporte moins qu'un travail honnête sur six mois.
  - La caution coûte 6 000 F par minute de peine restante.
- Visites (étape 5) : porte ouverte aux amis par défaut, lit et douche non prêtés, six amis au plus. Cuisiner chez un ami coûte 700 F d'ingrédients. Chaque habitant d'une commune a sa porte, toujours la même, dans la rue.
- UrImmobilier (étape 5) : prix proposés, que le créateur peut changer.
  - Un logement vide coûte 48 mois de loyer ; meublé, on ajoute le prix des meubles. L'agence le reprend à 85 %.
  - Le notaire refuse l'argent d'origine illégale.
  - Un propriétaire ne paie que l'eau et le courant. Après deux mois impayés, on lui coupe le courant ; on ne l'expulse pas.
  - Maisons de luxe (détails et sources : `Docs/PRIX_MAISONS.md`) : villas basses, duplex et triplex, avec ou sans piscine, dans 4 communes, de 50 à 750 millions. Au début aucune n'est ouverte : chacune se débloque quand le compte La Vague a atteint une fois le quart de son prix, et le reste.
  - Gamme de luxe (cartes à contour doré dans la boutique, `IsLuxury`) : écran 98 pouces, jacuzzi, cuisine équipée… dessinée par `Outils/meubles_luxe.py`. `Kind` dit quel meuble de base elle remplace ; `IsFlat` = tapis, on marche dessus. Les maisons de luxe n'ont jamais les télés, lits, canapés, cuisinières ou douches de base.
  - Ces maisons ne se ressemblent pas : cinq styles (`HomeStyle` : contemporain, chic africain, nature, glamour, coloré) changent les meubles, les couleurs, les sols, les murs, l'escalier et la disposition.
  - Neuf maisons au plan unique (demandées le 31 décembre 2026) : cinq triplex, deux duplex, deux villas basses, d'après de vrais plans, meublées de bout en bout. Plans dans `HomePlans.cs`, meubles dans `HomePlanFurniture.cs`, sources dans `Docs/PRIX_MAISONS.md`. Noms, prix (160 à 700 millions) et communes : laissés au choix de Claude par le créateur (31 décembre 2026). Les seize premières restent.
- Boutique (demandée par le créateur, prix et sources : `Docs/PRIX_BOUTIQUE.md`) : 210 articles rangés par pièce comme dans les Sims (`Department`, dans `HomeStore`), puis par famille (`Group`), du moins cher au plus cher. Télés de 24 à 98 pouces, ordinateurs du portable simple à l'installation complète, vrai rayon décoration (tableaux, statues, vases). À ne pas confondre avec `Shop`, les magasins de la rue où l'on entre.
  - Marques toujours inventées (`Brand`). Beaucoup d'articles ont plusieurs couleurs (`Shades`), au même prix.
  - Tableaux, horloges, clims et lampes s'accrochent au mur (`OnWall`) ou au plafond (`OnCeiling`) et laissent le sol libre.
  - 15 sols, 7 escaliers et 5 ascenseurs se changent dans l'éditeur ; l'escalier et l'ascenseur changent à tous les niveaux.
  - Chacune a déjà une partie des équipements (sous-sol, ascenseur, grande piscine), jamais tous. Son propriétaire l'agrandit depuis « Chez moi » : étage, deuxième étage avec terrasse, sous-sol, piscine, ascenseur. Il y habite pendant les travaux, un seul chantier à la fois. L'éditeur sert ensuite à déplacer les murs, à chaque niveau.
  - L'ascenseur s'arrête pendant les délestages : il reste l'escalier.
  - Résidences à la nuit, une nuit = une journée de jeu. Remise de 10 % dès 3 nuits, 20 % dès 7, 14 nuits au plus. Partir plus tôt n'est pas remboursé.
  - Terrain et construction par étapes (terrain, fondations, murs, toit, finitions) : 90 % du prix du logement vide, payés étape par étape, avec un délai à chaque fois. Règles et écrans écrits, l'éditeur complet sur grille aussi (murs, portes, fenêtres, sols, peinture, toit, annuler et refaire). Les maisons des joueurs se voient dans la rue, sur des parcelles, avec leur façade seulement. Compilé et testé.
- Argent (26 décembre 2026) : La Vague n'a pas de plafond, même au-delà de deux milliards ; la vérification d'identité en agence n'a donc plus de raison d'être et disparaît. En espèces, on porte 10 000 000 F au plus (1 000 000 F jusqu'au 2 janvier 2027). La Vague est le compte bancaire du jeu : elle reste.
  - Décidé le 26 décembre 2026 : au-delà de ce plafond, les espèces reçues sont perdues, et le jeu le dit. Rien ne part tout seul sur La Vague : on va déposer dans une « agence La Vague ». Un retrait qui dépasse est refusé.
  - Proposé : une vente ou un remboursement trop gros pour être porté (logement, terrain, voiture, meuble) est payé en entier sur La Vague, ou attend l'ouverture d'un compte.
- Vie des personnages (demandé le 26 décembre 2026) : le jeu revient à l'esprit des Sims 3, en huit étapes. On garde tout ce qui existe déjà.
  - Étape 1, acceptée : trois traits par personnage, des émotions avec leur cause et leur durée, et un personnage qui suit son caractère quand on ne lui demande rien. Compilée et testée.
  - Étape 2, acceptée : huit voisins avec un visage, un métier et un caractère. Le joueur choisit quoi leur dire, le résultat dépend des deux caractères, et chacun s'en souvient. Entre joueurs : saluer et danser. Compilée et testée.
  - Étape 3, acceptée le 27 décembre 2026 : un rêve de vie parmi trois, des souhaits nés de ce qui arrive au personnage, et des points de bonheur qui débloquent de petits avantages. Compilée et testée. Les étoiles servent aux points de bonheur (confirmé).
  - Étape 4, acceptée le 27 décembre 2026 : un quartier qui vit. Compilée et testée ; on croise aussi les voisins dans la rue. Étapes 5 (colocation) et 6 (amour) écrites et testées, pas encore vues à l'écran ; étape 7 (enfants) en cours. Étape 8 (vieillir) mise de côté : on ne meurt que de faim ou de soif, et on se réveille à l'hôpital avec une facture. Tout le détail est dans `Docs/SUITE_VIE.md`.
  - Proposé, que le créateur peut changer : les douze rêves et leurs trois pas ; les neuf avantages et leurs prix ; les souhaits d'avant gardent leur petite récompense en argent, en plus du bonheur.
  - Proposé, que le créateur peut changer : les noms, métiers et répliques des voisins ; un cadeau à 2 000 F ; un voisin fâché pendant trois jours, sauf excuses ; une ancienne partie garde au plus 40 d'amitié avec chacun.
  - Mariages entre voisins du jeu, annoncés dans les nouvelles du quartier : visibles par tous, mineurs compris (validé le 27 décembre 2026). Une simple annonce, sans geste.
  - Couples : avec un habitant du jeu, ou entre deux joueurs si les deux sont d'accord. Adultes seulement, d'après la date de naissance (27 décembre 2026). Entre deux joueurs, le vrai contrôle d'âge n'est plus demandé (30 décembre 2026) : la date donnée par chacun suffit.
- Pas de fin (26 décembre 2026) : comme dans Les Sims, le jeu ne se termine pas et ne se « complète » pas. On y devient riche, et la vie continue.
- UriMotor (demandé le 26 décembre 2026) : application du téléphone pour commander ou louer des véhicules de luxe et de sport. Ces véhicules ne s'obtiennent que là.
  - Elle n'apparaît que lorsque le joueur atteint 100 000 000 F sur son compte La Vague. Avant, rien ne l'annonce, même pas « Bientôt disponible ».
  - Le serveur décide de l'ouverture. Proposé : une fois ouverte, elle le reste, même si le solde redescend.
  - Proposé : achat comptant et neuf seulement, location à la journée de jeu, téléphone à applications et puce obligatoires. Une sportive a deux places.
  - Huit voitures, avec leurs noms et leurs prix, validées le 26 décembre 2026 : liste dans `Docs/VEHICULES.md`.
- Business (les dix demandés le 26 décembre 2026) : le joueur achète un commerce et n'a plus besoin de travailler.
  - Validés : les noms, les prix et les bénéfices ci-dessous, l'ouverture à 5 000 000 F sur La Vague. Le reste est proposé.
  - Bénéfice d'un mois de jeu, impôts et équipe payés : Tresses Sans Stress, coiffure (3 M, 300 000 F) ; Brille Quand Même, lavage auto (4,5 M, 430 000 F) ; Tantie Fait Crédit, maquis (7 M, 650 000 F) ; Cocorico Cash, poulets (10 M, 900 000 F) ; Wax Attitude, mode (15 M, 1 350 000 F) ; Au Pain Levé Tôt, boulangerie (30 M, 2 700 000 F) ; Trans-Secousse, cinq gbakas (40 M, 3 500 000 F) ; On Commence à 20 h, événements (50 M, 4 400 000 F en moyenne, certains jours en perte) ; Ça Charge Encore, applications (65 M, 5 500 000 F) ; Béton Armé de Patience, bâtiment (90 M, 7 500 000 F).
  - L'argent reçu d'un autre joueur est à soi, comme dans la vraie vie : il compte comme le reste, une fois passées les cinq minutes où l'envoi peut s'annuler (décidé le 30 décembre 2026). Achat avec La Vague seulement, sans casier judiciaire, trois commerces au plus, tous différents.
  - Le patron passe sur place vider la caisse, remplir la réserve (un mois au plus), régler un ennui ou agrandir (trois niveaux). Sans lui, le commerce tourne un jour réel, ou quatre avec un gérant qui garde 20 % du bénéfice ; ensuite il ferme, sans rien perdre.
  - Trois formules par commerce : populaire, moyenne ou chic, à accorder au quartier. Un atout (compétence, permis ou diplôme) ajoute 10 % et réduit de moitié le prix des ennuis.
  - Reprise à 70 %. Son bâtiment se voit dans la rue tant que le patron joue. Prix et règles dans `Core/BusinessKind.cs` et `Core/Business.cs`.
  - Reste à faire : embaucher des amis, servir les clients joueurs, faillite.
- Retours du premier essai sur téléphone (31 décembre 2026), tous demandés par le créateur :
  - Ville sans coupure : on passe d'une commune à l'autre à pied ou en voiture, par la route. Le voyage rapide reste, derrière un bouton de la carte.
  - « Carte », dans la rue, ouvre le plan dessiné d'après les rues, jamais la carte où l'on choisit sa commune. On touche n'importe quel point : le trajet se peint au sol en orange (couleur du logo), à pied comme en voiture, en filet fin et transparent : le premier ruban était trop voyant (`Gps.cs`, `GuideLine.cs`). « Y aller à pied » fait marcher le personnage tout seul.
  - Toucher un meuble ou une personne propose toujours des choix (`Core/Uses.cs`, `ChoiceMenu.cs`) : faire pipi ou caca, dormir ou faire la sieste… Se toucher soi-même : s'habiller, danser… Une jauge au-dessus de la tête montre l'action et le temps qui reste (`HeadBars.cs`) ; le serveur donne la durée.
  - « Insulter » : habitants du jeu seulement (proposé), jamais un autre joueur. Il se fâche et attend des excuses.
  - Tous les meubles se déplacent et pivotent gratuitement, même ceux du propriétaire, qui restent à lui. Pas en résidence. Seulement dans « Meubler » (demandé) : ailleurs, ni « Déplacer » ni « Vendre ».
  - Habitants de la rue : on les salue, on devient amis, on entre chez eux. Des maisons portent une pancarte « À vendre » ou « À louer ».
  - Réglages : engrenage en haut à gauche, partout. « Lier mon compte Google » est en premier.
  - « Me voir », à droite de l'écran dans une maison : retrouve son personnage, à son étage, et la vue le suit jusqu'au prochain glissement.
  - « Meubler » montre toutes les pièces en onglets (cuisine, chambre, salle de bain…), même quand les articles sont trop chers.
  - Enfants et bébés masqués (demandé), sans rien supprimer : ils viendront plus tard. Interrupteur `Family.IsShown` ; le rayon « Enfants » de la boutique se cache avec eux. L'amour, le mariage et les relations restent.
  - UriJob (demandé) : application du téléphone pour trouver du travail (`PhoneJobs.cs`). « Pour moi » : ce que l'on peut prendre tout de suite, le mieux payé d'abord ; « Toutes » : ce qui manque pour les autres, et comment l'obtenir. Proposé : les métiers illégaux n'y sont pas ; ils restent dans « Travail », chez soi.
  - Vrai menu principal, logo du créateur, musiques et sons libres seulement (`Docs/CREDITS.md`) : ne jamais en créer soi-même.
  - Deux voitures ne se traversent plus de face. Les personnages gardent près d'un mètre entre eux.
  - Entre les communes : arbres, jardinières, bancs et panneau « Bienvenue à… » à chaque route qui sort (`Borders.cs`, places dans `BorderPlaces.cs`), sans fermer ni porte, ni terrain, ni trajet de voiture. Les ponts restent nus.
  - Ami qui invite chez lui : accepter trace le chemin. On y va à pied, en voiture ou en taxi, qui dépose devant la porte. Proposé : taxi au prix habituel (300 F + 300 par commune), 30 minutes réelles pour arriver.
  - Escaliers et ascenseurs (demandé le 31 décembre 2026) : personne ne se téléporte. Les pieds se posent marche après marche (`StairFeet.cs`), à la moitié de l'allure à plat ; les portes de l'ascenseur s'ouvrent et se ferment, et chez soi la cabine monte avec celui qui la prend (`HomeLift.cs`, `MallLift.cs` dans les centres). Proposé : 4,6 secondes en ascenseur.
  - Portières qui s'ouvrent quand on monte ou descend, et coffre qui sert (demandé, `Serveur/Trunks.cs`, `TrunkPanel.cs`). Les courses se voient dans les mains ; les deux mains prises, on ne peut ni conduire ni faire ce qui en demande deux : il faut les ranger dans le coffre ou chez soi. Proposé : jusqu'à deux places de sac, une main reste libre ; taille du coffre selon la voiture ; placard de 80 places chez soi.
  - Berlines, citadines et 4x4 : cinq places, le chauffeur et quatre amis (demandé).
  - PWA pour les joueurs sur iPhone, en plus de l'APK (demandé), servie par le serveur du jeu.
  - Cadeau du créateur à un compte : variable « cadeau » chez l'hébergeur (`Serveur/Gifts.cs`), jamais dans le code.
- Demandes du 31 décembre 2026, après l'essai, avant la nouvelle fabrication :
  - Écran allégé : à pied, seulement l'heure, l'argent, le joystick, « Menu » et « Mobile » ; en voiture, le volant, les pédales, la vitesse, l'essence et une petite carte. Le reste est dans « Menu » ou n'apparaît qu'au bon endroit. Un besoin sous la moitié se montre tout seul.
  - Joystick fixe dans son coin, un peu plus grand (demandé le 2 janvier 2027 ; il avait été flottant depuis le 31 décembre). Le pouce peut en sortir sans le lâcher. Dans la rue : à moitié on marche, à fond on court (`Joystick.cs`, `Serveur/GameServer.cs`). Courir pour le plaisir ne fatigue pas. Toucher le sol marche toujours. Chez soi, on touche seulement (proposé).
  - La carte s'ouvre sur toute la ville, comme dans GTA. Grossir, ou toucher une commune, montre ses rues ; on peut y choisir un lieu même sans y être (`GpsMap.cs`).
  - On parle à tout le monde dans la rue : ceux qui marchent, et ceux qui sont debout ou assis (`Citizens.cs`).
- Retours du 31 décembre 2026, au soir, tous demandés par le créateur :
  - Au travail, le bouton d'arrêt propose « Rentrer maintenant ». Laissé au choix de Claude (31 décembre 2026) : on est payé pour les heures faites ; sous la moitié de la journée, elle ne compte pas pour l'augmentation.
  - « Sortir » de chez soi propose « À pied » ou « Avec ma voiture ».
  - Informatique : deux filières de plus, « Réseaux et cybersécurité » et « Création numérique », et treize métiers, du cybercafé à la direction d'un studio. Salaires proposés, dans `Core/Careers.cs`.
  - Télé : on s'assoit dans le meilleur siège devant elle. Ordinateur : on s'assoit sur sa chaise. Les deux s'allument et s'éteignent (`Outils/blender/ecrans.py` refait les écrans éteints dès qu'une télé ou un ordinateur change).
  - Bâtiments d'entreprise et d'hôtel : 150 pièces modelées dans Blender (`Outils/blender/kit.py`, `kit_facades.py`, `kit_toits.py`, `kit_objets.py`), sorties dans un seul fichier, `Resources/Kit/batiments.bytes`, lu par `Kit.cs` et monté travée par travée par `Core/Online/PremisesPlans.cs` selon le patron. Blender tourne sur GitHub : envoyer `Outils/blender` sur une branche `claude/blender-*` refait le fichier et le range sur la branche. Une nouvelle pièce doit avoir ses mesures dans `Premises.Sizes`. Les hauts étages (t, u) et le reste vu de loin (v) restent sous 200 triangles.
  - APK : fabriquer toujours depuis la branche `claude/apk-github`, dont la mémoire GitHub garde la clé de signature. Ne pas remettre de mémoire du dossier Library dans `apk.yml` : elle fait effacer la clé.
  - Cuisine : un geste et ses ustensiles pour chaque étape (`CookTools.cs`, `Outils/blender/cuisine.py`), et le personnage reste visible pendant le mini-jeu. Les mains n'ont pas d'os dans les doigts : elles ne se referment pas.
  - Création du personnage : il tourne au doigt ou avec deux boutons, et se voit en entier sur tous les formats d'écran.
- Métiers et cours (demandé le 31 décembre 2026) : « Pour les métiers donne des indications de ce qu'il faut faire et les cours fais comme avec le permis pose des questions plus on avance plus ça devient difficile. »
  - Chaque métier a sa fiche, dans « Travail » et dans UriJob : ce qu'il est en une phrase, comment l'obtenir, ce qui se fait tout seul, quoi faire sur place ou dans la rue pour gagner plus, et comment monter en grade. Textes dans `Core/JobGuide.cs` ; un nouveau métier y ajoute sa phrase, un test le vérifie.
  - Cours : ce sont ses questions, et rien d'autre (demandé le 1er janvier 2027 : « plutôt que d'aller en cours on doit répondre a des questions »). Le personnage ne part plus à l'université, il reste libre, et le cours compte dès la dernière bonne réponse. Une erreur permise. 280 questions, dix par filière et par diplôme, de la plus facile à la plus dure (`Core/Lessons.cs`). Trois au BTS, quatre en licence, cinq ensuite ; chaque cours tire dans la partie un peu plus dure de la liste. La bonne réponse s'affiche après chaque choix.
  - Laissé au choix de Claude (31 décembre 2026) : un cours raté ne compte pas et se refait tout de suite, pour 500 F ; sans réponse, il attend, et l'on ne peut pas en suivre un autre. Le dernier cours s'appelle l'examen final. Les diplômes et les cours déjà faits restent acquis.
- UriEx (demandé le 1er janvier 2027) : application du téléphone pour commander en ligne vêtements, cuisine, électroménager, meubles, décoration, loisirs et beauté, « parce que j'ai beau chercher je ne trouve pas ce qui ont été modéliser ». Elle montre d'abord tout ce qui est déjà modélisé, avec une recherche ; un meuble ou un vêtement ajouté au catalogue y apparaît tout seul (`Core/OnlineStore.cs`, `PhoneStore.cs`, tests `OnlineStoreTests.cs`).
  - Laissé au choix de Claude (1er janvier 2027) : mêmes prix qu'en boutique, 1 500 F de livraison par commande, deux heures de jeu (cinq minutes réelles), cinq colis en route au plus. Un vêtement arrive dans la garde-robe, un petit article sur les étagères, un meuble dans un carton à poser depuis « Meubler », « Mes colis ». Courses fraîches, services sur place et friperies restent en magasin, pour que l'on sorte encore.
- Coincé dans le sol (signalé le 31 décembre 2026) : le personnage suit la hauteur du sol, trottoirs, dalles de maquis et de station (`Footing.cs`) ; une dalle ajoutée à un modèle s'y déclare. Une épaule contre un mur laisse repartir, et le serveur sort celui qui serait dans un mur (`StreetMap.WayOut`). Tests : `StuckTests.cs`.
- Piscine et jacuzzi (signalé le même jour) : pour nager il plonge, pour se baigner il saute, au jacuzzi il enjambe le rebord et s'assoit ; il ressort par le bord. Personne ne marche sur l'eau (`Bathing.cs`, `Splash.cs`).
- Façon de parler (« trop robotique », même jour) : de vraies voix enregistrées, sans mots que l'on reconnaisse (`Outils/voix.py`), des tours de parole de longueurs différentes, et de vraies réponses à la place de « Awa rit aux éclats » (`Core/Replies.cs`, phrases à changer librement).
- Traverser les objets (signalé par le créateur le 30 décembre 2026) : personne ne passe à travers un mur, un tronc, un banc, une cabine ou une voiture garée, et deux personnes qui se croisent s'écartent. Un objet que l'on traverse sous un toit (`Open` dans `StreetModels.cs`) déclare ses parties pleines dans `Parts`. Tests : `WalkTests.cs`. L'écart entre personnes n'est que d'affichage (`SideSteps.cs`).
- Mourir (décidé le 27 décembre 2026) : on ne meurt que de faim. Il n'y a pas de besoin « soif » : boire va avec la faim. La vieillesse est mise de côté pour le moment.
  - Le même personnage se réveille à l'hôpital, avec une facture de 250 000 F. Il garde tout le reste.
  - Proposé : la faim reste à zéro 12 heures de jeu (30 minutes réelles) avant l'hôpital, avec trois avertissements. Jamais hors connexion, en prison ou au travail. Ce qu'on ne peut pas payer tout de suite se rembourse 25 000 F par mois de jeu, sans expulsion.
- Écran de création : prénom et nom de famille.
- Magasins (demandé le 26 décembre 2026) : pour chaque commerce, rechercher à quoi il ressemble et ce qu'il vend vraiment.
  - Les vêtements s'achètent, rejoignent la garde-robe et se portent : mode courante, luxe et friperie. Puis bijoux, télévisions, téléphones et le reste.
  - Tombola : 8 h à 22 h, sac de 12 places, retour pendant une journée de jeu.
- Une voiture de la circulation bloquée 20 secondes par quelqu'un sur la chaussée s'efface.
- Conduite (étape 6) : prix et réglages proposés, que le créateur peut changer.
  - Permis : cinq questions, une erreur permise, 25 000 F l'essai.
  - Les véhicules se vendent aux vrais prix d'Abidjan (demandé par le créateur), neufs ou d'occasion : Expresso 8,5 et 4,5 millions, Désiré 10 et 5, Karité 16,5 et 6,5. Sources et reste de la gamme dans `Docs/PRIX_VEHICULES.md`. Une seule voiture par joueur, reprise à 70 % moins l'usure. En attendant les concessionnaires, on achète depuis la rue.
  - Crédit auto (validé) : apport de 20 ou 40 %, 24 à 60 mois de jeu, 11 % par an, mensualité au plus un tiers du salaire, et 7 journées de travail dans le même métier avant de l'obtenir. Deux mois impayés de suite : la banque reprend la voiture. On peut tout rembourser ou vendre avant la fin.
  - Location : 10 000 F par journée de jeu, essence à la charge du joueur.
  - Essence (validé le 31 décembre 2026, prix de décembre 2026) : super 905 F le litre, gasoil 725 F pour le gbaka, bidon 1 100 F le litre ailleurs, dix litres au plus. Réparation 1 200 F par point d'usure, peinture 25 000 F.
  - Seuls les amis du propriétaire montent. Il choisit de leur laisser le volant ou non, et reprend sa voiture quand il veut.
  - La route qui sort d'une commune mène à la commune voisine, avec tous les passagers.
  - Limite de 40 km/h, tolérance de 5. Un policier à moins de 20 mètres met 10 000 F d'amende, une fois par minute au plus.
  - Conduite automatique (demandée par le créateur) : le bouton « Auto » suit le trajet du GPS d'une commune à l'autre, et un doigt sur le volant ou une pédale rend la main. Elle roule à 29 km/h au plus, comme les chauffeurs du jeu, pour que conduire soi-même rapporte plus. Elle marche pendant une course, mais accepter une course reste un geste du joueur.
  - Feux aux grands carrefours (aucun à Abobo, Adjamé, Attécoubé et Port-Bouët, faute de carrefour assez large) : 9 secondes de vert, 2 d'orange. Griller un feu devant la police coûte la même amende que l'excès de vitesse.
  - Circulation du jeu : gbakas et taxis traversent les rues, et les woro-woros vont d'un coin à l'autre de leur commune, plus nombreux aux heures de bouchons, rares la nuit. Ils gardent leur droite, s'arrêtent aux feux et derrière la voiture qui précède. La voiture du joueur freine seule derrière eux ; il peut les doubler.
  - Péage : 500 F entre Cocody et Marcory (prix réel du pont HKB, https://news.abidjan.net/articles/518956/pont-hkb-le-peage-fixe-a-500-fcfa). Les motos passent sans payer. Une course UriGo qui traverse le pont le compte dans son prix.
  - Police en voiture : un 4x4 blanc aux portes bleues passe dans la circulation. Un joueur recherché qui fuit au volant est suivi par une patrouille, sirène allumée, puis par deux à partir de trois étoiles, d'une commune à l'autre. Arrêté trois secondes à côté d'elle, il est pris ; perdue de vue 30 secondes, elle abandonne.
  - Gbaka et woro-woro comme outils de travail. Woro-woro : 2 000 000 F d'occasion seulement, ou 9 000 F par jour ; gbaka : 22 millions neuf, 8 d'occasion, ou 20 000 F par jour. La location est la recette due au propriétaire : le reste est pour le chauffeur. Avec un gbaka, il choisit une commune voisine ; avec un woro-woro, un lieu de la commune. Il ramasse des passagers du jeu aux arrêts (4 places dans le woro-woro, 18 dans le gbaka), et tous paient en liquide à l'arrivée : 300 F ou 200 F chacun. La ligne repart ensuite dans l'autre sens. Trop secoués, ils paient un quart de moins ; s'il quitte la ligne ou le volant, ils partent sans payer. UriGo ne prend pas ces véhicules.
  - Conduite « réelle et immersive », demandée le 30 décembre 2026, validée le 31. Volant progressif, poids et adhérence selon le sol (`Drive.cs`, le même calcul sur le téléphone et le serveur) ; moteur, pneus et chocs qui s'entendent (`CarSound.cs`, `Outils/sons.py`) ; poussière et traces ; trois vues, bouton « Vue ». Une station par commune, sous quatre noms parodiés (Pétroléo, Totalement Vide, Oryxygène, Coquillage) : on s'arrête à la pompe, on choisit la somme, on paie en liquide ou avec La Vague. On entre dans les quartiers et les cités en voiture, par la route, sans bouton ni coupure (31 décembre 2026) : leurs rues se suivent (`AreaRoads.cs`), un panneau l'annonce, et le GPS passe par là. Les voitures du jeu restent sur les grands axes quand il y en a.
  - Reste à faire : clignotants, mains du conducteur dans la vue intérieure, lavage et boutique en station, le reste de la gamme et les concessionnaires.
- UriGo (étape 7) : réglages proposés, que le créateur peut changer.
  - Prix : 400 F de base et 400 F par commune traversée ; bouchons (7 h à 9 h 30 et 17 h à 20 h) +30 %, nuit +20 %, Confort +40 %. Commission de 20 %.
  - On commande dans la rue, avec un téléphone à applications et une puce. Les chauffeurs joueurs en ligne, à deux communes au plus, ont 20 secondes pour accepter ; sinon le jeu envoie sa voiture. Elle attend le client 60 secondes. On paie à l'arrivée, puis on note et on laisse 0, 200 ou 500 F.
  - Passer le trajet : seulement avec un chauffeur du jeu. Le chauffeur du client perd le réseau ou abandonne : une autre voiture vient, rien n'est payé. Le passager descend avant l'arrivée ou quitte le jeu : il paie toute la course (décidé par le créateur, contre les abus). Seule exception : un chauffeur joueur qui met plus de cinq minutes par commune.
  - Au volant, le GPS montre une vraie carte, dessinée d'après le plan de la commune : rues, passages, ponts, bâtiments, maquis, agences, La Vague, station, péage, sa maison et les sorties (demandé par le créateur, qui trouvait la première « bâclée »). Elle tourne avec la voiture ; on la touche pour l'ouvrir en plein écran, la grossir et choisir un lieu ou une autre commune. Toute rue modifiée dans `StreetPlans.cs` change aussi la carte : ne jamais la redessiner à la main.
  - Chauffeur joueur : au volant de sa voiture, il reçoit aussi des clients du jeu, qui notent la vitesse, les chocs et les amendes. Confort après 10 courses et 4,6 de note. La même paire de joueurs gagne deux fois moins à chaque nouvelle course du jour.
  - Un woro-woro ne sort jamais de sa commune et porte sa couleur : jaune à Cocody, bleu à Yopougon et Treichville, vert à Adjamé, Attécoubé, Marcory et Koumassi, beige à deux bandes marron à Abobo, jaune au bas de caisse bleu à Port-Bouët, orange à Bingerville. Il n'y en a pas au Plateau. Celui que l'on achète ou loue appartient à la commune où l'on se trouve : il s'arrête à sa limite et ne vient pas ailleurs.
  - Sans téléphone, bouton « Trajet » dans la rue : gbaka (100 F + 100 F par commune, départ en 15 s), woro-woro (300 F, 9 s, seulement vers un lieu de la même commune ou chez soi), taxi (300 + 300, 4 s), en liquide. Le gbaka fait perdre la trace à la police ; le taxi et le woro-woro ne s'arrêtent pas pour un joueur poursuivi.
- Conduite refaite le 2 janvier 2027 (le créateur : « tout me dérange », direction, vitesse, freins, caméra, saccades). À la main (`CarInput.IsByHand`), la voiture accélère et freine plus fort, tourne mieux, longe les murs au lieu de s'arrêter et ne se plante plus sur un trottoir ; les pilotes du jeu et la conduite automatique gardent le modèle calme, dont dépendent leurs manœuvres. Modèle visé par le créateur : GTA San Andreas ; départs francs, frein à main qui fait déraper (`CarState.Slide`), caméra collée derrière. Le pouce posé au milieu du volant va tout droit. La caméra est tenue à la voiture, une seule heure par image (`OnlineClient.BeginFrame`), et les corrections du serveur se fondent (`RemoteCar.cs`).
- Voyage rapide entre communes (demandé par le créateur) : bouton « Carte » dans la rue. On touche une commune et l'on y est tout de suite, pour deux fois le prix d'un VTC à la même heure, en liquide ou avec La Vague, sans téléphone. On arrive devant chez soi si l'on y habite, sinon au centre. Pas en voiture, pendant une course ou une commande, ni quand la police suit. Les personnages du jeu continuent de commander des VTC : un chauffeur a toujours des clients.
- UriDeliver (étape 7) : réglages proposés, que le créateur peut changer.
  - On commande de chez soi ou dans la rue, trois plats au plus, dans les maquis et garbadromes de la commune. Livraison : 500 F et 10 F par mètre, plus chère aux bouchons et la nuit. On paie les plats et la livraison à la réception, en liquide ou avec La Vague.
  - Livreurs joueurs d'abord (20 secondes), livreur du jeu ensuite. Il prend la commande au maquis, puis s'arrête à la porte. Il n'entre jamais.
  - Livreur joueur : en ligne et sur sa moto, il reçoit des livraisons ; en voiture, des courses UriGo. Il a 90 secondes pour livrer, puis perd un quart de sa course ; après trois minutes de plus, un autre s'en charge.
  - Moto : Yamadja Cryptonne, une place et un coffre, à acheter (750 000 F neuve, 350 000 d'occasion) ou à louer 3 000 F par jour de jeu. Il faut le permis.
- Autres métiers (étape 10) : cuisine en maquis puis d'hôtel, pêche en pirogue puis vente en gros, dépannage de frigos puis atelier, jardins de villas puis planches de légumes. Ils s'ouvrent par la compétence, pas par un diplôme.
- Location (étape 10) : Expresso 8 000 F, Désiré 10 000 F et Karité 16 000 F par journée de jeu, plus la moto, le woro-woro et le gbaka.
- Réparation et potager (étape 10) : réglages proposés. Pannes surtout après un délestage ; bac potager à 30 000 F, gombo, tomate, piment, aubergine.
- Cuisine et pêche (étape 10) : réglages proposés. Canne à 8 000 F, poissons de 1 000 à 8 000 F, six recettes ouvertes par le niveau.
- Tontine et agent La Vague (étape 10) : réglages proposés, que le créateur peut changer.
  - Tontine entre amis : 3 à 8 membres, 10 000 à 100 000 F par mois, ordre tiré au sort. Le jeu ne paie jamais à la place d'un membre.
  - Guichet : 150 000 F. Commission de 1 à 2 %, erreurs de caisse à sa charge.

# VISION
Jeu web en 3D, pensé pour le téléphone, en ligne, toujours en paysage, sous Unity 6. Une simulation de vie à Abidjan : créer son personnage, se loger, travailler, conduire, se faire des amis. Référence de style et de profondeur : Les Sims 3 sur mobile. Personnages, objets, logos et noms originaux, aucune marque réelle.

# INTERFACE
- Style « Clair », voir les décisions plus haut. Il a remplacé « Verre » (menus sombres et transparents).
- Pas de motifs ni de décor africains forcés dans les menus : Abidjan se voit dans la ville, les lieux et la vie du jeu.
- Utilisable aux pouces en paysage, textes lisibles sur un petit écran, même en plein soleil.

# RÈGLES TECHNIQUES
- Le serveur décide de tout : argent, besoins, achats, loyers, salaires, forfaits, paiements, courses, livraisons et droits. Jamais le téléphone du joueur.
- Chaque paiement est traité une seule fois, même si la connexion coupe.
- Temps commun à tous, sans pause ni accéléré. Sommeil et travail continuent hors ligne.
- Chaque quartier a plusieurs instances d'environ 30 joueurs, en regroupant les amis.
- Fluide sur un Android moyen et avec une 4G instable. Reconnexion automatique.
- Prix, loyers, métiers, meubles, véhicules et forfaits dans des fichiers de données modifiables sans toucher au code.

# LA VILLE
- Tout Abidjan : les 10 communes, la lagune, les ponts et les grands axes, générés depuis OpenStreetMap, à échelle réduite. OpenStreetMap crédité dans le jeu.
- Zones chargées autour du joueur, bâtiments simplifiés au loin.
- Chaque commune a ses règles : hauteur, densité, couleurs, végétation, commerces. Là où OpenStreetMap n'a pas les bâtiments, remplis avec ces règles.
- Monuments faits à la main. Intérieurs seulement pour les lieux utiles.
- Modèles Kenney et Quaternius unifiés : même palette, matériau, échelle et éclairage. À créer exprès : gbaka, woro-woro, taxi, maquis, étals, agences téléphoniques, kiosques La Vague.
- Des habitants gérés par le jeu, pour que la ville vive même avec peu de joueurs.

# PERSONNAGE
- Création complète, basée sur UMA : visage, corps, teint, coiffure, tenue et persona (débrouillard, ambianceur, ambitieux...). Vérifie la fluidité avec 30 personnages à l'écran.
- Besoins : faim, sommeil, hygiène, social, moral.
- Le persona influence les souhaits. Quatre souhaits actifs au maximum, dont deux nés d'un événement, avec récompenses.
- Compétences améliorées par la pratique et par des mini-jeux : cuisine et pêche d'abord, réparation et jardinage ensuite.

# ARGENT ET COMMUNES
- Le joueur choisit sa commune, mais seulement parmi celles que sa somme de départ permet. Il voit le loyer, l'entrée à payer et ce qui lui restera. Les autres sont verrouillées jusqu'à ce qu'il ait les moyens.
- Loyers et prix fondés sur tes recherches réelles, puis équilibrés pour le jeu.
- La commune change aussi les trajets, les délestages et l'ambiance.
- Deux soldes séparés : argent liquide et solde La Vague.
- Cinq métiers au départ, avec grades, dont chauffeur UriGo et livreur UriDeliver.
- Vie locale : tontine, famille qui demande de l'aide, délestages, maquis.

# LOGEMENT
- Quatre options : louer, acheter meublé, acheter vide et équiper, ou acheter un terrain et construire. Le premier logement se choisit à la création, sans téléphone.
- Construction payable par étapes : terrain, fondations, murs, toit, finitions.
- Un seul éditeur sur grille : meubles, murs, portes, fenêtres, sols, toit et peinture, au doigt, avec annuler et refaire. Les maisons vendues sont des plans enregistrés avec cet éditeur.
- Chaque joueur a sa parcelle. Sa façade s'affiche pour les joueurs présents dans la même instance de la rue.

# VISITES
- Seuls les amis peuvent entrer. Deux réglages : ouverte aux amis ou fermée. Fermée par défaut quand le propriétaire est hors ligne.
- Un inconnu ne voit que la façade, et le serveur ne lui envoie pas l'intérieur. S'il touche la porte : « Demander en ami ».
- Le propriétaire peut faire sortir un visiteur. Un ami retiré ou bloqué est remis dans la rue immédiatement.
- Un ami visite et utilise. Il ne peut ni déplacer, ni vendre, ni prendre, ni modifier. Lit et douche sur autorisation. S'il cuisine, il paie ses ingrédients.
- Un objet à plusieurs places se partage. Sinon, il est réservé à celui qui l'utilise.

# SOCIAL ET SÉCURITÉ
- Les joueurs connectés se voient, discutent à proximité et deviennent amis. Lieux de rencontre : maquis, marché, plage, travail.
- Comptes et profils. Blocage, signalement et filtre de messages dès la première version en ligne, toujours accessibles hors du téléphone du jeu, car des mineurs joueront.

# TÉLÉPHONE
- Un vrai téléphone à l'écran : Contacts, Téléphone, Messages, La Vague, UriGo, UriDeliver, UrImmobilier, Mon réseau (crédit, forfait, conso).
- Toutes ces applications sont verrouillées tant que le joueur n'a pas acheté une puce dans une agence, payée en liquide. Une agence proche du premier logement, indiquée par un objectif.
- Sans puce, il peut quand même parler aux gens autour de lui et les demander en ami.
- Appels et messages privés entre amis seulement. Messages reçus aussi hors ligne.
- Appels vocaux : compare les services possibles et leur coût mensuel, puis attends mon choix. En attendant, l'appel est un échange de texte en direct.
- Une application pas encore prête s'affiche « Bientôt disponible ».

# RÉSEAUX ET FORFAITS
- Trois opérateurs fictifs, avec agences, logos et couleurs différents des vraies marques :
  Mandarine, « Pressé jusqu'à la dernière unité » : meilleure couverture, le plus cher.
  ATN (Attends Toujours Network), « Restez en ligne. Longtemps. » : gros forfaits, saturé le soir.
  Bouj, « On bouge. Le réseau aussi. » : le moins cher, couverture faible par endroits.
- Chaque puce donne un numéro fictif, impossible à confondre avec un vrai. Deux puces au maximum.
- Forfaits jour, semaine et mois : messages, appels, internet ou mixte, payés en argent du jeu uniquement, en agence ou avec La Vague.
- Vers un autre réseau, c'est plus cher, et le prix s'affiche avant l'envoi ou l'appel. Recevoir est gratuit.
- Les applications consomment de l'internet. Un petit quota gratuit par jour évite de bloquer un joueur sans argent. Recevoir de l'argent et consulter son solde ne consomment rien.
- Ne jamais perdre un message ni débiter un appel échoué.

# LA VAGUE
- Application de paiement, parodie originale : nom, logo, couleurs et mascotte différents de la vraie marque. Slogan : « Ton argent va et vient. »
- Marche avec les trois opérateurs, sans supplément entre réseaux. Compte gratuit, ouvert dès l'achat d'une puce.
- Dépôt et retrait gratuits dans une agence La Vague. Réception gratuite. Envoi à un ami : 1 % de frais, affichés avant de valider.
- Paiement sans frais par QR code dans les commerces et maquis.
- Paie aussi : loyer, courant, eau, télé, crédit et forfaits, UriGo, UriDeliver, UrImmobilier. Fournisseurs aux noms fictifs. Salaires reçus au choix en liquide ou sur La Vague.
- Gbaka, woro-woro et petits étals : liquide seulement.
- Historique, reçus et demande d'argent à un ami.
- Plafond mensuel bas au départ, relevé après une vérification d'identité fictive en agence. Aucun vrai document demandé.
- Aucun lien avec un vrai compte. Ne jamais demander un vrai code secret ni un vrai numéro.
- Envois entre amis seulement, nom du destinataire affiché avant de valider. Annulation possible pendant 5 minutes si l'argent n'est pas dépensé.
- Pas d'envoi pour un compte tout neuf, et alerte sur les transferts répétés vers le même joueur.
- Métier plus tard : agent La Vague, avec son kiosque et une commission.

# URIMMOBILIER
- Acheter : photos, commune, prix, surface, pièces, équipé ou non. Filtres et visite avant achat.
- Résidences meublées pour un temps limité : prix par nuit selon la commune et le standing, multiplié par la durée choisie, avec une remise pour les longs séjours. Total affiché avant de payer.
- Le locataire utilise la résidence et y reçoit ses amis, mais ne modifie rien. Rappel avant la fin, prolongation possible. À la fin, il retourne à son logement et ses affaires sont conservées.

# CONDUITE
- Tout joueur avec le permis (mini-jeu) et un véhicule conduit librement dans la ville.
- Direction à gauche, accélérateur et frein à droite, klaxon. Conduite arcade, aide réglable, caméra derrière le véhicule.
- Les amis montent selon les places. Le propriétaire peut prêter sa voiture et la récupérer.
- Moto, citadine d'occasion, berline, 4x4, puis gbaka et woro-woro comme outils de travail.
- Carburant, usure, panne, garage, peinture. Bouchons, feux, péage, contrôles et amendes.
- Les voitures des joueurs se traversent. Impossible de renverser un piéton : la voiture freine seule.
- Quartiers préchargés dans la direction du véhicule, vitesse limitée si le téléphone ne suit pas.

# RÈGLES COMMUNES À URIGO ET URIDELIVER
- Une demande va d'abord aux joueurs proches qui font ce métier, puis à un travailleur géré par le jeu après 20 secondes. Les joueurs reçoivent aussi des clients gérés par le jeu.
- Le travailleur se met en ligne ou hors ligne quand il veut, accepte ou refuse. Note et pourboire à la fin.
- Paiement en liquide ou avec La Vague.
- Anti-triche : gains réduits si les deux mêmes joueurs enchaînent, pas de paiement si le trajet n'est pas fait.
- En cas de déconnexion, le client n'est pas débité et un autre prend le relais. Deux joueurs dont l'un a bloqué l'autre ne sont jamais mis ensemble.

# URIGO
- Client : destination, prix affiché avant de commander, voiture suivie sur la carte, trajet à bord. Il peut passer le trajet seulement avec un chauffeur géré par le jeu.
- Chauffeur : permis et voiture achetée, ou louée contre une recette journalière. Gains moins commission, carburant et entretien. Une bonne note débloque UriGo Confort.
- Prix selon la distance, l'heure et les bouchons.
- Gbaka, woro-woro et taxi restent disponibles sans téléphone : moins chers, moins pratiques.

# URIDELIVER
- Client : choisit un maquis ou un restaurant, commande et suit le livreur sur la carte.
- Livreur : métier à moto, permis obligatoire. Il récupère la commande et la livre à la porte, sans entrer s'il n'est pas ami. Gains selon la distance et le délai.

# ORDRE DE TRAVAIL
1. Un studio à Yopougon : personnage UMA animé, lit, cuisine, douche, besoins.
2. Deux téléphones réels qui se voient marcher dans la même rue.
3. Comptes, amis, discussion de proximité, blocage, signalement, maquis.
4. Téléphone du jeu : agence, puce, contacts, messages, appels en texte, forfaits. La Vague : dépôt, retrait, envoi, crédit, QR code au maquis.
5. Location, placement des meubles, visites entre amis, puis UrImmobilier : achat meublé ou vide, et résidences. Loyer et factures avec La Vague.
6. Conduite : une voiture sur une route, puis un ami passager.
7. UriGo, puis UriDeliver : travailleur géré par le jeu d'abord, puis entre deux joueurs.
8. Murs, terrain et construction par étapes.
9. Les autres communes, avec le même outil que Yopougon.
10. Tontine payée avec La Vague, agent La Vague, autres métiers et mini-jeux, plusieurs voitures à louer.
Plus tard : appels vocaux, colocation, mariage, enfants.

# MÉTHODE
- Une étape à la fois.
- À chaque étape : captures en paysage, et ce qui ne marche pas encore. À la fin : jeu web à tester et images par seconde mesurées.
- Teste les refus autant que les réussites :
  Maison : inconnu à la porte, ami qui déplace un meuble, ami retiré pendant la visite, fin de séjour pendant l'absence du joueur.
  Téléphone : joueur sans puce, forfait épuisé, message vers un autre réseau, destinataire hors ligne.
  La Vague : solde insuffisant, plafond atteint, envoi annulé, coupure pendant un paiement, double appui sur Payer.
  Métiers : chauffeur ou livreur déconnecté.
- Demande-lui avant toute dépense, tout abonnement ou tout choix difficile à annuler.

---

Ce qui suit est son cahier des charges des commerces et des véhicules, à faire à sa place dans l'ordre ci-dessus.

# COMMERCES ACCESSIBLES : À FAIRE D'ABORD
- Liste tous les centres commerciaux et boutiques déjà présents dans le jeu : nom, commune, position, intérieur existant ou non.
- Pour chacun, recherche ce qu'il propose vraiment (types de magasins, restauration, loisirs, services) et donne-moi un tableau avec tes sources. Si tu ne trouves rien de fiable, dis-le et propose un contenu plausible.
- Remplace chaque nom et logo réel par une parodie. Aucun vrai nom, logo ou slogan visible dans le jeu, y compris ceux venus d'OpenStreetMap.

# CENTRES COMMERCIAUX
Base de départ, à compléter avec tes recherches :
- Cosmos Yopougon devient « Galaxie Yop » : supermarché, fast-food, cinéma, salle de jeux, banque, centre médical, boutiques, parking. À faire en premier.
- Playce Marcory devient « La Plasse » : hypermarché, parfumerie, jouets, mode, fast-food.
- Cap Sud devient « Cap Sous » : hypermarché, mode haut de gamme, bijouterie, librairie, espace restauration.
- Abidjan Mall devient « Babi Mall » : déco et meubles, mode, restaurants, aire de jeux.
- Cap Nord devient « Cap Perdu », Prima Center devient « Primo Center » : contenu selon tes recherches.
Enseignes parodiques : Rond-Point (hypermarché), Tombola (supermarché), Burger Roitelet (fast-food), Hugo Stagiaire (costumes), La Longue Récré (jouets), Fracas (livres et high-tech), Baleine Déco (meubles), Modestic (cinéma).
Ajoute les grands marchés d'Adjamé, Treichville et Cocody, avec négociation du prix.

# INTÉRIEURS ET ACHATS
- On entre à pied par la porte. Chargement court, plusieurs instances d'environ 30 joueurs, amis regroupés.
- Boutiques fermées ou décoratives clairement signalées. Horaires d'ouverture, vendeurs gérés par le jeu.
- On prend un article en rayon ou on ouvre le catalogue : photo 3D, prix, effet, essayage pour les vêtements. Panier, puis caisse en liquide ou avec La Vague.
- Chaque achat sert à quelque chose :
  Supermarché et marché : ingrédients pour cuisiner, hygiène, ménage.
  Mode, bijoux, coiffure : apparence du personnage, compatible UMA.
  Meubles et high-tech : objets à placer chez soi avec l'éditeur, livrés à domicile.
  Fast-food et restaurants : faim, social, commandes UriDeliver.
  Cinéma et salle de jeux : moral, à plusieurs entre amis.
  Pharmacie et centre médical : santé et besoins. Banque : crédit auto et immobilier.
- Le serveur vérifie prix, stock et solde. Reçu, retour possible pendant une journée de jeu. Un sac plein bloque l'achat avant le paiement.
- Vendeur devient un métier.

# CONCESSIONNAIRES
- Showrooms à visiter : tourner autour du véhicule, s'asseoir dedans, ouvrir les portes, choisir couleur et jantes, essai sur un court trajet.
- Neuf en concession. Occasion moins chère dans un parc « Au revoir la France » : kilométrage, état et défauts affichés, réparations à prévoir.
- Achat comptant ou à crédit : apport, mensualités et coût total affichés. Rappels, puis reprise du véhicule après plusieurs impayés.
- Permis obligatoire pour conduire, carte grise et plaque fictives, assurance. Reprise de l'ancien véhicule. Livraison au domicile.
- Prix fondés sur tes recherches en Côte d'Ivoire, puis équilibrés avec les salaires du jeu.

# MARQUES PARODIES
- Tontonya (d'après Toyota) : berline Karité, SUV Ravi, pick-up Hiluxe, grand 4x4 Croisé.
- Soussouki (Suzuki) : citadine Expresso, compacte Souple, petite berline Désiré, idéale pour UriGo.
- Yundemain (Hyundai) et Kiadi (Kia) : berlines et SUV familiaux.
- Repneau (Renault) et Peujo (Peugeot) : citadines et utilitaires.
- Mitsoubliée (Mitsubishi) : pick-up et 4x4.
- Mercidès (Mercedes) et BMV, « Bientôt Ma Voiture » (BMW) : haut de gamme.
- Yamadja (Yamaha) : motos et scooters, dont ceux d'UriDeliver.
- La parodie est dans le nom et le caractère. La carrosserie, la calandre et le logo sont des créations originales : ne copie aucun modèle réel.

# QUALITÉ DES VÉHICULES
- Pas de voitures faites de cubes ni assemblées par script. Compare trois sources : modèles sous licence libre, packs payants, modèles créés sur mesure. Donne qualité, licence et prix, puis attends mon choix.
- Chaque véhicule : proportions justes, arrondis propres, vitres transparentes, phares et feux qui s'allument, plaques, rétroviseurs, portes qui s'ouvrent, volant et roues qui tournent, suspension, habitacle visible.
- Le conducteur et les passagers sont bien assis, mains sur le volant, sans traverser la carrosserie.
- Version proche de 15 000 à 25 000 triangles, puis deux versions simplifiées. Textures partagées. Peinture modifiable. Saleté et rayures visibles selon l'état.
- Commence par UNE voiture de référence, la Tontonya Karité. Envoie-moi des captures de face, de côté, de trois quarts et de l'intérieur. N'en fais aucune autre avant mon accord.

# ORDRE
1. Liste des commerces déjà intégrés, recherches et noms parodiques.
2. Une seule boutique complète : entrer, choisir, payer, recevoir l'objet.
3. Galaxie Yop avec supermarché, mode, meubles, fast-food et cinéma.
4. Voiture de référence, puis un premier showroom, après l'étape Conduite.
5. Autres véhicules, occasion, crédit.
6. Autres centres et marchés, commune par commune.

# TESTS
Solde insuffisant, coupure pendant le paiement, double appui sur Payer, deux joueurs sur le dernier article, sac plein, magasin qui ferme avec des clients dedans, essai sans permis, mensualité impayée. Captures en paysage et images par seconde à chaque étape.
