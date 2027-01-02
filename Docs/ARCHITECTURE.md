# Architecture en ligne

## Qui décide

Le téléphone affiche et demande. Le serveur décide de l'argent, des besoins, des loyers, des achats, des positions et des messages.
Chaque action porte un numéro : renvoyée après une coupure, elle n'est appliquée qu'une fois.

## Maison et rue

Le serveur fait vivre chaque logement. Il envoie au téléphone la situation du joueur toutes les 2 secondes,
le logement et les gestes des habitants seulement quand ils changent. Le téléphone en garde une copie, qui sert à l'affichage et jamais à décider.
Sans logement, la carte s'ouvre. L'hébergement gratuit chez un parent n'est proposé qu'à ceux qui ne peuvent plus rien payer.
Le joueur est soit chez lui, soit dans la rue de sa commune. Chaque commune a son propre plan (`StreetPlans`) : sols, objets et lieux nommés. Le serveur et le téléphone lisent le même fichier : le premier pour les trajets, le second pour le dessin. **Modifier un plan impose d'augmenter `Protocol.Version`**, sinon un ancien téléphone verrait des murs ailleurs.

Bâtiments, véhicules, arbres et commerces sont modélisés dans Blender par les scripts d'`Outils/blender` (voir son LISEZMOI). `Landmarks` et `LandmarksPlaces` les posent et y ajoutent les enseignes. `Shapes` affiche une version allégée au-delà de 24 m.

Ponts et échangeurs sont des tabliers (`StreetDeck`) dessinés par `LandmarksRoads` : on passe dessous, on ne monte pas dessus. Un tablier trop bas pour laisser passer quelqu'un bloque le chemin, une trémie aussi.

Les enseignes viennent d'une planche produite par `Outils/enseignes.py`. Les noms sont des clins d'œil : ni vraie marque, ni logo.

## Personnages

Une apparence tient en 34 octets : des numéros dans des listes, la taille en centimètres, le poids en kilos et 19 curseurs (`PlayerLook`).
`Person` assemble le corps, les cheveux et les vêtements en un seul maillage, sans la peau cachée sous le tissu, puis passe à une version légère au-delà de 9 m.
`BodyMeasures` traduit le poids en corpulence ; le serveur ramène taille et poids dans les limites.
Les morceaux sont préparés par `Outils/Uma` (voir son LISEZMOI).

## Souhaits

Le persona choisi à la création pèse sur le tirage : ses deux thèmes reviennent cinq et trois fois plus souvent, et ceux des traits un peu plus (`Wishes.cs`).
Le serveur tire les souhaits, compte ce qui est fait (`World.Report`) et verse la récompense. Le téléphone affiche et peut demander à en changer un.

Certains souhaits ne sont jamais tirés : ils naissent d'un événement (`World.Inspire`), passent devant et prennent la place du souhait ordinaire le moins avancé. Deux au plus à la fois. `Wish.ByFeeling` relie une émotion à son souhait ; une dispute, une panne, un impayé et un ami perdu de vue les appellent directement. Quand `CanCome` devient faux, le souhait s'efface sans récompense.

## Rêve de vie

`Core/Dream.cs` : douze rêves, chacun en trois pas. Un pas se compte (`Deed`, annoncé à `World.Report`) ou se constate (`Measure`), et reste acquis une fois franchi. `Dreams.Proposals` en propose trois selon le persona et les traits, de thèmes différents ; le calcul ne dépend que de la partie, donc le téléphone et le serveur trouvent les mêmes.

- Chaque souhait, chaque pas (40) et chaque rêve (150) donnent du bonheur. Les pas déjà vrais au moment du choix ne rapportent rien : changer de rêve n'enrichit pas.
- Le bonheur achète des avantages (`Perk`), pour toujours, sauf « Journée de rêve », qui se reprend chaque jour. Jamais d'argent en échange.
- Un rêve réalisé en appelle un autre. Quand tous sont vécus, les plus anciens reviennent : pas de fin.

Actions : `ChooseDream` et `TakePerk`. Rêves et avantages voyagent par leur rang : on ajoute à la fin. Côté jeu : `DreamPanel` et la première ligne de `WishList`.

Le protocole est à la version 27 depuis la réunion des commerces, de l'hôpital, des maisons de luxe et de la vie des personnages.

Un rêve, un trait ou une émotion qui parle d'un meuble regarde son `Kind`, jamais son `Id` : une enceinte de luxe vaut une radio.

## Caractère et émotions

`Core/Trait.cs` : 21 traits, dont huit couples de contraires. Le joueur en choisit trois, une seule fois (`World.ChooseTraits`, `ActionKind.ChooseTraits`) : à la création, ou à la première connexion pour un personnage d'avant. Un trait peut changer la vitesse d'un besoin, l'apprentissage, la durée ou la force des émotions, et le tirage des souhaits. Chacun a une habitude, une `Activity` que le joueur ne peut pas commander.

`Core/Emotion.cs` : une émotion a une cause, des points d'humeur et une durée. Celles sans durée (`While`) tiennent tant que leur condition est vraie ; le téléphone les recalcule lui-même. Les autres naissent dans `World.Report`, à la fin d'un meuble, d'une discussion ou d'un mini-jeu. Quatre au plus à la fois.

