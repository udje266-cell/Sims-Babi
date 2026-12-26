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

Le persona choisi à la création pèse sur le tirage : ses deux thèmes reviennent cinq et trois fois plus souvent (`Wishes.cs`).
Le serveur tire les souhaits, compte ce qui est fait (`World.Report`) et verse la récompense. Le téléphone affiche et peut demander à en changer un.

## Études et métiers

Tout le monde commence avec `StartPoint.Default` : 300 000 F et le bac. Les diplômes, leurs prix et leurs hausses de salaire sont dans `Degrees.cs`, les métiers dans `Careers.cs`.
Le joueur a un niveau par filière : changer de filière ne retire rien, mais oblige à repartir du BTS. Le serveur encaisse l'inscription et compte les cours.

## Maquis

Les places viennent des tables du plan (`StreetMap.Seats`) ; leur numéro est le même sur tous les téléphones. Le serveur refuse une place prise, encaisse une seule fois et sert six secondes.
Offrir à boire ne coûte qu'à celui qui offre. La carte est dans `Dishes.cs`, sans alcool.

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

`Core/Online/Kiosks.cs` place dans chaque commune trois agences et un agent La Vague. Acheter un appareil, une puce, déposer ou retirer exige d'être à moins de 4,5 mètres du comptoir. Un forfait et du crédit s'achètent aussi à distance, avec La Vague.

`Serveur/Phones.cs` relie deux joueurs : messages privés gardés pour un ami hors ligne (40 par conversation), appels en texte facturés à la minute, envois d'argent. Un envoi écrit les deux comptes dans la foulée, refuse la même somme au même ami pendant dix secondes et s'annule pendant cinq minutes si l'ami n'a pas dépensé l'argent. La voix viendra remplacer le texte des appels quand un service sera choisi.

Le liquide porté sur soi s'arrête à 1 000 000 F (`World.CashLimit`). Tout gain passe par `World.Earn` : ce qui dépasse va sur La Vague, ou attend dans `waitingCash` si le joueur n'a pas de compte. Pendant un déménagement, la limite est levée le temps de payer l'entrée avec la caution rendue.

## Magasins

`Resources/commerces.txt` décrit magasins, rayons et articles ; le jeu et le serveur lisent le même fichier. Le serveur (`Serveur/Shops.cs`) tient un stock commun à tous les exemplaires du magasin, vérifie sac, stock, prix et solde, puis encaisse. Le panier reste sur le téléphone ; il porte un numéro tiré au moment de payer, si bien qu'un double appui ou une coupure ne le fait pas payer deux fois. Côté jeu : `ShopMenu` (rayon, caisse, retours) et `BagPanel` (le sac, 12 places).

Les vêtements (lignes `habit`) sont des articles comme les autres, écrits « emplacement.modèle.couleur » (`Garment`). `Closet` retient ce que le joueur possède ; le serveur refuse de porter autre chose (`ActionKind.Wear`) et envoie la nouvelle tenue à ceux qui sont autour. En friperie, il tire le stock du jour et le prix secret du vendeur, et compte les offres (`ActionKind.Haggle`). Côté jeu : `Outfit` (photos teintes), `FittingRoom` (essayage) et `ClosetPanel` (garde-robe, à la maison).

Le protocole est à la version 12 : les anciennes versions du jeu ne peuvent plus se connecter.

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

## Comptes

Le téléphone garde un secret, dont le serveur ne connaît que l'empreinte. Pour ne pas tout perdre avec le téléphone, le joueur lie son compte à Google :
il s'identifie dans son navigateur, qui affiche un code à 6 chiffres à recopier dans le jeu. Ce code évite qu'un lien piégé ouvre le compte à quelqu'un d'autre.
Il expire au bout de 10 minutes ou de 5 erreurs. Le serveur ne garde que l'identifiant Google, ni l'adresse ni le nom.
Retrouver son compte crée un nouveau secret : l'ancien téléphone est déconnecté.

## Temps commun

Une journée de jeu dure une heure réelle, un mois de jeu sept heures. L'heure vient du serveur, sans pause ni accéléré.
Hors ligne, le sommeil, le travail et le loyer continuent : la période manquée est calculée au retour.
Un joueur absent peut s'endetter jusqu'à un plafond, mais n'est jamais expulsé pendant son absence.

## Marche

Un trajet est envoyé une seule fois : « départ de A vers B à telle heure ». Chaque téléphone calcule la position à partir de l'heure commune.
Une coupure brève ne fige donc personne, et le débit reste faible.

## Quartiers

Une instance accueille 30 joueurs ; 6 places de plus sont gardées pour rejoindre un ami.
Après une coupure, la place est gardée 45 secondes. Le téléphone réessaie seul, à intervalles croissants.

## Sécurité entre joueurs

Filtre d'insultes (variantes comprises), liens et numéros de téléphone retirés, cinq messages par dix secondes.
Un message n'est entendu qu'à 15 mètres. Le blocage vaut dans les deux sens, jusqu'à ce que le joueur débloque. Un joueur ne peut signaler le même joueur qu'une fois. Un signalement garde les 20 derniers messages reçus, pour un modérateur humain.

## Mesures

Avec `Outils/Robots`, 1 000 joueurs simulés (la moitié dans la rue, l'autre à la maison) sur la même machine que le serveur : environ 10 % d'un cœur et 270 Mo de mémoire,
0,5 Ko/s par joueur dans les deux sens. Une seule mesure, sur un réseau local parfait : à refaire sur le serveur loué, en 4G.

## Reste à faire avant le public

- Comptes : créer les identifiants Google (voir le README). Pour iPhone, vérifier les règles d'Apple sur la connexion : elles peuvent imposer une autre option à côté de Google.
- Suppression du compte depuis le jeu, exigée par les magasins d'applications.
- Stockage : des fichiers aujourd'hui, PostgreSQL ensuite. Plusieurs serveurs exigeront aussi un annuaire des quartiers.
- HTTPS (`wss`), limite de créations de comptes par adresse, outil de modération.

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

## Appels vocaux : services comparés
Pas encore choisi. Prix lus sur les sites des services le 26 décembre 2026, en dollars, hors taxes. En attendant, l'appel est un échange de texte.

| Service | Gratuit | Ensuite |
|---|---|---|
| Vivox (Unity) | 5 000 joueurs connectés en même temps | 2 000 $ par mois et par tranche de 5 000 |
| Photon Voice | 20 connectés, pour le développement seulement | 8 $ par mois jusqu'à 200, 95 $ jusqu'à 500, 185 $ jusqu'à 1 000 |
| Agora | 10 000 minutes par mois | 0,99 $ les 1 000 minutes, comptées pour chaque participant |
| LiveKit | 5 000 minutes par mois, 100 connexions | 50 $ par mois pour 150 000 minutes et 1 000 connexions |

Vivox convient le mieux au lancement : gratuit jusqu'à 5 000 joueurs connectés, et prévu pour Unity. Il n'a pas de plafond automatique : une alerte est nécessaire avant d'atteindre la limite.