- Rien n'existe avant le choix des traits : un ancien personnage vit comme avant.
- Les émotions n'avancent et ne comptent que lorsque le joueur est connecté.
- Humeur d'au moins 80 : compétences une fois et quart plus vite, et 10 % de plus sur la journée de travail, fixés au départ. Moins de 40 : compétences plus lentes d'un quart.
- `AutonomyPlanner` : les besoins d'abord, puis les meubles aimés et les habitudes, une toutes les deux heures de jeu au plus. Autonomie coupée (`World.IsFree`) : seulement les besoins sous 30, tant que le joueur est là.

Dans les paquets, traits et émotions voyagent par leur rang : on ajoute à la fin des listes, on ne change pas leur ordre. Côté jeu : `TraitPicker` (le choix), `CharacterPanel` (« Mon caractère ») et la pastille au-dessus de `LifeCard`.

## Voisins

`Core/Neighbour.cs` : les huit voisins (nom, métier, trois traits, répliques) et les sujets (`Topic`) avec les traits qu'ils touchent en bien ou en mal. Les mêmes voisins pour tout le monde.

`Core/Bond.cs` : l'histoire de chaque joueur avec eux, gardée dans sa partie. `Bond` tient l'amitié de 0 à 100, les traits découverts et quatre souvenirs au plus. `Neighbours` décide de tout : ce qu'on peut dire (`WhyCannotSay`), le résultat (`Settle`), qui passe le soir, l'appel, l'invitation et la soirée au maquis.

- Chances qu'un sujet plaise : 70 %, puis 22 points par trait du voisin concerné, 8 par trait en commun, 15 si le joueur a le bon trait, et un peu selon l'humeur et les souvenirs. Entre 8 et 96 %.
- Chaque sujet compte une fois par jour de jeu et par voisin. Discuter sans rien choisir rapproche doucement.
- Un reproche mal pris fâche trois jours. D'ici là, il ne reste que les excuses, sur place ou au téléphone.
- « Prendre des nouvelles » découvre un trait de plus.
- Le voisin vient de lui-même le soir. On l'invite dès 10 d'amitié, on le retrouve au maquis dès 30.

Le téléphone reçoit les relations dans le paquet `Neighbours`, quand `Neighbours.Version` change. Voisins et sujets y voyagent par leur rang : on ajoute à la fin. Côté jeu : `NeighbourPanel` (en touchant le voisin chez soi) et `PhoneNeighbours` (les contacts).

Entre joueurs, `Serveur/Gestures.cs` : saluer ou danser à six mètres au plus, jamais avec quelqu'un de bloqué. Le même geste rendu dans les vingt secondes fait du bien aux deux, une fois par minute au plus. `BodyGesture` ajoute le geste sur les os, par-dessus l'animation.

## Quartier

`Core/Quarter.cs` : ce que les voisins vivent entre eux, sans le joueur. `Core/Trade.cs` : leurs métiers.

- **Journées** : `WhereIs` ne dépend que du jour, de l'heure et du voisin. Le téléphone et le serveur trouvent la même chose sans rien s'envoyer.
- **Décisions** : `NewDay`, sur le serveur, une par voisin et par jour. Des dés à part (`dice`) : la vie du quartier ne change pas les autres tirages. Une seule nouvelle par jour ; hors connexion, trois en tout, puis le quartier attend.
- **Événements** : `Pending` ouvre `noces` ou `brouille` quand le joueur est disponible. Les prénoms y sont mis par `Fill`. L'effet d'un choix passe par `Celebrate`, `MakePeace`, `TryPeace`, `TakeSide` ou `Forget`.
- **Rencontres** : `Cross`, après le marché ou le maquis, une fois par jour.
- **Paquet** : à la suite de `Neighbours`. Voisins, métiers et causes de dispute y voyagent par leur rang : on ajoute à la fin. Les amitiés entre voisins restent sur le serveur.

## Études et métiers

Tout le monde commence avec `StartPoint.Default` : 300 000 F et le bac. Les diplômes, leurs prix et leurs hausses de salaire sont dans `Degrees.cs`, les métiers dans `Careers.cs`.
Le joueur a un niveau par filière : changer de filière ne retire rien, mais oblige à repartir du BTS. Le serveur encaisse l'inscription et compte les cours.

## Maquis

Les places viennent des tables du plan (`StreetMap.Seats`) ; leur numéro est le même sur tous les téléphones. Le serveur refuse une place prise, encaisse une seule fois et sert six secondes.
Offrir à boire ne coûte qu'à celui qui offre. La carte est dans `Dishes.cs`, sans alcool.

## Faim et hôpital

Les règles et les réglages (facture, remboursement, délai) sont en haut de `Hospital.cs`. Le compteur n'avance que si le joueur est connecté, la faim à zéro, hors prison, travail et sortie.
Dans la rue ou chez un ami, la faim peut donc descendre jusqu'à zéro ; au travail et en sortie, on se dépanne toujours (`SimAgent.KeepGoingOutside`). Chez soi, l'habitant sans ordre mange tout seul.
`Serveur/Hospitals.cs` sort le joueur de là où il est et le ramène chez lui, ou dans la rue sans logement. Ses étoiles restent. La dette est à part de `World.Debt` : elle ne mène pas à l'expulsion. L'écran du réveil revient tant que `LeaveHospital` n'est pas arrivé.
Le bénéfice des commerces et les ventes trop grosses vont sur La Vague ; la facture prend dans les deux soldes, puis devient une dette.

## Police et prison

Les règles (indices, étoiles, peines, casier) sont dans `Law.cs`, calculées par le serveur. Chaque journée de métier illégal laisse des indices ; un témoin ou trop d'indices donnent une étoile, qui s'efface par journée tranquille.
`Serveur/Police.cs` fait patrouiller un policier par rue, plus un par étoile du joueur le plus recherché. Ils voient à 20 mètres, arrêtent en trois secondes à portée de main, et n'arrêtent que quelqu'un que le serveur a déclaré recherché.
Les policiers passent par les mêmes messages que les joueurs (`RemotePlayer.IsOfficer`). La prison est un plan de plus, `StreetMap.PrisonId`.

### Commissariats et prison

Chaque commune a son commissariat. Le bâtiment est dans la rue ; l'intérieur est un plan commun (`StreetPlans.Station`), avec un quartier par commune (« commissariat-yopougon »). `StreetPlace.Use` dit ce qu'un lieu permet : le téléphone affiche une pastille (`PlaceMenu`), le serveur vérifie la distance (`Serveur/Justice.cs`).

- Plainte pour vol : gratuite, réponse le lendemain, 45 % de chances de retrouver l'argent. Elle suit l'arnaque et le vol à la tire (`LifeEvents`).
- Plainte contre un joueur croisé récemment : une par jour. Elle ajoute des indices seulement s'il y en a déjà contre lui ; un innocent ne risque rien et n'est pas prévenu. Le plaignant reçoit toujours la même réponse.
- Une personne recherchée peut se rendre à l'accueil. On n'entre ni ne sort en pleine poursuite.
- En prison (`PrisonActivity`) : menuiserie, couture et potager enlèvent une minute de peine, avec une pause commune ; football, cantine, douche, lecture et causerie entretiennent les besoins. Neuf détenus gérés par le serveur font de même.
- Visite d'un ami détenu : devant la maison d'arrêt, à Yopougon, avec un repas à 2 000 F.

Pas encore fait : caution, avocat, plainte par téléphone, animations propres à chaque occupation (un travail reprend le geste des mains existant).
D'après une simulation de six mois, un métier illégal rapporte presque rien une fois comptées les arrestations.

## Téléphone et La Vague
`Core/Telecom.cs` contient les données : trois opérateurs, trois appareils et les forfaits. `Core/Phone.cs` tient l'appareil, les puces, le quota gratuit du jour, le forfait et le crédit. `Core/Wave.cs` tient le solde (sans plafond), les frais, l'annulation et le blanchiment. Ces règles tournent sur le serveur ; le téléphone du joueur ne fait que les afficher.

`Core/Online/Kiosks.cs` place dans chaque commune trois agences d'opérateur et une agence La Vague. Acheter un appareil, une puce, déposer ou retirer exige d'être à moins de 4,5 mètres du comptoir. Un forfait et du crédit s'achètent aussi à distance, avec La Vague.

`Serveur/Phones.cs` relie deux joueurs : messages privés gardés pour un ami hors ligne (40 par conversation), appels en texte facturés à la minute, envois d'argent. Un envoi écrit les deux comptes dans la foulée, refuse la même somme au même ami pendant dix secondes et s'annule pendant cinq minutes si l'ami n'a pas dépensé l'argent. La voix viendra remplacer le texte des appels quand un service sera choisi.

Le liquide porté sur soi s'arrête à 10 000 000 F (`World.CashLimit`). Des espèces reçues passent par `World.Earn` : ce qui dépasse est perdu, et le joueur en est averti une fois par heure de jeu au plus. Une vente ou un remboursement passe par `World.EarnSale` : en espèces si la somme tient sur soi, sinon payée en entier sur La Vague, ou gardée dans `waitingCash` tant que le joueur n'a pas de compte. Pendant un déménagement, la limite est levée le temps de payer l'entrée avec la caution rendue.

## Magasins

`Resources/commerces.txt` décrit magasins, rayons et articles ; le jeu et le serveur lisent le même fichier. Le serveur (`Serveur/Shops.cs`) tient un stock commun à tous les exemplaires du magasin, vérifie sac, stock, prix et solde, puis encaisse. Le panier reste sur le téléphone ; il porte un numéro tiré au moment de payer, si bien qu'un double appui ou une coupure ne le fait pas payer deux fois. Côté jeu : `ShopMenu` (rayon, caisse, retours) et `BagPanel` (le sac, 12 places).

Les vêtements (lignes `habit`) sont des articles comme les autres, écrits « emplacement.modèle.couleur » (`Garment`). `Closet` retient ce que le joueur possède ; le serveur refuse de porter autre chose (`ActionKind.Wear`) et envoie la nouvelle tenue à ceux qui sont autour. En friperie, il tire le stock du jour et le prix secret du vendeur, et compte les offres (`ActionKind.Haggle`). Côté jeu : `Outfit` (photos teintes), `FittingRoom` (essayage) et `ClosetPanel` (garde-robe, à la maison).

Le protocole est à la version 12 : les anciennes versions du jeu ne peuvent plus se connecter.

## Tontines et guichet

- **Tontine entre amis** (`Circle`, `Serveur/Tontines.cs`) : 3 à 8 amis, une cotisation fixe, un membre servi à chaque fin de mois dans un ordre tiré au sort. Tout passe par La Vague, même pour ceux qui sont hors ligne. L'argent va toujours d'un joueur à un autre : le jeu n'avance rien, sinon deux comptes complices en fabriqueraient. Qui manque une cotisation la doit ; elle part au mois suivant s'il a l'argent, et ses retards se voient. Elle est rangée dans le compte de l'organisateur et n'avance que si un membre est connecté.
- **Tontine du quartier** (`Tontine`) : cinq voisins du jeu, 25 000 F par mois.
- **Guichet d'agent** (`WaveDesk`, `Serveur/Desks.cs`) : 150 000 F, compte vérifié et casier vierge. Le serveur invente les clients ; le téléphone montre leurs billets. Il en manque dans environ un dépôt sur sept, et un sur huit cache un faux billet, sans bande argentée. Commission de 1, 1,5 puis 2 % selon le grade. Un vrai joueur rapporte une commission par jour au plus. L'argent sale ne sort pas par ce guichet. S'éloigner du kiosque le ferme.

## Compétences et mini-jeux

- **Compétences** (`Skills`) : cuisine, pêche, réparation, jardinage, de 0 à 10. Elles montent en pratiquant, plus vite quand on réussit.
- **Le partage** (`Pastimes`, `Serveur/Pastimes.cs`) : le mini-jeu tourne sur le téléphone et rend une note de 0 à 100. Le serveur prend les provisions, choisit le poisson, décide des gains, et compte zéro pour une note rendue trop vite. Un client modifié peut donc avoir toujours la meilleure note, jamais plus.
- **Cuisine** (`Recipes`, `CookScreen`) : toucher sa cuisinière ouvre six recettes. Chaque geste est un trait à arrêter dans le vert. « Cuisiner sans jouer » garde l'ancien plat rapide.
- **Pêche** (`Fish`, `Shore`, `FishScreen`) : au bord de l'eau, dans sept communes. Le thon et le barracuda ne sont qu'à Port-Bouët. Une prise coûte 10 points d'énergie : c'est ce qui limite les gains d'une journée.
- **Réparation** (`Repairs`, `RepairScreen`) : une panne d'appareil électrique par jour au plus, quatre fois plus probable au lendemain d'un délestage. On rebranche quatre fils contre la montre, pièces à 4 % du prix, ou on paie un technicien à 18 %. L'état de panne voyage avec le meuble.
- **Jardinage** (`Garden`, `GardenScreen`) : un bac potager par logement et quatre cultures. Un arrosage par jour fait pousser d'un jour ; la qualité moyenne des arrosages fait la récolte, de 40 à 100 %. Les modèles `garden_*` montrent la pousse dans la maison.

- **Métiers de savoir-faire** (`Job.Craft`) : deux par compétence, sans diplôme. Le premier s'ouvre au niveau 2 ou 3, le second au niveau 6 ou 7, souvent à son compte. Une journée de travail donne 25 points.

## Visites entre amis
- L'habitant d'une maison et ses visiteurs vivent dans la même partie (`World`) : celle de l'hôte, sur le serveur. Un visiteur est un `SimAgent` de plus, relié à sa propre partie (`Own`) pour ses besoins, son argent et ses messages (`Core/Visits.cs`).
- Le plan et les meubles ne partent que vers ceux qui sont dans la maison (`Serveur/Visits.cs`). Un inconnu reçoit la rue et le nom de la commune, rien d'autre.
- Un visiteur se sert des meubles, marche et parle. Meubler, vendre ou toucher aux murs agit toujours sur sa propre maison, jamais sur celle de l'hôte.
- Une amitié retirée, un blocage, un déménagement ou le départ de l'hôte remettent les visiteurs dans la rue de la commune.
- Les portes (`Core/Online/Doors.cs`) sont calculées des deux côtés à partir du plan de la rue et de l'identifiant du joueur : rien de plus à transmettre.

## UrImmobilier
- Les prix partent du loyer de la commune (`Core/Estate.cs`). Achat, vente et séjours passent par `Serveur/Housing.cs`.
- Pendant un séjour en résidence, le vrai logement est mis de côté dans `SaveData.main`, avec ses murs, ses meubles et sa facture. Il revient tel quel à la fin, même si le joueur est absent.
- La visite avant achat se fait sur le téléphone, avec un plan construit sur place : aucune donnée d'un autre joueur n'est utilisée.

Le protocole passe à la version 9.


## Plan de la maison et éditeur

Tout le logement tient dans une grille (`HouseGrid`), un mètre par case, qui sert aux trajets, à l'affichage et à la sauvegarde.

- **Case** (`Cell`) : `X`, `Y` et `Level`, le niveau : 0 au sol, 1 et 2 pour les étages, -1 pour le sous-sol. `LowestLevel` et `HighestLevel` disent quels niveaux sont construits ; une maison de plain-pied garde 0 et 0. L'éditeur refuse de dessiner sur un niveau qui n'est pas construit, et à l'étage il faut une pièce dessous.
- **Sol** : une case fait partie de la maison si elle a un sol (`SetFloor`). Aux autres niveaux que 0, on ne marche que sur un sol.
- **Mur** (`WallEdge`) : le bord entre deux cases, avec son aspect (`WallLook`) : plein, porte ou fenêtre, le modèle, et la peinture de chaque côté. On passe par les portes.
- **Passage d'un niveau à l'autre** : `Grid.Link(case, case)` relie deux cases, `Unlink` les sépare. Les trajets le suivent seuls. Il ne s'enregistre pas : `HomeTemplate.AddPassages` le remet d'après `World.Parts`, avec les marches et la trémie (`IsWell`, où l'on ne pose rien) et les arrêts de l'ascenseur (`Lift`, qui s'arrête sans courant). L'escalier est au même endroit dans toutes les maisons de luxe : on ajoute donc un étage sans toucher au reste.
- **Terrasse** : un sol `Finish.Deck` est dehors (`IsRoom` faux) : ni toit, ni façade. Son bord est un mur `WallKind.Rail`.
- **À l'écran** : le niveau montré est toujours à la hauteur zéro (`HouseView.HeightOf`). Les façades du dessous, le jardin et le quartier descendent ; rien d'autre n'a à connaître les hauteurs. `FloorPicker` choisit l'étage, chez soi, en visite et avant d'acheter
- **Meuble** : `Origin.Level` donne son niveau.
- **Enregistré et envoyé** : `SaveData` et `SaveData.Place` portent `floors`, `walls`, `roof`, `lowestLevel` et `highestLevel`. Chaque élément a un `level`.

Un geste de l'éditeur est un `Stroke` : l'outil, le modèle, un départ et une arrivée. `World.Prepare` le joue sur une copie et rend la maison d'après, le prix ou la raison du refus. Le téléphone s'en sert pendant que le doigt glisse, le serveur refait le même calcul avant d'accepter (`World.Draw`).

- Un locataire change murs, portes, fenêtres, sols et peinture. Agrandir et changer le toit demande d'être propriétaire. Le terrain gagné se paie au prix de la commune, avec de l'argent propre, et s'ajoute à la valeur du logement.
- Il faut toujours pouvoir entrer, et personne ne doit se retrouver enfermé.
- Le choix d'un escalier ou d'un ascenseur est un geste comme un autre (`EditTool.Stairs`, `EditTool.Lift`), payé par volée ou par cabine et gardé dans `HouseGrid`.
- Un objet accroché (`Furniture.IsLoose`) ne prend pas la case : un meuble peut être dessous. Il faut un mur plein derrière lui, et le décrocher avant de casser ce mur.
- La couleur d'un meuble est un rang dans `FurnitureDefinition.Shades`, 0 = celle du modèle. Elle voyage avec la rotation (`Protocol.TurnAndShade`). Au dessin, seule la matière `Dye` du modèle est changée (`Shapes.Dyed`).
- Annuler et refaire (40 gestes, meubles compris) rendent l'argent là d'où il venait. L'historique vit sur le serveur ; il s'efface quand on change de logement, et un geste de plus de quatre heures de jeu ne s'annule plus.

## Maisons dans la rue

Chaque commune a de 10 à une vingtaine de parcelles (`Core/Online/Plots.cs`), calculées à partir du plan de la rue : les cours, les villas, et le premier rang de bâtiments autour du plan quand on peut aller à pied devant. Aucun plan n'a été modifié.

- Un joueur prend une parcelle en entrant dans la rue de sa commune (`Serveur/Facades.cs`), toujours la même si elle est libre. Il la garde quand il rentre chez lui, pour qu'on puisse venir frapper, et la perd en déménageant ou en quittant le jeu. Quand tout est pris, un propriétaire passe avant un locataire.
- Les commerces des joueurs prennent des parcelles de la même façon (`Serveur/Businesses.cs`), quand leur patron arrive dans la rue. Ils passent avant la maison d'un locataire. Leur bâtiment est un modèle (`commerce_…`) ; le serveur n'envoie que son nom et celui du patron, jamais ses comptes.
- Le serveur n'envoie que le dehors (`Facade.Of`) : forme, murs extérieurs, ouvertures, peinture de la façade et toit. Cloisons, sols, meubles et sous-sol ne partent pas. Un joueur bloqué ne voit pas la maison.
- Sur le téléphone, `StreetHouses` construit la maison avec `HouseShell`, comme chez soi, et la met à la place du bâtiment du décor. Une maison trop grande pour sa parcelle est montrée plus petite.

Le protocole passe à la version 14, puis 17 avec les maisons de luxe et 18 avec les couleurs de la boutique. La façade garde les étages, les terrasses et les garde-corps ; la piscine et le sous-sol ne se voient pas de la rue.

## Conduite
- `Drive` fait avancer une voiture par pas de 50 ms. Le téléphone du conducteur et le serveur font le même calcul : la voiture répond tout de suite, le serveur garde le dernier mot.
- Le téléphone envoie ses gestes (pédales et volant), quatre pas par paquet, cinq fois par seconde. Le serveur les applique, dans la limite du temps écoulé, puis renvoie la position. Le téléphone repart de cette position et refait les gestes que le serveur n'a pas encore vus (`RemoteCar`).
- Les autres joueurs voient la voiture avec 0,35 seconde de retard, ce qui la garde fluide.
- `Roads` lit le plan de la rue : sol roulable, places de stationnement reliées entre elles, sorties vers les communes voisines. Changer un plan peut fermer une sortie : le test `Roads_LeadSomewhereAndBack` le dit.
- Les voitures des joueurs se traversent. Une voiture freine seule devant un joueur ou un policier à pied ; les objets du décor l'arrêtent.
- Sans nouvelles du conducteur pendant une seconde, la voiture s'arrête. Un propriétaire déconnecté récupère sa voiture au garage.
- Les pièces des modèles sont retrouvées par leur nom : `roue_*`, `volant`, `place_*`, et les matériaux `Peinture` et `Feu`.

Le protocole passe à la version 11 avec le crédit auto. L'autre branche en est à 10 : après la réunion, il faudra davantage que la plus haute des deux.

## Comptes

Le téléphone garde un secret, dont le serveur ne connaît que l'empreinte. Pour ne pas tout perdre avec le téléphone, le joueur lie son compte à Google :
il s'identifie dans son navigateur, qui affiche un code à 6 chiffres à recopier dans le jeu. Ce code évite qu'un lien piégé ouvre le compte à quelqu'un d'autre.
Il expire au bout de 10 minutes ou de 5 erreurs. Le serveur ne garde que l'identifiant Google, ni l'adresse ni le nom.
Retrouver son compte crée un nouveau secret : l'ancien téléphone est déconnecté.

## Temps commun

Une journée de jeu dure quarante-huit minutes réelles (une heure avant le 2 janvier 2027), un mois de jeu trois jours. L'heure vient du serveur, sans pause ni accéléré.
Hors ligne, le sommeil, le travail et le loyer continuent : la période manquée est calculée au retour.
Un joueur absent peut s'endetter jusqu'à un plafond, mais n'est jamais expulsé pendant son absence.

## Marche

Un trajet est envoyé une seule fois : « départ de A vers B à telle heure ». Chaque téléphone calcule la position à partir de l'heure commune.
Une coupure brève ne fige donc personne, et le débit reste faible.

## Délestages et passants

Les deux sont calculés, jamais envoyés : l'heure commune et la commune suffisent, donc tout le monde voit la même chose.

- **Délestages** (`PowerGrid`) : une coupure au plus par soirée, entre 17 h et minuit, de 1 h 15 à 3 h 15 de jeu. Aucune au Plateau, environ une soirée sur dix à Cocody, Marcory et Treichville, une sur trois à Abobo et Attécoubé (`Commune.PowerCuts`). Une seule annonce par coupure, à ceux qui sont chez eux et réveillés.
- **Passants** (`Passers`, `StreetCrowd`) : 6 à 14 par commune (`Commune.Crowd`). Chacun va et vient entre deux portes ou lieux, hors de la chaussée. La nuit, `Commune.NightLife` dit la part qui reste dehors : tous à Yopougon, presque personne au Plateau. Un passant n'apparaît ou ne disparaît qu'à un bout de son chemin. Au-delà de 45 m, il n'est ni dessiné ni animé.

Ce sont des réglages de jeu, pas des mesures.

## Quartiers

Une instance accueille 30 joueurs ; 6 places de plus sont gardées pour rejoindre un ami.
Après une coupure, la place est gardée 45 secondes. Le téléphone réessaie seul, à intervalles croissants.

## Sécurité entre joueurs

Filtre d'insultes (variantes comprises), liens et numéros de téléphone retirés, cinq messages par dix secondes.
Un message n'est entendu qu'à 15 mètres. Le blocage vaut dans les deux sens, jusqu'à ce que le joueur débloque. Un joueur ne peut signaler le même joueur qu'une fois. Un salut ou une danse compte comme un message. Un signalement garde les 20 derniers messages reçus, pour un modérateur humain.

## Annuaire des joueurs

`Serveur/PlayerDirectory.cs` range tous les comptes par nom et par code public, sans connaître les rues. `Serveur/Social.cs` répond aux recherches et applique les limites. `StateFor` et `PlaceFor` décident de ce que chacun voit d'un joueur : tout nouvel écran passe par elles. Protocole 38. Règles et suite : `Docs/SOCIAL.md`.

## Jeu web

« Le téléphone », dans ce document, désigne le jeu du joueur : l'application Android ou la page.

- Pour les joueurs sur iPhone, depuis le 31 décembre 2026 (PWA) : même serveur, mêmes parties que l'APK. La page se fabrique avec `WebBuild.Run`, se range dans `Telechargement/page.tar` (Git LFS) avec son empreinte `page.sha256`, et le `Dockerfile` la prend là. `service.js` garde les fichiers sur le téléphone.
- Sur ordinateur, depuis le 2 janvier 2027 : la page le reconnaît (`window.babiIsDesk`), l'interface passe à 1180 unités de haut (`Ui.Height`), le joystick s'efface et les touches de `Game/Desk.cs` agissent. Trois niveaux d'image : « Plateau ordinateur », « Plateau », « Plateau léger » (`PremiumLight.cs`).
- Une seule adresse : le serveur sert la page (`Serveur/WebPage.cs`) et la partie (`/jeu`). Le jeu déduit l'adresse de la page.
- Un navigateur n'a ni `ClientWebSocket`, ni `Task.Run`, ni `Task.Delay`. `OnlineClient` y passe par `IWire`, interrogée à chaque image (`WebWire.cs` et `Plugins/Web/Liaison.jslib`) ; les longs calculs passent par `Background.Run`.
- Les modèles 3D se téléchargent un par un, quand on en a besoin (`ModelStore.cs`). `Editor/WebModels.cs` en fait des paquets compressés, avec des points deux fois plus légers. `Shapes.AddModel` rend tout de suite un objet, et le modèle s'y pose à son arrivée : ce qui doit fouiller le modèle passe par `placed`.
- Un nouveau réglage d'image se fait dans `Editor/TextureSettings.cs`, qui a une version web plus légère.
- Le nom de chaque fichier change avec son contenu : le navigateur garde tout, et ne redemande que la page et la liste des modèles.

## Mesures

Jeu web, 26 décembre 2026 : 34 Mo au premier lancement, puis environ 12 Mo de modèles pour l'écran de création, la maison et la rue de Yopougon ; 52 Mo de modèles en tout. Ensuite le navigateur garde tout.
Essayé dans Chromium à la taille d'un téléphone, avec deux joueurs et une coupure du serveur. Pas encore mesuré : les images par seconde sur un vrai téléphone, l'iPhone, la voix dans le navigateur.

Avec `Outils/Robots`, 1 000 joueurs simulés (la moitié dans la rue, l'autre à la maison) sur la même machine que le serveur : environ 10 % d'un cœur et 270 Mo de mémoire,
0,5 Ko/s par joueur dans les deux sens. Une seule mesure, sur un réseau local parfait : à refaire sur le serveur loué, en 4G.

## Reste à faire avant le public

- Comptes : créer les identifiants Google (voir le README). Pour iPhone, vérifier les règles d'Apple sur la connexion : elles peuvent imposer une autre option à côté de Google.
- Suppression du compte depuis le jeu, exigée par les magasins d'applications.
- Stockage : des fichiers aujourd'hui, PostgreSQL ensuite. Plusieurs serveurs exigeront aussi un annuaire des quartiers.
- HTTPS (`wss`), limite de créations de comptes par adresse, outil de modération.

## UriGo

Le serveur tient chaque course (`Serveur/Trips.cs`) : recherche, approche, attente, trajet, note. Le téléphone ne fait que demander, puis afficher ce qu'il reçoit (messages `Trip` et `Offer`).

- La voiture du jeu suit un chemin calculé sur les cases de route (`Roads.Route`) et tient son volant avec `Pilot`, sur la même physique que les joueurs. Elle change de commune comme eux.
- Les personnages du jeu (chauffeurs et clients) ont un identifiant qui commence par `pnj-` : pas de fiche, d'ami ni de blocage.
- Fin payée : la voiture s'arrête à l'arrivée avec le client à bord, ou le client déjà monté descend ou quitte le jeu avant. Si c'est le chauffeur qui lâche, le client ne paie rien et le chauffeur ne touche rien.
- Ni les offres, ni les courses en cours ne sont sauvegardées : si le serveur redémarre, elles s'arrêtent sans paiement.

## Voyage rapide

Depuis la carte (`TravelMap`, dans la rue), une seule demande : `FastTravel`. Le serveur (`Trips.cs`) refait le prix avec `Fares.Fast`, le double d'un UriGo simple à la même heure, péage compris, puis change le joueur de rue. Refusé en voiture, pendant une course ou une commande, et avec la police derrière soi. Protocole 18.

## UriDeliver

Une livraison est une course (`Trip`) avec un maquis et des plats : recherche, annulation, note et partage des gains sont ceux d'UriGo. Le reste est dans `Serveur/Deliveries.cs`.

- `Kitchen` trouve les maquis d'une commune d'après leurs enseignes, et vérifie la commande reçue du téléphone.
- Client dans la rue : la moto du jeu roule vraiment devant lui. Client chez lui : personne ne la voit, sa place se calcule sur le chemin et le plan du téléphone la montre.
- Le geste « Ride » des personnages est ajouté par `Outils/moto.py`, à relancer après `Outils/Uma/fabrique.py`.

Le protocole passe à la version 12.

## Carte du GPS

`PlanGraphic` dessine la carte à partir de `StreetMap`, le plan qui sert aussi à construire la rue en 3D : la carte ne peut donc pas s'écarter de ce que l'on voit. Il reprend les règles de `StreetView` pour ce qui n'est pas dans le plan : une route qui touche le bord continue, et les premiers rangs de bâtiments autour viennent de `Decor` et de `Plots.HasRoom`. Tout tient dans un seul maillage de couleurs unies, aux bords adoucis (`FlatGraphic`).

- `StreetPlan` pose dessus les lieux (`Spots`), les sorties, le trajet et la voiture. De près, c'est la carte qui tourne et les icônes restent droites ; en entier, le nord est en haut.
- `Spots` ne lit que le plan : un maquis ou un kiosque ajouté dans `StreetPlans.cs` ou `Kiosks.cs` apparaît seul sur la carte et dans la liste « Où veux-tu aller ? ».
- `Gps` calcule le trajet à côté de l'image, puis montre son trait (`RouteLine`). `GpsMap` est la carte en plein écran.

Le trait bleu vient de `Core/Online/RouteLine.cs` : droit au milieu de la voie de droite, virages nets. La voiture, elle, suit `Roads.KeepRight`, qui contourne ce qui est garé ; ces écarts ne sont pas dessinés.

## Conduite automatique

Elle se passe sur le téléphone : elle produit les mêmes gestes qu'un doigt, que le serveur rejoue comme d'habitude. Elle suit le trajet du GPS avec `Pilot`, le même code que les voitures du jeu : il garde sa droite, s'arrête aux feux, essaie chaque geste 0,7 seconde d'avance pour éviter les murs, et cherche une marche arrière quand elle est coincée. Si cela ne suffit pas, il essaie d'avance des suites de marches avant et arrière (`PlanEscape`) jusqu'à en trouver une qui le remet sur son chemin. Le serveur ne la distingue pas d'un joueur.

## Pourquoi un serveur .NET

Choix fait : on garde le serveur .NET, plutôt que Netcode for GameObjects ou Photon Fusion. Coût mensuel estimé, au tarif de décembre 2026, hors taxes et hors modération :

| Joueurs connectés en même temps | Netcode | Fusion | Serveur .NET (retenu) |
| --- | --- | --- | --- |
| 100 | ≈ 90 € | ≈ 90 € + 8 $ | ≈ 36 € |
| 1 000 | ≈ 520 € | ≈ 520 € + 250 $ | ≈ 36 à 90 € |
| 10 000 | ≈ 3 400 € | ≈ 3 400 € + 5 170 $ | ≈ 140 à 280 € |

Netcode et Fusion supposent deux quartiers Unity de 30 joueurs par cœur : hypothèse à mesurer.
La colonne .NET part de la mesure ci-dessus, avec une large marge ; base de données et sauvegardes en plus.
Prix : photonengine.com/fusion/pricing, costsignal.org/providers/hetzner/pricing.

## La voix

Vivox transporte le son ; notre serveur décide qui parle à qui (`Serveur/Voices.cs`).

- Au téléphone : un salon par appel, au nom impossible à deviner. La distance ne compte pas.
- Face à face : ceux qui sont proches forment un cercle, et un salon par cercle (`GatherCircles`) : on y entre à moins de 8 mètres de quelqu'un, on en sort à plus de 12. On ne peut donc pas écouter toute la rue. Dans une maison, un salon par maison où il y a de la visite. Le téléphone baisse chaque voix avec la distance (`VoiceLine.cs`), jusqu'à `Protocol.VoiceMeters`.
- Toujours un salon de groupe (« g »), jamais positionnel (« d ») : un navigateur ne sait tenir qu'un salon, sans position. Le serveur accepte encore « d » pour les versions d'avant la 0.6.2. Un nom de salon ne contient pas « _ ».
- Chaque étape de la connexion a une limite de temps (`VivoxVoice.Within`) et laisse une ligne « Voix : … » dans les journaux. Le micro du navigateur passe par la page (`window.babiMic`), celui d'Android s'attend en regardant l'autorisation.
- On n'est que dans un salon à la fois : pendant un appel, les gens autour n'entendent rien.
- Le serveur annonce le salon permis (message `Voice`). Le téléphone demande un laissez-passer par action (`AskVoice`, puis `VoicePass`), valable 90 secondes et signé avec une clé qui ne quitte pas le serveur.
- Rien ne démarre sans l'accord du joueur, et le micro se coupe à chaque nouvelle rue ou quand le jeu passe derrière. Vivox ne reçoit que l'identifiant du joueur.
- Un joueur bloqué ne s'entend plus : dans la rue, le serveur ne le montre pas et le téléphone coupe toute voix sans joueur visible ; dans une maison, le serveur lui refuse le salon. `Couper sa voix` ne vaut que sur le téléphone de celui qui le touche.
- La voix n'est ni enregistrée ni filtrée : un signalement ne contient que des messages écrits. À revoir avant l'ouverture au public, des mineurs peuvent jouer (Vivox propose une modération vocale payante).
- Seul dans la rue, le téléphone n'est pas connecté : Vivox se paie au nombre de joueurs connectés en même temps.

Réglages : créer un projet dans Unity Cloud, y activer Vivox, lier le projet Unity (`cloudProjectId` dans `ProjectSettings.asset` : vide, le paquet refuse de démarrer, même avec les clés données par le serveur), puis lancer le serveur avec `Vivox__Server`, `Vivox__Domain`, `Vivox__Issuer` et `Vivox__Key`. Une panne s'affiche avec son étape (1 démarrage, 2 connexion, 3 salon) et part au journal du serveur (`ReportVoice`), sans nom ni laissez-passer. Sans ces clés, ou sans le paquet `com.unity.services.vivox`, on ne fait qu'écrire.

### Services comparés
Vivox est choisi. Prix lus sur les sites des services le 26 décembre 2026, en dollars, hors taxes.

| Service | Gratuit | Ensuite |
|---|---|---|
| Vivox (Unity) | 5 000 joueurs connectés en même temps | 2 000 $ par mois et par tranche de 5 000 |
| Photon Voice | 20 connectés, pour le développement seulement | 8 $ par mois jusqu'à 200, 95 $ jusqu'à 500, 185 $ jusqu'à 1 000 |
| Agora | 10 000 minutes par mois | 0,99 $ les 1 000 minutes, comptées pour chaque participant |
| LiveKit | 5 000 minutes par mois, 100 connexions | 50 $ par mois pour 150 000 minutes et 1 000 connexions |

Pourquoi Vivox : gratuit jusqu'à 5 000 joueurs connectés, et prévu pour Unity. Il n'a pas de plafond automatique : une alerte est nécessaire avant d'atteindre la limite.

## Feux, circulation et patrouilles

- `Crossing` trouve les carrefours sur le plan de la commune (au moins trois routes assez longues, pas de rond-point). La couleur ne dépend que de l'heure du serveur : le téléphone et le serveur la calculent chacun de leur côté, sans message.
- `Serveur/Traffic.cs` fait entrer des voitures du jeu dans les rues où il y a un joueur, et seulement là. `Pilot` les conduit, sur le côté droit de la chaussée (`Roads.KeepRight`). Bloquée quatre fois au même endroit, une voiture repart un peu plus loin.
- `Drive.RoomBehind` mesure la place derrière une autre voiture, `Pilot.SafeSpeed` en déduit l'allure. Les voitures des joueurs se traversent toujours.
- `Serveur/Patrols.cs` fait suivre un joueur recherché par un 4x4 de police. Il voit à 26 mètres. Sa sirène voyage dans l'octet de couleur, puisque la voiture est toujours blanche.
- Les essais du serveur coupent la circulation avec `HasTraffic`.

## Lignes de gbaka et de woro-woro
Un woro-woro reste dans sa commune (`WoroWoro`) : `From` et `To` sont alors des lieux de la commune, et non des communes. `WoroWoro.Hold` l'arrête à la limite, avec le même calcul sur le téléphone et sur le serveur. Sa couleur n'est pas transmise : elle se déduit de la commune.


`Serveur/Lines.cs` pose des arrêts sur le trajet entre deux communes voisines, avec des passagers du jeu. Le téléphone reçoit la ligne comme une course (`RemoteTrip.IsLine`) : le bandeau et le GPS servent donc aux deux. Tout l'argent se compte sur le serveur, à l'arrivée.
